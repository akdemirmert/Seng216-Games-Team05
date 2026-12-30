using System;
using System.Collections.Generic;
using UnityEngine;

// What the two of them hold. Every thing stands on the hand: the grip at the origin, up = away from the hand, its face towards us (-z).
public static class LoversArms {
    static Transform Part(Transform t, Mesh m, Vector3 at, Vector3 scale, Material mat, Vector3 turn = default) { return LoversKit.Part(t, m, at, scale, mat, turn); }
    static Transform Box(Transform t, Vector3 at, Vector3 size, Material mat, Vector3 turn = default) { return LoversKit.Box(t, at, size, mat, turn); }
    static Material Blue => Mats.Lit(new Color(0.12f, 0.15f, 0.42f), 0.5f);
    static Material Paper => Mats.Emissive(new Color(1f, 0.96f, 0.88f), new Color(0.1f, 0.09f, 0.08f), 0.2f);
    static Material Red => Mats.Emissive(new Color(0.86f, 0.09f, 0.2f), new Color(0.2f, 0.01f, 0.03f), 0.45f);
    static Material Leaf => Mats.Lit(new Color(0.13f, 0.42f, 0.24f), 0.35f);

    public static Transform Build(Transform parent, WeaponId id) {
        Transform t = EmpressKit.Pivot(id.ToString(), parent, Vector3.zero);
        switch (id) {
            case WeaponId.LoveLetter: Letter(t); break;
            case WeaponId.Parasol: Parasol(t, 0.44f); break;
            case WeaponId.MusicBox: MusicBox(t); break;
            case WeaponId.BriarRose: Rose(t); break;
            case WeaponId.FiveCuts: Sword(t); break;
            case WeaponId.Charge: Lance(t); break;
            case WeaponId.OathShield: Shield(t, 0.34f); break;
            case WeaponId.WalkingStar: Star(t, new Vector3(0f, 0.2f, 0f), 0.25f); break;
            case WeaponId.Waltz: Couple(t, new Vector3(0f, -0.3f, 0f), 0.9f); break;
            case WeaponId.Cradle: LoversKit.Aydede(t, Vector3.zero, 0.5f); break;
            case WeaponId.TwoHearts: Hearts(t); break;
            case WeaponId.OneBow: Bow(t); break;
        }
        return t;
    }

    // An envelope with a seal of red wax.
    public static void Letter(Transform t) {
        Transform e = EmpressKit.Pivot("Envelope", t, new Vector3(0.05f, 0.12f, -0.02f), new Vector3(0f, 0f, -8f));
        Box(e, Vector3.zero, new Vector3(0.33f, 0.215f, 0.018f), Paper);
        Material fold = Mats.Lit(new Color(0.87f, 0.79f, 0.7f), 0.2f);
        for (int s = -1; s <= 1; s += 2) {
            Box(e, new Vector3(s * 0.083f, 0.052f, -0.011f), new Vector3(0.196f, 0.007f, 0.006f), fold, new Vector3(0f, 0f, s * 33f));
            Box(e, new Vector3(s * 0.1f, -0.055f, -0.011f), new Vector3(0.15f, 0.005f, 0.005f), fold, new Vector3(0f, 0f, s * -36f));
        }
        Part(e, WorldMeshes.Frustum(12, 0.04f, 0.034f, 0.016f), new Vector3(0f, 0f, -0.008f), Vector3.one, Red, new Vector3(-90f, 0f, 0f));
        LoversKit.Aydede(e, new Vector3(0.004f, 0f, -0.028f), 0.024f, Mats.Lit(new Color(1f, 0.55f, 0.6f), 0.4f), false);
    }

