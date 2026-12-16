"""Builds the people, the car and the burning pile of the training scenarios and exports one FBX each.

    blender -b --factory-startup -P build_props.py -- <out folder> [preview folder]

A person is made of jointed pieces (Torso, Head, UpperArmL/R, ForearmL/R, ThighL/R, ShinL/R); each piece has its origin in
its own joint, so the game can pose it. Metres, 1.75 m tall, facing +y. Our own models: nobody in particular, no brands.
"""
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector, noise

a = sys.argv[sys.argv.index('--') + 1:]
OUT, PREVIEW = a[0], a[1] if len(a) > 1 else None
bpy.ops.wm.read_factory_settings(use_empty=True)
COL = bpy.context.scene.collection
LOOK = {'Cloth': (0.75, 0.16, 0.10), 'Trousers': (0.07, 0.08, 0.11), 'Skin': (0.58, 0.36, 0.25), 'Hair': (0.035, 0.025, 0.02), 'Boots': (0.05, 0.035, 0.025), 'Pack': (0.10, 0.13, 0.09),
        'Paint': (0.16, 0.22, 0.32), 'Glass': (0.02, 0.025, 0.03), 'Trim': (0.02, 0.02, 0.02), 'Tyre': (0.018, 0.018, 0.018), 'Rim': (0.45, 0.46, 0.48), 'Lamp': (0.85, 0.87, 0.9), 'TailLamp': (0.4, 0.01, 0.01), 'Char': (0.02, 0.018, 0.016)}
MATS = {}


def mat(name):
    if name not in MATS:
        m = bpy.data.materials.new(name)
        m.use_nodes = True
        b = m.node_tree.nodes['Principled BSDF']
        b.inputs['Base Color'].default_value = (*LOOK[name], 1)
        b.inputs['Roughness'].default_value = {'Glass': 0.05, 'Paint': 0.25, 'Rim': 0.3, 'Lamp': 0.1, 'TailLamp': 0.2}.get(name, 0.8)
        MATS[name] = m
    return MATS[name]


def obj(name, me):
    o = bpy.data.objects.new(name, me)
    COL.objects.link(o)
    return o


def hull(spheres, rings=8):
    """The convex hull of balls (x, y, z, r)."""
    bm = bmesh.new()
    for x, y, z, r in spheres:
        bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=rings, radius=r, matrix=Matrix.Translation((x, y, z)))
    bmesh.ops.convex_hull(bm, input=bm.verts, use_existing_faces=False)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    me = bpy.data.meshes.new('h')
    bm.to_mesh(me)
    bm.free()
    return me


def body(hulls, material, voxel=0.011, smooth=6, faces=900, folds=0.0, seed=0):
    """Hulls melted into one soft shape, with folds of cloth if asked."""
    bm = bmesh.new()
    for h in hulls:
        me = hull(h)
        bm.from_mesh(me)
        bpy.data.meshes.remove(me)
    me = bpy.data.meshes.new('b')
    bm.to_mesh(me)
    bm.free()
    o = obj('b', me)
    for kind, kw in (('REMESH', dict(mode='VOXEL', voxel_size=voxel)), ('SMOOTH', dict(factor=0.6, iterations=smooth))):
        m = o.modifiers.new(kind, kind)
        for k, v in kw.items():
            setattr(m, k, v)
    bpy.context.view_layer.update()
    me2 = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    if folds:
        me2.calc_normals()
        for v in me2.vertices:
            p = v.co
            f = noise.noise(Vector((p.x * 9 + seed, p.y * 9, p.z * 26))) * 0.65 + noise.noise(Vector((p.x * 22, p.y * 22 + seed, p.z * 48))) * 0.35
            v.co = p + v.normal * f * folds
    o.modifiers.clear()
    o.data = me2
    d = o.modifiers.new('d', 'DECIMATE')
    d.ratio = min(1.0, faces / max(1, len(me2.polygons) * 2))
    bpy.context.view_layer.update()
    me3 = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    bpy.data.objects.remove(o)
    for p in me3.polygons:
        p.use_smooth = True
    me3.materials.clear()
    me3.materials.append(mat(material))
    return me3


