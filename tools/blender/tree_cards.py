"""A big tree as wood plus leaf cards. The cards are pictures of the tree's own twigs. blender -b -P tree_cards.py -- <src> <out> <id> <cards> <card metres>
Writes <out>/<id>/<id>.fbx with <id>_LOD0..2 (materials <id>_wood, <id>_cards) and <id>_cards_BC.png."""
import bpy, bmesh, sys, os, math, json, random
import numpy as np
from mathutils import Vector, Matrix
a = sys.argv[sys.argv.index('--') + 1:]; src, out, tid, cards, size = a[0], a[1], a[2], int(a[3]), float(a[4]); rng = random.Random(3)
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=f'{src}/{tid}/{tid}.gltf')
o = max((o for o in bpy.context.scene.objects if o.type == 'MESH'), key=lambda o: len(o.data.polygons)); mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
for q in list(bpy.context.scene.objects):
    if q != o: bpy.data.objects.remove(q)
bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
me = o.data; n = len(me.polygons); mi = np.zeros(n, np.int32); me.polygons.foreach_get('material_index', mi); names = [s.material.name for s in o.material_slots]; print('MATERIALS', names, np.bincount(mi))
leaf = [i for i, x in enumerate(names) if any(w in x.lower() for w in ('leaf', 'leaves', 'flower', 'twig'))] or [int(np.argmax(np.bincount(mi)))]
c = np.zeros(n * 3, np.float32); me.polygons.foreach_get('center', c); c = c.reshape(-1, 3); L = c[np.isin(mi, leaf)]; mid = Vector(np.median(L, 0)); lo, hi = L.min(0), L.max(0); print('CROWN', lo, hi, len(L))
# ---- four pictures of twigs, seen from outside
s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = 24; s.render.film_transparent = True; s.render.resolution_x = s.render.resolution_y = 1024; s.view_settings.view_transform = 'Standard'; s.cycles.use_denoising = False
try:
    pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'CUDA'; pr.get_devices()
    for d in pr.devices: d.use = d.type == 'CUDA'
    s.cycles.device = 'GPU'
except Exception as e: print(e)
for sl in o.material_slots:  # colour only, no light
    t = sl.material.node_tree; b = next(x for x in t.nodes if x.type == 'BSDF_PRINCIPLED'); e = t.nodes.new('ShaderNodeEmission'); mix = t.nodes.new('ShaderNodeMixShader'); clear = t.nodes.new('ShaderNodeBsdfTransparent')
    for sock, to in (('Base Color', e.inputs[0]), ('Alpha', mix.inputs[0])):
        if b.inputs[sock].is_linked: t.links.new(b.inputs[sock].links[0].from_socket, to)
        else: to.default_value = b.inputs[sock].default_value
    t.links.new(clear.outputs[0], mix.inputs[1]); t.links.new(e.outputs[0], mix.inputs[2]); t.links.new(mix.outputs[0], next(x for x in t.nodes if x.type == 'OUTPUT_MATERIAL').inputs[0])
