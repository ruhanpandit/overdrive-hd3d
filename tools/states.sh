#!/bin/sh
# tools/states.sh "<track ids>": records the GPU pipeline states each track uses -> Assets/Resources/States. Needs a development build in Builds/Trace (only those can record; tools/trace_build.sh). Build the game again afterwards.
cd "$(dirname "$0")/.."; W=$(pwd -W); mkdir -p Assets/Resources/States
for t in $1; do Builds/Trace/Overdrive.exe -bench $t -q 2 -seconds ${S:-40} -dlss 1 -out "$W/Temp_ref/bench" -logFile "$W/Temp_ref/bench/trace.log" -trace "$W/Assets/Resources/States/$t.graphicsstate" >/dev/null 2>&1; echo "$t exit $?"; grep "^TRACE" Temp_ref/bench/trace.log; done; ls -la Assets/Resources/States
