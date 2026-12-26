using System;

namespace Overdrive.Sim
{
    public sealed class Driver
    {
        public double[] Profile;
        /// <summary>Where this driver likes to be, metres right of the centreline at each sample.</summary>
        public double[] Path;
        /// <summary>Metres away from the path to pass or give room, eased toward the wanted value.</summary>
        public double Offset;
        public bool UsesBoost;
        public double DriftRadius;
        /// <summary>Speed scale for a damaged car, so it does not enter corners it can no longer take.</summary>
        public double Care = 1;
        public bool Boosting;
    }

    public static class Ai
    {
        /// <summary>Metres between the middles of two cars side by side.</summary>
        private const double Clearance = 3.4;
        /// <summary>The same, when choosing how near to come. Ends up a little less, because cars swing wide.</summary>
        private const double Room = 4;
        /// <summary>Closer than this, one car's nose is beside the other's tail.</summary>
        private const double Overlap = 6;

        /// <summary>Highest speed at each sample that still allows braking for everything ahead.</summary>
        public static double[] SpeedProfile(Track track, double lat = 22, double brake = 20, double top = 78)
        {
            int n = track.N;
            var v = new double[n];
            for (int i = 0; i < n; i++) v[i] = Math.Min(top, Math.Sqrt(lat / Math.Max(1e-4, Math.Abs(track.Samples[i].K))));
            for (int pass = 0; pass < 2; pass++)
                for (int i = n - 1; i >= 0; i--)
                {
                    double next = v[(i + 1) % n];
                    v[i] = Math.Min(v[i], Math.Sqrt(next * next + 2 * brake * track.Ds));
                }
            return v;
        }

        /// <summary>SpeedProfile for a path that runs beside the centreline.</summary>
        public static double[] PathProfile(Track track, double[] path, double lat, double brake, double top)
        {
            int n = track.N;
            var s = track.Samples;
            double[] v = new double[n], step = new double[n], px = new double[n], pz = new double[n];
            for (int i = 0; i < n; i++)
            {
                px[i] = s[i].X - s[i].Tz * path[i];
                pz[i] = s[i].Z + s[i].Tx * path[i];
            }
            for (int i = 0; i < n; i++)
            {
                int a = (i + n - 4) % n, c = (i + 4) % n;
                double ax = px[i] - px[a], az = pz[i] - pz[a], bx = px[c] - px[i], bz = pz[c] - pz[i];
                double la = JsMath.Hypot(ax, az), lb = JsMath.Hypot(bx, bz);
                double k = 2 * Math.Abs(ax * bz - az * bx) / (la * lb * JsMath.Hypot(ax + bx, az + bz));
                v[i] = Math.Min(top, Math.Sqrt(lat / Math.Max(1e-4, k)));
                step[i] = lb / 4;
            }
            for (int pass = 0; pass < 2; pass++)
                for (int i = n - 1; i >= 0; i--)
                {
                    double next = v[(i + 1) % n];
                    v[i] = Math.Min(v[i], Math.Sqrt(next * next + 2 * brake * step[i]));
                }
            return v;
        }

        /// <summary>Pure-pursuit steering toward a point down the road, offset sideways.</summary>
        private static double Pursue(CarState c, Track track, CarParams p, double offset)
        {
            double look = 8 + Math.Max(0, c.Vf) * 0.35;
            ref Sample s = ref track.Samples[(c.I + JsMath.Round(look / track.Ds)) % track.N];
            double tx = s.X - s.Tz * offset, tz = s.Z + s.Tx * offset;
            double e = Math.Atan2(tx - c.X, tz - c.Z) - c.Yaw;
            e = Math.Atan2(Math.Sin(e), Math.Cos(e));
            double want = 2 * c.Vf * Math.Sin(e) / look;
            double maxYaw = Math.Min(c.Vf / p.MinRadius, p.LatAccel / Math.Max(c.Vf, 1));
            if (maxYaw == 0) maxYaw = 1;
            return JsMath.Clamp(-want / Math.Max(maxYaw, 0.05), -1, 1);
        }

        /// <summary>The simple centreline bot used for reference lap times.</summary>
        public static void ReferenceBot(CarState c, Track track, double[] profile, ref CarInput o, CarParams p)
        {
            double v = profile[(c.I + 3) % track.N];
            o.Steer = Pursue(c, track, p, 0);
            o.Throttle = c.Vf < v ? 1 : 0;
            o.Brake = c.Vf > v + 2 ? 1 : 0;
            o.Drift = false;
            o.Boost = false;
        }

        public static Driver CreateDriver(Track track, CarParams p, double difficulty, Rng rng, double line)
        {
            double pace = 1 + (rng.Next() * 2 - 1) * Tuning.PaceVariation, skill = JsMath.Clamp(difficulty / 100, 0, 1);
            double lat = p.LatAccel * Math.Min(Tuning.MaxGrip, Tuning.AtStrength(Tuning.CornerGrip, difficulty) * pace);
            // The weakest rivals also hold back on the straights.
            double lift = 0.85 + 0.15 * Math.Min(1, difficulty / 25);
            // Better drivers use more of the racing line. The rest of the time everyone has their own lane.
            double[] best = track.RacingLine();
            double use = Tuning.AtStrength(Tuning.LineUse, difficulty);
            double own = JsMath.Clamp(line, -Tuning.LineOffset, Tuning.LineOffset) * (1 - skill * 0.6);
            var path = new double[track.N];
            for (int i = 0; i < path.Length; i++)
            {
                double half = track.Samples[i].W / 2;
                double straight = JsMath.Clamp(1.4 - Math.Abs(track.Samples[(i + 6) % track.N].K) * 70, 0, 1);
                path[i] = JsMath.Clamp(best[i] * use + own * half * straight, Tuning.LineMargin - half, half - Tuning.LineMargin);
            }
            return new Driver
            {
                Profile = PathProfile(track, path, lat, Tuning.AtStrength(Tuning.PlanBrake, difficulty),
                    lift < 1 ? p.VTop * lift : p.VTop * p.BoostTopMul * 1.1),
                Path = path,
                UsesBoost = difficulty >= Tuning.BoostFrom,
                DriftRadius = Tuning.AtStrength(Tuning.DriftRadius, difficulty),
            };
        }

