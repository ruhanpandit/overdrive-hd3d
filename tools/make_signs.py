"""Signs for the city: invented businesses only. python tools/make_signs.py -> Assets/Art/Signs
Fonts: Inter and Noto Sans CJK (SIL Open Font License), as shipped with Blender, drawn into images."""
import os, random, math
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
OUT = 'Assets/Art/Signs'; os.makedirs(OUT, exist_ok=True); random.seed(4)
def font(size, w=700, cjk=False):
    f = ImageFont.truetype('Temp_ref/fonts/' + ('Noto Sans CJK Regular.woff2' if cjk else 'Inter.woff2'), size)
    if not cjk: f.set_variation_by_axes([32, w])
    return f
def is_cjk(s): return any(ord(c) > 0x2E80 for c in s)
def fit(d, s, w, h, weight):
    z = int(h)
    while z > 8:
        f = font(z, weight, is_cjk(s)); b = d.textbbox((0, 0), s, font=f)
        if b[2] - b[0] <= w and b[3] - b[1] <= h: return f, b
        z = int(z * 0.93)
def put(d, s, box, fill, weight=700, align='c'):
    x0, y0, x1, y1 = box; f, b = fit(d, s, x1 - x0, y1 - y0, weight)
    x = x0 - b[0] if align == 'l' else (x0 + x1 - b[2] - b[0]) / 2
    d.text((x, (y0 + y1 - b[3] - b[1]) / 2), s, font=f, fill=fill)
def tubes(size, uneven=0.18, n=5):
    """Backlight falloff inside a lightbox."""
    w, h = size; y = np.linspace(0, 1, h)[:, None]; x = np.linspace(0, 1, w)[None]
    a = 1 - uneven * (0.5 + 0.5 * np.cos(x * math.pi * 2 * n)) * 0.5 - uneven * (abs(y - 0.5) * 2) ** 2 - uneven * 0.5 * (abs(x - 0.5) * 2) ** 6
    return np.clip(a, 0, 1)
def light(im, k):
    a = np.asarray(im.convert('RGB'), float) * k[..., None]; return Image.fromarray(a.clip(0, 255).astype('uint8'))
