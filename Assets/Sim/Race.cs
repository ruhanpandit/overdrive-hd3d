using System;

namespace Overdrive.Sim
{
    public enum RacePhase { Grid, Countdown, Racing, Finished }
    public enum RaceMode { Race, Trial }

    public sealed class RaceCar
    {
        public int Index;
        public string Name;
        public CarDef Def;
        public bool IsPlayer;
        public CarParams Params;
        public CarState Car;
        public CarInput Input;
        public Driver Driver;
        /// <summary>Distance raced in samples. Negative on the grid, 0 at the first crossing of the line.</summary>
        public double Progress;
        /// <summary>Next checkpoint. 0 is the first crossing of the line, 8 completes lap 1.</summary>
        public int NextCheckpoint;
        public int LapsDone;
        public double LapStart, LastLap, BestLap, FinishTime;
        public bool Estimated;
        public int Position;
        public double WrongWay, Stuck;
        public int Resets;
        /// <summary>Largest car-to-car impact since the view last read it, in m/s.</summary>
        public double Bump;
        public Damage Damage;
        public Wear Wear = Wear.None;
        /// <summary>Hardest recent hit, fading, so one long crash is not counted at every step.</summary>
        public double Shock;
        /// <summary>Transform at the previous step, for render interpolation.</summary>
        public double Px, Pz, PYaw, Pu;
    }

    public sealed class RaceOptions
    {
        public TrackDef Track;
        public RaceMode Mode = RaceMode.Race;
        public string PlayerCar = "zenra";
        public double Difficulty = 50;
        public uint Seed = 1;
        /// <summary>0 uses the track's own number, or endless laps in a time trial.</summary>
        public int Laps;
        public DamageLevel Damage = DamageLevel.Off;
        /// <summary>Let the AI drive the player's car.</summary>
        public bool Bot;
    }

    public sealed class Race
    {
        public static readonly string[] RivalNames = { "Vega", "Onyx", "Kestrel", "Prism", "Halo" };

        public readonly TrackDef Def;
        public readonly Track Track;
        public readonly RaceMode Mode;
        public readonly int Laps;
        public readonly RaceCar[] Cars;
        /// <summary>Cars in race order.</summary>
        public readonly RaceCar[] Order;
        public readonly RaceCar Player;
        public RacePhase Phase = RacePhase.Grid;
        public double Countdown = Tuning.Countdown;
        /// <summary>Seconds since GO.</summary>
        public double Time;
        public bool Bot;
        private DamageLevel damageLevel;

        // Details of the last contact.
        private double crashClosing, crashNx, crashNz;

        public Race(RaceOptions opts, Track track = null)
        {
            Def = opts.Track;
            Track = track ?? new Track(opts.Track.Points);
            Mode = opts.Mode;
            Laps = opts.Laps > 0 ? opts.Laps : opts.Mode == RaceMode.Trial ? int.MaxValue : opts.Track.Laps;
            Bot = opts.Bot;
            damageLevel = opts.Damage;
            var rng = new Rng(opts.Seed);
            int count = opts.Mode == RaceMode.Trial ? 1 : Tuning.Cars;
            CarDef player = Sim.Cars.ById(opts.PlayerCar);
            var pool = new CarDef[Sim.Cars.All.Length * 2 - 1];
            int filled = 0;
            foreach (CarDef d in Sim.Cars.All) if (d != player) pool[filled++] = d;
            foreach (CarDef d in Sim.Cars.All) pool[filled++] = d;

            Cars = new RaceCar[count];
            for (int i = 0; i < count; i++)
            {
                bool isPlayer = i == 0;
                CarDef def = isPlayer ? player : pool[i - 1];
                // The player starts last. Rivals fill the slots in front.
                int slot = isPlayer ? count - 1 : i - 1;
                double back = Tuning.GridFirstRow + slot / 2 * Tuning.GridRowGap + slot % 2 * (Tuning.GridRowGap / 2);
                int samplesBack = JsMath.Round(back / Track.Ds);
                double lane = slot % 2 != 0 ? Tuning.GridSide : -Tuning.GridSide;
                CarParams p = def.Params.Clone();
                double spread = count > 1 ? (double)(i % Tuning.Cars) / (Tuning.Cars - 1) * 2 - 1 : 0;
                CarState car = Handling.Create(Track, Track.N - samplesBack, lane);
                Driver driver = Ai.CreateDriver(Track, p, opts.Difficulty, rng,
                    isPlayer ? 0 : JsMath.Sign(lane) * Math.Abs(spread) * Tuning.LineOffset);
                // Pull away straight ahead: everyone's own lane is on the side of the road they start from.
                driver.Offset = lane - driver.Path[car.I];
                Cars[i] = new RaceCar
                {
                    Index = i, Name = isPlayer ? "You" : RivalNames[i - 1], Def = def, IsPlayer = isPlayer, Params = p, Car = car,
                    Driver = driver, Progress = -samplesBack, Position = slot + 1,
                    Px = car.X, Pz = car.Z, PYaw = car.Yaw, Pu = car.U,
                };
            }
            Player = Cars[0];
            Order = (RaceCar[])Cars.Clone();
            Rank();
        }

