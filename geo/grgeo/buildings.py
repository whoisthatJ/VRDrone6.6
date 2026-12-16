"""Buildings: outlines from the map, extra outlines from Overture, a height with its source, a style kit.

LOCATIONS_PLAN.md section 7, step 2. The L0 data spike found that 96% of the pilot city's buildings carry neither
floors nor a height, so the last rungs of the height chain do most of the work.
"""
import math
import re
import statistics

from shapely.geometry import Point, Polygon, shape
from shapely.strtree import STRtree

from . import names, parts as building_parts

HEIGHT_SOURCES = ('override', 'osm_height', 'osm_levels', 'overture_height', 'overture_floors', 'neighbours', 'default')
PUBLIC = ('school', 'kindergarten', 'university', 'college', 'hospital', 'public', 'civic', 'government', 'train_station')
HOUSES = ('house', 'detached', 'semidetached_house', 'bungalow', 'hut', 'cabin', 'residential_house')
SHOPS = ('retail', 'supermarket', 'kiosk', 'commercial')
GLASS = ('office', 'commercial', 'hotel')
HOUSING = ('apartments', 'dormitory', 'residential', 'yes')
MODERN_FROM_LEVELS = 17      # Soviet housing stops at 16 floors; anything taller is housing of this century
GLASS_FROM_LEVELS = 6        # a shop this tall is a mall or a business centre
RELIGIOUS = ('mosque', 'church', 'cathedral', 'chapel', 'temple', 'synagogue', 'religious', 'shrine')
INDUSTRIAL = ('industrial', 'warehouse', 'garages', 'garage', 'hangar', 'shed', 'manufacture', 'service', 'boiler_house')
OLD = ('monument', 'mausoleum', 'tomb', 'fort', 'castle', 'citadel', 'city_gate', 'ruins', 'caravanserai', 'building', 'heritage')
TOMBS = ('mausoleum', 'tomb')
OLD_BUILDINGS = ('ruins', 'mausoleum', 'tomb', 'fort', 'castle', 'caravanserai')
STALIN_YEARS = (1930, 1959)
_YEAR = re.compile(r'(1[0-9]{3}|20[0-9]{2})')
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


def year_of(tags):
    """The year a building dates from, when the map says so ("1952", "1952-05", "~1950"; a century in words gives none)."""
    m = _YEAR.search(str(tags.get('start_date') or tags.get('construction_date') or ''))
    return int(m.group(1)) if m else None


def roof_of(tags, kit, cfg):
    """The roof a kit gives when the map names no shape: masses only (a dome, a bulb on a drum, slopes)."""
    if kit == 'private_house':
        return {'shape': 'gabled', 'height': cfg['private_house_roof_m']}
    if kit == 'stalin':
        return {'shape': 'hipped', 'height': cfg['stalin_roof_m']}
    b = tags.get('building', '')
    if b in TOMBS or tags.get('historic') in TOMBS:
        return {'shape': 'dome', 'height': 0.0}                 # a mausoleum has a dome and no tower, whatever its walls
    if kit == 'religious_generic':
        if tags.get('religion') == 'muslim' or b == 'mosque':
            return {'shape': 'dome_tower', 'height': 0.0}
        if tags.get('religion') == 'christian' or b in ('church', 'cathedral', 'chapel'):
            return {'shape': 'onion', 'height': 0.0}
    return {'shape': 'flat', 'height': 0.0}


