using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Materials and building blocks of the cathedral. It stands far from the arena, at `Origin`, in the same scene.
public static class CathedralKit {
    public static readonly Vector3 Origin = new Vector3(4000f, 0f, 0f);
    public enum Kind { Wall, Floor, Carved, Wood, Metal, Plain }

    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();

    // A shared stone material. local: the pattern sticks to the object (things that move).
    public static Material Stone(Kind kind, Color tint, bool local = false, float gloss = 0.2f, float crack = 1f, Color glow = default, bool twoSided = false) {
        string key = kind + "|" + tint + "|" + local + "|" + gloss + "|" + crack + "|" + glow + "|" + twoSided;
        if (mats.TryGetValue(key, out Material m) && m != null) return m;
        return mats[key] = NewStone(kind, tint, local, gloss, crack, glow, twoSided);
    }

    public static Material NewStone(Kind kind, Color tint, bool local = false, float gloss = 0.2f, float crack = 1f, Color glow = default, bool twoSided = false) {
        Material m = MusicianKit.NewMat("Stone");
        m.SetColor("_Tint", tint);
        m.SetFloat("_Kind", (float)kind);
        m.SetFloat("_Local", local ? 1f : 0f);
        m.SetFloat("_Gloss", gloss);
        m.SetFloat("_Crack", crack);
        m.SetColor("_Emit", glow);
        m.SetFloat("_Back", twoSided ? 0f : 2f);
        return m;
    }

    public static readonly Color Ashlar = new Color(0.46f, 0.46f, 0.54f), Pale = new Color(0.62f, 0.6f, 0.64f), Slate = new Color(0.17f, 0.18f, 0.24f);
    public static readonly Color Oak = new Color(0.24f, 0.13f, 0.08f), Iron = new Color(0.12f, 0.12f, 0.15f), Brass = new Color(0.72f, 0.5f, 0.2f), Tin = new Color(0.62f, 0.64f, 0.72f);

    public static GameObject Quad(Transform parent, string name, Vector3 at, Vector2 size, Material m, Vector3 euler = default) {
        GameObject go = ModelKit.MeshPart(parent, WorldMeshes.Quad(), at, new Vector3(size.x, size.y, 1f), m, euler, name);
        Plain(go);
        return go;
    }

