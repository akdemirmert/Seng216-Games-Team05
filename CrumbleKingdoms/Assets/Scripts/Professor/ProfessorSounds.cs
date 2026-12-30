using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The Professor's sounds, synthesised the first time each is needed, then kept; and the piece he rises to.
public static class ProfessorSounds {
    static readonly Dictionary<string, AudioClip> made = new Dictionary<string, AudioClip>();
    static AudioClip Get(string name, Func<Synth> make, float level) {
        if (made.TryGetValue(name, out AudioClip c) && c != null) return c;
        float[] d = make().Done(level);
        c = AudioClip.Create("Professor " + name, d.Length, 1, Synth.Rate, false);
        c.SetData(d, 0);
        return made[name] = c;
    }

    public static AudioClip Paper => Get("paper", () => new Synth(0.45f, 2101).Noise(0f, 0.14f, 0.8f, Env.Hit(0.004f, 0.04f), Filter.High(2600f)).Noise(0.05f, 0.3f, 0.6f, Env.Swell(0.3f), Filter.Band(new Sweep(3200f, 1500f), 1.4f))
        .Crackle(0f, 0.3f, 30, 0.5f, 2200f, 6000f), 0.7f);
    // "Vi-yup": the sheet takes off.
    public static AudioClip Dash => Get("dash", () => new Synth(0.55f, 2102).Tone(0f, 0.12f, new Sweep(420f, 1900f), 0.55f, Env.Swell(0.7f), Waveform.Triangle).Tone(0.1f, 0.3f, new Sweep(2300f, 700f), 0.5f, Env.Hit(0.004f, 0.08f), Waveform.Triangle)
        .Noise(0.04f, 0.42f, 1f, Env.Swell(0.2f), Filter.Band(new Sweep(5200f, 900f), 1.6f)), 0.9f);
    // Many small legs.
    public static AudioClip Skitter => Get("skitter", () => new Synth(1f, 2103).Crackle(0f, 0.9f, 90, 1f, 2600f, 6500f, 1f, 0.006f).Pings(0f, 0.8f, 26, 0.35f, 900f, 2200f, 0.02f, 1f).Noise(0f, 0.12f, 0.6f, Env.Hit(0.002f, 0.03f), Filter.Band(1600f, 1.2f)), 0.8f);
    public static AudioClip Bite => Get("bite", () => new Synth(0.35f, 2104).Tone(0f, 0.09f, new Sweep(1700f, 240f), 0.7f, Env.Hit(0.001f, 0.03f), Waveform.Square).Tone(0.07f, 0.12f, 98f, 0.6f, Env.Hit(0.001f, 0.05f), Waveform.Square).Noise(0f, 0.12f, 0.8f, Env.Hit(0.001f, 0.025f), Filter.High(1800f)), 0.8f);
    public static AudioClip Fork => Get("fork", () => new Synth(0.4f, 2116).Tone(0f, 0.09f, 660f, 0.6f, Env.Hit(0.001f, 0.05f), Waveform.Square).Tone(0.07f, 0.2f, 990f, 0.6f, Env.Hit(0.001f, 0.07f), Waveform.Square).Tone(0f, 0.2f, new Sweep(160f, 60f), 0.8f, Env.Hit(0.001f, 0.06f)), 0.75f);
    // The system beeps, then holds one ugly note.
    public static AudioClip Panic => Get("panic", () => new Synth(1.2f, 2117).Tone(0f, 0.16f, 880f, 0.6f, Env.Hit(0.001f, 0.12f), Waveform.Square).Tone(0.17f, 0.85f, 233f, 0.55f, Env.Hit(0.002f, 0.5f), Waveform.Square).Tone(0.17f, 0.85f, 247f, 0.5f, Env.Hit(0.002f, 0.5f), Waveform.Square)
        .Tone(0f, 0.6f, new Sweep(90f, 34f), 1f, Env.Hit(0.001f, 0.2f)), 0.85f);
    public static AudioClip Grab => Get("grab", () => new Synth(0.6f, 2105).Noise(0f, 0.07f, 1f, Env.Hit(0.001f, 0.02f), Filter.Band(1300f, 0.8f)).Tone(0f, 0.4f, new Sweep(150f, 48f), 1f, Env.Hit(0.001f, 0.12f)).Noise(0f, 0.25f, 0.5f, Env.Hit(0.001f, 0.06f), Filter.Low(700f)), 0.95f);
    public static AudioClip Crush => Get("crush", () => new Synth(0.9f, 2106).Noise(0f, 0.06f, 1f, Env.Hit(0.001f, 0.015f), Filter.High(1500f)).Crackle(0f, 0.5f, 60, 1f, 500f, 3200f).Tone(0f, 0.5f, new Sweep(120f, 34f), 1f, Env.Hit(0.001f, 0.15f))
        .Pings(0.02f, 0.3f, 10, 0.4f, 1800f, 5000f, 0.07f), 0.95f);
    public static AudioClip Whoosh => Get("whoosh", () => new Synth(0.7f, 2107).Noise(0f, 0.65f, 1f, Env.Swell(0.45f), Filter.Band(new Sweep(260f, 1500f), 1.2f)).Tone(0f, 0.6f, new Sweep(50f, 110f), 0.5f, Env.Swell(0.5f)), 0.85f);
    public static AudioClip Boil => Get("boil", () => new Synth(3f, 2108).Noise(0f, 2.9f, 1f, Env.Swell(0.75f), Filter.Low(new Sweep(130f, 420f))).Tone(0f, 2.9f, new Sweep(27f, 44f), 0.9f, Env.Swell(0.8f), Waveform.Saw, 0f, 0f, Filter.Low(160f))
        .Crackle(0.2f, 2.6f, 70, 0.35f, 200f, 900f), 0.9f);
    public static AudioClip Burst => Get("burst", () => new Synth(1.8f, 2109).Noise(0f, 1.6f, 1f, Env.Hit(0.01f, 0.4f), Filter.Low(new Sweep(5200f, 500f))).Tone(0f, 0.9f, new Sweep(90f, 28f), 1f, Env.Hit(0.002f, 0.28f)).Noise(0.2f, 1.3f, 0.4f, Env.Hit(0.1f, 0.5f), Filter.High(2500f)).Reverb(0.2f), 0.95f);
    public static AudioClip Dig => Get("dig", () => new Synth(1f, 2110).Noise(0f, 0.7f, 1f, Env.Hit(0.004f, 0.2f), Filter.Low(new Sweep(1200f, 260f))).Crackle(0f, 0.8f, 80, 0.9f, 180f, 1500f).Tone(0f, 0.7f, new Sweep(70f, 30f), 1f, Env.Hit(0.004f, 0.22f)), 0.95f);
    public static AudioClip Rock => Get("rock", () => new Synth(1.3f, 2111).Tone(0f, 0.9f, new Sweep(105f, 26f), 1f, Env.Hit(0.001f, 0.28f)).Noise(0f, 0.4f, 1f, Env.Hit(0.001f, 0.09f), Filter.Low(2200f)).Crackle(0.02f, 0.9f, 70, 0.8f, 250f, 2000f), 0.95f);
    public static AudioClip Clap => Get("clap", () => new Synth(2.4f, 2112).Noise(0f, 0.05f, 1f, Env.Hit(0.0005f, 0.012f), Filter.High(900f)).Noise(0f, 1.8f, 1f, Env.Hit(0.001f, 0.35f), Filter.Low(new Sweep(3800f, 160f))).Tone(0f, 1.6f, new Sweep(78f, 22f), 1f, Env.Hit(0.001f, 0.5f)).Saturate(2.2f).Reverb(0.35f, 0.9f), 0.97f);
    public static AudioClip Moon => Get("moon", () => new Synth(2.6f, 2113).Tone(0f, 2.2f, new Sweep(70f, 19f), 1f, Env.Hit(0.001f, 0.7f)).Noise(0f, 1.8f, 1f, Env.Hit(0.001f, 0.45f), Filter.Low(new Sweep(3000f, 120f))).Crackle(0.05f, 2f, 130, 0.7f, 120f, 1400f).Saturate(1.8f).Reverb(0.3f, 0.9f), 0.97f);
    public static AudioClip Ting => Get("ting", () => new Synth(2.2f, 2114).Partials(0f, 2093f, 0.8f, new[] { 1f, 1.5f, 2.01f, 3.2f }, new[] { 1f, 0.4f, 0.5f, 0.2f }, new[] { 0.6f, 0.4f, 0.35f, 0.15f }).Reverb(0.3f), 0.6f);

