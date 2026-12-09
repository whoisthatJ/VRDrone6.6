import os

from grgeo import config, lock


def _setup(tmp_path, monkeypatch):
    monkeypatch.setattr(config, 'ROOT', str(tmp_path))
    a, b = tmp_path / 'a.bin', tmp_path / 'b.bin'
    a.write_bytes(b'aaa')
    b.write_bytes(b'bbbb')
    return str(a), str(b)


def test_record_is_sorted_and_stable(tmp_path, monkeypatch):
    a, b = _setup(tmp_path, monkeypatch)
    one, two = str(tmp_path / 'one.json'), str(tmp_path / 'two.json')
    lock.record('osm', 'http://x/a', a, '2026-12-10', lock_path=one)
    lock.record('copernicus-dem-30m', 'http://x/b', b, '2026-12-10', lock_path=one)
    lock.record('copernicus-dem-30m', 'http://x/b', b, '2026-12-10', lock_path=two)
    lock.record('osm', 'http://x/a', a, '2026-12-10', lock_path=two)
    assert open(one, 'rb').read() == open(two, 'rb').read()
    f = lock.files_of('osm', one)[0]
    assert f['bytes'] == 3 and len(f['sha256']) == 64 and f['path'] == 'a.bin'
    assert 'openstreetmap.org/copyright' in [s for s in lock.read(one)['sources'] if s['id'] == 'osm'][0]['credit']


def test_recording_twice_replaces(tmp_path, monkeypatch):
    a, _ = _setup(tmp_path, monkeypatch)
    p = str(tmp_path / 'l.json')
    lock.record('osm', 'u', a, '2026-12-10', lock_path=p)
    lock.record('osm', 'u', a, '2026-12-11', lock_path=p)
    assert len(lock.files_of('osm', p)) == 1 and lock.files_of('osm', p)[0]['fetched'] == '2026-12-11'


def test_verify_reports_changed_and_missing(tmp_path, monkeypatch):
    a, b = _setup(tmp_path, monkeypatch)
    p = str(tmp_path / 'l.json')
    lock.record('osm', 'u', a, '2026-12-10', lock_path=p)
    lock.record('overture', 'u', b, '2026-12-10', lock_path=p)
    assert lock.verify(p) == []
    open(a, 'wb').write(b'tampered')
    os.remove(b)
    problems = lock.verify(p)
    assert any('changed' in x and 'a.bin' in x for x in problems)
    assert any('missing' in x and 'b.bin' in x for x in problems)
    assert not any('missing' in x for x in lock.verify(p, must_exist=False))
