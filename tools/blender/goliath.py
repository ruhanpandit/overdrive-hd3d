"""Goliath: a lowered street pickup. Tall flat nose with upright bars, flared arches, a working bed with a sport bar."""
from kit import *
from dress import *

SPEC = {
    'paint': (0.012, 0.045, 0.10), 'nose_z': 0.72, 'tail_z': 0.78,
    'stations': [2.48, 2.475, 2.46, 2.40, 2.22, 1.95, 1.65, 1.46, 1.36, 1.24, 0.95, 0.65, 0.35, 0.0, -0.30, -0.44, -0.50, -0.54, -0.60, -0.70, -1.05, -1.54, -2.0, -2.30, -2.42, -2.465, -2.475, -2.48],
    'sweep': [(2.48, 0.13), (1.9, 0.03), (1.6, 0.0), (-2.0, 0.0), (-2.48, -0.05)],
    'front': dict(x=0.905, y=1.64, z=0.42, r=0.42, w=0.30, rim=0.292, gap=0.055),
    'rear': dict(x=0.905, y=-1.54, z=0.42, r=0.42, w=0.33, rim=0.292, gap=0.055),
    'rim_style': (6, 'five', 0.06),
    'ratios': {'Trim': (.5, .22, .1, .035), 'Interior': (.5, .2, .07, 0), 'Wheel_front': (.6, .28, .11, .035), 'Wheel_rear': (.6, .28, .11, .035)},
    'curves': {
        'width': [(2.48, 0.99), (2.2, 1.05), (1.64, 1.095), (1.0, 1.06), (0.0, 1.045), (-0.9, 1.06), (-1.54, 1.10), (-2.1, 1.075), (-2.48, 1.04)],
        'waist': [(2.48, 0.78), (0.0, 0.76), (-2.48, 0.80)],
        'tuck': [(2.48, 0.04), (1.64, 0.04), (0.5, 0.075), (-0.6, 0.075), (-1.54, 0.04), (-2.48, 0.05)],
        'crown': [(2.48, 1.06), (2.2, 1.09), (1.6, 1.13), (0.8, 1.15), (0.0, 1.165), (-0.5, 1.20), (-0.75, 1.235), (-2.48, 1.24)],
        'belt_x': [(2.48, 0.72), (1.5, 0.76), (1.1, 0.80), (0.0, 0.82), (-0.5, 0.80), (-0.8, 0.70), (-2.48, 0.70)],
        'belt_z': [(2.48, 1.09), (2.0, 1.125), (1.3, 1.17), (0.5, 1.185), (-0.4, 1.215), (-0.7, 1.248), (-2.48, 1.252)],
        'roof': [(2.48, 1.10), (2.0, 1.14), (1.42, 1.18), (1.26, 1.225), (0.64, 1.635), (0.38, 1.69), (0.0, 1.705), (-0.34, 1.69), (-0.45, 1.65), (-0.54, 1.30), (-0.62, 1.256), (-2.48, 1.254)],
        'roof_x': [(2.48, 0.42), (1.5, 0.48), (1.1, 0.64), (0.4, 0.68), (-0.4, 0.67), (-0.6, 0.50), (-2.48, 0.42)],
        'arch': [(2.48, 0.1), (1.4, 0.15), (0.8, 1.0), (-0.42, 1.0), (-0.6, 0.1), (-2.48, 0.05)],
        'floor': [(2.48, 0.31), (0, 0.29), (-2.48, 0.36)],
    },
    'grid': (150, 80), 'cabin': dict(rear=-0.45, front=1.42, width=0.80, floor=0.50, dash_z=1.165, dash_y=0.80, dash_end=1.33, dash_rise=0.17, seat_x=0.42, seat_y=0.10, back_z=1.20),
}