def piece(name, origin, meshes):
    """Joins meshes into one object whose origin is the joint."""
    bm = bmesh.new()
    mats = []
    for me in meshes:
        k = len(bm.faces)
        bm.from_mesh(me)
        bm.faces.ensure_lookup_table()
        m = me.materials[0]
        if m not in mats:
            mats.append(m)
        for f in bm.faces[k:]:
            f.material_index = mats.index(m)
    bmesh.ops.translate(bm, verts=bm.verts, vec=-Vector(origin))
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for m in mats:
        me.materials.append(m)
    o = obj(name, me)
    o.location = origin
    # The pieces are exported side by side: the exporter turns the axes of a joint below a joint wrongly, so the game
    # (EduPerson) hangs the forearms on the arms and the shins on the thighs itself.
    return o


def person(kind):
    """kind: 'A' a hiker with a pack and a hood, 'B' a woman with long hair, 'C' a man with a cap."""
    w = {'A': 1.0, 'B': 0.88, 'C': 1.06}[kind]
    sh, hip = 0.195 * w, 0.092 * (1.05 if kind == 'B' else 1.0)
    loose = {'A': 0.012, 'B': 0.004, 'C': 0.006}[kind]
    # jacket down over the hips, belt and seat of the trousers below it
    jacket = body([
        [(sh * 0.86, 0.0, 1.43, 0.062), (-sh * 0.86, 0.0, 1.43, 0.062), (0.05, -0.005, 1.485, 0.05), (-0.05, -0.005, 1.485, 0.05), (0.105 * w, 0.03, 1.30, 0.10 + loose), (-0.105 * w, 0.03, 1.30, 0.10 + loose), (0.09 * w, -0.03, 1.32, 0.10), (-0.09 * w, -0.03, 1.32, 0.10)],
        [(0.105 * w, 0.03, 1.30, 0.10 + loose), (-0.105 * w, 0.03, 1.30, 0.10 + loose), (0.08 * w, 0.02, 1.10, 0.10 + loose), (-0.08 * w, 0.02, 1.10, 0.10 + loose), (0.09 * w, -0.03, 1.32, 0.10), (-0.09 * w, -0.03, 1.32, 0.10)],
        [(0.08 * w, 0.02, 1.10, 0.10 + loose), (-0.08 * w, 0.02, 1.10, 0.10 + loose), (hip, 0.0, 0.93, 0.105 + loose), (-hip, 0.0, 0.93, 0.105 + loose)]],
        'Cloth', faces=1500, folds=0.008, seed=3)
    seat = body([[(hip, 0.0, 0.95, 0.095), (-hip, 0.0, 0.95, 0.095), (hip, 0.0, 0.88, 0.092), (-hip, 0.0, 0.88, 0.092)]], 'Trousers', faces=260)
    collar = body([[(0.035, -0.012, 1.50, 0.047), (-0.035, -0.012, 1.50, 0.047), (0.028, 0.0, 1.545, 0.044), (-0.028, 0.0, 1.545, 0.044)]], 'Cloth', faces=200)
    parts = [jacket, seat, collar]
    if kind == 'A':
        parts.append(body([[(0.11, -0.19, 1.42, 0.05), (-0.11, -0.19, 1.42, 0.05), (0.12, -0.21, 1.10, 0.07), (-0.12, -0.21, 1.10, 0.07), (0.10, -0.12, 1.40, 0.05), (-0.10, -0.12, 1.40, 0.05), (0.11, -0.12, 1.10, 0.05), (-0.11, -0.12, 1.10, 0.05)],
                           [(0.17, -0.18, 1.12, 0.045), (0.17, -0.18, 1.24, 0.04)], [(-0.17, -0.18, 1.12, 0.045), (-0.17, -0.18, 1.24, 0.04)],
                           [(0.12, -0.17, 1.51, 0.055), (-0.12, -0.17, 1.51, 0.055)]], 'Pack', faces=800, folds=0.006, seed=9))
        for s in (-1, 1):
            parts.append(body([[(s * 0.115, -0.10, 1.47, 0.02), (s * 0.115, 0.02, 1.50, 0.02)], [(s * 0.115, 0.02, 1.50, 0.02), (s * 0.118, 0.135, 1.36, 0.018)], [(s * 0.118, 0.135, 1.36, 0.018), (s * 0.15, 0.10, 1.16, 0.016)]], 'Pack', voxel=0.009, smooth=3, faces=220))
    piece('Torso', (0, 0, 0.93), parts)
    # head: skull, jaw, nose, brow, ears and neck; hair on top
    skin = body([[(0, -0.012, 1.685, 0.083), (0, 0.018, 1.665, 0.072), (0, 0.030, 1.595, 0.045)], [(0, -0.02, 1.66, 0.07), (0, -0.01, 1.58, 0.05), (0, 0.028, 1.60, 0.048)], [(0, -0.01, 1.60, 0.052), (0, -0.015, 1.50, 0.056)],
                 [(0, 0.094, 1.640, 0.009), (0, 0.082, 1.675, 0.008), (0, 0.078, 1.638, 0.015)], [(0.03, 0.074, 1.69, 0.010), (-0.03, 0.074, 1.69, 0.010)],
                 [(0.079, -0.005, 1.655, 0.013), (0.082, -0.012, 1.675, 0.014)], [(-0.079, -0.005, 1.655, 0.013), (-0.082, -0.012, 1.675, 0.014)]], 'Skin', voxel=0.0065, smooth=3, faces=900)
    if kind == 'B':
        hair = body([[(0, -0.02, 1.705, 0.084), (0, 0.022, 1.725, 0.062), (0, -0.04, 1.665, 0.08)], [(0.05, -0.035, 1.68, 0.045), (0.06, -0.05, 1.54, 0.035), (-0.05, -0.035, 1.68, 0.045), (-0.06, -0.05, 1.54, 0.035), (0, -0.075, 1.52, 0.035)], [(0.072, 0.0, 1.69, 0.024), (0.07, -0.015, 1.55, 0.02)], [(-0.072, 0.0, 1.69, 0.024), (-0.07, -0.015, 1.55, 0.02)]], 'Hair', faces=600, folds=0.004, seed=5)
        top = [skin, hair]
    elif kind == 'C':
        hair = body([[(0, -0.03, 1.685, 0.082), (0, -0.04, 1.64, 0.066)]], 'Hair', faces=250)
        cap = body([[(0, -0.012, 1.715, 0.088), (0, 0.012, 1.715, 0.082)], [(0.045, 0.085, 1.722, 0.008), (-0.045, 0.085, 1.722, 0.008), (0.03, 0.15, 1.712, 0.007), (-0.03, 0.15, 1.712, 0.007), (0.05, 0.05, 1.725, 0.008), (-0.05, 0.05, 1.725, 0.008)]], 'Pack', voxel=0.008, smooth=3, faces=450)
        top = [skin, hair, cap]
    else:
        hair = body([[(0, -0.02, 1.70, 0.086), (0, 0.02, 1.725, 0.064), (0, -0.035, 1.65, 0.072)]], 'Hair', faces=350, folds=0.004, seed=2)
        top = [skin, hair]
    piece('Head', (0, -0.01, 1.52), top)
    for s, n in ((-1, 'L'), (1, 'R')):
        x = s * sh
        piece('UpperArm' + n, (x, 0, 1.43), [body([[(x, 0, 1.43, 0.066 + loose * 0.5), (x + s * 0.03, -0.005, 1.17, 0.051 + loose * 0.5)]], 'Cloth', faces=340, folds=0.006, seed=s * 4)])
        e = x + s * 0.03
        fore = body([[(e, -0.005, 1.17, 0.051 + loose * 0.4), (e + s * 0.005, 0.02, 0.95, 0.038 + loose * 0.4)]], 'Cloth', faces=300, folds=0.006, seed=s * 7)
        hx = e + s * 0.005
        hand = body([[(hx, 0.022, 0.94, 0.026), (hx, 0.032, 0.86, 0.022), (hx, 0.055, 0.87, 0.018), (hx, 0.005, 0.87, 0.018)], [(hx, 0.045, 0.84, 0.011), (hx - s * 0.008, 0.052, 0.775, 0.009), (hx, 0.012, 0.84, 0.011), (hx - s * 0.008, 0.022, 0.775, 0.009)], [(hx - s * 0.01, 0.055, 0.90, 0.013), (hx - s * 0.028, 0.078, 0.845, 0.010)]], 'Skin', voxel=0.006, smooth=3, faces=240)
        piece('Forearm' + n, (e, -0.005, 1.17), [fore, hand])
        h = s * hip
        piece('Thigh' + n, (h, 0, 0.90), [body([[(h, 0, 0.90, 0.094), (h * 0.98, 0.01, 0.50, 0.062)]], 'Trousers', faces=420, folds=0.006, seed=s * 2 + 20)])
        k = h * 0.98
        shin = body([[(k, 0.01, 0.50, 0.062), (k, -0.02, 0.36, 0.063), (k, -0.01, 0.11, 0.053)]], 'Trousers', faces=360, folds=0.007, seed=s * 2 + 30)
        boot = body([[(k, -0.01, 0.16, 0.048), (k, -0.012, 0.055, 0.044), (k, -0.045, 0.04, 0.036)], [(k, 0.0, 0.075, 0.044), (k + s * 0.006, 0.12, 0.042, 0.036), (k + s * 0.01, 0.165, 0.032, 0.028)], [(k, -0.05, 0.016, 0.034), (k + s * 0.01, 0.165, 0.016, 0.033), (k + s * 0.02, 0.10, 0.016, 0.04), (k - s * 0.01, 0.10, 0.016, 0.036)]], 'Boots', voxel=0.009, smooth=3, faces=360)
        piece('Shin' + n, (k, 0.01, 0.50), [shin, boot])


