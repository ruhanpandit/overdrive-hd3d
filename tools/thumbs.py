"""Track cards: crops of the realism-check pictures, 672 x 412, into Assets/Resources/Thumbs."""
import os
from PIL import Image
PICK = {'neon-city': 'r3_4wide', 'desert-run': 'r3_4wide', 'overdrive-oval': 'r3_5car', 'harbor-nine': 'r3_4wide', 'reactor-loop': 'r3_4wide', 'glasshouse': 'r3_4wide', 'skybridge': 'r3_4wide', 'polar-array': 'r2_4wide', 'orbital-ring': 'r2_6worst'}
import glob
root = [d for d in glob.glob('Assets/**/Resources', recursive=True)][0]; out = root + '/Thumbs'; os.makedirs(out, exist_ok=True)
for t, n in PICK.items():
    im = Image.open(f'Screenshots/{t}/{n}.jpg').convert('RGB'); w, h = im.size; k = 672 / 412; cw = min(w, int(h * k)); im.crop(((w - cw) // 2, 0, (w + cw) // 2, h)).resize((672, 412), Image.LANCZOS).save(f'{out}/{t}.png')
print(out, len(PICK))
