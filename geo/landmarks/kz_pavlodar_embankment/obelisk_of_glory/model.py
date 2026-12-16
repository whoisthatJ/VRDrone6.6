"""Obelisk of Glory, Pavlodar: two tall blades side by side on a stepped platform."""


def build(spec, kit):
    n = spec['id']
    pale, stone = 'geo_concrete', 'geo_lm_granite_pink'

    def blades():
        parts = []
        for s in (-1, 1):                                    # each: a thin triangle in plan that closes to a point
            rings = []
            for z, w, o in ((0.5, 1.0, 1.0), (28.0, 0.06, 0.0)):
                a, b = 0.42 + 0.25 * o, 0.42 + 0.25 * o + 2.3 * w
                q = [(a, -1.5 * w), (b, -0.35 * w), (b, 0.35 * w), (a, 1.5 * w)]
                rings.append([(s * x, y, z) for x, y in (q if s > 0 else q[::-1])])
            parts.append(kit.loft('blade', rings, pale))
        return parts

    def foot():
        return [kit.box('p0', -7.5, -4.5, 7.5, 4.5, -2, 0.35, stone), kit.box('p1', -5.0, -3.2, 5.0, 3.2, 0, 0.75, 'geo_lm_granite_grey')]

    parts = foot() + blades() + [kit.box('slab', -0.2, 2.2, 3.8, 3.9, 0.3, 1.1, stone)]
    for k in range(6):
        x = -7.0 + k * 1.75
        parts.append(kit.prism('block', [(x, 4.6), (x + 1.4, 4.6), (x + 1.4, 5.5), (x, 5.5)], -1, 1.0, 0.0, stone))
    kit.join(n + '_LOD0', parts)
    kit.join(n + '_LOD1', foot() + blades())
    kit.join(n + '_LOD2', blades())
    kit.join(n + '_COL', foot() + blades())
