"""Printed hoardings and posters: invented brands only. python tools/make_trackside.py -> Assets/Art/Trackside"""
import os, random, math, sys, importlib.util
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
s = open('tools/make_signs.py', encoding='utf8').read(); ns = {'__name__': 'x'}; exec(s[:s.index("W, R, Y, G, B, A =")], ns); put, font = ns['put'], ns['font']
OUT = 'Assets/Art/Trackside'; os.makedirs(OUT, exist_ok=True); random.seed(9); rng = np.random.default_rng(9)
def noise(w, h, cx, cy): return np.asarray(Image.fromarray((rng.random((max(2, cy), max(2, cx))) * 255).astype('uint8')).resize((w, h), Image.BICUBIC), float) / 255
def wear(im, dirt=.45, folds=True):
    """Road film from the bottom up, runs, scuffs, soft creases."""
    w, h = im.size; a = np.asarray(im, float); v = np.linspace(0, 1, h)[:, None]
    film = np.clip(v ** 3 * 1.1 + noise(w, h, w // 60, h // 60) * .5 - .3 + noise(w, h, w // 9, 3) * .22 * v, 0, 1) * dirt; a = a * (1 - film[..., None]) + np.array([52, 47, 41]) * film[..., None]
    if folds: a *= (1 + (noise(w, h, w // 90, 2) - .5) * .16 + (noise(w, h, w // 14, h // 14) - .5) * .05)[..., None]
    sc = np.asarray(Image.new('L', (w, h), 0)); im2 = Image.fromarray(sc.copy()); d = ImageDraw.Draw(im2)
    for _ in range(w // 26): x, y = random.randrange(w), int(h * (.35 + .6 * random.random())); d.line([x, y, x + random.randint(10, 160), y + random.randint(-4, 4)], fill=random.randint(40, 170), width=random.choice([1, 1, 2, 3]))
    k = np.asarray(im2.filter(ImageFilter.GaussianBlur(.8)), float)[..., None] / 255; a = a * (1 - k) + 38 * k; return Image.fromarray(a.clip(9, 236).astype('uint8'))
def row(bg, fg, main, shape=None, col=None, weight=850):
    im = Image.new('RGB', (2048, 256), bg); d = ImageDraw.Draw(im)
    for x0 in (0, 1024):
        t0 = x0 + 60
        if shape == 'bar': d.polygon([(x0 + 60, 200), (x0 + 110, 56), (x0 + 160, 56), (x0 + 110, 200)], fill=col); d.polygon([(x0 + 130, 200), (x0 + 180, 56), (x0 + 200, 56), (x0 + 150, 200)], fill=col); t0 = x0 + 220
        if shape == 'dot': d.ellipse([x0 + 60, 58, x0 + 200, 198], fill=col); d.ellipse([x0 + 100, 98, x0 + 160, 158], fill=bg); t0 = x0 + 230
        if shape == 'wave':
            for j in range(3): d.arc([x0 + 50, 60 + j * 36, x0 + 200, 150 + j * 36], 200, 340, fill=col, width=18)
            t0 = x0 + 220
        put(d, main, (t0, 62, x0 + 970, 192), fg, weight)
    return im
W, K = (228, 226, 220), (24, 24, 26)
rows = [row((196, 30, 28), W, 'TORVANE', 'bar', W), row(W, (22, 58, 128), 'Helmsford', 'dot', (22, 58, 128), 700), row(K, (238, 178, 40), 'KESTREL OIL', 'bar', (238, 178, 40)), row((20, 96, 74), W, 'verdant energy', 'wave', (200, 226, 120), 700),
        row(W, K, 'OBERLIN TYRES', 'dot', (200, 40, 30)), row((28, 74, 150), W, 'NORTHLINE', 'wave', (150, 200, 240)), row((226, 116, 28), K, 'Marrow & Pike', None, None, 800)]
hz = Image.new('RGB', (2048, 256), W); d = ImageDraw.Draw(hz)
for x in range(-256, 2300, 256): d.polygon([(x, 256), (x + 128, 256), (x + 256, 0), (x + 128, 0)], fill=(190, 28, 24))
rows.append(hz); im = Image.new('RGB', (2048, 2048))
for i, r in enumerate(rows): im.paste(wear(r), (0, i * 256))
im.save(OUT + '/Hoardings_BC.png')
P = Image.new('RGB', (2048, 2048), K); cw, ch = 512, 682
T = [('LATE FERRY', 'live at the Corn Hall', (214, 200, 168), (150, 40, 30)), ('NIGHT BUS', 'new album out now', (22, 26, 48), (240, 120, 70)), ('TINY GODS', 'a film by M. Okafor', (190, 60, 40), (240, 226, 200)), ('CIRCUS', 'one week only', (236, 190, 60), (150, 24, 30)),
     ('LOST CAT', 'answers to Biscuit', (226, 224, 216), (30, 30, 30)), ('HARVEST FAIR', 'field gate 4, Sunday', (58, 104, 66), (236, 224, 180)), ('Moth & Lamp', 'spring season', (40, 34, 38), (224, 190, 120)), ('VOTE', 'Thursday 7 to 10', (30, 64, 128), (232, 232, 228)),
     ('SLOW TIDE', 'tour dates inside', (96, 146, 156), (20, 30, 40)), ('BOXING', 'Dalton v Reyes', (24, 22, 22), (214, 50, 40)), ('ROLLER DISCO', 'every Friday', (200, 96, 140), (250, 232, 120)), ('ROOMS', 'to let, enquire within', (232, 226, 206), (40, 40, 44))]
for i, (a, b, bg, fg) in enumerate(T):
    q = Image.new('RGB', (cw, ch), bg); d = ImageDraw.Draw(q); k = i % 4
    if k == 0: d.ellipse([90, 240, 422, 572], fill=fg); d.rectangle([0, 420, cw, 440], fill=bg)
    elif k == 1:
        for j in range(9): d.rectangle([40 + j * 50, 300 + int(120 * math.sin(j)), 66 + j * 50, 560], fill=fg)
    elif k == 2: d.polygon([(256, 230), (460, 560), (52, 560)], fill=fg); d.ellipse([210, 380, 302, 472], fill=bg)
    else:
        for j in range(12): an = j * math.pi / 6; d.polygon([(256, 400), (256 + 300 * math.cos(an), 400 + 300 * math.sin(an)), (256 + 300 * math.cos(an + .26), 400 + 300 * math.sin(an + .26))], fill=fg)
        d.rectangle([0, 0, cw, 215], fill=bg); d.rectangle([0, 590, cw, ch], fill=bg)
    put(d, a, (36, 40, cw - 36, 190), fg, 900); put(d, b, (50, 604, cw - 50, 650), fg, 600); P.paste(wear(q, .5), (i % 4 * cw, i // 4 * ch))
P.save(OUT + '/Posters_BC.png')
c = Image.new('RGB', (512, 512), (218, 176, 30)); d = ImageDraw.Draw(c)
d.polygon([(120, 60), (250, 60), (400, 256), (250, 452), (120, 452), (270, 256)], fill=(20, 20, 20)); wear(c, .3, False).save(OUT + '/Chevron_BC.png')
# Start gantry banners, one per track.
for tid, name, bg, fg, acc in [('neon-city', 'CITY GRAND PRIX', (18, 19, 22), W, (214, 44, 36)), ('desert-run', 'DESERT RUN', (196, 120, 52), K, W), ('overdrive-oval', 'THE OVAL 500', (24, 60, 130), W, (230, 180, 50)), ('harbor-nine', 'HARBOR NINE', (232, 230, 224), (22, 60, 90), (220, 100, 40)),
                               ('reactor-loop', 'REACTOR LOOP', (226, 186, 40), K, K), ('glasshouse', 'GLASSHOUSE CIRCUIT', (22, 74, 52), W, (190, 214, 120)), ('skybridge', 'SKYBRIDGE SPRINT', (228, 232, 236), (30, 70, 140), (30, 70, 140)), ('polar-array', 'POLAR ARRAY', (20, 48, 84), W, (150, 200, 230)), ('orbital-ring', 'RING ROAD GP', (30, 30, 34), W, (240, 150, 50))]:
    b = Image.new('RGB', (2048, 256), bg); d = ImageDraw.Draw(b)
    for j in range(5): d.polygon([(40 + j * 34, 256), (62 + j * 34, 256), (152 + j * 34, 0), (130 + j * 34, 0)], fill=acc); d.polygon([(2048 - 40 - j * 34, 0), (2048 - 62 - j * 34, 0), (2048 - 152 - j * 34, 256), (2048 - 130 - j * 34, 256)], fill=acc)
    put(d, 'OVERDRIVE', (380, 50, 980, 206), fg, 900); d.rectangle([1012, 60, 1018, 196], fill=acc); put(d, name, (1050, 66, 1660, 190), fg, 600); wear(b, .22).save(f'{OUT}/Banner_{tid}_BC.png')
