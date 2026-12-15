"""The nature step: deterministic, natural places only, true to the elevation model, rocks where the rules say."""

import json
import os

import numpy as np
import pytest
from shapely.geometry import box

from grgeo import config, nature


class Hill:
    """A wall 80 m high running north: flat floor to the west, a 50-degree face, a flat top to the east."""
    detail = None

    def sample(self, x, y):
        return np.clip((np.asarray(x, dtype='float64') + 35.0) * 1.2, 0.0, 84.0) + 500.0


def site(name='kz_nature_charyn'):
    return nature.settings(config.load()[name], config.defaults())


def test_only_natural_places_have_the_step():
    locs, cfg = config.load(), config.defaults()
    kinds = {i: nature.settings(l, cfg) is not None for i, l in locs.items()}
    assert {i for i, on in kinds.items() if on} == {'kz_nature_ile_alatau', 'kz_nature_burabay', 'kz_nature_charyn'}


def test_noise_is_the_same_every_time_and_has_no_grid_direction():
    x, y = np.meshgrid(np.arange(0, 400, 2.0), np.arange(0, 400, 2.0))
    a = nature.noise(x, y, 30.0, 5)
    assert np.array_equal(a, nature.noise(x, y, 30.0, 5))
    assert not np.array_equal(a, nature.noise(x, y, 30.0, 6))
    assert a.min() >= -1.0 and a.max() <= 1.0 and abs(a.mean()) < 0.1 and a.std() > 0.15
    gy, gx = np.gradient(a)
    assert 0.7 < np.abs(gx).mean() / np.abs(gy).mean() < 1.4


def test_rocks_lie_by_the_wall_and_not_on_the_road():
    n, core, road = site(), box(-400, -400, 400, 400), ([(-60, -400), (-50, -400), (-50, 400), (-60, 400)], [])
    found, count = nature.rocks(Hill(), core, n, [road])
    again, _ = nature.rocks(Hill(), core, n, [road])
    assert found == again and count['boulders'] > 50
    stones = [r for r in found if r['kind'] != 'tower']
    near = sum(-80 < r['x'] < 40 for r in stones) / 120.0
    far = sum(r['x'] < -150 for r in stones) / 400.0
    assert near > 3 * far
    assert not any(-59.5 < r['x'] < -50.5 for r in found)
    lo, hi = n['rock_size_m']
    assert all(lo <= r['size'] <= hi for r in stones)


def test_steep_ground_is_rock_and_water_seen_by_the_land_cover_is_not_painted_as_water():
    n = site()
    names = ['water', 'snow', 'bare', 'grass', 'shrub', 'rock', 'tree', 'scree', 'cliff']
    idx = {c: i for i, c in enumerate(names)}
    xs = np.arange(-200, 200, 4.0)
    gx, gy = np.meshgrid(xs, xs[::-1])
    out = np.full(gx.shape, idx['grass'])
    out[:, :20] = idx['water']
    nature.paint(out, gx, gy, Hill().sample(gx, gy), 4.0, n, idx)
    face = (gx > -20) & (gx < 20)
    assert (out[face] == idx['cliff']).mean() > 0.9
    assert (out == idx['water']).sum() == 0
    assert (out[gx > 120] == idx['cliff']).sum() == 0


def test_snow_lies_above_its_line_only():
    n = site('kz_nature_ile_alatau')
    names = ['water', 'snow', 'bare', 'grass', 'shrub', 'rock', 'tree', 'scree', 'cliff']
    idx = {c: i for i, c in enumerate(names)}
    xs = np.arange(0, 400, 10.0)
    gx, gy = np.meshgrid(xs, xs[::-1])
    for height, expected in ((n['snow_line_m'] + 500.0, 1.0), (n['snow_line_m'] - 500.0, 0.0)):
        out = nature.paint(np.full(gx.shape, idx['grass']), gx, gy, np.full(gx.shape, height), 10.0, n, idx)
        assert (out == idx['snow']).mean() == expected


@pytest.mark.parametrize('name', ['kz_nature_ile_alatau', 'kz_nature_burabay', 'kz_nature_charyn'])
def test_the_built_ground_keeps_to_the_elevation_model(name):
    path = os.path.join(config.ROOT, 'Assets/_Project/Data/Geo', name, 'stats.json')
    with open(path, encoding='utf-8') as f:
        assert json.load(f)['terrain']['nature']['rms_m'] <= nature.TOLERANCE_M
