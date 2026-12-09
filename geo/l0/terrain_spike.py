"""L0 terrain spike: the plan's ground estimate (LOCATIONS_PLAN.md section 7, step 5) on a flat city and on a slope.

    geo/.venv/Scripts/python geo/l0/terrain_spike.py

The 30 m elevation model is a surface model: it includes roofs and tree tops. The rule under test: keep only the
samples at least 25 m from any building, fill the rest from them, smooth over about 80 m.
Writes Docs/spikes/terrain/<city>.png (raw model, estimate, difference) and stats.json.
"""
import json
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..'))
from grgeo import rasters  # noqa: E402

GEO = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
OUT = os.path.abspath(os.path.join(GEO, '..', 'Docs', 'spikes', 'terrain'))
os.makedirs(OUT, exist_ok=True)
R = 2500.0
GRID = 10.0  # metres per sample of the working grid

stats = {}
for cid in ('kz_kyzylorda_centre', 'kz_almaty_centre'):
    d = json.load(open(os.path.join(GEO, 'cache', 'l0', cid + '.json'), encoding='utf-8'))
    z, tr, _, _ = rasters.dem(cid + '_ring', rasters.bounds_around(d['lat'], d['lon'], R + 300))
    n = int(2 * R / GRID)
    ys, xs = np.mgrid[0:n, 0:n]
    east, north = (xs + 0.5) * GRID - R, R - (ys + 0.5) * GRID
    lat = d['lat'] + north / 111320.0
    lon = d['lon'] + east / (111320.0 * math.cos(math.radians(d['lat'])))
    # bilinear sample of the 30 m model on the 10 m grid
    fc, fr = (lon - tr.c) / tr.a - 0.5, (lat - tr.f) / tr.e - 0.5
    raw = ndimage.map_coordinates(z.astype('float64'), [fr, fc], order=1, mode='nearest')

    mask = Image.new('L', (n, n), 0)
    dr = ImageDraw.Draw(mask)
    for b in d['buildings']:
        if len(b['g']) >= 3:
            dr.polygon([((x + R) / GRID, (R - y) / GRID) for x, y in b['g']], fill=255)
    built = np.array(mask) > 0
    far = ndimage.distance_transform_edt(~built) * GRID >= 25.0
    # fill the samples near buildings from the nearest open sample, then smooth over about 80 m
    idx = ndimage.distance_transform_edt(~far, return_distances=False, return_indices=True)
    filled = raw[idx[0], idx[1]]
    wide = ndimage.gaussian_filter(filled, sigma=80.0 / GRID / 2.355)   # the plan's rule: smooth everything over about 80 m
    # Variant B: smooth lightly (30 m) so real relief between buildings survives; buildings are already filled from open ground.
    ground = ndimage.gaussian_filter(filled, sigma=30.0 / GRID / 2.355)
    # the fallback of the plan for places with no open ground: a low percentile in a 150 m window
    low = ndimage.percentile_filter(raw[::3, ::3], 10, size=5)
    low = ndimage.zoom(low, 3, order=1)[:n, :n]
    diff = raw - ground
    gy, gx = np.gradient(ground, GRID)
    s = {'samples_30m': list(z.shape), 'height_min_m': round(float(raw.min()), 1), 'height_max_m': round(float(raw.max()), 1),
         'built_share': round(float(built.mean()), 3), 'open_share_25m_from_buildings': round(float(far.mean()), 3),
         'raw_minus_ground_on_buildings_mean_m': round(float(diff[built].mean()), 2), 'raw_minus_ground_on_buildings_p95_m': round(float(np.percentile(diff[built], 95)), 2),
         'raw_minus_ground_open_mean_m': round(float(diff[far].mean()), 2), 'raw_minus_ground_open_std_m': round(float(diff[far].std()), 2),
         'ground_slope_mean_pct': round(float(np.hypot(gx, gy).mean() * 100), 2), 'ground_slope_max_pct': round(float(np.hypot(gx, gy).max() * 100), 1),
         'raw_roughness_std_over_100m_m': round(float((raw - ndimage.uniform_filter(raw, 10)).std()), 2),
         'ground_roughness_std_over_100m_m': round(float((ground - ndimage.uniform_filter(ground, 10)).std()), 2),
         'plan_rule_80m_open_std_m': round(float((raw - wide)[far].std()), 2), 'plan_rule_80m_open_p95_abs_m': round(float(np.percentile(np.abs(raw - wide)[far], 95)), 2),
         'variant_30m_open_p95_abs_m': round(float(np.percentile(np.abs(diff)[far], 95)), 2),
         'building_area_km2': round(float(built.sum()) * GRID * GRID / 1e6, 2),
         'low_percentile_minus_ground_mean_m': round(float((low - ground).mean()), 2)}
    stats[cid] = s

    def shade(a):
        y, x = np.gradient(a, GRID)
        h = np.clip(0.6 + (x - y) * (6.0 if a.max() - a.min() < 60 else 1.2), 0.1, 1.0)
        t = (a - raw.min()) / max(1.0, raw.max() - raw.min())
        return (np.stack([(0.5 + 0.45 * t) * h, (0.55 + 0.35 * t) * h, (0.45 + 0.3 * t) * h], -1) * 255).astype('uint8')

    dd = np.clip(diff / 6.0, -1, 1)
    dimg = (np.stack([1 - np.clip(-dd, 0, 1), 1 - np.abs(dd), 1 - np.clip(dd, 0, 1)], -1) * 255).astype('uint8')
    strip = np.concatenate([shade(raw), shade(ground), dimg], 1)
    im = Image.fromarray(strip)
    ImageDraw.Draw(im).text((8, 6), '%s, 5 km: the 30 m model | ground estimate | difference (red = model above ground, full colour at 6 m)' % cid, fill=(0, 0, 0))
    im.save(os.path.join(OUT, cid.split('_')[1] + '.png'), optimize=True)
json.dump(stats, open(os.path.join(OUT, 'stats.json'), 'w'), indent=1)
print(json.dumps(stats, indent=1))
