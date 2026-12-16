"""Renders an ageing puff of smoke: a billowing volume that churns, grows and frays. Frames for pack_flipbooks.py.

    blender -b --factory-startup -P render_smoke.py -- <work folder> [frames]
"""
import math
import os
import sys

import bpy

a = sys.argv[sys.argv.index('--') + 1:]
out, COUNT = a[0], int(a[1]) if len(a) > 1 else 64
os.makedirs(out, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
sc.frame_start, sc.frame_end = 0, COUNT - 1
bpy.ops.mesh.primitive_cube_add(size=2)
cube = bpy.context.object
mat = bpy.data.materials.new('puff')
mat.use_nodes = True
n, l = mat.node_tree.nodes, mat.node_tree.links
n.clear()


def math_(op, x, y=None, clamp=False):
    m = n.new('ShaderNodeMath')
    m.operation = op
    m.use_clamp = clamp
    for i, v in enumerate((x, y)):
        if v is None:
            continue
        if isinstance(v, (int, float)):
            m.inputs[i].default_value = v
        else:
            l.new(v, m.inputs[i])
    return m.outputs[0]


def by_age(first, last, power=1.0):
    v = n.new('ShaderNodeValue')
    for f in range(0, COUNT, 3):
        v.outputs[0].default_value = first + (last - first) * (f / (COUNT - 1)) ** power
        v.outputs[0].keyframe_insert('default_value', frame=f)
    return v.outputs[0]


def noise(scale, detail, w):
    t = n.new('ShaderNodeTexNoise')
    t.noise_dimensions = '4D'
    t.inputs['Scale'].default_value = scale
    t.inputs['Detail'].default_value = detail
    t.inputs['Roughness'].default_value = 0.58
    l.new(geo.outputs['Object'], t.inputs['Vector'])
    l.new(w, t.inputs['W'])
    return t.outputs['Fac']


geo = n.new('ShaderNodeTexCoord')
length = n.new('ShaderNodeVectorMath')
length.operation = 'LENGTH'
l.new(geo.outputs['Object'], length.inputs[0])
big = noise(1.5, 2.0, by_age(0.0, 0.9))                       # the lumps
fine = noise(4.2, 6.0, by_age(5.0, 6.6))                      # the curls on them
shape = math_('SUBTRACT', by_age(0.56, 0.80, 0.7), length.outputs['Value'])
shape = math_('ADD', shape, math_('MULTIPLY', math_('SUBTRACT', big, 0.5), 1.25))
shape = math_('ADD', shape, math_('MULTIPLY', math_('SUBTRACT', fine, 0.5), by_age(0.75, 1.5)))
edge = math_('MULTIPLY', shape, by_age(7.0, 1.6, 0.6), clamp=True)    # crisp when young, ragged and thin when old
inside = math_('MULTIPLY', math_('SUBTRACT', 0.98, length.outputs['Value']), 6.0, clamp=True)
density = math_('MULTIPLY', math_('MULTIPLY', edge, inside), by_age(22.0, 2.2, 0.6))
v = n.new('ShaderNodeVolumePrincipled')
l.new(density, v.inputs['Density'])
v.inputs['Color'].default_value = (0.78, 0.78, 0.78, 1)
v.inputs['Anisotropy'].default_value = 0.1
o = n.new('ShaderNodeOutputMaterial')
l.new(v.outputs['Volume'], o.inputs['Volume'])
cube.data.materials.append(mat)

sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN'))
sun.data.energy = 4.2
sun.data.angle = 0.1
sun.rotation_euler = (math.radians(35), math.radians(18), 0)
sc.collection.objects.link(sun)
sc.world = bpy.data.worlds.new('w')
sc.world.use_nodes = True
sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0.2, 0.2, 0.2, 1)
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
cam.data.type = 'ORTHO'
cam.data.ortho_scale = 2.0
cam.location = (0, -6, 0)
cam.rotation_euler = (math.radians(90), 0, 0)
sc.collection.objects.link(cam)
sc.camera = cam
sc.render.engine = 'CYCLES'
pref = bpy.context.preferences.addons['cycles'].preferences
pref.compute_device_type = 'CUDA'
pref.get_devices()
for dev in pref.devices:
    dev.use = dev.type == 'CUDA'
sc.cycles.device = 'GPU'
sc.cycles.samples = 64
sc.cycles.use_denoising = True
sc.cycles.volume_bounces = 4
sc.cycles.volume_step_rate = 0.4
sc.cycles.volume_max_steps = 256
sc.render.film_transparent = True
sc.render.resolution_x = sc.render.resolution_y = 256
sc.render.image_settings.file_format = 'OPEN_EXR'
sc.render.image_settings.color_mode = 'RGBA'
for i in range(COUNT):
    sc.frame_set(i)
    sc.render.filepath = os.path.join(out, 'f%03d.exr' % i)
    bpy.ops.render.render(write_still=True)
print('RENDERED', COUNT, flush=True)
