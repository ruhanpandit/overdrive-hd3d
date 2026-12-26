using System;

namespace Overdrive.Sim
{
    public struct CarInput
    {
        /// <summary>0..1</summary>
        public double Throttle, Brake;
        /// <summary>-1..1, positive turns right.</summary>
        public double Steer;
        public bool Drift, Boost;
    }

    public sealed class CarState
    {
        public double X, Z, Yaw;
        /// <summary>Forward and sideways speed relative to the car.</summary>
        public double Vf, Vr;
        public double YawRate;
        /// <summary>1 is full grip, 0 is a full drift.</summary>
        public double Grip = 1;
        public double Boost;
        public bool Drifting, Boosting;
        public double Slip;
        /// <summary>Nearest sample, lateral offset and continuous sample position.</summary>
        public int I;
        public double D, U;
        /// <summary>Touching a wall this step, and the speed into it.</summary>
        public bool Hit;
        public double Impact;
        /// <summary>Wall contacts harder than 2 m/s.</summary>
        public int Hits;
    }

    /// <summary>
    /// The arcade handling model. Turning rotates the car but not its velocity, which creates sideways slip.
    /// Grip removes that slip quickly; drifting removes it slowly.
    /// </summary>
    public static class Handling
    {
        /// <summary>Half the car's width, kept clear of the wall.</summary>
        public const double WallMargin = 1.1;

        public static CarState Create(Track track, int i = 0, double d = 0)
        {
            var c = new CarState();
            Place(c, track, i, d);
            return c;
        }

        public static void Place(CarState c, Track track, int i, double d)
        {
            ref Sample s = ref track.Samples[i];
            c.X = s.X - s.Tz * d;
            c.Z = s.Z + s.Tx * d;
            c.Yaw = Math.Atan2(s.Tx, s.Tz);
            c.Vf = c.Vr = c.YawRate = c.Slip = c.Impact = 0;
            c.Grip = 1;
            c.Drifting = c.Boosting = c.Hit = false;
            c.I = i;
            c.D = d;
            c.U = i;
        }

        public static void Step(CarState c, in CarInput input, Track track, double dt, CarParams p, double slopeGravity = 0)
        {
            double v = Math.Max(0, c.Vf);
            bool drift = v > 15 && input.Drift && (Math.Abs(input.Steer) > 0.25 || c.Grip < 0.5);
            c.Grip = drift ? 0 : Math.Min(1, c.Grip + dt / p.DriftRecover);
            double g = c.Grip;

            bool boosting = input.Boost && c.Boost > 0;
            if (boosting) c.Boost = Math.Max(0, c.Boost - dt / p.BoostSeconds);

            double top = p.VTop * (boosting ? p.BoostTopMul : 1), ratio = v / top;
            double a = input.Throttle * (p.Accel + (boosting ? p.BoostAccel : 0)) * (1 - ratio * ratio);
            if (input.Throttle == 0) a -= p.Coast * JsMath.Sign(c.Vf) * Math.Min(1, Math.Abs(c.Vf));
            if (input.Brake != 0) a = c.Vf > 0.5 ? -p.Brake * input.Brake : c.Vf > -p.ReverseTop ? -8 * input.Brake : 0;
            if (slopeGravity != 0)
            {
                ref Sample s = ref track.Samples[c.I];
                a -= slopeGravity * s.Grade * (Math.Sin(c.Yaw) * s.Tx + Math.Cos(c.Yaw) * s.Tz);
            }
            c.Vf += a * dt;

            double speed = Math.Abs(c.Vf);
            double maxYaw = Math.Min(speed / p.MinRadius, p.LatAccel / Math.Max(speed, 1)) * (p.DriftYawMul + (1 - p.DriftYawMul) * g);
            double target = -input.Steer * maxYaw * JsMath.Sign(c.Vf == 0 ? 1 : c.Vf);
            c.YawRate += (target - c.YawRate) * (1 - Math.Exp(-p.YawResponse * dt));
            double dYaw = c.YawRate * dt;
            c.Yaw += dYaw;

            // World velocity is unchanged by the turn, so rotate it in the car's frame.
            double cd = Math.Cos(dYaw), sd = Math.Sin(dYaw);
            double f = c.Vf * cd - c.Vr * sd;
            double r = c.Vf * sd + c.Vr * cd;
            double r2 = r * Math.Exp(-(p.DriftGripRate + (p.GripRate - p.DriftGripRate) * g) * dt);
            // Part of the lost sideways speed is returned as forward speed.
            double keep = p.DriftKeep + (1 - p.DriftKeep) * g;
            c.Vf = JsMath.Sign(f == 0 ? 1 : f) * Math.Sqrt(f * f + keep * (r * r - r2 * r2));
            c.Vr = r2;

            c.Slip = Math.Atan2(Math.Abs(c.Vr), Math.Max(1, c.Vf));
            if (drift) c.Boost = Math.Min(1, c.Boost + dt * 0.35 * Math.Min(1, c.Slip / 0.35));
            c.Drifting = drift;
            c.Boosting = boosting;

            double sn = Math.Sin(c.Yaw), cs = Math.Cos(c.Yaw);
            c.X += (sn * c.Vf - cs * c.Vr) * dt;
            c.Z += (cs * c.Vf + sn * c.Vr) * dt;
            c.Hit = false;
            c.Impact = 0;
            Walls(c, track, 0, 0);
        }

        /// <summary>
        /// Keeps the car inside the road and bleeds speed by the angle of the hit. With a size, the corners stay
        /// inside too, so an angled nose or tail cannot poke through. Zero size uses the plain margin.
        /// </summary>
        public static void Walls(CarState c, Track track, double halfWidth, double halfLength)
        {
            Location here = track.Locate(c.X, c.Z, c.I);
            c.I = here.I;
            c.D = here.D;
            c.U = here.U;
            ref Sample s = ref track.Samples[here.I];
            double margin = WallMargin;
            if (halfWidth > 0)
            {
                double along = Math.Sin(c.Yaw) * s.Tx + Math.Cos(c.Yaw) * s.Tz, across = Math.Sqrt(Math.Max(0, 1 - along * along));
                margin = halfWidth * Math.Abs(along) + halfLength * across;
            }
            double limit = s.W / 2 - margin;
            if (Math.Abs(here.D) <= limit) return;

            double side = JsMath.Sign(here.D);
            double nx = -s.Tz * side, nz = s.Tx * side;
            double over = Math.Abs(here.D) - limit;
            c.X -= nx * over;
            c.Z -= nz * over;
            c.D = side * limit;
            double sn = Math.Sin(c.Yaw), cs = Math.Cos(c.Yaw);
            double vx = sn * c.Vf - cs * c.Vr, vz = cs * c.Vf + sn * c.Vr;
            double vn = vx * nx + vz * nz;
            if (vn <= 0) return;
            vx -= 1.3 * vn * nx;
            vz -= 1.3 * vn * nz;
            double keep = 1 - Math.Min(0.35, vn * 0.02);
            vx *= keep;
            vz *= keep;
            c.Vf = sn * vx + cs * vz;
            c.Vr = -cs * vx + sn * vz;
            c.Hit = true;
            c.Impact = Math.Max(c.Impact, vn);
            if (vn > 2) c.Hits++;
        }
    }
}
