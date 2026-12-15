"""The ground: bare-earth heights from a surface model, road profiles on it, water levels.

LOCATIONS_PLAN.md section 7, step 5, as corrected by the L0 spike (Docs/spikes/terrain.md): the 30 m model includes
roofs and tree tops, so only samples at least 25 m from any building are trusted; the rest is filled by linear
interpolation between them (nearest-sample filling left creases); smoothing is 80 m on flat ground and 30 m where
there is real relief; where no open ground exists within 150 m, a low percentile of the detrended model is used.
"""
import heapq
import math
from dataclasses import dataclass, field

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage
from scipy.interpolate import LinearNDInterpolator
from scipy.spatial import cKDTree
from shapely.geometry import LineString

STEP = 5.0            # metres per sample of the working grid (10 m when the Ring is wider than 3 km)
FALLBACK_M = 150.0    # further than this from open ground, the low-percentile estimate is used
CLEARANCE_M = 5.0     # under a bridge that crosses a road or a railway
RAMP_GRADE = 0.04     # how fast the approaches of a raised bridge climb
ROAD_STEP_M = 5.0     # centre-lines get a point at least this often
BLEND_M = 6.0         # the ground returns to its own height this far from a road's edge
BED_M = 1.0           # a water bed lies this far under the water level
BLUFF_RELIEF_M = (8.0, 12.0)    # a shore that rises this much within BLUFF_REACH_M is a bluff: none of the effect, all of it
BLUFF_REACH_M = 30.0
BLUFF_SEA_M = (120.0, 180.0)    # and stands this near the sea
BLUFF_CLEAR_M = (5.0, 20.0)     # streets and buildings keep the ground they stand on
BLUFF_GAIN = 3.0
SEA_BED_M = 3.0       # the sea's bed lies deeper: it is seen from far away, where two close surfaces flicker


def _smooth(a, sigma_cells):
    """A Gaussian blur that does not bend a slope at the edges of the array (the values continue as a line)."""
    pad = int(math.ceil(3 * sigma_cells)) + 1
    pad = min(pad, a.shape[0] - 1, a.shape[1] - 1)
    p = np.pad(a, pad, mode='reflect', reflect_type='odd')
    return ndimage.gaussian_filter(p, sigma_cells, mode='nearest')[pad:-pad, pad:-pad]


def _bilinear(a, fr, fc):
    return ndimage.map_coordinates(a, [fr, fc], order=1, mode='nearest')


def box_mask(polygons, x0, y1, step, nx, ny):
    """True in the cells of a grid whose north-west corner is (x0, y1) that lie inside any (outer, holes)."""
    out = np.zeros((ny, nx), dtype=bool)
    for outer, holes in polygons:
        if len(outer) < 3:
            continue
        px = [((x - x0) / step, (y1 - y) / step) for x, y in outer]
        c0, c1 = int(min(p[0] for p in px)) - 1, int(max(p[0] for p in px)) + 2
        r0, r1 = int(min(p[1] for p in px)) - 1, int(max(p[1] for p in px)) + 2
        c0, r0, c1, r1 = max(c0, 0), max(r0, 0), min(c1, nx), min(r1, ny)
        if c1 <= c0 or r1 <= r0:
            continue
        im = Image.new('L', (c1 - c0, r1 - r0), 0)
        dr = ImageDraw.Draw(im)
        dr.polygon([(x - c0, y - r0) for x, y in px], fill=255)
        for h in holes:
            if len(h) >= 3:
                dr.polygon([((x - x0) / step - c0, (y1 - y) / step - r0) for x, y in h], fill=0)
        out[r0:r1, c0:c1] |= np.array(im) > 0
    return out


def mask_of(polygons, half, step, n):
    """The same over a square grid covering -half..half."""
    return box_mask(polygons, -half, half, step, n, n)


def shapes_of(geom):
    """(outer, holes) pairs of a shapely polygon or multipolygon."""
    out = []
    for g in getattr(geom, 'geoms', [geom]):
        if g.is_empty or g.geom_type != 'Polygon':
            continue
        out.append((list(g.exterior.coords), [list(i.coords) for i in g.interiors]))
    return out


