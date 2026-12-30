using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// The sculpted parts of the woman of the eclipse (Resources/Twins/Body.bytes) and the picture she is painted with.
public static class TwinsKit {
    public enum Part { Head, Eyes, Lashes, Lids, HairSun, HairMoon, CrownSun, CrownMoon, Torso, Skirt, Cape, GemsSun, GemsMoon, Upper, Fore, EHair, ECrown, EDress, ESkirt, EUpper, EFore, EEyes }

    public static readonly Color Gold = new Color(1f, 0.72f, 0.25f), GoldHdr = new Color(3.2f, 1.7f, 0.45f), Silver = new Color(0.74f, 0.85f, 1f), SilverHdr = new Color(1.3f, 1.9f, 3.2f);

    static Mesh[] parts;
    static Shader shader;

    public static Mesh Body(Part p) { Load(); return parts[(int)p]; }

    public static void Load() {
        if (parts != null && parts[0] != null) return;
        byte[] b = Resources.Load<TextAsset>("Twins/Body").bytes;
        int n = BitConverter.ToInt32(b, 0), at = 4;
        parts = new Mesh[n];
        for (int m = 0; m < n; m++) {
            int nv = BitConverter.ToInt32(b, at), nt = BitConverter.ToInt32(b, at + 4);
            at += 8;
            float[] f = new float[nv * 5];
            Vector3[] v = new Vector3[nv], nor = new Vector3[nv];
            Vector2[] uv = new Vector2[nv];
            Color32[] c = new Color32[nv];
            int[] t = new int[nt];
            Buffer.BlockCopy(b, at, f, 0, nv * 12);
            for (int i = 0; i < nv; i++) v[i] = new Vector3(f[i * 3], f[i * 3 + 1], f[i * 3 + 2]);
            at += nv * 12;
            for (int i = 0; i < nv; i++) nor[i] = new Vector3((sbyte)b[at + i * 3], (sbyte)b[at + i * 3 + 1], (sbyte)b[at + i * 3 + 2]) / 127f;
            at += nv * 3;
            Buffer.BlockCopy(b, at, f, 0, nv * 8);
            for (int i = 0; i < nv; i++) uv[i] = new Vector2(f[i * 2], f[i * 2 + 1]);
            at += nv * 8;
            for (int i = 0; i < nv; i++) c[i] = new Color32(b[at + i * 4], b[at + i * 4 + 1], b[at + i * 4 + 2], b[at + i * 4 + 3]);
            at += nv * 4;
            Buffer.BlockCopy(b, at, t, 0, nt * 4);
            at += nt * 4;
            Mesh mesh = new Mesh { name = "Twins " + (Part)m, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = v, normals = nor, uv = uv, colors32 = c };
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            Bounds box = mesh.bounds;
            box.Expand(0.4f);                                 // what hangs loose swings out of it
            mesh.bounds = box;
            parts[m] = mesh;
        }
    }

    public static Material Paint(string picture) {
        if (shader == null) shader = Resources.Load<Shader>("Twins/Figure");
        Texture2D t = Resources.Load<Texture2D>("Twins/" + picture);
        t.wrapMode = TextureWrapMode.Clamp;
        t.anisoLevel = 8;
        return new Material(shader) { name = "Twins " + picture, mainTexture = t };
    }

    // ------------------------------------------------------------------ sun, moon and what the sisters throw
    static Shader sky;
    static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();

    // A picture in the sky: SkySun, SkyMoon (alpha), SkyCorona (add). The caller owns the material.
    public static Material Sky(string picture, Color c, bool add = false, float stir = 0f) {
        if (sky == null) sky = Resources.Load<Shader>("Twins/Sky");
        Texture2D t = Resources.Load<Texture2D>("Twins/" + picture);
        t.wrapMode = TextureWrapMode.Clamp;
        Material m = new Material(sky) { name = "Twins " + picture, mainTexture = t };
        m.SetColor("_Color", c);
        m.SetFloat("_Dst", add ? 1f : 10f);
        m.SetFloat("_Stir", stir);
        return m;
    }

    public static Transform Disc(Transform parent, string name, Vector3 at, float size, Material m) { return CathedralKit.Quad(parent, name, at, Vector2.one * size, m).transform; }

