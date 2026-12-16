"""St Nicholas Cathedral: red brick, three round gables on each side, five golden onion domes, three apses, a bell tower."""
import math

A, C = 9.0, 9.6                                              # half width (across) and half depth of the cube
TY = 21.5                                                    # the bell tower stands this far to the front


def build(spec, kit):
    n = spec['id']
    red, pale, gold, green, dark = 'geo_lm_brick_red', 'geo_lm_cream', 'geo_lm_gold', 'geo_roof_green', 'geo_glass_dark'
    box = lambda x0, y0, x1, y1: [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]

    def onion(x, y, r, z, h, sides, cross):
        prof = [(r * k, z + h * t) for k, t in ((0.80, 0.0), (1.04, 0.10), (1.18, 0.22), (1.14, 0.34), (0.92, 0.47), (0.58, 0.60), (0.30, 0.72), (0.13, 0.86), (0.05, 1.0))]
        parts = [kit.lathe('onion', x, y, prof, sides, gold)]
        if cross:
            t, c = z + h, cross
            parts += [kit.box('cr', x - 0.06, y - 0.06, x + 0.06, y + 0.06, t - 0.3, t + c, gold), kit.box('cr', x - c * 0.26, y - 0.05, x + c * 0.26, y + 0.05, t + c * 0.62, t + c * 0.69, gold),
                      kit.box('cr', x - c * 0.13, y - 0.05, x + c * 0.13, y + 0.05, t + c * 0.8, t + c * 0.86, gold)]
        return parts

    def half(x, y, r, z0, z1, sides, material, rise=0.0):
        """Half a round body against the back wall (to -y); rise > 0: its half dome."""
        ring = lambda k, z: [(x + r * k * math.cos(a), y - r * k * math.sin(a), z) for a in (math.pi * i / sides for i in range(sides + 1))]
        if rise:
            return kit.loft('hd', [ring(math.cos(t * math.pi / 2), z1 + rise * math.sin(t * math.pi / 2)) for t in (0, 0.25, 0.5, 0.75, 0.97)], material, True)
        return kit.loft('ap', [ring(1, z0), ring(1, z1)], material)

    def mass(sides):
        parts = [kit.prism('base', box(-A - 1.5, -C - 1.5, A + 1.5, C + 1.5), -3, 1.4, 0, 'geo_lm_granite_grey'), kit.prism('cube', box(-A, -C, A, C), -3, 14.2, 0, red), kit.prism('attic', box(-A + 1.6, -C + 1.6, A - 1.6, C - 1.6), 14, 17.2, 0, red)]
        for i in (-1, 0, 1):                                 # the round gables, as barrels right through the building
            for ring in ([(-A, None)], [(None, -C)]):
                across = ring[0][0] is not None
                m, r = i * (2 * C if across else 2 * A) / 3.0, (C if across else A) / 3.0 * 0.97
                arc = [(m + r * math.cos(t), 14.2 + r * math.sin(t)) for t in (math.pi * k / sides for k in range(sides + 1))]
                if across:
                    parts.append(kit.loft('za', [[(x, p, z) for p, z in arc] for x in (-A, A)], red))
                    parts.append(kit.loft('zr', [[(x, m + (p - m) * 1.04, 14.2 + (z - 14.2) * 1.06) for p, z in arc] for x in (-A + 0.5, A - 0.5)], green))
                else:
                    parts.append(kit.loft('za', [[(p, y, z) for p, z in arc] for y in (-C, C)], red))
                    parts.append(kit.loft('zr', [[(m + (p - m) * 1.04, y, 14.2 + (z - 14.2) * 1.06) for p, z in arc] for y in (-C + 0.5, C - 0.5)], green))
        parts += [kit.cylinder('drum', 0, 0, 3.1, 16.5, 23.4, sides * 2, None, red)] + onion(0, 0, 3.3, 23.4, 8.4, sides * 2, 2.4)
        for x in (-5.6, 5.6):
            for y in (-6.0, 6.0):
                parts += [kit.cylinder('drum', x, y, 1.65, 15.5, 20.2, sides * 2, None, red)] + onion(x, y, 1.75, 20.2, 4.6, sides * 2, 1.7)
        for x, r in ((0, 3.4), (-6.1, 2.7), (6.1, 2.7)):     # the three apses with golden half domes, to the back
            parts += [half(x, -C, r, -3, 11.0, sides, red), half(x, -C, r, 0, 11.0, sides, gold, 2.6 if r > 3 else 2.1)]
        # the low hall between the church and the bell tower, and the tower
        parts += [kit.prism('hall', box(-6.5, C, 6.5, 17), -3, 6.6, 0, red), kit.gable('hr', -6.9, C, 6.9, 17, 6.6, 2.4, green), kit.prism('narthex', box(-9.6, 16.5, 9.6, 25.5), -3, 6.0, 0, red), kit.gable('nr', -10, 16.1, 10, 25.9, 6.0, 2.4, green)]
        r8 = lambda r, z: kit.circle(0, TY, r, 8, z, None, math.pi / 8)
        parts += [kit.prism('tf', box(-3.0, TY - 3, 3.0, TY + 3), -3, 11, 0, red), kit.loft('t', [r8(2.95, 11), r8(2.8, 21.4)], red), kit.loft('tc', [r8(3.2, 21.4), r8(3.2, 22.0)], pale), kit.loft('spire', [r8(2.6, 22.0), r8(0.75, 29.0)], gold)] + onion(0, TY, 0.75, 29.0, 3.2, sides, 2.0)
        return parts

    parts = mass(10)
    walls = (((A, -C), (A, C)), ((A, C), (-A, C)), ((-A, C), (-A, -C)), ((-A, -C), (A, -C)))
    for i, (a, b) in enumerate(walls):
        parts.append(kit.wall_grid('wf', a, b, 2.0, 8.2, 3, 1, (0.36, 0.9), 0.14, pale, True))
        parts.append(kit.wall_grid('wn', a, b, 2.4, 7.9, 3, 1, (0.26, 0.9), 0.2, dark, True))
        if i in (0, 2):
            parts.append(kit.wall_grid('wf', a, b, 9.4, 15.2, 3, 1, (0.3, 0.9), 0.14, pale, True))
            parts.append(kit.wall_grid('wn', a, b, 9.7, 14.8, 3, 1, (0.21, 0.9), 0.2, dark, True))
        for k in range(3):                                   # the flat piers between the bays
            t = k / 3.0
            x, y = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t
            parts.append(kit.box('pier', x - 0.45, y - 0.45, x + 0.45, y + 0.45, -2, 14.2, red))
        ux, uy = (b[0] - a[0]), (b[1] - a[1])
        length = math.hypot(ux, uy)
        ux, uy = ux / length, uy / length
        for k in range(3):                                   # the pale rims of the round gables
            m, r = length * (k + 0.5) / 3.0, length / 6.0 * 0.93
            rim = [(a[0] + ux * (m + r * math.cos(t)) + uy * 0.1, a[1] + uy * (m + r * math.cos(t)) - ux * 0.1, 14.2 + r * math.sin(t)) for t in (math.pi * q / 10 for q in range(11))]
            parts.append(kit.path('rim', rim, 0.2, 4, pale))
    for x, r in ((0, 3.4), (-6.1, 2.7), (6.1, 2.7)):
        for t in ((-0.7, 0, 0.7) if r > 3 else (0,)):
            px, py, h = x + r * math.sin(t), -C - r * math.cos(t), 180 - math.degrees(t)
            parts += [kit.arch('af', (px, py, 2.0), h, 1.5, 5.4, 0.14, pale, False, 5), kit.arch('aw', (px, py, 2.3), h, 1.0, 4.9, 0.22, dark, False, 5)]
        for z in (8.2, 9.0, 10.7):
            ring = [(x + (r + 0.08) * math.cos(a), -C - (r + 0.08) * math.sin(a), z) for a in (math.pi * k / 12 for k in range(13))]
            parts.append(kit.path('ab', ring, 0.12, 4, pale))
    for cx, cy, r, z0, z1 in ((0, 0, 3.1, 18.2, 22.4), (-5.6, -6, 1.65, 17.4, 19.6), (5.6, -6, 1.65, 17.4, 19.6), (-5.6, 6, 1.65, 17.4, 19.6), (5.6, 6, 1.65, 17.4, 19.6)):
        for k in range(8):
            a = 2 * math.pi * k / 8
            parts.append(kit.arch('dw', (cx + r * 0.985 * math.sin(a), cy + r * 0.985 * math.cos(a), z0), math.degrees(a), r * 0.3, z1 - z0, 0.12, dark, False, 4))
        parts.append(kit.cylinder('dr', cx, cy, r + 0.2, z1 + 0.35, z1 + 0.7, 20, None, pale))
    for k in range(8):
        a = math.pi * k / 4
        for z0, z1, w in ((12.0, 15.6, 0.9), (16.8, 20.6, 1.1)):
            parts.append(kit.arch('bw', (2.63 * math.sin(a), TY + 2.63 * math.cos(a), z0), math.degrees(a), w, z1 - z0, 0.16, 'geo_lm_shadow', False, 5))
    for z in (11.0, 16.1):
        parts.append(kit.loft('bb', [kit.circle(0, TY, 3.1, 8, zz, None, math.pi / 8) for zz in (z, z + 0.4)], pale))
    for a, b in (((-9.6, 25.5), (-9.6, 16.5)), ((9.6, 16.5), (9.6, 25.5)), ((9.6, 25.5), (-9.6, 25.5))):
        k = max(2, int(math.hypot(b[0] - a[0], b[1] - a[1]) / 3.2))
        parts += [kit.wall_grid('nf', a, b, 1.6, 4.9, k, 1, (0.42, 0.96), 0.12, pale, True), kit.wall_grid('nw', a, b, 1.9, 4.7, k, 1, (0.3, 0.96), 0.18, dark, True)]
    kit.join(n + '_LOD0', parts)
    low = mass(5)
    for a, b in walls:
        low.append(kit.wall_grid('wn', a, b, 2.4, 14.8, 3, 2, (0.25, 0.8), 0.2, dark))
    kit.join(n + '_LOD1', low)
    far = [kit.prism('cube', box(-A, -C - 3, A, C), -3, 16.6, 0, red), kit.prism('hall', box(-8, C, 8, 25), -3, 7, 0, red), kit.lathe('d', 0, 0, [(3.1, 16), (3.1, 23), (3.7, 25), (0.1, 33)], 6, gold), kit.lathe('t', 0, TY, [(3, 0), (2.8, 22), (0.2, 34)], 6, red)]
    kit.join(n + '_LOD2', far)
    kit.join(n + '_COL', mass(4))
