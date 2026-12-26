"""Builds one car from its spec: blender -b -P car.py -- <id> [out dir] [views]"""
import sys, os, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
import kit, wheels, importlib
from render import render

def body_net(c):
    """Control net. Each station runs from the floor centre round the side to the roof centre."""
    ys = c['stations']; net = []
    f = {k: curve(v) for k, v in c['curves'].items()}
    for y in ys:
        g = lambda k: float(f[k](y))
        w, zs, zb, wb = g('width'), g('crown'), g('belt_z'), g('belt_x')
        zr, wr, zf = g('roof'), g('roof_x'), g('floor')
        zw, zm = g('waist'), g('tuck')
        pts = [(0, zf), (w * 0.45, zf), (w * 0.84, zf), (w - zm - 0.02, zf + 0.015), (w - zm * 0.55, zf + 0.09), (w - 0.012, zw - 0.09), (w, zw), (w - 0.012, zw + (zs - zw) * 0.55),
               (w - 0.055, zs - 0.02), (w - 0.15, zs), (w - 0.27, zs * 0.55 + zb * 0.45), (wb, zb), (wb * 0.72 + wr * 0.28, zb * 0.62 + zr * 0.38), (wr + 0.03, zr - 0.045 * g('arch')), (wr * 0.55, zr - 0.006), (0, zr)]
        net.append([(x, y, z) for x, z in pts])
    net = np.array(net)
    # Nose and tail: close to a soft edge.
    for end, mid in ((0, c['nose_z']), (-1, c['tail_z'])):
        for i, k in ((0, 0.0), (1, 0.6), (2, 0.93)):
            q = i if end == 0 else -1 - i
            net[q][:, 2] = mid + (net[q][:, 2] - mid) * k
    # Plan view: corners swept back.
    for row in net:
        for p in row:
            k = float(curve(c['sweep'])(p[1])); p[1] -= k * (abs(p[0]) / 1.0) ** 2.4
    return net

def build(cid):
    c = importlib.import_module(cid).SPEC
    standard_materials(c['paint']); mat('TyreText', (0.05, 0.05, 0.05), 0, 0.7)
    net = body_net(c); nu, nv = c.get('grid', (170, 96))
    S = loft(net, nu, nv); ref = Reference(loft(net, 420, 240))
    body = grid_mesh(S, 'Paint')
    # Outwards normals.
    if sum(f.normal.dot(f.calc_center_median() - Vector((0, 0, 0.5))) for f in body.bm.faces) < 0:
        bmesh.ops.reverse_faces(body.bm, faces=body.bm.faces); body.bm.normal_update()
    n = ref.normal(Vector((0, 0, 1.2)))[0]
    if n.z < 0: ref.N = -ref.N
    return importlib.import_module(cid).dress(c, body, ref, S)

def bake_ao(obs):
    """Occlusion per corner, in the vertex colour. The car sits on the ground while it is baked."""
    s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = 32
    try:
        pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'CUDA'; pr.get_devices()
        for d in pr.devices: d.use = d.type == 'CUDA'
        s.cycles.device = 'GPU'
    except Exception as e: print('CPU bake', e)
    if not s.world: s.world = bpy.data.worlds.new('w')
    s.world.light_settings.distance = 0.6
    s.render.bake.target = 'VERTEX_COLORS'
    glass = [o for o in obs if o.name in ('Glass',)]
    for o in glass: o.hide_render = True
    seen = set()
    for o in obs:
        if o.data.name in seen: continue
        seen.add(o.data.name)
        a = o.data.color_attributes.new('AO', 'BYTE_COLOR', 'CORNER'); o.data.color_attributes.active_color = a; o.data.color_attributes.render_color_index = 0
        if o in glass:
            for q in a.data: q.color = (1, 1, 1, 1)
            continue
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
        bpy.ops.object.bake(type='AO')
    for o in glass: o.hide_render = False

def export(cid, obs, path):
    """One FBX per car, with LODs 0 to 3. Faces the same way as the scene: Unity's importer turns it."""
    root = bpy.data.objects.new(cid, None); bpy.context.collection.objects.link(root)
    names = {o.name: o for o in obs if not o.name.endswith('_L')}
    for o in bpy.data.objects:
        if o.name.endswith('_L'): bpy.data.objects.remove(o)
    ratios = {'Body': (1, .45, .16, .05), 'Interior': (.55, .22, .08, 0), 'Trim': (.6, .26, .12, .04), 'Fittings': (1, .3, .08, 0), 'Liner': (1, .4, .2, 0), 'Lights': (1, .5, .2, .1),
              'Glass': (1, .5, .2, .08), 'Dark': (1, .5, .25, .1), 'SteeringWheel': (1, .3, 0, 0), 'Wheel_front': (.64, .3, .12, .04), 'Wheel_rear': (.64, .3, .12, .04), 'Caliper_front': (1, .4, 0, 0), 'Caliper_rear': (1, .4, 0, 0)}
    ratios.update(importlib.import_module(cid).SPEC.get('ratios', {}))
    total = [0, 0, 0, 0]; out = []
    for n, o in names.items():
        for lod, r in enumerate(ratios[n]):
            if not r: continue
            q = bpy.data.objects.new(f'{n}_LOD{lod}', o.data.copy()); bpy.context.collection.objects.link(q); q.matrix_world = o.matrix_world.copy(); q.parent = root
            bpy.context.view_layer.objects.active = q
            if r < 1:
                m = q.modifiers.new('d', 'DECIMATE'); m.ratio = r; m.use_symmetry = n in ('Body',); m.symmetry_axis = 'X'
                bpy.ops.object.select_all(action='DESELECT'); q.select_set(True); bpy.ops.object.modifier_apply(modifier='d')
            t = sum(len(p.vertices) - 2 for p in q.data.polygons); total[lod] += t * (2 if 'Wheel_' in n or 'Caliper' in n else 1); out.append(q)
    bpy.ops.object.select_all(action='DESELECT'); root.select_set(True)
    for q in out: q.select_set(True)
    root.rotation_euler = (0, 0, math.pi); bpy.context.view_layer.update()
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH', 'EMPTY'}, axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True,
                             mesh_smooth_type='OFF', use_tspace=False, colors_type='LINEAR', use_custom_props=False, add_leaf_bones=False, bake_anim=False)
    print('LOD TRIANGLES', total)

if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]
    cid, out = a[0], os.path.abspath(a[1] if len(a) > 1 else 'Temp_ref')
    bpy.ops.wm.read_factory_settings(use_empty=True)
    obs = build(cid)
    tot = 0
    for o in obs:
        t = sum(len(p.vertices) - 2 for p in o.data.polygons); tot += t; print(f'{o.name:20s} {t}')
    print('TOTAL', tot)
    keep = set(bpy.data.objects)
    if len(a) > 2 and a[2] != '-':
        render(f'{out}/{cid}', a[2].split(','))
        for o in list(bpy.data.objects):
            if o not in keep: bpy.data.objects.remove(o)
    if len(a) > 3: bake_ao(obs); export(cid, obs, os.path.abspath(a[3]))
