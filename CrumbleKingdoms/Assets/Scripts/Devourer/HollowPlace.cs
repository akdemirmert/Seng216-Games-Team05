using System.Collections.Generic;
using UnityEngine;

// The place behind the last light: shallow water without an end under a golden night, drowned arches as tall as mountains,
// and what is left of the two castles drifting round the giant who stands in it. In front of him six slabs of ground in a
// row, with three more hanging over them: that is all there is to stand on, and he eats it.
// It lies where the Musician's cathedral lies (CathedralKit.Origin); the two are never there at the same time.
public class HollowPlace : MonoBehaviour {
    public const float WaterY = -2.6f, Edge = 11.4f, TitanSize = 1.5f;
    public static readonly Vector3 TitanAt = new Vector3(0f, -1.6f, 13f);

    // One piece of ground: from x0 to x1, its top at y. eaten: the moment of the song from which it is gone.
    public class Slab {
        public float x0, x1, y, eaten = float.MaxValue;
        public bool high;                                 // one of the three that hang: he leaves those
        public Transform t;
        public Material m, twin;
        public float doom, shake;
        public float Length => x1 - x0;
        public float Middle => (x0 + x1) * 0.5f;
    }

    class Drifter { public Transform t; public float angle, radius, y, speed, pulled; public Vector3 spin, size; }

    public SongClock song;
    public readonly List<Slab> slabs = new List<Slab>();
    public TitanBody titan;
    public float fury, light = 1f, hunger;                // gold to blood; the halo's power; how hard everything streams into him
    public Vector3 lean;                                  // the giant: x = to the side (m), y = up/down (m), z = bent towards us (degrees)
    Vector3 leanNow;
    public float leanSpeed = 8f;
    readonly List<Drifter> drifters = new List<Drifter>();
    readonly List<Material> mats = new List<Material>();
    readonly Vector4[] rings = new Vector4[10];
    int nextRing;
    float fuse;

    public static HollowPlace Build(Transform stage, SongClock song) {
        HollowPlace p = EmpressKit.Pivot("Endless water", stage, Vector3.zero).gameObject.AddComponent<HollowPlace>();
        p.song = song;
        p.Make();
        return p;
    }

    Material Mat(string shader) { Material m = DevourerKit.NewMat(shader); mats.Add(m); return m; }

    Material Stone(Color tint, float lip, bool twin, float seed = 0f) {
        Material m = Mat("Slab");
        m.SetColor("_Tint", tint);
        m.SetFloat("_Lip", lip);
        m.SetFloat("_Seed", seed);
        m.SetFloat("_Crack", lip > 0f ? 1f : 0f);
        m.SetFloat("_Haze", lip > 0f ? 0f : 1f);
        m.SetFloat("_Mirror", twin ? 1f : 0f);
        if (twin) m.renderQueue = 1994;
        return m;
    }

    public static GameObject Show(Transform parent, Mesh mesh, Vector3 at, Vector3 size, Material m, Material twin, Vector3 euler = default, string name = "Ruin") {
        GameObject go = ModelKit.MeshPart(parent, mesh, at, size, m, euler, name);
        CathedralKit.Plain(go);
        if (twin != null) CathedralKit.Plain(ModelKit.MeshPart(go.transform, mesh, Vector3.zero, Vector3.one, twin, default, "In the water"));
        return go;
    }

    void Make() {
        CathedralKit.Quad(transform, "Night", new Vector3(0f, 150f, 420f), new Vector2(2600f, 1500f), Mat("Sky"));
        CathedralKit.Quad(transform, "Water", new Vector3(0f, WaterY, 170f), new Vector2(1800f, 470f), Mat("Water"), new Vector3(90f, 0f, 0f));
        Ground();
        Ruins();
        titan = TitanBody.Create(transform, true, TitanSize);
        titan.transform.localPosition = TitanAt;
        Drift();
    }

