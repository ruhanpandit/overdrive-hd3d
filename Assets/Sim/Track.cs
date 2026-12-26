using System;

namespace Overdrive.Sim
{
    public struct Sample
    {
        public double X, Z, Y;
        /// <summary>Full road width, wall to wall.</summary>
        public double W;
        /// <summary>Unit tangent.</summary>
        public double Tx, Tz;
        public double Grade;
        /// <summary>Curvature, positive for left turns.</summary>
        public double K;
    }

    public struct Location
    {
        public int I;
        /// <summary>Lateral offset, positive to the right of the centreline.</summary>
        public double D;
        /// <summary>Continuous sample position.</summary>
        public double U;
    }

    /// <summary>
    /// Y up, facing +Z at yaw 0. Forward is (sin yaw, cos yaw) in (x, z) and right is (-cos yaw, sin yaw):
    /// a right-handed frame. Unity is left-handed, so the view mirrors X once, in SimSpace.
    /// </summary>
    public sealed class Track
    {
        private const int Subdivisions = 200;
        private const int Window = 15;

        public readonly double Length;
        public readonly int N;
        public readonly double Ds;
        public readonly Sample[] Samples;
        private double[] racingLine;

        /// <summary>Closed centripetal Catmull-Rom through the points, resampled at even spacing.</summary>
        public Track(double[] points, double step = 2)
        {
            int count = points.Length / 4, rawCount = count * Subdivisions;
            var raw = new double[rawCount * 4];
            var t = new double[4];
            for (int i = 0; i < count; i++)
            {
                int p0 = (i - 1 + count) % count * 4, p1 = i * 4, p2 = (i + 1) % count * 4, p3 = (i + 2) % count * 4;
                t[0] = 0;
                t[1] = t[0] + Knot(points, p0, p1);
                t[2] = t[1] + Knot(points, p1, p2);
                t[3] = t[2] + Knot(points, p2, p3);
                for (int s = 0; s < Subdivisions; s++)
                {
                    double u = t[1] + (t[2] - t[1]) * s / Subdivisions;
                    for (int j = 0; j < 4; j++)
                    {
                        double a1 = Mix(points[p0 + j], points[p1 + j], t[0], t[1], u);
                        double a2 = Mix(points[p1 + j], points[p2 + j], t[1], t[2], u);
                        double a3 = Mix(points[p2 + j], points[p3 + j], t[2], t[3], u);
                        raw[(i * Subdivisions + s) * 4 + j] = Mix(Mix(a1, a2, t[0], t[2], u), Mix(a2, a3, t[1], t[3], u), t[1], t[2], u);
                    }
                }
            }

            var cum = new double[rawCount + 1];
            for (int i = 1; i <= rawCount; i++)
            {
                int a = (i - 1) * 4, b = i % rawCount * 4;
                cum[i] = cum[i - 1] + JsMath.Hypot(raw[b] - raw[a], raw[b + 1] - raw[a + 1]);
            }
            Length = cum[rawCount];
            int n = N = JsMath.Round(Length / step);
            Ds = Length / n;
            var q = Samples = new Sample[n];
            int c = 0;
            for (int i = 0; i < n; i++)
            {
                double d = i * Length / n;
                while (cum[c + 1] < d) c++;
                double f = (d - cum[c]) / (cum[c + 1] - cum[c]);
                int a = c * 4, b = (c + 1) % rawCount * 4;
                q[i].X = raw[a] + (raw[b] - raw[a]) * f;
                q[i].Z = raw[a + 1] + (raw[b + 1] - raw[a + 1]) * f;
                q[i].Y = raw[a + 2] + (raw[b + 2] - raw[a + 2]) * f;
                q[i].W = raw[a + 3] + (raw[b + 3] - raw[a + 3]) * f;
            }
            for (int i = 0; i < n; i++)
            {
                ref Sample a = ref q[(i - 1 + n) % n], b = ref q[(i + 1) % n];
                double h = JsMath.Hypot(b.X - a.X, b.Z - a.Z);
                q[i].Tx = (b.X - a.X) / h;
                q[i].Tz = (b.Z - a.Z) / h;
                q[i].Grade = (b.Y - a.Y) / h;
            }
            for (int i = 0; i < n; i++)
            {
                ref Sample a = ref q[(i - 3 + n) % n], b = ref q[(i + 3) % n];
                q[i].K = Math.Atan2(a.Tz * b.Tx - a.Tx * b.Tz, a.Tx * b.Tx + a.Tz * b.Tz) / (6 * Length / n);
            }
        }

