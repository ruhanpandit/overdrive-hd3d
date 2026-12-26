"""Contact sheet of ambientCG previews: python -I tools/sheet_acg.py out.jpg id id ..."""
import sys, os, site, urllib.request, concurrent.futures as cf
sys.path.append(site.getusersitepackages())  # -I leaves this out
from PIL import Image, ImageDraw
out, ids = sys.argv[1], sys.argv[2:]
D = 'SourceDownloads/thumbs/'
def get(i):
    p = D + i + '.png'
    if not os.path.exists(p):
        r = urllib.request.Request(f'https://acg-media.struffelproductions.com/file/ambientCG-Web/media/thumbnail/256-PNG/{i}.png', headers={'User-Agent': 'asset-fetch'})
        try: open(p, 'wb').write(urllib.request.urlopen(r, timeout=20).read())
        except Exception as e: print(i, e); return None
    return Image.open(p).convert('RGB')
with cf.ThreadPoolExecutor(12) as ex: ims = list(ex.map(get, ids))
C, S = 9, 210
W = Image.new('RGB', (C * S, ((len(ids) + C - 1) // C) * (S + 14)), 'white'); dr = ImageDraw.Draw(W)
for k, (i, im) in enumerate(zip(ids, ims)):
    x, y = k % C * S, k // C * (S + 14)
    if im: im.thumbnail((S - 4, S - 4)); W.paste(im, (x, y))
    dr.text((x + 2, y + S - 2), i, fill='black')
W.save(out)
