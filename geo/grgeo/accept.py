"""`grgeo accept`: the acceptance tests on map truth (LOCATIONS_PLAN.md section 13, tests 2 to 6).

The map extract is read here a second time with code of its own, not with the importer, so that a mistake of the
importer shows. What is measured is the geodatabase the scenes are generated from.
"""
import gzip
import json
import os
import pickle
from collections import defaultdict

import numpy as np
import osmium
from shapely.geometry import LineString, Polygon
from shapely.strtree import STRtree
from shapely import points as make_points

from . import fetch

# The classes of section 13, test 3: everything down to residential, pedestrian and living streets.
STREETS = ('motorway', 'trunk', 'primary', 'secondary', 'tertiary', 'unclassified', 'residential', 'living_street', 'pedestrian')
NEAR_M, NEAR_SHARE = 1.5, 0.95
OUTLINE_M, OUTLINE_SHARE = 1.0, 0.98
SERVICE_M = 30.0
MIN_CORE_M2 = 1.0e6


class _Relations(osmium.SimpleHandler):
    """Which untagged ways are outer rings of buildings."""
    def __init__(self):
        super().__init__()
        self.outer = {}

    def relation(self, r):
        if r.tags.get('type') == 'multipolygon' and r.tags.get('building', 'no') != 'no':
            for m in r.members:
                if m.type == 'w' and m.role in ('outer', ''):
                    self.outer[m.ref] = dict(r.tags)


class _Ways(osmium.SimpleHandler):
    def __init__(self, places, outer):
        super().__init__()
        self.places, self.outer = places, outer      # places: id -> (lat0, lon0, lat1, lon1)
        self.found = {k: {'streets': [], 'buildings': []} for k in places}

    def way(self, w):
        highway = w.tags.get('highway')
        tags = self.outer.get(w.id) or (dict(w.tags) if w.tags.get('building', 'no') != 'no' else None)
        street = highway in STREETS + tuple(h + '_link' for h in STREETS[:5]) + ('service',) and w.tags.get('area') != 'yes'
        if not street and tags is None:
            return
        try:
            line = [(n.location.lat, n.location.lon) for n in w.nodes]
        except osmium.InvalidLocationError:
            return
        la, lo = [p[0] for p in line], [p[1] for p in line]
        for k, (a, b, c, d) in self.places.items():
            if max(la) < a or min(la) > c or max(lo) < b or min(lo) > d:
                continue
            if street:
                self.found[k]['streets'].append({'id': w.id, 'tags': dict(w.tags), 'line': line})
            if tags is not None and len(line) >= 4 and line[0] == line[-1]:
                self.found[k]['buildings'].append({'id': w.id, 'tags': tags, 'line': line})


def snapshot(locs):
    """The streets and buildings in and near each Core, straight from the country extract (kept in the cache)."""
    pbf = fetch.extract_path()
    path = fetch.cache('raw', 'accept_%s_%d_%d.pkl' % (os.path.basename(pbf).split('.')[0], os.path.getsize(pbf), len(locs)))
    if os.path.exists(path):
        with open(path, 'rb') as f:
            return pickle.load(f)
    boxes = {}
    for loc in locs:
        corners = [loc.projection.to_latlon(x, y) for x, y in loc.core.exterior.coords]
        boxes[loc.id] = (min(c[0] for c in corners), min(c[1] for c in corners), max(c[0] for c in corners), max(c[1] for c in corners))
    relations = _Relations()
    relations.apply_file(pbf, locations=False)
    ways = _Ways(boxes, relations.outer)
    ways.apply_file(pbf, locations=True, idx='flex_mem')
    with open(path, 'wb') as f:
        pickle.dump(ways.found, f)
    return ways.found


def _cells(out_dir):
    roads, blds = {}, {}
    folder = os.path.join(out_dir, 'cells')
    for name in sorted(os.listdir(folder)):
        if name.endswith('.gz'):
            with gzip.open(os.path.join(folder, name)) as f:
                d = json.loads(f.read())
            roads.update({r['id']: r for r in d.get('roads', [])})
            blds.update({b['id']: b for b in d.get('buildings', [])})
    return roads, blds


def _samples(line, step=2.0):
    n = max(2, int(line.length / step) + 1)
    return np.array([line.interpolate(t, normalized=True).coords[0][:2] for t in np.linspace(0, 1, n)])


def _distance(tree, pts):
    if len(tree.geometries) == 0:
        return np.full(len(pts), np.inf)
    (who, _), d = tree.query_nearest(make_points(pts), return_distance=True, all_matches=False)
    out = np.full(len(pts), np.inf)
    out[who] = d
    return out


def _expected(tags):
    """The Kazakh and Russian name of section 7: the map's own tags, and its plain name where one is missing."""
    plain = (tags.get('name') or '').strip()
    return (tags.get('name:kk') or plain).strip(), (tags.get('name:ru') or plain).strip()


