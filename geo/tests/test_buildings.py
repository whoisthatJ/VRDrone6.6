import os

import pytest

from conftest import FIXTURES
from grgeo import buildings, config, osmread
from grgeo.overrides import Overrides
from grgeo.projection import Projection

PROJ = Projection(45.0, 65.0)
CFG = config.defaults()


def town(name='testtown.osm'):
    return osmread.read(os.path.join(FIXTURES, name), PROJ, 280)


def built(overrides=None, overture=None, name='testtown.osm'):
    skipped = []
    out, counts = buildings.build(town(name), overture or [], CFG, overrides or Overrides([]), PROJ, skipped)
    return {b['id']: b for b in out}, counts, skipped


def test_height_from_the_height_tag():
    b = built()[0]['osm:w118']
    assert b['height'] == 12.0 and b['height_source'] == 'osm_height' and b['kit'] == 'public_soviet'


def test_height_from_levels_with_plinth_and_parapet():
    b = built()[0]['osm:w117']
    assert b['kit'] == 'panel9' and b['height_source'] == 'osm_levels'
    assert b['height'] == pytest.approx(9 * 2.8 + 0.6 + 0.6)
    assert built()[0]['osm:r1000']['height'] == pytest.approx(5 * 2.8 + 1.2) and built()[0]['osm:r1000']['kit'] == 'panel5'


def test_height_from_neighbours_then_default():
    b = built()[0]
    # w121 is a private house of 2 floors: 2 * 3.0 + 1.2 = 7.2; the two houses with no data take that median
    assert b['osm:w121']['height'] == pytest.approx(7.2)
    assert b['osm:w119']['height_source'] == 'neighbours' and b['osm:w119']['height'] == pytest.approx(7.2)
    assert b['osm:w120']['kit'] == 'private_house' and b['osm:w120']['roof']['shape'] == 'gabled'
    # with that neighbour deleted there is nothing to copy: the kit's default (1 floor)
    ov = Overrides([{'kind': 'building', 'id': 'osm:w121', 'delete': True, 'reason': 'test', 'source': 'test'}])
    c = built(ov)[0]
    assert 'osm:w121' not in c and c['osm:w119']['height_source'] == 'default' and c['osm:w119']['height'] == pytest.approx(1 * 3.0 + 1.2)


def test_override_wins():
    ov = Overrides([{'kind': 'building', 'id': 'osm:w118', 'set': {'height': 15.5, 'landmark': 'school_1'}, 'reason': 'measured', 'source': 'site visit'}])
    b = built(ov)[0]['osm:w118']
    assert b['height'] == 15.5 and b['height_source'] == 'override' and b['landmark'] == 'school_1'


def test_no_height_never_zero():
    b, counts, _ = built()
    assert all(x['height'] >= 3.0 and x['height_source'] in buildings.HEIGHT_SOURCES for x in b.values())
    assert sum(counts['height_source'].values()) == sum(1 for x in b.values() if not x.get('body_of'))      # a body put back is not another building


def test_building_part():
    b = built()[0]
    assert b['osm:w123']['part'] and b['osm:w122']['has_parts'] and not b['osm:w117']['has_parts']
    assert b['osm:w123']['height'] > b['osm:w122']['height']


def _feature(fid, x0, y0, x1, y1, dataset, **props):
    ring = [PROJ.to_latlon(x, y)[::-1] for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1), (x0, y0))]
    return {'id': fid, 'geometry': {'type': 'Polygon', 'coordinates': [[list(p) for p in ring]]},
            'properties': dict(props, sources=[{'dataset': dataset}])}


