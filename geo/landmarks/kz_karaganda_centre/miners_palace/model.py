"""Miners' Palace of Culture: pale blue walls, a white six-column portico with golden capitals, pointed window frames,
six white statues over the columns."""
import math

OUT = [(43.2, -23.9), (43.0, 19.5), (15.9, 19.3), (15.9, 23.8), (-15.9, 23.6), (-15.8, 19.0), (-44.3, 18.8), (-44.2, -23.3), (-29.4, -23.2), (-29.5, 5.0), (-16.3, 5.1), (-16.2, -11.6), (-21.2, -11.6), (-21.1, -49.9), (-14.0, -49.8), (-13.2, -84.8), (-13.8, -105.7), (-3.2, -105.6), (-3.4, -49.9), (21.1, -49.8), (21.0, -12.5), (15.5, -12.5), (15.5, 5.4), (29.3, 5.5), (29.4, -24.0)]
PORTICO = 23.7                                               # the plane of the middle part

STATUE, TALL = 16.35, 3.35                                   # the foot of the statues and their height


def statues(kit):
    """The six figures over the columns, from the one over the first column (+x, the left of the photograph)."""
    p = kit.person
    figures = [
        p(right=((0.27, 0.02, 0.80), (0.41, 0.05, 0.94)), cap=True, coat=(0.44, 0.10)),                                          # a man in a cap, one arm flung out
        p(right=((0.19, 0.03, 0.66), (0.05, 0.12, 0.68)), left=((-0.19, 0.03, 0.66), (-0.04, 0.12, 0.62)), skirt=(0.15, 0.15), hair=True, slim=0.9)
        + [[(0.06, 0.13, 0.73, 0.03), (-0.03, 0.14, 0.73, 0.03), (0.02, 0.13, 0.64, 0.03)]],                                     # a woman, both hands at her breast
        p(right=((0.20, 0.02, 0.64), (0.13, 0.12, 0.50)), left=((-0.20, 0.02, 0.64), (-0.08, 0.13, 0.55)), coat=(0.10, 0.145), cap=True)
        + [[(0.23, 0.13, 0.42, 0.026), (-0.12, 0.14, 0.58, 0.03)], [(-0.12, 0.14, 0.58, 0.042), (-0.04, 0.14, 0.545, 0.042)]],    # a man in a long coat with a drill
        p(right=((0.21, 0.04, 0.68), (0.14, 0.13, 0.66)), left=((-0.19, 0.03, 0.62), (-0.11, 0.12, 0.44)), skirt=(0.21, 0.125), hair=True, slim=0.95)
        + [[(0.21, 0.12, 0.72, 0.065), (0.12, 0.13, 0.64, 0.04)], [(0.12, 0.13, 0.64, 0.035), (-0.13, 0.13, 0.40, 0.042)]],       # a woman with a sheaf
        p(left=((-0.19, 0.02, 0.63), (-0.10, 0.13, 0.55)), coat=(0.45, 0.09)) + [[(-0.07, 0.15, 0.57, 0.018), (-0.17, 0.14, 0.49, 0.018)]],   # a man, one hand at his belt
        p(right=((0.19, 0.05, 0.67), (0.05, 0.14, 0.70)), left=((-0.21, 0.07, 0.74), (-0.31, 0.12, 0.86)), coat=(0.42, 0.115))
        + [[(0.02, 0.14, 0.70, 0.035), (-0.10, 0.15, 0.755, 0.028)], [(-0.10, 0.15, 0.755, 0.014), (-0.41, 0.15, 1.00, 0.014)]]]  # a man with a dombra
    return [kit.placed(f, (12.25 - 4.9 * k, PORTICO + 1.6, STATUE), TALL) for k, f in enumerate(figures)]


