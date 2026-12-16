"""Nur Gasyr mosque: a white cube with tall latticed openings, four white minarets with golden tops, a golden dome."""
import math

MINARETS = [(-13.8, 13.3), (14.2, 13.1), (-14.3, -12.8), (13.5, -13.5)]
TERRACE = [(-19.8, 36.1), (-21.2, -18.8), (20.4, -19.8), (21.9, 35.2)]
T = max(p[1] for p in TERRACE) - 0.5                       # the front edge of the terrace
A = 14.6                                                     # half of the cube


def build(spec, kit):
    n = spec['id']
    white, marble, gold, dark = 'geo_lm_white', 'geo_lm_marble', 'geo_lm_gold', 'geo_glass_dark'
    sq = lambda r: [(-r, -r), (r, -r), (r, r), (-r, r)]

    def mass(sides):
        parts = [kit.prism('terrace', TERRACE, -3, 1.8, 0, 'geo_lm_granite_grey'), kit.prism('cube', sq(A), -3, 28.6, 0, white), kit.prism('step', sq(A * 0.72), 28.6, 31.0, 0, white),
                 kit.lathe('drum', 0, 0, [(8.1, 31.0), (8.1, 33.4), (8.4, 33.8)], sides, white, False), kit.pointed_dome('dome', 0, 0, 7.7, 33.8, 9.0, 1.08, sides, 12 if sides > 12 else 6, gold),
                 kit.cylinder('pin', 0, 0, 0.16, 42.6, 45.6, 6, 0.05, gold)]
        for x, y in MINARETS:
            parts += [kit.prism('mb', [(x - 3.3, y - 3.3), (x + 3.3, y - 3.3), (x + 3.3, y + 3.3), (x - 3.3, y + 3.3)], -3, 30.0, 0, white), kit.loft('mc', [kit.circle(x, y, r, 8, z, None, math.pi / 8) for r, z in ((3.2, 30.0), (2.3, 31.6))], marble),
                      kit.lathe('shaft', x, y, [(2.2, 31.0), (1.95, 47.0), (2.9, 48.2), (2.9, 49.2), (1.6, 49.2), (1.5, 55.0), (1.9, 55.6), (1.9, 56.0)], max(8, sides // 2), white, False),
                      kit.lathe('cap', x, y, [(1.55, 56.0), (1.6, 57.4), (0.9, 59.4), (0.25, 60.6), (0.12, 63.0)], max(6, sides // 2), gold)]
        # the entrance stands before the front wall
        parts += [kit.box('portal', -7.0, A, 7.0, A + 3.2, -3, 17.5, white), kit.box('ptop', -7.5, A, 7.5, A + 3.7, 17.5, 18.4, marble)]
        return parts

    parts = mass(32)
    walls = [((A, -A), (A, A)), ((A, A), (-A, A)), ((-A, A), (-A, -A)), ((-A, -A), (A, -A))]
    for i, (a, b) in enumerate(walls):
        ux, uy = (b[0] - a[0]) / (2 * A), (b[1] - a[1]) / (2 * A)
        out = (uy, -ux)
        head = math.degrees(math.atan2(out[0], out[1]))
        for s in (0.31, 0.5, 0.69) if i != 1 else (0.17, 0.83):    # tall arched openings with a lattice
            x, y = a[0] + ux * 2 * A * s, a[1] + uy * 2 * A * s
            w = 4.2 if i != 1 else 3.2
            parts += [kit.arch('fr', (x, y, 3.4), head, w + 0.9, 21.6, 0.14, marble), kit.arch('op', (x, y, 3.8), head, w, 20.8, 0.2, dark)]
            for k in range(1, 6):
                u = -w / 2 + w * k / 6
                top = 17.5 if abs(u) > 1.3 else 20.0
                parts.append(kit.panel('lv', [(u - 0.07, 0), (u + 0.07, 0), (u + 0.07, top), (u - 0.07, top)], (x, y, 3.8), head, 0.3, white))
            for k in range(1, 13):
                parts.append(kit.panel('lh', [(-w / 2, 0), (w / 2, 0), (w / 2, 0.14), (-w / 2, 0.14)], (x, y, 3.8 + k * 1.4), head, 0.3, white))
        parts.append(kit.wall_grid('fz', a, b, 26.2, 27.6, 20, 1, (0.5, 0.8), 0.1, marble, 'pointed'))
    for z0, z1, d in ((28.0, 28.9, 0.5), (25.6, 25.9, 0.2), (1.8, 3.0, 0.3)):
        parts.append(kit.floors('c', lambda z: sq(A), z0, z1, 99, z1 - z0, d, marble))
    parts += [kit.arch('pf', (0, A + 3.2, 1.8), 0, 9.4, 14.2, 0.15, marble), kit.arch('pn', (0, A + 3.2, 1.8), 0, 7.8, 13.0, 0.22, dark), kit.box('door', -1.9, A + 3.2, 1.9, A + 3.6, 1.8, 6.2, 'geo_lm_bronze')]
    for k in range(6):
        parts.append(kit.box('stair', -9 + k * 0.03, T - 1, 9 - k * 0.03, T + 3.4 - k * 0.6, -2, 0.28 * (k + 1), marble))
    for x, y in MINARETS:
        for z in (30.2, 47.9, 49.0, 55.4):
            r = 3.5 if z < 31 else 3.0 if z < 50 else 2.0
            parts.append(kit.cylinder('ring', x, y, r, z, z + 0.3, 16, None, gold if z > 50 else marble))
        sqm = [(x - 3.3, y - 3.3), (x + 3.3, y - 3.3), (x + 3.3, y + 3.3), (x - 3.3, y + 3.3)]
        for a, b in zip(sqm, sqm[1:] + sqm[:1]):
            parts.append(kit.wall_grid('mw', a, b, 4, 28, 1, 3, (0.42, 0.8), 0.12, marble, 'pointed'))
            parts.append(kit.wall_grid('ms', a, b, 4.8, 27.2, 1, 3, (0.1, 0.66), 0.16, dark, 'pointed'))
    for k in range(16):
        a = 2 * math.pi * k / 16
        parts.append(kit.panel('dw', [(-0.5, 0), (0.5, 0), (0.5, 1.6), (-0.5, 1.6)], (8.05 * math.sin(a), 8.05 * math.cos(a), 31.4), math.degrees(a), 0.1, dark))
    kit.join(n + '_LOD0', parts)
    low = mass(12)
    for a, b in walls:
        low.append(kit.wall_grid('op', a, b, 3.8, 24.4, 3, 1, (0.5, 1), 0.2, dark))
    kit.join(n + '_LOD1', low)
    far = [kit.prism('cube', sq(A + 1.5), -3, 29.5, 0, white), kit.lathe('dome', 0, 0, [(8, 29), (8, 36), (0.2, 43)], 7, gold)] + [kit.cylinder('m', x, y, 2.2, 0, 60, 5, 1.2, white) for x, y in MINARETS]
    kit.join(n + '_LOD2', far)
    kit.join(n + '_COL', [kit.prism('terrace', TERRACE, -3, 1.8, 0, marble), kit.prism('cube', sq(A + 0.6), -3, 29.5, 0, white), kit.lathe('dome', 0, 0, [(8, 29), (8, 36), (0.2, 43)], 10, gold), kit.box('portal', -7.5, A, 7.5, A + 3.6, -3, 18.4, white)] + [kit.cylinder('m', x, y, 3.2, 0, 63, 8, 1.0, white) for x, y in MINARETS])