        public double CheckpointGap => (double)Track.N / Tuning.Checkpoints;

        public void Start()
        {
            if (Phase == RacePhase.Grid) Phase = RacePhase.Countdown;
        }

        /// <summary>Test hook: skip the countdown.</summary>
        public void ForceRacing() => Phase = RacePhase.Racing;

        /// <summary>Advances the race by one fixed step.</summary>
        public void Step(double dt, in CarInput input)
        {
            RaceCar[] cars = Cars;
            for (int q = 0; q < cars.Length; q++)
            {
                RaceCar r = cars[q];
                r.Px = r.Car.X;
                r.Pz = r.Car.Z;
                r.PYaw = r.Car.Yaw;
                r.Pu = r.Car.U;
            }
            if (Phase == RacePhase.Grid) return;
            if (Phase == RacePhase.Countdown)
            {
                Countdown -= dt;
                if (Countdown > 1e-9) return;
                Countdown = 0;
                Phase = RacePhase.Racing;
            }
            Time += dt;

            for (int q = 0; q < cars.Length; q++)
            {
                RaceCar r = cars[q];
                if (r.IsPlayer && !Bot && Phase == RacePhase.Racing)
                {
                    r.Input = input;
                }
                else
                {
                    if (!r.IsPlayer) RubberBand(r);
                    Ai.Drive(q, r.Driver, cars, Track, r.Params, dt, ref r.Input);
                }
                if (r.Wear.Pull != 0)
                    r.Input.Steer = Math.Max(-1, Math.Min(1, r.Input.Steer + r.Wear.Pull * Math.Min(1, Math.Abs(r.Car.Vf) / 20)));
                Handling.Step(r.Car, in r.Input, Track, dt, r.Params, Tuning.SlopeGravity);
                Handling.Walls(r.Car, Track, r.Def.Size.HalfWidth, r.Def.Size.HalfLength);
            }
            CollideCars();
            if (damageLevel != DamageLevel.Off) for (int q = 0; q < cars.Length; q++) WallDamage(cars[q], dt);
            for (int q = 0; q < cars.Length; q++) UpdateProgress(cars[q], dt);
            Rank();
        }

        /// <summary>Puts a car back on the centreline facing forward. Progress is kept.</summary>
        public void Reset(RaceCar r)
        {
            double boost = r.Car.Boost, before = r.Car.U;
            Handling.Place(r.Car, Track, r.Car.I, 0);
            r.Car.Boost = boost;
            r.Car.Vf = Tuning.ResetSpeed;
            r.Progress += Wrap(r.Car.U - before);
            r.Driver.Offset = 0;
            r.Stuck = r.WrongWay = 0;
            r.Resets++;
            r.Px = r.Car.X;
            r.Pz = r.Car.Z;
            r.PYaw = r.Car.Yaw;
            r.Pu = r.Car.U;
        }

        public DamageLevel DamageLevel => damageLevel;

        /// <summary>Changing the setting mid-race keeps existing dents, except Off, which repairs everyone.</summary>
        public void SetDamage(DamageLevel level)
        {
            damageLevel = level;
            foreach (RaceCar r in Cars)
            {
                if (level == DamageLevel.Off) r.Damage = default;
                ApplyWear(r);
            }
        }

        private void ApplyWear(RaceCar r)
        {
            DamageModel.UpdateWear(ref r.Wear, in r.Damage, damageLevel);
            r.Params.VTop = r.Def.Params.VTop * r.Wear.Speed;
            r.Params.Accel = r.Def.Params.Accel * r.Wear.Accel;
            r.Params.LatAccel = r.Def.Params.LatAccel * r.Wear.Grip;
            r.Driver.Care = Math.Sqrt(r.Wear.Grip);
        }

        /// <summary>nx, nz points from the car toward whatever it hit.</summary>
        private void Hurt(RaceCar r, double nx, double nz, double speed)
        {
            if (speed <= r.Shock) return;
            double s = Math.Sin(r.Car.Yaw), c = Math.Cos(r.Car.Yaw);
            double fresh = r.Shock > 0 ? speed - r.Shock : speed;
            r.Shock = speed;
            if (DamageModel.AddHit(ref r.Damage, damageLevel, nx * s + nz * c, nz * s - nx * c, fresh) != 0) ApplyWear(r);
        }

