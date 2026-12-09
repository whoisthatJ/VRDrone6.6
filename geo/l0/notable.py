"""L0 helper: list the notable named features near a candidate, for choosing landmarks by eye.

    geo/.venv/Scripts/python geo/l0/notable.py <id> [radius_m] [text filter]
"""
import json
import math
import os
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))


def kind(t):
    if t.get('amenity') == 'place_of_worship':
        return 'worship:' + t.get('religion', '?')
    for k, vals in (('tourism', ('attraction', 'museum', 'viewpoint', 'artwork', 'theme_park', 'gallery')),
                    ('historic', None), ('amenity', ('theatre', 'townhall', 'arts_centre', 'cinema', 'fountain', 'university', 'library', 'community_centre', 'marketplace')),
                    ('man_made', ('tower', 'lighthouse', 'obelisk', 'bridge', 'chimney', 'water_tower')), ('railway', ('station',)),
                    ('leisure', ('park', 'stadium', 'garden')), ('place', ('square', 'island')), ('aerialway', None),
                    ('natural', ('peak', 'cliff', 'water', 'rock', 'bay', 'cape', 'beach', 'valley', 'ridge', 'glacier', 'stone')),
                    ('building', ('cathedral', 'mosque', 'church', 'train_station', 'government', 'civic', 'public', 'theatre', 'museum', 'hotel', 'stadium')),
                    ('highway', ('pedestrian',)), ('waterway', ('dam', 'river'))):
        v = t.get(k)
        if v and (vals is None or v in vals):
            return k + ':' + v
    return None


def main():
    cid = sys.argv[1]
    radius = float(sys.argv[2]) if len(sys.argv) > 2 else 3000
    flt = sys.argv[3].lower() if len(sys.argv) > 3 else None
    data = json.load(open(os.path.join(ROOT, 'cache', 'l0', cid + '.json'), encoding='utf-8'))
    rows = []
    for f in data['named']:
        t = f['tags']
        d = math.hypot(f['x'], f['y'])
        names = ' | '.join(dict.fromkeys(t[k] for k in ('name', 'name:ru', 'name:kk', 'name:en', 'old_name', 'alt_name') if k in t))
        if flt:
            if flt not in names.lower():
                continue
        else:
            if d > radius or kind(t) is None:
                continue
        extra = ' '.join('%s=%s' % (k, t[k]) for k in ('start_date', 'height', 'building:levels', 'wikidata') if k in t)
        rows.append((kind(t) or '-', d, '%-22s %5dm (%6.0f,%6.0f) %-16s %s  %s' % (kind(t) or '-', d, f['x'], f['y'], f['id'], names[:110], extra)))
    rows.sort(key=lambda r: (r[0].split(':')[0], r[1]))
    seen = set()
    for _, _, line in rows:
        key = line[40:]
        if key in seen:
            continue
        seen.add(key)
        print(line)


if __name__ == '__main__':
    main()
