"""python tools/palette.py: Crowd_BC.png, 8x8 flat cells of clothes, skin and hair colours (rows 0-4 clothes, 5 trousers, 6 skin, 7 hair and hats). Muted, as clothes are under floodlights."""
from PIL import Image; import colorsys, random
random.seed(4); im = Image.new('RGB', (128, 128)); px = im.load()
def cell(x, y, c):
    for i in range(16):
        for j in range(16): k = 1 + random.uniform(-.06, .06); px[x * 16 + i, y * 16 + j] = tuple(int(max(0, min(255, v * k))) for v in c)
for y in range(8):
    for x in range(8):
        if y < 5:
            h, s, v = random.choice([(random.random(), random.uniform(.05, .2), random.uniform(.12, .8)), (random.choice([0, .02, .58, .62, .1, .35]), random.uniform(.35, .75), random.uniform(.2, .6))]); c = [255 * q for q in colorsys.hsv_to_rgb(h, s, v)]
        elif y == 5: c = random.choice([(38, 44, 60), (28, 28, 30), (70, 66, 58), (52, 60, 82), (90, 84, 70)])
        elif y == 6: c = [(226, 184, 156), (205, 156, 124), (170, 118, 86), (120, 78, 54), (84, 54, 40), (236, 198, 172), (190, 138, 104), (146, 98, 70)][x]
        else: c = [(30, 24, 20), (62, 42, 28), (110, 78, 46), (24, 22, 22), (150, 120, 80), (180, 40, 36), (220, 220, 216), (40, 60, 110)][x]
        cell(x, y, c)
im.save('Assets/Art/Trackside/Crowd_BC.png')
# Chain link: 6 x 6 diamonds in a tile, wire 3.4 mm in 60 mm, alpha is coverage.
from PIL import ImageDraw
N = 2048; a = Image.new('L', (N, N), 0); d = ImageDraw.Draw(a); c = N / 6; w = int(N * .0034 / .36)
for k in range(-14, 15): d.line([(k * c, 0), (k * c + N, N)], fill=255, width=w); d.line([(k * c + N, 0), (k * c, N)], fill=255, width=w)
a = a.resize((512, 512), Image.LANCZOS); m = Image.new('RGB', (512, 512), (150, 152, 154)); m.putalpha(a); m.save('Assets/Art/Trackside/Chainlink_BC.png')
