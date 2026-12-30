using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// The picture itself is cut up: the last frame freezes over the screen, cuts run across it one by one and the pieces slip
// apart a little; Break() sends them flying and what happens behind them is seen. Stained: the cuts are the leads of a church
// window and the pieces take on its colours (the Musician's way of doing it).
public class ScreenShatter : MonoBehaviour {
    class Piece { public Color tint; public RectTransform t; public Shard shard, pane; public Vector2 home, slip, v; public float spin; }
    class Line { public Vector2 a, n; public Image white, red; public float at = -1f; public float length; }

    readonly List<Piece> pieces = new List<Piece>();
    readonly List<Line> lines = new List<Line>();
    Texture2D frame;
    Image back;
    Vector2 size;
    float broken = -1f;
    int cut;
    bool stained;

    // Waits for the end of the frame, takes it and covers the screen with it. centre: 0..1 on the screen, where the cuts cross.
    public static IEnumerator Freeze(Vector2 centre, int cuts, System.Action<ScreenShatter> done, bool stained = false) {
        yield return new WaitForEndOfFrame();
        Texture2D raw = ScreenCapture.CaptureScreenshotAsTexture(), tex = null;
        if (raw != null) {                                 // the bytes are sRGB but the texture does not say so: without this the frozen picture turns pale
            tex = new Texture2D(raw.width, raw.height, raw.format, false, false);
            tex.LoadRawTextureData(raw.GetRawTextureData());
            tex.Apply(false, true);
            Destroy(raw);
        }
        ScreenShatter s = null;
        if (tex != null) {
            Canvas c = UIKit.CreateCanvas(null, "[Shatter]", 870);
            s = c.gameObject.AddComponent<ScreenShatter>();
            s.stained = stained;
            s.Build(c, tex, centre, cuts);
        }
        done(s);
    }

    void Build(Canvas canvas, Texture2D tex, Vector2 centre, int cuts) {
        frame = tex;
        Canvas.ForceUpdateCanvases();
        size = ((RectTransform)canvas.transform).rect.size;
        if (size.x < 10f) size = new Vector2(1920f, 1080f);
        back = UIKit.Img(canvas.transform, null, Color.black, "Behind");
        back.rectTransform.Fill(-20f, -20f, -20f, -20f);

        Vector2 c = new Vector2((centre.x - 0.5f) * size.x, (centre.y - 0.5f) * size.y), h = size * 0.5f;
        List<List<Vector2>> polys = new List<List<Vector2>> { new List<Vector2> { new Vector2(-h.x, -h.y), new Vector2(-h.x, h.y), new Vector2(h.x, h.y), new Vector2(h.x, -h.y) } };
        float first = Random.Range(0f, 180f);
        for (int i = 0; i < cuts; i++) {
            float a = (first + i * 180f / cuts * 2.6f + Random.Range(-9f, 9f)) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), n = new Vector2(-dir.y, dir.x);
            Vector2 at = c + n * Random.Range(-0.2f, 0.2f) * size.y;
            lines.Add(new Line { a = at, n = n, length = size.magnitude * 1.3f });
            List<List<Vector2>> next = new List<List<Vector2>>();
            foreach (List<Vector2> p in polys) { Split(p, at, n, out List<Vector2> l, out List<Vector2> r); if (Area(l) > 250f) next.Add(l); if (Area(r) > 250f) next.Add(r); }
            polys = next;
        }
        foreach (List<Vector2> p in polys) {
            Vector2 m = Vector2.zero;
            foreach (Vector2 v in p) m += v;
            m /= p.Count;
            GameObject go = new GameObject("Piece", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            Shard g = go.AddComponent<Shard>();
            g.Set(tex, p, m, size);
            Vector2 away = (m - c).sqrMagnitude > 1f ? (m - c).normalized : Random.insideUnitCircle.normalized;
            Piece piece = new Piece { t = (RectTransform)go.transform, shard = g, home = m, slip = away, v = away * Random.Range(700f, 2100f) + Vector2.up * Random.Range(100f, 600f), spin = Random.Range(-260f, 260f) };
            piece.t.anchoredPosition = m;
            if (stained) {
                Color[] jewels = { new Color(0.1f, 0.25f, 1f), new Color(0.95f, 0.06f, 0.14f), new Color(1f, 0.6f, 0.1f), new Color(0.06f, 0.7f, 0.42f), new Color(0.6f, 0.15f, 1f) };
                piece.tint = jewels[Random.Range(0, jewels.Length)];
                GameObject glass = new GameObject("Pane", typeof(RectTransform));
                glass.transform.SetParent(go.transform, false);
                piece.pane = glass.AddComponent<Shard>();
                piece.pane.Set(null, p, m, size);
                piece.pane.color = Color.clear;
            }
            pieces.Add(piece);
        }
        foreach (Line l in lines) {
            l.red = Stroke(canvas.transform, l, stained ? new Color(0.012f, 0.01f, 0.014f) : new Color(0.95f, 0.01f, 0.05f), 16f);
            l.white = Stroke(canvas.transform, l, stained ? new Color(0.5f, 0.4f, 0.24f) : Color.white, 5f);
        }
    }

