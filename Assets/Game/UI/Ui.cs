using System;
using System.Collections.Generic;
using Overdrive.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Overdrive.Game
{
    /// <summary>One menu screen. Items are the elements the focus can land on.</summary>
    public sealed class MenuScreen
    {
        public string Name; public VisualElement El = new VisualElement(); public Action Back; public string Confirm = "Select", BackText = "Back", Move = "Move"; public Action<DeviceKind> OnKind; public Action Tick;
    }

    /// <summary>What an item does. Adjust takes left and right for itself.</summary>
    public sealed class ItemData { public string Id; public Action Press; public Action<int> Adjust; public Action Focused; public bool Initial; }

    /// <summary>The page, its style and one visible focus that works the same for keys, controller and mouse.</summary>
    public sealed class Ui
    {
        public readonly VisualElement Root, HudLayer, ScreenLayer, Cover; public MenuScreen Current { get; private set; } public DeviceKind Kind; public Action<string> Sound = s => { };
        private readonly Dictionary<string, string> remembered = new Dictionary<string, string>(); private VisualElement focus; private Vector2 mouse;

        public Ui(GameObject host)
        {
            var doc = host.AddComponent<UIDocument>(); doc.panelSettings = Resources.Load<PanelSettings>("Ui/Panel"); Root = doc.rootVisualElement; Root.styleSheets.Add(Resources.Load<StyleSheet>("Ui/Overdrive")); Root.AddToClassList("root");
            Font f = null; string[] have = Font.GetOSInstalledFontNames(); foreach (string n in new[] { "Bahnschrift", "Segoe UI" }) if (Array.IndexOf(have, n) >= 0) { f = Font.CreateDynamicFontFromOSFont(n, 64); break; }
            if (f) Root.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromFont(f));
            HudLayer = Layer("hud"); ScreenLayer = Layer(null); Cover = Layer("loading"); HudLayer.pickingMode = PickingMode.Ignore; Cover.style.display = DisplayStyle.None; HudLayer.style.display = DisplayStyle.None; Root.RegisterCallback<PointerMoveEvent>(e => mouse = e.position, TrickleDown.TrickleDown);
            VisualElement Layer(string c) { var v = new VisualElement(); v.AddToClassList("layer"); if (c != null) v.AddToClassList(c); Root.Add(v); return v; }
        }

        // ---- building blocks
        public static VisualElement Box(string cls, params VisualElement[] kids) { var v = new VisualElement(); foreach (string c in cls.Split(' ')) if (c != "") v.AddToClassList(c); foreach (VisualElement k in kids) if (k != null) v.Add(k); return v; }
        public static Label Text(string t, string cls = "") { var l = new Label(t) { enableRichText = false, pickingMode = PickingMode.Ignore }; foreach (string c in cls.Split(' ')) if (c != "") l.AddToClassList(c); return l; }
        public VisualElement Item(string id, Action press, string cls, params VisualElement[] kids)
        {
            VisualElement v = Box("item " + cls, kids); if (cls.Contains("card")) v.RemoveFromClassList("item"); var d = new ItemData { Id = id, Press = press }; v.userData = d;
            v.RegisterCallback<PointerMoveEvent>(e => { if ((Vector2)e.position != mouse || focus != v) Focus(v); }); v.RegisterCallback<ClickEvent>(e => { Focus(v, true); Press(); }); return v;
        }
        public VisualElement Button(string id, string text, Action press, string cls = "") => Item(id, press, cls, Text(text));
        /// <summary>A setting: its name, an optional bar, and its value. Left and right change it; pressing it steps forward.</summary>
        public VisualElement Row(string id, string label, Func<string> text, Action<int> step, Func<float> level = null)
        {
            Label value = Text(text(), "value-text"); VisualElement fill = Box("fill"), bar = level == null ? null : Box("bar", fill); VisualElement v = null; void Paint() { value.text = text(); if (level != null) fill.style.width = Length.Percent(level() * 100); }
            void Step(int d) { step(d); Paint(); } v = Item(id, () => Step(1), "", Text(label), Box("value", bar, value)); ((ItemData)v.userData).Adjust = Step; Paint(); return v;
        }
        public static Label Key(string text, bool pad = false) => Text(text, pad ? "key pad" : "key");

        // ---- screens
        public void Show(MenuScreen s, bool remember = true)
        {
            if (Current != null && focus != null) remembered[Current.Name] = ((ItemData)focus.userData).Id; Current = s; focus = null; ScreenLayer.Clear(); s.El.AddToClassList("layer"); s.El.AddToClassList("screen"); ScreenLayer.Add(s.El); Hints();
            List<VisualElement> all = Items(); VisualElement first = null; if (remember && remembered.TryGetValue(s.Name, out string id)) first = all.Find(v => ((ItemData)v.userData).Id == id); first ??= all.Find(v => ((ItemData)v.userData).Initial) ?? (all.Count > 0 ? all[0] : null); Focus(first, true);
        }
        public void Clear() { if (Current != null && focus != null) remembered[Current.Name] = ((ItemData)focus.userData).Id; Current = null; focus = null; ScreenLayer.Clear(); }
        public void SetKind(DeviceKind k) { Kind = k; if (Current == null) return; Hints(); Current.OnKind?.Invoke(k); }
        private void Hints()
        {
            Current.El.Q("hints")?.RemoveFromHierarchy(); VisualElement h = Box("hints"); h.name = "hints"; bool pad = Kind != DeviceKind.Keyboard;
            void Add(string key, string t) { if (!string.IsNullOrEmpty(t)) h.Add(Box("hint", Key(key, pad), Text(t))); }
            Add(pad ? "D-pad" : "Arrows", Current.Move); Add(pad ? InputHub.PadName(PadPart.South, Kind) : "Enter", Current.Confirm); if (Current.Back != null) Add(pad ? InputHub.PadName(PadPart.East, Kind) : "Esc", Current.BackText); Current.El.Add(h);
        }

        // ---- focus
        public List<VisualElement> Items() { var l = new List<VisualElement>(); Current?.El.Query<VisualElement>().Where(v => v.userData is ItemData).ToList(l); return l; }
        public string FocusId => (focus?.userData as ItemData)?.Id;
        public void Focus(VisualElement v, bool quiet = false)
        {
            if (v == null || v == focus) return; focus?.RemoveFromClassList("focused"); focus = v; v.AddToClassList("focused"); v.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(v); ((ItemData)v.userData).Focused?.Invoke(); if (!quiet) Sound("move");
        }
        private void Press() { var d = (ItemData)focus?.userData; if (d?.Press == null) return; Sound("confirm"); d.Press(); }
        /// <summary>One screen change per call, so a burst of presses cannot skip a screen.</summary>
        public void Handle(Queue<MenuAction> q)
        {
            while (q.Count > 0)
            {
                MenuAction a = q.Dequeue(); MenuScreen s = Current; if (s == null) { q.Clear(); return; }
                if (a == MenuAction.Back) { if (s.Back != null) { Sound("back"); s.Back(); } } else if (a == MenuAction.Confirm) Press(); else Move(a); if (Current != s) { q.Clear(); return; }
            }
        }
        private void Move(MenuAction a)
        {
            if (focus == null) return; var d = (ItemData)focus.userData; bool side = a == MenuAction.Left || a == MenuAction.Right; int sign = a == MenuAction.Right || a == MenuAction.Down ? 1 : -1; if (side && d.Adjust != null) { d.Adjust(sign); Sound("move"); return; }
            Rect f = focus.worldBound; VisualElement best = null, far = null; float score = float.MaxValue, farScore = float.MinValue;
            foreach (VisualElement v in Items())
            {
                if (v == focus) continue; Rect r = v.worldBound; if (r.width < 1) continue; Vector2 c = r.center - f.center; float along = (side ? c.x : c.y) * sign, across = Mathf.Abs(side ? c.y : c.x), gap = side ? Mathf.Max(0, Mathf.Max(r.yMin, f.yMin) - Mathf.Min(r.yMax, f.yMax)) : Mathf.Max(0, Mathf.Max(r.xMin, f.xMin) - Mathf.Min(r.xMax, f.xMax));
                if (along > 4) { float s = along + gap * 4 + across * 0.05f; if (s < score && !(side && gap > 0)) { score = s; best = v; } } else if (gap <= 0 && -along > farScore) { farScore = -along; far = v; }
            }
            Focus(best ?? far);
        }
    }

    /// <summary>A track from above, north up, drawn as a line. Also the race map with everybody on it.</summary>
    public sealed class TrackMap : VisualElement
    {
        private Track track; private Race race; private bool turning; private Rect world; private const float Reach = 125; private readonly float line;
        public TrackMap(Track t, float line = 3) { this.line = line; pickingMode = PickingMode.Ignore; generateVisualContent += Draw; Use(t); }
        public void Use(Track t, Race r = null) { track = t; race = r; if (t == null) return; float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f; foreach (Sample s in t.Samples) { x0 = Mathf.Min(x0, -(float)s.X); x1 = Mathf.Max(x1, -(float)s.X); y0 = Mathf.Min(y0, -(float)s.Z); y1 = Mathf.Max(y1, -(float)s.Z); } world = Rect.MinMaxRect(x0 - 34, y0 - 34, x1 + 34, y1 + 34); MarkDirtyRepaint(); }
        public void Turning(bool on) { turning = on; }
        private void Draw(MeshGenerationContext c)
        {
            if (track == null) return; Painter2D p = c.painter2D; Rect r = contentRect; float k; Vector2 o, mid = r.center; float cos = 1, sin = 0;
            if (turning && race != null) { k = r.width / (Reach * 2); o = new Vector2(-(float)race.Player.Car.X, -(float)race.Player.Car.Z); float a = (float)race.Player.Car.Yaw; cos = Mathf.Cos(a); sin = Mathf.Sin(a); mid = new Vector2(r.center.x, r.yMin + r.height * 0.675f); }
            else { k = Mathf.Min(r.width / world.width, r.height / world.height); o = world.center; }
            Vector2 At(double x, double z) { var d = new Vector2(-(float)x, -(float)z) - o; return mid + new Vector2(d.x * cos - d.y * sin, d.x * sin + d.y * cos) * k; }
            void Path(float w, Color col) { p.lineWidth = w; p.strokeColor = col; p.lineJoin = LineJoin.Round; p.BeginPath(); for (int i = 0; i < track.N; i += 4) { Vector2 v = At(track.Samples[i].X, track.Samples[i].Z); if (i == 0) p.MoveTo(v); else p.LineTo(v); } p.ClosePath(); p.Stroke(); }
            float l = turning ? line * 3 : line; Path(l + 4, new Color(0, 0, 0, 0.6f)); Path(l, new Color(0.93f, 0.93f, 0.92f, 0.95f));
            Sample s = track.Samples[0]; Vector2 n = At(s.X - s.Tz * 34, s.Z + s.Tx * 34), m = At(s.X + s.Tz * 34, s.Z - s.Tx * 34); p.lineWidth = Mathf.Max(2, l * 0.8f); p.strokeColor = new Color(0.89f, 0.29f, 0.13f); p.BeginPath(); p.MoveTo(n); p.LineTo(m); p.Stroke(); if (race == null) return;
            for (int i = race.Cars.Length - 1; i >= 0; i--) { RaceCar q = race.Cars[i]; Vector2 v = At(q.Car.X, q.Car.Z); if (turning && !r.Contains(v)) continue; float rad = q.IsPlayer ? 8.5f : 6; void Dot(float w, Color col) { p.fillColor = col; p.BeginPath(); p.Arc(v, w, 0, 360); p.Fill(); } Dot(rad + 2, new Color(0, 0, 0, 0.8f)); Dot(rad, q.IsPlayer ? new Color(0.93f, 0.33f, 0.14f) : new Color(0.72f, 0.75f, 0.78f)); }
        }
    }
}
