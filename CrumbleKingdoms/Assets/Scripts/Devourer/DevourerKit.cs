using System;
using System.Collections.Generic;
using UnityEngine;

// What everything of the Devourer's shares: his shaders, his sculpted body (Resources/Devourer/Titan.bytes), chain links, teeth.
public static class DevourerKit {
    public static readonly Color Ember = new Color(0.95f, 0.64f, 0.235f);
    public static readonly Color GoldHdr = new Color(2.6f, 1.45f, 0.42f), BloodHdr = new Color(3f, 0.5f, 0.16f), VioletHdr = new Color(1.1f, 0.7f, 2.6f);
    public static readonly Color Spark = new Color(1f, 0.6f, 0.22f), BloodSpark = new Color(1f, 0.26f, 0.09f);      // for particles
    public static readonly Color Bone = new Color(0.9f, 0.84f, 0.7f);

    static readonly Dictionary<string, Shader> shaders = new Dictionary<string, Shader>();

    // A new material with one of his shaders (Resources/Devourer). The caller owns it.
    public static Material NewMat(string shader) {
        if (!shaders.TryGetValue(shader, out Shader s) || s == null) shaders[shader] = s = Resources.Load<Shader>("Devourer/" + shader);
        return new Material(s) { name = "Devourer " + shader };
    }

    // ------------------------------------------------------------------ the risen body
    public enum Part { Torso, Skull, Jaw, Upper, Fore }
    static Mesh[] parts;
    public static Mesh Body(Part p) { Load(); return parts[(int)p]; }

    public static void Load() { if (parts == null || parts[0] == null) parts = Read("Titan"); }

    // A file of sculpted meshes (Resources/<folder>/<name>.bytes).
    public static Mesh[] Read(string name, string folder = "Devourer") {
        byte[] b = Resources.Load<TextAsset>(folder + "/" + name).bytes;
        int n = BitConverter.ToInt32(b, 0), at = 4;
        Mesh[] read = new Mesh[n];
        for (int m = 0; m < n; m++) {
            int nv = BitConverter.ToInt32(b, at), nt = BitConverter.ToInt32(b, at + 4);
            at += 8;
            Vector3[] v = new Vector3[nv], nor = new Vector3[nv];
            Color32[] c = new Color32[nv];
            for (int i = 0; i < nv; i++) v[i] = new Vector3(BitConverter.ToSingle(b, at + i * 12), BitConverter.ToSingle(b, at + i * 12 + 4), BitConverter.ToSingle(b, at + i * 12 + 8));
            at += nv * 12;
            for (int i = 0; i < nv; i++) nor[i] = new Vector3((sbyte)b[at + i * 3], (sbyte)b[at + i * 3 + 1], (sbyte)b[at + i * 3 + 2]) / 127f;
            at += nv * 3;
            for (int i = 0; i < nv; i++) c[i] = new Color32(b[at + i * 2], b[at + i * 2 + 1], 0, 255);
            at += nv * 2;
            int[] t = new int[nt];
            Buffer.BlockCopy(b, at, t, 0, nt * 4);
            at += nt * 4;
            read[m] = new Mesh { name = name + " " + m, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = v, normals = nor, colors32 = c };
            read[m].SetTriangles(t, 0);
            read[m].RecalculateBounds();
        }
        return read;
    }

    // ------------------------------------------------------------------ iron
    static Mesh link, ring;
    public static Material Iron => Mats.Lit(new Color(0.2f, 0.19f, 0.2f), 0.55f, 0.75f);
    public static Material Rust => Mats.Lit(new Color(0.23f, 0.15f, 0.11f), 0.4f, 0.6f);

    public static Material Worn => Mats.Lit(new Color(0.68f, 0.6f, 0.52f), 0.5f, 0.35f);          // for small pictures
    public static Material Hot => Mats.Emissive(new Color(0.3f, 0.24f, 0.2f), new Color(0.75f, 0.3f, 0.08f), 0.5f);

    // One link, 1 long along y.
    public static Mesh Link { get { if (link == null) link = Torus(0.5f, 0.1f, 14, 6, 0.6f, "Link"); return link; } }
    public static Mesh Ring { get { if (ring == null) ring = Torus(0.5f, 0.07f, 22, 6, 1f, "Ring"); return ring; } }