    static Mesh Keep(string key, Func<Mesh> make) { return meshes.TryGetValue(key, out Mesh m) && m != null ? m : meshes[key] = make(); }

    // A hoop facing us, its middle line at radius 1; r = half its thickness.
    public static Mesh Hoop(float r) {
        return Keep("hoop" + r, () => {
            const int N = 48, K = 8;
            List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            List<int> t = new List<int>();
            for (int i = 0; i <= N; i++) for (int k = 0; k <= K; k++) {
                float a = i * 2f * Mathf.PI / N, b = k * 2f * Mathf.PI / K;
                Vector3 o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), d = o * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b);
                v.Add(o + d * r); n.Add(d);
                if (i < N && k < K) { int q = i * (K + 1) + k; t.AddRange(new[] { q, q + 1, q + K + 1, q + 1, q + K + 2, q + K + 1 }); }
            }
            Mesh m = new Mesh { name = "Hoop" };
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        });
    }

    // The new moon as a blade: its back towards +x, sharp all round, thick in the middle.
    public static Mesh Sickle() {
        return Keep("sickle", () => {
            const int N = 28;
            List<Vector3> v = new List<Vector3>();
            List<int> t = new List<int>();
            for (int i = 0; i <= N; i++) {
                float k = i / (float)N, a = Mathf.Lerp(-118f, 118f, k) * Mathf.Deg2Rad, w = Mathf.Max(0f, Mathf.Sin(k * Mathf.PI));      // sin(pi) is a hair below zero, and Pow makes NaN of that
                Vector3 o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), inner = o * (1f - 0.42f * Mathf.Pow(w, 0.8f)), mid = o * (1f - 0.17f * w);
                v.Add(o); v.Add(mid + Vector3.back * 0.09f * w); v.Add(inner); v.Add(mid + Vector3.forward * 0.09f * w);
                if (i < N) for (int e = 0; e < 4; e++) { int q = i * 4 + e, r = i * 4 + (e + 1) % 4; t.AddRange(new[] { q, r, q + 4, r, r + 4, q + 4 }); }
            }
            return MeshKit.FlatShaded(v, t, "Sickle");
        });
    }

    public static Material GoldMetal => Mats.Emissive(new Color(1f, 0.7f, 0.24f), new Color(0.34f, 0.19f, 0.04f), 0.75f);
    public static Material SilverMetal => Mats.Emissive(new Color(0.78f, 0.85f, 0.98f), new Color(0.2f, 0.26f, 0.42f), 0.75f);
    public static Material GoldLight => Mats.Emissive(new Color(1f, 0.82f, 0.42f), new Color(2.6f, 1.5f, 0.45f));
    public static Material SilverLight => Mats.Emissive(new Color(0.85f, 0.93f, 1f), new Color(1.1f, 1.6f, 2.6f));

    // The girl whose turn it is, if it is the Twins who throw (somebody else may have copied the weapon).
    public static TwinFigure Thrower(Fortress f) {
        TwinsBody b = f != null && f.commander != null && f.commander.rig != null ? f.commander.rig.GetComponent<TwinsBody>() : null;
        return b != null ? b.Active : null;
    }

    // The arm of the one who throws, held up while her magic works; 90 = towards the enemy, 180 = up.
    public static void Arm(Fortress f, float degrees) { if (f != null && f.CommanderAlive && f.commander.titan == null && f.commander.rig != null) f.commander.rig.SetArm(degrees); }

    // How high the ground, a wall or a roof is at x, seen from `from` downwards; the sea if there is nothing.
    public static float Top(float x, float from, out Collider what) {
        what = null;
        if (!Physics.Raycast(new Vector3(x, from, 0f), Vector3.down, out RaycastHit h, 80f, Layers.SolidMask, QueryTriggerInteraction.Ignore) || h.point.y < World.WaterY) return World.WaterY;
        what = h.collider;
        return h.point.y;
    }
}

