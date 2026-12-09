"""L0 façade spike: one 5-storey and one 9-storey panel block at three detail levels (LOCATIONS_PLAN.md section 8).

  "C:\\Program Files\\Blender Foundation\\Blender 3.3\\blender.exe" -b -P Tools/Blender/facades/panel_spike.py -- <out folder>

LOD0: real geometry (window recesses, balconies or loggias, entrances with canopies, plinth, parapet, roof boxes).
LOD1: a plain box whose walls carry a picture of LOD0 (the façade atlas, rendered here with an orthographic camera).
LOD2: a plain box in the average wall colour.
Writes atlas_<kit>.png, lods_<kit>.png (the three levels side by side), close_<kit>.png and stats.json.
"""
import json
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Vector

OUT = sys.argv[sys.argv.index('--') + 1] if '--' in sys.argv else os.path.join(os.getcwd(), 'facade_spike')
os.makedirs(OUT, exist_ok=True)

KITS = {
    # Soviet 5-storey panel block (the look of series 1-464 and its kin): four entrances, balconies, flat roof.
    'panel5': dict(floors=5, floor_h=2.8, bays=24, bay_w=3.2, depth=11.6, sections=4, balcony='balcony', wall=(0.74, 0.72, 0.66),
                   seam=(0.42, 0.41, 0.38), lift_boxes=False),
    # 9-storey slab with loggias and lift-machine boxes on the roof.
    'panel9': dict(floors=9, floor_h=2.8, bays=30, bay_w=3.3, depth=12.6, sections=5, balcony='loggia', wall=(0.70, 0.71, 0.72),
                   seam=(0.38, 0.39, 0.40), lift_boxes=True),
}
PLINTH, PARAPET = 0.6, 0.6
WIN_W, WIN_H, SILL, RECESS = 1.5, 1.45, 0.85, 0.18


def material(name, colour, rough=0.8, metal=0.0, emit=None):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*colour, 1)
    b.inputs['Roughness'].default_value = rough
    b.inputs['Metallic'].default_value = metal
    m.diffuse_color = (*colour, 1)
    return m


MATS = {}


def mats(kit, k):
    if kit in MATS:
        return MATS[kit]
    MATS[kit] = [material(kit + '_wall', k['wall']), material(kit + '_seam', k['seam']), material('glass', (0.10, 0.14, 0.18), 0.15, 0.0),
                 material('frame', (0.86, 0.86, 0.84)), material('balcony_' + kit, (0.55, 0.60, 0.62) if kit == 'panel5' else (0.66, 0.62, 0.52)),
                 material('plinth', (0.36, 0.35, 0.33)), material('roof', (0.20, 0.20, 0.21)), material('door', (0.30, 0.22, 0.16)),
                 material('glazed_balcony', (0.62, 0.70, 0.74), 0.3)]
    return MATS[kit]


WALL, SEAM, GLASS, FRAME, BALC, PLINTHM, ROOF, DOOR, GLAZED = range(9)


def quad(bm, pts, mat):
    f = bm.faces.new([bm.verts.new(p) for p in pts])
    f.material_index = mat
    return f


def box(bm, lo, hi, mat):
    x0, y0, z0 = lo
    x1, y1, z1 = hi
    v = [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0), (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)]
    for a, b, c, d in ((0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 6, 7), (3, 2, 1, 0)):
        quad(bm, [v[a], v[b], v[c], v[d]], mat)


