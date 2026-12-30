using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

// The Musician's sounds, synthesised the first time each is needed, then kept. His composers play real notes (Moonlight
// Sonata, the 24th Caprice, the Toccata in D minor), moved to G minor, the key of the song they are heard over.
public static class MusicianSounds {
    static readonly Dictionary<string, AudioClip> made = new Dictionary<string, AudioClip>();
    static readonly Wavetable Organ = new Wavetable(1f, 0.85f, 0.45f, 0.6f, 0.12f, 0.3f, 0.06f, 0.34f);
    static readonly Wavetable Violin = new Wavetable(0.8f, 1f, 0.6f, 0.5f, 0.42f, 0.3f, 0.2f, 0.16f, 0.1f, 0.08f);

    delegate Synth Score();

    // The long pieces take a second or two to compute, so that happens on another thread while the battle goes on; here only
    // the finished samples are handed to Unity.
    static readonly Dictionary<string, float[]> ready = new Dictionary<string, float[]>();
    static List<(string name, Score score, float peak)> orders;
    static Task composing;
    public static bool Composing => composing != null && !composing.IsCompleted;

    public static void Prepare() {
        orders = new List<(string, Score, float)>();
        foreach (AudioClip _ in Cathedral()) { }                 // while there is a list, asking for a clip only puts it there
        List<(string name, Score score, float peak)> work = orders;
        orders = null;
        work.RemoveAll(w => made.ContainsKey(w.name));
        if (work.Count == 0) return;
        _ = Wavetables.Strings;                                  // built here, read there
        composing = Task.Run(() => { foreach (var w in work) { float[] d = w.score().Done(w.peak); lock (ready) ready[w.name] = d; } });
    }

    static AudioClip Get(string name, Score score, float peak) {
        if (orders != null) { orders.Add((name, score, peak)); return null; }
        if (made.TryGetValue(name, out AudioClip c) && c != null) return c;
        float[] data;
        lock (ready) ready.TryGetValue(name, out data);
        if (data == null) data = score().Done(peak);
        c = AudioClip.Create("Musician " + name, data.Length, 1, Synth.Rate, false);
        c.SetData(data, 0);
        return made[name] = c;
    }

    static float Hz(float midi) { return 440f * Mathf.Pow(2f, (midi - 69f) / 12f); }

    // ------------------------------------------------------------------ instruments
    static Synth Piano(this Synth s, float at, float midi, float amp, float ring = 1f) {
        float f = Hz(midi), d = ring * Mathf.Lerp(0.75f, 0.28f, Mathf.InverseLerp(36f, 96f, midi));
        s.Partials(at, f, amp, new[] { 1f, 2.002f, 3.006f, 4.014f, 5.03f, 6.05f }, new[] { 1f, 0.55f, 0.32f, 0.2f, 0.12f, 0.07f }, new[] { d, d * 0.75f, d * 0.55f, d * 0.42f, d * 0.3f, d * 0.22f }, 0.0012f, 0.002f);
        return s.Noise(at, 0.03f, amp * 0.18f, Env.Hit(0.0005f, 0.008f), Filter.Band(Mathf.Min(f * 5f, 6000f), 1f));
    }

    static Synth Pipe(this Synth s, float at, float dur, float midi, float amp) {
        float f = Hz(midi);
        s.TableTone(at, dur, f, amp, Env.Gate(0.012f, 0.05f), Organ);
        s.TableTone(at, dur, f * 0.5f, amp * 0.6f, Env.Gate(0.02f, 0.06f), Organ);
        return s.TableTone(at, dur, f * 2.003f, amp * 0.35f, Env.Gate(0.01f, 0.05f), Organ);
    }

    static Synth Bow(this Synth s, float at, float dur, float midi, float amp) {
        s.TableTone(at, dur, Hz(midi), amp, Env.Gate(0.012f, 0.03f), Violin, 6.2f, 0.006f);
        return s.Noise(at, Mathf.Min(dur, 0.05f), amp * 0.2f, Env.Hit(0.002f, 0.015f), Filter.Band(3200f, 1.4f));
    }