// One of the three women (the sisters are put together from simple shapes like the other commanders, she is sculpted): a body that breathes, a head that looks, two arms that reach where they are told (in her own space: x towards the enemy, y up, z away from us).
public class TwinFigure : MonoBehaviour {
    public enum Who { Sun, Moon, Eclipse, Knight }
    internal float UpperLength = 0.185f, ForeLength = 0.175f, stout = 1f;
    internal Vector3 ShoulderAt = new Vector3(0.128f, 1.158f, 0.008f), restAt = new Vector3(0.28f, 0.5f, -0.09f);

    public class Arm {
        public int side;                 // 1 = the enemy's side
        public Vector3? goal;            // where the wrist should be; null = at rest
        public Vector3 at, pole;         // now; where the elbow points
        public float speed = 10f;
        internal Transform upper, fore;
        public Transform Hand => fore;
    }

    public Who who;
    public Transform body, head;
    public Arm near, far;                // near = the enemy's side
    public Material paint;
    public bool shut, limp;
    public float yaw = -15f, lean, nod, look, tilt, smile;      // smile 0..1
    readonly List<GameObject> open = new List<GameObject>();
    GameObject lids;
    internal Transform eyes, hair;       // of a sister
    Transform lips, grin;                // her mouth, and the same one smiling
    public bool faces;                   // the woman of the Lovers: her moons have a face, and her hair and eyes are her own (HerHair)
    float yawNow, leanNow, nodNow, lookNow, tiltNow, t, blinkAt = 2f, size;
    Vector3 last, lag;

    public static TwinFigure Create(Transform parent, Who who, Vector3 at, float scale, Color team, bool faces = false) {
        Transform root = EmpressKit.Pivot(who.ToString(), parent, at);
        root.localScale = Vector3.one * scale;
        TwinFigure f = root.gameObject.AddComponent<TwinFigure>();
        f.who = who;
        f.faces = faces;
        f.Build(team);
        return f;
    }

    void Build(Color team) {
        t = who == Who.Eclipse ? 0f : who == Who.Sun ? 1f : 4f;
        if (who == Who.Knight) { Knight.Build(this, team); Pose(0f, true); return; }
        if (who != Who.Eclipse) { Sister(team, who == Who.Sun); return; }
        paint = TwinsKit.Paint("Eclipse");
        paint.SetColor("_Team", team);
        paint.SetFloat("_Corona", 1f);
        paint.SetFloat("_Shine", 1.1f);
        body = EmpressKit.Pivot("Body", transform, Vector3.zero);
        foreach (TwinsKit.Part p in new[] { TwinsKit.Part.EDress, TwinsKit.Part.ESkirt }) Piece(body, p, Vector3.one);
        head = EmpressKit.Pivot("Head", body, new Vector3(0f, 1.232f, 0.014f));
        Vector3 hs = Vector3.one * 0.131f;
        foreach (TwinsKit.Part p in new[] { TwinsKit.Part.Head, TwinsKit.Part.EHair, TwinsKit.Part.ECrown }) Piece(head, p, hs);
        open.Add(Piece(head, TwinsKit.Part.EEyes, hs));
        open.Add(Piece(head, TwinsKit.Part.Lashes, hs));
        lids = Piece(head, TwinsKit.Part.Lids, hs);
        near = new Arm { side = 1, pole = Pole(1), upper = Piece(transform, TwinsKit.Part.EUpper, Vector3.one).transform, fore = Piece(transform, TwinsKit.Part.EFore, Vector3.one).transform };
        far = new Arm { side = -1, pole = Pole(-1), upper = Piece(transform, TwinsKit.Part.EUpper, Vector3.one).transform, fore = Piece(transform, TwinsKit.Part.EFore, Vector3.one).transform };
        Pose(0f, true);
    }

    // ------------------------------------------------------------------ the sisters: one face, two heads of hair, two gowns
    static readonly Color Skin = new Color(0.98f, 0.84f, 0.77f);

    static Transform Part(Transform t, Mesh m, Vector3 at, Vector3 scale, Material mat, Vector3 turn = default) { return ModelKit.MeshPart(t, m, at, scale, mat, turn).transform; }
    static Transform Box(Transform t, Vector3 at, Vector3 size, Material mat, Vector3 turn = default) { return ModelKit.Part(t, PrimitiveType.Cube, at, size, mat, turn).transform; }

