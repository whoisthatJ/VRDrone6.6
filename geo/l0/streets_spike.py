"""L0 streets spike: the plan's buffer-union junctions (LOCATIONS_PLAN.md section 7, step 3) on real junctions.

    geo/.venv/Scripts/python geo/l0/streets_spike.py kz_kyzylorda_centre

Picks a crossroads of two main streets, a roundabout (a closed way) or failing that a dual carriageway, and a bridge;
draws for each a 240 m window: carriageway (union of buffered centre-lines), sidewalks (a wider buffer minus the
carriageway), medians (narrow gaps closed), buildings, and the map's centre-lines on top.
Writes Docs/spikes/streets/<name>.png and stats.json.
"""
import json
import math
import os
import sys
from collections import Counter, defaultdict

from PIL import Image, ImageDraw
from shapely.geometry import LineString, Polygon, box
from shapely.ops import unary_union

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
OUT = os.path.abspath(os.path.join(ROOT, '..', 'Docs', 'spikes', 'streets'))
LANE = {'motorway': 3.5, 'trunk': 3.5, 'primary': 3.5, 'secondary': 3.5, 'tertiary': 3.25}
DEFAULT = {'motorway': 15, 'trunk': 15, 'primary': 14, 'secondary': 10.5, 'tertiary': 7, 'unclassified': 6, 'residential': 6, 'living_street': 5.5,
           'service': 4, 'pedestrian': 6, 'footway': 2, 'path': 1.2, 'cycleway': 2, 'steps': 2, 'track': 3}
MAIN = ('trunk', 'primary', 'secondary', 'tertiary')


def width(r):
    c = r['c'].replace('_link', '')
    try:
        if r['width']:
            return float(r['width'].replace('m', '').replace(',', '.').strip()), 'width'
    except ValueError:
        pass
    try:
        if r['lanes'] and c in DEFAULT:
            return int(r['lanes']) * LANE.get(c, 3.0), 'lanes'
    except ValueError:
        pass
    return DEFAULT.get(c, 0), 'default'


