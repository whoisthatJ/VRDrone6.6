"""Buildings: outlines from the map, extra outlines from Overture, a height with its source, a style kit.

LOCATIONS_PLAN.md section 7, step 2. The L0 data spike found that 96% of the pilot city's buildings carry neither
floors nor a height, so the last rungs of the height chain do most of the work.
"""
import re
import statistics

from shapely.geometry import Point, Polygon, shape
from shapely.strtree import STRtree

from . import names

HEIGHT_SOURCES = ('override', 'osm_height', 'osm_levels', 'overture_height', 'overture_floors', 'neighbours', 'default')
PUBLIC = ('school', 'kindergarten', 'university', 'college', 'hospital', 'public', 'civic', 'government', 'train_station')
HOUSES = ('house', 'detached', 'semidetached_house', 'bungalow', 'hut', 'cabin', 'residential_house')
SHOPS = ('retail', 'supermarket', 'kiosk', 'commercial')
GLASS = ('office', 'commercial', 'hotel')
HOUSING = ('apartments', 'dormitory', 'residential', 'yes')
MODERN_FROM_LEVELS = 17      # Soviet housing stops at 16 floors; anything taller is housing of this century
GLASS_FROM_LEVELS = 6        # a shop this tall is a mall or a business centre
_NUM = re.compile(r'^\s*(-?\d+(?:[.,]\d+)?)\s*(m|м)?\s*$')


def number(text, lo, hi):
    """A tag value as a number within [lo, hi], or None ("12", "12 m", "12,5"; not "tall", not -1)."""
    if text is None or text == '':
        return None
    m = _NUM.match(str(text))
    if not m:
        return None
    v = float(m.group(1).replace(',', '.'))
    return v if lo <= v <= hi else None


def kit_of(tags, area, levels, modern=False):
    """The style kit (section 8): which family of façade, roof and proportions a building is drawn with."""
    b = tags.get('building') or tags.get('building:part') or 'yes'
    amenity = tags.get('amenity', '')
    if b in PUBLIC or amenity in ('school', 'kindergarten', 'university', 'hospital', 'townhall', 'theatre', 'library', 'community_centre'):
        return 'public_soviet'
    if b in GLASS and (b != 'commercial' or (levels or 0) >= GLASS_FROM_LEVELS):
        return 'office'
    if b in SHOPS or tags.get('shop'):
        return 'office' if (levels or 0) >= GLASS_FROM_LEVELS else 'shop'
    if b in HOUSES or (b in ('yes', 'residential') and area < 200 and (levels is None or levels <= 2)):
        return 'private_house'
    if b in HOUSING and levels is not None:
        # a district built in this century has no panel blocks: its housing from 3 floors up is modern
        if levels >= MODERN_FROM_LEVELS or (modern and levels >= 3):
            return 'modern_housing'
        if levels >= 7:
            return 'panel9'
        if levels >= 3:
            return 'panel5'
    if b in ('apartments', 'dormitory'):
        return 'modern_housing' if modern else 'panel5'
    return 'generic'


def _wall_height(levels, kit, cfg):
    return round(levels * cfg['floor_height_m'].get(kit, cfg['floor_height_m']['generic']) + cfg['plinth_m'] + cfg['parapet_m'], 2)


def _overture(features, proj, osm_polys, cfg, skipped):
    """Overture outlines that no map building overlaps, from the accepted upstream datasets only."""
    oc = cfg['overture']
    tree = STRtree(osm_polys) if osm_polys else None
    out, dropped = [], {'not_accepted_dataset': 0, 'too_small': 0, 'too_thin': 0, 'in_osm': 0}
    for f in features:
        props = f.get('properties') or {}
        datasets = sorted({s.get('dataset', '?') for s in (props.get('sources') or [])})
        if 'OpenStreetMap' in datasets:
            dropped['in_osm'] += 1          # the map's own building: it arrives through the extract
            continue
        if not datasets or any(d not in oc['accepted_datasets'] for d in datasets):
            dropped['not_accepted_dataset'] += 1
            continue
        g = shape(f['geometry'])
        if g.geom_type == 'MultiPolygon':
            g = max(g.geoms, key=lambda q: q.area)
        if g.geom_type != 'Polygon':
            continue
        p = Polygon([proj.to_local(lat, lon) for lon, lat in g.exterior.coords])
        if not p.is_valid or p.area < oc['min_area_m2']:
            dropped['too_small'] += 1
            continue
        box = p.minimum_rotated_rectangle.exterior.coords
        short = min(((box[0][0] - box[1][0]) ** 2 + (box[0][1] - box[1][1]) ** 2) ** 0.5, ((box[1][0] - box[2][0]) ** 2 + (box[1][1] - box[2][1]) ** 2) ** 0.5)
        if short < oc['min_width_m']:
            dropped['too_thin'] += 1
            continue
        if tree is not None and any(osm_polys[i].intersection(p).area > oc['overlap_share'] * min(p.area, osm_polys[i].area) for i in tree.query(p)):
            dropped['in_osm'] += 1
            continue
        out.append({'id': 'overture:%s' % f.get('id'), 'tags': {'building': 'yes'}, 'outer': [list(c) for c in p.exterior.coords[:-1]], 'holes': [], 'part': False,
                    'source_dataset': ' + '.join(datasets), 'overture_height': props.get('height'), 'overture_floors': props.get('num_floors')})
    return out, dropped


