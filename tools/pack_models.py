"""python -I tools/pack_models.py <models dir> <out dir>: textures per material as _BC, _N, _M (R metal, G occlusion, A smoothness)."""
import json, os, sys, site
sys.path.append(site.getusersitepackages())
from PIL import Image
from concurrent.futures import ThreadPoolExecutor
src, out = sys.argv[1:3]
def one(i):
    g = json.load(open(f'{src}/{i}/{i}.gltf')); d = f'{out}/{i}'; os.makedirs(d, exist_ok=True); res = {}
    img = lambda t: None if t is None else f"{src}/{i}/" + g['images'][g['textures'][t['index']]['source']]['uri']
    done = set()
    for m in g['materials']:
        n = m['name']; p = m.get('pbrMetallicRoughness', {}); bc, arm, nor = img(p.get('baseColorTexture')), img(p.get('metallicRoughnessTexture')), img(m.get('normalTexture'))
        res[n] = dict(alpha=m.get('alphaMode', 'OPAQUE'), color=p.get('baseColorFactor'), bc=bool(bc))
        if n in done: continue
        done.add(n)
        if bc: Image.open(bc).convert('RGBA' if m.get('alphaMode') else 'RGB').save(f'{d}/{n}_BC.png')
        if nor: Image.open(nor).convert('RGB').save(f'{d}/{n}_N.png')
        if arm:
            r, gg, b = Image.open(arm).convert('RGB').split(); Image.merge('RGBA', (b, r, Image.new('L', r.size, 128), gg.point(lambda v: 255 - v))).save(f'{d}/{n}_M.png')
    json.dump(res, open(f'{d}/materials.json', 'w'), indent=1); return i
with ThreadPoolExecutor(6) as ex: print(*ex.map(one, [i for i in sorted(os.listdir(src)) if not i.startswith('tree')]))
