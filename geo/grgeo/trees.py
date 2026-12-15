"""Trees: mapped ones, mapped rows, peaks of the canopy-height map, and stand-ins where the data are empty.

The L0 nature spike found the canopy map nearly empty at Burabay, a pine forest; so the function must work with no
canopy data at all, and then plants stand-in trees ('look') where the land cover or the map says forest.
"""
import math

import numpy as np
from scipy import ndimage
from shapely.geometry import LineString

from .buildings import number
from .features import stable
from .terrain import mask_of, shapes_of

SOURCES = ('map', 'map_row', 'canopy', 'look')
WALK = ('footway', 'path', 'steps', 'cycleway')


def _tree(x, y, height, source, cfg, species=None, oid=None):
    sp = species or cfg['trees']['species'][int(stable('species', round(x, 1), round(y, 1)) * len(cfg['trees']['species']))]
    t = {'x': round(float(x), 2), 'z': round(float(y), 2), 'height': round(float(height), 1), 'crown': round(float(min(12.0, max(2.0, height * 0.55))), 1),
         'species': sp, 'source': source}
    if oid:
        t['id'] = oid
    return t


def _default_height(x, y):
    return 7.0 + 6.0 * stable('height', round(x, 1), round(y, 1))


def build(raw, canopy, buildings, streets, cfg, half=None, forest=None, water=(), patchy=False):
    """canopy: None or (heights in metres on a grid of `step` metres covering -half..half, row 0 = north, step).
    forest: None or (bool grid, step, extent) of cells that are forest by land cover; stand-ins go there only when
    the canopy map shows nothing; with `patchy`, in every forest cell that has no canopy within 30 m. Returns (trees sorted by position, counts)."""
    tc = cfg['trees']
    out = []
    for t in raw.trees:
        h = number(t['tags'].get('height'), 1, 80) or _default_height(t['x'], t['y'])
        sp = (t['tags'].get('species') or t['tags'].get('genus') or '').lower() or None
        out.append(_tree(t['x'], t['y'], h, 'map', cfg, None if not sp or len(sp) > 40 else sp, t['id']))
    for row in raw.tree_rows:
        line = LineString(row['path'])
        for k in range(int(line.length / tc['row_spacing_m'] + 0.01) + 1):
            p = line.interpolate(min(k * tc['row_spacing_m'], line.length))
            out.append(_tree(p.x, p.y, _default_height(p.x, p.y), 'map_row', cfg, oid='%s:%d' % (row['id'], k)))
    counts = {'map': len(raw.trees), 'map_row': len(out) - len(raw.trees), 'canopy': 0, 'look': 0, 'canopy_share_over_min': None}

    def blocked(step, n, h):
        polys = [(b['outer'], b.get('holes') or []) for b in buildings]
        m = mask_of(polys, h, step, n)
        m = ndimage.binary_dilation(m, iterations=max(1, int(round(1.5 / step))))
        # what the canopy map shows over water is a bank's trees leaning out, reeds, or an islet that comes and goes
        m |= mask_of([(w['outer'], w.get('holes') or []) for w in water if 'outer' in w], h, step, n)
        for level, s in streets.surfaces.items():
            if level == 0:
                m |= mask_of(shapes_of(s['carriageway']), h, step, n)
        return m

    if canopy is not None:
        a, step = canopy
        n = a.shape[0]
        chalf = n * step / 2.0
        counts['canopy_share_over_min'] = round(float((a >= tc['min_canopy_m']).mean()), 4)
        win = max(3, int(round(5.0 / step)) | 1)
        sm = ndimage.gaussian_filter(a.astype('float64'), 1.0 / step) if step < 2 else a.astype('float64')
        peak = (sm == ndimage.maximum_filter(sm, size=win)) & (a >= tc['min_canopy_m']) & ~blocked(step, n, chalf)
        rows, cols = np.nonzero(peak)
        have = {(round(t['x'] / 3.0), round(t['z'] / 3.0)) for t in out}
        last = {}
        for r_, c_ in zip(rows.tolist(), cols.tolist()):
            x, y = (c_ + 0.5) * step - chalf, chalf - (r_ + 0.5) * step
            if half is not None and math.hypot(x, y) > half:
                continue
            key = (round(x / 3.0), round(y / 3.0))
            if key in have or key in last:          # a mapped tree stands here, or a flat-topped crown gave two peaks
                continue
            last[key] = 1
            out.append(_tree(x, y, float(a[r_, c_]), 'canopy', cfg))
            counts['canopy'] += 1
    empty = canopy is None or (counts['canopy_share_over_min'] or 0.0) < 0.01
    if forest is not None and (empty or patchy):
        grid, step, fhalf = forest
        n = grid.shape[0]
        if not empty:
            a, cstep = canopy
            tall = ndimage.binary_dilation(a[::5, ::5] >= tc['min_canopy_m'], iterations=max(1, int(round(30.0 / (5 * cstep)))))
            c = (np.arange(n) + 0.5) * step - fhalf
            gx, gy = np.meshgrid(c, -c)
            chalf = a.shape[0] * cstep / 2.0
            row, col = ((chalf - gy) / (5 * cstep)).astype(int), ((gx + chalf) / (5 * cstep)).astype(int)
            ok = (row >= 0) & (col >= 0) & (row < tall.shape[0]) & (col < tall.shape[1])
            seen = np.ones_like(grid)
            seen[ok] = tall[row[ok], col[ok]]
            grid = grid & ~seen
        b = blocked(step, n, fhalf)
        rows, cols = np.nonzero(grid & ~b)
        for r_, c_ in zip(rows.tolist(), cols.tolist()):
            cx, cy = (c_ + 0.5) * step - fhalf, fhalf - (r_ + 0.5) * step
            if stable('keep', c_, r_) > 0.7:
                continue
            x = cx + (stable('dx', c_, r_) - 0.5) * step
            y = cy + (stable('dy', c_, r_) - 0.5) * step
            out.append(_tree(x, y, 12.0 + 10.0 * stable('h', c_, r_), 'look', cfg, species='pine' if stable('sp', c_, r_) < 0.7 else 'birch'))
            counts['look'] += 1
    out.sort(key=lambda t: (t['x'], t['z'], t['source']))
    return out, counts
