using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The Lovers' sounds: paper, glass, silk and hooves, synthesised once and kept.
public static class LoversSounds {
    static readonly Dictionary<string, AudioClip> made = new Dictionary<string, AudioClip>();
    static AudioClip Get(string name, Func<Synth> make, float level) {
        if (made.TryGetValue(name, out AudioClip c) && c != null) return c;
        float[] d = make().Done(level);
        c = AudioClip.Create("Lovers " + name, d.Length, 1, Synth.Rate, false);
        c.SetData(d, 0);
        return made[name] = c;
    }

    static readonly float[] Glass = { 1f, 2.76f, 5.4f, 8.9f }, Bell = { 1f, 2f, 3.01f, 4.2f };
    static Synth Note(this Synth s, float at, float f, float amp) { return s.Partials(at, f, amp, Glass, new[] { 1f, 0.3f, 0.16f, 0.06f }, new[] { 0.55f, 0.2f, 0.09f, 0.04f }); }

    public static AudioClip Paper => Get("paper", () => new Synth(0.7f, 4101).Crackle(0f, 0.5f, 46, 0.9f, 1800f, 7000f, 1.1f, 0.006f).Noise(0.05f, 0.4f, 0.35f, Env.Swell(0.3f), Filter.Band(new Sweep(1800f, 4200f), 1.4f)), 0.5f);
    public static AudioClip Flutter => Get("flutter", () => new Synth(1.1f, 4102).Noise(0f, 1f, 1f, Env.Swell(0.3f), Filter.Band(new Sweep(900f, 2600f), 1.2f)).Tremolo(17f, 0.9f).Pings(0.05f, 0.9f, 16, 0.25f, 2200f, 5200f, 0.07f, 1f), 0.5f);
    public static AudioClip Snip => Get("snip", () => new Synth(0.3f, 4103).Noise(0f, 0.09f, 1f, Env.Hit(0.001f, 0.02f), Filter.High(4200f)).Tone(0f, 0.2f, new Sweep(2900f, 2300f), 0.3f, Env.Hit(0.001f, 0.04f)), 0.4f);
    public static AudioClip Open => Get("open", () => new Synth(1.2f, 4104).Noise(0f, 0.35f, 1f, Env.Swell(0.75f), Filter.Low(new Sweep(500f, 2400f))).Noise(0.3f, 0.3f, 0.9f, Env.Hit(0.002f, 0.06f), Filter.Band(700f, 1f)).Note(0.32f, 1174.7f, 0.35f).Note(0.4f, 1760f, 0.25f), 0.7f);
    public static AudioClip Drop => Get("drop", () => new Synth(0.7f, 4105).Note(0f, 2349.3f, 0.6f).Noise(0f, 0.1f, 0.6f, Env.Hit(0.001f, 0.025f), Filter.Band(3000f, 1.2f)), 0.42f);
    // the first bars of their waltz, as a music box plays it
    public const float TuneBeat = 0.36f;
    public static AudioClip Tune => Get("tune", () => {
        Synth s = new Synth(4.4f, 4106);
        float[,] n = { { 0f, 739.99f }, { 2f, 659.26f }, { 3f, 659.26f }, { 4f, 554.37f }, { 5f, 440f }, { 6f, 587.33f }, { 8f, 739.99f }, { 9f, 880f } };      // the beat, the note
        for (int i = 0; i < n.GetLength(0); i++) s.Note(TuneBeat * n[i, 0], n[i, 1] * 2f, 0.6f);
        for (int b = 0; b < 11; b++) { s.Note(TuneBeat * b, new[] { 293.66f, 440f, 440f, 277.18f, 440f, 440f, 246.94f, 369.99f, 369.99f, 369.99f, 440f }[b] * 2f, b % 3 == 0 ? 0.35f : 0.2f); s.Noise(TuneBeat * b, 0.03f, 0.12f, Env.Hit(0.001f, 0.008f), Filter.High(3000f)); }
        return s.Reverb(0.25f);
    }, 0.62f);
    public static AudioClip Creep => Get("creep", () => new Synth(1.6f, 4107).Crackle(0f, 1.4f, 60, 1f, 300f, 1500f, 0.8f, 0.012f).Noise(0f, 1.4f, 0.4f, Env.Swell(0.5f), Filter.Band(new Sweep(240f, 700f), 2f)), 0.6f);
    public static AudioClip Squeeze => Get("squeeze", () => new Synth(0.6f, 4108).Tone(0f, 0.4f, new Sweep(120f, 60f), 0.8f, Env.Hit(0.01f, 0.12f)).Crackle(0f, 0.4f, 30, 1f, 500f, 2600f, 1.4f, 0.008f), 0.7f);
    public static AudioClip Bloom => Get("bloom", () => new Synth(1.8f, 4109).Noise(0f, 0.5f, 0.6f, Env.Hit(0.02f, 0.1f), Filter.Low(new Sweep(3000f, 400f))).Tone(0f, 0.6f, new Sweep(150f, 48f), 0.9f, Env.Hit(0.002f, 0.15f)).Note(0f, 1174.7f, 0.4f).Note(0.06f, 1480f, 0.35f).Note(0.12f, 1760f, 0.35f).Note(0.18f, 2349.3f, 0.3f), 0.75f);
    public static AudioClip Cut => Get("cut", () => new Synth(0.9f, 4110).Noise(0f, 0.26f, 1f, Env.Swell(0.35f), Filter.Band(new Sweep(1500f, 6500f), 1.8f)).Partials(0.08f, 1318.5f, 0.35f, Bell, new[] { 1f, 0.5f, 0.3f, 0.15f }, new[] { 0.3f, 0.2f, 0.1f, 0.05f }), 0.6f);
    public static AudioClip Shine => Get("shine", () => new Synth(2.4f, 4111).Tone(0f, 0.8f, new Sweep(95f, 34f), 1f, Env.Hit(0.001f, 0.25f)).Noise(0f, 0.8f, 0.7f, Env.Hit(0.002f, 0.16f), Filter.Low(new Sweep(6000f, 500f))).Note(0f, 587.33f, 0.4f).Note(0f, 880f, 0.35f).Note(0f, 1174.7f, 0.35f).Note(0.05f, 1480f, 0.3f).Reverb(0.25f), 0.85f);
    public static AudioClip Hooves => Get("hooves", () => {
        Synth s = new Synth(1.7f, 4112);
        for (int i = 0; i < 4; i++) for (int k = 0; k < 3; k++) { float at = 0.4f * i + new[] { 0f, 0.11f, 0.2f }[k]; s.Tone(at, 0.14f, new Sweep(150f, 70f), 0.9f, Env.Hit(0.001f, 0.035f)).Noise(at, 0.1f, 0.6f, Env.Hit(0.001f, 0.015f), Filter.Band(900f, 1f)); }
        return s;
    }, 0.6f);
    public static AudioClip Crash => Get("crash", () => new Synth(1.4f, 4113).Tone(0f, 0.8f, new Sweep(110f, 30f), 1f, Env.Hit(0.001f, 0.18f)).Noise(0f, 0.9f, 1f, Env.Hit(0.001f, 0.12f), Filter.Low(new Sweep(5200f, 300f))).Crackle(0.02f, 0.9f, 30, 0.6f, 400f, 3000f), 0.85f);
    public static AudioClip Ward => Get("ward", () => new Synth(2.4f, 4114).Partials(0f, 220f, 0.7f, Bell, new[] { 1f, 0.7f, 0.4f, 0.2f }, new[] { 1f, 0.8f, 0.4f, 0.2f }, 0.004f, 0.02f).Partials(0.05f, 330f, 0.4f, Bell, new[] { 1f, 0.5f, 0.3f, 0.1f }, new[] { 0.9f, 0.6f, 0.3f, 0.2f }).Noise(0f, 0.5f, 0.3f, Env.Swell(0.4f), Filter.Band(1200f, 1f)), 0.7f);
    public static AudioClip Stamp => Get("stamp", () => new Synth(0.9f, 4115).Tone(0f, 0.4f, new Sweep(130f, 44f), 1f, Env.Hit(0.001f, 0.1f)).Noise(0f, 0.2f, 0.7f, Env.Hit(0.001f, 0.04f), Filter.Low(2200f)).Note(0f, 1760f, 0.4f), 0.75f);
    public static AudioClip Heart => Get("heart", () => new Synth(0.9f, 4116).Tone(0f, 0.3f, new Sweep(85f, 42f), 1f, Env.Hit(0.006f, 0.08f)).Tone(0.2f, 0.4f, new Sweep(72f, 36f), 0.85f, Env.Hit(0.006f, 0.1f)).Noise(0f, 0.1f, 0.2f, Env.Hit(0.002f, 0.02f), Filter.Low(700f)), 0.95f);
    public static AudioClip Lullaby => Get("lullaby", () => { Synth s = new Synth(3.4f, 4117); float[] n = { 880f, 1108.7f, 880f, 739.99f, 880f, 587.33f }; for (int i = 0; i < 6; i++) s.Note(0.45f * i, n[i], 0.6f); return s.Reverb(0.3f); }, 0.6f);
    public static AudioClip Draw => Get("draw", () => new Synth(1.6f, 4118).Noise(0f, 1.4f, 0.4f, Env.Swell(0.9f), Filter.Band(new Sweep(300f, 1700f), 3f)).Tone(0f, 1.4f, new Sweep(146.8f, 293.7f), 0.5f, Env.Swell(0.92f), Waveform.Saw, 0f, 0f, Filter.Low(new Sweep(500f, 2200f))).Crackle(0f, 1.3f, 14, 0.4f, 400f, 1200f, 0.8f, 0.01f), 0.6f);
    public static AudioClip Loose => Get("loose", () => new Synth(2f, 4119).Pluck(0f, 146.8f, 1f, 1.2f, 0.9f).Noise(0f, 0.6f, 1f, Env.Hit(0.001f, 0.1f), Filter.Band(new Sweep(4200f, 900f), 1f)).Tone(0f, 0.9f, new Sweep(100f, 32f), 1f, Env.Hit(0.001f, 0.2f)).Note(0f, 1174.7f, 0.4f).Note(0f, 1760f, 0.3f), 0.9f);
    public static AudioClip Waltz => Get("waltz", () => {                // a bar and a half of strings: one, two, three
        Synth s = new Synth(2.6f, 4120);
        for (int i = 0; i < 6; i++) { s.TableTone(0.4f * i, 0.36f, i % 3 == 0 ? 146.8f : 293.7f, i % 3 == 0 ? 0.8f : 0.4f, Env.Gate(0.02f, 0.12f), Wavetables.Strings); if (i % 3 != 0) s.TableTone(0.4f * i, 0.3f, 370f, 0.35f, Env.Gate(0.02f, 0.12f), Wavetables.Strings); }
        s.TableTone(0f, 1.15f, 740f, 0.35f, Env.Gate(0.05f, 0.2f), Wavetables.Strings).TableTone(1.2f, 1.1f, 880f, 0.35f, Env.Gate(0.05f, 0.2f), Wavetables.Strings);
        return s.Reverb(0.25f);
    }, 0.6f);
    public static AudioClip Pit => Get("pit", () => new Synth(0.35f, 4121).Tone(0f, 0.12f, new Sweep(900f, 240f), 1f, Env.Hit(0.0008f, 0.02f)).Noise(0f, 0.05f, 0.4f, Env.Hit(0.0005f, 0.006f), Filter.High(2500f)), 0.8f);
    public static AudioClip Chime => Get("chime", () => new Synth(1.6f, 4122).Note(0f, 1174.7f, 0.5f).Note(0.09f, 1480f, 0.45f).Note(0.18f, 1760f, 0.45f), 0.55f);
    public static AudioClip Whoosh => Get("whoosh", () => new Synth(1f, 4123).Noise(0f, 0.9f, 1f, Env.Swell(0.4f), Filter.Band(new Sweep(400f, 1600f), 1.1f)), 0.6f);

    public static void Play(AudioClip clip, Vector3? at, float volume, float pitch = 1f) { SFX.PlayClip(clip, at, volume, pitch); }

    // One a frame while the battle opens; none of them may be made in the middle of a throw.
    static IEnumerable<AudioClip> All() {
        yield return Paper; yield return Flutter; yield return Snip; yield return Open; yield return Drop; yield return Tune; yield return Creep; yield return Squeeze; yield return Bloom; yield return Cut; yield return Shine; yield return Hooves;
        yield return Crash; yield return Ward; yield return Stamp; yield return Heart; yield return Lullaby; yield return Draw; yield return Loose; yield return Waltz; yield return Pit; yield return Chime; yield return Whoosh;
    }
    public static IEnumerator WarmUp() { foreach (AudioClip _ in All()) yield return null; }
}
