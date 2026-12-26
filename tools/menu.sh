#!/bin/sh
# tools/menu.sh <out.png>: open the garage, play, and photograph what is on screen.
cd "$(dirname "$0")/.."; e() { tools/e.sh "$1" "$2"; }; tools/u.sh editor.playmode stop >/dev/null 2>&1; e 60 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Garage.unity"); return Overdrive.EditorTools.Drive.Size();' >/dev/null
tools/u.sh editor.playmode start --run-in-background true >/dev/null 2>&1; sleep 7; e 30 "return Overdrive.EditorTools.Drive.Shot(\"$1\");"; sleep 2
