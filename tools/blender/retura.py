"""Retura-E: electric. A sealed nose, one bow from roof to sill, a glass canopy and light blades front and rear."""
from kit import *
from dress import *

SPEC = {
    'paint': (0.62, 0.64, 0.63), 'nose_z': 0.36, 'tail_z': 0.62,
    'stations': [2.25, 2.25, 2.20, 2.08, 1.86, 1.55, 1.242, 0.98, 0.74, 0.46, 0.18, -0.10, -0.45, -0.80, -1.14, -1.484, -1.75, -2.0, -2.15, -2.25, -2.25],
    'sweep': [(2.25, 0.42), (1.8, 0.24), (1.24, 0.0), (-1.75, 0.0), (-2.25, -0.13)],
    'front': dict(x=0.885, y=1.242, z=0.354, r=0.354, w=0.245, rim=0.268, gap=0.026),
    'rear': dict(x=0.905, y=-1.484, z=0.362, r=0.362, w=0.30, rim=0.276, gap=0.028),
    'rim_style': (9, 'turbine', 0.018),
    'curves': {
        'width': [(2.25, 0.86), (2.0, 0.97), (1.6, 1.035), (1.242, 1.06), (0.8, 1.025), (0.0, 1.005), (-0.8, 1.035), (-1.484, 1.08), (-1.95, 1.045), (-2.25, 0.96)],
        'waist': [(2.25, 0.38), (1.7, 0.45), (1.242, 0.50), (0.5, 0.47), (-0.6, 0.52), (-1.484, 0.60), (-2.25, 0.64)],
        'tuck': [(2.25, 0.07), (1.2, 0.07), (0.5, 0.10), (-0.4, 0.10), (-1.1, 0.07), (-2.25, 0.10)],
        'crown': [(2.25, 0.47), (2.05, 0.56), (1.8, 0.665), (1.5, 0.775), (1.242, 0.815), (0.95, 0.81), (0.5, 0.765), (0.0, 0.77), (-0.6, 0.82), (-1.1, 0.885), (-1.484, 0.915), (-1.9, 0.90), (-2.25, 0.865)],
        'belt_x': [(2.25, 0.50), (1.4, 0.50), (0.95, 0.68), (0.4, 0.77), (-0.5, 0.75), (-1.1, 0.64), (-1.7, 0.56), (-2.25, 0.56)],
        'belt_z': [(2.25, 0.47), (1.9, 0.57), (1.4, 0.695), (1.0, 0.74), (0.5, 0.775), (-0.4, 0.815), (-1.1, 0.855), (-1.7, 0.875), (-2.25, 0.855)],
        'roof': [(2.25, 0.475), (1.9, 0.58), (1.45, 0.70), (1.15, 0.77), (0.9, 0.86), (0.6, 0.985), (0.25, 1.085), (-0.1, 1.125), (-0.5, 1.115), (-1.0, 1.05), (-1.5, 0.965), (-1.95, 0.90), (-2.25, 0.865)],
        'roof_x': [(2.25, 0.40), (1.4, 0.45), (1.0, 0.55), (0.3, 0.565), (-0.5, 0.54), (-1.1, 0.47), (-1.7, 0.42), (-2.25, 0.42)],
        'arch': [(2.25, 0.1), (1.05, 0.2), (0.45, 1.0), (-0.7, 1.0), (-1.5, 0.4), (-2.25, 0.1)],
        'floor': [(2.25, 0.13), (1.6, 0.10), (0, 0.095), (-1.7, 0.12), (-2.25, 0.27)],
    },
    'grid': (142, 82), 'cabin': dict(rear=-0.74, front=1.22, width=0.68, floor=0.18, dash_z=0.795, dash_y=0.62, dash_end=1.0, seat_x=0.36, seat_y=-0.08, back_z=0.86),
}

