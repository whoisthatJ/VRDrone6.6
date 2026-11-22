import glob, math, re, sys
folder = sys.argv[1]
humans = None
rows = []
for f in glob.glob(folder + '/*.log'):
    for line in open(f, encoding='utf-8', errors='ignore'):
        m = re.search(r'contact me=(\d+) other=(\d+) at=([\d.]+) mine=([-\d.,]+) theirs=([-\d.,]+)', line)
        if m:
            rows.append(dict(file=f, me=int(m[1]), other=int(m[2]), at=float(m[3]),
                             mine=[float(x) for x in m[4].split(',')], theirs=[float(x) for x in m[5].split(',')]))
players = sorted({r['me'] for r in rows})
print('contacts logged:', len(rows), 'by players', players)
dist = lambda a, b: math.sqrt(sum((x - y) ** 2 for x, y in zip(a, b)))
used = set()
errors, lonely, pairs = [], 0, 0
for i, a in enumerate(rows):
    if a['other'] not in players:
        continue                      # the other ball is the computer's: only one PC keeps a log of it
    if i in used:
        continue
    best = None
    for j, b in enumerate(rows):
        if j in used or j == i or b['me'] != a['other'] or b['other'] != a['me']:
            continue
        if abs(b['at'] - a['at']) < 0.15 and (best is None or abs(b['at'] - a['at']) < abs(rows[best]['at'] - a['at'])):
            best = j
    if best is None:
        lonely += 1
        continue
    used.add(i); used.add(best)
    b = rows[best]
    pairs += 1
    errors.append((max(dist(a['mine'], b['theirs']), dist(a['theirs'], b['mine'])), abs(a['at'] - b['at'])))
print('contacts between two people:', pairs, 'felt by both;', lonely, 'felt by one only')
if errors:
    e = sorted(x[0] for x in errors)
    print('disagreement 0.2 s after: median %.3f m, 90%% %.3f m, worst %.3f m; within 10 cm: %d of %d' % (
        e[len(e) // 2], e[int(len(e) * 0.9) - 1 if len(e) > 1 else 0], e[-1], sum(1 for x in e if x <= 0.10), len(e)))
    print('the two PCs timed the contact apart by: median %.0f ms, worst %.0f ms' % (
        sorted(x[1] for x in errors)[len(errors) // 2] * 1000, max(x[1] for x in errors) * 1000))
