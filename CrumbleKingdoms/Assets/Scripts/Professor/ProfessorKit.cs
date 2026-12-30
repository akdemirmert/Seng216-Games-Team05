using System.Collections.Generic;
using UnityEngine;

// What everything of the Professor's shares: his sculpted body (Resources/Professor/Body.bytes, small and enormous), the one
// material it is painted with, sheets of paper, a pen, a terminal window, glowing lines, and how his weapons hurt.
public static class ProfessorKit {
    public enum Part { Head, Eyes, Glasses, Body, Arm, Torso, Upper, Fore, Palm, Bone, Tip, Hips, Thigh, Shin }
    public static readonly Color Code = new Color(0.25f, 1f, 0.5f), CodeHdr = new Color(0.4f, 2.6f, 0.95f);
    public static readonly Color Aura = new Color(0.45f, 0.68f, 1f), AuraHdr = new Color(0.8f, 1.5f, 3.2f);

    // ------------------------------------------------------------------ the body
    const int Rows = 23;
    // One colour per row: skin from blushing to stubble, ribbing, hair, lips, navy, white, blue stripes, trousers, shoes, gold,
    // nails, steel, eye, iris, pupil.
    static readonly Color[] Paint = {
        C(.86f, .5f, .42f), C(.9f, .6f, .48f), C(.93f, .68f, .53f), C(.82f, .6f, .49f), C(.7f, .53f, .46f), C(.55f, .44f, .4f), C(.05f, .075f, .17f), C(.035f, .03f, .032f),
        C(.79f, .49f, .42f), C(.075f, .115f, .26f), C(.9f, .91f, .93f), C(.25f, .42f, .72f), C(.13f, .13f, .15f), C(.2f, .11f, .07f), C(.85f, .65f, .25f), C(.95f, .78f, .7f),
        C(.42f, .44f, .48f), C(.95f, .95f, .95f), C(.22f, .11f, .05f), C(.015f, .012f, .012f),
    };
    static Color C(float r, float g, float b) { return new Color(r, g, b); }

    static Mesh[] parts;
    static Texture2D palette;

    public static void Load() {
        if (parts != null && parts[0] != null) return;
        parts = DevourerKit.Read("Body", "Professor");
        foreach (Mesh m in parts) {                           // the file's two numbers per corner: how deep in a fold, which colour
            Color32[] c = m.colors32;
            Vector2[] uv = new Vector2[c.Length];
            for (int i = 0; i < c.Length; i++) uv[i] = new Vector2(c[i].r / 255f, (c[i].g / 255f * Rows + 0.5f) / Rows);
            m.colors32 = null;
            m.uv = uv;
        }
    }

    public static Mesh Body(Part p) { Load(); return parts[(int)p]; }
    public static Mesh[] HandParts => new[] { Body(Part.Palm), Body(Part.Bone), Body(Part.Tip) };