    // ------------------------------------------------------------------ ground
    void Ground() {
        float[] lengths = { 3.4f, 4.6f, 3f, 5f, 2.8f, 4.2f };
        float x = -11.5f;
        for (int i = 0; i < lengths.Length; i++) { Lay(x, x + lengths[i], 0f, false, i); x += lengths[i]; }
        Lay(-6.9f, -4.7f, 2.2f, true, 7);
        Lay(0.9f, 3.1f, 2.2f, true, 8);
        Lay(8.3f, 10.5f, 2.2f, true, 9);
    }

    void Lay(float x0, float x1, float y, bool high, int seed) {
        Slab s = new Slab { x0 = x0, x1 = x1, y = y, high = high };
        Color tint = high ? new Color(0.3f, 0.29f, 0.34f) : new Color(0.2f, 0.2f, 0.26f);
        s.m = Stone(tint, 1f, false, seed);
        s.twin = Stone(tint, 0.7f, true, seed);
        Mesh mesh = Chunk(s.Length - 0.1f, high ? 1.5f : 3.4f, high ? 0.3f : 0.75f, high ? 0.3f : 1.1f, seed);
        s.t = Show(transform, mesh, new Vector3(s.Middle, y, 0f), Vector3.one, s.m, s.twin, default, high ? "Hanging slab" : "Slab").transform;
        slabs.Add(s);
    }

    // A piece torn out of the ground: flat on top, its front cut, rock hanging from it below.
    static Mesh Chunk(float length, float depth, float thick, float rough, int seed) {
        System.Random r = new System.Random(900 + seed);
        float R(float a, float b) { return a + (float)r.NextDouble() * (b - a); }
        int n = Mathf.Max(3, Mathf.CeilToInt(length / 0.42f));
        List<Vector3> v = new List<Vector3>();
        List<int> t = new List<int>();
        float front = -Mathf.Min(1.4f, depth * 0.5f), back = front + depth;
        for (int i = 0; i <= n; i++) {                                       // a cross-section: top front, top back, below back, lowest, below front
            float k = i / (float)n, x = (k - 0.5f) * length, taper = Mathf.Pow(Mathf.Sin(Mathf.Clamp01(k * 0.9f + 0.05f) * Mathf.PI), 0.5f);
            float jx = i == 0 || i == n ? 0f : R(-0.1f, 0.1f);
            v.Add(new Vector3(x + jx, 0f, front + R(-0.04f, 0.04f)));
            v.Add(new Vector3(x + jx, 0f, back + R(-0.15f, 0.15f)));
            v.Add(new Vector3(x + R(-0.12f, 0.12f), -thick * R(0.6f, 1f), back - R(0f, 0.3f)));
            v.Add(new Vector3(x + R(-0.12f, 0.12f), -(thick + rough * taper * R(0.35f, 1.15f)), (front + back) * 0.5f + R(-0.3f, 0.3f)));
            v.Add(new Vector3(x + R(-0.08f, 0.08f), -thick * R(0.55f, 1.05f), front + R(0f, 0.16f)));
        }
        void Quad(int a, int b, int c, int d) { t.AddRange(new[] { a, b, c, a, c, d }); }
        for (int i = 0; i < n; i++)
            for (int j = 0; j < 5; j++) { int a = i * 5 + j, b = i * 5 + (j + 1) % 5; Quad(a, b, b + 5, a + 5); }
        for (int j = 1; j < 4; j++) { t.AddRange(new[] { 0, j + 1, j }); int e = n * 5; t.AddRange(new[] { e, e + j, e + j + 1 }); }
        return MeshKit.FlatShaded(v, t, "Chunk");
    }

    // Any piece he has not eaten yet (nor is about to).
    public Slab Morsel(float now) {
        List<Slab> left = slabs.FindAll(s => !s.high && s.eaten > now + 100f);
        return left.Count > 0 ? left[Random.Range(0, left.Count)] : null;
    }

    // Is there ground at x that can carry him at time t?
    public bool FloorAt(float x, float t) {
        foreach (Slab s in slabs) if (!s.high && x > s.x0 - 0.16f && x < s.x1 + 0.16f && t < s.eaten) return true;
        return false;
    }

