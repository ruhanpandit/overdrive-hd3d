"""python tools/stack.py out.png a.png b.png ...: stacks images in one column."""
import sys
from PIL import Image
a = [Image.open(p).convert('RGB') for p in sys.argv[2:]]
s = Image.new('RGB', (max(i.width for i in a), sum(i.height for i in a))); y = 0
for i in a: s.paste(i, (0, y)); y += i.height
s.save(sys.argv[1])
