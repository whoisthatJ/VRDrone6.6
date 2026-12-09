"""L0: exact coordinates, the coverage table and one proposal map per location.

    geo/.venv/Scripts/python geo/l0/coverage.py

Reads geo/locations.seed.yaml, the scan files in geo/cache/l0 and the hand-checked matches in PICKS below.
Writes geo/locations.yaml, Docs/locations/COVERAGE.md and Docs/locations/<id>/proposal.png.
Everything it writes is a PROPOSAL for the customer: the Core outlines are placed by a rule, not by a person.
"""
import json
import math
import os
import sys

import numpy as np
import yaml
from PIL import Image, ImageDraw, ImageFont
from shapely.geometry import LineString, Point, Polygon, box

sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..'))
from grgeo import rasters  # noqa: E402
from grgeo.projection import Projection  # noqa: E402

GEO = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
DOCS = os.path.abspath(os.path.join(GEO, '..', 'Docs', 'locations'))
CAR = ('motorway', 'trunk', 'primary', 'secondary', 'tertiary', 'residential', 'unclassified', 'living_street', 'pedestrian')

# Hand-checked matches: landmark (English name in the seed) -> (map id or None, state, note).
# state: found = the name on the map says it is this object; candidate = probably this, a local must confirm; missing = not on the map.
F, C, M = 'found', 'candidate', 'missing'
PICKS = {
    'kz_kyzylorda_centre': {
        'Aitbay mosque': (None, M, 'No mosque of this name, and no mosque building at all, is mapped within 2 km of the centre. The nearest object tagged as a mosque (osm:w1162261946, unnamed, 2.2 km east) is unverified.'),
        'Railway station': ('osm:w452054205', F, 'Building outline, tagged train_station.'),
        'Central Square': (None, M, 'No square is mapped. The city place node stands 150 m from the theatre.'),
        'Syr Darya embankment and bridges': (None, M, 'The river is mapped; no embankment or promenade is.'),
        'Korkyt Ata monument': ('osm:w216733351', F, 'Inside Korkyt Ata park, 1.5 km south-west of the seed point.'),
        'Bekezhanov drama theatre': ('osm:w216733354', C, 'Mapped only as "Regional theatre".'),
        'Regional museum': ('osm:n5707416809', F, 'A point, no building outline linked.'),
        'City park': ('osm:w216750484', F, ''),
    },
    'kz_astana_nurzhol': {
        'Baiterek tower': ('osm:w230401645', F, ''),
        'Khan Shatyr': ('osm:w460703779', F, ''),
        'Ak Orda': ('osm:w166198046', F, ''),
        'Nur-Astana mosque': ('osm:n14318817912', C, 'Mapped under the name of Abu Nasr al-Farabi, where the Nur-Astana mosque is expected. A point, no outline linked.'),
        'Kazakhstan Central Concert Hall': ('osm:w1460537088', F, ''),
        'Two golden towers framing Ak Orda': ('osm:w263617851', C, '"Altyn Orda", 22 floors; only one of the pair matched.'),
        'KazMunayGas building with the arch': ('osm:n14092488634', C, 'A point named KazMunayGas at the west end of the boulevard.'),
        'Northern Lights towers': ('osm:w230358850', F, 'Four outlines (three towers and the base).'),
        'Boulevard fountains and sculptures': ('osm:w258753491', F, 'The singing fountain; other sculptures not matched.'),
    },
    'kz_almaty_centre': {
        'Hotel Kazakhstan': ('osm:n11224254312', F, 'A point; the building outline is to be linked in L1.'),
        'Palace of the Republic': ('osm:w53280121', F, ''),
        'Abay Square and monument': ('osm:w1044463462', F, 'Monument: osm:n2420909713.'),
        'Kok-Tobe cable car': ('osm:w51155893', F, 'Lower station; the line is osm:w24039731.'),
        'Independence Monument, Republic Square': ('osm:w334078355', F, 'Square: osm:w597984193.'),
        'Central State Museum': ('osm:w444574821', F, ''),
        'Kok-Tobe TV tower': ('osm:n12220661357', F, 'A point, 2.4 km from the seed: an island.'),
    },
    'kz_shymkent_centre': {
        'Ordabasy Square and monument': ('osm:w117814930', C, 'An area named "Ordabasy" with no type tag.'),
        'Shymkala citadel complex': ('osm:n6723509585', F, 'A point: "Shymkent old town site".'),
        'Independence Park, Shanyrak monument': ('osm:w1385590235', F, 'Monument "Altyn Shanyrak": osm:w169310317.'),
        'Arbat pedestrian street': ('osm:n1476506563', F, 'A point.'),
        'Al-Farabi Square': ('osm:w132442864', F, ''),
        'Baidibek Bi monument': ('osm:n2619610870', F, '8.4 km from the seed point: beyond the Ring, so an island in the Far zone or a second Core.'),
    },
    'kz_karaganda_centre': {
        "Miners' Palace of Culture": ('osm:n984747882', F, 'A point.'),
        "Miner's Glory monument": ('osm:n739825968', F, ''),
        'Central Park with the lake': ('osm:w71245565', F, ''),
        'Karaganda hotel': ('osm:n2102325399', F, 'A point.'),
        'Independence Stele': ('osm:n738468485', F, ''),
    },
    'kz_aktobe_centre': {
        'Nur Gasyr mosque': ('osm:w1450644503', F, ''),
        'St Nicholas Cathedral': ('osm:w1451577783', F, ''),
        'Shanyrak ensemble, Unity and Accord boulevard': ('osm:w1464071876', F, 'The boulevard; the ensemble itself not matched.'),
        "First President's Park with the fountains": ('osm:w1462090795', F, ''),
    },
    'kz_aktau_seafront': {
        'Melovoy lighthouse on an apartment block': ('osm:w415281226', C, 'A one-floor outline named "Lighthouse", 1.5 km south of the seed. The apartment block under it is not identified.'),
        'Rock Trail and the shore cliffs': ('osm:n9767756717', F, 'A point, 2.7 km from the seed: outside a 1 km Core around the centre.'),
        'Eternal Flame memorial': ('osm:w336805473', F, ''),
        'Yntymak Square, Kurmangazy monument': ('osm:w414848845', F, 'The square; the monument not matched.'),
        'MiG-21 monument': (None, M, 'Not mapped under any name tried.'),
        'Taras Shevchenko monument': ('osm:n4163499839', F, ''),
    },
    'kz_oskemen_strelka': {
        'Strelka: Victory memorial with the stele': ('osm:n528535687', C, 'Only the district point "Strelka"; the memorial is not mapped by name.'),
        'Slavsky embankment': ('osm:n3212991865', C, 'The memorial to Slavsky; the embankment is not mapped by name.'),
        'Republic Square': ('osm:w47859054', F, ''),
        'Zhastar park with the ethnographic village': ('osm:w47859102', C, 'The ethnographic museum; no park named Zhastar found.'),
        'City mosque with the blue dome': ('osm:w221358977', C, 'Khalifa Altay mosque; another mosque (osm:w397388086) is as near.'),
        "Metallurgists' Palace of Culture": (None, M, 'Not mapped under any name tried.'),
    },
    'kz_pavlodar_embankment': {
        'Mashkhur Zhusup mosque': ('osm:w230503203', F, ''),
        'Annunciation Cathedral': ('osm:w44639683', F, '2.5 km from the mosque: one of the two is an island.'),
        'Irtysh embankment: central alley, stairs, fountains': (None, M, 'The river is mapped; the embankment is not named.'),
        'Merchant houses of the old centre': ('osm:w786606129', C, 'The Bagaev house-museum, one of the old houses.'),
        'Obelisk of Glory': ('osm:n3608775783', F, ''),
    },
    'kz_turkistan_azret_sultan': {
        'Mausoleum of Khoja Ahmed Yasawi': ('osm:w117854803', F, ''),
        'Citadel walls': (None, M, 'Not mapped under any name tried.'),
        'Rabia Sultan Begim mausoleum': ('osm:n1326669060', F, 'A point.'),
        'Yesim Khan mausoleum': ('osm:n12805962299', F, 'A point.'),
        'Hilvet underground mosque': ('osm:n936795464', F, 'A point.'),
        'Kultobe settlement site': (None, M, 'Not mapped under any name tried.'),
        'Karavan-Saray complex': ('osm:n10570397858', F, 'A point, 1.4 km east.'),
    },
    'kz_nature_charyn': {
        'Towers and walls of the Valley of Castles': ('osm:w597165208', F, 'The valley as a line, 1.3 km from the seed point.'),
        'Valley-floor trail down to the Charyn river': ('osm:n254028994', C, 'The viewpoint "by the river" at the trail\'s end.'),
    },
    'kz_nature_burabay': {
        'Zhumbaktas rock island': ('osm:n3054462312', F, ''),
        'Okzhetpes cliff': ('osm:n915453717', F, ''),
        'Bolektau viewpoint hill': ('osm:n494779360', F, ''),
    },
    'kz_nature_ile_alatau': {
        'The lake and its dam': ('osm:w230016459', C, 'The lake\'s spillway; the lake outline has no name on the map.'),
        'The peak above the lake': ('osm:n1740533443', F, 'Big Almaty Peak, 4.2 km west of the lake: in the Ring, not in the hero area.'),
    },
}


