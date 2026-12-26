"""Draws the particle sheets: smoke and spray (2 x 2 frames each) and a skid mark. python tools/fx_textures.py"""
import numpy as np
from PIL import Image, ImageFilter
rng = np.random.default_rng(7); O = 'Assets/Art/Fx/'
def noise(n, f):
    g = rng.random((f, f)); im = Image.fromarray((g * 255).astype(np.uint8)); return np.asarray(im.resize((n * 3, n * 3), Image.BICUBIC).crop((n, n, 2 * n, 2 * n)), np.float32) / 255
def fbm(n, f0): return sum(noise(n, f0 * 3 * 2 ** i) * .5 ** i for i in range(6)) / sum(.5 ** i for i in range(6))
def sheet(frame, n, name):
    s = np.zeros((2 * n, 2 * n, 4), np.float32)
    for k in range(4): s[(k // 2) * n:(k // 2 + 1) * n, (k % 2) * n:(k % 2 + 1) * n] = frame(n)
    Image.fromarray((np.clip(s, 0, 1) * 255).astype(np.uint8), 'RGBA').save(O + name + '_BC.png')
y, x = np.mgrid[0:512, 0:512] / 256 - 1 + 1 / 512
def smoke(n):
    a, b, c = fbm(n, 2), fbm(n, 2), fbm(n, 4); r = np.hypot(x + (a - .5) * .9, y + (b - .5) * .9); d = np.clip(1.05 - r * 1.5, 0, 1) ** 1.2 * np.clip((c - .28) * 2.6, 0, 1); d *= np.clip((1 - np.hypot(x, y)) * 5, 0, 1)
    up = np.roll(d, 14, 0); shade = np.clip(.86 + (d - up) * .9 + (c - .5) * .3, .45, 1); return np.dstack([shade] * 3 + [d])
def spray(n):
    s = smoke(n); im = np.zeros((n, n), np.float32)
    for _ in range(520):
        r, t = rng.random() ** .8 * .86, rng.random() * 6.283; px, py = int((r * np.cos(t) + 1) * n / 2), int((r * np.sin(t) + 1) * n / 2); q = rng.integers(1, 4); im[max(0, py - q):py + q, max(0, px - 1):px + rng.integers(1, 3)] += rng.random() * .9
    im = np.asarray(Image.fromarray((np.clip(im, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.1)), np.float32) / 255; s[..., 3] = np.clip(s[..., 3] * .62 + im * .85 * np.clip((1 - np.hypot(x, y)) * 4, 0, 1), 0, 1); s[..., :3] = np.maximum(s[..., :3], .8); return s
sheet(smoke, 512, 'Smoke'); sheet(spray, 512, 'Spray')
# Rubber: streaks along the direction of travel, thin at the edges.
n = 256; u = np.linspace(-1, 1, n)[None]; streak = np.repeat(rng.random((1, n)), n, 0); streak = np.asarray(Image.fromarray((streak * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.4)), np.float32) / 255; grain = rng.random((n, n)); a = np.clip((1 - np.abs(u) ** 6) * (.35 + streak * .9) - grain * .25, 0, 1)
Image.fromarray((np.dstack([np.full((n, n), .5)] * 3 + [a]) * 255).astype(np.uint8), 'RGBA').save(O + 'Skid_BC.png')

# What a car keeps the light from: dark in the middle, soft at the edge. The quad is 0.25 m wider than the car all round.
n = 256; v, u = np.mgrid[0:n, 0:n] / (n - 1) * 2 - 1; X, Y = np.abs(u) * 1.27, np.abs(v) * 2.55; d = np.hypot(np.maximum(X - .92, 0), np.maximum(Y - 2.15, 0)); a = np.clip(1 - d / .34, 0, 1); a = a * a * (3 - 2 * a)
Image.fromarray((np.dstack([np.ones((n, n))] * 3 + [a]) * 255).astype(np.uint8), 'RGBA').save(O + 'Under_BC.png')
