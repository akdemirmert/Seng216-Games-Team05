using System.Collections.Generic;
using UnityEngine;

// What is left of the battle when the world is gone: each piece of ground is half of a little planet, floating over the galaxy the two of them danced on.
public class StarBallroom : Battleground {
    const float Thick = 3f;
    readonly List<(Transform t, Vector3 round, float far, float speed, float at, float high)> planets = new List<(Transform, Vector3, float, float, float, float)>();
    readonly List<(Transform t, Vector3 at, float swing)> small = new List<(Transform, Vector3, float)>();
    Material sky, floor;
    Transform moon;
    float next;

    public override string Fate => "Fell out of the sky";
    public override SoundId Swallowed => SoundId.Star;

    protected override ArenaPalette Light() {
        ArenaPalette p = ArenaPalette.For(ArenaBuilder.Theme, ArenaBuilder.IsNight);
        p.zenith = new Color(0.03f, 0.025f, 0.09f); p.horizon = new Color(0.08f, 0.04f, 0.13f); p.belowHorizon = new Color(0.12f, 0.06f, 0.16f); p.haze = Color.black;
        p.fogDensity = 0f;
        p.light = new Color(1f, 0.96f, 1f); p.lightIntensity = 1.3f; p.lightEuler = new Vector3(44f, 36f, 0f); p.shadowStrength = 0.75f;
        p.ambientSky = new Color(0.42f, 0.4f, 0.66f); p.ambientEquator = new Color(0.42f, 0.32f, 0.5f); p.ambientGround = new Color(0.52f, 0.3f, 0.5f); p.reflections = 0.4f;
        p.bloom = 0.8f; p.bloomThreshold = 1f; p.bloomTint = Color.white; p.colorFilter = Color.white; p.exposure = 0.08f; p.contrast = 10f; p.saturation = 8f; p.temperature = 0f; p.vignette = 0.26f;
        return p;
    }

    protected override void Ground(ArenaPalette p) {
        Color[] stone = { new Color(0.62f, 0.56f, 0.8f), new Color(0.5f, 0.66f, 0.84f), new Color(0.84f, 0.6f, 0.68f), new Color(0.86f, 0.74f, 0.54f) };
        Tops(p, Thick, top => Mats.Lit(stone[0] * 0.8f, 0.1f));
        List<float> xs = new List<float>();
        foreach (Fortress f in BattleManager.I.fortresses) xs.Add(f.transform.position.x);
        for (int i = 0; i < islands.Count; i++) PropKit.Scatter(transform, p, islands[i], xs, new System.Random(i + 3));
        System.Random r = new System.Random(6);
        foreach (Piece q in pieces) {
            Color c = stone[q.first % stone.Length];
            float deep = Mathf.Clamp((q.x1 - q.x0) * 0.42f, 3f, 11f);
            CathedralKit.Plain(ModelKit.MeshPart(transform, Bowl(q, deep), Vector3.zero, Vector3.one, Mats.Emissive(c, c * 0.03f, 0.1f), default, "Half a planet"));
            float mid = (q.x0 + q.x1) * 0.5f, half = (q.x1 - q.x0) * 0.5f;
            for (int i = 0; i < 16; i++) {                      // craters, and pale seas
                float u = R(r, -0.8f, 0.8f), v = R(r, 0.12f, 0.82f);
                Vector3 at = On(q, deep, (u + 1f) * 0.5f, v), n = Vector3.Cross(On(q, deep, (u + 1f) * 0.5f, v + 0.03f) - at, On(q, deep, (u + 1f) * 0.5f + 0.02f, v) - at).normalized;
                if (n.z > 0f) n = -n;
                float size = R(r, 0.5f, 1.5f) * Mathf.Clamp(half / 9f, 0.5f, 1.2f);
                ModelKit.MeshPart(transform, WorldMeshes.Dome(9, 2, 1f), at - n * 0.12f * size, new Vector3(size, 0.26f * size, size), Mats.Lit(c * (i % 3 == 0 ? 1.25f : 0.72f), 0.1f), Quaternion.FromToRotation(Vector3.up, n).eulerAngles, "Crater");
            }
            for (int i = 0; i < 9; i++) {                       // little moons of its own
                float a = R(r, 0.15f, 0.85f) * Mathf.PI, far = R(r, 1.15f, 1.5f);
                Vector3 at = new Vector3(mid + Mathf.Cos(a) * half * far, q.y - 2.6f - Mathf.Sin(a) * deep * far, R(r, -5f, 9f));
                Transform t = EmpressKit.Pivot("Little moon", transform, at);
                float s = R(r, 0.16f, 0.5f);
                if (i % 4 == 0) LoversKit.Part(t, LoversKit.Star5(), Vector3.zero, Vector3.one * s * 1.3f, LoversKit.StarStuff); else LoversKit.Part(t, MeshKit.Rock(s, i, 0.08f, 1), Vector3.zero, Vector3.one, Mats.Lit(stone[i % 4], 0.1f));
                CathedralKit.Plain(t.gameObject);
                small.Add((t, at, R(r, 0f, 6f)));
            }
        }
    }