    public static void Plain(GameObject go) {
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; }
    }

    // A flame on a quad, its feet at `at`. Returns the renderer's own material.
    public static Material Flame(Transform parent, Vector3 at, float width, float height, float power = 1f, float tongues = 1f, float smoke = 0.5f) {
        Material m = MusicianKit.NewMat("Fire");
        m.SetFloat("_Seed", Random.Range(0f, 60f));
        m.SetFloat("_Power", power);
        m.SetFloat("_Wide", tongues);
        m.SetFloat("_Dark", smoke);
        Quad(parent, "Flame", at + Vector3.up * height * 0.5f, new Vector2(width, height), m);
        return m;
    }

    public static Material Window(Transform parent, Vector3 at, float width, float height, float seed, Vector3 euler = default, bool rose = false) {
        Material m = MusicianKit.NewMat("Glass");
        m.SetFloat("_Kind", rose ? 1f : 0f);
        m.SetFloat("_Seed", seed);
        m.SetFloat("_Aspect", height / width);
        Quad(parent, rose ? "Rose window" : "Window", at, new Vector2(width, height), m, euler);
        return m;
    }

    // ------------------------------------------------------------------ shapes
    static Mesh Cached(string key, System.Action<MeshBuilder> draw) {
        if (meshes.TryGetValue(key, out Mesh m) && m != null) return m;
        MeshBuilder b = new MeshBuilder();
        draw(b);
        return meshes[key] = b.ToMesh(key);
    }

    static Vector2 Uv(Vector3 p) { return new Vector2(p.x + p.z, p.y); }

    // Height of a pointed (equilateral) arch of half width w at x, above its springing.
    public static float ArchAt(float x, float w) { float r = 2f * w, a = Mathf.Abs(x) + w; return a >= r ? 0f : Mathf.Sqrt(r * r - a * a); }

    // A pointed arch: a band `band` thick round an opening of half width w, its springing at y = 0, depth d along z.
    // upto < 1: a broken one, only the beginnings of it on both sides.
    public static Mesh Arch(float w, float band, float d, int steps = 12, float upto = 1f) {
        return Cached("arch" + w + "_" + band + "_" + d + "_" + upto, b => {
            float hz = d * 0.5f;
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < Mathf.CeilToInt(steps * (side > 0 ? upto : upto * 0.7f + (upto >= 1f ? 0.3f : 0f))); i++) {
                    Vector3 P(int k, float r) {                        // along the arc from the springing to the point
                        float top = Mathf.Acos(w / r), a = top * k / steps;
                        return new Vector3(side * (Mathf.Cos(a) * r - w), Mathf.Sin(a) * r, 0f);
                    }
                    Vector3 i0 = P(i, 2f * w), i1 = P(i + 1, 2f * w), o0 = P(i, 2f * w + band), o1 = P(i + 1, 2f * w + band), f = Vector3.back * hz, k1 = Vector3.forward * hz;
                    void Face(Vector3 p, Vector3 q, Vector3 r, Vector3 s) { if (side > 0) b.FacetQuad(p, q, r, s, Uv); else b.FacetQuad(s, r, q, p, Uv); }
                    Face(i0 + f, i1 + f, o1 + f, o0 + f);              // front
                    Face(o0 + k1, o1 + k1, i1 + k1, i0 + k1);          // back
                    Face(i0 + k1, i1 + k1, i1 + f, i0 + f);            // under it
                    Face(o0 + f, o1 + f, o1 + k1, o0 + k1);            // over it
                }
        });
    }

    // A wall of half width W and height H (above the springing at y = 0) with a pointed opening of half width w cut out.
    public static Mesh Spandrel(float W, float w, float H, float d, int steps = 14) {
        return Cached("spandrel" + W + "_" + w + "_" + H + "_" + d, b => {
            Vector3 f = Vector3.back * d * 0.5f, k = Vector3.forward * d * 0.5f;
            List<float> xs = new List<float> { -W };
            for (int i = 0; i <= steps; i++) xs.Add(Mathf.Lerp(-w, w, i / (float)steps));
            xs.Add(W);
            for (int i = 0; i < xs.Count - 1; i++) {
                float x0 = xs[i], x1 = xs[i + 1];
                if (x1 - x0 < 0.001f) continue;
                Vector3 b0 = new Vector3(x0, ArchAt(x0, w), 0f), b1 = new Vector3(x1, ArchAt(x1, w), 0f), t0 = new Vector3(x0, H, 0f), t1 = new Vector3(x1, H, 0f);
                b.FacetQuad(b0 + f, t0 + f, t1 + f, b1 + f, Uv);
                b.FacetQuad(b1 + k, t1 + k, t0 + k, b0 + k, Uv);
                b.FacetQuad(b0 + k, b0 + f, b1 + f, b1 + k, Uv);
                b.FacetQuad(t0 + f, t0 + k, t1 + k, t1 + f, Uv);
            }
        });
    }

    // A gable: triangle of half width w and height h, depth d.
    public static Mesh Gable(float w, float h, float d) { return MeshKit.Wedge(new Vector3(w * 2f, h, d)); }
}

// Collects shapes into one mesh, so a whole bay of the cathedral is a single draw.
public class Mason {
    readonly List<CombineInstance> parts = new List<CombineInstance>();
    public float smooth;                                    // > 0: edges flatter than this many degrees are rounded off

    public Mason Add(Mesh m, Vector3 at, Vector3 scale, Vector3 euler = default) {
        parts.Add(new CombineInstance { mesh = m, transform = Matrix4x4.TRS(at, Quaternion.Euler(euler), scale) });
        return this;
    }

