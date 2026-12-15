"""Makes one landmark model and exports it for Unity.

    blender -b --factory-startup -P Tools/Blender/landmarks/build_landmark.py -- spec.json out.fbx

Run by `python -m grgeo landmarks <id>`; the spec is the landmark's entry of the geodatabase's landmarks.json plus
`script`, the path of its model.py ('' for a plain mass).

What every model is, whoever makes it:
  <id>_LOD0, <id>_LOD1, <id>_LOD2   three detail levels (Unity reads the names as a LOD group)
  <id>_COL                          a simple closed shape for the collider
  axes: X to the landmark's right, Y to its front, Z up; metres; the origin is the anchor, on the ground
  materials named geo_<colour> take that colour of the shared location palette in Unity and cost no draw call;
  any other material is the model's own.

A model.py defines `build(spec, kit)` and makes those four objects with the helpers of this file (`kit`).
A plain mass (mode: mass) is made here from the map outline: plinth, walls, parapet and a roof block. It is a
stand-in, NOT a model of the real building.
"""
import importlib.util
import json
import math
import sys

import bmesh
import bpy


class Kit:
    """Helpers for model scripts. Every helper returns a Blender object linked to the scene."""

    def material(self, name):
        return bpy.data.materials.get(name) or bpy.data.materials.new(name)

    def _object(self, name, bm, material):
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        me = bpy.data.meshes.new(name)
        bm.to_mesh(me)
        bm.free()
        ob = bpy.data.objects.new(name, me)
        bpy.context.scene.collection.objects.link(ob)
        if material:
            me.materials.append(self.material(material))
        return ob

    def prism(self, name, outline, z0, z1, inset=0.0, material='geo_wall_public_a'):
        """An outline pulled up from z0 to z1. A positive inset moves every edge inwards by that much (roughly)."""
        pts = [tuple(p) for p in outline]
        if pts[0] == pts[-1]:
            pts = pts[:-1]
        cx, cy = sum(p[0] for p in pts) / len(pts), sum(p[1] for p in pts) / len(pts)

        def shrink(p):
            dx, dy = p[0] - cx, p[1] - cy
            d = max(1e-6, math.hypot(dx, dy))
            k = max(0.0, (d - inset) / d)
            return cx + dx * k, cy + dy * k
        bm = bmesh.new()
        face = bm.faces.new([bm.verts.new((*shrink(p), z0)) for p in pts])
        ext = bmesh.ops.extrude_face_region(bm, geom=[face])
        bmesh.ops.translate(bm, verts=[v for v in ext['geom'] if isinstance(v, bmesh.types.BMVert)], vec=(0, 0, z1 - z0))
        # the caps are cut into triangles here: an outline with a notch in it is not left to the importer's fan
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4], ngon_method='EAR_CLIP')
        return self._object(name, bm, material)

    def box(self, name, x0, y0, x1, y1, z0, z1, material='geo_wall_public_a'):
        return self.prism(name, [(x0, y0), (x1, y0), (x1, y1), (x0, y1)], z0, z1, 0.0, material)

    def cylinder(self, name, x, y, radius, z0, z1, sides=12, top_radius=None, material='geo_wall_public_a'):
        """A column or, with top_radius 0, a cone."""
        bm = bmesh.new()
        r1 = radius if top_radius is None else top_radius
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=sides, radius1=radius, radius2=max(r1, 1e-4), depth=z1 - z0)
        bmesh.ops.translate(bm, verts=bm.verts, vec=(x, y, (z0 + z1) / 2.0))
        return self._object(name, bm, material)

    def dome(self, name, x, y, radius, z0, height=None, sides=16, rings=6, material='geo_roof_blue'):
        """The upper half of a ball (stretched to `height`), standing on z0."""
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=sides, v_segments=rings * 2, radius=radius)
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < -1e-5], context='VERTS')
        k = (height or radius) / radius
        for v in bm.verts:
            v.co.z *= k
        bmesh.ops.translate(bm, verts=bm.verts, vec=(x, y, z0))
        return self._object(name, bm, material)

    def gable(self, name, x0, y0, x1, y1, z0, rise, material='geo_roof_red'):
        """A pitched roof over a rectangle, its ridge along the longer side."""
        bm = bmesh.new()
        if (x1 - x0) >= (y1 - y0):
            ym = (y0 + y1) / 2.0
            v = [bm.verts.new(p) for p in ((x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0), (x0, ym, z0 + rise), (x1, ym, z0 + rise))]
            faces = ((0, 1, 5, 4), (2, 3, 4, 5), (1, 2, 5), (3, 0, 4), (3, 2, 1, 0))
        else:
            xm = (x0 + x1) / 2.0
            v = [bm.verts.new(p) for p in ((x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0), (xm, y0, z0 + rise), (xm, y1, z0 + rise))]
            faces = ((1, 2, 5, 4), (3, 0, 4, 5), (0, 1, 4), (2, 3, 5), (3, 2, 1, 0))
        for f in faces:
            bm.faces.new([v[i] for i in f])
        return self._object(name, bm, material)

    def crag(self, name, x, y, z0, rx, ry, height, seed=0, sides=24, rings=20, shape='tower', beds=0.0, lean=(0.0, 0.0), rough=0.14, material='geo_rock_granite'):
        """A mass of natural rock, rx by ry metres half-width, our own shape drawn from `seed`.

        shape 'tower' narrows a little and ends in a broken top; 'block' is a worn boulder or a pillow of granite;
        'fin' keeps its width to its crest. beds > 0: hard and soft beds that many metres thick, worn in and out.
        The form belongs to the place in metres and not to the point count, so every detail level has the same one."""
        from mathutils import Vector, noise
        off = Vector((seed * 17.31, seed * 7.77, seed * 3.13))
        size = max(min(rx, ry), 0.5)
        bm = bmesh.new()
        rows = []
        for j in range(rings + 1):
            v = j / rings
            if shape == 'block':
                wide = max(0.0, 1.0 - abs(2.0 * v - 1.0) ** 2.6) ** (1 / 2.4)
            elif shape == 'fin':
                wide = 1.12 - 0.5 * v ** 1.6
            else:
                wide = 1.15 - 0.45 * v ** 0.8
            z = z0 + height * v
            bed = 0.0
            if beds > 0:
                bed = 0.05 * math.sin(z / beds * 2.0 * math.pi + seed) + 0.035 * math.sin(z / beds * 5.3 + seed * 2.0)
            row = []
            for i in range(sides):
                a = 2.0 * math.pi * i / sides
                d = Vector((math.cos(a) * rx, math.sin(a) * ry, z - z0))
                big = noise.noise(d / (size * 1.3) + off)
                small = noise.noise(d / (size * 0.45) + off * 2.0)
                k = max(0.02, wide * (1.0 + rough * (1.6 * big + 0.8 * small) + bed))
                row.append(bm.verts.new((x + lean[0] * v * height + d.x * k, y + lean[1] * v * height + d.y * k,
                                         z + (0.0 if j < rings or shape == 'block' else height * 0.1 * big))))
            rows.append(row)
        for r0, r1 in zip(rows, rows[1:]):
            for i in range(sides):
                bm.faces.new((r0[i], r0[(i + 1) % sides], r1[(i + 1) % sides], r1[i]))
        for row, up in ((rows[0], 0.0), (rows[-1], 0.05 * height)):
            c = bm.verts.new((sum(p.co.x for p in row) / sides, sum(p.co.y for p in row) / sides, sum(p.co.z for p in row) / sides + up))
            for i in range(sides):
                bm.faces.new((row[i], row[(i + 1) % sides], c))
        bmesh.ops.triangulate(bm, faces=list(bm.faces))
        return self._object(name, bm, material)

    def crags(self, n, masses, material):
        """The four objects of a landmark that is all rock. masses: the keyword arguments of `crag` for each."""
        for suffix, sides, rings in (('_LOD0', 30, 26), ('_LOD1', 14, 11), ('_LOD2', 7, 4), ('_COL', 12, 9)):
            self.join(n + suffix, [self.crag('%s%d' % (suffix, k), sides=sides, rings=rings, material=material, **m) for k, m in enumerate(masses)])

    def join(self, name, parts):
        parts = [p for p in parts if p is not None]
        bpy.ops.object.select_all(action='DESELECT')
        for p in parts:
            p.select_set(True)
        bpy.context.view_layer.objects.active = parts[0]
        if len(parts) > 1:
            bpy.ops.object.join()
        parts[0].name = name
        parts[0].data.name = name
        return parts[0]

    def bounds_box(self, name, obj, material='geo_wall_public_a'):
        """The box around an object: the furthest detail level."""
        xs = [v.co.x for v in obj.data.vertices]
        ys = [v.co.y for v in obj.data.vertices]
        zs = [v.co.z for v in obj.data.vertices]
        return self.box(name, min(xs), min(ys), max(xs), max(ys), min(zs), max(zs), material)


