#!/bin/sh
# tools/trace_build.sh: a development build into Builds/Trace, for tools/states.sh.
cd "$(dirname "$0")/.."; tools/editor.sh || exit 1
tools/u.sh build run --target StandaloneWindows64 --output-path Builds/Trace/Overdrive.exe --options '["Development"]' --confirm true 2>&1 | tail -3 | cut -c1-300; sleep 10
n=0; while :; do s=$(timeout 60 tools/u.sh build status 2>&1); case "$s" in *ompleted*|*ailed*|*ancelled*|*ucceeded*) break;; esac; n=$((n + 1)); [ $n -gt 50 ] && { echo "still building"; exit 2; }; sleep 10; done; echo "$s" | grep -iE "result|totalErrors|buildTimeMs"
