import os

import numpy as np
import pytest
from shapely.geometry import Point, Polygon

from conftest import FIXTURES
from grgeo import buildings, config, features, names, osmread, streets, trees
from grgeo.overrides import OverrideError, Overrides
from grgeo.projection import Projection

CFG = config.defaults()
PROJ = Projection(45.0, 65.0)


@pytest.fixture(scope='module')
def town():
    raw = osmread.read(os.path.join(FIXTURES, 'testtown.osm'), PROJ, 280)
    st = streets.build(raw, CFG, [])
    b, _ = buildings.build(raw, [], CFG, Overrides([]), PROJ, [])
    return raw, st, b, features.build(raw, st, CFG, [])


def test_names_four_cases(town):
    _, st, _, f = town
    name = lambda rid: [r for r in st.roads if r['id'] == rid][0]['name']
    assert name('osm:w100') == {'kk': 'Абай көшесі', 'ru': 'улица Абая', 'en': 'Abay Street'}
    assert name('osm:w101') == {'kk': 'Сырдария көшесі', 'ru': 'Сырдария көшесі', 'en': 'Сырдария көшесі'}      # Kazakh only
    assert name('osm:w105') == {'kk': 'улица Мира', 'ru': 'улица Мира', 'en': 'улица Мира', 'old_name': 'улица Ленина'}
    assert name('osm:w106') is None
    assert names.label({}) is None and names.label({'name:en': 'X'}) == {'kk': 'X', 'ru': 'X', 'en': 'X'}


def test_labels(town):
    f = town[3]
    streets_ = [l for l in f['labels'] if l['kind'] == 'street']
    assert len(streets_) == 4                                   # one label per named street, however many ways it has
    assert any(l['kind'] == 'square' and l['name']['kk'] == 'Орталық алаң' for l in f['labels'])
    assert any(l['kind'] == 'river' for l in f['labels']) and any(l['kind'] == 'monument' for l in f['labels'])


def test_lamps_lines_points(town):
    _, st, _, f = town
    lamps = [p for p in f['points'] if p['kind'] == 'street_lamp']
    assert all(p['source'] == 'look' for p in lamps)
    lit = [p for p in lamps if p['id'].startswith('derived:lamp:osm:w100:')]
    assert len(lit) == 12                # 400 m of lit street, one every 30 m; the thirteenth would stand in a junction
    assert all(abs(abs(p['z']) - 4.2) < 0.01 for p in lit)                         # beside the 7 m carriageway, alternating sides
    # main streets are lit though nobody mapped it; side streets and paths are not
    by_id = {r['id']: r for r in st.roads}
    owners = {p['id'].split(':')[2] + ':' + p['id'].split(':')[3] for p in lamps}
    assert all(by_id[o]['lit'] or by_id[o]['class'] in features.LIT_BY_CLASS for o in owners)
    mains = [r for r in st.roads if r['class'] in features.LIT_BY_CLASS and r['level'] == 0]
    assert mains and all(r['id'] in owners for r in mains if sum(1 for _ in r['centre']) > 8)
    assert not any(by_id[o]['class'] in ('residential', 'service', 'footway') and not by_id[o]['lit'] for o in owners)
    # none stands on a carriageway (the two halves of the dual carriageway are 3.5 m wide and close together)
    carriage = st.surfaces[0]['carriageway']
    assert not any(carriage.contains(Point(p['x'], p['z'])) for p in lamps)
    assert {l['kind'] for l in f['lines']} == {'power_line', 'tram'}
    assert sum(1 for p in f['points'] if p['kind'] == 'power_tower') == 2 and any(p['kind'] == 'bus_stop' for p in f['points'])


def test_trees_from_the_map(town):
    raw, st, b, _ = town
    t, counts = trees.build(raw, None, b, st, CFG)
    assert counts['map'] == 3 and counts['map_row'] == 10 and counts['canopy'] == 0 and counts['look'] == 0     # 72 m row, one every 8 m
    assert all(x['source'] in trees.SOURCES and 3 <= x['height'] <= 40 and x['species'] for x in t)
    assert trees.build(raw, None, b, st, CFG)[0] == t


