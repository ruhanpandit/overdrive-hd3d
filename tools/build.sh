#!/bin/sh
# tools/build.sh [wait]: a release build of every finished scene into Builds/Overdrive, best from a freshly started Editor, because memory runs short.
# The build runs inside the Editor, so if this script is stopped, "tools/build.sh wait" picks it up again.
cd "$(dirname "$0")/.."
if [ "$1" != wait ]; then
  tools/editor.sh || exit 1
  tools/e.sh 100 'UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene); return Overdrive.EditorTools.GameAssets.Run();'; rm -rf Builds/Overdrive; date +%s > Temp_ref/build_start
  tools/u.sh build run --target StandaloneWindows64 --output-path Builds/Overdrive/Overdrive.exe --options '["DetailedBuildReport"]' --confirm true 2>&1 | tail -3 | cut -c1-300; sleep 10
fi
t=$(cat Temp_ref/build_start); n=0
while :; do s=$(timeout 60 tools/u.sh build status 2>&1); case "$s" in *ompleted*|*ailed*|*ancelled*|*ucceeded*) break;; esac; n=$((n + 1)); [ $n -gt ${TRIES:-52} ] && { echo "still building, $(($(date +%s) - t)) s"; exit 2; }; sleep 10; done
echo "$s" | grep -iE "status|result|error|warning|size|time" | cut -c1-240 | head -20; echo "$(($(date +%s) - t)) s"; du -sh Builds/Overdrive
mkdir -p Builds/Overdrive/Licences && cp Licences/* ASSET_LICENSES.md Builds/Overdrive/Licences/
