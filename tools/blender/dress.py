"""Steps every car shares: arches, glass, lamps, openings, grilles, wheels, cabin."""
from kit import *
import wheels

side_mask = lambda P, N: (P[:, 0] > 0.45) & (N[:, 0] > 0.15)
top_mask = lambda P, N: N[:, 2] > 0.12
front_mask = lambda P, N: (P[:, 1] > 1.2) & (N[:, 1] > 0.05)
rear_mask = lambda P, N: (P[:, 1] < -1.2) & (N[:, 1] < -0.05)
sym = lambda pts: pts + [(-x, y) for x, y in reversed(pts) if x > 1e-6]

def arches(body, c, extra, ref):
    for k in ('front', 'rear'):
        h = c[k]; r = h['r'] + h.get('gap', 0.045); inner = h['x'] - h['w'] / 2 - 0.018
        cyl = circle(h['y'], h['z'] + 0.012, r)
        f = lambda P, cyl=cyl, inner=inner: np.maximum(cyl(P), inner - np.asarray(P)[:, 0])
        body.cut(f); g = body.pick(f); bmesh.ops.delete(body.bm, geom=g, context='FACES')
        bmesh.ops.delete(body.bm, geom=[v for v in body.bm.verts if not v.link_faces], context='VERTS')
        body.rim(cyl, 0.022, tol=0.006, material='Paint'); body.rim(cyl, 0.03, tol=0.05, material='Gap') if False else None
        # Liner.
        seg = 40; bm = bmesh.new(); rows = []
        for x in (inner, h['x'] + h['w'] / 2 - 0.02):
            rows.append([bm.verts.new((x, h['y'] + math.cos(t) * (r + 0.012), max(0.1, h['z'] + math.sin(t) * (r + 0.012)))) for t in np.linspace(-0.5, math.pi + 0.5, seg)])
        for i in range(seg - 1): bm.faces.new([rows[0][i], rows[0][i + 1], rows[1][i + 1], rows[1][i]])
        for v in bm.verts:
            q = ref.top(v.co.x, v.co.y)
            if q: v.co.z = min(v.co.z, q.z - 0.012)
        hub = bm.verts.new((inner, h['y'], h['z']))
        for i in range(seg - 1): bm.faces.new([rows[0][i + 1], rows[0][i], hub])
        for face in bm.faces:
            if face.normal.dot(Vector((h['x'], h['y'], h['z'])) - face.calc_center_median()) < 0: face.normal_flip()
        extra.add(Part(bm, 'Gap').solidify(0.004))

def window(body, f, mask, frit=0.035, depth=0.005, thick=0.0):
    """Cuts a pane out of the body. Returns glass, with a black border like the real thing."""
    g = body.split(f, mask, 'Glass'); body.rim(f, 0.012, material='Gap', tol=0.004)
    g.slots = ['Glass']; g.paint(g.bm.faces, 'Glass')
    if frit:
        g.cut(lambda P: f(P) + frit); g.paint(g.pick(lambda P: -(f(P) + frit)), 'Frit')
    g.offset(-depth)
    return g

def lamp(body, f, mask, lens='Lens', depth=0.09, direction=None, bowl='Trim'):
    """A lens flush with the body, with a housing behind it."""
    g = body.split(f, mask, lens); body.rim(f, 0.01, material='Gap', tol=0.004)
    g.slots = [lens]
    back = g.copy(); back.slots = [bowl]
    g.offset(-0.002)
    back.rim(f, 0, tol=0.004)
    d = Vector(direction) * depth if direction else None
    edge = {v for e in back.bm.edges if e.is_boundary for v in e.verts}
    for v in back.bm.verts:
        if v not in edge: v.co += d if d else -v.normal * depth
    return g, back

def opening(body, f, mask, depth, direction, lip='Trim', lipdepth=0.05):
    """An intake or outlet: the skin turns in and a dark duct follows."""
    g = body.split(f, mask, 'Gap'); g.slots = ['Gap']
    body.rim(f, 0.014, material='Paint', tol=0.004)
    d = Vector(direction).normalized()
    edges = [e for e in g.bm.edges if e.is_boundary and max(abs(v.co.x) for v in e.verts) > 1e-4]  # not the mirror seam
    r = bmesh.ops.extrude_edge_only(g.bm, edges=edges)['geom']
    new = {v for v in r if isinstance(v, bmesh.types.BMVert)}
    for v in g.bm.verts:
        if v not in new: v.co += d * depth
    for v in new: v.co += d * 0.004
    g.bm.normal_update()
    return g

