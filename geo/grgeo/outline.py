"""`grgeo outline`: the border of Kazakhstan for the menu's map of places, from the map extract, simplified.

A picture for choosing a place, about 1 km coarse: not for navigation and not a statement about borders.
"""
import os

import osmium
from shapely.geometry import LineString
from shapely.ops import linemerge, polygonize

from . import config, fetch

PATH = os.path.join(config.ROOT, 'Assets', '_Project', 'Resources', 'Geo', 'kazakhstan_outline.txt')
KAZAKHSTAN = 214665          # the relation's id on OpenStreetMap
TOLERANCE_DEG = 0.02


class _Members(osmium.SimpleHandler):
    def __init__(self):
        super().__init__()
        self.ways = set()

    def relation(self, r):
        if r.id == KAZAKHSTAN:
            self.ways = {m.ref for m in r.members if m.type == 'w' and m.role in ('outer', '')}


class _Lines(osmium.SimpleHandler):
    def __init__(self, ids):
        super().__init__()
        self.ids, self.lines, self.broken = ids, [], []

    def way(self, w):
        if w.id in self.ids:
            try:
                self.lines.append(LineString([(n.location.lon, n.location.lat) for n in w.nodes]))
            except osmium.InvalidLocationError:
                self.broken.append(w.id)


def largest(lines):
    """The largest closed shape that the border's pieces make."""
    merged = linemerge(lines)
    shapes = list(polygonize([merged] if merged.geom_type == 'LineString' else list(merged.geoms)))
    if not shapes:
        raise config.ConfigError('the border of the extract does not close')
    return max(shapes, key=lambda s: s.area)


def run(path=None):
    pbf = fetch.extract_path()
    m = _Members()
    m.apply_file(pbf, locations=False)
    r = _Lines(m.ways)
    r.apply_file(pbf, locations=True, idx='flex_mem')
    ring = largest(r.lines).exterior.simplify(TOLERANCE_DEG)
    path = path or PATH
    with open(path, 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join('%.3f %.3f' % (lon, lat) for lon, lat in ring.coords) + '\n')
    print('%s: %d points from %d of %d border ways (%d unreadable)' % (path, len(ring.coords), len(r.lines), len(m.ways), len(r.broken)))
    return 0
