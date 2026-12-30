using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The Twins' sounds (gold rings bright, silver rings cold) synthesised once and kept, and the piece the eclipse comes to.
public static class TwinsSounds {
    static readonly Dictionary<string, AudioClip> made = new Dictionary<string, AudioClip>();
    static AudioClip Get(string name, Func<Synth> make, float level) {
        if (made.TryGetValue(name, out AudioClip c) && c != null) return c;
        float[] d = make().Done(level);
        c = AudioClip.Create("Twins " + name, d.Length, 1, Synth.Rate, false);
        c.SetData(d, 0);
        return made[name] = c;
    }

    static readonly float[] Glass = { 1f, 2.76f, 5.4f, 8.9f }, Bronze = { 1f, 2f, 2.99f, 4.17f, 5.43f };

    public static AudioClip Gold => Get("gold", () => new Synth(1.6f, 3101).Partials(0f, 740f, 0.7f, Bronze, new[] { 1f, 0.6f, 0.4f, 0.25f, 0.15f }, new[] { 0.5f, 0.35f, 0.25f, 0.15f, 0.1f }).Noise(0f, 0.3f, 0.35f, Env.Swell(0.3f), Filter.Band(new Sweep(900f, 4200f), 1.4f)).Reverb(0.25f), 0.7f);
    public static AudioClip Silver => Get("silver", () => new Synth(2f, 3102).Partials(0f, 1174.7f, 0.6f, Glass, new[] { 1f, 0.45f, 0.25f, 0.1f }, new[] { 0.9f, 0.5f, 0.25f, 0.12f }).Noise(0f, 0.35f, 0.3f, Env.Swell(0.25f), Filter.Band(new Sweep(6000f, 2200f), 1.8f)).Reverb(0.35f), 0.65f);
    public static AudioClip Saw => Get("saw", () => new Synth(0.4f, 3103).Noise(0f, 0.25f, 1f, Env.Hit(0.002f, 0.08f), Filter.Band(new Sweep(3600f, 1700f), 2.2f)).Pings(0f, 0.22f, 9, 0.5f, 1800f, 5200f, 0.05f).Tone(0f, 0.2f, new Sweep(150f, 60f), 0.8f, Env.Hit(0.001f, 0.06f)), 0.8f);
    public static AudioClip Flare => Get("flare", () => new Synth(1.6f, 3104).Tone(0f, 0.9f, new Sweep(110f, 34f), 1f, Env.Hit(0.001f, 0.25f)).Noise(0f, 1.3f, 1f, Env.Hit(0.004f, 0.3f), Filter.Low(new Sweep(5200f, 400f))).Partials(0f, 740f, 0.35f, Bronze, new[] { 1f, 0.6f, 0.4f, 0.25f, 0.15f }, new[] { 0.6f, 0.4f, 0.3f, 0.2f, 0.1f }).Reverb(0.15f), 0.95f);
    public static AudioClip Lens => Get("lens", () => new Synth(3.4f, 3105).Partials(0f, 1480f, 0.35f, Glass, new[] { 1f, 0.5f, 0.3f, 0.1f }, new[] { 1.4f, 0.9f, 0.4f, 0.2f }).Noise(0.15f, 3f, 0.7f, Env.Swell(0.6f), Filter.Band(new Sweep(2600f, 5200f), 1.1f)).Tone(0.1f, 3f, new Sweep(196f, 233f), 0.25f, Env.Swell(0.7f), Waveform.Saw, 0f, 0f, Filter.Low(1500f)).Crackle(0.3f, 2.8f, 90, 0.4f, 900f, 4200f), 0.7f);
    public static AudioClip Blade => Get("blade", () => new Synth(1f, 3106).Noise(0f, 0.9f, 1f, Env.Swell(0.35f), Filter.Band(new Sweep(1400f, 5200f), 2.4f)).Tone(0f, 0.8f, new Sweep(1318f, 1760f), 0.2f, Env.Swell(0.4f)).Tremolo(17f, 0.55f), 0.7f);
    public static AudioClip Slice => Get("slice", () => new Synth(0.5f, 3107).Noise(0f, 0.12f, 1f, Env.Hit(0.001f, 0.03f), Filter.High(3400f)).Partials(0f, 2350f, 0.45f, Glass, new[] { 1f, 0.5f, 0.2f, 0.1f }, new[] { 0.16f, 0.1f, 0.05f, 0.03f }).Noise(0.01f, 0.25f, 0.6f, Env.Hit(0.002f, 0.07f), Filter.Low(1500f)), 0.75f);
    public static AudioClip Tide => Get("tide", () => new Synth(4f, 3108).Noise(0f, 3.9f, 1f, Env.Swell(0.62f), Filter.Low(new Sweep(160f, 1500f))).Noise(0.8f, 3f, 0.4f, Env.Swell(0.55f), Filter.Band(new Sweep(700f, 3200f), 0.8f)).Tone(0f, 3.8f, new Sweep(30f, 52f), 0.8f, Env.Swell(0.7f)).TableTone(0f, 3.8f, 146.8f, 0.14f, Env.Swell(0.6f), Wavetables.Choir, 5f, 0.006f), 0.95f);
    public static AudioClip Crash => Get("crash", () => new Synth(2.6f, 3109).Noise(0f, 2.4f, 1f, Env.Hit(0.02f, 0.6f), Filter.Low(new Sweep(5600f, 500f))).Tone(0f, 1f, new Sweep(80f, 27f), 1f, Env.Hit(0.003f, 0.32f)).Noise(0.1f, 2f, 0.4f, Env.Hit(0.05f, 0.5f), Filter.High(3500f)), 0.95f);
    // The sky, moved by hand.
    public static AudioClip Pull => Get("pull", () => new Synth(1.6f, 3110).Tone(0f, 1.3f, new Sweep(38f, 62f), 1f, Env.Swell(0.35f), Waveform.Saw, 0f, 0f, Filter.Low(240f)).Noise(0f, 1.3f, 0.7f, Env.Swell(0.4f), Filter.Low(new Sweep(140f, 520f))).Crackle(0.1f, 1f, 24, 0.35f, 160f, 700f).Reverb(0.2f), 0.85f);
    public static AudioClip Join => Get("join", () => new Synth(4f, 3111).Tone(0f, 3.4f, new Sweep(66f, 24f), 1f, Env.Hit(0.001f, 1f)).Noise(0f, 1.2f, 0.8f, Env.Hit(0.001f, 0.25f), Filter.Low(new Sweep(2600f, 150f))).Partials(0f, 146.8f, 0.5f, Bronze, new[] { 1f, 0.7f, 0.5f, 0.4f, 0.25f }, new[] { 2.2f, 1.6f, 1.1f, 0.7f, 0.4f }).Reverb(0.35f), 0.95f);
    public static AudioClip Halo => Get("halo", () => new Synth(1.8f, 3112).Partials(0f, 587.3f, 0.6f, Glass, new[] { 1f, 0.6f, 0.3f, 0.15f }, new[] { 0.8f, 0.6f, 0.3f, 0.15f }).Noise(0f, 1.4f, 0.6f, Env.Swell(0.8f), Filter.Band(new Sweep(500f, 4800f), 1.6f)).Tone(0f, 1.4f, new Sweep(98f, 196f), 0.35f, Env.Swell(0.8f), Waveform.Saw, 0f, 0f, Filter.Low(900f)), 0.75f);
    public static AudioClip Bead => Get("bead", () => new Synth(0.9f, 3113).Tone(0f, 0.5f, new Sweep(120f, 36f), 1f, Env.Hit(0.001f, 0.14f)).Noise(0f, 0.6f, 0.9f, Env.Hit(0.002f, 0.13f), Filter.Low(new Sweep(4600f, 500f))).Partials(0f, 1568f, 0.4f, Glass, new[] { 1f, 0.5f, 0.2f, 0.1f }, new[] { 0.3f, 0.2f, 0.1f, 0.05f }), 0.85f);
    // Everything goes quiet: breath drawn in.
    public static AudioClip Hush => Get("hush", () => new Synth(1.9f, 3114).Noise(0f, 1.8f, 0.7f, Env.Swell(0.92f), Filter.Low(new Sweep(2600f, 260f))).TableTone(0f, 1.8f, 73.4f, 0.4f, Env.Swell(0.85f), Wavetables.Choir, 4f, 0.008f).TableTone(0f, 1.8f, 77.8f, 0.3f, Env.Swell(0.85f), Wavetables.Choir, 4f, 0.008f), 0.8f);
    public static AudioClip Break => Get("break", () => new Synth(1.7f, 3115).Tone(0f, 0.8f, new Sweep(95f, 28f), 1f, Env.Hit(0.001f, 0.22f)).Pings(0f, 0.8f, 40, 0.6f, 1500f, 6500f, 0.09f).Crackle(0f, 1.1f, 80, 1f, 300f, 2600f).Noise(0f, 0.4f, 0.8f, Env.Hit(0.001f, 0.08f), Filter.High(1800f)).Reverb(0.12f), 0.95f);