def main():
    cid = sys.argv[1]
    d = json.load(open(os.path.join(ROOT, 'cache', 'l0', cid + '.json'), encoding='utf-8'))
    roads = [r for r in d['roads'] if not r['c'].startswith('rail') and len(r['g']) >= 2]
    os.makedirs(OUT, exist_ok=True)
    src = Counter(width(r)[1] for r in roads if r['c'].replace('_link', '') in DEFAULT and r['c'] not in ('footway', 'path', 'steps', 'cycleway'))

    ends = defaultdict(list)
    for r in roads:
        if r['c'] in MAIN:
            for p in r['g']:
                ends[(p[0], p[1])].append(r)
    cross = [(p, rs) for p, rs in ends.items() if len({r['id'] for r in rs}) >= 3 and len({r['n'] for r in rs if r['n']}) >= 2]
    cross.sort(key=lambda c: math.hypot(*c[0]))
    picks = []
    if cross:
        p, rs = cross[0]
        picks.append(('crossroads', p, ' x '.join(sorted({r['n'] for r in rs if r['n']}))[:80]))
    loops = [r for r in roads if r['g'][0] == r['g'][-1] and r['c'] in MAIN + ('residential', 'unclassified') and 40 < LineString(r['g']).length < 400]
    loops.sort(key=lambda r: math.hypot(*r['g'][0]))
    if loops:
        g = loops[0]['g']
        picks.append(('roundabout', (sum(q[0] for q in g) / len(g), sum(q[1] for q in g) / len(g)), loops[0]['n'] or loops[0]['c']))
    duals = [r for r in roads if r['oneway'] == 'yes' and r['c'] in MAIN]
    if duals:
        duals.sort(key=lambda r: math.hypot(*r['g'][len(r['g']) // 2]))
        picks.append(('dual_carriageway', tuple(duals[0]['g'][len(duals[0]['g']) // 2]), duals[0]['n']))
    bridges = [r for r in roads if r['bridge'] and r['bridge'] != 'no' and r['c'] in MAIN + ('residential', 'unclassified')]
    bridges.sort(key=lambda r: math.hypot(*r['g'][0]))
    if bridges:
        g = bridges[0]['g']
        picks.append(('bridge', (sum(q[0] for q in g) / len(g), sum(q[1] for q in g) / len(g)), bridges[0]['n']))

    stats = {'roads': len(roads), 'width_source': dict(src), 'windows': {}}
    half, ppm = 120.0, 5
    for name, (cx, cy), label in picks:
        win = box(cx - half, cy - half, cx + half, cy + half)
        big = win.buffer(40)
        car, walk, lines = [], [], []
        for r in roads:
            ls = LineString(r['g'])
            if not ls.intersects(big):
                continue
            w, _ = width(r)
            if w <= 0:
                continue
            c = r['c'].replace('_link', '')
            lines.append((ls, c, bool(r['bridge'] and r['bridge'] != 'no')))
            if c in ('footway', 'path', 'steps', 'cycleway'):
                walk.append(ls.buffer(w / 2, cap_style=2, join_style=2))
            elif c == 'pedestrian':
                walk.append(ls.buffer(w / 2, cap_style=1))
            else:
                car.append(ls.buffer(w / 2, cap_style=1, join_style=1))
                if c in MAIN + ('residential', 'unclassified', 'living_street'):
                    walk.append(ls.buffer(w / 2 + 2.5, cap_style=1, join_style=1))
        carriage = unary_union(car) if car else Polygon()
        # Medians: gaps narrower than 6 m between parallel carriageways are closed, and what was added is the median.
        closed = carriage.buffer(3.0).buffer(-3.0)
        median = closed.difference(carriage)
        sidewalk = unary_union(walk).difference(closed) if walk else Polygon()
        size = int(2 * half * ppm)
        im = Image.new('RGB', (size, size), (214, 222, 200))
        dr = ImageDraw.Draw(im)

        def px(x, y):
            return ((x - (cx - half)) * ppm, (cy + half - y) * ppm)

        def fill(geom, colour):
            if geom.is_empty:
                return
            for poly in getattr(geom, 'geoms', [geom]):
                if poly.geom_type != 'Polygon':
                    continue
                dr.polygon([px(*p) for p in poly.exterior.coords], fill=colour)
                for hole in poly.interiors:
                    dr.polygon([px(*p) for p in hole.coords], fill=(214, 222, 200))

        fill(sidewalk.intersection(big), (190, 186, 178))
        fill(carriage.intersection(big), (92, 94, 98))
        fill(median.intersection(big), (140, 170, 120))
        nb = 0
        for b in d['buildings']:
            if len(b['g']) >= 4 and abs(b['g'][0][0] - cx) < half + 60 and abs(b['g'][0][1] - cy) < half + 60:
                dr.polygon([px(*p) for p in b['g']], fill=(196, 160, 132), outline=(120, 90, 70))
                nb += 1
        for ls, c, bridge in lines:
            dr.line([px(*p) for p in ls.coords], fill=(255, 60, 60) if bridge else (255, 220, 60), width=1)
        dr.text((8, 6), '%s: %s  (window 240 m; yellow = map centre-line, red = bridge)' % (name, label), fill=(0, 0, 0))
        im.save(os.path.join(OUT, '%s_%s.png' % (cid.split('_')[1], name)))
        stats['windows'][name] = {'label': label, 'centre': [round(cx, 1), round(cy, 1)], 'roads': len(lines), 'buildings': nb,
                                  'carriageway_m2': round(carriage.intersection(win).area), 'sidewalk_m2': round(sidewalk.intersection(win).area),
                                  'median_m2': round(median.intersection(win).area), 'carriageway_parts': len(getattr(carriage.intersection(win), 'geoms', [1]))}
    json.dump(stats, open(os.path.join(OUT, cid.split('_')[1] + '_stats.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
    print(json.dumps(stats, ensure_ascii=False))


if __name__ == '__main__':
    main()
