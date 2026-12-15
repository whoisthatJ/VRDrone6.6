"""Natural places: what a 30 m elevation model and a 10 m land cover cannot show (LOCATIONS_PLAN.md section 10).

Everything here is made by rule from the source data and from noise that depends only on the place (east, north), so a
build is repeatable. The shape of the land stays the source's: the detail is limited, and `tolerance` measures it
against the elevation model at the model's own resolution. Nothing here is a survey of a real rock.
"""
import math

import numpy as np
from scipy import ndimage

from .features import stable

TOLERANCE_M = 3.0            # the finished ground may stray this far from the model, RMS over the hero area (LOCATIONS_PLAN.md §10)
SOURCE_M = 30.0              # the elevation model's own sample spacing
CARVE_STEP = 8.0             # the grid on which water is run over the land to cut its gullies
ROCK_MAX = 6500


def settings(loc, cfg):
    """The numbers of one natural place: the common ones with its own over them; None for a city."""
    if loc.kind != 'nature':
        return None
    n = cfg['nature']
    out = dict(n['common'])
    out.update(n['sites'].get(loc.id, {}))
    return out


# ---------- noise ----------

def _hash(ix, iy, seed):
    """Whole numbers to [0, 1), the same on every PC."""
    a = (ix.astype('int64') * 374761393 + iy.astype('int64') * 668265263 + int(seed) * 1442695041) & 0xFFFFFFFF
    a = ((a ^ (a >> 13)) * 1274126177) & 0xFFFFFFFF
    a = ((a ^ (a >> 16)) * 2246822519) & 0xFFFFFFFF
    return ((a ^ (a >> 15)) & 0xFFFFFF) / 16777216.0


def noise(x, y, wave, seed=0):
    """Smooth noise, about -1..1, with bumps about `wave` metres apart.

    Slopes, not heights, are drawn at the lattice points, and the lattice of each seed is turned its own way: with
    plain heights the creases ran north and east, and the rock looked like brickwork."""
    x, y = np.asarray(x, dtype='float64') / wave, np.asarray(y, dtype='float64') / wave
    turn = 0.6 + 1.3 * (int(seed) % 97)
    u, v = x * math.cos(turn) - y * math.sin(turn), x * math.sin(turn) + y * math.cos(turn)
    iu, iv = np.floor(u), np.floor(v)
    fu, fv = u - iu, v - iv

    def corner(a, b):
        g = _hash(iu + a, iv + b, seed) * 2.0 * math.pi
        return np.cos(g) * (fu - a) + np.sin(g) * (fv - b)
    su, sv = fu * fu * fu * (fu * (fu * 6 - 15) + 10), fv * fv * fv * (fv * (fv * 6 - 15) + 10)
    low, high = corner(0, 0), corner(0, 1)
    low, high = low + (corner(1, 0) - low) * su, high + (corner(1, 1) - high) * su
    return np.clip((low + (high - low) * sv) * 1.6, -1.0, 1.0)


def fbm(x, y, wave, octaves, seed=0):
    out, amp, total = 0.0, 1.0, 0.0
    for k in range(octaves):
        out = out + amp * noise(x, y, wave / 2.0 ** k, seed + 17 * k)
        total += amp
        amp *= 0.5
    return out / total


def ridged(x, y, wave, octaves, seed=0):
    """Noise with sharp crests, -1..1: broken rock."""
    out, amp, total = 0.0, 1.0, 0.0
    for k in range(octaves):
        out = out + amp * (1.0 - 2.0 * np.abs(noise(x, y, wave / 2.0 ** k, seed + 29 * k)))
        total += amp
        amp *= 0.5
    return out / total


