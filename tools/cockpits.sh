#!/bin/sh
# tools/cockpits.sh "<car ids>": cockpit, bonnet and chase view of each car in the open track -> Temp_ref/z.png
cd "$(dirname "$0")/.."; e() { tools/e.sh 60 "$1"; }; F=""; tools/play.sh Temp_ref/p/c0 "2:0:x" "" keep >/dev/null 2>&1
for c in $1; do e "var a = Overdrive.Game.App.I; a.Store.Data.car = \"$c\"; return Overdrive.EditorTools.Drive.Restart();" >/dev/null; sleep 6
for v in 7:3 8:2 9:0; do f=Temp_ref/p/ck_${c}_${v#*:}.png; e "return Overdrive.EditorTools.Drive.To(${v%%:*}f,${v#*:});" >/dev/null; sleep 1.5; rm -f $f; e "return Overdrive.EditorTools.Drive.Shot(\"$f\");" >/dev/null; sleep 1.2; F="$F $f"; done; done
python - $F <<'PY'
import sys
from PIL import Image
a=sys.argv[1:]; w=800; o=Image.new('RGB',(w*3,450*((len(a)+2)//3)))
for i,f in enumerate(a): o.paste(Image.open(f).convert('RGB').resize((w,450)),(i%3*w,i//3*450))
o.save('Temp_ref/z.png')
PY
tools/u.sh editor.playmode stop >/dev/null 2>&1
