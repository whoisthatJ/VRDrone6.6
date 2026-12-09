"""Writes fixtures/projection_fixtures.json with pyproj (an implementation that is neither ours nor Unity's).

    geo/.venv/Scripts/python geo/tests/make_projection_fixtures.py
Points lie at 0, 500, 2,500, 12,000 and 50,000 m from three location origins, in eight directions.
east/north are the east-north-up tangent-plane coordinates of the point on the ellipsoid (height 0).
"""
import json
import math
import os

from pyproj import Geod, Transformer

ORIGINS = {'kz_kyzylorda_centre': (44.841451, 65.491146), 'kz_almaty_centre': (43.2410, 76.9575), 'kz_nature_burabay': (53.0876, 70.2520)}
to_ecef = Transformer.from_crs('EPSG:4979', 'EPSG:4978', always_xy=True)
geod = Geod(ellps='WGS84')
out = []
for name, (lat0, lon0) in sorted(ORIGINS.items()):
    x0, y0, z0 = to_ecef.transform(lon0, lat0, 0.0)
    sla, cla, slo, clo = (math.sin(math.radians(lat0)), math.cos(math.radians(lat0)), math.sin(math.radians(lon0)), math.cos(math.radians(lon0)))
    for dist in (0.0, 500.0, 2500.0, 12000.0, 50000.0):
        for az in range(0, 360, 45):
            lon, lat, _ = geod.fwd(lon0, lat0, az, dist)
            x, y, z = to_ecef.transform(lon, lat, 0.0)
            dx, dy, dz = x - x0, y - y0, z - z0
            east = -slo * dx + clo * dy
            north = -sla * clo * dx - sla * slo * dy + cla * dz
            out.append({'origin': name, 'origin_lat': lat0, 'origin_lon': lon0, 'distance': dist, 'lat': round(lat, 10), 'lon': round(lon, 10),
                        'east': round(east, 4), 'north': round(north, 4)})
path = os.path.join(os.path.dirname(__file__), 'fixtures', 'projection_fixtures.json')
with open(path, 'w', encoding='utf-8', newline='\n') as f:
    json.dump(out, f, indent=0)
print(len(out), 'points')
