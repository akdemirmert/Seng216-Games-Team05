using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// What is behind the menu: the kingdoms as they are now, torn off their worlds and circling a black hole. Every arena is a
// broken island with its castle on it (RealmIsland), rubble drifts between them, and the hole burns behind it all
// (Realm/Hole). One camera glides from view to view as the pages change, and down onto an island when a battle starts.
public class Realm : MonoBehaviour {
    public static Realm Current { get; private set; }
    public static bool Falling { get; private set; }             // on the way into a battle: the menu takes no more keys

    static readonly Vector3 Hole = new Vector3(0f, 70f, 900f);
    const float Radius = 40f, Fov = 40f, Glide = 1.7f;           // metres, degrees, seconds

    struct View { public Vector3 at, look; public float fov, night; }

    public CanvasGroup menu;                                     // fades away on the fall
    readonly Dictionary<ArenaTheme, RealmIsland> islands = new Dictionary<ArenaTheme, RealmIsland>();
    readonly List<(Transform t, float speed)> belts = new List<(Transform, float)>();
    Camera cam;
    Material sky;
    Light sun, fill;
    View from, to, now;
    float gone = 1f, time, flare, fall = -1f;
    RealmIsland goal;
    System.Action arrived;

    public static Realm Create(Transform parent) {
        Realm r = new GameObject("Realm").AddComponent<Realm>();
        r.transform.SetParent(parent, false);
        r.Build();
        Current = r;
        Falling = false;
        r.Title();
        r.gone = 1f;
        r.now = r.from = r.to;
        return r;
    }

    void OnDestroy() {
        if (Current == this) { Current = null; Falling = false; }
        if (sky != null) Destroy(sky);
    }

    // ------------------------------------------------------------------ the views
    public void Title() { Go(new Vector3(47f, 2f, 6f), new Vector3(-196f, 45f, 900f), Fov, 0f); }                 // the hole on the right, a kingdom before it
    public void Close() { Go(new Vector3(70f, 118f, 560f), Hole + new Vector3(-60f, -20f, 0f), 44f, 0f); }            // right over the disk
    public void Aside() { Go(new Vector3(-330f, 58f, 560f), Hole + new Vector3(-190f, -10f, 0f), 42f, 0f); }          // out among the rubble
    public void Far() { Go(new Vector3(0f, 24f, -70f), Hole + new Vector3(0f, -30f, 0f), 46f, 0f); }

    // An island with the hole behind it, left of the middle.
    public void Island(ArenaTheme theme, bool night) {
        Vector3 c = islands[theme].transform.position, back = (Hole - c).normalized, side = Vector3.Cross(Vector3.up, back);
        Vector3 at = c - back * 62f + side * 17f + Vector3.up * 11f;
        Go(at, c + side * 13f + Vector3.up * 3f, Fov, night ? 1f : 0f);
    }

    void Go(Vector3 at, Vector3 look, float fov, float night) {
        if (Falling) return;
        View v = new View { at = at, look = look, fov = fov, night = night };
        if (v.at == to.at && v.night == to.night) return;
        from = now;
        to = v;
        gone = 0f;
    }

    // Down onto the island the battle is fought on; `then` when nothing but its walls fill the view.
    public void FallOnto(ArenaTheme theme, System.Action then) {
        if (Falling) return;
        Falling = true;
        goal = islands[theme];
        from = now;
        fall = 0f;
        arrived = then;
        SFX.Play(SoundId.Thunder, null, 0.35f, 0.5f);
        SFX.Play(SoundId.Launch, null, 0.6f, 0.45f);
    }

    // ------------------------------------------------------------------ building
    void Build() {
        cam = Camera.main;
        if (cam.TryGetComponent(out BattleCamera battle)) battle.enabled = false;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 2400f;

        sky = new Material(Resources.Load<Shader>("Realm/Hole"));
        GameObject quad = ModelKit.MeshPart(transform, SkyQuad(), Vector3.zero, Vector3.one, sky, default, "Sky");
        ModelKit.Shadows(quad, false, false);

        Place(ArenaTheme.Meadow, new Vector3(62f, -15f, 128f), FortressStyle.Keep, HeroClass.Soldier, 3);
        Place(ArenaTheme.Desert, new Vector3(-170f, 34f, 330f), FortressStyle.Ziggurat, HeroClass.Dali, 9);
        Place(ArenaTheme.Frost, new Vector3(205f, 74f, 390f), FortressStyle.Watchtower, HeroClass.Lich, 5);
        Place(ArenaTheme.Volcano, new Vector3(-270f, -42f, 500f), FortressStyle.Bastion, HeroClass.Vampire, 21);
        Place(ArenaTheme.Asgard, new Vector3(-46f, 112f, 470f), FortressStyle.Citadel, HeroClass.God, 2);

        System.Random rng = new System.Random(77);
        Belt(rng, 70, 330f, 520f, 26f, 7f, 0.55f);
        Belt(rng, 90, 560f, 820f, 34f, 5f, 0.36f);
        Belt(rng, 46, 700f, 900f, 60f, 9f, -0.22f);

        sun = RenderSettings.sun != null ? RenderSettings.sun : new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.None;
        RenderSettings.sun = sun;
        fill = new GameObject("Fill").AddComponent<Light>();
        fill.transform.SetParent(transform, false);
        fill.type = LightType.Directional;
        fill.shadows = LightShadows.None;
        fill.transform.rotation = Quaternion.Euler(26f, 34f, 0f);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.fog = false;
        Cubemap dark = new Cubemap(4, TextureFormat.RGBA32, false) { name = "Realm reflection" };
        for (int f = 0; f < 6; f++) { Color[] px = new Color[16]; for (int i = 0; i < 16; i++) px[i] = f == (int)CubemapFace.PositiveZ ? new Color(0.9f, 0.45f, 0.16f) : new Color(0.05f, 0.07f, 0.12f); dark.SetPixels(px, (CubemapFace)f); }
        dark.Apply();
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture = dark;
        RenderSettings.reflectionIntensity = 0.7f;
        Light();
        Post();
        Embers();
    }