        public static void Drive(int self, Driver driver, RaceCar[] traffic, Track track, CarParams p, double dt, ref CarInput o)
        {
            RaceCar me = traffic[self];
            CarState c = me.Car;
            var samples = track.Samples;
            int n = track.N;
            double ds = track.Ds;
            double half = samples[c.I].W / 2 - 2.2;
            int ahead = (c.I + JsMath.Round((8 + Math.Max(0, c.Vf) * 0.35) / ds)) % n;
            double line = driver.Path[ahead];
            double want = line, lo = -half, hi = half, left = -half - 2, right = half + 2;
            double limit = double.PositiveInfinity, yieldTo = double.PositiveInfinity;
            bool followed = false;

            // Move to the freer side of a slower car, and give room to one alongside.
            double nearest = Tuning.AvoidDistance;
            for (int q = 0; q < traffic.Length; q++)
            {
                if (q == self) continue;
                RaceCar other = traffic[q];
                CarState oc = other.Car;
                double gap = (other.Progress - me.Progress) * ds;
                double side = oc.D - c.D, closing = oc.Vf - c.Vf;
                // Hold the lane: never move toward a car alongside, or across the nose of one about to be.
                // One squarely behind is simply following, so it has no claim to the space.
                bool claim = gap >= 0
                    ? gap < Overlap
                    : -gap < Overlap + Tuning.CutInRoom + Math.Max(0, closing) * Tuning.CutInTime && (-gap < Overlap || Math.Abs(side) > 1.9);
                if (claim)
                {
                    // Whoever is behind gives way, but never brakes in front of somebody.
                    if (gap > 0) yieldTo = Math.Min(yieldTo, oc.Vf - 3);
                    else if (gap < -Overlap) followed = true;
                    if (side >= 0)
                    {
                        hi = Math.Min(hi, Math.Max(c.D - 0.5, oc.D - Room));
                        right = Math.Min(right, oc.D);
                    }
                    else
                    {
                        lo = Math.Max(lo, Math.Min(c.D + 0.5, oc.D + Room));
                        left = Math.Max(left, oc.D);
                    }
                }
                // No way past yet: match the speed of the car in front instead of leaning on it.
                if (gap > 0 && gap < Tuning.AvoidDistance && Math.Abs(side) < 2.1)
                    limit = Math.Min(limit, oc.Vf + Math.Max(0, gap - 5) * Tuning.FollowGain);
                if (gap > 4.6 && gap < nearest && c.Vf > oc.Vf + 0.5 && Math.Abs(oc.D - want) < Clearance)
                {
                    nearest = gap;
                    want = oc.D > 0 ? oc.D - Clearance : oc.D + Clearance;
                }
                else if (Math.Abs(gap) <= 4.6 && Math.Abs(side) < Clearance && nearest == Tuning.AvoidDistance)
                {
                    want = oc.D - (side >= 0 ? Clearance : -Clearance);
                }
            }
            // Boxed in: split the gap, or back out of one that is too narrow.
            if (lo > hi)
            {
                lo = hi = Math.Max(-half, Math.Min(half, (left + right) / 2));
                if (right - left < 5.2 && !followed) limit = Math.Min(limit, yieldTo);
            }
            want = JsMath.Clamp(want, lo, hi) - line;
            driver.Offset += JsMath.Clamp(want - driver.Offset, -5 * dt, 5 * dt);

            // Off the ideal path the bend is tighter than planned.
            double v = Math.Min(limit, driver.Profile[(c.I + 3) % n] * driver.Care * (1 - Math.Min(0.12, Math.Abs(driver.Offset) * Tuning.OffLineCaution)));
            o.Steer = Pursue(c, track, p, JsMath.Clamp(line + driver.Offset, lo, hi));
            o.Throttle = c.Vf < v ? 1 : 0;
            o.Brake = c.Vf > v + 2 ? 1 : 0;

            // Drift the tighter corners for boost, then spend it where the road opens up.
            double radius = 1 / Math.Max(1e-4, Math.Abs(samples[c.I].K));
            o.Drift = driver.UsesBoost && radius < driver.DriftRadius && c.Vf > 20 && Math.Abs(c.D) < half * 0.6;
            if (driver.Boosting)
            {
                driver.Boosting = c.Boost > 0 && v > c.Vf + 1;
            }
            else if (driver.UsesBoost && c.Boost > 0.2)
            {
                // Worth it out of a bend or down a straight: well below the limit here and for the next 80 m.
                driver.Boosting = !o.Drift && v > c.Vf + 5 && driver.Profile[(c.I + 40) % n] > c.Vf + 5;
            }
            o.Boost = driver.Boosting;
        }
    }
}
