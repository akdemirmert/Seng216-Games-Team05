using System.Collections.Generic;
using UnityEngine;

// The world as they see it from out there: a ball with seas, green land, clouds and the two castles, no larger than an apple. Suck(0..1) draws it into its own middle.
public class LoversWorld : MonoBehaviour {
    class Skin { public Mesh mesh; public Vector3[] rest, now; public float[] when; }
    readonly List<Skin> skins = new List<Skin>();
    readonly List<(Transform t, Vector3 at, Vector3 size, float when)> things = new List<(Transform, Vector3, Vector3, float)>();
    Transform clouds;
    public float turn;

    public static LoversWorld Create(Transform parent, Vector3 at, float r, Color mine, Color theirs) {
        LoversWorld w = EmpressKit.Pivot("The world", parent, at).gameObject.AddComponent<LoversWorld>();
        w.transform.localScale = Vector3.one * r;
        w.Build(mine, theirs);
        return w;
    }

    static float High(Vector3 d) { return Mathf.PerlinNoise(d.x * 1.7f + 5.2f, d.y * 1.7f + 3.1f) * 0.6f + Mathf.PerlinNoise(d.z * 2.1f + 8.4f, d.x * 1.3f - d.y + 6.6f) * 0.4f + Mathf.PerlinNoise(d.x * 5f + 2f, d.y * 5f + d.z * 4f + 9f) * 0.14f; }

    void Build(Color mine, Color theirs) {
        Mesh ball = MeshKit.Rock(1f, 0, 0f, 3);
        Vector3[] v = ball.vertices;
        int[] q = ball.triangles;
        List<Vector3> green = new List<Vector3>(), snow = new List<Vector3>();
        for (int i = 0; i < q.Length; i += 3) {
            Vector3 a = v[q[i]].normalized, b = v[q[i + 1]].normalized, c = v[q[i + 2]].normalized, m = (a + b + c).normalized;
            float h = High(m) + 0.35f * Mathf.Max(0f, Vector3.Dot(m, new Vector3(0f, 0.75f, -0.66f)) - 0.82f) * 5f;        // there is land where the castles stand
            if (Mathf.Abs(m.y) > 0.9f) { snow.Add(a * 1.03f); snow.Add(b * 1.03f); snow.Add(c * 1.03f); continue; }
            if (h < 0.6f) continue;
            green.Add(a * (1.02f + 0.06f * High(a * 2f))); green.Add(b * (1.02f + 0.06f * High(b * 2f))); green.Add(c * (1.02f + 0.06f * High(c * 2f)));
        }
        Add(new List<Vector3>(System.Array.ConvertAll(q, i => v[i].normalized)), Mats.Emissive(new Color(0.16f, 0.42f, 0.72f), new Color(0.02f, 0.05f, 0.1f), 0.7f), "Sea");
        Add(green, Mats.Lit(new Color(0.38f, 0.62f, 0.3f), 0.1f), "Land");
        Add(snow, Mats.Lit(new Color(0.92f, 0.95f, 1f), 0.2f), "Ice");
        for (int s = -1; s <= 1; s += 2) Castle(Quaternion.Euler(-41f, 0f, 0f) * Quaternion.Euler(0f, 0f, -s * 17f) * Vector3.up, s < 0 ? mine : theirs);
        System.Random r = new System.Random(8);
        float R(float a, float b) { return a + (float)r.NextDouble() * (b - a); }
        Material leaf = Mats.Lit(new Color(0.2f, 0.44f, 0.22f), 0.1f), rock = Mats.Lit(new Color(0.55f, 0.53f, 0.55f), 0.1f), white = Mats.Emissive(new Color(0.96f, 0.97f, 1f), new Color(0.1f, 0.1f, 0.14f));
        for (int i = 0; i < 90; i++) {
            Vector3 d = new Vector3(R(-1f, 1f), R(-1f, 1f), R(-1f, 0.4f)).normalized;
            if (High(d) < 0.62f || Mathf.Abs(d.y) > 0.86f) continue;
            bool hill = i % 5 == 0;
            Thing(ModelKit.MeshPart(transform, MeshKit.Cone(hill ? 4 : 5, hill ? 0.07f : 0.026f, hill ? 0.12f : 0.08f), d * 1.035f, Vector3.one, hill ? rock : leaf, Quaternion.FromToRotation(Vector3.up, d).eulerAngles).transform);
        }
        clouds = EmpressKit.Pivot("Clouds", transform, Vector3.zero);
        for (int i = 0; i < 13; i++) {
            Vector3 d = Quaternion.Euler(R(-55f, 55f), i * 27.7f, 0f) * Vector3.back;
            for (int k = 0; k < 4; k++) Thing(ModelKit.MeshPart(clouds, WorldMeshes.Ball(R(0.045f, 0.085f)), (d + new Vector3(R(-0.1f, 0.1f), R(-0.03f, 0.03f), R(-0.05f, 0.05f))).normalized * 1.17f, new Vector3(1.2f, 0.7f, 1f), white).transform);
        }
        CathedralKit.Plain(gameObject);
    }