def wheel_set(c, obs):
    out = []
    for k in ('front', 'rear'):
        h = c[k]; rr = h['rim']
        t = wheels.tyre(h['r'], h['w'], rr); t.add(wheels.rim(rr, h['w'], *c['rim_style']))
        d, cal = wheels.brakes(rr - 0.028, -0.01); t.add(d)
        if k == 'rear': cal.move(Matrix.Rotation(math.pi, 4, 'X'))
        out.append((k, t, cal))
    return out

def seat(x, y, z, colour='Leather', accent='Alcantara', stitch='Stitch'):
    """A one-piece bucket: a lofted shell with raised bolsters."""
    prof = [(0.36, 0.13), (0.30, 0.165), (0.12, 0.135), (-0.05, 0.10), (-0.14, 0.12), (-0.20, 0.22), (-0.25, 0.38), (-0.295, 0.54), (-0.325, 0.66), (-0.345, 0.76), (-0.36, 0.85), (-0.366, 0.885)]
    wid = [0.20, 0.235, 0.245, 0.24, 0.235, 0.235, 0.255, 0.265, 0.235, 0.15, 0.13, 0.10]
    bol = [0.02, 0.055, 0.075, 0.07, 0.07, 0.09, 0.11, 0.10, 0.06, 0.03, 0.02, 0.01]
    net = []
    P = np.array(prof); T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True)
    for (py, pz), t, w, b in zip(prof, T, wid, bol):
        nrm = np.array([t[1], -t[0]]); nrm = nrm if nrm[1] > 0 or nrm[0] > 0 else -nrm
        row = []
        for fx, fb in ((0, 0), (0.35, 0.02), (0.62, 0.25), (0.82, 1.0), (0.97, 0.92), (1.02, 0.3), (0.98, -0.45), (0.7, -0.6), (0.3, -0.6), (0, -0.6)):
            o = fb * b if fb > 0 else fb * 0.09
            row.append((fx * w, py + nrm[0] * o, pz + nrm[1] * o))
        net.append(row)
    S = loft(net, 56, 40); s = grid_mesh(S, colour)
    if s.bm.faces and sum(f.normal.dot(f.calc_center_median() - Vector((0, -0.1, 0.35))) for f in s.bm.faces) < 0: bmesh.ops.reverse_faces(s.bm, faces=s.bm.faces)
    s.bm.normal_update()
    s.gap(lambda P: np.abs(P[:, 0]) - 0.135, 0.005, 0.004, lambda P, N: (N[:, 1] + N[:, 2] > 0.3), stitch)
    s.paint(s.pick(lambda P: np.abs(P[:, 0]) - 0.132, lambda P, N: (N[:, 1] + N[:, 2] > 0.3)), accent)
    for q in (0.18, 0.06): s.gap(lambda P, q=q: P[:, 1] - q, 0.004, 0.004, lambda P, N: (np.abs(P[:, 0]) < 0.135) & (N[:, 2] > 0.5), 'Gap')
    for q in (0.3, 0.42, 0.54): s.gap(lambda P, q=q: P[:, 2] - q, 0.004, 0.004, lambda P, N: (np.abs(P[:, 0]) < 0.135) & (N[:, 1] > 0.4), 'Gap')
    s.mirror()
    for sx in (-0.085, 0.085):
        s.add(tube(smooth_path([(sx * 1.1, -0.36, 0.73), (sx, -0.285, 0.68), (sx, -0.2, 0.45), (sx * 0.9, -0.12, 0.27), (sx * 0.3, -0.05, 0.2)], 20), 0.024, 8, 'Belt', scale=(1, 0.12)))
    s.add(box((0.055, 0.02, 0.05), (0, -0.045, 0.205), 0.006, 'Metal'))
    s.move(Vector((x, y, z)))
    return s

