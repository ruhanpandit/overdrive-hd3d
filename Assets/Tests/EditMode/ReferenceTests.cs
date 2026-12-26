using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using NUnit.Framework;
using Overdrive.Sim;

/// <summary>Replays tools/reference/reference.txt, exported from the TypeScript simulation, and compares every number.</summary>
public class ReferenceTests
{
    private static List<string[]> rows;

    private static List<string[]> Rows
    {
        get
        {
            if (rows != null) return rows;
            rows = new List<string[]>();
            foreach (string l in File.ReadAllLines("tools/reference/reference.txt")) rows.Add(l.Split(' '));
            return rows;
        }
    }
    private static double D(string s) => double.Parse(s, CultureInfo.InvariantCulture);
    private static int Find(string kind, string id)
    {
        int i = Rows.FindIndex(r => r[0] == kind && r[1] == id);
        Assert.That(i, Is.GreaterThanOrEqualTo(0), kind + " " + id);
        return i;
    }
    public static IEnumerable<string> TrackIds { get { foreach (TrackDef t in Tracks.All) yield return t.Id; } }

    private static double Compare(CarState c, string[] r, int at)
    {
        double[] mine = { c.X, c.Z, c.Yaw, c.Vf, c.Vr, c.YawRate, c.Grip, c.Boost, c.I, c.D, c.Hits };
        double worst = 0;
        for (int k = 0; k < mine.Length; k++) worst = Math.Max(worst, Math.Abs(mine[k] - D(r[at + k])));
        return worst;
    }

    [TestCaseSource(nameof(TrackIds))]
    public void TrackAndBotLapsMatch(string id)
    {
        var t = new Track(Tracks.ById(id).Points);
        int row = Find("track", id);
        Assert.That(t.N, Is.EqualTo(int.Parse(Rows[row][2])));
        Assert.That(t.Length, Is.EqualTo(D(Rows[row][3])).Within(1e-9));
        double worstTrack = 0, worstLine = 0, worstCar = 0;
        for (row++; Rows[row][0] == "sample"; row++)
        {
            Sample s = t.Samples[int.Parse(Rows[row][1])];
            double[] mine = { s.X, s.Z, s.Y, s.W, s.Tx, s.Tz, s.Grade, s.K };
            for (int k = 0; k < mine.Length; k++) worstTrack = Math.Max(worstTrack, Math.Abs(mine[k] - D(Rows[row][2 + k])));
        }
        double[] line = t.RacingLine();
        for (; Rows[row][0] == "line"; row++) worstLine = Math.Max(worstLine, Math.Abs(line[int.Parse(Rows[row][1])] - D(Rows[row][2])));

        for (; row < Rows.Count && Rows[row][0] == "bot";)
        {
            CarDef def = Cars.ById(Rows[row++][1]);
            var bot = new BotRun(t, def.Params);
            while (row < Rows.Count && (Rows[row][0] == "lap" || Rows[row][0] == "car"))
            {
                string[] r = Rows[row++];
                if (r[0] == "car")
                {
                    while (bot.Steps < int.Parse(r[1])) bot.Step();
                    worstCar = Math.Max(worstCar, Compare(bot.Car, r, 2));
                }
                else
                {
                    int want = bot.Checked++;
                    while (bot.Laps.Count <= want) bot.Step();
                    Assert.That(bot.Laps[want], Is.EqualTo(D(r[1])).Within(1e-6), def.Name + " lap");
                }
            }
        }
        TestContext.WriteLine($"{id}: worst difference, track {worstTrack:E1}, racing line {worstLine:E1}, car {worstCar:E1}");
        Assert.That(worstTrack, Is.LessThan(1e-9));
        Assert.That(worstLine, Is.LessThan(1e-6));
        Assert.That(worstCar, Is.LessThan(1e-4));
    }