def test_overture_conflation():
    ov = [_feature('a', 22, 21, 78, 34, 'Microsoft ML Buildings'),                       # over the nine-floor block: dropped
          _feature('b', -40, 120, -30, 128, 'Microsoft ML Buildings'),                    # free ground: added
          _feature('c', -20, 120, -10, 128, 'Google Open Buildings'),                     # dataset not accepted: dropped
          _feature('d', 0.5, 120, 3.5, 122, 'Microsoft ML Buildings'),                    # 6 m²: too small
          _feature('e', 10, 120, 40, 121.5, 'Microsoft ML Buildings'),                    # 1.5 m wide: too thin
          _feature('f', 50, 120, 60, 130, 'Microsoft ML Buildings', height=9.0),          # has a height
          _feature('g', 70, 120, 80, 130, 'Microsoft ML Buildings', num_floors=2)]
    b, counts, _ = built(overture=ov)
    assert 'overture:a' not in b and 'overture:c' not in b and 'overture:d' not in b and 'overture:e' not in b
    assert b['overture:b']['source_dataset'] == 'Microsoft ML Buildings' and b['overture:b']['height'] >= 3.0
    assert b['overture:f']['height'] == 9.0 and b['overture:f']['height_source'] == 'overture_height'
    assert b['overture:g']['height_source'] == 'overture_floors'
    assert counts['overture_added'] == 3
    assert counts['overture_dropped'] == {'not_accepted_dataset': 1, 'too_small': 1, 'too_thin': 1, 'in_osm': 1}


def test_kits():
    k = buildings.kit_of
    assert k({'building': 'apartments'}, 800, 5) == 'panel5'
    assert k({'building': 'apartments'}, 800, 9) == 'panel9'
    assert k({'building': 'yes'}, 90, None) == 'private_house' and k({'building': 'detached'}, 400, 2) == 'private_house'
    assert k({'building': 'school'}, 900, 2) == 'public_soviet' and k({'building': 'yes', 'amenity': 'theatre'}, 900, None) == 'public_soviet'
    assert k({'building': 'yes'}, 900, None) == 'generic' and k({'building': 'retail'}, 300, 1) == 'shop'
    # glass: offices and hotels, and a shop or commercial building tall enough to be a mall or a business centre
    assert k({'building': 'office'}, 900, 3) == 'office' and k({'building': 'hotel'}, 900, None) == 'office'
    assert k({'building': 'commercial'}, 900, 2) == 'shop' and k({'building': 'commercial'}, 900, 12) == 'office'
    assert k({'building': 'retail'}, 900, 6) == 'office'
    # modern housing: taller than Soviet housing ever was, or any block of flats in a district built in this century
    assert k({'building': 'apartments'}, 800, 16) == 'panel9' and k({'building': 'apartments'}, 800, 17) == 'modern_housing'
    assert k({'building': 'apartments'}, 800, 5, modern=True) == 'modern_housing' and k({'building': 'apartments'}, 800, None, modern=True) == 'modern_housing'
    assert k({'building': 'yes'}, 90, None, modern=True) == 'private_house' and k({'building': 'school'}, 900, 2, modern=True) == 'public_soviet'
    # places of worship that are not landmarks, whatever else the map calls them
    assert k({'building': 'mosque'}, 600, None) == 'religious_generic' and k({'building': 'yes', 'amenity': 'place_of_worship'}, 90, 1) == 'religious_generic'
    # sheds, plants and garage rows
    assert k({'building': 'industrial'}, 3000, None) == 'industrial' and k({'building': 'garages'}, 120, 1) == 'industrial'
    assert k({'building': 'yes', 'man_made': 'works'}, 3000, None) == 'industrial'
    # the centres of the 1930s-50s: by the map's date anywhere, by size and floors only in a district listed for it
    assert k({'building': 'apartments', 'start_date': '1952'}, 800, 5) == 'stalin' and k({'building': 'apartments', 'start_date': '1974'}, 800, 5) == 'panel5'
    assert k({'building': 'apartments'}, 800, 3, stalin=True) == 'stalin' and k({'building': 'apartments'}, 800, 3) == 'panel5'
    assert k({'building': 'apartments'}, 800, 5, stalin=True) == 'panel5' and k({'building': 'yes'}, 90, 2, stalin=True) == 'private_house'
    # old fabric, only in the southern towns listed for it
    assert k({'building': 'yes', 'historic': 'mausoleum'}, 300, None, south=True) == 'historic_south' and k({'building': 'yes', 'historic': 'mausoleum'}, 300, None) == 'generic'
    assert k({'building': 'yes', 'amenity': 'place_of_worship', 'historic': 'mausoleum'}, 300, None, south=True) == 'historic_south'
    assert k({'building': 'yes', 'start_date': '1890'}, 300, None, south=True) == 'historic_south' and k({'building': 'yes', 'historic': 'memorial'}, 300, None, south=True) == 'generic'


