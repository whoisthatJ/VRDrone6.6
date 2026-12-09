"""L0 nature spike: what the open elevation and canopy data show at the three natural sites.

    geo/.venv/Scripts/python geo/l0/nature_spike.py

Writes Docs/spikes/nature/<site>_relief.jpg (hillshade of the hero area and of the Ring), <site>_canopy.jpg and stats.json.
"""
import json
import math
import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..'))
from grgeo import rasters  # noqa: E402

OUT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', 'Docs', 'spikes', 'nature'))
os.makedirs(OUT, exist_ok=True)
SITES = [('charyn', 43.35, 79.08), ('burabay', 53.08, 70.28), ('ile_alatau_bao', 43.0506, 76.9850), ('ile_alatau_medeu', 43.1575, 77.0586)]


def hillshade(z, cell_x, cell_y, az=315.0, alt=40.0):
    gy, gx = np.gradient(z.astype('float64'), cell_y, cell_x)
    slope = np.pi / 2 - np.arctan(np.hypot(gx, gy))
    aspect = np.arctan2(-gx, gy)
    a, h = math.radians(360 - az + 90), math.radians(alt)
    s = np.sin(h) * np.sin(slope) + np.cos(h) * np.cos(slope) * np.cos(a - aspect)
    return np.clip(s, 0, 1), np.degrees(np.arctan(np.hypot(gx, gy)))


def relief(name, lat, lon, radius, size):
    z, tr, _, urls = rasters.dem('%s_%d' % (name, radius), rasters.bounds_around(lat, lon, radius))
    cx = abs(tr.a) * 111320.0 * math.cos(math.radians(lat))
    cy = abs(tr.e) * 111320.0
    shade, slope = hillshade(z, cx, cy)
    t = (z - z.min()) / max(1.0, float(z.max() - z.min()))
    rgb = np.stack([(0.45 + 0.5 * t) * shade, (0.5 + 0.35 * t) * shade, (0.42 + 0.3 * t) * shade], -1)
    im = Image.fromarray((np.clip(rgb, 0, 1) * 255).astype('uint8')).resize((size, int(size * z.shape[0] * cy / (z.shape[1] * cx))), Image.NEAREST)
    im.save(os.path.join(OUT, '%s_relief_%dkm.jpg' % (name, radius * 2 // 1000)), quality=88)
    return {'samples': list(z.shape), 'cell_m': [round(cx, 1), round(cy, 1)], 'min_m': round(float(z.min()), 1), 'max_m': round(float(z.max()), 1),
            'relief_m': round(float(z.max() - z.min()), 1), 'slope_over_45deg_share': round(float((slope > 45).mean()), 4),
            'max_slope_deg': round(float(slope.max()), 1), 'tiles': urls}


stats = {}
for name, lat, lon in SITES:
    s = {'hero_2x2km': relief(name, lat, lon, 1000, 900), 'ring_20x20km': relief(name, lat, lon, 10000, 900)}
    c = rasters.canopy('%s_hero' % name, rasters.bounds_around(lat, lon, 1000))
    if c is None:
        s['canopy'] = 'no tile'
    else:
        a = c[0].astype('float32')
        s['canopy'] = {'px': list(a.shape), 'max_m': float(a.max()), 'share_over_3m': round(float((a >= 3).mean()), 4),
                       'share_over_10m': round(float((a >= 10).mean()), 4), 'tiles': c[3]}
        Image.fromarray(np.clip(a * 8, 0, 255).astype('uint8')).resize((900, 900)).save(os.path.join(OUT, '%s_canopy.jpg' % name), quality=85)
    stats[name] = s
    print(name, json.dumps(s)[:600])
json.dump(stats, open(os.path.join(OUT, 'stats.json'), 'w'), indent=1)
