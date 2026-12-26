using System;

namespace Overdrive.Sim
{
    /// <summary>0 is untouched, 1 is wrecked.</summary>
    public struct Damage { public double Front, Rear, Left, Right; }

    /// <summary>Multipliers on the car's own figures, and a constant pull on the steering.</summary>
    public struct Wear
    {
        public double Speed, Accel, Grip, Pull;
        public static Wear None => new Wear { Speed = 1, Accel = 1, Grip = 1 };
    }

    public static class DamageModel
    {
        /// <summary>
        /// Adds a hit. Ahead and right say where it came from, as a unit vector in the car's frame.
        /// Returns the amount added.
        /// </summary>
        public static double AddHit(ref Damage d, DamageLevel level, double ahead, double right, double speed)
        {
            DamageTuning t = Tuning.Damage(level);
            double amount = Math.Min(1, (speed - t.Threshold) * t.PerMetrePerSecond);
            if (!(amount > 0)) return 0;
            double lengthways = amount * ahead * ahead, sideways = amount * right * right;
            if (ahead > 0) d.Front = Math.Min(1, d.Front + lengthways); else d.Rear = Math.Min(1, d.Rear + lengthways);
            if (right > 0) d.Right = Math.Min(1, d.Right + sideways); else d.Left = Math.Min(1, d.Left + sideways);
            return amount;
        }

        /// <summary>The nose costs speed and grip, the tail costs drive, a bent side pulls that way.</summary>
        public static void UpdateWear(ref Wear w, in Damage d, DamageLevel level)
        {
            DamageTuning t = Tuning.Damage(level);
            w.Speed = 1 - t.Speed * (0.7 * d.Front + 0.3 * d.Rear);
            w.Accel = 1 - t.Accel * (0.4 * d.Front + 0.6 * d.Rear);
            w.Grip = 1 - t.Grip * (0.4 * d.Front + 0.2 * (d.Rear + d.Left + d.Right));
            w.Pull = t.Pull * (d.Right - d.Left);
        }
    }
}