def kit_of(tags, area, levels, modern=False, stalin=False, south=False):
    """The style kit (section 8): which family of façade, roof and proportions a building is drawn with."""
    b = tags.get('building') or tags.get('building:part') or 'yes'
    amenity = tags.get('amenity', '')
    year = year_of(tags)
    # the old fabric of the southern towns: what the map marks as historic or dates before 1917, places of worship among it
    if south and (b in OLD_BUILDINGS or tags.get('historic') in OLD or (year is not None and year < 1917)):
        return 'historic_south'
    if b in RELIGIOUS or amenity == 'place_of_worship':
        return 'religious_generic'
    if b in PUBLIC or amenity in ('school', 'kindergarten', 'university', 'hospital', 'townhall', 'theatre', 'library', 'community_centre'):
        return 'public_soviet'
    if b in GLASS and (b != 'commercial' or (levels or 0) >= GLASS_FROM_LEVELS):
        return 'office'
    if b in SHOPS or tags.get('shop'):
        return 'office' if (levels or 0) >= GLASS_FROM_LEVELS else 'shop'
    if b in INDUSTRIAL or tags.get('man_made') == 'works':
        return 'industrial'
    if b in HOUSES or (b in ('yes', 'residential') and area < 200 and (levels is None or levels <= 2)):
        return 'private_house'
    # the centres of the 1930s-50s: dated so by the map anywhere, or low housing blocks in a district known for them
    if b in HOUSING and ((year is not None and STALIN_YEARS[0] <= year <= STALIN_YEARS[1])
                         or (stalin and levels is not None and 2 <= levels <= 4 and area >= 250)):
        return 'stalin'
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

    # a part that says nothing of its use belongs to the building it stands in, and is drawn with that building's kit
    wholes = [b for b in items if not b.get('part')]
    whole_tree = STRtree([Polygon(b['outer']) for b in wholes]) if wholes else None

    def whole_of(poly):
        p = poly.representative_point()
        hits = [wholes[i] for i in whole_tree.query(p, predicate='within')] if whole_tree is not None else []
        return min(hits, key=lambda w: (Polygon(w['outer']).area, w['id'])) if hits else None

    flags = (bool(cfg.get('modern')), bool(cfg.get('stalin')), bool(cfg.get('south')))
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
        kit = ov.get('kit') or kit_of(tags, poly.area, levels, *flags)
        if b.get('part') and 'kit' not in ov and (tags.get('building:part') or 'yes') == 'yes' and not tags.get('building'):
            whole = whole_of(poly)
            if whole is not None:
                wt = whole.get('tags', {})
                wl = number(wt.get('building:levels'), 0.5, 120)
                kit = whole.get('override', {}).get('kit') or kit_of(wt, Polygon(whole['outer']).area, levels if wl is None else wl, *flags)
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
        low = number(tags.get('building:min_level'), 0, 120)
        if b.get('part') and not min_h and low:
            min_h = min(_wall_height(low, kit, cfg), max(0.0, (height or 0.0) - 1.0))      # a bridge between towers, a top storey
        if b.get('part') and (min_h or low):
            # a height that ends below the foot of a raised part is the part's own: it stands on that foot
            foot = min_h if number(tags.get('min_height'), 0, 900) else _wall_height(low, kit, cfg)
            own = number(tags.get('height'), 0.2, 900)
            own = (3.0 if height is None else height) if own is None else own
            if own <= foot:
                min_h, height, source = foot, foot + own, source or 'default'
        roof = roof_of(tags, kit, cfg)
        if tags.get('roof:shape') == 'dome':
            if b.get('part'):
                # a mapped dome is a piece of its own: it fills its outline, and the mapped height is the top of the dome
                rise = number(tags.get('roof:height'), 0.5, 60) or math.sqrt(poly.area / math.pi)
                if h_tag is not None:
                    rise = max(0.5, min(rise, height - min_h - 0.5))
                    height -= rise
                roof = {'shape': 'dome', 'height': round(rise, 2)}
            elif not roof['shape'].startswith('dome'):
                roof = {'shape': 'dome', 'height': 0.0}
        elif tags.get('roof:shape'):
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
    settled = building_parts.settle(out)
    out.sort(key=lambda b: b['id'])
    counts = {'osm': len(raw.buildings), 'overture_added': len(extra), 'overture_dropped': dropped, 'parts': settled,
              'height_source': {s: sum(1 for b in out if b['height_source'] == s and not b.get('body_of')) for s in HEIGHT_SOURCES}}
    return out, counts
