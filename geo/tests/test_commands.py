import json
import os
import shutil
import zipfile

import pytest

from conftest import FIXTURES
from grgeo import build, check, config, credits, lock, release, report
from grgeo.__main__ import main

LOCS = config.load(os.path.join(FIXTURES, 'locations.test.yaml'))


@pytest.fixture()
def town(tmp_path):
    out = str(tmp_path / 'testtown')
    build.build(LOCS['testtown'], out, overrides_dir=str(tmp_path / 'none'))
    return out


def test_report_counts_equal_the_fixture(town, tmp_path):
    path = report.write(LOCS['testtown'], town, docs_dir=str(tmp_path / 'docs'))
    text = open(path, encoding='utf-8').read()
    assert '| Buildings | 8 | 4 |' in text and '| Trees | 13 |' in text and '| Water bodies | 2 |' in text
    assert '| Floors on the map | 5 (62%) |' in text and '| Height on the map | 1 (12%) |' in text and '| Median of neighbours of the same kind | 2 (25%) |' in text
    assert 'a mapped width 1 (8%); the lane count 3 (25%); the default of the class 8 (67%)' in text
    assert 'Nothing was skipped.' in text and 'Bridge `osm:w103` raised by 5.0 m' in text
    assert os.path.getsize(os.path.join(os.path.dirname(path), 'preview.png')) > 2000


def test_check_passes_then_names_each_fault(town, tmp_path):
    loc = LOCS['testtown']
    assert check.check(loc, town) == []
    assert 'not built' in check.check(loc, str(tmp_path / 'nowhere'))[0]
    with open(os.path.join(town, 'labels.json'), 'ab') as f:          # a file edited by hand
        f.write(b' ')
    assert any('content hash' in p for p in check.check(loc, town))
    m = json.load(open(os.path.join(town, 'manifest.json'), encoding='utf-8'))
    os.remove(os.path.join(town, 'cells', '%d_%d.json.gz' % tuple(m['cells'][0])))
    assert any('listed but missing' in p for p in check.check(loc, town))


def test_check_core_too_small_and_orphans(town, tmp_path):
    loc = LOCS['testtown']
    city = config.Location(id=loc.id, kind='city', origin=loc.origin, core=loc.core, ring_radius=200, far_radius=280)
    faults = check.check(city, town)
    assert any('smaller than the 1.00 km²' in p for p in faults)
    assert sum('built without' in p for p in faults) == len(check.REQUIRED_SOURCES)     # a real location with no sources at all
    m = json.load(open(os.path.join(town, 'manifest.json'), encoding='utf-8'))
    m['sources'] = [{'id': i, 'files': [{'path': 'geo/cache/x', 'sha256': '0'}]} for i in check.REQUIRED_SOURCES if i != 'overture']
    json.dump(m, open(os.path.join(town, 'manifest.json'), 'w', encoding='utf-8'))
    faults = check.check(city, town)
    assert [p for p in faults if 'built without' in p] == ['built without overture: fetch the location again, then build']
    ov = tmp_path / 'ov'
    ov.mkdir()
    (ov / 'testtown.yaml').write_text('- {kind: building, id: "osm:w424242", at: [900, 900], set: {height: 5}, reason: gone, source: test}\n', encoding='utf-8')
    out = str(tmp_path / 'with_orphan')
    build.build(loc, out, overrides_dir=str(ov))
    assert any('override matches nothing' in p and 'osm:w424242' in p for p in check.check(loc, out))


def test_check_exit_code(town):
    args = ['check', 'testtown', '--locations', os.path.join(FIXTURES, 'locations.test.yaml'), '--out', os.path.dirname(town)]
    assert main(args) == 0
    shutil.rmtree(os.path.join(town, 'rasters'))
    assert main(args) == 1


def test_credits_has_a_line_per_source(tmp_path, monkeypatch):
    monkeypatch.setattr(config, 'ROOT', str(tmp_path))
    f = tmp_path / 'x.bin'
    f.write_bytes(b'x')
    p = str(tmp_path / 'lock.json')
    for s in lock.SOURCES:
        lock.record(s, 'u', str(f), '2026-12-10', lock_path=p)
    out = str(tmp_path / 'credits.txt')
    credits.run(p, out)
    lines = open(out, encoding='utf-8').read().splitlines()
    assert len(lines) == len(lock.SOURCES) == 5
    joined = '\n'.join(lines)
    assert '© OpenStreetMap contributors' in joined and 'Open Database License (ODbL) 1.0' in joined and 'https://www.openstreetmap.org/copyright' in joined
    assert 'produced using Copernicus WorldDEM-30 © DLR e.V. 2010-2014 and © Airbus Defence and Space GmbH 2014-2018' in joined
    assert '© ESA WorldCover project 2021 / Contains modified Copernicus Sentinel data (2021) processed by ESA WorldCover consortium' in joined
    assert 'Source imagery for CHM © 2016 Maxar' in joined and 'Overture Maps Foundation' in joined and 'Microsoft' in joined
    assert 'Google' not in joined


def test_release_zip_holds_only_the_database_and_its_papers(town, tmp_path):
    dest = release.write(LOCS['testtown'], town, dest_dir=str(tmp_path / 'rel'))
    again = release.write(LOCS['testtown'], town, dest_dir=str(tmp_path / 'rel2'))
    assert open(dest, 'rb').read() == open(again, 'rb').read()
    names = zipfile.ZipFile(dest).namelist()
    assert 'geodatabase/manifest.json' in names and 'README.md' in names and 'SOURCES.json' in names and 'CREDITS.txt' in names
    allowed = ('geodatabase/', 'README.md', 'SOURCES.json', 'CREDITS.txt', 'DATA_LICENSES.md')
    assert all(n.startswith(allowed) for n in names) and not any('cache' in n or n.endswith('.pbf') or n.endswith('.tif') for n in names)
    assert 'opendatacommons.org/licenses/odbl' in zipfile.ZipFile(dest).read('README.md').decode('utf-8')
