"""Kazakhstan concert hall: curved petals of blue glass tiles that lean over each other, dark glass between them."""
import math

# ground line of each petal from one end to the other, with the height of its upper edge
EAST = [((-1.6, 74.9), 42), ((5.2, 69.3), 39.5), ((12.5, 61.6), 37), ((20.6, 52.0), 34.5), ((28.7, 41.0), 32), ((36.5, 29.0), 30), ((45.0, 19.0), 28.5), ((54.6, 10.5), 27.5), ((59.3, -3.1), 27), ((60.5, -15.4), 27.5), ((59.3, -27.1), 29), ((55.7, -40.5), 31), ((48.8, -54.6), 33.5), ((41.4, -64.1), 36)]
WEST = [((-11.0, 69.9), 30), ((-14.2, 54.9), 31.5), ((-16.6, 43.0), 32), ((-18.5, 30.5), 31.5), ((-19.3, 17.0), 30.5), ((-18.0, 2.6), 29), ((-12.0, -14.0), 28), ((-5.0, -29.0), 28), ((2.0, -41.0), 29), ((11.5, -53.0), 31), ((22.0, -64.0), 33)]
LOW_WEST = [((-30.6, 70.0), 7), ((-38.2, 53.5), 12), ((-43.5, 36.6), 16), ((-45.6, 21.3), 19), ((-45.4, 3.8), 21), ((-44.8, -3.1), 22)]
SOUTH = [((-37.3, -12.6), 22), ((-34.8, -22.5), 21.5), ((-30.6, -36.0), 20), ((-25.7, -47.6), 18.5), ((-18.4, -60.6), 16.5), ((-9.3, -70.1), 14), ((2.2, -79.4), 11), ((14.5, -85.7), 8), ((29.0, -91.5), 4.5)]
CORE = [(20.8, -60.5), (32.6, -62.5), (41.4, -60.1), (48.8, -50.6), (53.7, -38.5), (56.3, -27.1), (57.5, -15.4), (56.3, -3.1), (50.0, 8.5), (38.3, 19.5), (34.0, 28.7), (26.9, 39.1), (17.3, 51.0), (8.8, 59.7), (0.4, 66.2), (-10.2, 62.8), (-11.7, 54.2), (-14.2, 43.3), (-16.7, 30.5), (-16.6, 17.6), (-15.3, 2.6), (-11.3, -12.7), (-4.6, -27.5), (1.9, -38.2), (11.4, -50.8)]
WEST_HALL = [(-18.4, 2.5), (-42.8, -2.1), (-43.4, 3.8), (-43.6, 21.3), (-41.5, 36.6), (-36.2, 53.5), (-29.6, 68.0), (-23.0, 67.8), (-14.2, 66.5), (-16.6, 54.0), (-18.7, 36.1), (-19.9, 22.5), (-19.3, 7.5)]
SOUTH_HALL = [(-15.8, -8.3), (-35.3, -13.6), (-33.2, -19.6), (-29.6, -29.9), (-24.9, -43.4), (-17.8, -56.3), (-10.5, -64.7), (0.3, -74.5), (9.1, -79.0), (13.3, -72.5), (18.3, -62.4), (11.8, -55.5), (2.3, -43.7), (-5.0, -31.9), (-11.3, -19.7)]
GROUND = [(6.3, 90.5), (26.2, 76.3), (43.5, 52.2), (50.6, 32.9), (60.6, 1.3), (62.4, -12.0), (59.4, -36.0), (46.4, -62.2), (34.9, -74.7), (30.2, -89.1), (14.5, -85.7), (-9.3, -70.1), (-25.7, -47.6), (-37.3, -12.6), (-45.4, 0), (-47.5, 13.6), (-45.0, 41.0), (-32.8, 72.5), (-11, 70), (0, 75)]


def finer(line, m):
    out = []
    for (p, h), (q, g) in zip(line, line[1:]):
        for k in range(m):
            t = k / float(m)
            out.append(((p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t), h + (g - h) * t))
    return out + [line[-1]]


