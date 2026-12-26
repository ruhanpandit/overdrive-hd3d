"""Wheels, tyres and brakes. The axle is X and the outside face is +X. The origin is the hub."""
from kit import *

def tyre(R, width, rim_r, seg=80, brand='OVERDRIVE  R-SPEC'):
    w = width / 2; g = 0.007
    half = [(w - 0.018, rim_r - 0.004), (w - 0.004, rim_r + 0.006), (w + 0.004, rim_r + 0.022), (w + 0.007, (rim_r + R) / 2), (w + 0.002, R - 0.026), (w - 0.008, R - 0.011), (w - 0.026, R - 0.0025)]
    grooves = [0.62, 0.22]; tread = []
    for c in grooves:
        x = w * c; tread += [(x + 0.006, R - 0.001), (x + 0.0045, R - g), (x - 0.0045, R - g), (x - 0.006, R - 0.0005)]
    side = half + tread
    p = lathe([(a, r) for a, r in side] + [(-a, r) for a, r in reversed(side)], seg, 'X', 'Tyre')
    # Slots across the outer blocks.
    bm = p.bm
    for f in list(bm.faces):
        c = f.calc_center_median(); r = math.hypot(c.y, c.z)
        if r > R - 0.005 and w * 0.66 < abs(c.x) < w - 0.012:
            if int((math.atan2(c.z, c.y) + math.pi) / (2 * math.pi) * seg) % 4 == 0:
                e = bmesh.ops.inset_region(bm, faces=[f], thickness=0.004, depth=0)
                for v in f.verts:
                    k = (R - g) / math.hypot(v.co.y, v.co.z); v.co.y *= k; v.co.z *= k
    # Raised lettering on the sidewall.
    r0 = (rim_r + R) / 2 + 0.004
    for start in (0.0, math.pi):
        for i, ch in enumerate(brand):
            if ch == ' ': continue
            a = start + math.pi / 2 - (i - len(brand) / 2) * 0.0225 / r0 * 1.0
            m = Matrix.Translation((w + 0.0066, math.cos(a) * r0, math.sin(a) * r0)) @ Matrix.Rotation(a - math.pi / 2, 4, 'X') @ Matrix(((0, 0, 1, 0), (1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1)))
            p.add(text(ch, 0.026, 0.0008, 'TyreText', m))
    return p

def rim(rim_r, width, spokes=10, style='twin', dish=0.045, seg=80):
    w = width / 2; r = rim_r
    prof = [(w - 0.004, r + 0.004), (w, r), (w - 0.006, r - 0.008), (w - 0.022, r - 0.013), (w - 0.05, r - 0.02), (-w + 0.05, r - 0.028), (-w + 0.012, r - 0.012), (-w, r), (-w + 0.004, r + 0.004)]
    p = lathe(prof, seg, 'X', 'Rim', mats=['RimLip', 'RimLip', 'RimLip', 'Rim', 'Rim', 'Rim', 'Rim', 'Rim'])
    hub = w - dish - 0.012
    p.add(lathe([(hub - 0.05, 0.075), (hub - 0.004, 0.075), (hub + 0.004, 0.068), (hub + 0.004, 0.04), (hub + 0.012, 0.036), (hub + 0.014, 0.0)], 40, 'X', 'Rim', mats=['Rim', 'Rim', 'Rim', 'Trim', 'Trim']))
    for k in range(5):
        a = 2 * math.pi * k / 5
        p.add(lathe([(hub, 0.011), (hub + 0.014, 0.011), (hub + 0.017, 0.007), (hub + 0.017, 0)], 6, 'X', 'Metal').move(Vector((0, math.cos(a) * 0.055, math.sin(a) * 0.055))))
    def spoke(a0, a1, wide, thick):
        n = 9; bm = bmesh.new(); rows = []
        for i in range(n):
            t = i / (n - 1); rr = 0.055 + (r - 0.016 - 0.055) * t; a = a0 + (a1 - a0) * t
            x = hub + (w - 0.014 - hub) * (t ** 2.2) ; hw = wide * (1.25 - 0.5 * math.sin(math.pi * min(1, t * 1.05)) + 0.25 * t ** 6); th = thick * (1 - 0.35 * t)
            c, s = math.cos(a), math.sin(a); row = []
            for dx, dw in ((-th, -hw * 0.8), (-th * 0.25, -hw), (0, -hw * 0.72), (-th * 0.12, -hw * 0.3), (-th * 0.12, hw * 0.3), (0, hw * 0.72), (-th * 0.25, hw), (-th, hw * 0.8)):
                row.append(bm.verts.new((x + dx, c * rr - s * dw, s * rr + c * dw)))
            rows.append(row)
        for A, B in zip(rows, rows[1:]):
            for j in range(len(A)): bm.faces.new([A[j], A[(j + 1) % len(A)], B[(j + 1) % len(A)], B[j]])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        return Part(bm, 'Rim')
    for k in range(spokes):
        a = 2 * math.pi * k / spokes
        if style == 'twin':
            p.add(spoke(a - 0.05, a - 0.14, 0.011, 0.036)); p.add(spoke(a + 0.05, a + 0.14, 0.011, 0.036))
        elif style == 'turbine': p.add(spoke(a, a + 0.42, 0.019, 0.03))
        elif style == 'five': p.add(spoke(a - 0.02, a - 0.11, 0.022, 0.045)); p.add(spoke(a + 0.02, a + 0.11, 0.022, 0.045))
        else: p.add(spoke(a, a, 0.015, 0.04))
    a = 0.35
    p.add(tube([(w - 0.03, math.cos(a) * (r - 0.02), math.sin(a) * (r - 0.02)), (w - 0.012, math.cos(a) * (r - 0.036), math.sin(a) * (r - 0.036))], 0.0035, 8, 'Trim'))
    return p

