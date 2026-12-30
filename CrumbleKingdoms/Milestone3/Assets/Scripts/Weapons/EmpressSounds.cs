using UnityEngine;

// The Empress's sounds, synthesised like the rest of the game's the first time each is needed, then kept.
public static class EmpressSounds {
    static AudioClip vial, rot, beam, cut, eyeOpen, zap, pop, raise, dive, slam, absorb, block, seize, heart, rise, whisper, shing, shatter;

    public static AudioClip Vial => vial != null ? vial : vial = Make("vial", new Synth(0.9f, 1101)
        .Noise(0f, 0.12f, 0.8f, Env.Hit(0.001f, 0.03f), Filter.High(3200f))
        .Pings(0f, 0.22f, 16, 0.5f, 2600f, 7200f, 0.06f)
        .Noise(0.04f, 0.8f, 0.5f, Env.Hit(0.04f, 0.28f), Filter.Band(new Sweep(1400f, 500f), 1.2f))
        .Crackle(0.1f, 0.7f, 60, 0.5f, 400f, 1500f, 1.4f, 0.012f).Done(0.8f));
    public static AudioClip Rot => rot != null ? rot : rot = Make("rot", new Synth(0.8f, 1102)
        .Crackle(0f, 0.7f, 70, 0.8f, 260f, 1300f, 1.3f, 0.02f)
        .Noise(0f, 0.7f, 0.35f, Env.Swell(0.2f), Filter.Band(new Sweep(900f, 350f), 1.5f)).Done(0.6f));
    public static AudioClip Beam => beam != null ? beam : beam = Make("beam", new Synth(0.9f, 1103)
        .Tone(0f, 0.7f, new Sweep(1900f, 240f), 0.6f, Env.Hit(0.003f, 0.22f), Waveform.Saw, 0f, 0f, Filter.Low(new Sweep(6000f, 900f), 2f))
        .TableTone(0f, 0.8f, 880f, 0.35f, Env.Hit(0.01f, 0.35f), Wavetables.Choir, 6f, 0.01f)
        .TableTone(0f, 0.8f, 1320f, 0.25f, Env.Hit(0.01f, 0.3f), Wavetables.Choir, 7f, 0.01f)
        .Noise(0f, 0.3f, 0.4f, Env.Hit(0.002f, 0.08f), Filter.High(2500f)).Reverb(0.2f).Done(0.85f));
    public static AudioClip Cut => cut != null ? cut : cut = Make("cut", new Synth(0.6f, 1104)
        .Noise(0f, 0.2f, 0.9f, Env.Swell(0.7f), Filter.Band(new Sweep(1800f, 6500f), 2f))
        .Tone(0.12f, 0.3f, new Sweep(3100f, 2600f), 0.3f, Env.Hit(0.001f, 0.1f), Waveform.Triangle)
        .Noise(0.17f, 0.35f, 0.8f, Env.Hit(0.002f, 0.09f), Filter.Low(new Sweep(1400f, 300f))).Done(0.75f));
    public static AudioClip EyeOpen => eyeOpen != null ? eyeOpen : eyeOpen = Make("eye open", new Synth(1.1f, 1105)
        .Noise(0f, 0.35f, 0.6f, Env.Swell(0.6f), Filter.Band(new Sweep(300f, 1100f), 2.5f))
        .Crackle(0.05f, 0.4f, 34, 0.6f, 500f, 1900f, 1.1f, 0.012f)
        .TableTone(0.2f, 0.9f, new Sweep(196f, 185f), 0.6f, Env.Swell(0.3f), Wavetables.Choir, 4f, 0.02f)
        .TableTone(0.2f, 0.9f, new Sweep(277f, 262f), 0.45f, Env.Swell(0.35f), Wavetables.Choir, 5f, 0.02f).Reverb(0.3f).Done(0.8f));
    public static AudioClip Zap => zap != null ? zap : zap = Make("zap", new Synth(0.6f, 1106)
        .Tone(0f, 0.4f, new Sweep(2600f, 160f), 0.8f, Env.Hit(0.001f, 0.12f), Waveform.Square, 0f, 0f, Filter.Low(new Sweep(7000f, 600f), 1.5f))
        .Noise(0f, 0.5f, 0.7f, Env.Hit(0.001f, 0.12f), Filter.Band(new Sweep(3000f, 500f))).Done(0.85f));
    public static AudioClip Pop => pop != null ? pop : pop = Make("pop", new Synth(0.5f, 1107)
        .Tone(0f, 0.16f, new Sweep(210f, 780f), 0.9f, Env.Hit(0.002f, 0.045f))                         // "pit"
        .Noise(0f, 0.05f, 0.5f, Env.Hit(0.001f, 0.01f), Filter.High(2000f))
        .Noise(0.03f, 0.45f, 0.5f, Env.Swell(0.15f), Filter.Band(new Sweep(1500f, 220f), 1.6f)).Done(0.85f));
    public static AudioClip Raise => raise != null ? raise : raise = Make("raise", new Synth(1.2f, 1108)
        .TableTone(0f, 1.1f, new Sweep(52f, 78f), 0.9f, Env.Swell(0.6f), Wavetables.Strings, 3f, 0.02f)
        .TableTone(0f, 1.1f, new Sweep(73.4f, 110f), 0.6f, Env.Swell(0.6f), Wavetables.Strings, 3.6f, 0.02f)
        .Noise(0f, 1.1f, 0.35f, Env.Swell(0.75f), Filter.Band(new Sweep(200f, 1800f), 2f)).Reverb(0.2f).Done(0.8f));
    public static AudioClip Dive => dive != null ? dive : dive = Make("dive", new Synth(0.7f, 1109)
        .Noise(0f, 0.6f, 1f, Env.Swell(0.75f), Filter.Band(new Sweep(400f, 4200f), 1.4f))
        .Tone(0f, 0.6f, new Sweep(900f, 140f), 0.5f, Env.Swell(0.6f), Waveform.Saw, 0f, 0f, Filter.Low(1800f)).Done(0.8f));
    public static AudioClip Slam => slam != null ? slam : slam = Make("slam", new Synth(1.8f, 1110)
        .Tone(0f, 1.4f, new Sweep(120f, 26f), 1f, Env.Hit(0.002f, 0.35f))
        .Tone(0f, 0.5f, new Sweep(210f, 48f), 0.8f, Env.Hit(0.001f, 0.1f), Waveform.Triangle)
        .Noise(0f, 1.6f, 0.9f, Env.Hit(0.002f, 0.4f), Filter.Low(new Sweep(5200f, 160f)))
        .Crackle(0.05f, 1.2f, 60, 0.6f, 300f, 2000f, 1.8f, 0.02f).Saturate(1.8f).Reverb(0.15f).Done(0.98f));
    public static AudioClip Absorb => absorb != null ? absorb : absorb = Make("absorb", new Synth(1.2f, 1111)
        .Noise(0f, 0.95f, 0.8f, Env.Swell(0.88f), Filter.Band(new Sweep(250f, 2600f), 2f))
        .Tone(0f, 0.95f, new Sweep(60f, 240f), 0.6f, Env.Swell(0.9f), Waveform.Saw, 0f, 0f, Filter.Low(700f))
        .Tone(0.92f, 0.28f, new Sweep(150f, 45f), 1f, Env.Hit(0.002f, 0.09f)).Done(0.85f));
    public static AudioClip Block => block != null ? block : block = Make("block", new Synth(0.8f, 1112)
        .Tone(0f, 0.6f, new Sweep(190f, 90f), 0.9f, Env.Hit(0.001f, 0.12f))
        .Partials(0f, 420f, 0.5f, new[] { 1f, 1.52f, 2.31f, 3.4f }, new[] { 1f, 0.6f, 0.5f, 0.3f }, new[] { 0.3f, 0.22f, 0.15f, 0.1f }).Reverb(0.2f).Done(0.8f));
    public static AudioClip Seize => seize != null ? seize : seize = Make("seize", new Synth(0.9f, 1113)
        .Noise(0f, 0.45f, 1f, Env.Swell(0.85f), Filter.Band(new Sweep(600f, 3600f), 1.2f))
        .Tone(0.42f, 0.4f, new Sweep(160f, 50f), 1f, Env.Hit(0.001f, 0.1f))
        .Noise(0.42f, 0.4f, 0.8f, Env.Hit(0.001f, 0.09f), Filter.Low(1600f)).Done(0.9f));
    public static AudioClip Heart => heart != null ? heart : heart = Make("heart", new Synth(0.9f, 1114)
        .Tone(0f, 0.35f, new Sweep(78f, 34f), 1f, Env.Hit(0.006f, 0.09f))
        .Tone(0.27f, 0.4f, new Sweep(66f, 30f), 0.75f, Env.Hit(0.006f, 0.1f))
        .Noise(0f, 0.12f, 0.25f, Env.Hit(0.002f, 0.03f), Filter.Low(400f)).Done(0.95f));
    public static AudioClip Rise => rise != null ? rise : rise = Make("rise", new Synth(3.2f, 1115)
        .Tone(0f, 3f, new Sweep(90f, 20f), 1f, Env.Hit(0.002f, 0.9f))
        .Noise(0f, 2.6f, 1f, Env.Hit(0.002f, 0.6f), Filter.Low(new Sweep(9000f, 120f)))
        .TableTone(0f, 2.8f, new Sweep(98f, 92f), 0.6f, Env.Hit(0.01f, 1.1f), Wavetables.Choir, 5f, 0.03f)
        .TableTone(0f, 2.8f, new Sweep(138.6f, 130f), 0.5f, Env.Hit(0.01f, 1.1f), Wavetables.Choir, 4.3f, 0.03f)
        .TableTone(0f, 2.8f, new Sweep(207.6f, 196f), 0.35f, Env.Hit(0.01f, 1f), Wavetables.Choir, 5.7f, 0.03f).Saturate(2.2f).Reverb(0.25f).Done(1f));
    // A blade through the air and the ring it leaves: the "shing" of every cut.
    public static AudioClip Shing => shing != null ? shing : shing = Make("shing", new Synth(1.15f, 1117)
        .Noise(0f, 0.075f, 0.9f, Env.Swell(0.9f), Filter.Band(new Sweep(1800f, 8500f), 1.3f))
        .Noise(0.07f, 0.05f, 1f, Env.Hit(0.0005f, 0.012f), Filter.High(5200f))
        .Noise(0.07f, 0.4f, 0.4f, Env.Hit(0.001f, 0.09f), Filter.Band(new Sweep(9500f, 4200f), 2.4f))
        .Partials(0.07f, 2480f, 0.55f, new[] { 1f, 1.43f, 2.11f, 2.83f, 3.71f }, new[] { 0.7f, 1f, 0.8f, 0.6f, 0.4f }, new[] { 0.5f, 0.42f, 0.3f, 0.2f, 0.13f }, 5f)
        .Tone(0.07f, 0.6f, new Sweep(4700f, 6900f), 0.16f, Env.Hit(0.001f, 0.16f)).Reverb(0.22f).Done(0.8f));
    // The picture goes to pieces: a sheet of glass, a deep thud under it.
    public static AudioClip Shatter => shatter != null ? shatter : shatter = Make("shatter", new Synth(1.9f, 1118)
        .Noise(0f, 0.12f, 1f, Env.Hit(0.0005f, 0.03f), Filter.High(3000f))
        .Pings(0f, 0.9f, 60, 0.7f, 2200f, 9000f, 0.09f, 2f)
        .Crackle(0f, 1.2f, 120, 0.6f, 1500f, 7000f, 2f, 0.006f)
        .Tone(0f, 0.9f, new Sweep(140f, 30f), 0.9f, Env.Hit(0.001f, 0.2f)).Reverb(0.2f).Done(0.9f));
    // Voices under the breath: noise through moving vowels.
    public static AudioClip Whisper => whisper != null ? whisper : whisper = Make("whisper", new Synth(2.6f, 1116)
        .Noise(0f, 2.4f, 0.5f, Env.Swell(0.5f), Filter.Band(new Sweep(1900f, 2700f, 1700f, 0.4f), 5f))
        .Noise(0.1f, 2.3f, 0.5f, Env.Swell(0.6f), Filter.Band(new Sweep(900f, 650f, 1100f, 0.6f), 5f))
        .Noise(0.3f, 2f, 0.35f, Env.Swell(0.4f), Filter.Band(new Sweep(3600f, 4300f, 3300f, 0.5f), 6f))
        .Wobble(9f, 0.85f).Reverb(0.35f).Done(0.7f));

    public static void Play(AudioClip clip, Vector3? pos, float volume, float pitch = 1f) { SFX.PlayClip(clip, pos, volume, pitch); }

    // Builds all the clips at once (an Empress is in this battle), so no scene waits for them.
    public static void WarmUp() {
        _ = Vial; _ = Rot; _ = Beam; _ = Cut; _ = EyeOpen; _ = Zap; _ = Pop; _ = Raise; _ = Dive; _ = Slam; _ = Absorb; _ = Block;
        _ = Seize; _ = Heart; _ = Rise; _ = Whisper; _ = Shing; _ = Shatter;
    }

    static AudioClip Make(string name, float[] data) {
        AudioClip clip = AudioClip.Create("Empress " + name, data.Length, 1, Synth.Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
