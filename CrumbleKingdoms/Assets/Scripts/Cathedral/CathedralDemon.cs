using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// Who came for Paganini. One sculpted body (torso with skull and horns, jaw, upper arm, forearm with claws: modelled as
// distance fields beforehand, Resources/Musician/Devil.bytes) on a small skeleton, wings of skin on his back. He breaks
// through the floor at the right edge roaring, winds up and hurls fire out of his hand, and sinks back when the music ends.
public class Demon : MonoBehaviour {
    public const float Windup = 0.4f;                       // from Throw() until the fire leaves his hand
    const float Size = 1.06f, Up = 0.25f, Under = -9.5f;
    static Mesh[] parts;                                     // torso, jaw, upper arm, forearm
    static Mesh membrane, bones;

    class Arm { public Transform upper, fore, palm; public float side; }

    CathedralRun run;
    Transform body, jaw;
    readonly Arm[] arms = new Arm[2];
    readonly Transform[] wings = new Transform[2];
    readonly List<Material> skins = new List<Material>();
    Material eyes, handFire, pool;
    float born, threw = -9f, gape, gone, rise;
    bool leaving;

    public static Demon Rise(CathedralRun run) {
        Demon d = EmpressKit.Pivot("Devil", run.transform, Vector3.zero).gameObject.AddComponent<Demon>();
        d.run = run;
        d.born = run.song.T;
        d.Build();
        Vector3 at = new Vector3(run.Pace + 15.4f, 0f, 4.4f);
        CathedralFx.Embers(at, 60, new Vector3(2.5f, 0.5f, 1f), 15f, 0.34f);
        CathedralHall.Burst(CathedralKit.Origin + at, 16, 8f);
        MusicianSounds.Play(MusicianSounds.Crumble, null, 0.7f, 0.8f);
        MusicianSounds.Play(MusicianSounds.Roar, null, 0.75f, 1.0001f);
        run.cam.Shake(0.5f);
        d.LateUpdate();
        return d;
    }

    public void Throw() { threw = run.song.T; }
    public void Leave() { leaving = true; }
    public Vector3 Palm => arms[0].palm.position - CathedralKit.Origin;

