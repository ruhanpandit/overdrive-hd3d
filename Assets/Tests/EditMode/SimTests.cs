using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdrive.Sim;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

/// <summary>The required tests from PHYSICS.md, plus damage, contact and allocation.</summary>
public class SimTests
{
    private static readonly Dictionary<string, Track> tracks = new Dictionary<string, Track>();
    private static Track T(string id)
    {
        if (!tracks.TryGetValue(id, out Track t)) tracks[id] = t = new Track(Tracks.ById(id).Points);
        return t;
    }
    public static IEnumerable<string> TrackIds => Tracks.All.Select(t => t.Id);
    public static IEnumerable<TestCaseData> Pairs => from t in Tracks.All from c in Cars.All select new TestCaseData(t.Id, c.Id);

    /// <summary>A circle so large that its walls are never reached.</summary>
    private static readonly Track pad = new Track(Enumerable.Range(0, 24).SelectMany(i =>
    {
        double a = -i / 24.0 * Math.PI * 2;
        return new[] { Math.Cos(a) * 4000, Math.Sin(a) * 4000, 0, 4000 };
    }).ToArray(), 20);

    public static void RandomInput(Rng rng, ref CarInput i)
    {
        i.Throttle = rng.Next() < 0.8 ? rng.Next() : 0;
        i.Brake = rng.Next() < 0.2 ? rng.Next() : 0;
        i.Steer = rng.Next() * 2 - 1;
        i.Drift = rng.Next() < 0.4;
        i.Boost = rng.Next() < 0.4;
    }

    private static CarState Open(double vf, CarInput input, double seconds, double boost = 0)
    {
        CarState c = Handling.Create(pad);
        c.Yaw = 0;
        c.Vf = vf;
        c.Boost = boost;
        for (double t = 0; t < seconds; t += Tuning.Dt) Handling.Step(c, in input, pad, Tuning.Dt, Cars.All[0].Params);
        return c;
    }

    // 1
    [TestCase("neon-city", 41.5, 41.99, 41.2, 42.78)]
    [TestCase("desert-run", 52.15, 52.73, 51.79, 53.7)]
    [TestCase("overdrive-oval", 32.13, 31.9, 32.43, 32.57)]
    [TestCase("harbor-nine", 49.80, 50.35, 49.49, 51.27)]
    [TestCase("reactor-loop", 32.92, 33.18, 32.79, 33.80)]
    [TestCase("glasshouse", 47.02, 47.60, 46.58, 48.44)]
    [TestCase("skybridge", 48.02, 48.22, 48.03, 49.14)]
    [TestCase("polar-array", 51.64, 52.32, 51.21, 53.25)]
    [TestCase("orbital-ring", 35.52, 35.61, 35.66, 36.31)]
    public void T01_BotLapsMatchTheTable(string id, params double[] laps)
    {
        for (int i = 0; i < 4; i++) Assert.That(BotRun.Run(T(id), Cars.All[i].Params, 2).Laps[1], Is.EqualTo(laps[i]).Within(0.1));
    }

    // 2
    [TestCaseSource(nameof(Pairs))]
    public void T02_ThreeCleanLaps(string track, string car) =>
        Assert.That(BotRun.Run(T(track), Cars.ById(car).Params, 3).Car.Hits, Is.EqualTo(0));

    // 3
    [Test]
    public void T03_Performance()
    {
        CarState c = Open(0, default, 0);
        var full = new CarInput { Throttle = 1 };
        double t = 0;
        while (c.Vf < 100 / 3.6) { Handling.Step(c, in full, pad, Tuning.Dt, Cars.All[0].Params); t += Tuning.Dt; }
        Assert.That(t, Is.InRange(1.7, 2.0));
        Assert.That(Open(0, full, 40).Vf, Is.EqualTo(78).Within(1));
        full.Boost = true;
        Assert.That(Open(78, full, 2.9, 1).Vf, Is.InRange(88, 91));
        Assert.That(Open(78, full, 3.05, 1).Boost, Is.EqualTo(0));
    }

    // 4
    [Test]
    public void T04_PositiveSteerTurnsRight()
    {
        double straight = Open(20, new CarInput { Throttle = 1 }, 1).X;
        Assert.That(Open(20, new CarInput { Throttle = 1, Steer = 1 }, 1).X - straight, Is.LessThan(-2));
        Assert.That(Open(20, new CarInput { Throttle = 1, Steer = -1 }, 1).X - straight, Is.GreaterThan(2));
    }