def steering_wheel(r=0.165):
    """Its axis is Y, facing the driver at -Y."""
    pts = []
    for i in range(64):
        a = 2 * math.pi * i / 64; x, z = math.cos(a) * r, math.sin(a) * r
        z = max(z, -r * 0.78 - 0.12 * (z + r * 0.78) ** 2) ; pts.append((x, 0, z))
    pts = smooth_path(pts[::2], 72, True)
    p = tube(pts, 0.0155, 14, 'Alcantara', closed=True)
    p.add(box((0.012, 0.034, 0.034), (0, 0, r), 0.004, 'Stitch'))
    hub = prism(rounded([(-0.07, -0.055), (0.07, -0.055), (0.085, 0.035), (0.04, 0.055), (-0.04, 0.055), (-0.085, 0.035)], 0.018), -0.022, 0.03, 'Y', 'Leather', 0.006); p.add(hub)
    for sx in (-1, 1):
        p.add(prism([(sx * 0.07, 0.02), (sx * (r - 0.008), 0.03), (sx * (r - 0.008), 0.0), (sx * 0.07, -0.025)][::sx], -0.006, 0.008, 'Y', 'Carbon', 0.003))
        for i, (bx, bz) in enumerate(((0.095, 0.012), (0.095, -0.006), (0.118, 0.014))):
            p.add(lathe([(-0.013, 0.0), (-0.013, 0.006), (-0.004, 0.0065)], 14, 'Y', ('LampRed', 'Metal', 'LampAmber')[i] if sx > 0 else 'Metal').move(Vector((sx * bx, 0, bz))))
        p.add(prism(rounded([(sx * 0.1, 0.035), (sx * 0.15, 0.06), (sx * 0.155, 0.0), (sx * 0.11, -0.03)][::sx], 0.01), 0.03, 0.034, 'Y', 'Carbon', 0.001))
    p.add(prism([(-0.014, -0.05), (0.014, -0.05), (0.012, -r * 0.8), (-0.012, -r * 0.8)][::-1], -0.004, 0.006, 'Y', 'Metal', 0.002))
    p.add(tube([(0, 0.03, 0), (0, 0.24, 0)], 0.026, 16, 'Trim'))
    return p

