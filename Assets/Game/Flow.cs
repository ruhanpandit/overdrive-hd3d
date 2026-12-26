using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using Overdrive.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Overdrive.Game
{
    /// <summary>
    /// Plays the whole game through one simulated device, as a person would: -flow keys|pad [-out folder]. Nothing here calls the menus or the race;
    /// it only sends key presses or controller states and reads what happened. Writes a line per step, takes pictures, and leaves by the Quit button.
    /// </summary>
    public sealed class Flow : MonoBehaviour
    {
        private static readonly string[] args = Environment.GetCommandLineArgs(); private static string Arg(string n) { int i = Array.IndexOf(args, n); return i >= 0 && i + 1 < args.Length ? args[i + 1] : ""; }
        public static bool On { get; } = Array.IndexOf(args, "-flow") >= 0; private App app; private bool pad; private Keyboard keys; private Gamepad stick; private readonly StringBuilder log = new StringBuilder(); private string dir; private bool failed; private int pictures;

        private IEnumerator Start()
        {
            app = App.I; pad = Arg("-flow") == "pad"; dir = Arg("-out"); if (dir == "") dir = Application.temporaryCachePath; Directory.CreateDirectory(dir); Application.runInBackground = true; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            // Only the simulated device may be heard.
            foreach (InputDevice d in InputSystem.devices.ToArray()) if (d is Keyboard || d is Gamepad || d is Mouse) InputSystem.DisableDevice(d); if (pad) stick = InputSystem.AddDevice<Gamepad>("Flow pad"); else keys = InputSystem.AddDevice<Keyboard>("Flow keys");
            yield return Until("the start page", () => Page("start"), 40); yield return Wait(1); yield return Picture("start");
            yield return Go("settings"); yield return Press(MenuAction.Confirm); yield return Until("settings", () => Page("settings"), 3); yield return Picture("settings");
            int q = app.Store.Data.settings.quality; yield return Go("quality"); yield return Press(MenuAction.Left); Check("left lowers quality", app.Store.Data.settings.quality == (q + 3) % 4); yield return Press(MenuAction.Right); Check("right raises it again", app.Store.Data.settings.quality == q);
            yield return Go("controls"); yield return Press(MenuAction.Confirm); yield return Until("controls", () => Page("controls"), 3);
            if (pad) { yield return Go("pad-Camera"); yield return Press(MenuAction.Confirm); yield return Wait(0.3f); yield return Button(GamepadButton.LeftStick); Check("camera button remapped", app.Store.Data.bindings.PadOf(DriveAction.Camera) == PadPart.LeftStickPress); }
            else { yield return Go("key-Camera-0"); yield return Press(MenuAction.Confirm); yield return Wait(0.3f); yield return Tap(Key.V); Check("camera key remapped", app.Store.Data.bindings.KeyOf(DriveAction.Camera, 0) == Key.V); }
            yield return Picture("controls"); yield return Press(MenuAction.Back); yield return Until("settings again", () => Page("settings"), 3); yield return Press(MenuAction.Back); yield return Until("the start page again", () => Page("start"), 3);
            yield return Go("play"); yield return Press(MenuAction.Confirm); yield return Until("tracks", () => Page("tracks"), 3); yield return Wait(0.4f); yield return Picture("tracks"); yield return Go("track-overdrive-oval"); yield return Press(MenuAction.Confirm); yield return Until("cars", () => Page("cars"), 3);
            for (int i = 0; i < 4; i++) { yield return Wait(1.2f); yield return Picture("car_" + app.Store.Data.car); yield return Press(MenuAction.Right); } string car = app.Store.Data.car; yield return Press(MenuAction.Confirm); yield return Until("the race", () => app.Runner && app.Runner.Race != null && app.Runner.Race.Phase == RacePhase.Racing && !app.Busy, 90);
            Race r = app.Runner.Race; Check("the chosen car is on the grid", r.Player.Def.Id == car); yield return DriveFor(12, null); Check("the car moves by input alone", r.Player.Car.Vf > 15); CameraMode was = app.Runner.Rig.Mode; if (pad) yield return Button(GamepadButton.LeftStick); else yield return Tap(Key.V); Check("the new camera control works", app.Runner.Rig.Mode != was);
            yield return DriveFor(4, null); yield return Picture("race"); if (pad) yield return Button(GamepadButton.Start); else yield return Tap(Key.Escape); yield return Until("pause", () => Page("pause"), 2); double held = r.Time; yield return Wait(0.6f); Check("the race waits while paused", r.Time == held); yield return Picture("pause");
            yield return Go("photo"); yield return Press(MenuAction.Confirm); yield return Until("photo mode", () => app.Photo, 2); yield return Wait(0.8f); yield return Picture("photo"); if (pad) yield return Button(GamepadButton.East); else yield return Tap(Key.Escape); yield return Until("pause after photo mode", () => Page("pause"), 2); yield return Press(MenuAction.Back); yield return Until("racing again", () => app.Ui.Current == null && !app.Runner.Paused, 2);
            yield return DriveFor(400, () => app.Runner.Finished); Check("the player finished three laps", r.Player.LapsDone >= 3 && r.Player.FinishTime > 0); Note($"finished {r.Player.Position} of {r.Cars.Length} in {r.Player.FinishTime:F2} s, resets {r.Player.Resets}"); yield return Until("results", () => Page("results"), 12); yield return Wait(0.8f); yield return Picture("results");
            yield return Press(MenuAction.Back); yield return Until("the start page after the race", () => Page("start") && !app.Busy, 60); yield return Go("trial"); yield return Press(MenuAction.Confirm); yield return Until("trial tracks", () => Page("tracks"), 3); yield return Wait(0.3f); yield return Go("track-orbital-ring"); yield return Press(MenuAction.Confirm); yield return Until("trial cars", () => Page("cars"), 3); yield return Press(MenuAction.Confirm); yield return Until("the time trial", () => app.Runner && app.Runner.Race != null && app.Runner.Race.Phase == RacePhase.Racing && !app.Busy, 90);
            r = app.Runner.Race; yield return DriveFor(200, () => r.Player.LapsDone >= 1); yield return DriveFor(9, null); yield return Picture("trial"); Check("one time trial lap is saved", app.Store.Record("orbital-ring") != null); if (pad) yield return Button(GamepadButton.Start); else yield return Tap(Key.Escape); yield return Until("pause in the trial", () => Page("pause"), 2);
            yield return Go(app.Ui.Items().Select(v => ((ItemData)v.userData).Id).Last()); yield return Press(MenuAction.Confirm); yield return Until("the start page at the end", () => Page("start") && !app.Busy, 60); yield return Go("quit"); Note(failed ? "FLOW FAILED" : "FLOW PASSED"); File.WriteAllText(Path.Combine(dir, (pad ? "pad" : "keys") + "_flow.txt"), log.ToString()); yield return Press(MenuAction.Confirm);
        }

        private bool Page(string n) => app.Ui.Current?.Name == n && !app.Busy; private static IEnumerator Wait(float s) { float end = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < end) yield return null; }
        private void Note(string t) { log.AppendLine(t); Debug.Log("FLOW " + t); } private void Check(string what, bool ok) { if (!ok) failed = true; Note((ok ? "ok    " : "FAIL  ") + what); }
        private IEnumerator Until(string what, Func<bool> ok, float limit) { float end = Time.realtimeSinceStartup + limit; while (!ok() && Time.realtimeSinceStartup < end) yield return null; Check("reached " + what, ok()); if (!ok()) { Note($"FLOW FAILED at page {app.Ui.Current?.Name}, focus {app.Ui.FocusId}"); File.WriteAllText(Path.Combine(dir, (pad ? "pad" : "keys") + "_flow.txt"), log.ToString()); ScreenCapture.CaptureScreenshot(Path.Combine(dir, "failed.png")); yield return Wait(1); StopAllCoroutines(); Application.Quit(1); while (true) yield return null; } yield return null; }
        private IEnumerator Picture(string n) { ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"{(pad ? "pad" : "keys")}_{++pictures:00}_{n}.png")); yield return null; yield return null; }
        private void Send(params Key[] down) { InputSystem.QueueStateEvent(keys, new KeyboardState(down)); }
        private IEnumerator Tap(Key k) { Send(k); yield return Wait(0.07f); Send(); yield return Wait(0.08f); }
        private IEnumerator Button(GamepadButton b) { InputSystem.QueueStateEvent(stick, new GamepadState(b)); yield return Wait(0.07f); InputSystem.QueueStateEvent(stick, new GamepadState()); yield return Wait(0.08f); }
        private IEnumerator Press(MenuAction a) { if (pad) return Button(a == MenuAction.Up ? GamepadButton.DpadUp : a == MenuAction.Down ? GamepadButton.DpadDown : a == MenuAction.Left ? GamepadButton.DpadLeft : a == MenuAction.Right ? GamepadButton.DpadRight : a == MenuAction.Confirm ? GamepadButton.South : GamepadButton.East); return Tap(a == MenuAction.Up ? Key.UpArrow : a == MenuAction.Down ? Key.DownArrow : a == MenuAction.Left ? Key.LeftArrow : a == MenuAction.Right ? Key.RightArrow : a == MenuAction.Confirm ? Key.Enter : Key.Escape); }
        /// <summary>Moves the focus with the arrows until it is on the wanted item: rows first, then along the row.</summary>
        private IEnumerator Go(string id)
        {
            for (int i = 0; i < 60 && app.Ui.FocusId != id; i++)
            {
                var all = app.Ui.Items(); var to = all.Find(v => ((ItemData)v.userData).Id == id); var from = all.Find(v => ((ItemData)v.userData).Id == app.Ui.FocusId); if (to == null || from == null) break; Vector2 d = to.worldBound.center - from.worldBound.center;
                yield return Press(Mathf.Abs(d.y) > 8 ? d.y > 0 ? MenuAction.Down : MenuAction.Up : d.x > 0 ? MenuAction.Right : MenuAction.Left);
            }
            Check("focus on " + id, app.Ui.FocusId == id);
        }

        /// <summary>The AI decides where to go, and its wishes are typed on the keys or pushed on the stick.</summary>
        private IEnumerator DriveFor(float seconds, Func<bool> until)
        {
            Race r = app.Runner.Race; RaceCar p = r.Player; Driver ai = Ai.CreateDriver(r.Track, p.Params, 55, new Rng(7), 0); float end = Time.realtimeSinceStartup + seconds; var held = new System.Collections.Generic.List<Key>(); Bindings m = app.Store.Data.bindings;
            while (Time.realtimeSinceStartup < end && !(until != null && until()))
            {
                var o = new CarInput(); if (Time.deltaTime > 0) Ai.Drive(p.Index, ai, r.Cars, r.Track, p.Params, Time.deltaTime, ref o); float s = (float)o.Steer;
                if (pad) { var g = new GamepadState { leftStick = new Vector2(Mathf.Abs(s) < 0.01f ? 0 : Mathf.Sign(s) * (0.12f + 0.88f * Mathf.Pow(Mathf.Min(1, Mathf.Abs(s)), 1 / 1.6f)), 0), rightTrigger = (float)o.Throttle, leftTrigger = (float)o.Brake }; InputSystem.QueueStateEvent(stick, g); }
                else { held.Clear(); float now = (float)p.Input.Steer; if (s > now + 0.06f && s > 0.03f) held.Add(m.KeyOf(DriveAction.SteerRight, 0)); else if (s < now - 0.06f && s < -0.03f) held.Add(m.KeyOf(DriveAction.SteerLeft, 0)); if (o.Throttle > 0.4) held.Add(m.KeyOf(DriveAction.Accelerate, 0)); if (o.Brake > 0.4) held.Add(m.KeyOf(DriveAction.Brake, 0)); Send(held.ToArray()); }
                yield return null;
            }
            if (pad) InputSystem.QueueStateEvent(stick, new GamepadState()); else Send(); yield return null; yield return null;
        }
    }
}
