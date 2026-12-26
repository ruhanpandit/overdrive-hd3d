using System;

namespace Overdrive.Sim
{
    /// <summary>Every handling number for one car. Metres, seconds and radians.</summary>
    [Serializable]
    public sealed class CarParams
    {
        public double VTop = 78;
        public double Accel = 16;
        public double Brake = 32;
        public double Coast = 3;
        public double ReverseTop = 12;
        public double LatAccel = 28;
        public double MinRadius = 9;
        public double YawResponse = 8;
        public double GripRate = 9;
        public double DriftGripRate = 2.2;
        public double DriftYawMul = 1.35;
        public double DriftRecover = 0.35;
        public double DriftKeep = 0.6;
        public double BoostAccel = 12;
        public double BoostTopMul = 1.18;
        public double BoostSeconds = 3;

        public CarParams Clone() => (CarParams)MemberwiseClone();
    }

    public enum DamageLevel { Off, Light, Realistic }

    public readonly struct DamageTuning
    {
        public readonly double Threshold, PerMetrePerSecond, Speed, Accel, Grip, Pull;
        public DamageTuning(double threshold, double per, double speed, double accel, double grip, double pull)
        {
            Threshold = threshold; PerMetrePerSecond = per; Speed = speed; Accel = accel; Grip = grip; Pull = pull;
        }
    }

    public static class Tuning
    {
        public const double Dt = 1.0 / 120;
        public const int MaxStepsPerFrame = 12;

        // Race
        public const int Cars = 6;
        public const int Checkpoints = 8;
        public const double Countdown = 3;
        public const double GridRowGap = 9;
        public const double GridFirstRow = 8;
        public const double GridSide = 3;
        public const double WrongWaySeconds = 1.5;
        public const double StuckSeconds = 3;
        public const double ResetSpeed = 8;
        /// <summary>Fraction of gravity felt along the slope.</summary>
        public const double SlopeGravity = 9.8 * 0.5;

        // Contact
        public const double Restitution = 0.2;
        public const double MaxDv = 6;
        public const int ContactPasses = 4;

        // Damage. Slower hits than the threshold do nothing; the rest is the most a wrecked car can lose.
        private static readonly DamageTuning[] damage =
        {
            new DamageTuning(double.PositiveInfinity, 0, 0, 0, 0, 0),
            new DamageTuning(7, 1.0 / 110, 0.1, 0.15, 0.1, 0),
            new DamageTuning(4, 1.0 / 45, 0.3, 0.4, 0.3, 0.12),
        };
        public static DamageTuning Damage(DamageLevel level) => damage[(int)level];
        public const double CrashShare = 0.5;
        public const double ShockFade = 40;

        // AI, tables are for rival strength 0, 25, 50, 75 and 100.
        public static readonly double[] CornerGrip = { 0.557, 0.713, 0.838, 0.93, 0.995 };
        public static readonly double[] LineUse = { 0, 0.3, 0.55, 0.8, 1 };
        public static readonly double[] PlanBrake = { 18, 20, 23.5, 27, 29.5 };
        public static readonly double[] DriftRadius = { 90, 90, 110, 150, 190 };
        public const double MaxGrip = 1;
        public const double LineMargin = 3;
        public const double OffLineCaution = 0.01;
        public const double BoostFrom = 30;
        public const double PaceVariation = 0.04;
        public const double RubberBand = 0.04;
        public const double LineOffset = 0.3;
        public const double AvoidDistance = 25;
        public const double CutInRoom = 9;
        public const double CutInTime = 0.9;
        public const double FollowGain = 2.4;

        public static double AtStrength(double[] t, double level)
        {
            double x = Math.Min(100, Math.Max(0, level)) / 25;
            int i = Math.Min(3, (int)Math.Floor(x));
            return t[i] + (t[i + 1] - t[i]) * (x - i);
        }
    }
}
