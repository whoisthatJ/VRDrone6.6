"""Writes the two fixture maps, fixtures/testtown.osm and fixtures/dirtytown.osm, and the elevation fixture.

    geo/.venv/Scripts/python geo/tests/make_testtown.py

TestTown is 400 x 400 m around 45.0 N, 65.0 E and holds one of everything the pipeline must handle
(LOCATIONS_PLAN.md section 7, "Test fixtures"); what is where is drawn in fixtures/testtown.md.
DirtyTown is the same map plus eight deliberately broken features. Coordinates below are local metres
(east, north); the files are ordinary OpenStreetMap XML. The output is deterministic.
"""
import os
import sys
from xml.sax.saxutils import quoteattr

import numpy as np

sys.path.insert(0, os.path.abspath(os.path.join(os.path.dirname(__file__), '..')))
from grgeo.projection import Projection  # noqa: E402

ORIGIN = (45.0, 65.0)
FIX = os.path.join(os.path.dirname(__file__), 'fixtures')


class Map:
    def __init__(self):
        self.proj = Projection(*ORIGIN)
        self.nodes, self.ways, self.rels = [], [], []
        self.by_pos = {}

    def node(self, x, y, tags=None, share=True):
        key = (round(x, 3), round(y, 3))
        if share and key in self.by_pos and not tags:
            return self.by_pos[key]
        nid = len(self.nodes) + 1
        lat, lon = self.proj.to_latlon(x, y)
        self.nodes.append((nid, lat, lon, tags or {}))
        if share:
            self.by_pos.setdefault(key, nid)
        return nid

    def way(self, pts, tags, closed=False, share=True, wid=None):
        refs = [self.node(x, y, share=share) for x, y in pts]
        if closed:
            refs.append(refs[0])
        wid = wid or 100 + len(self.ways)
        self.ways.append((wid, refs, tags))
        return wid

    def rect(self, x0, y0, x1, y1, tags, **kw):
        return self.way([(x0, y0), (x1, y0), (x1, y1), (x0, y1)], tags, closed=True, **kw)

    def relation(self, members, tags, rid=None):
        rid = rid or 1000 + len(self.rels)
        self.rels.append((rid, members, tags))
        return rid

    def write(self, path):
        def tags_xml(tags):
            return ''.join('    <tag k=%s v=%s/>\n' % (quoteattr(k), quoteattr(str(v))) for k, v in tags.items())
        with open(path, 'w', encoding='utf-8', newline='\n') as f:
            f.write("<?xml version='1.0' encoding='UTF-8'?>\n<osm version=\"0.6\" generator=\"make_testtown.py\">\n")
            for nid, lat, lon, tags in self.nodes:
                head = '  <node id="%d" version="1" lat="%.8f" lon="%.8f"' % (nid, lat, lon)
                f.write(head + ('>\n' + tags_xml(tags) + '  </node>\n' if tags else '/>\n'))
            for wid, refs, tags in self.ways:
                f.write('  <way id="%d" version="1">\n' % wid + ''.join('    <nd ref="%d"/>\n' % r for r in refs) + tags_xml(tags) + '  </way>\n')
            for rid, members, tags in self.rels:
                f.write('  <relation id="%d" version="1">\n' % rid + ''.join('    <member type="way" ref="%d" role="%s"/>\n' % (w, role) for w, role in members)
                        + tags_xml(tags) + '  </relation>\n')
            f.write('</osm>\n')


