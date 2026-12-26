#!/bin/sh
# tools/shots.sh <prefix> "<views>" [warm frames]: stills from the open scene, plus Temp_ref/z.png with all of them.
cd "$(dirname "$0")/.."
tools/u.sh script eval --timeout 200 --code "return Overdrive.EditorTools.Shots.Take(\"$1\", \"$2\", ${3:-16});" 2>&1 | cut -c1-500
python - "$1" "$2" <<'P'
import sys, os
from PIL import Image
f = [f'{sys.argv[1]}_{v.split()[0]}.jpg' for v in sys.argv[2].split(';') if v.strip()]
a = [Image.open(p).resize((1200, 675)) for p in f if os.path.exists(p)]
s = Image.new('RGB', (1200, 675 * len(a)))
for i, m in enumerate(a): s.paste(m, (0, 675 * i))
s.save('Temp_ref/z.png')
P
nvidia-smi --query-gpu=memory.used --format=csv,noheader
