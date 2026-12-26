"""Modelling helpers for the cars. X right, Y forward, Z up, metres, ground at z = 0.
Bodies are uniform cubic B-spline surfaces. Openings, lamps and panel gaps are cut into them along signed
distance outlines, so every edge is real geometry with a smooth, exact contour."""
import math
import bpy, bmesh
import numpy as np
from mathutils import Vector, Matrix

MATS = {}
def mat(name, color=(0.5, 0.5, 0.5), metal=0.0, rough=0.5, coat=0.0, emit=0.0, alpha=1.0, trans=0.0):
    if name in MATS: return MATS[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes.get('Principled BSDF')
    b.inputs['Base Color'].default_value = (*color, 1)
    b.inputs['Metallic'].default_value = metal
    b.inputs['Roughness'].default_value = rough
    if 'Coat Weight' in b.inputs: b.inputs['Coat Weight'].default_value = coat
    if 'Coat Roughness' in b.inputs: b.inputs['Coat Roughness'].default_value = 0.03
    if emit and 'Emission Color' in b.inputs:
        b.inputs['Emission Color'].default_value = (*color, 1)
        b.inputs['Emission Strength'].default_value = emit
    if trans and 'Transmission Weight' in b.inputs: b.inputs['Transmission Weight'].default_value = trans
    b.inputs['Alpha'].default_value = alpha
    MATS[name] = m
    return m

def standard_materials(paint=(0.35, 0.02, 0.03)):
    mat('Paint', paint, 0.6, 0.35, 1.0)
    mat('Paint2', (0.012, 0.012, 0.014), 0.2, 0.3, 1.0)
    mat('Gap', (0.008, 0.008, 0.008), 0, 0.8)
    mat('Trim', (0.018, 0.018, 0.019), 0, 0.55)
    mat('Carbon', (0.02, 0.02, 0.022), 0.1, 0.35, 0.8)
    mat('Glass', (0.03, 0.035, 0.035), 0, 0.02, 0, 0, 0.45)
    mat('Lens', (0.9, 0.9, 0.9), 0, 0.02, 0, 0, 0.12)
    mat('LensRed', (0.35, 0.004, 0.004), 0, 0.05, 0, 0, 0.75)
    mat('Chrome', (0.75, 0.75, 0.76), 1, 0.08)
    mat('Reflector', (0.82, 0.82, 0.82), 1, 0.12)
    mat('LampWhite', (1, 0.95, 0.88), 0, 0.3, 0, 6)
    mat('LampRed', (1, 0.02, 0.01), 0, 0.3, 0, 4)
    mat('LampAmber', (1, 0.32, 0.02), 0, 0.3, 0, 1)
    mat('Mesh', (0.01, 0.01, 0.01), 0.3, 0.45)
    mat('Tyre', (0.022, 0.022, 0.023), 0, 0.85)
    mat('Rim', (0.16, 0.165, 0.17), 1, 0.28)
    mat('RimLip', (0.6, 0.6, 0.62), 1, 0.16)
    mat('Disc', (0.36, 0.35, 0.34), 1, 0.38)
    mat('Caliper', (0.55, 0.32, 0.01), 0.1, 0.35, 0.6)
    mat('Metal', (0.3, 0.3, 0.31), 1, 0.35)
    mat('Leather', (0.03, 0.028, 0.027), 0, 0.62)
    mat('Alcantara', (0.022, 0.022, 0.024), 0, 0.95)
    mat('Stitch', (0.45, 0.05, 0.04), 0, 0.8)
    mat('Belt', (0.35, 0.02, 0.02), 0, 0.75)
    mat('Screen', (0.05, 0.12, 0.2), 0, 0.1, 0, 1.2)
    mat('Carpet', (0.012, 0.012, 0.013), 0, 0.95)
    mat('Frit', (0.006, 0.006, 0.006), 0, 0.12)
    mat('ScreenCluster', (0.05, 0.12, 0.2), 0, 0.1, 0, 0.8)
    mat('ScreenCentre', (0.05, 0.12, 0.2), 0, 0.1, 0, 0.8)
    mat('Mirror', (0.8, 0.8, 0.8), 1, 0.02)
    mat('Plate', (0.8, 0.8, 0.78), 0, 0.4)

# ---------------------------------------------------------------- surfaces

def curve(keys):
    """Smooth (monotone cubic) function through (y, value) keys."""
    k = sorted(keys)
    x = np.array([a for a, _ in k], float); v = np.array([b for _, b in k], float)
    h = np.diff(x); s = np.diff(v) / h
    m = np.zeros_like(v)
    m[0], m[-1] = s[0], s[-1]
    for i in range(1, len(v) - 1):
        if s[i - 1] * s[i] > 0:
            w1, w2 = 2 * h[i] + h[i - 1], h[i] + 2 * h[i - 1]
            m[i] = (w1 + w2) / (w1 / s[i - 1] + w2 / s[i])
    def f(q):
        q = np.clip(np.asarray(q, float), x[0], x[-1])
        i = np.clip(np.searchsorted(x, q, side='right') - 1, 0, len(h) - 1)
        t = (q - x[i]) / h[i]
        return ((2*t**3 - 3*t**2 + 1) * v[i] + (t**3 - 2*t**2 + t) * h[i] * m[i] + (-2*t**3 + 3*t**2) * v[i+1] + (t**3 - t**2) * h[i] * m[i+1])
    return f

def bspline_matrix(n_ctrl, u):
    """Rows of basis weights for uniform cubic B-spline with doubled phantom ends (n_ctrl includes phantoms)."""
    spans = n_ctrl - 3
    t = np.clip(u * spans, 0, spans - 1e-9)
    i = t.astype(int); f = t - i
    W = np.zeros((len(u), n_ctrl))
    b = [(1 - f)**3 / 6, (3*f**3 - 6*f**2 + 4) / 6, (-3*f**3 + 3*f**2 + 3*f + 1) / 6, f**3 / 6]
    r = np.arange(len(u))
    for k in range(4): W[r, i + k] += b[k]
    return W

def loft(net, nu, nv, mirror_v=True):
    """net[station][point] -> surface grid [nu][nv]. Points run from the bottom centre round to the top centre.
    With mirror_v the ends are reflected in X = 0, so the two halves meet smoothly."""
    P = np.array(net, float)
    head, tail = 2 * P[0] - P[1], 2 * P[-1] - P[-2]
    P = np.concatenate([head[None], P, tail[None]])
    flip = np.array([-1, 1, 1])
    a = P[:, 1] * flip if mirror_v else 2 * P[:, 0] - P[:, 1]
    b = P[:, -2] * flip if mirror_v else 2 * P[:, -1] - P[:, -2]
    P = np.concatenate([a[:, None], P, b[:, None]], 1)
    # Even spacing along the surface: sample finely, then pick by arc length.
    fu, fv = np.linspace(0, 1, 400), np.linspace(0, 1, 300)
    S = np.einsum('ai,bj,ijk->abk', bspline_matrix(P.shape[0], fu), bspline_matrix(P.shape[1], fv), P)
    du = np.linalg.norm(np.diff(S, axis=0), axis=2).max(1) + 1e-6
    dv = np.linalg.norm(np.diff(S, axis=1), axis=2).max(0) + 1e-6
    cu, cv = np.concatenate([[0], np.cumsum(du)]), np.concatenate([[0], np.cumsum(dv)])
    uu, vv = np.interp(np.linspace(0, cu[-1], nu), cu, fu), np.interp(np.linspace(0, cv[-1], nv), cv, fv)
    S = np.einsum('ai,bj,ijk->abk', bspline_matrix(P.shape[0], uu), bspline_matrix(P.shape[1], vv), P)
    if mirror_v: S[:, 0, 0] = 0; S[:, -1, 0] = 0
    return S

def grid_mesh(S, material, flip=False):
    bm = bmesh.new()
    V = [[bm.verts.new(p) for p in row] for row in S]
    for i in range(len(V) - 1):
        for j in range(len(V[0]) - 1):
            q = [V[i][j], V[i + 1][j], V[i + 1][j + 1], V[i][j + 1]]
            try: bm.faces.new(q[::-1] if flip else q)
            except ValueError: pass
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.dissolve_degenerate(bm, dist=1e-6, edges=bm.edges)
    return Part(bm, material)

class Reference:
    """The uncut surface, for its exact normals. Covers the right half, and answers for the left by symmetry."""
    def __init__(self, S, flip=False):
        from mathutils.bvhtree import BVHTree
        n = np.cross(np.gradient(S, axis=0), np.gradient(S, axis=1)); n /= np.linalg.norm(n, axis=2, keepdims=True) + 1e-12
        if flip: n = -n
        a, b = S.shape[:2]; V = S.reshape(-1, 3); self.N = n.reshape(-1, 3); self.V = V; F = []
        for i in range(a - 1):
            for j in range(b - 1):
                q = i * b + j; F += [(q, q + b, q + b + 1), (q, q + b + 1, q + 1)]
        self.F = F; self.tree = BVHTree.FromPolygons([tuple(v) for v in V], F, all_triangles=True)
    def hit(self, at, d):
        p = self.tree.ray_cast(Vector(at), Vector(d).normalized())[0]
        return p
    def top(self, x, y): return self.hit((x, y, 3), (0, 0, -1))
    def side(self, y, z): return self.hit((3, y, z), (-1, 0, 0))
    def fore(self, x, z): return self.hit((x, 6, z), (0, -1, 0))
    def aft(self, x, z): return self.hit((x, -6, z), (0, 1, 0))
    def normal(self, co):
        side = -1 if co.x < 0 else 1
        p, _, i, d = self.tree.find_nearest((co.x * side, co.y, co.z))
        if p is None: return None, 9
        ids = self.F[i]; A = self.V[list(ids)]; w = 1 / (np.linalg.norm(A - np.array(p), axis=1) + 1e-6)
        n = (self.N[list(ids)] * w[:, None]).sum(0); n /= np.linalg.norm(n) + 1e-12
        if abs(co.x) < 1e-5: n[0] = 0; n /= np.linalg.norm(n) + 1e-12
        return Vector((n[0] * side, n[1], n[2])), d

# ---------------------------------------------------------------- outlines

def rounded(points, radius):
    """Closed polyline with its corners rounded. radius is one number or one per corner."""
    n = len(points); r = [radius] * n if np.isscalar(radius) else radius
    out = []
    for i in range(n):
        p, a, b = (np.array(points[k % n], float) for k in (i, i - 1, i + 1))
        u, v = a - p, b - p
        lu, lv = np.linalg.norm(u), np.linalg.norm(v); u /= lu; v /= lv
        half = math.acos(np.clip(u @ v, -1, 1)) / 2
        if r[i] <= 0 or half > 1.55: out.append(p); continue
        d = min(r[i] / math.tan(half), lu * 0.48, lv * 0.48)
        rr = d * math.tan(half)
        c = p + (u + v) / np.linalg.norm(u + v) * rr / math.sin(half)
        s, e = p + u * d - c, p + v * d - c
        ang = math.acos(np.clip(s @ e / rr**2, -1, 1)); steps = max(3, int(ang / 0.22))
        for k in range(steps + 1):
            t = k / steps
            q = (math.sin((1 - t) * ang) * s + math.sin(t * ang) * e) / math.sin(ang) if ang > 1e-4 else s
            out.append(c + q)
    return np.array(out)

def sdf(poly):
    """Signed distance to a closed polyline, negative inside."""
    A = np.asarray(poly, float); B = np.roll(A, -1, 0); D = B - A; L = (D**2).sum(1) + 1e-18
    def f(p):
        p = np.asarray(p, float).reshape(-1, 2)
        w = p[:, None] - A[None]
        t = np.clip((w * D[None]).sum(2) / L, 0, 1)
        d = np.sqrt((((w - t[..., None] * D[None]))**2).sum(2)).min(1)
        y0, y1 = A[:, 1], B[:, 1]
        cross = ((y0[None] > p[:, 1:2]) != (y1[None] > p[:, 1:2]))
        with np.errstate(divide='ignore', invalid='ignore'):
            xi = D[:, 0] * (p[:, 1:2] - y0) / (y1 - y0) + A[:, 0]
        inside = (cross & (p[:, 0:1] < xi)).sum(1) % 2 == 1
        return np.where(inside, -d, d)
    return f

SIDE, TOP, FRONT = (1, 2), (0, 1), (0, 2)
def shape(points, plane, radius=0.03):
    g = sdf(rounded(points, radius) if radius else np.array(points, float))
    return lambda P: g(np.asarray(P)[:, list(plane)])
def circle(cy, cz, r):
    return lambda P: np.hypot(np.asarray(P)[:, 1] - cy, np.asarray(P)[:, 2] - cz) - r

# ---------------------------------------------------------------- parts

class Part:
    """A mesh under construction. Cars are symmetric, so most parts are the right half until finish()."""
    def __init__(self, bm=None, material='Paint'):
        self.bm = bm or bmesh.new()
        self.slots = [material]
        self.bm.normal_update()

    def slot(self, name):
        if name not in self.slots: self.slots.append(name)
        return self.slots.index(name)

    def cut(self, f, mask=None, tol=0.0012):
        """Splits faces along f = 0. Vertices that are almost on the line are treated as on it."""
        bm = self.bm; bm.verts.index_update()
        bm.verts.ensure_lookup_table(); bm.normal_update()
        P = np.array([v.co for v in bm.verts]); val = f(P)
        ok = np.ones(len(P), bool) if mask is None else np.array(mask(P, np.array([v.normal for v in bm.verts])))
        val = np.where(np.abs(val) < tol, 0.0, val)
        value = {v: float(val[i]) for i, v in enumerate(bm.verts)}
        good = {v: bool(ok[i]) for i, v in enumerate(bm.verts)}
        cross = [e for e in bm.edges if value[e.verts[0]] * value[e.verts[1]] < 0 and good[e.verts[0]] and good[e.verts[1]]]
        if cross:
            A = np.array([e.verts[0].co for e in cross]); B = np.array([e.verts[1].co for e in cross])
            lo, hi = np.zeros(len(cross)), np.ones(len(cross)); s0 = np.sign([value[e.verts[0]] for e in cross])
            for _ in range(14):
                m = (lo + hi) / 2; s = np.sign(f(A + (B - A) * m[:, None]))
                lo, hi = np.where(s == s0, m, lo), np.where(s == s0, hi, m)
            T = (lo + hi) / 2
            for e, t in zip(cross, T):
                a = e.verts[0]
                _, v = bmesh.utils.edge_split(e, a, min(max(t, 0.002), 0.998))
                value[v] = 0.0; good[v] = True
        for face in list(bm.faces):
            z = [v for v in face.verts if value.get(v) == 0.0 and good[v]]
            if len(z) < 2 or len(face.verts) < 4: continue
            if not (any(value[v] > 0 for v in face.verts) and any(value[v] < 0 for v in face.verts)): continue
            loop = list(face.verts); n = len(loop); best = None
            for i in range(n):
                for j in range(i + 2, n):
                    if (i == 0 and j == n - 1) or loop[i] not in z or loop[j] not in z: continue
                    A = [value[v] for v in loop[i + 1:j]]; B = [value[v] for v in loop[j + 1:] + loop[:i]]
                    if (max(A) <= 0 and min(B) >= 0) or (min(A) >= 0 and max(B) <= 0): best = (loop[i], loop[j])
            if best:
                try: bmesh.utils.face_split(face, *best)
                except ValueError: pass
        bm.normal_update()

    def pick(self, f, mask=None):
        """Faces whose centre is inside f."""
        fs = list(self.bm.faces)
        if not fs: return []
        C = np.array([x.calc_center_median() for x in fs]); v = f(C) < 0
        if mask is not None: v &= np.array(mask(C, np.array([x.normal for x in fs])))
        return [x for x, k in zip(fs, v) if k]

    def paint(self, faces, material):
        s = self.slot(material)
        for x in faces: x.material_index = s

    def gap(self, f, width=0.0045, depth=0.009, mask=None, material='Gap'):
        """A panel gap: a V groove that follows the outline."""
        w = width / 2
        for o in (w, 0, -w): self.cut(lambda P, o=o: f(P) - o, mask, 0.0004)
        band = self.pick(lambda P: np.abs(f(P)) - w * 1.02, mask)
        self.paint(band, material)
        vs = list({v for x in band for v in x.verts})
        if vs:
            d = np.abs(f(np.array([v.co for v in vs])))
            for v, q in zip(vs, d):
                if q < w * 0.5: v.co -= v.normal * depth

    def split(self, f, mask=None, material=None):
        """Cuts a region out and returns it as a new part."""
        self.cut(f, mask)
        faces = self.pick(f, mask)
        out = bmesh.new(); m = {}
        for x in faces:
            for v in x.verts:
                if v not in m: m[v] = out.verts.new(v.co)
        for x in faces:
            try: out.faces.new([m[v] for v in x.verts])
            except ValueError: pass
        part = Part(out, material or self.slots[0])
        bmesh.ops.delete(self.bm, geom=faces, context='FACES')
        loose = [v for v in self.bm.verts if not v.link_faces]
        bmesh.ops.delete(self.bm, geom=loose, context='VERTS')
        self.bm.normal_update()
        return part

    def rim(self, f, depth=0.02, mask=None, material=None, direction=None, tol=0.004):
        """Folds the open edge along f = 0 inwards, so panels show their thickness."""
        es = [e for e in self.bm.edges if e.is_boundary]
        if not es: return []
        near = np.abs(f(np.array([(e.verts[0].co + e.verts[1].co) / 2 for e in es]))) < tol
        es = [e for e, k in zip(es, near) if k and not all(abs(v.co.x) < 1e-5 for v in e.verts)]
        if not es: return []
        normals = {v: v.normal.copy() for e in es for v in e.verts}
        g = bmesh.ops.extrude_edge_only(self.bm, edges=es)['geom']
        new = [x for x in g if isinstance(x, bmesh.types.BMVert)]; faces = [x for x in g if isinstance(x, bmesh.types.BMFace)]
        old = {tuple(round(c, 6) for c in v.co): n for v, n in normals.items()}
        for v in new:
            n = Vector(direction) if direction else -old.get(tuple(round(c, 6) for c in v.co), Vector((0, 0, 0)))
            v.co += n * depth
            if abs(v.co.x) < 1e-4: v.co.x = 0
        if material: self.paint(faces, material)
        self.bm.normal_update()
        return faces

    def offset(self, d):
        self.bm.normal_update()
        moves = [(v, v.normal * d) for v in self.bm.verts]
        for v, m in moves:
            x = v.co.x; v.co += m
            if abs(x) < 1e-5: v.co.x = 0
        return self

    def solidify(self, t, normals=None):
        """Gives a sheet thickness, inwards."""
        bm = self.bm; bm.normal_update()
        edges = [e for e in bm.edges if e.is_boundary and not all(abs(v.co.x) < 1e-5 for v in e.verts)]
        inner = {v: bm.verts.new(v.co - (normals[v] if normals else v.normal) * t) for v in list(bm.verts)}
        for a, b in inner.items():
            if abs(a.co.x) < 1e-5: b.co.x = 0
        for x in list(bm.faces):
            if all(v in inner for v in x.verts):
                n = bm.faces.new([inner[v] for v in reversed(x.verts)]); n.material_index = x.material_index
        for e in edges:
            x = e.link_faces[0]; a, b = e.verts
            for l in x.loops:
                if l.edge == e: a, b = l.vert, l.link_loop_next.vert
            try: bm.faces.new([b, a, inner[a], inner[b]]).material_index = x.material_index
            except ValueError: pass
        bm.normal_update()
        return self

    def add(self, other):
        me = bpy.data.meshes.new('t'); other.bm.to_mesh(me)
        remap = [self.slot(n) for n in other.slots]
        old = set(self.bm.faces); self.bm.from_mesh(me); bpy.data.meshes.remove(me)
        # Blender reuses freed slots, so new faces are not always last.
        for x in self.bm.faces:
            if x not in old: x.material_index = remap[x.material_index]
        return self

    def move(self, m):
        self.bm.transform(m if isinstance(m, Matrix) else Matrix.Translation(m)); self.bm.normal_update()
        if isinstance(m, Matrix) and m.determinant() < 0: bmesh.ops.reverse_faces(self.bm, faces=self.bm.faces)
        return self

    def copy(self):
        p = Part(self.bm.copy(), self.slots[0]); p.slots = list(self.slots); return p

    def mirror(self):
        """Adds the left half."""
        o = self.copy(); o.move(Matrix.Scale(-1, 4, (1, 0, 0))); self.add(o)
        mid = [v for v in self.bm.verts if abs(v.co.x) < 1e-4]
        bmesh.ops.remove_doubles(self.bm, verts=mid, dist=1e-4)
        self.bm.normal_update()
        return self

    def tris(self): return sum(len(f.verts) - 2 for f in self.bm.faces)

    def object(self, name, sharp=35, parent=None, ref=None):
        """ref: a Reference surface. Normals near it are taken from it, so cuts leave no trace in reflections."""
        bmesh.ops.triangulate(self.bm, faces=[f for f in self.bm.faces if len(f.verts) > 4])
        self.bm.normal_update()
        for f in self.bm.faces: f.smooth = True
        lim = math.radians(sharp)
        for e in self.bm.edges:
            e.smooth = not (len(e.link_faces) != 2 or e.calc_face_angle(0) > lim or e.link_faces[0].material_index != e.link_faces[1].material_index and e.calc_face_angle(0) > 0.12)
        uv = self.bm.loops.layers.uv.new('UVMap')
        for f in self.bm.faces:
            n = f.normal; a = max(range(3), key=lambda k: abs(n[k]))
            for l in f.loops:
                c = l.vert.co; l[uv].uv = ((c.y, c.z), (c.x, c.z), (c.x, c.y))[a]
        me = bpy.data.meshes.new(name); self.bm.to_mesh(me); self.bm.free()
        for s in self.slots: me.materials.append(mat(s))
        if ref:
            normals = [Vector(c.vector) for c in me.corner_normals]
            for poly in me.polygons:
                for li in poly.loop_indices:
                    n, d = ref.normal(me.vertices[me.loops[li].vertex_index].co)
                    if n and d < 0.006 and n.dot(poly.normal) > 0.93: normals[li] = n
            me.normals_split_custom_set([tuple(n) for n in normals])
        ob = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(ob)
        if parent: ob.parent = parent
        return ob

# ---------------------------------------------------------------- primitives

def lathe(profile, seg=64, axis='X', material='Metal', closed=False, mats=None):
    """profile: (along axis, radius) pairs. mats: material per profile segment."""
    bm = bmesh.new(); rings = []
    for a, r in profile:
        ring = []
        for k in range(seg):
            t = 2 * math.pi * k / seg; c, s = math.cos(t) * r, math.sin(t) * r
            ring.append(bm.verts.new({'X': (a, c, s), 'Y': (c, a, s), 'Z': (c, s, a)}[axis]))
        rings.append(ring)
    p = Part(bm, material); n = len(rings)
    for i in range(n if closed else n - 1):
        A, B = rings[i], rings[(i + 1) % n]; mi = p.slot(mats[i]) if mats else 0
        for k in range(seg):
            f = bm.faces.new([A[k], B[k], B[(k + 1) % seg], A[(k + 1) % seg]]); f.material_index = mi
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    bmesh.ops.dissolve_degenerate(bm, dist=1e-6, edges=bm.edges)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.normal_update()
    return p

def box(size, at=(0, 0, 0), bevel=0.01, material='Trim', segments=2, rot=None):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    bm.transform(Matrix.Diagonal((*size, 1)))
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges) + list(bm.verts), offset=min(bevel, min(size) * 0.45), segments=segments, profile=0.5, affect='EDGES')
    m = Matrix.Translation(at)
    if rot: m = m @ Matrix.Rotation(rot[2], 4, 'Z') @ Matrix.Rotation(rot[1], 4, 'Y') @ Matrix.Rotation(rot[0], 4, 'X')
    bm.transform(m); bm.normal_update()
    return Part(bm, material)