    // The nearest x with ground under it.
    public float Footing(float x, float t) {
        if (FloorAt(x, t)) return x;
        float best = 0f, far = float.MaxValue;
        foreach (Slab s in slabs) if (!s.high && t < s.eaten) { float c = Mathf.Clamp(x, s.x0 + 0.5f, s.x1 - 0.5f); if (Mathf.Abs(c - x) < far) { far = Mathf.Abs(c - x); best = c; } }
        return best;
    }

    // ------------------------------------------------------------------ ruins
    static Mesh Merge(List<(Mesh m, Matrix4x4 at)> parts, string name) {
        CombineInstance[] c = new CombineInstance[parts.Count];
        for (int i = 0; i < c.Length; i++) c[i] = new CombineInstance { mesh = parts[i].m, transform = parts[i].at };
        Mesh m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        m.CombineMeshes(c, true, true);
        return m;
    }

    public static Mesh Arch(float radius, float thick, float leg, int from, int to, int seed) {
        System.Random r = new System.Random(seed);
        Mesh cube = ModelKit.Primitive(PrimitiveType.Cube);
        List<(Mesh, Matrix4x4)> p = new List<(Mesh, Matrix4x4)>();
        const int N = 18;
        for (int i = from; i < to; i++) {
            float a = (i + 0.5f) / N * 180f;
            Quaternion q = Quaternion.Euler(0f, 0f, a);
            float w = 1f + 0.12f * (float)r.NextDouble();
            p.Add((cube, Matrix4x4.TRS(q * new Vector3(radius, 0f, 0f), q, new Vector3(thick * w, radius * 3.1416f / N * 1.06f, thick * 1.15f))));
            if (i % 3 == 0) p.Add((cube, Matrix4x4.TRS(q * new Vector3(radius + thick * 0.62f, 0f, 0f), q, new Vector3(thick * 0.4f, radius * 3.1416f / N * 0.7f, thick * 1.35f))));
        }
        for (int s = -1; s <= 1; s += 2) {
            if (s > 0 && from > 0 || s < 0 && to < N) continue;
            p.Add((cube, Matrix4x4.TRS(new Vector3(s * radius, -leg * 0.5f, 0f), Quaternion.identity, new Vector3(thick * 1.1f, leg, thick * 1.2f))));
            p.Add((cube, Matrix4x4.TRS(new Vector3(s * radius, 0f, 0f), Quaternion.identity, new Vector3(thick * 1.6f, thick * 0.4f, thick * 1.7f))));
        }
        return Merge(p, "Arch");
    }

    public static Mesh Tower(int sides, float radius, float height, int seed) {
        System.Random r = new System.Random(seed);
        Mesh cube = ModelKit.Primitive(PrimitiveType.Cube);
        List<(Mesh, Matrix4x4)> p = new List<(Mesh, Matrix4x4)> { (WorldMeshes.Frustum(sides, radius * 1.1f, radius * 0.94f, height), Matrix4x4.identity), (WorldMeshes.Frustum(sides, radius * 1.16f, radius * 1.22f, radius * 0.5f), Matrix4x4.Translate(Vector3.up * height)) };
        for (int i = 0; i < 9; i++) {
            if (r.NextDouble() < 0.3) continue;                              // crenels, some of them broken off
            Quaternion q = Quaternion.Euler(0f, i * 40f, 0f);
            p.Add((cube, Matrix4x4.TRS(q * new Vector3(0f, height + radius * 0.75f, radius * 1.05f), q, new Vector3(radius * 0.42f, radius * (0.35f + 0.4f * (float)r.NextDouble()), radius * 0.26f))));
        }
        return Merge(p, "Tower");
    }

