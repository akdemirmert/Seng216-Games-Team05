using System.Collections.Generic;
using UnityEngine;

// Six wings for the woman of the eclipse, in her own space: feathers of fire, golden with coverts of gold on the sun's side, blue-white with coverts of silver on the moon's.
// `spread` opens them, Beat() strikes once with all of them (the fire flares up with both), sparks rise from them, and now and then a feather falls.
public class EclipseWings : MonoBehaviour {
    public float spread = 1f, show = 1f;
    float now, t, beat = 1f;
    readonly Material[] paint = new Material[4];                    // 0 = the sun's side, 1 = the moon's; 2 and 3 = the flames on them
    readonly List<Transform> wings = new List<Transform>(), loose = new List<Transform>();
    static readonly Mesh[] meshes = new Mesh[4];

    public float Now => now;

    // One pair: the bone from her shoulder to the tip, where the feathers on it point (degrees, 0 = outwards, 90 = up), how long they are.
    struct Pair { public Vector2[] bone, folded; public float[] angle, length; public float fold, depth; }
    static readonly Pair[] Pairs = {
        new Pair { bone = P(0f, 0f, 0.3f, 0.02f, 0.6f, 0.16f, 0.86f, 0.52f, 0.95f, 0.78f), folded = P(0f, 0f, 0.1f, 0.12f, 0.16f, 0.1f, 0.19f, 0f, 0.18f, -0.08f), angle = new[] { -66f, -34f, 4f, 46f, 78f }, length = new[] { 0.4f, 0.58f, 0.76f, 0.9f, 0.88f }, fold = -88f, depth = 0.05f },
        new Pair { bone = P(0f, -0.08f, 0.3f, -0.12f, 0.6f, -0.08f, 0.85f, 0.02f, 0.94f, 0.07f), folded = P(0f, -0.08f, 0.09f, 0f, 0.14f, -0.04f, 0.17f, -0.14f, 0.16f, -0.22f), angle = new[] { -84f, -66f, -44f, -20f, -2f }, length = new[] { 0.36f, 0.5f, 0.62f, 0.68f, 0.64f }, fold = -91f, depth = 0.02f },
        new Pair { bone = P(0f, -0.2f, 0.18f, -0.29f, 0.34f, -0.4f, 0.47f, -0.51f, 0.52f, -0.56f), folded = P(0f, -0.2f, 0.07f, -0.18f, 0.11f, -0.24f, 0.13f, -0.34f, 0.12f, -0.4f), angle = new[] { -94f, -86f, -78f, -67f, -56f }, length = new[] { 0.36f, 0.46f, 0.58f, 0.66f, 0.62f }, fold = -94f, depth = -0.01f },
    };
    static Vector2[] P(params float[] f) { Vector2[] p = new Vector2[f.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new Vector2(f[i * 2], f[i * 2 + 1]); return p; }

    public static EclipseWings Create(Transform her, bool open) {
        EclipseWings w = EmpressKit.Pivot("Wings", her, new Vector3(0f, 1.13f, 0.12f)).gameObject.AddComponent<EclipseWings>();
        Shader s = Resources.Load<Shader>("Twins/Wing");
        for (int i = 0; i < 4; i++) {
            Material m = w.paint[i] = new Material(s) { name = "Twins wing" };
            if (i % 2 == 1) {
                m.SetColor("_Hot", new Color(1.5f, 2.2f, 3.3f));
                m.SetColor("_Edge", new Color(0.36f, 0.86f, 2.4f));
                m.SetColor("_Deep", new Color(0.08f, 0.2f, 0.7f));
                m.SetColor("_Metal", new Color(0.72f, 0.8f, 0.95f));
            }
            if (i < 2) continue;
            m.SetFloat("_Fire", 1f);
            m.SetFloat("_Dst", 10f);
            m.SetFloat("_Solid", 0f);
            m.renderQueue = 3050;                                   // over the black sun
        }
        for (int p = 0; p < 3; p++)
            for (int side = -1; side <= 1; side += 2)
            {
                Transform wing = ModelKit.MeshPart(w.transform, Feathers(p), new Vector3(0.045f * side, 0f, 0f), new Vector3(side, 1f, 1f), w.paint[side < 0 ? 0 : 1], default, "Wing").transform;
                ModelKit.MeshPart(wing, Feathers(p), Vector3.zero, Vector3.one, w.paint[side < 0 ? 2 : 3], default, "Flames");
                w.wings.Add(wing);
            }
        if (open) w.now = 1f;
        else for (int i = 0; i < 9; i++) w.loose.Add(ModelKit.MeshPart(w.transform, Feathers(3), Vector3.zero, Vector3.one, w.paint[i % 2], default, "Feather").transform);
        ModelKit.Shadows(w.gameObject, false, false);
        w.Pose(0f, w.transform.position + Vector3.up * 1000f, 0f);
        return w;
    }

    public void Beat() { beat = 0f; }

    // sun: where the black sun is, and how large (0 = its light does not reach them)
    public void Pose(float dt, Vector3 sun, float radius) {
        t += dt;
        now = Mathf.MoveTowards(now, spread, dt * 1.1f);
        beat = Mathf.MoveTowards(beat, 1f, dt / 1.1f);
        float strike = Mathf.Sin(Mathf.Clamp01(beat / 0.28f) * Mathf.PI * 0.5f) * (1f - Mathf.SmoothStep(0f, 1f, (beat - 0.28f) / 0.72f)), over = 1f + 0.12f * Mathf.Sin(now * Mathf.PI);
        float flare = Mathf.Clamp01(strike + 1.2f * Mathf.Sin(now * Mathf.PI));
        foreach (Material m in paint) { m.SetFloat("_Flare", flare); m.SetFloat("_Open", now * over); m.SetFloat("_Show", show); m.SetVector("_Sun", new Vector4(sun.x, sun.y, radius > 0f ? 1f : 0f, radius)); }
        for (int i = 0; i < wings.Count; i++) {
            int side = i % 2 == 0 ? -1 : 1, pair = i / 2;
            float lift = (2.6f - 0.5f * pair) * Mathf.Sin(t * 1.05f - pair * 0.7f) * now - strike * (26f - 7f * pair);
            wings[i].localRotation = Quaternion.Euler(0f, side * (10f + 16f * strike) * now, side * lift);
        }
        if (loose.Count > 0 && show > 0.9f && now > 0.3f)
            for (float n = dt * (34f + 240f * flare); n > 0f; n--) {
                if (Random.value > n) break;
                float s = Random.value < 0.5f ? -1f : 1f;
                Vector3 at = transform.TransformPoint(new Vector3(s * Random.Range(0.25f, 1.3f) * now, Random.Range(-0.6f, 1.25f), -0.15f));
                FxLayers.Ember.Emit(at, new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(1.2f, 3.4f) * (1f + flare), 0f), Random.Range(0.14f, 0.38f), Random.Range(0.8f, 1.8f), s < 0f ? new Color(2f, 0.6f, 0.08f) : new Color(0.35f, 0.6f, 2.2f));
            }
        for (int i = 0; i < loose.Count; i++) {                    // they come off the wings and sink to the sea
            float life = 7f + i % 4, k = Mathf.Repeat(t / life + i * 0.37f, 1f), s = i % 2 == 0 ? -1f : 1f, sway = Mathf.Sin(k * 14f + i);
            loose[i].localPosition = new Vector3(s * (0.35f + 0.17f * (i * 5 % 7)) + 0.09f * sway, Mathf.Lerp(0.9f - 0.1f * (i % 3), -1.7f, k), -0.3f);
            loose[i].localRotation = Quaternion.Euler(40f * sway, 50f * Mathf.Cos(k * 14f + i), -35f * sway);
            loose[i].localScale = Vector3.one * (now * show * Mathf.Min(1f, 6f * Mathf.Min(k, 1f - k)));
        }
    }

