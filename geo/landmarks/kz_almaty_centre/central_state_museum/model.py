"""Central State Museum: a long pale stone block of leaning pylons under a deep frieze, with eight capped turrets."""
import math

TURRETS = [(-54.3, 18.2), (-54.4, -20.1), (-17.8, -19.9), (-17.2, 18.2), (18.3, 18.1), (17.7, -19.7), (54.3, -19.9), (54.3, 18.2)]


def build(spec, kit):
    n = spec['id']
    stone, cream, blue, red = 'geo_lm_marble', 'geo_lm_cream', 'geo_glass_blue', 'geo_lm_granite_red'
    xs, ys = [t[0] for t in TURRETS], [t[1] for t in TURRETS]
    X, Y0, Y1 = max(xs), min(ys) + 1.2, max(ys) - 1.2
    body = [(-X, Y0), (X, Y0), (X, Y1), (-X, Y1)]
    mx = 13.2                                                # the middle part stands out to the front
    front = [(-mx, Y1 - 3), (mx, Y1 - 3), (mx, Y1 + 3.6), (-mx, Y1 + 3.6)]
    TOP, FR = 16.0, 11.6

    def octagon(x, y, r, z, t=math.pi / 8):
        return kit.circle(x, y, r, 8, z, None, t)

    def mass():
        parts = [kit.prism('wall', body, -3, FR + 0.2, 0, blue), kit.prism('mid', front, -3, FR + 1.2, 0, blue),
                 kit.loft('frieze', [[(x * k, y * j, z) for x, y in body] for k, j, z in ((1.0, 1.0, FR), (1.02, 1.05, FR + 0.8), (1.025, 1.06, TOP), (1.0, 1.0, TOP))], cream),
                 kit.prism('fm', [(-mx - 0.8, Y1 - 3), (mx + 0.8, Y1 - 3), (mx + 0.8, Y1 + 5.2), (-mx - 0.8, Y1 + 5.2)], FR + 1.0, TOP + 1.4, 0, cream),
                 kit.prism('socle', body, -3, 1.1, -0.9, red), kit.prism('socle', front, -3, 1.1, -0.9, red)]
        for x, y in TURRETS:
            parts += [kit.loft('turret', [octagon(x, y, r, z) for r, z in ((3.9, -3), (3.3, 14.0), (3.0, 17.2))], stone), kit.loft('tcap', [octagon(x, y, r, z) for r, z in ((3.3, 17.2), (3.5, 17.9), (3.5, 18.3))], cream),
                      kit.loft('cap', [octagon(x, y, r, z) for r, z in ((2.9, 18.3), (2.7, 19.5), (1.7, 20.6), (0.3, 21.0))], 'geo_lm_blue')]
        parts += [kit.loft('drum', [octagon(0, -1.5, r, z) for r, z in ((19.0, TOP - 0.5), (18.4, TOP + 1.8))], cream), kit.loft('dome', [octagon(0, -1.5, r, z) for r, z in ((17.2, TOP + 1.8), (15.6, TOP + 4.0), (11.0, TOP + 5.9), (4.5, TOP + 7.0), (0.3, TOP + 7.2))], 'geo_lm_blue')]
        return parts

    def pylon(x, y, sx, sy, wide, deep, top, foot):
        """A pier leaning against the wall; (sx, sy) points away from it."""
        tx, ty = -sy, sx
        rings = []
        for w, d, z in ((wide, foot, -2.0), (wide, foot, 0.6), (wide * 0.9, deep, top - 1.6), (wide * 1.35, deep + 0.7, top)):
            rings.append([(x + tx * a + sx * o, y + ty * a + sy * o, z) for a, o in ((-w / 2, -0.4), (-w / 2, d * 0.75), (-w / 4, d), (w / 4, d), (w / 2, d * 0.75), (w / 2, -0.4))])
        return kit.loft('pylon', rings, stone)

    def pylons(step):
        parts = []
        for s, y in ((1, Y1), (-1, Y0)):
            stops = [(-X + 3.6, -mx - 2.6), (mx + 2.6, X - 3.6)] if s > 0 else [(-X + 3.6, X - 3.6)]
            for a, b in stops:
                k = max(1, int((b - a) / step))
                for i in range(k + 1):
                    x = a + (b - a) * i / k
                    if min(math.hypot(x - t[0], y - t[1]) for t in TURRETS) > 4.0:
                        parts.append(pylon(x, y, 0, s, 2.5, 1.1, FR + 0.1, 2.5))
        for s in (1, -1):
            k = int((Y1 - Y0 - 7.2) / step)
            for i in range(k + 1):
                y = Y0 + 3.6 + (Y1 - Y0 - 7.2) * i / k
                parts.append(pylon(s * X, y, s, 0, 2.5, 1.1, FR + 0.1, 2.5))
        for x in (-12, -8.4, 8.4, 12):
            parts.append(pylon(x, Y1 + 3.6, 0, 1, 2.6, 1.2, FR + 1.1, 2.6))
        return parts

    parts = mass() + pylons(4.1)
    y = Y1 + 3.6
    # the portal: two strong piers and a pointed opening of blue glass over bronze doors
    for s in (-1, 1):
        parts.append(pylon(s * 4.7, y, 0, 1, 3.0, 2.0, FR + 1.1, 2.6))
        parts.append(kit.loft('gable', [[(s * 3.4, y, 9.4), (s * 3.4, y + 1.7, 9.4), (s * 3.4, y + 1.7, FR + 1.1), (s * 3.4, y, FR + 1.1)], [(0, y, 11.4), (0, y + 1.7, 11.4), (0, y + 1.7, FR + 1.1), (0, y, FR + 1.1)]], stone))
    parts += [kit.box('canopy', -3.2, y, 3.2, y + 1.6, 3.6, 4.5, stone), kit.box('door', -2.9, y, 2.9, y + 0.5, 0.2, 3.6, 'geo_lm_bronze')]
    for x in (-1.6, 0, 1.6):
        parts.append(kit.box('bar', x - 0.06, y, x + 0.06, y + 0.25, 4.5, 11.0 - abs(x) * 0.5, 'geo_lm_steel'))
    for z in (6.0, 7.6, 9.2):
        parts.append(kit.box('bar', -3.2, y, 3.2, y + 0.25, z, z + 0.12, 'geo_lm_steel'))
    for (a, b) in zip(body, body[1:] + body[:1]):            # the row of small triangular holes
        length = math.hypot(b[0] - a[0], b[1] - a[1])
        parts.append(kit.wall_grid('h', (a[0] * 1.022, a[1] * 1.055), (b[0] * 1.022, b[1] * 1.055), FR + 1.55, FR + 2.0, int(length / 0.9), 1, (0.5, 1), 0.2, 'geo_lm_shadow'))
    kit.join(n + '_LOD0', parts)
    kit.join(n + '_LOD1', mass() + pylons(8.2))
    kit.join(n + '_LOD2', [kit.prism('wall', body, -3, TOP, -1.5, cream), kit.loft('dome', [octagon(0, -1.5, r, z) for r, z in ((17.2, TOP), (13, TOP + 5), (1, TOP + 7))], 'geo_lm_blue')])
    kit.join(n + '_COL', [kit.prism('wall', body, -3, TOP, -1.5, cream), kit.prism('mid', front, -3, TOP + 1.4, -1.5, cream), kit.loft('dome', [octagon(0, -1.5, r, z) for r, z in ((18, TOP - 1), (13, TOP + 5), (1, TOP + 7))], cream)]
             + [kit.cylinder('t', x, y, 3.6, -3, 20.5, 8, None, stone) for x, y in TURRETS])
