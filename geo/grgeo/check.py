"""`grgeo check`: is this geodatabase whole, lawful to ship and the one the manifest says it is?"""
import json
import os

from . import config, export, lock, nature

# what every real location is built from (the canopy map has no tile in some places, so it is not in this list)
REQUIRED_SOURCES = ('osm', 'copernicus-dem-30m', 'esa-worldcover', 'overture')
MANIFEST_KEYS = ('schema', 'id', 'origin', 'zones', 'sources', 'content_hash', 'cells', 'rasters', 'cell_m')


def check(loc, out_dir, lock_path=None):
    """Returns the problems as text; an empty list means the check passed."""
    problems = []
    mpath = os.path.join(out_dir, 'manifest.json')
    if not os.path.exists(mpath):
        return ['not built: %s is missing' % mpath]
    with open(mpath, encoding='utf-8') as f:
        m = json.load(f)
    for k in MANIFEST_KEYS:
        if k not in m:
            problems.append('the manifest has no %r' % k)
    if m.get('schema') != export.SCHEMA:
        problems.append('schema %r, expected %d' % (m.get('schema'), export.SCHEMA))
    if m.get('id') != loc.id:
        problems.append('the manifest is for %r' % m.get('id'))
    area = (m.get('zones') or {}).get('core_area_m2', 0.0)
    if loc.kind == 'city' and area < config.CORE_MIN_M2 - 0.5:
        problems.append('the Core is %.3f km², smaller than the 1.00 km² the TZ requires' % (area / 1e6))
    if export.content_hash(out_dir) != m.get('content_hash'):
        problems.append('the files do not match the content hash in the manifest (edited by hand, or half-written)')
    for cx, cz in m.get('cells', []):
        if not os.path.exists(os.path.join(out_dir, 'cells', '%d_%d.json.gz' % (cx, cz))):
            problems.append('cell %d_%d is listed but missing' % (cx, cz))
    for name, r in (m.get('rasters') or {}).items():
        if not os.path.exists(os.path.join(out_dir, r['file'])):
            problems.append('raster %s is listed but missing' % name)
    spath = os.path.join(out_dir, 'stats.json')
    if os.path.exists(spath):
        with open(spath, encoding='utf-8') as f:
            stats = json.load(f)
        for o in stats.get('override_orphans', []):
            problems.append('an override matches nothing: %s %s (%s)' % (o.get('kind'), o.get('id') or o.get('at'), o.get('reason')))
        problems += stats.get('landmark_problems', [])
        wild = stats.get('terrain', {}).get('nature')
        if wild and wild['rms_m'] > nature.TOLERANCE_M:
            problems.append('the ground lies %.2f m (RMS) from the elevation model, over the %.1f m limit' % (wild['rms_m'], nature.TOLERANCE_M))
    else:
        problems.append('stats.json is missing')
    if loc.kind != 'test':
        if not m.get('sources'):
            problems.append('the manifest names no sources')
        # a build from a fetch that stopped half-way has all its files and a right hash, and is still not the location
        have = {s['id'] for s in m.get('sources', []) if s.get('files')}
        for need in REQUIRED_SOURCES:
            if need not in have:
                problems.append('built without %s: fetch the location again, then build' % need)
        locked = {f['path']: f['sha256'] for s in lock.read(lock_path)['sources'] for f in s.get('files', [])}
        for s in m.get('sources', []):
            for f in s['files']:
                if f['path'] not in locked:
                    problems.append('built from a file the lock file does not list: %s' % f['path'])
                elif locked[f['path']] != f['sha256']:
                    problems.append('built from a different download than the lock file records: %s' % f['path'])
        # files that are present must still be the ones that were downloaded (a clean clone has no cache: that is not a fault)
        mine = {f['path'] for s in m.get('sources', []) for f in s['files']}
        problems += [p for p in lock.verify(lock_path, must_exist=False) if p.split(': ', 1)[1] in mine]
    return problems
