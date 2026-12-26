using System.Collections.Generic;
using Overdrive.Sim;
using UnityEngine;

namespace Overdrive.Game
{
    /// <summary>One car's engine: loops rendered at five engine speeds, on and off the throttle, crossfaded and bent to the revs.</summary>
    public sealed class EngineVoice
    {
        private static readonly float[] gears = { 0, 0.13f, 0.27f, 0.43f, 0.61f, 0.8f, 1.02f }, bands = { 0.18f, 0.36f, 0.56f, 0.78f, 1f };
        private readonly AudioSource[] on = new AudioSource[5], off = new AudioSource[5]; private readonly bool electric; private readonly float level; public int Gear { get; private set; } = 1; public float Rpm { get; private set; } = 0.18f; private float shift, load; public bool Shifted;

        public EngineVoice(GameObject host, string car, bool electric, float level, bool spatial)
        {
            this.electric = electric; this.level = level;
            for (int i = 0; i < 5; i++) { on[i] = Src(host, $"Audio/Engines/{car}_on{i}", spatial); off[i] = Src(host, $"Audio/Engines/{car}_off{i}", spatial); }
        }
        private static AudioSource Src(GameObject h, string clip, bool spatial)
        {
            var s = h.AddComponent<AudioSource>(); s.clip = Resources.Load<AudioClip>(clip); s.loop = true; s.volume = 0; s.playOnAwake = false; s.spatialBlend = spatial ? 1 : 0; s.dopplerLevel = spatial ? 0.6f : 0; s.minDistance = 5; s.maxDistance = 220; s.rolloffMode = AudioRolloffMode.Logarithmic; s.priority = spatial ? 100 : 10; if (s.clip) { s.time = Random.value * s.clip.length * 0.9f; s.Play(); } return s;
        }
        public void Update(float dt, float speed, float throttle, bool boost, float volume)
        {
            float v = Mathf.Max(0, speed); Shifted = false; float want;
            if (electric) { want = 0.12f + v * 0.88f; Gear = 1; }
            else
            {
                if (v > gears[Gear] && Gear < 6) { Gear++; shift = 0.13f; Shifted = true; } else if (Gear > 1 && v < gears[Gear - 1] - 0.03f) { Gear--; Shifted = true; }
                float lo = gears[Gear - 1], hi = gears[Gear]; want = v < 0.02f ? 0.18f + throttle * 0.55f : (Gear == 1 ? 0.3f : 0.56f) + (Gear == 1 ? 0.7f : 0.44f) * Mathf.Clamp((v - lo) / (hi - lo), 0, 1.05f);
            }
            Rpm += (want - Rpm) * (1 - Mathf.Exp(-13 * dt)); shift = Mathf.Max(0, shift - dt); load = Mathf.MoveTowards(load, shift > 0 ? 0.1f : Mathf.Max(throttle, boost ? 1 : 0), dt * 9); float r = Mathf.Clamp(Rpm, 0.12f, 1.1f), gain = level * volume * (electric ? 0.35f + 0.4f * v : 0.5f + 0.42f * r);
            for (int i = 0; i < 5; i++)
            {
                float a = i == 0 ? 0 : bands[i - 1], b = i == 4 ? 9 : bands[i + 1], w = r <= bands[i] ? (i == 0 ? 1 : Mathf.InverseLerp(a, bands[i], r)) : i == 4 ? 1 : Mathf.InverseLerp(b, bands[i], r); w = Mathf.Sin(w * Mathf.PI * 0.5f); float pitch = Mathf.Clamp(r / bands[i], 0.4f, 2.2f);
                on[i].pitch = off[i].pitch = pitch; on[i].volume = gain * w * Mathf.Sqrt(load) * (boost ? 1.12f : 1); off[i].volume = gain * w * Mathf.Sqrt(1 - load) * 0.72f;
            }
        }
    }

