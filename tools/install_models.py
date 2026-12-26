"""python -I tools/install_models.py <packed dir> <Assets/Art/Models> [id ...]: copies textures next to each model. Leaves whose clear parts are painted black get a real alpha."""
import json, os, sys, site, shutil
sys.path.append(site.getusersitepackages())
from PIL import Image
import numpy as np
src, out = sys.argv[1:3]
for i in sys.argv[3:] or sorted(d for d in os.listdir(src) if os.path.isdir(f'{out}/{d}')):
    d = f'{out}/{i}'
    if not os.path.isdir(d) or (os.path.exists(f'{d}/materials.json') and not sys.argv[3:]): continue
    js = json.load(open(f'{src}/{i}/materials.json'))
    for n, m in js.items():
        for s in ('BC', 'N', 'M'):
            f = f'{src}/{i}/{n}_{s}.png'
            if not os.path.exists(f): continue
            if s == 'BC' and m['alpha'] != 'OPAQUE':
                a = np.asarray(Image.open(f).convert('RGBA')).copy()
                if (a[..., 3] < 128).mean() < .02:
                    l = a[..., :3].max(2).astype(np.float32); al = np.clip((l - 9) * 14, 0, 255)
                    if (al < 128).mean() > .05: a[..., 3] = al
                k = a[..., 3] > 128; mean = a[..., :3][k].mean(0) if k.any() else 0; a[..., :3][a[..., 3] < 40] = mean; m['clear'] = round(float((a[..., 3] < 128).mean()), 2); m['mean'] = [int(v) for v in np.atleast_1d(mean)]
                Image.fromarray(a).save(f'{d}/{n}_BC.png')
            else: shutil.copy(f, d)
    json.dump(js, open(f'{d}/materials.json', 'w'), indent=1); print(i, {n: (m['alpha'], m.get('clear')) for n, m in js.items()})
