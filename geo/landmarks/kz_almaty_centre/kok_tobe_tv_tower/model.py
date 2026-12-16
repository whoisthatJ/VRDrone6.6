"""Kok-Tobe TV tower: a faceted pale shaft, two round cabins with dark windows, platforms and a red and white mast."""
import math

FOOT = [([(22.7, -34.9), (22.8, -13.6), (27.6, -13.7), (27.6, -3.2), (60.5, -2.8), (60.5, 8.7), (27.5, 8.6), (27.5, 11.8), (22.9, 11.9), (23.0, 33.1), (16.6, 33.1), (16.6, 34.5), (12.9, 34.6), (12.9, 33.1), (-12.2, 33.3), (-12.2, 34.6), (-16.2, 34.7), (-16.0, 33.4), (-22.7, 33.6), (-22.7, 12.6), (-27.1, 12.5), (-27.5, -12.8), (-22.6, -12.7), (-22.6, -33.8), (-16.8, -33.9), (-16.8, -35.5), (-12.5, -35.5), (-12.5, -34.0), (12.6, -34.6), (12.7, -36.0), (16.5, -36.0), (16.5, -34.7)], 11.1), ([(-27.5, -12.8), (-22.6, -12.7), (-22.6, -18.7), (22.8, -19.6), (22.8, -13.6), (27.6, -13.7), (27.5, 11.8), (22.9, 11.9), (22.9, 18.0), (-22.7, 18.3), (-22.7, 12.6), (-27.1, 12.5)], 11.1), ([(-22.6, -18.7), (-22.6, -33.8), (-16.8, -33.9), (-16.8, -35.5), (-12.5, -35.5), (-12.5, -34.0), (12.6, -34.6), (12.7, -36.0), (16.5, -36.0), (16.5, -34.7), (22.7, -34.9), (22.8, -19.6)], 7.8), ([(-22.7, 18.3), (22.9, 18.0), (23.0, 33.1), (16.6, 33.1), (16.6, 34.5), (12.9, 34.6), (12.9, 33.1), (-12.2, 33.3), (-12.2, 34.6), (-16.2, 34.7), (-16.0, 33.4), (-22.7, 33.6)], 7.8), ([(27.5, 8.6), (27.6, -3.2), (60.5, -2.8), (60.5, 8.7)], 8.0)]