    /// <summary>Everything you hear. Clips are rendered offline by tools/audio and live in Resources/Audio.</summary>
    public sealed class GameAudio : MonoBehaviour
    {
        private AudioSource music, next, squeal, wind, scrape, boost, road, rain, whoosh, one, ui; private EngineVoice engine; private readonly List<(EngineVoice v, int car, GameObject host)> rivals = new List<(EngineVoice, int, GameObject)>(); private GameObject race; private AudioReverbFilter tunnel; private Settings s = new Settings(); private float scraping, inside, boostWas; private AudioLowPassFilter cabin; private string song; private bool hidden;
        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>(); private Transform ears; private AudioListener listener;
        private AudioClip Clip(string n) { if (!clips.TryGetValue(n, out AudioClip c)) clips[n] = c = Resources.Load<AudioClip>("Audio/" + n); return c; }

        private void Awake()
        {
            music = Src(gameObject, null, true); next = Src(gameObject, null, true); one = Src(gameObject, null, false); ui = Src(gameObject, null, false); music.priority = next.priority = ui.priority = 0; music.ignoreListenerPause = next.ignoreListenerPause = ui.ignoreListenerPause = true;
        }
        private AudioSource Src(GameObject g, string clip, bool loop) { var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.loop = loop; a.spatialBlend = 0; a.volume = 0; a.priority = 40; if (clip != null) { a.clip = Clip(clip); if (a.clip) a.Play(); } return a; }
        public void Volumes(Settings v) { s = v; AudioListener.volume = hidden ? 0 : Mathf.Pow(v.master, 1.6f); }
        public void Hidden(bool h) { hidden = h; Volumes(s); }
        private float Fx => Mathf.Pow(s.effects, 1.6f); private float Mus => Mathf.Pow(s.music, 1.6f) * 0.5f;

        public void Music(string theme) { if (song == theme) return; song = theme; (music, next) = (next, music); music.clip = Clip("Music/" + theme); music.volume = 0; if (music.clip) music.Play(); }
        private void Update() { float d = Time.unscaledDeltaTime; music.volume = Mathf.MoveTowards(music.volume, Mus * (race ? 0.7f : 1), d * 0.6f); next.volume = Mathf.MoveTowards(next.volume, 0, d * 0.8f); if (next.volume <= 0 && next.isPlaying) next.Stop(); }

        public void Begin(Race r, CarView[] views, TrackInfo info, GameObject camera)
        {
            End(); race = new GameObject("Race audio"); race.transform.SetParent(transform, false); engine = new EngineVoice(race, r.Player.Def.Id, r.Player.Def.Electric, 0.62f, false);
            squeal = Src(race, info.wetness > 0.35f ? "skid_wet" : "skid", true); wind = Src(race, "wind", true); scrape = Src(race, "scrape", true); boost = Src(race, "boost", true); road = Src(race, info.wetness > 0.35f ? "road_wet" : info.surface > 0 ? "road_loose" : "road", true); if (info.rain > 0) rain = Src(race, "rain", true); else rain = null;
            for (int i = 0; i < r.Cars.Length; i++) if (r.Cars[i] != r.Player) rivals.Add((new EngineVoice(views[i].gameObject, r.Cars[i].Def.Id, r.Cars[i].Def.Electric, 0.8f, true), i, views[i].gameObject));
            tunnel = camera.GetComponent<AudioReverbFilter>(); if (!tunnel) tunnel = camera.AddComponent<AudioReverbFilter>(); tunnel.reverbPreset = AudioReverbPreset.User; tunnel.dryLevel = 0; tunnel.room = -10000; tunnel.decayTime = 2.4f; tunnel.decayHFRatio = 0.6f; tunnel.reverbLevel = 200; tunnel.reflectionsLevel = 0; tunnel.reflectionsDelay = 0.02f; tunnel.reverbDelay = 0.03f; tunnel.diffusion = 90; tunnel.density = 100;
            cabin = camera.GetComponent<AudioLowPassFilter>(); if (!cabin) cabin = camera.AddComponent<AudioLowPassFilter>(); cabin.cutoffFrequency = 22000;
        }
        public void End() { if (race) Destroy(race); race = null; rivals.Clear(); engine = null; }