    public static Material Skin {
        get {
            if (palette == null) {
                const int w = 64;
                palette = new Texture2D(w, Rows, TextureFormat.RGBA32, false) { name = "Professor", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                Color[] px = new Color[w * Rows];
                for (int y = 0; y < Rows; y++)
                    for (int x = 0; x < w; x++) {
                        Color c = Paint[Mathf.Min(y, Paint.Length - 1)];
                        float ao = Mathf.Lerp(0.32f, 1f, x / (w - 1f));
                        float Put(float v) { return Mathf.Pow(Mathf.Pow(v, 1.6f) * ao, 1f / 2.2f); }
                        px[y * w + x] = new Color(Put(c.r), Put(c.g), Put(c.b));
                    }
                palette.SetPixels(px);
                palette.Apply(false);
            }
            return Mats.LitTex(palette, Color.white, 0.3f);
        }
    }

    public static GameObject Piece(Transform parent, Part p, Vector3 at, Vector3 scale, Vector3 euler = default) {
        return ModelKit.MeshPart(parent, Body(p), at, scale, Skin, euler, p.ToString());
    }

    // ------------------------------------------------------------------ paper
    public enum Page { Signatures, Zero }
    static readonly Texture2D[] pages = new Texture2D[2];
    static Mesh sheet;

    static Texture2D PageTex(Page p) {
        if (pages[(int)p] != null) return pages[(int)p];
        const int w = 192, h = 256;
        Color[] px = new Color[w * h];
        System.Random rng = new System.Random(17 + (int)p);
        float R(float a, float b) { return a + (b - a) * (float)rng.NextDouble(); }
        for (int i = 0; i < px.Length; i++) px[i] = new Color(0.955f, 0.95f, 0.925f) * (0.985f + 0.015f * (float)rng.NextDouble());
        void Dot(float x, float y, float r, Color c) {
            for (int yy = Mathf.Max(0, (int)(y - r - 1)); yy <= Mathf.Min(h - 1, (int)(y + r + 1)); yy++)
                for (int xx = Mathf.Max(0, (int)(x - r - 1)); xx <= Mathf.Min(w - 1, (int)(x + r + 1)); xx++) {
                    float k = Mathf.Clamp01(r + 0.5f - Mathf.Sqrt((xx - x) * (xx - x) + (yy - y) * (yy - y)));
                    px[yy * w + xx] = Color.Lerp(px[yy * w + xx], c, k);
                }
        }
        void Line(float x0, float y0, float x1, float y1, float r, Color c) {
            int n = Mathf.CeilToInt(new Vector2(x1 - x0, y1 - y0).magnitude);
            for (int i = 0; i <= n; i++) Dot(Mathf.Lerp(x0, x1, i / (float)Mathf.Max(1, n)), Mathf.Lerp(y0, y1, i / (float)Mathf.Max(1, n)), r, c);
        }
        Color print = new Color(0.16f, 0.17f, 0.2f), rule = new Color(0.55f, 0.6f, 0.68f), pen = new Color(0.08f, 0.18f, 0.72f), red = new Color(0.85f, 0.05f, 0.06f);
        if (p == Page.Signatures) {
            Line(20, 236, 120, 236, 4f, print);
            for (int r = 0; r < 9; r++) {
                float y = 212 - r * 23;
                Line(12, y - 10, 180, y - 10, 0.7f, rule);
                Line(18, y, 18 + R(44, 66), y, 2.2f, print);
                float x = 104, last = y;
                for (int k = 0; k < 9; k++) { float nx = x + R(3, 9), ny = y + R(-7, 8); Line(x, last, nx, ny, 1.25f, pen); x = nx; last = ny; }
                Line(x, last, x + 12, y - 5, 1.1f, pen);
            }
            Line(94, 26, 94, 224, 0.7f, rule);
        } else {
            Line(20, 238, 90, 238, 3.4f, print);
            for (int r = 0; r < 12; r++) { float y = 214 - r * 16.5f; Line(18, y, r % 4 == 3 ? 18 + R(40, 90) : R(150, 174), y, 1.7f, new Color(0.35f, 0.36f, 0.4f)); }
            for (int a = 0; a < 200; a++) { float t = a * Mathf.PI / 95f; Dot(96 + Mathf.Cos(t) * (44 + a * 0.03f), 118 + Mathf.Sin(t) * (60 - a * 0.02f), 6.5f, red); }
        }
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "Page " + p, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
        tex.SetPixels(px);
        tex.Apply(true);
        return pages[(int)p] = tex;
    }

    // One square metre of paper in the xy plane, a little curled, printed on both sides.
    static Mesh SheetMesh {
        get {
            if (sheet != null) return sheet;
            const int n = 9;
            Vector3[] v = new Vector3[n * 4], nor = new Vector3[n * 4];
            Vector2[] uv = new Vector2[n * 4];
            List<int> t = new List<int>();
            for (int i = 0; i < n; i++) {
                float k = i / (n - 1f), z = 0.09f * Mathf.Sin(k * Mathf.PI * 1.4f) - 0.05f, dz = 0.09f * Mathf.PI * 1.4f * Mathf.Cos(k * Mathf.PI * 1.4f);
                Vector3 front = new Vector3(dz, 0f, -1f).normalized;
                for (int side = 0; side < 2; side++)
                    for (int j = 0; j < 2; j++) {
                        int q = side * n * 2 + i * 2 + j;
                        v[q] = new Vector3(j - 0.5f, k - 0.5f, z);
                        nor[q] = side == 0 ? new Vector3(0f, front.x, front.z) : new Vector3(0f, -front.x, -front.z);
                        uv[q] = new Vector2(side == 0 ? j : 1 - j, k);
                    }
                if (i == n - 1) continue;
                int a = i * 2, b = n * 2 + i * 2;
                t.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3, b, b + 1, b + 2, b + 1, b + 3, b + 2 });
            }
            sheet = new Mesh { name = "Sheet", vertices = v, normals = nor, uv = uv };
            sheet.SetTriangles(t, 0);
            sheet.RecalculateBounds();
            return sheet;
        }
    }

    public static Transform Sheet(Transform parent, Page p, float height, Vector3 at = default, Vector3 euler = default) {
        GameObject go = ModelKit.MeshPart(parent, SheetMesh, at, new Vector3(height * 0.75f, height, height), Mats.LitTex(PageTex(p), Color.white, 0.15f), euler, "Sheet");
        return go.transform;
    }

    // Scraps of paper in the air.
    public static void Scraps(Vector3 at, int count, float speed) {
        Vector3 p = EmpressKit.Front(at);
        for (int i = 0; i < count; i++)
            FxLayers.Chunks(BlockMaterial.Glass).EmitChunk(p + (Vector3)Random.insideUnitCircle * 0.3f, new Vector3(Random.Range(-1f, 1f), Random.Range(-0.3f, 1.2f), Random.Range(-0.4f, 0f)) * speed,
                                                           new Vector3(Random.Range(0.08f, 0.2f), Random.Range(0.08f, 0.16f), 0.01f), Random.Range(0.6f, 1.3f));
    }

    // A ballpoint pen along +x, `length` long, its middle at `at`.
    public static Transform Pen(Transform parent, Vector3 at, Vector3 euler, float length, Color color) {
        Transform t = EmpressKit.Pivot("Pen", parent, at, euler);
        t.localScale = Vector3.one * length;
        Material body = Mats.Lit(color, 0.6f), steel = Mats.Lit(new Color(0.7f, 0.73f, 0.78f), 0.8f, 0.8f), white = Mats.Lit(new Color(0.9f, 0.9f, 0.92f), 0.5f);
        Vector3 P(float x) { return new Vector3(x, 0f, 0f); }
        EmpressKit.Rod(t, P(-0.42f), P(0.06f), 0.062f, 0.062f, body);
        EmpressKit.Rod(t, P(0.06f), P(0.3f), 0.066f, 0.058f, white);
        EmpressKit.Rod(t, P(0.3f), P(0.45f), 0.056f, 0.018f, steel);
        EmpressKit.Rod(t, P(0.45f), P(0.5f), 0.014f, 0.008f, body);
        EmpressKit.Rod(t, P(-0.5f), P(-0.42f), 0.034f, 0.034f, steel);
        ModelKit.Part(t, PrimitiveType.Cube, new Vector3(-0.27f, 0.078f, 0f), new Vector3(0.3f, 0.02f, 0.036f), steel);
        return t;
    }

    // ------------------------------------------------------------------ code
    // A terminal window; returns its line of green text.
    public static TMPro.TextMeshPro Terminal(Transform parent, string text, Vector3 at, Vector2 size, float letters) {
        Transform t = EmpressKit.Pivot("Terminal", parent, at);
        ModelKit.Part(t, PrimitiveType.Cube, Vector3.zero, new Vector3(size.x, size.y, 0.1f), Mats.Unlit(new Color(0.012f, 0.02f, 0.018f)));
        ModelKit.Part(t, PrimitiveType.Cube, new Vector3(0f, size.y * 0.5f + 0.22f, 0f), new Vector3(size.x, 0.44f, 0.1f), Mats.Unlit(new Color(0.16f, 0.17f, 0.19f)));
        Color[] dots = { new Color(0.95f, 0.2f, 0.16f), new Color(1f, 0.65f, 0.12f), new Color(0.2f, 0.8f, 0.25f) };
        for (int i = 0; i < 3; i++) ModelKit.Part(t, PrimitiveType.Sphere, new Vector3(-size.x * 0.5f + 0.32f + 0.36f * i, size.y * 0.5f + 0.22f, -0.06f), new Vector3(0.22f, 0.22f, 0.05f), Mats.Unlit(dots[i]));
        ModelKit.SetLayer(t.gameObject, Layers.Effect);
        TMPro.TextMeshPro line = GamblerKit.Text(t, text, new Vector3(0f, 0f, -0.1f), letters, Code);
        if (line != null) { line.alignment = TMPro.TextAlignmentOptions.Left; line.rectTransform.sizeDelta = new Vector2(size.x - 1f, size.y); }
        return line;
    }

    // ------------------------------------------------------------------ lines
    public static LineRenderer Line(Transform parent, string name, float width, Color hdr, float z = -1.3f) {
        GameObject go = ModelKit.Root(name, parent);
        go.layer = Layers.Effect;
        LineRenderer l = go.AddComponent<LineRenderer>();
        l.useWorldSpace = true;
        l.sharedMaterial = Mats.Emissive(hdr * 0.4f, hdr, 0f);
        l.widthMultiplier = width;
        l.numCapVertices = 4;
        l.numCornerVertices = 3;
        l.alignment = LineAlignment.View;
        l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        l.receiveShadows = false;
        return l;
    }

    public static void Blow(Collider c, float damage, Vector3 push, Fortress by, DamageType type, HashSet<Rigidbody> seen) {
        Rigidbody rb = c != null ? c.attachedRigidbody : null;
        if (rb == null || !seen.Add(rb) || Own(c, by)) return;
        if (!rb.isKinematic) rb.AddForce(push * Mathf.Pow(rb.mass, 0.4f), ForceMode.Impulse);
        IDamageable d = rb.GetComponent<IDamageable>();
        if (d != null && d.IsAlive && damage > 0f) d.ApplyDamage(new DamageInfo(damage, type, rb.worldCenterOfMass, by, push));
    }

    public static bool Own(Component c, Fortress by) {
        if (by == null) return false;
        Block b = c.GetComponentInParent<Block>();
        if (b != null) return b.fortress != null && b.fortress.team == by.team;
        Commander m = c.GetComponentInParent<Commander>();
        return m != null && m.fortress != null && m.fortress.team == by.team;
    }

    // Light on a pair of glasses: a star that opens, turns and is gone.
    public static void Glint(Transform on, Vector3 local, float size, float seconds = 0.5f) { on.gameObject.AddComponent<ProfessorGlint>().Init(local, size, seconds); }
}

public class ProfessorGlint : MonoBehaviour {
    Transform star;
    Vector3 local;
    float size, seconds, t;

    public void Init(Vector3 local, float size, float seconds) {
        this.local = local; this.size = size; this.seconds = seconds;
        GameObject go = ModelKit.MeshPart(null, WorldMeshes.Quad(), Vector3.zero, Vector3.one, FxAssets.Additive(TexKit.Star, 5f), default, "Glint");
        CathedralKit.Plain(go);
        star = go.transform;
        star.gameObject.layer = gameObject.layer;
        LateUpdate();
    }

    void LateUpdate() {
        t += Time.unscaledDeltaTime;
        if (t >= seconds) { Destroy(this); return; }
        float k = t / seconds;
        star.position = transform.TransformPoint(local);
        star.localScale = Vector3.one * (size * Mathf.Sin(k * Mathf.PI));
        star.rotation = Quaternion.Euler(0f, 0f, 70f * k);
    }

    void OnDestroy() { if (star != null) Destroy(star.gameObject); }
}
