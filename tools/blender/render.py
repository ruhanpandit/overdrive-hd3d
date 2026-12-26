"""Studio renders of what is in the scene, for judging a model. render(prefix, views)"""
import bpy, math
from mathutils import Vector
VIEWS = {
    'f34': ((4.6, 5.6, 1.5), (0, 0.1, 0.5), 50), 'r34': ((4.4, -5.8, 1.7), (0, -0.1, 0.5), 50), 'side': ((8.5, 0, 0.9), (0, 0, 0.55), 58),
    'front': ((0, 8, 0.9), (0, 0, 0.55), 70), 'rear': ((0, -8, 1.0), (0, 0, 0.55), 70), 'top': ((0.01, 0, 9), (0, 0, 0), 60),
    'nose': ((1.7, 3.7, 0.85), (0.55, 2.0, 0.5), 50), 'tail': ((1.7, -3.9, 1.0), (0.5, -2.2, 0.6), 50), 'wheel': ((2.6, 1.9, 0.6), (1.0, 1.3, 0.38), 60),
    'plate': ((0.5, -3.3, 0.7), (0, -2.3, 0.55), 50), 'glass': ((2.2, 1.9, 1.35), (0.4, 0.5, 0.85), 50),
    'fender': ((2.0, 3.0, 2.0), (0.7, 1.5, 0.7), 60), 'hi': ((3.2, -4.6, 3.0), (0, -0.8, 0.8), 45),
    'cockpit': ((-0.36, -0.30, 0.97), (-0.25, 1.0, 0.78), 18),
}
def render(prefix, views, res=(1000, 560), samples=32):
    s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = samples; s.cycles.use_denoising = True
    try:
        pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'CUDA'; pr.get_devices()
        for d in pr.devices: d.use = d.type == 'CUDA'
        s.cycles.device = 'GPU'
    except Exception as e: print('CPU render', e)
    s.render.resolution_x, s.render.resolution_y = res; s.view_settings.view_transform = 'AgX'
    w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (0.05, 0.055, 0.06, 1)
    def area(at, to, size, power):
        l = bpy.data.lights.new('a', 'AREA'); l.shape = 'RECTANGLE'; l.size, l.size_y = size; l.energy = power
        o = bpy.data.objects.new('a', l); o.location = at; o.rotation_euler = (Vector(to) - Vector(at)).to_track_quat('-Z', 'Y').to_euler(); bpy.context.collection.objects.link(o)
    area((0, 0, 5), (0, 0, 0), (2.2, 7), 420); area((6, 2, 2.6), (0, 0, .5), (5, 1.2), 200); area((-6, -2, 2.6), (0, 0, .5), (5, 1.2), 200)
    area((0, 8, 3), (0, 0, .5), (4, 1), 160); area((0, -8, 3), (0, 0, .5), (4, 1), 160)
    me = bpy.data.meshes.new('floor'); me.from_pydata([(-30, -30, 0), (30, -30, 0), (30, 30, 0), (-30, 30, 0)], [], [(0, 1, 2, 3)])
    m = bpy.data.materials.new('floor'); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (.12, .12, .12, 1); b.inputs['Roughness'].default_value = .45
    me.materials.append(m); f = bpy.data.objects.new('floor', me); bpy.context.collection.objects.link(f)
    cam = bpy.data.cameras.new('c'); co = bpy.data.objects.new('c', cam); bpy.context.collection.objects.link(co); s.camera = co; cam.clip_start = 0.02
    for v in views:
        at, to, lens = VIEWS[v] if isinstance(v, str) else v[1:]
        name = v if isinstance(v, str) else v[0]
        co.location = at; co.rotation_euler = (Vector(to) - Vector(at)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = lens
        s.render.filepath = f'{prefix}_{name}.png'; bpy.ops.render.render(write_still=True)
