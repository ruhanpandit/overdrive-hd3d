"""Quinque: a mid-engined grand tourer with a wasp waist and buttresses. Five of everything: lamp bars, spokes, louvres."""
from kit import *
from dress import *

SPEC = {
    'paint': (0.30, 0.012, 0.014), 'nose_z': 0.39, 'tail_z': 0.64,
    'stations': [2.42, 2.42, 2.37, 2.24, 2.02, 1.74, 1.453, 1.17, 0.92, 0.62, 0.30, 0.0, -0.35, -0.70, -1.04, -1.36, -1.68, -2.0, -2.24, -2.41, -2.41],
    'sweep': [(2.42, 0.36), (2.0, 0.24), (1.45, 0.0), (-1.8, 0.0), (-2.41, -0.20)],
    'front': dict(x=0.875, y=1.453, z=0.374, r=0.374, w=0.265, rim=0.282, gap=0.028),
    'rear': dict(x=0.915, y=-1.36, z=0.389, r=0.389, w=0.325, rim=0.297, gap=0.034),
    'rim_style': (5, 'five', 0.055),
    'curves': {
        'width': [(2.42, 0.90), (2.2, 0.98), (1.85, 1.05), (1.453, 1.085), (1.05, 1.03), (0.6, 0.965), (0.1, 0.95), (-0.4, 0.995), (-0.9, 1.08), (-1.36, 1.125), (-1.85, 1.10), (-2.41, 1.00)],
        'waist': [(2.42, 0.41), (1.9, 0.46), (1.453, 0.52), (0.8, 0.48), (0.0, 0.47), (-0.7, 0.56), (-1.36, 0.64), (-2.41, 0.67)],
        'tuck': [(2.42, 0.06), (1.45, 0.07), (0.6, 0.12), (-0.3, 0.13), (-1.0, 0.08), (-2.41, 0.10)],
        'crown': [(2.42, 0.51), (2.2, 0.61), (1.95, 0.72), (1.7, 0.815), (1.453, 0.86), (1.15, 0.845), (0.8, 0.80), (0.4, 0.785), (0.0, 0.80), (-0.5, 0.86), (-1.0, 0.95), (-1.36, 0.985), (-1.9, 0.96), (-2.41, 0.91)],
        'belt_x': [(2.42, 0.52), (1.5, 0.52), (1.0, 0.70), (0.5, 0.79), (-0.4, 0.77), (-1.0, 0.62), (-1.6, 0.54), (-2.41, 0.58)],
        'belt_z': [(2.42, 0.51), (2.0, 0.625), (1.5, 0.74), (1.1, 0.78), (0.5, 0.805), (-0.4, 0.855), (-1.0, 0.90), (-1.6, 0.915), (-2.41, 0.895)],
        'roof': [(2.42, 0.515), (2.0, 0.635), (1.5, 0.745), (1.17, 0.80), (0.88, 0.915), (0.57, 1.045), (0.26, 1.145), (-0.05, 1.19), (-0.4, 1.182), (-0.85, 1.105), (-1.35, 1.0), (-1.85, 0.935), (-2.41, 0.905)],
        'roof_x': [(2.42, 0.40), (1.4, 0.46), (1.0, 0.57), (0.3, 0.585), (-0.4, 0.56), (-1.0, 0.42), (-1.6, 0.36), (-2.41, 0.38)],
        'arch': [(2.42, 0.1), (1.1, 0.2), (0.5, 1.0), (-0.6, 1.0), (-1.4, 0.35), (-2.41, 0.1)],
        'floor': [(2.42, 0.13), (1.7, 0.10), (0, 0.10), (-1.8, 0.12), (-2.41, 0.25)],
    },
    'grid': (142, 82), 'cabin': dict(rear=-0.62, front=1.32, width=0.66, floor=0.19, dash_z=0.835, dash_y=0.64, dash_end=1.08, seat_x=0.36, seat_y=-0.06, back_z=0.88),
}

