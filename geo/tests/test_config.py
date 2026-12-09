import copy
import os
import subprocess
import sys

import pytest
import yaml

from conftest import GEO
from grgeo import config


def test_all_thirteen_load():
    locs = config.load()
    assert len(locs) == 13
    for l in locs.values():
        if l.kind == 'city':
            assert l.core.area >= 1_000_000 - 0.5, l.id


def _one_city(tmp_path, side_m):
    half = side_m / 2 / 111320.0
    data = {'locations': [{'id': 'x_city', 'kind': 'city', 'centre': {'lat': 0.0, 'lon': 10.0},
                           'core': {'area_km2': round(side_m * side_m / 1e6, 3),
                                    'outline': [[-half, 10 - half], [half, 10 - half], [half, 10 + half], [-half, 10 + half]]}}]}
    p = tmp_path / 'loc.yaml'
    p.write_text(yaml.safe_dump(data), encoding='utf-8')
    return str(p)


def test_core_is_at_least_one_square_km(tmp_path):
    with pytest.raises(config.ConfigError) as e:
        config.load(_one_city(tmp_path, 995.0))       # 0.99 km²
    assert 'x_city' in str(e.value)
    assert 'x_city' in config.load(_one_city(tmp_path, 1010.0))


def test_defaults_have_the_plan_numbers():
    d = config.defaults()
    assert d['class_width_m']['primary'] == 14 and d['class_width_m']['path'] == 1.2
    assert d['lane_width_m']['tertiary'] == 3.25 and d['floor_height_m']['panel5'] == 2.8


def test_unknown_command_exits_2():
    r = subprocess.run([sys.executable, '-m', 'grgeo', 'frobnicate', 'all'], cwd=GEO, capture_output=True)
    assert r.returncode == 2