def facade(bm, k, kit, origin, right, out, length, back, rng):
    """One long wall. origin = bottom-left corner seen from outside; right, out = unit vectors (x,y)."""
    def p(u, v, w=0.0):
        return (origin[0] + right[0] * u + out[0] * w, origin[1] + right[1] * u + out[1] * w, v)
    bays = k['bays']
    bw = length / bays
    per_section = bays // k['sections']
    quad(bm, [p(0, 0), p(length, 0), p(length, PLINTH), p(0, PLINTH)], PLINTHM)
    top = PLINTH + k['floors'] * k['floor_h']
    quad(bm, [p(0, top), p(length, top), p(length, top + PARAPET), p(0, top + PARAPET)], WALL)
    for f in range(k['floors']):
        z0 = PLINTH + f * k['floor_h']
        z1 = z0 + k['floor_h']
        for b in range(bays):
            u0, u1 = b * bw, (b + 1) * bw
            in_section = b % per_section
            stair = (not back) and in_section == per_section // 2      # the staircase bay, entrance side
            balc = k['balcony'] != '' and f > 0 and ((in_section in (1, per_section - 2)) if not back else (in_section % 2 == 1))
            s = 0.07                                                    # panel seam, a dark strip around each panel
            quad(bm, [p(u0, z0), p(u0 + s, z0), p(u0 + s, z1), p(u0, z1)], SEAM)
            quad(bm, [p(u0 + s, z0), p(u1, z0), p(u1, z0 + s), p(u0 + s, z0 + s)], SEAM)
            a0, a1, c0, c1 = u0 + s, u1, z0 + s, z1
            if stair:
                if f == 0:
                    dw = 1.3
                    m = (a0 + a1) / 2
                    quad(bm, [p(a0, c0), p(m - dw / 2, c0), p(m - dw / 2, c1), p(a0, c1)], WALL)
                    quad(bm, [p(m + dw / 2, c0), p(a1, c0), p(a1, c1), p(m + dw / 2, c1)], WALL)
                    quad(bm, [p(m - dw / 2, PLINTH + 2.1), p(m + dw / 2, PLINTH + 2.1), p(m + dw / 2, c1), p(m - dw / 2, c1)], WALL)
                    quad(bm, [p(m - dw / 2, 0.15, -0.25), p(m + dw / 2, 0.15, -0.25), p(m + dw / 2, PLINTH + 2.1, -0.25), p(m - dw / 2, PLINTH + 2.1, -0.25)], DOOR)
                    for uu in (m - dw / 2, m + dw / 2):
                        quad(bm, [p(uu, 0.15, -0.25), p(uu, 0.15), p(uu, PLINTH + 2.1), p(uu, PLINTH + 2.1, -0.25)], WALL)
                    # canopy and its two side walls, steps
                    for lo, hi in (((m - 1.4, PLINTH + 2.25, 0.0), (m + 1.4, PLINTH + 2.4, 1.6)), ((m - 1.4, 0.0, 0.0), (m - 1.28, PLINTH + 2.25, 1.2)),
                                   ((m + 1.28, 0.0, 0.0), (m + 1.4, PLINTH + 2.25, 1.2)), ((m - 1.2, 0.0, 0.0), (m + 1.2, 0.15, 1.5))):
                        local_box(bm, p, lo, hi, PLINTHM)
                else:
                    # a staircase window between floors: narrower and lower
                    window(bm, p, a0, a1, c0, c1, 1.2, 1.2, -0.35, rng)
                continue
            if balc and k['balcony'] == 'loggia':
                # the wall steps back 1.2 m behind a parapet
                d = 1.2
                quad(bm, [p(a0, c0, -d), p(a1, c0, -d), p(a1, c1, -d), p(a0, c1, -d)], WALL)
                quad(bm, [p(a0 + 0.5, c0 + 0.1, -d + 0.01), p(a1 - 0.5, c0 + 0.1, -d + 0.01), p(a1 - 0.5, c0 + 2.2, -d + 0.01), p(a0 + 0.5, c0 + 2.2, -d + 0.01)], GLASS)
                for uu in (a0, a1):
                    quad(bm, [p(uu, c0, -d), p(uu, c0), p(uu, c1), p(uu, c1, -d)], WALL)
                quad(bm, [p(a0, c0, -d), p(a0, c0), p(a1, c0), p(a1, c0, -d)], WALL)
                quad(bm, [p(a0, c1, -d), p(a1, c1, -d), p(a1, c1), p(a0, c1)], WALL)
                glazed = rng.random() < 0.45
                quad(bm, [p(a0, c0), p(a1, c0), p(a1, c0 + 1.05), p(a0, c0 + 1.05)], BALC)
                if glazed:
                    quad(bm, [p(a0, c0 + 1.05), p(a1, c0 + 1.05), p(a1, c1), p(a0, c1)], GLAZED)
                continue
            window(bm, p, a0, a1, c0, c1, WIN_W if not balc else 2.0, WIN_H if not balc else 2.15, 0.0 if not balc else -0.72, rng)
            if balc:
                d = 1.1
                local_box(bm, p, (a0 + 0.1, c0 - 0.05, 0.0), (a1 - 0.1, c0 + 0.08, d), PLINTHM)
                glazed = rng.random() < 0.4
                h = 1.0
                for lo, hi in (((a0 + 0.1, c0 + 0.08, d - 0.04), (a1 - 0.1, c0 + h, d)), ((a0 + 0.1, c0 + 0.08, 0.0), (a0 + 0.14, c0 + h, d)),
                               ((a1 - 0.14, c0 + 0.08, 0.0), (a1 - 0.1, c0 + h, d))):
                    local_box(bm, p, lo, hi, BALC)
                if glazed:
                    for lo, hi in (((a0 + 0.1, c0 + h, d - 0.04), (a1 - 0.1, c1 - 0.3, d)), ((a0 + 0.1, c0 + h, 0.0), (a0 + 0.14, c1 - 0.3, d)),
                                   ((a1 - 0.14, c0 + h, 0.0), (a1 - 0.1, c1 - 0.3, d))):
                        local_box(bm, p, lo, hi, GLAZED)