def slab(name, boxes):
    """Boxes (centre, size, material, bevel) as one object."""
    meshes = []
    for c, s, m, bev in boxes:
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0, matrix=Matrix.Translation(c) @ Matrix.Diagonal((*s, 1)))
        if bev:
            bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bev, segments=2, profile=0.6, affect='EDGES')
        me = bpy.data.meshes.new('x')
        bm.to_mesh(me)
        bm.free()
        me.materials.append(mat(m))
        meshes.append(me)
    return meshes


def car():
    """A plain family hatchback of no make, 4.2 m long, facing +y."""
    # stations along the length: y, sill z, belt z, top z, half width at the sill, at the belt, at the top
    R = [(-2.10, 0.50, 0.74, 0.80, 0.66, 0.68, 0.60), (-2.06, 0.34, 0.90, 1.00, 0.76, 0.80, 0.64), (-1.90, 0.24, 0.96, 1.20, 0.82, 0.86, 0.60), (-1.55, 0.21, 0.97, 1.40, 0.85, 0.885, 0.60), (-1.10, 0.20, 0.96, 1.47, 0.86, 0.895, 0.61),
         (-0.50, 0.19, 0.95, 1.49, 0.86, 0.90, 0.62), (-0.46, 0.19, 0.95, 1.49, 0.86, 0.90, 0.62), (-0.39, 0.19, 0.95, 1.49, 0.86, 0.90, 0.62), (-0.35, 0.19, 0.95, 1.49, 0.86, 0.90, 0.62), (0.15, 0.19, 0.94, 1.46, 0.86, 0.90, 0.61), (0.55, 0.19, 0.935, 1.33, 0.86, 0.90, 0.60), (0.98, 0.20, 0.93, 1.06, 0.86, 0.895, 0.66), (1.12, 0.20, 0.915, 0.955, 0.86, 0.89, 0.72),
         (1.55, 0.21, 0.84, 0.885, 0.85, 0.87, 0.70), (1.88, 0.24, 0.74, 0.79, 0.80, 0.82, 0.64), (2.04, 0.32, 0.62, 0.68, 0.72, 0.74, 0.58), (2.10, 0.42, 0.54, 0.58, 0.62, 0.64, 0.50)]
    bm = bmesh.new()
    rings = []
    for y, zs, zb, zt, ws, wb, wt in R:
        zm = zs + (zb - zs) * 0.55
        half = [(0.0, zs), (ws * 0.86, zs), (ws, zs + 0.07), (wb + 0.012, zm), (wb, zb - 0.03), (wb - 0.018, zb), (wt + 0.04, zt - 0.05 if zt - zb > 0.12 else zb + (zt - zb) * 0.5), (wt - 0.05, zt), (0.0, zt + 0.018)]
        ring = [bm.verts.new((x, y, z)) for x, z in half] + [bm.verts.new((-x, y, z)) for x, z in reversed(half[1:-1])]
        rings.append(ring)
    n = len(rings[0])
    mats = ['Paint', 'Glass', 'Trim']
    for i in range(len(rings) - 1):
        y = (R[i][0] + R[i + 1][0]) / 2
        for k in range(n):
            f = bm.faces.new((rings[i][k], rings[i + 1][k], rings[i + 1][(k + 1) % n], rings[i][(k + 1) % n]))
            f.smooth = True
            side = k in (5, n - 6)
            top = k in (6, 7, n - 8, n - 7)
            if side and -1.62 < y < 0.80 and not -0.46 < y < -0.39:      # the pillar between the doors stays paint
                f.material_index = 1
            if top and (0.15 < y < 1.0 or -2.08 < y < -1.56):
                f.material_index = 1
            if k in (0, n - 1):
                f.material_index = 2
    for ring, flip in ((rings[0], False), (rings[-1], True)):
        bm.faces.new(ring if flip else list(reversed(ring)))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new('body')
    bm.to_mesh(me)
    bm.free()
    for m in mats:
        me.materials.append(mat(m))
    o = obj('body', me)
    s = o.modifiers.new('s', 'SUBSURF')
    s.levels = 2
    for y in (-1.28, 1.30):                                   # wheel arches
        bpy.ops.mesh.primitive_cylinder_add(radius=0.365, depth=3, location=(0, y, 0.31), rotation=(0, math.pi / 2, 0), vertices=40)
        c = bpy.context.object
        c.data.materials.append(mat('Trim'))
        b = o.modifiers.new('b', 'BOOLEAN')
        b.object = c
        b.operation = 'DIFFERENCE'
        c.hide_render = True
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    shell = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
    for x in [q for q in COL.objects if q.name.startswith('Cylinder') or q is o]:
        bpy.data.objects.remove(x)
    o = obj('Car', shell)
    shell.use_auto_smooth = True
    shell.auto_smooth_angle = math.radians(38)
    extra = []
    for s in (-1, 1):
        extra += [((s * 0.93, 0.62, 1.00), (0.17, 0.10, 0.13), 'Paint', 0.03), ((s * 0.91, -0.12, 0.80), (0.03, 0.17, 0.025), 'Trim', 0.005), ((s * 0.91, -1.02, 0.80), (0.03, 0.17, 0.025), 'Trim', 0.005),
                  ((s * 0.60, 1.965, 0.665), (0.30, 0.16, 0.11), 'Lamp', 0.03), ((s * 0.70, -2.03, 0.83), (0.20, 0.10, 0.20), 'TailLamp', 0.03), ((s * 0.862, 0.36, 0.60), (0.006, 0.012, 0.62), 'Trim', 0), ((s * 0.905, -0.42, 0.60), (0.006, 0.012, 0.60), 'Trim', 0)]
    extra += [((0, 2.085, 0.47), (0.95, 0.05, 0.13), 'Trim', 0.02), ((0, -2.09, 0.52), (0.50, 0.03, 0.11), 'Lamp', 0.005), ((0, 2.115, 0.36), (0.50, 0.02, 0.10), 'Lamp', 0.005), ((0, 0, 0.21), (1.5, 3.3, 0.10), 'Trim', 0)]
    bm = bmesh.new()
    bm.from_mesh(shell)
    slots = list(shell.materials)
    for me in slab('x', extra):
        k = len(bm.faces)
        bm.from_mesh(me)
        bm.faces.ensure_lookup_table()
        if me.materials[0] not in slots:
            slots.append(me.materials[0])
        for f in bm.faces[k:]:
            f.material_index = slots.index(me.materials[0])
    bm.to_mesh(shell)
    bm.free()
    for m in slots[len(shell.materials):]:                    # added, not cleared first: clearing forgets which face had which
        shell.materials.append(m)
    for s, sn in ((-1, 'L'), (1, 'R')):
        for y, yn in ((1.30, 'Front'), (-1.28, 'Rear')):
            meshes = []
            for r, d, m in ((0.318, 0.20, 'Tyre'), (0.215, 0.205, 'Trim')):
                bm = bmesh.new()
                bmesh.ops.create_cone(bm, cap_ends=True, segments=32, radius1=r, radius2=r, depth=d, matrix=Matrix.Rotation(math.pi / 2, 4, 'Y'))
                bmesh.ops.bevel(bm, geom=[e for e in bm.edges if len(e.link_faces) == 2 and any(len(f.verts) > 4 for f in e.link_faces)], offset=0.02, segments=2, profile=0.5, affect='EDGES')
                me = bpy.data.meshes.new('w')
                bm.to_mesh(me)
                bm.free()
                for p in me.polygons:
                    p.use_smooth = True
                me.materials.append(mat(m))
                meshes.append(me)
            bm = bmesh.new()
            for k in range(5):
                bmesh.ops.create_cube(bm, size=1, matrix=Matrix.Rotation(k * 2 * math.pi / 5, 4, 'X') @ Matrix.Translation((s * 0.098, 0, 0.11)) @ Matrix.Diagonal((0.02, 0.055, 0.2, 1)))
            bmesh.ops.create_cone(bm, cap_ends=True, segments=16, radius1=0.05, radius2=0.04, depth=0.03, matrix=Matrix.Translation((s * 0.105, 0, 0)) @ Matrix.Rotation(math.pi / 2, 4, 'Y'))
            me = bpy.data.meshes.new('w')
            bm.to_mesh(me)
            bm.free()
            me.materials.append(mat('Rim'))
            meshes.append(me)
            piece('Wheel' + yn + sn, (s * 0.765, y, 0.318), [Meshes_shift(q, (s * 0.765, y, 0.318)) for q in meshes])
    return o


