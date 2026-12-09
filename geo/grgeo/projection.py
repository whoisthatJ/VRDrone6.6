"""WGS84 latitude/longitude <-> local metres on the tangent plane at an origin (east, north).

The same definition as the simulator's C# `Ushqyr.Track.Geo.GeoProjection`: east-north-up through ECEF in double
precision. x = east (Unity +X), y = north (Unity +Z). The two implementations are held together by the shared fixture
file `geo/tests/projection_fixtures.json` (LOCATIONS_PLAN.md section 7, step 1).
"""
import math

A = 6378137.0
F = 1.0 / 298.257223563
E2 = F * (2.0 - F)


def ecef(lat, lon, h=0.0):
    la, lo = math.radians(lat), math.radians(lon)
    s, c = math.sin(la), math.cos(la)
    n = A / math.sqrt(1.0 - E2 * s * s)
    return (n + h) * c * math.cos(lo), (n + h) * c * math.sin(lo), (n * (1.0 - E2) + h) * s


class Projection:
    def __init__(self, origin_lat, origin_lon):
        self.origin_lat, self.origin_lon = origin_lat, origin_lon
        la, lo = math.radians(origin_lat), math.radians(origin_lon)
        self._sla, self._cla, self._slo, self._clo = math.sin(la), math.cos(la), math.sin(lo), math.cos(lo)
        self._x0, self._y0, self._z0 = ecef(origin_lat, origin_lon)

    def to_local(self, lat, lon):
        x, y, z = ecef(lat, lon)
        dx, dy, dz = x - self._x0, y - self._y0, z - self._z0
        east = -self._slo * dx + self._clo * dy
        north = -self._sla * self._clo * dx - self._sla * self._slo * dy + self._cla * dz
        return east, north

    def to_latlon(self, east, north):
        lat = self.origin_lat + north / 111250.0
        lon = self.origin_lon + east / (111320.0 * self._cla)
        d = 1e-6
        for _ in range(6):
            e, n = self.to_local(lat, lon)
            e_la, n_la = self.to_local(lat + d, lon)
            e_lo, n_lo = self.to_local(lat, lon + d)
            j11, j12, j21, j22 = (e_la - e) / d, (e_lo - e) / d, (n_la - n) / d, (n_lo - n) / d
            det = j11 * j22 - j12 * j21
            re, rn = east - e, north - n
            lat += (j22 * re - j12 * rn) / det
            lon += (-j21 * re + j11 * rn) / det
        return lat, lon
