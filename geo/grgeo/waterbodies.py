"""Wide water that the map gives no closed outline for: the sea, and rivers whose banks are mapped in open pieces.

LOCATIONS_PLAN.md section 14, L5 (sea at Aktau, two rivers at Oskemen). The map reader takes only closed outlines
(osmread), so until now such water was ground painted blue with a 20 m ribbon along the river's line. Here the
land cover's permanent-water class (ESA WorldCover, 10 m) inside the Ring becomes outlines of its own; a sea is
followed out over the far view's square on the elevation model, where open water is one flat height.
"""
import numpy as np
from rasterio import features as rfeatures
from rasterio.transform import from_origin
from scipy import ndimage
from shapely.geometry import LineString, Point, Polygon, shape
from shapely.ops import unary_union

from . import terrain

WATER_CLASS = 80
STEP = 10.0                 # the land cover's own cell
CROSS = np.array([[0, 1, 0], [1, 1, 1], [0, 1, 0]], dtype=bool)


def _polygons(mask, half, step, tolerance):
    """The mask's cells as smoothed shapely polygons (row 0 = north, the grid covers -half..half)."""
    if not mask.any():
        return []
    tr = from_origin(-half, half, step, step)
    cells = [shape(g) for g, v in rfeatures.shapes(mask.astype('uint8'), mask=mask, connectivity=4, transform=tr) if v == 1]
    merged = unary_union(cells).simplify(tolerance, preserve_topology=True).buffer(0)
    return [g for g in getattr(merged, 'geoms', [merged]) if g.geom_type == 'Polygon' and not g.is_empty]


def _grid(half, step):
    n = int(round(2 * half / step))
    c = (np.arange(n) + 0.5) * step - half
    gx, gy = np.meshgrid(c, -c)
    return n, gx, gy