def local_box(bm, p, lo, hi, mat):
    (u0, v0, w0), (u1, v1, w1) = lo, hi
    c = [p(u0, v0, w0), p(u1, v0, w0), p(u1, v0, w1), p(u0, v0, w1), p(u0, v1, w0), p(u1, v1, w0), p(u1, v1, w1), p(u0, v1, w1)]
    for a, b, cc, d in ((0, 1, 2, 3), (7, 6, 5, 4), (3, 2, 6, 7), (0, 3, 7, 4), (1, 5, 6, 2), (0, 4, 5, 1)):
        quad(bm, [c[a], c[b], c[cc], c[d]], mat)


def window(bm, p, a0, a1, c0, c1, ww, wh, sill_shift, rng):
    m = (a0 + a1) / 2
    w0, w1 = m - ww / 2, m + ww / 2
    s0 = c0 + SILL + sill_shift
    s1 = s0 + wh
    quad(bm, [p(a0, c0), p(a1, c0), p(a1, s0), p(a0, s0)], WALL)
    quad(bm, [p(a0, s1), p(a1, s1), p(a1, c1), p(a0, c1)], WALL)
    quad(bm, [p(a0, s0), p(w0, s0), p(w0, s1), p(a0, s1)], WALL)
    quad(bm, [p(w1, s0), p(a1, s0), p(a1, s1), p(w1, s1)], WALL)
    r = -RECESS
    quad(bm, [p(w0, s0, r), p(w1, s0, r), p(w1, s1, r), p(w0, s1, r)], GLASS)
    quad(bm, [p(w0, s0), p(w1, s0), p(w1, s0, r), p(w0, s0, r)], FRAME)
    quad(bm, [p(w0, s1, r), p(w1, s1, r), p(w1, s1), p(w0, s1)], FRAME)
    quad(bm, [p(w0, s0), p(w0, s0, r), p(w0, s1, r), p(w0, s1)], FRAME)
    quad(bm, [p(w1, s0, r), p(w1, s0), p(w1, s1), p(w1, s1, r)], FRAME)
    # the mullion: one upright, off-centre
    mu = w0 + ww * 0.62
    quad(bm, [p(mu - 0.03, s0, r + 0.02), p(mu + 0.03, s0, r + 0.02), p(mu + 0.03, s1, r + 0.02), p(mu - 0.03, s1, r + 0.02)], FRAME)


def gable(bm, k, origin, right, length):
    def p(u, v):
        return (origin[0] + right[0] * u, origin[1] + right[1] * u, v)
    top = PLINTH + k['floors'] * k['floor_h'] + PARAPET
    quad(bm, [p(0, 0), p(length, 0), p(length, PLINTH), p(0, PLINTH)], PLINTHM)
    n = 3
    for f in range(k['floors']):
        z0 = PLINTH + f * k['floor_h']
        z1 = z0 + k['floor_h']
        for i in range(n):
            u0, u1 = length * i / n, length * (i + 1) / n
            quad(bm, [p(u0, z0), p(u0 + 0.04, z0), p(u0 + 0.04, z1), p(u0, z1)], SEAM)
            quad(bm, [p(u0 + 0.04, z0), p(u1, z0), p(u1, z0 + 0.04), p(u0 + 0.04, z0 + 0.04)], SEAM)
            quad(bm, [p(u0 + 0.04, z0 + 0.04), p(u1, z0 + 0.04), p(u1, z1), p(u0 + 0.04, z1)], WALL)
    quad(bm, [p(0, top - PARAPET), p(length, top - PARAPET), p(length, top), p(0, top)], WALL)