def test_roofs_by_kit():
    cfg = {'private_house_roof_m': 2.2, 'stalin_roof_m': 2.6}
    r = buildings.roof_of
    assert r({}, 'private_house', cfg) == {'shape': 'gabled', 'height': 2.2} and r({}, 'stalin', cfg) == {'shape': 'hipped', 'height': 2.6}
    assert r({'building': 'mosque'}, 'religious_generic', cfg)['shape'] == 'dome_tower' and r({'historic': 'mausoleum', 'religion': 'muslim'}, 'historic_south', cfg)['shape'] == 'dome' and r({'religion': 'christian'}, 'religious_generic', cfg)['shape'] == 'onion'
    assert r({'religion': 'buddhist'}, 'religious_generic', cfg)['shape'] == 'flat' and r({}, 'industrial', cfg)['shape'] == 'flat'
    assert buildings.year_of({'start_date': '1952-05'}) == 1952 and buildings.year_of({'start_date': 'C19'}) is None and buildings.year_of({}) is None


def test_a_height_that_is_not_a_number_is_listed():
    b, _, skipped = built(name='dirtytown.osm')
    assert b['osm:w9006']['height'] >= 3.0 and b['osm:w9006']['height_source'] != 'osm_height'
    assert any(s['id'] == 'osm:w9006' and "'tall'" in s['reason'] for s in skipped)
    assert buildings.number('12 m', 1, 99) == 12 and buildings.number('12,5', 1, 99) == 12.5 and buildings.number('-1', 1, 99) is None


def test_a_part_takes_its_buildings_kit_and_a_mapped_dome_keeps_its_height():
    sq = lambda a, b: [[a, a], [b, a], [b, b], [a, b]]
    raw = osmread.RawMap()
    raw.buildings = [
        {'id': 'osm:w1', 'tags': {'building': 'yes', 'historic': 'tomb', 'height': '19'}, 'outer': sq(0.0, 40.0), 'holes': [], 'part': False},
        {'id': 'osm:w2', 'tags': {'building:part': 'yes', 'height': '31', 'roof:shape': 'dome'}, 'outer': sq(10.0, 20.0), 'holes': [], 'part': True},
        {'id': 'osm:w3', 'tags': {'building:part': 'yes', 'building:levels': '1'}, 'outer': sq(100.0, 120.0), 'holes': [], 'part': True},
        {'id': 'osm:w4', 'tags': {'building': 'mosque', 'roof:shape': 'dome'}, 'outer': sq(200.0, 230.0), 'holes': [], 'part': False}]
    b = {x['id']: x for x in buildings.build(raw, [], dict(CFG, south=True), Overrides([]), PROJ, [])[0]}
    assert b['osm:w1']['kit'] == b['osm:w2']['kit'] == 'historic_south' and b['osm:w3']['kit'] == 'generic'
    dome = b['osm:w2']
    assert dome['roof']['shape'] == 'dome' and dome['roof']['height'] > 5 and dome['height'] + dome['roof']['height'] == pytest.approx(31.0, abs=0.02)
    assert b['osm:w4']['roof'] == {'shape': 'dome_tower', 'height': 0.0}


def test_a_raised_part_never_ends_below_its_foot():
    sq = lambda a, b: [[a, a], [b, a], [b, b], [a, b]]
    raw = osmread.RawMap()
    tags = {'osm:w1': {'height': '1', 'min_height': '6'}, 'osm:w2': {'building:levels': '1', 'min_height': '6'}, 'osm:w3': {'height': '9', 'min_height': '6'}, 'osm:w4': {'height': '2', 'building:min_level': '3'}}
    raw.buildings = [{'id': i, 'tags': dict(t, **{'building:part': 'yes'}), 'outer': sq(100.0 * k, 100.0 * k + 20), 'holes': [], 'part': True} for k, (i, t) in enumerate(tags.items())]
    b = {x['id']: x for x in buildings.build(raw, [], CFG, Overrides([]), PROJ, [])[0]}
    assert (b['osm:w1']['min_height'], b['osm:w1']['height']) == (6, 7)
    assert b['osm:w2']['min_height'] == 6 and b['osm:w2']['height'] > 8.5
    assert (b['osm:w3']['min_height'], b['osm:w3']['height']) == (6, 9)
    assert b['osm:w4']['min_height'] > 8 and abs(b['osm:w4']['height'] - b['osm:w4']['min_height'] - 2) < 0.02
