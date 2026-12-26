using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Overdrive.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Overdrive.Game
{
    /// <summary>The whole game: owns the save, input, sound and pages, and moves between the garage and a race.</summary>
    public sealed class App : MonoBehaviour
    {
        public static App I { get; private set; } public const string Garage = "Garage";
        public Store Store { get; private set; } public InputHub Input { get; private set; } public GameAudio Audio { get; private set; } public Ui Ui { get; private set; } public Hud Hud { get; private set; } public Menus Menus { get; private set; } public RaceRunner Runner { get; private set; }
        public CameraMode Camera; public RaceMode Mode; public uint? Seed; public bool Busy { get; private set; } public PhotoMode Photo { get; private set; } private GarageStage garage; private MotionBlur blur; private float ignore; private bool wasFull;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot() { if (I || !FindAnyObjectByType<TrackInfo>() && !FindAnyObjectByType<GarageStage>()) return; new GameObject("App").AddComponent<App>(); }
        public static bool HasUpscaler => HDDynamicResolutionPlatformCapabilities.DLSSDetected;

        private void Awake()
        {
            I = this; DontDestroyOnLoad(gameObject); Store = new Store(Array.IndexOf(Environment.GetCommandLineArgs(), "-freshsave") >= 0 || Bench.On ? System.IO.Path.Combine(Application.temporaryCachePath, "test-save-" + Guid.NewGuid().ToString("N") + ".json") : null); Bench.Override(Store.Data);
            Input = new InputHub(Store.Data.bindings); Audio = gameObject.AddComponent<GameAudio>(); Ui = new Ui(gameObject); Hud = new Hud(Ui.HudLayer); Menus = new Menus(this); Ui.Sound = s => { if (s == "move") Audio.Tick_(); else if (s == "confirm") Audio.Confirm(); else Audio.Back(); };
            Input.KindChanged += Ui.SetKind; Input.PadLost += () => { if (Runner && !Runner.Paused && !Busy) Pause("Controller disconnected. Reconnect it, or carry on with the keyboard."); };
            var g = new GameObject("Settings volume"); g.transform.SetParent(transform, false); var v = g.AddComponent<Volume>(); v.isGlobal = true; v.priority = 100; v.sharedProfile = ScriptableObject.CreateInstance<VolumeProfile>(); effects = v.sharedProfile; blur = effects.Add<MotionBlur>(); blur.intensity.overrideState = true; Application.targetFrameRate = -1; SettingsChanged(true);
        }
        private void Start()
        {
            if (Bench.On) { gameObject.AddComponent<Bench>(); return; } if (Flow.On) gameObject.AddComponent<Flow>(); if (!FindAnyObjectByType<GarageStage>() && FindAnyObjectByType<TrackInfo>() is TrackInfo t) { Store.Data.track = t.id; BeginRace(); } else EnterGarage(() => Menus.Start());
        }
        public bool HasTrack(string id) => Application.CanStreamedLevelBeLoaded(id);

        // ------------------------------------------------ settings
        public void SettingsChanged() => SettingsChanged(false);
        private void SettingsChanged(bool first)
        {
            Settings s = Store.Data.settings; if (QualitySettings.GetQualityLevel() != s.quality) QualitySettings.SetQualityLevel(s.quality, true); QualitySettings.vSyncCount = s.vsync && (!Bench.On || Bench.VSync) ? 1 : 0; Audio.Volumes(s); blur.intensity.value = s.motionBlur ? 0.45f : 0; Detail(s.quality);
            if (!Application.isEditor && !Bench.On) { bool full = Screen.fullScreenMode != FullScreenMode.Windowed; if (s.fullscreen != full) { if (s.fullscreen) { Resolution d = Screen.currentResolution; Screen.SetResolution(d.width, d.height, FullScreenMode.FullScreenWindow); } else Screen.SetResolution(1600, 900, FullScreenMode.Windowed); } }
            if (Runner) Runner.SettingsChanged(); if (garage) ApplyCamera(garage.Cam.GetComponent<HDAdditionalCameraData>(), s);
        }
        /// <summary>The scenes are made for High. The other levels change the screen-space effects here, because a pipeline asset can't.</summary>
        private VolumeProfile effects;
        private void Detail(int q)
        {
            T E<T>() where T : VolumeComponent => effects.TryGet(out T e) ? e : effects.Add<T>();
            void Level(ScalableSettingLevelParameter p, int low, int medium, int ultra) { p.overrideState = q != 2; p.levelAndOverride = (q == 0 ? low : q == 1 ? medium : ultra, false); }
            var ssr = E<ScreenSpaceReflection>(); ssr.enabled.overrideState = q == 0; ssr.enabled.value = false; Level(ssr.quality, 0, 0, 2);
            var near = E<ContactShadows>(); near.enable.overrideState = q == 0; near.enable.value = false; Level(near.quality, 0, 0, 2);
            Level(E<ScreenSpaceAmbientOcclusion>().quality, 0, 0, 2); Level(E<Bloom>().quality, 0, 1, 2); Level(blur.quality, 0, 0, 2);
            var shadow = E<HDShadowSettings>(); shadow.maxShadowDistance.overrideState = q == 0; shadow.maxShadowDistance.value = 110;
        }
        public static void ApplyCamera(HDAdditionalCameraData h, Settings s)
        {
            h.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing; h.TAAQuality = s.quality > 1 ? HDAdditionalCameraData.TAAQualityLevel.High : HDAdditionalCameraData.TAAQualityLevel.Medium; h.taaSharpenStrength = 0.35f; h.allowDynamicResolution = s.dlss > 0; h.allowDeepLearningSuperSampling = s.dlss > 0; h.allowFidelityFX2SuperResolution = s.dlss > 0;
            h.deepLearningSuperSamplingUseCustomQualitySettings = true; h.deepLearningSuperSamplingQuality = s.dlss == 1 ? 2u : s.dlss == 2 ? 1u : 0u; h.deepLearningSuperSamplingUseCustomAttributes = true; h.deepLearningSuperSamplingUseOptimalSettings = true; h.fidelityFX2SuperResolutionUseCustomQualitySettings = true; h.fidelityFX2SuperResolutionQuality = (uint)Mathf.Max(0, s.dlss - 1); h.fidelityFX2SuperResolutionUseCustomAttributes = true; h.fidelityFX2SuperResolutionUseOptimalSettings = true;
        }

        // ------------------------------------------------ moving between scenes
        private IEnumerator Load(string scene, string title, Action then)
        {
            Busy = true; Input.Mute(); Ui.Cover.Clear(); Ui.Cover.style.display = DisplayStyle.Flex; Ui.Cover.style.opacity = 1; Ui.Cover.Add(Game.Ui.Text(title, "brand")); Ui.Cover.Add(Game.Ui.Text("Loading", "sub")); Hud.Visible = false; Ui.Clear(); AudioListener.pause = false; Audio.End(); if (Runner) { Destroy(Runner.gameObject); Runner = null; } yield return null; yield return null;
            if (SceneManager.GetActiveScene().name != scene || reload) { reload = false; AsyncOperation o = SceneManager.LoadSceneAsync(scene); while (!o.isDone) yield return null; yield return Resources.UnloadUnusedAssets(); GC.Collect(); }
            // Pipeline states recorded by tools/states.sh. Made here, or the first tyre smoke and the first sparks each cost a 60 ms frame.
            if (!Bench.Tracing && warm.Add(scene) && Resources.Load<GraphicsStateCollection>("States/" + scene) is GraphicsStateCollection states) { float began = Time.realtimeSinceStartup; Unity.Jobs.JobHandle job = states.WarmUp(); while (!job.IsCompleted) yield return null; job.Complete(); Debug.Log($"Prepared {states.completedWarmupCount} of {states.totalGraphicsStateCount} pipeline states in {Time.realtimeSinceStartup - began:F1} s"); }
            then(); for (int i = 0; i < 12; i++) yield return null; float t = 0; while (t < 0.35f) { t += Mathf.Min(Time.unscaledDeltaTime, 0.05f); Ui.Cover.style.opacity = 1 - t / 0.35f; yield return null; } Ui.Cover.style.display = DisplayStyle.None; Busy = false;
        }
        private readonly HashSet<string> warm = new HashSet<string>();
        private bool reload;
        private void EnterGarage(Action page) { garage = FindAnyObjectByType<GarageStage>(); garage.Begin(this); ApplyCamera(garage.Cam.GetComponent<HDAdditionalCameraData>(), Store.Data.settings); garage.Show(Store.Data.car); Audio.Music("orbit"); page(); }
        public void ShowCar(string id) { if (garage) garage.Show(id); }
        /// <summary>The AI drives the player's car: used by tests.</summary>
        public static bool AutoDrive;
        public void Launch() { TrackDef t = Sim.Tracks.ById(Store.Data.track); garage = null; Begin(Load(t.Id, t.Name, BeginRace)); }
        private void Begin(IEnumerator e) { if (!Busy) StartCoroutine(e); }
        private void BeginRace()
        {
            foreach (UnityEngine.Camera c in FindObjectsByType<UnityEngine.Camera>()) c.gameObject.SetActive(false); SaveData d = Store.Data; TrackDef t = Sim.Tracks.ById(d.track); Runner = new GameObject("Race").AddComponent<RaceRunner>(); ignore = 0; Input.Mute(true);
            Runner.Begin(this, new RaceOptions { Track = t, Mode = Mode, PlayerCar = d.car, Difficulty = d.strength, Bot = Bench.On || AutoDrive, Laps = Mode == RaceMode.Race ? Bench.Laps : 0, Damage = Mode == RaceMode.Race ? d.settings.Damage : DamageLevel.Off, Seed = Seed ?? (uint)UnityEngine.Random.Range(1, int.MaxValue) }); Hud.Visible = true; Audio.Music(t.Theme.ToString().ToLowerInvariant()); GC.Collect();
        }
        public void Restart() { TrackDef t = Sim.Tracks.ById(Store.Data.track); Begin(Load(t.Id, t.Name, BeginRace)); }
        public void Leave() => Leave(() => Menus.Start());
        public void Leave(Action page) => Begin(Load(Garage, "Overdrive", () => EnterGarage(page)));
        public void Exit() { Store.Save(); Input.StopRumble(); Application.Quit(); }

        // ------------------------------------------------ pausing
        public void Pause(string notice = null) { if (!Runner || Runner.Paused || Runner.Finished || Busy) return; Runner.SetPaused(true); Input.Mute(); ignore = notice == null ? 0 : 0.8f; Hud.Visible = false; Menus.Pause(notice); }
        public void Resume() { if (!Runner) return; Ui.Clear(); Input.Mute(true); Hud.Visible = true; Runner.SetPaused(false); }
        public void ShowResults(RaceRunner r) { Hud.Visible = false; Input.Mute(); Menus.Results(r); }
        public void OpenPhoto() { if (!Runner) return; Ui.Clear(); Input.Mute(); Photo = Runner.gameObject.AddComponent<PhotoMode>(); Photo.Begin(this, Runner); }
        public void ClosePhoto() { if (Photo) { Photo.End(); Destroy(Photo); Photo = null; } Input.Mute(); Menus.Pause(null); }
        private void OnApplicationFocus(bool on) { Audio?.Hidden(!on && !Bench.On); if (!on && !Bench.On && !Flow.On && !Application.isEditor) Pause("Paused while you were away."); }
        private void OnApplicationQuit() { Input?.StopRumble(); }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f); CarInput drive = Input.Poll(dt);
            while (Input.Race.Count > 0)
            {
                DriveAction a = Input.Race.Dequeue(); if (a == DriveAction.Fullscreen) { Store.Data.settings.fullscreen = !Store.Data.settings.fullscreen; Store.Save(); SettingsChanged(); continue; } if (!Runner || Runner.Paused || Busy || Ui.Current != null) continue;
                if (a == DriveAction.Pause) { Pause(); break; } if (a == DriveAction.Camera) Runner.NextCamera(); else if (a == DriveAction.Reset) Runner.ResetPlayer();
            }
            if (ignore > 0) { ignore -= dt; Input.Menu.Clear(); } if (Photo) { Input.Menu.Clear(); } else if (Ui.Current != null && !Busy) { Ui.Handle(Input.Menu); Ui.Current?.Tick?.Invoke(); } else Input.Menu.Clear();
            if (Runner && Runner.Race != null) Runner.Tick(Busy ? 0 : dt, Runner.Finished ? default : drive);
        }
    }
}
