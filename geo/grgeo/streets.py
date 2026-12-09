"""Streets: widths, the centre-line graph, and the surfaces around the centre-lines.

LOCATIONS_PLAN.md section 7, step 3, with the three fixes of the L0 spike (Docs/spikes/streets.md):
surfaces are united per level, so a bridge never welds to the road under it; a closed gap is a median only between
two one-way roads of the same name or class, otherwise it is carriageway; free ends are cut flat.
"""
import math
from dataclasses import dataclass, field

from shapely.geometry import LineString, Point
from shapely.ops import unary_union

from . import names
from .buildings import number

WALK = ('footway', 'cycleway', 'steps', 'path', 'pedestrian')
WITH_SIDEWALK = ('trunk', 'primary', 'secondary', 'tertiary', 'unclassified', 'residential', 'living_street')
EMPTY = Point(0, 0).buffer(0).difference(Point(0, 0).buffer(1))


@dataclass
class Streets:
    roads: list = field(default_factory=list)
    graph: dict = field(default_factory=dict)
    surfaces: dict = field(default_factory=dict)      # level -> {carriageway, median, sidewalk, footway}


def road_class(tags):
    return tags.get('highway', '').replace('_link', '')


def width_of(tags, cfg, skipped=None, oid=''):
    """(metres, source). First match wins: the mapped width, lanes x lane width, the default of the class."""
    cls = road_class(tags)
    w = number(tags.get('width'), 0.8, 80)
    if w is not None:
        return w, 'width'
    if tags.get('width') and skipped is not None:
        skipped.append({'id': oid, 'reason': 'width=%r is not a usable number; ignored' % tags['width']})
    lanes = number(tags.get('lanes'), 1, 16)
    if lanes is not None and cls not in WALK:
        return lanes * cfg['lane_width_m'].get(cls, cfg['lane_width_m']['default']), 'lanes'
    if tags.get('lanes') and lanes is None and skipped is not None:
        skipped.append({'id': oid, 'reason': 'lanes=%r is not a usable number; ignored' % tags['lanes']})
    return float(cfg['class_width_m'].get(cls, cfg['class_width_m']['service'])), 'class'


def level_of(tags):
    layer = number(tags.get('layer'), -5, 5)
    if tags.get('bridge') and tags['bridge'] != 'no':
        return int(layer) if layer else 1
    if tags.get('tunnel') and tags['tunnel'] != 'no':
        return int(layer) if layer else -1
    return 0


def _is_oneway(tags):
    return tags.get('oneway') in ('yes', '1', 'true', '-1') or tags.get('junction') == 'roundabout'


