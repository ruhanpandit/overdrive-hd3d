using System;
using Overdrive.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Overdrive.Game
{
    /// <summary>The race display. Text is only touched when it changes.</summary>
    public sealed class Hud
    {
        private readonly VisualElement root, posBox, revs, revFill, boost, boostFill, wreckBox; private readonly Label pos, of, lap, lapOf, time, best, speed, unit, gear, count, message, wrong; private readonly TrackMap map; private readonly int[] zone = { -1, -1, -1, -1 };
        private float countLeft, messageLeft, countAge; private int shownSpeed = -1, shownGear = -1, shownPos = -1, shownLap = -1; private double shownBest = -1; private Settings settings; private readonly char[] clock = new char[12];

        public Hud(VisualElement layer)
        {
            root = layer; var shade = new VisualElement(); shade.AddToClassList("layer"); shade.generateVisualContent += Shade; root.Add(shade); pos = Ui.Text("", "big"); of = Ui.Text("", "of"); lap = Ui.Text("", "big"); lapOf = Ui.Text("", "of"); time = Ui.Text("0:00.000", "time num"); best = Ui.Text("", "time2 num"); speed = Ui.Text("0", "speed"); unit = Ui.Text("km/h", "of"); gear = Ui.Text("1", "gear"); revFill = Ui.Box("fill"); revs = Ui.Box("revs", revFill); boostFill = Ui.Box("fill"); boost = Ui.Box("boost", boostFill); map = new TrackMap(null, 4); map.AddToClassList("map"); wreckBox = Ui.Box("wreck"); wreckBox.generateVisualContent += DrawWreck; count = Ui.Text("", "count"); message = Ui.Text("", "message"); wrong = Ui.Text("Wrong way", "wrong");
            posBox = Ui.Box("box", Ui.Text("Position", "small"), Ui.Box("pair", pos, of)); root.Add(Ui.Box("tl", posBox, Ui.Box("box", Ui.Text("Lap", "small"), Ui.Box("pair", lap, lapOf)))); root.Add(Ui.Box("tr0", Ui.Text("Lap time", "small"), time, Ui.Text("Best", "small"), best)); root.Add(map); root.Add(wreckBox);
            root.Add(Ui.Box("br", Ui.Box("pair", gear, speed, unit), revs, boost, Ui.Text("Boost", "small"))); root.Add(count); root.Add(message); root.Add(wrong); foreach (VisualElement v in root.Query<VisualElement>().Build()) v.pickingMode = PickingMode.Ignore;
        }
        public bool Visible { get => root.style.display != DisplayStyle.None; set => root.style.display = value ? DisplayStyle.Flex : DisplayStyle.None; }

        public void Begin(Race r, Settings s)
        {
            settings = s; map.Use(r.Track, r); posBox.style.display = r.Mode == RaceMode.Trial ? DisplayStyle.None : DisplayStyle.Flex; shownSpeed = shownGear = shownPos = shownLap = -1; shownBest = -1; Array.Fill(zone, -1); countLeft = messageLeft = 0; count.style.opacity = 0; message.RemoveFromClassList("show"); wrong.style.display = DisplayStyle.None; of.text = "/ " + r.Cars.Length; lapOf.text = r.Laps < 1000 ? "/ " + r.Laps : ""; Visible = true; gear.style.display = r.Player.Def.Electric ? DisplayStyle.None : DisplayStyle.Flex; Tick(r, 0, s, 0, 1, 0.2f);
        }
        public void Say(string text, bool good, float seconds) { message.text = text; message.EnableInClassList("good", good); message.AddToClassList("show"); messageLeft = seconds; }
        public void Count(string text) { count.text = text; countLeft = 0.95f; countAge = 0; }

        public void Tick(Race r, double bestLap, Settings s, float dt, int g, float rpm)
        {
            RaceCar p = r.Player; if (p.Position != shownPos) { shownPos = p.Position; pos.text = Format.Ordinal(p.Position); } int l = Math.Min(p.LapsDone + 1, r.Laps); if (l != shownLap) { shownLap = l; lap.text = l.ToString(); } if (bestLap != shownBest) { shownBest = bestLap; best.text = Format.Time(bestLap); }
            time.text = p.NextCheckpoint > 0 && r.Phase == RacePhase.Racing ? Format.Time(Math.Max(0.001, r.Time - p.LapStart)) : r.Phase == RacePhase.Finished ? Format.Time(p.LastLap) : "0:00.000";
            int v = (int)Math.Round(Format.ShownSpeed(JsMath.Hypot(p.Car.Vf, p.Car.Vr)) * (s.mph ? 2.23694 : 3.6)); if (v != shownSpeed) { shownSpeed = v; speed.text = v.ToString(); unit.text = s.mph ? "mph" : "km/h"; }
            int gg = p.Car.Vf < -0.5 ? 0 : g; if (gg != shownGear) { shownGear = gg; gear.text = gg == 0 ? "R" : gg.ToString(); } revFill.style.width = Length.Percent(Mathf.Clamp01(rpm) * 100); revs.EnableInClassList("red", rpm > 0.94f && !p.Def.Electric); boostFill.style.width = Length.Percent((float)p.Car.Boost * 100); boost.EnableInClassList("on", p.Car.Boosting);
            wrong.style.display = p.WrongWay >= 1.5 && r.Phase == RacePhase.Racing ? DisplayStyle.Flex : DisplayStyle.None; map.Turning(s.turningMap); map.EnableInClassList("turns", s.turningMap); map.MarkDirtyRepaint();
            wreckBox.style.display = r.DamageLevel == DamageLevel.Off ? DisplayStyle.None : DisplayStyle.Flex; Zone(0, p.Damage.Front); Zone(1, p.Damage.Rear); Zone(2, p.Damage.Left); Zone(3, p.Damage.Right);
            if (countLeft > 0) { countLeft -= dt; countAge += dt; count.style.opacity = Mathf.Clamp01(countLeft * 4); float k = 1 + 0.35f * Mathf.Exp(-countAge * 14); count.style.scale = new Scale(new Vector2(k, k)); } if (messageLeft > 0 && (messageLeft -= dt) <= 0) message.RemoveFromClassList("show");
        }
        /// <summary>A soft darkening behind the four corners, so white figures read against a bright sky or snow.</summary>
        private static void Shade(MeshGenerationContext c)
        {
            Rect r = c.visualElement.contentRect; if (r.width < 1) return; const int N = 14; void Corner(Vector2 at, Vector2 size, float a)
            {
                MeshWriteData m = c.Allocate(N * N, (N - 1) * (N - 1) * 6); for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float u = x / (N - 1f), v = y / (N - 1f), k = Mathf.Clamp01(1 - Mathf.Sqrt(u * u + v * v)); m.SetNextVertex(new Vertex { position = new Vector3(at.x + size.x * u, at.y + size.y * v, Vertex.nearZ), tint = new Color(0.02f, 0.025f, 0.03f, a * k * k * (3 - 2 * k)) }); }
                bool flip = size.x * size.y < 0; for (int y = 0; y < N - 1; y++) for (int x = 0; x < N - 1; x++) { ushort i0 = (ushort)(y * N + x), i1 = (ushort)(i0 + 1), i2 = (ushort)(i0 + N), i3 = (ushort)(i2 + 1); if (flip) { m.SetNextIndex(i0); m.SetNextIndex(i2); m.SetNextIndex(i1); m.SetNextIndex(i1); m.SetNextIndex(i2); m.SetNextIndex(i3); } else { m.SetNextIndex(i0); m.SetNextIndex(i1); m.SetNextIndex(i2); m.SetNextIndex(i1); m.SetNextIndex(i3); m.SetNextIndex(i2); } }
            }
            Corner(Vector2.zero, new Vector2(r.width * 0.34f, r.height * 0.34f), 0.78f); Corner(new Vector2(r.width, 0), new Vector2(-r.width * 0.3f, r.height * 0.36f), 0.78f); Corner(new Vector2(r.width, r.height), new Vector2(-r.width * 0.42f, -r.height * 0.42f), 0.5f); Corner(new Vector2(0, r.height), new Vector2(r.width * 0.36f, -r.height * 0.46f), 0.42f);
        }
        private void Zone(int i, double d) { int v = JsMath.Round(d * 10); if (v == zone[i]) return; zone[i] = v; wreckBox.MarkDirtyRepaint(); }
        private void DrawWreck(MeshGenerationContext c)
        {
            Painter2D p = c.painter2D; float k = c.visualElement.contentRect.width / 44; void Shape(int z, params float[] v) { p.fillColor = z < 0 ? new Color(0.08f, 0.09f, 0.1f, 0.7f) : zone[z] <= 0 ? new Color(0.85f, 0.86f, 0.87f, 0.75f) : Color.HSVToRGB((46 - zone[z] * 4.6f) / 360, 0.85f, 0.95f); p.BeginPath(); p.MoveTo(new Vector2(v[0], v[1]) * k); for (int i = 2; i < v.Length; i += 2) p.LineTo(new Vector2(v[i], v[i + 1]) * k); p.ClosePath(); p.Fill(); }
            Shape(0, 10, 22, 12, 10, 17, 5, 27, 5, 32, 10, 34, 22); Shape(2, 5, 26, 12, 26, 12, 58, 5, 58); Shape(-1, 15, 26, 29, 26, 29, 58, 15, 58); Shape(3, 32, 26, 39, 26, 39, 58, 32, 58); Shape(1, 10, 62, 34, 62, 32, 77, 12, 77);
        }
    }
}
