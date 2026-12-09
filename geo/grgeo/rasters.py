"""Cut-outs of the open raster sources, read as windows from cloud-optimised files (no whole-tile downloads).

Every cut-out is cached as a GeoTIFF under geo/cache/<source>/ and its source URL(s) returned, for the lock file.
"""
import math
import os

import numpy as np
import rasterio
from rasterio.merge import merge
from rasterio.windows import from_bounds

CACHE = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', 'cache'))
ENV = dict(GDAL_DISABLE_READDIR_ON_OPEN='EMPTY_DIR', CPL_VSIL_CURL_ALLOWED_EXTENSIONS='.tif', GDAL_HTTP_MAX_RETRY='4', GDAL_HTTP_RETRY_DELAY='2')


def copernicus_url(lat, lon):
    ns = 'N' if lat >= 0 else 'S'
    ew = 'E' if lon >= 0 else 'W'
    name = 'Copernicus_DSM_COG_10_%s%02d_00_%s%03d_00_DEM' % (ns, abs(lat), ew, abs(lon))
    return 'https://copernicus-dem-30m.s3.amazonaws.com/%s/%s.tif' % (name, name)


def worldcover_url(lat, lon):
    la, lo = (lat // 3) * 3, (lon // 3) * 3
    return 'https://esa-worldcover.s3.eu-central-1.amazonaws.com/v200/2021/map/ESA_WorldCover_10m_2021_v200_%s%02d%s%03d_Map.tif' % (
        'N' if la >= 0 else 'S', abs(la), 'E' if lo >= 0 else 'W', abs(lo))


def _tiles(bounds, url_of):
    w, s, e, n = bounds
    urls = []
    for lat in range(math.floor(s), math.floor(n) + 1):
        for lon in range(math.floor(w), math.floor(e) + 1):
            u = url_of(lat, lon)
            if u not in urls:
                urls.append(u)
    return urls


def _snap(bounds, src):
    """The bounds grown outward to the edges of the source's own cells. Without this, a window whose edge cuts a cell
    comes back from `merge` with a last row or column of zeros (found in L0 at Burabay and Medeu)."""
    t = src.transform
    w, s, e, n = bounds
    c0, c1 = math.floor((w - t.c) / t.a + 1e-9), math.ceil((e - t.c) / t.a - 1e-9)
    r0, r1 = math.floor((n - t.f) / t.e + 1e-9), math.ceil((s - t.f) / t.e - 1e-9)
    return (t.c + c0 * t.a, t.f + r1 * t.e, t.c + c1 * t.a, t.f + r0 * t.e)


def cutout(source, key, bounds, url_of):
    """bounds = (west, south, east, north) in degrees. Returns (array, transform, crs, urls)."""
    folder = os.path.join(CACHE, source)
    os.makedirs(folder, exist_ok=True)
    path = os.path.join(folder, key + '.tif')
    urls = _tiles(bounds, url_of)
    if not os.path.exists(path):
        with rasterio.Env(**ENV):
            parts = []
            for u in urls:
                src = rasterio.open(u)
                parts.append(src)
            data, transform = merge(parts, bounds=_snap(bounds, parts[0]))
            profile = parts[0].profile.copy()
            profile.update(driver='GTiff', height=data.shape[1], width=data.shape[2], transform=transform, compress='deflate', tiled=False)
            profile.pop('blockxsize', None)
            profile.pop('blockysize', None)
            with rasterio.open(path, 'w', **profile) as dst:
                dst.write(data)
            for p in parts:
                p.close()
    with rasterio.open(path) as src:
        return src.read(1), src.transform, src.crs, urls


def dem(key, bounds):
    return cutout('copernicus-dem-30m', key, bounds, copernicus_url)


def worldcover(key, bounds):
    return cutout('esa-worldcover', key, bounds, worldcover_url)


def bounds_around(lat, lon, radius_m):
    dlat = radius_m / 111320.0
    dlon = radius_m / (111320.0 * math.cos(math.radians(lat)))
    return (lon - dlon, lat - dlat, lon + dlon, lat + dlat)


CANOPY = 'https://dataforgood-fb-data.s3.amazonaws.com/forests/v1/alsgedi_global_v6_float/'


def canopy(key, bounds):
    """Meta + WRI canopy height, 1 m, as a window in EPSG:3857. Returns (array in metres, transform, crs, urls), or None where no tile covers it."""
    import json
    import urllib.request
    from pyproj import Transformer
    from shapely.geometry import box, shape
    folder = os.path.join(CACHE, 'canopy-height')
    os.makedirs(folder, exist_ok=True)
    path = os.path.join(folder, key + '.tif')
    index = os.path.join(folder, 'tiles.geojson')
    if not os.path.exists(index):
        urllib.request.urlretrieve(CANOPY + 'tiles.geojson', index)
    want = box(*bounds)
    tiles = [f['properties']['tile'] for f in json.load(open(index))['features'] if shape(f['geometry']).intersects(want)]
    if not tiles:
        return None
    urls = [CANOPY + 'chm/%s.tif' % t for t in tiles]
    if not os.path.exists(path):
        tr = Transformer.from_crs(4326, 3857, always_xy=True)
        w, s = tr.transform(bounds[0], bounds[1])
        e, n = tr.transform(bounds[2], bounds[3])
        with rasterio.Env(**ENV):
            parts = [rasterio.open(u) for u in urls]
            data, transform = merge(parts, bounds=_snap((w, s, e, n), parts[0]))
            profile = parts[0].profile.copy()
            profile.update(driver='GTiff', height=data.shape[1], width=data.shape[2], transform=transform, compress='deflate', tiled=False)
            profile.pop('blockxsize', None)
            profile.pop('blockysize', None)
            with rasterio.open(path, 'w', **profile) as dst:
                dst.write(data)
            for p in parts:
                p.close()
    with rasterio.open(path) as src:
        return src.read(1), src.transform, src.crs, urls


def latlon_of(proj, x, y):
    """Latitude and longitude of local metres, for arrays. Exact on a 1 km lattice and bilinear between (under 5 cm off)."""
    from scipy import ndimage
    x, y = np.asarray(x, dtype='float64'), np.asarray(y, dtype='float64')
    step = 1000.0
    x0, y0 = math.floor(x.min() / step) * step, math.floor(y.min() / step) * step
    nx, ny = int(math.ceil((x.max() - x0) / step)) + 2, int(math.ceil((y.max() - y0) / step)) + 2
    lat, lon = np.zeros((ny, nx)), np.zeros((ny, nx))
    for j in range(ny):
        for i in range(nx):
            lat[j, i], lon[j, i] = proj.to_latlon(x0 + i * step, y0 + j * step)
    coords = [(y - y0) / step, (x - x0) / step]
    return ndimage.map_coordinates(lat, coords, order=1), ndimage.map_coordinates(lon, coords, order=1)


def sampler(array, transform, crs, proj, order=1):
    """f(x, y) -> the raster's values at local metres. order 1 = bilinear (heights), 0 = nearest (classes)."""
    from scipy import ndimage
    mercator = crs is not None and '3857' in str(crs)

    def at(x, y):
        lat, lon = latlon_of(proj, x, y)
        if mercator:
            px = 6378137.0 * np.radians(lon)
            py = 6378137.0 * np.log(np.tan(np.pi / 4.0 + np.radians(lat) / 2.0))
        else:
            px, py = lon, lat
        col = (px - transform.c) / transform.a - 0.5
        row = (py - transform.f) / transform.e - 0.5
        return ndimage.map_coordinates(array, [row, col], order=order, mode='nearest')
    return at