    // Eight panels of midnight, a silver edge, a star on top; a bowed handle.
    public static Transform Parasol(Transform t, float r) {
        const int N = 8;
        Transform top = EmpressKit.Pivot("Canopy", t, new Vector3(0f, 0.72f, 0f));
        Part(top, LoversKit.Keep("canopy", () => {
            List<Vector3> v = new List<Vector3> { new Vector3(0f, 0.42f, 0f) };
            List<int> q = new List<int>();
            for (int ring = 0; ring < 2; ring++) for (int i = 0; i < N * 2; i++) {
                float a = i * Mathf.PI / N, w = ring == 0 ? 0.62f : i % 2 == 0 ? 1f : 0.93f;
                v.Add(new Vector3(Mathf.Cos(a) * w, ring == 0 ? 0.29f : i % 2 == 0 ? -0.02f : 0.06f, Mathf.Sin(a) * w));
            }
            for (int i = 0; i < N * 2; i++) {
                int j = (i + 1) % (N * 2), a = 1 + i, b = 1 + j, c = 1 + N * 2 + i, d = 1 + N * 2 + j;
                q.AddRange(new[] { 0, b, a, a, b, c, b, d, c, 0, a, b, a, c, b, b, c, d });
            }
            return MeshKit.FlatShaded(v, q, "Canopy");
        }), Vector3.zero, Vector3.one * r, Blue);
        for (int i = 0; i < N; i++) {
            float a = i * 2f * Mathf.PI / N;
            Vector3 rim = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
            EmpressKit.Rod(top, new Vector3(0f, 0.425f * r, 0f), new Vector3(rim.x * 0.62f, 0.3f * r, rim.z * 0.62f), 0.007f, 0.006f, TwinsKit.SilverMetal);
            EmpressKit.Rod(top, new Vector3(rim.x * 0.62f, 0.3f * r, rim.z * 0.62f), rim + Vector3.down * 0.02f * r, 0.006f, 0.005f, TwinsKit.SilverMetal);
            Part(top, WorldMeshes.Ball(0.022f), rim + Vector3.down * 0.045f * r, Vector3.one, TwinsKit.SilverLight);
        }
        Part(top, LoversKit.Star5(), new Vector3(0f, 0.42f * r + 0.055f, 0f), Vector3.one * 0.055f, LoversKit.StarStuff);
        EmpressKit.Rod(t, new Vector3(0f, -0.16f, 0f), new Vector3(0f, 0.72f + 0.4f * r, 0f), 0.014f, 0.011f, TwinsKit.SilverMetal);
        for (int i = 0; i < 5; i++) {
            float a = -i * 45f * Mathf.Deg2Rad, b = -(i + 1) * 45f * Mathf.Deg2Rad;
            if (i < 4) EmpressKit.Rod(t, new Vector3(0.05f - 0.05f * Mathf.Cos(a), -0.16f + 0.05f * Mathf.Sin(a), 0f), new Vector3(0.05f - 0.05f * Mathf.Cos(b), -0.16f + 0.05f * Mathf.Sin(b), 0f), 0.014f, 0.014f, Red);
        }
        return top;
    }

    // An eight-sided lacquer box; two tiny people turn on its lid.
    public static Transform MusicBox(Transform t) {
        Part(t, WorldMeshes.Frustum(8, 0.15f, 0.165f, 0.13f), new Vector3(0f, 0.035f, 0f), Vector3.one, Blue);
        Part(t, WorldMeshes.Frustum(8, 0.175f, 0.17f, 0.022f), new Vector3(0f, 0.022f, 0f), Vector3.one, TwinsKit.SilverMetal);
        Part(t, WorldMeshes.Frustum(8, 0.172f, 0.176f, 0.022f), new Vector3(0f, 0.158f, 0f), Vector3.one, TwinsKit.SilverMetal);
        for (int k = 0; k < 8; k++) Part(t, LoversKit.Star5(), Quaternion.Euler(0f, 45f * k + 22.5f, 0f) * new Vector3(0f, 0.1f, -0.152f), Vector3.one * 0.03f, LoversKit.StarStuff, new Vector3(0f, 45f * k + 22.5f, 0f));
        EmpressKit.Rod(t, new Vector3(0.15f, 0.09f, 0f), new Vector3(0.205f, 0.09f, 0f), 0.009f, 0.009f, TwinsKit.SilverMetal);
        EmpressKit.Rod(t, new Vector3(0.205f, 0.09f, 0f), new Vector3(0.205f, 0.145f, 0f), 0.009f, 0.009f, TwinsKit.SilverMetal);
        Part(t, WorldMeshes.Ball(0.018f), new Vector3(0.205f, 0.155f, 0f), Vector3.one, Red);
        Transform disc = EmpressKit.Pivot("Disc", t, new Vector3(0f, 0.18f, 0f));
        Part(disc, WorldMeshes.Frustum(12, 0.11f, 0.105f, 0.014f), Vector3.zero, Vector3.one, Mats.Lit(new Color(0.95f, 0.95f, 1f), 0.9f));
        Couple(disc, new Vector3(0f, 0.012f, 0f), 0.22f);
        return disc;
    }

