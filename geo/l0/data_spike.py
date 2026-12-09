"""L0 data spike: every default source for the pilot city, clipped, projected and compared.

    geo/.venv/Scripts/python geo/l0/data_spike.py

Needs geo/cache/l0/kz_kyzylorda_centre.json (scan.py) and geo/cache/overture/kyzylorda_building.geojson
(overturemaps download --type=building). Writes Docs/spikes/data/*.png and stats.json.
"""
import json
import math
import os
import sys
import time
from collections import Counter

import numpy as np
from PIL import Image, ImageDraw
from shapely.geometry import Point, Polygon, shape
from shapely.strtree import STRtree

sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..'))
from grgeo import rasters  # noqa: E402
from grgeo.projection import Projection  # noqa: E402

GEO = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
OUT = os.path.abspath(os.path.join(GEO, '..', 'Docs', 'spikes', 'data'))
os.makedirs(OUT, exist_ok=True)
RING = 2500.0

d = json.load(open(os.path.join(GEO, 'cache', 'l0', 'kz_kyzylorda_centre.json'), encoding='utf-8'))
proj = Projection(d['lat'], d['lon'])
stats = {'centre': [d['lat'], d['lon']]}

osm = []
for b in d['buildings']:
    if len(b['g']) >= 4:
        p = Polygon(b['g'])
        if p.is_valid and p.area > 4 and p.centroid.distance(Point(0, 0)) <= RING:
            osm.append((p, b))
tree = STRtree([p for p, _ in osm])
stats['osm'] = {'buildings_in_ring': len(osm), 'with_levels': sum(1 for _, b in osm if b['l']), 'with_height': sum(1 for _, b in osm if b['h']),
                'typed': sum(1 for _, b in osm if b['b'] != 'yes'), 'median_area_m2': round(float(np.median([p.area for p, _ in osm])), 1)}

t0 = time.time()
ov = json.load(open(os.path.join(GEO, 'cache', 'overture', 'kyzylorda_building.geojson'), encoding='utf-8'))['features']
src, only, both, with_h, with_f, only_polys, big_only = Counter(), 0, 0, 0, 0, [], 0
n_ring = 0
for f in ov:
    g = shape(f['geometry'])
    if g.geom_type == 'MultiPolygon':
        g = max(g.geoms, key=lambda q: q.area)
    if g.geom_type != 'Polygon':
        continue
    p = Polygon([proj.to_local(lat, lon) for lon, lat in g.exterior.coords])
    if not p.is_valid or p.centroid.distance(Point(0, 0)) > RING:
        continue
    n_ring += 1
    pr = f['properties']
    names = sorted({s.get('dataset', '?') for s in (pr.get('sources') or [])})
    src[' + '.join(names)] += 1
    with_h += pr.get('height') is not None
    with_f += pr.get('num_floors') is not None
    hit = any(osm[i][0].intersection(p).area > 0.3 * min(p.area, osm[i][0].area) for i in tree.query(p))
    if hit:
        both += 1
    else:
        only += 1
        only_polys.append(p)
        big_only += p.area > 150
stats['overture'] = {'release': '2026-11-18.0', 'buildings_in_ring': n_ring, 'by_source': dict(src), 'with_height': int(with_h), 'with_floors': int(with_f),
                     'matching_an_osm_building': both, 'not_in_osm': only, 'not_in_osm_over_150_m2': int(big_only), 'seconds_to_compare': round(time.time() - t0, 1)}

size, half = 1400, 700.0
for name, (ox, oy) in (('core', (0.0, 0.0)), ('private_houses', (1500.0, 1200.0))):
    im = Image.new('RGB', (size, size), (238, 238, 232))
    dr = ImageDraw.Draw(im)

    def px(x, y):
        return ((x - ox + half) * size / (2 * half), (oy + half - y) * size / (2 * half))

    for r in d['roads']:
        dr.line([px(*q) for q in r['g']], fill=(170, 170, 170), width=2)
    for p, _ in osm:
        dr.polygon([px(*q) for q in p.exterior.coords], fill=(170, 130, 100))
    for p in only_polys:
        dr.polygon([px(*q) for q in p.exterior.coords], outline=(20, 80, 220), width=2)
    dr.text((10, 8), 'Kyzylorda, %s, 1.4 km window. Brown = OpenStreetMap buildings; blue outline = in Overture only.' % name, fill=(0, 0, 0))
    im.save(os.path.join(OUT, 'kyzylorda_buildings_%s.png' % name), optimize=True)

b = rasters.bounds_around(d['lat'], d['lon'], RING)
for label, fn in (('dem', rasters.dem), ('worldcover', rasters.worldcover), ('canopy', rasters.canopy)):
    t0 = time.time()
    try:
        r = fn('kyzylorda_ring', b)
        if r is None:
            stats[label] = 'no tile'
            continue
        a = r[0]
        s = {'pixels': list(a.shape), 'seconds': round(time.time() - t0, 1), 'tiles': len(r[3])}
        if label == 'dem':
            s.update({'min_m': round(float(a.min()), 1), 'max_m': round(float(a.max()), 1), 'std_m': round(float(a.std()), 2)})
        elif label == 'worldcover':
            names = {10: 'trees', 20: 'shrub', 30: 'grass', 40: 'crop', 50: 'built', 60: 'bare', 80: 'water', 90: 'wetland'}
            v, c = np.unique(a, return_counts=True)
            s['classes'] = {names.get(int(k), str(int(k))): round(float(n) / a.size, 3) for k, n in zip(v, c)}
        else:
            s.update({'max_m': float(a.max()), 'share_over_3m': round(float((a >= 3).mean()), 4)})
            Image.fromarray(np.clip(a.astype('float32') * 10, 0, 255).astype('uint8')).resize((1000, 1000)).save(os.path.join(OUT, 'kyzylorda_canopy.jpg'), quality=85)
        stats[label] = s
    except Exception as ex:
        stats[label] = 'failed: %s' % str(ex)[:200]
json.dump(stats, open(os.path.join(OUT, 'stats.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print(json.dumps(stats, ensure_ascii=False, indent=1))
