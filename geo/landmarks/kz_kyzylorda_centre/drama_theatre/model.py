"""An Inspired theatre: the mapped mass under a flat roof, a colonnade with a glazed foyer and a plain
attic across the longest front wall, a stage tower over the back. Typical of its kind; not a model of any real theatre.
Model axes: x to the right, y to the front, z up; metres."""


def build(spec, kit):
    n, o = spec['id'], spec['outline']
    xs, ys = [p[0] for p in o], [p[1] for p in o]
    x0, x1, y0, y1 = min(xs), max(xs), min(ys), max(ys)
    h = float(spec.get('height_m') or 13.0)
    wall, trim, stone, glass, roof = 'geo_wall_public_b', 'geo_wall_public_a', 'geo_concrete', 'geo_wall_glass', 'geo_roof_flat'

    # the longest run of wall that faces the front carries the entrance
    best = None
    for i in range(len(o)):
        a, b = o[i], o[(i + 1) % len(o)]
        if abs(a[1] - b[1]) < 1.5 and min(a[1], b[1]) > (y0 + y1) / 2.0:
            length = abs(a[0] - b[0])
            if best is None or length > best[0]:
                best = (length, min(a[0], b[0]), max(a[0], b[0]), max(a[1], b[1]))
    if best is None:
        best = (x1 - x0, x0, x1, y1)
    cx, face = (best[1] + best[2]) / 2.0, best[3]
    half = min(best[0] / 2.0 - 2.0, 13.0)
    deep, top = 4.2, h - 2.6
    # the stage tower: over the back half, clear of every edge
    tx0, tx1, ty0, ty1 = cx - 12.0, cx + 12.0, (y0 + y1) / 2.0 - 16.0, (y0 + y1) / 2.0 + 2.0
    ty0 = max(ty0, min(p[1] for p in o if abs(p[0] - cx) < 25.0) + 3.0)

    def volumes(prefix, detail):
        return [kit.prism(prefix + 'plinth', o, -3.0, 0.9, -0.25 if detail else 0.0, 'geo_plinth'),
                kit.prism(prefix + 'mass', o, 0.9, h, 0.0, wall),
                kit.box(prefix + 'tower', tx0, ty0, tx1, ty1, h - 0.5, h + 8.0, trim),
                kit.box(prefix + 'attic', cx - half - 1.0, face - 1.0, cx + half + 1.0, face + deep + 0.8, top, h + 0.8, trim),
                kit.box(prefix + 'steps', cx - half - 1.5, face - 0.5, cx + half + 1.5, face + deep + 2.2, -3.0, 0.5, stone)]

    parts = volumes('', True)
    parts.append(kit.prism('roof', o, h, h + 0.3, -0.2, roof))
    parts.append(kit.box('tower_cap', tx0 - 0.3, ty0 - 0.3, tx1 + 0.3, ty1 + 0.3, h + 8.0, h + 8.5, roof))
    parts.append(kit.box('steps2', cx - half - 0.8, face - 0.5, cx + half + 0.8, face + deep + 1.2, 0.5, 0.9, stone))
    columns = 8
    for i in range(columns):
        x = cx - half + 0.9 + i * (2.0 * half - 1.8) / (columns - 1)
        parts.append(kit.cylinder('col', x, face + deep, 0.5, 0.9, top, sides=10, material=trim))
    # the foyer's glazing behind the columns, in bays between piers
    bays = columns - 1
    for i in range(bays):
        a = cx - half + 0.9 + i * (2.0 * half - 1.8) / (columns - 1) + 0.5
        b = a + (2.0 * half - 1.8) / (columns - 1) - 1.0
        parts.append(kit.box('glass', a, face, b, face + 0.08, 1.2, top - 0.6, glass))
    # tall windows along the rest of the front walls
    for i in range(len(o)):
        a, b = o[i], o[(i + 1) % len(o)]
        if abs(a[1] - b[1]) > 1.5 or min(a[1], b[1]) < (y0 + y1) / 2.0:
            continue
        lo, hi, y = min(a[0], b[0]), max(a[0], b[0]), max(a[1], b[1])
        x = lo + 2.5
        while x < hi - 2.0:
            if abs(x - cx) > half + 2.5:
                parts.append(kit.box('w', x - 0.6, y, x + 0.6, y + 0.07, 2.2, h - 2.5, glass))
            x += 3.6
    kit.join(n + '_LOD0', parts)

    kit.join(n + '_LOD1', volumes('l', False))
    kit.box(n + '_LOD2', x0, y0, x1, y1, -3.0, h + 2.0, wall)
    kit.join(n + '_COL', volumes('c', False))
