"""Rabia Sultan Begim mausoleum: eight brick walls with pointed niches, a tiled drum and a turquoise dome."""
import math

OUT = [(4.0, -6.3), (7.2, -2.1), (6.3, 4.0), (2.1, 7.2), (-4.0, 6.3), (-7.2, 2.1), (-6.3, -4.0), (-2.1, -7.2)]


def build(spec, kit):
    n = spec['id']
    brick, aqua, navy, tile, shade = 'geo_lm_brick', 'geo_lm_turquoise', 'geo_lm_blue', 'geo_lm_limestone', 'geo_lm_shadow'

    def shape(sides):
        return [kit.prism('walls', OUT, -2, 8.5, 0, brick), kit.prism('foot', OUT, -2, 0.4, -0.5, 'geo_lm_granite_grey'), kit.lathe('drum', 0, 0, [(4.7, 8.5), (4.7, 12.8), (4.85, 13.2)], sides, tile, False),
                kit.pointed_dome('dome', 0, 0, 4.85, 13.2, 5.6, 1.05, sides, 10 if sides > 12 else 5, aqua), kit.cylinder('pin', 0, 0, 0.1, 18.6, 19.5, 5, None, 'geo_lm_gold')]

    parts = shape(32)
    for a, b in zip(OUT, OUT[1:] + OUT[:1]):
        length = math.hypot(b[0] - a[0], b[1] - a[1])
        if length < 2.5:
            continue
        ux, uy = (b[0] - a[0]) / length, (b[1] - a[1]) / length
        head = math.degrees(math.atan2(uy, -ux))
        mid = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)
        w = length * 0.62
        parts += [kit.arch('frame', (*mid, 0), head + 0.0, w + 0.7, 7.6, 0.14, 'geo_lm_clay'), kit.arch('niche', (*mid, 0), head, w, 7.2, 0.18, 'geo_lm_brick_shade'), kit.arch('door', (*mid, 0), head, 1.2, 3.4, 0.24, shade, steps=4)]
    for r, z0, z1, m in ((4.74, 12.0, 12.8, navy), (4.74, 8.8, 9.0, navy), (4.74, 11.5, 11.7, aqua)):
        parts.append(kit.loft('ring', [kit.circle(0, 0, r, 32, z) for z in (z0, z1)], m, cap0=False, cap1=False))
    for k in range(32):
        a = 2 * math.pi * k / 32
        x, y = 4.71 * math.cos(a), 4.71 * math.sin(a)
        parts.append(kit.tube('sc', (x, y, 9.2 + (k % 2) * 0.5), (x, y, 11.3 - (k % 3) * 0.3), 0.12, 3, navy if k % 2 else aqua))
    kit.join(n + '_LOD0', parts)
    kit.join(n + '_LOD1', shape(12) + [kit.loft('ring', [kit.circle(0, 0, 4.8, 12, z) for z in (12.0, 12.8)], navy, cap0=False, cap1=False)])
    kit.join(n + '_LOD2', [kit.prism('w', OUT, -2, 8.5, 0, brick), kit.lathe('d', 0, 0, [(4.7, 8.5), (4.9, 14), (0.2, 19)], 7, aqua)])
    kit.join(n + '_COL', [kit.prism('w', OUT, -2, 8.5, 0, brick), kit.lathe('d', 0, 0, [(4.7, 8.5), (4.9, 14), (0.2, 19)], 8, aqua)])
