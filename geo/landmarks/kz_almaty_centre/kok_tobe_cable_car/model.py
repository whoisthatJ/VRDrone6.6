"""The lower station of the Kok-Tobe cable car: a block of dark glass whose walls lean outwards."""

OUT = [(-20.2, 9.2), (-16.6, -8.7), (0.4, -20.9), (11.5, -19.8), (24.7, 1.4), (-10.1, 24.2)]


def build(spec, kit):
    n, h = spec['id'], 17.0
    grow = lambda k, z: [(x * k, y * k, z) for x, y in OUT]
    at = lambda z: [(x * (0.93 + 0.09 * z / h), y * (0.93 + 0.09 * z / h)) for x, y in OUT]

    def body():
        return [kit.loft('glass', [grow(0.91, -3), grow(0.93, 0), grow(1.02, h)], 'geo_glass_dark'), kit.loft('rim', [grow(1.03, h), grow(1.03, h + 0.9), grow(0.98, h + 0.9), grow(0.98, h + 0.2)], 'geo_lm_steel', cap0=False),
                kit.prism('roof', [(x * 0.97, y * 0.97) for x, y in OUT], h, h + 0.3, 0, 'geo_lm_granite_grey')]
    parts = body() + [kit.floors('f', at, 4.2, h - 1, 4.2, 0.22, 0.12, 'geo_lm_granite_dark'), kit.floors('f2', at, 2.1, h - 1, 4.2, 0.08, 0.08, 'geo_lm_granite_dark')]
    import math
    for a, b in zip(OUT, OUT[1:] + OUT[:1]):
        k = max(1, int(math.hypot(b[0] - a[0], b[1] - a[1]) / 2.0))
        for i in range(k):
            x, y = a[0] + (b[0] - a[0]) * i / k, a[1] + (b[1] - a[1]) * i / k
            parts.append(kit.tube('m', (x * 0.932, y * 0.932, 0), (x * 1.022, y * 1.022, h), 0.07, 3, 'geo_lm_granite_dark'))
    kit.join(n + '_LOD0', parts)
    kit.join(n + '_LOD1', body())
    kit.prism(n + '_LOD2', OUT, -3, h, 0, 'geo_glass_dark')
    kit.prism(n + '_COL', OUT, -3, h, 0, 'geo_glass_dark')