    // ------------------------------------------------------------------ body
    static void Load() {
        if (parts != null && parts[0] != null) return;
        byte[] b = Resources.Load<TextAsset>("Musician/Devil").bytes;
        int n = BitConverter.ToInt32(b, 0), at = 4;
        parts = new Mesh[n];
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
            parts[m] = new Mesh { name = "Devil " + m, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = v, normals = nor, colors32 = c };
            parts[m].SetTriangles(t, 0);
            parts[m].RecalculateBounds();
        }
    }
    public static void Preload() { Load(); Wing(); }

    // One wing, its root at the origin, spread along +x: an arm, a wrist with a claw, four fingers, skin between them.
    static void Wing() {
        if (membrane != null) return;
        Vector3 P(float x, float y) { return new Vector3(x, y, 0.5f * Mathf.Sin(x * 0.5f) + 0.05f * y); }                       // a little hollow
        Vector2 root = new Vector2(0f, 0f), wrist = new Vector2(2.4f, 3.5f), hip = new Vector2(0.1f, -2.1f);
        Vector2[] tip = { new Vector2(5.5f, 2.9f), new Vector2(5.2f, 0.2f), new Vector2(3.9f, -2f), new Vector2(1.8f, -3f) };
        List<Vector3> v = new List<Vector3>();
        List<int> t = new List<int>();
        void Sheet(Vector2 from, Vector2 a, Vector2 b, float sag) {                                                              // skin between two fingers, hanging in a curve at the rim
            const int N = 10, R = 6;
            int first = v.Count;
            for (int i = 0; i <= N; i++) for (int r = 0; r <= R; r++) {
                float k = i / (float)N, d = r / (float)R;
                Vector2 rim = Vector2.Lerp(a, b, k) + (from - (a + b) * 0.5f) * sag * Mathf.Sin(k * Mathf.PI), p = Vector2.Lerp(from, rim, d);
                v.Add(P(p.x, p.y) + Vector3.forward * 0.28f * Mathf.Sin(k * Mathf.PI) * d);
            }
            for (int i = 0; i < N; i++) for (int r = 0; r < R; r++) { int q = first + i * (R + 1) + r; t.AddRange(new[] { q, q + R + 1, q + R + 2, q, q + R + 2, q + 1 }); }
        }
        for (int i = 0; i < 3; i++) Sheet(wrist, tip[i], tip[i + 1], 0.27f);
        Sheet(wrist, tip[3], hip, 0.2f);
        Sheet(wrist, hip, root, 0f);
        membrane = new Mesh { name = "Wing skin" };
        membrane.SetVertices(v);
        membrane.SetTriangles(t, 0);
        Color[] c = new Color[v.Count];
        for (int i = 0; i < c.Length; i++) c[i] = new Color(1f, 1f, 0f);
        membrane.colors = c;
        membrane.RecalculateNormals();
        membrane.RecalculateBounds();

        Mason m = new Mason { smooth = 60f };
        void Bone(Vector2 a, Vector2 b, float r0, float r1) {
            Vector3 p = P(a.x, a.y);
            for (int i = 1; i <= 5; i++) { float k = i / 5f; Vector2 q2 = Vector2.Lerp(a, b, k); Vector3 q = P(q2.x, q2.y); m.Add(WorldMeshes.Frustum(8, Mathf.Lerp(r0, r1, (i - 1) / 5f), Mathf.Lerp(r0, r1, k), (q - p).magnitude * 1.03f), p, Vector3.one, Quaternion.FromToRotation(Vector3.up, q - p).eulerAngles); p = q; }
            m.Add(MeshKit.Rock(r0 * 1.12f, 0, 0f, 2), P(a.x, a.y), Vector3.one);
        }
        Bone(root, wrist, 0.3f, 0.2f);
        foreach (Vector2 q in tip) Bone(wrist, q, 0.14f, 0.015f);
        Bone(wrist, wrist + new Vector2(0.35f, 0.95f), 0.16f, 0.01f);
        bones = m.ToMesh("Wing bones");
        Color[] dark = new Color[bones.vertexCount];
        for (int i = 0; i < dark.Length; i++) dark[i] = new Color(0f, 0.85f, 0f);
        bones.colors = dark;
    }

    Transform Piece(Transform parent, Mesh mesh, Vector3 pattern, float throat = 0f, string name = "Flesh") {
        Material m = MusicianKit.NewMat("Devil");
        m.SetVector("_Part", new Vector4(pattern.x, pattern.y, pattern.z, throat));
        skins.Add(m);
        return ModelKit.MeshPart(parent, mesh, Vector3.zero, Vector3.one, m, default, name).transform;
    }

    void Build() {
        Preload();
        body = EmpressKit.Pivot("Body", transform, Vector3.zero);
        body.localScale = Vector3.one * Size;
        Piece(body, parts[0], Vector3.zero, 1f, "Torso");
        jaw = EmpressKit.Pivot("Jaw", body, new Vector3(0f, 4.2f, -0.32f));
        Piece(jaw, parts[1], Vector3.zero, 1f, "Jaw").localPosition = -jaw.localPosition;
        for (int i = 0; i < 2; i++) {
            Arm a = arms[i] = new Arm { side = i == 0 ? -1f : 1f };
            a.upper = EmpressKit.Pivot("Upper arm", body, new Vector3(a.side * 1.86f, 2.98f, 0f));
            Piece(a.upper, parts[2], new Vector3(9f * a.side, 3f, 0f)).localScale = new Vector3(a.side, 1f, 1f);
            a.fore = EmpressKit.Pivot("Forearm", a.upper, new Vector3(0f, -1.55f, 0f));
            Piece(a.fore, parts[3], new Vector3(15f * a.side, -2f, 4f)).localScale = new Vector3(a.side, 1f, 1f);
            a.palm = EmpressKit.Pivot("Palm", a.fore, new Vector3(0f, -2.5f, -0.75f));
            wings[i] = EmpressKit.Pivot("Wing", body, new Vector3(a.side * 0.75f, 3f, 0.75f));
            Transform spread = EmpressKit.Pivot("Spread", wings[i], Vector3.zero);
            spread.localScale = new Vector3(a.side * 1.12f, 1.12f, 1.12f);
            Piece(spread, membrane, new Vector3(21f, 5f, 0f), 0f, "Skin");
            Piece(spread, bones, new Vector3(27f, 5f, 0f), 0f, "Bones");
        }
        eyes = new Material(Mats.Unlit(Color.white));
        for (int s = -1; s <= 1; s += 2) {
            ModelKit.MeshPart(body, MeshKit.Rock(0.15f, 0, 0f, 2), new Vector3(s * 0.285f, 4.585f, -0.92f), new Vector3(1.15f, 0.5f, 0.6f), eyes, new Vector3(0f, 0f, s * 17f), "Eye");
            CathedralObstacles.Glow(body, Vector3.zero, 1.5f, 1.1f, new Color(1f, 0.45f, 0.06f));
            Transform g = body.GetChild(body.childCount - 1);
            g.localPosition = new Vector3(s * 0.3f, 4.59f, -1.25f);
            g.localRotation = Quaternion.identity;
        }
        handFire = CathedralKit.Flame(arms[0].palm, Vector3.zero, 2.2f, 3f, 0f, 1.1f, 0.2f);
        pool = CathedralKit.Flame(transform, Vector3.zero, 7f, 3f, 0f, 2.6f, 0.7f);
        transform.GetChild(transform.childCount - 1).localPosition = new Vector3(0f, 0.95f, -1.5f);
        CathedralKit.Plain(gameObject);
    }

    // ------------------------------------------------------------------ movement
    // Turns a limb so it points along `dir`, the inside of it towards `inner` (both in the body's space).
    static Quaternion Limb(Vector3 dir, Vector3 inner) {
        dir.Normalize();
        inner -= dir * Vector3.Dot(inner, dir);
        return Quaternion.LookRotation(-inner.normalized, -dir);
    }

    void Pose(Arm a, Vector3 upper, Vector3 fore, Vector3 palm, float k) {
        Quaternion u = Limb(upper, palm), f = Limb(fore, palm);
        a.upper.localRotation = Quaternion.Slerp(a.upper.localRotation, u, k);
        a.fore.rotation = Quaternion.Slerp(a.fore.rotation, body.rotation * f, k);
    }

    void LateUpdate() {
        float t = run.song.T, dt = run.song.Dt, age = t - born, kick = run.song.Kick;
        if (leaving) { gone += dt * 1.3f; if (gone >= 1f) { Destroy(gameObject); return; } }
        rise = Mathf.Clamp01(age / 0.5f);
        float ease = 1f - Mathf.Pow(1f - rise, 3f), over = 0.5f * Mathf.Sin(rise * Mathf.PI) * (1f - rise), y = Mathf.Lerp(Under, Up, ease) + over - 7.5f * gone * gone;
        float wind = t - threw, cock = Mathf.SmoothStep(0f, 1f, wind / (Windup * 0.7f)) * (1f - Mathf.SmoothStep(0f, 1f, (wind - Windup * 0.86f) / 0.09f)), hurl = Mathf.SmoothStep(0f, 1f, (wind - Windup * 0.86f) / 0.1f) * (1f - Mathf.SmoothStep(0f, 1f, (wind - Windup - 0.12f) / 0.3f));
        bool throwing = wind < Windup + 0.45f;

        transform.position = CathedralKit.Origin + new Vector3(run.Pace + 14.6f, 0f, 6.2f);
        float breath = Mathf.Sin(t * 2.7f);
        body.localPosition = new Vector3(-0.9f * hurl + 0.25f * cock, y + 0.07f * breath + 0.12f * kick, 0f);
        body.localRotation = Quaternion.Euler(-9f * cock + 15f * hurl + 2f * breath - 14f * Mathf.Sin(Mathf.Clamp01((age - 0.25f) / 0.9f) * Mathf.PI), 34f + 16f * cock - 22f * hurl + 4f * Mathf.Sin(t * 1.3f), 3f * Mathf.Sin(t * 1.9f) - 6f * hurl);
        body.localScale = Vector3.one * Size * (1f + 0.012f * breath);

        // he roars as he comes up, and with every throw
        float roar = Mathf.Sin(Mathf.Clamp01((age - 0.15f) / 1.15f) * Mathf.PI);
        gape = Mathf.Lerp(gape, Mathf.Max(roar, Mathf.Max(0.8f * hurl, 0.22f + 0.12f * breath)), 1f - Mathf.Exp(-16f * dt));
        jaw.localRotation = Quaternion.Euler(-34f * gape + 5f, 0f, gape > 0.6f ? Random.Range(-1.5f, 1.5f) : 0f);

        float q = 1f - Mathf.Exp(-(throwing ? 30f : 8f) * Mathf.Max(dt, 0.0001f));
        Vector3 idleU = new Vector3(-0.95f, -0.62f, -0.25f), idleF = new Vector3(-0.35f, 0.75f, -0.8f);
        Vector3 up = Vector3.Lerp(Vector3.Lerp(idleU, new Vector3(-1f, 0.42f, 0.5f), cock), new Vector3(-0.75f, -0.05f, -1f), hurl), fore = Vector3.Lerp(Vector3.Lerp(idleF, new Vector3(0.12f, 1f, 0.25f), cock), new Vector3(-0.95f, -0.1f, -0.75f), hurl);
        Pose(arms[0], up, fore, new Vector3(-0.2f, -0.3f * hurl, -1f), q);
        Pose(arms[1], new Vector3(0.95f, -0.55f - 0.1f * breath, -0.2f), new Vector3(0.3f, 0.95f + 0.1f * breath, -0.55f), new Vector3(-0.3f, 0f, -1f), 1f - Mathf.Exp(-8f * Mathf.Max(dt, 0.0001f)));

        float beat = Mathf.Sin(t * 4.2f), open = Mathf.Lerp(-58f, 0f, Mathf.SmoothStep(0f, 1f, (age - 0.3f) / 0.5f));
        for (int i = 0; i < 2; i++) {
            float s = i == 0 ? -1f : 1f;
            wings[i].localRotation = Quaternion.Euler(0f, s * (-14f + 17f * beat + open), s * (5f + 7f * Mathf.Sin(t * 4.2f + 0.9f)));
        }

        foreach (Material m in skins) { m.SetFloat("_Show", 1f - 0.75f * gone); m.SetFloat("_Breath", 0.3f + 1.1f * gape); }
        eyes.SetColor("_BaseColor", new Color(3.2f, 2.1f, 0.6f) * (0.8f + 0.5f * kick + 0.5f * gape));
        handFire.SetFloat("_Power", throwing && wind < Windup ? Mathf.Clamp01(wind / Windup * 1.3f) : 0f);
        arms[0].palm.GetChild(0).rotation = Quaternion.identity;
        arms[0].palm.GetChild(0).position = arms[0].palm.position + new Vector3(0f, 0.9f, -0.5f);
        pool.SetFloat("_Power", (0.55f + 0.5f * (1f - rise) + 0.15f * kick) * (1f - gone));
        if (Random.value < dt * 26f) CathedralFx.Embers(transform.position - CathedralKit.Origin + new Vector3(0f, 1f, -1.5f), 1, new Vector3(3.5f, 1f, 0.5f), 6f, 0.28f);
    }

    void OnDestroy() { foreach (Material m in skins) Destroy(m); Destroy(eyes); Destroy(handFire); Destroy(pool); }
}
