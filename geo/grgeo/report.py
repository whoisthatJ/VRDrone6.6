"""`grgeo report`: Docs/locations/<id>/report.md and preview.png, written from the built geodatabase alone."""
import gzip
import json
import os

from PIL import Image, ImageDraw

from . import config, nature

HEIGHT_COLOUR = {'override': (140, 60, 170), 'osm_height': (30, 130, 60), 'osm_levels': (90, 170, 80), 'overture_height': (40, 110, 200),
                 'overture_floors': (90, 150, 220), 'neighbours': (235, 160, 40), 'default': (205, 70, 60)}
WIDTH_COLOUR = {'width': (40, 40, 40), 'lanes': (110, 110, 110), 'class': (175, 175, 175)}
HEIGHT_TEXT = {'override': 'set by an override', 'osm_height': 'height on the map', 'osm_levels': 'floors on the map', 'overture_height': 'height from Overture',
               'overture_floors': 'floors from Overture', 'neighbours': 'median of neighbours of the same kind', 'default': 'default of its kind'}
WIDTH_TEXT = {'width': 'on the map', 'lanes': 'from the lane count', 'class': 'default of its class'}
WALK = ('footway', 'path', 'steps', 'cycleway')


def cells(out_dir):
    out = {}
    folder = os.path.join(out_dir, 'cells')
    for n in sorted(os.listdir(folder)) if os.path.isdir(folder) else []:
        if not n.endswith('.json.gz'):
            continue
        with gzip.open(os.path.join(folder, n)) as f:
            for kind, items in json.loads(f.read().decode('utf-8')).items():
                out.setdefault(kind, []).extend(items)
    return out


def _share(n, total):
    return '%d (%.0f%%)' % (n, 100.0 * n / total) if total else '0'


def preview(m, c, path, size=1600):
    half = float(m['zones']['ring_radius_m'])
    core = m['zones']['core']
    if m['kind'] != 'test':
        half = min(half, max(max(abs(x), abs(y)) for x, y in core) + 450.0)        # the Core and its surroundings, large enough to read
    px = lambda x, y: ((x + half) * size / (2 * half), (half - y) * size / (2 * half))
    im = Image.new('RGB', (size, size), (244, 243, 238))
    dr = ImageDraw.Draw(im)
    for a in c.get('areas', []):
        if a['kind'] in ('park', 'wood', 'grass', 'pitch', 'cemetery'):
            dr.polygon([px(*p) for p in a['outer']], fill=(214, 232, 205))
        elif a['kind'] in ('square', 'parking'):
            dr.polygon([px(*p) for p in a['outer']], fill=(228, 226, 220))
    for w in c.get('water', []):
        if 'outer' in w:
            dr.polygon([px(*p) for p in w['outer']], fill=(170, 205, 235))
        else:
            dr.line([px(*p) for p in w['path']], fill=(170, 205, 235), width=max(1, int(w['width'] * size / (2 * half))))
    for r in c.get('roads', []):
        dr.line([px(p[0], p[1]) for p in r['centre']], fill=WIDTH_COLOUR[r['width_source']], width=max(1, int(r['width'] * size / (2 * half))))
    for b in c.get('buildings', []):
        if not b['part'] and len(b['outer']) >= 3:
            dr.polygon([px(*p) for p in b['outer']], fill=HEIGHT_COLOUR[b['height_source']])
    for t in c.get('trees', []):
        dr.point(px(t['x'], t['z']), fill=(20, 110, 40) if t['source'] != 'look' else (120, 160, 120))
    dr.line([px(*p) for p in core + core[:1]], fill=(0, 0, 0), width=2)
    y = 8
    dr.rectangle((6, 4, 330, 30 + 15 * (len(HEIGHT_COLOUR) + len(WIDTH_COLOUR) + 1)), fill=(255, 255, 255), outline=(120, 120, 120))
    dr.text((12, y), '%s: where each number came from. Black line = Core.' % m['id'], fill=(0, 0, 0))
    for k, col in HEIGHT_COLOUR.items():
        y += 15
        dr.rectangle((12, y + 2, 24, y + 12), fill=col)
        dr.text((30, y), 'building height: ' + HEIGHT_TEXT[k], fill=(0, 0, 0))
    for k, col in WIDTH_COLOUR.items():
        y += 15
        dr.rectangle((12, y + 5, 24, y + 9), fill=col)
        dr.text((30, y), 'street width: ' + WIDTH_TEXT[k], fill=(0, 0, 0))
    im.save(path, optimize=True)