    static float Key(float[] k, float u) { float x = u * (k.Length - 1); int i = Mathf.Min((int)x, k.Length - 2); return Mathf.Lerp(k[i], k[i + 1], Mathf.SmoothStep(0f, 1f, x - i) * 0.5f + (x - i) * 0.5f); }
    static Vector2 Key(Vector2[] k, float u) { float x = u * (k.Length - 1); int i = Mathf.Min((int)x, k.Length - 2); return Vector2.Lerp(k[i], k[i + 1], x - i); }

    static Mesh Feathers(int which) {
        if (meshes[which] != null) return meshes[which];
        List<Vector3> v = new List<Vector3>();
        List<Vector4> a = new List<Vector4>(), b = new List<Vector4>(), c = new List<Vector4>();
        List<int> tri = new List<int>();
        void Feather(Vector2 open, Vector2 folded, float angle, float fold, float length, float width, float depth, float rank, int layer, float seed) {
            const int N = 10;
            int first = v.Count;
            for (int i = 0; i <= N; i++) {
                float x = i / (float)N, half = Mathf.Min(1f, 0.32f + x * 3.4f) * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(x, layer < 2 ? 3.2f : 2.2f)));
                for (int e = -1; e <= 1; e++) {
                    v.Add(new Vector3(x, e * half, e));
                    a.Add(new Vector4(open.x, open.y, folded.x, folded.y));
                    b.Add(new Vector4(angle * Mathf.Deg2Rad, fold * Mathf.Deg2Rad, length, width));
                    c.Add(new Vector4(depth, rank, layer, seed));
                }
                if (i < N) for (int e = 0; e < 2; e++) { int q = first + i * 3 + e; tri.AddRange(new[] { q, q + 1, q + 3, q + 1, q + 4, q + 3 }); }
            }
        }
        if (which == 3) Feather(Vector2.zero, Vector2.zero, 0f, 0f, 0.24f, 0.034f, 0f, 0f, 0, 0.5f);
        else {
            Pair p = Pairs[which];
            int[] count = { 19, 16, 17, 20 };
            float[] share = { 1f, 0.62f, 0.34f, 0.17f }, width = { 0.058f, 0.052f, 0.043f, 0.034f };
            for (int layer = 0; layer < 4; layer++)
                for (int i = 0; i < count[layer]; i++) {
                    float u = (i + 0.5f * (layer & 1)) / (count[layer] - 0.5f), seed = Mathf.Repeat(i * 0.618f + layer * 0.37f, 1f), length = Key(p.length, u) * share[layer] * (0.95f + 0.1f * seed);
                    Feather(Key(p.bone, u), Key(p.folded, u), Key(p.angle, u) + 5f * layer + 3f * (seed - 0.5f), p.fold - 6f * (u - 0.5f), length, width[layer], p.depth - 0.012f * layer - 0.0006f * i, u, layer, seed);
                }
        }
        Mesh m = new Mesh { name = "Wing " + which };
        m.SetVertices(v); m.SetUVs(0, a); m.SetUVs(1, b); m.SetUVs(2, c); m.SetTriangles(tri, 0);
        m.bounds = new Bounds(Vector3.zero, Vector3.one * (which == 3 ? 0.6f : 4.4f));      // the shader puts them where they belong
        return meshes[which] = m;
    }

    void OnDestroy() { foreach (Material m in paint) if (Application.isPlaying) Destroy(m); }
}