    void Sister(Color team, bool sun) {
        UpperLength = ForeLength = 0.2f;
        ShoulderAt = new Vector3(0.175f, 0.865f, -0.01f);
        Material skin = Mats.Lit(Skin, 0.35f), sash = Mats.Lit(team, 0.4f), metal = sun ? TwinsKit.GoldMetal : TwinsKit.SilverMetal;
        Material gown = Mats.Lit(sun ? new Color(1f, 0.95f, 0.84f) : new Color(0.1f, 0.1f, 0.33f), 0.4f), middle = Mats.Lit(sun ? new Color(1f, 0.82f, 0.45f) : new Color(0.2f, 0.18f, 0.52f), 0.4f), hem = Mats.Lit(sun ? new Color(0.96f, 0.6f, 0.14f) : new Color(0.5f, 0.46f, 0.86f), 0.4f);
        body = EmpressKit.Pivot("Body", transform, Vector3.zero);
        Vector3 turn = new Vector3(0f, 18f, 0f), flat = new Vector3(1f, 1f, 0.88f);
        // three tiers of a bell skirt, a sash in the player's colour, a bodice, bare collarbones
        Part(body, WorldMeshes.Frustum(10, 0.31f, 0.262f, 0.16f), new Vector3(0f, 0.02f, 0f), flat, hem, turn);
        Part(body, WorldMeshes.Frustum(10, 0.268f, 0.2f, 0.17f), new Vector3(0f, 0.17f, 0f), flat, middle, turn);
        Part(body, WorldMeshes.Frustum(10, 0.206f, 0.115f, 0.27f), new Vector3(0f, 0.33f, 0f), flat, gown, turn);
        Part(body, WorldMeshes.Frustum(10, 0.318f, 0.306f, 0.035f), new Vector3(0f, 0.015f, 0f), flat, metal, turn);
        Part(body, WorldMeshes.Frustum(10, 0.124f, 0.121f, 0.05f), new Vector3(0f, 0.575f, 0f), new Vector3(1f, 1f, 0.9f), sash, turn);
        for (int s = -1; s <= 1; s += 2) Box(body, new Vector3(0.022f * s, 0.46f, -0.155f), new Vector3(0.034f, 0.25f, 0.012f), sash, new Vector3(19f, 0f, s * 5f));
        Part(body, WorldMeshes.Frustum(10, 0.118f, 0.172f, 0.22f), new Vector3(0f, 0.62f, 0f), new Vector3(1f, 1f, 0.82f), gown, turn);
        Part(body, WorldMeshes.Frustum(10, 0.176f, 0.17f, 0.022f), new Vector3(0f, 0.828f, 0f), new Vector3(1f, 1f, 0.82f), metal, turn);
        Part(body, WorldMeshes.Frustum(10, 0.166f, 0.09f, 0.07f), new Vector3(0f, 0.84f, 0f), new Vector3(1f, 1f, 0.8f), skin, turn);
        Part(body, WorldMeshes.Frustum(8, 0.052f, 0.05f, 0.12f), new Vector3(0f, 0.89f, 0f), Vector3.one, skin);
        for (int k = -1; k <= 1; k++) {                     // suns or moons round the hem
            Transform at = EmpressKit.Pivot("Emblem", body, Quaternion.Euler(0f, -36f * k, 0f) * new Vector3(0f, 0.115f, -0.287f), new Vector3(17f, -36f * k, 0f));
            if (sun) {
                Part(at, WorldMeshes.Disc(10, 0.036f), new Vector3(0f, 0f, -0.008f), Vector3.one, TwinsKit.GoldLight);
                for (int i = 0; i < 8; i++) Part(at, MeshKit.Cone(3, 0.012f, 0.034f), Quaternion.Euler(0f, 0f, i * 45f) * new Vector3(0f, 0.044f, 0f), new Vector3(1f, 1f, 0.4f), metal, new Vector3(0f, 0f, i * 45f));
            } else if (faces) LoversKit.Aydede(at, new Vector3(0f, 0.012f, -0.012f), 0.066f);
            else {
                Part(at, TwinsKit.Sickle(), Vector3.zero, Vector3.one * 0.05f, TwinsKit.SilverLight, new Vector3(0f, 0f, 200f));
                Part(at, WorldMeshes.Star(0.018f, 0.007f), new Vector3(0.075f, 0.07f, 0.012f), Vector3.one, TwinsKit.SilverLight);
                Part(at, WorldMeshes.Star(0.013f, 0.005f), new Vector3(-0.03f, 0.13f, 0.03f), Vector3.one, TwinsKit.SilverLight);
            }
        }
        near = SisterArm(1, gown, metal, skin);
        far = SisterArm(-1, gown, metal, skin);

        head = EmpressKit.Pivot("Head", body, new Vector3(0f, 0.94f, 0f));
        Material lock_ = Mats.Lit(sun ? new Color(1f, 0.74f, 0.3f) : new Color(0.79f, 0.85f, 0.95f), 0.5f), brow = Mats.Lit(faces ? HerHair.Brow : sun ? new Color(0.62f, 0.35f, 0.1f) : new Color(0.5f, 0.55f, 0.68f), 0.3f), lash = Mats.Lit(new Color(0.1f, 0.06f, 0.07f), 0.3f);
        Material iris = Mats.Lit(faces ? HerHair.Iris : sun ? new Color(0.72f, 0.38f, 0.04f) : new Color(0.13f, 0.32f, 0.78f), 0.85f);
        Part(head, WorldMeshes.Ball(0.222f), new Vector3(0f, 0.235f, 0f), new Vector3(0.97f, 1.03f, 0.97f), skin);
        eyes = EmpressKit.Pivot("Eyes", head, new Vector3(0f, 0.235f, 0f));
        for (int s = -1; s <= 1; s += 2) {
            Part(eyes, WorldMeshes.Ball(0.04f), new Vector3(s * 0.082f, 0f, -0.198f), new Vector3(0.85f, 1.2f, 0.7f), iris);
            Part(eyes, WorldMeshes.Ball(0.012f), new Vector3(s * 0.082f + 0.013f, 0.018f, -0.226f), Vector3.one, Mats.Unlit(Color.white));
            Box(eyes, new Vector3(s * 0.087f, 0.05f, -0.21f), new Vector3(0.076f, 0.014f, 0.02f), lash);
            Box(head, new Vector3(s * 0.085f, 0.326f, -0.206f), new Vector3(0.06f, 0.011f, 0.015f), brow, new Vector3(0f, 0f, s * -6f));
        }
        Part(head, WorldMeshes.Ball(0.019f), new Vector3(0f, 0.168f, -0.222f), Vector3.one, skin);
        Mouth(Part(head, WorldMeshes.Ball(0.025f), new Vector3(0f, 0.115f, -0.2f), new Vector3(1.35f, 0.55f, 0.6f), Mats.Lit(new Color(0.8f, 0.3f, 0.3f), 0.6f)));
        if (!faces) Part(head, WorldMeshes.Dome(12, 4, 0.245f), new Vector3(0f, 0.262f, 0.018f), Vector3.one, lock_);
        hair = faces ? HerHair.Dress(head) : EmpressKit.Pivot("Hair", head, new Vector3(0f, 0.28f, 0.1f));
        if (sun) {                                          // parted in the middle, waves down to the waist
            Part(hair, WorldMeshes.Frustum(8, 0.19f, 0.235f, 0.5f), new Vector3(0f, -0.5f, 0f), new Vector3(1f, 1f, 0.55f), lock_);
            for (int i = -2; i <= 2; i++) Part(hair, WorldMeshes.Ball(0.085f), new Vector3(i * 0.082f, -0.52f - 0.035f * (i & 1), 0f), new Vector3(0.95f, 1.25f, 0.85f), lock_);
            for (int s = -1; s <= 1; s += 2) {
                Part(head, WorldMeshes.Ball(0.1f), new Vector3(s * 0.125f, 0.365f, -0.135f), new Vector3(1.15f, 0.6f, 0.75f), lock_, new Vector3(0f, 0f, s * -26f));
                Part(head, WorldMeshes.Frustum(6, 0.04f, 0.075f, 0.5f), new Vector3(s * 0.205f, -0.2f, -0.06f), new Vector3(0.8f, 1f, 0.8f), lock_, new Vector3(0f, 0f, s * 2f));
                for (int i = 0; i < 4; i++) Part(head, WorldMeshes.Ball(0.078f - 0.009f * i), new Vector3(s * (0.212f + (i % 2 == 0 ? 0.016f : -0.012f)), 0.17f - 0.125f * i, -0.07f), new Vector3(0.72f, 1.25f, 0.8f), lock_, new Vector3(0f, 0f, (i % 2 == 0 ? -14f : 14f) * s));
            }
        } else if (!faces) {                                // straight as moonlight, cut over the brow
            Part(hair, WorldMeshes.Frustum(8, 0.215f, 0.235f, 0.74f), new Vector3(0f, -0.72f, 0f), new Vector3(1f, 1f, 0.5f), lock_);
            for (int i = -2; i <= 2; i++) Box(head, Quaternion.Euler(0f, i * -21f, 0f) * new Vector3(0f, 0.385f - 0.006f * Mathf.Abs(i), -0.215f), new Vector3(0.084f, 0.085f, 0.035f), lock_, new Vector3(9f, i * -21f, 0f));
            for (int s = -1; s <= 1; s += 2) {
                Box(head, new Vector3(s * 0.216f, 0.09f, -0.075f), new Vector3(0.045f, 0.56f, 0.075f), lock_, new Vector3(0f, s * 16f, s * 2f));
                Box(head, new Vector3(s * 0.2f, 0.02f, -0.125f), new Vector3(0.028f, 0.42f, 0.03f), lock_, new Vector3(0f, s * 30f, s * 2f));
            }
        }
        Transform crown = EmpressKit.Pivot("Crown", head, new Vector3(0f, 0.4f, -0.005f), new Vector3(-9f, 0f, 0f));
        Part(crown, WorldMeshes.Frustum(14, 0.224f, 0.23f, 0.026f), Vector3.zero, Vector3.one, metal);
        if (sun) {
            for (int k = -4; k <= 4; k++) Part(crown, MeshKit.Cone(4, 0.02f, k == 0 ? 0.2f : k % 2 == 0 ? 0.14f : 0.09f), Quaternion.Euler(0f, k * -23f, 0f) * new Vector3(0f, 0.015f, -0.222f), Vector3.one, metal, new Vector3(-8f, k * -23f, 0f));
            Part(crown, WorldMeshes.Ball(0.034f), new Vector3(0f, 0.03f, -0.236f), new Vector3(1f, 1f, 0.6f), TwinsKit.GoldLight);
        } else {
            if (faces) LoversKit.Aydede(crown, new Vector3(0f, 0.115f, -0.236f), 0.095f);
            else {
                Part(crown, TwinsKit.Sickle(), new Vector3(0f, 0.1f, -0.228f), Vector3.one * 0.085f, metal, new Vector3(0f, 0f, -90f));
                Part(crown, WorldMeshes.Star(0.034f, 0.012f), new Vector3(0f, 0.122f, -0.24f), Vector3.one, TwinsKit.SilverLight);
            }
            for (int k = -2; k <= 2; k++) if (k != 0) Part(crown, WorldMeshes.Ball(0.014f), Quaternion.Euler(0f, k * -26f, 0f) * new Vector3(0f, 0.034f, -0.226f), Vector3.one, TwinsKit.SilverLight);
        }
        Pose(0f, true);
    }

