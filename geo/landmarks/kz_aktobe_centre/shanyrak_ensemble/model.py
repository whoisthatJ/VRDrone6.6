"""Shanyrak: four white half arches rise from the corners of a cross and meet in a ring, like the crown of a yurt."""
import math


def build(spec, kit):
    n = spec['id']
    white = 'geo_lm_white'
    R, H = 20.0, 19.0

    def arm(k, steps):
        a = math.pi / 2 * k
        ux, uy = math.sin(a), math.cos(a)
        rings = []
        for i in range(steps + 1):
            t = i / steps * math.pi / 2 * 0.955
            r, z = R * math.cos(t), H * math.sin(t)
            w, d = 1.25 - 0.55 * i / steps, 1.5 - 0.7 * i / steps
            nx, nz = math.cos(t), math.sin(t)
            ring = []
            for s, o in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                q = r + nx * o * d / 2
                ring.append((ux * q + uy * s * w / 2, uy * q - ux * s * w / 2, z + nz * o * d / 2 - (1.5 if i == 0 else 0)))
            rings.append(ring)
        return kit.loft('arm', rings, white)

    def ring(r, z, w, sides):
        return kit.loft('ring', [kit.circle(0, 0, q, sides, h) for q, h in ((r - w, z), (r, z), (r, z + w), (r - w, z + w), (r - w, z))], white, cap0=False, cap1=False)

    parts = [arm(k, 18) for k in range(4)] + [ring(1.9, H - 0.6, 0.6, 24)]
    for k in range(3):                                       # the crossed bars of the crown
        for s in (0, 1):
            o = -0.9 + 0.9 * k
            h = math.sqrt(max(0.0, 1.6 ** 2 - o * o))
            pts = [(q * h, o, H + 0.5 * (1 - q * q)) for q in (-1, -0.5, 0, 0.5, 1)]
            parts.append(kit.path('bar', pts if s else [(y, x, z) for x, y, z in pts], 0.1, 4, white))
    for k in range(4):
        a = math.pi / 2 * k
        x, y = R * math.sin(a), R * math.cos(a)
        parts.append(kit.box('foot', x - 1.6, y - 1.6, x + 1.6, y + 1.6, -2, 0.6, 'geo_lm_granite_grey'))
    kit.join(n + '_LOD0', parts)
    kit.join(n + '_LOD1', [arm(k, 7) for k in range(4)] + [ring(1.9, H - 0.6, 0.6, 8)])
    kit.join(n + '_LOD2', [arm(k, 4) for k in range(4)])
    kit.join(n + '_COL', [arm(k, 6) for k in range(4)] + [kit.cylinder('c', 0, 0, 1.9, H - 0.6, H + 0.4, 8, None, white)])
