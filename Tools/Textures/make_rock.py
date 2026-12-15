"""Draws the two rock textures of the natural locations (our own work, no source picture): granite and bedded sandstone.

    python Tools/Textures/make_rock.py          -> Assets/_Project/Art/Materials/Rock/<name>/<name>_Albedo.jpg, _Normal.jpg

1024 px, tiling in both directions, the same on every run.
"""
import os

import numpy as np
from PIL import Image
from scipy import ndimage

N = 1024
OUT = os.path.join(os.path.dirname(__file__), '..', '..', 'Assets', '_Project', 'Art', 'Materials', 'Rock')


def noise(rng, cx, cy):
    """Smooth tiling noise, -1..1, with cx by cy bumps over the picture."""
    g = rng.random((cy, cx))
    y, x = np.meshgrid(np.arange(N) * cy / N, np.arange(N) * cx / N, indexing='ij')
    return 2.0 * ndimage.map_coordinates(g, [y, x], order=3, mode='grid-wrap') - 1.0


def fbm(rng, cx, cy, octaves):
    return sum(noise(rng, cx * 2 ** k, cy * 2 ** k) * 0.5 ** k for k in range(octaves)) / (2.0 - 0.5 ** (octaves - 1))


def cracks(rng, count, warp):
    """Distance to the nearest edge between cells: joints in the rock, 0 on a joint, growing to 1 inside."""
    px, py = rng.random(count) * N, rng.random(count) * N
    y, x = np.meshgrid(np.arange(N, dtype='float64'), np.arange(N, dtype='float64'), indexing='ij')
    x, y = x + warp * fbm(rng, 5, 5, 4), y + warp * fbm(rng, 5, 5, 4)
    a, b = np.full((N, N), 1e9), np.full((N, N), 1e9)
    for qx, qy in zip(px, py):
        dx, dy = np.abs(x - qx) % N, np.abs(y - qy) % N
        d = np.hypot(np.minimum(dx, N - dx), np.minimum(dy, N - dy))
        b = np.where(d < a, a, np.minimum(b, d))
        a = np.minimum(a, d)
    return np.clip((b - a) / 14.0, 0.0, 1.0)


def save(name, height, colour, strength):
    folder = os.path.join(OUT, name)
    os.makedirs(folder, exist_ok=True)
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength
    n = np.stack([-dx, dy, np.ones_like(dx)], -1)                  # green up, as Unity reads it
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    Image.fromarray(np.clip(n * 127.5 + 127.5, 0, 255).astype('uint8')).save(os.path.join(folder, name + '_Normal.jpg'), quality=92)
    Image.fromarray(np.clip(colour * 255.0, 0, 255).astype('uint8')).save(os.path.join(folder, name + '_Albedo.jpg'), quality=92)


def granite():
    rng = np.random.default_rng(11)
    joints = np.minimum(cracks(rng, 16, 60.0), 0.35 + 0.65 * cracks(rng, 70, 40.0))
    lumps, grain = fbm(rng, 4, 4, 7), ndimage.gaussian_filter(rng.random((N, N)), 0.9, mode='wrap')
    grain = (grain - grain.mean()) / grain.std()
    height = 0.6 * lumps + 0.2 * joints + 0.012 * grain
    tone = 0.58 + 0.16 * lumps + 0.035 * grain - 0.09 * (1.0 - joints) + 0.05 * fbm(rng, 3, 3, 3)
    save('Rock_Granite', height, tone[..., None] * np.array([1.02, 1.0, 0.97]), 9.0)


def sandstone():
    """Beds lie flat: each row band has its own hardness and tint, bent a little, broken by upright joints."""
    rng = np.random.default_rng(23)
    y = np.arange(N)[:, None] + 14.0 * fbm(rng, 3, 3, 3)
    beds = np.zeros((N, N))
    for count, amp in ((9, 0.5), (23, 0.3), (61, 0.2)):
        row = rng.random(count) * 2.0 - 1.0
        beds += amp * ndimage.map_coordinates(row, [(y % N) * count / N], order=1, mode='grid-wrap')
    rough, joints = fbm(rng, 6, 10, 6), cracks(rng, 26, 45.0)
    height = 0.55 * ndimage.gaussian_filter(beds, 1.0, mode='wrap') + 0.25 * rough + 0.07 * joints
    tone = 0.6 + 0.2 * beds + 0.1 * rough - 0.04 * (1.0 - joints)
    save('Rock_Sandstone', height, np.stack([tone * 1.06, tone * (0.99 + 0.05 * beds), tone * (0.95 + 0.1 * beds)], -1), 9.0)


granite()
sandstone()