def build(spec, kit):
    n = spec['id']
    blue, deep, dark, line = 'geo_lm_turquoise', 'geo_glass_blue', 'geo_glass_dark', 'geo_lm_steel'

    def petal(name, pts, inward, lean, material, rows, start=1.2, thick=0.9):
        """A curved wall that leans over: inward is the side (+1 left of the way along it, -1 right)."""
        count, dirs = len(pts), []
        for i in range(count):
            a, b = pts[max(0, i - 1)][0], pts[min(count - 1, i + 1)][0]
            d = math.hypot(b[0] - a[0], b[1] - a[1])
            dirs.append((-(b[1] - a[1]) / d * inward, (b[0] - a[0]) / d * inward))
        at = lambda i, z, o: (pts[i][0][0] + dirs[i][0] * (o + lean * (z / 30.0) ** 1.5 * 30.0), pts[i][0][1] + dirs[i][1] * (o + lean * (z / 30.0) ** 1.5 * 30.0), z)
        zs = lambda i: [start * 0 - 2.0] + [pts[i][1] * k / float(rows) for k in range(1, rows + 1)]
        outer = [[at(i, max(z, 0.0), 0.0)[:2] + (z,) for i in range(count)] for z in ()]
        grid = [[at(i, max(0.0, zs(i)[k]), 0.0)[:2] + (zs(i)[k],) for i in range(count)] for k in range(rows + 1)]
        back = [[at(i, max(0.0, zs(i)[k]), thick)[:2] + (zs(i)[k],) for i in range(count)] for k in range(rows + 1)]
        parts = [kit.loft(name, grid, material, True, False), kit.loft(name + 'in', back, deep, True, False),
                 kit.loft(name + 'top', [grid[-1], back[-1]], material, False, False)]
        for e in (0, -1):
            parts.append(kit.loft(name + 'end', [[g[e], b[e]] for g, b in zip(grid, back)], deep, False, False))
        return parts, at

    def petals(m, rows):
        out = []
        for name, pts, inward, lean in (('east', EAST, -1, 0.20), ('west', WEST, 1, 0.22), ('lw', LOW_WEST, 1, 0.52), ('south', SOUTH, 1, 0.5)):
            p = finer(pts, m)
            parts, at = petal(name, p, inward, lean, blue, rows)
            out.append((parts, p, at))
        return out

    def inside():
        return [kit.prism('ground', GROUND, -3, 0.6, 0, 'geo_lm_granite_grey'), kit.prism('core', CORE, 0, 20, 5.2, dark),
                kit.loft('roof', [[(2 + (x - 14) * k + 12, -4 + (y + 4) * k, z) for x, y in CORE] for k, z in ((0.89, 19.8), (0.80, 24), (0.6, 27), (0.32, 28.6), (0.05, 29))], deep, True),
                kit.prism('wh', WEST_HALL, 0, 9, 4.5, dark), kit.prism('sh', SOUTH_HALL, 0, 9, 4.5, dark)]

    parts = inside()
    for p, pts, at in petals(2, 7):
        parts += p
        count = len(pts)
        z = 2.5
        while z < 42:                                        # the pale joints between the rows of tiles
            run = []
            for i in range(count + 1):
                if i < count and pts[i][1] > z + 0.6:
                    q = at(i, z, -0.06)
                    run.append(q)
                else:
                    if len(run) > 1:
                        parts.append(kit.path('joint', run, 0.09, 3, line))
                    run = []
            z += 1.9
    for a, b, h in (((-3.4, 62.0), (-10.6, 59.5), 22), ((-15.0, 62.0), (-27.5, 64.5), 8)):      # the glass front between the petals
        parts.append(kit.wall_grid('front', b, a, 0.8, h, 6, max(2, h // 4), (0.92, 0.93), 0.15, dark))
    for k in range(5):
        parts.append(kit.box('stair', -12 - k, 74, 10 + k, 78 + 1.6 * k, -3, 0.55 - 0.1 * k + 0.2, 'geo_lm_granite_grey'))
    kit.join(n + '_LOD0', parts)
    low = inside()
    for p, _, _ in petals(1, 3):
        low += p
    kit.join(n + '_LOD1', low)
    kit.join(n + '_LOD2', [kit.prism('g', CORE, -3, 30, 0, blue), kit.prism('w', WEST_HALL, -3, 14, 0, blue), kit.prism('s', SOUTH_HALL, -3, 14, 0, blue)])
    col = [kit.prism('ground', GROUND, -3, 0.8, 0, 'geo_lm_granite_grey'), kit.prism('core', CORE, 0, 24, 0, dark)]
    for p, _, _ in petals(1, 3):
        col += p
    kit.join(n + '_COL', col)
