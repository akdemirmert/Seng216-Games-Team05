using UnityEngine;

// What Deimos fights with, in his hands: a column out of a temple, a battering ram, a burning mirror, a lever. Every model lies along +y with his right hand at
// the origin; "Grip" is where the left one goes, "Tip" is the end that does the work.
public static class DeimosArms {
    public static readonly WeaponId[] All = { WeaponId.Pillar, WeaponId.BatteringRam, WeaponId.BurningMirror, WeaponId.Lever };

    static Material Marble => Mats.Lit(new Color(0.86f, 0.83f, 0.75f), 0.3f);
    static Material Groove => Mats.Lit(new Color(0.56f, 0.53f, 0.47f), 0.15f);
    static Material Oak => Mats.Lit(new Color(0.42f, 0.26f, 0.14f), 0.15f);
    static Material Bronze => Mats.Lit(new Color(0.8f, 0.5f, 0.2f), 0.65f, 0.45f);
    static Material Gold => Mats.Lit(new Color(1f, 0.76f, 0.3f), 0.85f, 0.4f);
    static Material Steel => Mats.Lit(new Color(0.68f, 0.71f, 0.73f), 0.7f, 0.6f);
    static Material Ink => Mats.Lit(new Color(0.05f, 0.04f, 0.04f), 0.7f);

    static GameObject Part(Transform t, Mesh m, Vector3 at, Vector3 scale, Material mat, Vector3 turn = default) { return ModelKit.MeshPart(t, m, at, scale, mat, turn); }

    public static Transform Build(Transform parent, WeaponId id) {
        Transform t = EmpressKit.Pivot(id.ToString(), parent, Vector3.zero);
        if (id == WeaponId.Pillar) Pillar(t);
        else if (id == WeaponId.BatteringRam) Ram(t);
        else if (id == WeaponId.BurningMirror) Mirror(t);
        else Lever(t);
        return t;
    }

    public static GameObject Picture(Transform parent, WeaponId id) {
        GameObject root = ModelKit.Root(id.ToString(), parent);
        Build(root.transform, id);
        return root;
    }

    // All of it, from the plinth to the scrolls. It lies behind his fists, so that they can be seen round it.
    static void Pillar(Transform t) {
        Transform c = EmpressKit.Pivot("Column", t, new Vector3(0f, 0f, 0.09f));
        Part(c, WorldMeshes.Frustum(10, 0.13f, 0.11f, 0.98f), new Vector3(0f, -0.2f, 0f), Vector3.one, Marble);
        for (int i = 0; i < 10; i++) {
            float a = (18f + 36f * i) * Mathf.Deg2Rad;
            Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            EmpressKit.Rod(c, d * 0.117f + Vector3.up * -0.14f, d * 0.1f + Vector3.up * 0.72f, 0.018f, 0.015f, Groove);
        }
        Part(c, MeshKit.Box(new Vector3(0.4f, 0.08f, 0.4f)), new Vector3(0f, -0.34f, 0f), Vector3.one, Marble);
        Part(c, WorldMeshes.Frustum(12, 0.19f, 0.19f, 0.045f), new Vector3(0f, -0.3f, 0f), Vector3.one, Marble);
        Part(c, WorldMeshes.Frustum(12, 0.155f, 0.155f, 0.03f), new Vector3(0f, -0.255f, 0f), Vector3.one, Groove);
        Part(c, WorldMeshes.Frustum(12, 0.175f, 0.16f, 0.04f), new Vector3(0f, -0.225f, 0f), Vector3.one, Marble);
        Part(c, WorldMeshes.Frustum(10, 0.13f, 0.13f, 0.03f), new Vector3(0f, 0.75f, 0f), Vector3.one, Groove);
        Part(c, WorldMeshes.Frustum(10, 0.115f, 0.16f, 0.09f), new Vector3(0f, 0.78f, 0f), Vector3.one, Marble);
        for (int s = -1; s <= 1; s += 2) {                   // the scrolls
            Vector3 at = new Vector3(s * 0.17f, 0.83f, -0.15f), front = new Vector3(90f, 0f, 0f);
            Part(c, WorldMeshes.Frustum(12, 0.085f, 0.085f, 0.3f), at, Vector3.one, Marble, front);
            Part(c, WorldMeshes.Frustum(12, 0.058f, 0.058f, 0.31f), at + Vector3.back * 0.005f, Vector3.one, Groove, front);
            Part(c, WorldMeshes.Frustum(12, 0.032f, 0.032f, 0.32f), at + Vector3.back * 0.01f, Vector3.one, Marble, front);
        }
        Part(c, MeshKit.Box(new Vector3(0.36f, 0.06f, 0.3f)), new Vector3(0f, 0.9f, 0f), Vector3.one, Marble);
        Part(c, MeshKit.Box(new Vector3(0.44f, 0.05f, 0.38f)), new Vector3(0f, 0.955f, 0f), Vector3.one, Marble);
        EmpressKit.Pivot("Grip", t, new Vector3(0f, 0.27f, 0f));
        EmpressKit.Pivot("Tip", t, new Vector3(0f, 0.9f, 0.09f));
    }