    public Mason Box(Vector3 centre, Vector3 size, Vector3 euler = default) { return Add(MeshKit.Box(Vector3.one), centre, size, euler); }
    public Mason Post(Vector3 foot, float r0, float r1, float height, int sides = 8, Vector3 euler = default) { return Add(WorldMeshes.Frustum(sides, r0, r1, height), foot, Vector3.one, euler); }

    // A clustered gothic pier: a core, eight shafts round it, a moulded base and capital.
    public Mason Pier(Vector3 foot, float r, float height, bool shafts = true) {
        Post(foot, r * 1.45f, r * 1.3f, r * 0.7f);
        Post(foot + Vector3.up * r * 0.7f, r * 1.2f, r, r * 0.4f);
        Post(foot, r * 0.8f, r * 0.8f, height);
        if (shafts) for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4f; Post(foot + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r * 0.82f, r * 0.24f, r * 0.24f, height, 6); }
        Post(foot + Vector3.up * (height - r * 0.9f), r, r * 1.5f, r * 0.9f);
        return Box(foot + Vector3.up * (height + r * 0.12f), new Vector3(r * 3.1f, r * 0.3f, r * 3.1f));
    }

    // A pinnacle: a little square tower with a crocketed spire.
    public Mason Pinnacle(Vector3 foot, float w, float height) {
        Box(foot + Vector3.up * height * 0.25f, new Vector3(w, height * 0.5f, w));
        Box(foot + Vector3.up * height * 0.5f, new Vector3(w * 1.25f, w * 0.18f, w * 1.25f));
        Post(foot + Vector3.up * height * 0.5f, w * 0.62f, 0.02f, height * 0.5f, 4, new Vector3(0f, 45f, 0f));
        for (int k = 0; k < 4; k++) { float a = k * Mathf.PI / 2f; Post(foot + new Vector3(Mathf.Cos(a) * w * 0.55f, height * 0.5f, Mathf.Sin(a) * w * 0.55f), w * 0.16f, 0.01f, height * 0.16f, 4); }
        return Box(foot + Vector3.up * height * 1.02f, new Vector3(w * 0.07f, w * 0.5f, w * 0.07f)).Box(foot + Vector3.up * (height * 1.02f + w * 0.1f), new Vector3(w * 0.3f, w * 0.07f, w * 0.07f));
    }

    public Mesh ToMesh(string name) {
        Mesh m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
        m.CombineMeshes(parts.ToArray(), true, true);
        if (smooth > 0f) Round(m, smooth);
        m.RecalculateBounds();
        return m;
    }

    static void Round(Mesh m, float angle) {
        Vector3[] v = m.vertices, n = m.normals, r = new Vector3[n.Length];
        float cos = Mathf.Cos(angle * Mathf.Deg2Rad);
        Dictionary<Vector3Int, List<int>> at = new Dictionary<Vector3Int, List<int>>();
        for (int i = 0; i < v.Length; i++) {
            Vector3Int k = Vector3Int.RoundToInt(v[i] * 200f);
            if (!at.TryGetValue(k, out List<int> l)) at[k] = l = new List<int>();
            l.Add(i);
        }
        foreach (List<int> l in at.Values)
            foreach (int i in l) {
                Vector3 sum = Vector3.zero;
                foreach (int j in l) if (Vector3.Dot(n[i], n[j]) > cos) sum += n[j];
                r[i] = sum.normalized;
            }
        m.normals = r;
    }

    public GameObject Build(Transform parent, Material mat, string name = "Masonry") {
        GameObject go = ModelKit.MeshPart(parent, ToMesh(name), Vector3.zero, Vector3.one, mat, default, name);
        CathedralKit.Plain(go);
        return go;
    }
}

// The cathedral's light, its picture and its camera. It remembers the arena's and puts everything back in the end.
[DefaultExecutionOrder(200)]
public class CathedralLight : MonoBehaviour {
    public struct Mood {
        public Vector3 fog, up, down, moon, moonDir;    // linear colours
        public float density, exposure, saturation, contrast, bloom, vignette;
        public Vector3 filter;