    void Ruins() {
        Material far = Stone(new Color(0.07f, 0.075f, 0.12f), 0f, false), farTwin = Stone(new Color(0.07f, 0.075f, 0.12f), 0f, true);
        Material near = Stone(new Color(0.15f, 0.15f, 0.2f), 0f, false, 3f), nearTwin = Stone(new Color(0.15f, 0.15f, 0.2f), 0f, true, 3f);
        Show(transform, Arch(52f, 7f, 40f, 0, 18, 1), new Vector3(0f, 12f, 128f), Vector3.one, far, farTwin, new Vector3(0f, 6f, 0f));            // he stands under the largest
        Show(transform, Arch(17f, 3.2f, 18f, 5, 18, 2), new Vector3(-47f, 2f, 64f), Vector3.one, far, farTwin, new Vector3(0f, 24f, 5f));
        Show(transform, Arch(19f, 3.4f, 20f, 0, 12, 3), new Vector3(50f, 1f, 70f), Vector3.one, far, farTwin, new Vector3(0f, -22f, -6f));
        Show(transform, Arch(40f, 6f, 30f, 0, 18, 4), new Vector3(-92f, 4f, 150f), Vector3.one, far, farTwin, new Vector3(0f, 18f, -4f));
        Show(transform, Arch(44f, 6f, 30f, 0, 18, 5), new Vector3(104f, 2f, 165f), Vector3.one, far, farTwin, new Vector3(0f, -14f, 3f));
        Show(transform, Arch(8.5f, 1.5f, 9f, 0, 10, 6), new Vector3(23f, -1f, 26f), Vector3.one, near, nearTwin, new Vector3(0f, -30f, -8f));
        Show(transform, Arch(7.5f, 1.4f, 9f, 8, 18, 7), new Vector3(-24f, -2f, 24f), Vector3.one, near, nearTwin, new Vector3(0f, 32f, 9f));
        Vector4[] towers = { new Vector4(-17f, 9f, 2.1f, 9f), new Vector4(18.5f, 12f, 2.5f, 7f), new Vector4(-31f, 40f, 4f, 22f), new Vector4(34f, 46f, 4.4f, 26f), new Vector4(-13f, 60f, 3f, 12f), new Vector4(16f, 74f, 4f, 17f), new Vector4(-66f, 88f, 7f, 40f), new Vector4(72f, 100f, 7f, 46f) };
        for (int i = 0; i < towers.Length; i++) {
            Vector4 q = towers[i];
            Show(transform, Tower(10, q.z, q.w, 20 + i), new Vector3(q.x, WaterY - 1.5f, q.y), Vector3.one, q.y < 20f ? near : far, q.y < 20f ? nearTwin : farTwin, new Vector3(i % 3 == 0 ? 6f : -4f, i * 37f, (i % 2 == 0 ? 1f : -1f) * (7f + 3f * (i % 3))));
        }
    }

    // ------------------------------------------------------------------ what drifts round him
    void Drift() {
        Material stone = Stone(new Color(0.26f, 0.26f, 0.33f), 0f, false, 5f), twin = Stone(new Color(0.26f, 0.26f, 0.33f), 0f, true, 5f);
        Mesh cube = ModelKit.Primitive(PrimitiveType.Cube), tower = Tower(8, 0.5f, 1.1f, 77);
        for (int i = 0; i < 34; i++) {
            Mesh mesh = i % 9 == 4 ? tower : i % 3 == 0 ? cube : MeshKit.Rock(0.6f, 1 + i % 6, 0.35f, 1);
            Drifter d = new Drifter {
                angle = Random.Range(0f, 360f), radius = Random.Range(8f, 25f), y = Random.Range(0.5f, 19f), speed = Random.Range(2.5f, 8f), spin = Random.insideUnitSphere * 26f,
                size = Vector3.one * Random.Range(0.35f, 1.5f) * (i % 9 == 4 ? 1.8f : 1f),
            };
            if (i % 3 == 0) d.size = Vector3.Scale(d.size, new Vector3(Random.Range(0.7f, 1.9f), 0.6f, 0.7f));
            d.t = Show(transform, mesh, Vector3.zero, d.size, stone, i % 2 == 0 ? twin : null, Random.insideUnitSphere * 180f, "Drifting").transform;
            drifters.Add(d);
        }
    }

    // Some of them are drawn into the hole; new ones drift in from afar.
    public void Pull(int n) { for (int i = 0; i < n; i++) { Drifter d = drifters[Random.Range(0, drifters.Count)]; if (d.pulled <= 0f) d.pulled = 0.001f; } }