    void Place(ArenaTheme theme, Vector3 at, FortressStyle style, HeroClass house, int seed) {
        RealmIsland i = RealmIsland.Create(transform, theme, style, house, seed);
        i.transform.position = at;
        Vector3 away = at - Hole;                                                   // its castle stands across the light
        i.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(away.x, away.z) * Mathf.Rad2Deg + 180f + 13f, 0f);
        islands[theme] = i;
    }

    // Rock and masonry going round the hole.
    void Belt(System.Random rng, int count, float r0, float r1, float spread, float largest, float speed) {
        float R(float a, float b) { return a + (b - a) * (float)rng.NextDouble(); }
        Transform t = EmpressKit.Pivot("Belt", transform, Hole, new Vector3(5f, 0f, -7f));
        List<CombineInstance> rock = new List<CombineInstance>(), wall = new List<CombineInstance>();
        for (int i = 0; i < count; i++) {
            float a = R(0f, 360f) * Mathf.Deg2Rad, r = R(r0, r1), s = largest * Mathf.Pow((float)rng.NextDouble(), 2.6f) + 0.7f;
            Vector3 at = new Vector3(Mathf.Cos(a) * r, R(-spread, spread) - 30f, Mathf.Sin(a) * r);
            Quaternion turn = Quaternion.Euler(R(0f, 360f), R(0f, 360f), R(0f, 360f));
            if (i % 4 == 0) wall.Add(new CombineInstance { mesh = MeshKit.Box(new Vector3(1.8f, 1f, 1f)), transform = Matrix4x4.TRS(at, turn, Vector3.one * Mathf.Min(s, 3.4f)) });
            else rock.Add(new CombineInstance { mesh = MeshKit.Rock(1f, i % 7, 0.3f, 1), transform = Matrix4x4.TRS(at, turn, new Vector3(s, s * R(0.5f, 0.9f), s * R(0.6f, 1f))) });
        }
        ModelKit.MeshPart(t, Join(rock), Vector3.zero, Vector3.one, Mats.Lit(new Color(0.2f, 0.19f, 0.22f), 0.15f));
        ModelKit.MeshPart(t, Join(wall), Vector3.zero, Vector3.one, BlockVisuals.Get(BlockMaterial.Stone, 1));
        belts.Add((t, speed));
    }

    public static Mesh Join(List<CombineInstance> parts) {
        Mesh m = new Mesh { name = "Joined", indexFormat = IndexFormat.UInt32 };
        m.CombineMeshes(parts.ToArray(), true, true);
        m.RecalculateBounds();
        return m;
    }

    static Mesh SkyQuad() {
        Mesh m = new Mesh { name = "Whole view" };
        m.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f), new Vector3(0.5f, -0.5f) };
        m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        m.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f);                    // never culled
        return m;
    }

    void Post() {
        Volume volume = null;
        foreach (Volume v in FindObjectsByType<Volume>()) if (v.isGlobal) volume = v;
        VolumeProfile source = GameAssets.I != null ? GameAssets.I.postProfile : null;
        if (volume == null || source == null) return;
        VolumeProfile p = Instantiate(source);                                      // the asset itself stays as it is
        for (int i = 0; i < p.components.Count; i++) p.components[i] = Instantiate(p.components[i]);
        volume.profile = p;
        if (p.TryGet(out Bloom bloom)) { bloom.intensity.Override(0.75f); bloom.threshold.Override(1.05f); bloom.scatter.Override(0.72f); bloom.tint.Override(new Color(1f, 0.93f, 0.86f)); }
        if (p.TryGet(out ColorAdjustments c)) { c.postExposure.Override(0.1f); c.contrast.Override(14f); c.saturation.Override(8f); c.colorFilter.Override(Color.white); }
        if (p.TryGet(out Vignette vignette)) vignette.intensity.Override(0.3f);
    }

    // Glowing dust that drifts past the camera, towards the hole.
    void Embers() {
        ParticleSystem ps = new GameObject("Embers").AddComponent<ParticleSystem>();
        ps.transform.SetParent(cam.transform, false);
        ps.transform.localPosition = new Vector3(0f, 0f, 26f);
        ps.Stop();
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = 9f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.16f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.2f, 0.9f), new Color(0.6f, 0.75f, 1f, 0.6f));
        main.maxParticles = 260;
        main.prewarm = true;
        main.useUnscaledTime = true;
        var emission = ps.emission;
        emission.rateOverTime = 24f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(60f, 34f, 40f);
        var move = ps.velocityOverLifetime;
        move.enabled = true;
        move.space = ParticleSystemSimulationSpace.World;
        move.x = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
        move.y = new ParticleSystem.MinMaxCurve(-0.2f, 0.5f);
        move.z = new ParticleSystem.MinMaxCurve(0.6f, 2f);
        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        fade.color = g;
        ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mats.ParticleAdditive();
        ps.Play();
    }

    // ------------------------------------------------------------------ every frame
    void Light() {
        float n = now.night;
        Vector3 d = (cam.transform.position - Hole).normalized;
        sun.transform.rotation = Quaternion.LookRotation(new Vector3(d.x - 0.35f, d.y - 0.55f, d.z).normalized);       // the disk shines on them from behind
        sun.color = Color.Lerp(new Color(1f, 0.68f, 0.4f), new Color(1f, 0.5f, 0.26f), n);
        sun.intensity = Mathf.Lerp(2.6f, 1.5f, n) * (1f + flare);
        fill.color = Color.Lerp(new Color(0.8f, 0.86f, 1f), new Color(0.5f, 0.6f, 0.95f), n);
        fill.intensity = Mathf.Lerp(0.95f, 0.62f, n);
        RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.2f, 0.25f, 0.38f), new Color(0.12f, 0.15f, 0.26f), n);
        RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.22f, 0.18f, 0.24f), new Color(0.13f, 0.12f, 0.2f), n);
        RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.2f, 0.11f, 0.08f), new Color(0.1f, 0.05f, 0.05f), n);
    }

    void LateUpdate() {
        TimeFX.Tick();                                                              // no BattleManager here to do it
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        time += dt;
        flare = Mathf.MoveTowards(flare, 0f, dt * 0.8f);
        foreach (var b in belts) b.t.Rotate(0f, b.speed * dt, 0f, Space.Self);

        if (fall >= 0f) Fall(dt);
        else {
            gone = Mathf.Min(1f, gone + dt / Glide);
            float k = gone * gone * gone * (gone * (gone * 6f - 15f) + 10f);
            now.at = Vector3.Lerp(from.at, to.at, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * Mathf.Min(26f, 0.06f * Vector3.Distance(from.at, to.at));
            now.look = Vector3.Lerp(from.look, to.look, k);
            now.fov = Mathf.Lerp(from.fov, to.fov, k) + 5f * Mathf.Sin(k * Mathf.PI);
            now.night = Mathf.Lerp(from.night, to.night, k);
        }
        Vector3 sway = new Vector3(Mathf.Sin(time * 0.21f) * 1.3f, Mathf.Sin(time * 0.17f + 1f) * 0.8f, Mathf.Sin(time * 0.13f) * 0.9f);
        cam.transform.position = now.at + sway;
        cam.transform.rotation = Quaternion.LookRotation(now.look - cam.transform.position) * Quaternion.Euler(0f, 0f, 1.2f * Mathf.Sin(time * 0.11f));
        cam.fieldOfView = now.fov;
        Light();
        foreach (RealmIsland i in islands.Values) i.Night(now.night);

        float tan = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        Quaternion lie = Quaternion.Inverse(Quaternion.Euler(9f, 0f, -13f));          // how the disk lies
        sky.SetVector("_Eye", lie * (cam.transform.position - Hole) / Radius);
        sky.SetVector("_Fwd", lie * cam.transform.forward);
        sky.SetVector("_Rgt", lie * cam.transform.right * tan * cam.aspect);
        sky.SetVector("_Upw", lie * cam.transform.up * tan);
        sky.SetFloat("_Flare", flare);
    }

    void Fall(float dt) {
        const float Long = 1.15f;
        fall += dt;
        float k = Mathf.Clamp01(fall / Long), e = Mathf.Pow(k, 2.4f);
        Vector3 c = goal.transform.position + Vector3.up * 7f, side = (from.at - c).normalized;
        now.at = Vector3.Lerp(from.at, c + side * 13f + Vector3.up * 2f, e);
        now.look = Vector3.Lerp(from.look, c, Mathf.SmoothStep(0f, 1f, k * 1.6f));
        now.fov = from.fov + 26f * e;
        if (menu != null) { menu.alpha = 1f - Mathf.Clamp01(k * 3f); menu.blocksRaycasts = false; }
        if (k < 0.7f || arrived == null) return;
        System.Action a = arrived;
        arrived = null;
        a();
    }

    public void Flare(float power) { flare = Mathf.Max(flare, power); }
}
