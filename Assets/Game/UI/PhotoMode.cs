using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.UIElements;

namespace Overdrive.Game
{
    /// <summary>A free camera over a paused race, with lens controls and an optional path-traced picture.</summary>
    public sealed class PhotoMode : MonoBehaviour
    {
        private App app; private RaceRunner run; private Camera cam; private float yaw, pitch, fov, savedFov, aperture = 2.8f, focus = 8, roll; private Vector3 savedAt; private Quaternion savedTurn; private Volume volume; private DepthOfField dof; private PathTracing path; private Label line; private VisualElement panel; private bool tracing; private float said;
        public bool Tracing => tracing;
        public void Begin(App a, RaceRunner r)
        {
            app = a; run = r; cam = r.Cam; r.Rig.enabled = false; savedAt = cam.transform.position; savedTurn = cam.transform.rotation; savedFov = fov = cam.fieldOfView; Vector3 e = savedTurn.eulerAngles; yaw = e.y; pitch = e.x > 180 ? e.x - 360 : e.x; focus = Vector3.Distance(savedAt, r.Views[r.Race.Player.Index].transform.position);
            var g = new GameObject("Photo volume"); g.transform.SetParent(transform, false); volume = g.AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 200; volume.sharedProfile = ScriptableObject.CreateInstance<VolumeProfile>(); dof = volume.sharedProfile.Add<DepthOfField>(); dof.focusMode.Override(DepthOfFieldMode.UsePhysicalCamera); dof.focusDistanceMode.Override(FocusDistanceMode.Volume); var blur = volume.sharedProfile.Add<MotionBlur>(); blur.intensity.Override(0); path = volume.sharedProfile.Add<PathTracing>(); path.enable.Override(false); path.maximumSamples.Override(384); path.maximumDepth.Override(5); path.maximumIntensity.Override(40);
            line = Ui.Text("", "small"); panel = Ui.Box("photo", Ui.Text("Photo mode"), line); app.Ui.HudLayer.parent.Add(panel);
        }
        private void Update()
        {
            if (!cam) return; float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f); Vector2 look = Vector2.zero; Vector3 move = Vector3.zero; float zoom = 0, near = 0, stop = 0; bool shoot = false, leave = false, trace = false; Keyboard k = Keyboard.current; Mouse m = Mouse.current; Gamepad g = Gamepad.current;
            if (k != null) { float A(Key p, Key n) => (k[p].isPressed ? 1 : 0) - (k[n].isPressed ? 1 : 0); move += new Vector3(A(Key.D, Key.A), A(Key.E, Key.Q), A(Key.W, Key.S)) * (k.leftShiftKey.isPressed ? 3 : 1); look += new Vector2(A(Key.RightArrow, Key.LeftArrow), A(Key.UpArrow, Key.DownArrow)); zoom += A(Key.Z, Key.X); near += A(Key.R, Key.F); stop += A(Key.T, Key.G); shoot |= k.enterKey.wasPressedThisFrame; leave |= k.escapeKey.wasPressedThisFrame; trace |= k.pKey.wasPressedThisFrame; }
            if (m != null && m.rightButton.isPressed) look += m.delta.ReadValue() * new Vector2(0.09f, 0.09f) / Mathf.Max(dt * 60, 0.2f);
            if (g != null) { Vector2 l = g.leftStick.ReadValue(), r = g.rightStick.ReadValue(); move += new Vector3(l.x, (g.rightShoulder.isPressed ? 1 : 0) - (g.leftShoulder.isPressed ? 1 : 0), l.y); look += r; zoom += g.rightTrigger.ReadValue() - g.leftTrigger.ReadValue(); near += (g.dpad.up.isPressed ? 1 : 0) - (g.dpad.down.isPressed ? 1 : 0); stop += (g.dpad.right.isPressed ? 1 : 0) - (g.dpad.left.isPressed ? 1 : 0); shoot |= g.buttonSouth.wasPressedThisFrame; leave |= g.buttonEast.wasPressedThisFrame; trace |= g.buttonNorth.wasPressedThisFrame; }
            if (leave) { app.ClosePhoto(); return; } if (trace && SystemInfo.supportsRayTracing) { tracing = !tracing; path.enable.Override(tracing); }
            if (!tracing)
            {
                yaw += look.x * 70 * dt * fov / 60; pitch = Mathf.Clamp(pitch - look.y * 55 * dt * fov / 60, -80, 80); cam.transform.rotation = Quaternion.Euler(pitch, yaw, roll); Vector3 p = cam.transform.position + cam.transform.rotation * move * 5 * dt, home = run.Views[run.Race.Player.Index].transform.position; Vector3 off = p - home; if (off.magnitude > 45) p = home + off.normalized * 45; p.y = Mathf.Max(p.y, home.y + 0.12f); cam.transform.position = p; fov = Mathf.Clamp(fov - zoom * 24 * dt, 12, 90); cam.fieldOfView = fov; focus = Mathf.Clamp(focus * (1 + near * dt * 1.4f), 0.4f, 200); aperture = Mathf.Clamp(aperture * (1 + stop * dt * 1.2f), 1.2f, 16);
            }
            cam.GetComponent<HDAdditionalCameraData>().physicalParameters.aperture = aperture; dof.focusDistance.Override(focus); said -= dt; float mm = 12 / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            if (said <= 0) line.text = $"{mm:F0} mm   f/{aperture:F1}   focus {focus:F1} m{(tracing ? "   path tracing" : "")}\nMove W A S D Q E   Look arrows   Zoom Z X   Focus R F   Aperture T G{(SystemInfo.supportsRayTracing ? "   Path tracing P" : "")}   Save Enter   Leave Esc";
            if (shoot) StartCoroutine(Save());
        }
        private System.Collections.IEnumerator Save()
        {
            panel.style.display = DisplayStyle.None; yield return null; yield return new WaitForEndOfFrame(); Texture2D t = ScreenCapture.CaptureScreenshotAsTexture(); panel.style.display = DisplayStyle.Flex; string where = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Overdrive"); string name = Path.Combine(where, $"Overdrive {DateTime.Now:yyyy-MM-dd HH-mm-ss}.png");
            try { Directory.CreateDirectory(where); File.WriteAllBytes(name, t.EncodeToPNG()); line.text = "Saved to Pictures\\Overdrive"; } catch (Exception e) { line.text = "The picture could not be saved."; Debug.Log(e.GetType().Name); } said = 2.5f; Destroy(t);
        }
        public void End() { panel?.RemoveFromHierarchy(); if (volume) { Destroy(volume.sharedProfile); Destroy(volume.gameObject); } if (cam) { cam.transform.SetPositionAndRotation(savedAt, savedTurn); cam.fieldOfView = savedFov; } if (run) { run.Rig.enabled = true; } }
    }
}