def build(spec, kit):
    n = spec['id']
    pale, shade, dark, steel = 'geo_lm_cream', 'geo_lm_granite_grey', 'geo_glass_dark', 'geo_lm_granite_dark'

    def shape(sides, mast):
        parts = [kit.lathe('foot', 0, 0, [(13.0, -3), (11.2, 12), (10.3, 25), (9.8, 39)], sides, pale, False), kit.lathe('shaft', 0, 0, [(7.0, 39), (6.6, 44), (6.5, 126), (6.3, 166), (7.2, 169)], sides, pale, False),
                 kit.lathe('cup', 0, 0, [(7.2, 169), (12.6, 173.5), (13.2, 174.6)], sides, steel, False), kit.lathe('cabin', 0, 0, [(13.2, 174.6), (13.2, 175.4), (12.9, 175.5), (12.9, 177.6), (13.2, 177.7), (13.2, 178.6), (12.3, 178.7), (12.3, 180.2), (12.9, 180.4), (12.9, 181.1), (5.6, 182.2)], sides, pale, False),
                 kit.lathe('neck', 0, 0, [(5.4, 181.5), (5.2, 236), (5.8, 239)], sides, pale, False), kit.lathe('cup2', 0, 0, [(5.8, 239), (9.8, 242), (10.3, 243)], sides, steel, False),
                 kit.lathe('cabin2', 0, 0, [(10.3, 243), (10.3, 244.2), (9.9, 244.3), (9.9, 246.4), (10.3, 246.5), (10.3, 247.6), (9.9, 247.7), (9.9, 249.6), (10.3, 249.8), (10.3, 251), (8.8, 253), (2.2, 254.2)], sides, pale, False)]
        z = 253.0
        for k in range(mast):
            z1 = 253.0 + (371.5 - 253.0) * (k + 1) / mast
            r = 1.8 if z < 290 else 1.2 if z < 330 else 0.7
            parts.append(kit.cylinder('mast', 0, 0, r, z, z1, 8 if sides > 12 else 5, None, 'geo_lm_brick_red' if k % 2 == 0 else 'geo_lm_white'))
            z = z1
        for o, h in FOOT:
            parts += [kit.prism('low', o, -3, h, 0, 'geo_lm_marble'), kit.prism('lr', o, h, h + 0.8, -0.5, shade)]
        return parts

    parts = shape(24, 14)
    for k in range(24):                                      # the ribs between the facets of the shaft
        a = 2 * math.pi * k / 24
        parts.append(kit.path('rib', [(r * math.cos(a), r * math.sin(a), z) for r, z in ((6.62, 44), (6.52, 126), (6.32, 166))], 0.16, 3, shade))
        parts.append(kit.path('rib', [(r * math.cos(a), r * math.sin(a), z) for r, z in ((11.2, 12), (10.3, 25), (9.8, 39))], 0.16, 3, shade))
    for r, z0, z1 in ((12.98, 175.55, 177.55), (12.38, 178.75, 180.15), (9.98, 244.35, 246.35), (9.98, 247.75, 249.55)):
        parts.append(kit.loft('win', [kit.circle(0, 0, r, 24, z) for z in (z0, z1)], dark, cap0=False, cap1=False))
        for k in range(24):
            a = 2 * math.pi * (k + 0.5) / 24
            parts.append(kit.tube('wm', (r * math.cos(a), r * math.sin(a), z0), (r * math.cos(a), r * math.sin(a), z1), 0.14, 3, pale))
    for z, r in ((39.1, 11.0), (44.0, 7.9), (126.6, 8.6), (161.3, 8.6), (214.7, 7.2), (230.7, 7.4), (286.8, 3.0), (330.0, 2.2)):
        parts.append(kit.cylinder('plat', 0, 0, r, z, z + 0.35, 20, None, steel))      # a platform and its rail
        for h in (0.75, 1.25):
            ring = kit.circle(0, 0, r - 0.1, 20, z + h)
            parts.append(kit.path('rail', ring + ring[:1], 0.06, 3, steel))
        for k in range(0, 20, 2):
            x, y, q = ring[k]
            parts.append(kit.tube('post', (x, y, z), (x, y, z + 1.3), 0.07, 3, steel))
            if r > 5:
                parts.append(kit.tube('stay', (x, y, z), (x * 0.76, y * 0.76, z - 2.2), 0.10, 3, steel))
    for z in (191, 196, 201, 206, 219, 224):                 # dishes and aerials between the cabins
        for k in range(5):
            a = k * 1.2566 + z
            x, y = 6.1 * math.cos(a), 6.1 * math.sin(a)
            parts.append(kit.cylinder('aerial', x, y, 0.5, z, z + 2.6, 6, None, 'geo_lm_white' if k % 2 else steel))
    for o, h in FOOT:
        parts.append(kit.wall_windows('fw', o, 1.5, h - 1.2, 3.2, 3.6, (0.8, 0.6), dark, shortest=5))
    kit.join(n + '_LOD0', parts)
    kit.join(n + '_LOD1', shape(12, 8) + [kit.loft('win', [kit.circle(0, 0, r, 12, z) for z in (z0, z1)], dark, cap0=False, cap1=False) for r, z0, z1 in ((13.0, 175.4, 177.6), (10.0, 244.3, 249.6))])
    kit.join(n + '_LOD2', [kit.lathe('s', 0, 0, [(11.5, -3), (9.8, 39), (6.6, 44), (6.4, 168), (13, 174), (13, 181), (5.2, 183), (5.2, 239), (10.2, 243), (10.2, 251), (1.4, 254), (0.8, 371.5)], 7, pale)] + [kit.prism('l', o, -3, h, 0, 'geo_lm_marble') for o, h in FOOT])
    kit.join(n + '_COL', [kit.lathe('s', 0, 0, [(11.5, -3), (9.8, 39), (6.8, 44), (6.6, 168), (13.2, 174), (13.2, 181), (5.4, 183), (5.4, 239), (10.3, 243), (10.3, 251), (1.8, 254), (1.0, 371.5)], 10, pale)] + [kit.prism('l', o, -3, h, 0, 'geo_lm_marble') for o, h in FOOT])