    Arm SisterArm(int side, Material sleeve, Material cuff, Material skin) {
        Transform up = EmpressKit.Pivot("Upper", transform, Vector3.zero), low = EmpressKit.Pivot("Fore", transform, Vector3.zero);
        Part(up, WorldMeshes.Ball(0.07f), Vector3.zero, new Vector3(1f, 0.95f, 1f), sleeve);
        Part(up, WorldMeshes.Frustum(6, 0.042f, 0.05f, UpperLength), new Vector3(0f, -UpperLength, 0f), Vector3.one, sleeve);
        Part(low, WorldMeshes.Ball(0.044f), Vector3.zero, Vector3.one, sleeve);
        Part(low, WorldMeshes.Frustum(6, 0.034f, 0.042f, ForeLength), new Vector3(0f, -ForeLength, 0f), Vector3.one, skin);
        Part(low, WorldMeshes.Frustum(6, 0.056f, 0.042f, 0.05f), new Vector3(0f, -0.17f, 0f), Vector3.one, cuff);
        Part(low, WorldMeshes.Ball(0.047f), new Vector3(0f, -ForeLength - 0.03f, 0f), Vector3.one, skin);
        return new Arm { side = side, pole = Pole(side), upper = up, fore = low };
    }

    GameObject Piece(Transform parent, TwinsKit.Part p, Vector3 scale) {
        GameObject g = ModelKit.MeshPart(parent, TwinsKit.Body(p), Vector3.zero, scale, paint);
        g.name = p.ToString();
        return g;
    }