def measure(core, projection, found, roads, blds):
    """Tests 2 to 6 for one city. Returns a dict of numbers and, for each thing that misses, its map id."""
    local = lambda line: [projection.to_local(la, lo) for la, lo in line]
    out = {'core_km2': core.area / 1e6}
    road_tree = STRtree([LineString([(p[0], p[1]) for p in r['centre']]) for r in roads.values()])
    bounds = STRtree([Polygon(b['outer']).exterior for b in blds.values() if len(b['outer']) >= 3])
    names = defaultdict(set)
    for oid, r in roads.items():
        if r.get('name'):
            names[oid.split('.')[0]].add((r['name']['kk'], r['name']['ru']))

    total = missing = 0
    near = count = 0
    misses, misplaced, misnamed, named = [], [], [], 0
    for s in found['streets']:
        line = LineString(local(s['line'])) if len(s['line']) > 1 else None
        if line is None or line.length < 0.5:
            continue
        if s['tags']['highway'] == 'service' and line.length <= SERVICE_M:
            continue
        pts = _samples(line)
        inside = np.array([core.contains(p) for p in make_points(pts)])
        if inside.sum() < 2:
            continue
        pts = pts[inside]
        total += 1
        if s['tags'].get('tunnel', 'no') not in ('no', 'building_passage') or s['tags'].get('covered') == 'tunnel':
            out['tunnels'] = out.get('tunnels', 0) + 1       # skipped by rule (review focus 3); listed, not a miss
            total -= 1
            continue
        d = _distance(road_tree, pts)
        near += int((d <= NEAR_M).sum())
        count += len(d)
        oid = 'osm:w%d' % s['id']
        if np.median(d) > 10.0:
            missing += 1
            misses.append(oid)
        elif (d <= NEAR_M).mean() < NEAR_SHARE:
            misplaced.append('%s (%.1f m)' % (oid, np.percentile(d, 95)))
        kk, ru = _expected(s['tags'])
        if (kk or ru) and oid in names:
            named += 1
            if not any(n == (kk, ru) for n in names[oid]):
                misnamed.append('%s: map %r / %r, scene %r' % (oid, kk, ru, sorted(names[oid])[0]))
        elif kk or ru:
            named += 1
            misnamed.append('%s: no name in the scene (%s)' % (oid, kk or ru))
    out.update(streets=total, streets_missing=misses, near_share=near / count if count else 0.0, misplaced=misplaced, named=named, misnamed=misnamed)

    present, outlines, lost = 0, 0, []
    for b in found['buildings']:
        ring = Polygon(local(b['line']))
        if not ring.is_valid:
            ring = ring.buffer(0)
        if ring.is_empty or ring.area < 1.0 or ring.geom_type != 'Polygon' or not core.contains(ring.representative_point()):
            continue
        outlines += 1
        d = _distance(bounds, _samples(ring.exterior, 1.0))
        if d.max() <= OUTLINE_M:
            present += 1
        else:
            lost.append('osm:w%d (%.1f m, %.0f m²)' % (b['id'], d.max(), ring.area))
    mine = [b for b in blds.values() if len(b['outer']) >= 3 and core.contains(Polygon(b['outer']).representative_point())]
    real = sum(1 for b in mine if b['height_source'] in ('osm_height', 'osm_levels', 'override', 'overture_height', 'overture_levels'))
    out.update(buildings=outlines, buildings_present=present, buildings_lost=lost, real_heights=real / len(mine) if mine else 0.0)
    return out


def failures(m):
    """What of tests 2 to 6 the numbers do not pass, in words."""
    bad = []
    if m['core_km2'] < 1.0:
        bad.append('test 2: the Core is %.3f km²' % m['core_km2'])
    if m['streets_missing']:
        bad.append('test 3: %d of %d streets are missing' % (len(m['streets_missing']), m['streets']))
    if m['near_share'] < NEAR_SHARE:
        bad.append('test 4: %.1f%% of points within %.1f m' % (100 * m['near_share'], NEAR_M))
    if m['misnamed']:
        bad.append('test 5: %d of %d names differ' % (len(m['misnamed']), m['named']))
    if m['buildings'] and m['buildings_present'] / m['buildings'] < OUTLINE_SHARE:
        bad.append('test 6: %d of %d outlines' % (m['buildings_present'], m['buildings']))
    return bad


def run(locs, out_root):
    cities = [l for l in locs if not l.id.startswith('kz_nature_')]
    found = snapshot(cities)
    result = {}
    for loc in cities:
        roads, blds = _cells(os.path.join(out_root, loc.id))
        result[loc.id] = measure(loc.core, loc.projection, found[loc.id], roads, blds)
    return result


def write(result, path):
    """The table of tests 2 to 6 for Docs/locations, with every miss named."""
    L = ['# The map against the places: acceptance tests 2 to 6', '',
         'Written by `grgeo accept`. Do not edit: run it again. It reads the OpenStreetMap extract with code of its own and measures the',
         'geodatabases that the scenes are generated from (not the scenes themselves: the Unity tests cover that step).', '',
         '| City | Core, km² | Streets in the Core | Missing | Points within %.1f m | Names compared | Differing | Building outlines | Within %.0f m | Buildings with a mapped height or floors | Tunnels left out |' % (NEAR_M, OUTLINE_M),
         '|---|---|---|---|---|---|---|---|---|---|---|']
    for k in sorted(result):
        m = result[k]
        L.append('| %s | %.2f | %d | %d | %.1f%% | %d | %d | %d | %d | %.0f%% | %d |' % (
            k, m['core_km2'], m['streets'], len(m['streets_missing']), 100 * m['near_share'], m['named'], len(m['misnamed']),
            m['buildings'], m['buildings_present'], 100 * m['real_heights'], m.get('tunnels', 0)))
    L += ['', 'Streets: every class down to residential, pedestrian and living streets, and service roads longer than %.0f m. A name counts as the' % SERVICE_M,
          "same when both the Kazakh and the Russian one are the map's own, or its plain name where the map has no such tag.", '']
    for k in sorted(result):
        bad = failures(result[k])
        L.append('- `%s`: %s' % (k, 'passed' if not bad else 'NOT passed: ' + '; '.join(bad)))
        for what in ('streets_missing', 'misplaced', 'misnamed', 'buildings_lost'):
            L += ['  - %s: %s' % (what.replace('_', ' '), x) for x in result[k][what][:40]]
    with open(path, 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(L) + '\n')
    return path