def build_lod0(kit, seed=7):
    k = KITS[kit]
    rng = random.Random(seed)
    L, D = k['bays'] * k['bay_w'], k['depth']
    top = PLINTH + k['floors'] * k['floor_h'] + PARAPET
    bm = bmesh.new()
    facade(bm, k, kit, (0, 0), (1, 0), (0, -1), L, False, rng)          # the entrance side looks to -Y
    facade(bm, k, kit, (L, D), (-1, 0), (0, 1), L, True, rng)           # the yard side looks to +Y
    gable(bm, k, (L, 0), (0, 1), D)
    gable(bm, k, (0, D), (0, -1), D)
    quad(bm, [(0, 0, top - 0.25), (L, 0, top - 0.25), (L, D, top - 0.25), (0, D, top - 0.25)], ROOF)
    for lo, hi in (((0, 0), (L, 0.2)), ((0, D - 0.2), (L, D)), ((0, 0.2), (0.2, D - 0.2)), ((L - 0.2, 0.2), (L, D - 0.2))):
        quad(bm, [(lo[0], lo[1], top), (hi[0], lo[1], top), (hi[0], hi[1], top), (lo[0], hi[1], top)], WALL)
    per = L / k['sections']
    for s in range(k['sections']):
        cx = per * (s + 0.5)
        if k['lift_boxes']:
            box(bm, (cx - 2.2, D / 2 - 2.5, top - 0.25), (cx + 2.2, D / 2 + 2.5, top + 2.4), WALL)
        else:
            box(bm, (cx - 0.5, D / 2 - 0.5, top - 0.25), (cx + 0.5, D / 2 + 0.5, top + 0.9), PLINTHM)       # vent shaft
    return finish(bm, kit + '_LOD0', mats(kit, k)), (L, D, top)


def finish(bm, name, materials):
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0005)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    tris = sum(len(f.verts) - 2 for f in bm.faces)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    for m in materials:
        me.materials.append(m)
    ob['tris'] = tris
    return ob


def box_with_uv(name, L, D, top, mat, rects):
    """A plain box; rects = {'front': (u0,v0,u1,v1), ...} in the atlas, or None for no texture."""
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new('UVMap') if rects else None
    sides = {'front': [(0, 0, 0), (L, 0, 0), (L, 0, top), (0, 0, top)], 'back': [(L, D, 0), (0, D, 0), (0, D, top), (L, D, top)],
             'right': [(L, 0, 0), (L, D, 0), (L, D, top), (L, 0, top)], 'left': [(0, D, 0), (0, 0, 0), (0, 0, top), (0, D, top)],
             'roof': [(0, 0, top), (L, 0, top), (L, D, top), (0, D, top)]}
    for key, pts in sides.items():
        f = bm.faces.new([bm.verts.new(p) for p in pts])
        if rects:
            u0, v0, u1, v1 = rects[key]
            for loop, (u, v) in zip(f.loops, ((u0, v0), (u1, v0), (u1, v1), (u0, v1))):
                loop[uv].uv = (u, v)
    return finish(bm, name, [mat])


def setup_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    s.render.engine = 'BLENDER_EEVEE'
    s.eevee.use_gtao = True
    s.eevee.taa_render_samples = 16
    s.view_settings.view_transform = 'Standard'
    w = bpy.data.worlds.new('w')
    w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (0.62, 0.74, 0.92, 1)
    w.node_tree.nodes['Background'].inputs[1].default_value = 0.55
    s.world = w
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN'))
    sun.data.energy = 1.7
    sun.rotation_euler = (math.radians(55), 0, math.radians(-35))
    s.collection.objects.link(sun)
    return s


def camera(s, name, loc, look, ortho=None, lens=35):
    cam = bpy.data.objects.new(name, bpy.data.cameras.new(name))
    s.collection.objects.link(cam)
    cam.location = loc
    d = Vector(look) - Vector(loc)
    cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    if ortho:
        cam.data.type = 'ORTHO'
        cam.data.ortho_scale = ortho
    else:
        cam.data.lens = lens
    cam.data.clip_end = 2000
    s.camera = cam
    return cam


def render(s, path, w, h):
    s.render.resolution_x, s.render.resolution_y = w, h
    s.render.filepath = path
    bpy.ops.render.render(write_still=True)