def mass(spec, kit):
    """The stand-in: the map outline with a plinth, walls, a parapet and a low roof block."""
    n, outline = spec['id'], spec['outline']
    height = float(spec.get('height_m') or 9.0)
    kit.join(n + '_LOD0', [kit.prism("a", outline, -3.0, 0.6, -0.15, 'geo_plinth'), kit.prism('b', outline, 0.6, height, 0.0, 'geo_wall_public_a'),
                           kit.prism('c', outline, height, height + 0.9, -0.2, 'geo_wall_public_b'), kit.prism('d', outline, height + 0.9, height + 2.4, 2.5, 'geo_roof_grey')])
    kit.prism(n + '_LOD1', outline, -3.0, height + 0.9, 0.0, 'geo_wall_public_a')
    xs, ys = [p[0] for p in outline], [p[1] for p in outline]
    kit.box(n + '_LOD2', min(xs), min(ys), max(xs), max(ys), -3.0, height + 0.9, 'geo_wall_public_a')
    kit.prism(n + '_COL', outline, -3.0, height + 0.9, 0.0, None)


def main():
    args = sys.argv[sys.argv.index('--') + 1:]
    with open(args[0], encoding='utf-8') as f:
        spec = json.load(f)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    kit = Kit()
    if spec.get('script'):
        s = importlib.util.spec_from_file_location('landmark_model', spec['script'])
        module = importlib.util.module_from_spec(s)
        s.loader.exec_module(module)
        module.build(spec, kit)
    else:
        mass(spec, kit)
    n = spec['id']
    wanted = [n + s for s in ('_LOD0', '_LOD1', '_LOD2', '_COL')]
    missing = [w for w in wanted if w not in bpy.data.objects]
    if missing:
        raise SystemExit('the model lacks ' + ', '.join(missing))
    for ob in list(bpy.data.objects):
        if ob.name not in wanted:
            bpy.data.objects.remove(ob, do_unlink=True)
    stats = {}
    for w in wanted:
        ob = bpy.data.objects[w]
        me = ob.data
        me.calc_loop_triangles()
        xs, ys, zs = [v.co.x for v in me.vertices], [v.co.y for v in me.vertices], [v.co.z for v in me.vertices]
        stats[w[len(n) + 1:]] = {'triangles': len(me.loop_triangles), 'size': [round(max(xs) - min(xs), 2), round(max(ys) - min(ys), 2), round(max(zs), 2)]}
    # A model's front is +y here; Blender's own front, which the exporter carries to Unity's -z, is -y. Each mesh
    # is turned half round its anchor so that Unity gets x to the right and z to the front, with no turn on the object.
    for w in wanted:
        for v in bpy.data.objects[w].data.vertices:
            v.co.x, v.co.y = -v.co.x, -v.co.y
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=args[1], use_selection=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y',
                             bake_space_transform=True, mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False)
    print('LANDMARK ' + json.dumps(stats, sort_keys=True))


main()