@dataclass
class Heights:
    work: np.ndarray                 # the ground estimate, STEP metres per sample, row 0 = north
    half: float                      # the working grid covers -half..half east and north
    step: float = 5.0                # metres per sample of the working grid
    far: np.ndarray = None           # the wide model, for the horizon
    far_half: float = 0.0
    far_step: float = 30.0
    stats: dict = field(default_factory=dict)
    burns: list = field(default_factory=list)       # (mask polygons, sample points xyz): roads and water beds
    detail: object = None            # a natural place's own relief: (x, y) -> metres to add (nature.Detail)

    def sample(self, x, y):
        """Ground height at (east, north); arrays allowed. Natural ground, before roads are cut into it."""
        scalar = np.ndim(x) == 0 and np.ndim(y) == 0
        x, y = np.atleast_1d(np.asarray(x, dtype='float64')), np.atleast_1d(np.asarray(y, dtype='float64'))
        fr, fc = (self.half - y) / self.step - 0.5, (x + self.half) / self.step - 0.5
        v = _bilinear(self.work, fr, fc)
        if self.far is not None:
            # the ground estimate hands over to the wide model across the last 200 m of its grid, so there is no step
            w = np.clip(np.minimum(self.half - np.abs(x), self.half - np.abs(y)) / 200.0, 0.0, 1.0)
            if np.any(w < 1.0):
                f = _bilinear(self.far, (self.far_half - y) / self.far_step - 0.5, (x + self.far_half) / self.far_step - 0.5)
                v = w * v + (1.0 - w) * f
        if self.detail is not None:
            v = v + self.detail(x, y)
        return float(v[0]) if scalar else v

    def raster(self, x0, y0, x1, y1, step):
        """Heights with roads and water beds cut in, over a box, `step` metres per sample (row 0 = north)."""
        nx, ny = int(round((x1 - x0) / step)), int(round((y1 - y0) / step))
        xs = x0 + (np.arange(nx) + 0.5) * step
        ys = y1 - (np.arange(ny) + 0.5) * step
        gx, gy = np.meshgrid(xs, ys)
        h = self.sample(gx, gy).astype('float64')
        for polygons, pts in self.burns:
            if not len(pts):
                continue
            inside = box_mask(polygons, x0, y1, step, nx, ny)
            if not inside.any():
                continue
            dist = ndimage.distance_transform_edt(~inside) * step
            near = dist < BLEND_M
            tree = cKDTree(pts[:, :2])
            _, idx = tree.query(np.stack([gx[near], gy[near]], 1))
            w = np.clip(1.0 - dist[near] / BLEND_M, 0.0, 1.0)
            h[near] = w * pts[idx, 2] + (1.0 - w) * h[near]
        return h


