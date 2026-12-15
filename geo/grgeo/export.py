"""Writes one geodatabase, schema 1 (LOCATIONS_PLAN.md section 7).

    manifest.json            what this is, where, from which sources, and the hash of everything else
    stats.json               counts, what was skipped and why, override entries that matched nothing
    cells/<cx>_<cz>.json.gz  the features, in 200 m cells; a feature lies in the cell of its first point
    rasters/                 heights (16-bit, little-endian, gzip), surface classes (8-bit PNG), canopy heights
    roads.graph.json         the centre-line graph
    labels.json              names with positions
    landmarks.json           the objects made by hand: anchor, what they replace, where their model is

Axes: a 2-D point is [east, north] in metres from the origin; a road's centre point is [east, north, height above
sea level]; `x` and `z` of trees, points and labels are east and north (Unity's X and Z).
Nothing here depends on the clock or on the order things were read in: the same input gives the same bytes.
"""
import gzip
import hashlib
import io
import json
import math
import os
import shutil
import time

import numpy as np
from PIL import Image
from scipy import ndimage

from . import nature, terrain

SCHEMA = 1
CLIFF_REACH_M = 120.0       # how far from the sea a steep shore is drawn as rock
CLIFF_SLOPE = 0.15           # and how steep it must be (the 30 m elevation model flattens a cliff to this)
GENERATOR = 'grgeo 0.1'
CLASSES = ['ground', 'carriageway', 'sidewalk', 'footway', 'median', 'building', 'water', 'grass', 'forest', 'bare', 'crop', 'yard',
           'shrub', 'paved', 'wetland', 'rock', 'snow', 'sand', 'park', 'scree', 'cliff']
WORLDCOVER = {10: 'forest', 20: 'shrub', 30: 'grass', 40: 'crop', 50: 'yard', 60: 'bare', 70: 'snow', 80: 'water', 90: 'wetland', 95: 'wetland', 100: 'grass'}
AREA_CLASS = {'park': 'park', 'square': 'paved', 'parking': 'paved', 'wood': 'forest', 'grass': 'grass', 'pitch': 'grass', 'playground': 'park',
              'sand': 'sand', 'rock': 'rock', 'scrub': 'shrub', 'cemetery': 'park', 'plain': 'ground'}


def dumps(obj):
    return json.dumps(obj, ensure_ascii=False, sort_keys=True, separators=(',', ':')).encode('utf-8')


def gz(data):
    buf = io.BytesIO()
    with gzip.GzipFile(filename='', mode='wb', fileobj=buf, compresslevel=9, mtime=0) as f:
        f.write(data)
    return buf.getvalue()


_WRITTEN = set()


def _retry(action):
    """Windows may hold a file for a moment (the Unity editor importing it, a scanner): try again for ten seconds."""
    for attempt in range(40):
        try:
            return action()
        except OSError:
            if attempt == 39:
                raise
            time.sleep(0.25)


def _write(path, data):
    """Writes a file unless it already holds exactly these bytes (so an unchanged file is not imported again)."""
    os.makedirs(os.path.dirname(path), exist_ok=True)
    _WRITTEN.add(os.path.abspath(path))
    if os.path.exists(path):
        try:
            with open(path, 'rb') as f:
                if f.read() == data:
                    return
        except OSError:
            pass

    def put():
        tmp = path + '.tmp'
        with open(tmp, 'wb') as f:
            f.write(data)
        os.replace(tmp, path)
    _retry(put)


def _sweep(out_dir):
    """Removes the cell and raster files of an earlier build that this build did not write, with Unity's .meta beside them."""
    for name in ('cells', 'rasters'):
        folder = os.path.join(out_dir, name)
        if not os.path.isdir(folder):
            continue
        for f in sorted(os.listdir(folder)):
            full = os.path.abspath(os.path.join(folder, f))
            if f.endswith('.meta') or f.endswith('.tmp') or full in _WRITTEN:
                continue
            _retry(lambda: os.remove(full))
            if os.path.exists(full + '.meta'):
                _retry(lambda: os.remove(full + '.meta'))