    static Image Stroke(Transform parent, Line l, Color c, float width) {
        Image i = UIKit.Img(parent, null, c, "Cut");
        i.rectTransform.anchoredPosition = l.a;
        i.rectTransform.sizeDelta = new Vector2(l.length, width);
        i.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-l.n.x, l.n.y) * Mathf.Rad2Deg);
        i.enabled = false;
        return i;
    }

    // The next cut runs across the frozen picture.
    public void Cut() {
        if (cut >= lines.Count) return;
        Line l = lines[cut++];
        l.at = Time.unscaledTime;
        l.white.enabled = l.red.enabled = true;
        if (stained) {                               // another lead line, and the panes beside it take on colour
            EmpressSounds.Play(EmpressSounds.Shatter, null, 0.3f, Random.Range(1.5f, 2f));
            foreach (Piece p in pieces) p.pane.color = UIKit.Alpha(p.tint, Mathf.Min(0.46f, 0.12f * cut));
            return;
        }
        EmpressSounds.Play(EmpressSounds.Shing, null, 0.95f, Random.Range(0.85f, 1.2f));
    }

    public void Break() {
        while (cut < lines.Count) { lines[cut].at = Time.unscaledTime; cut++; }
        broken = Time.unscaledTime;
        back.enabled = false;
        EmpressSounds.Play(EmpressSounds.Shatter, null, 1f, 1.0001f);
    }

    void Update() {
        float now = Time.unscaledTime;
        foreach (Line l in lines) {
            if (l.at < 0f) continue;
            float a = now - l.at, k = broken >= 0f ? Mathf.Clamp01(1f - (now - broken) / 0.12f) : 1f;
            float flash = 1f + 5f * Mathf.Clamp01(1f - a / 0.07f);
            l.white.rectTransform.sizeDelta = new Vector2(l.length, 3.5f * flash * k);
            l.red.rectTransform.sizeDelta = new Vector2(l.length, 11f * flash * k);
        }
        float apart = cut * 4f;
        foreach (Piece p in pieces) {
            if (broken < 0f) { p.t.anchoredPosition = Vector2.Lerp(p.t.anchoredPosition, p.home + p.slip * apart, 1f - Mathf.Exp(-30f * Time.unscaledDeltaTime)); continue; }
            float t = now - broken;
            p.t.anchoredPosition = p.home + p.slip * apart + p.v * t * (1f - 0.35f * t) + Vector2.down * 900f * t * t;
            p.t.localRotation = Quaternion.Euler(p.spin * t * 0.7f, p.spin * t, p.spin * t * 0.5f);
            p.t.localScale = Vector3.one * (1f + 0.5f * t);
            float seen = Mathf.Clamp01(1.25f - t * 1.5f);
            if (stained) { p.shard.color = new Color(1f, 1f, 1f, seen * 0.5f); p.pane.color = UIKit.Alpha(p.tint, 0.62f * seen); continue; }
            p.shard.color = new Color(1f, 1f - 0.6f * Mathf.Clamp01(t * 2f), 1f - 0.6f * Mathf.Clamp01(t * 2f), seen);
        }
        if (broken >= 0f && now > broken + 0.85f) Destroy(gameObject);
    }

    void OnDestroy() { if (frame != null) Destroy(frame); }

    // ------------------------------------------------------------------ geometry
    static void Split(List<Vector2> p, Vector2 at, Vector2 n, out List<Vector2> left, out List<Vector2> right) {
        left = new List<Vector2>();
        right = new List<Vector2>();
        for (int i = 0; i < p.Count; i++) {
            Vector2 a = p[i], b = p[(i + 1) % p.Count];
            float da = Vector2.Dot(a - at, n), db = Vector2.Dot(b - at, n);
            if (da >= 0f) left.Add(a); else right.Add(a);
            if (da >= 0f != db >= 0f) { Vector2 x = Vector2.Lerp(a, b, da / (da - db)); left.Add(x); right.Add(x); }
        }
    }

    static float Area(List<Vector2> p) {
        float s = 0f;
        for (int i = 0; i < p.Count; i++) { Vector2 a = p[i], b = p[(i + 1) % p.Count]; s += a.x * b.y - b.x * a.y; }
        return Mathf.Abs(s) * 0.5f;
    }

    // One convex piece of the picture.
    class Shard : MaskableGraphic {
        Texture2D tex;
        List<Vector2> poly;
        Vector2 middle, whole;
        public override Texture mainTexture => tex != null ? tex : base.mainTexture;

        public void Set(Texture2D t, List<Vector2> p, Vector2 m, Vector2 size) {
            tex = t; poly = p; middle = m; whole = size;
            raycastTarget = false;
            rectTransform.sizeDelta = new Vector2(10f, 10f);
            SetAllDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh) {
            vh.Clear();
            if (poly == null) return;
            if (tex == null) {                            // a pane of coloured glass: light in the middle, dark towards the leads
                Color rim = color * 0.32f;
                rim.a = color.a;
                vh.AddVert(Vector3.zero, Color.Lerp(color, new Color(1f, 1f, 1f, color.a), 0.22f), Vector2.zero);
                for (int i = 0; i < poly.Count; i++) vh.AddVert(poly[i] - middle, i % 2 == 0 ? rim : Color.Lerp(rim, color, 0.4f), Vector2.zero);
                for (int i = 0; i < poly.Count; i++) vh.AddTriangle(0, 1 + i, 1 + (i + 1) % poly.Count);
                return;
            }
            foreach (Vector2 v in poly) vh.AddVert(v - middle, color, new Vector2(v.x / whole.x + 0.5f, v.y / whole.y + 0.5f));
            for (int i = 1; i < poly.Count - 1; i++) vh.AddTriangle(0, i, i + 1);
        }
    }
}
