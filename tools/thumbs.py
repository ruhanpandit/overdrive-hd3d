"""Track cards: crops of the realism-check pictures, 672 x 412, into Assets/Resources/Thumbs."""
import os
from PIL import Image
PICK = {t: 'r4_4wide' for t in ('neon-city', 'desert-run', 'overdrive-oval', 'harbor-nine', 'glasshouse', 'skybridge', 'polar-array', 'orbital-ring')}; PICK['reactor-loop'] = 'r4_5car'
import glob
root = [d for d in glob.glob('Assets/**/Resources', recursive=True)][0]; out = root + '/Thumbs'; os.makedirs(out, exist_ok=True)
for t, n in PICK.items():
    im = Image.open(f'Screenshots/{t}/{n}.jpg').convert('RGB'); w, h = im.size; k = 672 / 412; cw = min(w, int(h * k)); im.crop(((w - cw) // 2, 0, (w + cw) // 2, h)).resize((672, 412), Image.LANCZOS).save(f'{out}/{t}.png')
print(out, len(PICK))