def ground(dem_at, buildings, half, cfg, far_half=0.0, far_step=30.0):
    """dem_at(x, y) -> surface-model heights at local metres (arrays). buildings: [{outer, holes}]. Returns Heights."""
    t = cfg['terrain']
    STEP = 5.0 if half <= 3000 else 10.0
    half = math.ceil(half / STEP) * STEP
    n = int(2 * half / STEP)
    c = (np.arange(n) + 0.5) * STEP
    gx, gy = np.meshgrid(c - half, half - c)
    raw = np.asarray(dem_at(gx, gy), dtype='float64')
    built = mask_of([(b['outer'], b.get('holes') or []) for b in buildings if not b.get('part')], half, STEP, n)
    stats = {'built_share': round(float(built.mean()), 4)}
    if not built.any():
        est = raw.copy()
        stats.update(open_share=1.0, fallback_share=0.0)
    else:
        open_ = ndimage.distance_transform_edt(~built) * STEP >= t['open_distance_m']
        stats['open_share'] = round(float(open_.mean()), 4)
        known = np.zeros_like(open_)
        values = raw.copy()
        # the edge of the open ground is enough to interpolate from
        edge = open_ & ~ndimage.binary_erosion(open_, border_value=1)
        known |= edge
        far_from_open = (ndimage.distance_transform_edt(~open_) * STEP > FALLBACK_M) if open_.any() else np.ones_like(open_)
        stats['fallback_share'] = round(float(far_from_open.mean()), 4)
        if far_from_open.any():
            k = 3                                                         # 15 m samples, a window of 150 m
            trend = _smooth(raw, FALLBACK_M / STEP)
            resid = (raw - trend)[::k, ::k]
            low = ndimage.percentile_filter(resid, 10, size=int(FALLBACK_M / (STEP * k)) + 1, mode='nearest')
            low = ndimage.zoom(low, k, order=1, mode='nearest', grid_mode=True)[:n, :n] + trend
            lattice = np.zeros_like(open_)
            lattice[1::k, 1::k] = True
            pick = far_from_open & lattice
            values[pick] = low[pick]
            known |= pick
        est = raw.copy()
        holes = ~open_
        if known.any() and holes.any():
            pts = np.stack([gx[known], gy[known]], 1)
            if len(pts) >= 4:
                lin = LinearNDInterpolator(pts, values[known])(gx[holes], gy[holes])
                bad = np.isnan(lin)
                if bad.any():
                    _, idx = cKDTree(pts).query(np.stack([gx[holes][bad], gy[holes][bad]], 1))
                    lin[bad] = values[known][idx]
                est[holes] = lin
    flat = _smooth(est, t['smooth_flat_m'] / 2.355 / STEP)
    relief = _smooth(est, t['smooth_relief_m'] / 2.355 / STEP)
    sy, sx = np.gradient(flat, STEP)
    slope = np.hypot(sx, sy) * 100.0                                      # metres per 100 m
    thr = t['relief_threshold_m_per_100m']
    w = np.clip((slope - 0.5 * thr) / thr, 0.0, 1.0)
    work = w * relief + (1.0 - w) * flat
    stats['relief_share'] = round(float((w > 0.5).mean()), 4)
    stats['roofs_removed_mean_m'] = round(float((raw - work)[built].mean()), 2) if built.any() else 0.0
    h = Heights(work=work, half=half, step=STEP, stats=stats, far_step=far_step)
    if far_half > half:
        m = int(2 * far_half / h.far_step)
        fc_ = (np.arange(m) + 0.5) * h.far_step
        fx, fy = np.meshgrid(fc_ - far_half, far_half - fc_)
        far = np.asarray(dem_at(fx, fy), dtype='float64')
        inside = (np.abs(fx) < half) & (np.abs(fy) < half)
        if inside.any():
            edge_d = np.minimum(half - np.abs(fx), half - np.abs(fy))
            wgt = np.clip(edge_d / 200.0, 0.0, 1.0)
            far[inside] = (wgt * h.sample(fx, fy) + (1.0 - wgt) * far)[inside]
        h.far, h.far_half = far, far_half
    return h


def sharpen_bluffs(heights, water, standing):
    """Stands the bluffs of a sea shore up again: the 30 m elevation model smears a cliff into a slope.

    Only the shape between the foot and the top is changed, by steepening it round its middle; foot and top keep the
    heights the model has, and where the model has no bluff nothing is made up. standing: polygons of streets and
    buildings, whose ground is kept. Returns the changed area in square metres."""
    h, n, step = heights.work, heights.work.shape[0], heights.step
    seas = [w for w in water if w.get('kind') == 'sea' and 'outer' in w]
    if not seas:
        return 0.0
    sea = mask_of([(w['outer'], w.get('holes') or []) for w in seas], heights.half, step, n)
    if not sea.any() or sea.all():
        return 0.0
    size = 2 * int(round(BLUFF_REACH_M / step)) + 1
    foot = ndimage.minimum_filter(np.where(sea, np.inf, h), size=size)
    top = ndimage.maximum_filter(np.where(sea, -np.inf, h), size=size)
    dry = ~sea & np.isfinite(foot) & np.isfinite(top)
    relief = np.where(dry, top - foot, 0.0)
    ramp = lambda v, r: np.clip((v - r[0]) / (r[1] - r[0]), 0.0, 1.0)
    weight = ramp(relief, BLUFF_RELIEF_M) * (1.0 - ramp(ndimage.distance_transform_edt(~sea) * step, BLUFF_SEA_M))
    kept = mask_of(standing, heights.half, step, n) if standing else np.zeros_like(sea)
    if kept.any():
        weight = weight * ramp(ndimage.distance_transform_edt(~kept) * step, BLUFF_CLEAR_M)
    weight = np.where(dry, weight, 0.0)
    t = np.where(relief > 0, (h - np.where(dry, foot, 0.0)) / np.maximum(relief, 1e-6), 0.0)
    t = np.clip((t - 0.5) * BLUFF_GAIN + 0.5, 0.0, 1.0)
    steep = np.where(dry, foot, 0.0) + relief * t
    floor = max(w['level'] for w in seas) + 0.5                 # the foot stays out of the water
    steep = np.maximum(steep, np.minimum(h, floor))
    heights.work = h + weight * np.where(dry, steep - h, 0.0)
    return float((weight > 0.5).sum()) * step * step


