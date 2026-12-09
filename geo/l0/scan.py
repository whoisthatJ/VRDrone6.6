"""L0, step 5 and 6: one pass over the Kazakhstan extract.

For every candidate (the 13 of locations.seed.yaml and the alternates) it keeps, in local metres around the seed's
approximate centre: the named features within the search radius, and the buildings, streets and mapped trees within
the Ring. Output: geo/cache/l0/<id>.json (not committed; resolve.py and coverage.py read it).

    geo/.venv/Scripts/python geo/l0/scan.py geo/cache/osm/kazakhstan-261209.osm.pbf
"""
import json
import math
import os
import sys

import osmium
import yaml

sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..'))
from grgeo.projection import Projection  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
NAME_KEYS = ('name', 'name:ru', 'name:kk', 'name:en', 'alt_name', 'old_name', 'official_name', 'short_name', 'loc_name')
KEEP_TAGS = NAME_KEYS + ('building', 'amenity', 'tourism', 'historic', 'man_made', 'leisure', 'place', 'natural', 'highway',
                         'railway', 'religion', 'start_date', 'height', 'building:levels', 'wikidata', 'wikipedia',
                         'memorial', 'artwork_type', 'waterway', 'water', 'aerialway', 'landuse', 'boundary', 'public_transport')
ROAD_CLASSES = {'motorway', 'trunk', 'primary', 'secondary', 'tertiary', 'unclassified', 'residential', 'living_street',
                'service', 'pedestrian', 'footway', 'path', 'cycleway', 'steps', 'track',
                'motorway_link', 'trunk_link', 'primary_link', 'secondary_link', 'tertiary_link'}


def candidates():
    seed = yaml.safe_load(open(os.path.join(ROOT, 'locations.seed.yaml'), encoding='utf-8'))
    out = []
    for loc in seed['locations']:
        nature = loc['kind'] == 'nature'
        out.append({'id': loc['id'], 'kind': loc['kind'], 'lat': loc['centre']['lat'], 'lon': loc['centre']['lon'],
                    'search': 15000 if nature else 9000, 'ring': 5000 if nature else 3000})
        alt = loc.get('alternative')
        if alt and 'centre' in alt:
            out.append({'id': loc['id'] + '_alt', 'kind': loc['kind'], 'lat': alt['centre']['lat'], 'lon': alt['centre']['lon'],
                        'search': 15000, 'ring': 5000})
    # Second pass (GRGEO_EXACT=1 in the environment): centre each scan on the proposed Core written by coverage.py.
    exact = os.path.join(ROOT, 'locations.yaml')
    if os.environ.get('GRGEO_EXACT') and os.path.exists(exact):
        centres = {l['id']: l['centre'] for l in yaml.safe_load(open(exact, encoding='utf-8'))['locations']}
        for c in out:
            if c['id'] in centres:
                c['lat'], c['lon'] = centres[c['id']]['lat'], centres[c['id']]['lon']
    return out, seed.get('alternates', {})