def cabin(c, body_ref, S):
    """Tub, dash, console, seats. Left-hand drive."""
    k = c['cabin']; y0, y1, w, zf, zd, yd = k['rear'], k['front'], k['width'], k['floor'], k['dash_z'], k['dash_y']
    p = Part(material='Trim')
    p.add(box((2 * w, y1 - y0, 0.03), (0, (y0 + y1) / 2, zf), 0.01, 'Carpet'))
    p.add(box((2 * w, 0.04, k['back_z'] - zf), (0, y0, (zf + k['back_z']) / 2), 0.015, 'Alcantara'))
    # Dash: a lofted beam with a hood over the instruments.
    net = []
    for x in np.linspace(-w - 0.06, w + 0.06, 15):
        hump = 0.045 * math.exp(-((x + k['seat_x']) / 0.19) ** 2); edge = 0.06 * (abs(x) / w) ** 3
        yy = yd - edge * 0.5
        net.append([(x, y, z) for y, z in ((min(yd + 0.62, k.get('dash_end', 9)), zd - 0.10 + k.get('dash_rise', 0)), (yd + 0.24, zd - 0.02 + k.get('dash_rise', 0) * 0.4), (yd + 0.12, zd + 0.01 + hump), (yy + 0.015, zd + 0.012 + hump), (yy - 0.022, zd - 0.012 + hump), (yy + 0.03, zd - 0.05), (yy + 0.075, zd - 0.14), (yy + 0.03, zd - 0.185), (yy + 0.05, zd - 0.26), (yy + 0.22, zd - 0.33), (yy + 0.4, zd - 0.36))])
    d = grid_mesh(loft(net, 90, 44, False), 'Leather')
    if sum(f.normal.z for f in d.bm.faces if f.calc_center_median().z > zd - 0.02) < 0: bmesh.ops.reverse_faces(d.bm, faces=d.bm.faces)
    d.bm.normal_update()
    for v in d.bm.verts:
        q = body_ref.top(abs(v.co.x), v.co.y)
        if q: v.co.z = min(v.co.z, q.z - 0.02)
    low = lambda P: np.maximum(P[:, 2] - (zd - 0.165), (zd - 0.2) - P[:, 2])
    d.gap(lambda P: P[:, 2] - (zd - 0.165), 0.004, 0.004, lambda P, N: N[:, 1] < 0, 'Stitch'); d.gap(lambda P: P[:, 2] - (zd - 0.2), 0.004, 0.004, lambda P, N: N[:, 1] < 0, 'Gap')
    d.paint(d.pick(low, lambda P, N: N[:, 1] < 0), 'Carbon')
    p.add(d)
    sx = -k['seat_x']
    # Instruments, centre screen, vents.
    p.add(box((0.29, 0.02, 0.105), (sx, yd + 0.035, zd - 0.035), 0.012, 'Trim', rot=(-0.2, 0, 0)))
    p.add(box((0.268, 0.004, 0.088), (sx, yd + 0.0235, zd - 0.0335), 0.001, 'ScreenCluster', 1, rot=(-0.2, 0, 0)))
    p.add(box((0.25, 0.018, 0.15), (0, yd - 0.005, zd - 0.115), 0.012, 'Trim', rot=(-0.28, 0, 0)))
    p.add(box((0.232, 0.004, 0.132), (0, yd - 0.0148, zd - 0.112), 0.001, 'ScreenCentre', 1, rot=(-0.28, 0, 0)))
    for vx in (-w + 0.07, sx + 0.24, w - 0.07, w - 0.32):
        p.add(box((0.11, 0.03, 0.05), (vx, yd + 0.05, zd - 0.085), 0.01, 'Gap'))
        for j in range(4): p.add(box((0.1, 0.012, 0.0025), (vx, yd + 0.034, zd - 0.102 + j * 0.011), 0.001, 'Metal', 1, rot=(0.3, 0, 0)))
    # Tunnel and console.
    p.add(box((0.24, yd - y0, 0.2), (0, (yd + y0) / 2 + 0.05, zf + 0.09), 0.05, 'Leather', 4))
    p.add(box((0.15, 0.42, 0.012), (0, yd - 0.28, zf + 0.195), 0.005, 'Carbon'))
    for j in range(5): p.add(lathe([(0.0, 0.012), (0.02, 0.012), (0.024, 0.009), (0.024, 0)], 18, 'Z', 'Metal').move(Vector((-0.045 + 0.0225 * j, yd - 0.13, zf + 0.2))))
    p.add(box((0.034, 0.075, 0.03), (0, yd - 0.24, zf + 0.215), 0.012, 'Metal', 3)); p.add(box((0.07, 0.11, 0.004), (0, yd - 0.4, zf + 0.203), 0.001, 'Gap'))
    for s in (-1, 1):
        # Door card, armrest, pull, speaker.
        p.add(box((0.05, 0.95, zd - 0.06 - zf), (s * (w + 0.03), yd - 0.42, (zf + zd - 0.06) / 2), 0.02, 'Leather', 3))
        p.add(box((0.075, 0.5, 0.045), (s * (w - 0.02), yd - 0.52, zd - 0.24), 0.018, 'Alcantara', 3)); p.add(box((0.02, 0.62, 0.05), (s * (w - 0.001), yd - 0.42, zd - 0.15), 0.008, 'Carbon'))
        p.add(tube(smooth_path([(s * (w - 0.005), yd - 0.3, zd - 0.12), (s * (w - 0.05), yd - 0.36, zd - 0.13), (s * (w - 0.05), yd - 0.5, zd - 0.15), (s * (w - 0.005), yd - 0.56, zd - 0.16)], 14), 0.009, 8, 'Metal'))
        p.add(lathe([(0, 0.07), (0.008, 0.068), (0.004, 0.06), (0.006, 0.0)], 28, 'X', 'Mesh').move(Matrix.Translation((s * (w + 0.003), yd - 0.08, zf + 0.13)) @ Matrix.Rotation(math.pi if s > 0 else 0, 4, 'Z')))
        p.add(seat(s * k['seat_x'], k['seat_y'], zf + 0.0))
    for i, px in enumerate((0.02, 0.13)):
        p.add(box((0.055 if i else 0.075, 0.012, 0.11), (sx + px, yd + 0.38, zf + 0.13), 0.004, 'Metal', rot=(-0.35, 0, 0))); p.add(tube([(sx + px, yd + 0.38, zf + 0.15), (sx + px, yd + 0.48, zf + 0.3)], 0.008, 8, 'Trim'))
    return p

