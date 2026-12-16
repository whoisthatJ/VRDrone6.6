"""Palace of the Republic: a glass hall under one wide roof whose coffered eaves lean outwards, held by paired pylons."""
import math

ROOF = [(44.2, -59.6), (44.1, 59.8), (-44.2, 59.7), (-44.1, -59.8)]


def build(spec, kit):
    n = spec['id']
    pale, gold, glass, red = 'geo_lm_cream', 'geo_lm_bronze', 'geo_glass_teal', 'geo_lm_granite_red'
    x0, x1 = min(p[0] for p in ROOF), max(p[0] for p in ROOF)
    y0, y1 = min(p[1] for p in ROOF), max(p[1] for p in ROOF)
    x0, x1, y0, y1 = x0 + 1.5, x1 - 1.5, y0 + 1.5, y1 - 1.5

    def ring(inset, z):
        return [(x0 + inset, y0 + inset, z), (x1 - inset, y0 + inset, z), (x1 - inset, y1 - inset, z), (x0 + inset, y1 - inset, z)]

    BASE, HALL = 2.4, 10.6
    slope = ((12.0, 10.2), (7.5, 11.4), (2.2, 16.4), (0.0, 18.0), (0.0, 18.6))

    def mass():
        return [kit.loft('eaves', [ring(*slope[0]), ring(*slope[1])], pale, cap1=False), kit.loft('coffer', [ring(*slope[1]), ring(*slope[2])], gold, cap0=False, cap1=False),
                kit.loft('edge', [ring(*slope[2]), ring(*slope[3]), ring(*slope[4])], pale, cap0=False),
                kit.prism('stage', [(x0 + 24, y0 + 18), (x1 - 24, y0 + 18), (x1 - 24, y1 - 45), (x0 + 24, y1 - 45)], 18.5, 22.5, 0, pale),
                kit.prism('hall', [p[:2] for p in ring(10.5, 0)], -3, HALL, 0, glass), kit.prism('base', [p[:2] for p in ring(5.0, 0)], -3, BASE, 0, red)]

    def pylons(detail):
        parts = []
        for y, s in ((y1 - 10.5, 1), (y0 + 10.5, -1)):
            for cx in (-25.0, 25.0):
                for dx in (-3.6, 3.6):
                    a, b = cx + dx - 2.7, cx + dx + 2.7
                    d0, d1 = sorted((y - s * 0.5, y + s * 4.5))
                    rings = [[(a - f, d0, z), (b + f, d0, z), (b + f, d1, z), (a - f, d1, z)] for f, z in ((0, BASE - 0.1), (0, 9.2), (0.8, 10.5), (0.8, 11.2))]
                    parts.append(kit.loft('pylon', rings, pale))
                if detail:
                    d0, d1 = sorted((y, y + s * 3.4))
                    parts.append(kit.box('gap', cx - 1.0, d0, cx + 1.0, d1, BASE, 10.6, 'geo_lm_shadow'))
        return parts

    def flat(points, w, along):
        """A thin pale strip on the coffered slope."""
        (xa, ya, za), (xb, yb, zb) = points
        ox, oy = along[0] * w / 2, along[1] * w / 2
        return kit.loft('s', [[(xa - ox, ya - oy, za - 0.28), (xa + ox, ya + oy, za - 0.28), (xa + ox, ya + oy, za + 0.1), (xa - ox, ya - oy, za + 0.1)],
                              [(xb - ox, yb - oy, zb - 0.28), (xb + ox, yb + oy, zb - 0.28), (xb + ox, yb + oy, zb + 0.1), (xb - ox, yb - oy, zb + 0.1)]], pale, cap0=False, cap1=False)

    parts = mass() + pylons(True)
    inner, outer = ring(*slope[1]), ring(*slope[2])
    for i in range(4):
        a, b, c, d = inner[i], inner[(i + 1) % 4], outer[i], outer[(i + 1) % 4]
        length = math.hypot(d[0] - c[0], d[1] - c[1])
        ux, uy = (d[0] - c[0]) / length, (d[1] - c[1]) / length
        k = int(length / 1.9)
        for j in range(1, k):
            t = j / k
            parts.append(flat((tuple(a[m] + (b[m] - a[m]) * t for m in range(3)), tuple(c[m] + (d[m] - c[m]) * t for m in range(3))), 0.6, (ux, uy)))
    for k in range(0, 9):                                    # the belts across the coffers, then the fine ribs of the edge
        t = k / 8.0
        i0, z0 = slope[1][0] + (slope[2][0] - slope[1][0]) * t, slope[1][1] + (slope[2][1] - slope[1][1]) * t
        parts.append(kit.loft('b', [ring(i0 + 0.1, z0 - 0.2), ring(i0 - 0.25, z0 - 0.2), ring(i0 - 0.25, z0 + 0.16), ring(i0 + 0.1, z0 + 0.16)], pale, cap0=False, cap1=False))
    for k in range(4):
        i0, z0 = 2.0 - k * 0.55, 16.6 + k * 0.42
        parts.append(kit.loft('r', [ring(i0, z0), ring(i0 - 0.4, z0), ring(i0 - 0.4, z0 + 0.14), ring(i0, z0 + 0.14)], 'geo_lm_granite_grey', cap0=False, cap1=False))
    hall = [p[:2] for p in ring(10.5, 0)]
    for i in range(4):                                       # the joints of the glass and the dark doors' row
        a, b = hall[i], hall[(i + 1) % 4]
        length = math.hypot(b[0] - a[0], b[1] - a[1])
        parts += [kit.wall_grid('m', a, b, BASE, HALL, int(length / 2.1), 1, (0.05, 1), 0.12, 'geo_lm_granite_dark'),
                  kit.wall_grid('d', a, b, BASE, BASE + 2.6, int(length / 8), 1, (0.9, 1), 0.06, 'geo_glass_dark')]
    for z in (5.0, 6.9, 8.8):
        parts.append(kit.floors('m', lambda q: hall, z, z + 0.1, 99, 0.1, 0.14, 'geo_lm_granite_dark'))
    for k in range(8):                                       # the steps before the front
        parts.append(kit.box('step', -30 - k * 0.5, y1 - 5.5, 30 + k * 0.5, y1 - 4.6 + k * 0.75, -3, BASE - k * 0.3, red))
    kit.join(n + '_LOD0', parts)
    kit.join(n + '_LOD1', mass() + pylons(False))
    kit.join(n + '_LOD2', [kit.loft('eaves', [ring(*slope[0]), ring(*slope[4])], pale), kit.prism('hall', hall, -3, HALL, 0, glass)])
    kit.join(n + '_COL', [kit.loft('eaves', [ring(*slope[0]), ring(*slope[2]), ring(*slope[4])], pale), kit.prism('hall', hall, -3, HALL, 0, glass), kit.prism('base', [p[:2] for p in ring(5.0, 0)], -3, BASE, 0, red)])