class Scan(osmium.SimpleHandler):
    def __init__(self, cands, alt_cities):
        super().__init__()
        self.c = cands
        for c in cands:
            c['proj'] = Projection(c['lat'], c['lon'])
            c['dlat'] = c['search'] / 111000.0
            c['dlon'] = c['search'] / (111000.0 * math.cos(math.radians(c['lat'])))
            c.update(named=[], buildings=[], roads=[], trees=0, tree_rows=0)
        self.alt_cities = {a.lower() for a in alt_cities}
        self.places = []

    def near(self, lat, lon):
        for c in self.c:
            if abs(lat - c['lat']) <= c['dlat'] and abs(lon - c['lon']) <= c['dlon']:
                yield c

    @staticmethod
    def tags(t):
        return {k: t[k] for k in KEEP_TAGS if k in t}

    def node(self, n):
        t = n.tags
        if not n.location.valid():
            return
        lat, lon = n.location.lat, n.location.lon
        if t.get('place') in ('city', 'town'):
            self.places.append({'lat': lat, 'lon': lon, 'tags': self.tags(t), 'population': t.get('population', '')})
        tree = t.get('natural') == 'tree'
        named = any(k in t for k in NAME_KEYS)
        if not tree and not named:
            return
        for c in self.near(lat, lon):
            x, y = c['proj'].to_local(lat, lon)
            if tree:
                if math.hypot(x, y) <= c['ring']:
                    c['trees'] += 1
            elif math.hypot(x, y) <= c['search']:
                c['named'].append({'id': 'osm:n%d' % n.id, 'x': round(x, 1), 'y': round(y, 1), 'lat': lat, 'lon': lon, 'tags': self.tags(t)})

    def way(self, w):
        t = w.tags
        building = 'building' in t or 'building:part' in t
        road = t.get('highway') in ROAD_CLASSES
        rail = t.get('railway') in ('tram', 'rail')
        named = any(k in t for k in NAME_KEYS)
        row = t.get('natural') == 'tree_row'
        if not (building or road or rail or named or row):
            return
        pts = [(n.lat, n.lon) for n in w.nodes if n.location.valid()]
        if len(pts) < 2:
            return
        lat0, lon0 = pts[0]
        for c in self.near(lat0, lon0):
            xy = [c['proj'].to_local(la, lo) for la, lo in pts]
            cx = sum(p[0] for p in xy) / len(xy)
            cy = sum(p[1] for p in xy) / len(xy)
            d = math.hypot(cx, cy)
            geom = [[round(p[0], 1), round(p[1], 1)] for p in xy]
            if d <= c['ring']:
                if building:
                    c['buildings'].append({'id': 'osm:w%d' % w.id, 'g': geom, 'h': t.get('height', ''), 'l': t.get('building:levels', ''),
                                           'b': t.get('building', t.get('building:part', '')), 'part': 'building:part' in t and 'building' not in t,
                                           'roof': t.get('roof:shape', ''), 'date': t.get('start_date', '')})
                elif road or rail:
                    c['roads'].append({'id': 'osm:w%d' % w.id, 'g': geom, 'c': t.get('highway', 'rail:' + t.get('railway', '')),
                                       'n': t.get('name', ''), 'ru': t.get('name:ru', ''), 'kk': t.get('name:kk', ''), 'en': t.get('name:en', ''),
                                       'lanes': t.get('lanes', ''), 'width': t.get('width', ''), 'bridge': t.get('bridge', ''),
                                       'tunnel': t.get('tunnel', ''), 'lit': t.get('lit', ''), 'oneway': t.get('oneway', '')})
                elif row:
                    c['tree_rows'] += 1
            if named and not road and d <= c['search']:
                c['named'].append({'id': 'osm:w%d' % w.id, 'x': round(cx, 1), 'y': round(cy, 1),
                                   'lat': sum(p[0] for p in pts) / len(pts), 'lon': sum(p[1] for p in pts) / len(pts),
                                   'tags': self.tags(t), 'g': geom if len(geom) <= 400 else geom[::max(1, len(geom) // 400)]})

    def relation(self, r):
        t = r.tags
        if not any(k in t for k in NAME_KEYS):
            return
        if t.get('type') not in ('multipolygon', 'site', 'building') or t.get('boundary') == 'administrative':
            return
        self.rels.append({'id': 'osm:r%d' % r.id, 'tags': self.tags(t), 'ways': [m.ref for m in r.members if m.type == 'w'][:40]})

    rels = []


def main():
    pbf = sys.argv[1]
    cands, alternates = candidates()
    h = Scan(cands, alternates.get('cities', []))
    h.apply_file(pbf, locations=True, idx='flex_mem')
    # Named multipolygon relations: placed by the first member way already kept as a named or building feature.
    out = os.path.join(ROOT, 'cache', 'l0')
    os.makedirs(out, exist_ok=True)
    for c in cands:
        ways = {}
        for b in c['buildings']:
            ways[int(b['id'][5:])] = b['g']
        for f in c['named']:
            if f['id'].startswith('osm:w') and 'g' in f:
                ways[int(f['id'][5:])] = f['g']
        for r in h.rels:
            for ref in r['ways']:
                if ref in ways:
                    g = ways[ref]
                    cx, cy = sum(p[0] for p in g) / len(g), sum(p[1] for p in g) / len(g)
                    if math.hypot(cx, cy) <= c['search']:
                        lat, lon = c['proj'].to_latlon(cx, cy)
                        c['named'].append({'id': r['id'], 'x': round(cx, 1), 'y': round(cy, 1), 'lat': lat, 'lon': lon, 'tags': r['tags'], 'g': g})
                    break
        data = {k: c[k] for k in ('id', 'kind', 'lat', 'lon', 'search', 'ring', 'named', 'buildings', 'roads', 'trees', 'tree_rows')}
        json.dump(data, open(os.path.join(out, c['id'] + '.json'), 'w', encoding='utf-8'), ensure_ascii=False)
        print('%-28s named %5d  buildings %6d  roads %5d  trees %5d' % (c['id'], len(c['named']), len(c['buildings']), len(c['roads']), c['trees']))
    json.dump(h.places, open(os.path.join(out, '_places.json'), 'w', encoding='utf-8'), ensure_ascii=False)
    print('places', len(h.places))


if __name__ == '__main__':
    main()
