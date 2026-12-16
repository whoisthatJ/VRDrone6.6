"""Buildings mapped in parts: nothing hangs in the air and no body is missing.

By the map's own rules an outline with parts is not drawn, its parts are. Mappers often add only what stands out (a
tower on a shop floor, a top storey), and the low body between is then lost. `settle` puts it back as a part of its
own, `<id>.body`, and lets down a raised part whose foot is above the roof it stands on. A passage between two
buildings is left hanging between them.
"""
from shapely.geometry import MultiPolygon, Polygon
from shapely.ops import unary_union
from shapely.strtree import STRtree

COVERED = 0.6        # parts standing on this share of the outline's ground are taken for the whole building
TOUCH = 0.3          # metres: a gap up or sideways smaller than this is a touch
THIN = 1.0           # a strip of body narrower than this is an error of drawing


def _poly(b):
    return Polygon(b['outer'], b.get('holes') or []).buffer(0)


def _ring(r):
    return [[round(x, 2), round(y, 2)] for x, y in list(r.coords)[:-1]]


def _raised(b):
    return (b.get('min_height') or 0.0) > 0.5


def _supports(b, p, drawn, polys, tree):
    """(what stands below and reaches the foot, what it touches sideways at that height, (top, body) of the highest roof below)."""
    below, beside, best = [], [], None
    for i in sorted(tree.query(p.buffer(TOUCH))):
        o, q = drawn[i], polys[i]
        if o is b or (o.get('min_height') or 0.0) >= b['min_height'] or q.is_empty:
            continue
        share = q.intersection(p).area / p.area
        if share > 0.02 and abs(o['height'] - b['min_height']) <= TOUCH:
            below.append(o)
        if o['height'] > b['min_height'] - TOUCH and q.distance(p) < TOUCH:
            beside.append(o)
        if share >= 0.5 and o['height'] < b['min_height'] and (best is None or o['height'] > best):
            best = o['height']
    return below, beside, best


def settle(blds):
    """Changes the list in place: adds the missing bodies, closes the gaps. Returns {'bodies': n, 'lowered': n}."""
    counts = {'bodies': 0, 'lowered': 0}
    parts = [b for b in blds if b.get('part') and len(b['outer']) >= 3]
    if not parts:
        return counts
    shapes = [_poly(b) for b in parts]
    tree = STRtree(shapes)
    drawn = [b for b in blds if not b.get('has_parts') and len(b['outer']) >= 3]
    drawn_shapes = [_poly(b) for b in drawn]
    drawn_tree = STRtree(drawn_shapes)
    bodies = []
    for w in [b for b in blds if b.get('has_parts')]:
        p = _poly(w)
        own = [(parts[i], shapes[i]) for i in sorted(tree.query(p)) if shapes[i].area > 0 and shapes[i].intersection(p).area > 0.5 * shapes[i].area]
        standing = [(b, q) for b, q in own if not _raised(b)]
        if p.area <= 0 or unary_union([q for _, q in standing]).intersection(p).area >= COVERED * p.area:
            continue
        over, held = [], []                                  # what stands on the body, and passages between neighbours
        for b, q in own:
            if _raised(b):
                below, beside, _ = _supports(b, q, drawn, drawn_shapes, drawn_tree)
                (held if len(beside) >= 2 and not below else over).append((b, q))
        height = w['height']
        if over:
            height = min([height] + [b['min_height'] for b, _ in over if b['min_height'] >= 2.5])
        elif height >= max(b['height'] for b, _ in own) - 0.5:
            continue                                         # the height is that of the tower: how tall the body is, nobody knows
        rest = p.difference(unary_union([q for _, q in standing + held]).buffer(0.02, join_style=2)) if standing or held else p
        pieces = [g for g in (rest.geoms if isinstance(rest, MultiPolygon) else [rest]) if isinstance(g, Polygon) and g.area >= 12.0 and not g.buffer(-THIN / 2).is_empty]
        for k, g in enumerate(sorted(pieces, key=lambda g: (-round(g.area, 1), g.bounds))):
            bodies.append(dict(w, id='%s.body%s' % (w['id'], k or ''), outer=_ring(g.exterior), holes=[_ring(h) for h in g.interiors if Polygon(h).area > 1.0],
                               height=round(height, 2), min_height=0.0, part=True, body_of=w['id'], name='', housenumber=''))
            bodies[-1].pop('has_parts', None)
    blds += bodies
    counts['bodies'] = len(bodies)

    drawn += bodies
    drawn_shapes += [_poly(b) for b in bodies]
    drawn_tree = STRtree(drawn_shapes)
    for b, p in sorted(zip(drawn, drawn_shapes), key=lambda t: (t[0].get('min_height') or 0.0, t[0]['id'])):
        if not _raised(b) or p.area <= 0:
            continue
        below, beside, best = _supports(b, p, drawn, drawn_shapes, drawn_tree)
        if not below and not beside and best is not None:
            b['min_height'] = round(best, 2)
            counts['lowered'] += 1
    return counts
