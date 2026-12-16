"""Packs the frames of simulate_fire.py into one flipbook (PNG) for the game.

    blender -b --factory-startup -P pack_flipbooks.py -- flame|smoke <work folder> <out.png> <columns> <rows> [cell width] [cell height]

flame: colour = the light of the flame (it is added to the picture), alpha = how much of what is behind it hides. The last
frames fade into the first ones, so the sheet plays round without a jump.
smoke: red = how brightly the sun lights the puff, green = the same from the sky alone, alpha = how thick it is. Plays once.
"""
import os
import sys

import bpy
import numpy as np

a = sys.argv[sys.argv.index('--') + 1:]
kind, work, out, cols, rows = a[0], a[1], a[2], int(a[3]), int(a[4])
n = cols * rows
names = sorted(f for f in os.listdir(work) if f.startswith('f') and f.endswith('.exr'))


def frame(i):
    im = bpy.data.images.load(os.path.join(work, names[i]))
    w, h = im.size
    p = np.empty(w * h * 4, dtype=np.float32)
    im.pixels.foreach_get(p)
    bpy.data.images.remove(im)
    return p.reshape(h, w, 4)                                # first row = bottom


F = [frame(i) for i in range(len(names))]
if kind == 'flame':
    over = min(len(F) - n, 16)                               # these extra frames are faded into the start
    G = F[:n]
    for k in range(max(0, over)):
        t = (k + 1) / (over + 1)
        G[k] = F[n + k] * (1 - t) + F[k] * t
else:
    G = [F[round(i * (len(F) - 1) / (n - 1))] for i in range(n)]
h, w = G[0].shape[:2]
cw, ch = (int(a[5]), int(a[6])) if len(a) > 6 else (w, h)
if (cw, ch) != (w, h):
    sys.exit('cells are %dx%d' % (w, h))

edge_x = np.clip(np.minimum(np.arange(w), w - 1 - np.arange(w)) / (w * 0.06), 0, 1)
edge_y = np.clip((h - 1 - np.arange(h)) / (h * 0.10), 0, 1)
if kind == 'smoke':
    edge_y = np.minimum(edge_y, np.clip(np.arange(h) / (h * 0.06), 0, 1))
fade = (edge_x[None, :] * edge_y[:, None])[..., None]          # nothing touches the edge of a cell

sheet = np.zeros((rows * h, cols * w, 4), dtype=np.float32)
for i, g in enumerate(G):
    g = np.nan_to_num(g) * fade
    if kind == 'flame':
        light = g[..., :3]
        rgb = 1.0 - np.exp(-light * 1.1)                      # soft shoulder: the hottest parts keep their drawing
        alpha = np.clip(g[..., 3:4], 0, 1)
        cell = np.concatenate([rgb, alpha], axis=2)
    else:
        al = np.clip(g[..., 3:4], 0, 1)
        lum = np.where(al > 1e-3, g[..., :3].mean(axis=2, keepdims=True) / np.maximum(al, 1e-3), 0.5)
        cell = np.concatenate([np.clip(lum, 0, 1)] * 3 + [al], axis=2)
    r, c = rows - 1 - i // cols, i % cols
    sheet[r * h:(r + 1) * h, c * w:(c + 1) * w] = cell
rgb = sheet[..., :3]
sheet[..., :3] = np.where(rgb <= 0.0031308, rgb * 12.92, 1.055 * np.power(np.maximum(rgb, 1e-6), 1 / 2.4) - 0.055)
im = bpy.data.images.new('sheet', cols * w, rows * h, alpha=True)
im.alpha_mode = 'CHANNEL_PACKED'
im.colorspace_settings.name = 'Non-Color'
im.pixels.foreach_set(np.ascontiguousarray(sheet).ravel())
im.filepath_raw = out
im.file_format = 'PNG'
im.save()
print('PACKED', out, im.size[:], 'alpha max %.2f light max %.2f' % (sheet[..., 3].max(), rgb.max()))
