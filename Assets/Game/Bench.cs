using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Overdrive.Sim;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Overdrive.Game
{
    /// <summary>
    /// Drives the real build without a person: -bench track [-car id] [-q 0..3] [-dlss 0..3] [-laps n] [-seconds s] [-cam 0..3] [-shots 5,12] [-out folder] [-trial] [-seed n] [-profile file: a profiler capture, development builds only] [-trace file: records the pipeline states that were used].
    /// The car is driven by the AI at normal speed. Writes frame times and pictures, then quits.
    /// </summary>
    public sealed class Bench : MonoBehaviour
    {
        private static readonly string[] args = Environment.GetCommandLineArgs(); public static bool On { get; } = Array.IndexOf(args, "-bench") >= 0;
        private static string Arg(string n, string or) { int i = Array.IndexOf(args, n); return i >= 0 && i + 1 < args.Length ? args[i + 1] : or; } private static float Num(string n, float or) => float.TryParse(Arg(n, ""), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : or;
        public static bool VSync { get; } = Array.IndexOf(args, "-vsync") >= 0;
        public static bool Tracing { get; } = Array.IndexOf(args, "-trace") >= 0;
        public static int Laps => On ? (int)Num("-laps", 3) : 0;
        public static void Override(SaveData d) { if (!On) return; d.track = Arg("-bench", "neon-city"); d.car = Arg("-car", "zenra"); d.settings.quality = (int)Num("-q", 2); d.settings.dlss = (int)Num("-dlss", 1); d.settings.fullscreen = false; d.settings.master = Num("-volume", 0); }

        private IEnumerator Start()
        {
            App app = App.I; string trace = Arg("-trace", ""); GraphicsStateCollection states = null; if (trace != "") { states = new GraphicsStateCollection(); states.BeginTrace(); } Application.runInBackground = true; Screen.SetResolution(1920, 1080, FullScreenMode.FullScreenWindow); string dir = Arg("-out", Application.temporaryCachePath); Directory.CreateDirectory(dir); app.Camera = (CameraMode)(int)Num("-cam", 0); app.Mode = Array.IndexOf(args, "-trial") >= 0 ? RaceMode.Trial : RaceMode.Race; app.Seed = (uint)Num("-seed", 1); float t0 = Time.realtimeSinceStartup; app.Launch(); while (!app.Runner || app.Busy) yield return null; float load = Time.realtimeSinceStartup - t0;
            var shots = new Queue<float>(Arg("-shots", "").Split(',').Where(s => s != "").Select(s => float.Parse(s, CultureInfo.InvariantCulture)).OrderBy(x => x)); float limit = Num("-seconds", 600), time = 0; var ms = new List<float>(60000); Race r = app.Runner.Race; int gc = GC.CollectionCount(0), lastGc = gc, shot = 0; var one = new FrameTiming[1]; double main = 0, render = 0, gpu = 0; int timed = 0; var spikes = new List<string>(); int skip = 0; int[] cams = Arg("-cams", "").Split(',').Where(s => s != "").Select(int.Parse).ToArray();
            string profile = Arg("-profile", ""); if (profile != "") { Profiler.logFile = profile; Profiler.enableBinaryLog = true; Profiler.maxUsedMemory = 512 << 20; Profiler.enabled = true; }
            while (time < limit && !app.Runner.Finished)
            {
                yield return null; float dt = Time.unscaledDeltaTime; time += dt; if (skip > 0) skip--; else if (time > 1)
                {
                    ms.Add(dt * 1000); FrameTimingManager.CaptureFrameTimings();
                    if (FrameTimingManager.GetLatestTimings(1, one) > 0) { main += one[0].cpuMainThreadFrameTime; render += one[0].cpuRenderThreadFrameTime; gpu += one[0].gpuFrameTime; timed++; }
                    if (dt > 0.028f && spikes.Count < 30) spikes.Add($"{time:F1}s {dt * 1000:F0}ms gc{GC.CollectionCount(0) - lastGc}"); 
                }
                lastGc = GC.CollectionCount(0);
                if (shots.Count > 0 && time > shots.Peek()) { shots.Dequeue(); if (cams.Length > 0) { app.Runner.Rig.Mode = (CameraMode)cams[shot % cams.Length]; app.Runner.Rig.Snap(); for (int i = 0; i < 40; i++) yield return null; } ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"{r.Def.Id}_{shot++}.png")); skip = 12; }
            }
            float end = Time.realtimeSinceStartup + (app.Runner.Finished ? 3.2f : 0.3f); while (Time.realtimeSinceStartup < end) yield return null; if (app.Runner.Finished) { ScreenCapture.CaptureScreenshot(Path.Combine(dir, r.Def.Id + "_results.png")); yield return null; yield return null; }
            ms.Sort(); float P(float p) => ms.Count == 0 ? 0 : ms[Mathf.Clamp((int)(p * ms.Count), 0, ms.Count - 1)]; float avg = ms.Count == 0 ? 0 : ms.Average(); var s2 = new StringBuilder("{"); void Add(string k, string v) => s2.Append(s2.Length > 1 ? ", " : "").Append('"').Append(k).Append("\": ").Append(v); string N(double v) => v.ToString("F3", CultureInfo.InvariantCulture);
            Add("track", $"\"{r.Def.Id}\""); Add("car", $"\"{r.Player.Def.Id}\""); Add("quality", QualitySettings.GetQualityLevel().ToString()); Add("dlss", app.Store.Data.settings.dlss.ToString()); Add("size", $"\"{Screen.width}x{Screen.height}\""); Add("load_s", N(load)); Add("frames", ms.Count.ToString()); Add("avg_ms", N(avg)); Add("p50_ms", N(P(0.5f))); Add("p95_ms", N(P(0.95f))); Add("p99_ms", N(P(0.99f))); Add("max_ms", N(P(1))); Add("over_16_7", N(ms.Count == 0 ? 0 : ms.Count(x => x > 16.9f) / (double)ms.Count)); Add("gc", (GC.CollectionCount(0) - gc).ToString()); Add("main_ms", N(main / Math.Max(1, timed))); Add("render_ms", N(render / Math.Max(1, timed))); Add("gpu_ms", N(gpu / Math.Max(1, timed))); Add("spikes", "\"" + string.Join("; ", spikes) + "\""); Add("over_25", ms.Count(x => x > 25).ToString()); Add("hz", N(Screen.currentResolution.refreshRateRatio.value)); Add("vsync", QualitySettings.vSyncCount.ToString()); Add("pipeline", $"\"{QualitySettings.renderPipeline.name}\""); Add("texture_mb", N(Texture.currentTextureMemory / 1048576.0)); Add("gfx_mb", N(Profiler.GetAllocatedMemoryForGraphicsDriver() / 1048576.0)); Add("phase", $"\"{r.Phase}\""); Add("laps", r.Player.LapsDone.ToString()); Add("position", r.Player.Position.ToString()); Add("best_lap", N(r.Player.BestLap)); Add("finish", N(r.Player.FinishTime)); Add("resets", r.Player.Resets.ToString()); s2.Append('}');
            File.WriteAllText(Path.Combine(dir, $"{r.Def.Id}_{r.Player.Def.Id}_q{QualitySettings.GetQualityLevel()}_d{app.Store.Data.settings.dlss}.json"), s2.ToString()); if (profile != "") { Profiler.enabled = false; Profiler.logFile = ""; } Debug.Log("BENCH " + s2); if (states) { states.EndTrace(); Debug.Log($"TRACE {states.SaveToFile(trace)} {states.variantCount} variants, {states.totalGraphicsStateCount} states"); } Application.Quit();
        }
    }
}