        private void WallDamage(RaceCar r, double dt)
        {
            r.Shock = Math.Max(0, r.Shock - Tuning.ShockFade * dt);
            if (r.Car.Impact <= 0) return;
            ref Sample s = ref Track.Samples[r.Car.I];
            double side = JsMath.Sign(r.Car.D);
            Hurt(r, -s.Tz * side, s.Tx * side, r.Car.Impact);
        }

        private bool Touch(RaceCar a, RaceCar b, bool first)
        {
            if (!Contact(a, b, first)) return false;
            if (first && crashClosing > 0 && damageLevel != DamageLevel.Off)
            {
                double nx = crashNx, nz = crashNz, share = crashClosing * Tuning.CrashShare;
                Hurt(a, nx, nz, share);
                Hurt(b, -nx, -nz, share);
            }
            return true;
        }

        private void RubberBand(RaceCar r)
        {
            double gap = (Player.Progress - r.Progress) * Track.Ds;
            double f = Math.Max(-1, Math.Min(1, gap / 150));
            r.Params.VTop = r.Def.Params.VTop * r.Wear.Speed * (1 + f * Tuning.RubberBand);
        }

        private double Wrap(double d)
        {
            double n = Track.N;
            return d > n / 2 ? d - n : d < -n / 2 ? d + n : d;
        }

        private void UpdateProgress(RaceCar r, double dt)
        {
            CarState c = r.Car;
            double moved = Wrap(c.U - r.Pu);
            r.Progress += moved;

            ref Sample s = ref Track.Samples[c.I];
            double sn = Math.Sin(c.Yaw), cs = Math.Cos(c.Yaw);
            double along = (sn * c.Vf - cs * c.Vr) * s.Tx + (cs * c.Vf + sn * c.Vr) * s.Tz;
            r.WrongWay = along < -1.5 ? r.WrongWay + dt : 0;

            bool still = Math.Abs(c.Vf) < 1.5 && Math.Abs(c.Vr) < 1.5;
            r.Stuck = still && r.Input.Throttle > 0.5 ? r.Stuck + dt : 0;
            if (r.Stuck >= Tuning.StuckSeconds) Reset(r);

            // Progress is continuous, so checkpoints can only be passed in order and only once.
            double line = r.NextCheckpoint * CheckpointGap;
            if (r.Progress < line) return;
            double crossedAt = Time - (moved > 0 ? Math.Min(dt, (r.Progress - line) / moved * dt) : 0);
            if (r.NextCheckpoint == 0)
            {
                r.LapStart = crossedAt;
            }
            else if (r.NextCheckpoint % Tuning.Checkpoints == 0)
            {
                r.LapsDone++;
                r.LastLap = crossedAt - r.LapStart;
                r.LapStart = crossedAt;
                if (r.FinishTime == 0 && (r.BestLap == 0 || r.LastLap < r.BestLap)) r.BestLap = r.LastLap;
                if (r.LapsDone >= Laps && r.FinishTime == 0)
                {
                    r.FinishTime = crossedAt;
                    if (r.IsPlayer) Finish();
                }
            }
            r.NextCheckpoint++;
        }

        /// <summary>Ends the race and estimates times for anyone still running.</summary>
        private void Finish()
        {
            Phase = RacePhase.Finished;
            double total = (double)Laps * Track.N;
            foreach (RaceCar r in Cars)
            {
                if (r.FinishTime != 0) continue;
                double pace = Math.Max(20, Math.Max(0, r.Progress) * Track.Ds / Time);
                r.FinishTime = Math.Max(Player.FinishTime + 0.01, Time + (total - r.Progress) * Track.Ds / pace);
                r.Estimated = true;
            }
        }

        /// <summary>Insertion sort: the order rarely changes, and this allocates nothing.</summary>
        private void Rank()
        {
            RaceCar[] o = Order;
            for (int i = 1; i < o.Length; i++)
            {
                RaceCar r = o[i];
                int j = i - 1;
                while (j >= 0 && Ahead(r, o[j])) { o[j + 1] = o[j]; j--; }
                o[j + 1] = r;
            }
            for (int i = 0; i < o.Length; i++) o[i].Position = i + 1;
        }

        private static bool Ahead(RaceCar a, RaceCar b)
        {
            if (a.FinishTime != 0 && b.FinishTime != 0) return a.FinishTime < b.FinishTime;
            if (a.FinishTime != 0 || b.FinishTime != 0) return a.FinishTime != 0;
            return a.Progress > b.Progress;
        }

