"""L0: coverage counts for the alternate cities (one pass over the extract).

    geo/.venv/Scripts/python geo/l0/scan_alt.py
Centres are the map's own place nodes (geo/cache/l0/_places.json). Counts everything within 2.5 km of each centre
and within the central 1 km square. Writes geo/cache/l0/_alternates.json.
"""
import json
import math
import os

import osmium

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
PBF = [os.path.join(ROOT, 'cache', 'osm', f) for f in sorted(os.listdir(os.path.join(ROOT, 'cache', 'osm'))) if f.endswith('.osm.pbf')][-1]
NAMES = ["Атырау", "Семей", "Тараз", "Костанай", "Уральск", "Петропавловск", "Талдыкорган", "Кокшетау", "Жезказган", "Темиртау", "Экибастуз"]
places = json.load(open(os.path.join(ROOT, 'cache', 'l0', '_places.json'), encoding='utf-8'))
alts = []
for n in NAMES:
    hit = [p for p in places if n in (p['tags'].get('name:ru'), p['tags'].get('name'), p['tags'].get('old_name'))]
    if hit:
        p = hit[0]
        alts.append({'ru': n, 'name': p['tags'].get('name'), 'lat': p['lat'], 'lon': p['lon'], 'population': p.get('population', ''),
                     'kx': 111320.0 * math.cos(math.radians(p['lat'])),
                     'b_ring': 0, 'b_core': 0, 'b_levels': 0, 'roads': 0, 'roads_named': 0, 'roads_lanes': 0, 'trees': 0})
    else:
        print('place not found:', n)


def near(lat, lon):
    for a in alts:
        dx, dy = (lon - a['lon']) * a['kx'], (lat - a['lat']) * 111320.0
        if abs(dx) < 2500 and abs(dy) < 2500 and dx * dx + dy * dy < 2500 * 2500:
            return a, abs(dx) < 500 and abs(dy) < 500
    return None, False


class H(osmium.SimpleHandler):
    def node(self, n):
        if n.tags.get('natural') == 'tree':
            a, _ = near(n.location.lat, n.location.lon)
            if a:
                a['trees'] += 1

    def way(self, w):
        t = w.tags
        b, h = t.get('building'), t.get('highway')
        if not b and not h:
            return
        try:
            loc = w.nodes[0].location
            lat, lon = loc.lat, loc.lon
        except Exception:
            return
        a, core = near(lat, lon)
        if not a:
            return
        if b:
            a['b_ring'] += 1
            a['b_core'] += core
            a['b_levels'] += bool(t.get('building:levels') or t.get('height'))
        elif h in ('trunk', 'primary', 'secondary', 'tertiary', 'residential', 'unclassified', 'living_street', 'pedestrian'):
            a['roads'] += 1
            a['roads_named'] += bool(t.get('name'))
            a['roads_lanes'] += bool(t.get('lanes') or t.get('width'))


H().apply_file(PBF, locations=True, idx='flex_mem')
for a in alts:
    del a['kx']
json.dump(alts, open(os.path.join(ROOT, 'cache', 'l0', '_alternates.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print(json.dumps(alts, ensure_ascii=False))