def prism(outline, t0, t1, axis, material='Trim', bevel=0.0):
    """Extrudes a 2D outline. axis X: (y, z); Y: (x, z); Z: (x, y)."""
    bm = bmesh.new()
    at = lambda p, t: {'X': (t, p[0], p[1]), 'Y': (p[0], t, p[1]), 'Z': (p[0], p[1], t)}[axis]
    A = [bm.verts.new(at(p, t0)) for p in outline]; B = [bm.verts.new(at(p, t1)) for p in outline]
    n = len(A); caps = [bm.faces.new(A[::-1]), bm.faces.new(B)]
    for i in range(n): bm.faces.new([A[i], A[(i + 1) % n], B[(i + 1) % n], B[i]])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if bevel:
        es = list({e for c in caps for e in c.edges})
        bmesh.ops.bevel(bm, geom=es, offset=bevel, segments=2, profile=0.6, affect='EDGES')
    bm.normal_update()
    return Part(bm, material)

def tube(points, radius, sides=10, material='Metal', caps=True, scale=None, closed=False):
    """Sweeps an ellipse along a path. scale: (across, up) multipliers."""
    P = [Vector(p) for p in points]; n = len(P); bm = bmesh.new(); rings = []
    up = Vector((0, 0, 1)); sx, sy = scale or (1, 1)
    for i, p in enumerate(P):
        t = ((P[(i + 1) % n] - P[i - 1]) if closed else (P[min(i + 1, n - 1)] - P[max(i - 1, 0)])).normalized()
        a = t.cross(up if abs(t.z) < 0.95 else Vector((0, 1, 0))).normalized(); b = a.cross(t)
        r = radius[i] if hasattr(radius, '__len__') else radius
        rings.append([bm.verts.new(p + a * math.cos(2 * math.pi * k / sides) * r * sx + b * math.sin(2 * math.pi * k / sides) * r * sy) for k in range(sides)])
    for i in range(n if closed else n - 1):
        A, B = rings[i], rings[(i + 1) % n]
        for k in range(sides): bm.faces.new([A[k], A[(k + 1) % sides], B[(k + 1) % sides], B[k]])
    if caps and not closed: bm.faces.new(rings[0][::-1]); bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.normal_update()
    return Part(bm, material)

