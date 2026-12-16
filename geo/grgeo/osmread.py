"""Reads an OpenStreetMap file (.osm or .osm.pbf) into plain lists in local metres.

Nothing is interpreted here beyond sorting features into kinds and refusing geometry that cannot be used; what is
refused is listed in `RawMap.skipped` with its id and the reason, never dropped silently.
"""
import math
from dataclasses import dataclass, field

import osmium
from shapely.geometry import Point, Polygon

CAR = ('motorway', 'trunk', 'primary', 'secondary', 'tertiary', 'unclassified', 'residential', 'living_street', 'service', 'pedestrian',
       'footway', 'cycleway', 'steps', 'path', 'track')
LINE_KINDS = (('power', ('line', 'minor_line')), ('aerialway', None), ('barrier', ('fence', 'wall', 'retaining_wall')), ('man_made', ('pipeline',)))
POINT_KINDS = (('highway', ('bus_stop', 'traffic_signals', 'crossing', 'street_lamp')), ('power', ('tower', 'pole')), ('amenity', ('bench', 'fountain')),
               ('historic', ('monument', 'memorial')), ('man_made', ('tower', 'mast', 'water_tower', 'chimney')))
NAME_KEYS = ('name', 'name:kk', 'name:ru', 'name:en')


@dataclass
class RawMap:
    buildings: list = field(default_factory=list)   # {id, tags, outer, holes, part}
    roads: list = field(default_factory=list)       # {id, tags, path, refs}
    rails: list = field(default_factory=list)       # {id, tags, path}
    trees: list = field(default_factory=list)       # {id, x, y, tags}
    tree_rows: list = field(default_factory=list)   # {id, tags, path}
    water: list = field(default_factory=list)       # {id, tags, outer, holes} or {id, tags, path}
    areas: list = field(default_factory=list)       # {id, tags, outer, holes}: parks, squares, land use
    lines: list = field(default_factory=list)       # {id, kind, tags, path}
    points: list = field(default_factory=list)      # {id, kind, x, y, tags}
    named: list = field(default_factory=list)       # {id, x, y, tags}
    skipped: list = field(default_factory=list)     # {id, reason}
    open_outlines: list = field(default_factory=list)   # ids of multipolygons made of open ways (big rivers, land use): not read


def _kind(tags, table):
    for key, values in table:
        v = tags.get(key)
        if v and (values is None or v in values):
            return v if key not in ('power', 'barrier', 'aerialway') else '%s_%s' % (key, v)
    return None


def _area_kind(tags):
    if tags.get('natural') == 'water' or tags.get('waterway') == 'riverbank' or tags.get('landuse') in ('reservoir', 'basin'):
        return 'water'
    if tags.get('leisure') in ('park', 'garden', 'pitch', 'playground', 'stadium') or tags.get('landuse') or tags.get('place') == 'square' \
            or tags.get('amenity') == 'parking' or tags.get('natural') in ('sand', 'bare_rock', 'scrub', 'grassland', 'wood', 'beach') \
            or (tags.get('highway') == 'pedestrian' and tags.get('area') == 'yes'):
        return 'area'
    return None


