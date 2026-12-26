"""Draws the two dashboard displays. python tools/dash.py"""
import math
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import io, glob
F = r'C:\Program Files\Blender Foundation\Blender 5.3\5.3\datafiles\fonts\Inter.woff2'
def font(s):
    try: return ImageFont.truetype(F, s)
    except OSError: return ImageFont.truetype(glob.glob(r'C:\Program Files\Blender Foundation\Blender 5.3\**\Inter.woff2', recursive=True)[0], s)
W, H = 1024, 336; im = Image.new('RGB', (W, H), (3, 4, 6)); d = ImageDraw.Draw(im)
def text(x, y, t, s, c=(220, 226, 232), a='mm'): d.text((x, y), t, font=font(s), fill=c, anchor=a)
cx, cy, r = 512, 215, 185
for i in range(0, 91):
    a = math.radians(180 + i * 2); big = i % 10 == 0; red = i > 76; c = (235, 60, 40) if red else (200, 208, 215); q = r - (24 if big else 12); d.line([cx + r * math.cos(a), cy + r * math.sin(a), cx + q * math.cos(a), cy + q * math.sin(a)], fill=c, width=5 if big else 2)
    if big: text(cx + (r - 44) * math.cos(a), cy + (r - 44) * math.sin(a), str(i // 10), 22, c)
text(cx, 178, '4', 96); text(cx, 262, 'x1000 rpm', 18, (130, 140, 150))
for x, t, v in ((120, 'OIL', '104'), (270, 'WATER', '91'), (760, 'FUEL', '62'), (905, 'TYRE', '1.9')): text(x, 120, t, 20, (130, 140, 150)); text(x, 165, v, 46); d.rectangle([x - 55, 200, x + 55, 206], fill=(40, 46, 52)); d.rectangle([x - 55, 200, x + 10, 206], fill=(235, 150, 40))
text(195, 285, 'RAIN', 26, (90, 170, 235)); text(832, 285, '23:47', 26); im.save('Assets/Art/Cars/ScreenCluster_BC.png')
W, H = 928, 528; im = Image.new('RGB', (W, H), (4, 6, 8)); d = ImageDraw.Draw(im)
import random; random.seed(3)
for i in range(26): x = i * 40 - 30; d.line([x, 0, x + random.randint(-60, 60), 440], fill=(20, 27, 33), width=random.choice([3, 3, 8]))
for i in range(13): y = i * 36; d.line([0, y, W, y + random.randint(-50, 50)], fill=(20, 27, 33), width=random.choice([3, 3, 8]))
d.line([(430, 440), (440, 330), (520, 250), (530, 120), (640, 40), (700, 0)], fill=(60, 140, 235), width=12, joint='curve'); d.polygon([(430, 400), (410, 450), (430, 438), (450, 450)], fill=(240, 240, 240))
d.rectangle([0, 440, W, H], fill=(9, 12, 15))
for i, t in enumerate(('Map', 'Audio', 'Car', 'Phone')): text(116 + i * 232, 484, t, 30, (235, 238, 240) if i == 0 else (120, 130, 140))
d.rounded_rectangle([24, 24, 300, 116], 10, fill=(12, 16, 20)); text(44, 52, '180 m', 34, a='lm'); text(44, 90, 'Harbour Street', 22, (150, 160, 170), 'lm'); im.save('Assets/Art/Cars/ScreenCentre_BC.png')
