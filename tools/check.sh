#!/bin/sh
# CAR=<id> OUT=<folder> checks another car. tools/check.sh <track id> <round> ["<worst: u d height lookU lookD lookHeight fov>"] [seconds of driving]: the six pictures of the realism check, into Screenshots/<track>/r<round>_*.png
cd "$(dirname "$0")/.."; T=$1; D=${OUT:-Screenshots/$T}; mkdir -p $D; P=$D/r$2; S=${4:-14}
e() { tools/e.sh "$1" "$2"; }; snap() { rm -f "$P"_$1.png; e 30 "return Overdrive.EditorTools.Drive.Shot(\"${P}_$1.png\");" >/dev/null; sleep 1.5; }
tools/u.sh editor.playmode stop >/dev/null 2>&1; e 90 "return Overdrive.EditorTools.Shots.Open(\"$T\");" >/dev/null
tools/play.sh "$P" "$S:0:1chase 5:3:2cockpit" "" keep
e 60 'Overdrive.EditorTools.Drive.To(4f,0); return "";' >/dev/null; sleep 1; v() { e 30 "return Overdrive.EditorTools.Drive.View($2);" >/dev/null; sleep 1.6; snap $1; }
v 3trackside "5.2f,0.42f,9f,-0.4f,0.6f,0f,38f"; v 5car "-2.9f,0.95f,4.1f,0f,0.5f,0.3f,42f"; v 4wide "${WIDE:-9f,9f,-26f,0f,0.5f,22f,62f}"
[ -n "$3" ] && { set -- $3; e 30 "var i=UnityEngine.Object.FindAnyObjectByType<Overdrive.Game.TrackInfo>(); var t=Overdrive.Game.App.I.Runner.Race.Track; UnityEngine.Vector3 A(double u,double d,float h){ t.At(u/t.Ds,out Overdrive.Sim.Sample s); return Overdrive.Game.SimSpace.Beside(s,d)+UnityEngine.Vector3.up*h; } var c=Overdrive.Game.App.I.Runner.Cam; c.transform.position=A($1,$2,$3f); c.transform.LookAt(A($4,$5,$6f)); c.fieldOfView=$7; return 0;" >/dev/null; sleep 1.6; snap 6worst; }
tools/u.sh editor.playmode stop >/dev/null 2>&1; python tools/stack.py 1150 $(ls "$P"_*.png); python tools/jpg.py "$P"