    // 5
    [TestCase(25, 66, 98)]
    [TestCase(40, 47, 67)]
    [TestCase(60, 35, 48)]
    public void T05_Drift(double v, double grip, double drift)
    {
        CarState g = Open(v, new CarInput { Throttle = 1, Steer = 1 }, 1.5);
        CarState d = Open(v, new CarInput { Throttle = 1, Steer = 1, Drift = true }, 1.5);
        Assert.That(-g.Yaw * 180 / Math.PI, Is.EqualTo(grip).Within(3));
        Assert.That(-d.Yaw * 180 / Math.PI, Is.EqualTo(drift).Within(3));
        Assert.That(d.Boost, Is.GreaterThan(0.2));
        Assert.That(g.Boost, Is.EqualTo(0));
        Assert.That(d.Vf, Is.LessThan(g.Vf));
    }

    private static CarState Fuzz(Track t, uint seed, out double worst)
    {
        var rng = new Rng(seed);
        CarState c = Handling.Create(t, (int)Math.Floor(rng.Next() * t.N));
        var input = new CarInput();
        worst = double.NegativeInfinity;
        for (int i = 0; i < 7200; i++)
        {
            if (i % 30 == 0) RandomInput(rng, ref input);
            Handling.Step(c, in input, t, Tuning.Dt, Cars.All[0].Params, Tuning.SlopeGravity);
            worst = Math.Max(worst, Math.Abs(c.D) - (t.Samples[c.I].W / 2 - Handling.WallMargin));
        }
        return c;
    }

    // 6
    [Test]
    public void T06_SixtyRandomMinutesStayFiniteAndInside()
    {
        for (uint s = 0; s < 60; s++)
        {
            CarState c = Fuzz(T(Tracks.All[s % 9].Id), s, out double worst);
            foreach (double v in new[] { c.X, c.Z, c.Yaw, c.Vf, c.Vr, c.Boost }) Assert.That(double.IsNaN(v) || double.IsInfinity(v), Is.False);
            Assert.That(worst, Is.LessThan(0.05));
        }
    }

    private static Race Run(string track, double difficulty = 50, uint seed = 1, int laps = 0, string car = "zenra", DamageLevel damage = DamageLevel.Off)
    {
        var race = new Race(new RaceOptions { Track = Tracks.ById(track), Difficulty = difficulty, Seed = seed, Laps = laps, PlayerCar = car, Damage = damage, Bot = true }, T(track));
        var idle = new CarInput();
        race.Start();
        for (double t = 0; t < 400 && race.Cars.Any(c => c.LapsDone < race.Laps); t += Tuning.Dt) race.Step(Tuning.Dt, in idle);
        return race;
    }
    private static string Key(Race r) => string.Join("|", r.Cars.Select(c => $"{c.Car.X:R},{c.Car.Z:R},{c.Car.Yaw:R},{c.Car.Vf:R},{c.Progress:R},{c.FinishTime:R},{c.BestLap:R}"));

    // 7
    [Test]
    public void T07_Deterministic()
    {
        string a = Key(Run("neon-city", seed: 9, laps: 1));
        Assert.That(Key(Run("neon-city", seed: 9, laps: 1)), Is.EqualTo(a));
        Assert.That(Key(Run("neon-city", seed: 10, laps: 1)), Is.Not.EqualTo(a));
    }

    // 8
    [TestCaseSource(nameof(TrackIds))]
    public void T08_Layout(string id)
    {
        Track t = T(id);
        Sample[] s = t.Samples;
        Assert.That(JsMath.Hypot(s[0].X - s[t.N - 1].X, s[0].Z - s[t.N - 1].Z), Is.LessThan(t.Ds * 1.1));
        Assert.That(1 / s.Max(q => Math.Abs(q.K)), Is.GreaterThan(30));
        Assert.That(s.Max(q => Math.Abs(q.Grade)), Is.LessThan(0.08));
        double nearest = double.PositiveInfinity;
        for (int i = 0; i < t.N; i += 2)
            for (int j = i + 1; j < t.N; j += 2)
                if (Math.Min(j - i, t.N - j + i) * t.Ds > 150) nearest = Math.Min(nearest, JsMath.Hypot(s[i].X - s[j].X, s[i].Z - s[j].Z));
        Assert.That(nearest, Is.GreaterThan(60));
    }

    // 9
    [TestCaseSource(nameof(TrackIds))]
    public void T09_SixCarRaces(string id)
    {
        double last = double.PositiveInfinity;
        foreach (double difficulty in new double[] { 0, 25, 50, 75, 100 })
        {
            Race race = Run(id, difficulty);
            foreach (RaceCar r in race.Cars)
            {
                Assert.That(r.LapsDone, Is.GreaterThanOrEqualTo(3));
                Assert.That(r.Resets, Is.EqualTo(0));
                Assert.That(r.NextCheckpoint - 1, Is.EqualTo((int)Math.Floor(r.Progress / race.CheckpointGap)));
            }
            Assert.That(race.Cars.Select(c => c.Position).OrderBy(p => p), Is.EqualTo(new[] { 1, 2, 3, 4, 5, 6 }));
            double mean = race.Cars.Skip(1).Average(c => c.BestLap);
            Assert.That(mean, Is.LessThan(last), "strength " + difficulty);
            last = mean;
        }
    }