    static Vector3 Pole(int side) { return new Vector3(0.62f * side, -0.45f, 0.65f); }
    public Vector3 Shoulder(int side) { return body.localPosition + body.localRotation * new Vector3(ShoulderAt.x * side, ShoulderAt.y, ShoulderAt.z); }
    // A wrist `reach` (0..1) of an arm's length from the shoulder: 0 degrees hanging, 90 towards the enemy, 180 straight up.
    public Vector3 Reach(Arm a, float degrees, float reach, float forward = 0f) {
        float r = degrees * Mathf.Deg2Rad;
        return Shoulder(a.side) + new Vector3(Mathf.Sin(r), -Mathf.Cos(r), -forward).normalized * ((UpperLength + ForeLength) * reach);
    }
    public Vector3 Palm(Arm a) { return a.fore.TransformPoint(new Vector3(0f, -ForeLength - 0.05f, 0f)); }
    bool Small => paint == null;

    void LateUpdate() { Pose(Time.deltaTime, false); }

    internal void Mouth(Transform still) {
        lips = still;
        grin = EmpressKit.Pivot("Smile", still.parent, still.localPosition + new Vector3(0f, -0.006f, 0f));
        Material m = still.GetComponent<MeshRenderer>().sharedMaterial;
        Vector3 On(int i) { float x = i / 4f; return new Vector3(0.056f * x, 0.026f * x * x, -0.007f + 0.018f * x * x); }
        for (int i = -4; i < 4; i++) EmpressKit.Rod(grin, On(i), On(i + 1), 0.0105f - 0.0013f * Mathf.Abs(i), 0.0105f - 0.0013f * Mathf.Abs(i + 1), m);
        grin.gameObject.SetActive(false);
    }