def sink_far(heights, water):
    """Lowers the wide model under every sea to the sea's bed: it has no beds of its own, and would hide the water
    beyond the Ring. A cell is lowered only when it lies wholly in the sea, so that the shore keeps its height."""
    if heights.far is None:
        return 0
    n = heights.far.shape[0]
    cells = 0
    for w in water:
        if w.get('kind') != 'sea' or 'outer' not in w:
            continue
        inside = box_mask([(w['outer'], w.get('holes') or [])], -heights.far_half, heights.far_half, heights.far_step, n, n)
        inside = ndimage.binary_erosion(inside, iterations=2, border_value=1)      # the mask takes the cells its edge touches too
        heights.far[inside] = np.minimum(heights.far[inside], w['level'] - SEA_BED_M)
        cells += int(inside.sum())
    return cells


def _densify(pts, step):
    out = [pts[0]]
    for a, b in zip(pts, pts[1:]):
        d = math.hypot(b[0] - a[0], b[1] - a[1])
        k = int(math.ceil(d / step)) if d > step else 1
        for i in range(1, k + 1):
            out.append([a[0] + (b[0] - a[0]) * i / k, a[1] + (b[1] - a[1]) * i / k, 0.0])
    return out


def _chain(pts):
    s = [0.0]
    for a, b in zip(pts, pts[1:]):
        s.append(s[-1] + math.hypot(b[0] - a[0], b[1] - a[1]))
    return s


SHORT_LINK_M = 20.0          # junctions closer than this along a street ...
SHORT_LINK_GRADE = 0.12      # ... are not left further apart in height than this slope


def _even_out(roads, on_road):
    """Takes pits, spikes and steps of a few metres' length out of the height profile of every ground-level street.

    The ground estimate has faults a street must not follow: a one-cell pit, the step at a terrace wall. Each profile
    gets a median over five points and a mean over five (about 25 m). Streets must still meet, so every junction then
    takes the mean of what its streets say there, and each street is shifted, by an amount that changes evenly along
    it, to pass through its junctions.
    """
    smooth = {}
    for r in roads:
        z = np.array([p[2] for p in r['centre']], dtype='float64')
        if r['level'] == 0 and len(z) >= 5:
            # continued past both ends as its own mirror image through the end point, so an even slope stays as it is
            pad = np.concatenate([2 * z[0] - z[4:0:-1], z, 2 * z[-1] - z[-2:-6:-1]])
            z = ndimage.uniform_filter1d(ndimage.median_filter(pad, size=5), size=5)[4:-4]
        smooth[r['id']] = z
    at_node = {}
    for r in roads:
        s, marks = on_road[r['id']]
        for c, node in marks:
            at_node.setdefault(node, []).append(float(np.interp(c, s, smooth[r['id']])))
    node_z = {node: float(np.mean(v)) for node, v in at_node.items()}
    # Two junctions a few metres apart must not stand a metre apart in height: the ground estimate is not that
    # fine. Such a pair is brought together, half the excess each, until no short link is steeper than the limit.
    links = []
    for r in roads:
        if r['level'] != 0:
            continue
        marks = sorted(set(on_road[r['id']][1]))
        for (c1, n1), (c2, n2) in zip(marks, marks[1:]):
            if n1 != n2 and 0.5 < c2 - c1 <= SHORT_LINK_M:
                links.append((n1, n2, c2 - c1))
    for _ in range(60):
        moved = False
        for n1, n2, d in links:
            excess = abs(node_z[n1] - node_z[n2]) - SHORT_LINK_GRADE * d
            if excess > 0.01:
                step = excess / 2.0 if node_z[n1] > node_z[n2] else -excess / 2.0
                node_z[n1] -= step
                node_z[n2] += step
                moved = True
        if not moved:
            break
    for r in roads:
        s, marks = on_road[r['id']]
        z = smooth[r['id']]
        if marks:
            cs = [c for c, _ in marks]
            shift = [node_z[node] - float(np.interp(c, s, z)) for c, node in marks]
            z = z + np.interp(s, cs, shift)
        for p, v in zip(r['centre'], z):
            p[2] = float(v)