    static void Ram(Transform t) {
        Transform c = EmpressKit.Pivot("Beam", t, new Vector3(0f, 0f, 0.09f));
        Part(c, WorldMeshes.Frustum(8, 0.105f, 0.115f, 1.2f), new Vector3(0f, -0.68f, 0f), Vector3.one, Oak);
        foreach (float y in new[] { -0.62f, -0.24f, 0.18f, 0.4f }) Part(c, WorldMeshes.Frustum(8, 0.127f, 0.127f, 0.055f), new Vector3(0f, y, 0f), Vector3.one, DeimosKit.Iron);
        RamHead(c, new Vector3(0f, 0.5f, 0f), 1f);
        EmpressKit.Pivot("Grip", t, new Vector3(0f, -0.42f, 0f));
        EmpressKit.Pivot("Tip", t, new Vector3(0f, 0.95f, 0.09f));
    }

    // A ram's head in bronze that looks along +y, the top of it towards -x.
    public static Transform RamHead(Transform parent, Vector3 at, float size) {
        Transform h = EmpressKit.Pivot("Ram", parent, at);
        h.localScale = Vector3.one * size;
        Part(h, WorldMeshes.Frustum(8, 0.13f, 0.15f, 0.12f), new Vector3(0f, -0.02f, 0f), Vector3.one, Bronze);
        Part(h, WorldMeshes.Ball(0.18f), new Vector3(-0.02f, 0.16f, 0f), new Vector3(1f, 1.05f, 0.85f), Bronze);
        Part(h, WorldMeshes.Frustum(7, 0.135f, 0.08f, 0.25f), new Vector3(0f, 0.22f, 0f), new Vector3(1f, 1f, 0.85f), Bronze, new Vector3(0f, 0f, -16f));
        Part(h, WorldMeshes.Ball(0.085f), new Vector3(0.07f, 0.46f, 0f), new Vector3(1f, 0.75f, 0.95f), Gold);
        for (int s = -1; s <= 1; s += 2) {
            Part(h, WorldMeshes.Ball(0.03f), new Vector3(-0.055f, 0.265f, s * 0.12f), Vector3.one, Mats.Lit(new Color(0.93f, 0.9f, 0.82f), 0.6f));
            Part(h, WorldMeshes.Ball(0.014f), new Vector3(-0.045f, 0.28f, s * 0.145f), Vector3.one, Ink);
            Part(h, WorldMeshes.Ball(0.016f), new Vector3(0.05f, 0.5f, s * 0.045f), Vector3.one, Ink);
            // a horn: back from the brow, down, and forward again
            Vector3 last = Vector3.zero;
            for (int k = 0; k <= 12; k++) {
                float a = (150f + 30f * k) * Mathf.Deg2Rad, r = Mathf.Lerp(0.2f, 0.065f, k / 12f), w = Mathf.Lerp(0.066f, 0.014f, k / 12f);
                Vector3 p = new Vector3(-0.03f + Mathf.Cos(a) * r, 0.12f + Mathf.Sin(a) * r, s * Mathf.Lerp(0.1f, 0.25f, Mathf.Sqrt(k / 12f)));
                if (k > 0) EmpressKit.Rod(h, last, p, w * 1.08f, w, k % 2 == 0 ? Gold : Bronze);
                last = p;
            }
        }
        return h;
    }

