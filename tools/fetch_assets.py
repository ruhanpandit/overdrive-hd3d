"""Downloads CC0 assets from polyhaven.com and ambientcg.com only, and packs them for HDRP.
    python -I tools/fetch_assets.py <output folder> <list.txt>
List lines: "acg <id> [2K|4K]", "tex <id> [2k|4k]", "model <id> [1k|2k]", "hdri <id> [2k|4k]".
Raw downloads are cached in SourceDownloads/ (not in git). Records go to tools/asset_log.json,
which tools/licences.py turns into ASSET_LICENSES.md."""
import sys, os, io, json, re, site, zipfile, urllib.request, urllib.parse, concurrent.futures as cf
sys.path.append(site.getusersitepackages())  # -I leaves this out
from PIL import Image
import numpy as np
Image.MAX_IMAGE_PIXELS = 300_000_000
OUT, LIST = sys.argv[1], sys.argv[2]
RAW, LOG = 'SourceDownloads', 'tools/asset_log.json'
OK_HOSTS = ('polyhaven.com', 'polyhaven.org', 'ambientcg.com', 'struffelproductions.com')

def get(url):
    host = urllib.parse.urlparse(url).hostname or ''
    if not any(host == h or host.endswith('.' + h) for h in OK_HOSTS): raise ValueError('host not allowed: ' + host)
    p = os.path.join(RAW, re.sub(r'[^A-Za-z0-9._-]', '_', url.split('//', 1)[1])[-150:])
    if not os.path.exists(p):
        r = urllib.request.Request(url, headers={'User-Agent': 'asset-fetch'})
        data = urllib.request.urlopen(r, timeout=90).read()
        with open(p + '.part', 'wb') as f: f.write(data)
        os.replace(p + '.part', p)
    with open(p, 'rb') as f: return f.read()

def img(b): return Image.open(io.BytesIO(b))
def grey(b, size):
    if b is None: return None
    im = img(b)
    a = np.asarray(im)
    if a.ndim == 3: a = a[..., 0]
    if a.dtype == np.uint16 or a.dtype == np.int32: a = (a.astype(np.float32) / 257).astype(np.uint8)
    im = Image.fromarray(a.astype(np.uint8))
    return np.asarray(im if im.size == size else im.resize(size, Image.LANCZOS))
def save_mask(path, size, metal, ao, rough):
    full = lambda v: np.full((size[1], size[0]), v, np.uint8)
    m = np.dstack([metal if metal is not None else full(0), ao if ao is not None else full(255), full(128), 255 - rough if rough is not None else full(90)])
    Image.fromarray(m, 'RGBA').save(path, compress_level=3)
def put(path, b, mode='RGB'):
    im = img(b)
    if im.mode not in ('RGB', 'RGBA'): im = im.convert(mode)
    im.save(path, compress_level=3) if path.endswith('.png') else im.convert('RGB').save(path, quality=95)

def acg(i, res='2K'):
    url = f'https://ambientcg.com/get?file={i}_{res}-JPG.zip'
    z = zipfile.ZipFile(io.BytesIO(get(url)))
    f = {}
    for n in z.namelist():
        m = re.fullmatch(re.escape(i) + r'_[^/\\]*?_(Color|NormalGL|Roughness|Metalness|AmbientOcclusion|Emission|Displacement|Opacity)\.jpg', n)
        if m: f[m[1]] = z.read(n)
    d = f'{OUT}/Textures/{i}'; os.makedirs(d, exist_ok=True)
    size = img(next(iter(f.values()))).size
    if 'Color' in f:
        if 'Opacity' in f:
            c = np.asarray(img(f['Color']).convert('RGB')); a = grey(f['Opacity'], size)
            Image.fromarray(np.dstack([c, a]), 'RGBA').save(f'{d}/{i}_BC.png', compress_level=3)
        else: put(f'{d}/{i}_BC.jpg', f['Color'])
    if 'NormalGL' in f: put(f'{d}/{i}_N.png', f['NormalGL'])
    if 'Emission' in f: put(f'{d}/{i}_E.jpg', f['Emission'])
    if 'Displacement' in f: Image.fromarray(grey(f['Displacement'], size)).save(f'{d}/{i}_H.png')
    save_mask(f'{d}/{i}_M.png', size, grey(f.get('Metalness'), size), grey(f.get('AmbientOcclusion'), size), grey(f.get('Roughness'), size))
    return dict(source='ambientcg.com', page=f'https://ambientcg.com/a/{i}', author='ambientCG (Lennart Demes)', files=sorted(os.listdir(d)))