    // The round underside: along the piece k 0..1, from its front edge (v = 0) down to the lowest line (v = 1).
    static Vector3 On(Piece q, float deep, float k, float v) {
        const float Mid = (IslandBuilder.Front + IslandBuilder.Back) * 0.5f;
        float hump = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(2f * k - 1f), 2.2f)));
        return new Vector3(Mathf.Lerp(q.x0, q.x1, k), q.y - 1.4f - deep * hump * Mathf.Sin(v * Mathf.PI * 0.5f), Mathf.Lerp(IslandBuilder.Front, Mid, 1f - Mathf.Cos(v * Mathf.PI * 0.5f)));
    }

    static Mesh Bowl(Piece q, float deep) {
        const int Around = 7;
        int n = Mathf.Max(6, Mathf.CeilToInt((q.x1 - q.x0) / 1.3f));
        MeshBuilder b = new MeshBuilder();
        System.Func<Vector3, Vector2> uv = v => new Vector2(v.x + v.z, v.y);
        float back = IslandBuilder.Front + IslandBuilder.Back;
        Vector3 P(int i, int j, bool far) {                     // j = 0: under the turf; 1..: the bowl
            float k = 0.5f - 0.5f * Mathf.Cos(i / (float)n * Mathf.PI);
            Vector3 v = On(q, deep, k, j == 0 ? 0f : (j - 1f) / (Around - 1f));
            if (j == 0) v.y = q.y - 0.03f;
            if (far) v.z = back - v.z;
            return v;
        }
        for (int i = 0; i < n; i++) for (int j = 0; j < Around; j++) {
            b.FacetQuad(P(i, j + 1, false), P(i, j, false), P(i + 1, j, false), P(i + 1, j + 1, false), uv);
            b.FacetQuad(P(i + 1, j + 1, true), P(i + 1, j, true), P(i, j, true), P(i, j + 1, true), uv);
        }
        b.FacetQuad(P(0, 1, true), P(0, 0, true), P(0, 0, false), P(0, 1, false), uv);
        b.FacetQuad(P(n, 1, false), P(n, 0, false), P(n, 0, true), P(n, 1, true), uv);
        return b.ToMesh("Half a planet");
    }

    protected override void Around() {
        CathedralKit.Quad(transform, "Space", new Vector3(0f, 60f, 900f), new Vector2(2700f, 1500f), sky = Own(LoversHouse.Heaven(2f, 1.8f)));
        CathedralKit.Quad(transform, "Galaxy", new Vector3(0f, -46f, 130f), Vector2.one * 620f, floor = Own(LoversHouse.Heaven(1f, 1f, true)), new Vector3(83f, 0f, 0f));
        moon = EmpressKit.Pivot("Old moon", transform, new Vector3(-66f, 74f, 330f));
        LoversKit.Aydede(moon, Vector3.zero, 27f, Mats.Emissive(new Color(0.9f, 0.92f, 1f), new Color(0.24f, 0.25f, 0.4f), 0.3f), true);
        CathedralKit.Plain(moon.gameObject);
        Material halo = Own(LoversHouse.Heaven(3f, 1f, true));
        halo.SetColor("_Color", new Color(0.4f, 0.36f, 0.75f, 0.5f));
        CathedralKit.Quad(moon, "Halo", new Vector3(0f, 0f, 9f), Vector2.one * 130f, halo);
        Color[] c = { new Color(0.86f, 0.5f, 0.42f), new Color(0.52f, 0.72f, 0.92f), new Color(0.93f, 0.78f, 0.52f), new Color(0.72f, 0.5f, 0.86f), new Color(0.45f, 0.78f, 0.7f), new Color(0.96f, 0.6f, 0.68f), new Color(0.4f, 0.48f, 0.88f) };
        for (int i = 0; i < 7; i++) {
            Transform t = EmpressKit.Pivot("Planet", transform, Vector3.zero, new Vector3(0f, 0f, 12f + 11f * i));
            float s = new[] { 9f, 4.5f, 14f, 6f, 3.4f, 7.5f, 5f }[i];
            LoversKit.Part(t, MeshKit.Rock(s, 3 + i, 0.045f, 2), Vector3.zero, Vector3.one, Mats.Emissive(c[i], c[i] * 0.05f, 0.2f));
            LoversKit.Part(t, WorldMeshes.Frustum(18, s * 0.97f, s * 1.01f, s * 0.2f), new Vector3(0f, s * 0.1f, 0f), Vector3.one, Mats.Lit(c[i] * 0.7f, 0.2f));
            if (i % 3 == 2) for (int k = 0; k < 2; k++) ModelKit.MeshPart(t, TwinsKit.Hoop(0.05f), Vector3.zero, new Vector3(1f, 1f, 0.2f) * s * (1.7f + 0.35f * k), Mats.Lit(k == 0 ? new Color(0.96f, 0.88f, 0.76f) : c[i] * 0.8f, 0.3f), new Vector3(90f, 0f, 0f));
            CathedralKit.Plain(t.gameObject);
            planets.Add((t, new Vector3(0f, -4f, 210f), 95f + 26f * i, (i % 2 == 0 ? 1f : -1f) * (2.4f - 0.2f * i), i * 137f, 12f + 15f * (i * 3 % 7)));
        }
        Update();
    }

    void Update() {
        if (floor == null) return;
        float t = Time.time, dt = Time.deltaTime, bar = Mathf.Repeat(t, LoversSong.Bar) / LoversSong.Bar;
        floor.SetVector("_Ring", new Vector4(0.04f + 0.8f * bar, 0.5f * (1f - bar), 0f, 0f));
        floor.SetFloat("_Beat", Kick * 0.6f);
        sky.SetFloat("_Beat", Kick);
        if (moon != null) moon.localRotation = Quaternion.Euler(0f, 0f, 4f * Mathf.Sin(t * 0.3f));
        foreach ((Transform p, Vector3 round, float far, float speed, float at, float high) in planets) {
            float a = (at + speed * t) * Mathf.Deg2Rad;
            p.localPosition = round + new Vector3(Mathf.Cos(a) * far * 1.25f, high, Mathf.Sin(a) * far * 0.62f);
            p.Rotate(0f, 8f * dt, 0f, Space.Self);
        }
        foreach ((Transform p, Vector3 at, float swing) in small) { p.localPosition = at + Vector3.up * 0.4f * Mathf.Sin(t * 0.6f + swing); p.Rotate(0f, 14f * dt, 0f); }
        next -= dt;
        if (next > 0f) return;
        next = Random.Range(0.05f, 0.14f);
        FxLayers.Star.Emit(new Vector3(Random.Range(-60f, 60f), Random.Range(-14f, 26f), Random.Range(6f, 40f)), Vector3.up * 0.4f, Random.Range(0.15f, 0.5f), 2.6f, Random.value < 0.5f ? LoversKit.SilverHdr * 0.4f : LoversKit.RoseHdr * 0.3f);
    }

    // It turns into a handful of stars on its way down.
    public override bool Swallow(Vector3 at, float size) {
        FxLayers.Glow.Emit(at, Vector3.down * 2f, 1.8f * size, 0.5f, new Color(0.7f, 0.66f, 1f, 0.8f));
        for (int i = 0; i < 6 + (int)(size * 5f); i++) FxLayers.Star.Emit(at + (Vector3)Random.insideUnitCircle * size * 0.5f, new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(-4f, 1f), 0f), Random.Range(0.15f, 0.4f), Random.Range(0.8f, 1.8f), i % 2 == 0 ? LoversKit.SilverHdr * 0.5f : LoversKit.RoseHdr * 0.4f);
        return true;
    }
}
