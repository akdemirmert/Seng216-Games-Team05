using System.Collections.Generic;
using UnityEngine;

// What everything of Deimos's shares: his colours, his giant body, his sounds.
public static class DeimosKit {
    public static readonly Color Dread = new Color(0.42f, 0.95f, 0.92f), DreadHdr = new Color(1.1f, 2.8f, 2.7f), Hot = new Color(1f, 0.46f, 0.13f);

    // ------------------------------------------------------------------ the giant's sculpted body (Resources/Deimos/Giant)
    public enum Part { Torso, Head, Upper, Fore, Fist, Hand, Legs }
    static Mesh[] giant;
    static Shader body;
    public static void LoadGiant() { if (giant == null || giant[0] == null) giant = DevourerKit.Read("Giant", "Deimos"); }

    public static GameObject Piece(Transform parent, Part part, Material m) {
        LoadGiant();
        return ModelKit.MeshPart(parent, giant[(int)part], Vector3.zero, Vector3.one, m, default, part.ToString());
    }

    // zone: where he is cracked (the part's own space, w = how far round it). The caller owns the material.
    public static Material NewBody(Vector4 zone, float seed = 0f) {
        if (body == null) body = Resources.Load<Shader>("Deimos/Body");
        Material m = new Material(body) { name = "Deimos" };
        m.SetVector("_Zone", zone);
        m.SetFloat("_Seed", seed);
        return m;
    }

    // ------------------------------------------------------------------ props
    public static Material Iron => Mats.Lit(new Color(0.27f, 0.3f, 0.31f), 0.45f, 0.7f);
    public static Material Wood => Mats.Lit(new Color(0.24f, 0.15f, 0.09f), 0.15f);
    public static Material Rock => Mats.Lit(new Color(0.3f, 0.32f, 0.34f), 0.1f);
    public static Material Glow => Mats.Emissive(new Color(0.6f, 1f, 0.97f), DreadHdr);

    // A boulder, radius `size`.
    public static Transform Boulder(Transform parent, float size) {
        Transform t = EmpressKit.Pivot("Boulder", parent, Vector3.zero);
        t.localScale = Vector3.one * size;
        ModelKit.MeshPart(t, MeshKit.Rock(1f, 5, 0.26f, 1), Vector3.zero, Vector3.one, Rock);
        ModelKit.MeshPart(t, MeshKit.Rock(0.72f, 9, 0.36f, 1), new Vector3(0.3f, 0.26f, -0.2f), Vector3.one, Mats.Lit(new Color(0.42f, 0.42f, 0.4f), 0.1f));
        return t;
    }

    // Something of his has hit: dust, stones, a ring of it.
    public static void Crash(Vector3 at, float size) {
        Vector3 p = EmpressKit.Front(at);
        FxLayers.Flash.Emit(p, Vector3.zero, 1.5f * size, 0.08f, new Color(1f, 0.93f, 0.8f));
        FxLayers.Shock.Emit(p, Vector3.zero, 3.2f * size, 0.26f, new Color(0.92f, 0.84f, 0.7f, 0.8f));
        VFX.Dust(at, size);
        for (int i = 0; i < 6f * size; i++) FxLayers.CharChunks.EmitChunk(p, new Vector3(Random.Range(-6f, 6f), Random.Range(2f, 10f), Random.Range(-2f, 0f)), Vector3.one * Random.Range(0.1f, 0.3f), 1.1f);
    }
}

// Rocks thrown up by a blow of the giant's: they fly, turn, fall and are gone. In metres of the place they are in.
public class FlyingRocks : MonoBehaviour {
    readonly List<(Transform t, Vector3 v, Vector3 spin)> rocks = new List<(Transform, Vector3, Vector3)>();
    float gravity, left = 2.2f;

    public static void Throw(Transform place, Vector3 at, int n, float wide, Vector3 speed, float size, float gravity) {
        FlyingRocks f = EmpressKit.Pivot("Flying rocks", place, at).gameObject.AddComponent<FlyingRocks>();
        f.gravity = gravity;
        Material rock = Mats.Lit(new Color(0.19f, 0.18f, 0.17f), 0.12f);
        for (int i = 0; i < n; i++) {
            Transform t = EmpressKit.Pivot("Rock", f.transform, new Vector3(Random.Range(-wide, wide), 0f, Random.Range(-wide, wide) * 0.6f), Random.insideUnitSphere * 180f);
            float r = Random.value;
            ModelKit.MeshPart(t, MeshKit.Rock(0.5f, i % 11, 0.34f, 1), Vector3.zero, new Vector3(1.3f, 0.8f, 1f) * size * (0.25f + r * r), rock);
            f.rocks.Add((t, new Vector3(t.localPosition.x / wide * 0.5f * speed.x + Random.Range(-0.6f, 0.6f) * speed.x, Random.Range(0.3f, 1f) * speed.y, Random.Range(-1f, 0.4f) * speed.z), Random.insideUnitSphere * 400f));
        }
        CathedralKit.Plain(f.gameObject);
    }

    void Update() {
        float dt = Time.deltaTime;
        for (int i = 0; i < rocks.Count; i++) {
            var r = rocks[i];
            r.v += Vector3.down * gravity * dt;
            r.t.localPosition += r.v * dt;
            r.t.Rotate(r.spin * dt);
            rocks[i] = r;
        }
        if ((left -= dt) < 0f) Destroy(gameObject);
    }
}

// His sounds, made for the game (Resources/Deimos/Sounds): several of each blow, so that no two in a row are the same.
public static class DeimosSounds {
    static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    static int turn;

    static AudioClip Get(string name) {
        if (!clips.TryGetValue(name, out AudioClip c) || c == null) clips[name] = c = Resources.Load<AudioClip>("Deimos/Sounds/" + name);
        return c;
    }

    public static AudioClip Fist => Get("Fist" + (1 + turn++ % 4));          // a giant's fist into rock
    public static AudioClip Stone => Get("Stone" + (1 + turn++ % 3));        // something heavy on a wall
    public static AudioClip Ice => Get("Ice" + (1 + turn++ % 3));            // the world, crackling
    public static AudioClip Rip => Get("Rip");                               // the ground tears open
    public static AudioClip Burst => Get("Burst");
    public static AudioClip Swing => Get("Swing");
    public static AudioClip Sear => Get("Sear");                             // the burning mirror
    public static AudioClip Rumble => Get("Rumble");

    public static void Play(AudioClip clip, Vector3? pos, float volume, float pitch = 1f) { SFX.PlayClip(clip, pos, volume, pitch); }
    public static void WarmUp() { foreach (string s in new[] { "Fist1", "Fist2", "Fist3", "Fist4", "Stone1", "Stone2", "Stone3", "Ice1", "Ice2", "Ice3", "Rip", "Burst", "Swing", "Sear", "Rumble" }) Get(s); }
}