def smooth_path(points, n=24, closed=False):
    """Catmull-Rom through the points."""
    P = np.array(points, float); m = len(P); out = []
    segs = m if closed else m - 1
    for q in np.linspace(0, segs, n, endpoint=not closed):
        i = min(int(q), segs - 1); t = q - i
        g = (lambda k: P[k % m]) if closed else (lambda k: P[min(max(k, 0), m - 1)])
        a, b, c, d = g(i - 1), g(i), g(i + 1), g(i + 2)
        out.append(0.5 * (2*b + (c - a)*t + (2*a - 5*b + 4*c - d)*t*t + (3*b - a - 3*c + d)*t**3))
    return out

def honeycomb(outline_f, x0, x1, z0, z1, cell=0.028, wire=0.0035, depth=0.012, y=0.0, material='Mesh'):
    """Hexagonal grille in the XZ plane, facing +Y, kept where outline_f (of x, z) is negative."""
    bm = bmesh.new(); r = cell / math.sqrt(3); dx, dz = cell, r * 1.5
    row = 0; z = z0
    while z <= z1:
        x = x0 + (dx / 2 if row % 2 else 0)
        while x <= x1:
            if outline_f(np.array([[x, z]]))[0] < r * 0.3:
                o, i, k = [], [], []
                for q in range(6):
                    a = math.pi / 6 + q * math.pi / 3; c, s = math.cos(a), math.sin(a)
                    o.append(bm.verts.new((x + c * r, y, z + s * r))); i.append(bm.verts.new((x + c * (r - wire), y, z + s * (r - wire)))); k.append(bm.verts.new((x + c * (r - wire), y - depth, z + s * (r - wire))))
                for q in range(6):
                    w = (q + 1) % 6
                    bm.faces.new([o[w], o[q], i[q], i[w]]); bm.faces.new([i[w], i[q], k[q], k[w]])
            x += dx
        z += dz; row += 1
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bm.normal_update()
    return Part(bm, material)

def text(body, size, extrude, material, matrix, spacing=1.0):
    cu = bpy.data.curves.new('t', 'FONT'); cu.body = body; cu.size = size; cu.extrude = extrude; cu.resolution_u = 2
    cu.space_character = spacing; cu.align_x = 'CENTER'; cu.align_y = 'CENTER'
    ob = bpy.data.objects.new('t', cu); bpy.context.collection.objects.link(ob)
    me = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    bm = bmesh.new(); bm.from_mesh(me); bpy.data.objects.remove(ob); bpy.data.meshes.remove(me)
    bm.transform(matrix); bm.normal_update()
    for f in bm.faces: f.material_index = 0
    return Part(bm, material)
