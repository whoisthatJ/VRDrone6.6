"""L0 landmark spike: the mechanical half of the landmark pipeline, on a plain mass.

    blender -b -P Tools/Blender/landmarks/mass_spike.py -- footprint.json out.fbx

footprint.json: {"name": ..., "outline": [[east, north], ...] in metres around the anchor, "floors": n, "floor_m": h}
Makes three detail levels and a collider from the map outline (a stand-in, NOT a model of the real building):
  LOD0: plinth, walls, a parapet and a low hipped roof block; LOD1: the plain extrusion; LOD2: its bounding box;
  COL:  the plain extrusion, for a mesh collider.
Unity reads the _LOD0/_LOD1/_LOD2 names as a LOD group. Axes: Blender X = east, Y = north, Z = up.
"""
import json
import sys

import bmesh
import bpy

args = sys.argv[sys.argv.index('--') + 1:]
spec = json.load(open(args[0], encoding='utf-8'))
out = args[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
outline = spec['outline']
if outline[0] == outline[-1]:
    outline = outline[:-1]
height = spec['floors'] * spec['floor_m']


def prism(name, pts, z0, z1, inset=0.0):
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    cx = sum(p[0] for p in pts) / len(pts)
    cy = sum(p[1] for p in pts) / len(pts)

    def shrink(p):
        dx, dy = p[0] - cx, p[1] - cy
        d = max(1e-6, (dx * dx + dy * dy) ** 0.5)
        k = max(0.0, (d - inset) / d)
        return cx + dx * k, cy + dy * k
    base = [bm.verts.new((*shrink(p), z0)) for p in pts]
    face = bm.faces.new(base)
    ext = bmesh.ops.extrude_face_region(bm, geom=[face])
    bmesh.ops.translate(bm, verts=[v for v in ext['geom'] if isinstance(v, bmesh.types.BMVert)], vec=(0, 0, z1 - z0))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def join(name, parts):
    bpy.ops.object.select_all(action='DESELECT')
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    parts[0].name = name
    return parts[0]


n = spec['name']
lod0 = join(n + '_LOD0', [prism('a', outline, 0.0, 0.6, -0.15), prism('b', outline, 0.6, height, 0.0),
                           prism('c', outline, height, height + 0.9, -0.2), prism('d', outline, height + 0.9, height + 2.4, 2.5)])
lod1 = prism(n + '_LOD1', outline, 0.0, height + 0.9)
xs, ys = [p[0] for p in outline], [p[1] for p in outline]
lod2 = prism(n + '_LOD2', [(min(xs), min(ys)), (max(xs), min(ys)), (max(xs), max(ys)), (min(xs), max(ys))], 0.0, height + 0.9)
col = prism(n + '_COL', outline, 0.0, height + 0.9)
stats = {o.name: len(o.data.polygons) for o in (lod0, lod1, lod2, col)}
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE')
print('MASS_SPIKE ' + json.dumps(stats))