def build(raw, cfg, skipped):
    st = Streets()
    use = {}                                   # node ref -> [(road index, level)]
    for r in raw.roads:
        tags, oid = r['tags'], r['id']
        cls = road_class(tags)
        w, src = width_of(tags, cfg, skipped, oid)
        lanes = number(tags.get('lanes'), 1, 16)
        one = _is_oneway(tags)
        n = int(lanes) if lanes is not None else (1 if cls in ('service', 'track') or w < 5 else max(2, int(w // 3.25)))
        fwd, bwd = (n, 0) if one else ((n + 1) // 2, n // 2)
        sidewalk = tags.get('sidewalk') or tags.get('sidewalk:both') or ''
        item = {'id': oid, 'class': cls, 'centre': [[round(x, 2), round(y, 2), 0.0] for x, y in r['path']], 'width': round(w, 2), 'width_source': src,
                'lanes_fwd': fwd, 'lanes_bwd': bwd, 'oneway': one, 'sidewalk': sidewalk if sidewalk else ('look' if cls in WITH_SIDEWALK else 'no'),
                'surface': tags.get('surface', ''), 'bridge': bool(tags.get('bridge') and tags['bridge'] != 'no'),
                'tunnel': bool(tags.get('tunnel') and tags['tunnel'] != 'no'), 'level': level_of(tags), 'lit': tags.get('lit') == 'yes', 'lit_tag': tags.get('lit'),
                'roundabout': tags.get('junction') == 'roundabout', 'name': names.label(tags, skipped, oid), 'old_name': (tags.get('old_name') or '')[:names.MAX_LEN],
                'tags_kk': bool(tags.get('name:kk')), 'tags_ru': bool(tags.get('name:ru'))}
        st.roads.append(item)
        for ref in (r.get('refs') or []):
            use.setdefault(ref, []).append((len(st.roads) - 1, item['level']))
    st.roads.sort(key=lambda r: r['id'])
    index = {r['id']: r for r in st.roads}
    refs_of = {r['id']: (r.get('refs') or []) for r in raw.roads}
    use = {}
    for rid, refs in refs_of.items():
        for ref in refs:
            use.setdefault(ref, set()).add(rid)

    # ---- the graph: a node wherever two roads share a map node, or a road ends ----
    nodes, edges = {}, []
    for r in st.roads:
        refs = refs_of[r['id']]
        if len(refs) != len(r['centre']):
            continue
        start = 0
        for i in range(1, len(refs)):
            if i == len(refs) - 1 or len(use[refs[i]]) > 1:
                pts = r['centre'][start:i + 1]
                length = sum(math.hypot(pts[k + 1][0] - pts[k][0], pts[k + 1][1] - pts[k][1]) for k in range(len(pts) - 1))
                for ref, pt in ((refs[start], pts[0]), (refs[i], pts[-1])):
                    nodes.setdefault('n%d' % ref, [pt[0], pt[1]])
                edges.append({'road': r['id'], 'from': 'n%d' % refs[start], 'to': 'n%d' % refs[i], 'length': round(length, 2), 'level': r['level'],
                              'oneway': r['oneway'], 'class': r['class']})
                start = i
    st.graph = {'nodes': {k: nodes[k] for k in sorted(nodes)}, 'edges': edges}

    # ---- surfaces, one level at a time ----
    half_gap = cfg['median_gap_m'] / 2.0
    for level in sorted({r['level'] for r in st.roads}):
        here = [r for r in st.roads if r['level'] == level]
        car, walk, side, one_way, shapes = [], [], [], [], []
        for r in here:
            line = LineString([(p[0], p[1]) for p in r['centre']])
            if line.length <= 0:
                continue
            half = r['width'] / 2.0
            body = line.buffer(half, cap_style=2, join_style=1)
            if r['class'] in WALK:
                walk.append(body)
                continue
            parts = [body]
            refs = refs_of[r['id']]
            for ref, pt in ((refs[0], r['centre'][0]), (refs[-1], r['centre'][-1])) if refs else ():
                # a round end where the road meets another road of this level; a flat one where it meets nothing
                if any(index[o]['level'] == level and index[o]['class'] not in WALK for o in use[ref] if o != r['id']):
                    parts.append(Point(pt[0], pt[1]).buffer(half))
            shape = unary_union(parts)
            car.append(shape)
            shapes.append((shape, r))
            if r['oneway']:
                one_way.append((shape, r))
            if r['class'] in WITH_SIDEWALK and r['sidewalk'] != 'no':
                side.append(line.buffer(half + cfg['sidewalk_m'], cap_style=2, join_style=1))
        carriage = unary_union(car) if car else EMPTY
        closed = carriage.buffer(half_gap, join_style=1).buffer(-half_gap, join_style=1)
        medians, fill = [], []
        gaps = closed.difference(carriage)
        for g in getattr(gaps, 'geoms', [gaps]):
            if g.is_empty or g.area < 0.5:
                continue
            touching = [r for shape, r in one_way if shape.distance(g) < 0.3]
            pairs = any(a is not b and ((a['name'] and a['name'] == b['name']) or a['class'] == b['class']) for a in touching for b in touching)
            if pairs and len(touching) >= 2:
                medians.append(g)
                continue
            # A corner between roads that really meet becomes carriageway. A gap between roads that only pass near
            # each other (a road ending beside one that runs under a bridge) is left alone.
            near = [r for shape, r in shapes if shape.distance(g) < 0.3]
            if any(a is not b and set(refs_of[a['id']]) & set(refs_of[b['id']]) for a in near for b in near):
                fill.append(g)
        if fill:
            carriage = unary_union([carriage] + fill)
        median = unary_union(medians) if medians else EMPTY
        solid = unary_union([carriage, median])
        sidewalk = unary_union(side).difference(solid) if side else EMPTY
        footway = unary_union(walk).difference(solid) if walk else EMPTY
        st.surfaces[level] = {'carriageway': carriage, 'median': median, 'sidewalk': sidewalk, 'footway': footway}
    return st