def headliner(S, zmin, y0, y1, holes, inset=0.03):
    """The lining of pillars and roof: the smooth, uncut skin moved inwards, with the glass areas cut out of it."""
    q = grid_mesh(S, 'Alcantara')
    if sum(f.normal.dot(f.calc_center_median() - Vector((0, 0, 0.5))) for f in q.bm.faces) < 0: bmesh.ops.reverse_faces(q.bm, faces=q.bm.faces); q.bm.normal_update()
    box_ = lambda P: np.maximum(zmin - P[:, 2], np.maximum(y0 - P[:, 1], P[:, 1] - y1))
    def trim(f, mask=None, inside=True):
        q.cut(f, mask); g = q.pick(f if inside else (lambda P: -f(P)), mask); bmesh.ops.delete(q.bm, geom=g, context='FACES')
        bmesh.ops.delete(q.bm, geom=[v for v in q.bm.verts if not v.link_faces], context='VERTS'); q.bm.normal_update()
    trim(box_, inside=False)
    for f, mask in holes: trim(lambda P, f=f: f(P) + 0.006, mask)
    # Scraps that the cuts leave behind.
    left = set(q.bm.faces)
    while left:
        part, todo = set(), [left.pop()]
        while todo:
            f = todo.pop(); part.add(f)
            for e in f.edges:
                for g in e.link_faces:
                    if g in left: left.discard(g); todo.append(g)
        if len(part) < 60: bmesh.ops.delete(q.bm, geom=list(part), context='FACES')
    bmesh.ops.delete(q.bm, geom=[v for v in q.bm.verts if not v.link_faces], context='VERTS')
    # The cut edges come out ragged where a cut crosses the grid; from the driver's seat they are the outline of the pillars.
    # Smoothing folds a few small triangles, so the way outwards is taken from the skin before it.
    q.bm.normal_update(); out = {v: v.normal.copy() for v in q.bm.verts}
    for _ in range(40):
        near = {v: [e.other_vert(v) for e in v.link_edges if len(e.link_faces) == 1] for v in q.bm.verts if any(len(e.link_faces) == 1 for e in v.link_edges)}
        to = {v: v.co.lerp((n[0].co + n[1].co) / 2, 0.5) for v, n in near.items() if len(n) == 2 and abs(v.co.x) > 1e-4}
        for v, co in to.items(): v.co = co
    for v, n in out.items():
        x = v.co.x; v.co -= n * inset
        if abs(x) < 1e-5: v.co.x = 0
    bmesh.ops.reverse_faces(q.bm, faces=q.bm.faces); q.solidify(0.018, {v: -n for v, n in out.items()})
    return q


# ---------------------------------------------------------------- fittings (right half unless said)

def on(points, inset, ref):
    """Moves surface points inwards along the surface normal."""
    out = []
    for p in points:
        if p is None: continue
        n = ref.normal(p)[0]; out.append(np.array(p) - np.array(n) * inset)
    return out

def light_strip(points, ref, inset=0.014, r=0.006, material='LampWhite', n=26):
    return tube(smooth_path(on(points, inset, ref), n), r, 8, material)

def projector(at, d, r=0.036, material='LampWhite'):
    """A lamp unit: bezel, reflector bowl, glass ball. d is the way it faces."""
    p = lathe([(0.0, r * 1.18), (0.006, r * 1.2), (0.007, r * 1.05), (0.0, r), (-0.03, r * 0.72), (-0.045, r * 0.3), (-0.046, 0)], 32, 'X', 'Reflector', mats=['Trim', 'Chrome', 'Chrome', 'Reflector', 'Reflector', material])
    p.add(lathe([(-0.018, r * 0.78), (-0.004, r * 0.68), (0.004, r * 0.45), (0.0075, r * 0.2), (0.008, 0)], 32, 'X', 'Lens'))
    q = Vector((1, 0, 0)).rotation_difference(Vector(d))
    return p.move(Matrix.Translation(at) @ q.to_matrix().to_4x4())

