using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.InputSystem;

namespace Overdrive.Game
{
    public enum DriveAction { Accelerate, Brake, SteerLeft, SteerRight, Drift, Boost, LookBack, Camera, Reset, Pause, Fullscreen }

    /// <summary>Controller parts that can be bound. Names follow the Xbox layout.</summary>
    public enum PadPart
    {
        None, South, East, West, North, LeftShoulder, RightShoulder, LeftTrigger, RightTrigger, Select, Start, LeftStickPress, RightStickPress,
        DpadUp, DpadDown, DpadLeft, DpadRight, LeftStickLeft, LeftStickRight, LeftStickUp, LeftStickDown, RightStickLeft, RightStickRight, RightStickUp, RightStickDown,
    }

    /// <summary>Two keys and one controller part for each action. Escape always pauses, and menu controls never change.</summary>
    [Serializable]
    public sealed class Bindings
    {
        public const int Actions = 11, PadActions = 10;
        public static readonly string[] Labels =
            { "Accelerate", "Brake", "Steer left", "Steer right", "Drift", "Boost", "Look back", "Change camera", "Reset to track", "Pause", "Full screen" };

        /// <summary>Key values, two per action. 0 is not set.</summary>
        public int[] keys;
        public int[] pad;

        public Bindings() { Restore(); }

        public void Restore()
        {
            Key[] k =
            {
                Key.W, Key.UpArrow, Key.S, Key.DownArrow, Key.A, Key.LeftArrow, Key.D, Key.RightArrow, Key.Space, Key.None, Key.LeftShift, Key.RightShift,
                Key.C, Key.None, Key.V, Key.None, Key.R, Key.None, Key.P, Key.None, Key.F, Key.None,
            };
            PadPart[] p =
            {
                PadPart.RightTrigger, PadPart.LeftTrigger, PadPart.LeftStickLeft, PadPart.LeftStickRight, PadPart.South, PadPart.West, PadPart.East, PadPart.North,
                PadPart.Select, PadPart.Start,
            };
            keys = Array.ConvertAll(k, v => (int)v);
            pad = Array.ConvertAll(p, v => (int)v);
        }

        public Key KeyOf(DriveAction a, int slot) => (Key)keys[(int)a * 2 + slot];
        public PadPart PadOf(DriveAction a) => (int)a < PadActions ? (PadPart)pad[(int)a] : PadPart.None;

        /// <summary>Keys the menus or Windows need.</summary>
        public static bool Bindable(Key k) => k != Key.None && k != Key.Escape && k != Key.Tab && k != Key.Backspace && k != Key.ContextMenu
            && k != Key.LeftCtrl && k != Key.RightCtrl && k != Key.LeftAlt && k != Key.RightAlt && k != Key.LeftMeta && k != Key.RightMeta
            && !(k >= Key.F1 && k <= Key.F12) && k != Key.PrintScreen;

        /// <summary>Puts a key in a slot. Whatever used it gets the old key in exchange, and is returned.</summary>
        public DriveAction? BindKey(DriveAction a, int slot, Key k)
        {
            int at = (int)a * 2 + slot, old = keys[at];
            if (old == (int)k) return null;
            DriveAction? other = null;
            if (k != Key.None)
                for (int i = 0; i < keys.Length; i++)
                    if (keys[i] == (int)k)
                    {
                        keys[i] = old;
                        if (i / 2 != (int)a) other = (DriveAction)(i / 2);
                    }
            keys[at] = (int)k;
            // No gaps: a lone key is always the first.
            for (int i = 0; i < keys.Length; i += 2) if (keys[i] == 0) (keys[i], keys[i + 1]) = (keys[i + 1], 0);
            return other;
        }

        public DriveAction? BindPad(DriveAction a, PadPart p)
        {
            int at = (int)a, old = pad[at];
            DriveAction? other = null;
            for (int i = 0; i < pad.Length; i++) if (i != at && pad[i] == (int)p) { pad[i] = old; other = (DriveAction)i; }
            pad[at] = (int)p;
            return other;
        }

        /// <summary>RB is a second drift button while drift is on A and nothing else wants RB.</summary>
        public bool SpareDrift => PadOf(DriveAction.Drift) == PadPart.South && !pad.Contains((int)PadPart.RightShoulder);
        /// <summary>The D-pad steers too, unless something else was put there.</summary>
        public bool DpadSteers
        {
            get
            {
                for (int i = 0; i < pad.Length; i++)
                    if (i != (int)DriveAction.SteerLeft && i != (int)DriveAction.SteerRight && (pad[i] == (int)PadPart.DpadLeft || pad[i] == (int)PadPart.DpadRight)) return false;
                return true;
            }
        }

        public bool Valid()
        {
            if (keys == null || pad == null || keys.Length != Actions * 2 || pad.Length != PadActions) return false;
            var used = new HashSet<int>();
            foreach (int k in keys) if (k != 0 && (!Enum.IsDefined(typeof(Key), k) || !Bindable((Key)k) || !used.Add(k))) return false;
            used.Clear();
            foreach (int p in pad) if (p <= 0 || !Enum.IsDefined(typeof(PadPart), p) || !used.Add(p)) return false;
            return true;
        }
    }
}