    [TestCaseSource(nameof(Pairs))]
    public void T09b_EveryCarRacesCleanlyInTraffic(string track, string car)
    {
        Race race = Run(track, 50, 2, 0, car, DamageLevel.Realistic);
        Assert.That(race.Cars.All(c => c.LapsDone >= 3 && c.Resets == 0));
        Assert.That(race.Cars.Average(c => Math.Max(Math.Max(c.Damage.Front, c.Damage.Rear), Math.Max(c.Damage.Left, c.Damage.Right))), Is.LessThan(0.35));
    }

    // 10
    [Test]
    public void T10_ReversingOverTheLineGivesNothing()
    {
        var race = new Race(new RaceOptions { Track = Tracks.All[0], Mode = RaceMode.Trial }, T("neon-city"));
        RaceCar p = race.Player;
        void Go(CarInput i, Func<bool> until)
        {
            for (double t = 0; t < 40 && !until(); t += Tuning.Dt) race.Step(Tuning.Dt, in i);
            Assert.That(until());
        }
        Assert.That(p.Progress, Is.LessThan(0));
        race.Start();
        Go(new CarInput { Throttle = 0.5 }, () => p.Progress > 6);
        for (int k = 0; k < 3; k++)
        {
            Go(new CarInput { Brake = 1 }, () => p.Progress < -6);
            Go(new CarInput { Throttle = 0.5 }, () => p.Progress > 6);
        }
        Assert.That(p.LapsDone, Is.EqualTo(0));
        Assert.That(p.NextCheckpoint, Is.EqualTo(1));
    }

    [Test]
    public void WrongWayWarnsAndAStuckCarRecovers()
    {
        var race = new Race(new RaceOptions { Track = Tracks.All[0], Mode = RaceMode.Trial }, T("neon-city"));
        RaceCar p = race.Player;
        race.Start();
        var i = new CarInput { Brake = 1 };
        for (double t = 0; t < 6; t += Tuning.Dt) race.Step(Tuning.Dt, in i);
        Assert.That(p.WrongWay, Is.GreaterThan(1.5));
        p.Car.Vf = 0;
        p.Car.Yaw += Math.PI / 2;
        i = new CarInput { Throttle = 1 };
        for (double t = 0; t < 12 && p.Resets == 0; t += Tuning.Dt) race.Step(Tuning.Dt, in i);
        Assert.That(p.Resets, Is.EqualTo(1));
    }

    private static RaceCar Ram(DamageLevel level, double vf, double angle)
    {
        var race = new Race(new RaceOptions { Track = Tracks.All[2], Damage = level }, T("overdrive-oval"));
        race.ForceRacing();
        CarState c = race.Player.Car;
        c.X = c.Z = 0; c.Yaw = -angle; c.Vf = vf; c.I = 125;
        var idle = new CarInput();
        for (double t = 0; t < 0.8; t += Tuning.Dt) race.Step(Tuning.Dt, in idle);
        return race.Player;
    }

    [Test]
    public void DamageScalesWithTheHitAndTheSetting()
    {
        Assert.That(Ram(DamageLevel.Off, 60, 1).Damage.Front, Is.EqualTo(0));
        Assert.That(Ram(DamageLevel.Realistic, 60, 0.05).Damage, Is.EqualTo(default(Damage)));
        RaceCar light = Ram(DamageLevel.Light, 60, 1.2), full = Ram(DamageLevel.Realistic, 60, 1.2), side = Ram(DamageLevel.Realistic, 70, 0.35);
        Assert.That(light.Damage.Front, Is.GreaterThan(0.2));
        Assert.That(full.Damage.Front, Is.GreaterThan(light.Damage.Front * 1.5));
        Assert.That(full.Params.VTop, Is.LessThan(light.Params.VTop).And.GreaterThan(78 * 0.69));
        Assert.That(side.Damage.Right, Is.GreaterThan(0.1).And.GreaterThan(side.Damage.Left));
        Assert.That(side.Wear.Pull, Is.GreaterThan(0));
    }

