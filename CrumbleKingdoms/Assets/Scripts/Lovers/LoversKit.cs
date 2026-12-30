using System;
using System.Collections.Generic;
using UnityEngine;

// The Lovers' common things: the moon with a face (she wears it), the star (he wears it), the night both are dressed in, and what each of them holds.
public static class LoversKit {
    public static readonly Color Silver = new Color(0.8f, 0.88f, 1f), Gold = new Color(1f, 0.8f, 0.42f), Rose = new Color(1f, 0.42f, 0.55f), Night = new Color(0.1f, 0.12f, 0.36f);
    public static readonly Color SilverHdr = new Color(1.2f, 1.7f, 2.8f), GoldHdr = new Color(2.8f, 1.7f, 0.6f), RoseHdr = new Color(2.6f, 0.6f, 0.95f);

    public static Material MoonStuff => Mats.Emissive(new Color(0.93f, 0.95f, 1f), new Color(0.34f, 0.4f, 0.6f), 0.6f);
    public static Material StarStuff => Mats.Emissive(new Color(1f, 0.84f, 0.48f), new Color(0.75f, 0.45f, 0.12f), 0.6f);
    public static Material Steel => Mats.Emissive(new Color(0.66f, 0.72f, 0.84f), new Color(0.05f, 0.06f, 0.1f), 0.75f);
    public static Material Ink => Mats.Lit(new Color(0.16f, 0.2f, 0.42f), 0.4f);
    public static Material Blush => Mats.Lit(new Color(1f, 0.66f, 0.72f), 0.3f);

    static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
    public static Mesh Keep(string key, Func<Mesh> make) { return meshes.TryGetValue(key, out Mesh m) && m != null ? m : meshes[key] = make(); }

    // ------------------------------------------------------------------ the man in the moon: a crescent whose inner edge is a face seen from the side, looking towards -x
    // brow, nose, lips, chin from the upper horn to the lower one, for a moon of radius 1
    static readonly Vector2[] Profile = {
        new Vector2(-0.46f, 0.888f), new Vector2(-0.24f, 0.85f), new Vector2(-0.05f, 0.76f), new Vector2(0.08f, 0.64f), new Vector2(0.145f, 0.52f), new Vector2(0.15f, 0.42f), new Vector2(0.2f, 0.335f), new Vector2(0.23f, 0.28f),
        new Vector2(0.16f, 0.19f), new Vector2(0.07f, 0.09f), new Vector2(-0.015f, 0.01f), new Vector2(0.02f, -0.045f), new Vector2(0.15f, -0.075f), new Vector2(0.125f, -0.12f), new Vector2(0.09f, -0.16f), new Vector2(0.18f, -0.195f),
        new Vector2(0.105f, -0.235f), new Vector2(0.125f, -0.285f), new Vector2(0.2f, -0.315f), new Vector2(0.14f, -0.375f), new Vector2(0.1f, -0.44f), new Vector2(0.115f, -0.51f), new Vector2(0.17f, -0.57f), new Vector2(0.13f, -0.65f),
        new Vector2(0.0f, -0.76f), new Vector2(-0.2f, -0.85f), new Vector2(-0.46f, -0.888f) };

    public static Mesh MoonFace() {
        return Keep("moonface", () => {
            int n = Profile.Length;
            float[] across = { 0f, 0.16f, 0.42f, 0.74f, 1f }, high = { 0f, 0.7f, 1f, 0.78f, 0f };
            List<Vector3> v = new List<Vector3>();
            List<int> t = new List<int>();
            for (int side = -1; side <= 1; side += 2) {
                int from = v.Count;
                for (int i = 0; i < n; i++) {
                    float a = Mathf.Lerp(117.4f, -117.4f, i / (n - 1f)) * Mathf.Deg2Rad;
                    Vector2 outer = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    float thick = Mathf.Min(0.2f, (outer - Profile[i]).magnitude * 0.32f);
                    for (int k = 0; k < 5; k++) { Vector2 p = Vector2.Lerp(Profile[i], outer, across[k]); v.Add(new Vector3(p.x, p.y, side * thick * high[k])); }
                }
                for (int i = 0; i + 1 < n; i++) for (int k = 0; k < 4; k++) {
                    int a = from + i * 5 + k, b = a + 1, c = a + 5, d = a + 6;
                    if (side < 0) t.AddRange(new[] { a, b, c, b, d, c }); else t.AddRange(new[] { a, c, b, b, c, d });
                }
            }
            return MeshKit.FlatShaded(v, t, "Moon face");
        });
    }