def test_trees_from_the_canopy_map(town):
    raw, st, b, _ = town
    a = np.zeros((400, 400), dtype='float32')                  # 1 m cells over -200..200

    def bump(x, y, h):
        r, c = int(200 - y), int(x + 200)
        yy, xx = np.mgrid[-4:5, -4:5]
        a[r - 4:r + 5, c - 4:c + 5] = np.maximum(a[r - 4:r + 5, c - 4:c + 5], h * np.exp(-(xx ** 2 + yy ** 2) / 8.0))

    bump(-150, 120, 14.0)      # open ground
    bump(-100, 150, 9.0)       # open ground
    bump(50, 27, 30.0)         # on the roof of the nine-floor block
    bump(150, 0, 12.0)         # in the main street's carriageway
    bump(-50, -50, 2.0)        # a bush, under 3 m
    bump(-150, -50, 8.0)       # where a mapped tree already stands
    t, counts = trees.build(raw, (a, 1.0), b, st, CFG)
    got = [(x['x'], x['z'], x['height']) for x in t if x['source'] == 'canopy']
    assert counts['canopy'] == 2 and len(got) == 2
    assert any(abs(x + 149.5) < 1.1 and abs(z - 119.5) < 1.1 and h == pytest.approx(14.0, abs=0.5) for x, z, h in got)
    assert sum(1 for x in t if x['source'] == 'map') == 3
    # over water nothing is planted from the canopy map
    pond = {'id': 'w', 'kind': 'water', 'outer': [[-170.0, 100.0], [-130.0, 100.0], [-130.0, 140.0], [-170.0, 140.0]], 'holes': []}
    assert trees.build(raw, (a, 1.0), b, st, CFG, water=[pond])[1]['canopy'] == 1


def test_stand_in_trees_only_where_the_canopy_map_is_empty(town):
    raw, st, b, _ = town
    forest = np.zeros((40, 40), dtype=bool)                    # 10 m cells
    forest[2:8, 2:8] = True                                    # the north-west corner
    t, counts = trees.build(raw, None, b, st, CFG, forest=(forest, 10.0, 200.0))
    assert 15 <= counts['look'] <= 36 and all(x['x'] < -110 and x['z'] > 110 for x in t if x['source'] == 'look')
    full = np.full((400, 400), 9.0, dtype='float32')
    assert trees.build(raw, (full, 1.0), b, st, CFG, forest=(forest, 10.0, 200.0))[1]['look'] == 0


def test_overrides():
    items = [{'id': 'a', 'outer': [(0, 0), (10, 0), (10, 10), (0, 10)], 'tags': {}}, {'id': 'b', 'outer': [(50, 0), (60, 0), (60, 10), (50, 10)], 'tags': {}},
             {'id': 'c', 'outer': [(90, 0), (99, 0), (99, 10), (90, 10)], 'tags': {}}]
    pos = lambda b: (sum(p[0] for p in b['outer']) / 4, sum(p[1] for p in b['outer']) / 4)
    rs = {'reason': 'r', 'source': 's'}
    ov = Overrides([dict(rs, kind='building', id='a', set={'height': 9}),
                    dict(rs, kind='building', id='b', delete=True),
                    dict(rs, kind='building', id='new1', add={'outer': [(0, 50), (5, 50), (5, 55), (0, 55)], 'tags': {'building': 'yes'}}),
                    dict(rs, kind='building', id='old-id-of-c', at=[95.0, 6.0], set={'kit': 'panel5'}),
                    dict(rs, kind='building', id='gone', at=[500.0, 500.0], set={'height': 3})])
    out = {b['id']: b for b in ov.apply('building', items, pos)}
    assert out['a']['override'] == {'height': 9} and 'b' not in out and out['new1']['added']
    assert out['c']['override'] == {'kit': 'panel5'}                      # re-matched by position
    assert [o['id'] for o in ov.orphans()] == ['gone']
    with pytest.raises(OverrideError):
        Overrides([{'kind': 'building', 'id': 'a', 'set': {'height': 1}, 'source': 's'}])
    with pytest.raises(OverrideError):
        Overrides([{'kind': 'building', 'id': 'a', 'set': {'height': 1}, 'delete': True, 'reason': 'r', 'source': 's'}])
