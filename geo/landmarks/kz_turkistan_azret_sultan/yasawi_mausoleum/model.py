"""Mausoleum of Khoja Ahmed Yasawi: the great brick portal with its round towers, tiled walls, a blue and a ribbed dome."""
import math

X0, X1, Y0, Y1 = -23.2, 22.6, -31.4, 20.6                   # the tiled body; the portal stands before it
WALL = 16.5


def build(spec, kit):
    n = spec['id']
    brick, tile, blue, aqua, navy, shade = 'geo_lm_brick', 'geo_lm_limestone', 'geo_lm_tile_blue', 'geo_lm_turquoise', 'geo_lm_blue', 'geo_lm_shadow'
    box = lambda a, b, c, d: [(a, b), (c, b), (c, d), (a, d)]
    body = box(X0, Y0, X1, Y1)
    F = 31.0                                                 # the plane of the portal

    def top(x):
        return 38.5 - 4.6 * min(1.0, abs(x) / 9.6) ** 1.1

    def mass(steps, sides):
        parts = [kit.prism('body', body, -3, WALL, 0, tile), kit.prism('roof', box(X0 + 0.8, Y0 + 0.8, X1 - 0.8, Y1), WALL, WALL + 0.4, 0, 'geo_lm_granite_grey')]
        # the portal: two piers, the vault in slices, the back wall of the niche, the block behind it
        arch = kit.arch_outline(15.6, 34.0, True, steps, 22.0)[2:]
        for s in (-1, 1):
            parts.append(kit.box('pier', min(s * 7.8, s * 9.8), 19.5, max(s * 7.8, s * 9.8), F + 0.5, -3, 22, brick))
            wing = [(s * 9.8, 21.0), (s * 9.8, F - 0.6), (s * 21.0, F - 0.6), (s * 21.0, 21.0)]
            parts.append(kit.prism('wing', wing, -3, 33.4, 0, brick))
            parts += [kit.loft('tower', [kit.circle(s * 21.8, F - 0.4, r, 8, z, None, math.pi / 8) for r, z in ((4.0, -3), (3.9, 0), (3.6, 17))], brick),
                      kit.lathe('tower', s * 21.8, F - 0.4, [(3.3, 17), (3.05, 35.0)], sides, brick)]
        pts = [(9.8, 22.0)] + [(x, z) for x, z in arch] + [(-9.8, 22.0)]
        for (xa, za), (xb, zb) in zip(pts, pts[1:]):
            if abs(xa - xb) > 0.01:
                parts.append(kit.loft('vault', [[(xa, y, za), (xb, y, zb), (xb, y, top(xb)), (xa, y, top(xa))] for y in (19.5, F + 0.5)], brick))
        parts += [kit.box('back', -9.7, 13.5, 9.7, 20.8, -3, 32.9, brick), kit.gable('ridge', -8.6, 5.5, 8.6, 20.0, 33.0, 4.6, brick), kit.box('hall', -8.6, 5.5, 8.6, 14.0, 10, 33.0, brick)]
        # the main dome on its square and eight-sided drum, the ribbed dome, the two plain brick ones
        parts += [kit.prism('square', box(-12.2, -12.2, 12.2, 12.2), WALL, 22.6, 0, tile), kit.loft('drum', [kit.circle(0, 0, 12.3, 8, z, None, math.pi / 8) for z in (22.6, 26.4)], tile),
                  kit.pointed_dome('dome', 0, 0, 11.4, 26.4, 16.2, 1.02, sides * 2, 14 if sides > 12 else 6, blue), kit.cylinder('pin', 0, 0, 0.22, 42.4, 44.2, 6, None, 'geo_lm_gold'),
                  kit.lathe('drum2', -0.4, -19.8, [(5.1, WALL), (5.1, 23.6), (5.3, 24.0)], sides, tile, False), kit.pointed_dome('dome2', -0.4, -19.8, 5.3, 24.0, 10.0, 1.12, 88 if sides > 12 else 20, 12 if sides > 12 else 6, aqua, 44 if sides > 12 else 0, 0.07),
                  kit.dome('dome3', 15.7, -21.7, 3.9, WALL + 0.4, 3.3, sides, 4, brick), kit.box('rear', -7.2, Y0 - 2.5, 4.4, Y0 + 1, -3, WALL + 1.5, tile)]
        for x in (9.0, 14.5, 19.5):                          # the three leaning props at the corner
            parts.append(kit.loft('prop', [[(x - 1.4, Y0 - 3.2, -2), (x + 1.4, Y0 - 3.2, -2), (x + 1.4, Y0, -2), (x - 1.4, Y0, -2)], [(x - 0.9, Y0 - 0.7, 8.5), (x + 0.9, Y0 - 0.7, 8.5), (x + 0.9, Y0, 8.5), (x - 0.9, Y0, 8.5)]], brick))
        return parts

    def wall(a, b, z0, z1, step, wide):
        """Large diamonds of blue brick on the wall from a to b (it looks to the right hand of that way)."""
        length = math.hypot(b[0] - a[0], b[1] - a[1])
        ux, uy = (b[0] - a[0]) / length, (b[1] - a[1]) / length
        ox, oy = uy, -ux
        h, parts, verts, fs = z1 - z0, [], {aqua: [], navy: []}, {aqua: [], navy: []}
        k = 0
        s = -h
        while s < length:
            for way in (1, -1):
                # a strip from (s, z0) climbing to (s + h, z1), or falling the other way; cut at the wall's ends
                t0, t1 = max(0.0, -s), min(h, length - s)
                if t1 - t0 > 0.4:
                    m = navy if (k + (way > 0)) % 3 == 0 else aqua
                    d = 0.05 if way > 0 else 0.065
                    i = len(verts[m])
                    for t, w in ((t0, 0), (t1, 0), (t1, wide), (t0, wide)):
                        u = min(length, max(0.0, s + t + w))
                        z = z0 + t if way > 0 else z1 - t
                        verts[m].append((a[0] + ux * u + ox * d, a[1] + uy * u + oy * d, z))
                    fs[m].append((i, i + 1, i + 2, i + 3))
            s += step
            k += 1
        return [kit.faces('tiles', verts[m], fs[m], m) for m in verts if fs[m]]

    def strip(a, b, z0, z1, material, d=0.1):
        length = math.hypot(b[0] - a[0], b[1] - a[1])
        ox, oy = (b[1] - a[1]) / length * d, -(b[0] - a[0]) / length * d
        return kit.faces('strip', [(a[0] + ox, a[1] + oy, z0), (b[0] + ox, b[1] + oy, z0), (b[0] + ox, b[1] + oy, z1), (a[0] + ox, a[1] + oy, z1)], [(0, 1, 2, 3)], material)

    sides = (((X1, Y0), (X1, Y1)), ((X0, Y1), (X0, Y0)), ((X0, Y0), (-7.2, Y0)), ((4.4, Y0), (X1, Y0)))

    parts = mass(8, 24)
    for a, b in sides:
        parts += wall(a, b, 2.4, 13.6, 2.5, 0.42)
        for z0, z1, m in ((0.0, 0.5, brick), (2.1, 2.4, navy), (13.6, 13.9, navy), (16.0, 16.4, navy)):
            parts.append(strip(a, b, z0, z1, m))
        length = math.hypot(b[0] - a[0], b[1] - a[1])
        parts.append(kit.wall_grid('star', a, b, 0.6, 2.0, int(length / 1.5), 1, (0.5, 0.7), 0.06, navy))
        parts.append(kit.wall_grid('belt', a, b, 14.0, 15.9, int(length / 1.1), 1, (0.22, 0.8), 0.06, aqua))
        k = max(2, int(length / 9))
        parts.append(kit.wall_grid('wf', a, b, 4.6, 9.4, k, 1, (0.16, 0.92), 0.10, brick))
        parts.append(kit.wall_grid('wn', a, b, 5.0, 9.0, k, 1, (0.1, 0.9), 0.14, shade, 'pointed'))
    # the drums' belts
    sq = box(-12.2, -12.2, 12.2, 12.2)
    for a, b in zip(sq, sq[1:] + sq[:1]):
        parts += wall(a, b, 17.2, 21.6, 2.2, 0.35) + [strip(a, b, 21.6, 21.9, navy), kit.wall_grid('wn', a, b, 17.4, 21.4, 1, 1, (0.11, 1), 0.12, navy, 'pointed')]
    ring = [p[:2] for p in kit.circle(0, 0, 12.3, 8, 0, None, math.pi / 8)]
    for a, b in zip(ring, ring[1:] + ring[:1]):
        parts += [strip(a, b, 22.8, 23.1, navy), strip(a, b, 25.9, 26.2, navy), kit.wall_grid('belt', a, b, 23.3, 25.7, 9, 1, (0.3, 0.85), 0.07, aqua)]
    for r, z0, z1, m in ((5.16, 21.0, 22.6, navy), (5.16, 23.2, 23.6, aqua), (5.16, 17.2, 17.5, navy)):
        parts.append(kit.loft('ring', [kit.circle(-0.4, -19.8, r, 24, z) for z in (z0, z1)], m, cap0=False, cap1=False))
    for k in range(24):
        a = 2 * math.pi * k / 24
        parts.append(kit.tube('sc', (-0.4 + 5.13 * math.cos(a), -19.8 + 5.13 * math.sin(a), 17.9), (-0.4 + 5.13 * math.cos(a), -19.8 + 5.13 * math.sin(a), 20.7), 0.14, 3, aqua))
    # inside the portal: the inner arch, the door, the windows, the old beams
    parts += [kit.arch('inner', (0, 20.8, 0), 0, 5.6, 13.5, 0.12, shade), kit.arch('innerb', (0, 20.85, 0), 0, 4.6, 12.6, 0.16, 'geo_lm_brick_shade'), kit.box('door', -1.3, 20.8, 1.3, 21.15, 0, 3.8, 'geo_lm_bronze'),
              kit.arch('high', (0, 20.8, 16.5), 0, 4.6, 7.0, 0.12, shade), kit.box('sill', -2.6, 20.8, 2.6, 21.6, 15.6, 16.5, brick)]
    for s in (-1, 1):
        parts.append(kit.arch('sd', (s * 5.6, 20.8, 0), 0, 1.5, 3.0, 0.1, shade, steps=4))
        for z in (6.5, 10.5):
            parts.append(kit.panel('sw', [(-0.45, 0), (0.45, 0), (0.45, 1.6), (-0.45, 1.6)], (s * 5.6, 20.8, z), 0, 0.1, shade))
        for k in range(9):                                   # wooden beams left in the niche's walls
            parts.append(kit.tube('beam', (s * 7.9, 21.6 + k * 1.0, 18.5 + (k * 7 % 5) * 0.9), (s * (5.6 + (k * 3 % 4) * 0.4), 21.6 + k * 1.0, 18.5 + (k * 7 % 5) * 0.9), 0.10, 4, 'geo_lm_bronze'))
        # sunk panels of the wings and the towers, the holes of the old scaffolds
        a, b = (9.9, F - 0.6), (18.6, F - 0.6)
        if s < 0:
            a, b = (-18.6, F - 0.6), (-9.9, F - 0.6)
        for z in (2.0, 6.8, 11.6):
            for q in range(2):
                for r0, r1 in (((0.05, 0.0), (0.95, 0.08)), ((0.05, 0.92), (0.95, 1.0)), ((0.05, 0.0), (0.1, 1.0)), ((0.9, 0.0), (0.95, 1.0))):
                    w = (b[0] - a[0]) / 2
                    xa = a[0] + w * q
                    parts.append(kit.panel('fr', [(w * r0[0], 4.3 * r0[1]), (w * r1[0], 4.3 * r0[1]), (w * r1[0], 4.3 * r1[1]), (w * r0[0], 4.3 * r1[1])], (xa, F - 0.6, z), 0, 0.16, brick))
        parts.append(kit.wall_grid('ho', (b[0], F - 0.6), (a[0], F - 0.6), 17, 32.5, 4, 5, (0.07, 0.07), 0.03, shade))
        for z in (4.5, 9.0, 13.5, 17.0):
            parts.append(kit.loft('tb', [kit.circle(s * 21.8, F - 0.4, r, 8, zz, None, math.pi / 8) for r, zz in ((4.02 - z * 0.018, z - 0.2), (4.02 - z * 0.018, z + 0.15))], brick))
        for k in range(16):                                  # the little battlements on the towers
            q = 2 * math.pi * k / 16
            parts.append(kit.cylinder('bt', s * 21.8 + 2.85 * math.cos(q), F - 0.4 + 2.85 * math.sin(q), 0.32, 35, 35.8, 5, 0.15, brick))
        for k in range(9):
            x = s * (10.4 + k * 1.0)
            parts.append(kit.box('bt', x - 0.3, F - 1.2, x + 0.3, F - 0.7, 33.4, 34.0, brick))
    # the small portal at the back
    back = ((-7.2, Y0 - 2.5), (4.4, Y0 - 2.5))
    parts += [strip(back[0], back[1], 15.6, 15.9, navy), strip(back[0], back[1], 17.4, 17.7, navy), kit.wall_grid('belt', back[0], back[1], 16.0, 17.3, 12, 1, (0.25, 0.85), 0.06, aqua),
              kit.arch('rf', (-1.4, Y0 - 2.5, 0), 180, 6.8, 13.2, 0.10, navy), kit.arch('rn', (-1.4, Y0 - 2.6, 0), 180, 5.2, 11.6, 0.10, shade), kit.box('rd', -2.2, Y0 - 2.8, -0.6, Y0 - 2.5, 0, 3.4, 'geo_lm_granite_red')]
    for x in (-5.9, 3.1):
        parts.append(kit.panel('rp', [(-0.6, 0), (0.6, 0), (0.6, 10.5), (-0.6, 10.5)], (x, Y0 - 2.5, 2.4), 180, 0.08, aqua))
    kit.join(n + '_LOD0', parts)
    low = mass(4, 12)
    for a, b in sides:
        low += wall(a, b, 2.4, 13.6, 5.0, 0.8) + [strip(a, b, 14.0, 15.9, aqua)]
    low.append(kit.arch('inner', (0, 20.8, 0), 0, 5.6, 13.5, 0.12, shade, steps=3))
    kit.join(n + '_LOD1', low)
    far = [kit.prism('body', body, -3, WALL, 0, tile), kit.box('portal', -25, 19, 25, F, -3, 34, brick), kit.lathe('dome', 0, 0, [(12, WALL), (11.5, 27), (9, 37), (0.2, 43)], 8, blue), kit.lathe('dome2', -0.4, -19.8, [(5.1, WALL), (5.5, 27), (0.2, 34)], 7, aqua)]
    kit.join(n + '_LOD2', far)
    kit.join(n + '_COL', mass(3, 8))
