"""Ak Orda: the outside shape only. White wings, a round colonnade in the middle, a blue dome with a golden spire."""
import math

LEFT = [(-23.7, 6.2), (-23.9, 14.5), (-48.5, 13.9), (-47.2, -47.0), (-22.3, -46.5), (-22.4, -35.0), (-35.0, -35.2), (-36.0, 5.9)]
RIGHT = [(29.0, 15.2), (29.4, 7.6), (41.9, 7.7), (42.8, -34.1), (30.2, -34.3), (30.6, -45.4), (55.4, -45.1), (54.4, 16.0)]
MIDDLE = [(-36.0, 5.9), (-35.0, -35.2), (42.8, -34.1), (41.9, 7.7)]
DOME = (1.0, -9.6)


def build(spec, kit):
    n = spec['id']
    white, glass = 'geo_lm_white', 'geo_glass_blue'

    def shape(sides):
        return [kit.prism('l', LEFT, -3, 27, 0, white), kit.prism('r', RIGHT, -3, 27, 0, white), kit.prism('m', MIDDLE, -3, 30, 0, white),
                kit.cylinder('rot', 0.6, 5.4, 13.4, -3, 22, sides, None, glass), kit.cylinder('ent', 0.6, 5.4, 16.2, 22, 33.5, sides, None, white),
                kit.cylinder('drum', DOME[0], DOME[1], 16.4, 30, 37.5, sides, None, white),
                kit.lathe('dome', DOME[0], DOME[1], [(15.6, 37.5), (15.5, 40), (14.6, 44), (12.6, 48), (9.4, 51.6), (5.2, 54), (2.2, 55)], sides, 'geo_lm_blue'),
                kit.lathe('lantern', DOME[0], DOME[1], [(2.6, 54.4), (2.4, 57), (1.5, 58.5), (1.1, 62), (0.35, 77.4)], 8, 'geo_lm_gold')]

    parts = shape(40)
    for o in (LEFT, RIGHT):
        parts.append(kit.wall_windows('w', o, 14.5, 26.0, 4.1, 3.9, (0.5, 0.56), glass, shortest=7))
        parts.append(kit.wall_windows('w', o, 1.6, 13.0, 4.1, 11.4, (0.5, 0.86), glass, shortest=7))
        for z, h, d in ((0.0, 1.2, 0.5), (13.3, 0.9, 0.55), (26.4, 1.0, 0.9)):
            parts.append(kit.band('c', o, z, z + h, d, 'geo_lm_marble'))
    for a, b in (((-23.6, 6.3), (-13.0, 6.5)), ((14.6, 7.5), (29.3, 7.6))):      # glass between the wings and the round middle
        parts.append(kit.wall_grid('g', b, a, 2, 26, 4, 5, (0.84, 0.86), 0.1, glass))
    parts.append(kit.wall_grid('w', (-22, -35.0), (30, -34.3), 2, 28, 11, 5, (0.5, 0.6), 0.1, glass))
    for k in range(10):                                      # the colonnade
        a = math.radians(-8 + 196 * k / 9.0)
        x, y = 0.6 + 16.3 * math.cos(a), 5.4 + 16.3 * math.sin(a)
        parts += [kit.cylinder('col', x, y, 0.95, 0.5, 20.6, 12, 0.82, 'geo_lm_marble'), kit.cylinder('cap', x, y, 1.35, 20.6, 22, 12, None, 'geo_lm_marble')]
    for z, r, h in ((-1, 21, 1.0), (-1, 19.5, 1.5)):
        parts.append(kit.cylinder('step', 0.6, 5.4, r, z, h, 40, None, 'geo_lm_granite_grey'))
    ring = lambda r: (lambda z: kit.circle(0.6, 5.4, r, 40))
    parts.append(kit.floors('belt', ring(16.2), 22.2, 34, 10.8, 0.7, 0.9, 'geo_lm_marble'))
    for z0, z1 in ((24.4, 26.4), (28.4, 31.6)):              # the window bands over the columns
        for k in range(16):
            a = -6 + 192 * k / 15.0
            parts.append(kit.panel('w', [(-1.2, 0), (1.2, 0), (1.2, z1 - z0), (-1.2, z1 - z0)], (0.6 + 16.15 * math.cos(math.radians(a)), 5.4 + 16.15 * math.sin(math.radians(a)), z0), 90 - a, 0.12, glass))
    for k in range(24):
        a = 2 * math.pi * k / 24
        parts.append(kit.path('rib', [(DOME[0] + r * math.cos(a), DOME[1] + r * math.sin(a), z) for r, z in ((15.7, 37.5), (15.6, 40), (14.7, 44), (12.7, 48), (9.5, 51.7), (5.3, 54.1))], 0.13, 3, 'geo_lm_gold'))
    parts.append(kit.floors('drumbelt', lambda z: kit.circle(DOME[0], DOME[1], 16.4, 40), 36.6, 38, 2, 0.9, 0.6, 'geo_lm_marble'))
    for o in (LEFT, RIGHT):                                  # the balustrade
        parts.append(kit.band('bal', o, 27.4, 28.5, 0.0, 'geo_lm_marble'))
    kit.join(n + '_LOD0', parts)
    low = shape(14)
    for o in (LEFT, RIGHT):
        low.append(kit.wall_windows('w', o, 1.6, 26, 8, 8, (0.5, 0.75), glass, shortest=20))
    kit.join(n + '_LOD1', low)
    kit.join(n + '_LOD2', [kit.prism('l', LEFT, -3, 27, 0, white), kit.prism('r', RIGHT, -3, 27, 0, white), kit.prism('m', MIDDLE, -3, 32, 0, white),
                           kit.lathe('dome', DOME[0], DOME[1], [(15.6, 30), (15.5, 40), (9.4, 51.6), (0.4, 78)], 8, 'geo_lm_blue')])
    kit.join(n + '_COL', shape(12))
