"""Annunciation Cathedral, Pavlodar: red brick, a green dome with a golden onion over it, four corner turrets, a three-arched belfry."""
import math


def build(spec, kit):
    n = spec['id']
    red, deep, gold, green, dark = 'geo_lm_brick_red', 'geo_lm_granite_red', 'geo_lm_gold', 'geo_roof_green', 'geo_glass_dark'

    def onion(x, y, r, z, h, sides, cross):
        prof = [(r * k, z + h * t) for k, t in ((0.78, 0.0), (1.05, 0.10), (1.20, 0.24), (1.14, 0.40), (0.88, 0.55), (0.48, 0.68), (0.2, 0.78), (0.07, 0.9), (0.05, 1.0))]
        t, c = z + h, cross
        return [kit.lathe('onion', x, y, prof, sides, gold), kit.box('cr', x - 0.07, y - 0.07, x + 0.07, y + 0.07, t - 0.3, t + c, gold), kit.box('cr', x - c * 0.26, y - 0.06, x + c * 0.26, y + 0.06, t + c * 0.60, t + c * 0.68, gold),
                kit.box('cr', x - c * 0.13, y - 0.06, x + c * 0.13, y + 0.06, t + c * 0.8, t + c * 0.86, gold)]

    def half(x, y, r, z0, z1, sides, material, rise=0.0):
        ring = lambda k, z: [(x + r * k * math.cos(a), y - r * k * math.sin(a), z) for a in (math.pi * i / sides for i in range(sides + 1))]
        if rise:
            return kit.loft('hd', [ring(math.cos(t * math.pi / 2), z1 + rise * math.sin(t * math.pi / 2)) for t in (0, 0.3, 0.6, 0.97)], material, True)
        return kit.loft('ap', [ring(1, z0), ring(1, z1)], material)

    def mass(sides):
        parts = [kit.box('plinth', -16.6, -8.4, 16.6, 8.4, -3, 2.6, deep), kit.box('plinth', -11.4, -11.4, 11.4, 11.4, -3, 2.5, deep),
                 kit.box('cube', -11, -11, 11, 11, -3, 21.0, red), kit.box('arms', -16, -7.8, 16, 7.8, -3, 20.0, red), kit.box('eave', -16.5, -8.3, 16.5, 8.3, 20.0, 20.5, green), kit.box('attic', -9, -9, 9, 9, 20.5, 23.6, red)]
        parts += [kit.cylinder('dd', 0, 0, 8.3, 23.4, 24.6, sides * 2, None, red), kit.dome('gd', 0, 0, 8.2, 24.6, 6.2, sides * 2, 6, green), kit.cylinder('drum', 0, 0, 3.1, 29.0, 35.0, sides * 2, None, red)] + onion(0, 0, 3.9, 35.0, 7.2, sides * 2, 4.0)
        for x in (-8.4, 8.4):
            for y in (-8.4, 8.4):
                parts += [kit.box('ct', x - 2.9, y - 2.9, x + 2.9, y + 2.9, 20, 24.4, red), kit.box('ce', x - 3.2, y - 3.2, x + 3.2, y + 3.2, 24.4, 24.9, deep), kit.cylinder('cd', x, y, 1.75, 24.8, 31.0, sides * 2, None, red)] + onion(x, y, 2.25, 31.0, 4.6, sides * 2, 2.8)
                for h, dx, dy in ((0, 0, 2.95), (90, 2.95, 0), (180, 0, -2.95), (270, -2.95, 0)):
                    parts.append(kit.panel('cg', [(2.6 * math.cos(math.pi * k / sides), 2.2 * math.sin(math.pi * k / sides)) for k in range(sides + 1)], (x + dx * 0.55, y + dy * 0.55, 24.8), h, 1.3, red, True))
        for s in (-1, 1):                                    # the little onion over each arm
            parts += [kit.cylinder('ad', s * 13.2, 0, 1.3, 20.4, 24.6, sides * 2, None, red)] + onion(s * 13.2, 0, 1.75, 24.6, 3.8, sides * 2, 2.0)
        for x, r in ((0, 4.6), (-7.6, 3.0), (7.6, 3.0)):     # the apses, to the east
            parts += [half(x, -11, r, -3, 14.5, sides, red), half(x, -11, r + 0.25, 14.5, 14.9, sides, green, 2.2)]
        # the west part with the three-arched belfry
        parts += [kit.box('west', -7.5, 10.5, 8.5, 15, -3, 18.5, red), kit.box('wb', -7.8, 14.5, 8.8, 21.5, -3, 11.6, red), kit.box('wc', -8.2, 14.2, 9.2, 21.9, 11.6, 12.1, green)]
        for i in range(3):
            x = 0.5 + (i - 1) * 5.5
            for y0, y1 in ((20.3, 21.5), (14.6, 15.6)):
                for q in (-1, 1):
                    parts.append(kit.box('pier', x + q * 2.2 - 0.55, y0, x + q * 2.2 + 0.55, y1, 12, 16.2, red))
                arc = [(2.7 * math.cos(math.pi * k / sides), 2.7 * math.sin(math.pi * k / sides)) for k in range(sides + 1)]
                for (xa, za), (xb, zb) in zip(arc, arc[1:]):
                    parts.append(kit.loft('arch', [[(x + xa, y, 16.2 + za), (x + xb, y, 16.2 + zb), (x + xb * 0.6, y, 16.2 + zb * 0.6), (x + xa * 0.6, y, 16.2 + za * 0.6)] for y in (y0, y1)], red))
            for k in range(sides):                           # its barrel roof
                a, b = math.pi * k / sides, math.pi * (k + 1) / sides
                parts.append(kit.loft('barrel', [[(x + r * math.cos(t), y, 16.2 + r * math.sin(t)) for r, t in ((2.72, a), (2.72, b), (2.95, b), (2.95, a))] for y in (14.3, 21.9)], green))
            parts += [kit.cylinder('bd', x, 18, 0.75, 18.6, 20.6, sides * 2, None, red)] + onion(x, 18, 1.05, 20.6, 2.3, sides * 2, 1.5)
        return parts

    parts = mass(8)
    for s in (-1, 1):                                        # the arms: a blind arch with three tall windows, a row of round gables
        h = 90 if s > 0 else 270
        x = s * 16.0
        parts += [kit.arch('blind', (x, 0, 3.6), h, 11.6, 13.6, 0.12, deep, False, 10), kit.arch('wm', (x, 0, 4.4), h, 2.1, 9.8, 0.22, dark, False)]
        for q in (-1, 1):
            parts += [kit.arch('ws', (x, q * 3.6, 4.4), h, 1.7, 8.0, 0.22, dark, False), kit.panel('sw', [(-0.5, 0), (0.5, 0), (0.5, 1.2), (-0.5, 1.2)], (s * 16.6, q * 4.5, 0.6), h, 0.08, dark)]
        for z, d in ((17.2, 0.25), (18.0, 0.45), (18.9, 0.6)):
            parts.append(kit.box('corn', min(x, x + s * d), -7.8 - d, max(x, x + s * d), 7.8 + d, z, z + 0.5, deep))
        for k in range(6):
            y = -6.5 + k * 2.6
            parts += [kit.arch('kok', (x - s * 0.4, y, 20.4), h, 2.6, 1.6, 0.5, green, False, 6), kit.arch('kok', (x - s * 0.4, y, 20.4), h, 2.2, 1.35, 0.62, red, False, 6)]
        for yy in (-9.4, 9.4):
            parts.append(kit.arch('cw', (s * 11.0, yy, 7.0), h, 1.0, 4.4, 0.14, dark, False, 4))
    for x in (-8.4, 8.4):
        for y in (-8.4, 8.4):
            for k in range(6):
                a = 2 * math.pi * (k + 0.5) / 6
                parts.append(kit.arch('tw', (x + 1.72 * math.sin(a), y + 1.72 * math.cos(a), 27.2), math.degrees(a), 0.75, 2.4, 0.12, dark, False, 4))
            parts.append(kit.cylinder('tr', x, y, 1.95, 30.2, 30.6, 16, None, deep))
    for k in range(8):
        a = 2 * math.pi * (k + 0.5) / 8
        s, c = math.sin(a), math.cos(a)
        parts.append(kit.arch('dw', (3.05 * s, 3.05 * c, 31.4), math.degrees(a), 1.1, 2.7, 0.14, dark, False, 5))
        parts += [kit.cylinder('rw', 7.0 * s, 7.0 * c, 0.85, 26.0, 27.6, 10, None, 'geo_lm_white')]
        parts.append(kit.arch('gk', (8.1 * s, 8.1 * c, 23.6), math.degrees(a), 4.0, 2.2, 0.5, red, False, 6))
    for r, z in ((3.35, 34.2), (3.3, 30.6)):
        parts.append(kit.cylinder('ring', 0, 0, r, z, z + 0.4, 20, None, deep))
    for x, r in ((0, 4.6), (-7.6, 3.0), (7.6, 3.0)):
        for t in ((-0.8, 0, 0.8) if r > 4 else (0,)):
            parts.append(kit.arch('aw', (x + r * math.sin(t), -11 - r * math.cos(t), 4.6), 180 - math.degrees(t), 1.1, 6.4, 0.16, dark, False, 5))
    parts += [kit.arch('porch', (0.5, 21.5, 0.6), 0, 6.6, 8.6, 0.14, deep, False, 10), kit.arch('door', (0.5, 21.5, 0.6), 0, 2.4, 4.4, 0.24, 'geo_lm_bronze', False)]
    for s, x in ((-1, -7.8), (1, 8.8)):
        parts.append(kit.arch('pb', (x, 18, 0.6), 90 * s, 4.4, 7.6, 0.14, deep, False, 8))
        for z in (4.0, 8.6, 13.4):
            parts.append(kit.arch('pw', (-7.5 if s < 0 else 8.5, 12.7, z), 90 * s, 1.0, 2.5, 0.14, dark, False, 4))
    for i in range(3):
        parts.append(kit.cylinder('bell', 0.5 + (i - 1) * 5.5, 18, 0.7, 14.2, 15.6, 12, 0.35, 'geo_lm_bronze'))
    kit.join(n + '_LOD0', parts)
    low = mass(4)
    for s in (-1, 1):
        low.append(kit.arch('wm', (s * 16.0, 0, 4.4), 90 * s, 7.5, 9.8, 0.22, dark, False, 3))
    kit.join(n + '_LOD1', low)
    far = [kit.box('cube', -11, -11, 11, 11, -3, 24, red), kit.box('arms', -16, -7.8, 16, 7.8, -3, 20, red), kit.box('west', -7.8, 10, 8.8, 21.5, -3, 18, red), kit.dome('gd', 0, 0, 8.2, 24, 6.5, 8, 2, green), kit.lathe('o', 0, 0, [(3, 29), (3, 35), (4.6, 37), (0.1, 44)], 6, gold)]
    far += [kit.lathe('t', x, y, [(1.8, 24), (1.8, 31), (2.6, 32.5), (0.1, 37)], 5, gold) for x in (-8.4, 8.4) for y in (-8.4, 8.4)]
    kit.join(n + '_LOD2', far)
    kit.join(n + '_COL', mass(3))
