"""Wide water outlined from the land cover (waterbodies.py): a river with no closed outline, a sea, a mapped lake."""
import numpy as np
from shapely.geometry import LineString, Polygon

from grgeo import config, terrain, waterbodies


def _river():
    return {'id': 'osm:w1', 'kind': 'river', 'path': [[-900.0, 0.0], [900.0, 0.0]], 'width': 0.0, 'level': None, 'flow_dir': None, 'name': {'ru': 'Река'}}


def test_a_river_without_an_outline_gets_one_and_its_line_is_cut():
    cover = lambda x, y: np.where(np.abs(y) < 60, 80, 30)
    water = [_river()]
    done = waterbodies.build(water, cover, None, 800.0, 3000.0, config.defaults())
    assert done['added'] == 1 and done['sea'] == 0 and done['lines_cut'] == 1
    body = [w for w in water if 'outer' in w]
    assert len(body) == 1 and body[0]['kind'] == 'river' and body[0]['name'] == {'ru': 'Река'} and body[0]['from'] == 'landcover'
    poly = Polygon(body[0]['outer'], body[0]['holes'])
    assert poly.is_valid and abs(poly.area - 120.0 * 1600.0) < 0.1 * 120.0 * 1600.0
    assert max(np.hypot(x, y) for x, y in body[0]['outer']) <= 800.5
    # what is left of the line lies outside the outline, so no ribbon is drawn on the sheet
    for w in water:
        if 'path' in w:
            assert LineString(w['path']).intersection(poly).length < 1.0


def test_the_sea_is_followed_out_to_the_far_radius_on_the_elevation_model():
    cover = lambda x, y: np.where(x < -200, 80, 60)
    dem = lambda x, y: np.where(np.asarray(x) < -200, -28.0, -27.0 + (np.asarray(x) + 200.0) * 0.05)
    water = []
    done = waterbodies.build(water, cover, dem, 1500.0, 4000.0, config.defaults())
    assert done['added'] == 1 and done['sea'] == 1
    sea = water[0]
    assert sea['kind'] == 'sea'
    xs = [p[0] for p in sea['outer']]
    assert min(xs) < -3800 and max(xs) < -150
    assert Polygon(sea['outer'], sea['holes']).is_valid
    assert max(max(abs(x), abs(y)) for x, y in sea['outer']) <= 4000.0 + 30.0      # the far view is a square


def test_water_the_map_outlines_and_small_patches_are_left_alone():
    lake = [[-300.0, -300.0], [300.0, -300.0], [300.0, 300.0], [-300.0, 300.0]]
    cover = lambda x, y: np.where(((np.abs(x) < 290) & (np.abs(y) < 290)) | ((np.abs(x - 600) < 40) & (np.abs(y) < 40)), 80, 30)
    water = [{'id': 'osm:w2', 'kind': 'water', 'outer': lake, 'holes': [], 'level': None, 'flow_dir': None, 'name': None}]
    done = waterbodies.build(water, cover, None, 1000.0, 3000.0, config.defaults())
    assert done['added'] == 0 and len(water) == 1
    assert waterbodies.build([], None, None, 1000.0, 3000.0, config.defaults())['added'] == 0


def test_an_outline_from_the_land_cover_takes_a_low_level_not_the_lowest_sample():
    class Flat:
        burns = []

        def sample(self, x, y):
            v = np.full(len(np.atleast_1d(x)), 100.0)
            v[0] = 90.0            # one pit on the outline
            return v
    ring = [[float(x), 0.0] for x in range(0, 500, 10)] + [[490.0, 50.0], [0.0, 50.0]]
    a = {'id': 'lc:w0', 'kind': 'river', 'outer': ring, 'holes': [], 'level': None, 'from': 'landcover'}
    b = {'id': 'osm:w3', 'kind': 'water', 'outer': ring, 'holes': [], 'level': None}
    terrain.fit_water(Flat(), [a, b])
    assert a['level'] == 99.7 and b['level'] == 89.7


def test_a_steep_shore_by_the_sea_is_rock():
    from grgeo import export

    class Ground:
        def sample(self, x, y):
            x = np.asarray(x, dtype='float64')
            return np.where(x < 0, -28.0, np.minimum(x, 60.0) * 0.5 - 28.0)      # a 30 m bluff over 60 m, flat behind it

    class NoStreets:
        surfaces = {}
    sea = {'id': 'lc:w0', 'kind': 'sea', 'outer': [[-200.0, -200.0], [0.0, -200.0], [0.0, 200.0], [-200.0, 200.0]], 'holes': []}
    layers = {'landcover_at': None, 'areas': [], 'buildings': [], 'streets': NoStreets(), 'heights': Ground(), 'water': [sea]}
    a = export.surface(layers, -200.0, -200.0, 200.0, 200.0, 10.0)
    rock, water = export.CLASSES.index('rock'), export.CLASSES.index('water')
    assert a[20, 5] == water
    assert all(a[20, c] == rock for c in (21, 22, 23, 24))       # 15 m to 45 m from the water, on the slope
    assert a[20, 30] != rock and a[20, 38] != rock               # the flat top, and ground beyond the shore's reach
    lake = dict(sea, kind='water')
    assert rock not in export.surface(dict(layers, water=[lake]), -200.0, -200.0, 200.0, 200.0, 10.0)


def test_the_wide_model_is_sunk_under_the_sea_only():
    h = terrain.Heights(work=np.zeros((4, 4)), half=10.0, far=np.full((40, 40), -28.0), far_half=600.0, far_step=30.0)
    ring = [[-600.0, -600.0], [0.0, -600.0], [0.0, 600.0], [-600.0, 600.0]]
    assert terrain.sink_far(h, [{'id': 'a', 'kind': 'river', 'outer': ring, 'holes': [], 'level': -28.3}]) == 0
    assert terrain.sink_far(h, [{'id': 'b', 'kind': 'sea', 'outer': ring, 'holes': [], 'level': -28.3}]) > 0
    assert h.far[20, 2] == -28.3 - terrain.SEA_BED_M and h.far[0, 0] == h.far[20, 2]
    assert h.far[20, 19] == -28.0 and h.far[20, 30] == -28.0       # the cell at the shore, and the land