def write(loc, out_dir, docs_dir=None):
    with open(os.path.join(out_dir, 'manifest.json'), encoding='utf-8') as f:
        m = json.load(f)
    with open(os.path.join(out_dir, 'stats.json'), encoding='utf-8') as f:
        s = json.load(f)
    c = cells(out_dir)
    folder = os.path.join(docs_dir or os.path.join(config.ROOT, 'Docs', 'locations'), loc.id)
    os.makedirs(folder, exist_ok=True)
    preview(m, c, os.path.join(folder, 'preview.png'))
    n, b, r, t, te = s['counts'], s['buildings'], s['roads'], s['trees'], s['terrain']
    roads = c.get('roads', [])
    L = ['# %s: data report' % loc.id, '',
         'Written by `grgeo report` from the built geodatabase. Do not edit: rebuild and report again.', '',
         '- Origin: %.6f N, %.6f E, ground %.1f m above sea level' % (m['origin']['lat'], m['origin']['lon'], m['origin']['alt_msl']),
         '- Core: %.3f km². Ring: %.1f km radius. Far view: %.0f km.' % (m['zones']['core_area_m2'] / 1e6, m['zones']['ring_radius_m'] / 1000.0, m['zones']['far_radius_m'] / 1000.0),
         '- Content hash: `%s`' % m['content_hash'], '', '![preview](preview.png)', '',
         '## Counts', '', '| | In the Ring | Of them in the Core |', '|---|---|---|',
         '| Buildings | %d | %d |' % (n['buildings'], n['buildings_in_core']),
         '| Streets and paths (map ways) | %d, %.1f km | |' % (n['roads'], r['length_km']),
         '| Trees | %d | |' % n['trees'],
         '| Points (lamps, stops, towers, monuments) | %d | |' % n['points'],
         '| Lines (power, rail, tram, fences) | %d | |' % n['lines'],
         '| Water bodies | %d | |' % n['water'],
         '| Labels | %d | |' % n['labels'], '',
         '## Buildings: where the height comes from', '', '| Source | In the Ring | In the Core |', '|---|---|---|']
    for k in HEIGHT_TEXT:
        L.append('| %s | %s | %s |' % (HEIGHT_TEXT[k][0].upper() + HEIGHT_TEXT[k][1:], _share(b['height_source'][k], n['buildings']), _share(b['height_source_in_core'][k], n['buildings_in_core'])))
    d = b['overture_dropped']
    L += ['', '- From the map: %d outlines. Added from Overture (not on the map): %d.' % (b['osm'], b['overture_added']),
          '- Overture outlines not used: %d already on the map, %d from a dataset that is not accepted, %d under the area limit, %d too thin.' % (
              d['in_osm'], d['not_accepted_dataset'], d['too_small'], d['too_thin']),
          '- By kit: ' + ', '.join('%s %d' % (k, v) for k, v in sorted(b['kits'].items(), key=lambda kv: (-kv[1], kv[0]))) + '.', '',
          '## Streets', '']
    car = [x for x in roads if x['class'] not in WALK]
    L += ['- Width taken from: a mapped width %s; the lane count %s; the default of the class %s.' % tuple(_share(r['width_source'][k], n['roads']) for k in ('width', 'lanes', 'class')),
          '- Named: %s of %d ways. With a Kazakh name tag: %d. With a Russian name tag: %d. Unnamed carriageways: %d.' % (
              _share(r['named'], n['roads']), n['roads'], s['names']['streets_kk'], s['names']['streets_ru'], sum(1 for x in car if not x['name'])),
          '- Bridges: %d. Tunnels: %d. Carriageway: %.2f km². Medians: %.0f m².' % (r['bridges'], r['tunnels'], r['carriageway_m2'] / 1e6, r['median_m2']),
          '- Steepest stretch of a carriageway: %.1f%%; of a path or steps: %.1f%%. Carriageways with a stretch over 15%%: %d.'
          % (te.get('steepest_road_pct', 0.0), te.get('steepest_path_pct', 0.0), te.get('roads_over_15_pct', 0))]
    raised = sorted(te.get('bridges_raised', []), key=lambda b: (-b['raised_m'], b['id']))
    if len(raised) > 6:
        L.append('- %d bridges were raised to clear what passes under them; the six raised most:' % len(raised))
    for br in raised[:6]:
        L.append('- Bridge `%s` raised by %.1f m to clear what passes under it; its approaches climb over %.0f m.' % (br['id'], br['raised_m'], br['ramp_m']))
    share = t.get('canopy_share_over_min')
    L += ['', '## Ground', '',
          '- Built-up share of the Ring: %.1f%%. Open ground (25 m from any building): %.1f%%. Estimated from the low percentile (no open ground within 150 m): %.1f%%.' % (
              100 * te['built_share'], 100 * te['open_share'], 100 * te['fallback_share']),
          '- Share with real relief (smoothed over 30 m, not 80 m): %.1f%%. Mean height removed under buildings: %.1f m.' % (100 * te['relief_share'], te['roofs_removed_mean_m']),
          '']
    if te.get('nature'):
        w = te['nature']
        L += ['- Added detail: the finished ground lies %.2f m (RMS) from the elevation model over the Core at the model\'s own 30 m spacing (limit %.1f m; %.2f m before the detail; the worst of %d cells %.1f m).' % (
                  w['rms_m'], nature.TOLERANCE_M, w['rms_before_detail_m'], w['samples'], w['worst_m']),
              '- Loose rocks: %d. Rock towers placed by rule: %d. Bushes: %d.' % (w['boulders'], w['towers'], sum(1 for x in c.get('trees', []) if x.get('species') == 'bush')), '']
    L += ['## Trees', '',
          '- On the map: %d single trees and %d along mapped rows. Detected in the canopy-height map: %d. Stand-ins where the canopy map is empty: %d.' % (
              t['map'], t['map_row'], t['canopy'], t['look']),
          '- Canopy map: %s.' % ('none for this place' if share is None else '%.1f%% of the area is 3 m or taller' % (100 * share)), '']
    if loc.landmarks:
        L += ['## Landmarks', '', '| Landmark | On the map | In the geodatabase |', '|---|---|---|']
        by_id = {x['id']: x for x in c.get('buildings', [])}
        for lm in loc.landmarks:
            got = by_id.get(lm.get('map_id') or '')
            where = 'building, %.1f m (%s)' % (got['height'], HEIGHT_TEXT[got['height_source']]) if got else ('not a building outline' if lm.get('map_id') else 'no')
            L.append('| %s | %s%s | %s |' % (lm.get('en', ''), lm.get('match', ''), ' `%s`' % lm['map_id'] if lm.get('map_id') else '', where))
        L.append('')
    L += ['## Skipped or changed', '']
    if s['skipped']:
        L += ['%d items. Each is listed with its id and the reason.' % len(s['skipped']), '']
        L += ['- `%s`: %s' % (k['id'], k['reason']) for k in s['skipped'][:200]]
        if len(s['skipped']) > 200:
            L.append('- and %d more, in `stats.json` of the geodatabase' % (len(s['skipped']) - 200))
    else:
        L.append('Nothing was skipped.')
    wide = s.get('water_from_landcover') or {}
    if wide.get('added'):
        L += ['', '%d wide water bodies (%.2f km²) were outlined from the land cover because the map has no closed outline for them%s; %d river lines were cut to what lies outside them.' % (
            wide['added'], wide['area_m2'] / 1e6, ', %d of them a sea followed out to the far radius' % wide['sea'] if wide.get('sea') else '', wide['lines_cut'])]
    if wide.get('bluffs_m2'):
        L += ['', 'Bluffs by the sea were steepened over %.1f ha: the 30 m elevation model smears a cliff into a slope. Foot and top keep their heights.' % (wide['bluffs_m2'] / 1e4)]
    if s.get('water_outlines_not_read'):
        L += ['', '%d water outlines are made of open pieces that leave the Ring and were not read as outlines; that water is drawn from the land cover instead: %s.' % (
            len(s['water_outlines_not_read']), ', '.join('`%s`' % x for x in s['water_outlines_not_read'][:20]))]
    L += ['', 'Overrides: %d. Overrides that match nothing: %d.' % (s['overrides'], len(s['override_orphans'])), '', '## Data dates', '']
    if m['sources']:
        L += ['| Source | Licence | Downloaded | Data as of |', '|---|---|---|---|']
        for src in m['sources']:
            f = src['files'][0]
            L.append('| %s | %s | %s | %s |' % (src['name'], src['licence'], f.get('fetched', ''), f.get('data_timestamp') or f.get('release') or ''))
    else:
        L.append('A test fixture: no downloaded sources.')
    L.append('')
    path = os.path.join(folder, 'report.md')
    with open(path, 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(L))
    return path
