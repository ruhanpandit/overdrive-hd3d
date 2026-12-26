"""Poly Haven plants -> FBX with LODs. Loose leaves are thinned out and the rest enlarged, so the crown keeps its volume. blender -b -P plants.py -- <src> <out> <id:triangles[:one]> ...
one: only the first node is kept."""
import bpy, bmesh, sys, os, json, random, math
from mathutils import Vector
a = sys.argv[sys.argv.index('--') + 1:]; src, out = a[:2]
def tris(me): return sum(len(p.vertices) - 2 for p in me.polygons)
def reduce(me, target, rng):
    """Leaves are the small loose pieces; wood is the big ones."""
    bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table(); seen = bytearray(len(bm.verts)); parts = []
    for v in bm.verts:
        if seen[v.index]: continue
        stack, p = [v], []; seen[v.index] = 1
        while stack:
            q = stack.pop(); p.append(q)
            for e in q.link_edges:
                o = e.other_vert(q)
                if not seen[o.index]: seen[o.index] = 1; stack.append(o)
        parts.append(p)
    total = sum(len(f.verts) - 2 for f in bm.faces); size = lambda p: (max(v.co.x for v in p) - min(v.co.x for v in p)) + (max(v.co.y for v in p) - min(v.co.y for v in p)) + (max(v.co.z for v in p) - min(v.co.z for v in p))
    whole = size(list(bm.verts)); leaves = [p for p in parts if size(p) < whole * 0.12]; count = lambda ps: sum(sum(len(f.verts) - 2 for f in v.link_faces) / 3 for p in ps for v in p); nl = count(leaves)
    if len(leaves) < 60 or nl < total * 0.2: bm.free(); return False
    wood = total - nl; keep = max(0.004, min(1, (target * 0.72) / nl)); drop = []
    k = min(3.2, keep ** -0.5)
    for p in leaves:
        if rng.random() > keep: drop += p; continue
        c = sum((v.co for v in p), Vector()) / len(p)
        for v in p: v.co = c + (v.co - c) * k
    bmesh.ops.delete(bm, geom=drop, context='VERTS'); bm.to_mesh(me); bm.free(); print('   leaves', len(leaves), 'kept', round(keep, 4), 'wood', int(wood)); return True
for spec in a[2:]:
    p = spec.split(':'); i, budget = p[0], int(p[1]); bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=f'{src}/{i}/{i}.gltf'); info = {}; keep = []; rng = random.Random(5)
    obs = sorted([o for o in bpy.context.scene.objects if o.type == 'MESH'], key=lambda o: -tris(o.data))
    if len(p) > 2: obs = obs[:int(p[2])]
    big = max(tris(o.data) for o in obs)
    for o in obs:
        mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw; base = o.name.replace('.', '_'); t0 = tris(o.data); goal = budget * (t0 / big) ** 0.5; got = []
        for lod, r in enumerate((1, .32, .08)):
            q = o.copy(); q.data = o.data.copy(); q.name = f'{base}_LOD{lod}'; bpy.context.collection.objects.link(q); bpy.ops.object.select_all(action='DESELECT'); q.select_set(True); bpy.context.view_layer.objects.active = q
            leafy = tris(q.data) > goal * r and reduce(q.data, goal * r, rng); t = tris(q.data)
            if t > goal * r * 1.05: m = q.modifiers.new('d', 'DECIMATE'); m.ratio = goal * r / t; bpy.ops.object.modifier_apply(modifier='d')
            got.append(tris(q.data)); keep.append(q)
        info[base] = dict(tris=got, size=[round(v, 2) for v in o.dimensions], at=[round(v, 2) for v in o.location], mats=[s.material.name for s in o.material_slots if s.material])
    for o in obs: bpy.data.objects.remove(o)
    bpy.ops.object.select_all(action='DESELECT')
    for q in keep: q.select_set(True)
    os.makedirs(f'{out}/{i}', exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=f'{out}/{i}/{i}.fbx', use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True, mesh_smooth_type='OFF', bake_anim=False)
    json.dump(info, open(f'Temp_ref/props_{i}.json', 'w'), indent=0); print('PLANT', i, t0, {k: v['tris'] for k, v in info.items()})