        public static Mood Lerp(Mood a, Mood b, float k) {
            return new Mood { fog = Vector3.Lerp(a.fog, b.fog, k), up = Vector3.Lerp(a.up, b.up, k), down = Vector3.Lerp(a.down, b.down, k), moon = Vector3.Lerp(a.moon, b.moon, k), moonDir = Vector3.Slerp(a.moonDir, b.moonDir, k),
                density = Mathf.Lerp(a.density, b.density, k), exposure = Mathf.Lerp(a.exposure, b.exposure, k), saturation = Mathf.Lerp(a.saturation, b.saturation, k), contrast = Mathf.Lerp(a.contrast, b.contrast, k),
                bloom = Mathf.Lerp(a.bloom, b.bloom, k), vignette = Mathf.Lerp(a.vignette, b.vignette, k), filter = Vector3.Lerp(a.filter, b.filter, k) };
        }
    }

    public static Mood M(Vector3 fog, float density, Vector3 up, Vector3 down, Vector3 moon, Vector3 dir, float exposure = 0f, float saturation = 0f, float contrast = 12f, float bloom = 0.9f, float vignette = 0.32f) {
        return new Mood { fog = fog, density = density, up = up, down = down, moon = moon, moonDir = dir.normalized, exposure = exposure, saturation = saturation, contrast = contrast, bloom = bloom, vignette = vignette, filter = Vector3.one };
    }

    public static readonly Mood Outside = M(new Vector3(0.016f, 0.024f, 0.06f), 0.011f, new Vector3(0.07f, 0.095f, 0.2f), new Vector3(0.014f, 0.018f, 0.035f), new Vector3(0.6f, 0.74f, 1.25f), new Vector3(0.75f, 0.55f, -0.55f), 0.15f, -8f);
    public static readonly Mood Nave = M(new Vector3(0.016f, 0.014f, 0.03f), 0.0078f, new Vector3(0.06f, 0.06f, 0.11f), new Vector3(0.035f, 0.028f, 0.03f), new Vector3(0.18f, 0.24f, 0.5f), new Vector3(0.7f, 0.6f, -0.3f), 0.2f);
    public static readonly Mood Dead = M(new Vector3(0.001f, 0.001f, 0.003f), 0.02f, new Vector3(0.006f, 0.007f, 0.016f), Vector3.zero, new Vector3(0.1f, 0.13f, 0.26f), new Vector3(0.6f, 0.7f, -0.4f), 0f, -35f, 22f, 0.8f, 0.5f);
    public static readonly Mood Moonlit = M(new Vector3(0.02f, 0.032f, 0.095f), 0.0115f, new Vector3(0.055f, 0.07f, 0.16f), new Vector3(0.018f, 0.018f, 0.04f), new Vector3(0.36f, 0.47f, 0.95f), new Vector3(-0.45f, 0.75f, -0.5f), 0.25f, 8f, 20f, 0.9f, 0.4f);
    public static readonly Mood Amber = M(new Vector3(0.13f, 0.048f, 0.022f), 0.0115f, new Vector3(0.1f, 0.07f, 0.09f), new Vector3(0.09f, 0.036f, 0.016f), new Vector3(0.42f, 0.32f, 0.36f), new Vector3(-0.45f, 0.7f, -0.55f), 0.2f, 10f, 20f, 0.8f, 0.4f);
    public static readonly Mood Crimson = M(new Vector3(0.2f, 0.026f, 0.014f), 0.012f, new Vector3(0.14f, 0.05f, 0.055f), new Vector3(0.17f, 0.04f, 0.01f), new Vector3(0.55f, 0.24f, 0.18f), new Vector3(-0.4f, 0.6f, -0.65f), 0.15f, 14f, 22f, 0.8f, 0.42f);
    public static readonly Mood Hush = M(new Vector3(0.006f, 0.01f, 0.03f), 0.015f, new Vector3(0.045f, 0.06f, 0.125f), new Vector3(0.01f, 0.01f, 0.02f), new Vector3(0.42f, 0.54f, 1f), new Vector3(-0.2f, 0.9f, -0.4f), 0.1f, -45f, 20f, 1f, 0.46f);
    public static readonly Mood Inferno = M(new Vector3(0.24f, 0.055f, 0.012f), 0.011f, new Vector3(0.17f, 0.075f, 0.06f), new Vector3(0.28f, 0.085f, 0.016f), new Vector3(0.75f, 0.36f, 0.2f), new Vector3(-0.4f, 0.55f, -0.7f), 0f, 18f, 24f, 0.75f, 0.42f);

