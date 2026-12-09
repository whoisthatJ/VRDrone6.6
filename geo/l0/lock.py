"""L0: write geo/sources.lock.json from what is in geo/cache (every file: size and SHA-256; every source: where from and its licence).

    geo/.venv/Scripts/python geo/l0/lock.py
Deterministic: files sorted by path; dates are the dates of download, written by hand below, not read from the clock.
"""
import hashlib
import json
import os

import osmium

GEO = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
CACHE = os.path.join(GEO, 'cache')
SOURCES = {
    'osm': {'name': 'OpenStreetMap, Geofabrik extract of Kazakhstan', 'url': 'https://download.geofabrik.de/asia/kazakhstan-latest.osm.pbf',
            'licence': 'ODbL 1.0', 'credit': '© OpenStreetMap contributors. Open Database License: https://www.openstreetmap.org/copyright', 'fetched': '2026-12-09'},
    'copernicus-dem-30m': {'name': 'Copernicus DEM GLO-30', 'url': 'https://copernicus-dem-30m.s3.amazonaws.com/<tile>/<tile>.tif (windows read by range requests)',
                           'licence': 'Copernicus DEM licence (free, attribution)', 'credit': '© DLR e.V. 2010-2014 and © Airbus Defence and Space GmbH 2014-2018 provided under COPERNICUS by the European Union and ESA; all rights reserved', 'fetched': '2026-12-09 and 2026-12-10'},
    'esa-worldcover': {'name': 'ESA WorldCover 10 m 2021 v200', 'url': 'https://esa-worldcover.s3.eu-central-1.amazonaws.com/v200/2021/map/<tile>_Map.tif (windows)',
                       'licence': 'CC BY 4.0', 'credit': '© ESA WorldCover project 2021 / Contains modified Copernicus Sentinel data (2021) processed by ESA WorldCover consortium', 'fetched': '2026-12-09 and 2026-12-10'},
    'canopy-height': {'name': 'Meta and WRI High Resolution Canopy Height', 'url': 'https://dataforgood-fb-data.s3.amazonaws.com/forests/v1/alsgedi_global_v6_float/chm/<quadkey>.tif (windows)',
                      'licence': 'CC BY 4.0', 'credit': 'Meta and World Resources Institute, High Resolution Canopy Height Maps. Source imagery for CHM © 2016 Maxar', 'fetched': '2026-12-09 and 2026-12-10'},
    'overture': {'name': 'Overture Maps, buildings theme, release 2026-11-18.0', 'url': 's3://overturemaps-us-west-2/release/2026-11-18.0/theme=buildings/type=building (bbox read with the overturemaps tool)',
                 'licence': 'ODbL 1.0 for the rows used (OpenStreetMap, Microsoft ML Buildings); other upstream datasets are filtered out (LOCATIONS_PLAN.md D-L3)',
                 'credit': '© OpenStreetMap contributors, Overture Maps Foundation; Microsoft ML Buildings', 'fetched': '2026-12-10'},
}


def sha(path):
    h = hashlib.sha256()
    with open(path, 'rb') as f:
        for chunk in iter(lambda: f.read(1 << 20), b''):
            h.update(chunk)
    return h.hexdigest()


out = {'schema': 1, 'note': 'Windows of rasters are cut-outs, not whole tiles: the hash is of the cut-out as cached.', 'sources': []}
for key in sorted(SOURCES):
    folder = os.path.join(CACHE, key)
    files = []
    if os.path.isdir(folder):
        for name in sorted(os.listdir(folder)):
            p = os.path.join(folder, name)
            if os.path.isfile(p) and not name.endswith('.state'):
                files.append({'path': 'geo/cache/%s/%s' % (key, name), 'bytes': os.path.getsize(p), 'sha256': sha(p)})
    entry = dict(SOURCES[key], id=key, files=files)
    if key == 'osm' and files:
        header = osmium.io.Reader(os.path.join(folder, files[-1]['path'].split('/')[-1])).header()
        entry['data_timestamp'] = header.get('osmosis_replication_timestamp') or header.get('timestamp') or ''
    out['sources'].append(entry)
json.dump(out, open(os.path.join(GEO, 'sources.lock.json'), 'w', encoding='utf-8', newline='\n'), ensure_ascii=False, indent=1)
print(sum(len(s['files']) for s in out['sources']), 'files;', [s.get('data_timestamp') for s in out['sources'] if s['id'] == 'osm'])