def fit_roads(heights, streets, rails=()):
    """Gives every centre-line point a height and records the cut of each ground-level street for `Heights.raster`.

    Ground-level streets lie on the ground. A bridge or a tunnel runs straight between the heights of its two ends.
    A bridge that crosses a road or a railway with less than 5 m to spare is raised, and the streets that lead to it
    climb to meet it at 4%.
    """
    roads = streets.roads
    for r in roads:
        r['centre'] = [[round(p[0], 2), round(p[1], 2), 0.0] for p in _densify(r['centre'], ROAD_STEP_M)]
        xs, ys = [p[0] for p in r['centre']], [p[1] for p in r['centre']]
        z = heights.sample(xs, ys)
        if r['level'] != 0:
            s = _chain(r['centre'])
            z = z[0] + (z[-1] - z[0]) * np.array(s) / max(s[-1], 1e-6)
        for p, v in zip(r['centre'], np.atleast_1d(z)):
            p[2] = float(v)

    # where the graph's nodes lie along each road
    on_road = {}
    for e in streets.graph['edges']:
        on_road.setdefault(e['road'], [])
    for r in roads:
        s = _chain(r['centre'])
        marks = []
        for e in streets.graph['edges']:
            if e['road'] != r['id']:
                continue
            for node in (e['from'], e['to']):
                nx, ny = streets.graph['nodes'][node]
                i = min(range(len(r['centre'])), key=lambda k: (r['centre'][k][0] - nx) ** 2 + (r['centre'][k][1] - ny) ** 2)
                marks.append((s[i], node))
        on_road[r['id']] = (s, sorted(set(marks)))
    _even_out(roads, on_road)
    by_id = {r['id']: r for r in roads}
    under = [LineString([(p[0], p[1]) for p in r['centre']]) for r in roads if r['level'] == 0 and r['class'] not in ('footway', 'path', 'steps', 'cycleway')]
    under += [LineString(t['path']) for t in rails if not t['tags'].get('bridge') and len(t['path']) >= 2]
    # Bridge ways that touch are one structure: they are raised together, by what the worst crossing needs.
    bridges = [r for r in roads if r['bridge'] and r['level'] >= 1]
    group_of = {r['id']: i for i, r in enumerate(bridges)}
    nodes_of = {r['id']: {node for _, node in on_road[r['id']][1]} for r in bridges}
    changed = True
    while changed:
        changed = False
        for a_ in bridges:
            for b_ in bridges:
                if group_of[a_['id']] < group_of[b_['id']] and nodes_of[a_['id']] & nodes_of[b_['id']]:
                    group_of[b_['id']] = group_of[a_['id']]
                    changed = True
    adj = {}
    for e in streets.graph['edges']:
        if by_id[e['road']]['level'] == 0:
            adj.setdefault(e['from'], []).append((e['to'], e['length']))
            adj.setdefault(e['to'], []).append((e['from'], e['length']))
    lift = {r['id']: np.zeros(len(r['centre'])) for r in roads}
    raised = []
    for g in sorted(set(group_of.values())):
        members = [r for r in bridges if group_of[r['id']] == g]
        need = 0.0
        for b in members:
            line = LineString([(p[0], p[1]) for p in b['centre']])
            for u in under:
                x = line.intersection(u)
                if x.is_empty:
                    continue
                for pt in getattr(x, 'geoms', [x]):
                    if pt.geom_type != 'Point':
                        continue
                    s = line.project(pt)
                    deck = b['centre'][0][2] + (b['centre'][-1][2] - b['centre'][0][2]) * s / max(line.length, 1e-6)
                    need = max(need, CLEARANCE_M - (deck - float(heights.sample(pt.x, pt.y))))
        if need <= 0.01:
            continue
        ramp = need / RAMP_GRADE
        # distance along the streets from the structure's ends
        dist = {node: 0.0 for b in members for node in nodes_of[b['id']]}
        heap = [(0.0, k) for k in sorted(dist)]
        heapq.heapify(heap)
        while heap:
            d, k = heapq.heappop(heap)
            if d > dist.get(k, 1e18) or d > ramp:
                continue
            for other, length in adj.get(k, ()):
                if d + length < dist.get(other, 1e18):
                    dist[other] = d + length
                    heapq.heappush(heap, (d + length, other))
        ids = {b['id'] for b in members}
        for r in roads:
            if r['id'] in ids:
                lift[r['id']] = np.maximum(lift[r['id']], need)
                continue
            s, marks = on_road[r['id']]
            marks = [(c, dist[node]) for c, node in marks if node in dist]
            if not marks or (r['level'] != 0 and not r['bridge']):
                continue
            d = np.min([dn + np.abs(np.array(s) - cn) for cn, dn in marks], axis=0)
            t = np.clip(1.0 - d / ramp, 0.0, 1.0)
            lift[r['id']] = np.maximum(lift[r['id']], need * t * t * (3.0 - 2.0 * t))
        raised.append({'id': sorted(ids)[0], 'ways': len(ids), 'raised_m': round(need, 2), 'ramp_m': round(ramp, 1)})
    for r in roads:
        for p, v in zip(r['centre'], lift[r['id']]):
            p[2] += float(v)
    heights.stats['bridges_raised'] = raised
    worst, worst_path, steep = 0.0, 0.0, 0
    for r in roads:
        walk = r['class'] in ('footway', 'path', 'steps', 'cycleway')
        over = False
        for a, b in zip(r['centre'], r['centre'][1:]):
            d = math.hypot(b[0] - a[0], b[1] - a[1])
            if d > 0.5:
                g = abs(b[2] - a[2]) / d
                if walk:
                    worst_path = max(worst_path, g)
                else:
                    worst = max(worst, g)
                    over = over or g > 0.15
        steep += over
        for p in r['centre']:
            p[2] = round(p[2], 2)
    heights.stats['steepest_road_pct'] = round(worst * 100, 1)
    heights.stats['steepest_path_pct'] = round(worst_path * 100, 1)
    heights.stats['roads_over_15_pct'] = int(steep)
    ground_roads = [r for r in roads if r['level'] == 0 and r['class'] not in ('footway', 'path', 'steps', 'cycleway')]
    if 0 in streets.surfaces and ground_roads:
        s0 = streets.surfaces[0]
        polys = shapes_of(s0['carriageway']) + shapes_of(s0['median']) + shapes_of(s0['sidewalk'])
        # _densify leaves the height of the points it adds at zero: fill them in along each road
        out = []
        for r in ground_roads:
            s = _chain(r['centre'])
            dense = _densify(r['centre'], 2.0)
            ds = _chain(dense)
            zs = np.interp(ds, s, [p[2] for p in r['centre']])
            out += [[p[0], p[1], z] for p, z in zip(dense, zs)]
        heights.burns.append((polys, np.array(out, dtype='float64')))


