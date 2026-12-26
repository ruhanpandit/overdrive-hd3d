using System.IO;
using Overdrive.Game;
using Overdrive.Sim;
using UnityEditor;
using UnityEngine;

namespace Overdrive.EditorTools
{
    /// <summary>Helpers for driving the game in play mode from the command line.</summary>
    public static class Drive
    {
        /// <summary>Runs the race forward with the AI at the wheel, then holds it still for a picture.</summary>
        public static string To(float seconds, int camera = 0, bool freeze = false)
        {
            RaceRunner r = App.I.Runner; r.Race.Bot = true; r.Frozen = false; Application.runInBackground = true; for (int i = 0; i < seconds * 60; i++) r.Tick(1f / 60, default); r.Frozen = freeze; r.Rig.Mode = (CameraMode)camera; r.Rig.Snap(); RaceCar p = r.Race.Player; return $"{r.Race.Phase} t {r.Race.Time:F1} u {p.Car.U * r.Race.Track.Ds:F0} m, {p.Car.Vf:F0} m/s, place {p.Position}";
        }
        public static string Restart() { App.AutoDrive = true; App.I.Restart(); return "grid"; }
        /// <summary>A free camera placed relative to the player's car: x right, y up, z forward, in metres. The world is held still.</summary>
        public static string View(float x, float y, float z, float lx, float ly, float lz, float fov)
        {
            RaceRunner r = App.I.Runner; r.Frozen = true; r.Rig.enabled = false; App.I.Hud.Visible = false; Transform c = r.Views[r.Race.Player.Index].transform; Vector3 at = c.TransformPoint(x, y, z); r.Cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(c.TransformPoint(lx, ly, lz) - at)); r.Cam.fieldOfView = fov; r.Cam.nearClipPlane = 0.05f; var lens = r.Cam.transform.Find("Lens"); if (lens) lens.gameObject.SetActive(false); return "view";
        }
        public static string Go() { RaceRunner r = App.I.Runner; r.Frozen = false; r.Rig.enabled = true; App.I.Hud.Visible = true; var lens = r.Cam.transform.Find("Lens"); if (lens) lens.gameObject.SetActive(true); return "go"; }
        public static string Shot(string path) { Directory.CreateDirectory(Path.GetDirectoryName(path)); ScreenCapture.CaptureScreenshot(path); return path; }
        /// <summary>The Game view has to be 1920x1080 for a true picture.</summary>
        public static string Size(int w = 1920, int h = 1080)
        {
            var t = typeof(Editor).Assembly.GetType("UnityEditor.PlayModeWindow"); PlayModeWindow.SetViewType(PlayModeWindow.PlayModeViewTypes.GameView); PlayModeWindow.SetCustomRenderingResolution((uint)w, (uint)h, "Full HD"); return "size";
        }
    }
}
