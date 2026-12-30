using System.Collections.Generic;
using UnityEngine;

// A piece of one arena's land, torn off and floating: ragged rock underneath, the arena's own ground and plants on top
// (ArenaPalette, PropKit) and one of the game's castles (FortressGenerator) coming apart at one corner, its blocks hanging in
// the air. Something always runs over the edge: water, sand, lava.
public class RealmIsland : MonoBehaviour {
    const float HalfX = 25f, HalfZ = 11f;

    struct Loose { public Transform t; public Vector3 at, spin; public float seed; }

    readonly List<Loose> loose = new List<Loose>();
    readonly List<GameObject> lamps = new List<GameObject>();
    System.Random rng;
    float seedTime;
    Vector3 home;
    bool lit;

    float R(float a, float b) { return a + (b - a) * (float)rng.NextDouble(); }

    public static RealmIsland Create(Transform parent, ArenaTheme theme, FortressStyle style, HeroClass house, int seed) {
        RealmIsland i = new GameObject("Island " + theme).AddComponent<RealmIsland>();
        i.transform.SetParent(parent, false);
        i.rng = new System.Random(seed);
        i.seedTime = seed * 1.7f;
        ArenaPalette p = ArenaPalette.For(theme, false);
        i.Land(p);
        i.Castle(style, house, seed);
        PropKit.Scatter(i.transform, p, new IslandSpec(-HalfX * 0.9f, HalfX * 0.9f, 0f), new List<float> { 0f }, i.rng);
        i.Mark(theme, p);
        ModelKit.Shadows(i.gameObject, false, false);
        return i;
    }

    void Start() { home = transform.localPosition; }

    void Update() {
        float t = Time.unscaledTime + seedTime;
        transform.localPosition = home + new Vector3(0f, 0.9f * Mathf.Sin(t * 0.23f), 0f);
        foreach (Loose l in loose) {
            l.t.localPosition = l.at + new Vector3(0.12f * Mathf.Sin(t * 0.31f + l.seed), 0.35f * Mathf.Sin(t * 0.4f + l.seed * 2f), 0f);
            l.t.Rotate(l.spin * Time.unscaledDeltaTime, Space.Self);
        }
    }

    public void Night(float k) {
        bool on = k > 0.5f;
        if (on == lit && lamps.Count > 0 && lamps[0].activeSelf == on) return;
        lit = on;
        foreach (GameObject g in lamps) g.SetActive(on);
    }

