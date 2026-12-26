"""Zenra: a wide, low, mid-engined wedge."""
from kit import *
from dress import *

SPEC = {
    'paint': (0.42, 0.44, 0.46), 'nose_z': 0.37, 'tail_z': 0.62,
    'stations': [2.32, 2.32, 2.27, 2.14, 1.9, 1.6, 1.305, 1.05, 0.82, 0.55, 0.25, -0.05, -0.4, -0.75, -1.1, -1.4, -1.7, -2.0, -2.2, -2.31, -2.31],
    'sweep': [(2.32, 0.42), (1.9, 0.30), (1.3, 0.0), (-1.7, 0.0), (-2.31, -0.10)],
    'front': dict(x=0.90, y=1.305, z=0.365, r=0.365, w=0.275, rim=0.272, gap=0.028),
    'rear': dict(x=0.965, y=-1.559, z=0.385, r=0.385, w=0.35, rim=0.292, gap=0.036),
    'rim_style': (10, 'twin', 0.05),
    'curves': {
        'width': [(2.32, 0.95), (2.1, 1.02), (1.7, 1.085), (1.305, 1.125), (0.95, 1.075), (0.5, 1.03), (0.0, 1.03), (-0.5, 1.07), (-1.0, 1.135), (-1.56, 1.175), (-2.0, 1.15), (-2.31, 1.09)],
        'waist': [(2.32, 0.36), (1.9, 0.42), (1.3, 0.50), (0.6, 0.46), (0.0, 0.48), (-0.8, 0.56), (-1.56, 0.62), (-2.31, 0.66)],
        'tuck': [(2.32, 0.06), (1.3, 0.07), (0.6, 0.13), (-0.3, 0.13), (-1.0, 0.08), (-2.31, 0.10)],
        'crown': [(2.32, 0.46), (2.1, 0.555), (1.85, 0.69), (1.6, 0.815), (1.305, 0.885), (1.0, 0.86), (0.7, 0.79), (0.35, 0.755), (0.0, 0.755), (-0.5, 0.80), (-1.0, 0.89), (-1.5, 0.945), (-2.0, 0.925), (-2.31, 0.90)],
        'belt_x': [(2.32, 0.55), (1.4, 0.50), (0.9, 0.70), (0.4, 0.80), (-0.4, 0.78), (-1.0, 0.66), (-1.6, 0.58), (-2.31, 0.60)],
        'belt_z': [(2.32, 0.46), (1.9, 0.555), (1.4, 0.70), (1.0, 0.745), (0.5, 0.775), (-0.4, 0.82), (-1.0, 0.86), (-1.6, 0.89), (-2.31, 0.885)],
        'roof': [(2.32, 0.465), (1.9, 0.565), (1.4, 0.685), (1.08, 0.745), (0.8, 0.865), (0.5, 1.0), (0.2, 1.10), (-0.1, 1.145), (-0.45, 1.135), (-0.9, 1.065), (-1.4, 0.975), (-1.9, 0.915), (-2.31, 0.895)],
        'roof_x': [(2.32, 0.42), (1.3, 0.46), (0.9, 0.56), (0.3, 0.565), (-0.4, 0.54), (-1.0, 0.46), (-1.6, 0.42), (-2.31, 0.42)],
        'arch': [(2.32, 0.1), (1.0, 0.2), (0.4, 1.0), (-0.6, 1.0), (-1.4, 0.3), (-2.31, 0.1)],
        'floor': [(2.32, 0.115), (1.6, 0.10), (0, 0.10), (-1.7, 0.12), (-2.31, 0.24)],
    },
    'grid': (142, 82), 'cabin': dict(rear=-0.62, front=1.25, width=0.68, floor=0.19, dash_z=0.80, dash_y=0.56, dash_end=1.0, seat_x=0.37, seat_y=-0.12, back_z=0.86),
}