    // A thin arc in the xy plane (an eyelid, a smile): from one angle to the other, w = half its width in the middle.
    static Mesh Arc(string key, float from, float to, float w) {
        return Keep("arc" + key, () => {
            const int N = 9;
            List<Vector3> v = new List<Vector3>();
            List<int> t = new List<int>();
            for (int i = 0; i <= N; i++) {
                float k = i / (float)N, a = Mathf.Lerp(from, to, k) * Mathf.Deg2Rad, h = w * (0.35f + 0.65f * Mathf.Sin(k * Mathf.PI));
                Vector3 o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                v.Add(o * (1f + h)); v.Add(o * (1f - h));
                if (i < N) { int q = i * 2; t.AddRange(new[] { q, q + 1, q + 2, q + 1, q + 3, q + 2, q, q + 2, q + 1, q + 1, q + 2, q + 3 }); }
            }
            return MeshKit.FlatShaded(v, t, "Arc");
        });
    }

    // Grandfather Moon, asleep and smiling, a star hanging from his upper horn. r = his radius; he looks towards -x of the pivot this returns.
    public static Transform Aydede(Transform parent, Vector3 at, float r, Material stuff = null, bool star = true) {
        Transform m = EmpressKit.Pivot("Aydede", parent, at);
        m.localScale = Vector3.one * r;
        ModelKit.MeshPart(m, MoonFace(), Vector3.zero, Vector3.one, stuff != null ? stuff : MoonStuff);
        for (int s = -1; s <= 1; s += 2) {                    // the same on both sides
            ModelKit.MeshPart(m, Arc("lid", 200f, 335f, 0.16f), new Vector3(0.37f, 0.3f, s * 0.2f), Vector3.one * 0.105f, Ink);
            for (int i = 0; i < 3; i++) {
                float a = (222f + 38f * i) * Mathf.Deg2Rad;
                Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                EmpressKit.Rod(m, new Vector3(0.37f, 0.3f, s * 0.2f) + d * 0.1f, new Vector3(0.37f, 0.3f, s * 0.205f) + d * 0.165f, 0.013f, 0.005f, Ink);
            }
            ModelKit.MeshPart(m, Arc("brow", 45f, 140f, 0.12f), new Vector3(0.37f, 0.34f, s * 0.19f), Vector3.one * 0.16f, Ink);
            ModelKit.MeshPart(m, Arc("smile", 215f, 300f, 0.1f), new Vector3(0.3f, -0.07f, s * 0.165f), Vector3.one * 0.165f, Ink);
            ModelKit.MeshPart(m, WorldMeshes.Ball(0.1f), new Vector3(0.47f, -0.02f, s * 0.17f), new Vector3(1f, 0.8f, 0.45f), Blush);
        }
        if (star) ModelKit.MeshPart(m, Star5(), new Vector3(-0.52f, 0.62f, 0f), Vector3.one * 0.2f, StarStuff, new Vector3(0f, 0f, 12f));
        return m;
    }

