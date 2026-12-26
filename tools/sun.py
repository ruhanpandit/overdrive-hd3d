"""python -I tools/sun.py <hdr ...>: where the sun is in each sky, as the azimuth and height to light the scene from. Writes tools/skies.json."""
import sys, site, json, os, math
sys.path.append(site.getusersitepackages())
import numpy as np
def read(p):
    b = open(p, 'rb').read(); i = b.index(b'\n\n') + 2; j = b.index(b'\n', i); t = b[i:j].split(); h, w = int(t[1]), int(t[3]); q = j + 1; o = np.zeros((h, w, 4), np.uint8); d = np.frombuffer(b, np.uint8)
    for y in range(h):
        assert d[q] == 2 and d[q + 1] == 2; q += 4
        for c in range(4):
            x = 0
            while x < w:
                n = int(d[q]); q += 1
                if n > 128: o[y, x:x + n - 128, c] = d[q]; x += n - 128; q += 1
                else: o[y, x:x + n, c] = d[q:q + n]; x += n; q += n
    return o[..., :3].astype(np.float32) * np.ldexp(1.0, o[..., 3].astype(int) - 136)[..., None].astype(np.float32)
r = {}
for p in sys.argv[1:]:
    a = read(p); h, w = a.shape[:2]; l = a @ np.array([.2126, .7152, .0722], np.float32); e = (.5 - (np.arange(h) + .5) / h) * math.pi; dw = (math.pi / h) * (2 * math.pi / w) * np.cos(e)[:, None]
    k = l > max(l.max() * .3, 1e-6); ys, xs = np.nonzero(k); W = (l * dw)[k]; az = (xs + .5) / w * 2 * math.pi; az = math.atan2((np.sin(az) * W).sum(), (np.cos(az) * W).sum()); el = float((e[ys] * W).sum() / W.sum())
    up = np.maximum(np.sin(e), 0)[:, None]; near = np.hypot((((np.arange(w) + .5) / w * 2 * math.pi - az + math.pi) % (2 * math.pi) - math.pi)[None] * np.cos(el), e[:, None] - el) < .09; sun = a[near]; dir_ = float((l * dw)[near].sum()); amb = float((l * dw * up)[~near].sum()); c = (a * dw[..., None])[near].sum(0); c = c / c.max(); sc = (a * (dw * up)[..., None])[~near].sum(0); sc /= sc.max()
    r[os.path.basename(p)[:-4]] = dict(u=round(az / (2 * math.pi) % 1, 4), height=round(math.degrees(el), 1), sun=round(dir_, 3), sky=round(amb, 3), sun_colour=[round(float(v), 3) for v in c], sky_colour=[round(float(v), 3) for v in sc], peak=round(float(l.max()), 1)); print(os.path.basename(p), r[os.path.basename(p)[:-4]])
json.dump(r, open('tools/skies.json', 'w'), indent=1)
