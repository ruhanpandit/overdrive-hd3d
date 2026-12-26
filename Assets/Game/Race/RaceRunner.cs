using System;
using Overdrive.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Overdrive.Game
{
    /// <summary>Runs one race in the open track scene: steps the simulation at 120 Hz and draws it in between.</summary>
    public sealed class RaceRunner : MonoBehaviour
    {
        private const float ResultsDelay = 2.2f;
        public Race Race { get; private set; } public CarView[] Views { get; private set; } public CameraRig Rig { get; private set; } public Camera Cam { get; private set; } public bool Paused { get; private set; } public bool Record { get; private set; } public TrackInfo Info { get; private set; } public RaceEffects Fx { get; private set; }
        /// <summary>Tests and screenshots can drive in place of the player.</summary>
        public CarInput? Forced; public bool Frozen;
        private App app; private double accumulator; private int lastCount = 4, laps; private bool startedLap; private float resultsIn, rumbleIn; private readonly GhostRecorder recorder = new GhostRecorder(); private GhostPlayer ghost; private CarView ghostView; private int ghostHint = -1; private Damage[] shown; private Renderer[] bulbs; private Material bulbOn, bulbOff;
        private static readonly Color[] rivals = { new Color(0.05f, 0.09f, 0.20f), new Color(0.05f, 0.05f, 0.055f), new Color(0.55f, 0.33f, 0.03f), new Color(0.62f, 0.62f, 0.60f), new Color(0.03f, 0.16f, 0.12f) };

        public void Begin(App a, RaceOptions o)
        {
            app = a; Info = FindAnyObjectByType<TrackInfo>(); Info.Apply(); CarView.Exposure = Info.exposure; Race = new Race(o); Settings s = app.Store.Data.settings; Views = new CarView[Race.Cars.Length]; shown = new Damage[Views.Length];
            for (int i = 0; i < Views.Length; i++)
            {
                RaceCar r = Race.Cars[i]; CarView v = Views[i] = Spawn(r.Def.Id); v.name = r.Name; v.Setup(r.IsPlayer ? (Color?)null : rivals[(r.Index + 4) % 5], Mathf.Clamp01(Info.wetness * 1.1f), Info.surface > 0 ? 0.55f : 0.16f + 0.08f * i, Info.night, r.IsPlayer); v.Pose(r, Race.Track, 1, 0.016f);
            }
            var g = new GameObject("Camera"); g.tag = "MainCamera"; Cam = g.AddComponent<Camera>(); g.AddComponent<AudioListener>(); var hd = g.AddComponent<HDAdditionalCameraData>(); hd.volumeLayerMask = ~0; Cam.farClipPlane = 6000; Rig = g.AddComponent<CameraRig>(); Rig.Cam = Cam; Rig.Mode = app.Camera; App.ApplyCamera(hd, s); Rig.Fit(Views[Race.Player.Index], Info);
            var fx = new GameObject("Effects"); Fx = fx.AddComponent<RaceEffects>(); Fx.Begin(Info, Race.Track, Views.Length, s.Quality);
            TrackRecord rec = app.Store.Record(Race.Def.Id); if (Race.Mode == RaceMode.Trial && rec != null && rec.HasGhost) SetGhost(rec.ghost);
            Transform lights = Info.transform.Find("Start/StartLights"); if (lights) { bulbs = lights.GetComponentsInChildren<Renderer>(); bulbOff = bulbs.Length > 0 ? bulbs[0].sharedMaterial : null; bulbOn = bulbOff ? new Material(bulbOff) : null; }
            foreach (Light l in Info.shadowLamps ?? Array.Empty<Light>()) if (l && s.Quality == QualityLevel.Low) l.GetComponent<HDAdditionalLightData>().affectsVolumetric = false;
            app.Audio.Begin(Race, Views, Info, g); app.Hud.Begin(Race, s); Race.Start(); Draw(0);
        }
        public static CarView Spawn(string id) { var p = Resources.Load<GameObject>("Cars/" + id); if (!p) p = Resources.Load<GameObject>("Cars/zenra"); return Instantiate(p).GetComponent<CarView>(); }
        private void OnDestroy() { if (bulbOn) Destroy(bulbOn); }

        private void SetGhost(Ghost g)
        {
            ghost = new GhostPlayer(g); if (ghostView && ghostView.id != g.car) { Destroy(ghostView.gameObject); ghostView = null; }
            if (!ghostView) { ghostView = Spawn(g.car); ghostView.name = "Ghost"; Material m = Resources.Load<Material>("Fx/Ghost"); foreach (Light l in ghostView.GetComponentsInChildren<Light>()) l.enabled = false; foreach (Renderer r in ghostView.GetComponentsInChildren<Renderer>(true)) { string n = r.name; if (n.StartsWith("Interior") || n.StartsWith("Steering") || n.StartsWith("Liner") || n.StartsWith("Dark") || n.StartsWith("Fittings") || n.StartsWith("Glass")) { r.enabled = false; continue; } var all = new Material[r.sharedMaterials.Length]; for (int i = 0; i < all.Length; i++) all[i] = m; r.sharedMaterials = all; r.shadowCastingMode = ShadowCastingMode.Off; } }
        }

        public void SetPaused(bool on) { Paused = on; Fx.Pause(on); if (on) { app.Audio.Tick(Race, 0.02f, false, 0, false, false, 0); AudioListener.pause = false; } }
        public void SettingsChanged()
        {
            Settings s = app.Store.Data.settings; if (Race.Mode == RaceMode.Race && Race.DamageLevel != s.Damage) { Race.SetDamage(s.Damage); } App.ApplyCamera(Cam.GetComponent<HDAdditionalCameraData>(), s);
        }
        public void NextCamera() { Rig.Mode = app.Camera = (CameraMode)(((int)Rig.Mode + 1) % 4); Rig.Snap(); }
        public void ResetPlayer() { if (Race.Phase != RacePhase.Racing) return; Race.Reset(Race.Player); Rig.Snap(); }
        public bool Finished => resultsIn != 0;

        public void Tick(float dt, CarInput input)
        {
            if (Paused) return; if (Forced != null) input = Forced.Value; RaceCar p = Race.Player; double impact = 0; int steps = 0;
            if (!Frozen)
            {
                accumulator += dt;
                while (accumulator >= Tuning.Dt - 1e-9 && steps < Tuning.MaxStepsPerFrame)
                {
                    Race.Step(Tuning.Dt, in input); accumulator -= Tuning.Dt; steps++; impact = Math.Max(impact, p.Car.Impact);
                    for (int i = 0; i < Race.Cars.Length; i++) { RaceCar r = Race.Cars[i]; double h = Math.Max(r.Car.Impact, r.Bump); if (h > 3 && Views[i]) { Views[i].Kick = (float)h; if ((Views[i].transform.position - Cam.transform.position).sqrMagnitude < 8000) Fx.Crash(Views[i].transform.TransformPoint(new Vector3(r.Car.Impact > r.Bump ? (float)Math.Sign(r.Car.D) : UnityEngine.Random.Range(-1f, 1f), 0.5f, UnityEngine.Random.Range(-1.5f, 1.8f))), Views[i].Velocity, (float)h); } }
                    AfterStep(p);
                }
                if (steps == Tuning.MaxStepsPerFrame) accumulator = 0;
            }
            if (Race.Phase == RacePhase.Countdown) { int n = (int)Math.Ceiling(Race.Countdown); if (n != lastCount && n > 0) { lastCount = n; app.Hud.Count(n.ToString()); app.Audio.Beep(false); Bulbs(4 - n, false); } }
            else if (lastCount > 0) { lastCount = 0; app.Hud.Count("GO"); app.Audio.Beep(true); Bulbs(5, true); }
            Feedback((float)Math.Max(impact, p.Bump), (float)p.Bump, dt); foreach (RaceCar r in Race.Cars) r.Bump = 0;
            Draw(dt); app.Hud.Tick(Race, app.Store.Record(Race.Def.Id)?.lap ?? 0, app.Store.Data.settings, dt, app.Audio.Gear, app.Audio.Rpm);
            app.Audio.Tick(Race, dt, true, (float)(Race.Phase == RacePhase.Countdown ? input.Throttle : p.Input.Throttle), Rig.Mode == CameraMode.Cockpit, Covered(p.Car.I), Info.id == "neon-city" ? 0.12f : 0);
            if (resultsIn > 0 && (resultsIn -= dt) <= 0) { resultsIn = -1; app.ShowResults(this); }
        }
        private bool Covered(int i) { if (Info.covered != null) foreach (Vector2Int c in Info.covered) if (i >= c.x && i <= c.y) return true; return false; }
        private void Bulbs(int lit, bool go) { if (bulbs == null || !bulbOn) return; bulbOn.SetColor("_GlowColor", (go ? new Color(0.04f, 1, 0.16f) : new Color(1, 0.04f, 0.02f)) * 1800); for (int i = 0; i < bulbs.Length; i++) bulbs[i].sharedMaterial = go || i < lit * 2 - 1 ? bulbOn : bulbOff; }

        private void Draw(float dt)
        {
            float k = (float)(accumulator / Tuning.Dt); for (int i = 0; i < Views.Length; i++) { Views[i].Pose(Race.Cars[i], Race.Track, k, dt); Race.Cars[i].ShowDents(ref shown[i], Views[i]); }
            CarView me = Views[Race.Player.Index]; if (Rig.enabled) Rig.Follow(me, Race.Player, Race.Track, Mathf.Max(dt, 1e-4f), app.Input.LookBack); Rig.Shake = app.Store.Data.settings.shake ? 1 : 0;
            for (int i = 0; i < Views.Length; i++) Fx.Car(i, Views[i], Race.Cars[i], dt, Vector3.Distance(Views[i].transform.position, Cam.transform.position)); Fx.Tick(Cam.transform, dt);
            if (ghostView) { bool on = false; double x = 0, z = 0, yaw = 0; if (startedLap && ghost != null) on = ghost.At(Race.Time - Race.Player.LapStart, out x, out z, out yaw); ghostView.gameObject.SetActive(on); if (on) { Location l = Race.Track.Locate(x, z, ghostHint); ghostHint = l.I; ghostView.Pose(x, z, yaw, l.U, 40, 0, 0, 0, 0, false, Race.Track, dt); } }
        }

        private void AfterStep(RaceCar p)
        {
            LapDone(p); if (Race.Phase != RacePhase.Finished || resultsIn != 0) return;
            app.Hud.Say(Race.Mode == RaceMode.Trial ? "Best lap  " + Format.Time(p.BestLap) : "Finished " + Format.Ordinal(p.Position), true, ResultsDelay); resultsIn = ResultsDelay; app.Audio.Chime(true);
        }
        private void LapDone(RaceCar p)
        {
            if (!startedLap) { if (p.NextCheckpoint == 0) return; startedLap = true; }
            if (p.LapsDone > laps)
            {
                laps = p.LapsDone; double lap = p.LastLap, old = app.Store.Record(Race.Def.Id)?.lap ?? 0; Ghost g = recorder.Finish(p.Def.Id, lap); recorder.Reset(); ghostHint = -1; bool best = !Race.Bot && app.Store.SubmitLap(Race.Def.Id, p.Def.Id, lap, g); Record |= best;
                if (Race.Mode == RaceMode.Trial && best && g != null) SetGhost(g); string delta = old > 0 ? $" ({(lap < old ? "-" : "+")}{Math.Abs(lap - old):F3})" : "";
                if (Race.Phase != RacePhase.Finished) { app.Hud.Say($"{(best ? "New best lap" : "Lap " + laps)}  {Format.Time(lap)}{delta}{(laps == Race.Laps - 1 ? "  Final lap" : "")}", best, 3); app.Audio.Chime(best); }
            }
            if (Race.Phase == RacePhase.Racing) recorder.Record(Race.Time - p.LapStart, p.Car.X, p.Car.Z, p.Car.Yaw);
        }
        private void Feedback(float hit, float bump, float dt)
        {
            CarState c = Race.Player.Car; bool on = app.Store.Data.settings.vibration && app.Input.Kind != DeviceKind.Keyboard;
            if (hit > 2.5f) { app.Audio.Thud(hit); if (on) app.Input.Rumble(Mathf.Min(1, hit * 0.06f), Mathf.Min(1, hit * 0.04f), 0.16f); rumbleIn = 0.16f; if (hit > 3) Rig.Bump(hit * 0.035f); }
            rumbleIn -= dt; if (on && rumbleIn <= 0 && (c.Boosting || c.Drifting)) { app.Input.Rumble(c.Boosting ? 0.3f : 0.05f, c.Boosting ? 0.35f : 0.12f + (float)c.Slip * 0.4f, 0.12f); rumbleIn = 0.1f; }
        }
    }

    internal static class DamageShow
    {
        /// <summary>Dents a car when its damage has grown since it was last drawn.</summary>
        public static void ShowDents(this RaceCar r, ref Damage shown, CarView v)
        {
            ref Damage d = ref r.Damage; if (d.Front - shown.Front > 0.02 || d.Rear - shown.Rear > 0.02 || d.Left - shown.Left > 0.02 || d.Right - shown.Right > 0.02) { v.ShowDamage(in d); shown = d; }
        }
    }
}