    // ------------------------------------------------------------------ in battle
    static readonly float[] keys = { 67f, 70f, 74f };
    public static AudioClip Key(int i) { i = Mathf.Clamp(i, 0, 2); return Get("key" + i, () => new Synth(1.3f, 1200 + i).Piano(0f, keys[i], 0.9f).Piano(0f, keys[i] - 12f, 0.5f).Reverb(0.18f), 0.85f); }
    public static AudioClip Tick => Get("tick", () => new Synth(0.4f, 1204)
        .Partials(0f, 1850f, 0.8f, new[] { 1f, 1.58f, 2.74f }, new[] { 1f, 0.6f, 0.3f }, new[] { 0.035f, 0.025f, 0.015f }).Tone(0f, 0.2f, new Sweep(260f, 110f), 0.7f, Env.Hit(0.001f, 0.05f)), 0.9f);
    public static AudioClip Swell => Get("swell", () => new Synth(1.5f, 1205)
        .TableTone(0f, 1.4f, Hz(43), 0.6f, Env.Swell(0.85f), Wavetables.Strings, 5f, 0.01f).TableTone(0f, 1.4f, Hz(55), 0.6f, Env.Swell(0.88f), Wavetables.Strings, 5.4f, 0.01f)
        .TableTone(0f, 1.4f, Hz(62), 0.5f, Env.Swell(0.9f), Wavetables.Strings, 5.8f, 0.01f).TableTone(0f, 1.4f, Hz(70), 0.5f, Env.Swell(0.92f), Wavetables.Strings, 6f, 0.01f).Reverb(0.2f), 0.9f);
    public static AudioClip Chord => Get("chord", () => new Synth(2f, 1206).Piano(0f, 31, 0.9f, 1.5f).Piano(0f, 43, 0.9f, 1.4f).Piano(0.004f, 50, 0.7f).Piano(0.008f, 55, 0.7f).Piano(0.01f, 58, 0.7f).Piano(0.012f, 66, 0.5f).Saturate(1.6f).Reverb(0.25f), 0.95f);
    public static AudioClip Crash => Get("crash", () => {
        Synth s = new Synth(3f, 1207).Noise(0f, 0.9f, 1f, Env.Hit(0.001f, 0.2f), Filter.Low(new Sweep(5000f, 300f))).Tone(0f, 0.8f, new Sweep(110f, 30f), 1f, Env.Hit(0.001f, 0.2f)).Crackle(0f, 1.2f, 70, 0.7f, 500f, 3500f, 2f, 0.014f);
        for (int i = 0; i < 13; i++) s.Piano(0.002f * i, 29 + i * 4 + i % 3, 0.5f, 1.8f);       // every string at once
        return s.Saturate(1.5f).Reverb(0.22f);
    }, 1f);
    public static AudioClip Fall => Get("fall", () => new Synth(1.1f, 1208).Tone(0f, 1.05f, new Sweep(1500f, 420f), 0.5f, Env.Swell(0.35f), Waveform.Sine, 6f, 0.01f).Noise(0f, 1.05f, 0.35f, Env.Swell(0.9f), Filter.Band(new Sweep(500f, 1500f), 1.5f)), 0.6f);
    public static AudioClip Burn => Get("burn", () => new Synth(1.4f, 1209).Noise(0f, 1.2f, 0.8f, Env.Hit(0.04f, 0.4f), Filter.Band(new Sweep(900f, 2600f), 0.9f)).Crackle(0f, 1.3f, 90, 0.8f, 1200f, 5200f, 1.2f, 0.006f), 0.8f);