def build(raw, overture, cfg, overrides, proj, skipped, radius=None):
    """Returns (buildings in schema-1 form, counts). `skipped` gets a line for every value that had to be ignored."""
    items = [dict(b) for b in raw.buildings]
    polys = [Polygon(b['outer'], b['holes']) for b in items if not b['part']]
    extra, dropped = _overture(overture or [], proj, polys, cfg, skipped)
    if radius is not None:
        extra = [e for e in extra if Polygon(e['outer']).centroid.distance(Point(0.0, 0.0)) <= radius]
    items += extra
    items = overrides.apply('building', items, lambda b: (sum(p[0] for p in b['outer']) / len(b['outer']), sum(p[1] for p in b['outer']) / len(b['outer'])))

    out = []
    for b in items:
        tags, oid = b.get('tags', {}), b['id']
        ov = b.get('override', {})
        poly = Polygon(b['outer'], b.get('holes') or [])
        levels = number(tags.get('building:levels'), 0.5, 120)
        if tags.get('building:levels') and levels is None:
            skipped.append({'id': oid, 'reason': 'building:levels=%r is not a usable number; ignored' % tags['building:levels']})
        h_tag = number(tags.get('height'), 1.5, 900)
        if tags.get('height') and h_tag is None:
            skipped.append({'id': oid, 'reason': 'height=%r is not a usable number; ignored' % tags['height']})
        if 'levels' in ov:
            levels = float(ov['levels'])
        kit = ov.get('kit') or kit_of(tags, poly.area, levels, bool(cfg.get('modern')))
        height = source = None
        if 'height' in ov:
            height, source = float(ov['height']), 'override'
        elif 'levels' in ov:
            height, source = _wall_height(levels, kit, cfg), 'override'
        elif h_tag is not None:
            height, source = h_tag, 'osm_height'
        elif levels is not None:
            height, source = _wall_height(levels, kit, cfg), 'osm_levels'
        elif number(b.get('overture_height'), 1.5, 900) is not None:
            height, source = float(b['overture_height']), 'overture_height'
        elif number(b.get('overture_floors'), 0.5, 120) is not None:
            levels = float(b['overture_floors'])
            height, source = _wall_height(levels, kit, cfg), 'overture_floors'
        c = poly.centroid
        min_h = number(tags.get('min_height'), 0, 900) or 0.0
        roof = {'shape': 'gabled', 'height': cfg['private_house_roof_m']} if kit == 'private_house' else {'shape': 'flat', 'height': 0.0}
        if tags.get('roof:shape'):
            roof['shape'] = tags['roof:shape']
        item = {'id': oid, 'outer': [[round(x, 2), round(y, 2)] for x, y in b['outer']], 'holes': [[[round(x, 2), round(y, 2)] for x, y in h] for h in (b.get('holes') or [])],
                'height': height, 'min_height': round(min_h, 2), 'levels': levels, 'height_source': source, 'roof': roof, 'kit': kit,
                'colour': ov.get('colour') or tags.get('building:colour', ''), 'housenumber': tags.get('addr:housenumber', ''),
                'name': names.label(tags, skipped, oid), 'landmark': ov.get('landmark', ''), 'layer': int(number(tags.get('layer'), -5, 5) or 0),
                'part': bool(b.get('part')), '_c': (c.x, c.y)}
        if b.get('source_dataset'):
            item['source_dataset'] = b['source_dataset']
        out.append(item)

    # Rungs 6 and 7: the median of same-kit neighbours within 150 m that have a known height, else the kit's default.
    known = [b for b in out if b['height'] is not None and not b['part']]
    r = cfg['neighbour_radius_m']
    for b in out:
        if b['height'] is not None:
            continue
        near = [k['height'] for k in known if k['kit'] == b['kit'] and (k['_c'][0] - b['_c'][0]) ** 2 + (k['_c'][1] - b['_c'][1]) ** 2 <= r * r]
        if near:
            b['height'], b['height_source'] = round(statistics.median(near), 2), 'neighbours'
        else:
            b['levels'] = float(cfg['default_levels'].get(b['kit'], cfg['default_levels']['generic']))
            b['height'], b['height_source'] = _wall_height(b['levels'], b['kit'], cfg), 'default'
    # Outlines that have parts are drawn by their parts.
    parts = [(Polygon(b['outer']), b) for b in out if b['part']]
    for b in out:
        if not b['part']:
            p = Polygon(b['outer'])
            b['has_parts'] = any(p.intersection(q).area > 0.5 * q.area for q, _ in parts)
        b['height'] = round(float(b['height']), 2)
        del b['_c']
    out.sort(key=lambda b: b['id'])
    counts = {'osm': len(raw.buildings), 'overture_added': len(extra), 'overture_dropped': dropped,
              'height_source': {s: sum(1 for b in out if b['height_source'] == s) for s in HEIGHT_SOURCES}}
    return out, counts