def splitter(ref, x1, lip=0.045, z=0.1, t=0.016, back=0.35, material='Carbon'):
    edge = []
    for x in np.linspace(0, x1, 24):
        p = ref.fore(x, z + 0.075)
        if p: edge.append((x, p.y + lip * (1 - 0.35 * (x / x1) ** 3)))
    pts = edge + [(x1 + 0.012, edge[-1][1] - 0.05), (x1 + 0.012, edge[-1][1] - back), (0, edge[-1][1] - back)]
    p = prism(pts, z - t, z, 'Z', material, 0.004)
    p.add(box((0.012, back * 0.8, 0.07), (x1 + 0.008, edge[-1][1] - back * 0.55, z + 0.025), 0.005, material))
    return p

def diffuser(y0, y1, x1, z0, z1, fins=(0.0, 0.2, 0.4, 0.6), material='Carbon'):
    """y0 is the front edge at z0; it climbs to z1 at the tail, y1."""
    p = Part(material=material); bm = p.bm
    rows = [[bm.verts.new((x, y0 + (y1 - y0) * t, z0 + (z1 - z0) * t ** 1.5)) for x in (0, x1 * 0.5, x1)] for t in np.linspace(0, 1, 9)]
    for a, b in zip(rows, rows[1:]):
        for j in range(2): bm.faces.new([a[j], a[j + 1], b[j + 1], b[j]])
    bm.normal_update()
    if rows[0] and list(bm.faces)[0].normal.z > 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
    p.solidify(0.008)
    up = lambda t: z0 + (z1 - z0) * t ** 1.5; Y = lambda t: y0 + (y1 - y0) * t; T = np.linspace(0.35, 1, 4); deep = 0.36 * (z1 - z0)
    for x in list(fins) + [x1 - 0.006]:  # low strakes that end inside the tunnel, and a wall at each side
        k = 1.5 if x > fins[-1] else 1; o = [(Y(t), up(t) + 0.004) for t in T] + [(Y(t), up(t) - k * deep * min(1, (t - 0.35) * 2.4) - 0.002) for t in T[::-1]]; p.add(prism(o, x - 0.004, x + 0.004, 'X', material, 0))
    # A dark valance closes the gap between the tunnel and the bumper.
    p.add(prism([(y1 + 0.02, z1 - 0.004), (y1 + 0.012, z1 + 0.014), (y1 + 0.09, z1 + 0.16), (y1 + 0.16, z1 + 0.16), (y1 + 0.10, z1 - 0.004)], 0, x1 + 0.06, 'X', 'Gap', 0))
    return p

def exhaust(x, y, z, r=0.045):
    return lathe([(0.03, r - 0.006), (0.004, r - 0.003), (-0.003, r + 0.001), (-0.004, r + 0.006), (0.004, r + 0.011), (0.16, r + 0.011), (0.16, r - 0.002), (0.03, r - 0.006), (0.03, 0)], 36, 'Y', 'Metal', mats=['Gap', 'Metal', 'Chrome', 'Chrome', 'Metal', 'Metal', 'Gap', 'Gap']).move(Vector((x, y, z)))

def airfoil(chord, thick, camber, n=14):
    """Upside-down wing section as (y, z), leading edge at +y."""
    up, lo = [], []
    for i in range(n + 1):
        t = 0.5 - 0.5 * math.cos(math.pi * i / n); h = 5 * thick * (0.2969 * math.sqrt(t) - 0.126 * t - 0.3516 * t * t + 0.2843 * t ** 3 - 0.1015 * t ** 4); c = -camber * 4 * t * (1 - t)
        up.append((-t * chord, (c + h) * chord)); lo.append((-t * chord, (c - h) * chord))
    return up + lo[::-1][1:-1]