def content_hash(out_dir):
    """SHA-256 over every file but the manifest: the relative path and the file's own hash, in sorted order."""
    h = hashlib.sha256()
    names = []
    for folder, _, files in os.walk(out_dir):
        for name in files:
            rel = os.path.relpath(os.path.join(folder, name), out_dir).replace('\\', '/')
            if rel != 'manifest.json' and not rel.endswith('.meta') and not rel.endswith('.tmp'):
                names.append(rel)
    for rel in sorted(names):
        with open(os.path.join(out_dir, rel), 'rb') as f:
            h.update(rel.encode('utf-8') + b'\0' + hashlib.sha256(f.read()).hexdigest().encode('ascii') + b'\n')
    return h.hexdigest()


def _height_raster(a):
    lo = math.floor(float(a.min()))
    unit = 0.01 if float(a.max()) - lo < 650.0 else 0.1
    q = np.clip(np.round((a - lo) / unit), 0, 65535).astype('<u2')
    return q.tobytes(), {'min_height': lo, 'unit_m': unit, 'type': 'uint16 little-endian, gzip; height = min_height + value * unit_m; row 0 is the north edge'}


def surface(layers, x0, y0, x1, y1, step):
    """Surface classes over a box (row 0 = north)."""
    nx, ny = int(round((x1 - x0) / step)), int(round((y1 - y0) / step))
    idx = {c: i for i, c in enumerate(CLASSES)}
    out = np.zeros((ny, nx), dtype='uint8')
    cover = layers.get('landcover_at')
    if cover is not None:
        xs = x0 + (np.arange(nx) + 0.5) * step
        ys = y1 - (np.arange(ny) + 0.5) * step
        gx, gy = np.meshgrid(xs, ys)
        wild = layers.get('nature')
        wc = cover(*nature.jitter(gx, gy)) if wild else cover(gx, gy)
        for code, cls in WORLDCOVER.items():
            out[wc == code] = idx[cls]

    def paint(polygons, cls):
        if polygons:
            out[terrain.box_mask(polygons, x0, y1, step, nx, ny)] = idx[cls]

    # a shore that rises steeply out of the sea is bare rock (Aktau's cliffs), whatever the land cover calls it
    seas = [(w['outer'], w['holes']) for w in layers['water'] if w.get('kind') == 'sea' and 'outer' in w]
    if seas and layers.get('heights') is not None:
        xs = x0 + (np.arange(nx) + 0.5) * step
        ys = y1 - (np.arange(ny) + 0.5) * step
        gx, gy = np.meshgrid(xs, ys)
        h = np.asarray(layers['heights'].sample(gx.ravel(), gy.ravel())).reshape(ny, nx)
        dz, dx = np.gradient(h, step)
        sea = terrain.box_mask(seas, x0, y1, step, nx, ny)
        if sea.any():
            near = ndimage.binary_dilation(sea, iterations=max(1, int(round(CLIFF_REACH_M / step)))) & ~sea
            out[near & (np.hypot(dx, dz) >= CLIFF_SLOPE)] = idx['rock']

    for kind in sorted(set(AREA_CLASS)):
        paint([(a['outer'], a['holes']) for a in layers['areas'] if a['kind'] == kind], AREA_CLASS[kind])
    if layers.get('nature') and cover is not None:
        nature.paint(out, gx, gy, layers['heights'].sample(gx, gy), step, layers['nature'], idx)
    paint([(w['outer'], w['holes']) for w in layers['water'] if 'outer' in w], 'water')
    from shapely.geometry import LineString
    for w in layers['water']:
        if 'path' in w and w['width'] >= step:
            paint(terrain.shapes_of(LineString(w['path']).buffer(w['width'] / 2.0, cap_style=2)), 'water')
    s0 = layers['streets'].surfaces.get(0)
    if s0:
        paint(terrain.shapes_of(s0['sidewalk']), 'sidewalk')
        paint(terrain.shapes_of(s0['footway']), 'footway')
        paint(terrain.shapes_of(s0['median']), 'median')
        paint(terrain.shapes_of(s0['carriageway']), 'carriageway')
    paint([(b['outer'], b['holes']) for b in layers['buildings'] if not b['part']], 'building')
    return out