def Meshes_shift(me, by):
    me.transform(Matrix.Translation(by))
    return me


def pile():
    """Charred timber thrown together, about 1 m in radius: what is left burning at a seat of fire."""
    R = random.Random(7)
    bm = bmesh.new()
    for k in range(22):
        ang, lean = R.uniform(0, 2 * math.pi), R.uniform(0.05, 0.75) if k < 14 else R.uniform(0, 0.12)
        length, r = R.uniform(0.7, 1.5), R.uniform(0.035, 0.085)
        c = Vector((R.uniform(-0.35, 0.35), R.uniform(-0.35, 0.35), 0.05 + 0.42 * math.sin(lean) * length + (0.0 if k < 14 else R.uniform(0, 0.1))))
        if k >= 14:
            c.x, c.y = math.cos(ang) * R.uniform(0.3, 0.9), math.sin(ang) * R.uniform(0.3, 0.9)
        m = Matrix.Translation(c) @ Matrix.Rotation(ang + R.uniform(-0.6, 0.6), 4, 'Z') @ Matrix.Rotation(math.pi / 2 - lean, 4, 'Y')
        new = bmesh.ops.create_cone(bm, cap_ends=True, segments=7, radius1=r, radius2=r * R.uniform(0.35, 0.9), depth=length, matrix=m)['verts']
        edges = list({e for v in new for e in v.link_edges if e.calc_length() > 0.4})
        bmesh.ops.subdivide_edges(bm, edges=edges, cuts=5, use_grid_fill=False)
    for v in bm.verts:
        p = v.co * 7
        v.co += Vector((noise.noise(p), noise.noise(p + Vector((9, 0, 0))), noise.noise(p + Vector((0, 9, 0))))) * 0.045
        v.co.z = max(v.co.z, -0.05)
    for k in range(46):                                      # lumps of coal and ash between
        d, ang, r = abs(R.gauss(0, 0.5)), R.uniform(0, 6.283), R.uniform(0.03, 0.09)
        new = bmesh.ops.create_icosphere(bm, subdivisions=1, radius=r, matrix=Matrix.Translation((math.cos(ang) * d, math.sin(ang) * d, 0.02)))['verts']
        for v in new:
            v.co += Vector((R.uniform(-1, 1), R.uniform(-1, 1), R.uniform(-1, 1))) * r * 0.3
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new('Pile')
    bm.to_mesh(me)
    bm.free()
    me.materials.append(mat('Char'))
    return obj('Pile', me)


