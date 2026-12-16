"""KazMunayGas: two stepped towers with corner turrets, a bridge with a great arch between them, long low curved wings."""
import math

WINGS = ([(-63.7, 2.8), (-76.7, 6.6), (-97.8, 17.3), (-117.3, 30.7), (-134.9, 46.5), (-150.3, 64.4), (-158.2, 76.7), (-143.3, 86.8), (-135.9, 75.3), (-122.0, 59.1), (-106.2, 44.9), (-88.6, 32.8), (-69.6, 23.2), (-63.6, 20.5)],
         [(52.1, 19.7), (74.0, 31.0), (91.8, 42.6), (107.9, 56.5), (122.1, 72.4), (134.1, 90.0), (143.7, 109.0), (149.3, 124.9), (166.3, 119.1), (160.3, 101.9), (149.6, 80.7), (136.3, 61.2), (120.6, 43.6), (102.6, 28.2), (82.9, 15.2), (61.6, 5.0), (52.0, 2.1)])
F = 3.35                                                     # a storey
X0, X1, Y0, Y1 = -24.5, 13.2, 2.4, 20.1                      # the bridge
MID = (X0 + X1) / 2.0


def box(x0, x1, y0=Y0, y1=Y1):
    return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]


def build(spec, kit):
    n = spec['id']
    stone, red, pale, glass = 'geo_lm_limestone', 'geo_lm_granite_red', 'geo_lm_marble', 'geo_glass_dark'
    towers = ((-63.6, -24.5, -1), (13.2, 52.1, 1))

    def shape():
        parts = [kit.prism('wing', o, -3, 7 * F, 0, stone) for o in WINGS]
        for x0, x1, side in towers:
            parts.append(kit.prism('tower', box(x0, x1), -3, 17 * F, 0, stone))
            inner = (x1 - 17, x1) if side < 0 else (x0, x0 + 17)          # two storeys more towards the arch
            parts.append(kit.prism('step', box(*inner), 17 * F, 19 * F, 0, stone))
            xt = x1 - 5.5 if side < 0 else x0 + 5.5
            parts.append(kit.prism('turret', box(xt - 5.2, xt + 5.2, 6, 16.4), 19 * F, 20.4 * F, 0, pale))
        # the bridge with its arch: two piers and the part over them
        curve = [(x + MID, z) for x, z in reversed(kit.arch_outline(25.4, 27.5, False, 10, 18.5)[2:])]
        for x0, x1 in ((X0, MID - 12.7), (MID + 12.7, X1)):
            parts.append(kit.prism('pier', box(x0, x1), -3, 13 * F, 0, stone))
        for (xa, za), (xb, zb) in zip(curve, curve[1:]):
            if xb - xa > 0.01:
                parts.append(kit.loft('vault', [[(xa, y, za), (xb, y, zb), (xb, y, 13 * F), (xa, y, 13 * F)] for y in (Y0, Y1)], stone))
        return parts

    parts = shape()
    for o in WINGS:
        parts += [kit.wall_windows('w', o, 4.6, 7 * F - 0.5, 3.2, F, (0.52, 0.56), glass, shortest=4),
                  kit.floors('c', lambda z, o=o: o, 7 * F - 0.2, 7 * F + 1, 3, 0.9, 0.5, pale), kit.floors('c', lambda z, o=o: o, 4.0, 4.5, 3, 0.5, 0.25, pale), kit.floors('b', lambda z, o=o: o, 0, 0.5, 9, 1.1, 0.2, red)]
    for x0, x1, side in towers:
        for (a, b) in (((x1, Y1), (x0, Y1)), ((x0, Y0), (x1, Y0))):
            s = 1 if a[0] < b[0] else -1
            # red panels between pale piers, windows in the panels, pale belts every floor
            parts += [kit.wall_grid('red', (a[0] + s * 6, a[1]), (b[0] - s * 6, b[1]), 3.2 * F, 16 * F, 6, 1, (0.74, 1.0), 0.10, red),
                      kit.wall_grid('win', (a[0] + s * 6, a[1]), (b[0] - s * 6, b[1]), 3.2 * F, 16 * F, 12, 13, (0.56, 0.6), 0.20, glass),
                      kit.wall_grid('cw', a, (a[0] + s * 5.4, a[1]), 3.2 * F, 17 * F, 2, 14, (0.62, 0.6), 0.14, glass), kit.wall_grid('cw', (b[0] - s * 5.4, b[1]), b, 3.2 * F, 17 * F, 2, 14, (0.62, 0.6), 0.14, glass),
                      kit.wall_grid('top', (a[0] + s * 6, a[1]), (b[0] - s * 6, b[1]), 16 * F, 17 * F, 9, 1, (0.6, 0.6), 0.14, glass)]
        e = box(x0, x1)
        for z, h, d in ((3.0 * F, 0.5, 0.5), (16 * F, 0.45, 0.35), (17 * F - 0.3, 0.9, 0.8)):
            parts.append(kit.floors('belt', lambda z, e=e: e, z, z + h, 99, h, d, pale))
        out = x0 if side < 0 else x1                          # the outer end wall
        parts.append(kit.wall_grid('end', (out, Y1 if side < 0 else Y0), (out, Y0 if side < 0 else Y1), 7.4 * F, 17 * F, 4, 10, (0.5, 0.56), 0.14, glass))
        inner = box(x1 - 17, x1) if side < 0 else box(x0, x0 + 17)
        parts += [kit.wall_windows('w', inner, 17.2 * F, 18.9 * F, 3.4, F, (0.55, 0.6), glass, shortest=10), kit.floors('belt', lambda z, e=inner: e, 19 * F - 0.3, 19 * F + 1, 99, 0.8, 0.7, pale)]
        for y in (Y0, Y1):                                    # the round corner towers with a pale ring on each floor
            x = x1 - 2.6 if side < 0 else x0 + 2.6
            parts += [kit.cylinder('ct', x, y, 2.9, -3, 19.6 * F, 12, None, glass), kit.floors('cb', lambda z, x=x, y=y: kit.circle(x, y, 2.9, 12), 0.4, 19.7 * F, F, 1.3, 0.35, pale)]
        xt = x1 - 5.5 if side < 0 else x0 + 5.5
        parts += [kit.cylinder('drum', xt, 11.2, 3.4, 20.4 * F, 21.2 * F, 16, None, pale), kit.lathe('bowl', xt, 11.2, [(2.2, 21.2 * F), (2.4, 21.6 * F), (4.2, 22.1 * F), (4.2, 22.3 * F)], 16, stone),
                  kit.tube('mast', (xt, 11.2, 22.2 * F), (xt, 11.2, 25.5 * F), 0.35, 6, 'geo_lm_steel', 0.08)]
        parts.append(kit.prism('porch', box(min(x0, x1) + 4, max(x0, x1) - 4, Y0 - 5, Y0), -3, 8.6, 0, pale))
        parts.append(kit.wall_grid('pg', (min(x0, x1) + 5, Y0 - 5), (max(x0, x1) - 5, Y0 - 5), 1.2, 7.4, 8, 1, (0.72, 0.9), 0.12, glass))
    # the arch's rim and the three storeys over it
    for y, h in ((Y0, 180), (Y1, 0)):
        pts = [(x, z) for x, z in kit.arch_outline(27.0, 28.6, False, 12, 18.4)[2:]]
        rim = [((-x if h else x) + MID, y - (0.5 if h else -0.5), z) for x, z in pts]
        parts.append(kit.path('rim', rim, 0.75, 6, pale))
        a, b = ((X0 + 5.6, y), (X1 - 5.6, y)) if h else ((X1 - 5.6, y), (X0 + 5.6, y))
        parts += [kit.wall_grid('ar', a, b, 10.2 * F, 12.6 * F, 8, 1, (0.74, 1), 0.1, red), kit.wall_grid('aw', a, b, 10.2 * F, 12.6 * F, 16, 2, (0.5, 0.62), 0.2, glass)]
    top = box(X0, X1)
    for z, h, d in ((9.6 * F, 0.6, 0.45), (12.8 * F, 1.2, 0.8)):
        parts.append(kit.floors('belt', lambda z: top, z, z + h, 99, h, d, pale))
    for x in (X0 + 4.2, X1 - 4.2):
        for y in (Y0 + 1, Y1 - 1):
            parts += [kit.cylinder('urn', x, y, 1.0, 13 * F + 0.6, 13 * F + 2.4, 8, 0.7, pale), kit.dome('urnball', x, y, 0.9, 13 * F + 2.4, 0.9, 8, 3, 'geo_lm_gold')]
    for x0, x1 in ((X0 + 3.1, MID - 12.7), (MID + 12.7, X1 - 3.1)):
        parts.append(kit.prism('pf', box(x0, x1, Y0 - 0.4, Y1 + 0.4), -3, 7.5, 0, red))
    kit.join(n + '_LOD0', parts)
    low = shape()
    for x0, x1, side in towers:
        for (a, b) in (((x1, Y1), (x0, Y1)), ((x0, Y0), (x1, Y0))):
            low.append(kit.wall_grid('red', a, b, 3.2 * F, 16 * F, 6, 1, (0.55, 1.0), 0.15, red))
    for o in WINGS:
        low.append(kit.wall_windows('w', o, 2, 7 * F, 99, 2 * F, (0.95, 0.4), glass, shortest=9))
    kit.join(n + '_LOD1', low)
    kit.join(n + '_LOD2', shape())
    kit.join(n + '_COL', shape())
