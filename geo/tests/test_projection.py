import json
import math
import os

from conftest import FIXTURES
from grgeo.projection import Projection

POINTS = json.load(open(os.path.join(FIXTURES, 'projection_fixtures.json'), encoding='utf-8'))


def test_matches_fixtures():
    assert len(POINTS) == 120
    for p in POINTS:
        e, n = Projection(p['origin_lat'], p['origin_lon']).to_local(p['lat'], p['lon'])
        err = math.hypot(e - p['east'], n - p['north'])
        limit = 0.01 if p['distance'] <= 2500 else 0.10
        assert err < limit, (p, err)


def test_round_trip():
    for p in POINTS:
        lat, lon = Projection(p['origin_lat'], p['origin_lon']).to_latlon(p['east'], p['north'])
        assert abs(lat - p['lat']) < 1e-7 and abs(lon - p['lon']) < 1e-7, p