def build(water, landcover_at, dem_at, radius, far_radius, cfg, land=None):
    """Adds the wide water to `water` (the features' list) and returns what was done, for the report.

    A river line that runs inside one of the new outlines is cut to what lies outside it: the outline replaces the
    ribbon there and takes the river's name.

    land: what the map has standing on the ground (streets, paths, buildings) as one shape, or None. Where it and the
    10 m land cover disagree the map is right; what is cut off behind a bank path is land too."""
    done = {'added': 0, 'sea': 0, 'lines_cut': 0, 'area_m2': 0.0}
    if landcover_at is None:
        return done
    wc = cfg['landcover_water']
    half = np.ceil(radius / STEP) * STEP
    n, gx, gy = _grid(half, STEP)
    inside = gx * gx + gy * gy <= radius * radius
    mask = (landcover_at(gx, gy) == WATER_CLASS) & inside
    mask = ndimage.binary_opening(mask, structure=CROSS)
    # water the map already outlines stays the map's
    mapped = terrain.mask_of([(w['outer'], w.get('holes') or []) for w in water if 'outer' in w], half, STEP, n)
    mapped = ndimage.binary_dilation(mapped, structure=CROSS, iterations=2)
    labels, count = ndimage.label(mask, structure=CROSS)
    keep = np.zeros_like(mask)
    seas = []
    edge = inside & ~ndimage.binary_erosion(inside, structure=CROSS, iterations=3)
    for k in range(1, count + 1):
        comp = labels == k
        cells = int(comp.sum())
        if cells * STEP * STEP < wc['min_m2'] or (comp & mapped).sum() > 0.5 * cells:
            continue
        comp &= ~mapped
        keep |= comp
        if dem_at is not None and cells * STEP * STEP >= wc['sea_min_m2'] and (comp & edge).any():
            h = np.asarray(dem_at(gx[comp], gy[comp]), dtype='float64')
            if float(np.percentile(h, 95) - np.percentile(h, 5)) <= wc['sea_flat_m']:
                seas.append((comp, float(np.median(h))))
    # islands smaller than a few cells are noise in the land cover
    holes = ndimage.binary_fill_holes(keep) & ~keep
    hl, hc = ndimage.label(holes, structure=CROSS)
    for k in range(1, hc + 1):
        if (hl == k).sum() * STEP * STEP < wc['island_min_m2']:
            keep |= hl == k
    polys = _polygons(keep, half, STEP, wc['simplify_m'])
    disc = Point(0.0, 0.0).buffer(radius, 64)
    sea_ids = set()
    if seas:
        # beyond the Ring the open sea is where the elevation model stays at the sea's own height
        fstep = wc['far_step_m']
        fhalf = np.ceil(far_radius / fstep) * fstep
        fn, fx, fy = _grid(fhalf, fstep)
        fh = np.asarray(dem_at(fx, fy), dtype='float64')
        r2 = fx * fx + fy * fy
        for comp, level in seas:
            far = (np.abs(fh - level) <= wc['far_flat_m']) & (np.maximum(np.abs(fx), np.abs(fy)) <= far_radius) & (r2 > (radius - 2 * fstep) ** 2)
            far = ndimage.binary_opening(far, structure=CROSS)
            near = [p for p in polys if p.intersects(unary_union(_polygons(comp, half, STEP, wc['simplify_m'])))]
            if not near:
                continue
            joined = unary_union(near)
            touching = [p for p in _polygons(far, fhalf, fstep, fstep * 0.8) if p.buffer(fstep).intersects(joined)]
            whole = unary_union(near + [p.buffer(fstep * 0.5) for p in touching]).buffer(0)
            whole = max(getattr(whole, 'geoms', [whole]), key=lambda g: g.area)
            polys = [p for p in polys if not p.intersects(joined)] + [whole]
            sea_ids.add(id(whole))
    polys = [p if id(p) in sea_ids else p.intersection(disc) for p in polys]
    flat = []
    for p in polys:
        sea = id(p) in sea_ids
        if land is not None:
            p = p.difference(land)
        for g in getattr(p, 'geoms', [p]):
            if g.geom_type == 'Polygon' and g.area >= wc['min_m2']:
                flat.append((g, sea))
    flat.sort(key=lambda t: (round(t[0].centroid.x, 1), round(t[0].centroid.y, 1), round(t[0].area, 1)))

    lines = [w for w in water if 'path' in w]
    for i, (g, sea) in enumerate(flat):
        name, kind, longest = None, 'sea' if sea else 'water', 0.0
        for w in lines:
            got = LineString(w['path']).intersection(g).length
            if got > longest and w['kind'] in ('river', 'canal'):
                longest, name, kind = got, w.get('name'), 'sea' if sea else 'river'
        holes = [list(r.coords)[:-1] for r in g.interiors if Polygon(r.coords).area >= wc['island_min_m2']]
        water.append({'id': 'lc:w%d' % i, 'kind': kind, 'outer': [[round(x, 2), round(y, 2)] for x, y in list(g.exterior.coords)[:-1]],
                      'holes': [[[round(x, 2), round(y, 2)] for x, y in h] for h in holes], 'level': None, 'flow_dir': None, 'name': name,
                      'from': 'landcover'})
        done['added'] += 1
        done['sea'] += 1 if sea else 0
        done['area_m2'] += g.area
    if flat:
        covered = unary_union([g for g, _ in flat]).buffer(STEP)
        for w in lines:
            line = LineString(w['path'])
            if not line.intersects(covered):
                continue
            rest = line.difference(covered)
            pieces = [p for p in getattr(rest, 'geoms', [rest]) if p.geom_type == 'LineString' and p.length >= wc['line_min_m']]
            done['lines_cut'] += 1
            water.remove(w)
            for k, p in enumerate(pieces):
                water.append(dict(w, id=w['id'] if k == 0 else '%s.%d' % (w['id'], k), path=[[round(x, 2), round(y, 2)] for x, y in p.coords]))
        water.sort(key=lambda w: w['id'])
    done['area_m2'] = round(done['area_m2'], 0)
    return done
