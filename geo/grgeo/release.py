"""`grgeo release`: the derived database of one location as a zip, to hand to anyone who asks (ODbL 4.6).

The zip holds the geodatabase, the list of sources with their hashes, our record of the licences, and a note on how
the database was made. Nothing else: no cache, no downloads, no part of the simulator.
"""
import json
import os
import zipfile

from . import config

NOTE = '''# {id}: derived map database

This is the database the simulator's location "{id}" is generated from. It is derived from OpenStreetMap data and is
made available under the Open Database License 1.0: https://opendatacommons.org/licenses/odbl/1-0/
Other sources and their licences are listed in SOURCES.json and DATA_LICENSES.md; their credit lines are in CREDITS.txt.

## How it was made

1. The Geofabrik extract of Kazakhstan and the raster windows named in SOURCES.json were downloaded (`grgeo fetch`).
2. `grgeo build {id}` read the map within the location's Ring, added building outlines from Overture Maps that the map
   lacks (rows whose upstream is OpenStreetMap or Microsoft ML Buildings only), estimated heights and widths where the
   map gives none (each value carries its source), estimated bare ground from the elevation model, and wrote the files
   in `geodatabase/`. The method is the program itself: the `geo/grgeo` folder of the simulator's source.
3. The same inputs give the same bytes. The hash of this database is {hash}.

Layout: see `manifest.json` (schema {schema}). Coordinates are metres east and north of the origin given there.
'''


def write(loc, out_dir, dest_dir=None):
    with open(os.path.join(out_dir, 'manifest.json'), encoding='utf-8') as f:
        m = json.load(f)
    dest_dir = dest_dir or os.path.join(config.GEO, 'cache', 'release')
    os.makedirs(dest_dir, exist_ok=True)
    dest = os.path.join(dest_dir, '%s_%s.zip' % (loc.id, m['content_hash'][:12]))
    entries = {}
    for folder, _, files in os.walk(out_dir):
        for name in files:
            if name.endswith('.meta'):
                continue                      # the editor's own files are not part of the database
            p = os.path.join(folder, name)
            with open(p, 'rb') as f:
                entries['geodatabase/' + os.path.relpath(p, out_dir).replace('\\', '/')] = f.read()
    entries['SOURCES.json'] = json.dumps(m['sources'], ensure_ascii=False, indent=1, sort_keys=True).encode('utf-8')
    entries['CREDITS.txt'] = ('\n'.join(s['credit'] for s in m['sources']) + '\n').encode('utf-8')
    lic = os.path.join(config.ROOT, 'Docs', 'DATA_LICENSES.md')
    if os.path.exists(lic):
        with open(lic, 'rb') as f:
            entries['DATA_LICENSES.md'] = f.read()
    entries['README.md'] = NOTE.format(id=loc.id, hash=m['content_hash'], schema=m['schema']).encode('utf-8')
    with zipfile.ZipFile(dest, 'w', zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for name in sorted(entries):
            info = zipfile.ZipInfo(name, date_time=(1980, 1, 1, 0, 0, 0))
            info.compress_type = zipfile.ZIP_DEFLATED
            info.external_attr = 0o644 << 16
            z.writestr(info, entries[name])
    return dest