def dress(c, body, ref, S):
    dark = Part(material='Gap'); glass = Part(material='Glass'); trim = Part(material='Trim'); lights = Part(material='Lens'); up_mask = lambda P, N: (P[:, 2] > 0.6) & (N[:, 2] > 0.1)
    screen = shape(sym([(0, 1.12), (0.45, 1.085), (0.66, 0.985), (0.51, 0.23), (0.3, 0.17), (0, 0.155)]), TOP, 0.05); glass.add(window(body, screen, up_mask))
    door_glass = shape([(0.74, 0.865), (0.24, 1.09), (-0.06, 1.122), (-0.40, 1.085), (-0.68, 0.965), (-0.62, 0.90), (0.0, 0.855)], SIDE, 0.045); glass.add(window(body, door_glass, side_mask))
    engine = shape(sym([(0, -0.56), (0.33, -0.57), (0.37, -0.68), (0.28, -1.44), (0.21, -1.52), (0, -1.53)]), TOP, 0.05); glass.add(window(body, engine, top_mask, 0.04))
    # ---- lamps: a teardrop with five diodes, and five upright bars each side of the tail
    head = shape([(0.55, 2.10), (0.72, 2.05), (0.90, 1.84), (0.965, 1.60), (0.905, 1.585), (0.82, 1.76), (0.68, 1.93), (0.54, 2.02)], TOP, 0.018)
    lens, bowl = lamp(body, head, top_mask, 'Lens', 0.09); lights.add(lens); lights.add(bowl)
    for x, y in ((0.605, 2.045), (0.69, 1.985), (0.765, 1.90), (0.835, 1.80), (0.89, 1.69)):
        q = ref.top(x, y); lights.add(projector((q.x, q.y, q.z - 0.045), (0.05, 1, 0.0), 0.021))
    lights.add(light_strip([ref.top(x, y) for x, y in ((0.57, 2.085), (0.71, 2.035), (0.88, 1.835), (0.945, 1.61))], ref, 0.014, 0.0045))
    for k in range(5):
        x = 0.42 + 0.118 * k; bar = shape([(x, 0.815), (x + 0.066, 0.815), (x + 0.094, 0.665), (x + 0.028, 0.665)], FRONT, 0.010); lens, bowl = lamp(body, bar, rear_mask, 'LensRed', 0.04, (0, 1, 0)); lights.add(lens); lights.add(bowl)
        lights.add(light_strip([ref.aft(x + 0.036 + 0.004, 0.795), ref.aft(x + 0.050, 0.74), ref.aft(x + 0.060, 0.685)], ref, 0.016, 0.0065, 'LampRed', 10))
    # ---- openings
    mouth = shape(sym([(0, 0.35), (0.56, 0.36), (0.70, 0.31), (0.64, 0.18), (0, 0.17)]), FRONT, 0.03); dark.add(opening(body, mouth, front_mask, 0.16, (0, -1, 0)))
    duct = shape([(0.80, 0.47), (0.89, 0.46), (0.915, 0.24), (0.83, 0.20)], FRONT, 0.02); dark.add(opening(body, duct, front_mask, 0.14, (0, -1, 0)))
    scoop = shape([(-0.50, 0.80), (-0.86, 0.905), (-0.955, 0.86), (-0.93, 0.56), (-0.80, 0.40), (-0.66, 0.42), (-0.60, 0.62)], SIDE, 0.05); dark.add(opening(body, scoop, side_mask, 0.17, (-1, 0.3, 0)))
    exits = shape(sym([(0, 0.555), (0.80, 0.565), (0.90, 0.46), (0.74, 0.375), (0, 0.36)]), FRONT, 0.03); dark.add(opening(body, exits, rear_mask, 0.13, (0, 1, 0)))
    # ---- panels
    door = shape([(0.92, 0.74), (0.80, 0.85), (0.24, 1.125), (-0.06, 1.155), (-0.40, 1.118), (-0.47, 0.92), (-0.43, 0.62), (-0.42, 0.24), (0.72, 0.22), (0.88, 0.46)], SIDE, 0.05)
    body.gap(door, mask=lambda P, N: side_mask(P, N) & (P[:, 2] < 0.85) & ((P[:, 1] < 0.3) | (P[:, 2] < 0.79)))
    bonnet = shape(sym([(0, 2.09), (0.45, 2.05), (0.62, 1.72), (0.73, 1.17), (0.40, 1.165), (0, 1.18)]), TOP, 0.04); body.gap(bonnet, mask=top_mask)
    body.gap(lambda P: P[:, 1] - 1.93 - 0.10 * np.abs(P[:, 0]), mask=lambda P, N: (P[:, 0] > 0.95) & (P[:, 2] < 0.68))
    deck = shape(sym([(0, -0.50), (0.46, -0.53), (0.58, -0.95), (0.62, -1.9), (0.56, -2.16), (0, -2.18)]), TOP, 0.05); body.gap(deck, mask=top_mask)
    body.gap(lambda P: P[:, 1] + 1.95, mask=lambda P, N: (P[:, 0] > 0.70) & (P[:, 2] < 0.93) & (P[:, 2] > 0.15))
    body.gap(circle(-1.12, 0.93, 0.052), 0.003, 0.004, mask=lambda P, N: (P[:, 0] > 0.6) & (N[:, 2] > 0.2))
    # A crease from the front wheel to the scoop.
    skirt = lambda P: np.minimum(P[:, 2] - 0.185, 9); body.cut(skirt); body.paint([f for f in body.pick(skirt)], 'Carbon'); arches(body, c, dark, ref)
    # ---- bonnet outlet with a splitter, louvres on the engine cover
    vent = shape(sym([(0, 1.84), (0.27, 1.82), (0.33, 1.60), (0.22, 1.56), (0, 1.57)]), TOP, 0.03); dark.add(opening(body, vent, top_mask, 0.08, (0, 0.6, -1)))
    trim.add(box((0.012, 0.27, 0.05), (0, 1.70, ref.top(0, 1.70).z - 0.028), 0.003, 'Carbon'))
    for k in range(5):
        y = -0.66 - k * 0.165; w = 0.325 - k * 0.018; bm = bmesh.new(); rows = []
        for x in np.linspace(0, w, 9):
            q = ref.top(x, y); rows.append([bm.verts.new((x, y + dy, q.z + dz)) for dy, dz in ((0.06, -0.006), (0.055, 0.003), (-0.05, 0.030), (-0.055, 0.021))])
        for A, B in zip(rows, rows[1:]):
            for j in range(4): bm.faces.new([A[j], A[(j + 1) % 4], B[(j + 1) % 4], B[j]])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); trim.add(Part(bm, 'Carbon'))
    F = lambda s: (lambda P: s(np.c_[P[:, 0], P[:, 0] * 0, P[:, 1]]))
    trim.add(drape(honeycomb(F(mouth), 0.0, 0.72, 0.17, 0.37, 0.03, 0.004, 0.012, 0), ref, 'fore', 0.05)); trim.add(drape(honeycomb(F(exits), 0.0, 0.92, 0.35, 0.58, 0.034, 0.0045, 0.012, 0), ref, 'aft', 0.05))
    trim.add(splitter(ref, 0.92, 0.05, 0.115, 0.016)); trim.add(diffuser(-1.66, -2.37, 0.76, 0.115, 0.27, (0.0, 0.16, 0.32, 0.48, 0.64)))
    for x in (0.10, 0.215): trim.add(exhaust(x, ref.aft(x, 0.455).y - 0.045, 0.455, 0.046))
    trim.add(prism([(0.98, 0.09), (-0.94, 0.09), (-0.97, 0.165), (-0.84, 0.125), (0.92, 0.115)], 0.86, 0.985, 'X', 'Carbon', 0.004))
    # A blade across the scoop, flush with the skin.
    bm = bmesh.new(); rows = []
    for t in np.linspace(0, 1, 16):
        z = 0.875 - 0.465 * t; y = -0.70 - 0.05 * math.sin(math.pi * t) - 0.06 * (1 - t); q = ref.side(y, z); rows.append([bm.verts.new((q.x + dx, y + dy, z)) for dx, dy in ((0.0, 0.030), (0.002, 0.0), (0.0, -0.030), (-0.05, -0.036), (-0.055, 0.0), (-0.05, 0.024))])
    for A, B in zip(rows, rows[1:]):
        for k in range(6): bm.faces.new([A[k], A[(k + 1) % 6], B[(k + 1) % 6], B[k]])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); trim.add(Part(bm, 'Paint')); trim.add(mirror_pod(ref, 0.70, 0.83, paint='Paint'))
    trim.add(wing(0.94, -2.06, 1.13, 0.25, 0.11, 0.14, 0.36, (-2.0, -2.18, 0.89), 'Carbon', 0.05, 0.02))
    whole = Part(material='Trim'); whole.add(wipers(ref, [((-0.42, 1.08), (0.14, 1.01)), ((0.22, 1.11), (0.42, 1.05))])); whole.add(plate(ref.aft(0.2, 0.67).y - 0.012, 0.67, 'OD 05 QNQ')); whole.add(badge('QUINQUE', 0.040, ref, 0.805, 1.5)); c['whole'] = whole
    inner = headliner(S, 0.79, -0.62, 1.14, [(screen, up_mask), (door_glass, side_mask), (engine, top_mask)])
    from zenra import finish
    return finish(c, body, ref, S, glass, lights, trim, dark, inner)
