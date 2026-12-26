"""Static Inter fonts for the UI from the copy that ships with Blender (SIL Open Font License). python tools/make_fonts.py"""
import sys, types, subprocess
b = types.ModuleType('brotli'); b.decompress = lambda d: subprocess.run(['node', '-e', "let c=[];process.stdin.on('data',d=>c.push(d)).on('end',()=>process.stdout.write(require('zlib').brotliDecompressSync(Buffer.concat(c))))"], input=d, stdout=subprocess.PIPE, check=True).stdout
b.error = Exception; sys.modules['brotli'] = b
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer
for name, w in (('Inter', 460), ('InterBold', 680)):
    f = TTFont('Temp_ref/fonts/Inter.woff2'); print([(a.axisTag, a.minValue, a.maxValue) for a in f['fvar'].axes]); n = f['name']
    for r in n.names:
        if r.nameID in (0, 13): print(str(r)[:120])
    f = instancer.instantiateVariableFont(f, {a.axisTag: (w if a.axisTag == 'wght' else a.maxValue) for a in f['fvar'].axes})
    have = set(f.getGlyphOrder()); sub = {}
    for rec in f['GSUB'].table.FeatureList.FeatureRecord:
        if rec.FeatureTag == 'tnum':
            for li in rec.Feature.LookupListIndex:
                for st in f['GSUB'].table.LookupList.Lookup[li].SubTable:
                    st = getattr(st, 'ExtSubTable', st); sub.update(getattr(st, 'mapping', {}))
    for t in f['cmap'].tables:
        for c in (*range(48, 58), 58, 46): 
            if c in t.cmap and t.cmap[c] in sub: t.cmap[c] = sub[t.cmap[c]]
    for i, v in ((1, name), (4, name), (6, name), (16, name)): n = f['name']; n.setName(v, i, 3, 1, 0x409)
    f.flavor = None; f.save(f'Assets/Resources/Ui/Fonts/{name}.ttf'); print(name, len(have), len(sub))