w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (1, 1, 1, 1)
cam = bpy.data.cameras.new('c'); co = bpy.data.objects.new('c', cam); bpy.context.collection.objects.link(co); s.camera = co; cam.type = 'ORTHO'; cam.ortho_scale = size * 1.02; sheet = np.zeros((2048, 2048, 4), np.float32)
far = L[np.linalg.norm((L - np.array(mid)) / (hi - lo + .01), axis=1) > .36]
for k in range(4):
    p = Vector(far[rng.randrange(len(far))]); d = (p - mid).normalized(); p -= d * size * .25; co.location = p + d * size; co.rotation_euler = d.to_track_quat('Z', 'Y').to_euler(); cam.clip_start = size * .5; cam.clip_end = size * 1.45
    s.render.filepath = os.path.abspath(f'Temp_ref/card{k}.png'); bpy.ops.render.render(write_still=True); im = bpy.data.images.load(s.render.filepath); px = np.zeros(1024 * 1024 * 4, np.float32); im.pixels.foreach_get(px); px = px.reshape(1024, 1024, 4)
    y, x = np.mgrid[0:1024, 0:1024] / 511.5 - 1; edge = np.hypot(x, y) + .12 * np.sin(np.arctan2(y, x) * 7 + k) + .05 * np.sin(np.arctan2(y, x) * 17); px[..., 3] *= np.clip((1.0 - edge) * 9, 0, 1)
    px[..., 3] *= np.clip((px[..., :3].max(2) - .035) * 22, 0, 1)  # the leaf texture is black where it is clear
    A = px[..., 3:]; mean = (px[..., :3] * A).sum((0, 1)) / (A.sum() + 1e-6); px[..., :3] = np.where(A > .3, px[..., :3], mean); sheet[(k // 2) * 1024:(k // 2 + 1) * 1024, (k % 2) * 1024:(k % 2 + 1) * 1024] = px
os.makedirs(f'{out}/{tid}', exist_ok=True); im = bpy.data.images.new('sheet', 2048, 2048, alpha=True); im.pixels.foreach_set(sheet.ravel()); im.filepath_raw = os.path.abspath(f'{out}/{tid}/{tid}_cards_BC.png'); im.file_format = 'PNG'; im.save(); print('COVER', sheet[..., 3].mean())
# ---- wood
bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index in leaf or (any('trunk' in x for x in names) and 'trunk' not in names[f.material_index])], context='FACES'); wood = bpy.data.meshes.new('wood'); bm.to_mesh(wood); bm.free(); m1 = bpy.data.materials.new(tid + '_wood'); m2 = bpy.data.materials.new(tid + '_cards'); wood.materials.clear(); wood.materials.append(m1)
wood.polygons.foreach_set('material_index', np.zeros(len(wood.polygons), np.int32)); bpy.data.objects.remove(o); made = []; info = []
pick = L[np.random.default_rng(4).choice(len(L), cards, replace=False)]
for lod, (tw, share) in enumerate(((9000, 1), (2600, .45), (600, .16))):
    q = bpy.data.objects.new(f'{tid}_LOD{lod}', wood.copy()); bpy.context.collection.objects.link(q); t = sum(len(p.vertices) - 2 for p in q.data.polygons); bpy.ops.object.select_all(action='DESELECT'); q.select_set(True); bpy.context.view_layer.objects.active = q
    if t > tw: m = q.modifiers.new('d', 'DECIMATE'); m.ratio = tw / t; bpy.ops.object.modifier_apply(modifier='d')
    N = int(cards * share); scale = size * share ** -.36; V, F, U, NN = [], [], [], []; r2 = random.Random(8)
    for p in pick[:N]:
        p = Vector(p); d = (p - mid); d.z *= 1.3; d.normalize(); face = (d + Vector((r2.uniform(-1, 1), r2.uniform(-1, 1), r2.uniform(-.6, .9))) * .75).normalized(); r = face.cross(Vector((0, 0, 1))); r = r.normalized() if r.length > .05 else Vector((1, 0, 0)); u = r.cross(face); ang = r2.uniform(-.7, .7); r, u = r * math.cos(ang) + u * math.sin(ang), u * math.cos(ang) - r * math.sin(ang)
        h = scale * r2.uniform(.38, .6); k = r2.randrange(4); b = len(V); V += [p - r * h - u * h, p + r * h - u * h, p + r * h + u * h, p - r * h + u * h]; F.append((b, b + 1, b + 2, b + 3)); x, y = (k % 2) / 2, (k // 2) / 2; U += [(x + .004, y + .004), (x + .496, y + .004), (x + .496, y + .496), (x + .004, y + .496)]; nn = (d + face * .25 + Vector((0, 0, .25))).normalized(); NN += [nn] * 4
    cm = bpy.data.meshes.new('cards'); cm.from_pydata(V, [], F); cm.materials.append(m2); uv = cm.uv_layers.new(name=q.data.uv_layers[0].name if q.data.uv_layers else 'UVMap'); uv.data.foreach_set('uv', np.array(U, np.float32).ravel()); cm.normals_split_custom_set([tuple(v) for v in NN])
    co2 = bpy.data.objects.new('cards', cm); bpy.context.collection.objects.link(co2); bpy.ops.object.select_all(action='DESELECT'); co2.select_set(True); q.select_set(True); bpy.context.view_layer.objects.active = q; bpy.ops.object.join(); made.append(q); info.append(sum(len(p.vertices) - 2 for p in q.data.polygons))
bpy.ops.object.select_all(action='DESELECT')
for q in made: q.select_set(True)
bpy.ops.export_scene.fbx(filepath=f'{out}/{tid}/{tid}.fbx', use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True, mesh_smooth_type='OFF', bake_anim=False); print('TREE', info)
# A look at the result.
for q in made[1:]: q.hide_render = True
for m, tex in ((m1, None), (m2, im)):
    m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (.2, .16, .12, 1); b.inputs['Roughness'].default_value = .8
    if tex: t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = tex; m.node_tree.links.new(t.outputs[0], b.inputs['Base Color']); m.node_tree.links.new(t.outputs[1], b.inputs['Alpha'])
sun = bpy.data.lights.new('s', 'SUN'); sun.energy = 3; so = bpy.data.objects.new('s', sun); so.rotation_euler = (.7, .3, 0); bpy.context.collection.objects.link(so); H = hi[2]; cam.type = 'PERSP'; cam.lens = 40; cam.clip_start = .1; cam.clip_end = 500; co.location = (H * 1.6, -H * 1.6, H * .5); co.rotation_euler = (Vector((mid.x, mid.y, H * .5)) - co.location).to_track_quat('-Z', 'Y').to_euler(); s.render.resolution_x, s.render.resolution_y = 900, 700; s.render.filepath = os.path.abspath(f'Temp_ref/tree_{tid}.png'); bpy.ops.render.render(write_still=True)
