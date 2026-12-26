using System;
using System.Collections.Generic;
using Overdrive.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Overdrive.Game
{
    public enum DeviceKind { Keyboard, Xbox, PlayStation }
    public enum MenuAction { Up, Down, Left, Right, Confirm, Back }

    /// <summary>Merges every device. The player can switch mid-race without touching a setting.</summary>
    public sealed class InputHub
    {
        private const float Deadzone = 0.12f, TriggerDeadzone = 0.04f, Curve = 1.6f;
        private const float SteerIn = 5, SteerOut = 8;
        private const float RepeatFirst = 0.4f, RepeatNext = 0.12f;

        public Bindings Map;
        public DeviceKind Kind { get; private set; } = DeviceKind.Keyboard;
        public bool LookBack { get; private set; }
        public Gamepad Pad { get; private set; }
        public event Action<DeviceKind> KindChanged;
        public event Action PadLost;

        public readonly Queue<MenuAction> Menu = new Queue<MenuAction>();
        public readonly Queue<DriveAction> Race = new Queue<DriveAction>();

        private readonly HashSet<Key> mutedKeys = new HashSet<Key>();
        private readonly HashSet<PadPart> mutedPad = new HashSet<PadPart>();
        private float steer;
        private MenuAction? repeating;
        private float repeatIn;
        private bool stickMuted;
        private Action<Key> keyCapture;
        private Action<PadPart> padCapture;
        private bool padCaptureReady;
        private float rumbleLeft;

        private static readonly (Key, MenuAction)[] menuKeys =
        {
            (Key.UpArrow, MenuAction.Up), (Key.DownArrow, MenuAction.Down), (Key.LeftArrow, MenuAction.Left), (Key.RightArrow, MenuAction.Right),
            (Key.W, MenuAction.Up), (Key.S, MenuAction.Down), (Key.A, MenuAction.Left), (Key.D, MenuAction.Right),
            (Key.Enter, MenuAction.Confirm), (Key.NumpadEnter, MenuAction.Confirm), (Key.Space, MenuAction.Confirm), (Key.Escape, MenuAction.Back), (Key.Backspace, MenuAction.Back),
        };
        private static readonly PadPart[] parts = (PadPart[])Enum.GetValues(typeof(PadPart));

        public InputHub(Bindings map) { Map = map; }

        private void Use(DeviceKind k)
        {
            if (k == Kind) return;
            Kind = k;
            KindChanged?.Invoke(k);
        }

        private static DeviceKind KindOf(Gamepad g)
        {
            string s = (g.layout + " " + g.description.manufacturer + " " + g.description.product).ToLowerInvariant();
            return s.Contains("dualsense") || s.Contains("dualshock") || s.Contains("sony") || s.Contains("wireless controller") ? DeviceKind.PlayStation : DeviceKind.Xbox;
        }

        public static ButtonControl Control(Gamepad g, PadPart p)
        {
            switch (p)
            {
                case PadPart.South: return g.buttonSouth;
                case PadPart.East: return g.buttonEast;
                case PadPart.West: return g.buttonWest;
                case PadPart.North: return g.buttonNorth;
                case PadPart.LeftShoulder: return g.leftShoulder;
                case PadPart.RightShoulder: return g.rightShoulder;
                case PadPart.LeftTrigger: return g.leftTrigger;
                case PadPart.RightTrigger: return g.rightTrigger;
                case PadPart.Select: return g.selectButton;
                case PadPart.Start: return g.startButton;
                case PadPart.LeftStickPress: return g.leftStickButton;
                case PadPart.RightStickPress: return g.rightStickButton;
                case PadPart.DpadUp: return g.dpad.up;
                case PadPart.DpadDown: return g.dpad.down;
                case PadPart.DpadLeft: return g.dpad.left;
                case PadPart.DpadRight: return g.dpad.right;
                default: return null;
            }
        }

        private static float Raw(Gamepad g, PadPart p)
        {
            // Sticks are read raw, because the game shapes them itself.
            Vector2 l = g.leftStick.ReadUnprocessedValue(), r = g.rightStick.ReadUnprocessedValue();
            switch (p)
            {
                case PadPart.None: return 0;
                case PadPart.LeftStickLeft: return Mathf.Max(0, -l.x);
                case PadPart.LeftStickRight: return Mathf.Max(0, l.x);
                case PadPart.LeftStickUp: return Mathf.Max(0, l.y);
                case PadPart.LeftStickDown: return Mathf.Max(0, -l.y);
                case PadPart.RightStickLeft: return Mathf.Max(0, -r.x);
                case PadPart.RightStickRight: return Mathf.Max(0, r.x);
                case PadPart.RightStickUp: return Mathf.Max(0, r.y);
                case PadPart.RightStickDown: return Mathf.Max(0, -r.y);
                default: return Control(g, p).ReadValue();
            }
        }

        private float Value(PadPart p) => Pad == null || mutedPad.Contains(p) ? 0 : Raw(Pad, p);
        private static bool IsStick(PadPart p) => p >= PadPart.LeftStickLeft;

        /// <summary>Deadzone rescaled to 0..1, then a response curve for fine control near the centre.</summary>
        public static float ShapeStick(float x)
        {
            float m = Mathf.Abs(x);
            return m <= Deadzone ? 0 : Mathf.Sign(x) * Mathf.Pow(Mathf.Min(1, (m - Deadzone) / (1 - Deadzone)), Curve);
        }
        public static float ShapeTrigger(float v) => v <= TriggerDeadzone ? 0 : Mathf.Min(1, (v - TriggerDeadzone) / (1 - TriggerDeadzone));

        private bool Held(DriveAction a)
        {
            Keyboard k = Keyboard.current;
            if (k == null) return false;
            for (int slot = 0; slot < 2; slot++)
            {
                Key key = Map.KeyOf(a, slot);
                if (key != Key.None && k[key].isPressed && !mutedKeys.Contains(key)) return true;
            }
            return false;
        }

        /// <summary>Reads everything once per frame. Presses land in the Menu and Race queues.</summary>
        public CarInput Poll(float dt)
        {
            var o = new CarInput();
            PollKeyboard();
            PollPads(dt);

            // Keyboard steering ramps, so taps make small corrections.
            float want = (Held(DriveAction.SteerRight) ? 1 : 0) - (Held(DriveAction.SteerLeft) ? 1 : 0);
            bool returning = want == 0 || want * (steer == 0 ? want : steer) < 0;
            float step = (returning ? SteerOut : SteerIn) * dt;
            steer += Mathf.Clamp(want - steer, -step, step);

            float padSteer = ShapeStick(Value(Map.PadOf(DriveAction.SteerRight)) - Value(Map.PadOf(DriveAction.SteerLeft)));
            if (Pad != null && Map.DpadSteers)
            {
                float d = (Value(PadPart.DpadRight) > 0.5f ? 1 : 0) - (Value(PadPart.DpadLeft) > 0.5f ? 1 : 0);
                if (d != 0) padSteer = d;
            }
            o.Throttle = Mathf.Max(ShapeTrigger(Value(Map.PadOf(DriveAction.Accelerate))), Held(DriveAction.Accelerate) ? 1 : 0);
            o.Brake = Mathf.Max(ShapeTrigger(Value(Map.PadOf(DriveAction.Brake))), Held(DriveAction.Brake) ? 1 : 0);
            o.Steer = Mathf.Abs(padSteer) > Mathf.Abs(steer) ? padSteer : steer;
            o.Drift = Held(DriveAction.Drift) || Value(Map.PadOf(DriveAction.Drift)) > 0.5f || (Map.SpareDrift && Value(PadPart.RightShoulder) > 0.5f);
            o.Boost = Held(DriveAction.Boost) || Value(Map.PadOf(DriveAction.Boost)) > 0.5f;
            LookBack = Held(DriveAction.LookBack) || Value(Map.PadOf(DriveAction.LookBack)) > 0.5f;

            if (rumbleLeft > 0 && (rumbleLeft -= dt) <= 0) Pad?.SetMotorSpeeds(0, 0);
            return o;
        }

        private void PollKeyboard()
        {
            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (keyCapture != null)
            {
                foreach (KeyControl c in k.allKeys)
                {
                    if (c == null || !c.wasPressedThisFrame) continue;
                    Action<Key> heard = keyCapture;
                    mutedKeys.Add(c.keyCode);
                    heard(c.keyCode);
                    break;
                }
                return;
            }
            mutedKeys.RemoveWhere(key => !k[key].isPressed);
            if (!k.anyKey.isPressed) { if (Pad == null || repeating == null) RepeatKeys(k); return; }
            if (k.anyKey.wasPressedThisFrame) Use(DeviceKind.Keyboard);
            // Windows shortcuts are not presses.
            if (k.leftAltKey.isPressed || k.rightAltKey.isPressed || k.leftCtrlKey.isPressed || k.rightCtrlKey.isPressed) return;
            foreach ((Key key, MenuAction a) in menuKeys)
                if (k[key].wasPressedThisFrame && !mutedKeys.Contains(key)) { Menu.Enqueue(a); if (a < MenuAction.Confirm) { keyRepeat = key; keyRepeatIn = RepeatFirst; } }
            RepeatKeys(k);
            for (DriveAction a = DriveAction.Camera; a <= DriveAction.Fullscreen; a++)
                for (int slot = 0; slot < 2; slot++)
                {
                    Key key = Map.KeyOf(a, slot);
                    if (key != Key.None && k[key].wasPressedThisFrame && !mutedKeys.Contains(key)) Race.Enqueue(a);
                }
            if (k.escapeKey.wasPressedThisFrame && !mutedKeys.Contains(Key.Escape)) Race.Enqueue(DriveAction.Pause);
        }

        private Key keyRepeat = Key.None;
        private float keyRepeatIn;
        private void RepeatKeys(Keyboard k)
        {
            if (keyRepeat == Key.None) return;
            if (!k[keyRepeat].isPressed || mutedKeys.Contains(keyRepeat)) { keyRepeat = Key.None; return; }
            keyRepeatIn -= Time.unscaledDeltaTime;
            if (keyRepeatIn > 0) return;
            keyRepeatIn = RepeatNext;
            foreach ((Key key, MenuAction a) in menuKeys) if (key == keyRepeat) { Menu.Enqueue(a); break; }
        }

        private void PollPads(float dt)
        {
            if (Pad != null && !Pad.added)
            {
                Pad = null;
                mutedPad.Clear();
                repeating = null;
                PadLost?.Invoke();
            }
            // Another controller takes over on a fresh press.
            foreach (Gamepad g in Gamepad.all)
            {
                if (g == Pad) continue;
                bool pressed = false;
                foreach (PadPart p in parts) if (p != PadPart.None && !IsStick(p) && Control(g, p).wasPressedThisFrame) pressed = true;
                if (pressed || (Pad == null && g.leftStick.ReadUnprocessedValue().magnitude > 0.6f)) { Pad = g; mutedPad.Clear(); break; }
            }
            if (Pad == null) return;

            mutedPad.RemoveWhere(p => Raw(Pad, p) < 0.1f);
            if (padCapture != null)
            {
                PadPart heard = PadPart.None;
                bool any = false;
                foreach (PadPart p in parts)
                {
                    if (p == PadPart.None || Raw(Pad, p) <= 0.6f) continue;
                    any = true;
                    if (heard == PadPart.None) heard = p;
                }
                if (!any) padCaptureReady = true;
                else if (padCaptureReady)
                {
                    Action<PadPart> done = padCapture;
                    padCapture = null;
                    MutePad();
                    done(heard);
                }
                return;
            }

            bool used = Mathf.Abs(Pad.leftStick.ReadUnprocessedValue().x) > 0.25f;
            foreach (PadPart p in parts) if (p != PadPart.None && !IsStick(p) && Control(Pad, p).isPressed) used = true;
            if (used) Use(KindOf(Pad));

            for (DriveAction a = DriveAction.Camera; a <= DriveAction.Pause; a++) if (Edge(Map.PadOf(a))) Race.Enqueue(a);
            if (Edge(PadPart.South) || Edge(PadPart.Start)) Menu.Enqueue(MenuAction.Confirm);
            if (Edge(PadPart.East)) Menu.Enqueue(MenuAction.Back);

            Vector2 s = Pad.leftStick.ReadUnprocessedValue();
            if (Mathf.Abs(s.x) < 0.4f && Mathf.Abs(s.y) < 0.4f) stickMuted = false;
            MenuAction? dir = Value(PadPart.DpadUp) > 0.5f ? MenuAction.Up : Value(PadPart.DpadDown) > 0.5f ? MenuAction.Down
                : Value(PadPart.DpadLeft) > 0.5f ? MenuAction.Left : Value(PadPart.DpadRight) > 0.5f ? MenuAction.Right : (MenuAction?)null;
            if (dir == null && !stickMuted && Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y)) > 0.55f)
                dir = Mathf.Abs(s.x) > Mathf.Abs(s.y) ? (s.x > 0 ? MenuAction.Right : MenuAction.Left) : s.y > 0 ? MenuAction.Up : MenuAction.Down;
            if (dir != repeating)
            {
                repeating = dir;
                repeatIn = RepeatFirst;
                if (dir != null) Menu.Enqueue(dir.Value);
            }
            else if (dir != null && (repeatIn -= dt) <= 0)
            {
                Menu.Enqueue(dir.Value);
                repeatIn = RepeatNext;
            }
        }

        private bool Edge(PadPart p)
        {
            if (p == PadPart.None || IsStick(p) || mutedPad.Contains(p)) return false;
            return Control(Pad, p).wasPressedThisFrame;
        }

        /// <summary>
        /// Call when switching between menu and race, so one press never does two things: everything held must be
        /// released before it counts again. Going into a race, steering and pedals that are held keep working.
        /// </summary>
        public void Mute(bool intoRace = false)
        {
            Keyboard k = Keyboard.current;
            if (k != null) foreach (KeyControl c in k.allKeys) if (c != null && c.isPressed) mutedKeys.Add(c.keyCode);
            MutePad();
            Menu.Clear();
            Race.Clear();
            steer = 0;
            StopRumble();
            if (!intoRace) return;
            for (DriveAction a = DriveAction.Accelerate; a <= DriveAction.SteerRight; a++)
            {
                for (int slot = 0; slot < 2; slot++)
                {
                    Key key = Map.KeyOf(a, slot);
                    if (key != Key.Enter && key != Key.Space && key != Key.NumpadEnter) mutedKeys.Remove(key);
                }
                PadPart p = Map.PadOf(a);
                if (p != PadPart.South && p != PadPart.East && p != PadPart.Start) mutedPad.Remove(p);
            }
            mutedPad.Remove(PadPart.DpadLeft);
            mutedPad.Remove(PadPart.DpadRight);
        }

        private void MutePad()
        {
            stickMuted = true;
            repeating = null;
            if (Pad != null) foreach (PadPart p in parts) if (p != PadPart.None && Raw(Pad, p) > 0.1f) mutedPad.Add(p);
        }

        public void ListenForKey(Action<Key> heard)
        {
            keyCapture = heard;
            Mute();
        }
        public void ListenForPad(Action<PadPart> heard)
        {
            padCapture = heard;
            padCaptureReady = false;
        }

        public void Rumble(float strong, float weak, float seconds)
        {
            if (Pad == null || Kind == DeviceKind.Keyboard) return;
            Pad.SetMotorSpeeds(Mathf.Clamp01(strong), Mathf.Clamp01(weak));
            rumbleLeft = seconds;
        }
        public void StopRumble()
        {
            rumbleLeft = 0;
            Pad?.SetMotorSpeeds(0, 0);
        }

        public static string KeyName(Key k)
        {
            if (k == Key.None) return "";
            switch (k)
            {
                case Key.UpArrow: return "Up";
                case Key.DownArrow: return "Down";
                case Key.LeftArrow: return "Left";
                case Key.RightArrow: return "Right";
                case Key.LeftShift: return "Left Shift";
                case Key.RightShift: return "Right Shift";
                case Key.Space: return "Space";
                case Key.Enter: return "Enter";
            }
            // What is printed on this keyboard, so an AZERTY player reads Z and not W.
            string shown = Keyboard.current?[k].displayName;
            return string.IsNullOrEmpty(shown) ? k.ToString() : shown.Length == 1 ? shown.ToUpperInvariant() : shown;
        }

        public static string PadName(PadPart p, DeviceKind kind)
        {
            bool ps = kind == DeviceKind.PlayStation;
            switch (p)
            {
                case PadPart.South: return ps ? "Cross" : "A";
                case PadPart.East: return ps ? "Circle" : "B";
                case PadPart.West: return ps ? "Square" : "X";
                case PadPart.North: return ps ? "Triangle" : "Y";
                case PadPart.LeftShoulder: return ps ? "L1" : "LB";
                case PadPart.RightShoulder: return ps ? "R1" : "RB";
                case PadPart.LeftTrigger: return ps ? "L2" : "LT";
                case PadPart.RightTrigger: return ps ? "R2" : "RT";
                case PadPart.Select: return ps ? "Create" : "View";
                case PadPart.Start: return ps ? "Options" : "Menu";
                case PadPart.LeftStickPress: return "L3";
                case PadPart.RightStickPress: return "R3";
                case PadPart.DpadUp: return "D-pad up";
                case PadPart.DpadDown: return "D-pad down";
                case PadPart.DpadLeft: return "D-pad left";
                case PadPart.DpadRight: return "D-pad right";
                case PadPart.None: return "";
                default: return p.ToString().Replace("StickLeft", " stick left").Replace("StickRight", " stick right").Replace("StickUp", " stick up").Replace("StickDown", " stick down");
            }
        }
    }
}
