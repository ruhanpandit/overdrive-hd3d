using System;
using System.Collections.Generic;
using System.Linq;
using Overdrive.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Overdrive.Game
{
    /// <summary>Every menu, built in code. The app decides what happens; this only asks.</summary>
    public sealed class Menus
    {
        private readonly App app; private Ui Ui => app.Ui; private Settings S => app.Store.Data.settings; private SaveData Data => app.Store.Data; private readonly Dictionary<string, Track> tracks = new Dictionary<string, Track>();
        private const float Listen = 6; private Action stop = () => { }; private float listening;
        public Menus(App a) { app = a; }
        public Track TrackOf(TrackDef d) { if (!tracks.TryGetValue(d.Id, out Track t)) tracks[d.Id] = t = new Track(d.Points); return t; }
        private static Label T(string t, string c = "") => Game.Ui.Text(t, c); private static VisualElement B(string c, params VisualElement[] k) => Game.Ui.Box(c, k);
        private VisualElement Initial(VisualElement v) { ((ItemData)v.userData).Initial = true; return v; }

        // ------------------------------------------------ start
        public void Start(string notice = null)
        {
            var s = new MenuScreen { Name = "start" }; s.El.Add(B("panel left", T("Overdrive", "brand"), notice == null ? null : T(notice, "notice"), B("list", Ui.Button("play", "Play", () => Tracks(RaceMode.Race), "big"), Ui.Button("trial", "Time Trial", () => Tracks(RaceMode.Trial), "big"), Ui.Button("settings", "Settings", () => SettingsScreen(() => Start()), "big"), Ui.Button("quit", "Quit", app.Exit, "big")), T("M.O.N.C.H. Studios", "credit"))); Ui.Show(s);
        }

        // ------------------------------------------------ track
        public void Tracks(RaceMode mode)
        {
            app.Mode = mode; var s = new MenuScreen { Name = "tracks", Confirm = "Choose", Back = () => Start() }; var blurb = T("", "blurb"); var grid = B("grid");
            foreach (TrackDef d in Sim.Tracks.All)
            {
                TrackDef t = d; if (!app.HasTrack(t.Id)) continue; Track map = TrackOf(t); TrackRecord rec = app.Store.Record(t.Id); var outline = new TrackMap(map, 2.2f); outline.AddToClassList("outline");
                VisualElement card = Ui.Item("track-" + t.Id, () => { Data.track = t.Id; app.Store.Save(); Cars(); }, "card", outline, B("foot", B("", T(t.Name, "name"), T($"{map.Length / 1000:F1} km", "meta")), B("", T("Best lap", "meta"), T(rec == null ? "None yet" : Format.Time(rec.lap), "meta"))));
                var pic = Resources.Load<Texture2D>("Thumbs/" + t.Id); if (pic) card.style.backgroundImage = new StyleBackground(pic); ((ItemData)card.userData).Focused = () => blurb.text = t.Blurb; if (t.Id == Data.track) Initial(card); grid.Add(card);
            }
            VisualElement p = B("panel wide left", T("Select track", "h1"), T(mode == RaceMode.Race ? "Three laps against five rivals." : "Solo, endless laps. Chase your best.", "sub"), grid, blurb);
            if (mode == RaceMode.Race) p.Add(B("", Strength(), Damage(), Units())); s.El.Add(p); Ui.Show(s);
        }
        private VisualElement Strength() => Ui.Row("strength", "Rival strength", () => Data.strength.ToString(), d => { Data.strength = Mathf.Clamp(Mathf.RoundToInt(Data.strength / 5f + d) * 5, 0, 100); app.Store.Save(); }, () => Data.strength / 100f);
        private VisualElement Damage() => Ui.Row("damage", "Damage", () => S.Damage.ToString(), d => { S.damage = (S.damage + d + 3) % 3; Changed(); });
        private VisualElement Units() => Ui.Row("units", "Speed units", () => S.mph ? "mph" : "km/h", d => { S.mph = !S.mph; Changed(); });
        private void Changed() { app.Store.Save(); app.SettingsChanged(); }

        // ------------------------------------------------ car
        public void Cars()
        {
            var s = new MenuScreen { Name = "cars", Confirm = app.Mode == RaceMode.Race ? "Race" : "Drive", Move = "Change car", Back = () => { Tracks(app.Mode); } }; int at = Mathf.Max(0, Array.FindIndex(Sim.Cars.All, c => c.Id == Data.car)); Label name = T("", "h1"), blurb = T("", "blurb"), count = T("", "small"); var stats = B(""); VisualElement[] fill = new VisualElement[4]; string[] labels = { "Speed", "Acceleration", "Grip", "Drift" }; for (int i = 0; i < 4; i++) { fill[i] = B("fill"); stats.Add(B("stat", T(labels[i]), B("bar", fill[i]))); }
            void Paint() { CarDef c = Sim.Cars.All[at]; Data.car = c.Id; name.text = c.Name; blurb.text = c.Blurb; count.text = $"{at + 1} of {Sim.Cars.All.Length}"; double[] v = { c.StatSpeed, c.StatAcceleration, c.StatGrip, c.StatDrift }; for (int i = 0; i < 4; i++) fill[i].style.width = Length.Percent((float)v[i] * 100); app.ShowCar(c.Id); }
            void Turn(int d) { at = (at + d + Sim.Cars.All.Length) % Sim.Cars.All.Length; Paint(); }
            VisualElement go = Ui.Button("go", app.Mode == RaceMode.Race ? "Race" : "Drive", () => { app.Store.Save(); app.Launch(); }, "big"); ((ItemData)go.userData).Adjust = Turn; Initial(go);
            VisualElement l = Ui.Button("prev", "Previous car", () => Turn(-1)), r = Ui.Button("next", "Next car", () => Turn(1));
            s.El.Add(B("panel left", T(Sim.Tracks.ById(Data.track).Name, "small"), name, count, blurb, stats, B("list", go, l, r))); Paint(); Ui.Show(s, false);
        }

        // ------------------------------------------------ pause and results
        public void Pause(string notice)
        {
            var s = new MenuScreen { Name = "pause", Back = app.Resume, BackText = "Resume" }; s.El.Add(B("dim")); s.El.Add(B("panel left", T("Paused", "h1"), T(notice ?? "", "notice"), B("list", Ui.Button("resume", "Resume", app.Resume), Ui.Button("restart", "Restart", app.Restart), Ui.Button("photo", "Photo mode", app.OpenPhoto), Ui.Button("settings", "Settings", () => SettingsScreen(() => Pause(notice))), Ui.Button("quit", "Quit to menu", app.Leave)))); Ui.Show(s, notice == null);
        }
        public void Results(RaceRunner run)
        {
            Race r = run.Race; RaceCar p = r.Player; var s = new MenuScreen { Name = "results", Back = app.Leave, BackText = "Menu" }; s.El.Add(B("dim")); VisualElement table = null;
            if (r.Mode == RaceMode.Race)
            {
                table = B("table", B("tr", T("", "c0"), T("Driver", "c1 th"), T("Car", "c2 th"), T("Time", "c3 th"))); double win = r.Order[0].FinishTime;
                for (int i = 0; i < r.Order.Length; i++) { RaceCar c = r.Order[i]; VisualElement row = B(c.IsPlayer ? "tr me" : "tr", T((i + 1).ToString(), "c0"), T(c.Name, "c1"), T(c.Def.Name, "c2"), T(!(c.FinishTime > 0) ? "-" : i == 0 ? Format.Time(c.FinishTime) : "+" + (c.FinishTime - win).ToString("F3"), "c3")); table.Add(row); }
            }
            VisualElement panel = B("panel left", T(r.Mode == RaceMode.Race ? Format.Ordinal(p.Position) + " place" : "Time trial", "h1"), T(r.Def.Name, "sub"), B("figures", B("figure", T("Total time", "small"), T(Format.Time(p.FinishTime), "v")), B("figure", T("Best lap", "small"), T(Format.Time(p.BestLap), "v"))), run.Record ? T("New record", "notice") : null, table, B("list", Initial(Ui.Button("again", "Race again", app.Restart)), Ui.Button("track", "Change track", () => app.Leave(() => Tracks(app.Mode))), Ui.Button("menu", "Menu", app.Leave))); panel.style.width = 880; s.El.Add(panel); Ui.Show(s, false);
        }

        // ------------------------------------------------ settings
        private static string OnOff(bool b) => b ? "On" : "Off";
        public void SettingsScreen(Action leave)
        {
            var s = new MenuScreen { Name = "settings", Move = "Move and adjust", Confirm = "Change", Back = leave }; if (app.Runner) s.El.Add(B("dim"));
            VisualElement Volume(string id, string label, Func<float> get, Action<float> set) => Ui.Row(id, label, () => Mathf.RoundToInt(get() * 100).ToString(), d => { set(Mathf.Clamp01(Mathf.Round(get() * 10 + d) / 10)); Changed(); }, get);
            VisualElement Toggle(string id, string label, Func<bool> get, Action<bool> set) => Ui.Row(id, label, () => OnOff(get()), d => { set(!get()); Changed(); }); string[] dlss = { "Off", "Quality", "Balanced", "Performance" };
            var list = new ScrollView(); list.style.flexGrow = 1; list.style.marginBottom = 40; list.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            foreach (VisualElement v in new[] {
                Volume("master", "Master volume", () => S.master, v => S.master = v), Volume("music", "Music", () => S.music, v => S.music = v), Volume("effects", "Effects", () => S.effects, v => S.effects = v), Toggle("fullscreen", "Full screen", () => S.fullscreen, v => S.fullscreen = v),
                Ui.Row("quality", "Quality", () => S.Quality.ToString(), d => { S.quality = (S.quality + d + 4) % 4; Changed(); }), App.HasUpscaler ? Ui.Row("dlss", "DLSS", () => dlss[S.dlss], d => { S.dlss = (S.dlss + d + 4) % 4; Changed(); }) : null, Toggle("vsync", "Vertical sync", () => S.vsync, v => S.vsync = v), Toggle("blur", "Motion blur", () => S.motionBlur, v => S.motionBlur = v),
                Units(), Ui.Row("minimap", "Mini-map", () => S.turningMap ? "Turns with you" : "Whole track", d => { S.turningMap = !S.turningMap; Changed(); }), Damage(), Toggle("shake", "Camera shake", () => S.shake, v => S.shake = v), Toggle("vibration", "Controller vibration", () => S.vibration, v => S.vibration = v),
                Ui.Button("controls", "Controls and key bindings", () => Controls(() => SettingsScreen(leave))), Ui.Button("back", "Back", leave) }) if (v != null) list.Add(v);
            VisualElement p = B("panel wide left", T("Settings", "h1"), list); p.style.width = 900; s.El.Add(p); Ui.Show(s);
        }

        // ------------------------------------------------ controls
        public void Controls(Action leave)
        {
            InputHub hub = app.Input; Bindings map = Data.bindings; const string help = "Choose a control, then press the new key or button. Esc always pauses."; Label note = T(help, "notice"); var paint = new List<Action>(); void Paint() { foreach (Action a in paint) a(); } string Name(DriveAction a) => Bindings.Labels[(int)a];
            void Wait(VisualElement cell, string say, Action cancel) { stop(); cell.AddToClassList("waiting"); cell.Clear(); cell.Add(T("...")); note.text = say; listening = Listen; stop = () => { stop = () => { }; listening = 0; cell.RemoveFromClassList("waiting"); cancel(); Paint(); }; }
            void Done(string t) { stop(); app.Store.Save(); Paint(); note.text = t; }
            VisualElement KeyCell(DriveAction a, int slot)
            {
                VisualElement cell = null; cell = Ui.Item($"key-{a}-{slot}", () =>
                {
                    Wait(cell, $"Press a key for {Name(a)}. Esc cancels{(slot == 1 ? ", Backspace clears" : "")}.", () => hub.ListenForKey(null));
                    hub.ListenForKey(k =>
                    {
                        if (k == Key.Escape) { stop(); note.text = help; return; } if (k == Key.Backspace && slot == 1) { map.BindKey(a, 1, Key.None); Done($"{Name(a)} has one key now."); return; } if (!Bindings.Bindable(k)) { note.text = "Windows or the menus need that key. Press another, or Esc to cancel."; return; }
                        DriveAction? other = map.BindKey(a, slot, k); string left = other == null ? "" : string.Join(" or ", new[] { map.KeyOf(other.Value, 0), map.KeyOf(other.Value, 1) }.Where(x => x != Key.None).Select(InputHub.KeyName)); Done($"{Name(a)} is now {InputHub.KeyName(k)}.{(other == null ? "" : $" {Name(other.Value)} {(left != "" ? "is " + left : "has no key: choose one")}.")}");
                    });
                }, "cell"); paint.Add(() => { cell.Clear(); Key k = map.KeyOf(a, slot); cell.Add(k != Key.None ? Game.Ui.Key(InputHub.KeyName(k)) : T(slot == 1 ? "-" : "Not set", "small")); }); return cell;
            }
            VisualElement PadCell(DriveAction a)
            {
                VisualElement cell = null; bool button = a >= DriveAction.Camera; cell = Ui.Item($"pad-{a}", () =>
                {
                    stop(); if (hub.Pad == null) { note.text = "No controller found. Connect one and press any button on it."; return; } Wait(cell, $"Press a button for {Name(a)}. Wait {Listen} seconds to cancel.", () => { hub.ListenForPad(null); hub.ListenForKey(null); });
                    void Hear() => hub.ListenForPad(p => { if (button && p >= PadPart.LeftStickLeft) { note.text = "That one has to be a button."; Hear(); return; } DriveAction? other = map.BindPad(a, p); Done($"{Name(a)} changed.{(other == null ? "" : $" {Name(other.Value)} took its old button.")}"); }); Hear(); hub.ListenForKey(k => { if (k == Key.Escape) { stop(); note.text = help; } });
                }, "cell"); paint.Add(() => { cell.Clear(); DeviceKind k = Ui.Kind == DeviceKind.PlayStation ? DeviceKind.PlayStation : DeviceKind.Xbox; var row = B("row", Game.Ui.Key(InputHub.PadName(map.PadOf(a), k), true)); if (a == DriveAction.Drift && map.SpareDrift) row.Add(Game.Ui.Key(InputHub.PadName(PadPart.RightShoulder, k), true)); cell.Add(row); }); return cell;
            }
            void Out() { stop(); leave(); } var table = new ScrollView(); table.style.flexGrow = 1; table.verticalScrollerVisibility = ScrollerVisibility.Hidden; table.Add(B("row", T("Action", "act th"), T("Key", "cell th"), T("Second key", "cell th"), T("Controller", "cell th")));
            for (DriveAction a = 0; a <= DriveAction.Fullscreen; a++) table.Add(B("row", T(Name(a), "act"), KeyCell(a, 0), KeyCell(a, 1), a == DriveAction.Fullscreen ? T("Keyboard only", "small cell") : PadCell(a))); Paint();
            var s = new MenuScreen { Name = "controls", Confirm = "Change", Back = Out, OnKind = k => { if (listening <= 0) Paint(); }, Tick = () => { if (listening > 0 && (listening -= Time.unscaledDeltaTime) <= 0) { stop(); note.text = "Nothing was pressed, so nothing changed."; } } }; if (app.Runner) s.El.Add(B("dim"));
            VisualElement bar = B("inline", Initial(Ui.Button("back", "Back", Out)), Ui.Button("defaults", "Restore defaults", () => { stop(); map.Restore(); Done("Every control is back to normal."); }), Ui.Button("remap", "Set up whole controller", () => { stop(); if (hub.Pad == null) note.text = "No controller found. Connect one and press any button on it."; else Remap(() => Controls(leave)); })); bar.style.marginBottom = 40;
            s.El.Add(B("panel wide left", T("Controls", "h1"), note, table, bar)); Ui.Show(s);
        }
        private void Remap(Action leave)
        {
            Label step = T("", "small"), prompt = T("", "h1"); var said = B("list"); int i = 0; var copy = JsonUtility.FromJson<Bindings>(JsonUtility.ToJson(Data.bindings)); void Quit() { app.Input.ListenForPad(null); leave(); }
            void Next()
            {
                if (i == Bindings.PadActions) { Data.bindings.pad = copy.pad; app.Store.Save(); leave(); return; } var a = (DriveAction)i; prompt.text = "Press the button for " + Bindings.Labels[i]; step.text = $"{i + 1} of {Bindings.PadActions}";
                app.Input.ListenForPad(p => { bool button = a >= DriveAction.Camera, taken = false; for (int j = 0; j < i; j++) taken |= copy.pad[j] == (int)p; if (taken || button && p >= PadPart.LeftStickLeft) { step.text = taken ? "That button is already used. Press another." : "That one has to be a button."; app.Input.ListenForPad(null); Next(); return; } copy.BindPad(a, p); said.Add(T($"{Bindings.Labels[i]}  {InputHub.PadName(p, Ui.Kind)}", "small")); i++; Next(); });
            }
            var s = new MenuScreen { Name = "remap", Back = Quit, BackText = "Cancel", Move = "", Confirm = "" }; if (app.Runner) s.El.Add(B("dim")); VisualElement panel = B("panel left", T("Set up controller", "sub"), step, prompt, said); panel.style.width = 900; s.El.Add(panel); Ui.Show(s, false); Next();
        }
    }
}