    // ------------------------------------------------------------------ the land
    void Land(ArenaPalette p) {
        const int N = 30, Rings = 7;
        float[] edge = new float[N];
        for (int i = 0; i < N; i++) edge[i] = R(0.86f, 1.1f);
        Vector3[,] v = new Vector3[Rings + 1, N];
        for (int r = 0; r <= Rings; r++) {
            float d = r / (float)Rings, wide = r == 0 ? 1f : r == 1 ? 1.03f : Mathf.Pow(1f - (r - 1f) / Rings, 0.75f);
            for (int i = 0; i < N; i++) {
                float a = i * Mathf.PI * 2f / N, j = r < 2 ? 0f : R(-0.1f, 0.1f);
                v[r, i] = new Vector3(Mathf.Cos(a) * HalfX * edge[i] * (wide + j), r == 0 ? 0f : r == 1 ? -1.1f : -1.1f - 21f * Mathf.Pow(d, 1.35f) * R(0.82f, 1.15f), Mathf.Sin(a) * HalfZ * edge[i] * (wide + j));
            }
        }
        List<Vector3> top = new List<Vector3> { Vector3.zero }, side = new List<Vector3>(), rock = new List<Vector3>();
        List<int> tt = new List<int>(), st = new List<int>(), rt = new List<int>();
        for (int i = 0; i < N; i++) top.Add(v[0, i]);
        for (int i = 0; i < N; i++) tt.AddRange(new[] { 0, 1 + (i + 1) % N, 1 + i });
        void Band(List<Vector3> to, List<int> tri, int r) {
            int at = to.Count;
            for (int i = 0; i < N; i++) { to.Add(v[r, i]); to.Add(v[r + 1, i]); }
            for (int i = 0; i < N; i++) { int a = at + i * 2, b = at + (i + 1) % N * 2; tri.AddRange(new[] { a, b, b + 1, a, b + 1, a + 1 }); }
        }
        Band(side, st, 0);
        for (int r = 1; r < Rings; r++) Band(rock, rt, r);
        int tip = rock.Count;                                                       // the last ring closes on a point
        rock.Add(new Vector3(R(-3f, 3f), -25f, 0f));
        for (int i = 0; i < N; i++) rock.Add(v[Rings, i]);
        for (int i = 0; i < N; i++) rt.AddRange(new[] { tip, tip + 1 + i, tip + 1 + (i + 1) % N });
        ModelKit.MeshPart(transform, MeshKit.FlatShaded(top, tt, "Ground"), Vector3.zero, Vector3.one, Mats.Lit(p.top, 0.08f));
        ModelKit.MeshPart(transform, MeshKit.FlatShaded(side, st, "Soil"), Vector3.zero, Vector3.one, Mats.Lit(p.soil, 0.06f));
        ModelKit.MeshPart(transform, MeshKit.FlatShaded(rock, rt, "Rock"), Vector3.zero, Vector3.one, Mats.Lit(p.rock, 0.1f));
        for (int i = 0; i < 9; i++) {                                               // teeth of rock, and pieces that have come off
            float s = R(1.6f, 4.2f);
            ModelKit.MeshPart(transform, MeshKit.Rock(1f, i, 0.3f, 1), new Vector3(R(-15f, 15f), R(-13f, -5f), R(-5f, 5f)), new Vector3(s, s * R(1.2f, 2.2f), s), Mats.Lit(i % 2 == 0 ? p.rockDark : p.rock, 0.1f), new Vector3(0f, R(0f, 360f), 0f));
        }
        for (int i = 0; i < 12; i++) {
            float s = R(0.4f, 1.7f), a = R(0f, 360f) * Mathf.Deg2Rad;
            Drift(ModelKit.MeshPart(transform, MeshKit.Rock(1f, i % 5, 0.3f, 1), new Vector3(Mathf.Cos(a) * R(20f, 34f), R(-24f, 3f), Mathf.Sin(a) * R(8f, 17f)), new Vector3(s, s * 0.8f, s), Mats.Lit(p.rock, 0.1f)).transform, 14f);
        }
    }

    void Drift(Transform t, float spin) { loose.Add(new Loose { t = t, at = t.localPosition, spin = new Vector3(R(-1f, 1f), R(-1f, 1f), R(-1f, 1f)) * spin, seed = R(0f, 20f) }); }