def dress(c, body, ref, S):
    dark = Part(material='Gap'); glass = Part(material='Glass'); trim = Part(material='Trim'); lights = Part(material='Lens'); up_mask = lambda P, N: (P[:, 2] > 1.0) & (N[:, 2] > 0.1) & (P[:, 1] > 0.3); back_mask = lambda P, N: (P[:, 1] < -0.3) & (P[:, 1] > -0.75) & (N[:, 1] < -0.3)
    # ---- glass
    screen = shape(sym([(0, 1.24), (0.58, 1.215), (0.715, 1.13), (0.60, 0.60), (0.45, 0.55), (0, 0.545)]), TOP, 0.05); glass.add(window(body, screen, up_mask))
    door_glass = shape([(1.03, 1.215), (0.57, 1.56), (0.36, 1.605), (0.12, 1.612), (0.12, 1.215)], SIDE, 0.035); glass.add(window(body, door_glass, side_mask))
    quarter = shape([(0.04, 1.215), (0.04, 1.612), (-0.24, 1.60), (-0.35, 1.52), (-0.37, 1.235)], SIDE, 0.04); glass.add(window(body, quarter, side_mask))
    back = shape(sym([(0, 1.59), (0.56, 1.585), (0.64, 1.36), (0, 1.35)]), FRONT, 0.04); glass.add(window(body, back, back_mask))
    # ---- lamps
    head = shape([(0.725, 1.015), (0.955, 1.01), (1.01, 0.96), (1.005, 0.80), (0.73, 0.775)], FRONT, 0.022); lens, bowl = lamp(body, head, front_mask, 'Lens', 0.10, (0, -1, 0)); lights.add(lens); lights.add(bowl)
    for x, z in ((0.795, 0.935), (0.90, 0.93), (0.795, 0.845), (0.90, 0.845)):
        q = ref.fore(x, z); lights.add(projector((q.x, q.y - 0.055, q.z), (0.04, 1, 0.0), 0.034))
    lights.add(light_strip([ref.fore(x, z) for x, z in ((0.742, 1.0), (0.85, 0.998), (0.945, 0.993), (0.985, 0.95), (0.985, 0.82))], ref, 0.016, 0.0065))
    tail = shape([(0.875, 1.165), (1.03, 1.16), (1.035, 0.79), (0.88, 0.78)], FRONT, 0.02); lens, bowl = lamp(body, tail, lambda P, N: rear_mask(P, N) & (N[:, 1] < -0.45), 'LensRed', 0.05, (0, 1, 0)); lights.add(lens); lights.add(bowl)
    lights.add(light_strip([ref.aft(x, z) for x, z in ((0.995, 1.13), (0.90, 1.135), (0.90, 0.98), (0.90, 0.82), (0.995, 0.815))], ref, 0.018, 0.0075, 'LampRed', 40))
    # ---- grille with upright bars, bumper intake
    grille = shape(sym([(0, 1.02), (0.685, 1.02), (0.69, 0.79), (0.61, 0.70), (0, 0.70)]), FRONT, 0.035); dark.add(opening(body, grille, front_mask, 0.13, (0, -1, 0)))
    low = shape(sym([(0, 0.565), (0.62, 0.565), (0.70, 0.52), (0.60, 0.405), (0, 0.40)]), FRONT, 0.03); dark.add(opening(body, low, front_mask, 0.13, (0, -1, 0)))
    duct = shape([(0.80, 0.61), (0.93, 0.61), (0.945, 0.45), (0.82, 0.44)], FRONT, 0.025); dark.add(opening(body, duct, front_mask, 0.12, (0, -1, 0)))
    F = lambda s: (lambda P: s(np.c_[P[:, 0], P[:, 0] * 0, P[:, 1]]))
    for g, z0, z1 in ((grille, 0.68, 1.03), (low, 0.39, 0.58)): trim.add(drape(honeycomb(F(g), 0.0, 0.72, z0, z1, 0.034, 0.005, 0.014, 0), ref, 'fore', 0.07))
    trim.add(slats(ref, 'fore', [0.045 + 0.09 * k for k in range(7)], 0.862, 0.295, 0.026, 0.05, 0.035)); trim.add(tube([tuple(ref.fore(x, 0.862) + Vector((0, -0.022, 0))) for x in np.linspace(0, 0.68, 14)], 0.024, 12, 'Paint2', scale=(1, 1)))
    # ---- the bed
    bed = shape(sym([(0, -0.68), (0.875, -0.68), (0.875, -2.385), (0, -2.385)]), TOP, 0.05); tub = opening(body, bed, lambda P, N: (P[:, 1] < -0.62) & (N[:, 2] > 0.12), 0.50, (0, 0, -1)); tub.slots = ['Trim']; dark.add(tub)
    for k in range(9): trim.add(box((0.045, 1.60, 0.012), (0.05 + 0.10 * k, -1.53, 0.762), 0.004, 'Trim'))
    trim.add(box((0.24, 1.06, 0.235), (0.765, -1.54, 0.87), 0.05, 'Trim', 3))
    rail = [tuple(ref.top(0.915, y) + Vector((0, 0, 0.006))) for y in np.linspace(-0.70, -2.40, 16)]; trim.add(tube(rail, 0.036, 10, 'Trim', scale=(1.0, 0.45)))
    for r, y, z in ((0.036, -0.80, 1.60), (0.030, -1.02, 1.42)): trim.add(tube(smooth_path([(0, y, z), (0.50, y, z), (0.70, y - 0.01, z - 0.05), (0.80, y - 0.04, z - 0.18), (0.84, y - 0.08, 1.24)], 28), r, 14, 'Paint2'))
    trim.add(tube(smooth_path([(0.74, -0.83, 1.53), (0.80, -1.2, 1.40), (0.86, -1.62, 1.255)], 16), 0.028, 12, 'Paint2'))
    for x in (0.22, 0.44):
        trim.add(lathe([(-0.045, 0.03), (-0.03, 0.062), (0.028, 0.072), (0.034, 0.066)], 26, 'Y', 'Trim').move(Vector((x, -0.80, 1.70)))); trim.add(lathe([(0.026, 0.066), (0.028, 0.0)], 26, 'Y', 'Reflector').move(Vector((x, -0.80, 1.70))))
    # ---- panels
    front_door = shape([(1.12, 1.16), (1.09, 1.215), (0.60, 1.60), (0.36, 1.645), (0.08, 1.652), (0.08, 0.42), (0.98, 0.42), (1.09, 0.60)], SIDE, 0.05); body.gap(front_door, mask=lambda P, N: side_mask(P, N) & (P[:, 2] < 1.185))
    rear_door = shape([(0.08, 1.652), (-0.26, 1.64), (-0.40, 1.55), (-0.42, 1.20), (-0.42, 0.42), (0.08, 0.42)], SIDE, 0.04); body.gap(rear_door, mask=lambda P, N: side_mask(P, N) & (P[:, 2] < 1.185))
    body.gap(lambda P: P[:, 1] + 0.575, 0.007, 0.012, mask=lambda P, N: (P[:, 0] > 0.60) & (P[:, 2] > 0.40))
    bonnet = shape(sym([(0, 2.37), (0.70, 2.32), (0.83, 2.0), (0.86, 1.31), (0.60, 1.30), (0, 1.315)]), TOP, 0.05); body.gap(bonnet, mask=top_mask)
    gate = shape(sym([(0, 1.30), (0.84, 1.30), (0.84, 0.675), (0, 0.675)]), FRONT, 0.02); body.gap(gate, mask=lambda P, N: rear_mask(P, N) & (P[:, 2] < 1.23))
    body.gap(lambda P: P[:, 2] - 0.66, mask=lambda P, N: (P[:, 1] > 2.16) & (N[:, 2] < 0.5)); body.gap(lambda P: P[:, 1] - 2.16, mask=lambda P, N: (P[:, 0] > 0.9) & (P[:, 2] < 0.66)); body.gap(lambda P: P[:, 2] - 0.64, mask=lambda P, N: P[:, 1] < -2.12); body.gap(lambda P: P[:, 1] + 2.12, mask=lambda P, N: (P[:, 0] > 0.9) & (P[:, 2] < 0.64))
    body.gap(shape([(-0.98, 1.06), (-0.98, 0.93), (-1.12, 0.93), (-1.12, 1.06)], SIDE, 0.025), 0.003, 0.004, mask=side_mask)
    skirt = lambda P: np.minimum(P[:, 2] - 0.40, 9); body.cut(skirt); body.paint([f for f in body.pick(skirt)], 'Trim'); arches(body, c, dark, ref); trim.add(flares(ref, c, 0.030, 0.026))
    pil = shape([(1.16, 1.20), (0.60, 1.625), (0.36, 1.655), (-0.24, 1.645), (-0.41, 1.55), (-0.45, 1.225), (0.5, 1.195)], SIDE, 0.03); black = lambda P, N: (P[:, 2] > 1.17) & (N[:, 0] > 0.3); body.cut(pil, black); body.paint([x for x in body.pick(pil, black) if body.slots[x.material_index] == 'Paint'], 'Paint2')
    vent = shape([(0.24, 2.02), (0.44, 2.0), (0.47, 1.70), (0.27, 1.71)], TOP, 0.03); dark.add(opening(body, vent, top_mask, 0.06, (0, 0.5, -1)))
    for k in range(5):
        y = 1.965 - k * 0.055; q = ref.top(0.355, y); trim.add(box((0.205, 0.044, 0.005), (0.355, y, q.z - 0.008), 0.002, 'Trim', rot=(0.45, 0, 0)))
    # ---- bars, steps, handles, exhausts
    for y in (0.20, -0.30): q = ref.side(y, 1.05); trim.add(tube(smooth_path([(q.x - 0.01, y + 0.02, 1.05), (q.x + 0.030, y, 1.052), (q.x + 0.032, y - 0.07, 1.052), (q.x + 0.030, y - 0.13, 1.052), (q.x - 0.01, y - 0.15, 1.05)], 16), 0.012, 10, 'Paint2', scale=(0.8, 1.3)))
    trim.add(tube(smooth_path([(0.93, 1.00, 0.34), (1.035, 0.92, 0.315), (1.045, 0.2, 0.31), (1.045, -0.75, 0.31), (0.93, -0.86, 0.34)], 40), 0.044, 14, 'Trim', scale=(1.3, 0.8)))
    for k in range(3): trim.add(box((0.075, 0.30, 0.006), (1.045, 0.62 - 0.62 * k, 0.347), 0.002, 'Metal'))
    b = [tuple(ref.aft(x, 0.52) + Vector((0, -0.035, 0))) for x in np.linspace(0, 0.97, 16)]; trim.add(tube(b, 0.088, 14, 'Paint2', scale=(0.62, 1.0)))
    for x in (0.62, 0.74): trim.add(exhaust(x, -2.49, 0.355, 0.045))
    trim.add(splitter(ref, 0.94, 0.03, 0.300, 0.022, material='Trim')); trim.add(mirror_pod(ref, 0.98, 1.20, 0.25, (0.118, 0.088)))
    whole = Part(material='Trim'); whole.add(wipers(ref, [((-0.52, 1.20), (0.05, 0.92)), ((0.12, 1.22), (0.60, 0.95))])); whole.add(plate(ref.aft(0.2, 0.52).y - 0.10, 0.52, 'OD 88 GLT')); whole.add(badge('GOLIATH', 0.105, ref, 0.95, 1.45)); c['whole'] = whole
    inner = headliner(S, 1.175, -0.60, 1.30, [(screen, up_mask), (door_glass, side_mask), (quarter, side_mask), (back, back_mask)])
    from zenra import finish
    return finish(c, body, ref, S, glass, lights, trim, dark, inner)
