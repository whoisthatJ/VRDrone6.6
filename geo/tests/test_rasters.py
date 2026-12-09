import numpy as np
import rasterio
from rasterio.transform import from_origin

from grgeo import rasters


def _tile(path, west, north, value_of):
    """A 1 x 1 degree tile of 100 x 100 cells whose heights are value_of(lon, lat)."""
    res = 0.01
    data = np.zeros((100, 100), dtype='float32')
    for r in range(100):
        for c in range(100):
            data[r, c] = value_of(west + (c + 0.5) * res, north - (r + 0.5) * res)
    with rasterio.open(path, 'w', driver='GTiff', height=100, width=100, count=1, dtype='float32', crs='EPSG:4326',
                       transform=from_origin(west, north, res, res)) as dst:
        dst.write(data, 1)


def test_window_across_two_tiles_has_no_zero_seam(tmp_path, monkeypatch):
    monkeypatch.setattr(rasters, 'CACHE', str(tmp_path / 'cache'))
    plane = lambda lon, lat: 500.0 + 100.0 * (lon - 70.0) + 50.0 * (lat - 53.0)
    _tile(str(tmp_path / 'N53_E069.tif'), 69.0, 54.0, plane)
    _tile(str(tmp_path / 'N53_E070.tif'), 70.0, 54.0, plane)
    url_of = lambda lat, lon: str(tmp_path / ('N53_E%03d.tif' % lon))
    # bounds that cross the shared edge at 70 E and are NOT aligned to the cells (the L0 fault showed at such edges)
    a, tr, _, urls = rasters.cutout('test', 'w', (69.8537, 53.2013, 70.1481, 53.4977), url_of)
    assert len(urls) == 2
    assert (a > 0).all(), 'a line of zero heights'
    # the surface is a plane: every cell equals the plane at its own centre
    rows, cols = np.indices(a.shape)
    lon = tr.c + (cols + 0.5) * tr.a
    lat = tr.f + (rows + 0.5) * tr.e
    assert np.abs(a - (500.0 + 100.0 * (lon - 70.0) + 50.0 * (lat - 53.0))).max() < 0.5


def test_window_covers_the_bounds_asked_for(tmp_path, monkeypatch):
    monkeypatch.setattr(rasters, 'CACHE', str(tmp_path / 'cache'))
    _tile(str(tmp_path / 't.tif'), 69.0, 54.0, lambda lon, lat: 7.0)
    a, tr, _, _ = rasters.cutout('test', 'k', (69.303, 53.303, 69.507, 53.509), lambda lat, lon: str(tmp_path / 't.tif'))
    assert tr.c <= 69.303 and tr.f >= 53.509
    assert tr.c + a.shape[1] * tr.a >= 69.507 and tr.f + a.shape[0] * tr.e <= 53.303
