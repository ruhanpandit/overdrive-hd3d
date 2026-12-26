"""Contact sheet of Poly Haven previews: python -I tools/sheet.py out.png id id ..."""
import sys, os, site, urllib.request, concurrent.futures as cf
sys.path.append(site.getusersitepackages())  # -I leaves this out
from PIL import Image, ImageDraw
out, ids = sys.argv[1], sys.argv[2:]
D = 'SourceDownloads/thumbs/'
def get(i):
    p = D + i + '.png'
    if not os.path.exists(p):
        r = urllib.request.Request(f'https://cdn.polyhaven.com/asset_img/thumbs/{i}.png?width=256&height=256', headers={'User-Agent': 'asset-fetch'})
        try: open(p, 'wb').write(urllib.request.urlopen(r, timeout=30).read())
        except Exception as e: print(i, e); return None
    return Image.open(p).convert('RGB')
with cf.ThreadPoolExecutor(8) as ex: ims = list(ex.map(get, ids))
C, S = 8, 230
W = Image.new('RGB', (C * S, ((len(ids) + C - 1) // C) * (S + 16)), 'white'); dr = ImageDraw.Draw(W)
for k, (i, im) in enumerate(zip(ids, ims)):
    x, y = k % C * S, k // C * (S + 16)
    if im: im.thumbnail((S - 4, S - 4)); W.paste(im, (x, y))
    dr.text((x + 2, y + S - 2), i[:36], fill='black')
W.save(out)
