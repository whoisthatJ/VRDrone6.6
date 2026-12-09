import os

import pytest
from shapely.geometry import LineString, Point

from conftest import FIXTURES
from grgeo import config, osmread, streets
from grgeo.projection import Projection

CFG = config.defaults()


@pytest.fixture(scope='module')
def st():
    raw = osmread.read(os.path.join(FIXTURES, 'testtown.osm'), Projection(45.0, 65.0), 280)
    return streets.build(raw, CFG, [])


def road(st, rid):
    return [r for r in st.roads if r['id'] == rid][0]


def test_width_rules(st):
    assert (road(st, 'osm:w105')['width'], road(st, 'osm:w105')['width_source']) == (5.0, 'width')          # the mapped width
    assert (road(st, 'osm:w100')['width'], road(st, 'osm:w100')['width_source']) == (7.0, 'lanes')          # 2 x 3.5
    assert (road(st, 'osm:w101')['width'], road(st, 'osm:w101')['width_source']) == (7.0, 'class')          # tertiary
    assert road(st, 'osm:w106')['width'] == 4.0 and road(st, 'osm:w108')['width'] == 6.0                      # service, residential
    w = lambda tags: streets.width_of(tags, CFG)[0]
    assert [w({'highway': c}) for c in ('trunk', 'primary', 'secondary', 'tertiary', 'residential', 'living_street', 'service', 'pedestrian', 'footway', 'path')] \
        == [15, 14, 10.5, 7, 6, 5.5, 4, 6, 2, 1.2]
    assert w({'highway': 'tertiary', 'lanes': '2'}) == 6.5 and w({'highway': 'residential', 'lanes': '2'}) == 6.0


def test_crossroads_is_one_surface(st):
    c = st.surfaces[0]['carriageway']
    assert c.contains(Point(0, 0)) and c.contains(Point(3.4, 3.4)) and not c.contains(Point(8, 8))
    # three pieces at ground level: the town north of the river, the street south of the bridge, the bank road under it
    assert len(getattr(c, 'geoms', [c])) == 3


def test_roundabout_is_a_ring(st):
    c = st.surfaces[0]['carriageway']
    assert c.contains(Point(-100, 85.5)) and c.contains(Point(-85, 100))
    assert not c.contains(Point(-100, 100)) and not st.surfaces[0]['median'].contains(Point(-100, 100))
    assert road(st, 'osm:w107')['oneway'] and road(st, 'osm:w107')['roundabout']


def test_dual_carriageway_has_a_median(st):
    m = st.surfaces[0]['median']
    assert m.contains(Point(60, -104)) and m.contains(Point(-150, -104))
    assert not m.contains(Point(0, -104))                      # the cross street runs through it
    # 8 m between the centre-lines, 3.5 m of carriageway each: a 4.5 m strip, 400 m long, less the crossing
    assert m.area == pytest.approx(4.5 * (400 - 7.0), rel=0.03)
    assert road(st, 'osm:w109')['lanes_fwd'] == 1 and road(st, 'osm:w109')['lanes_bwd'] == 0


def test_t_junction_corner_is_not_a_median(st):
    m = st.surfaces[0]['median']
    for p in (Point(103.2, 4.2), Point(96.8, 4.2), Point(3.9, 3.9), Point(-96.6, 3.9)):
        assert not m.buffer(0.3).contains(p)
    assert m.area < 4.5 * 400 * 1.05                           # nothing but the dual carriageway's strip


def test_bridge_is_its_own_level(st):
    assert sorted(st.surfaces) == [0, 1]
    bridge, under = st.surfaces[1]['carriageway'], st.surfaces[0]['carriageway']
    assert road(st, 'osm:w103')['level'] == 1 and road(st, 'osm:w103')['bridge']
    assert bridge.contains(Point(0, -160)) and not under.contains(Point(0, -160))
    assert under.contains(Point(0, -148))                      # the bank road passes underneath
    assert bridge.intersection(under).area == pytest.approx(7.0 * 4.0, abs=1.0)     # they overlap in plan only where they cross
    # and the graph has no junction between them
    nodes_of = lambda rid: {n for e in st.graph['edges'] if e['road'] == rid for n in (e['from'], e['to'])}
    assert not (nodes_of('osm:w103') & nodes_of('osm:w112'))
    assert nodes_of('osm:w103') & nodes_of('osm:w102')         # but the bridge does join its own street


def test_dead_end_is_cut_flat(st):
    c = st.surfaces[0]['carriageway']
    assert c.contains(Point(189.5, 150)) and not c.contains(Point(190.6, 150))


def test_every_centre_line_lies_in_its_own_carriageway(st):
    for r in st.roads:
        if r['class'] in streets.WALK:
            continue
        line = LineString([(p[0], p[1]) for p in r['centre']])
        assert line.difference(st.surfaces[r['level']]['carriageway'].buffer(0.02)).length < 0.01, r['id']


def test_sidewalks_do_not_cover_the_road(st):
    s, c = st.surfaces[0]['sidewalk'], st.surfaces[0]['carriageway']
    assert s.intersection(c).area < 0.5 and s.contains(Point(50, 4.5)) and road(st, 'osm:w100')['sidewalk'] == 'look'


def test_graph(st):
    g = st.graph
    cross = [k for k, v in g['nodes'].items() if abs(v[0]) < 0.01 and abs(v[1]) < 0.01]
    assert len(cross) == 1 and sum(1 for e in g['edges'] if cross[0] in (e['from'], e['to'])) == 4
    assert all(e['length'] > 0 for e in g['edges'])


def test_bad_lane_count_is_listed():
    raw = osmread.read(os.path.join(FIXTURES, 'dirtytown.osm'), Projection(45.0, 65.0), 280)
    skipped = []
    st2 = streets.build(raw, CFG, skipped)
    assert road(st2, 'osm:w9007')['width_source'] == 'class'
    assert any(s['id'] == 'osm:w9007' and "'-1'" in s['reason'] for s in skipped)
    assert road(st2, 'osm:w9008')['name'] is None and any(s['id'] == 'osm:w9008' and '300' in s['reason'] for s in skipped)
