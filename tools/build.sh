#!/bin/sh
# tools/build.sh: a release build of every finished scene into Builds/Overdrive. Prints the result.
cd "$(dirname "$0")/.."; tools/u.sh editor.playmode stop >/dev/null 2>&1; tools/e.sh 60 'return Overdrive.EditorTools.GameAssets.Run();'; rm -rf Builds/Overdrive; t=$(date +%s)
tools/u.sh build run --target StandaloneWindows64 --output-path Builds/Overdrive/Overdrive.exe --options '["DetailedBuildReport"]' --confirm true 2>&1 | tail -3 | cut -c1-300; sleep 15
while :; do sleep 10; s=$(tools/u.sh build status 2>&1); case "$s" in *ompleted*|*ailed*|*ancelled*|*ucceeded*) break;; esac; [ $(($(date +%s) - t)) -gt 3000 ] && break; done
echo "$s" | grep -iE "status|result|error|warning|size|time" | cut -c1-240 | head -20; echo "$(($(date +%s) - t)) s"; ls -la Builds/Overdrive | head; du -sh Builds/Overdrive
mkdir -p Builds/Overdrive/Licences && cp Licences/* ASSET_LICENSES.md Builds/Overdrive/Licences/
