"""The acceptance check must find what is wrong, not only pass what is right."""
import copy

from shapely.geometry import box

from grgeo import accept
from grgeo.projection import Projection

P = Projection(45.0, 65.0)
CORE = box(-600, -600, 600, 600)


def _line(*pts):
    return [P.to_latlon(x, y) for x, y in pts]


FOUND = {
    'streets': [{'id': 1, 'tags': {'highway': 'primary', 'name': 'Абай', 'name:kk': 'Абай даңғылы', 'name:ru': 'проспект Абая'}, 'line': _line((-300, 0), (300, 0))},
                {'id': 2, 'tags': {'highway': 'residential'}, 'line': _line((0, 10), (0, 300))},
                {'id': 3, 'tags': {'highway': 'service'}, 'line': _line((50, 50), (70, 50))},                       # shorter than 30 m: not asked for
                {'id': 4, 'tags': {'highway': 'primary', 'tunnel': 'yes'}, 'line': _line((-300, 90), (300, 90))}],
    'buildings': [{'id': 9, 'tags': {'building': 'yes'}, 'line': _line((100, 100), (130, 100), (130, 120), (100, 120), (100, 100))}],
}
ROADS = {'osm:w1': {'centre': [[-300, 0, 5], [300, 0, 5]], 'name': {'kk': 'Абай даңғылы', 'ru': 'проспект Абая', 'en': 'Abay'}},
         'osm:w2': {'centre': [[0, 10, 5], [0, 300, 5]], 'name': None}}
BLDS = {'osm:w9': {'outer': [[100, 100], [130, 100], [130, 120], [100, 120]], 'height_source': 'osm_levels'}}


def _measure(roads=ROADS, blds=BLDS, core=CORE):
    return accept.measure(core, P, FOUND, roads, blds)


def test_a_true_copy_passes():
    m = _measure()
    assert accept.failures(m) == []
    assert (m['streets'], m['buildings'], m['named'], m['tunnels']) == (2, 1, 1, 1)
    assert m['near_share'] == 1.0


def test_a_missing_street_is_named():
    roads = {k: v for k, v in ROADS.items() if k != 'osm:w2'}
    m = _measure(roads)
    assert m['streets_missing'] == ['osm:w2']
    assert any('test 3' in f for f in accept.failures(m))


def test_a_street_moved_by_two_metres_fails_the_position_test():
    roads = copy.deepcopy(ROADS)
    for p in roads['osm:w1']['centre']:
        p[1] += 2.0
    m = _measure(roads)
    assert m['near_share'] < 0.95 and m['misplaced']
    assert any('test 4' in f for f in accept.failures(m))


def test_a_changed_name_is_found():
    roads = copy.deepcopy(ROADS)
    roads['osm:w1']['name']['ru'] = 'улица Абая'
    assert any('test 5' in f for f in accept.failures(_measure(roads)))


def test_a_building_gone_or_moved_is_found():
    assert any('test 6' in f for f in accept.failures(_measure(blds={})))
    moved = {'osm:w9': dict(BLDS['osm:w9'], outer=[[x + 1.5, y] for x, y in BLDS['osm:w9']['outer']])}
    assert any('test 6' in f for f in accept.failures(_measure(blds=moved)))


def test_a_small_core_fails():
    assert any('test 2' in f for f in accept.failures(_measure(core=box(-400, -400, 400, 400))))


def test_the_country_outline_is_the_largest_closed_shape():
    from shapely.geometry import LineString
    from grgeo import outline
    big = [LineString([(0, 0), (10, 0), (10, 10)]), LineString([(10, 10), (0, 10), (0, 0)])]
    small = [LineString([(20, 0), (21, 0), (21, 1), (20, 0)])]
    assert outline.largest(big + small).area == 100