def testtown():
    m = Map()
    # --- streets ---
    # A: the main street, east-west. Named in all three languages; two lanes; lit. Way 100.
    m.way([(-200, 0), (-100, 0), (0, 0), (100, 0), (200, 0)],
          {'highway': 'secondary', 'lanes': '2', 'lit': 'yes', 'name': 'Абай көшесі', 'name:kk': 'Абай көшесі', 'name:ru': 'улица Абая', 'name:en': 'Abay Street'})
    # B: north-south through the crossroads at (0, 0). Kazakh name only; width from its class. Ways 101 (north), 102 (south), 103 (bridge), 104.
    kk = {'highway': 'tertiary', 'name': 'Сырдария көшесі', 'name:kk': 'Сырдария көшесі'}
    m.way([(0, 200), (0, 0)], kk)
    m.way([(0, 0), (0, -100), (0, -108), (0, -140)], kk)
    m.way([(0, -140), (0, -180)], dict(kk, bridge='yes', layer='1'))
    m.way([(0, -180), (0, -200)], kk)
    # C: a T-junction at (100, 0). Russian name only; a mapped width; an old name. Way 105.
    m.way([(100, 0), (100, 150)], {'highway': 'residential', 'width': '5', 'name': 'улица Мира', 'name:ru': 'улица Мира', 'old_name': 'улица Ленина'})
    # An unnamed service road, a dead end. Way 106.
    m.way([(100, 150), (190, 150)], {'highway': 'service'})
    # The roundabout at (-100, 100), radius 15, and the street that reaches it from A. Ways 107, 108.
    import math
    ring = [(-100 + 15 * math.sin(math.radians(a)), 100 - 15 * math.cos(math.radians(a))) for a in range(0, 360, 30)]
    m.way(ring, {'highway': 'tertiary', 'junction': 'roundabout'}, closed=True)
    m.way([(-100, 0), (-100, 85)], {'highway': 'residential'})
    # The dual carriageway: two one-way roads 8 m apart, one lane each. Ways 109, 110.
    dual = {'highway': 'primary', 'oneway': 'yes', 'lanes': '1', 'name': 'Тәуелсіздік даңғылы', 'name:kk': 'Тәуелсіздік даңғылы', 'name:ru': 'проспект Независимости', 'name:en': 'Independence Avenue'}
    m.way([(-200, -100), (0, -100), (200, -100)], dual)
    m.way([(200, -108), (0, -108), (-200, -108)], dual)
    # The river, and a bank road that passes under the bridge without touching it. Ways 111, 112.
    m.way([(-200, -162), (-60, -160), (60, -160), (200, -156)], {'waterway': 'river', 'width': '12', 'name': 'Сырдария', 'name:ru': 'Сырдарья', 'name:en': 'Syr Darya'}, share=False)
    m.way([(-150, -148), (150, -148)], {'highway': 'service'}, share=False)
    # A tram line and a power line. Ways 113, 114.
    m.way([(-200, 3), (200, 3)], {'railway': 'tram'}, share=False)
    m.way([(-200, 180), (0, 185), (200, 180)], {'power': 'line'}, share=False)
    # --- buildings ---
    outer = m.rect(-180, 20, -140, 50, {})                                   # 115: the courtyard block's outline
    inner = m.rect(-170, 30, -150, 40, {})                                   # 116: its courtyard
    m.relation([(outer, 'outer'), (inner, 'inner')], {'type': 'multipolygon', 'building': 'apartments', 'building:levels': '5'})   # 1000
    m.rect(20, 20, 80, 35, {'building': 'apartments', 'building:levels': '9', 'addr:housenumber': '12'})                           # 117
    m.rect(20, 60, 60, 90, {'building': 'school', 'height': '12', 'name': '№1 мектеп', 'name:ru': 'Школа №1'})                     # 118
    m.rect(130, 20, 140, 28, {'building': 'yes'})                                                                                 # 119: nothing says how tall
    m.rect(150, 20, 160, 29, {'building': 'house'})                                                                               # 120: nothing says how tall
    m.rect(170, 20, 180, 28, {'building': 'detached', 'building:levels': '2'})                                                    # 121
    m.rect(-60, 20, -20, 40, {'building': 'office', 'building:levels': '3'})                                                      # 122
    m.rect(-60, 20, -40, 40, {'building:part': 'yes', 'building:levels': '6'})                                                    # 123
    # --- water, a square, trees, points ---
    m.rect(140, -60, 160, -45, {'natural': 'water', 'water': 'pond'})                                                             # 124
    m.rect(20, -60, 80, -20, {'place': 'square', 'name': 'Орталық алаң', 'name:kk': 'Орталық алаң'})                               # 125
    m.way([(20, 10), (92, 10)], {'natural': 'tree_row'}, share=False)                                                             # 126
    for x, y in ((-150, -50), (-140, -50), (-130, -55)):
        m.node(x, y, {'natural': 'tree'})
    m.node(50, -6, {'highway': 'bus_stop', 'name': 'Абай'})
    m.node(-200, 180, {'power': 'tower'}, share=False)
    m.node(200, 180, {'power': 'tower'}, share=False)
    m.node(60, 75, {'historic': 'monument', 'name': 'Абай ескерткіші', 'name:ru': 'Памятник Абаю'})
    return m