    // Everything in the scene waits for these moments (seconds).
    public const float Beat = 0.7f, FirstPull = 3.4f, Total = 10.4f, Comes = 12.1f, Eyes = 15.6f;

    // D minor. Two bells that answer each other; four pulls on low drums under a figure that climbs; up to here made with Synth beforehand. The bodies meet, and a woman's voice comes in:
    // "Epic Endgame Cinematic" by cynicmusic (CC0), with a new chord on her eyes (Resources/Twins/Song).
    static AudioClip song;
    public static AudioClip Theme => song != null ? song : song = Resources.Load<AudioClip>("Twins/Song");

    public static void Play(AudioClip clip, Vector3? at, float volume, float pitch = 1f) { SFX.PlayClip(clip, at, volume, pitch); }

    // One a frame while the battle opens; none of them may be made in the middle of a throw.
    static IEnumerable<AudioClip> All() {
        yield return Gold; yield return Silver; yield return Saw; yield return Flare; yield return Lens; yield return Blade; yield return Slice; yield return Tide; yield return Crash;
        yield return Pull; yield return Join; yield return Halo; yield return Bead; yield return Hush; yield return Break; yield return Theme;
    }
    public static IEnumerator WarmUp() { foreach (AudioClip _ in All()) yield return null; }
}

