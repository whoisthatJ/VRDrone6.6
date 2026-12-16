import os

import pytest

from conftest import FIXTURES
from grgeo import osmread
from grgeo.projection import Projection


@pytest.fixture(scope='module')
def town():
    return osmread.read(os.path.join(FIXTURES, 'testtown.osm'), Projection(45.0, 65.0), 280)


@pytest.fixture(scope='module')
def dirty():
    return osmread.read(os.path.join(FIXTURES, 'dirtytown.osm'), Projection(45.0, 65.0), 280)


def test_counts(town):
    assert len(town.buildings) == 8          # seven outlines and one building part
    assert sum(1 for b in town.buildings if b['part']) == 1
    assert len(town.roads) == 12
    assert len(town.rails) == 1 and len(town.lines) == 1
    assert len(town.trees) == 3 and len(town.tree_rows) == 1
    assert len(town.water) == 2              # the river (a line) and the pond (an area)
    assert len(town.areas) == 1              # the square
    assert town.skipped == []


def test_courtyard_building_has_one_hole(town):
    b = [b for b in town.buildings if b['id'] == 'osm:r1000'][0]
    assert len(b['holes']) == 1 and len(b['outer']) == 4 and b['tags']['building:levels'] == '5'


def test_bridge_keeps_its_level(town):
    bridge = [r for r in town.roads if r['tags'].get('bridge') == 'yes']
    assert len(bridge) == 1 and bridge[0]['tags']['layer'] == '1'


def test_ids_keep_their_origin(town):
    assert all(b['id'].startswith(('osm:w', 'osm:r')) for b in town.buildings)
    assert all(t['id'].startswith('osm:n') for t in town.trees)


def test_metres_are_right(town):
    a = [r for r in town.roads if r['tags'].get('name:en') == 'Abay Street'][0]
    assert abs(a['path'][0][0] + 200) < 0.02 and abs(a['path'][-1][0] - 200) < 0.02 and abs(a['path'][0][1]) < 0.02


def test_broken_geometry_is_listed_not_fatal(dirty):
    reasons = {s['id']: s['reason'] for s in dirty.skipped}
    assert 'crosses itself' in reasons['osm:w9001']
    assert 'two points' in reasons['osm:w9002']
    assert 'three different points' in reasons['osm:w9003']
    assert 'hole lies outside' in reasons['osm:r9104']
    assert 'twice' in reasons['osm:w9005']
    ids = {b['id'] for b in dirty.buildings}
    assert 'osm:r9104' in ids and 'osm:w9005' in ids and 'osm:w9001' not in ids and 'osm:w9003' not in ids
    assert len([b for b in dirty.buildings if b['id'] == 'osm:w9005']) == 1


def test_an_outline_made_of_several_ways_is_joined(tmp_path):
    """The arch building at the end of Astana's boulevard is mapped this way: without the joining there was a gap in the city."""
    from grgeo.osmread import read
    from grgeo.projection import Projection
    at = [(51.1300, 71.4300), (51.1300, 71.4305), (51.1303, 71.4305), (51.1303, 71.4300)]
    nodes = ''.join('<node id="%d" lat="%.4f" lon="%.4f" version="1"/>' % (i + 1, la, lo) for i, (la, lo) in enumerate(at))
    ways = ('<way id="10" version="1"><nd ref="1"/><nd ref="2"/></way><way id="11" version="1"><nd ref="4"/><nd ref="3"/><nd ref="2"/></way>'
            '<way id="12" version="1"><nd ref="4"/><nd ref="1"/></way>')
    def rel(i, refs):
        return '<relation id="%d" version="1">%s<tag k="type" v="multipolygon"/><tag k="building" v="office"/></relation>' % (
            i, ''.join('<member type="way" ref="%d" role="outer"/>' % r for r in refs))
    p = tmp_path / 'a.osm'
    p.write_text('<osm version="0.6">%s%s%s%s</osm>' % (nodes, ways, rel(20, (10, 11, 12)), rel(21, (10, 11))), encoding='utf-8')
    raw = read(str(p), Projection(51.13, 71.43), 1000.0)
    assert [b['id'] for b in raw.buildings] == ['osm:r20']              # the second never closes
    assert len(raw.buildings[0]['outer']) == 4
    assert raw.open_outlines == ['osm:r21']