    // ------------------------------------------------------------------ in the cathedral
    public static AudioClip Step => Get("step", () => new Synth(0.8f, 1220).Tone(0f, 0.12f, new Sweep(180f, 70f), 0.8f, Env.Hit(0.001f, 0.03f)).Noise(0f, 0.09f, 0.6f, Env.Hit(0.0008f, 0.018f), Filter.Band(1500f, 0.9f)).Reverb(0.35f), 0.7f);
    public static AudioClip Door => Get("door", () => new Synth(3.2f, 1221).Tone(0f, 2.4f, new Sweep(46f, 62f, 40f, 0.5f), 0.8f, Env.Swell(0.4f), Waveform.Saw, 11f, 0.06f, Filter.Low(380f))
        .Noise(0f, 2.6f, 0.5f, Env.Swell(0.45f), Filter.Band(new Sweep(260f, 520f, 200f, 0.5f), 3f)).Tone(2.3f, 0.8f, new Sweep(90f, 34f), 1f, Env.Hit(0.002f, 0.2f)).Noise(2.3f, 0.8f, 0.7f, Env.Hit(0.002f, 0.16f), Filter.Low(900f)).Reverb(0.35f), 0.95f);
    public static AudioClip Bell => Get("bell", () => new Synth(4.5f, 1222).Partials(0f, 98f, 0.9f, new[] { 0.5f, 1f, 1.19f, 1.5f, 2f, 2.51f, 2.66f, 3.01f, 4.16f }, new[] { 0.5f, 1f, 0.7f, 0.4f, 0.6f, 0.3f, 0.25f, 0.2f, 0.12f }, new[] { 0.75f, 0.7f, 0.6f, 0.45f, 0.35f, 0.25f, 0.2f, 0.15f, 0.1f }, 0.002f).Noise(0f, 0.08f, 0.4f, Env.Hit(0.0005f, 0.015f), Filter.Band(2200f, 1f)).Reverb(0.3f), 0.95f);
    public static AudioClip Crumble => Get("crumble", () => new Synth(1.8f, 1223).Noise(0f, 1.6f, 0.9f, Env.Hit(0.01f, 0.4f), Filter.Low(new Sweep(1500f, 200f))).Crackle(0f, 1.5f, 80, 0.9f, 250f, 1600f, 1.5f, 0.02f).Tone(0f, 0.7f, new Sweep(80f, 30f), 0.9f, Env.Hit(0.002f, 0.16f)).Reverb(0.2f), 0.95f);
    public static AudioClip Jump => Get("jump", () => new Synth(0.3f, 1224).Noise(0f, 0.22f, 0.7f, Env.Swell(0.3f), Filter.Band(new Sweep(700f, 2200f), 1.2f)), 0.4f);
    public static AudioClip Dash => Get("dash", () => new Synth(0.5f, 1225).Noise(0f, 0.4f, 1f, Env.Swell(0.2f), Filter.Band(new Sweep(3800f, 700f), 1f)).Tone(0f, 0.3f, new Sweep(420f, 130f), 0.3f, Env.Hit(0.005f, 0.07f)), 0.7f);
    public static AudioClip Blade => Get("blade", () => new Synth(0.8f, 1226).Noise(0f, 0.5f, 0.9f, Env.Swell(0.35f), Filter.Band(new Sweep(1200f, 4800f, 1600f, 0.5f), 2f)).Partials(0.04f, 1980f, 0.3f, new[] { 1f, 1.5f, 2.2f }, new[] { 1f, 0.6f, 0.4f }, new[] { 0.16f, 0.1f, 0.06f }), 0.75f);
    public static AudioClip Jet => Get("jet", () => new Synth(0.9f, 1227).Noise(0f, 0.8f, 1f, Env.Swell(0.18f), Filter.Band(new Sweep(500f, 1700f, 400f, 0.25f), 0.8f)).Tone(0f, 0.4f, new Sweep(120f, 50f), 0.6f, Env.Hit(0.003f, 0.1f)), 0.8f);
    // Something very large and very angry.
    public static AudioClip Roar => Get("roar", () => new Synth(2.4f, 1240).Tone(0f, 2f, new Sweep(62f, 96f, 48f, 0.3f), 0.9f, Env.Swell(0.25f), Waveform.Saw, 31f, 0.2f, Filter.Low(new Sweep(500f, 1500f, 400f, 0.3f), 1.5f))
        .Tone(0f, 2f, new Sweep(93f, 141f, 70f, 0.3f), 0.6f, Env.Swell(0.25f), Waveform.Saw, 27f, 0.24f, Filter.Low(new Sweep(700f, 2100f, 500f, 0.3f), 1.5f)).Noise(0f, 2.1f, 0.8f, Env.Swell(0.28f), Filter.Band(new Sweep(420f, 1100f, 300f, 0.3f), 1.1f)).Wobble(23f, 0.5f).Saturate(2.4f).Reverb(0.3f), 0.95f);
    public static AudioClip Blow => Get("blow", () => new Synth(0.9f, 1228).Pipe(0f, 0.55f, 43, 0.6f).Pipe(0.02f, 0.5f, 50, 0.4f).Noise(0f, 0.6f, 0.5f, Env.Swell(0.2f), Filter.Band(1600f, 0.8f)), 0.7f);

    // Five strings struck one after the other: every ribbon of music.
    public static AudioClip Strum => Get("strum", () => { Synth s = new Synth(1.5f, 1229); float[] n = { 43f, 50f, 55f, 58f, 62f, 67f }; for (int i = 0; i < n.Length; i++) s.Pluck(0.016f * i, Hz(n[i]), 0.7f, 1.1f, 0.75f); return s.Noise(0f, 0.16f, 0.25f, Env.Swell(0.5f), Filter.Band(new Sweep(1200f, 3600f), 1.2f)).Saturate(1.3f).Reverb(0.22f); }, 0.8f);

