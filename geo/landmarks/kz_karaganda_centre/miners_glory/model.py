"""Miner's Glory, Karaganda: two miners, one in a cap with his jacket over his shoulders and one bare to the waist,
hold a block of coal over their heads; a rock face stands at the right. +y is towards the avenue."""
K = 0.0197                                                   # metres in one point of the measured photograph
FLOOR = 2.15                                                 # the top of the plinth
METAL, STONE = 'geo_lm_granite_dark', 'geo_lm_granite_grey'


def bodies():
    """Measured on photograph 046: (across, down, towards the viewer, radius) in its points."""
    def line(*c):
        return [[c[i], c[i + 1]] for i in range(len(c) - 1)]
    b = []
    # the miner in the cap
    b += [[(147, 170, 0, 18), (147, 183, 3, 14)], [(147, 198, 0, 13), (147, 212, 0, 15)], [(140, 157, 0, 15), (154, 157, 0, 15), (147, 160, 18, 5)], [(147, 176, 18, 4), (147, 170, 14, 4)],
          [(115, 212, 0, 16), (180, 212, 0, 16), (128, 250, 5, 22), (168, 250, 5, 22)], [(128, 250, 5, 21), (168, 250, 5, 21), (138, 325, 0, 21), (164, 325, 0, 21)]]
    b += line((112, 208, 0, 15), (108, 152, 0, 13), (107, 104, 0, 10), (106, 92, 2, 11)) + line((182, 208, 0, 15), (182, 152, 0, 13), (180, 108, 0, 10), (179, 94, 2, 11))
    b += line((138, 332, 0, 22), (124, 398, 6, 17), (106, 458, 0, 12), (100, 471, 0, 9), (82, 473, 14, 7)) + line((166, 332, 0, 22), (188, 396, 14, 18), (202, 455, 16, 13), (204, 470, 16, 9), (208, 472, 34, 8))
    b += [[(112, 212, -6, 14), (88, 310, -10, 8), (108, 322, 6, 7), (118, 240, 8, 12)], [(112, 212, -8, 12), (184, 212, -8, 12), (92, 312, -18, 6), (205, 318, -18, 6)], [(184, 214, -4, 12), (206, 308, -4, 6), (190, 300, 10, 6)]]   # the jacket
    # the miner bare to the waist, his head turned to his friend
    b += [[(246, 170, 0, 18), (242, 183, 4, 14)], [(248, 198, 0, 14), (252, 214, 0, 16)], [(228, 178, 8, 4), (232, 170, 6, 5)],
          [(226, 220, 0, 17), (284, 222, 0, 17), (238, 252, 6, 23), (270, 252, 4, 23)], [(238, 252, 6, 22), (270, 252, 4, 22), (234, 318, 0, 20), (258, 318, 0, 20)]]
    b += line((222, 214, 0, 16), (212, 154, 0, 13), (220, 110, 0, 10), (224, 96, 2, 11)) + line((290, 224, 0, 16), (316, 282, 2, 13), (334, 316, 4, 10), (342, 322, 6, 10))
    b += line((256, 326, 0, 22), (286, 394, 12, 18), (308, 455, 12, 13), (310, 470, 12, 9), (318, 472, 30, 8)) + line((234, 326, 0, 22), (208, 398, -8, 18), (184, 455, -10, 12), (180, 470, -10, 9), (158, 473, -2, 7))
    # the coal overhead, in broken layers
    b += [[(x, y, t, 3) for x, y in o for t in (-d, d)] for o, d in (((((98, 74), (94, 86), (238, 90), (246, 76)), 24)), ((((108, 46), (93, 66), (97, 78), (250, 76), (252, 62), (228, 48)), 27)),
                                                                     ((((116, 41), (112, 52), (240, 54), (236, 44)), 21)))]
    # the rock face
    b += [[(x, y, t, 4) for x, y in o for t in (z0, z1)] for o, z0, z1 in ((((300, 332), (348, 326), (350, 372), (296, 370)), -26, 10), (((308, 366), (336, 366), (338, 408), (300, 408)), -24, 4),
                                                                           (((262, 396), (324, 400), (322, 440), (240, 440)), -30, 2), (((214, 420), (318, 430), (322, 478), (210, 478)), -34, 6),
                                                                           (((206, 330), (232, 340), (262, 420), (212, 424)), -32, -6))]
    return [[((205 - x) * K, t * K, FLOOR + (480 - y) * K, r * K) for x, y, t, r in body] for body in b]


def build(spec, kit):
    n = spec['id']

    def base():
        return [kit.box('bed', -5.0, -5.85, 5.0, 5.85, -2, 0.18, STONE), kit.box('green', -4.75, -5.6, 4.75, 5.6, 0, 0.3, 'geo_roof_green'), kit.box('plinth', -3.6, -1.35, 3.6, 1.35, -2, FLOOR - 0.33, STONE),
                kit.box('plate', -3.3, -1.1, 3.3, 1.1, FLOOR - 0.33, FLOOR, METAL)]

    parts = base() + [kit.statue('miners', bodies(), METAL, 0.05, 11000, 3)]
    for y in (-1.36, 1.36):                                  # the joints of the plinth: two courses of big blocks
        s = 1 if y > 0 else -1
        parts.append(kit.box('j', -3.6, y - 0.012, 3.6, y + 0.012, 0.95, 0.98, 'geo_lm_shadow'))
        for z0, z1, xs in ((0.3, 0.95, (-2.95, -0.6, 1.5, 3.0)), (0.98, FLOOR - 0.33, (-2.5, -1.1, 0.0, 1.2, 2.5))):
            parts += [kit.box('j', s * x - 0.015, y - 0.012, s * x + 0.015, y + 0.012, z0, z1, 'geo_lm_shadow') for x in xs]
    kit.join(n + '_LOD0', parts)
    kit.join(n + '_LOD1', base() + [kit.statue('miners', bodies(), METAL, 0.10, 1300)])
    far = [kit.box('bed', -5.0, -5.85, 5.0, 5.85, -2, 0.25, 'geo_roof_green'), kit.box('plinth', -3.6, -1.35, 3.6, 1.35, -2, FLOOR, STONE)]
    figures = [(-2.9, 2.5, FLOOR, 5.0), (-1.9, 2.2, 5.0, 7.9), (-1.0, 2.3, 7.9, 10.9)]
    kit.join(n + '_LOD2', far + [kit.box('m', a, -0.4, b, 0.4, z0, z1, METAL) for a, b, z0, z1 in figures])
    kit.join(n + '_COL', [kit.box('bed', -5.0, -5.85, 5.0, 5.85, -2, 0.3, STONE), kit.box('plinth', -3.6, -1.35, 3.6, 1.35, -2, FLOOR, STONE)] + [kit.box('m', a, -0.6, b, 0.6, z0, z1, STONE) for a, b, z0, z1 in figures])
