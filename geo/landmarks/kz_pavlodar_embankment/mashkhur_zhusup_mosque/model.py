"""Mashkhur Zhusup mosque: a tall pleated green dome like a tent, four brick minarets with green points, a split portal."""
import math

BASE = [(-33.0, -14.4), (-21.0, -20.3), (-15.7, -32.6), (-4.0, -27.3), (-2.8, -29.6), (-0.7, -29.3), (0.4, -27.1), (11.3, -33.5), (19.0, -19.9), (31.5, -14.1), (29.5, -2.9), (33.3, -0.4), (32.6, 2.1), (30.0, 3.3), (31.9, 12.3), (18.5, 18.9), (10.0, 37.3), (3.7, 36.4), (3.6, 38.5), (-4.5, 38.0), (-4.4, 36.5), (-11.2, 37.1), (-20.6, 16.8), (-32.5, 11.6), (-27.9, 1.8), (-30.7, 1.0), (-31.4, -2.3), (-27.8, -3.9)]
MID = [(13.1, 15.7), (10.0, 17.0), (-10.3, 17.0), (-11.9, 16.3), (-15.3, 13.5), (-18.1, 10.1), (-21.4, 2.0), (-21.3, -6.8), (-17.6, -14.9), (-11.2, -20.8), (-3.4, -23.7), (4.8, -23.4), (12.4, -20.1), (18.3, -14.2), (21.5, -6.6), (21.7, 1.7), (18.8, 9.4)]
UP = [(6.1, -16.4), (14.9, -8.7), (16.2, -4.9), (21.5, -6.6), (20.6, 5.7), (16.2, 4.4), (12.7, 10.7), (4.5, 16.9), (4.5, 17.0), (-2.6, 17.0), (-2.6, 16.6), (-7.2, 15.6), (-14.2, 11.2), (-17.2, 2.9), (-21.0, 3.9), (-20.5, -8.9), (-16.5, -7.1), (-10.8, -14.7), (-2.1, -17.6)]
MINARETS = ((-21.5, 17.8), (-21.9, -21.1), (19.75, -21.0), (19.55, 19.7))