    // ------------------------------------------------------------------ a five-pointed star with raised edges, radius 1, facing along z
    public static Mesh Star5(float inner = 0.44f, float thick = 0.26f) {
        return Keep("star5" + inner + "_" + thick, () => {
            List<Vector3> v = new List<Vector3>();
            List<int> t = new List<int>();
            for (int i = 0; i < 10; i++) { float a = (90f + 36f * i) * Mathf.Deg2Rad, r = i % 2 == 0 ? 1f : inner; v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f)); }
            v.Add(Vector3.back * thick); v.Add(Vector3.forward * thick);
            for (int i = 0; i < 10; i++) { int j = (i + 1) % 10; t.AddRange(new[] { 10, j, i, 11, i, j }); }
            return MeshKit.FlatShaded(v, t, "Star5");
        });
    }

    // ------------------------------------------------------------------ the cloth both wear when they are one: Resources/Lovers/Night.shader
    static Shader night;
    public static Material NightCloth(Color top, Color hem, float stars = 1f) {
        if (night == null) night = Resources.Load<Shader>("Lovers/Night");
        Material m = new Material(night) { name = "Lovers night" };
        m.SetColor("_Top", top);
        m.SetColor("_Hem", hem);
        m.SetFloat("_Stars", stars);
        return m;
    }

    // ------------------------------------------------------------------ helpers
    public static Transform Part(Transform t, Mesh m, Vector3 at, Vector3 scale, Material mat, Vector3 turn = default) { return ModelKit.MeshPart(t, m, at, scale, mat, turn).transform; }
    public static Transform Box(Transform t, Vector3 at, Vector3 size, Material mat, Vector3 turn = default) { return ModelKit.Part(t, PrimitiveType.Cube, at, size, mat, turn).transform; }
    public static LoverBody Body(Fortress f) { return f != null && f.commander != null && f.commander.rig != null ? f.commander.rig.GetComponent<LoverBody>() : null; }
    public static HeroClass Other(HeroClass c) { return c == HeroClass.LoversHim ? HeroClass.Lovers : HeroClass.LoversHim; }
    public static bool Is(HeroClass c) { return c == HeroClass.Lovers || c == HeroClass.LoversHim; }
}

// He: a knight with bare arms, as broad as she is slender. Same size and joints as the sisters (TwinFigure), so that everything that moves them moves him.
public static class Knight {
    static readonly Color Skin = new Color(0.9f, 0.66f, 0.5f), Hair = new Color(0.2f, 0.12f, 0.08f);
    static Transform Part(Transform t, Mesh m, Vector3 at, Vector3 scale, Material mat, Vector3 turn = default) { return LoversKit.Part(t, m, at, scale, mat, turn); }
    static Transform Box(Transform t, Vector3 at, Vector3 size, Material mat, Vector3 turn = default) { return LoversKit.Box(t, at, size, mat, turn); }

