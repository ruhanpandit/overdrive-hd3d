#!/bin/sh
# tools/play.sh <prefix> "<seconds>:<camera>:<name> ...": play the open track, start the race again (unless a third argument is given), drive on by AI and take a picture at each stop.
cd "$(dirname "$0")/.."; e() { tools/e.sh "$1" "$2"; }
[ -n "$3" ] || { tools/u.sh editor.playmode stop >/dev/null 2>&1; sleep 1; c=$(tools/u.sh script recompile --wait --timeout 200 2>&1); case "$c" in *"error CS"*) echo "$c" | grep "error CS" | cut -c1-300; exit 1;; esac; }
rm -f Temp_ref/z.png; P=$1; e 30 'return Overdrive.EditorTools.Drive.Size();' >/dev/null; [ "$(e 20 'return UnityEditor.EditorApplication.isPlaying;')" = "True" ] || { tools/u.sh editor.playmode start --run-in-background true >/dev/null 2>&1; for i in 1 2 3 4 5 6 7 8 9 10 11 12; do sleep 2; [ "$(e 20 'return Overdrive.Game.App.I != null && Overdrive.Game.App.I.Runner != null && !Overdrive.Game.App.I.Busy;')" = "True" ] && break; done; }
[ -n "$3" ] || { [ -n "$CAR" ] && e 30 "Overdrive.Game.App.I.Store.Data.car = \"$CAR\"; return 0;" >/dev/null; e 30 "return Overdrive.EditorTools.Drive.Restart();" >/dev/null; for i in 1 2 3 4 5 6 7 8; do sleep 1.5; [ "$(e 20 'return Overdrive.Game.App.I.Runner != null && !Overdrive.Game.App.I.Busy;')" = "True" ] && break; done; }
F=""; for v in $2; do s=${v%%:*}; r=${v#*:}; c=${r%%:*}; n=${r#*:}; e 60 "return Overdrive.EditorTools.Drive.To(${s}f,$c);"; sleep 1.6; f="${P}_$n.png"; rm -f "$f"; e 30 "return Overdrive.EditorTools.Drive.Shot(\"$f\");" >/dev/null; sleep 1.5; F="$F $f"; done
python - $F <<'PY'
import sys
from PIL import Image
i=[Image.open(f).convert('RGB') for f in sys.argv[1:]]; w=1200; i=[x.resize((w,x.height*w//x.width)) for x in i]; o=Image.new('RGB',(w,sum(x.height for x in i))); y=0
for x in i: o.paste(x,(0,y)); y+=x.height
o.save('Temp_ref/z.png'); print([Image.open(f).size for f in sys.argv[1:]])
PY
nvidia-smi --query-gpu=memory.used --format=csv,noheader
[ "$4" = keep ] || tools/u.sh editor.playmode stop >/dev/null 2>&1