    public SongClock song;
    public float heat, flash, warp, darken;          // fire in the cracks; a white hit; the lens bending; 0..1 towards black
    public Vector3 tint = Vector3.one;               // a composer colours the picture
    float impact;

    Mood from = Outside, to = Outside, now = Outside;
    float blend = 1f, blendSpeed = 1f;
    readonly Vector4[] lampAt = new Vector4[8], lampCol = new Vector4[8];

    Camera cam;
    Light sun;
    Color sky, equator, ground, fogCol, sunCol, camBack;
    float sunPower, reflections, fov0;
    bool fog0;
    Quaternion sunTurn;
    LightShadows sunShadows;
    ColorAdjustments grade;
    Bloom bloom;
    Vignette vignette;
    ChromaticAberration chroma;
    LensDistortion lens;
    FilmGrain grain;
    Color filter0;
    float exposure0, saturation0, contrast0, vignette0, bloom0, chroma0, lens0, grain0;

    public static CathedralLight Open(SongClock song) {
        CathedralLight l = new GameObject("[Cathedral light]").AddComponent<CathedralLight>();
        l.song = song;
        l.Read();
        return l;
    }

    void Read() {
        cam = Camera.main;
        sun = RenderSettings.sun;
        if (sun != null) { sunPower = sun.intensity; sunCol = sun.color; sunTurn = sun.transform.rotation; sunShadows = sun.shadows; }
        sky = RenderSettings.ambientSkyColor; equator = RenderSettings.ambientEquatorColor; ground = RenderSettings.ambientGroundColor;
        fogCol = RenderSettings.fogColor; fog0 = RenderSettings.fog; reflections = RenderSettings.reflectionIntensity;
        if (cam != null) { camBack = cam.backgroundColor; fov0 = cam.fieldOfView; }
        foreach (Volume v in FindObjectsByType<Volume>()) {
            if (!v.isGlobal) continue;
            VolumeProfile p = v.profile;
            if (p.TryGet(out grade)) { filter0 = grade.colorFilter.value; exposure0 = grade.postExposure.value; saturation0 = grade.saturation.value; contrast0 = grade.contrast.value; }
            if (p.TryGet(out vignette)) vignette0 = vignette.intensity.value;
            if (p.TryGet(out bloom)) bloom0 = bloom.intensity.value;
            if (!p.TryGet(out chroma)) chroma = p.Add<ChromaticAberration>(); else chroma0 = chroma.intensity.value;
            if (!p.TryGet(out lens)) lens = p.Add<LensDistortion>(); else lens0 = lens.intensity.value;
            if (!p.TryGet(out grain)) grain = p.Add<FilmGrain>(); else grain0 = grain.intensity.value;
            break;
        }
    }

    public void Set(Mood m, float seconds = 0f) {
        from = now;
        to = m;
        blend = seconds <= 0f ? 1f : 0f;
        blendSpeed = seconds <= 0f ? 1f : 1f / seconds;
        if (blend >= 1f) now = m;
    }

    // Two drawings' worth of black and white.
    public void Impact(float seconds = 0.1f) { impact = Mathf.Max(impact, seconds); }

    // Lamp i (0..7): where it burns, how far it reaches, its linear colour.
    public void Lamp(int i, Vector3 at, float range, Vector3 colour) { lampAt[i] = new Vector4(at.x, at.y, at.z, range); lampCol[i] = colour; }
    public void Dark() { for (int i = 0; i < 8; i++) lampCol[i] = Vector4.zero; }

