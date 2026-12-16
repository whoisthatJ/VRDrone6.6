"""Draws the daytime sky of the real places: our own picture, made by this code from nothing (no photograph in it).

    python Tools/Art/make_day_sky.py Assets/_Project/Art/HDRI/geo_summer_day_4k.hdr

A clear summer day in the steppe: deep blue overhead, pale at the horizon, scattered fair-weather clouds and thin high
ones, the sun 50 degrees up in the south-south-west (z is north). Same numbers in, same file out.
"""
import sys

import numpy as np
from scipy.ndimage import map_coordinates

W, H = 4096, 2048
SUN_UP, SUN_AZIMUTH = 50.0, 205.0            # degrees; azimuth clockwise from north


def tile_noise(rng, n):
    return rng.random((n, n), dtype=np.float32)


def fbm(rng, x, y, octaves, gain=0.5):
    total, weight = np.zeros_like(x), 0.0
    amp = 1.0
    for _ in range(octaves):
        g = tile_noise(rng, 256)
        total += amp * map_coordinates(g, [y % 256, x % 256], order=3, mode='grid-wrap', prefilter=False)
        weight += amp
        x, y, amp = x * 2.03 + 17.0, y * 2.03 + 5.0, amp * gain
    return total / weight


def step(a, b, v):
    t = np.clip((v - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def paint():
    rng = np.random.default_rng(20261216)
    v = 1.0 - (np.arange(H) + 0.5) / H
    u = (np.arange(W) + 0.5) / W
    lat, lon = (1 - v) * np.pi, (0.5 - u) * 2 * np.pi                  # as HdriSun.Direction
    dy = np.repeat(np.cos(lat)[:, None], W, 1).astype(np.float32)
    dx = (np.sin(lat)[:, None] * np.cos(lon)[None, :]).astype(np.float32)
    dz = (np.sin(lat)[:, None] * np.sin(lon)[None, :]).astype(np.float32)
    up, az = np.radians(SUN_UP), np.radians(SUN_AZIMUTH)
    sun = np.array([np.cos(up) * np.sin(az), np.sin(up), np.cos(up) * np.cos(az)])
    toward = np.clip(dx * sun[0] + dy * sun[1] + dz * sun[2], -1, 1)

    h = np.clip(dy, 0, 1)
    k = np.exp(-h * 5.0)[..., None]                                     # how much of the horizon's haze is in the view
    zenith, horizon = np.array([0.085, 0.215, 0.56]), np.array([0.60, 0.74, 0.92])
    sky = zenith * (1 - k) + horizon * k
    sky = sky * (1 + 0.22 * np.clip(toward, 0, 1)[..., None] ** 4)
    glow = np.clip(toward, 0, 1)
    sky = sky + np.array([1.0, 0.96, 0.88]) * (0.35 * glow ** 60 + 2.5 * glow ** 1500)[..., None]

    # fair-weather clouds on a flat layer overhead, seen in perspective
    near = np.maximum(dy, 0.02)
    cx, cz = dx / near, dz / near
    warp = fbm(rng, cx * 1.1 + 40, cz * 1.1 + 40, 4) - 0.5
    body = fbm(rng, cx * 1.5 + warp * 2.2 + 90, cz * 1.5 - warp * 2.2 + 90, 7, 0.52)
    lit = fbm(rng, cx * 1.5 + warp * 2.2 + 90 + sun[0] * 0.25, cz * 1.5 - warp * 2.2 + 90 + sun[2] * 0.25, 5, 0.52)
    cover = step(0.535, 0.66, body) * step(0.03, 0.16, dy)
    thick = step(0.56, 0.74, body)
    edge = np.clip((lit - 0.5) * 1.4, -0.2, 0.35)
    bright = 1.18 - 0.42 * thick + edge * 0.3 + 0.5 * glow ** 12 * (1 - thick)
    cloud = bright[..., None] * (np.array([1.0, 0.985, 0.965]) * (1 - 0.3 * thick[..., None]) + np.array([0.80, 0.87, 0.98]) * 0.3 * thick[..., None])
    cloud = cloud * (1 - k * 0.5) + horizon * k * 0.5
    # thin ice clouds, drawn out along the wind
    thin = step(0.5, 0.78, fbm(rng, cx * 0.35 + cz * 0.2 + 10, cz * 1.6 - cx * 0.8 + 10, 6, 0.58)) * step(0.06, 0.3, dy) * 0.4
    sky = sky * (1 - thin[..., None]) + np.array([0.95, 0.98, 1.02]) * thin[..., None]
    sky = sky * (1 - 0.94 * cover[..., None]) + cloud * 0.94 * cover[..., None]

    disc = step(np.cos(np.radians(0.75)), np.cos(np.radians(0.45)), toward)[..., None]
    sky = sky + disc * np.array([60.0, 57.0, 51.0])
    # under the horizon: the steppe's own dull light, so surfaces that look down are not lit blue
    below = step(0.0, 0.06, -dy)[..., None]
    return sky * (1 - below) + np.array([0.23, 0.215, 0.175]) * below


def write(path, rgb):
    m = rgb.max(axis=2)
    mant, exp = np.frexp(np.maximum(m, 1e-9))
    scale = mant * 256.0 / np.maximum(m, 1e-9)
    out = np.zeros((H, W, 4), np.uint8)
    out[..., :3] = np.clip(rgb * scale[..., None], 0, 255)
    out[..., 3] = np.clip(exp + 128, 0, 255)
    with open(path, 'wb') as f:
        f.write(b'#?RADIANCE\nFORMAT=32-bit_rle_rgbe\n\n-Y %d +X %d\n' % (H, W))
        for row in out:                                                 # run-length coding: every scanline, each channel
            f.write(bytes((2, 2, W >> 8, W & 255)))
            for c in range(4):
                f.write(pack(row[:, c]))


def pack(line):
    out, i, n = bytearray(), 0, len(line)
    change = np.flatnonzero(np.diff(line)) + 1
    starts = np.concatenate(([0], change))
    lengths = np.diff(np.concatenate((starts, [n])))
    plain = []

    def flush():
        nonlocal plain
        for a in range(0, len(plain), 128):
            part = plain[a:a + 128]
            out.append(len(part))
            out.extend(part)
        plain = []
    for s, length in zip(starts, lengths):
        value = int(line[s])
        if length < 4:
            plain.extend([value] * int(length))
            continue
        flush()
        left = int(length)
        while left > 0:
            take = min(left, 127)
            out.append(128 + take)
            out.append(value)
            left -= take
    flush()
    return bytes(out)


if __name__ == '__main__':
    picture = paint()
    write(sys.argv[1], picture)
    if len(sys.argv) > 2:
        from PIL import Image
        Image.fromarray((np.clip(picture[::2, ::2] / (1 + 0.25 * picture[::2, ::2]), 0, 1) ** (1 / 2.2) * 255).astype(np.uint8)).save(sys.argv[2], quality=88)