    // ------------------------------------------------------------------ the castle
    void Castle(FortressStyle style, HeroClass house, int seed) {
        FortressBlueprint plan = FortressGenerator.Generate(new FortressSetup { name = "Ruin", heroClass = house, controller = ControllerType.Bot, style = style, tier = 2, glass = true, seed = seed, facing = 1, teamColor = Color.gray });
        Transform root = EmpressKit.Pivot("Castle", transform, Vector3.zero);
        root.localScale = Vector3.one * 1.45f;
        Dictionary<BlockMaterial, List<CombineInstance>> walls = new Dictionary<BlockMaterial, List<CombineInstance>>();
        float w = Mathf.Max(1f, plan.width * 0.5f), h = Mathf.Max(1f, plan.height);
        foreach (BlockSpec b in plan.blocks) {
            Vector3 size = b.size;
            if (size.z <= 0f) size.z = World.BlockDepth;
            size.z *= 2.2f;                                                         // seen from all sides here: deeper than in a battle
            float ruin = Mathf.Clamp01((b.center.x / w * 0.75f + b.center.y / h) - 0.55f) * 1.9f;     // towards its upper right corner
            if (ruin > 0.02f && R(0f, 1f) < ruin + 0.25f) {
                if (R(0f, 1f) < 0.2f) continue;                                     // gone for good
                Vector3 off = new Vector3(R(0.4f, 2f) + 5f * ruin, R(0.3f, 2.2f) + 4.5f * ruin, R(-2f, 2f)) * R(0.4f, 1f);
                Transform t = ModelKit.MeshPart(root, MeshKit.Box(size), b.center + off, Vector3.one, BlockVisuals.Get(b.mat, 1, house)).transform;
                t.localRotation = Quaternion.Euler(R(-40f, 40f) * ruin, R(-40f, 40f) * ruin, R(-60f, 60f) * ruin);
                Drift(t, 9f);
                continue;
            }
            if (!walls.TryGetValue(b.mat, out List<CombineInstance> l)) walls[b.mat] = l = new List<CombineInstance>();
            l.Add(new CombineInstance { mesh = MeshKit.Box(size), transform = Matrix4x4.Translate(b.center) });
            if (b.mat == BlockMaterial.Glass || b.mat == BlockMaterial.Wood && R(0f, 1f) < 0.3f) lamps.Add(ModelKit.Part(root, PrimitiveType.Cube, b.center, Vector3.Scale(size, b.mat == BlockMaterial.Glass ? new Vector3(0.7f, 0.7f, 1.04f) : new Vector3(0.3f, 0.3f, 1.03f)), Mats.Emissive(new Color(1f, 0.7f, 0.35f), new Color(2.4f, 1.25f, 0.42f))));
        }
        foreach (KeyValuePair<BlockMaterial, List<CombineInstance>> m in walls) ModelKit.MeshPart(root, Realm.Join(m.Value), Vector3.zero, Vector3.one, BlockVisuals.Get(m.Key, 0, house));
        foreach (GameObject g in lamps) g.SetActive(false);
    }