    void LateUpdate() {
        float dt = TimeFX.Paused ? 0f : Time.unscaledDeltaTime, kick = song != null ? song.Kick : 0f, low = song != null ? song.Low : 0f;
        if (blend < 1f) { blend = Mathf.MoveTowards(blend, 1f, dt * blendSpeed); now = Mood.Lerp(from, to, Mathf.SmoothStep(0f, 1f, blend)); }
        flash = Mathf.MoveTowards(flash, 0f, dt * Mathf.Max(1f, flash * 5f));
        warp = Mathf.MoveTowards(warp, 0f, dt * Mathf.Max(0.5f, warp * 3f));
        impact = Mathf.MoveTowards(impact, 0f, dt);

        Shader.SetGlobalVector("_CathO", CathedralKit.Origin);
        Shader.SetGlobalVector("_CathFog", new Vector4(now.fog.x * tint.x, now.fog.y * tint.y, now.fog.z * tint.z, now.density));
        Shader.SetGlobalVector("_CathUp", Vector3.Scale(now.up, tint));
        Shader.SetGlobalVector("_CathDown", now.down);
        Shader.SetGlobalVector("_CathMoon", Vector3.Scale(now.moon, tint) * (1f + 0.35f * kick));
        Shader.SetGlobalVector("_CathMoonDir", now.moonDir);
        Shader.SetGlobalVectorArray("_CathL", lampAt);
        Shader.SetGlobalVectorArray("_CathC", lampCol);
        Shader.SetGlobalFloat("_CathHeat", heat);
        Shader.SetGlobalFloat("_CathBeat", kick);
        Shader.SetGlobalFloat("_CathLow", low);

        // the figures use the game's ordinary lit materials: give them the same light
        Color moon = C(now.moon * 1.5f + Vector3.one * 0.1f);
        if (sun != null) { sun.color = moon; sun.intensity = 0.95f; sun.transform.rotation = Quaternion.LookRotation(-new Vector3(now.moonDir.x * 0.8f, now.moonDir.y, -Mathf.Abs(now.moonDir.z) - 0.25f)); sun.shadows = LightShadows.None; }
        RenderSettings.ambientSkyColor = C(now.up * 3f + Vector3.one * 0.03f);
        RenderSettings.ambientEquatorColor = C(now.up * 2.1f + Vector3.one * 0.025f);
        RenderSettings.ambientGroundColor = C(now.down * 2f + Vector3.one * 0.012f);
        RenderSettings.fog = false;
        RenderSettings.reflectionIntensity = 0.15f;
        if (cam != null) cam.backgroundColor = C(now.fog);

        if (grade != null) {
            grade.postExposure.Override(now.exposure + 0.1f * kick + 1.3f * flash - 9f * darken * darken);
            grade.saturation.Override(now.saturation);
            grade.contrast.Override(now.contrast);
            grade.colorFilter.Override(Color.white);
            if (impact > 0f) { grade.saturation.Override(-100f); grade.contrast.Override(100f); grade.postExposure.Override(0.9f); grade.colorFilter.Override(impact > 0.05f ? Color.white : new Color(1f, 0.35f, 0.1f)); }
        }
        if (bloom != null) bloom.intensity.Override(now.bloom * (1f + 0.3f * kick) + 0.5f * flash);
        if (vignette != null) vignette.intensity.Override(Mathf.Clamp01(now.vignette - 0.05f * kick));
        if (chroma != null) chroma.intensity.Override(Mathf.Clamp01(0.06f + 0.35f * warp + 0.16f * kick * kick));
        if (lens != null) lens.intensity.Override(-0.4f * warp - 0.035f * kick);
        if (grain != null) { grain.type.Override(FilmGrainLookup.Medium2); grain.intensity.Override(0.22f); }
    }

    static Color C(Vector3 linear) { return new Color(Mathf.LinearToGammaSpace(linear.x), Mathf.LinearToGammaSpace(linear.y), Mathf.LinearToGammaSpace(linear.z)); }