// Plays the piece over the arena's music until it ends (or another song begins).
public class TwinsTheme : MonoBehaviour {
    AudioSource source;
    public float T => source.time;

    public static TwinsTheme Open() {
        TwinsTheme p = new GameObject("[Song of the eclipse]").AddComponent<TwinsTheme>();
        p.source = p.gameObject.AddComponent<AudioSource>();
        p.source.clip = TwinsSounds.Theme;
        p.source.spatialBlend = 0f;
        p.source.priority = 0;
        p.source.volume = Volume;
        Music.TakeOver(p.End);
        p.source.Play();
        return p;
    }

    static float Volume => Mathf.Clamp01(GameSettings.MusicVolume * 1.5f);
    public void Seek(float to) { source.time = Mathf.Min(to, source.clip.length - 0.1f); }
    void End() { source.Stop(); Destroy(gameObject); }
    void OnDestroy() { Music.Release(End); }

    void Update() {
        source.volume = Volume;
        if (TimeFX.Paused) { if (source.isPlaying) source.Pause(); return; }
        if (source.isPlaying) return;
        if (source.time > 0.01f && source.time < source.clip.length - 0.1f) { source.UnPause(); return; }
        if (BattleManager.I != null && BattleManager.I.State != BattleState.Finished) Music.PlayBattle(BattleManager.I.Setup.theme);
        Destroy(gameObject);
    }
}