    internal void Smile(float k) {
        if (lips == null) return;
        bool on = k > 0.02f;
        if (grin.gameObject.activeSelf != on) { grin.gameObject.SetActive(on); lips.gameObject.SetActive(!on); }
        grin.localScale = new Vector3(Mathf.Lerp(0.6f, 1f, k), Mathf.Lerp(0.3f, 1f, k), 1f);
    }

    public void Pose(float dt, bool now) {
        t += dt;
        float Soft(float rate) { return now ? 1f : 1f - Mathf.Exp(-rate * dt); }
        float breath = Mathf.Sin(t * 1.9f), calm = who == Who.Eclipse ? 1.6f : 1f;
        yawNow = Mathf.Lerp(yawNow, yaw, Soft(7f)); leanNow = Mathf.Lerp(leanNow, lean, Soft(7f)); nodNow = Mathf.Lerp(nodNow, nod, Soft(7f)); lookNow = Mathf.Lerp(lookNow, look, Soft(7f)); tiltNow = Mathf.Lerp(tiltNow, tilt, Soft(7f));
        body.localRotation = Quaternion.Euler(leanNow, yawNow, 0.8f * calm * Mathf.Sin(t * 0.9f));
        body.localPosition = new Vector3(0f, 0.004f * breath, 0f);
        head.localRotation = Quaternion.Euler(nodNow + 1.2f * Mathf.Sin(t * 0.8f), lookNow + 3f * Mathf.Sin(t * 0.43f), tiltNow + 1.5f * Mathf.Sin(t * 0.61f));
        blinkAt -= dt;
        if (blinkAt < 0f) blinkAt = UnityEngine.Random.Range(2.2f, 5f);
        bool closed = shut || blinkAt < 0.11f && !now;
        if (Small) {
            eyes.localScale = new Vector3(1f, closed ? 0.12f : 1f, 1f);
            Smile(smile);
            hair.localRotation = Quaternion.Euler(-4f - 3f * Mathf.Sin(t * 1.7f), 0f, Mathf.Clamp(lag.x * 40f, -14f, 14f) * Mathf.Sign(transform.lossyScale.x));      // the hem swings
        } else if (lids.activeSelf != closed || now) { lids.SetActive(closed); foreach (GameObject g in open) g.SetActive(!closed); }
        Follow(near, Soft(near.speed), breath);
        Follow(far, Soft(far.speed), breath);

        Vector3 at = transform.position;
        float s = Mathf.Abs(transform.lossyScale.y);
        Vector3 v = dt > 0f && !now ? Vector3.ClampMagnitude((at - last) / dt, 6f * s) : Vector3.zero;
        last = at;
        lag = Vector3.Lerp(lag, -0.11f * v, Soft(6f));
        if (Small) return;
        paint.SetVector("_Lag", lag);
        if (s != size) { size = s; paint.SetFloat("_Size", s); paint.SetFloat("_Loose", 0.045f * s); }
    }

