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

    # ---------- the shapes famous buildings are made of ----------

    def faces(self, name, verts, faces, material, smooth=False):
        """A mesh from points and faces (tuples of indices)."""
        bm = bmesh.new()
        v = [bm.verts.new(p) for p in verts]
        for f in faces:
            if len(set(f)) >= 3:
                try:
                    bm.faces.new([v[i] for i in f])
                except ValueError:
                    pass                                     # the same face twice
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
        ob = self._object(name, bm, material)
        for p in ob.data.polygons:
            p.use_smooth = smooth
        return ob

    def loft(self, name, rings, material, smooth=False, closed=True, cap0=True, cap1=True):
        """A skin over rings of points [(x, y, z), ...], all rings with the same number of points, from the lowest up."""
        n, verts, faces = len(rings[0]), [p for r in rings for p in r], []
        for j in range(len(rings) - 1):
            for i in range(n if closed else n - 1):
                a, b = j * n + i, j * n + (i + 1) % n
                faces.append((a, b, b + n, a + n))
        if closed and cap0:
            faces.append(tuple(range(n))[::-1])
        if closed and cap1:
            faces.append(tuple(range((len(rings) - 1) * n, len(rings) * n)))
        return self.faces(name, verts, faces, material, smooth)

    def lathe(self, name, x, y, profile, sides=24, material='geo_lm_white', smooth=True, ribs=0, rib=0.04, turn=0.0):
        """A round body turned from [(radius, z), ...], lowest point first. ribs > 0: that many ribs round it, each
        standing out by the share `rib` of the radius (a melon dome)."""
        rings = []
        for r, z in profile:
            ring = []
            for i in range(sides):
                a = turn + 2.0 * math.pi * i / sides
                k = max(r, 1e-3) * (1.0 + (rib * (abs(math.cos(a * ribs / 2.0)) - 0.6) if ribs else 0.0))
                ring.append((x + k * math.cos(a), y + k * math.sin(a), z))
            rings.append(ring)
        return self.loft(name, rings, material, smooth)

    def pointed_dome(self, name, x, y, radius, z0, height, bulge=1.06, sides=32, rings=12, material='geo_lm_turquoise', ribs=0, rib=0.05, fall=0.64):
        """The dome of Central Asia: it swells a little over its drum and closes in a point. bulge 1.0: no swelling;
        about 1.3: an onion."""
        profile = []
        for j in range(rings + 1):
            t = j / rings
            swell = 1.0 + (bulge - 1.0) * math.sin(min(1.0, t / 0.5) * math.pi) if t < 0.5 else 1.0
            down = math.cos(max(0.0, (t - 0.12) / 0.88) * math.pi / 2.0) ** fall
            profile.append((max(0.02, radius * swell * down), z0 + height * t))
        return self.lathe(name, x, y, profile, sides, material, True, ribs, rib)

    def tube(self, name, a, b, radius, sides=6, material='geo_lm_steel', radius1=None):
        """A round bar from point a to point b."""
        from mathutils import Vector
        a, b = Vector(a), Vector(b)
        d = (b - a).normalized()
        u = d.cross(Vector((0, 0, 1)) if abs(d.z) < 0.95 else Vector((1, 0, 0))).normalized()
        w = d.cross(u)
        r1 = radius if radius1 is None else radius1
        rings = [[tuple(p + (u * math.cos(t) + w * math.sin(t)) * r) for t in (2.0 * math.pi * i / sides for i in range(sides))] for p, r in ((a, radius), (b, r1))]
        return self.loft(name, rings, material, sides > 5)

    def path(self, name, points, radius, sides=5, material='geo_lm_steel'):
        """A bent bar through many points."""
        return self.join(name, [self.tube(name + str(i), points[i], points[i + 1], radius, sides, material) for i in range(len(points) - 1)])

    @staticmethod
    def arch_outline(width, height, pointed=True, steps=7, spring=None):
        """The outline of an arched opening standing on z 0, middle at x 0: [(x, z), ...] anticlockwise from the left foot.
        spring: the height at which the curve starts (default: so that the arch is as high as half its width, or 0.62 pointed)."""
        half = width / 2.0
        rise = half * (1.24 if pointed else 1.0)
        s = height - rise if spring is None else spring
        rise = height - s
        right = []
        for i in range(steps + 1):
            t = i / steps
            a = t * math.pi / 2.0
            x = half * (math.cos(a) ** 0.8 if pointed else math.cos(a))
            z = s + rise * (t ** 0.92 * 0.35 + math.sin(a) * 0.65 if pointed else math.sin(a))
            right.append((max(x, 0.0), z))
        return [(-half, 0.0), (half, 0.0)] + right + [(-x, z) for x, z in reversed(right[:-1])]

    def panel(self, name, outline, at, heading, depth, material, back=False):
        """A flat outline [(x, z), ...] stood upright as a slab. `at`: the point (x, y, z) of its own (0, 0); heading: the
        way its face looks, degrees clockwise from +y (the front is 0, the right side 90); depth: how far it stands out. back: also close
        it behind (a slab that is seen from both sides)."""
        a = math.radians(heading)
        out, along = (math.sin(a), math.cos(a)), (math.cos(a), -math.sin(a))
        rings = [[(at[0] + along[0] * x + out[0] * d, at[1] + along[1] * x + out[1] * d, at[2] + z) for x, z in outline] for d in (0.0, depth)]
        bm = bmesh.new()
        low, high = [bm.verts.new(p) for p in rings[0]], [bm.verts.new(p) for p in rings[1]]
        n = len(low)
        front = [bm.faces.new(high)] + ([bm.faces.new(low[::-1])] if back else [])
        for i in range(n):
            bm.faces.new((low[i], low[(i + 1) % n], high[(i + 1) % n], high[i]))
        bmesh.ops.triangulate(bm, faces=front, ngon_method='EAR_CLIP')
        return self._object(name, bm, material)

    def arch(self, name, at, heading, width, height, depth, material, pointed=True, steps=7, spring=None):
        """An arched slab on a wall: a window, a niche's dark inside, a portal's frame."""
        return self.panel(name, self.arch_outline(width, height, pointed, steps, spring), at, heading, depth, material)

    def wall_grid(self, name, a, b, z0, z1, columns, rows, fill=(0.6, 0.6), depth=0.08, material='geo_glass_clear', arched=False):
        """Windows in a regular grid on the wall that runs from a to b; they look to the right hand of that way (an outline's
        walls taken anticlockwise look outwards). fill: the share of each cell that is window, along and up."""
        dx, dy = b[0] - a[0], b[1] - a[1]
        length = math.hypot(dx, dy)
        ux, uy = dx / length, dy / length
        heading = math.degrees(math.atan2(-uy, ux))
        cw, ch, parts = length / columns, (z1 - z0) / rows, []
        for c in range(columns):
            for r in range(rows):
                s, w, h = (c + 0.5) * cw, cw * fill[0], ch * fill[1]
                at = (a[0] + ux * s, a[1] + uy * s, z0 + r * ch + (ch - h) / 2.0)
                # panel runs the other way along the wall for a face seen from outside; a window is symmetrical
                if arched:
                    parts.append(self.arch(name, at, heading + 180.0, w, h, depth, material, pointed=arched == 'pointed', steps=4))
                else:
                    parts.append(self.panel(name, [(-w / 2, 0), (w / 2, 0), (w / 2, h), (-w / 2, h)], at, heading + 180.0, depth, material))
        return self.join(name, parts)

    def band(self, name, outline, z0, z1, out, material):
        """A belt round an outline, standing out by `out` (a cornice, a floor slab)."""
        return self.prism(name, outline, z0, z1, -out, material)

    @staticmethod
    def circle(x, y, r, sides=24, z=None, ry=None, turn=0.0):
        """Points on a circle or an ellipse, anticlockwise."""
        pts = [(x + r * math.cos(turn + 2 * math.pi * i / sides), y + (ry or r) * math.sin(turn + 2 * math.pi * i / sides)) for i in range(sides)]
        return pts if z is None else [(px, py, z) for px, py in pts]

    def floors(self, name, ring_at, z0, z1, step, thick, out, material):
        """Belts round a tower at every floor. ring_at(z) gives its outline [(x, y), ...] at that height."""
        parts, z = [], z0
        while not parts or z + thick <= z1 + 1e-6:
            rings = []
            for zz, o in ((z, 0.0), (z, out), (z + thick, out), (z + thick, 0.0)):
                r = ring_at(zz)
                cx, cy = sum(q[0] for q in r) / len(r), sum(q[1] for q in r) / len(r)
                ring = []
                for x, y in r:
                    d = max(1e-6, math.hypot(x - cx, y - cy))
                    ring.append((x + (x - cx) / d * o, y + (y - cy) / d * o, zz))
                rings.append(ring)
            parts.append(self.loft(name, rings, material, cap0=False, cap1=False))
            z += step
        return self.join(name, parts)

    def wall_windows(self, name, outline, z0, z1, bay, floor, fill=(0.55, 0.55), material='geo_glass_clear', arched=False, shortest=3.0, depth=0.07):
        """A regular grid of windows on every wall of an outline (anticlockwise or not) that is at least `shortest` long."""
        pts = [tuple(p[:2]) for p in outline]
        if pts[0] == pts[-1]:
            pts = pts[:-1]
        area = sum(pts[i][0] * pts[(i + 1) % len(pts)][1] - pts[(i + 1) % len(pts)][0] * pts[i][1] for i in range(len(pts)))
        if area < 0:
            pts = pts[::-1]
        parts, rows = [], max(1, int(round((z1 - z0) / floor)))
        for i in range(len(pts)):
            a, b = pts[i], pts[(i + 1) % len(pts)]
            length = math.hypot(b[0] - a[0], b[1] - a[1])
            if length >= shortest:
                parts.append(self.wall_grid(name, a, b, z0, z1, max(1, int(round(length / bay))), rows, fill, depth, material, arched))
        return self.join(name, parts)

    # ---------- statues ----------

    def hulls(self, name, bodies, material, sides=8):
        """Rounded bodies, each the skin stretched over a few balls [(x, y, z, radius), ...]: two balls make a limb,
        four a chest, a ring of them a skirt. They are left as they are, one inside the other: a far detail level."""
        bm = bmesh.new()
        for balls in bodies:
            verts = []
            for x, y, z, r in balls:
                got = bmesh.ops.create_uvsphere(bm, u_segments=sides, v_segments=max(3, sides // 2), radius=r)['verts']
                bmesh.ops.translate(bm, verts=got, vec=(x, y, z))
                verts += got
            ret = bmesh.ops.convex_hull(bm, input=verts)
            drop = {g for k in ('geom_interior', 'geom_unused') for g in ret[k] if isinstance(g, bmesh.types.BMVert)}
            bmesh.ops.delete(bm, geom=list(drop), context='VERTS')
        ob = self._object(name, bm, material)
        for p in ob.data.polygons:
            p.use_smooth = True
        return ob

    def statue(self, name, bodies, material, grain, triangles, soften=4):
        """The same bodies melted into one skin, as if cast: `grain` is the finest detail kept, in metres."""
        ob = self.hulls(name, bodies, material, 14)
        bpy.ops.object.select_all(action='DESELECT')
        ob.select_set(True)
        bpy.context.view_layer.objects.active = ob

        def change(kind, **values):
            m = ob.modifiers.new(kind, kind)
            for k, v in values.items():
                setattr(m, k, v)
            bpy.ops.object.modifier_apply(modifier=m.name)
        change('REMESH', mode='VOXEL', voxel_size=grain, use_smooth_shade=True)
        change('SMOOTH', factor=0.5, iterations=soften)
        ob.data.calc_loop_triangles()
        change('DECIMATE', ratio=min(1.0, triangles / max(1, len(ob.data.loop_triangles))))
        ob.data.materials.clear()
        ob.data.materials.append(self.material(material))
        for p in ob.data.polygons:
            p.use_smooth, p.material_index = True, 0
        return ob

    @staticmethod
    def placed(bodies, at=(0.0, 0.0, 0.0), scale=1.0, heading=0.0):
        """Bodies made round the origin, facing +y, moved to their place; heading turns them clockwise from above."""
        a = math.radians(heading)
        c, s = math.cos(a), math.sin(a)
        return [[(at[0] + (x * c + y * s) * scale, at[1] + (y * c - x * s) * scale, at[2] + z * scale, r * scale) for x, y, z, r in b] for b in bodies]

    @staticmethod
    def person(right=None, left=None, feet=None, skirt=None, coat=None, cap=False, hair=False, slim=1.0):
        """A standing figure one unit tall, facing +y, its own right hand at +x. right, left: (elbow, hand); feet:
        (right knee, right foot, left knee, left foot); skirt: (z of the hem, its radius); coat: the same, worn open
        below the waist over the legs. No face is modelled, only the shape of a head."""
        w = slim
        re, rh = right or ((0.185, -0.01, 0.65), (0.19, 0.06, 0.50))
        le, lh = left or ((-0.185, -0.01, 0.65), (-0.19, 0.06, 0.50))
        rk, rf, lk, lf = feet or ((0.06, 0.02, 0.27), (0.065, 0.0, 0.04), (-0.06, 0.02, 0.27), (-0.065, 0.0, 0.04))
        b = [[(0, 0.005, 0.945, 0.054), (0, 0.022, 0.90, 0.043), (0, -0.015, 0.935, 0.05)], [(0, 0, 0.88, 0.034), (0, 0, 0.82, 0.042)], [(0, 0.06, 0.918, 0.012), (0, 0.045, 0.94, 0.012)],
             [(0.105 * w, 0, 0.795, 0.048), (-0.105 * w, 0, 0.795, 0.048), (0.06 * w, 0.02, 0.71, 0.068), (-0.06 * w, 0.02, 0.71, 0.068)],
             [(0.06 * w, 0.015, 0.71, 0.066), (-0.06 * w, 0.015, 0.71, 0.066), (0.045 * w, 0, 0.60, 0.06), (-0.045 * w, 0, 0.60, 0.06)],
             [(0.045 * w, 0, 0.60, 0.06), (-0.045 * w, 0, 0.60, 0.06), (0.06 * w, -0.005, 0.51, 0.066), (-0.06 * w, -0.005, 0.51, 0.066)]]
        for s, e, h in (((0.14 * w, 0, 0.79), re, rh), ((-0.14 * w, 0, 0.79), le, lh)):
            b += [[(*s, 0.044), (*e, 0.034)], [(*e, 0.034), (*h, 0.024)], [(*h, 0.026), tuple(h[i] + (h[i] - e[i]) * 0.22 for i in range(3)) + (0.017,)]]
        for s, k, f in (((0.058, 0, 0.50), rk, rf), ((-0.058, 0, 0.50), lk, lf)):
            b += [[(*s, 0.066), (*k, 0.046)], [(*k, 0.046), (*f, 0.032)], [(f[0], f[1] - 0.015, f[2] - 0.01, 0.028), (f[0] * 1.15, f[1] + 0.09, f[2] - 0.018, 0.02)]]
        for hem in (skirt, coat):
            if hem:
                z, r = hem
                b.append([(0.04 * w, 0, 0.60, 0.065), (-0.04 * w, 0, 0.60, 0.065)] + [(math.cos(t * math.pi / 4) * r, math.sin(t * math.pi / 4) * r * 0.8, z, 0.018) for t in range(8)])
        if cap:
            b += [[(0.02, -0.005, 0.985, 0.048), (-0.02, -0.005, 0.985, 0.048)], [(0.025, 0.055, 0.968, 0.012), (-0.025, 0.055, 0.968, 0.012), (0, 0.085, 0.962, 0.008)]]
        if hair:
            b += [[(0, -0.015, 0.95, 0.062), (0.045, -0.02, 0.885, 0.026), (-0.045, -0.02, 0.885, 0.026)]]
        return b

    def copy_lods(self, n, low, box=None, collider=None):
        """For a small model: LOD1 from `low` (a list of parts), LOD2 its box, COL as LOD1 unless given."""
        self.join(n + '_LOD1', low)
        ob = bpy.data.objects[n + '_LOD1']
        self.bounds_box(n + '_LOD2', ob, box or 'geo_lm_white')
        if collider:
            self.join(n + '_COL', collider)
        else:
            me = ob.data.copy()
            c = bpy.data.objects.new(n + '_COL', me)
            bpy.context.scene.collection.objects.link(c)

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


def preview(n, path, views):
    """Draws the model in its palette colours, to be compared with photographs: <path>_<k>.png for each view
    'heading,distance,height,look height[,LOD]' (heading: where the camera stands, degrees clockwise from the front)."""
    import os
    import re
    from mathutils import Vector
    root = os.path.dirname(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))))
    with open(os.path.join(root, 'Assets', '_Project', 'Editor', 'Geo', 'GeoMesh.cs'), encoding='utf-8') as f:
        colours = {m[0]: [int(v) / 255.0 for v in m[1:]] for m in re.findall(r'\("(\w+)", new Color32\((\d+), (\d+), (\d+), 255\)\)', f.read())}
    for m in bpy.data.materials:
        name = m.name[4:] if m.name.startswith('geo_') else m.name
        if m.name.startswith('geo_') and name not in colours:
            raise SystemExit('no palette colour ' + name)
        c = [v ** 2.2 for v in colours.get(name, (0.5, 0.5, 0.5))]
        m.use_nodes = True
        b = next(x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED')
        b.inputs['Base Color'].default_value = (*c, 1)
        b.inputs['Roughness'].default_value = 0.12 if name.startswith('glass') else 0.35 if 'gold' in name or 'steel' in name else 0.8
        b.inputs['Metallic'].default_value = 0.6 if 'gold' in name or 'steel' in name else 0.0
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.samples, sc.cycles.use_denoising = 24, True
    sc.render.resolution_x, sc.render.resolution_y = 960, 640
    sc.view_settings.view_transform = 'Standard'
    world = bpy.data.worlds.new('w')
    sc.world = world
    world.use_nodes = True
    world.node_tree.nodes['Background'].inputs[0].default_value = (0.42, 0.6, 0.9, 1)
    world.node_tree.nodes['Background'].inputs[1].default_value = 0.75
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN'))
    sun.data.energy, sun.rotation_euler = 3.2, (math.radians(42), 0, math.radians(215))
    sc.collection.objects.link(sun)
    bpy.ops.mesh.primitive_plane_add(size=3000)
    ground = bpy.context.object
    gm = bpy.data.materials.new('ground_preview')
    gm.use_nodes = True
    next(x for x in gm.node_tree.nodes if x.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (0.25, 0.23, 0.19, 1)
    ground.data.materials.append(gm)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
    cam.data.clip_end = 5000
    cam.data.angle = math.radians(50)
    sc.collection.objects.link(cam)
    sc.camera = cam
    for k, v in enumerate(views):
        part = v.split(',')
        h, dist, z, look = [float(t) for t in part[:4]]
        lod = part[4] if len(part) > 4 else 'LOD0'
        for s in ('LOD0', 'LOD1', 'LOD2', 'COL'):
            bpy.data.objects[n + '_' + s].hide_render = s != lod
        a = math.radians(h)                                 # the meshes have been turned half round: the front is -y now
        cam.location = (-math.sin(a) * dist, -math.cos(a) * dist, z)
        cam.rotation_euler = (Vector((0, 0, look)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = '%s_%d.png' % (path, k)
        bpy.ops.render.render(write_still=True)
    for ob in (sun, ground, cam):
        bpy.data.objects.remove(ob, do_unlink=True)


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
    if len(args) > 2:
        preview(n, args[2], args[3:])
    bpy.ops.object.select_all(action='DESELECT')
    for w in wanted:
        bpy.data.objects[w].select_set(True)
    bpy.ops.export_scene.fbx(filepath=args[1], use_selection=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y',
                             bake_space_transform=True, mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False)
    print('LANDMARK ' + json.dumps(stats, sort_keys=True))


main()