    [TestCaseSource(nameof(TrackIds))]
    public void RandomDrivingMatches(string id)
    {
        int row = Find("fuzz", id);
        uint seed = uint.Parse(Rows[row++][2]);
        var t = new Track(Tracks.ById(id).Points);
        var rng = new Rng(seed);
        CarState c = Handling.Create(t, (int)Math.Floor(rng.Next() * t.N));
        var input = new CarInput();
        double worst = 0;
        for (int i = 0; i < 7200; i++)
        {
            if (i % 30 == 0) SimTests.RandomInput(rng, ref input);
            Handling.Step(c, in input, t, Tuning.Dt, Cars.All[seed % 4].Params, Tuning.SlopeGravity);
            if ((i + 1) % 600 == 0) worst = Math.Max(worst, Compare(c, Rows[row++], 2));
        }
        TestContext.WriteLine($"{id}: worst difference over a minute {worst:E1}");
        Assert.That(worst, Is.LessThan(1e-3));
    }

    [TestCaseSource(nameof(TrackIds))]
    public void SixCarRaceMatches(string id)
    {
        int row = Find("race", id);
        string[] h = Rows[row++];
        var race = new Race(new RaceOptions
        {
            Track = Tracks.ById(id), PlayerCar = h[2], Difficulty = D(h[3]), Seed = uint.Parse(h[4]),
            Damage = (DamageLevel)Enum.Parse(typeof(DamageLevel), h[5], true), Bot = true,
        });
        race.Start();
        int step = 0, firstDrift = 0;
        double worst = 0;
        var idle = new CarInput();
        for (; Rows[row][0] == "rc"; row++)
        {
            string[] r = Rows[row];
            while (step < int.Parse(r[1])) { race.Step(Tuning.Dt, in idle); step++; }
            RaceCar c = race.Cars[int.Parse(r[2])];
            double d = Math.Max(Math.Abs(c.Car.X - D(r[3])), Math.Abs(c.Car.Z - D(r[4])));
            if (d > 1e-3 && firstDrift == 0) firstDrift = step;
            worst = Math.Max(worst, d);
        }
        double worstLap = 0;
        for (; row < Rows.Count && Rows[row][0] == "end"; row++)
        {
            string[] r = Rows[row];
            while (step < int.Parse(r[2])) { race.Step(Tuning.Dt, in idle); step++; }
            RaceCar c = race.Cars[int.Parse(r[1])];
            Assert.That(c.LapsDone, Is.EqualTo(int.Parse(r[5])));
            worstLap = Math.Max(worstLap, Math.Abs(c.BestLap - D(r[3])));
            Assert.That(c.Damage.Front, Is.EqualTo(D(r[6])).Within(1e-3));
        }
        TestContext.WriteLine($"{id}: worst position difference {worst:E1} m, best lap {worstLap:E1} s, first over 1 mm at step {firstDrift}");
        Assert.That(worst, Is.LessThan(0.01));
        Assert.That(worstLap, Is.LessThan(0.001));
    }
}

/// <summary>The reference bot driving laps alone.</summary>
public sealed class BotRun
{
    public readonly CarState Car;
    public readonly List<double> Laps = new List<double>();
    public int Steps, Checked;
    private readonly Track track;
    private readonly CarParams p;
    private readonly double[] profile;
    private CarInput input;
    private double progress, last, time;

    public BotRun(Track t, CarParams p)
    {
        track = t;
        this.p = p;
        Car = Handling.Create(t);
        profile = Ai.SpeedProfile(t, p.LatAccel * 0.85, 20, p.VTop);
    }

    public void Step()
    {
        int before = Car.I;
        Ai.ReferenceBot(Car, track, profile, ref input, p);
        Handling.Step(Car, in input, track, Tuning.Dt, p);
        time += Tuning.Dt;
        Steps++;
        double d = Car.I - before;
        if (d > track.N / 2.0) d -= track.N;
        if (d < -track.N / 2.0) d += track.N;
        progress += d;
        if (progress >= track.N * (Laps.Count + 1)) { Laps.Add(time - last); last = time; }
        if (Steps > 400 * 120) Assert.Fail("The bot never finished");
    }

    public static BotRun Run(Track t, CarParams p, int laps)
    {
        var b = new BotRun(t, p);
        while (b.Laps.Count < laps) b.Step();
        return b;
    }
}