    // The two of them as small as chess pieces: a bell of a gown, a coat, two heads together. h = how tall.
    public static Transform Couple(Transform t, Vector3 at, float h, Material hers = null, Material his = null) {
        Transform c = EmpressKit.Pivot("Couple", t, at);
        c.localScale = Vector3.one * h;
        Material skin = Mats.Lit(new Color(0.98f, 0.82f, 0.74f), 0.3f), gown = hers != null ? hers : Mats.Emissive(new Color(0.62f, 0.66f, 1f), new Color(0.12f, 0.14f, 0.3f)), coat = his != null ? his : Blue;
        Part(c, WorldMeshes.Frustum(9, 0.27f, 0.07f, 0.52f), new Vector3(-0.11f, 0f, 0f), Vector3.one, gown);
        Part(c, WorldMeshes.Frustum(9, 0.07f, 0.09f, 0.17f), new Vector3(-0.1f, 0.52f, 0f), Vector3.one, gown);
        Part(c, WorldMeshes.Ball(0.085f), new Vector3(-0.09f, 0.8f, 0f), Vector3.one, hers != null ? hers : skin);
        Part(c, WorldMeshes.Frustum(8, 0.08f, 0.09f, 0.32f), new Vector3(-0.125f, 0.52f, 0.02f), new Vector3(0.8f, 1f, 1f), hers != null ? hers : Mats.Lit(new Color(0.82f, 0.87f, 0.96f), 0.5f));
        for (int s = -1; s <= 1; s += 2) Part(c, WorldMeshes.Frustum(6, 0.045f, 0.065f, 0.5f), new Vector3(0.13f, 0f, 0.05f * s), Vector3.one, coat);
        Part(c, WorldMeshes.Frustum(8, 0.085f, 0.135f, 0.32f), new Vector3(0.12f, 0.47f, 0f), Vector3.one, coat);
        Part(c, WorldMeshes.Ball(0.088f), new Vector3(0.08f, 0.9f, 0f), Vector3.one, his != null ? his : skin);
        Part(c, WorldMeshes.Dome(8, 3, 0.094f), new Vector3(0.085f, 0.915f, 0f), Vector3.one, his != null ? his : Mats.Lit(new Color(0.2f, 0.12f, 0.08f), 0.3f));
        for (int s = -1; s <= 1; s += 2) {
            EmpressKit.Rod(c, new Vector3(0.12f, 0.73f, 0.12f * s), new Vector3(0f, 0.66f, 0.27f * s), 0.032f, 0.028f, coat);
            EmpressKit.Rod(c, new Vector3(-0.1f, 0.68f, 0.09f * s), new Vector3(0f, 0.66f, 0.27f * s), 0.024f, 0.022f, hers != null ? hers : skin);
        }
        return c;
    }