        private void CollideCars()
        {
            for (int pass = 0; pass < Tuning.ContactPasses; pass++)
            {
                bool touched = false;
                for (int a = 0; a < Cars.Length; a++)
                    for (int b = a + 1; b < Cars.Length; b++)
                        if (Touch(Cars[a], Cars[b], pass == 0)) touched = true;
                if (!touched) return;
            }
        }

        /// <summary>
        /// Cars are boxes the size of their models. The shallowest overlap decides which way they part:
        /// side by side they slide apart sideways, nose to tail they stop each other.
        /// </summary>
        private bool Contact(RaceCar ra, RaceCar rb, bool exchange)
        {
            CarState a = ra.Car, b = rb.Car;
            double wa = ra.Def.Size.HalfWidth, la = ra.Def.Size.HalfLength, wb = rb.Def.Size.HalfWidth, lb = rb.Def.Size.HalfLength;
            double cx = b.X - a.X, cz = b.Z - a.Z, reach = la + wa + lb + wb;
            if (cx * cx + cz * cz > reach * reach) return false;
            double sa = Math.Sin(a.Yaw), ca = Math.Cos(a.Yaw), sb = Math.Sin(b.Yaw), cb = Math.Cos(b.Yaw);
            // |cos| and |sin| of the angle between the cars.
            double c = Math.Abs(sa * sb + ca * cb), s = Math.Abs(sa * cb - ca * sb);
            double alongA = cx * sa + cz * ca, acrossA = cx * ca - cz * sa, alongB = cx * sb + cz * cb, acrossB = cx * cb - cz * sb;
            double d0 = la + lb * c + wb * s - Math.Abs(alongA);
            double d1 = wa + lb * s + wb * c - Math.Abs(acrossA);
            double d2 = lb + la * c + wa * s - Math.Abs(alongB);
            double d3 = wb + la * s + wa * c - Math.Abs(acrossB);
            double depth = Math.Min(Math.Min(d0, d1), Math.Min(d2, d3));
            if (depth <= 1e-6) return false;

            double nx, nz, side;
            if (depth == d0) { nx = sa; nz = ca; side = alongA; }
            else if (depth == d1) { nx = ca; nz = -sa; side = acrossA; }
            else if (depth == d2) { nx = sb; nz = cb; side = alongB; }
            else { nx = cb; nz = -sb; side = acrossB; }
            // Point from a to b.
            if (side < 0) { nx = -nx; nz = -nz; }

            // Share the push, then give whatever a wall refuses to the other car.
            double ax0 = a.X - nx * depth / 2, az0 = a.Z - nz * depth / 2, bx0 = b.X + nx * depth / 2, bz0 = b.Z + nz * depth / 2;
            a.X = ax0;
            a.Z = az0;
            b.X = bx0;
            b.Z = bz0;

            if (exchange)
            {
                double avx = sa * a.Vf - ca * a.Vr, avz = ca * a.Vf + sa * a.Vr;
                double bvx = sb * b.Vf - cb * b.Vr, bvz = cb * b.Vf + sb * b.Vr;
                double closing = (avx - bvx) * nx + (avz - bvz) * nz;
                crashClosing = closing;
                crashNx = nx;
                crashNz = nz;
                if (closing > 0)
                {
                    double dv = Math.Min(Tuning.MaxDv, (1 + Tuning.Restitution) * closing / 2);
                    double ax = avx - dv * nx, az = avz - dv * nz, bx = bvx + dv * nx, bz = bvz + dv * nz;
                    a.Vf = sa * ax + ca * az;
                    a.Vr = -ca * ax + sa * az;
                    b.Vf = sb * bx + cb * bz;
                    b.Vr = -cb * bx + sb * bz;
                    ra.Bump = Math.Max(ra.Bump, closing);
                    rb.Bump = Math.Max(rb.Bump, closing);
                }
            }
            Handling.Walls(a, Track, wa, la);
            Handling.Walls(b, Track, wb, lb);
            double backA = (a.X - ax0) * nx + (a.Z - az0) * nz, backB = (bx0 - b.X) * nx + (bz0 - b.Z) * nz;
            if (backA > 0)
            {
                b.X += nx * backA;
                b.Z += nz * backA;
                Handling.Walls(b, Track, wb, lb);
            }
            else if (backB > 0)
            {
                a.X -= nx * backB;
                a.Z -= nz * backB;
                Handling.Walls(a, Track, wa, la);
            }
            return true;
        }
    }
}
