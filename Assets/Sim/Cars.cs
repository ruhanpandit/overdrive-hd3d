using System;

namespace Overdrive.Sim
{
    public readonly struct CarSize
    {
        public readonly double HalfWidth, HalfLength;
        public CarSize(double halfWidth, double halfLength) { HalfWidth = halfWidth; HalfLength = halfLength; }
    }

    public sealed class CarDef
    {
        public readonly string Id, Name, Blurb;
        public readonly bool Electric;
        public readonly CarParams Params;
        /// <summary>Hitbox. The models are built to fit it.</summary>
        public readonly CarSize Size;
        /// <summary>0..1, for the stat bars.</summary>
        public readonly double StatSpeed, StatAcceleration, StatGrip, StatDrift;

        public CarDef(string id, string name, string blurb, CarSize size, CarParams p, double drift, bool electric = false)
        {
            Id = id; Name = name; Blurb = blurb; Size = size; Params = p; Electric = electric;
            StatSpeed = Scale(p.VTop, 75, 82);
            StatAcceleration = Scale(p.Accel, 14, 18);
            StatGrip = Scale(p.LatAccel, 26, 28.5);
            StatDrift = drift;
        }
        private static double Scale(double v, double lo, double hi) => 0.35 + 0.65 * ((v - lo) / (hi - lo));
    }

    public static class Cars
    {
        public static readonly CarDef[] All =
        {
            new CarDef("zenra", "Zenra", "Balanced all-rounder. Goes where you point it and forgives the rest.",
                new CarSize(1.23, 2.3), new CarParams(), 0.6),
            new CarDef("quinque", "Quinque", "Built for the long straights. Highest top speed, slower to reach it.",
                new CarSize(1.11, 2.43), new CarParams { VTop = 82, Accel = 14.5, LatAccel = 27 }, 0.6),
            new CarDef("retura", "Retura-E", "Electric. Quickest off the line and out of corners, first to run out of speed.",
                new CarSize(1.06, 2.25), new CarParams { VTop = 75, Accel = 18, LatAccel = 28.5 }, 0.65, true),
            new CarDef("goliath", "Goliath", "Heavy and fast. Throw it in early and let the big, lazy drifts do the work.",
                new CarSize(1.12, 2.48), new CarParams { VTop = 80, Accel = 14, LatAccel = 26, DriftYawMul = 1.45 }, 1),
        };

        public static CarDef ById(string id)
        {
            foreach (CarDef c in All) if (c.Id == id) return c;
            return All[0];
        }
    }
}