def fit_water(heights, water):
    """Sets the level of each water body and records its bed. A river's level never rises along its line."""
    kinds = {'river': 20.0, 'canal': 8.0, 'stream': 3.0, 'ditch': 1.5, 'drain': 1.5}
    for w in water:
        if 'path' in w:
            dense = _densify([[p[0], p[1], 0.0] for p in w['path']], 10.0)
            g = np.atleast_1d(heights.sample([p[0] for p in dense], [p[1] for p in dense])) - 0.5
            lv = np.minimum.accumulate(g)
            s, ds = _chain(w['path']), _chain(dense)
            w['level'] = [round(float(v), 2) for v in np.interp(s, ds, lv)]
            w['level'] = [round(float(v), 2) for v in np.minimum.accumulate(w['level'])]
            if w['width'] <= 0:
                w['width'] = kinds.get(w['kind'], 3.0)
            a, b = w['path'][0], w['path'][-1]
            w['flow_dir'] = round(math.degrees(math.atan2(b[0] - a[0], b[1] - a[1])) % 360.0, 1)
            band = LineString(w['path']).buffer(w['width'] / 2.0, cap_style=2)
            heights.burns.append((shapes_of(band), np.array([[p[0], p[1], v - BED_M] for p, v in zip(dense, lv)], dtype='float64')))
        else:
            g = np.atleast_1d(heights.sample([p[0] for p in w['outer']], [p[1] for p in w['outer']]))
            # an outline taken from the land cover is as rough as its 10 m cells: one low sample must not lower a whole river
            low = float(np.percentile(g, 5)) if w.get('from') == 'landcover' else float(g.min())
            w['level'] = round(low - 0.3, 2)
            w['flow_dir'] = None
            bed = SEA_BED_M if w['kind'] == 'sea' else BED_M
            ring = _densify([[p[0], p[1], 0.0] for p in w['outer'] + w['outer'][:1]], 10.0)
            heights.burns.append(([(w['outer'], w.get('holes') or [])], np.array([[p[0], p[1], w['level'] - bed] for p in ring], dtype='float64')))