    static Mesh Torus(float radius, float thick, int around, int sides, float narrow, string name) {
        Vector3[] v = new Vector3[around * sides], n = new Vector3[around * sides];
        int[] t = new int[around * sides * 6];
        for (int i = 0; i < around; i++)
            for (int k = 0; k < sides; k++) {
                float a = i * Mathf.PI * 2f / around, b = k * Mathf.PI * 2f / sides;
                Vector3 outward = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f), d = outward * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b), c = outward * (radius - thick);
                c.x *= narrow;
                v[i * sides + k] = c + d * thick;
                n[i * sides + k] = d;
                int i2 = (i + 1) % around, k2 = (k + 1) % sides, q = (i * sides + k) * 6;
                t[q] = i * sides + k; t[q + 1] = i2 * sides + k2; t[q + 2] = i2 * sides + k;
                t[q + 3] = i * sides + k; t[q + 4] = i * sides + k2; t[q + 5] = i2 * sides + k2;
            }
        return new Mesh { name = name, vertices = v, normals = n, triangles = t };
    }

    // A chain of `n` links between two points that can be moved (Chain.Between).
    public static Chain NewChain(Transform parent, int n, float size, Material m) {
        Chain c = EmpressKit.Pivot("Chain", parent, Vector3.zero).gameObject.AddComponent<Chain>();
        c.Build(n, size, m);
        return c;
    }

    // Two rows of teeth that can shut: a pair of jaws made of hunger. Opens along y, looks along +x.
    public static void Jaws(Transform root, float size, out Transform up, out Transform low) {
        Material tooth = Mats.Lit(Bone, 0.5f), gum = EmpressKit.ShadowMat;
        Transform[] j = new Transform[2];
        for (int s = 0; s < 2; s++) {
            Transform t = j[s] = EmpressKit.Pivot(s == 0 ? "Upper jaw" : "Lower jaw", root, Vector3.zero);
            float d = s == 0 ? 1f : -1f;
            for (int k = -4; k <= 4; k++) {
                float a = k * 21f * Mathf.Deg2Rad;
                Vector3 at = new Vector3(Mathf.Cos(a) * 0.5f, 0f, Mathf.Sin(a) * 0.38f) * size;
                ModelKit.MeshPart(t, WorldMeshes.Ball(0.13f), at + Vector3.up * d * 0.07f * size, new Vector3(1f, 0.8f, 1f) * size, gum);
                EmpressKit.Rod(t, at, at + new Vector3(0.05f, -d * (k % 2 == 0 ? 0.42f : 0.27f), 0f) * size, 0.07f * size, 0.004f, tooth);
            }
            ModelKit.MeshPart(t, WorldMeshes.Dome(12, 4, 0.5f), new Vector3(0f, d * 0.06f, 0f) * size, new Vector3(1f, 0.7f * d, 0.8f) * size, gum);
        }
        up = j[0]; low = j[1];
    }

    // A quad in one of the light shapes of Ray.shader.
    public static Transform Light(Transform parent, int kind, Color c, out Material m, string name = "Light") {
        m = NewMat("Ray");
        m.SetFloat("_Kind", kind);
        m.SetColor("_Color", c);
        m.SetFloat("_Seed", UnityEngine.Random.Range(0f, 50f));
        GameObject go = ModelKit.MeshPart(parent, WorldMeshes.Quad(), Vector3.zero, Vector3.one, m, default, name);
        CathedralKit.Plain(go);
        return go.transform;
    }
}

public class Chain : MonoBehaviour {
    Transform[] links;
    float size;

    public void Build(int n, float size, Material m) {
        this.size = size;
        links = new Transform[n];
        for (int i = 0; i < n; i++) {
            links[i] = ModelKit.MeshPart(transform, DevourerKit.Link, Vector3.zero, Vector3.one * size, m, default, "Link").transform;
            CathedralKit.Plain(links[i].gameObject);
        }
    }

    // World positions; sag: how far the middle hangs (or swings) away from the straight line.
    public void Between(Vector3 a, Vector3 b, Vector3 sag = default) {
        float step = size * 0.72f, length = Vector3.Distance(a, b) + sag.magnitude * 1.3f;
        int used = Mathf.Min(links.Length, Mathf.CeilToInt(length / step) + 1);
        Vector3 At(float k) { return Vector3.Lerp(a, b, k) + sag * (4f * k * (1f - k)); }
        for (int i = 0; i < links.Length; i++) {
            bool on = i < used;
            if (links[i].gameObject.activeSelf != on) links[i].gameObject.SetActive(on);
            if (!on) continue;
            float k = used > 1 ? i / (used - 1f) : 0f;
            Vector3 p = At(k), d = At(Mathf.Min(1f, k + 0.01f)) - At(Mathf.Max(0f, k - 0.01f));
            if (d.sqrMagnitude < 1e-9f) d = Vector3.down;
            links[i].position = p;
            links[i].rotation = Quaternion.FromToRotation(Vector3.up, d.normalized) * Quaternion.Euler(0f, i % 2 == 0 ? 25f : 115f, 0f);
        }
    }
}