def brakes(radius, x):
    """Disc turns with the wheel; the caliper stays with the upright. Returned separately."""
    d = lathe([(x - 0.016, 0.09), (x - 0.016, radius), (x - 0.006, radius), (x - 0.006, radius - 0.012), (x + 0.006, radius - 0.012), (x + 0.006, radius), (x + 0.016, radius), (x + 0.016, radius * 0.6), (x + 0.012, radius * 0.58), (x + 0.03, 0.08), (x + 0.03, 0.0)], 72, 'X', 'Disc',
              mats=['Disc', 'Metal', 'Gap', 'Gap', 'Gap', 'Metal', 'Disc', 'Metal', 'Metal', 'Metal'])
    bm = d.bm; gap = d.slot('Gap')
    for i in range(36):
        for j, rr in enumerate((0.68, 0.79, 0.9)):
            a = 2 * math.pi * (i + j * 0.33) / 36
            h = lathe([(x + 0.0163, 0.0035), (x + 0.0163, 0)], 6, 'X', 'Gap').move(Vector((0, math.cos(a) * radius * rr, math.sin(a) * radius * rr)))
            d.add(h)
    c = Part(material='Caliper'); n = 9; half = 0.52; rows = []
    for i in range(n):
        a = math.pi + (i / (n - 1) - 0.5) * 2 * half; e = 1 - 0.12 * abs(2 * i / (n - 1) - 1) ** 3
        rows.append([c.bm.verts.new((x + sx * e, math.cos(a) * rr, math.sin(a) * rr)) for sx, rr in ((-0.045, radius * 0.62), (0.045, radius * 0.62), (0.052, radius * 0.72), (0.05, radius * 0.98), (0.036, radius * 1.05), (-0.036, radius * 1.05), (-0.05, radius * 0.98), (-0.052, radius * 0.72))])
    for A, B in zip(rows, rows[1:]):
        for j in range(8): c.bm.faces.new([A[j], A[(j + 1) % 8], B[(j + 1) % 8], B[j]])
    c.bm.faces.new(rows[0]); c.bm.faces.new(rows[-1][::-1]); bmesh.ops.recalc_face_normals(c.bm, faces=c.bm.faces)
    bmesh.ops.bevel(c.bm, geom=[e for e in c.bm.edges if e.calc_face_angle(0) > 0.6], offset=0.004, segments=2, profile=0.6, affect='EDGES')
    c.add(tube(smooth_path([(x - 0.05, -radius * 0.7, 0.03), (x - 0.12, -radius * 0.6, 0.07), (x - 0.2, -radius * 0.3, 0.1)], 10), 0.005, 8, 'Trim'))
    return d, c