    public static AudioClip Moonlight => Get("moonlight", () => {
        Synth s = new Synth(6.6f, 1230);
        int[][] bars = { new[] { 62, 67, 70 }, new[] { 62, 67, 70 }, new[] { 62, 67, 70 }, new[] { 62, 67, 70 }, new[] { 63, 67, 70 }, new[] { 63, 68, 72 }, new[] { 62, 66, 72 } };
        float t = 0f;
        for (int b = 0; b < bars.Length; b++) {
            if (b == 0 || b == 4 || b == 5 || b == 6) { int low = b == 0 ? 43 : b == 4 ? 39 : b == 5 ? 36 : 38; s.Piano(t, low, 0.8f, 2.4f); s.Piano(t, low + 12, 0.6f, 2.2f); }
            foreach (int n in bars[b]) { s.Piano(t, n, 0.5f, 1.6f); t += 0.255f; }
        }
        s.Piano(0.255f * 8, 74, 0.8f, 1.8f).Piano(0.255f * 11, 74, 0.6f, 1.2f).Piano(0.255f * 12, 74, 0.8f, 2f).Piano(0.255f * 18, 72, 0.7f, 1.8f);
        return s.Reverb(0.35f, 0.88f);
    }, 0.85f);

    public static AudioClip Caprice => Get("caprice", () => {
        Synth s = new Synth(5.4f, 1231);
        float t = 0f, q = 0.098f;
        void Bar(int a, int up, int mid) { s.Bow(t, q * 2.6f, a, 0.7f); t += q * 3f; s.Bow(t, q, a, 0.6f); t += q; foreach (int n in new[] { a, up, mid, a }) { s.Bow(t, q, n, 0.65f); t += q; } }
        Bar(67, 70, 69); Bar(74, 78, 76); Bar(67, 70, 69); Bar(74, 78, 76);
        int[] run = { 55, 58, 62, 67, 70, 74, 79, 82, 86, 91, 90, 88, 86, 84, 82, 81, 79, 78, 76, 74, 72, 70, 69, 67, 66, 67, 70, 74 };
        foreach (int n in run) { s.Bow(t, q * 0.72f, n, 0.62f); t += q * 0.62f; }
        s.Bow(t, 0.5f, 79, 0.7f).Bow(t, 0.5f, 70, 0.5f);
        return s.Reverb(0.25f);
    }, 0.8f);

    public static AudioClip Toccata => Get("toccata", () => {
        Synth s = new Synth(7f, 1232);
        void Both(float at, float d, int n, float a = 0.5f) { s.Pipe(at, d, n, a); s.Pipe(at, d, n - 12, a * 0.8f); }
        Both(0f, 0.07f, 86); Both(0.07f, 0.07f, 84); Both(0.14f, 0.85f, 86);
        int[] a1 = { 84, 82, 81, 79, 78 };
        for (int i = 0; i < 5; i++) Both(1.15f + 0.1f * i, 0.1f, a1[i]);
        Both(1.65f, 0.8f, 79);
        Both(2.65f, 0.07f, 74); Both(2.72f, 0.07f, 72); Both(2.79f, 0.6f, 74);
        int[] a2 = { 69, 70, 66 };
        for (int i = 0; i < 3; i++) Both(3.45f + 0.13f * i, 0.13f, a2[i]);
        Both(3.84f, 0.5f, 67);
        s.Pipe(4.4f, 2f, 43, 0.6f);                                  // the pedal, and the diminished chord stacked over it
        int[] dim = { 54, 57, 60, 63, 66 };
        for (int i = 0; i < 5; i++) s.Pipe(4.55f + 0.12f * i, 1.3f - 0.12f * i, dim[i], 0.32f);
        foreach (int n in new[] { 55, 59, 62, 67 }) s.Pipe(5.9f, 0.95f, n, 0.34f);
        return s.Reverb(0.4f, 0.9f);
    }, 0.85f);

    public static void Play(AudioClip clip, Vector3? pos, float volume, float pitch = 1f) { SFX.PlayClip(clip, pos, volume, pitch); }

    // In battle from the start; the cathedral's are built while its first scene plays (one a frame, see CathedralFinale).
    public static void WarmUp() { _ = Key(0); _ = Key(1); _ = Key(2); _ = Tick; _ = Swell; _ = Chord; _ = Crash; _ = Fall; _ = Burn; }

    public static IEnumerable<AudioClip> Cathedral() {
        yield return Step; yield return Door; yield return Bell; yield return Crumble; yield return Jump; yield return Dash; yield return Blade;
        yield return Jet; yield return Blow; yield return Strum; yield return Roar; yield return Moonlight; yield return Caprice; yield return Toccata;
    }
}
