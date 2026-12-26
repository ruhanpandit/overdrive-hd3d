#!/bin/sh
# tools/rebuild_all.sh ["<Theme>:<track id> ..."]: builds and bakes every track again and measures its edges. The Editor is restarted now and then, because it keeps growing. Results in Temp_ref/rebuild.txt.
cd "$(dirname "$0")/.."; n=0; : > Temp_ref/rebuild.txt
for p in ${1:-City:neon-city Desert:desert-run Oval:overdrive-oval Harbor:harbor-nine Reactor:reactor-loop Glasshouse:glasshouse Skybridge:skybridge Polar:polar-array Orbital:orbital-ring}; do
  [ $n -gt 0 ] && [ $((n % 3)) = 0 ] && { powershell -NoProfile -ExecutionPolicy Bypass -File tools/kill_editor.ps1; sleep 5; }; n=$((n + 1))
  tools/editor.sh || { echo "no Editor, stopped before $p"; exit 1; }
  { echo "== $p $(date +%T)"; tools/bake.sh ${p%:*} 2>&1 | tail -3 | cut -c1-200; tools/e.sh 170 "return Overdrive.EditorTools.Contact.Edges(\"${p#*:}\") + \" | \" + Overdrive.EditorTools.Contact.Road(\"${p#*:}\");"; } 2>&1 | tee -a Temp_ref/rebuild.txt
done; echo "ALL TRACKS $(date +%T)"