def dress(c, body, ref, S):
    dark = Part(material='Gap'); glass = Part(material='Glass'); trim = Part(material='Trim'); lights = Part(material='Lens')
    # ---- glass
    screen = shape(sym([(0, 1.03), (0.45, 0.995), (0.655, 0.905), (0.495, 0.17), (0.3, 0.115), (0, 0.10)]), TOP, 0.05)
    glass.add(window(body, screen, lambda P, N: (P[:, 2] > 0.6) & (N[:, 2] > 0.1)))
    door_glass = shape([(0.66, 0.835), (0.18, 1.055), (-0.10, 1.085), (-0.42, 1.045), (-0.66, 0.925), (-0.62, 0.87), (0.0, 0.825)], SIDE, 0.04)
    glass.add(window(body, door_glass, side_mask))
    engine = shape(sym([(0, -0.52), (0.36, -0.53), (0.42, -0.62), (0.36, -1.42), (0.30, -1.5), (0, -1.52)]), TOP, 0.04)
    glass.add(window(body, engine, top_mask, 0.05))
    # ---- lamps
    head = shape([(0.53, 2.0), (0.80, 1.92), (0.99, 1.75), (1.0, 1.63), (0.90, 1.70), (0.76, 1.81), (0.55, 1.915)], TOP, 0.016)
    lens, bowl = lamp(body, head, top_mask, 'Lens', 0.085); lights.add(lens); lights.add(bowl)
    lights.add(light_strip([ref.top(x, y) for x, y in ((0.56, 1.975), (0.70, 1.935), (0.80, 1.895), (0.90, 1.815), (0.975, 1.735), (0.98, 1.665))], ref, 0.02, 0.0055))
    for x, y in ((0.66, 1.90), (0.765, 1.85), (0.86, 1.775)):
        q = ref.top(x, y); lights.add(projector((q.x, q.y, q.z - 0.052), (0.05, 1, -0.02), 0.027))
    tail = shape(sym([(0.0, 0.797), (0.4, 0.80), (1.055, 0.81), (1.10, 0.745), (1.0, 0.735), (0.4, 0.755), (0.0, 0.754)]), FRONT, 0.008)
    lens, bowl = lamp(body, tail, rear_mask, 'LensRed', 0.045, (0, 1, 0)); lights.add(lens); lights.add(bowl)
    lights.add(light_strip([ref.aft(x, z) for x, z in ((0.0, 0.776), (0.3, 0.777), (0.6, 0.778), (0.85, 0.778), (1.0, 0.775), (1.05, 0.772))], ref, 0.016, 0.0065, 'LampRed', 40))
    # ---- openings
    mouth = shape(sym([(0, 0.335), (0.42, 0.335), (0.47, 0.30), (0.40, 0.175), (0, 0.17)]), FRONT, 0.025)
    dark.add(opening(body, mouth, front_mask, 0.16, (0, -1, 0)))
    corner = shape([(0.58, 0.37), (0.93, 0.44), (0.985, 0.38), (0.94, 0.185), (0.55, 0.175)], FRONT, 0.03)
    dark.add(opening(body, corner, front_mask, 0.16, (0, -1, 0)))
    intake = shape([(-0.42, 0.62), (-0.95, 0.80), (-1.04, 0.74), (-1.03, 0.40), (-0.93, 0.33), (-0.62, 0.40)], SIDE, 0.05)
    dark.add(opening(body, intake, side_mask, 0.15, (-1, 0.25, 0)))
    exits = shape([(0.30, 0.66), (1.02, 0.665), (0.98, 0.44), (0.62, 0.40), (0.30, 0.42)], FRONT, 0.03)
    dark.add(opening(body, exits, rear_mask, 0.14, (0, 1, 0)))
    # ---- panels
    door = shape([(0.80, 0.70), (0.70, 0.815), (0.18, 1.09), (-0.10, 1.115), (-0.42, 1.075), (-0.50, 0.90), (-0.36, 0.60), (-0.38, 0.24), (0.62, 0.22), (0.78, 0.45)], SIDE, 0.05)
    body.gap(door, mask=lambda P, N: side_mask(P, N) & (P[:, 2] < 0.825) & ((P[:, 1] < 0.3) | (P[:, 2] < 0.755)))
    bonnet = shape(sym([(0, 1.98), (0.50, 1.93), (0.66, 1.55), (0.74, 1.07), (0.40, 1.075), (0, 1.09)]), TOP, 0.04)
    body.gap(bonnet, mask=top_mask)
    bumper = lambda P: P[:, 1] - 1.80 - 0.10 * np.abs(P[:, 0])
    body.gap(bumper, mask=lambda P, N: (P[:, 0] > 0.985) & (P[:, 2] < 0.68))
    deck = shape(sym([(0, -0.46), (0.52, -0.50), (0.66, -0.95), (0.68, -1.9), (0.62, -2.10), (0, -2.12)]), TOP, 0.05)
    body.gap(deck, mask=top_mask)
    rearb = lambda P: P[:, 1] + 2.05
    body.gap(rearb, mask=lambda P, N: (P[:, 0] > 0.72) & (P[:, 2] < 0.92) & (P[:, 2] > 0.15))
    body.gap(circle(-1.02, 0.905, 0.055), 0.003, 0.004, mask=lambda P, N: (P[:, 0] > 0.6) & (N[:, 2] > 0.2))
    # ---- lower body in carbon
    skirt = lambda P: np.minimum(P[:, 2] - 0.185, 9)
    body.cut(skirt); body.paint([f for f in body.pick(skirt)], 'Carbon')
    arches(body, c, dark, ref)
    # ---- two-tone roof, vents, fittings
    pil = shape([(1.06, 0.775), (0.62, 0.805), (0.0, 0.80), (-0.60, 0.845), (-0.84, 0.90), (-0.45, 1.25), (0.4, 1.25)], SIDE, 0.04)
    black = lambda P, N: (P[:, 2] > 0.72) & (P[:, 0] < 0.80)
    body.cut(pil, black); body.paint([x for x in body.pick(pil, black) if body.slots[x.material_index] == 'Paint'], 'Paint2')
    vent = shape([(0.22, 1.62), (0.47, 1.56), (0.52, 1.42), (0.26, 1.47)], TOP, 0.025)
    dark.add(opening(body, vent, top_mask, 0.07, (0, 0.6, -1)))
    for k in range(3):
        y = 1.565 - k * 0.045; q = ref.top(0.37, y); trim.add(box((0.23, 0.036, 0.004), (0.37, y - 0.012, q.z - 0.008), 0.0015, 'Carbon', rot=(0.5, 0.0, -0.22)))
    for k in range(6):
        y = -0.60 - k * 0.15; w = 0.375 - k * 0.012; q = ref.top(0, y); e = ref.top(w, y); bm = bmesh.new(); rows = []
        for x in np.linspace(0, w, 9):
            q = ref.top(x, y); rows.append([bm.verts.new((x, y + dy, q.z + dz)) for dy, dz in ((0.055, -0.004), (0.05, 0.004), (-0.055, 0.034), (-0.06, 0.026))])
        for A, B in zip(rows, rows[1:]):
            for j in range(4): bm.faces.new([A[j], A[(j + 1) % 4], B[(j + 1) % 4], B[j]])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); trim.add(Part(bm, 'Paint2'))
    grille = lambda P: mouth(np.c_[P[:, 0], P[:, 0] * 0, P[:, 1]])
    trim.add(drape(honeycomb(grille, 0.0, 0.48, 0.17, 0.34, 0.03, 0.004, 0.012, 0), ref, 'fore', 0.05))
    cg = lambda P: corner(np.c_[P[:, 0], P[:, 0] * 0, P[:, 1]]); g = honeycomb(cg, 0.53, 1.0, 0.17, 0.44, 0.03, 0.004, 0.012, 0.0)
    trim.add(drape(g, ref, 'fore', 0.055)); trim.add(box((0.40, 0.09, 0.008), (0.76, 1.92, 0.275), 0.003, 'Carbon', rot=(0.1, 0, -0.42)))
    eg = lambda P: exits(np.c_[P[:, 0], P[:, 0] * 0, P[:, 1]]); trim.add(drape(honeycomb(eg, 0.28, 1.04, 0.40, 0.67, 0.034, 0.0045, 0.012, 0), ref, 'aft', 0.05))
    trim.add(splitter(ref, 0.95, 0.05, 0.112, 0.016)); trim.add(diffuser(-1.62, -2.36, 0.74, 0.115, 0.285, (0.0, 0.17, 0.34, 0.51, 0.68)))
    trim.add(exhaust(0.085, ref.aft(0.085, 0.45).y - 0.035, 0.445, 0.05))
    trim.add(prism([(0.86, 0.09), (-1.10, 0.09), (-1.13, 0.17), (-0.98, 0.125), (0.80, 0.115)], 0.93, 1.06, 'X', 'Carbon', 0.004))
    blade = []
    for y in np.linspace(-0.30, -1.02, 14):
        t = (y + 0.30) / -0.72; q = ref.side(y, 0.60 - 0.02 * t); blade.append((q.x + 0.006 + 0.03 * math.sin(math.pi * t) , y, 0.545 + 0.03 * t))
    trim.add(tube(blade, 0.05, 14, 'Paint2', scale=(0.28, 1.0)))
    trim.add(mirror_pod(ref, 0.62, 0.80))
    trim.add(wing(0.98, -2.02, 1.115, 0.27, 0.13, 0.10, 0.52, (-2.03, -2.22, 0.90)))
    whole = Part(material='Trim'); whole.add(wipers(ref, [((-0.42, 1.0), (0.14, 0.93)), ((0.22, 1.03), (0.42, 0.97))]))
    whole.add(plate(ref.aft(0.2, 0.575).y - 0.012, 0.575, 'OD 01 ZNR')); whole.add(badge('ZENRA', 0.052, ref, 0.695)); c['whole'] = whole
    inner = headliner(S, 0.76, -0.62, 1.05, [(screen, lambda P, N: (P[:, 2] > 0.6) & (N[:, 2] > 0.1)), (door_glass, side_mask), (engine, top_mask)])
    return finish(c, body, ref, S, glass, lights, trim, dark, inner)

