"""Packs CC0 interior panoramas into one 4 x 8 atlas for the Room shader. python -I tools/interiors.py <folder of .hdr> <out.png>
Each cell covers 200 by 100 degrees, centred on what you see looking straight in from the street."""
import sys, site; sys.path.append(site.getusersitepackages())
import numpy as np
from PIL import Image
SRC, OUT = sys.argv[1:3]
SHOPS = [('decor_shop', .38), ('comfy_cafe', .55), ('phone_shop', .80), ('gear_store', .62), ('witsand_woolshop', .45), ('warm_restaurant_night', .60), ('warm_bar', .68), ('billiard_hall', .02), ('cinema_lobby', .75), ('gym_01', .5), ('witsand_woolshop', .72), ('artist_workshop', .95), ('newman_cafeteria', .25), ('decor_shop', .62), ('autoshop_01', .9), ('reading_room', .3)]
ROOMS = [('hotel_room', .30), ('lythwood_lounge', .10), ('lythwood_room', .15), ('relax_inn_seaview_suite', .22), ('cabin', .40), ('wooden_lounge', .65), ('reading_room', .85), ('hotel_room', .93), ('comfy_cafe', .33), ('unfinished_office_night', .15), ('lythwood_room', .0), ('artist_workshop', .08), ('wooden_lounge', .15), ('cabin', .68), ('reading_room', .3), ('relax_inn_seaview_suite', .0)]
def rgbe(path):
    b = open(path, 'rb').read(); at = b.index(b'\n\n') + 2; end = b.index(b'\n', at); h, w = int(b[at:end].split()[1]), int(b[at:end].split()[3]); p = end + 1; o = np.zeros((h, w, 4), np.uint8)
    for y in range(h):
        assert b[p] == 2 and b[p + 1] == 2; p += 4
        for c in range(4):
            x = 0
            while x < w:
                n = b[p]; p += 1
                if n > 128: o[y, x:x + n - 128, c] = b[p]; p += 1; x += n - 128
                else: o[y, x:x + n, c] = np.frombuffer(b, np.uint8, n, p); p += n; x += n
    return o[..., :3].astype(np.float32) * np.exp2(o[..., 3:].astype(np.float32) - 136)
atlas = Image.new('RGB', (4096, 4096)); done = {}
for i, (n, u) in enumerate(SHOPS + ROOMS):
    if n not in done: done[n] = rgbe(f'{SRC}/{n}.hdr')
    a = done[n]; h, w = a.shape[:2]; a = np.roll(a, int(round((.5 - u) * w)), 1); a = a[int(h * 40 / 180):int(h * 140 / 180), int(w * 80 / 360):int(w * 280 / 360)]; h, w = a.shape[:2]; l = a @ [.2126, .7152, .0722]; band = l[h * 3 // 10:h * 7 // 10]; a = a / (np.percentile(band, 60) + 1e-6) * .16
    l = (a @ [.2126, .7152, .0722])[..., None]; a = np.where(l > .6, l + (a - l) * .6, a); a = np.clip(a, 0, 1); s = np.where(a < .0031308, a * 12.92, 1.055 * a ** (1 / 2.4) - .055)
    atlas.paste(Image.fromarray((s * 255 + .5).astype(np.uint8)).resize((1024, 512), Image.LANCZOS), (i % 4 * 1024, i // 4 * 512))
atlas.save(OUT, compress_level=3); atlas.resize((1600, 1600)).save('Temp_ref/atlas.jpg')