        public void Tick(Race r, float dt, bool active, float throttle, bool cockpit, bool covered, float narrow)
        {
            if (!race || dt <= 0) return; RaceCar p = r.Player; CarState c = p.Car; float on = active ? Fx : 0, v = Mathf.Abs((float)c.Vf) / (float)p.Def.Params.VTop; engine.Update(dt, v, throttle, c.Boosting, on); if (engine.Shifted && active && v > 0.05f) Play("shift", 0.35f * Fx, Random.Range(0.95f, 1.06f));
            void Set(AudioSource a, float vol, float pitch) { if (!a) return; a.volume = Mathf.MoveTowards(a.volume, vol * on, dt * 6); a.pitch = pitch; }
            Set(squeal, c.Vf > 8 ? Mathf.Min(0.6f, Mathf.Max(0, (float)c.Slip - 0.1f) * 1.9f) : 0, 0.86f + v * 0.3f); Set(wind, v * v * (cockpit ? 0.3f : 0.5f), 0.75f + v * 0.5f); Set(boost, c.Boosting ? 0.5f : 0, c.Boosting ? 1.15f : 0.8f); Set(road, Mathf.Min(1, v * 1.4f) * 0.42f, 0.6f + v * 0.7f); Set(rain, covered ? 0.03f : cockpit ? 0.34f : 0.2f, 1);
            scraping = c.Hit ? 0.12f : Mathf.Max(0, scraping - dt); Set(scrape, scraping > 0 && Mathf.Abs((float)c.Vf) > 4 ? 0.6f : 0, 0.8f + v * 0.5f); if (c.Boosting && boostWas < 0.5f && active) Play("boost_hit", 0.5f * Fx, 1); boostWas = c.Boosting ? 1 : 0;
            foreach ((EngineVoice e, int i, GameObject _) in rivals) { RaceCar q = r.Cars[i]; float d = (float)JsMath.Hypot(q.Car.X - c.X, q.Car.Z - c.Z); e.Update(dt, Mathf.Abs((float)q.Car.Vf) / (float)q.Def.Params.VTop, (float)q.Input.Throttle, q.Car.Boosting, d > 200 ? 0 : on); }
            inside = Mathf.MoveTowards(inside, covered ? 1 : narrow, dt * 2.5f); if (tunnel) tunnel.room = inside < 0.01f ? -10000 : Mathf.Lerp(-3200, -350, inside); if (cabin) cabin.cutoffFrequency = Mathf.Lerp(cabin.cutoffFrequency, cockpit ? 4200 : 22000, 1 - Mathf.Exp(-6 * dt));
        }
        public void Play(string n, float vol, float pitch = 1) { AudioClip c = Clip(n); if (!c) return; one.volume = 1; one.pitch = pitch; one.PlayOneShot(c, vol); }
        public void Thud(float hit) { Play(hit > 7 ? "crash" : "thud", Mathf.Min(1, 0.2f + hit * 0.07f) * Fx, Random.Range(0.9f, 1.1f)); }
        private void Ui(string n, float v) { AudioClip c = Clip(n); if (!c) return; ui.volume = 1; ui.PlayOneShot(c, v * Fx); }
        public void Beep(bool go) => Ui(go ? "go" : "beep", 0.4f);
        public void Tick_() => Ui("tick", 0.3f); public void Confirm() => Ui("confirm", 0.35f); public void Back() => Ui("back", 0.3f); public void Chime(bool best) => Ui(best ? "record" : "lap", 0.4f);
        public float Rpm => engine?.Rpm ?? 0; public int Gear => engine?.Gear ?? 1;
    }
}
