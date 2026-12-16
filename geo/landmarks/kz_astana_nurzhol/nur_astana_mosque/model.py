"""Nur-Astana mosque: white walls with pointed niches, a ribbed golden dome, small golden domes, four minarets, a court with arcades."""
import math


def build(spec, kit):
    n = spec['id']
    white, gold, dark = 'geo_lm_white', 'geo_lm_gold', 'geo_glass_dark'
    hall = [(-25, -22), (25, -22), (25, 22), (-25, 22)]
    near, far = [(-14.5, -27), (14.5, -27)], [(-30, 21), (30, 21)]      # the pair at the wall to Mecca; the pair at the court

    def minaret(x, y, sides):
        return [kit.prism('b', [(x - 4.4, y - 4.4), (x + 4.4, y - 4.4), (x + 4.4, y + 4.4), (x - 4.4, y + 4.4)], -3, 17, 0, white),
                kit.loft('n', [[(x + sx * w, y + sy * w, z) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))] for w, z in ((4.4, 17), (3.1, 21), (3.0, 31))], white),
                kit.cylinder('g1', x, y, 3.9, 31, 32.4, sides, None, white), kit.cylinder('s1', x, y, 2.25, 32.4, 44, sides, 2.15, white),
                kit.cylinder('s2', x, y, 2.0, 44, 49.5, sides, None, white), kit.cylinder('g2', x, y, 3.3, 49.5, 51.2, sides, None, white),
                kit.cylinder('s3', x, y, 1.9, 51.2, 57.6, sides, 1.8, white), kit.pointed_dome('d', x, y, 1.95, 57.6, 3.6, 1.15, sides, 5, gold),
                kit.tube('f', (x, y, 61), (x, y, 63), 0.12, 4, gold)]

    def shape(sides):
        parts = [kit.prism('hall', hall, -3, 15.5, 0, white), kit.prism('mid', [(-17, -27), (17, -27), (17, 24), (-17, 24)], -3, 17.5, 0, white),
                 kit.prism('up', [(-13.5, -13.5), (13.5, -13.5), (13.5, 13.5), (-13.5, 13.5)], 15, 21.5, 0, white),
                 kit.cylinder('drum', 0, 0, 10.6, 21.5, 25.5, sides, None, white), kit.pointed_dome('dome', 0, 0, 10.6, 25.5, 14.5, 1.08, sides, 10, gold, 24 if sides > 30 else 0, 0.09)]
        for x, y in near + far:
            parts += minaret(x, y, 12 if sides > 30 else 6)
        # the court in front, walls round it
        for b in ((-26, 25, -20, 62), (20, 25, 26, 62), (-26, 56, 26, 62)):
            parts.append(kit.box('arc', b[0], b[1], b[2], b[3], -3, 7.2, white))
        return parts

    parts = shape(48)
    parts += [kit.tube('finial', (0, 0, 39.6), (0, 0, 43), 0.2, 6, gold), kit.lathe('ball', 0, 0, [(0.1, 40.4), (0.55, 41), (0.1, 41.6)], 8, gold)]
    for k in range(20):                                      # the windows of the drum
        a = 360.0 * k / 20
        parts.append(kit.arch('w', (10.5 * math.sin(math.radians(a)), 10.5 * math.cos(math.radians(a)), 22.4), a, 1.1, 2.3, 0.14, dark, False, 4))
    for side in (-1, 1):
        for k in range(5):                                   # five bays a side: a pointed niche, a half-round window in the roof line
            y = -14.5 + k * 7.6
            h = 90 * side
            parts += [kit.arch('nb', (side * 25, y, 0.6), h, 6.2, 11.6, 0.22, 'geo_lm_marble', True), kit.arch('n', (side * 25.2, y, 0.6), h, 5.2, 10.6, 0.05, white, True),
                      kit.arch('lf', (side * 24.6, y, 12.4), h, 6.6, 4.6, 0.8, white, False, 8, 1.2), kit.arch('l', (side * 25.35, y, 13.3), h, 5.0, 3.0, 0.14, dark, False, 8, 0.5)]
            for dx in (-1.0, 1.0):
                parts.append(kit.arch('w', (side * 25.25, y + dx, 2.0), h, 1.0, 3.2, 0.06, dark, True, 4))
            parts.append(kit.cylinder('oc', side * 25.2, y, 0.45, 7.6, 8.4, 8, None, dark))
            parts.append(kit.pointed_dome('sd', side * 19.5, y, 2.8, 15.5, 4.0, 1.05, 16, 6, gold, 12, 0.06))
    for side in (-1, 1):
        for x in (-7.5, 0, 7.5):
            parts.append(kit.pointed_dome('sd', x, side * 18.5, 2.6, 17.5, 3.8, 1.05, 16, 6, gold, 12, 0.06))
    # the wall to Mecca: the half dome over the niche
    parts += [kit.arch('mf', (0, -13.4, 15.5), 180, 22, 6.0, 0.5, white, False, 10, 0.1), kit.arch('mg', (0, -13.9, 16.6), 180, 17, 4.6, 0.1, gold, False, 10, 0.1)]
    for x, y in near + far:
        for h, dx, dy in ((0, 0, 1), (90, 1, 0), (180, 0, -1), (270, -1, 0)):
            parts += [kit.arch('w', (x + dx * 4.4, y + dy * 4.4, 8), h, 1.2, 3.2, 0.08, dark, True, 4), kit.box('sl', x + dx * 3.05 - 0.35, y + dy * 3.05 - 0.35, x + dx * 3.05 + 0.35, y + dy * 3.05 + 0.35, 22.6, 29.6, 'geo_lm_granite_grey')]
    # the entrance
    parts += [kit.box('portal', -8, 23, 8, 27.5, -3, 18.5, white), kit.arch('pf', (0, 27.5, 0), 0, 11, 15.6, 0.3, 'geo_lm_marble', True), kit.arch('p', (0, 27.8, 0), 0, 9, 14, 0.06, 'geo_lm_turquoise', True), kit.arch('pd', (0, 27.86, 0), 0, 5, 7.4, 0.06, dark, True)]
    # the arcades of the court
    for k in range(6):
        y = 28.5 + k * 5.6
        for side in (-1, 1):
            parts += [kit.arch('a', (side * 26, y, 0.4), 90 * side, 3.4, 5.0, 0.07, 'geo_lm_shadow', False, 6), kit.arch('a', (side * 20, y, 0.4), -90 * side, 3.4, 5.0, 0.07, 'geo_lm_shadow', False, 6),
                      kit.dome('cd', side * 23, y, 2.3, 7.2, 1.8, 12, 3, white)]
    for k in range(7):
        x = -16.8 + k * 5.6
        for y, h in ((62, 0), (56, 180)):
            parts.append(kit.arch('a', (x, y, 0.4), h, 3.4, 5.0, 0.07, 'geo_lm_shadow', False, 6))
        parts.append(kit.dome('cd', x, 59, 2.3, 7.2, 1.8, 12, 3, white))
    parts += [kit.box('gate', -4.5, 55, 4.5, 63.5, -3, 11, white), kit.arch('ga', (0, 63.5, 0), 0, 5, 8.6, 0.08, 'geo_lm_shadow', True), kit.dome('gd', 0, 59.3, 3.2, 11, 3, 16, 4, white)]
    kit.join(n + '_LOD0', parts)
    kit.join(n + '_LOD1', shape(16))
    kit.join(n + '_LOD2', [kit.prism('hall', hall, -3, 17, 0, white), kit.pointed_dome('dome', 0, 0, 10.6, 17, 23, 1.0, 8, 5, gold)] + [kit.cylinder('m', x, y, 3, -3, 60, 4, 1.8, white) for x, y in near + far])
    kit.join(n + '_COL', shape(12))
