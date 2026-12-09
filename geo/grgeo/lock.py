"""geo/sources.lock.json: what was downloaded, from where, when, its size and hash, and under which licence.

`fetch` records; `build` and `check` only read. The file is kept sorted so that the order of downloads never shows.
"""
import hashlib
import json
import os

from . import config

PATH = os.path.join(config.GEO, 'sources.lock.json')

# Licence and credit of each source, as read from the licences themselves (Docs/DATA_LICENSES.md).
SOURCES = {
    'osm': {'name': 'OpenStreetMap, Geofabrik extract of Kazakhstan', 'licence': 'ODbL 1.0',
            'credit': '© OpenStreetMap contributors. Open Database License: https://www.openstreetmap.org/copyright'},
    'copernicus-dem-30m': {'name': 'Copernicus DEM GLO-30', 'licence': 'Copernicus DEM licence (free, attribution)',
                           'credit': '© DLR e.V. 2010-2014 and © Airbus Defence and Space GmbH 2014-2018 provided under COPERNICUS by the European Union and ESA; all rights reserved'},
    'esa-worldcover': {'name': 'ESA WorldCover 10 m 2021 v200', 'licence': 'CC BY 4.0',
                       'credit': '© ESA WorldCover project 2021 / Contains modified Copernicus Sentinel data (2021) processed by ESA WorldCover consortium'},
    'canopy-height': {'name': 'Meta and WRI High Resolution Canopy Height', 'licence': 'CC BY 4.0',
                      'credit': 'Meta and World Resources Institute, High Resolution Canopy Height Maps. Source imagery for CHM © 2016 Maxar'},
    'overture': {'name': 'Overture Maps, buildings theme', 'licence': 'ODbL 1.0 for the rows used (OpenStreetMap, Microsoft ML Buildings)',
                 'credit': '© OpenStreetMap contributors, Overture Maps Foundation; Microsoft ML Buildings'},
}


def sha256(path):
    h = hashlib.sha256()
    with open(path, 'rb') as f:
        for chunk in iter(lambda: f.read(1 << 20), b''):
            h.update(chunk)
    return h.hexdigest()


def _rel(path):
    return os.path.relpath(os.path.abspath(path), config.ROOT).replace('\\', '/')


def read(lock_path=None):
    lock_path = lock_path or PATH
    if not os.path.exists(lock_path):
        return {'schema': 1, 'sources': []}
    with open(lock_path, encoding='utf-8') as f:
        return json.load(f)


def _write(data, lock_path):
    data['sources'] = sorted(data['sources'], key=lambda s: s['id'])
    for s in data['sources']:
        s['files'] = sorted(s['files'], key=lambda f: f['path'])
    with open(lock_path, 'w', encoding='utf-8', newline='\n') as f:
        json.dump(data, f, ensure_ascii=False, indent=1, sort_keys=True)
        f.write('\n')


def record(source, url, path, date, extra=None, lock_path=None):
    """Adds or replaces the entry of one downloaded file. `source` is a key of SOURCES."""
    lock_path = lock_path or PATH
    data = read(lock_path)
    entry = next((s for s in data['sources'] if s['id'] == source), None)
    if entry is None:
        entry = dict(SOURCES[source], id=source, files=[])
        data['sources'].append(entry)
    entry.update(SOURCES[source])
    rel = _rel(path)
    entry['files'] = [f for f in entry['files'] if f['path'] != rel]
    item = {'path': rel, 'bytes': os.path.getsize(path), 'sha256': sha256(path), 'url': url, 'fetched': date}
    if extra:
        item.update(extra)
    entry['files'].append(item)
    _write(data, lock_path)


def verify(lock_path=None, must_exist=True):
    """Problems as text: a listed file that is missing (unless must_exist is False) or whose hash has changed."""
    problems = []
    for s in read(lock_path)['sources']:
        for f in s['files']:
            p = os.path.join(config.ROOT, f['path'])
            if not os.path.exists(p):
                if must_exist:
                    problems.append('missing: %s' % f['path'])
            elif sha256(p) != f['sha256']:
                problems.append('changed since it was downloaded: %s' % f['path'])
    return problems


def files_of(source, lock_path=None):
    return next((s['files'] for s in read(lock_path)['sources'] if s['id'] == source), [])
