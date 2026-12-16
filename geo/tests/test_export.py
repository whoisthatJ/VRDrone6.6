import datetime
import gzip
import hashlib
import json
import os

import numpy as np
import pytest

from conftest import FIXTURES
from grgeo import build, config, export

LOCS = config.load(os.path.join(FIXTURES, 'locations.test.yaml'))


def _files(folder):
    out = {}
    for d, _, names in os.walk(folder):
        for n in names:
            p = os.path.join(d, n)
            out[os.path.relpath(p, folder).replace('\\', '/')] = hashlib.sha256(open(p, 'rb').read()).hexdigest()
    return out


@pytest.fixture(scope='module')
def built(tmp_path_factory):
    root = tmp_path_factory.mktemp('gdb')
    a, b, d = str(root / 'a'), str(root / 'b'), str(root / 'dirty')
    ha = build.build(LOCS['testtown'], a, overrides_dir=str(root / 'none'))
    hb = build.build(LOCS['testtown'], b, overrides_dir=str(root / 'none'))
    build.build(LOCS['dirtytown'], d, overrides_dir=str(root / 'none'))
    return a, b, d, ha, hb


def _cells(folder):
    out = {}
    for n in sorted(os.listdir(os.path.join(folder, 'cells'))):
        for kind, items in json.loads(gzip.open(os.path.join(folder, 'cells', n)).read().decode('utf-8')).items():
            out.setdefault(kind, []).extend(items)
    return out


def test_build_twice_is_byte_identical(built):
    a, b, _, ha, hb = built
    assert ha == hb and _files(a) == _files(b) and len(_files(a)) > 10


def test_manifest(built):
    a = built[0]
    m = json.load(open(os.path.join(a, 'manifest.json'), encoding='utf-8'))
    assert m['schema'] == 1 and m['id'] == 'testtown' and m['origin']['lat'] == 45.0 and m['origin']['lon'] == 65.0
    assert m['origin']['alt_msl'] == pytest.approx(100.0, abs=0.05)
    assert len(m['zones']['core']) == 4 and m['zones']['ring_radius_m'] == 200 and m['cell_m'] == 200
    assert m['content_hash'] == export.content_hash(a) == built[3]
    assert sorted(os.listdir(os.path.join(a, 'cells'))) == sorted('%d_%d.json.gz' % (cx, cz) for cx, cz in m['cells'])
    assert m['sources'] == [] and m['surface_classes'][1] == 'carriageway'


def test_no_timestamps(built):
    a = built[0]
    today = datetime.date.today().isoformat().encode()
    for rel in _files(a):
        data = open(os.path.join(a, rel), 'rb').read()
        if rel.endswith('.gz'):
            assert data[4:8] == b'\0\0\0\0', rel             # the gzip header's time field
            data = gzip.decompress(data)
        assert today not in data and today.replace(b'-', b'') not in data, rel


def test_cells_hold_every_feature_once(built):
    c = _cells(built[0])
    assert [b['id'] for b in c['buildings'] if b.get('body_of')] == ['osm:w122.body']         # the low body round the tower w123
    assert len(c['buildings']) == 9 and len(c['roads']) == 12 and len(c['trees']) == 13 and len(c['water']) == 2 and len(c['lines']) == 2
    ids = [b['id'] for b in c['buildings']] + [r['id'] for r in c['roads']]
    assert len(ids) == len(set(ids))
    b = [b for b in c['buildings'] if b['id'] == 'osm:w117'][0]
    assert set(b) >= {'id', 'outer', 'holes', 'height', 'min_height', 'levels', 'height_source', 'roof', 'kit', 'colour', 'housenumber', 'name', 'landmark', 'layer'}
    r = [r for r in c['roads'] if r['id'] == 'osm:w100'][0]
    assert set(r) >= {'id', 'class', 'centre', 'width', 'lanes_fwd', 'lanes_bwd', 'oneway', 'sidewalk', 'surface', 'bridge', 'tunnel', 'level', 'lit', 'name', 'old_name'}
    assert len(r['centre'][0]) == 3 and not any(k.startswith('tags') for k in r)
    assert set(c['trees'][0]) >= {'x', 'z', 'height', 'crown', 'species', 'source'}


def test_rasters_decode(built):
    a = built[0]
    m = json.load(open(os.path.join(a, 'manifest.json'), encoding='utf-8'))
    r = m['rasters']['height_core']
    h = np.frombuffer(gzip.open(os.path.join(a, r['file'])).read(), dtype='<u2').reshape(r['height'], r['width']) * r['unit_m'] + r['min_height']
    assert r['step_m'] == 1.0 and r['unit_m'] == 0.01
    # a point of open ground: 100 m at the origin, 6% up to the north
    x, y = -150.5, 150.5
    assert h[int(r['south'] + r['height'] - y), int(x - r['west'])] == pytest.approx(100 + 0.06 * y, abs=0.1)
    from PIL import Image
    s = np.array(Image.open(os.path.join(a, m['rasters']['surface_core']['file'])))
    cls = lambda x, y: m['surface_classes'][s[int(r['south'] + r['height'] - y), int(x - r['west'])]]
    assert cls(50.5, 0.5) == 'carriageway' and cls(50.5, 27.5) == 'building' and cls(150.5, -52.5) == 'water'
    assert cls(50.5, -40.5) == 'paved' and cls(60.5, -104.5) == 'median' and cls(50.5, 5.0) == 'sidewalk' and cls(-150.5, 150.5) == 'ground'


def test_dirtytown_builds_and_lists_what_it_skipped(built):
    a, _, d, _, _ = built
    stats = json.load(open(os.path.join(d, 'stats.json'), encoding='utf-8'))
    by = {}
    for s in stats['skipped']:
        by.setdefault(s['id'], []).append(s['reason'])
    for oid in ('osm:w9001', 'osm:w9002', 'osm:w9003', 'osm:r9104', 'osm:w9005', 'osm:w9006', 'osm:w9007', 'osm:w9008'):
        assert oid in by, oid
    assert json.load(open(os.path.join(a, 'stats.json'), encoding='utf-8'))['skipped'] == []
    # everything that is not one of the broken features equals TestTown's output
    clean, dirty = _cells(a), _cells(d)
    for kind in ('buildings', 'roads', 'trees', 'water', 'lines', 'points', 'areas'):
        keep = [f for f in dirty.get(kind, []) if not any(('w9%03d' % k) in f.get('id', '') or 'r9104' in f.get('id', '') for k in range(0, 20))]
        key = lambda f: json.dumps(f, sort_keys=True)
        assert sorted(keep, key=key) == sorted(clean.get(kind, []), key=key), kind