    // ------------------------------------------------------------------ what each land is known by
    void Mark(ArenaTheme theme, ArenaPalette p) {
        switch (theme) {
            case ArenaTheme.Meadow:
                ModelKit.MeshPart(transform, WorldMeshes.Frustum(14, 3.4f, 3.4f, 0.06f), new Vector3(-15.5f, 0.02f, -6.2f), new Vector3(1.3f, 1f, 0.8f), Mats.Lit(new Color(0.2f, 0.5f, 0.72f), 0.95f, 0.2f));
                Fall(new Vector3(-15.5f, 0.05f, -10.2f), 4.6f, 30f, new Color(0.75f, 0.95f, 1.15f, 0.9f), 3.2f);
                break;
            case ArenaTheme.Desert:
                Pyramid(new Vector3(-15f, 0f, 3f), 5.4f, new Color(0.86f, 0.66f, 0.38f));
                Pyramid(new Vector3(-20.5f, 0f, -2f), 2.8f, new Color(0.8f, 0.6f, 0.34f));
                Fall(new Vector3(13f, 0.05f, -10.2f), 5f, 26f, new Color(0.95f, 0.7f, 0.36f, 0.85f), 2.2f);
                Fall(new Vector3(-9f, 0.05f, -10.5f), 2.6f, 20f, new Color(0.95f, 0.7f, 0.36f, 0.7f), 2.6f);
                break;
            case ArenaTheme.Frost:
                Material ice = Mats.Lit(new Color(0.62f, 0.83f, 0.96f), 0.92f, 0.1f);
                for (int i = 0; i < 11; i++) {
                    float h = R(2.4f, 7.5f);
                    ModelKit.MeshPart(transform, MeshKit.Cone(6, h * 0.2f, h), new Vector3(-16f + R(-5f, 5f), -0.2f, R(-4f, 5f)), Vector3.one, ice, new Vector3(R(-16f, 16f), R(0f, 60f), R(-20f, 20f)));
                }
                for (int i = 0; i < 16; i++) { float h = R(2f, 8f); ModelKit.MeshPart(transform, MeshKit.Cone(5, h * 0.12f, h), new Vector3(R(-22f, 22f), -0.9f, -10.3f + R(-0.4f, 0.8f)), Vector3.one, ice, new Vector3(180f, 0f, 0f)); }
                break;
            case ArenaTheme.Volcano:
                Vector3 at = new Vector3(-15f, -0.3f, 2.5f);
                ModelKit.MeshPart(transform, WorldMeshes.Frustum(11, 8.2f, 2.5f, 9.5f), at, new Vector3(1f, 1f, 0.8f), Mats.Lit(p.rockDark, 0.12f));
                Material lava = Mats.Emissive(new Color(1f, 0.35f, 0.08f), new Color(4.2f, 1.15f, 0.16f));
                ModelKit.MeshPart(transform, WorldMeshes.Frustum(11, 2.3f, 2.3f, 0.2f), at + Vector3.up * 9.25f, new Vector3(1f, 1f, 0.8f), lava);
                for (int i = 0; i < 5; i++) { float a = -1.2f + 0.55f * i; EmpressKit.Rod(transform, at + new Vector3(Mathf.Sin(a) * 2.4f, 9.3f, -Mathf.Cos(a) * 2f), at + new Vector3(Mathf.Sin(a) * 8.2f, 0.4f, -Mathf.Cos(a) * 6.7f), 0.18f, 0.5f, lava); }
                Fall(new Vector3(-12f, 0.1f, -10f), 3.4f, 26f, new Color(4.4f, 1.25f, 0.18f, 1f), 1.1f);
                Fall(new Vector3(11f, 0.1f, -10.2f), 2.2f, 20f, new Color(4f, 1.05f, 0.15f, 1f), 1.3f);
                break;
            default:
                Material gold = Mats.Lit(new Color(1f, 0.78f, 0.32f), 0.85f, 0.9f);
                for (int i = 0; i < 5; i++) {                                       // a gate of rings
                    Transform ring = EmpressKit.Pivot("Ring", transform, new Vector3(-15f, 5.2f, -1f), new Vector3(0f, 26f, 18f * i));
                    for (int k = 0; k < 22; k++) { float a = k * Mathf.PI / 11f, b = a + Mathf.PI / 11f, r = 4.9f - 0.42f * i; if (i == 2 && k % 4 == 0) continue; EmpressKit.Rod(ring, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0.2f * i), new Vector3(Mathf.Cos(b) * r, Mathf.Sin(b) * r, 0.2f * i), 0.13f, 0.13f, gold); }
                }
                Color[] bow = { new Color(2f, 0.4f, 0.4f), new Color(2f, 1.2f, 0.3f), new Color(0.5f, 1.9f, 0.6f), new Color(0.4f, 1.1f, 2.4f), new Color(1.3f, 0.5f, 2.2f) };
                for (int i = 0; i < 5; i++) Fall(new Vector3(-18f + 1.4f * i, 0.1f, -10.2f), 1.7f, 34f, new Color(bow[i].r, bow[i].g, bow[i].b, 0.75f), 1.6f);
                break;
        }
    }

    void Pyramid(Vector3 at, float h, Color c) {
        for (int i = 0; i < 7; i++) { float w = h * 1.7f * (1f - i / 7.4f); ModelKit.Part(transform, PrimitiveType.Cube, at + Vector3.up * (h / 7f * (i + 0.5f)), new Vector3(w, h / 7f, w * 0.9f), Mats.Lit(c, 0.1f)); }
    }

    void Fall(Vector3 at, float width, float length, Color c, float speed) {
        const int Steps = 14;
        List<Vector3> v = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> t = new List<int>();
        for (int i = 0; i <= Steps; i++) {
            float k = i / (float)Steps, y = -length * k * k * 0.9f - length * 0.1f * k, z = -2.2f * Mathf.Sqrt(k), w = width * (0.5f + 0.16f * k);
            v.Add(new Vector3(-w, y, z)); v.Add(new Vector3(w, y, z));
            uv.Add(new Vector2(0f, k)); uv.Add(new Vector2(1f, k));
            if (i < Steps) { int a = i * 2; t.AddRange(new[] { a, a + 1, a + 3, a, a + 3, a + 2 }); }
        }
        Mesh m = new Mesh { name = "Fall" };
        m.SetVertices(v);
        m.SetUVs(0, uv);
        m.SetTriangles(t, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        Material mat = new Material(Resources.Load<Shader>("Realm/Fall"));
        mat.SetColor("_Color", c);
        mat.SetFloat("_Speed", speed);
        ModelKit.MeshPart(transform, m, at, Vector3.one, mat);
    }
}
