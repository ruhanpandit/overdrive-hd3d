#!/bin/sh
# tools/bake.sh <Theme class> [nobuild]: build a track scene, bake its light probes, then its reflection probes.
cd "$(dirname "$0")/.."; e() { tools/u.sh script eval --timeout "$1" --code "$2" 2>&1 | tail -1 | cut -c1-300; }
[ "$2" = "nobuild" ] || e 280 "return Overdrive.EditorTools.$1.Build()+Overdrive.EditorTools.Shots.Stats();"
e 100 'return Overdrive.EditorTools.ProbeBake.Start();'
n=0; while s=$(e 40 "return Overdrive.EditorTools.ProbeBake.Status();" 2>&1); [ "$s" != "idle" ]; do n=$((n+1)); case "$s" in *"No Pipeline"*|*"closed the connection"*) echo "the Editor stopped: $last"; exit 1;; esac; last=$s; [ $n -gt 60 ] && { echo "gave up: $s"; exit 1; }; sleep 3; done; echo "probes: $last"
e 60 'return Overdrive.EditorTools.ProbeBake.Finish();'
i=0; while r=$(e 110 "return Overdrive.EditorTools.ReflectionBake.Run($i,15);"); echo "$r"; [ "${r%% *}" = "15" ]; do i=$((i+15)); done
