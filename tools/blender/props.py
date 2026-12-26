"""Poly Haven gltf -> FBX with LODs. blender -b -P props.py -- <src dir> <out dir> [id ...]
Every top level mesh becomes <node>_LOD0..2. Budgets are for LOD0 of the whole file's largest node."""
import bpy, bmesh, sys, os, json, math
a = sys.argv[sys.argv.index('--') + 1:]; src, out, ids = a[0], a[1], a[2:]
BUDGET = {'modular_factory_facade': 1400, 'modular_urban_apartments_facade': 2200, 'fire_hydrant': 5000, 'modular_chainlink_fence': 2500, 'street_lamp_01': 6000, 'concrete_road_barrier': 2500, 'concrete_road_barrier_02': 2500, 'covered_car': 9000, 'korean_public_payphone_01': 9000}
for i in ids or sorted(os.listdir(src)):
    f = f'{src}/{i}/{i}.gltf'
    if not os.path.exists(f) or i.startswith('tree'): continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=f)
    budget = BUDGET.get(i, 5000); info = {}; keep = []
    for o in [o for o in bpy.context.scene.objects if o.type == 'MESH']:
        mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
        t = sum(len(p.vertices) - 2 for p in o.data.polygons); base = o.name.replace('.', '_'); r0 = min(1, budget / max(t, 1)); tris = []
        for lod, r in enumerate((r0, r0 * 0.3, r0 * 0.08)):
            if lod and t * r < 12: break
            q = o.copy(); q.data = o.data.copy(); q.name = f'{base}_LOD{lod}'; bpy.context.collection.objects.link(q)
            bpy.ops.object.select_all(action='DESELECT'); q.select_set(True); bpy.context.view_layer.objects.active = q
            if base.startswith('wall_'):
                # Flat walls: collapsing edges would cut across the window openings, so only merge coplanar faces.
                if lod > 1: bpy.data.objects.remove(q); break
                b = bmesh.new(); b.from_mesh(q.data); bmesh.ops.remove_doubles(b, verts=b.verts, dist=0.0004)
                bmesh.ops.dissolve_limit(b, angle_limit=math.radians((2, 12)[lod]), use_dissolve_boundaries=False, verts=b.verts, edges=b.edges, delimit={'MATERIAL', 'UV'}); bmesh.ops.triangulate(b, faces=b.faces); b.to_mesh(q.data); b.free()
            elif r < 0.995:
                m = q.modifiers.new('d', 'DECIMATE'); m.ratio = r; bpy.ops.object.modifier_apply(modifier='d')
            tris.append(sum(len(p.vertices) - 2 for p in q.data.polygons)); keep.append(q)
        info[base] = dict(tris=tris, size=[round(v, 2) for v in o.dimensions], at=[round(v, 2) for v in o.location], mats=[s.material.name for s in o.material_slots if s.material])
        bpy.data.objects.remove(o)
    bpy.ops.object.select_all(action='DESELECT')
    for q in keep: q.select_set(True)
    os.makedirs(f'{out}/{i}', exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=f'{out}/{i}/{i}.fbx', use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True, mesh_smooth_type='OFF', bake_anim=False, add_leaf_bones=False)
    json.dump(info, open(f'Temp_ref/props_{i}.json', 'w'), indent=0)
    print('PROP', i, len(info), 'nodes; first', list(info.items())[0])