    void OnDestroy() {
        if (sun != null) { sun.intensity = sunPower; sun.color = sunCol; sun.transform.rotation = sunTurn; sun.shadows = sunShadows; }
        RenderSettings.ambientSkyColor = sky; RenderSettings.ambientEquatorColor = equator; RenderSettings.ambientGroundColor = ground;
        RenderSettings.fogColor = fogCol; RenderSettings.fog = fog0; RenderSettings.reflectionIntensity = reflections;
        if (cam != null) { cam.backgroundColor = camBack; cam.fieldOfView = fov0; }
        if (grade != null) { grade.colorFilter.Override(filter0); grade.postExposure.Override(exposure0); grade.saturation.Override(saturation0); grade.contrast.Override(contrast0); }
        if (vignette != null) vignette.intensity.Override(vignette0);
        if (bloom != null) bloom.intensity.Override(bloom0);
        if (chroma != null) chroma.intensity.Override(chroma0);
        if (lens != null) lens.intensity.Override(lens0);
        if (grain != null) grain.intensity.Override(grain0);
    }
}

// The camera of the scene: fixed shots, slow moves, and the one that runs along.
[DefaultExecutionOrder(150)]
public class CathedralCamera : MonoBehaviour {
    Camera cam;
    Vector3 p0, p1, look0, look1;
    float fov0, fov1, t = 1f, time = 1f, trauma, roll;
    public SongClock song;
    public System.Func<Vector3> follow;              // the run: the shot moves with this
    public float beatPunch;                          // how much a hit of the song pushes the picture

    public static CathedralCamera Open(SongClock song) {
        CathedralCamera c = new GameObject("[Cathedral camera]").AddComponent<CathedralCamera>();
        c.cam = Camera.main;
        c.song = song;
        if (BattleCamera.I != null) BattleCamera.I.enabled = false;
        return c;
    }

    // Positions are in the cathedral's own space.
    public void Cut(Vector3 at, Vector3 look, float fov) { p0 = p1 = at; look0 = look1 = look; fov0 = fov1 = fov; t = time = 1f; }
    public void Glide(Vector3 at, Vector3 look, float fov, float seconds) {
        float k = Ease();
        p0 = Vector3.Lerp(p0, p1, k); look0 = Vector3.Lerp(look0, look1, k); fov0 = Mathf.Lerp(fov0, fov1, k);
        p1 = at; look1 = look; fov1 = fov; t = 0f; time = Mathf.Max(0.01f, seconds);
    }
    public void Shake(float amount) { if (GameSettings.ScreenShake) trauma = Mathf.Clamp01(trauma + amount); }
    public void Roll(float degrees) { roll += degrees; }

    float Ease() { return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / time)); }

    void LateUpdate() {
        if (cam == null) return;
        float dt = TimeFX.Paused ? 0f : Time.unscaledDeltaTime, k = Ease(), kick = song != null ? song.Kick : 0f;
        t += dt;
        Vector3 move = follow != null ? follow() : Vector3.zero;
        Vector3 at = Vector3.Lerp(p0, p1, k) + move, look = Vector3.Lerp(look0, look1, k) + move;
        Quaternion turn = Quaternion.LookRotation(look - at);
        trauma = Mathf.Max(0f, trauma - dt * 1.5f);
        roll = Mathf.Lerp(roll, 0f, 1f - Mathf.Exp(-5f * dt));
        float s = trauma * trauma, w = Time.unscaledTime * 24f;
        at += turn * new Vector3(Mathf.PerlinNoise(w, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, w) - 0.5f, 0f) * s * 1.7f;
        turn *= Quaternion.Euler(0f, 0f, roll + (Mathf.PerlinNoise(w * 0.6f, 5.1f) - 0.5f) * s * 6f);
        cam.transform.SetPositionAndRotation(CathedralKit.Origin + at, turn);
        cam.fieldOfView = Mathf.Lerp(fov0, fov1, k) * (1f - 0.045f * beatPunch * kick * kick);
    }

    void OnDestroy() { if (BattleCamera.I != null) BattleCamera.I.enabled = true; }
}