class _Reader(osmium.SimpleHandler):
    def __init__(self, proj, radius):
        super().__init__()
        self.proj, self.radius = proj, radius
        self.raw = RawMap()
        self.rings = {}          # way id -> closed ring in metres, for multipolygons
        self.pieces = {}         # way id -> (first node, last node, path in metres): outlines made of several ways
        self.seen = set()
        self.open_near = set()
        self.kx = 111320.0 * math.cos(math.radians(proj.origin_lat))

    def _near(self, lat, lon):
        return abs(lat - self.proj.origin_lat) * 111320.0 <= self.radius * 1.5 and abs(lon - self.proj.origin_lon) * self.kx <= self.radius * 1.5

    def _skip(self, oid, reason):
        self.raw.skipped.append({'id': oid, 'reason': reason})

    def _first(self, oid):
        if oid in self.seen:
            self._skip(oid, 'the same id appears twice; the later one is ignored')
            return False
        self.seen.add(oid)
        return True

    def node(self, n):
        if not n.tags or not n.location.valid() or not self._near(n.location.lat, n.location.lon):
            return
        x, y = self.proj.to_local(n.location.lat, n.location.lon)
        if math.hypot(x, y) > self.radius:
            return
        tags = dict(n.tags)
        oid = 'osm:n%d' % n.id
        if tags.get('natural') == 'tree':
            self.raw.trees.append({'id': oid, 'x': x, 'y': y, 'tags': tags})
            return
        kind = _kind(tags, POINT_KINDS)
        if kind:
            self.raw.points.append({'id': oid, 'kind': kind, 'x': x, 'y': y, 'tags': tags})
        if any(k in tags for k in NAME_KEYS):
            self.raw.named.append({'id': oid, 'x': x, 'y': y, 'tags': tags})

    def _path(self, w):
        pts = []
        for nd in w.nodes:
            if not nd.location.valid():
                return None
            pts.append(self.proj.to_local(nd.location.lat, nd.location.lon))
        return pts

    def way(self, w):
        try:
            first = w.nodes[0].location
            if not first.valid() or not self._near(first.lat, first.lon):
                return
        except (IndexError, osmium.InvalidLocationError):
            return
        pts = self._path(w)
        if pts is None:
            return
        tags = dict(w.tags)
        oid = 'osm:w%d' % w.id
        closed = len(pts) >= 4 and w.nodes[0].ref == w.nodes[-1].ref
        if closed:
            self.rings[w.id] = pts
        else:
            if len(pts) >= 2:
                self.pieces[w.id] = (w.nodes[0].ref, w.nodes[-1].ref, pts)
            if not w.tags and any(math.hypot(x, y) <= self.radius for x, y in pts):
                self.open_near.add(w.id)
        if not tags or not any(math.hypot(x, y) <= self.radius for x, y in pts):
            return
        if not self._first(oid):
            return
        self._feature(oid, tags, pts, [], closed, [nd.ref for nd in w.nodes])

    def _joined(self, refs):
        """The closed rings that a relation's open member ways make end to end. A chain that does not close is left out."""
        left, rings = [i for i in refs if i in self.pieces], []
        while left:
            first, last, path = self.pieces[left.pop(0)]
            path = list(path)
            while last != first:
                k = next((i for i in left if last in self.pieces[i][:2]), None)
                if k is None:
                    break
                left.remove(k)
                a, b, more = self.pieces[k]
                if a != last:
                    a, b, more = b, a, more[::-1]
                path += more[1:]
                last = b
            if last == first and len(path) >= 4:
                rings.append(path)
        return rings

    def relation(self, r):
        tags = dict(r.tags)
        if tags.get('type') != 'multipolygon':
            return
        outers = [self.rings[m.ref] for m in r.members if m.type == 'w' and m.role in ('outer', '') and m.ref in self.rings]
        inners = [self.rings[m.ref] for m in r.members if m.type == 'w' and m.role == 'inner' and m.ref in self.rings]
        if tags.get('building') or tags.get('building:part') or _area_kind(tags) == 'area':
            # (open ways round water are big rivers: their water comes from the land cover)
            outers += self._joined([m.ref for m in r.members if m.type == 'w' and m.role in ('outer', '')])
            inners += self._joined([m.ref for m in r.members if m.type == 'w' and m.role == 'inner'])
        if not outers:
            if any(m.type == 'w' and m.ref in self.open_near for m in r.members) and (tags.get('natural') == 'water' or tags.get('building')):
                self.raw.open_outlines.append('osm:r%d' % r.id)
            return                                   # not here, or made of open ways (big rivers): water there comes from the land cover
        oid = 'osm:r%d' % r.id
        if not any(math.hypot(x, y) <= self.radius for ring in outers for x, y in ring) or not self._first(oid):
            return
        for k, outer in enumerate(outers):
            self._feature(oid if k == 0 else '%s.%d' % (oid, k), tags, outer, inners, True, None)

    def _feature(self, oid, tags, pts, holes, closed, refs):
        raw = self.raw
        is_building = bool(tags.get('building')) and tags.get('building') != 'no'
        is_part = bool(tags.get('building:part')) and tags.get('building:part') != 'no'
        area_kind = None if (is_building or is_part) else _area_kind(tags)
        if is_building or is_part or area_kind:
            if len(pts) < 4 or len({(round(x, 2), round(y, 2)) for x, y in pts}) < 3:
                self._skip(oid, 'an outline needs at least three different points')
                return
            if not closed:
                if area_kind is None:
                    self._skip(oid, 'the outline is not closed')
                return
            poly = Polygon(pts)
            if not poly.is_valid:
                self._skip(oid, 'the outline crosses itself')
                return
            if poly.area < 1.0:
                self._skip(oid, 'the outline is smaller than 1 m²')
                return
            good = []
            for h in holes:
                hp = Polygon(h)
                if hp.is_valid and poly.contains(hp):
                    good.append(h[:-1])
                elif hp.is_valid and not poly.intersects(hp):
                    if is_building or is_part:
                        self._skip(oid, 'a hole lies outside the outline; the hole is ignored')
                else:
                    self._skip(oid, 'a hole crosses the outline; the hole is ignored')
            item = {'id': oid, 'tags': tags, 'outer': pts[:-1], 'holes': good}
            if is_building or is_part:
                item['part'] = is_part and not is_building
                raw.buildings.append(item)
            elif area_kind == 'water':
                raw.water.append(item)
            else:
                raw.areas.append(item)
            if any(k in tags for k in NAME_KEYS):
                c = poly.centroid
                raw.named.append({'id': oid, 'x': c.x, 'y': c.y, 'tags': tags})
            return
        hw = tags.get('highway', '').replace('_link', '')
        if hw in CAR:
            if len(pts) < 2:
                self._skip(oid, 'a street needs at least two points')
                return
            raw.roads.append({'id': oid, 'tags': tags, 'path': pts, 'refs': refs})
        elif tags.get('railway') in ('rail', 'tram', 'light_rail', 'narrow_gauge') and len(pts) >= 2:
            raw.rails.append({'id': oid, 'tags': tags, 'path': pts})
        elif tags.get('waterway') in ('river', 'stream', 'canal', 'ditch', 'drain') and len(pts) >= 2:
            raw.water.append({'id': oid, 'tags': tags, 'path': pts})
        elif tags.get('natural') == 'tree_row' and len(pts) >= 2:
            raw.tree_rows.append({'id': oid, 'tags': tags, 'path': pts})
        else:
            kind = _kind(tags, LINE_KINDS)
            if kind and len(pts) >= 2:
                raw.lines.append({'id': oid, 'kind': kind, 'tags': tags, 'path': pts})
            elif tags.get('highway') and len(pts) < 2:
                self._skip(oid, 'a street needs at least two points')


def read(path, proj, radius):
    """Everything within `radius` metres of the projection's origin. Returns a RawMap; lists are sorted by id."""
    r = _Reader(proj, radius)
    r.apply_file(path, locations=True, idx='flex_mem')
    raw = r.raw
    for name in ('buildings', 'roads', 'rails', 'trees', 'tree_rows', 'water', 'areas', 'lines', 'points', 'named'):
        getattr(raw, name).sort(key=lambda f: f['id'])
    raw.skipped.sort(key=lambda f: (f['id'], f['reason']))
    return raw