def build(spec, kit):
    n = spec['id']
    blue, white, gold, red, glass = 'geo_lm_pale_blue', 'geo_lm_white', 'geo_lm_gold', 'geo_roof_red', 'geo_glass_dark'
    cols = [-12.25 + 4.9 * k for k in range(6)]

    def mass(sides):
        parts = [kit.prism('body', OUT, -3, 12.0, 0, blue), kit.prism('foot', OUT, -3, 0.9, -0.12, 'geo_lm_granite_pink'), kit.prism('corn', OUT, 12.0, 12.7, -0.45, white), kit.prism('roof', OUT, 12.7, 13.0, -0.15, red),
                 kit.box('mid', -15.9, 2, 15.9, PORTICO - 5.2, 11, 15.0, white), kit.box('midc', -16.5, 1.5, 16.5, PORTICO - 4.8, 15.0, 15.6, white), kit.box('attic', -15.6, 2.4, 15.6, PORTICO - 5.6, 15.6, 17.3, white),
                 kit.box('steps', -14.5, PORTICO - 1, 14.5, PORTICO + 4.2, -2, 0.45, 'geo_lm_granite_pink'), kit.box('steps', -14.2, PORTICO - 0.9, 14.2, PORTICO + 3.0, -2, 0.9, 'geo_lm_granite_pink')]
        for x in cols:
            parts += [kit.cylinder('col', x, PORTICO + 1.6, 0.72, 0.9, 11.3, sides, 0.6, white), kit.box('base', x - 0.95, PORTICO + 0.65, x + 0.95, PORTICO + 2.55, 0.8, 1.35, white), kit.box('ent', x - 0.95, PORTICO - 5, x + 0.95, PORTICO + 2.6, 12.3, 14.4, white),
                      kit.box('entc', x - 1.7, PORTICO - 5, x + 1.7, PORTICO + 3.3, 14.4, 15.4, white), kit.box('ped', x - 0.6, PORTICO + 1.0, x + 0.6, PORTICO + 2.2, 15.4, 16.0, red), kit.box('pl', x - 0.6, PORTICO + 1.0, x + 0.6, PORTICO + 2.2, 16.0, STATUE, white)]
        return parts

    parts = mass(16)
    for x in cols:
        parts += [kit.lathe('cap', x, PORTICO + 1.6, [(0.62, 11.2), (0.72, 11.6), (1.0, 12.3)], 12, gold, False)]
        for z0, z1, d in ((13.0, 13.2, 1.1), (13.7, 13.9, 1.3)):
            parts.append(kit.box('m', x - d, PORTICO - 5, x + d, PORTICO + 2.75, z0, z1, white))
    parts += [kit.box('pw', -13.6, PORTICO - 0.3, 13.6, PORTICO + 0.08, 0.5, 12.0, 'geo_lm_cream')]
    y = PORTICO + 0.08
    for k in range(5):                                       # between the columns: a door or a window, a tall pointed window over it
        x = -9.8 + 4.9 * k
        parts += [kit.panel('fr', [(-1.6, 0), (1.6, 0), (1.6, 10.9), (-1.6, 10.9)], (x, y, 0.9), 0, 0.08, white), kit.arch('orn', (x, y, 5.6), 0, 2.6, 5.9, 0.12, gold), kit.arch('wh', (x, y, 5.6), 0, 2.2, 5.3, 0.16, white), kit.arch('w', (x, y, 5.8), 0, 1.8, 4.9, 0.2, glass),
                  kit.panel('orn', [(-1.2, 0), (1.2, 0), (1.2, 0.9), (-1.2, 0.9)], (x, y, 4.5), 0, 0.12, gold), kit.arch('dw', (x, y, 0.9), 0, 2.2, 3.5, 0.14, white, False), kit.arch('d', (x, y, 0.9), 0, 1.8, 3.2, 0.2, 'geo_lm_bronze' if 0 < k < 4 else glass, False)]
        for u in (-0.3, 0.3):
            parts.append(kit.panel('bar', [(u - 0.04, 0), (u + 0.04, 0), (u + 0.04, 4.2), (u - 0.04, 4.2)], (x, y, 5.8), 0, 0.24, 'geo_lm_bronze'))
        for q in range(1, 5):
            parts.append(kit.panel('bar', [(-0.9, 0), (0.9, 0), (0.9, 0.08), (-0.9, 0.08)], (x, y, 5.8 + q * 0.85), 0, 0.24, 'geo_lm_bronze'))
    for s in (-1, 1):
        for k in range(4):                                   # the wings: four pointed frames with two windows each
            x, FRONT = s * (22.6 + 4.3 * k), 19.48 if s > 0 else 19.0
            parts += [kit.arch('f', (x, FRONT, 0.95), 0, 3.1, 8.9, 0.10, white), kit.arch('g', (x, FRONT, 0.95), 0, 2.6, 8.4, 0.14, gold), kit.arch('h', (x, FRONT, 0.95), 0, 2.1, 7.9, 0.18, white)]
            for z, hh in ((1.2, 2.2), (5.3, 2.5)):
                parts += [kit.panel('w', [(-0.85, 0), (0.85, 0), (0.85, hh), (-0.85, hh)], (x, FRONT, z), 0, 0.22, glass), kit.panel('b', [(-0.04, 0), (0.04, 0), (0.04, hh), (-0.04, hh)], (x, FRONT, z), 0, 0.26, white)]
            parts.append(kit.panel('o', [(-0.8, 0), (0.8, 0), (0.8, 0.8), (-0.8, 0.8)], (x, FRONT, 4.0), 0, 0.22, gold))
    figures = statues(kit)
    parts += [kit.statue('statue', f, white, 0.03, 1500) for f in figures]
    kit.join(n + '_LOD0', parts)
    low = mass(6) + [kit.statue('statue', f, white, 0.06, 220) for f in figures]
    for s in (-1, 1):
        FRONT = 19.48 if s > 0 else 19.0
        low.append(kit.wall_grid('w', (s * 22.6 + (8.6 if s > 0 else 0) + (2.1 if s > 0 else 2.1), FRONT), (s * 22.6 - (12.9 if s < 0 else 0) - 2.1, FRONT), 1.2, 9.4, 4, 2, (0.4, 0.6), 0.15, glass))
    low.append(kit.wall_grid('w', (12.2, PORTICO), (-12.2, PORTICO), 0.9, 10.8, 5, 2, (0.4, 0.8), 0.15, glass))
    kit.join(n + '_LOD1', low)
    kit.join(n + '_LOD2', [kit.prism('body', OUT, -3, 13, 0, blue), kit.box('mid', -15.9, 2, 15.9, PORTICO + 2, 12, 17, white)])
    kit.join(n + '_COL', mass(6) + [kit.box('s', x - 0.45, PORTICO + 1.1, x + 0.45, PORTICO + 2.1, 16.0, STATUE + TALL, white) for x in cols])