def grime(im, amt=0.35):
    w, h = im.size; rng = np.random.default_rng(random.randrange(1 << 30)); n = np.asarray(Image.fromarray((rng.random((h // 24 + 2, w // 6 + 2)) * 255).astype('uint8')).resize((w, h), Image.BICUBIC), float) / 255
    v = np.linspace(0, 1, h)[:, None]; k = 1 - amt * np.clip(n - 0.45, 0, 1) * 1.6 - amt * 0.4 * v; return Image.fromarray((np.asarray(im, float) * k[..., None]).clip(0, 255).astype('uint8'))
def box_sign(size, bg, fg, main, sub=None, stripe=None):
    im = Image.new('RGB', size, bg); d = ImageDraw.Draw(im); w, h = size; m = int(h * 0.12)
    if stripe: d.rectangle([0, h * 0.86, w, h], fill=stripe)
    if sub: put(d, main, (m, h * .1, w - m, h * .62), fg, 800); put(d, sub, (m * 2, h * .67, w - m * 2, h * .83), fg, 500)
    else: put(d, main, (m, h * .16, w - m, h * .82), fg, 800)
    return grime(im, .3), light(im, tubes(size))
def channel(size, wall, fg, main, sub=None):
    """Lit letters on a dark panel."""
    e = Image.new('RGB', size, (0, 0, 0)); d = ImageDraw.Draw(e); w, h = size; m = int(h * .15)
    put(d, main, (m, h * .15, w - m, h * (.62 if sub else .82)), fg, 700)
    if sub: put(d, sub, (m * 2, h * .68, w - m * 2, h * .84), tuple(int(c * .7) for c in fg), 500)
    halo = np.asarray(e.filter(ImageFilter.GaussianBlur(h * .05)), float) * .22; ee = np.maximum(np.asarray(e, float), halo)
    b = Image.new('RGB', size, wall); b.paste(Image.new('RGB', size, tuple(int(60 + c * .6) for c in fg)), (0, 0), e.convert('L').point(lambda v: 255 if v > 40 else 0)); return grime(b, .4), Image.fromarray(ee.clip(0, 255).astype('uint8'))
W, R, Y, G, B, A = (244, 240, 230), (206, 34, 30), (240, 186, 40), (20, 120, 74), (26, 70, 150), (255, 150, 60)
H = [('box', W, R, 'LUCKY NOODLE HOUSE', 'hand-pulled since 1988', R), ('box', G, W, 'Greenleaf Pharmacy', 'open 24 hours', None), ('box', R, W, 'KO’S HARDWARE', 'keys cut  ·  paint  ·  tools', None), ('ch', (24, 24, 26), (255, 236, 205), 'maison vell', None),
     ('box', Y, (30, 26, 20), 'QUIK STOP', 'snacks · phone cards · coffee', R), ('box', B, W, 'Harbour Savings', None, None), ('ch', (30, 20, 18), A, 'The Copper Still', 'bar & grill'), ('box', W, (30, 30, 34), '山河書店', 'Mountain River Books', None),
     ('box', (250, 246, 238), B, 'CLEARWATER LAUNDRY', 'wash · dry · fold', B), ('ch', (18, 20, 26), (150, 200, 255), 'NORTHLINE', 'electronics repair'), ('box', (28, 28, 30), Y, 'TAXI & MINICAB', '020 0100', None), ('box', R, (255, 220, 120), '金龍酒家', 'Golden Dragon Restaurant', None),
     ('box', (236, 232, 222), G, 'PARK & 9TH GROCER', 'fruit · veg · flowers', G), ('ch', (34, 26, 24), (255, 90, 80), 'Rosa’s Pizza', 'by the slice'), ('box', (40, 44, 52), W, 'APEX TYRE & EXHAUST', None, R), ('ch', (20, 20, 22), (255, 245, 230), 'OPTIKA', None),
     ('box', W, (120, 30, 90), 'Velvet Nails', 'walk-ins welcome', None), ('box', (16, 60, 90), W, 'BLUE FIN FISH MARKET', None, W), ('ch', (22, 22, 24), (190, 255, 190), 'mint cafe', 'coffee · cake'), ('box', Y, R, '24H PAWN', 'gold · watches · guitars', None),
     ('box', (230, 226, 216), (40, 40, 40), 'Hollis & Sons Tailors', None, None), ('ch', (26, 22, 30), (255, 120, 200), 'CLUB MERIDIAN', None), ('box', G, Y, 'JADE GARDEN', '翠園', None), ('box', W, R, 'CITY CYCLES', 'sales · service · parts', None),
     ('box', (60, 20, 24), W, 'Old Town Wine', None, None), ('ch', (20, 22, 24), W, 'STUDIO 41', 'architects'), ('box', B, Y, 'PARCEL POINT', 'send · collect', None), ('box', W, G, '永安堂藥房', 'Wing On Herbal', G),
     ('box', (30, 32, 36), W, 'P  CAR PARK', '← 320 spaces', B), ('ch', (28, 24, 22), A, 'Ember', 'wood fired'), ('box', R, W, 'SALE', 'everything must go', None), ('box', (222, 222, 218), R, 'TO LET', 'Barrow Property  020 0147', None)]
def atlas(name, items, size, cols, rows, shape):
    bc, em = Image.new('RGB', shape, (30, 30, 30)), Image.new('RGB', shape)
    for i, it in enumerate(items[:cols * rows]):
        b, e = box_sign(size, *it[1:]) if it[0] == 'box' else channel(size, *it[1:]); at = (i % cols * size[0], i // cols * size[1]); bc.paste(b, at); em.paste(e, at)
    bc.save(f'{OUT}/{name}_BC.png'); em.save(f'{OUT}/{name}_E.png')
atlas('SignsH', H, (512, 128), 4, 8, (2048, 1024))
def vert(size, bg, fg, s, ch):
    im = Image.new('RGB', size, (0, 0, 0) if ch else bg); d = ImageDraw.Draw(im); w, h = size; n = len(s); step = (h * .92) / n
    for i, c in enumerate(s): put(d, c, (w * .14, h * .04 + step * (i + .08), w * .86, h * .04 + step * (i + .92)), fg, 800)
    if ch:
        for k in (6, 10): d.rectangle([k, k, w - k, h - k], outline=fg, width=3)
        b = Image.new('RGB', size, bg); return grime(b, .4), im.filter(ImageFilter.GaussianBlur(1))
    return grime(im, .35), light(im, tubes(size, .2, 1))
V = [((24, 20, 22), (255, 70, 60), 'HOTEL', 1), (W, R, '拉麵餐廳', 0), ((20, 22, 28), (120, 190, 255), 'BAR', 1), (Y, (30, 26, 20), 'PARKING', 0), (R, W, '按摩足療', 0), ((22, 22, 24), (255, 190, 90), 'THEATRE', 1), (G, W, '藥房', 0), (B, W, 'DENTIST', 0)]
bc, em = Image.new('RGB', (2048, 1024)), Image.new('RGB', (2048, 1024))
for i, (bg, fg, s, ch) in enumerate(V): b, e = vert((256, 1024), bg, fg, s, ch); bc.paste(b, (i * 256, 0)); em.paste(e, (i * 256, 0))
bc.save(f'{OUT}/SignsV_BC.png'); em.save(f'{OUT}/SignsV_E.png')
def grad(size, a, b, ang=0.6):
    w, h = size; x, y = np.meshgrid(np.linspace(0, 1, w), np.linspace(0, 1, h)); t = np.clip(x * math.cos(ang) + y * math.sin(ang), 0, 1)[..., None] / 1.2; return Image.fromarray((np.array(a) * (1 - t) + np.array(b) * t).clip(0, 255).astype('uint8'))
def board(i, size=(1024, 512)):
    w, h = size
    if i == 0:
        im = grad(size, (12, 20, 40), (150, 60, 50)); d = ImageDraw.Draw(im)
        for k in range(60): x = random.gauss(w * .72, 90); y = random.gauss(h * .5, 70); r = random.uniform(4, 26); d.ellipse([x - r, y - r, x + r, y + r], fill=tuple(int(c * random.uniform(.5, 1)) for c in (255, 170, 90)))
        im = im.filter(ImageFilter.GaussianBlur(9)); d = ImageDraw.Draw(im); put(d, 'After midnight,', (50, 120, 560, 210), W, 300, 'l'); put(d, 'ferry home.', (50, 215, 480, 305), W, 300, 'l'); put(d, 'HARBOUR LINE  ·  every 20 min', (50, 400, 460, 432), W, 500, 'l')
    elif i == 1:
        im = grad(size, (235, 232, 226), (200, 196, 190)); d = ImageDraw.Draw(im); d.ellipse([610, 70, 980, 440], fill=(198, 40, 34)); d.ellipse([700, 130, 860, 290], fill=(222, 92, 70)); put(d, 'tomato.', (60, 120, 560, 280), (34, 30, 28), 800, 'l'); put(d, 'That’s the whole soup.', (64, 310, 500, 352), (60, 54, 50), 500, 'l')
    elif i == 2:
        im = grad(size, (14, 14, 16), (44, 46, 52)); d = ImageDraw.Draw(im)
        for k in range(9): d.arc([560 - k * 14, 60 - k * 14, 960 + k * 14, 460 + k * 14], 200, 330, fill=(90 + k * 14,) * 3, width=3)
        put(d, 'OVERDRIVE', (50, 170, 540, 260), W, 800, 'l'); put(d, 'CITY GRAND PRIX  ·  TONIGHT', (54, 285, 520, 318), (230, 60, 50), 600, 'l')
    elif i == 3:
        im = grad(size, (18, 80, 96), (190, 220, 210), 1.2); d = ImageDraw.Draw(im); d.polygon([(420, 512), (700, 170), (820, 300), (900, 220), (1024, 380), (1024, 512)], fill=(20, 52, 62)); put(d, 'Breathe out.', (50, 90, 560, 190), W, 600, 'l'); put(d, 'Kestrel Lakes  ·  2 h by train', (54, 220, 470, 254), W, 500, 'l')
    elif i == 4:
        im = Image.new('RGB', size, (238, 190, 40)); d = ImageDraw.Draw(im); put(d, 'LOUD', (40, 40, 640, 300), (24, 22, 20), 900, 'l'); put(d, 'FM 98.1', (48, 340, 420, 430), (24, 22, 20), 700, 'l'); [d.rectangle([700 + k * 32, 256 - v, 718 + k * 32, 256 + v], fill=(24, 22, 20)) for k, v in enumerate((40, 90, 150, 70, 190, 120, 60, 100, 30))]
    elif i == 5:
        im = grad(size, (90, 20, 50), (20, 14, 40)); d = ImageDraw.Draw(im); put(d, 'NIGHT', (60, 80, 700, 230), (255, 200, 190), 200, 'l'); put(d, 'MARKET', (60, 240, 800, 390), (255, 200, 190), 800, 'l'); put(d, 'Fri – Sun  ·  Pier 9', (64, 420, 420, 455), W, 500, 'l')
    elif i == 6:
        im = grad(size, (240, 240, 242), (180, 200, 220)); d = ImageDraw.Draw(im); d.rounded_rectangle([700, 50, 890, 462], 30, fill=(24, 26, 30)); d.rounded_rectangle([712, 64, 878, 448], 20, fill=(70, 120, 200)); put(d, 'Unlimited.', (60, 130, 600, 240), (26, 28, 34), 700, 'l'); put(d, 'Finally, actually unlimited.  LINK mobile', (64, 280, 620, 318), (60, 64, 72), 500, 'l')
    else:
        im = Image.new('RGB', size, (30, 60, 46)); d = ImageDraw.Draw(im); put(d, 'WE’RE HIRING', (50, 120, 900, 260), (240, 236, 220), 800, 'l'); put(d, 'Night bus drivers  ·  City Transit', (54, 300, 640, 342), (240, 236, 220), 500, 'l')
    return grime(im, .2), light(im, tubes(size, .15, 3))
bc, em = Image.new('RGB', (2048, 2048)), Image.new('RGB', (2048, 2048))
for i in range(8): b, e = board(i); at = (i % 2 * 1024, i // 2 * 512); bc.paste(b, at); em.paste(e, at)
bc.save(f'{OUT}/Billboards_BC.png'); em.save(f'{OUT}/Billboards_E.png')
