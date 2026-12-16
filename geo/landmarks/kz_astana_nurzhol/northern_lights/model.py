"""Northern Lights: three towers of green glass. The broad side leans out as it rises; behind it slabs step down, with pale folds between."""
import math

TOWERS = (([(34.7, 63.8), (67.2, 61.1), (64.3, 26.5), (31.8, 29.2)], 127.0), ([(16.3, -16.5), (47.8, -24.0), (40.0, -56.9), (8.4, -49.4)], 97.0), ([(-24.3, 36.9), (9.5, 28.9), (2.1, -2.3), (-31.7, 5.7)], 112.0))
PODIUM = [(-28.3, 97.1), (91.9, 66.3), (53.6, -82.0), (38.5, -78.1), (-63.5, -51.9), (-66.5, -51.2)]
SLABS = ((0.0, 0.30, 1.0), (0.30, 0.50, 0.94), (0.50, 0.68, 0.87), (0.68, 0.85, 0.80), (0.85, 1.0, 0.73))


def build(spec, kit):
    n = spec['id']
    glass, pale, dark = 'geo_glass_teal', 'geo_lm_marble', 'geo_glass_dark'

    def lerp(a, b, t):
        return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)

    def ring(q, u0, u1, z, h):
        # q[2]-q[3] is the broad side to the street, it leans out; the slabs go back from it
        t = z / h
        a0, a1, b0, b1 = lerp(q[3], q[0], u0), lerp(q[3], q[0], u1), lerp(q[2], q[1], u0), lerp(q[2], q[1], u1)
        out = 4.2 * (t - 0.35) if u0 == 0.0 else 0.0
        d = (q[3][0] - q[0][0], q[3][1] - q[0][1])
        m = math.hypot(*d)
        o = (d[0] / m * out, d[1] / m * out)
        side = (q[2][0] - q[3][0], q[2][1] - q[3][1])
        s = math.hypot(*side)
        k = 1.6 * u0 * (1 - t)                               # the folds: each slab stands a little further in, less so at the top
        e = (side[0] / s * k, side[1] / s * k)
        return [(a0[0] + o[0] + e[0], a0[1] + o[1] + e[1]), (b0[0] + o[0] - e[0], b0[1] + o[1] - e[1]), (b1[0] - e[0], b1[1] - e[1]), (a1[0] + e[0], a1[1] + e[1])]

    def shape():
        parts = [kit.prism('podium', PODIUM, -3, 7.2, 0, pale)]
        for q, h in TOWERS:
            for u0, u1, k in SLABS:
                zs = [5.0, h * k * 0.35, h * k * 0.7, h * k]
                parts.append(kit.loft('slab', [[(x, y, z) for x, y in ring(q, u0, u1, z, h)] for z in zs], glass))
            top = [lerp(lerp(q[3], q[0], v), lerp(q[2], q[1], v), w) for v, w in ((0.06, 0.2), (0.06, 0.95), (0.4, 0.95), (0.4, 0.2))]
            parts.append(kit.prism('crown', top, h - 1, h + 8, 0, glass))
        return parts

    parts = shape()
    parts += [kit.wall_windows('pw', PODIUM, 0.8, 6.2, 5.0, 5.4, (0.82, 0.8), dark, shortest=8), kit.floors('pc', lambda z: PODIUM, 6.6, 8, 9, 0.8, 0.5, pale)]
    for q, h in TOWERS:
        for i, (u0, u1, k) in enumerate(SLABS):
            top = h * k
            parts.append(kit.floors('f', lambda z, u0=u0, u1=u1: ring(q, u0, u1, z, h), 8.0, top, 3.0, 0.5, 0.12, 'geo_glass_dark'))
            parts.append(kit.floors('rim', lambda z, u0=u0, u1=u1: ring(q, u0, u1, z, h), top - 0.2, top + 1, 9, 0.8, 0.2, pale))
            for c in (0, 1):                                 # the pale upright folds
                pts = [(*ring(q, u0, u1, z, h)[c], z) for z in (7.2, top * 0.5, top + 0.6)]
                parts.append(kit.path('fold', pts, 0.42, 4, pale))
        c = lerp(lerp(q[3], q[0], 0.23), lerp(q[2], q[1], 0.23), 0.5)
        for d in (-3.5, 3.5):
            parts.append(kit.tube('mast', (c[0] + d, c[1], h + 8), (c[0] + d, c[1], h + 20), 0.45, 6, 'geo_lm_white', 0.08))
    kit.join(n + '_LOD0', parts)
    low = shape()
    for q, h in TOWERS:
        low.append(kit.floors('f', lambda z: ring(q, 0.0, 0.3, z, h), 12.0, h, 12.0, 0.8, 0.2, dark))
    kit.join(n + '_LOD1', low)
    kit.join(n + '_LOD2', [kit.prism('podium', PODIUM, -3, 7.2, 0, pale)] + [kit.prism('t', q, 5, h, 0, glass) for q, h in TOWERS])
    kit.join(n + '_COL', shape())