def wing(half, y, z, chord, tilt=0.12, plate=0.12, stand_x=0.45, stand_to=None, material='Carbon', sweep=0.06, drop=0.02):
    sec = np.array(airfoil(chord, 0.11, 0.055)); c, s = math.cos(-tilt), math.sin(-tilt); sec = sec @ np.array([[c, s], [-s, c]])
    bm = bmesh.new(); rows = []
    for x in np.linspace(0, half, 12):
        t = x / half; rows.append([bm.verts.new((x, y + a - sweep * t ** 2, z + b - drop * t ** 3)) for a, b in sec])
    n = len(sec)
    for A, B in zip(rows, rows[1:]):
        for j in range(n): bm.faces.new([A[j], A[(j + 1) % n], B[(j + 1) % n], B[j]])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if sum(f.normal.z for f in bm.faces if f.calc_center_median().z > z) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
    p = Part(bm, material)
    if plate: p.add(prism(rounded([(y + 0.03 - sweep, z + 0.035), (y - chord * 1.06 - sweep, z + 0.075), (y - chord * 1.1 - sweep, z - plate), (y - 0.02 - sweep, z - plate * 0.75)], 0.03), half - 0.004, half + 0.006, 'X', material, 0.002))
    if stand_to:
        a, b, zz = stand_to
        p.add(prism(rounded([(y - chord * 0.2, z - 0.005), (y - chord * 0.72, z + 0.0), (b, zz), (a, zz)], 0.01), stand_x - 0.007, stand_x + 0.007, 'X', 'Metal' if material == 'Carbon' else material, 0.003))
    return p

def mirror_pod(ref, y, z, out=0.2, size=(0.108, 0.052), paint='Paint2'):
    base = ref.side(y, z); at = Vector((base.x + out, y - 0.03, z + 0.055)); w, h = size
    net = []
    for t, k in ((0, 0.0), (0, 0.45), (0.02, 0.78), (0.06, 0.96), (0.1, 1.0), (0.125, 1.0)):
        net.append([(at.x + math.cos(a) * w * k * (1.0 if math.cos(a) > 0 else 1.12), at.y + 0.095 - t, at.z + (abs(math.sin(a)) ** 0.8) * math.copysign(1, math.sin(a)) * h * k) for a in np.linspace(-math.pi, math.pi, 21)])
    p = grid_mesh(loft(net, 18, 44, False), paint)
    if sum(f.normal.dot(f.calc_center_median() - at) for f in p.bm.faces) < 0: bmesh.ops.reverse_faces(p.bm, faces=p.bm.faces); p.bm.normal_update()
    ring = lambda k, yy, bm: [bm.verts.new((at.x + math.cos(a) * w * k * (1.0 if math.cos(a) > 0 else 1.12), yy, at.z + (abs(math.sin(a)) ** 0.8) * math.copysign(1, math.sin(a)) * h * k)) for a in np.linspace(-math.pi, math.pi, 40, endpoint=False)]
    bm = bmesh.new(); a, b, c = ring(0.995, at.y - 0.03, bm), ring(0.93, at.y - 0.032, bm), ring(0.92, at.y - 0.024, bm)
    for A, B in ((a, b), (b, c)):
        for i in range(40): bm.faces.new([A[i], A[(i + 1) % 40], B[(i + 1) % 40], B[i]])
    f = bm.faces.new(c); bm.normal_update(); q = Part(bm, 'Trim'); q.paint([f], 'Mirror')
    if f.normal.y > 0: bmesh.ops.reverse_faces(bm, faces=bm.faces); bm.normal_update()
    p.add(q)
    p.add(tube(smooth_path([(base.x - 0.03, y + 0.02, z - 0.02), (base.x + out * 0.45, y + 0.01, z + 0.012), (at.x - w * 0.4, y - 0.005, at.z - h * 0.7)], 10), 0.02, 12, paint, scale=(1, 0.42)))
    return p

