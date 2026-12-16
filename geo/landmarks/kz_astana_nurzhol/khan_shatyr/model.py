"""Khan Shatyr: a leaning tent of cables and clear foil on an oval base; a steel cap and a mast."""
import math

TIP = (-13.2, 6.4)
# height, how wide the tent still is (1 = its foot)
CURVE = [(29.0, 0.97), (34.0, 0.87), (41.0, 0.755), (50.0, 0.63), (60.0, 0.505), (70.0, 0.40), (80.0, 0.305), (90.0, 0.215), (97.0, 0.135)]


def build(spec, kit):
    n = spec['id']
    a0, a1 = 100.0, 84.0
    cx, cy = 5.9, -8.1

    def ring(z, k, sides, out=0.0):
        # the foot is the mapped oval; higher up the tent shrinks towards the foot of the mast
        t = (z - 24.0) / 80.0
        x, y = cx + (TIP[0] - cx) * max(0, min(1, t * 1.15)), cy + (TIP[1] - cy) * max(0, min(1, t * 1.15))
        return [(x + (a0 * k - 2 + out) * math.cos(2 * math.pi * i / sides), y + (a1 * k + out) * math.sin(2 * math.pi * i / sides), z) for i in range(sides)]

    def body(sides):
        parts = [kit.loft('berm', [ring(-3, 1.0, sides), ring(1, 1.0, sides), ring(17, 0.985, sides)], 'geo_lm_limestone'),
                 kit.loft('glass', [ring(17, 0.955, sides), ring(22, 0.955, sides)], 'geo_glass_dark', True),
                 kit.loft('belt', [ring(22, 0.99, sides), ring(24, 1.0, sides), ring(29, 0.975, sides)], 'geo_lm_granite_grey', True),
                 kit.loft('tent', [ring(z, k, sides) for z, k in CURVE], 'geo_lm_steel', True),
                 kit.lathe('cap', TIP[0], TIP[1], [(11.8, 96.0), (10.6, 99.5), (9.9, 103.5), (8.8, 108.0)], max(12, sides // 3), 'geo_lm_granite_dark', False),
                 kit.tube('mast', (TIP[0], TIP[1], 106), (TIP[0] - 3.0, TIP[1] + 1.0, 150), 0.9, 8, 'geo_lm_white', 0.35)]
        return parts

    parts = body(72)
    S = 72
    for i in range(0, S, 2):                                 # the cables from the cap to the ring
        parts.append(kit.path('cable', [ring(z, k, S, 0.1)[i] for z, k in CURVE], 0.2, 3, 'geo_lm_white'))
    for z, k in CURVE[1:-1]:
        r = ring(z, k, S, 0.1)
        parts.append(kit.path('hoop', r + [r[0]], 0.16, 3, 'geo_lm_membrane'))
    for i in range(0, 36):                                   # the round vents in the belt
        a = 2 * math.pi * i / 36
        x, y = cx + 96.8 * math.cos(a), cy + 82.8 * math.sin(a)
        ux, uy = math.cos(a) * 84.0, math.sin(a) * 100.0
        d = math.hypot(ux, uy)
        parts.append(kit.tube('vent', (x, y, 26.4), (x + ux / d * 3.0, y + uy / d * 3.0, 26.9), 1.35, 8, 'geo_lm_steel'))
        parts.append(kit.tube('mouth', (x + ux / d * 2.9, y + uy / d * 2.9, 26.88), (x + ux / d * 3.1, y + uy / d * 3.1, 26.91), 1.1, 8, 'geo_lm_shadow'))
    for z in (98.5, 101.0, 103.5, 106.0):
        parts.append(kit.cylinder('ridge', TIP[0], TIP[1], 11.2 - (z - 98.5) * 0.28, z, z + 0.4, 24, None, 'geo_lm_steel'))
    # the entrance and its stairs, towards the boulevard
    h = math.radians(104.0)
    ox, oy = math.sin(h), math.cos(h)
    px, py = cx + ox * 92, cy + oy * 84
    c = lambda along, out: (px + ox * out + oy * along, py + oy * out - ox * along)
    parts.append(kit.prism('porch', [c(-19, -8), c(19, -8), c(19, 10), c(-19, 10)], -2, 13, 0, 'geo_lm_granite_grey'))
    parts.append(kit.prism('porchglass', [c(-16, 9), c(16, 9), c(16, 10.2), c(-16, 10.2)], 5, 12, 0, 'geo_glass_dark'))
    for k in range(6):
        parts.append(kit.prism('stair', [c(-17, 10), c(17, 10), c(17, 13 + 3 * k), c(-17, 13 + 3 * k)], -2, 5.0 - k * 0.8, 0, 'geo_lm_granite_grey'))
    kit.join(n + '_LOD0', parts)
    kit.join(n + '_LOD1', body(28))
    kit.join(n + '_LOD2', [kit.loft('t', [ring(0, 1, 12), ring(29, 0.97, 12), ring(50, 0.63, 12), ring(97, 0.13, 12)], 'geo_lm_steel'), kit.cylinder('m', TIP[0], TIP[1], 1.2, 96, 150, 4, None, 'geo_lm_white')])
    kit.join(n + '_COL', body(20))