        private static double Knot(double[] p, int a, int b) => Math.Sqrt(JsMath.Hypot(p[b] - p[a], p[b + 1] - p[a + 1]));
        private static double Mix(double a, double b, double ta, double tb, double u) => a + (b - a) * (u - ta) / (tb - ta);

        /// <summary>Nearest sample to a point. Pass hint -1 to search the whole track, after a teleport.</summary>
        public Location Locate(double x, double z, int hint)
        {
            int best = 0, n = N;
            double bestD = double.PositiveInfinity;
            int from = hint < 0 ? 0 : hint - Window, to = hint < 0 ? n - 1 : hint + Window;
            for (int q = from; q <= to; q++)
            {
                int i = q < 0 ? q + n : q >= n ? q - n : q;
                double dx = Samples[i].X - x, dz = Samples[i].Z - z, d = dx * dx + dz * dz;
                if (d < bestD) { bestD = d; best = i; }
            }
            ref Sample s = ref Samples[best];
            Location o;
            o.I = best;
            o.D = (x - s.X) * -s.Tz + (z - s.Z) * s.Tx;
            o.U = best + ((x - s.X) * s.Tx + (z - s.Z) * s.Tz) / Ds;
            return o;
        }

        public static double Wrap(double i, int n) => ((i % n) + n) % n;

        /// <summary>Interpolated sample at a fractional index.</summary>
        public void At(double u, out Sample o)
        {
            double v = Wrap(u, N), fl = Math.Floor(v), f = v - fl;
            int i = (int)fl % N;
            ref Sample a = ref Samples[i], b = ref Samples[(i + 1) % N];
            o.X = a.X + (b.X - a.X) * f;
            o.Z = a.Z + (b.Z - a.Z) * f;
            o.Y = a.Y + (b.Y - a.Y) * f;
            o.W = a.W + (b.W - a.W) * f;
            double tx = a.Tx + (b.Tx - a.Tx) * f, tz = a.Tz + (b.Tz - a.Tz) * f, h = JsMath.Hypot(tx, tz);
            if (h == 0) h = 1;
            o.Tx = tx / h;
            o.Tz = tz / h;
            o.Grade = a.Grade + (b.Grade - a.Grade) * f;
            o.K = a.K + (b.K - a.K) * f;
        }

        /// <summary>The flattest path through every bend, as an offset from the centreline. Worked out once.</summary>
        public double[] RacingLine()
        {
            if (racingLine != null) return racingLine;
            int n = N;
            var s = Samples;
            var o = new double[n];
            for (int h = 32; h >= 1; h >>= 1)
                for (int pass = 0; pass < 160; pass++)
                    for (int i = 0; i < n; i++)
                    {
                        ref Sample m = ref s[i];
                        double x = 0, z = 0;
                        for (int q = -2; q <= 2; q++)
                        {
                            if (q == 0) continue;
                            int j = (i + q * h + n * 2) % n;
                            ref Sample p = ref s[j];
                            double w = Math.Abs(q) == 1 ? 4.0 / 6 : -1.0 / 6;
                            x += (p.X - p.Tz * o[j]) * w;
                            z += (p.Z + p.Tx * o[j]) * w;
                        }
                        double room = m.W / 2 - Tuning.LineMargin;
                        o[i] = JsMath.Clamp((x - m.X) * -m.Tz + (z - m.Z) * m.Tx, -room, room);
                    }
            return racingLine = o;
        }
    }
}
