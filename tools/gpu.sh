#!/bin/sh
# tools/gpu.sh <track> [seconds into the race]: GPU time of each HDRP pass, in the Editor's game view.
cd "$(dirname "$0")/.."; e() { tools/e.sh "$1" "$2"; }; tools/u.sh editor.playmode stop >/dev/null 2>&1
e 60 "UnityEditor.SceneManagement.EditorSceneManager.OpenScene(\"Assets/Scenes/Tracks/$1.unity\"); Overdrive.EditorTools.Drive.Size(); Overdrive.Game.App.AutoDrive = true; return \"\";" >/dev/null
tools/u.sh editor.playmode start --run-in-background true >/dev/null 2>&1; sleep 12; [ -n "$3" ] && e 20 "$3"
P='var t = typeof(UnityEngine.Rendering.HighDefinition.HDRenderPipeline).Assembly.GetType("UnityEngine.Rendering.HighDefinition.HDProfileId"); var g = typeof(UnityEngine.Rendering.ProfilingSampler).GetMethod("Get").MakeGenericMethod(t);'
e 30 "$P foreach (var v in System.Enum.GetValues(t)) { var s = (UnityEngine.Rendering.ProfilingSampler)g.Invoke(null, new object[]{v}); if (s != null) s.enableRecording = true; } return \"\";" >/dev/null; sleep ${2:-6}
e 30 "$P var l = new System.Collections.Generic.List<(float,string,float)>(); foreach (var v in System.Enum.GetValues(t)) { var s = (UnityEngine.Rendering.ProfilingSampler)g.Invoke(null, new object[]{v}); if (s != null && s.gpuElapsedTime > 0.04f) l.Add((s.gpuElapsedTime, v.ToString(), s.cpuElapsedTime)); } l.Sort((a,b)=>b.Item1.CompareTo(a.Item1)); string o=\"\"; foreach (var x in l) o += x.Item1.ToString(\"F2\")+\" \"+x.Item2+\"\\n\"; return o + UnityEngine.QualitySettings.GetQualityLevel();"
tools/u.sh editor.playmode stop >/dev/null 2>&1
