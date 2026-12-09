import os

import numpy as np
import pytest
from shapely.geometry import Point

from conftest import FIXTURES
from grgeo import config, features, osmread, streets, terrain
from grgeo.projection import Projection

CFG = config.defaults()
plane = lambda x, y: 100.0 + 0.06 * np.asarray(y) + 0.0 * np.asarray(x)


def _roofs(blocks):
    def dem(x, y):
        z = plane(x, y)
        for x0, y0, x1, y1 in blocks:
            z = z + 15.0 * ((x >= x0) & (x <= x1) & (y >= y0) & (y <= y1))
        return z
    return dem


def test_roofs_are_removed_on_a_slope():
    blocks = [(-120, -40, -60, 0), (20, 20, 80, 35), (20, 60, 60, 90), (-60, -150, 60, -110)]
    b = [{'outer': [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]} for x0, y0, x1, y1 in blocks]
    h = terrain.ground(_roofs(blocks), b, 300, CFG)
    n = h.work.shape[0]
    c = (np.arange(n) + 0.5) * terrain.STEP
    gx, gy = np.meshgrid(c - h.half, h.half - c)
    assert np.abs(h.work - plane(gx, gy)).max() < 0.5
    assert h.sample(50.0, 27.0) == pytest.approx(100 + 0.06 * 27, abs=0.5)      # under the middle of a roof
    assert h.stats['roofs_removed_mean_m'] > 11 and h.stats['fallback_share'] == 0.0


def test_dense_quarter_falls_back_to_the_low_percentile():
    # 30 m blocks with 20 m streets everywhere: no sample is 25 m from a building
    blocks = [(x, y, x + 30, y + 30) for x in range(-400, 400, 50) for y in range(-400, 400, 50)]
    b = [{'outer': [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]} for x0, y0, x1, y1 in blocks]
    h = terrain.ground(_roofs(blocks), b, 400, CFG)
    assert h.stats['open_share'] < 0.01 and h.stats['fallback_share'] > 0.95
    n = h.work.shape[0]
    c = (np.arange(n) + 0.5) * terrain.STEP
    gx, gy = np.meshgrid(c - h.half, h.half - c)
    inner = (np.abs(gx) < 250) & (np.abs(gy) < 250)
    assert np.abs(h.work - plane(gx, gy))[inner].max() < 1.5


@pytest.fixture(scope='module')
def town():
    raw = osmread.read(os.path.join(FIXTURES, 'testtown.osm'), Projection(45.0, 65.0), 280)
    st = streets.build(raw, CFG, [])
    feats = features.build(raw, st, CFG, [])
    h = terrain.ground(plane, [], 300, CFG)
    terrain.fit_water(h, feats['water'])
    terrain.fit_roads(h, st, raw.rails)
    return raw, st, feats, h


def test_road_profile_has_no_steps(town):
    _, st, _, h = town
    for r in st.roads:
        for a, b in zip(r['centre'], r['centre'][1:]):
            d = float(np.hypot(b[0] - a[0], b[1] - a[1]))
            assert d <= terrain.ROAD_STEP_M + 0.01
            assert abs(b[2] - a[2]) <= 0.15 * max(d, 1.0) + 0.011, r['id']
    assert h.stats['steepest_road_pct'] <= 15.0
    c = [r for r in st.roads if r['id'] == 'osm:w105'][0]['centre']          # the 6% street, far from the bridge
    assert c[-1][2] - c[0][2] == pytest.approx(0.06 * 150, abs=0.05)


def test_roads_that_meet_agree_on_the_height(town):
    _, st, _, _ = town
    at = {}
    for r in st.roads:
        for p in (r['centre'][0], r['centre'][-1]):
            at.setdefault((p[0], p[1]), []).append(p[2])
    assert sum(1 for v in at.values() if len(v) > 1) >= 3
    assert all(max(v) - min(v) <= 0.02 for v in at.values())


def test_bridge_clears_the_road_under_it(town):
    _, st, _, h = town
    bridge = [r for r in st.roads if r['id'] == 'osm:w103'][0]
    under = [r for r in st.roads if r['id'] == 'osm:w112'][0]
    deck = np.interp(-148, [p[1] for p in bridge['centre']][::-1], [p[2] for p in bridge['centre']][::-1])
    road = np.interp(0, [p[0] for p in under['centre']], [p[2] for p in under['centre']])
    assert deck - road >= terrain.CLEARANCE_M - 0.05
    assert h.stats['bridges_raised'] == [{'id': 'osm:w103', 'ways': 1, 'raised_m': 5.0, 'ramp_m': 125.0}]
    main = [r for r in st.roads if r['id'] == 'osm:w100'][0]                # 140 m away along the streets: untouched
    assert all(abs(p[2] - 100.0) < 0.01 for p in main['centre'])


