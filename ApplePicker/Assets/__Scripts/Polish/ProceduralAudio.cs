using UnityEngine;

// Art & feedback pass (not in the textbook): the game's few sound effects are
// synthesised at start-up, so the project needs no audio files.
public static class ProceduralAudio {
    const int RATE = 44100;

    delegate float Wave(float t, float dur);

    static AudioClip Make(string name, float dur, Wave wave) {
        int n = Mathf.CeilToInt(dur * RATE);
        float[] data = new float[n];
        for (int i = 0; i < n; i++) {
            data[i] = Mathf.Clamp(wave(i / (float)RATE, dur), -1f, 1f);
        }
        AudioClip clip = AudioClip.Create(name, n, 1, RATE, false);
        clip.SetData(data, 0);
        return clip;
    }

    // Bright rising "pop" for a caught apple
    public static AudioClip Pop() {
        return Make("Pop", 0.16f, (t, d) => {
            float f = Mathf.Lerp(520f, 1180f, t / d);
            float env = Mathf.Exp(-t * 28f) * Mathf.Min(1f, t * 400f);
            return 0.55f * env * (Mathf.Sin(2f * Mathf.PI * f * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * f * t));
        });
    }

    // Low, soft "thud" for a missed apple
    public static AudioClip Thud() {
        System.Random rng = new System.Random(7);
        return Make("Thud", 0.38f, (t, d) => {
            float f = Mathf.Lerp(150f, 55f, t / d);
            float env = Mathf.Exp(-t * 11f) * Mathf.Min(1f, t * 300f);
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 40f);
            return 0.7f * env * Mathf.Sin(2f * Mathf.PI * f * t) + 0.25f * noise;
        });
    }

    // Two-note chime for a new best score
    public static AudioClip Chime() {
        return Make("Chime", 0.7f, (t, d) => {
            float a = Mathf.Sin(2f * Mathf.PI * 1046.5f * t) * Mathf.Exp(-t * 6f);
            float t2 = Mathf.Max(0f, t - 0.12f);
            float b = t > 0.12f ? Mathf.Sin(2f * Mathf.PI * 1318.5f * t2) * Mathf.Exp(-t2 * 5f) : 0f;
            return 0.32f * (a + b);
        });
    }

    // Short "blip" when a run starts
    public static AudioClip Blip() {
        return Make("Blip", 0.12f, (t, d) => {
            float env = Mathf.Exp(-t * 30f) * Mathf.Min(1f, t * 400f);
            return 0.4f * env * Mathf.Sin(2f * Mathf.PI * 880f * t);
        });
    }
}
