"""Water, lines, points, areas and labels (LOCATIONS_PLAN.md section 7, steps 6 to 8)."""
import hashlib
import math

from shapely.prepared import prep
from shapely.geometry import LineString, Point, Polygon

from . import names
from .buildings import number

LINE_HEIGHT = {'power_line': 22.0, 'power_minor_line': 9.0, 'tram': 5.5, 'rail': 0.0, 'light_rail': 0.0, 'narrow_gauge': 0.0,
               'barrier_fence': 1.8, 'barrier_wall': 2.2, 'barrier_retaining_wall': 1.5, 'pipeline': 2.5}
AREA_KIND = (('place', 'square', 'square'), ('leisure', 'park', 'park'), ('leisure', 'garden', 'park'), ('leisure', 'pitch', 'pitch'),
             ('leisure', 'playground', 'playground'), ('leisure', 'stadium', 'stadium'), ('amenity', 'parking', 'parking'),
             ('landuse', 'forest', 'wood'), ('natural', 'wood', 'wood'), ('landuse', 'grass', 'grass'), ('landuse', 'meadow', 'grass'),
             ('natural', 'grassland', 'grass'), ('natural', 'scrub', 'scrub'), ('natural', 'sand', 'sand'), ('natural', 'beach', 'sand'),
             ('natural', 'bare_rock', 'rock'), ('landuse', 'cemetery', 'cemetery'), ('landuse', 'industrial', 'industrial'),
             ('landuse', 'residential', 'residential'), ('landuse', 'commercial', 'commercial'), ('landuse', 'retail', 'commercial'),
             ('landuse', 'railway', 'railway'), ('landuse', 'military', 'plain'), ('highway', 'pedestrian', 'square'))


def stable(*parts):
    """A number in [0, 1) that depends only on its arguments (never on the run)."""
    h = hashlib.sha256(('|'.join(str(p) for p in parts)).encode('utf-8')).digest()
    return int.from_bytes(h[:8], 'big') / 2.0 ** 64


def _r(pts):
    return [[round(x, 2), round(y, 2)] for x, y in pts]


def _heading(a, b):
    return round(math.degrees(math.atan2(b[0] - a[0], b[1] - a[1])) % 360.0, 1)


LIT_BY_CLASS = ('trunk', 'primary', 'secondary', 'tertiary')