    // A wave runs over the water.
    public void Ring(Vector3 at, float strength) {
        rings[nextRing] = new Vector4(at.x, at.z, 0f, strength);
        nextRing = (nextRing + 1) % rings.Length;
    }

    // At once, without the way there: how far he is under the water.
    public void Sink(float y) { leanNow.y = y; }

    public Vector3 World(Vector3 local) { return CathedralKit.Origin + local; }

    void Start() { HollowLight.Taken = true; }

    void LateUpdate() {
        float dt = song != null ? song.Dt : Time.deltaTime, beat = song != null ? song.Kick : 0f, t = song != null ? song.T : Time.time;
        leanNow = Vector3.Lerp(leanNow, lean, 1f - Mathf.Exp(-leanSpeed * dt));
        float breath = Mathf.Sin(t * 0.8f);
        titan.transform.localPosition = TitanAt + new Vector3(leanNow.x, leanNow.y + 0.16f * breath, 0f);
        titan.transform.localRotation = Quaternion.Euler(-leanNow.z - 1.2f * breath, 0f, 0.8f * Mathf.Sin(t * 0.5f));
        titan.Pose(dt, beat);
        for (int i = 0; i < rings.Length; i++) if (rings[i].w > 0f) { rings[i].z += dt; if (rings[i].z > 3.5f) rings[i].w = 0f; }
        Vector3 hole = titan.hole.position - CathedralKit.Origin;
        hunger = Mathf.MoveTowards(hunger, 0f, dt * 0.5f);
        foreach (Drifter d in drifters) {
            d.angle += d.speed * dt * (1f + 3f * hunger);
            float a = d.angle * Mathf.Deg2Rad;
            Vector3 at = new Vector3(Mathf.Cos(a) * d.radius * 1.25f, d.y + 0.5f * Mathf.Sin(t * 0.5f + d.radius), TitanAt.z + 4f + Mathf.Sin(a) * d.radius * 0.8f);
            at.z = Mathf.Max(at.z, Mathf.Lerp(16f, 5.5f, Mathf.InverseLerp(6f, 11f, Mathf.Abs(at.x))));      // never in front of him, nor of the fight
            if (d.pulled > 0f) {
                d.pulled += dt * 1.5f;
                at = Vector3.Lerp(at, hole, d.pulled * d.pulled);
                if (d.pulled >= 1f) { d.pulled = 0f; d.angle = Random.Range(20f, 160f); d.radius = 27f; }
            } else d.radius = Mathf.MoveTowards(d.radius, 8f + (d.spin.x + 26f) * 0.32f, dt * 2.2f);
            d.t.localPosition = at;
            d.t.localScale = d.size * (1f - 0.85f * d.pulled * d.pulled);
            d.t.Rotate(d.spin * dt * (1f + 8f * d.pulled), Space.Self);
        }
        foreach (Slab s in slabs) {
            s.m.SetFloat("_Doom", s.doom);
            s.twin.SetFloat("_Doom", s.doom);
            if (s.t.gameObject.activeSelf) s.t.localPosition = new Vector3(s.Middle, s.y - (s.high ? 0f : 0.04f * beat), 0f) + (Vector3)Random.insideUnitCircle * 0.07f * s.shake;
        }
        fuse -= dt;
        if (fuse <= 0f) {                                                     // gold dust rising from the water
            fuse = 0.045f;
            FxLayers.Ember.Emit(World(new Vector3(Random.Range(-22f, 22f), Random.Range(WaterY, 6f), Random.Range(-3f, 20f))), new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.4f, 1.3f), 0f), Random.Range(0.05f, 0.14f), Random.Range(1.6f, 3.2f), Color.Lerp(new Color(1f, 0.75f, 0.35f), new Color(1f, 0.25f, 0.1f), fury));
        }
        titan.haloPower = light;
        HollowLight.Set(CathedralKit.Origin, CathedralKit.Origin.y + WaterY, titan, TitanSize, beat, fury, light, hunger, rings);
    }

    void OnDestroy() {
        HollowLight.Taken = false;
        foreach (Material m in mats) if (m != null) Destroy(m);
    }
}