    public static void Build(TwinFigure f, Color team) {
        f.UpperLength = f.ForeLength = 0.232f;
        f.ShoulderAt = new Vector3(0.315f, 0.9f, -0.01f);
        f.restAt = new Vector3(0.43f, 0.47f, -0.12f);
        f.stout = 1.25f;
        Material skin = Mats.Lit(Skin, 0.35f), steel = LoversKit.Steel, gold = LoversKit.StarStuff, blue = Mats.Lit(new Color(0.12f, 0.15f, 0.42f), 0.35f), dark = Mats.Lit(new Color(0.07f, 0.08f, 0.2f), 0.3f), sash = Mats.Lit(team, 0.35f);
        Transform t = f.body = EmpressKit.Pivot("Body", f.transform, Vector3.zero);
        Vector3 octagon = new Vector3(0f, 22.5f, 0f), deep = new Vector3(1f, 1f, 0.8f);

        // legs in greaves
        for (int s = -1; s <= 1; s += 2) {
            Part(t, WorldMeshes.Frustum(6, 0.092f, 0.12f, 0.3f), new Vector3(s * 0.13f, 0.17f, 0f), Vector3.one, dark);
            Part(t, WorldMeshes.Frustum(6, 0.08f, 0.098f, 0.2f), new Vector3(s * 0.13f, 0.04f, 0f), Vector3.one, steel);
            Part(t, WorldMeshes.Frustum(6, 0.1f, 0.072f, 0.09f), new Vector3(s * 0.13f, 0f, -0.035f), new Vector3(1f, 1f, 1.5f), steel);
            Part(t, WorldMeshes.Ball(0.075f), new Vector3(s * 0.13f, 0.265f, -0.055f), new Vector3(1f, 1f, 0.7f), steel);
        }
        // a plate over chest and shoulders with a ridge down the middle, two bands over the belly, a collar; nothing round
        Part(t, WorldMeshes.Frustum(8, 0.2f, 0.31f, 0.4f), new Vector3(0f, 0.49f, 0f), deep, steel, octagon);
        Part(t, WorldMeshes.Frustum(8, 0.31f, 0.17f, 0.085f), new Vector3(0f, 0.89f, 0f), deep, steel, octagon);
        Part(t, WorldMeshes.Frustum(8, 0.15f, 0.128f, 0.06f), new Vector3(0f, 0.945f, -0.01f), Vector3.one, steel, octagon);
        Part(t, WorldMeshes.Frustum(8, 0.136f, 0.134f, 0.016f), new Vector3(0f, 0.998f, -0.01f), Vector3.one, gold, octagon);
        for (int i = 0; i < 2; i++) Part(t, WorldMeshes.Frustum(8, 0.232f + 0.016f * i, 0.224f + 0.016f * i, 0.055f), new Vector3(0f, 0.515f + 0.058f * i, 0f), deep, i == 0 ? steel : dark, octagon);
        Part(t, LoversKit.Keep("breastplate", () => {
            Vector3[] rim = { new Vector3(0.215f, 0.895f, -0.185f), new Vector3(0.265f, 0.79f, -0.14f), new Vector3(0.19f, 0.645f, -0.155f), new Vector3(0f, 0.55f, -0.2f) }, ridge = { new Vector3(0f, 0.9f, -0.24f), new Vector3(0f, 0.78f, -0.285f), new Vector3(0f, 0.645f, -0.262f), new Vector3(0f, 0.55f, -0.2f) };
            List<Vector3> v = new List<Vector3>();
            List<int> q = new List<int>();
            for (int s = -1; s <= 1; s += 2) {
                int n = v.Count;
                for (int i = 0; i < 4; i++) { v.Add(new Vector3(rim[i].x * s, rim[i].y, rim[i].z)); v.Add(ridge[i]); }
                for (int i = 0; i < 3; i++) { int a = n + i * 2, b = a + 1, c = a + 2, d = a + 3; q.AddRange(s < 0 ? new[] { a, b, c, b, d, c } : new[] { a, c, b, b, c, d }); }
                v.Add(new Vector3(0.2f * s, 0.9f, -0.05f)); v.Add(new Vector3(0.26f * s, 0.79f, -0.05f));
                q.AddRange(s < 0 ? new[] { n + 8, n, n + 9, n, n + 2, n + 9 } : new[] { n + 8, n + 9, n, n, n + 9, n + 2 });
            }
            return MeshKit.FlatShaded(v, q, "Breastplate");
        }), Vector3.zero, Vector3.one, steel);
        for (int s = -1; s <= 1; s += 2) {
            EmpressKit.Rod(t, new Vector3(s * 0.215f, 0.895f, -0.185f), new Vector3(0f, 0.9f, -0.242f), 0.011f, 0.011f, gold);
            EmpressKit.Rod(t, new Vector3(s * 0.265f, 0.79f, -0.142f), new Vector3(s * 0.19f, 0.645f, -0.158f), 0.011f, 0.011f, gold);
            EmpressKit.Rod(t, new Vector3(s * 0.19f, 0.645f, -0.158f), new Vector3(0f, 0.55f, -0.203f), 0.011f, 0.011f, gold);
        }
        Part(t, LoversKit.Star5(), new Vector3(0f, 0.765f, -0.292f), Vector3.one * 0.082f, gold);          // his star
        // belt in the player's colour, plates and cloth below it
        Part(t, WorldMeshes.Frustum(8, 0.226f, 0.222f, 0.07f), new Vector3(0f, 0.465f, 0f), new Vector3(1f, 1f, 0.84f), sash, octagon);
        Box(t, new Vector3(0f, 0.5f, -0.2f), new Vector3(0.085f, 0.075f, 0.03f), gold);
        Part(t, WorldMeshes.Frustum(8, 0.25f, 0.215f, 0.15f), new Vector3(0f, 0.32f, 0f), new Vector3(1f, 1f, 0.84f), blue, octagon);
        Box(t, new Vector3(0f, 0.34f, -0.205f), new Vector3(0.12f, 0.28f, 0.025f), blue, new Vector3(5f, 0f, 0f));
        for (int s = -1; s <= 1; s += 2) Box(t, new Vector3(s * 0.165f, 0.39f, -0.13f), new Vector3(0.15f, 0.17f, 0.035f), steel, new Vector3(9f, s * -38f, s * 5f));

        f.near = Arm(f, 1, skin, steel, gold);
        f.far = Arm(f, -1, skin, steel, gold);
        Head(f, t, skin);

        // a short cape in her blue
        f.hair = EmpressKit.Pivot("Cape", t, new Vector3(0f, 0.89f, 0.15f));
        Part(f.hair, WorldMeshes.Frustum(8, 0.33f, 0.25f, 0.68f), new Vector3(0f, -0.68f, 0.03f), new Vector3(1f, 1f, 0.3f), blue, octagon);
        Part(f.hair, WorldMeshes.Frustum(8, 0.337f, 0.33f, 0.03f), new Vector3(0f, -0.68f, 0.03f), new Vector3(1f, 1f, 0.31f), gold, octagon);
        Part(f.hair, WorldMeshes.Frustum(8, 0.27f, 0.25f, 0.06f), new Vector3(0f, -0.03f, 0.01f), new Vector3(1f, 1f, 0.38f), blue, octagon);
    }