def test_water_is_flat_and_a_river_never_rises(town):
    _, _, feats, h = town
    river = [w for w in feats['water'] if w['kind'] == 'river'][0]
    assert all(b <= a for a, b in zip(river['level'], river['level'][1:])) and river['width'] == 12 and river['flow_dir'] is not None
    pond = [w for w in feats['water'] if 'outer' in w][0]
    assert isinstance(pond['level'], float) and pond['level'] < 100 + 0.06 * -60
    r = h.raster(140, -60, 160, -45, 1.0)
    assert np.ptp(r[3:-3, 3:-3]) < 0.01 and r[7, 10] == pytest.approx(pond['level'] - terrain.BED_M, abs=0.01)


def test_the_ground_follows_the_road_across_it(town):
    _, st, _, h = town
    r = h.raster(60, 60, 140, 100, 1.0)          # the 6% street at x = 100, 5 m wide
    row = r[20]                                  # y = 79.5
    assert np.ptp(row[38:42]) < 0.03             # flat across the carriageway
    assert row[40] == pytest.approx(100 + 0.06 * 79.5, abs=0.1)


def test_no_step_where_the_ground_estimate_meets_the_wide_model():
    # roofs everywhere make the estimate lower than the surface model; the hand-over must still be smooth
    blocks = [(x, y, x + 30, y + 30) for x in range(-400, 400, 50) for y in range(-400, 400, 50)]
    b = [{'outer': [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]} for x0, y0, x1, y1 in blocks]
    h = terrain.ground(_roofs(blocks), b, 300, CFG, far_half=600.0, far_step=30.0)
    along = np.arange(-290.0, 290.0, 7.0)
    edge = np.full_like(along, h.half)
    for inside, outside in ((h.sample(edge - 0.01, along), h.sample(edge + 0.01, along)), (h.sample(along, -edge + 0.01), h.sample(along, -edge - 0.01))):
        assert np.abs(inside - outside).max() < 0.05
    assert abs(h.sample(0.0, 0.0) - 100.0) < 1.5          # and the middle is still the ground estimate, not the roofs


def test_a_pit_in_the_ground_is_not_a_pit_in_the_street():
    # a street climbing 4% with a 2 m pit at one point, and a side street that ends on it 50 m along
    main = {'id': 'a', 'level': 0, 'centre': [[5.0 * i, 0.0, 100.0 + 0.2 * i] for i in range(41)]}
    main['centre'][17][2] -= 2.0
    side = {'id': 'b', 'level': 0, 'centre': [[50.0, 5.0 * i, 102.0 + 0.05 * i] for i in range(21)]}
    side['centre'][0][2] -= 0.6                                              # and it disagrees with the main street there
    chain = lambda r: [5.0 * i for i in range(len(r['centre']))]
    on_road = {'a': (chain(main), [(0.0, 'n0'), (50.0, 'n1'), (200.0, 'n2')]), 'b': (chain(side), [(0.0, 'n1'), (100.0, 'n3')])}
    terrain._even_out([main, side], on_road)
    za = [p[2] for p in main['centre']]
    assert max(abs(b - a) for a, b in zip(za, za[1:])) < 0.45                # the pit is gone: no step over 9%
    assert za[0] == pytest.approx(100.0, abs=0.02) and za[-1] == pytest.approx(108.0, abs=0.02)
    assert za[30] == pytest.approx(106.0, abs=0.15)                          # the even slope is kept (the junction pulled it a little)
    assert side['centre'][0][2] == pytest.approx(za[10], abs=1e-6)           # the two streets meet at one height
    assert side['centre'][-1][2] == pytest.approx(103.0, abs=0.02)


def test_junctions_a_few_metres_apart_do_not_stand_a_metre_apart():
    # two level streets 5 m apart, one of them 1.2 m higher in the ground estimate, joined by a 5 m link
    low = {'id': 'a', 'level': 0, 'centre': [[5.0 * i, 0.0, 100.0] for i in range(21)]}
    high = {'id': 'b', 'level': 0, 'centre': [[5.0 * i, 5.0, 101.2] for i in range(21)]}
    link = {'id': 'c', 'level': 0, 'centre': [[50.0, 0.0, 100.0], [50.0, 5.0, 101.2]]}
    far = {'id': 'd', 'level': 0, 'centre': [[0.0, 5.0 * i, 100.0 + 0.9 * i] for i in range(21)]}       # a real 18% hill, 100 m long
    chain = lambda r: [5.0 * i for i in range(len(r['centre']))]
    on_road = {'a': (chain(low), [(50.0, 'n1')]), 'b': (chain(high), [(50.0, 'n2')]), 'c': (chain(link), [(0.0, 'n1'), (5.0, 'n2')]),
               'd': (chain(far), [(0.0, 'n3'), (100.0, 'n4')])}
    terrain._even_out([low, high, link, far], on_road)
    rise = link['centre'][1][2] - link['centre'][0][2]
    assert rise == pytest.approx(terrain.SHORT_LINK_GRADE * 5.0, abs=0.02)   # 12% over 5 m, not 24%
    assert low['centre'][10][2] == pytest.approx(link['centre'][0][2]) and high['centre'][10][2] == pytest.approx(link['centre'][1][2])
    assert far['centre'][-1][2] - far['centre'][0][2] == pytest.approx(18.0, abs=0.05)   # the long hill keeps its slope