    // As wide as he is: polished bronze in a ring of rays. It looks along -z.
    static void Mirror(Transform t) {
        EmpressKit.Rod(t, new Vector3(0f, -0.16f, 0f), new Vector3(0f, 0.16f, 0f), 0.04f, 0.034f, Bronze);
        Part(t, WorldMeshes.Ball(0.055f), new Vector3(0f, -0.17f, 0f), Vector3.one, Gold);
        Transform d = EmpressKit.Pivot("Disc", t, new Vector3(0f, 0.5f, 0f), new Vector3(-90f, 0f, 0f));
        Part(d, WorldMeshes.Frustum(28, 0.4f, 0.4f, 0.05f), new Vector3(0f, -0.03f, 0f), Vector3.one, Bronze);
        Part(d, WorldMeshes.Frustum(28, 0.36f, 0.355f, 0.035f), Vector3.zero, Vector3.one, Gold);
        Part(d, WorldMeshes.Frustum(28, 0.325f, 0.325f, 0.045f), Vector3.zero, Vector3.one, Mats.Emissive(new Color(0.95f, 0.86f, 0.62f), new Color(0.34f, 0.27f, 0.13f), 0.95f));
        for (int i = 0; i < 2; i++) Part(d, MeshKit.Box(new Vector3(i == 0 ? 0.09f : 0.032f, 0.01f, i == 0 ? 0.52f : 0.42f)), new Vector3(-0.05f + 0.13f * i, 0.045f, 0.02f), Vector3.one, Mats.Emissive(new Color(1f, 0.98f, 0.9f), new Color(0.5f, 0.45f, 0.32f)), new Vector3(0f, 35f, 0f));
        for (int i = 0; i < 16; i++) {
            float a = 22.5f * i * Mathf.Deg2Rad;
            Part(d, MeshKit.Cone(4, 0.055f, i % 2 == 0 ? 0.17f : 0.1f), new Vector3(Mathf.Cos(a) * 0.385f, 0f, Mathf.Sin(a) * 0.385f), new Vector3(1f, 1f, 0.5f), i % 2 == 0 ? Gold : Bronze, Quaternion.FromToRotation(Vector3.up, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a))).eulerAngles);
        }
        EmpressKit.Pivot("Grip", t, new Vector3(-0.4f, 0.42f, 0f));
        EmpressKit.Pivot("Tip", t, new Vector3(0f, 0.5f, 0f));
    }

    // Taller than he is: black iron, a claw of worn steel.
    static void Lever(Transform t) {
        Part(t, WorldMeshes.Frustum(6, 0.052f, 0.046f, 1.3f), new Vector3(0f, -0.2f, 0f), Vector3.one, DeimosKit.Iron);
        Part(t, WorldMeshes.Ball(0.075f), new Vector3(0f, -0.2f, 0f), Vector3.one, Steel);
        foreach (float y in new[] { 0.34f, 0.74f, 1.02f }) Part(t, WorldMeshes.Frustum(6, 0.066f, 0.066f, 0.05f), new Vector3(0f, y, 0f), Vector3.one, Steel);
        Part(t, WorldMeshes.Frustum(6, 0.058f, 0.058f, 0.24f), new Vector3(0f, 0.1f, 0f), Vector3.one, Mats.Lit(new Color(0.33f, 0.19f, 0.11f), 0.25f));
        Vector3[] bend = { new Vector3(0f, 1.08f, 0f), new Vector3(-0.025f, 1.2f, 0f), new Vector3(-0.1f, 1.3f, 0f), new Vector3(-0.21f, 1.35f, 0f) };
        for (int i = 0; i < 3; i++) EmpressKit.Rod(t, bend[i], bend[i + 1], 0.058f + 0.008f * i, 0.066f + 0.004f * i, Steel);
        for (int s = -1; s <= 1; s += 2) EmpressKit.Rod(t, bend[3] + new Vector3(0.01f, 0f, s * 0.035f), bend[3] + new Vector3(-0.17f, -0.005f, s * 0.075f), 0.048f, 0.014f, Steel);
        EmpressKit.Pivot("Grip", t, new Vector3(0f, 0.24f, 0f));
        EmpressKit.Pivot("Tip", t, new Vector3(-0.1f, 1.3f, 0f));
    }
}