def dirtytown():
    m = testtown()
    # Eight broken things, ids from 9001, in the far north-east corner, of a type no clean building has.
    m.way([(150, 170), (170, 190), (170, 170), (150, 190)], {'building': 'garage'}, closed=True, wid=9001)      # 1 a self-crossing outline
    m.way([(120, 190)], {'highway': 'residential'}, share=False, wid=9002)                                      # 2 a street of one point
    m.way([(180, 170), (190, 170)], {'building': 'garage'}, closed=True, wid=9003)                              # 3 a building of two points
    o = m.rect(110, 160, 125, 172, {}, wid=9004)
    i = m.rect(185, 185, 190, 190, {}, wid=9014)
    m.relation([(o, 'outer'), (i, 'inner')], {'type': 'multipolygon', 'building': 'garage'}, rid=9104)           # 4 a hole outside its outline
    m.rect(130, 160, 140, 168, {'building': 'garage'}, wid=9005)
    m.rect(130, 175, 140, 183, {'building': 'garage'}, wid=9005)                                               # 5 the same id twice
    m.rect(-190, 150, -180, 160, {'building': 'garage', 'height': 'tall'}, wid=9006)                            # 6 a height that is not a number
    m.way([(-190, 140), (-150, 140)], {'highway': 'service', 'lanes': '-1'}, share=False, wid=9007)             # 7 a negative lane count
    m.way([(-190, 130), (-150, 130)], {'highway': 'service', 'name': 'Ж' * 300}, share=False, wid=9008)         # 8 a name of 300 characters
    return m


def dem():
    """Bare ground: a plane rising 6% to the north, 100 m at the origin; 41 x 41 samples every 10 m (row 0 = north)."""
    ys = np.linspace(200, -200, 41)
    return np.repeat((100.0 + 0.06 * ys)[:, None], 41, axis=1).astype('float32')


if __name__ == '__main__':
    os.makedirs(FIX, exist_ok=True)
    testtown().write(os.path.join(FIX, 'testtown.osm'))
    dirtytown().write(os.path.join(FIX, 'dirtytown.osm'))
    np.save(os.path.join(FIX, 'testtown_dem.npy'), dem())
    half = 200.0 / 111320.0
    with open(os.path.join(FIX, 'locations.test.yaml'), 'w', encoding='utf-8', newline='\n') as f:
        for name in ('testtown', 'dirtytown'):
            if name == 'testtown':
                f.write('# The two fixture towns, in the shape of geo/locations.yaml. Written by make_testtown.py.\nschema: 1\nlocations:\n')
            f.write('- id: %s\n  kind: test\n  name: {kk: %s, ru: %s, en: %s}\n  centre: {lat: 45.0, lon: 65.0}\n' % (name, name, name, name))
            f.write('  core: {area_km2: 0.04, outline: [[44.9991, 64.99873], [44.9991, 65.00127], [45.0009, 65.00127], [45.0009, 64.99873]]}\n')
            f.write('  ring_radius_m: 200\n  far_radius_m: 280\n  source: %s.osm\n  dem: testtown_dem.npy\n' % name)
    print('written')
