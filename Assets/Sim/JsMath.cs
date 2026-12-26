using System;
using System.Runtime.CompilerServices;

namespace Overdrive.Sim
{
    /// <summary>The few places where JavaScript's Math and System.Math disagree.</summary>
    public static class JsMath
    {
        public static double Sign(double v) => v > 0 ? 1 : v < 0 ? -1 : 0;
        /// <summary>Half rounds up, as in JavaScript, not to even.</summary>
        public static int Round(double v) => (int)Math.Floor(v + 0.5);
        public static double Clamp(double v, double lo, double hi) => v < lo ? lo : v > hi ? hi : v;

        /// <summary>V8's hypot: scaled, with a compensated sum.</summary>
        public static double Hypot(double a, double b)
        {
            a = Math.Abs(a);
            b = Math.Abs(b);
            double max = a > b ? a : b;
            if (max == 0) return 0;
            double sum = 0, compensation = 0;
            double n = a / max, summand = n * n - compensation, preliminary = sum + summand;
            compensation = (preliminary - sum) - summand;
            sum = preliminary;
            n = b / max;
            summand = n * n - compensation;
            sum += summand;
            return Math.Sqrt(sum) * max;
        }
    }

    /// <summary>mulberry32, identical to the web version for any seed.</summary>
    public sealed class Rng
    {
        private uint a;
        public Rng(uint seed) { a = seed; }

        public double Next()
        {
            unchecked
            {
                a += 0x6d2b79f5u;
                uint t = a;
                t = (t ^ (t >> 15)) * (t | 1);
                t ^= t + (t ^ (t >> 7)) * (t | 61);
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }
    }
}
