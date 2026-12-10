"""An Inspired railway station: a long two-storey hall under a pitched roof, a taller entrance pavilion in the middle
with three tall openings, a lower pavilion at each end. Typical of its kind; not a model of any real station.
Model axes: x to the right, y to the front, z up; metres."""


def build(spec, kit):
    n, o = spec['id'], spec['outline']
    xs, ys = [p[0] for p in o], [p[1] for p in o]
    x0, x1, y0, y1 = min(xs), max(xs), min(ys), max(ys)
    h = float(spec.get('height_m') or 8.0)
    cx, half, end = (x0 + x1) / 2.0, 6.5, 7.0
    wall, trim, roof, glass = 'geo_wall_public_a', 'geo_wall_public_b', 'geo_roof_green', 'geo_wall_glass'

    def volumes(prefix, detail):
        parts = [kit.prism(prefix + 'plinth', o, -3.0, 0.7, -0.2 if detail else 0.0, 'geo_plinth'),
                 kit.prism(prefix + 'hall', o, 0.7, h, 0.0, wall),
                 kit.box(prefix + 'mid', cx - half, y0 - 1.0, cx + half, y1 + 1.6, -3.0, h + 3.0, trim)]
        for k, (a, b) in enumerate(((x0 - 0.6, x0 + end), (x1 - end, x1 + 0.6))):
            parts.append(kit.box(prefix + 'end%d' % k, a, y0 - 0.6, b, y1 + 0.8, -3.0, h + 1.0, trim))
        return parts

    parts = volumes('', True)
    parts.append(kit.prism('cornice', o, h, h + 0.45, -0.35, trim))
    parts.append(kit.gable('roof', x0 + 0.2, y0 - 0.2, x1 - 0.2, y1 + 0.2, h + 0.45, 2.4, roof))
    parts.append(kit.gable('roof_mid', cx - half - 0.4, y0 - 1.4, cx + half + 0.4, y1 + 2.0, h + 3.0, 3.0, roof))
    for k, (a, b) in enumerate(((x0 - 0.9, x0 + end + 0.3), (x1 - end - 0.3, x1 + 0.9))):
        parts.append(kit.gable('roof_end%d' % k, a, y0 - 0.9, b, y1 + 1.1, h + 1.0, 2.2, roof))
    # the entrance: three tall openings in the middle pavilion, front and platform side
    for face, out in ((y1 + 1.6, 0.07), (y0 - 1.0, -0.07)):
        for k in (-1, 0, 1):
            x = cx + k * 4.0
            parts.append(kit.box('door', x - 1.2, min(face, face + out), x + 1.2, max(face, face + out), 0.7, h + 0.6, glass))
        parts.append(kit.box('band', cx - half, min(face, face + 2 * out), cx + half, max(face, face + 2 * out), h + 1.2, h + 1.6, wall))
    # windows of the hall, two floors, between the pavilions; and of the end pavilions
    step = 3.3
    for side in (-1, 1):
        a = cx + side * (half + 1.4)
        stop = (x1 - end - 1.2) if side > 0 else (x0 + end + 1.2)
        count = int(abs(stop - a) / step) + 1
        for i in range(count):
            x = a + side * i * step
            for face, out in ((y1, 0.06), (y0, -0.06)):
                for z in (1.7, 4.9):
                    parts.append(kit.box('w', x - 0.7, min(face, face + out), x + 0.7, max(face, face + out), z, z + 2.0, glass))
    for xe in (x0 + end / 2.0 - 0.3, x1 - end / 2.0 + 0.3):
        for face, out in ((y1 + 0.8, 0.06), (y0 - 0.6, -0.06)):
            for dx in (-1.7, 1.7):
                parts.append(kit.box('we', xe + dx - 0.7, min(face, face + out), xe + dx + 0.7, max(face, face + out), 1.7, h - 0.8, glass))
    kit.join(n + '_LOD0', parts)

    low = volumes('l', False)
    low.append(kit.gable('lroof', x0 + 0.2, y0 - 0.2, x1 - 0.2, y1 + 0.2, h, 2.8, roof))
    kit.join(n + '_LOD1', low)
    kit.box(n + '_LOD2', x0, y0, x1, y1, -3.0, h + 1.5, wall)
    kit.join(n + '_COL', volumes('c', False) + [kit.box('croof', x0, y0, x1, y1, h, h + 2.4, wall)])
