using System;
using System.Collections.Generic;
using System.IO;
using Overdrive.Sim;
using UnityEngine;

namespace Overdrive.Game
{
    public enum QualityLevel { Low, Medium, High, Ultra }

    [Serializable]
    public sealed class Settings
    {
        public float master = 0.8f, music = 0.5f, effects = 0.8f;
        public int quality = (int)QualityLevel.High;
        /// <summary>0 off, 1 Quality, 2 Balanced, 3 Performance. Only used when the GPU has DLSS.</summary>
        public int dlss = 1;
        public bool shake = true, vibration = true, mph, fullscreen = true, vsync = true, motionBlur = true;
        /// <summary>Close map that turns with the player, instead of the whole track.</summary>
        public bool turningMap;
        public int damage = (int)DamageLevel.Light;
        public DamageLevel Damage => (DamageLevel)damage;
        public QualityLevel Quality => (QualityLevel)quality;
    }

    [Serializable]
    public sealed class Ghost
    {
        public string car;
        public double lap;
        /// <summary>x, z in 5 cm and yaw in mrad, delta-coded at 15 Hz.</summary>
        public int[] data;
    }

    [Serializable]
    public sealed class TrackRecord
    {
        public string track, car;
        public double lap;
        public Ghost ghost;
        public bool HasGhost => ghost != null && ghost.data != null && ghost.data.Length >= 6;
    }

    [Serializable]
    public sealed class SaveData
    {
        public int version = 1;
        public Settings settings = new Settings();
        public List<TrackRecord> records = new List<TrackRecord>();
        public Bindings bindings = new Bindings();
        public string track = "neon-city", car = "zenra";
        public int strength = 50;
    }

    /// <summary>Reads and writes the save. A damaged file is set aside, whatever is valid is kept, and nothing here throws.</summary>
    public sealed class Store
    {
        public SaveData Data { get; private set; }
        private readonly string path;

        public Store(string file = null)
        {
            path = file ?? Path.Combine(Application.persistentDataPath, "save.json");
            SaveData read = null;
            try
            {
                if (File.Exists(path)) read = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            }
            catch (Exception e)
            {
                Debug.Log("The save could not be read, so it was set aside. " + e.GetType().Name);
                try { File.Copy(path, path + ".damaged", true); } catch (Exception) { }
            }
            Data = Validate(read);
        }

        public static SaveData Validate(SaveData d)
        {
            if (d == null || d.version != 1) return new SaveData();
            var o = new Settings();
            Settings s = d.settings ??= new Settings();
            s.master = Unit(s.master, o.master);
            s.music = Unit(s.music, o.music);
            s.effects = Unit(s.effects, o.effects);
            s.quality = Mathf.Clamp(s.quality, 0, 3);
            s.dlss = Mathf.Clamp(s.dlss, 0, 3);
            s.damage = Mathf.Clamp(s.damage, 0, 2);
            d.strength = Mathf.Clamp(d.strength, 0, 100);
            d.track = Tracks.ById(d.track).Id;
            d.car = Cars.ById(d.car).Id;
            d.records ??= new List<TrackRecord>();
            var seen = new HashSet<string>();
            d.records.RemoveAll(r => r == null || !(r.lap > 5 && r.lap < 3600) || Tracks.ById(r.track).Id != r.track || Cars.ById(r.car).Id != r.car || !seen.Add(r.track));
            foreach (TrackRecord r in d.records)
            {
                Ghost g = r.ghost;
                if (g?.data == null || g.data.Length < 6 || g.data.Length % 3 != 0 || g.data.Length > 90000 || Cars.ById(g.car).Id != g.car) r.ghost = null;
            }
            if (d.bindings == null || !d.bindings.Valid()) d.bindings = new Bindings();
            return d;
        }
        private static float Unit(float v, float or) => v >= 0 && v <= 1 ? v : or;

        public void Save()
        {
            try
            {
                string temp = path + ".new";
                File.WriteAllText(temp, JsonUtility.ToJson(Data));
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            catch (Exception e) { Debug.Log("The save could not be written. " + e.GetType().Name); }
        }

        public TrackRecord Record(string track) => Data.records.Find(r => r.track == track);

        /// <summary>Records a lap if it beats the stored one.</summary>
        public bool SubmitLap(string track, string car, double lap, Ghost ghost)
        {
            TrackRecord old = Record(track);
            if (old != null && old.lap <= lap) return false;
            if (old != null) Data.records.Remove(old);
            Data.records.Add(new TrackRecord { track = track, car = car, lap = lap, ghost = ghost });
            Save();
            return true;
        }
    }

    /// <summary>Samples the player's lap at 15 Hz.</summary>
    public sealed class GhostRecorder
    {
        internal const double Rate = 15, Pos = 20, Ang = 1000;
        private readonly List<int> frames = new List<int>(6000);
        private double next;

        public void Reset() { frames.Clear(); next = 0; }

        public void Record(double t, double x, double z, double yaw)
        {
            if (t < next || frames.Count > 27000) return;
            frames.Add(JsMath.Round(x * Pos));
            frames.Add(JsMath.Round(z * Pos));
            frames.Add(JsMath.Round(yaw * Ang));
            next = (Math.Floor(t * Rate) + 1) / Rate;
        }

        public Ghost Finish(string car, double lap)
        {
            if (frames.Count < 6) return null;
            var d = new int[frames.Count];
            for (int i = 0; i < d.Length; i++) d[i] = i < 3 ? frames[i] : frames[i] - frames[i - 3];
            return new Ghost { car = car, lap = lap, data = d };
        }
    }

    public sealed class GhostPlayer
    {
        public readonly Ghost Ghost;
        private readonly int[] f;

        public GhostPlayer(Ghost g)
        {
            Ghost = g;
            f = (int[])g.data.Clone();
            for (int i = 3; i < f.Length; i++) f[i] += f[i - 3];
        }

        public bool At(double t, out double x, out double z, out double yaw)
        {
            int n = f.Length / 3;
            double q = t * GhostRecorder.Rate;
            int i = (int)Math.Floor(q);
            x = z = yaw = 0;
            if (t < 0 || i >= n - 1) return false;
            double k = q - i;
            int a = i * 3;
            x = (f[a] + (f[a + 3] - f[a]) * k) / GhostRecorder.Pos;
            z = (f[a + 1] + (f[a + 4] - f[a + 1]) * k) / GhostRecorder.Pos;
            double from = f[a + 2] / GhostRecorder.Ang, to = f[a + 5] / GhostRecorder.Ang;
            yaw = from + Math.Atan2(Math.Sin(to - from), Math.Cos(to - from)) * k;
            return true;
        }
    }

    public static class Format
    {
        public static string Time(double t)
        {
            if (!(t > 0)) return "-:--.---";
            int ms = (int)Math.Round(t * 1000);
            return $"{ms / 60000}:{ms / 1000 % 60:00}.{ms % 1000:000}";
        }
        public static string Ordinal(int n) => n + (n == 1 ? "st" : n == 2 ? "nd" : n == 3 ? "rd" : "th");

        /// <summary>
        /// What the speedometer reads, in m/s: the figures a GT3 car would show in the same places. Display only.
        /// </summary>
        public static double ShownSpeed(double v)
        {
            const double flatOut = 78, curve = 1.5, room = 9;
            if (v <= flatOut) return flatOut * Math.Pow(Math.Max(0, v) / flatOut, curve);
            return flatOut + room * (1 - Math.Exp(-(v - flatOut) * curve / room));
        }
    }
}