def _png(a):
    buf = io.BytesIO()
    Image.fromarray(a, 'L').save(buf, format='PNG', optimize=False, compress_level=9)
    return buf.getvalue()


def write(loc, layers, out_dir):
    """layers: buildings, streets (Streets), trees, features {water, lines, points, areas, labels}, heights, canopy (array, step) or None,
    landcover_at or None, stats, sources. Returns the content hash."""
    cfg = layers['cfg']
    _WRITTEN.clear()
    os.makedirs(out_dir, exist_ok=True)
    feats = layers['features']
    flat = dict(layers, water=feats['water'], areas=feats['areas'])
    cell = float(cfg['cell_m']) * (1.0 if loc.ring_radius <= 3000 else 4.0)      # a 10 km Ring in 200 m cells would be ten thousand files
    cells = {}

    def put(kind, item, x, y):
        key = (int(math.floor(x / cell)), int(math.floor(y / cell)))
        cells.setdefault(key, {}).setdefault(kind, []).append(item)

    for b in layers['buildings']:
        put('buildings', b, b['outer'][0][0], b['outer'][0][1])
    for r in layers['streets'].roads:
        put('roads', r, r['centre'][0][0], r['centre'][0][1])
    for t in layers['trees']:
        put('trees', t, t['x'], t['z'])
    for r in layers.get('rocks') or []:
        put('rocks', r, r['x'], r['z'])
    for p in feats['points']:
        put('points', p, p['x'], p['z'])
    for l in feats['lines']:
        put('lines', l, l['path'][0][0], l['path'][0][1])
    for w in feats['water']:
        first = (w.get('path') or w.get('outer'))[0]
        put('water', w, first[0], first[1])
    for a in feats['areas']:
        put('areas', a, a['outer'][0][0], a['outer'][0][1])
    for (cx, cz), content in cells.items():
        _write(os.path.join(out_dir, 'cells', '%d_%d.json.gz' % (cx, cz)), gz(dumps(content)))

    h = layers['heights']
    minx, miny, maxx, maxy = loc.core.bounds
    pad = 50.0
    core_box = (math.floor(minx - pad), math.floor(miny - pad), math.ceil(maxx + pad), math.ceil(maxy + pad))
    ring_step = max(4.0, math.ceil(loc.ring_radius / 625.0))
    ring_half = math.ceil(loc.ring_radius / ring_step) * ring_step
    rasters = {}

    def height(name, box, step):
        a = h.raster(box[0], box[1], box[2], box[3], step)
        data, meta = _height_raster(a)
        _write(os.path.join(out_dir, 'rasters', name + '.r16.gz'), gz(data))
        rasters[name] = dict(meta, file='rasters/%s.r16.gz' % name, west=box[0], south=box[1], step_m=step, width=a.shape[1], height=a.shape[0])

    def classes(name, box, step):
        a = surface(flat, box[0], box[1], box[2], box[3], step)
        _write(os.path.join(out_dir, 'rasters', name + '.png'), _png(a))
        rasters[name] = {'file': 'rasters/%s.png' % name, 'west': box[0], 'south': box[1], 'step_m': step, 'width': a.shape[1], 'height': a.shape[0],
                         'type': '8-bit grey PNG; the value is an index into surface_classes; row 0 is the north edge'}

    height('height_core', core_box, 1.0)
    height('height_ring', (-ring_half, -ring_half, ring_half, ring_half), ring_step)
    classes('surface_core', core_box, 1.0)
    classes('surface_ring', (-ring_half, -ring_half, ring_half, ring_half), ring_step)
    if h.far is not None:
        data, meta = _height_raster(h.far)
        _write(os.path.join(out_dir, 'rasters', 'height_far.r16.gz'), gz(data))
        rasters['height_far'] = dict(meta, file='rasters/height_far.r16.gz', west=-h.far_half, south=-h.far_half, step_m=h.far_step, width=h.far.shape[1], height=h.far.shape[0])
        if layers.get('nature'):
            a = nature.far_surface(h.far, h.far_half, h.far_step, layers['nature'], {c: i for i, c in enumerate(CLASSES)})
            _write(os.path.join(out_dir, 'rasters', 'surface_far.png'), _png(a))
            rasters['surface_far'] = {'file': 'rasters/surface_far.png', 'west': -h.far_half, 'south': -h.far_half, 'step_m': h.far_step, 'width': a.shape[1], 'height': a.shape[0],
                                      'type': '8-bit grey PNG; the value is an index into surface_classes; row 0 is the north edge'}
    if layers.get('canopy') is not None:
        a, step = layers['canopy']
        k = max(1, int(round(4.0 / step)))
        n = (a.shape[0] // k) * k
        coarse = a[:n, :n].reshape(n // k, k, n // k, k).max(axis=(1, 3))
        q = np.clip(np.round(coarse * 10.0), 0, 65535).astype('<u2')
        half = a.shape[0] * step / 2.0
        _write(os.path.join(out_dir, 'rasters', 'canopy.r16.gz'), gz(q.tobytes()))
        rasters['canopy'] = {'file': 'rasters/canopy.r16.gz', 'west': -half, 'south': half - n * step, 'step_m': step * k, 'width': q.shape[1], 'height': q.shape[0],
                             'min_height': 0, 'unit_m': 0.1, 'type': 'uint16 little-endian, gzip; canopy height above ground, the highest in each cell; row 0 is the north edge'}

    _write(os.path.join(out_dir, 'roads.graph.json'), dumps(layers['streets'].graph))
    _write(os.path.join(out_dir, 'labels.json'), dumps(feats['labels']))
    _write(os.path.join(out_dir, 'landmarks.json'), dumps(layers.get('landmarks', [])))
    _write(os.path.join(out_dir, 'stats.json'), json.dumps(layers['stats'], ensure_ascii=False, sort_keys=True, indent=1).encode('utf-8'))

    proj = loc.projection
    _sweep(out_dir)
    manifest = {
        'schema': SCHEMA, 'generator': GENERATOR, 'id': loc.id, 'kind': loc.kind, 'name': loc.names,
        'origin': {'lat': loc.origin[0], 'lon': loc.origin[1], 'alt_msl': round(float(h.sample(0.0, 0.0)), 2)},
        'axes': 'east, north in metres from the origin; heights in metres above sea level',
        'zones': {'core': [[round(x, 2), round(y, 2)] for x, y in list(loc.core.exterior.coords)[:-1]],
                  'core_latlon': [[round(v, 7) for v in proj.to_latlon(x, y)] for x, y in list(loc.core.exterior.coords)[:-1]],
                  'core_area_m2': round(loc.core.area, 1), 'ring_radius_m': loc.ring_radius, 'far_radius_m': loc.far_radius},
        'cell_m': cell, 'cells': [[cx, cz] for cx, cz in sorted(cells)],
        'rasters': rasters, 'surface_classes': CLASSES,
        'sources': layers.get('sources', []),
        'counts': layers['stats']['counts'],
        'content_hash': content_hash(out_dir),
    }
    if layers.get('nature'):
        manifest['look'] = layers['nature']['look']
    _write(os.path.join(out_dir, 'manifest.json'), json.dumps(manifest, ensure_ascii=False, sort_keys=True, indent=1).encode('utf-8'))
    return manifest['content_hash']
