"""Baiterek: a trunk of white steel ribs with rings round it, opening into a crown that holds a golden ball."""
import math

# (height, radius) of the ribs, measured on a photograph against the known height of 105 m
TRUNK = [(0.0, 8.8), (10.0, 7.6), (24.0, 6.6), (40.0, 6.4), (54.0, 7.3), (66.0, 9.0), (76.0, 11.4)]
CROWN = [(76.0, 11.4), (85.0, 14.2), (94.0, 17.2), (103.5, 20.5)]
INNER = [(76.0, 11.4), (84.0, 12.6), (92.0, 14.4), (99.0, 16.4)]


def radius(z):
    for (z0, r0), (z1, r1) in zip(TRUNK, TRUNK[1:]):
        if z <= z1:
            return r0 + (r1 - r0) * (z - z0) / (z1 - z0)
    return TRUNK[-1][1]


def build(spec, kit):
    n = spec['id']

    def ribs(count, sides, crown):
        parts = []
        for i in range(count):
            a = 2 * math.pi * i / count
            at = lambda z, r, t=0.0: (r * math.cos(a + t), r * math.sin(a + t), z)
            parts.append(kit.path('rib', [at(z, r) for z, r in TRUNK], 0.42, sides, 'geo_lm_white'))
            if crown:
                w = math.pi / count
                parts.append(kit.path('tip', [at(z, r, w * 0.8 * k / 3.0) for k, (z, r) in enumerate(CROWN)], 0.27, sides, 'geo_lm_white'))
                parts.append(kit.path('tip', [at(z, r, -w * 0.8 * k / 3.0) for k, (z, r) in enumerate(INNER)], 0.24, sides, 'geo_lm_white'))
        return parts

    def core(sides):
        return [kit.lathe('core', 0, 0, [(4.6, 0), (4.0, 20), (3.8, 45), (4.4, 70), (6.5, 82), (9.2, 87)], sides, 'geo_lm_steel'),
                kit.lathe('ball', 0, 0, [(11.0 * math.sin(math.pi * k / 14), 94 - 11.0 * math.cos(math.pi * k / 14)) for k in range(15)], sides * 2, 'geo_lm_gold'),
                kit.cylinder('foot', 0, 0, 15.0, -3.0, 0.9, 32, None, 'geo_lm_granite_grey'),
                kit.cylinder('step', 0, 0, 12.0, 0.9, 1.6, 32, None, 'geo_lm_marble')]

    parts = core(16) + ribs(24, 4, True)
    z = 4.0
    while z < 88.0:                                          # the rings of the lattice
        r = radius(z) if z < 76 else 11.4 + (z - 76) * 0.31
        pts = [(r * math.cos(2 * math.pi * i / 24), r * math.sin(2 * math.pi * i / 24), z) for i in range(25)]
        parts.append(kit.path('ring', pts, 0.16, 3, 'geo_lm_white'))
        z += 3.6 if z < 60 else 3.0
    for lat in (-0.5, 0.0, 0.5):                             # the seams of the ball
        r = 11.06 * math.cos(lat)
        parts.append(kit.path('seam', [(r * math.cos(2 * math.pi * i / 32), r * math.sin(2 * math.pi * i / 32), 94 + 11.06 * math.sin(lat)) for i in range(33)], 0.12, 3, 'geo_lm_bronze'))
    kit.join(n + '_LOD0', parts)
    kit.join(n + '_LOD1', core(8) + ribs(16, 3, True))
    kit.join(n + '_LOD2', [kit.lathe('t', 0, 0, [(r, z) for z, r in TRUNK], 8, 'geo_lm_white'), kit.lathe('b', 0, 0, [(2, 83), (11, 94), (2, 105)], 8, 'geo_lm_gold')])
    kit.join(n + '_COL', [kit.lathe('t', 0, 0, [(r + 0.4, z) for z, r in TRUNK], 12, 'geo_lm_white'),
                          kit.lathe('b', 0, 0, [(11.4, 76), (17.2, 94), (20.0, 103), (6, 105)], 12, 'geo_lm_gold')])