def preview(name, d, h, look):
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE'
    sc.world = sc.world or bpy.data.worlds.new('w')
    sc.world.use_nodes = True
    sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0.5, 0.58, 0.7, 1)
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN'))
    sun.data.energy = 3
    sun.rotation_euler = (math.radians(45), 0, math.radians(150))
    COL.objects.link(sun)
    cams = []
    for k, ang in enumerate((25, 200)):
        t = math.radians(ang)
        cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
        cam.location = (math.sin(t) * d, math.cos(t) * d, h)
        cam.rotation_euler = (Vector((0, 0, look)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
        cam.data.lens = 50
        COL.objects.link(cam)
        sc.camera = cam
        sc.render.resolution_x, sc.render.resolution_y = 640, 640
        sc.render.filepath = os.path.join(PREVIEW, '%s_%d.png' % (name, k))
        bpy.ops.render.render(write_still=True)
        cams.append(cam)
    for c in cams + [sun]:
        bpy.data.objects.remove(c)


def export(name, view):
    tris = sum(len(p.vertices) - 2 for o in COL.objects if o.type == 'MESH' for p in o.data.polygons)
    if PREVIEW:
        preview(name, *view)
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + '.fbx'), use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', use_mesh_modifiers=True, bake_anim=False)
    print('PROP', name, tris, 'triangles', flush=True)
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete()


os.makedirs(OUT, exist_ok=True)
for k in 'ABC':
    person(k)
    export('Person_' + k, (3.4, 1.7, 0.9))
car()
export('Car', (7.0, 2.2, 0.6))
pile()
export('Pile', (3.6, 2.0, 0.3))
