#!/bin/sh
# tools/editor.sh: start the Editor on this project if it is not running, and wait until it answers.
cd "$(dirname "$0")/.."
up() { tools/u.sh editor status 2>/dev/null | grep -q "status: ready"; }
up && { echo ready; exit 0; }
[ -f Logs/Editor.log ] && cp Logs/Editor.log Logs/Editor-last.log
powershell -NoProfile -c "Start-Process 'C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe' -ArgumentList '-projectPath','$(cygpath -w "$PWD")','-force-d3d12','-ignorecompilererrors','-logFile','$(cygpath -w "$PWD/Logs/Editor.log")'"
for i in $(seq 1 45); do sleep 2; up && { tools/u.sh editor set_auto_tick --enabled true >/dev/null; echo started; exit 0; }; done; echo "not ready yet"; exit 1