def dress(c, body, ref, S):
    dark = Part(material='Gap'); glass = Part(material='Glass'); trim = Part(material='Trim'); lights = Part(material='Lens'); up_mask = lambda P, N: (P[:, 2] > 0.6) & (N[:, 2] > 0.1)
    screen = shape(sym([(0, 1.09), (0.44, 1.055), (0.64, 0.95), (0.50, 0.24), (0.30, 0.185), (0, 0.17)]), TOP, 0.05); roof = shape(sym([(0, 0.09), (0.40, 0.095), (0.445, 0.04), (0.44, -0.56), (0.39, -0.66), (0, -0.67)]), TOP, 0.05); back = shape(sym([(0, -0.76), (0.40, -0.75), (0.405, -0.86), (0.36, -1.36), (0.30, -1.46), (0, -1.48)]), TOP, 0.05)
    door_glass = shape([(0.74, 0.825), (0.25, 1.03), (-0.10, 1.07), (-0.48, 1.045), (-0.94, 0.93), (-0.80, 0.872), (0.0, 0.82)], SIDE, 0.04)
    glass.add(window(body, screen, up_mask)); glass.add(window(body, roof, top_mask)); glass.add(window(body, back, top_mask)); glass.add(window(body, door_glass, side_mask))
    # ---- lamps
    head = shape([(0.50, 1.965), (0.76, 1.86), (0.945, 1.66), (0.985, 1.50), (0.93, 1.56), (0.75, 1.775), (0.49, 1.905)], TOP, 0.014); lens, bowl = lamp(body, head, top_mask, 'Lens', 0.08); lights.add(lens); lights.add(bowl)
    lights.add(light_strip([ref.top(x, y) for x, y in ((0.51, 1.945), (0.755, 1.84), (0.925, 1.655), (0.965, 1.535))], ref, 0.014, 0.006))
    for x, y in ((0.60, 1.885), (0.70, 1.835), (0.79, 1.765), (0.865, 1.68)): q = ref.top(x, y); lights.add(projector((q.x, q.y, q.z - 0.042), (0.06, 1, 0.0), 0.021))
    blade = shape(sym([(0, 0.442), (0.45, 0.444), (0.72, 0.452), (0.75, 0.438), (0.70, 0.422), (0.45, 0.420), (0, 0.418)]), FRONT, 0.006); lens, bowl = lamp(body, blade, front_mask, 'Lens', 0.03, (0, -1, 0)); lights.add(lens); lights.add(bowl)
    lights.add(light_strip([ref.fore(x, z) for x, z in ((0.0, 0.430), (0.25, 0.431), (0.5, 0.433), (0.71, 0.437))], ref, 0.012, 0.005, n=30))
    tail = shape(sym([(0, 0.795), (0.88, 0.80), (0.965, 0.77), (0.985, 0.60), (0.945, 0.595), (0.925, 0.735), (0.86, 0.762), (0, 0.757)]), FRONT, 0.012); lens, bowl = lamp(body, tail, rear_mask, 'LensRed', 0.04, (0, 1, 0)); lights.add(lens); lights.add(bowl)
    lights.add(light_strip([ref.aft(x, z) for x, z in ((0.0, 0.776), (0.4, 0.777), (0.75, 0.780), (0.90, 0.775), (0.944, 0.745), (0.957, 0.68), (0.965, 0.612))], ref, 0.016, 0.0065, 'LampRed', 46))
    # ---- the few openings an electric car needs
    mouth = shape(sym([(0, 0.265), (0.56, 0.27), (0.68, 0.235), (0.62, 0.172), (0, 0.165)]), FRONT, 0.02); dark.add(opening(body, mouth, front_mask, 0.12, (0, -1, 0)))
    curtain = shape([(0.79, 0.395), (0.85, 0.39), (0.875, 0.21), (0.80, 0.185)], FRONT, 0.02); dark.add(opening(body, curtain, front_mask, 0.12, (0, -1, 0)))
    low = shape(sym([(0, 0.455), (0.66, 0.462), (0.78, 0.40), (0.64, 0.335), (0, 0.33)]), FRONT, 0.03); dark.add(opening(body, low, rear_mask, 0.07, (0, 1, 0)))
    # ---- the bow: it starts at the rear glass and runs under the door to the front wheel
    pts = smooth_path([(0, -1.24, 0.925), (0, -1.02, 0.80), (0, -0.74, 0.60), (0, -0.40, 0.43), (0, 0.05, 0.325), (0, 0.50, 0.275), (0, 0.84, 0.262)], 40); bow = line([(p[1], p[2]) for p in pts], 0.021); body.cut(bow, side_mask); body.paint(body.pick(bow, side_mask), 'Carbon')
    door = shape([(0.86, 0.70), (0.76, 0.805), (0.25, 1.06), (-0.10, 1.10), (-0.44, 1.075), (-0.50, 0.90), (-0.45, 0.64), (-0.34, 0.26), (0.64, 0.22), (0.80, 0.45)], SIDE, 0.05); body.gap(door, mask=lambda P, N: side_mask(P, N) & (P[:, 2] < 0.81) & ((P[:, 1] < 0.3) | (P[:, 2] < 0.745)))
    bonnet = shape(sym([(0, 1.96), (0.42, 1.92), (0.56, 1.62), (0.70, 1.11), (0.40, 1.115), (0, 1.13)]), TOP, 0.04); body.gap(bonnet, mask=top_mask)
    body.gap(lambda P: P[:, 1] - 1.74 - 0.08 * np.abs(P[:, 0]), mask=lambda P, N: (P[:, 0] > 0.93) & (P[:, 2] < 0.64))
    boot = shape(sym([(0, -1.55), (0.50, -1.54), (0.62, -1.70), (0.60, -2.10), (0, -2.12)]), TOP, 0.05); body.gap(boot, mask=top_mask)
    body.gap(lambda P: P[:, 1] + 1.98, mask=lambda P, N: (P[:, 0] > 0.70) & (P[:, 2] < 0.86) & (P[:, 2] > 0.15)); body.gap(shape([(-1.10, 0.80), (-1.10, 0.70), (-1.24, 0.72), (-1.24, 0.82)], SIDE, 0.018), 0.003, 0.004, mask=side_mask)
    skirt = lambda P: np.minimum(P[:, 2] - 0.18, 9); body.cut(skirt); body.paint([f for f in body.pick(skirt)], 'Carbon'); arches(body, c, dark, ref)
    pil = shape([(1.08, 0.755), (0.70, 0.79), (0.0, 0.795), (-0.80, 0.848), (-1.52, 0.90), (-1.2, 1.2), (0.4, 1.25)], SIDE, 0.04); black = lambda P, N: (P[:, 2] > 0.74) & (P[:, 0] < 0.78); body.cut(pil, black); body.paint([x for x in body.pick(pil, black) if body.slots[x.material_index] == 'Paint'], 'Paint2')
    F = lambda s: (lambda P: s(np.c_[P[:, 0], P[:, 0] * 0, P[:, 1]])); trim.add(drape(honeycomb(F(mouth), 0.0, 0.70, 0.16, 0.28, 0.024, 0.0035, 0.01, 0), ref, 'fore', 0.04)); trim.add(drape(honeycomb(F(low), 0.0, 0.80, 0.32, 0.47, 0.03, 0.004, 0.01, 0), ref, 'aft', 0.035))
    trim.add(splitter(ref, 0.86, 0.035, 0.108, 0.014)); trim.add(diffuser(-1.74, -2.20, 0.72, 0.11, 0.26, (0.0, 0.22, 0.44, 0.66)))
    trim.add(prism([(0.80, 0.085), (-1.02, 0.085), (-1.05, 0.155), (-0.92, 0.118), (0.74, 0.108)], 0.90, 1.02, 'X', 'Carbon', 0.004)); trim.add(mirror_pod(ref, 0.68, 0.795, 0.18, (0.095, 0.038)))
    trim.add(wing(0.90, -1.96, 1.02, 0.20, 0.09, 0.0, 0.50, (-1.95, -2.10, 0.875), 'Carbon', 0.10, 0.03))
    whole = Part(material='Trim'); whole.add(wipers(ref, [((-0.42, 1.05), (0.14, 0.98)), ((0.22, 1.08), (0.42, 1.02))])); whole.add(plate(ref.aft(0.2, 0.56).y - 0.012, 0.56, 'OD 22 RTE')); whole.add(badge('RETURA-E', 0.044, ref, 0.68, 1.35)); c['whole'] = whole
    inner = headliner(S, 0.755, -0.98, 1.10, [(screen, up_mask), (roof, top_mask), (back, top_mask), (door_glass, side_mask)])
    from zenra import finish
    return finish(c, body, ref, S, glass, lights, trim, dark, inner)