def wipers(ref, pivots, length=0.5):
    p = Part(material='Trim')
    for (x, y), (tx, ty) in pivots:
        P = []
        for t in np.linspace(0, 1, 10):
            q = ref.top(abs(x + (tx - x) * t), y + (ty - y) * t); n = ref.normal(q)[0]; q = q + n * (0.016 + 0.018 * math.sin(math.pi * min(1, t * 1.4)) * (1 - t)); P.append((q.x * (1 if x + (tx - x) * t >= 0 else -1), q.y, q.z))
        p.add(tube(P, 0.006, 6, 'Trim', scale=(1.2, 0.6))); m = P[6]
        d = (np.array(P[-1]) - np.array(P[0])); d = d / np.linalg.norm(d); B = []
        for t in np.linspace(-0.5, 0.5, 14):
            xx, yy = P[-1][0] + d[0] * t * length * 0.62, P[-1][1] + d[1] * t * length * 0.62
            q = ref.top(abs(xx), yy); 
            if q: q = q + ref.normal(q)[0] * 0.008; B.append((math.copysign(q.x, xx), q.y, q.z))
        p.add(tube(B, 0.0065, 6, 'Trim', scale=(0.7, 1.2)))
    return p

def plate(y, z, label, tilt=0.0, face=-1):
    """Number plate, centred. face -1 is the tail."""
    p = box((0.42, 0.006, 0.105), (0, 0, 0), 0.004, 'Plate')
    r = Matrix(((1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1))) if face < 0 else Matrix(((-1, 0, 0, 0), (0, 0, 1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))
    p.add(text(label, 0.064, 0.0008, 'Gap', Matrix.Translation((0, face * 0.0035, 0)) @ r, 1.08)); p.add(box((0.445, 0.008, 0.128), (0, -face * 0.004, 0), 0.004, 'Trim'))
    return p.move(Matrix.Translation((0, y, z)) @ Matrix.Rotation(tilt, 4, 'X'))

def badge(label, size, ref, z, spacing=1.5):
    """Raised letters across the tail, following its curve. Whole car."""
    p = Part(material='Chrome'); w = size * 0.72 * spacing
    for i, ch in enumerate(label):
        x = (i - (len(label) - 1) / 2) * w; q = ref.aft(abs(x), z); n = ref.normal(q)[0]
        nx = Vector((math.copysign(n.x, x) if x else 0, n.y, n.z)); right = Vector((0, 0, 1)).cross(nx).normalized(); up = nx.cross(right)
        m = Matrix((right, up, nx)).transposed().to_4x4()
        p.add(text(ch, size, 0.002, 'Chrome', Matrix.Translation((x, q.y, q.z)) @ m))
    return p

def drape(g, ref, how, inset):
    """Moves a flat grille so it follows the skin, inset from it."""
    for v in g.bm.verts:
        q = getattr(ref, how)(v.co.x, v.co.z)
        if q: v.co.y += q.y + (-inset if how == 'fore' else inset)
    g.bm.normal_update()
    if how == 'aft': g.move(Matrix.Identity(4))
    return g

def line(points, half, plane=SIDE):
    """A band along an open polyline, as an outline function."""
    A = np.asarray(points, float); B = A[1:]; A = A[:-1]; D = B - A; L = (D ** 2).sum(1)
    def f(P):
        p = np.asarray(P)[:, list(plane)]; w = p[:, None] - A[None]; t = np.clip((w * D[None]).sum(2) / L, 0, 1); return np.sqrt(((w - t[..., None] * D[None]) ** 2).sum(2)).min(1) - half
    return f

def flares(ref, c, r=0.03, grow=0.035, material='Trim'):
    """Wheel arch mouldings that follow the skin."""
    p = Part(material=material)
    for k in ('front', 'rear'):
        h = c[k]; R = h['r'] + h.get('gap', 0.045) + grow; pts = []
        for t in np.linspace(-0.10, math.pi + 0.10, 40):
            y, z = h['y'] + math.cos(t) * R, h['z'] + 0.012 + math.sin(t) * R; q = ref.side(y, z)
            if q: pts.append((q.x + r * 0.15, y, z))
        p.add(tube(pts, r, 10, material, scale=(1.0, 1.25)))
    return p

def slats(ref, how, xs, z, h, w, d, inset, material='Chrome', lean=0.0):
    """Upright bars that follow a grille opening."""
    p = Part(material=material)
    for x in xs:
        q = getattr(ref, how)(x, z)
        if q: p.add(box((w, d, h), (x, q.y + (-inset if how == 'fore' else inset), z), min(w, d) * 0.3, material, rot=(lean, 0, 0)))
    return p