    static TwinFigure.Arm Arm(TwinFigure f, int side, Material skin, Material steel, Material gold) {
        Transform up = EmpressKit.Pivot("Upper", f.transform, Vector3.zero), low = EmpressKit.Pivot("Fore", f.transform, Vector3.zero);
        float u = f.UpperLength, l = f.ForeLength;
        Part(up, WorldMeshes.Ball(0.125f), Vector3.zero, Vector3.one, skin);
        Part(up, WorldMeshes.Frustum(6, 0.075f, 0.1f, u), new Vector3(0f, -u, 0f), Vector3.one, skin);
        Part(up, WorldMeshes.Ball(0.088f), new Vector3(0f, -0.13f, -0.028f), new Vector3(0.95f, 1.2f, 0.9f), skin);                     // the biceps
        Part(up, WorldMeshes.Dome(8, 3, 0.15f), new Vector3(0.012f, 0.005f, 0f), new Vector3(1f, 0.92f, 1f), steel, new Vector3(0f, 0f, -24f));   // the pauldron and its rim
        Part(up, WorldMeshes.Frustum(8, 0.154f, 0.15f, 0.022f), new Vector3(0.012f, -0.005f, 0f), Vector3.one, gold, new Vector3(0f, 0f, -24f));
        Part(low, WorldMeshes.Ball(0.078f), Vector3.zero, Vector3.one, skin);
        Part(low, WorldMeshes.Frustum(6, 0.066f, 0.092f, l), new Vector3(0f, -l, 0f), Vector3.one, steel);
        Part(low, WorldMeshes.Frustum(6, 0.094f, 0.09f, 0.022f), new Vector3(0f, -0.022f, 0f), Vector3.one, gold);
        Part(low, WorldMeshes.Ball(0.078f), new Vector3(0f, -l - 0.035f, 0f), new Vector3(0.9f, 1f, 1f), skin);
        return new TwinFigure.Arm { side = side, pole = new Vector3(0.62f * side, -0.45f, 0.65f), upper = up, fore = low };
    }