    // Keeps a wrist out of her: the gown and the head.
    Vector3 Clear(Vector3 p) {
        if (p.y < (Small ? 0.95f : 1.27f)) {
            float r = Small ? Mathf.Lerp(0.33f, 0.17f, p.y / 0.6f) * stout : p.y > 0.95f ? 0.165f : 0.165f + 0.30f * Mathf.Pow(Mathf.Clamp01((0.95f - p.y) / 0.93f), 0.62f) * 0.75f, k = new Vector2(p.x, p.z * 1.1f).magnitude / r;
            if (k < 1f && k > 0.01f) { p.x /= k; p.z /= k; }
        }
        Vector3 c = body.localPosition + body.localRotation * new Vector3(0f, Small ? 1.17f : 1.42f, 0f), d = p - c;
        float round = Small ? 0.3f : 0.24f;
        return d.magnitude < round ? c + (d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.back) * round : p;
    }

    void Follow(Arm a, float soft, float breath) {
        Vector3 shoulder = Shoulder(a.side), goal = limp ? shoulder + new Vector3(0.05f * a.side, -0.34f, -0.03f) : a.goal ?? (Small ? new Vector3(restAt.x * a.side, restAt.y + 0.006f * breath, restAt.z) : new Vector3(0.235f * a.side, 0.835f + 0.006f * breath, -0.075f));
        a.at = soft >= 1f ? goal : shoulder + Vector3.Slerp(a.at - shoulder, goal - shoulder, soft);
        Vector3 wrist = Clear(a.at), reach = wrist - shoulder;
        float up = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.2f, 0.7f, reach.normalized.y));
        a.pole = Vector3.Slerp(a.pole, Vector3.Lerp(Pole(a.side), new Vector3(0.95f * a.side, -0.35f, 0.1f), up), soft >= 1f ? 1f : 0.3f).normalized;
        float u = UpperLength, f = ForeLength, dist = Mathf.Clamp(reach.magnitude, 0.09f, (u + f) * 0.998f);
        Vector3 dir = reach.normalized, off = Vector3.ProjectOnPlane(a.pole, dir).normalized;
        float along = (u * u - f * f + dist * dist) / (2f * dist);
        Vector3 elbow = shoulder + dir * along + off * Mathf.Sqrt(Mathf.Max(0f, u * u - along * along)), hand = shoulder + dir * dist, hinge = Vector3.Cross(dir, off);
        Set(a.upper, shoulder, elbow, hinge, a.side);
        Set(a.fore, elbow, hand, hinge, a.side);
    }

    static void Set(Transform t, Vector3 from, Vector3 to, Vector3 hinge, int side) {
        Vector3 down = (to - from).normalized;
        t.localPosition = from;
        t.localRotation = Quaternion.LookRotation(Vector3.Cross(hinge, down), -down);
        t.localScale = new Vector3(side, 1f, 1f);
    }

    void OnDestroy() { if (Application.isPlaying && paint != null) Object.Destroy(paint); }
}