def finish(c, body, ref, S, glass, lights, trim, dark, inner):
    obs = []
    far, at = -9, None
    for v in inner.bm.verts:
        q = Vector((abs(v.co.x), v.co.y, v.co.z)); near = ref.tree.find_nearest(q)[0]; n = ref.normal(q)[0]; d = (q - near).dot(n)
        if d > -0.005: v.co -= Vector((n.x * (-1 if v.co.x < 0 else 1), n.y, n.z)) * (d + 0.005); q = Vector((abs(v.co.x), v.co.y, v.co.z)); near = ref.tree.find_nearest(q)[0]; d = (q - near).dot(ref.normal(q)[0])
        if d > far: far, at = d, v.co.copy()
    print('LINER highest point against the skin (must be below 0):', round(far, 4), tuple(round(x, 2) for x in at))
    for name, p in (('Body', body), ('Glass', glass), ('Lights', lights), ('Trim', trim), ('Dark', dark), ('Liner', inner)):
        p.mirror(); obs.append(p.object(name, ref=ref if name in ('Body', 'Glass') else None))
    if 'whole' in c: obs.append(c['whole'].object('Fittings'))
    room = cabin(c, ref, S); out = {}
    for f in room.bm.faces:
        for v in f.verts:
            q = Vector((abs(v.co.x), v.co.y, v.co.z)); near, _, i, _ = ref.tree.find_nearest(q); d = (q - near).dot(ref.normal(q)[0])
            if d > 0: out.setdefault(f.material_index, []).append((round(d, 3), tuple(round(x, 2) for x in v.co)))
    for m, l in out.items(): print('CABIN OUTSIDE', room.mats[m] if hasattr(room, 'mats') else m, len(l), max(l), min(l, key=lambda a: a[1][1]), max(l, key=lambda a: a[1][1]))
    obs.append(room.object('Interior'))
    k = c['cabin']; sw = steering_wheel(); o = sw.object('SteeringWheel'); o.location = (-k['seat_x'], k['dash_y'] - 0.17, k['dash_z'] - 0.125); o.rotation_euler = (-0.36, 0, 0); obs.append(o)
    for k, t, cal in wheel_set(c, obs):
        h = c[k]; w = t.object('Wheel_' + k, 40); ca = cal.object('Caliper_' + k, 40); obs += [w, ca]
        w.location = ca.location = (h['x'], h['y'], h['z'])
        for src in (w, ca):
            l = bpy.data.objects.new(src.name + '_L', src.data); bpy.context.collection.objects.link(l); l.location = (-h['x'], h['y'], h['z'])
            if src is w: l.rotation_euler = (0, 0, math.pi)
            else: l.scale = (-1, 1, 1)
    return obs
