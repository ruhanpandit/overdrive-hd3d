"""python tools/stack.py <width> <image>...: puts pictures under each other in Temp_ref/z.png"""
import sys
from PIL import Image
w = int(sys.argv[1]); a = [Image.open(f).convert('RGB') for f in sys.argv[2:]]; a = [i.resize((w, i.height * w // i.width)) for i in a]
o = Image.new('RGB', (w, sum(i.height for i in a))); y = 0
for i in a: o.paste(i, (0, y)); y += i.height
o.save('Temp_ref/z.png')