def build(spec, kit):
    n = spec['id']
    brick, aqua, gold, glass, grey = 'geo_lm_brick', 'geo_lm_teal', 'geo_lm_gold', 'geo_glass_dark', 'geo_lm_granite_grey'

    def dome(sides, ribs):
        cone = [(14.2, 17.0), (13.4, 20.5), (11.9, 27.0), (10.1, 34.0), (8.6, 40.0)]
        cap = [(8.75, 39.6), (8.75, 40.3), (8.3, 42.6), (7.0, 45.3), (4.6, 47.4), (2.0, 48.4), (0.1, 48.6)]
        return [kit.lathe('dome', 0, 0, cone, sides, aqua, True, ribs, 0.045), kit.lathe('cap', 0, 0, cap, max(12, sides // 2), aqua), kit.cylinder('pin', 0, 0, 0.16, 48.5, 51.2, 6, 0.06, gold)]

    def minaret(x, y, sides):
        return [kit.lathe('shaft', x, y, [(2.5, -3), (2.35, 8), (2.05, 34), (1.85, 49.0)], sides, brick), kit.lathe('rim', x, y, [(1.9, 48.6), (2.8, 50.3), (2.8, 51.4)], sides, aqua, False),
                kit.cylinder('core', x, y, 0.8, 51, 54, 6, None, brick), kit.cylinder('eave', x, y, 2.5, 53.5, 54.5, 8, None, aqua), kit.cylinder('point', x, y, 1.45, 54.5, 62.0, 8, 0.12, aqua), kit.cylinder('pin', x, y, 0.07, 61.8, 63, 5, None, gold)]

    def mass(sides, ribs):
        parts = [kit.prism('base', BASE, -3, 8, 0, brick), kit.prism('mid', MID, 7, 13, 0, brick), kit.prism('up', UP, 12, 17.5, 0, brick)] + dome(sides, ribs)
        for x, y in MINARETS:
            parts += minaret(x, y, max(8, sides // 4))
        # the portal: two slabs with a tall narrow opening between them
        parts.append(kit.box('gate', -5.0, 16, 5.6, 27, 6, 25.0, brick))
        for s in (-1, 1):
            q = [(5.3, 0), (5.3, 17), (0.25, 17), (0.25, 14.6), (3.5, 0)]
            parts.append(kit.panel('slab', q if s > 0 else [(-a, b) for a, b in reversed(q)], (0.3, 27, 8), 0, 8.4, brick, True))
        for k in range(10):                                  # the stairs from the portal, then from the terrace
            parts.append(kit.box('stair', -7.0, 37 + k * 2.3, 8.0, 39.3 + k * 2.3, -3, 7.6 - k * 0.4, brick if k % 2 else 'geo_lm_brick_shade'))
            parts.append(kit.box('stair', -4.0, 64 + k * 2.2, 6.0, 66.2 + k * 2.2, -3, 3.6 - k * 0.4, brick if k % 2 else 'geo_lm_brick_shade'))
        parts.append(kit.box('land', -9.1, 48.9, 10.1, 64.2, -3, 3.4, brick))
        return parts

    parts = mass(72, 24)
    for z, r in ((36.2, 9.75), (41.6, 8.6), (40.4, 8.85)):
        parts.append(kit.loft('gold', [kit.circle(0, 0, r, 36, q) for q in (z, z + 0.28)], gold, cap0=False, cap1=False))
    for k in range(24):                                      # the points that hang from the cap, the fringe at the foot
        a = math.degrees(2 * math.pi * (k + 0.5) / 24)
        s, c = math.sin(math.radians(a)), math.cos(math.radians(a))
        parts.append(kit.panel('pt', [(-1.1, 0), (0, -3.2), (1.1, 0)], (8.75 * s, 8.75 * c, 39.8), a, 0.35, aqua))
        parts.append(kit.panel('fr', [(-1.7, 0), (1.7, 0), (0, 2.0)], (14.1 * s, 14.1 * c, 17.4), a, 0.3, aqua))
    parts += [kit.panel('glass', [(-3.6, 0), (3.6, 0), (0, 15)], (0.3, 29, 8), 0, 0.2, glass), kit.box('door', -1.0, 28.8, 1.6, 29.5, 8, 10.6, 'geo_lm_bronze')]
    for s in (-1, 1):
        for d in (0.0, 0.55, 1.1):                           # the leaning ribs of the opening
            parts.append(kit.path('rib', [(0.3 + s * (3.45 - d), 35.5 - d * 1.6, 8), (0.3 + s * 0.2, 35.5 - d * 1.6, 22.4)], 0.2, 4, 'geo_lm_brick_shade'))
        parts.append(kit.wall_grid('wr', (0.3 + s * 5.0 + 2.2, 35.45) if s < 0 else (0.3 + 5.1, 35.45), (0.3 - 5.1, 35.45) if s < 0 else (0.3 + 2.6, 35.45), 19.6, 22.4, 1, 3, (0.8, 0.4), 0.1, 'geo_lm_brick_shade'))
    for outline, z0, z1, bay in ((BASE, 2.2, 5.8, 2.4), (MID, 9.6, 12.0, 2.2), (UP, 14.0, 16.4, 2.2)):
        parts.append(kit.wall_windows('w', outline, z0, z1, bay, z1 - z0, (0.42, 0.9), glass, False, 3.5))
        parts.append(kit.band('b', outline, z1 + 1.3, z1 + 1.6, 0.15, 'geo_lm_brick_shade'))
    for x, y in MINARETS:
        for z in (10, 18, 26, 34, 42):
            parts.append(kit.cylinder('ring', x, y, 2.42 - (z - 8) * 0.0135, z, z + 0.3, 18, None, 'geo_lm_brick_shade'))
            parts.append(kit.box('slit', x - 0.2, y + 2.42 - (z - 8) * 0.0135 - 0.3, x + 0.2, y + 2.5 - (z - 8) * 0.0135, z + 3, z + 4.2, glass))
        for k in range(8):
            a = math.pi * k / 4
            parts.append(kit.tube('post', (x + 2.2 * math.cos(a), y + 2.2 * math.sin(a), 51.4), (x + 2.2 * math.cos(a), y + 2.2 * math.sin(a), 53.6), 0.16, 4, aqua))
    kit.join(n + '_LOD0', parts)
    low = mass(24, 0)
    for outline, z0, z1 in ((BASE, 2.2, 5.8), (MID, 9.6, 12.0)):
        low.append(kit.wall_windows('w', outline, z0, z1, 6, z1 - z0, (0.42, 0.9), glass, False, 5))
    kit.join(n + '_LOD1', low)
    far = [kit.prism('base', BASE, -3, 8, 0, brick), kit.prism('up', UP, 8, 17.5, 0, brick), kit.lathe('dome', 0, 0, [(14.2, 17), (8.6, 40), (6, 46), (0.1, 48.6)], 10, aqua)]
    far += [kit.cylinder('m', x, y, 2.4, -3, 62, 5, 1.0, brick) for x, y in MINARETS]
    kit.join(n + '_LOD2', far)
    kit.join(n + '_COL', mass(12, 0))