// His sounds, synthesised the first time each is needed, then kept.
public static class DevourerSounds {
    static readonly Dictionary<string, AudioClip> made = new Dictionary<string, AudioClip>();
    static AudioClip Get(string name, Func<Synth> make, float level) {
        if (made.TryGetValue(name, out AudioClip c) && c != null) return c;
        float[] d = make().Done(level);
        c = AudioClip.Create("Devourer " + name, d.Length, 1, Synth.Rate, false);
        c.SetData(d, 0);
        return made[name] = c;
    }

    public static AudioClip Snap => Get("snap", () => new Synth(0.5f, 1301).Noise(0f, 0.05f, 1f, Env.Hit(0.001f, 0.012f), Filter.High(2200f)).Noise(0.01f, 0.2f, 0.9f, Env.Hit(0.001f, 0.05f), Filter.Band(900f, 1.4f))
        .Tone(0f, 0.3f, new Sweep(190f, 60f), 0.9f, Env.Hit(0.001f, 0.08f)).Crackle(0.02f, 0.35f, 26, 0.7f, 600f, 2600f), 0.9f);
    public static AudioClip Gulp => Get("gulp", () => new Synth(0.9f, 1302).Tone(0f, 0.35f, new Sweep(260f, 70f), 1f, Env.Swell(0.35f)).Tone(0.3f, 0.4f, new Sweep(120f, 42f), 1f, Env.Hit(0.01f, 0.16f))
        .Noise(0f, 0.5f, 0.5f, Env.Swell(0.5f), Filter.Band(new Sweep(1500f, 200f), 3f)), 0.9f);
    public static AudioClip Rattle => Get("rattle", () => new Synth(0.9f, 1303).Pings(0f, 0.8f, 26, 0.7f, 1300f, 4200f, 0.05f, 1f).Noise(0f, 0.6f, 0.4f, Env.Swell(0.3f), Filter.Band(new Sweep(700f, 2600f), 1.5f)).Crackle(0f, 0.8f, 40, 0.5f, 900f, 3000f), 0.75f);
    public static AudioClip Howl => Get("howl", () => new Synth(1.9f, 1304).TableTone(0f, 1.8f, new Sweep(98f, 62f), 0.8f, Env.Swell(0.25f), Wavetables.Choir, 7f, 0.05f).TableTone(0f, 1.8f, new Sweep(147f, 88f), 0.6f, Env.Swell(0.3f), Wavetables.Choir, 5f, 0.06f)
        .Noise(0f, 1.7f, 0.6f, Env.Swell(0.25f), Filter.Band(new Sweep(420f, 900f), 3f)).Tone(0f, 1.6f, new Sweep(52f, 36f), 0.8f, Env.Swell(0.3f), Waveform.Saw, 0f, 0f, Filter.Low(260f)).Saturate(2f).Reverb(0.35f), 0.9f);
    public static AudioClip Roar => Get("roar", () => new Synth(2.8f, 1305).Tone(0f, 2.6f, new Sweep(74f, 33f), 1f, Env.Swell(0.15f), Waveform.Saw, 9f, 0.07f, Filter.Low(new Sweep(1100f, 240f), 1.5f)).Tone(0f, 2.6f, new Sweep(111f, 46f), 0.7f, Env.Swell(0.2f), Waveform.Square, 13f, 0.09f, Filter.Low(new Sweep(900f, 200f), 1.2f))
        .Noise(0f, 2.5f, 0.9f, Env.Swell(0.12f), Filter.Band(new Sweep(1300f, 260f), 1.1f)).Tone(0f, 2.4f, 31f, 0.9f, Env.Hit(0.01f, 1f)).Saturate(3.2f).Reverb(0.4f, 0.9f), 0.95f);
    public static AudioClip Slam => Get("slam", () => new Synth(1.5f, 1306).Tone(0f, 1f, new Sweep(95f, 26f), 1f, Env.Hit(0.001f, 0.34f)).Noise(0f, 0.5f, 0.9f, Env.Hit(0.001f, 0.1f), Filter.Low(new Sweep(3200f, 200f))).Crackle(0.02f, 1f, 70, 0.6f, 200f, 1400f, 1.6f, 0.02f).Saturate(1.8f).Reverb(0.25f), 0.95f);
    public static AudioClip Lance => Get("lance", () => new Synth(0.7f, 1307).TableTone(0f, 0.6f, new Sweep(1480f, 520f), 0.5f, Env.Hit(0.004f, 0.2f), Wavetables.Choir, 8f, 0.01f).Noise(0f, 0.5f, 0.8f, Env.Swell(0.25f), Filter.Band(new Sweep(6500f, 900f), 1.4f)).Tone(0f, 0.4f, new Sweep(900f, 180f), 0.4f, Env.Hit(0.001f, 0.1f)), 0.7f);
    public static AudioClip Chime => Get("chime", () => new Synth(1.3f, 1308).Partials(0f, 523f, 0.7f, new[] { 1f, 2.01f, 2.76f, 4.1f }, new[] { 1f, 0.6f, 0.45f, 0.3f }, new[] { 0.6f, 0.4f, 0.3f, 0.18f }).TableTone(0f, 1.1f, 262f, 0.3f, Env.Swell(0.2f), Wavetables.Choir, 5f, 0.01f).Reverb(0.35f), 0.6f);
    public static AudioClip Star => Get("star", () => new Synth(0.9f, 1309).Tone(0f, 0.6f, new Sweep(420f, 38f), 1f, Env.Hit(0.001f, 0.16f)).Noise(0f, 0.4f, 0.8f, Env.Hit(0.001f, 0.07f), Filter.Band(new Sweep(5000f, 600f), 0.9f)).Pings(0.02f, 0.5f, 12, 0.4f, 1500f, 5200f), 0.8f);
    public static AudioClip Spit => Get("spit", () => new Synth(0.6f, 1310).Tone(0f, 0.3f, new Sweep(90f, 330f), 0.9f, Env.Hit(0.004f, 0.1f)).Noise(0f, 0.4f, 0.9f, Env.Hit(0.01f, 0.09f), Filter.Band(new Sweep(500f, 2400f), 1.6f)).Crackle(0f, 0.3f, 22, 0.6f, 400f, 1800f), 0.85f);
    public static AudioClip Pull => Get("pull", () => new Synth(2.2f, 1311).Noise(0f, 2.1f, 0.9f, Env.Swell(0.85f), Filter.Band(new Sweep(160f, 1900f), 2.2f)).Tone(0f, 2.1f, new Sweep(30f, 96f), 0.9f, Env.Swell(0.85f), Waveform.Saw, 0f, 0f, Filter.Low(new Sweep(200f, 900f))), 0.85f);
    public static AudioClip Break => Get("break", () => new Synth(1.1f, 1312).Noise(0f, 0.06f, 1f, Env.Hit(0.001f, 0.015f), Filter.High(1800f)).Pings(0f, 0.25f, 16, 0.9f, 1700f, 5600f, 0.14f).Tone(0f, 0.4f, new Sweep(150f, 42f), 1f, Env.Hit(0.001f, 0.1f)).Reverb(0.3f), 0.95f);

    public static void Play(AudioClip clip, Vector3? pos, float volume, float pitch = 1f) { SFX.PlayClip(clip, pos, volume, pitch); }
    public static void WarmUp() { _ = Snap; _ = Gulp; _ = Rattle; _ = Howl; }
    public static IEnumerable<AudioClip> Scene() { yield return Roar; yield return Slam; yield return Lance; yield return Chime; yield return Star; yield return Spit; yield return Pull; yield return Break; }
}

// The Devourer's song and the moments of it that his scene is built round.
public class DevourerSong : SongClock {
    public const float First = 13.32f;       // the band's first blow: the light is gone
    public const float Drop = 20.98f;        // the chain breaks, the other place begins
    public const float Hush = 42.5f, Second = 44.38f;   // it holds its breath, and comes back heavier
    public const float End = 66.245f;        // the last hit of the fight

    static Recording devourer;
    public static Beat[] Beats => devourer.beats;
    public static void Preload() { devourer ??= new Recording("Devourer/IDevourer", "Devourer/Pulse"); }
    public static DevourerSong Create() { Preload(); return Open<DevourerSong>("[I, the Devourer]", devourer); }
    public static float At(int band, float t) { return devourer.At(band, t); }
}
