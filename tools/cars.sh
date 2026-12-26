#!/bin/sh
# tools/cars.sh "<car ids>" "<angle:distance:height ...>": the cars in the garage, without the menu -> Temp_ref/p/car_<id>_<n>.png and a sheet in Temp_ref/z.png
cd "$(dirname "$0")/.."; e() { tools/e.sh 30 "$1"; }; tools/menu.sh Temp_ref/p/menu.png >/dev/null; F=""
e 'UnityEngine.Object.FindAnyObjectByType<UnityEngine.UIElements.UIDocument>().rootVisualElement.style.display = UnityEngine.UIElements.DisplayStyle.None; return "";' >/dev/null
for c in $1; do i=0; for v in $2; do i=$((i + 1)); a=${v%%:*}; r=${v#*:}; d=${r%%:*}; h=${r#*:}
e "var g = UnityEngine.Object.FindAnyObjectByType<Overdrive.Game.GarageStage>(); g.Show(\"$c\"); var t = g.GetType(); var f = System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance; t.GetField(\"angle\",f).SetValue(g,${a}f); t.GetField(\"time\",f).SetValue(g,0f); g.distance=${d}f; g.height=${h}f; g.look = new UnityEngine.Vector3(0,0.6f,0); return \"\";" >/dev/null; sleep 1.6; f=Temp_ref/p/car_${c}_$i.png; rm -f $f; e "return Overdrive.EditorTools.Drive.Shot(\"$f\");" >/dev/null; sleep 1; F="$F $f"; done; done
python - $F <<'PY'
import sys
from PIL import Image
a=sys.argv[1:]; w=960; o=Image.new('RGB',(w*2,540*((len(a)+1)//2)))
for i,f in enumerate(a): o.paste(Image.open(f).convert('RGB').resize((w,540)),(i%2*w,i//2*540))
o.save('Temp_ref/z.png')
PY
tools/u.sh editor.playmode stop >/dev/null 2>&1