def run(kit):
    s = setup_scene()
    MATS.clear()
    k = KITS[kit]
    lod0, (L, D, top) = build_lod0(kit)
    stats = {'lod0_tris': lod0['tris'], 'size_m': [round(L, 1), round(D, 1), round(top, 1)]}

    # ---- the atlas: four orthographic pictures of LOD0, 32 pixels a metre, packed in one image by rows ----
    ppm = 32
    views = [('front', (L / 2, -200, top / 2), (L / 2, 0, top / 2), L), ('back', (L / 2, D + 200, top / 2), (L / 2, D, top / 2), L),
             ('right', (L + 200, D / 2, top / 2), (L, D / 2, top / 2), D), ('left', (-200, D / 2, top / 2), (0, D / 2, top / 2), D)]
    aw = int(L * ppm)
    ah = int(top * ppm)
    atlas_w, atlas_h = aw, ah * 3
    s.render.film_transparent = False
    s.eevee.use_gtao = True
    bpy.data.objects['sun'].data.energy = 0.0          # the atlas holds colour and soft corner shade, no sun shadows
    s.world.node_tree.nodes['Background'].inputs[1].default_value = 1.0
    tiles = {}
    for name, loc, look, width in views:
        camera(s, 'c_' + name, loc, look, ortho=max(width, top * (int(width * ppm) / ah)))
        tile = os.path.join(OUT, '_%s_%s.png' % (kit, name))
        render(s, tile, int(width * ppm), ah)
        tiles[name] = tile
    atlas = bpy.data.images.new('atlas_' + kit, atlas_w, atlas_h)
    px = [0.5] * (atlas_w * atlas_h * 4)
    rects = {}

    def paste(name, x0, y0):
        img = bpy.data.images.load(tiles[name])
        w_, h_ = img.size
        src = list(img.pixels)
        for row in range(h_):
            a = ((y0 + row) * atlas_w + x0) * 4
            px[a:a + w_ * 4] = src[row * w_ * 4:(row + 1) * w_ * 4]
        rects[name] = (x0 / atlas_w, y0 / atlas_h, (x0 + w_) / atlas_w, (y0 + h_) / atlas_h)
        bpy.data.images.remove(img)

    paste('front', 0, 0)
    paste('back', 0, ah)
    paste('right', 0, ah * 2)
    paste('left', int(D * ppm) + 4, ah * 2)
    rects['roof'] = (0.99, 0.99, 1.0, 1.0)
    atlas.pixels = px
    atlas.filepath_raw = os.path.join(OUT, 'atlas_%s.png' % kit)
    atlas.file_format = 'PNG'
    atlas.save()
    for t in tiles.values():
        os.remove(t)
    stats['atlas_px'] = [atlas_w, atlas_h]
    stats['atlas_px_per_m'] = ppm

    m1 = bpy.data.materials.new(kit + '_atlas')
    m1.use_nodes = True
    tex = m1.node_tree.nodes.new('ShaderNodeTexImage')
    tex.image = atlas
    m1.node_tree.links.new(tex.outputs['Color'], m1.node_tree.nodes['Principled BSDF'].inputs['Base Color'])
    m1.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = 0.85
    gap = 14
    lod1 = box_with_uv(kit + '_LOD1', L, D, top, m1, rects)
    lod1.location.x = L + gap
    lod2 = box_with_uv(kit + '_LOD2', L, D, top, material(kit + '_flat', tuple(c * 0.86 for c in k['wall'])), None)
    lod2.location.x = 2 * (L + gap)
    stats['lod1_tris'] = lod1['tris']
    stats['lod2_tris'] = lod2['tris']
    ground = box_with_uv('ground', 1, 1, 0, material('asphalt', (0.30, 0.31, 0.30)), None)
    ground.scale = (2000, 2000, 1)
    ground.location = (-800, -1000, -0.01)

    bpy.data.objects['sun'].data.energy = 1.7
    s.world.node_tree.nodes['Background'].inputs[1].default_value = 0.55
    total = 3 * L + 2 * gap
    camera(s, 'lods', (total / 2 - 40, -total * 0.95, top * 2.2), (total / 2, 0, top * 0.3), lens=30)
    render(s, os.path.join(OUT, 'lods_%s.png' % kit), 1920, 620)
    camera(s, 'close', (L * 0.18, -26, 7.5), (L * 0.40, 0, top * 0.5), lens=28)
    render(s, os.path.join(OUT, 'close_%s.png' % kit), 1600, 900)
    camera(s, 'close1', (L + gap + L * 0.18, -26, 7.5), (L + gap + L * 0.40, 0, top * 0.5), lens=28)
    render(s, os.path.join(OUT, 'close_%s_lod1.png' % kit), 1600, 900)
    camera(s, 'yard', (L * 0.75, D + 30, 9), (L * 0.5, D, top * 0.5), lens=28)
    render(s, os.path.join(OUT, 'yard_%s.png' % kit), 1600, 900)
    return stats


all_stats = {kit: run(kit) for kit in KITS}
json.dump(all_stats, open(os.path.join(OUT, 'stats.json'), 'w'), indent=1)
print('FACADE SPIKE', json.dumps(all_stats))