def font(size):
    for name in ('arial.ttf', 'segoeui.ttf'):
        try:
            return ImageFont.truetype(os.path.join(os.environ.get('WINDIR', 'C:/Windows'), 'Fonts', name), size)
        except OSError:
            pass
    return ImageFont.load_default()


def place_core(points, side, reach):
    """A square of the given side that holds the most (weighted) landmarks; ties go to the one centred on them."""
    best = None
    step = 50
    n = int(reach / step)
    for iy in range(-n, n + 1):
        for ix in range(-n, n + 1):
            cx, cy = ix * step, iy * step
            inside = [(x, y, w) for x, y, w in points if abs(x - cx) <= side / 2 - 40 and abs(y - cy) <= side / 2 - 40]
            score = sum(w for _, _, w in inside)
            if not inside:
                continue
            mx = sum(x * w for x, _, w in inside) / score
            my = sum(y * w for _, y, w in inside) / score
            key = (score, -math.hypot(cx - mx, cy - my))
            if best is None or key > best[0]:
                best = (key, cx, cy)
    return (best[1], best[2]) if best else (0.0, 0.0)


def main():
    seed = yaml.safe_load(open(os.path.join(GEO, 'locations.seed.yaml'), encoding='utf-8'))
    out = {'schema': 1, 'status': 'proposal: exact coordinates from the map, Core outlines placed by rule; waits for the customer',
           'extract': sorted(f for f in os.listdir(os.path.join(GEO, 'cache', 'osm')) if f.endswith('.pbf'))[-1],
           'defaults': seed['defaults'], 'locations': []}
    rows, missing = [], []
    far_marks = {}
    first = os.path.join(GEO, 'cache', 'l0', '_locations_pass1.yaml')
    if os.path.exists(first):
        for l in yaml.safe_load(open(first, encoding='utf-8'))['locations']:
            for e in l['landmarks']:
                if e.get('map_id') and 'lat' in e:
                    far_marks[e['map_id']] = e
    f12, f15, f22 = font(12), font(15), font(22)
    for loc in seed['locations']:
        cid, kind = loc['id'], loc['kind']
        d = json.load(open(os.path.join(GEO, 'cache', 'l0', cid + '.json'), encoding='utf-8'))
        named = {f['id']: f for f in d['named']}
        seed_proj = Projection(d['lat'], d['lon'])
        marks = []
        for lm in loc.get('landmarks') or loc['signature']:
            key = [k for k in PICKS[cid] if k[:36] == lm['en'][:36]]
            if len(key) != 1:
                raise SystemExit('%s: no single match in PICKS for %r' % (cid, lm['en']))
            mid, state, note = PICKS[cid][key[0]]
            f = named.get(mid) if mid else None
            if mid and f is None and mid in far_marks:
                # Beyond this scan's search radius: take the position found in the first pass.
                fx, fy = seed_proj.to_local(far_marks[mid]['lat'], far_marks[mid]['lon'])
                f = {'id': mid, 'x': fx, 'y': fy, 'lat': far_marks[mid]['lat'], 'lon': far_marks[mid]['lon'],
                     'tags': {'name': far_marks[mid].get('map_name', ''), **({'wikidata': far_marks[mid]['wikidata']} if far_marks[mid].get('wikidata') else {})}}
                named[mid] = f
            if mid and f is None:
                raise SystemExit('%s: %s is not in the scan' % (cid, mid))
            marks.append({'lm': lm, 'id': mid, 'state': state, 'note': note, 'x': f['x'] if f else None, 'y': f['y'] if f else None})
            if state != F:
                missing.append((cid, lm['en'], state, note))
        pts = [(m['x'], m['y'], {'A': 3, 'B': 2, 'C': 1}[m['lm']['tier']]) for m in marks if m['id']]
        if kind == 'city':
            ring_r = seed['defaults']['city']['ring_radius_m']
            if cid == 'kz_astana_nurzhol':
                a, b = named['osm:w460703779'], named['osm:w166198046']
                core = LineString([(a['x'], a['y']), (b['x'], b['y'])]).buffer(260, cap_style=2)
            else:
                cx, cy = place_core([p for p in pts if math.hypot(p[0], p[1]) < 2000], 1050.0, 1500)
                core = box(cx - 525, cy - 525, cx + 525, cy + 525)
        else:
            ring_r = 5000
            cx, cy = place_core([p for p in pts if math.hypot(p[0], p[1]) < 3000], 2000.0, 2500)
            core = box(cx - 1000, cy - 1000, cx + 1000, cy + 1000)
        cx, cy = core.centroid.x, core.centroid.y
        ring = Point(cx, cy).buffer(ring_r)
        scanned = Point(0, 0).buffer(d['ring'])
        ring_seen = ring.intersection(scanned).area / ring.area

        nb_core = nb_ring = nb_lv = 0
        for b in d['buildings']:
            g = b['g']
            px, py = sum(p[0] for p in g) / len(g), sum(p[1] for p in g) / len(g)
            if math.hypot(px - cx, py - cy) > ring_r:
                continue
            nb_ring += 1
            nb_lv += bool(b['l'] or b['h'])
            if core.contains(Point(px, py)):
                nb_core += 1
        roads = [r for r in d['roads'] if r['c'].replace('_link', '') in CAR and math.hypot(r['g'][0][0] - cx, r['g'][0][1] - cy) <= ring_r]
        named_r = sum(1 for r in roads if r['n'])
        lanes_r = sum(1 for r in roads if r['lanes'] or r['width'])
        street_names = len({r['n'] for r in roads if r['n']})

        centre_lat, centre_lon = seed_proj.to_latlon(cx, cy)
        entry = {'id': cid, 'kind': kind, 'name': loc['name'],
                 'centre': {'lat': round(centre_lat, 6), 'lon': round(centre_lon, 6), 'approx': False, 'from': 'centroid of the proposed Core'},
                 'core': {'area_km2': round(core.area / 1e6, 3), 'outline': [[round(v, 6) for v in seed_proj.to_latlon(x, y)] for x, y in list(core.exterior.coords)[:-1]]},
                 'ring_radius_m': ring_r, 'landmarks': []}
        for i, m in enumerate(marks):
            lm = dict(m['lm'])
            e = {'ru': lm['ru'], 'en': lm['en'], 'tier': lm['tier'], 'rights': lm.get('rights', 'unknown'), 'match': m['state'], 'map_id': m['id']}
            if m['id']:
                f = named[m['id']]
                dist = math.hypot(m['x'] - cx, m['y'] - cy)
                e.update({'lat': round(f['lat'], 7), 'lon': round(f['lon'], 7), 'map_name': f['tags'].get('name', ''),
                          'zone': 'core' if core.contains(Point(m['x'], m['y'])) else ('island' if dist <= ring_r else 'beyond the Ring')})
                if f['tags'].get('wikidata'):
                    e['wikidata'] = f['tags']['wikidata']
            if m['note']:
                e['note'] = m['note']
            entry['landmarks'].append(e)
        out['locations'].append(entry)
        in_core = sum(1 for e in entry['landmarks'] if e.get('zone') == 'core')
        rows.append((cid, kind, core.area / 1e6, nb_core, nb_ring, nb_lv, len(roads), named_r, lanes_r, street_names, d['trees'], ring_seen,
                     len(marks), sum(1 for m in marks if m['state'] == F), sum(1 for m in marks if m['state'] == C), in_core))

        # ---- the proposal map ----
        half = ring_r + 500 if kind == 'city' else 5500
        size = 1200
        s = size / (2 * half)

        def px(x, y):
            return ((x - cx + half) * s, (cy + half - y) * s)

        im = Image.new('RGB', (size, size), (236, 238, 230))
        if kind == 'nature':
            try:
                key = {'kz_nature_charyn': 'charyn', 'kz_nature_burabay': 'burabay', 'kz_nature_ile_alatau': 'ile_alatau_bao'}[cid]
                z, tr, _, _ = rasters.dem('%s_%d' % (key, 10000), rasters.bounds_around(d['lat'], d['lon'], 10000))
                z = np.where(z <= 0, np.nan, z.astype('float64'))
                gy, gx = np.gradient(np.nan_to_num(z, nan=float(np.nanmean(z))), 30.0, 22.0)
                shade = np.clip(0.55 + (gx - gy) * 0.35, 0.15, 1.0)
                yy, xx = np.mgrid[0:size, 0:size]
                ex, ny = (xx / s) - half + cx, half + cy - (yy / s)
                lat = d['lat'] + ny / 111320.0
                lon = d['lon'] + ex / (111320.0 * math.cos(math.radians(d['lat'])))
                col = np.clip(((lon - tr.c) / tr.a).astype(int), 0, z.shape[1] - 1)
                row = np.clip(((lat - tr.f) / tr.e).astype(int), 0, z.shape[0] - 1)
                sh = shade[row, col]
                im = Image.fromarray(np.stack([sh * 214, sh * 208, sh * 190], -1).astype('uint8'))
            except Exception as ex_:  # the picture is still useful without relief
                print(cid, 'relief skipped:', ex_)
        dr = ImageDraw.Draw(im)
        for b in d['buildings']:
            if len(b['g']) >= 3:
                dr.polygon([px(*p) for p in b['g']], fill=(150, 140, 132))
        for r in d['roads']:
            c = r['c'].replace('_link', '')
            if c in ('trunk', 'primary', 'secondary', 'motorway'):
                dr.line([px(*p) for p in r['g']], fill=(214, 150, 60), width=3)
            elif c in CAR:
                dr.line([px(*p) for p in r['g']], fill=(120, 120, 124), width=1)
            elif c.startswith('rail'):
                dr.line([px(*p) for p in r['g']], fill=(60, 60, 60), width=1)
            elif kind == 'nature':
                dr.line([px(*p) for p in r['g']], fill=(150, 90, 50), width=1)
        dr.ellipse([px(cx - ring_r, cy + ring_r), px(cx + ring_r, cy - ring_r)], outline=(40, 90, 200), width=3)
        dr.ellipse([px(-d['ring'], d['ring']), px(d['ring'], -d['ring'])], outline=(150, 150, 150), width=1)
        dr.polygon([px(*p) for p in core.exterior.coords], outline=(220, 30, 30), width=4)
        y0 = 46
        dr.rectangle([0, 0, size, 38], fill=(255, 255, 255))
        dr.text((10, 6), '%s: proposal. Red = Core %.2f km² (%s), blue = Ring %.1f km. North is up.' % (
            loc['name']['en'], core.area / 1e6, 'hero area' if kind == 'nature' else 'full detail', ring_r / 1000), fill=(0, 0, 0), font=f22)
        for i, m in enumerate(marks):
            label = '%d %s [%s]%s' % (i + 1, m['lm']['en'], m['lm']['tier'], '' if m['state'] == F else ' (%s)' % ('to confirm' if m['state'] == C else 'NOT ON THE MAP'))
            w = dr.textlength(label, font=f15)
            dr.rectangle([8, y0 - 2, 16 + w, y0 + 18], fill=(255, 255, 255))
            dr.text((12, y0), label, fill=(0, 0, 0) if m['state'] == F else ((150, 90, 0) if m['state'] == C else (190, 0, 0)), font=f15)
            y0 += 21
            if m['id']:
                qx, qy = px(m['x'], m['y'])
                colr = (220, 30, 30) if m['state'] == F else (230, 150, 0)
                dr.ellipse([qx - 9, qy - 9, qx + 9, qy + 9], fill=colr, outline=(255, 255, 255), width=2)
                dr.text((qx - (4 if i < 9 else 7), qy - 7), str(i + 1), fill=(255, 255, 255), font=f12)
        bar = 1000 * s
        dr.rectangle([size - 30 - bar, size - 26, size - 30, size - 20], fill=(0, 0, 0))
        dr.text((size - 30 - bar, size - 46), '1 km', fill=(0, 0, 0), font=f15)
        dr.text((10, size - 24), 'Map data © OpenStreetMap contributors (ODbL)' + ('; relief: Copernicus DEM GLO-30' if kind == 'nature' else ''), fill=(0, 0, 0), font=f12)
        os.makedirs(os.path.join(DOCS, cid), exist_ok=True)
        im.save(os.path.join(DOCS, cid, 'proposal.png'), optimize=True)
        print(cid, 'core %.2f km2 at (%.0f, %.0f) m from the seed; buildings %d / %d' % (core.area / 1e6, cx, cy, nb_core, nb_ring))

    out['not_found'] = [{'location': c, 'landmark': n, 'state': s_, 'note': t} for c, n, s_, t in missing]
    alt_path = os.path.join(GEO, 'cache', 'l0', '_alternates.json')
    alts = json.load(open(alt_path, encoding='utf-8')) if os.path.exists(alt_path) else []
    out['alternates'] = {'cities': [{'ru': a['ru'], 'map_name': a['name'], 'centre': {'lat': a['lat'], 'lon': a['lon'], 'approx': False, 'from': "the map's city point"}} for a in alts],
                         'nature': seed['alternates']['nature']}
    with open(os.path.join(GEO, 'locations.yaml'), 'w', encoding='utf-8', newline='\n') as fh:
        fh.write('# Written by geo/l0/coverage.py from geo/locations.seed.yaml and the map extract. Do not edit by hand:\n'
                 '# change the seed file or the PICKS table and run the script again.\n')
        yaml.safe_dump(out, fh, allow_unicode=True, sort_keys=False, width=160)

    L = ['# Coverage of the open map at the 13 proposed locations (L0)', '',
         'Written by `geo/l0/coverage.py`. Source: the Geofabrik extract of OpenStreetMap for Kazakhstan named in `geo/sources.lock.json`.',
         'Counted inside the proposed Core (red on each proposal map) and the Ring around its centre.', '',
         '| Location | Core, km² | Buildings in the Core | Buildings in the Ring | With floors or height | Streets (segments) | Named | With lanes or width | Street names | Mapped trees | Landmarks: named / on the map / to confirm / in the Core |',
         '|---|---|---|---|---|---|---|---|---|---|---|']
    for (cid, kind, area, nbc, nbr, nlv, nr, nn, nl, sn, trees, seen, nm, nf, nc, inc) in rows:
        L.append('| [%s](%s/proposal.png)%s | %.2f | %d | %d | %s | %d | %s | %s | %d | %d | %d / %d / %d / %d |' % (
            cid, cid, '' if seen > 0.97 else ' ¹', area, nbc, nbr, ('%d%%' % round(100 * nlv / nbr)) if nbr else '-', nr,
            ('%d%%' % round(100 * nn / nr)) if nr else '-', ('%d%%' % round(100 * nl / nr)) if nr else '-', sn, trees, nm, nf, nc, inc))
    L += ['', '¹ The proposed Core moved away from the seed point, so part of its Ring lies outside the area that was scanned (3 km around the seed for cities, 5 km for nature): the Ring counts are low. L1 scans again around the confirmed centre.', '',
          '## Alternate cities', '', 'Centre = the map\'s own city point. Core = the 1 × 1 km square around it; Ring = 2.5 km.', '',
          '| City | People (map) | Buildings in the central 1 km² | Buildings in the Ring | With floors or height | Streets | Named | With lanes or width | Mapped trees |', '|---|---|---|---|---|---|---|---|---|']
    for a in alts:
        L.append('| %s (%s) | %s | %d | %d | %d%% | %d | %d%% | %d%% | %d |' % (a['ru'], a['name'], a['population'], a['b_core'], a['b_ring'],
                 round(100 * a['b_levels'] / max(1, a['b_ring'])), a['roads'], round(100 * a['roads_named'] / max(1, a['roads'])),
                 round(100 * a['roads_lanes'] / max(1, a['roads'])), a['trees']))
    L += ['', 'Alternate natural sites were not measured: the seed list gives them no coordinates.', '',
          '## Landmarks not found, or to be confirmed by someone who knows the place', '', '| Location | Landmark | State | What the map has |', '|---|---|---|---|']
    for c, n, s_, t in missing:
        L.append('| %s | %s | %s | %s |' % (c, n, 'to confirm' if s_ == C else '**not on the map**', t))
    open(os.path.join(DOCS, 'COVERAGE.md'), 'w', encoding='utf-8', newline='\n').write('\n'.join(L) + '\n')


if __name__ == '__main__':
    main()
