"""Simulates a burning seat of fire and renders its frames (the smoke is made by render_smoke.py).

    blender -b --factory-startup -P simulate_fire.py -- flame <work folder> [resolution] [frames]

The frames (PNG with alpha, side view) are packed into the game's flipbooks by pack_flipbooks.py. Our own work: no photographs.
"""
import math
import os
import sys

import bpy

kind, out = sys.argv[sys.argv.index('--') + 1:][:2]             # kind is always flame
rest = sys.argv[sys.argv.index('--') + 3:]
RES = int(rest[0]) if rest else 96
COUNT = int(rest[1]) if len(rest) > 1 else 80
WARM = 50                # frames before the first picture: the fire must be burning
os.makedirs(out, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
sc.frame_start, sc.frame_end = 1, WARM + COUNT
sc.render.fps = 30

W, H = 3.0, 3.6
tex = bpy.data.textures.new('patches', 'CLOUDS')
tex.noise_scale = 0.45


def emitter(x, y, z, r, flat, fuel, seed):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=r, location=(x, y, z))
    o = bpy.context.object
    o.scale = (1, 1, flat)
    f = o.modifiers.new('fluid', 'FLUID')
    f.fluid_type = 'FLOW'
    s = f.flow_settings
    s.flow_behavior = 'INFLOW'
    s.flow_type = 'FIRE'
    s.fuel_amount = fuel
    s.temperature = 1.0
    s.density = 0.6
    s.surface_distance = 0.6
    s.use_texture = True
    s.noise_texture = tex
    s.texture_size = 0.8
    s.texture_offset = seed
    s.keyframe_insert('texture_offset', frame=1)
    s.texture_offset = seed + 14.0
    s.keyframe_insert('texture_offset', frame=WARM + COUNT)
    o.hide_render = True
    return o


for k, (x, y, r, fuel) in enumerate([(0, 0, 0.42, 1.25), (0.5, 0.15, 0.27, 1.0), (-0.48, -0.1, 0.3, 1.05), (0.1, -0.45, 0.25, 0.9), (-0.15, 0.48, 0.25, 0.9)]):
    emitter(x, y, 0.12, r, 0.35, fuel, k * 3.7)

# the volume comes last: Blender starts to solve as soon as there is one
bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, H / 2))
dom = bpy.context.object
dom.scale = (W, W, H)
bpy.ops.object.transform_apply(scale=True)
m = dom.modifiers.new('fluid', 'FLUID')
m.fluid_type = 'DOMAIN'
d = m.domain_settings
d.domain_type = 'GAS'
d.resolution_max = RES
d.use_adaptive_domain = False
d.cache_directory = os.path.join(out, 'cache')
d.cache_type = 'ALL'
d.cache_frame_start, d.cache_frame_end = 1, WARM + COUNT
d.use_noise = True
d.noise_scale = 2
d.noise_strength = 1.2
d.vorticity = 0.35
d.alpha = 0.6           # buoyancy of the density
d.beta = 3.2            # buoyancy of the heat
d.burning_rate = 0.18
d.flame_smoke = 0.6
d.flame_vorticity = 0.9
d.flame_ignition, d.flame_max_temp = 1.4, 2.6
for side in ('front', 'back', 'left', 'right', 'top', 'bottom'):
    setattr(d, 'use_collision_border_' + side, side == 'bottom')

# how the gas looks
mat = bpy.data.materials.new('gas')
mat.use_nodes = True
n, l = mat.node_tree.nodes, mat.node_tree.links
n.clear()
o = n.new('ShaderNodeOutputMaterial')
v = n.new('ShaderNodeVolumePrincipled')
l.new(v.outputs['Volume'], o.inputs['Volume'])
a = n.new('ShaderNodeAttribute')
a.attribute_name = 'flame'
ramp = n.new('ShaderNodeValToRGB')                       # thin flame is deep red, thick flame yellow to near white
e = ramp.color_ramp.elements
e[0].position, e[0].color = 0.06, (0, 0, 0, 1)
e[1].position, e[1].color = 1.0, (1.0, 0.62, 0.22, 1)
for p, c in ((0.2, (0.35, 0.035, 0.004, 1)), (0.45, (0.95, 0.17, 0.018, 1)), (0.7, (1.0, 0.36, 0.06, 1))):
    x = e.new(p)
    x.color = c
s = n.new('ShaderNodeMath')
s.operation = 'MULTIPLY'
s.inputs[1].default_value = 3.2
l.new(a.outputs['Fac'], ramp.inputs['Fac'])
l.new(a.outputs['Fac'], s.inputs[0])
l.new(ramp.outputs['Color'], v.inputs['Emission Color'])
l.new(s.outputs['Value'], v.inputs['Emission Strength'])
v.inputs['Density'].default_value = 0.35
v.inputs['Color'].default_value = (0.05, 0.045, 0.04, 1)
dom.data.materials.append(mat)

w = bpy.data.worlds.new('w')
sc.world = w
w.use_nodes = True
g = 0.0
w.node_tree.nodes['Background'].inputs[0].default_value = (g, g, g, 1)

cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
cam.data.type = 'ORTHO'
cam.data.ortho_scale = H
cam.location = (0, -12, H / 2)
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
sc.cycles.samples = 48
sc.cycles.use_denoising = True
sc.cycles.volume_bounces = 0
sc.cycles.volume_step_rate = 1.5
sc.render.film_transparent = True
sc.render.resolution_x = 256
sc.render.resolution_y = 256
sc.render.image_settings.file_format = 'OPEN_EXR'
sc.render.image_settings.color_mode = 'RGBA'
sc.render.image_settings.color_depth = '16'

bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, kind + '.blend'))
with bpy.context.temp_override(object=dom, active_object=dom):
    bpy.ops.fluid.bake_all()
print('BAKED', flush=True)
for i in range(COUNT):
    sc.frame_set(WARM + 1 + i)
    sc.render.filepath = os.path.join(out, 'f%03d.exr' % i)
    bpy.ops.render.render(write_still=True)
print('RENDERED', COUNT, flush=True)
