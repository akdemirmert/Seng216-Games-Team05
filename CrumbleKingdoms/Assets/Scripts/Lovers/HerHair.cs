using System.Collections.Generic;
using UnityEngine;

// Her hair (the woman of the Lovers): parted in the middle, soft waves to just below the shoulders, brown at the roots and blonde towards the ends, with lighter strands in it.
// Everything is cut in the head's space (TwinFigure.head); v runs from the parting (0) to the longest tip (1).
public static class HerHair {
    public static readonly Color Iris = new Color(0.36f, 0.18f, 0.07f), Brow = new Color(0.33f, 0.22f, 0.14f);
    static readonly Color Root = new Color(0.33f, 0.215f, 0.135f), Middle = new Color(0.6f, 0.44f, 0.29f), Blonde = new Color(0.94f, 0.76f, 0.5f), Pale = new Color(1f, 0.9f, 0.72f);
    const float Top = 0.49f, Tip = -0.27f, R = 0.243f;
    public static readonly Vector3 Skull = new Vector3(0f, 0.25f, 0.012f);

    static float V(float y) { return Mathf.Clamp01((Top - y) / (Top - Tip)); }

    // ------------------------------------------------------------------ the colour: a strand a column
    static Texture2D dye;
    static Texture2D Dye() {
        if (dye != null) return dye;
        const int W = 64, H = 64;
        dye = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "Her hair", wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        System.Random dice = new System.Random(7);
        Color[] c = new Color[W * H];
        for (int x = 0; x < W; x++) {
            bool light = dice.NextDouble() < 0.24;            // these begin at the parting already
            float from = light ? 0.02f : 0.24f + 0.16f * (float)dice.NextDouble(), pale = light ? 0.75f : 0.55f * (float)dice.NextDouble(), shade = 0.9f + 0.16f * (float)dice.NextDouble();
            for (int y = 0; y < H; y++) {
                float v = y / (H - 1f), k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, from + 0.42f, v));
                Color end = Color.Lerp(Blonde, Pale, pale), q = k < 0.45f ? Color.Lerp(Root, Middle, k / 0.45f) : Color.Lerp(Middle, end, (k - 0.45f) / 0.55f);
                q *= shade; q.a = 1f;
                c[y * W + x] = q;
            }
        }
        dye.SetPixels(c);
        dye.Apply(true, true);
        return dye;
    }

    public static Material Stuff => Mats.LitTex(Dye(), Color.white, 0.42f);

    // The giant's hair is a cloth: this is its stuff (seen from both sides) and the shape it falls in, u from her left ear round the back to the right one, v from the parting to the tips.
    public static Material Hanging() { Material m = new Material(Stuff) { name = "Her hair, hanging" }; m.SetFloat("_Cull", 0f); return m; }

    public static Vector3 Fall(float u, float v) {
        const float Over = 0.36f;
        float turn = Mathf.Lerp(114f, -114f, u), a = turn * Mathf.Deg2Rad, fold = Mathf.Cos(u * 16f * Mathf.PI);          // every other column lies higher: locks
        if (v < Over) return On(turn, Mathf.Lerp(66f, -6f, v / Over), R + (0.012f + 0.006f * fold) * Mathf.Min(1f, v * 6f));
        float k = (v - Over) / (1f - Over), wave = 0.036f * Mathf.SmoothStep(0f, 1f, k * 2f), w = k * 7.6f + turn * 0.021f;
        Vector3 o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
        return new Vector3(Skull.x, On(turn, -6f, R).y - (0.485f + 0.018f * fold) * k, Skull.z) + o * (Mathf.Lerp(R + 0.012f, 0.235f, k) + 0.014f * fold + wave * 0.55f * Mathf.Cos(w)) + new Vector3(o.z, 0f, -o.x) * (wave * Mathf.Sin(w));
    }

    // ------------------------------------------------------------------ the meshes
    class Cut {
        readonly List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();

        void Face(Vector3 a, Vector3 b, Vector3 c, float ua, float ub, float uc, Vector3 inside) {
            Vector3 up = Vector3.Cross(b - a, c - a);
            if (up.sqrMagnitude < 1e-12f) return;
            if (Vector3.Dot(up, a - inside) < 0f) { (b, c) = (c, b); (ub, uc) = (uc, ub); up = -up; }
            p.Add(a); p.Add(b); p.Add(c);
            uv.Add(new Vector2(ua, V(a.y))); uv.Add(new Vector2(ub, V(b.y))); uv.Add(new Vector2(uc, V(c.y)));
            up.Normalize(); n.Add(up); n.Add(up); n.Add(up);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u0, float u1, Vector3 inside) { Face(a, b, c, u0, u1, u0, inside); Face(b, d, c, u1, u1, u0, inside); }

        public Mesh Done(string name) {
            int[] t = new int[p.Count];
            for (int i = 0; i < t.Length; i++) t[i] = i;
            Mesh m = new Mesh { name = name };
            m.SetVertices(p); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }
    }

    // On her skull: turn 0 = the back of her head, 180 = her forehead.
    static Vector3 On(float turn, float height, float r) {
        float a = turn * Mathf.Deg2Rad, h = height * Mathf.Deg2Rad;
        return Skull + new Vector3(Mathf.Sin(a) * Mathf.Cos(h), Mathf.Sin(h), Mathf.Cos(a) * Mathf.Cos(h)) * r;
    }

    // What covers her head: high over the brow, low in the neck.
    static Mesh Cap() {
        return LoversKit.Keep("her cap", () => {
            const int N = 18, M = 6;
            Cut c = new Cut();
            Vector3 At(int i, int k) { float turn = i * 360f / N; return On(turn, Mathf.Lerp(90f, Mathf.Lerp(-50f, 27f, 0.5f - 0.5f * Mathf.Cos(turn * Mathf.Deg2Rad)), k / (float)M), R); }
            for (int i = 0; i < N; i++) for (int k = 0; k < M; k++) c.Quad(At(i, k), At(i + 1, k), At(i, k + 1), At(i + 1, k + 1), i / (float)N, (i + 1f) / N, Skull);
            return c.Done("Her cap");
        });
    }

    // One lock: from the parting over her head, then down in waves.
    static void Lock(Cut c, float start, float turn, float high, float low, float end, float u) {
        const int Over = 4, Down = 9, Round = 6;
        Vector3[] at = new Vector3[Over + Down + 1];
        Vector3[] outward = new Vector3[at.Length];
        float phase = turn * 0.021f + u * 1.3f;
        for (int i = 0; i < at.Length; i++) {
            if (i <= Over) {
                float k = i / (float)Over, a = Mathf.Lerp(start, turn, Mathf.Sin(k * Mathf.PI * 0.5f));
                at[i] = On(a, Mathf.Lerp(high, low, k), R + Mathf.Lerp(-0.012f, 0.004f, k * 2f));     // it comes out of the parting
            } else {
                float k = (i - Over) / (float)Down, a = turn * Mathf.Deg2Rad, y0 = On(turn, low, R).y, y = Mathf.Lerp(y0, end, k), wave = 0.034f * Mathf.SmoothStep(0f, 1f, k * 2.2f), w = (y0 - y) * 16.5f + phase;
                Vector3 o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), side = new Vector3(o.z, 0f, -o.x);
                at[i] = new Vector3(Skull.x, y, Skull.z) + o * (Mathf.Lerp(R * Mathf.Cos(low * Mathf.Deg2Rad), 0.232f, k) + wave * 0.55f * Mathf.Cos(w)) + side * (wave * Mathf.Sin(w));
            }
            outward[i] = i <= Over ? (at[i] - Skull).normalized : Vector3.ProjectOnPlane(at[i] - Skull, Vector3.up).normalized;
        }
        Vector3 Ring(int i, int j) {
            Vector3 along = at[Mathf.Min(i + 1, at.Length - 1)] - at[Mathf.Max(i - 1, 0)], side = Vector3.Cross(along, outward[i]).normalized;
            float k = i / (at.Length - 1f), wide = i <= Over ? Mathf.Lerp(0.03f, 0.068f, i / (float)Over) : Mathf.Lerp(0.07f, 0.016f, Mathf.Pow((i - Over) / (float)Down, 2.4f)), thick = Mathf.Lerp(0.012f, 0.036f, Mathf.Sin(k * Mathf.PI)), a = j * Mathf.PI * 2f / Round;
            return at[i] + side * (Mathf.Cos(a) * wide) + outward[i] * (Mathf.Sin(a) * thick);
        }
        for (int i = 0; i + 1 < at.Length; i++) for (int j = 0; j < Round; j++) c.Quad(Ring(i, j), Ring(i, j + 1), Ring(i + 1, j), Ring(i + 1, j + 1), u + 0.018f * Mathf.Abs(j - 3), u + 0.018f * Mathf.Abs(j + 1 - 3), (at[i] + at[i + 1]) * 0.5f);
    }

    static Mesh Front() {
        return LoversKit.Keep("her front", () => {
            Cut c = new Cut();
            for (int s = -1; s <= 1; s += 2) {
                Lock(c, s * 174f, s * 121f, 58f, -4f, -0.2f, s > 0 ? 0.13f : 0.61f);
                Lock(c, s * 160f, s * 106f, 66f, -8f, -0.245f, s > 0 ? 0.33f : 0.87f);
            }
            return c.Done("Her front locks");
        });
    }

    static Mesh Back() {
        return LoversKit.Keep("her back", () => {
            Cut c = new Cut();
            float[] ends = { -0.235f, -0.262f, -0.24f, -0.27f, -0.25f, -0.268f, -0.238f, -0.265f, -0.245f };
            for (int i = 0; i < 9; i++) { float turn = -88f + 22f * i; Lock(c, turn, turn, 74f, -10f, ends[i], (i * 0.37f) % 1f); }
            return c.Done("Her back locks");
        });
    }

    // On her head: what stays there. In the returned pivot: what swings (the giant takes a cloth instead).
    public static Transform Dress(Transform head) {
        LoversKit.Part(head, Cap(), Vector3.zero, Vector3.one, Stuff);
        LoversKit.Part(head, Front(), Vector3.zero, Vector3.one, Stuff);
        Transform hair = EmpressKit.Pivot("Hair", head, Skull);
        LoversKit.Part(hair, Back(), -Skull, Vector3.one, Stuff);
        LoversKit.Part(hair, WorldMeshes.Frustum(8, 0.17f, 0.215f, 0.38f), new Vector3(0f, -0.4f, 0.09f), new Vector3(1f, 1f, 0.5f), Mats.Lit(Middle, 0.3f));     // no gaps between the locks
        return hair;
    }
}
