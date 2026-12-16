"""One of the two golden towers: a round body of golden glass that narrows upwards, a dark blade at its side, a small spire."""
import math

BLADE = 115.0                                                   # where the dark blade stands, degrees from the front


def build(spec, kit):
    n, h = spec['id'], 80.0
    r = lambda z: 17.5 - 7.6 * (z / 74.0) ** 1.15

    def shape(sides):
        b = math.radians(BLADE)
        ox, oy = math.sin(b), math.cos(b)
        blade = [[(ox * (r(z) + o) + oy * s, oy * (r(z) + o) - ox * s, z) for o, s in ((-3, -3.4), (2.2, -2.0), (2.2, 2.0), (-3, 3.4))] for z in (22, 40, 60, 78.5)]
        return [kit.cylinder('foot', 0, 0, 17.0, -3, 6, sides, None, 'geo_lm_granite_dark'),
                kit.lathe('body', 0, 0, [(r(z), z) for z in (6, 16, 26, 36, 46, 56, 66, 74)], sides, 'geo_glass_gold'),
                kit.cylinder('top', 0, 0, 8.6, 74, 75.2, sides, None, 'geo_lm_bronze'), kit.loft('blade', blade, 'geo_glass_dark'),
                kit.lathe('spire', 0, 0, [(2.6, 75), (1.7, 77.5), (0.5, 80), (0.12, 86)], 8, 'geo_lm_gold')]

    parts = shape(36)
    parts.append(kit.floors('floor', lambda z: kit.circle(0, 0, r(z), 36), 7.0, 74, 1.75, 0.16, 0.05, 'geo_lm_bronze'))
    for k in range(36):                                      # the upright joints of the glass
        a = 2 * math.pi * k / 36
        parts.append(kit.path('bar', [((r(z) + 0.02) * math.cos(a), (r(z) + 0.02) * math.sin(a), z) for z in (6, 26, 50, 74)], 0.07, 3, 'geo_lm_bronze'))
    for k in range(12):                                      # the dark staircase windows
        a, z = 2.2, 30 + k * 3.5
        parts.append(kit.panel('w', [(-0.8, 0), (0.8, 0), (0.8, 1.6), (-0.8, 1.6)], ((r(z) - 0.1) * math.cos(a), (r(z) - 0.1) * math.sin(a), z), 90 - math.degrees(a), 0.3, 'geo_glass_dark'))
    for k in range(24):
        a = 2 * math.pi * k / 24
        parts.append(kit.cylinder('knob', 8.8 * math.cos(a), 8.8 * math.sin(a), 0.25, 75, 76.4, 4, None, 'geo_lm_bronze'))
    kit.join(n + '_LOD0', parts)
    kit.join(n + '_LOD1', shape(16) + [kit.floors('floor', lambda z: kit.circle(0, 0, r(z), 16), 9.0, 74, 7, 0.4, 0.06, 'geo_lm_bronze')])
    kit.join(n + '_LOD2', [kit.lathe('body', 0, 0, [(17.2, -3), (r(40), 40), (9.9, 75)], 8, 'geo_glass_gold')])
    kit.join(n + '_COL', shape(14))