def info(i): return json.loads(get(f'https://api.polyhaven.com/info/{i}'))
def record(i, files): return dict(source='polyhaven.com', page=f'https://polyhaven.com/a/{i}', author=', '.join(info(i).get('authors', {})) or 'Poly Haven', files=files)

def tex(i, res='2k'):
    j = json.loads(get(f'https://api.polyhaven.com/files/{i}'))
    pick = lambda k, exts=('jpg', 'png'): next((get(j[k][res][e]['url']) for e in exts if k in j and res in j[k] and e in j[k][res]), None)
    d = f'{OUT}/Textures/{i}'; os.makedirs(d, exist_ok=True)
    col = pick('Diffuse') or pick('diff') or pick('Color')
    size = img(col).size
    put(f'{d}/{i}_BC.jpg', col)
    put(f'{d}/{i}_N.png', pick('nor_gl', ('png', 'jpg')))
    save_mask(f'{d}/{i}_M.png', size, grey(pick('Metal'), size), grey(pick('AO'), size), grey(pick('Rough'), size))
    h = pick('Displacement', ('png', 'jpg'))
    if h: Image.fromarray(grey(h, size)).save(f'{d}/{i}_H.png')
    return record(i, sorted(os.listdir(d)))

def model(i, res='1k'):
    j = json.loads(get(f'https://api.polyhaven.com/files/{i}'))
    e = j['gltf'][res]['gltf']
    d = f'{RAW}/models/{i}'; os.makedirs(d + '/textures', exist_ok=True)
    with open(f'{d}/{i}.gltf', 'wb') as f: f.write(get(e['url']))
    for name, part in e['include'].items():
        q = os.path.normpath(name).replace('\\', '/')
        if q.startswith('..') or os.path.isabs(q) or ':' in q: raise ValueError('odd path ' + name)
        os.makedirs(os.path.dirname(f'{d}/{q}') or d, exist_ok=True)
        with open(f'{d}/{q}', 'wb') as f: f.write(get(part['url']))
    return record(i, [f'{i}.gltf'] + sorted(e['include']))

def hdri(i, res='4k'):
    j = json.loads(get(f'https://api.polyhaven.com/files/{i}'))
    d = f'{OUT}/HDRI'; os.makedirs(d, exist_ok=True)
    with open(f'{d}/{i}.hdr', 'wb') as f: f.write(get(j['hdri'][res]['hdr']['url']))
    return record(i, [f'{i}.hdr'])

def run(line):
    p = line.split()
    try: return p[1], dict(kind=p[0], res=p[2] if len(p) > 2 else 'default', licence='CC0 1.0', **{'acg': acg, 'tex': tex, 'model': model, 'hdri': hdri}[p[0]](*p[1:]))
    except Exception as e: return p[1], f'{type(e).__name__}: {e}'
os.makedirs(RAW, exist_ok=True)
log = json.load(open(LOG)) if os.path.exists(LOG) else {}
lines = [l.strip() for l in open(LIST) if l.strip() and l[0] != '#']
lines = [l for l in lines if l.split()[1] not in log]
bad = 0
with cf.ThreadPoolExecutor(6) as ex:
    for i, r in ex.map(run, lines):
        if isinstance(r, str): bad += 1; print('FAILED', i, r)
        else:
            log[i] = r
            json.dump(log, open(LOG, 'w'), indent=1, sort_keys=True)
print(len(lines) - bad, 'fetched,', bad, 'failed,', len(log), 'in the log')