def ramp(v, lo, hi):
    t = np.clip((v - lo) / (hi - lo), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


# ---------- the ground ----------

def gullies(h, step):
    """How deep running water has cut each cell: 0 on a crest, growing with the land that drains through it.

    Every cell gives its water to the lowest of its eight neighbours, the highest cell first."""
    ny, nx = h.shape
    p = np.pad(h, 1, constant_values=np.inf)
    best, to = np.zeros_like(h), np.full(h.shape, -1, dtype='int64')
    index = np.arange(ny * nx).reshape(ny, nx)
    for dr, dc in ((-1, -1), (-1, 0), (-1, 1), (0, -1), (0, 1), (1, -1), (1, 0), (1, 1)):
        fall = (h - p[1 + dr:1 + dr + ny, 1 + dc:1 + dc + nx]) / (step * math.hypot(dr, dc))
        better = fall > best
        best[better] = fall[better]
        to[better] = (index + dr * nx + dc)[better]
    area = [1.0] * (ny * nx)
    target = to.ravel().tolist()
    for i in np.argsort(-h, axis=None, kind='stable').tolist():
        t = target[i]
        if t >= 0:
            area[t] += area[i]
    a = np.array(area).reshape(ny, nx) * step * step
    return np.log1p(a / 600.0) * np.clip(best, 0.0, 1.0)


class Detail:
    """Metres added to the smoothed ground at any place, less near water, streets and buildings (`calm`)."""

    def __init__(self, heights, n, calm=()):
        from . import terrain
        self.n, self.half, self.step = n, heights.half, heights.step
        w = heights.work
        gy, gx = np.gradient(w, heights.step)
        self.slope = np.hypot(gx, gy)
        self.base = w
        size = w.shape[0]
        keep = terrain.mask_of(calm, heights.half, heights.step, size) if calm else np.zeros_like(w, dtype=bool)
        near, full = n['calm_m']
        self.weight = ramp(ndimage.distance_transform_edt(~keep) * heights.step, near, full) if keep.any() else np.ones_like(w)
        self.edge = heights.half
        # canyon walls: the model's slope stood up round its middle height, as far as the tolerance allows
        self.wall = np.zeros_like(w)
        if n['steepen'] > 1.0:
            k = 2 * int(round(n['steepen_reach_m'] / heights.step)) + 1
            foot = ndimage.gaussian_filter(ndimage.minimum_filter(w, size=k), k / 6.0)
            top = ndimage.gaussian_filter(ndimage.maximum_filter(w, size=k), k / 6.0)
            rise = np.maximum(top - foot, 1e-6)
            t = np.clip((w - foot) / rise, 0.0, 1.0)
            s = np.clip((t - 0.5) * n['steepen'] + 0.5, 0.0, 1.0)
            self.wall = (s - t) * rise * ramp(rise, n['steepen_reach_m'] * 0.5, n['steepen_reach_m'] * 0.9)
        # gullies, on their own grid: the land with its broken rock on it, so that the water finds crooked ways
        m = int(2 * heights.half / CARVE_STEP)
        c = (np.arange(m) + 0.5) * CARVE_STEP
        gx, gy = np.meshgrid(c - heights.half, heights.half - c)
        rough = self._at(w + self.wall, gx, gy) + 2.5 * fbm(gx, gy, 70.0, 3, 5)
        cut = gullies(rough, CARVE_STEP)
        cut = cut - ndimage.gaussian_filter(cut, 60.0 / CARVE_STEP)      # what is cut here is heaped up there: no land is lost
        self.cut = ndimage.gaussian_filter(cut, 0.6)
        self.cut_step = CARVE_STEP

    def _at(self, a, x, y, step=None):
        s = step or self.step
        return ndimage.map_coordinates(a, [(self.half - np.asarray(y)) / s - 0.5, (np.asarray(x) + self.half) / s - 0.5], order=1, mode='nearest')

    def __call__(self, x, y):
        n = self.n
        x, y = np.asarray(x, dtype='float64'), np.asarray(y, dtype='float64')
        s = self._at(self.slope, x, y)
        rock = ramp(s, math.tan(math.radians(n['rock_deg'][0])), math.tan(math.radians(n['rock_deg'][1])))
        wx, wy = x + 6.0 * noise(x, y, 37.0, 91), y + 6.0 * noise(x, y, 37.0, 92)
        d = n['soft_m'] * (0.3 + np.minimum(s, 1.0)) * fbm(x, y, 45.0, 4, 1)
        d = d + n['rock_m'] * rock * ridged(wx, wy, n['rock_wave_m'], 5, 2)
        if n['flute_m'] > 0:
            # a wall of soft rock is cut into buttresses and clefts: deep narrow cuts, broad fronts
            d = d - n['flute_m'] * ramp(s, 0.25, 0.6) * (ramp(1.0 - np.abs(noise(wx, wy, 42.0, 15)), 0.7, 1.0) - 0.3)
        d = d - n['gully_m'] * self._at(self.cut, x, y, self.cut_step)
        d = d + self._at(self.wall, x, y) * (1.0 + 0.35 * noise(x, y, 28.0, 7))
        if n['strata_m'] > 0:
            # beds of hard and soft rock: each hard bed stands as a small wall, each soft one lies back as a ledge
            h = self._at(self.base, x, y) + d + 1.5 * noise(x, y, 160.0, 11)
            # beds of different thickness (the height itself is bent), standing out here and worn away there
            t = h / n['strata_m'] + 0.9 * noise(h, np.zeros_like(h), 23.0, 12)
            f = t - np.floor(t)
            hard = 0.35 + 0.65 * _hash(np.floor(t), np.zeros_like(t), 13)
            d = d + n['strata_m'] * (ramp(f, 0.3, 0.7) - f) * hard * ramp(s, 0.25, 0.6) * (0.5 + 0.5 * ramp(noise(x, y, 70.0, 14), -0.5, 0.3))
        inside = ramp(self.edge - np.maximum(np.abs(x), np.abs(y)), 0.0, 200.0)      # none where the wide model takes over
        return d * self._at(self.weight, x, y) * inside


def tolerance(heights, dem_at, core, keep_off=()):
    """How far the finished ground lies from the elevation model over the hero area, both averaged over the model's own
    30 m samples: {'rms_m', 'rms_before_detail_m', 'worst_m'}. Cells with water, a street or a building are left out."""
    from . import terrain
    x0, y0, x1, y1 = core.bounds
    nx, ny, k = int((x1 - x0) / SOURCE_M), int((y1 - y0) / SOURCE_M), 10
    fine = SOURCE_M / k
    xs, ys = x0 + (np.arange(nx * k) + 0.5) * fine, y1 - (np.arange(ny * k) + 0.5) * fine
    gx, gy = np.meshgrid(xs, ys)
    block = lambda a: a.reshape(ny, k, nx, k).mean(axis=(1, 3))
    off = block(terrain.box_mask(list(keep_off), x0, y1, fine, nx * k, ny * k).astype('float64')) > 0.05
    source = block(np.asarray(dem_at(gx, gy), dtype='float64'))
    done = block(heights.sample(gx, gy))
    detail, heights.detail = heights.detail, None
    plain = block(heights.sample(gx, gy))
    heights.detail = detail
    ok = ~off
    rms = lambda a: round(float(np.sqrt(np.mean((a - source)[ok] ** 2))), 2)
    return {'rms_m': rms(done), 'rms_before_detail_m': rms(plain), 'worst_m': round(float(np.abs(done - source)[ok].max()), 2), 'samples': int(ok.sum())}


# ---------- what lies on it ----------

def _slopes(h, step):
    dz, dx = np.gradient(h, step)
    return np.degrees(np.arctan(np.hypot(dx, dz))), dz          # dz > 0: the land falls to the north (row 0 is north)


def paint(out, gx, gy, h, step, n, idx):
    """Bare rock where it is too steep for soil, scree under it, snow by height and aspect. Changes `out` in place."""
    smooth = ndimage.gaussian_filter(h, max(0.5, 2.0 / step))
    deg, north = _slopes(smooth, step)
    wobble = fbm(gx, gy, 40.0, 4, 31)
    out[out == idx['water']] = idx['scree']          # the real water is painted last, from its outlines: what the land cover saw beside them is a bare shore
    open_ = out != idx['snow']
    if n['scree_deg']:
        loose = fbm(gx, gy, 90.0, 4, 33)
        sparse = np.isin(out, [idx['bare'], idx['grass'], idx['shrub'], idx['rock']])
        out[open_ & sparse & (deg + 5.0 * wobble > n['scree_deg']) & (loose > n['scree_cover'])] = idx['scree']
    out[open_ & (deg + 4.0 * wobble > n['cliff_deg'])] = idx['cliff']
    if n['snow_line_m']:
        line = n['snow_line_m'] + 120.0 * fbm(gx, gy, 350.0, 4, 35) - 200.0 * np.clip(north, -1.0, 1.0)
        out[(h > line) & (deg < 52.0)] = idx['snow']
    return out


def jitter(x, y):
    """Where to read the 10 m land cover for a place, so that its square cells get natural edges."""
    return x + 9.0 * fbm(x, y, 28.0, 3, 41), y + 9.0 * fbm(x, y, 28.0, 3, 42)


def far_surface(h, half, step, n, idx):
    """The wide view's ground by height alone: the land cover is not read that far out."""
    size = h.shape[0]
    c = (np.arange(size) + 0.5) * step - half
    gx, gy = np.meshgrid(c, -c)
    out = np.full(h.shape, idx[n['far'][0][1]], dtype='uint8')
    level = h + 130.0 * fbm(gx, gy, 2500.0, 4, 51)
    for above, cls in n['far'][1:]:
        out[level > above] = idx[cls]
    deg, north = _slopes(h, step)
    if n['snow_line_m']:
        out[h > n['snow_line_m'] + 150.0 * fbm(gx, gy, 1200.0, 4, 35) - 200.0 * np.clip(north, -1.0, 1.0)] = idx['snow']
    out[(deg > n['cliff_deg'] + 4.0) & (out != idx['snow'])] = idx['cliff']
    return out


def _lattice(core, pad, step):
    x0, y0, x1, y1 = core.bounds
    nx, ny = int((x1 - x0 + 2 * pad) / step), int((y1 - y0 + 2 * pad) / step)
    i, j = np.meshgrid(np.arange(nx), np.arange(ny))
    x = x0 - pad + (i + 0.15 + 0.7 * _hash(i, j, 61)) * step
    y = y0 - pad + (j + 0.15 + 0.7 * _hash(i, j, 62)) * step
    return i, j, x, y


def _blocked(polygons, core, pad, step=2.0):
    from . import terrain
    x0, y0, x1, y1 = core.bounds
    x0, y1 = x0 - pad, y1 + pad
    nx, ny = int((x1 + pad - x0) / step), int((y1 - y0 + pad) / step)
    m = terrain.box_mask(polygons, x0, y1, step, nx, ny)

    def at(x, y):
        c = np.clip(((x - x0) / step).astype(int), 0, nx - 1)
        r = np.clip(((y1 - y) / step).astype(int), 0, ny - 1)
        return m[r, c]
    return at


def rocks(heights, core, n, keep_off):
    """Loose rocks and, where the place has them, towers: [{x, z, size, kind, seed}], the same on every run.

    Boulders lie mostly on and under steep ground; their sizes are many small and few large. Towers stand on a
    wall's edges and spurs."""
    pad = 150.0
    i, j, x, y = _lattice(core, pad, n['rock_spacing_m'])
    e = 6.0
    h = heights.sample(x, y)
    hx, hy = heights.sample(x + e, y) - heights.sample(x - e, y), heights.sample(x, y + e) - heights.sample(x, y - e)
    deg = np.degrees(np.arctan(np.hypot(hx, hy) / (2 * e)))
    # the steepest ground up to 45 m uphill of a place: rocks fall from it
    length = np.maximum(np.hypot(hx, hy), 1e-6)
    ux, uy = hx / length, hy / length
    above = np.zeros_like(deg)
    for d in (15.0, 30.0, 45.0):
        a = heights.sample(x + ux * (d + e), y + uy * (d + e)) - heights.sample(x + ux * (d - e), y + uy * (d - e))
        above = np.maximum(above, np.degrees(np.arctan(np.abs(a) / (2 * e))))
    patch = ramp(fbm(x, y, 120.0, 3, 63), -0.35, 0.5)
    chance = n['rock_cover'] * (0.06 + ramp(np.maximum(deg, above), n['cliff_deg'] - 14.0, n['cliff_deg'] + 4.0)) * (0.2 + patch)
    chance = np.where(deg > 62.0, 0.0, chance)
    off = _blocked(keep_off, core, pad)(x, y)
    take = (_hash(i, j, 64) < chance) & ~off
    u = _hash(i, j, 65)
    lo, hi = n['rock_size_m']
    size = np.minimum(lo * (1.0 - u) ** (-0.6), hi)
    out = []
    for r, c in zip(*np.nonzero(take)):
        out.append({'x': round(float(x[r, c]), 2), 'z': round(float(y[r, c]), 2), 'size': round(float(size[r, c]), 2), 'kind': n['rock_kind'], 'seed': int(u[r, c] * 99999)})
    if len(out) > ROCK_MAX:
        # the largest are the ones a pilot sees
        out = sorted(out, key=lambda r: (-r['size'], r['x'], r['z']))[:ROCK_MAX]
    towers = []
    if n['tower_spacing_m']:
        i, j, x, y = _lattice(core, 0.0, n['tower_spacing_m'])
        h = heights.sample(x, y)
        r = 22.0
        ring = np.array([heights.sample(x + r * math.cos(a), y + r * math.sin(a)) for a in np.arange(8) * math.pi / 4])
        drop, spur = h - ring.min(axis=0), h - ring.mean(axis=0)
        good = (drop > 10.0) & (spur > n['tower_spur_m']) & ~_blocked(keep_off, core, pad)(x, y)
        lo, hi = n['tower_size_m']
        for r_, c_ in zip(*np.nonzero(good)):
            u = float(_hash(i[r_, c_:c_ + 1], j[r_, c_:c_ + 1], 72)[0])
            towers.append({'x': round(float(x[r_, c_]), 2), 'z': round(float(y[r_, c_]), 2), 'size': round(lo + (hi - lo) * u * u, 2), 'kind': 'tower', 'seed': int(u * 99999)})
    out += towers
    out.sort(key=lambda r: (r['x'], r['z'], r['kind']))
    return out, {'boulders': len(out) - len(towers), 'towers': len(towers)}


def bushes(heights, core, n, landcover_at, keep_off):
    """Low bushes on the open ground of the hero area, as entries of the tree list (species 'bush')."""
    if not n['bush_spacing_m'] or landcover_at is None:
        return []
    pad = 100.0
    i, j, x, y = _lattice(core, pad, n['bush_spacing_m'])
    cover = landcover_at(*jitter(x, y))
    chance = np.zeros_like(x)
    for code, share in n['bush_share'].items():
        chance[cover == code] = share
    chance = chance * ramp(fbm(x, y, 80.0, 3, 81), -0.4, 0.4)
    e = 4.0
    s = np.hypot(heights.sample(x + e, y) - heights.sample(x - e, y), heights.sample(x, y + e) - heights.sample(x, y - e)) / (2 * e)
    take = (_hash(i, j, 82) < chance) & (s < 0.9) & ~_blocked(keep_off, core, pad)(x, y)
    lo, hi = n['bush_height_m']
    out = []
    for r, c in zip(*np.nonzero(take)):
        hgt = lo + (hi - lo) * float(_hash(i[r, c:c + 1], j[r, c:c + 1], 83)[0])
        out.append({'x': round(float(x[r, c]), 2), 'z': round(float(y[r, c]), 2), 'height': round(hgt, 1), 'crown': round(hgt * 1.7, 1), 'species': 'bush', 'source': 'look'})
    return out


def species_of(x, y, n):
    """Which tree stands here: the place's kinds by their shares, in groves rather than tree by tree."""
    pick = 0.6 * stable('sp', round(x, 1), round(y, 1)) + 0.4 * (0.5 + 0.5 * float(noise(np.array([x]), np.array([y]), 90.0, 95)[0]))
    total = 0.0
    for name, share in n['species']:
        total += share
        if pick < total:
            return name
    return n['species'][-1][0]


CROWN = {'spruce': (0.16, 1.4), 'pine': (0.2, 1.6), 'birch': (0.3, 1.4), 'ash': (0.45, 1.5), 'poplar': (0.4, 1.0)}


def shape_trees(trees, n):
    """Gives detected and stand-in trees the place's species, and every tree a crown of its species' width."""
    for t in trees:
        if t['source'] in ('canopy', 'look') and t['species'] != 'bush':
            t['species'] = species_of(t['x'], t['z'], n)
        share, least = CROWN.get(t['species'], (0.45, 1.5))
        if t['species'] != 'bush':
            t['crown'] = round(least + share * t['height'], 1)
    return trees