    void Castle(Vector3 up, Color team) {
        Transform t = EmpressKit.Pivot("Castle", transform, up * 1.045f);
        t.localRotation = Quaternion.FromToRotation(Vector3.up, up);
        t.localScale = Vector3.one * 0.2f;
        Material stone = Mats.Lit(new Color(0.86f, 0.85f, 0.9f), 0.1f), roof = Mats.Lit(team, 0.2f);
        LoversKit.Box(t, new Vector3(0f, 0.2f, 0f), new Vector3(0.8f, 0.4f, 0.5f), stone);
        LoversKit.Box(t, new Vector3(0f, 0.4f, 0.05f), new Vector3(0.34f, 0.8f, 0.34f), stone);
        LoversKit.Part(t, MeshKit.Cone(4, 0.3f, 0.36f), new Vector3(0f, 0.8f, 0.05f), Vector3.one, roof, new Vector3(0f, 45f, 0f));
        for (int s = -1; s <= 1; s += 2) { LoversKit.Part(t, WorldMeshes.Frustum(7, 0.14f, 0.12f, 0.62f), new Vector3(0.42f * s, 0f, -0.1f), Vector3.one, stone); LoversKit.Part(t, MeshKit.Cone(7, 0.18f, 0.3f), new Vector3(0.42f * s, 0.62f, -0.1f), Vector3.one, roof); }
        Thing(t);
    }

    void Thing(Transform t) { Vector3 d = (t.localPosition).normalized; things.Add((t, t.localPosition, t.localScale, Late(d))); }
    static float Late(Vector3 d) { return 0.42f * Mathf.PerlinNoise(d.x * 2.4f + 3f, d.y * 2.4f + d.z * 1.7f + 7f); }

    void Add(List<Vector3> v, Material m, string name) {
        List<int> t = new List<int>();
        for (int i = 0; i < v.Count; i++) t.Add(i);
        Mesh mesh = MeshKit.FlatShaded(v, t, name);
        mesh.MarkDynamic();
        Skin s = new Skin { mesh = mesh, rest = mesh.vertices };
        s.now = new Vector3[s.rest.Length];
        s.when = System.Array.ConvertAll(s.rest, p => Late(p.normalized));
        skins.Add(s);
        ModelKit.MeshPart(transform, mesh, Vector3.zero, Vector3.one, m, default, name);
    }

    // Round and round and inwards; what lies further out comes later.
    static Vector3 In(Vector3 p, float when, float k) {
        float e = Mathf.Clamp01((k - when * 0.9f) / (1f - 0.42f * 0.9f)), s = 1f - e * e * (1.6f - 0.6f * e), a = 5.5f * e * e;
        float c = Mathf.Cos(a), n = Mathf.Sin(a);
        return new Vector3(p.x * c - p.z * n, p.y * Mathf.Lerp(1f, 0.55f, Mathf.Sin(e * Mathf.PI)), p.x * n + p.z * c) * Mathf.Max(0f, s);
    }

    public void Suck(float k) {
        foreach (Skin s in skins) {
            for (int i = 0; i < s.rest.Length; i++) s.now[i] = In(s.rest[i], s.when[i], k);
            s.mesh.vertices = s.now;
        }
        foreach ((Transform t, Vector3 at, Vector3 size, float when) in things) { t.localPosition = In(at, when * 0.4f, k); t.localScale = size * Mathf.Clamp01(1.05f - k * 1.05f + (1f - k) * when); }
    }

    void Update() { clouds.Rotate(0f, 4f * Time.unscaledDeltaTime, 0f); }
    void OnDestroy() { foreach (Skin s in skins) Destroy(s.mesh); }
}