def build(raw, streets, cfg, skipped):
    """Returns {'water', 'lines', 'points', 'areas', 'labels'}."""
    water = []
    for w in raw.water:
        tags = w['tags']
        if 'path' in w:
            water.append({'id': w['id'], 'kind': tags.get('waterway', 'stream'), 'path': _r(w['path']), 'width': number(tags.get('width'), 0.3, 3000) or 0.0,
                          'level': None, 'flow_dir': None, 'name': names.label(tags, skipped, w['id'])})
        else:
            water.append({'id': w['id'], 'kind': tags.get('water') or ('reservoir' if tags.get('landuse') in ('reservoir', 'basin') else 'water'),
                          'outer': _r(w['outer']), 'holes': [_r(h) for h in w['holes']], 'level': None, 'flow_dir': None, 'name': names.label(tags, skipped, w['id'])})
    lines = []
    for l in raw.lines:
        lines.append({'id': l['id'], 'kind': l['kind'], 'path': _r(l['path']), 'height': number(l['tags'].get('height'), 0, 300) or LINE_HEIGHT.get(l['kind'], 3.0)})
    for t in raw.rails:
        kind = t['tags'].get('railway')
        lines.append({'id': t['id'], 'kind': kind, 'path': _r(t['path']), 'height': LINE_HEIGHT.get(kind, 0.0), 'bridge': t['tags'].get('bridge') == 'yes'})
    lines.sort(key=lambda l: l['id'])

    points = []
    for p in raw.points:
        points.append({'id': p['id'], 'kind': p['kind'], 'x': round(p['x'], 2), 'z': round(p['y'], 2), 'heading': 0.0, 'source': 'map',
                       'name': names.label(p['tags'], skipped, p['id'])})
    mapped_lamps = [Point(p['x'], p['y']) for p in raw.points if p['kind'] == 'street_lamp']
    spacing = cfg['lamp_spacing_m']
    # a lamp never stands on a carriageway: beside a dual carriageway, the side towards the other half is not used
    ground = streets.surfaces.get(0, {}).get('carriageway')
    on_street = prep(ground.buffer(0.3)) if ground is not None and not ground.is_empty else None
    for r in streets.roads:
        # lit on the map, or a main street of a town whose lighting nobody has mapped (the map says nothing far more
        # often than it says "no")
        lit = r['lit'] or (r.get('lit_tag') is None and r['class'] in LIT_BY_CLASS)
        if not lit or r['level'] != 0 or r['class'] in ('footway', 'path', 'steps', 'cycleway'):
            continue
        line = LineString([(p[0], p[1]) for p in r['centre']])
        if any(line.distance(m) < 15 for m in mapped_lamps):
            continue                              # this street's lamps are on the map already
        k, d = 0, spacing / 2.0
        while d < line.length:
            c, ahead = line.interpolate(d), line.interpolate(min(d + 1.0, line.length))
            hx, hy = ahead.x - c.x, ahead.y - c.y
            ln = math.hypot(hx, hy) or 1.0
            off = r['width'] / 2.0 + 0.7
            for side in ((1, -1) if k % 2 == 0 else (-1, 1)):
                x, y = c.x + side * hy / ln * off, c.y - side * hx / ln * off
                if on_street is None or not on_street.contains(Point(x, y)):
                    points.append({'id': 'derived:lamp:%s:%d' % (r['id'], k), 'kind': 'street_lamp', 'x': round(x, 2), 'z': round(y, 2),
                                   'heading': _heading((0, 0), (-side * hy, side * hx)), 'source': 'look', 'name': None})
                    break
            k += 1
            d += spacing
    points.sort(key=lambda p: p['id'])

    areas = []
    for a in raw.areas:
        tags = a['tags']
        kind = next((k for key, val, k in AREA_KIND if tags.get(key) == val), None)
        if kind is None:
            continue
        if tags.get('landuse') == 'military' or tags.get('military'):
            kind = 'plain'
        areas.append({'id': a['id'], 'kind': kind, 'outer': _r(a['outer']), 'holes': [_r(h) for h in a['holes']],
                      'name': None if kind == 'plain' else names.label(tags, skipped, a['id'])})

    labels = []
    seen = {}
    for r in streets.roads:
        if not r['name']:
            continue
        line = LineString([(p[0], p[1]) for p in r['centre']])
        key = (r['name']['kk'], r['name']['ru'])
        seen.setdefault(key, []).append((line.length, r, line))
    for key in sorted(seen):
        length, r, line = max(seen[key], key=lambda t: (t[0], t[1]['id']))
        c, ahead = line.interpolate(0.5, normalized=True), line.interpolate(min(line.length, line.length / 2 + 1.0))
        item = {'id': r['id'], 'kind': 'street', 'x': round(c.x, 2), 'z': round(c.y, 2), 'heading': _heading((c.x, c.y), (ahead.x, ahead.y)),
                'name': r['name'], 'length': round(sum(t[0] for t in seen[key]), 1)}
        labels.append(item)
    for w in water:
        if w['name'] and 'path' in w:
            line = LineString(w['path'])
            c, ahead = line.interpolate(0.5, normalized=True), line.interpolate(min(line.length, line.length / 2 + 1.0))
            labels.append({'id': w['id'], 'kind': w['kind'], 'x': round(c.x, 2), 'z': round(c.y, 2), 'heading': _heading((c.x, c.y), (ahead.x, ahead.y)), 'name': w['name']})
    used = set()
    for n in raw.named:
        tags = n['tags']
        if tags.get('highway') or n['id'] in used:
            continue
        nm = names.label(tags, skipped if n['id'].startswith('osm:n') else None, n['id'])
        if not nm:
            continue
        used.add(n['id'])
        kind = next((tags[k] for k in ('place', 'historic', 'tourism', 'amenity', 'leisure', 'waterway', 'natural', 'railway', 'building', 'shop') if tags.get(k)), 'place')
        if tags.get('landuse') == 'military' or tags.get('military') or tags.get('shop') or tags.get('brand'):
            continue                              # sensitive places and brands carry no label
        labels.append({'id': n['id'], 'kind': kind, 'x': round(n['x'], 2), 'z': round(n['y'], 2), 'heading': 0.0, 'name': nm})
    labels.sort(key=lambda l: (l['kind'] != 'street', l['id']))
    return {'water': water, 'lines': lines, 'points': points, 'areas': areas, 'labels': labels}