    [Test]
    public void CarsNeverEndAStepInsideEachOther()
    {
        double worst = 0;
        var idle = new CarInput();
        foreach (CarDef def in Cars.All)
            for (int k = 0; k < 400; k++)
            {
                var race = new Race(new RaceOptions { Track = Tracks.All[2], Difficulty = 75, PlayerCar = def.Id, Bot = true }, T("overdrive-oval"));
                race.ForceRacing();
                CarState a = race.Cars[0].Car, b = race.Cars[1 + k % 5].Car;
                double ang = k * 2.399, d = 0.6 + k % 20 * 0.2;
                a.X = a.Z = a.Yaw = 0; a.Vf = 40; a.I = 125;
                b.X = Math.Cos(ang) * d; b.Z = Math.Sin(ang) * d; b.Yaw = (k % 9 - 4) * 0.35; b.Vf = 20; b.I = 125;
                race.Step(Tuning.Dt, in idle);
                worst = Math.Max(worst, Overlap(race.Cars[0], race.Cars[1 + k % 5]));
            }
        Assert.That(worst, Is.LessThan(0.02));
    }

    private static double[][] Outline(RaceCar r)
    {
        double w = r.Def.Size.HalfWidth, l = r.Def.Size.HalfLength, s = Math.Sin(r.Car.Yaw), c = Math.Cos(r.Car.Yaw);
        return new[] { (w, l), (-w, l), (-w, -l), (w, -l) }.Select(p => new[] { r.Car.X + s * p.Item2 + c * p.Item1, r.Car.Z + c * p.Item2 - s * p.Item1 }).ToArray();
    }

    /// <summary>How far two outlines cut into each other. Written separately from the game's own check.</summary>
    private static double Overlap(RaceCar a, RaceCar b)
    {
        double[][] A = Outline(a), B = Outline(b);
        double least = double.PositiveInfinity;
        foreach (double[][] q in new[] { A, B })
            for (int i = 0; i < 4; i++)
            {
                double[] u = q[i], v = q[(i + 1) % 4];
                double len = JsMath.Hypot(v[0] - u[0], v[1] - u[1]), nx = (v[1] - u[1]) / len, nz = (u[0] - v[0]) / len;
                double a0 = A.Min(p => p[0] * nx + p[1] * nz), a1 = A.Max(p => p[0] * nx + p[1] * nz);
                double b0 = B.Min(p => p[0] * nx + p[1] * nz), b1 = B.Max(p => p[0] * nx + p[1] * nz);
                least = Math.Min(least, Math.Min(a1 - b0, b1 - a0));
            }
        return Math.Max(0, least);
    }

    [Test]
    public void AStepAllocatesNothing()
    {
        var race = new Race(new RaceOptions { Track = Tracks.All[0], Damage = DamageLevel.Realistic, Bot = true, Laps = 50 }, T("neon-city"));
        var idle = new CarInput();
        race.Start();
        for (int i = 0; i < 2000; i++) race.Step(Tuning.Dt, in idle);
        Assert.That(() => { for (int i = 0; i < 2000; i++) race.Step(Tuning.Dt, in idle); }, Is.Not.AllocatingGCMemory());
    }

    [TestCaseSource(nameof(TrackIds))]
    public void NobodyCutsAcrossAPlayerWhoHoldsTheirLane(string id)
    {
        Track t = T(id);
        foreach (double difficulty in new double[] { 0, 50, 100 })
            foreach (double late in new[] { 0, 0.25 })
            {
                var race = new Race(new RaceOptions { Track = Tracks.ById(id), Difficulty = difficulty }, t);
                CarState c = race.Player.Car;
                CarParams p = race.Player.Params;
                var was = new double[6];
                var input = new CarInput();
                race.Start();
                for (int k = 1; k < 6; k++) was[k] = Math.Abs(race.Cars[k].Car.D - c.D);
                while (race.Time < 5)
                {
                    double look = 8 + c.Vf * 0.35;
                    Sample s = t.Samples[(c.I + JsMath.Round(look / t.Ds)) % t.N];
                    double e = Math.Atan2(s.X - s.Tz * Tuning.GridSide - c.X, s.Z + s.Tx * Tuning.GridSide - c.Z) - c.Yaw;
                    double yaw = Math.Min(c.Vf / p.MinRadius, p.LatAccel / Math.Max(c.Vf, 1));
                    input.Steer = JsMath.Clamp(-(2 * c.Vf * Math.Sin(e)) / look / Math.Max(0.05, yaw == 0 ? 1 : yaw), -1, 1);
                    input.Throttle = race.Time >= late ? 1 : 0;
                    race.Step(Tuning.Dt, in input);
                    for (int k = 1; k < 6; k++)
                    {
                        double gap = (race.Cars[k].Progress - race.Player.Progress) * t.Ds, side = Math.Abs(race.Cars[k].Car.D - c.D);
                        if (gap > -4.8 && gap < 9 && side < 2.1 && was[k] >= 2.1) Assert.Fail($"{id} at {difficulty}: {race.Cars[k].Name} cut in");
                        was[k] = side;
                    }
                }
            }
    }
}