    // What he rises to: eight dark seconds of drums under water, then (at Drop) a cowbell nobody can argue with. It goes on for a minute after the scene:
    // an answer to the bells, under water once more, then all of it. Made with Synth beforehand (Resources/Professor/Song).
    public const float Drop = 5.54f, Beat = 60f / 130f;
    static AudioClip song;
    public static AudioClip Theme => song != null ? song : song = Resources.Load<AudioClip>("Professor/Song");

    public static void Play(AudioClip clip, Vector3? at, float volume, float pitch = 1f) { SFX.PlayClip(clip, at, volume, pitch); }
    // One a frame while the battle opens; none of them may be made in the middle of a scene.
    public static IEnumerable<AudioClip> All() {
        yield return Paper; yield return Dash; yield return Skitter; yield return Bite; yield return Fork; yield return Panic; yield return Grab; yield return Crush; yield return Whoosh; yield return Boil;
        yield return Burst; yield return Ting; yield return Theme; yield return Dig; yield return Rock; yield return Clap; yield return Moon;
    }
    public static IEnumerator WarmUp() { foreach (AudioClip _ in All()) yield return null; }
}

// Plays his theme over the arena's music until it ends (or another song begins).
public class ProfessorTheme : MonoBehaviour {
    AudioSource source;
    float t;

    public static ProfessorTheme Open() {
        ProfessorTheme p = new GameObject("[Professor's theme]").AddComponent<ProfessorTheme>();
        p.source = p.gameObject.AddComponent<AudioSource>();
        p.source.clip = ProfessorSounds.Theme;
        p.source.spatialBlend = 0f;
        p.source.priority = 0;
        p.source.volume = p.Volume;
        Music.TakeOver(p.End);
        p.source.Play();
        return p;
    }

    float Volume => Mathf.Clamp01(GameSettings.MusicVolume * 1.5f);

    public void Seek(float to) { t = to; source.time = Mathf.Min(to, source.clip.length - 0.1f); }

    void End() { source.Stop(); Destroy(gameObject); }
    void OnDestroy() { Music.Release(End); }

    void Update() {
        source.volume = Volume;
        if (TimeFX.Paused) { if (source.isPlaying) source.Pause(); return; }
        if (!source.isPlaying) source.UnPause();
        t += Time.unscaledDeltaTime;
        if (t < source.clip.length) return;
        if (BattleManager.I != null && BattleManager.I.State != BattleState.Finished) Music.PlayBattle(BattleManager.I.Setup.theme);
        Destroy(gameObject);
    }
}