    // Petals wound round each other; two leaves; a few thorns.
    public static void Rose(Transform t) {
        EmpressKit.Rod(t, new Vector3(0f, -0.2f, 0f), new Vector3(0f, 0.36f, 0f), 0.014f, 0.012f, Leaf);
        for (int i = 0; i < 5; i++) Part(t, MeshKit.Cone(4, 0.011f, 0.04f), new Vector3((i % 2 == 0 ? 1 : -1) * 0.012f, -0.14f + 0.09f * i, 0f), Vector3.one, Leaf, new Vector3(0f, 0f, i % 2 == 0 ? -62f : 62f));
        for (int s = -1; s <= 1; s += 2) Part(t, WorldMeshes.Ball(0.06f), new Vector3(s * 0.06f, 0.1f + 0.05f * s, 0f), new Vector3(1.25f, 0.5f, 0.25f), Leaf, new Vector3(0f, 0f, s * 34f));
        Bloom(t, new Vector3(0f, 0.36f, 0f), 0.13f);
    }

    public static Transform Bloom(Transform t, Vector3 at, float r) {
        Transform b = EmpressKit.Pivot("Bloom", t, at);
        b.localScale = Vector3.one * r;
        Material dark = Mats.Emissive(new Color(0.62f, 0.04f, 0.13f), new Color(0.12f, 0f, 0.02f), 0.4f);
        Part(b, WorldMeshes.Frustum(6, 0.12f, 0.5f, 0.3f), new Vector3(0f, -0.12f, 0f), Vector3.one, Leaf);
        for (int ring = 0; ring < 3; ring++) for (int i = 0; i < 5 - ring; i++) {
            float a = i * 360f / (5 - ring) + ring * 34f;
            Part(b, WorldMeshes.Ball(0.5f), Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.42f + 0.17f * ring, -0.44f + 0.17f * ring), new Vector3(1.05f - 0.16f * ring, 0.95f, 0.32f), ring % 2 == 0 ? Red : dark, new Vector3(18f - 8f * ring, a, 0f));
        }
        Part(b, WorldMeshes.Ball(0.27f), new Vector3(0f, 0.74f, 0f), new Vector3(1f, 1.25f, 1f), dark);
        return b;
    }

    // A long blade, its guard two rays of a star.
    public static Transform Sword(Transform t) {
        Part(t, LoversKit.Keep("blade", () => {
            Vector2[] edge = { new Vector2(-0.062f, 0f), new Vector2(-0.052f, 0.78f), new Vector2(0f, 1.02f), new Vector2(0.052f, 0.78f), new Vector2(0.062f, 0f) };
            List<Vector3> v = new List<Vector3>();
            List<int> q = new List<int>();
            for (int s = -1; s <= 1; s += 2) {
                int n = v.Count;
                foreach (Vector2 e in edge) v.Add(new Vector3(e.x, e.y, 0f));
                v.Add(new Vector3(0f, 0f, s * 0.02f)); v.Add(new Vector3(0f, 0.8f, s * 0.016f));
                int[] f = { 0, 1, 6, 0, 6, 5, 1, 2, 6, 2, 3, 6, 3, 4, 6, 4, 5, 6 };
                for (int i = 0; i < f.Length; i += 3) q.AddRange(s < 0 ? new[] { n + f[i], n + f[i + 1], n + f[i + 2] } : new[] { n + f[i], n + f[i + 2], n + f[i + 1] });
            }
            return MeshKit.FlatShaded(v, q, "Blade");
        }), new Vector3(0f, 0.12f, 0f), Vector3.one, Mats.Emissive(new Color(0.82f, 0.88f, 1f), new Color(0.16f, 0.2f, 0.34f), 0.85f));
        Box(t, new Vector3(0f, 0.5f, 0f), new Vector3(0.012f, 0.72f, 0.044f), LoversKit.StarStuff);
        for (int s = -1; s <= 1; s += 2) Part(t, MeshKit.Cone(4, 0.036f, 0.2f), new Vector3(0f, 0.1f, 0f), new Vector3(1f, 1f, 0.8f), LoversKit.StarStuff, new Vector3(0f, 0f, s * 78f));
        Part(t, LoversKit.Star5(), new Vector3(0f, 0.11f, 0f), Vector3.one * 0.085f, LoversKit.StarStuff);
        EmpressKit.Rod(t, new Vector3(0f, -0.13f, 0f), new Vector3(0f, 0.1f, 0f), 0.021f, 0.021f, Blue);
        Part(t, WorldMeshes.Ball(0.034f), new Vector3(0f, -0.15f, 0f), Vector3.one, LoversKit.StarStuff);
        return t;
    }

    // A tilting lance: a long cone wound with silver, a plate over the hand.
    public static void Lance(Transform t) {
        Transform s = EmpressKit.Pivot("Shaft", t, Vector3.zero);
        Part(s, WorldMeshes.Frustum(8, 0.055f, 0.012f, 1.15f), new Vector3(0f, 0.16f, 0f), Vector3.one, Blue);
        for (int i = 0; i < 9; i++) { float k = i / 9f, r = Mathf.Lerp(0.056f, 0.016f, k); Part(s, WorldMeshes.Frustum(8, r + 0.005f, r + 0.003f, 0.028f), new Vector3(0f, 0.24f + 1.02f * k, 0f), Vector3.one, i % 2 == 0 ? TwinsKit.SilverMetal : LoversKit.StarStuff, new Vector3(0f, 0f, 14f)); }
        Part(s, MeshKit.Cone(6, 0.022f, 0.12f), new Vector3(0f, 1.3f, 0f), Vector3.one, LoversKit.StarStuff);
        Part(s, WorldMeshes.Frustum(10, 0.145f, 0.05f, 0.1f), new Vector3(0f, 0.09f, 0f), Vector3.one, TwinsKit.SilverMetal);
        EmpressKit.Rod(s, new Vector3(0f, -0.26f, 0f), new Vector3(0f, 0.12f, 0f), 0.034f, 0.024f, Blue);
        Part(s, WorldMeshes.Ball(0.042f), new Vector3(0f, -0.27f, 0f), Vector3.one, TwinsKit.SilverMetal);
    }

    // A round shield, his star over her crescent: both of them are on it.
    public static Transform Shield(Transform t, float r) {
        Transform s = EmpressKit.Pivot("Face", t, new Vector3(0f, 0.03f, -0.05f));
        s.localScale = Vector3.one * (r / 0.34f);
        Part(s, WorldMeshes.Dome(14, 3, 0.34f), Vector3.zero, new Vector3(1f, 0.3f, 1f), Blue, new Vector3(-90f, 0f, 0f));
        Part(s, WorldMeshes.Frustum(14, 0.36f, 0.335f, 0.045f), new Vector3(0f, 0f, 0.012f), Vector3.one, LoversKit.Steel, new Vector3(-90f, 0f, 0f));
        LoversKit.Aydede(s, new Vector3(0.025f, 0f, -0.105f), 0.2f, null, false);
        Part(s, LoversKit.Star5(), new Vector3(-0.1f, 0.02f, -0.125f), Vector3.one * 0.085f, LoversKit.StarStuff);
        for (int i = 0; i < 10; i++) Part(s, WorldMeshes.Ball(0.016f), Quaternion.Euler(0f, 0f, 36f * i) * new Vector3(0f, 0.335f, -0.03f), Vector3.one, LoversKit.StarStuff);
        return s;
    }

    public static Transform Star(Transform t, Vector3 at, float r) {
        Transform s = EmpressKit.Pivot("Star", t, at);
        Part(s, LoversKit.Star5(0.47f, 0.34f), Vector3.zero, Vector3.one * r, LoversKit.StarStuff);
        for (int i = 0; i < 5; i++) Part(s, WorldMeshes.Ball(0.075f), Quaternion.Euler(0f, 0f, 72f * i) * new Vector3(0f, r * 0.96f, 0f), Vector3.one * (r * 1.3f), TwinsKit.SilverMetal);      // shod with silver
        return s;
    }

    public static Mesh Heart() {
        return LoversKit.Keep("heart", () => {
            const int N = 26;
            List<Vector3> v = new List<Vector3>();
            List<int> q = new List<int>();
            for (int i = 0; i < N; i++) { float a = i * 2f * Mathf.PI / N, s = Mathf.Sin(a); v.Add(new Vector3(16f * s * s * s, 13f * Mathf.Cos(a) - 5f * Mathf.Cos(2f * a) - 2f * Mathf.Cos(3f * a) - Mathf.Cos(4f * a) + 2.5f, 0f) / 17f); }
            for (int i = 0; i < N; i++) v.Add(v[i] * 0.62f + Vector3.back * 0.3f);
            for (int i = 0; i < N; i++) v.Add(v[i] * 0.62f + Vector3.forward * 0.3f);
            v.Add(new Vector3(0f, 0.05f, -0.38f)); v.Add(new Vector3(0f, 0.05f, 0.38f));
            for (int i = 0; i < N; i++) {
                int j = (i + 1) % N;
                q.AddRange(new[] { i, j, N + i, j, N + j, N + i, N + i, N + j, 3 * N });
                q.AddRange(new[] { j, i, 2 * N + i, j, 2 * N + i, 2 * N + j, 2 * N + j, 2 * N + i, 3 * N + 1 });
            }
            return MeshKit.FlatShaded(v, q, "Heart");
        });
    }

    static void Hearts(Transform t) {
        Part(t, Heart(), new Vector3(-0.15f, 0.04f, 0.06f), Vector3.one * 0.34f, Mats.Emissive(new Color(0.72f, 0.82f, 1f), new Color(0.25f, 0.35f, 0.7f), 0.6f), new Vector3(0f, 0f, 14f));
        Part(t, Heart(), new Vector3(0.15f, -0.04f, -0.08f), Vector3.one * 0.34f, Mats.Emissive(new Color(1f, 0.42f, 0.5f), new Color(0.6f, 0.08f, 0.18f), 0.6f), new Vector3(0f, 0f, -14f));
    }

    // The same bow in the hands of the two giants (LoversDance.Bow).
    public static Transform GreatBow(Transform pair) { Transform b = Build(pair, WeaponId.OneBow); b.localScale = Vector3.one * 1.23f; return b; }
    public static void Hold(Transform bow, float up) { bow.localRotation = Quaternion.Euler(0f, 0f, up); bow.localPosition = LoversDance.Grip(up) - bow.localRotation * new Vector3(0.18f * 1.23f, 0f, 0f); }

    public static void Nock(Transform bow, bool there) { bow.Find("Nocked").gameObject.SetActive(there); }

    // One bow that takes two: its limbs are the two horns of the moon. Laid out to shoot towards +x; the arrow has his star for a head.
    static void Bow(Transform t) {
        Material string_ = TwinsKit.SilverLight;
        for (int s = -1; s <= 1; s += 2) {
            Vector3 last = new Vector3(0.18f, 0f, 0f);
            for (int i = 1; i <= 6; i++) { float k = i / 6f; Vector3 p = new Vector3(0.18f - 0.36f * k * k, s * 0.62f * Mathf.Sin(k * 1.35f), 0f); EmpressKit.Rod(t, last, p, 0.036f * (1.1f - 0.75f * (k - 0.166f)), 0.036f * (1.1f - 0.75f * k), i == 6 ? LoversKit.StarStuff : TwinsKit.SilverMetal); last = p; }
            EmpressKit.Rod(t, last, new Vector3(-0.42f, 0f, 0f), 0.006f, 0.006f, string_);
        }
        t = EmpressKit.Pivot("Nocked", t, Vector3.zero);
        EmpressKit.Rod(t, new Vector3(-0.42f, 0f, 0f), new Vector3(0.5f, 0f, 0f), 0.014f, 0.014f, TwinsKit.SilverLight);
        Part(t, LoversKit.Star5(), new Vector3(0.55f, 0f, 0f), Vector3.one * 0.11f, LoversKit.StarStuff, new Vector3(0f, 0f, -90f));
        for (int s = -1; s <= 1; s += 2) Box(t, new Vector3(-0.36f, s * 0.035f, 0f), new Vector3(0.12f, 0.05f, 0.01f), Red, new Vector3(0f, 0f, s * -24f));
    }
}