    static void Head(TwinFigure f, Transform t, Material skin) {
        Transform h = f.head = EmpressKit.Pivot("Head", t, new Vector3(0f, 1.0f, -0.01f));
        Material hair = Mats.Lit(Hair, 0.35f), iris = Mats.Lit(new Color(0.22f, 0.11f, 0.05f), 0.85f), shade = Mats.Lit(new Color(0.74f, 0.52f, 0.4f), 0.2f);
        Part(h, WorldMeshes.Ball(0.225f), new Vector3(0f, 0.235f, 0f), new Vector3(0.96f, 1.03f, 0.97f), skin);
        Part(h, WorldMeshes.Frustum(6, 0.095f, 0.165f, 0.15f), new Vector3(0f, 0.012f, -0.055f), new Vector3(1.05f, 1f, 0.95f), skin, new Vector3(0f, 30f, 0f));       // the jaw, the chin
        Part(h, WorldMeshes.Frustum(6, 0.066f, 0.115f, 0.085f), new Vector3(0f, 0.006f, -0.1f), new Vector3(1f, 1f, 0.85f), skin);
        f.eyes = EmpressKit.Pivot("Eyes", h, new Vector3(0f, 0.235f, 0f));
        for (int s = -1; s <= 1; s += 2) {
            Part(f.eyes, WorldMeshes.Ball(0.04f), new Vector3(s * 0.082f, 0f, -0.2f), new Vector3(0.85f, 1.2f, 0.7f), iris);                                          // like hers
            Part(f.eyes, WorldMeshes.Ball(0.012f), new Vector3(s * 0.082f + 0.013f, 0.018f, -0.228f), Vector3.one, Mats.Unlit(Color.white));
            Box(f.eyes, new Vector3(s * 0.087f, 0.05f, -0.212f), new Vector3(0.076f, 0.014f, 0.02f), hair);
            Box(h, new Vector3(s * 0.088f, 0.31f, -0.216f), new Vector3(0.095f, 0.026f, 0.028f), hair, new Vector3(0f, s * -8f, s * 2f));
            Part(h, WorldMeshes.Ball(0.045f), new Vector3(s * 0.216f, 0.22f, 0.01f), new Vector3(0.6f, 1f, 0.9f), skin);
            Box(h, new Vector3(s * 0.2f, 0.21f, -0.06f), new Vector3(0.03f, 0.14f, 0.06f), hair);                                                                    // sideburns
        }
        Part(h, MeshKit.Cone(4, 0.032f, 0.1f), new Vector3(0f, 0.17f, -0.226f), new Vector3(0.8f, 1f, 0.75f), skin, new Vector3(13f, 45f, 0f));
        f.Mouth(Part(h, WorldMeshes.Ball(0.026f), new Vector3(0f, 0.107f, -0.196f), new Vector3(1.5f, 0.42f, 0.6f), Mats.Lit(new Color(0.72f, 0.36f, 0.32f), 0.4f)));
        // short hair, swept up from his brow
        Part(h, WorldMeshes.Dome(10, 4, 0.243f), new Vector3(0f, 0.272f, 0.024f), new Vector3(0.98f, 1f, 0.98f), hair, new Vector3(-6f, 0f, 0f));
        Part(h, WorldMeshes.Ball(0.224f), new Vector3(0f, 0.215f, 0.058f), new Vector3(1f, 1.02f, 0.9f), hair);
        float[,] tufts = { { -0.13f, 0.43f, -0.15f, 20f }, { -0.045f, 0.465f, -0.175f, 8f }, { 0.045f, 0.465f, -0.175f, -14f }, { 0.13f, 0.43f, -0.15f, -30f }, { -0.09f, 0.49f, -0.06f, 14f }, { 0.02f, 0.505f, -0.07f, -4f }, { 0.11f, 0.485f, -0.05f, -24f }, { -0.03f, 0.5f, 0.05f, 8f }, { 0.07f, 0.49f, 0.06f, -12f } };
        for (int i = 0; i < 9; i++) Part(h, MeshKit.Cone(5, 0.07f, i < 4 ? 0.135f : 0.12f), new Vector3(tufts[i, 0], tufts[i, 1] - 0.045f, tufts[i, 2]), new Vector3(1f, 1f, 0.85f), hair, new Vector3(i < 4 ? 24f : 38f, 0f, tufts[i, 3]));
        Part(h, WorldMeshes.Frustum(10, 0.2f, 0.196f, 0.012f), new Vector3(0f, 0.036f, -0.02f), new Vector3(0.6f, 1f, 0.8f), shade);
    }
}
