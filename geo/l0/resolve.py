"""L0, step 5: find every seed place by name in the scanned map data.

Reads geo/cache/l0/<id>.json (scan.py) and geo/locations.seed.yaml; writes geo/cache/l0/_resolved.json with, for every
search name and landmark, the best candidates (map id, coordinates, tags, distance from the seed centre).
Nothing is decided here: locations.yaml is written by hand-reviewed choices in build_locations.py.

    geo/.venv/Scripts/python geo/l0/resolve.py [id]
"""
import json
import math
import os
import re
import sys

import yaml

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
NAME_KEYS = ('name', 'name:ru', 'name:kk', 'name:en', 'alt_name', 'old_name', 'official_name', 'short_name', 'loc_name')
STOP = {'имени', 'им', 'the', 'and', 'of', 'with', 'на', 'и', 'с', 'у', 'в', 'из', 'for', 'at', 'in', 'to', 'мкр', 'ул', 'city'}
STRONG = ('tourism', 'historic', 'amenity', 'building', 'man_made', 'leisure', 'place', 'natural', 'aerialway', 'railway')


def norm(s):
    s = s.lower().replace('ё', 'е')
    s = re.sub(r'\([^)]*\)', ' ', s)
    return re.sub(r'[^0-9a-zа-яәғқңөұүһі]+', ' ', s).strip()


def stems(s):
    return [w[:5] for w in norm(s).split() if w not in STOP and len(w) > 1]


def score(query, feature):
    q = stems(query)
    if not q:
        return 0
    best = 0
    for k in NAME_KEYS:
        v = feature['tags'].get(k)
        if not v:
            continue
        have = stems(v)
        hit = sum(1 for w in q if any(h.startswith(w) or w.startswith(h) for h in have))
        if hit == len(q):
            # every word of the query is in the name; shorter names are closer matches
            best = max(best, 100 - min(40, 6 * max(0, len(have) - len(q))))
        elif len(q) >= 2 and hit >= len(q) - 1 and hit >= 2:
            best = max(best, 50)
    if best and any(k in feature['tags'] for k in STRONG):
        best += 5
    return best


def main():
    only = sys.argv[1] if len(sys.argv) > 1 else None
    seed = yaml.safe_load(open(os.path.join(ROOT, 'locations.seed.yaml'), encoding='utf-8'))
    out = {}
    for loc in seed['locations']:
        if only and loc['id'] != only:
            continue
        data = json.load(open(os.path.join(ROOT, 'cache', 'l0', loc['id'] + '.json'), encoding='utf-8'))
        queries = []
        for f in loc.get('find', []):
            queries.append(('find', f, f))
        for lm in loc.get('landmarks', []) + loc.get('signature', []):
            for part in re.split(r'[:,]', lm['ru']):
                if len(stems(part)) >= 1:
                    queries.append(('landmark', lm['en'], part))
            queries.append(('landmark', lm['en'], lm['en']))
        res = []
        print('==', loc['id'])
        for kind, label, q in queries:
            cands = []
            for f in data['named']:
                s = score(q, f)
                if s >= 50:
                    d = math.hypot(f['x'], f['y'])
                    cands.append((s - d / 1000.0, s, d, f))
            cands.sort(key=lambda c: -c[0])
            top = [{'id': f['id'], 'score': s, 'dist_m': round(d), 'lat': round(f['lat'], 6), 'lon': round(f['lon'], 6),
                    'x': f['x'], 'y': f['y'], 'tags': f['tags']} for _, s, d, f in cands[:4]]
            res.append({'kind': kind, 'label': label, 'query': q, 'candidates': top})
            line = '; '.join('%s %s "%s" %dm [%s]' % (t['id'], t['score'], t['tags'].get('name', t['tags'].get('name:ru', '?'))[:38], t['dist_m'],
                                                    ','.join('%s=%s' % (k, t['tags'][k]) for k in STRONG if k in t['tags'])[:40]) for t in top[:3])
            print('  %-8s %-34s -> %s' % (kind, q[:34], line or 'NOT FOUND'))
        out[loc['id']] = res
    json.dump(out, open(os.path.join(ROOT, 'cache', 'l0', '_resolved' + ('_' + only if only else '') + '.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=1)


if __name__ == '__main__':
    main()
