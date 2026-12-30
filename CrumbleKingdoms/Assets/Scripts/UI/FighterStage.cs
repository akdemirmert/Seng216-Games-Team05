using UnityEngine;
using UnityEngine.Rendering.Universal;

// The stage of the select screen: two stone pedestals in front of a ruined castle, filmed by a camera of its own (the
// space behind the rest of the menu goes dark meanwhile). Each side takes the colour of the fighter on it; while nobody
// stands there it stays grey.
public class FighterStage : MonoBehaviour {
    static readonly Vector3 Place = new Vector3(0f, -2000f, 0f);      // far below the planets
    const float Fov = 30f, Distance = 6.4f, EyeY = 0.946f, Tilt = 3.2f, FighterNdc = 0.555f;

    class Spot {
        public Transform root;
        public Light rim;
        public Material ring;
        public Fighter fighter;
        public Color color = Color.gray;
        public float lit, hit, dread;
    }

    readonly Spot[] spots = { new Spot(), new Spot() };
    Camera cam, spaceCam;
    Light key, spaceSun;
    Color spaceAmbient;
    Material backdrop, floor;
    bool solo;
    float split, splitTarget, shake, punch;

    public static FighterStage Create(Transform parent) {
        FighterStage s = new GameObject("Fighter Stage").AddComponent<FighterStage>();
        s.transform.SetParent(parent, false);
        s.transform.position = Place;
        s.Build();
        s.gameObject.SetActive(false);
        return s;
    }

    public Fighter this[int side] => spots[side].fighter;

    // ------------------------------------------------------------------ in and out
    public void Show(bool solo) {
        this.solo = solo;
        split = splitTarget = 0f;
        spots[1].root.gameObject.SetActive(!solo);
        if (gameObject.activeSelf) return;
        spaceCam = Camera.main;
        spaceSun = RenderSettings.sun;
        spaceAmbient = RenderSettings.ambientLight;
        if (spaceCam != null) {
            UniversalAdditionalCameraData from = spaceCam.GetUniversalAdditionalCameraData(), to = cam.GetUniversalAdditionalCameraData();
            to.renderPostProcessing = from.renderPostProcessing;
            to.antialiasing = from.antialiasing;
            to.antialiasingQuality = from.antialiasingQuality;
            to.volumeLayerMask = from.volumeLayerMask;
            spaceCam.enabled = false;
        }
        if (spaceSun != null) spaceSun.enabled = false;
        RenderSettings.sun = key;
        RenderSettings.ambientLight = new Color(0.2f, 0.2f, 0.25f);
        gameObject.SetActive(true);
        LateUpdate();
    }

    public void Hide() {
        if (!gameObject.activeSelf) return;
        for (int i = 0; i < 2; i++) Set(i, null);
        gameObject.SetActive(false);
        if (spaceCam != null) spaceCam.enabled = true;
        if (spaceSun != null) spaceSun.enabled = true;
        RenderSettings.sun = spaceSun;
        RenderSettings.ambientLight = spaceAmbient;
    }

    // ------------------------------------------------------------------ the fighters
    public void Set(int side, HeroClass? hero) {
        Spot s = spots[side];
        if (s.fighter != null) {
            if (hero.HasValue && s.fighter.Hero == hero.Value) return;
            s.fighter.gameObject.SetActive(false);
            Destroy(s.fighter.gameObject);
            s.fighter = null;
        }
        s.dread = 0f;
        if (!hero.HasValue) return;
        s.color = ClassDefs.Get(hero.Value).color;
        s.hit = Mathf.Max(s.hit, 0.35f);
        s.fighter = Fighter.Create(this, s.root, hero.Value, LevelDefs.TeamColors[side], side == 0 ? 1 : -1);
        s.fighter.Enter();
        shake = Mathf.Max(shake, 0.25f);
    }

    public void Choose(int side) {
        spots[side].hit = 1.3f;
        shake = 1f;
        punch = 1f;
        spots[side].fighter.Choose();
    }

    // The crack between the two sides opens once the first fighter is chosen.
    public void Part(bool on) { splitTarget = on ? 1f : 0f; }

    // 0..1: the Empress's side turns black and red.
    public void Dread(int side, float amount) { spots[side].dread = amount; }

    public void Shake(float amount) { shake = Mathf.Max(shake, amount); }

    void LateUpdate() {
        float dt = Time.unscaledDeltaTime, t = Time.unscaledTime;
        float half = Distance * Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad) * cam.aspect;
        shake = Mathf.MoveTowards(shake, 0f, dt * 2.6f);
        punch = Mathf.MoveTowards(punch, 0f, dt * 2.2f);
        split = Mathf.MoveTowards(split, solo ? 0f : splitTarget, dt * 3f);
        for (int i = 0; i < 2; i++) {
            Spot s = spots[i];
            s.root.localPosition = new Vector3((i == 0 ? -1f : 1f) * FighterNdc * half, 0f, 0f);
            s.lit = Mathf.MoveTowards(s.lit, s.fighter != null ? 1f : 0f, dt * 4f);
            s.hit = Mathf.MoveTowards(s.hit, 0f, dt * 2.4f);
            Color c = Color.Lerp(Color.Lerp(new Color(0.3f, 0.34f, 0.44f), s.color, s.lit), new Color(0.9f, 0.02f, 0.05f), s.dread);
            s.rim.color = c;
            s.rim.intensity = 2.2f + 5.5f * s.lit + 10f * s.hit;
            s.ring.SetColor("_EmissionColor", c * (0.4f + (1.6f + 0.35f * Mathf.Sin(t * 2.4f)) * s.lit + 4f * s.hit));
        }
        key.intensity = Mathf.Lerp(1.55f, 0.12f, Mathf.Max(spots[0].dread, spots[1].dread) * (solo ? 1f : 0.75f));

        Vector3 jolt = new Vector3(Mathf.PerlinNoise(t * 31f, 0f) - 0.5f, Mathf.PerlinNoise(0f, t * 37f) - 0.5f, 0f) * (0.16f * shake * shake);
        Vector3 drift = new Vector3(Mathf.Sin(t * 0.31f) * 0.035f, Mathf.Sin(t * 0.43f) * 0.02f, 0f);
        cam.transform.localPosition = new Vector3(0f, EyeY, -Distance) + jolt + drift;
        cam.transform.localRotation = Quaternion.Euler(Tilt, 0f, 0f);
        cam.fieldOfView = Fov - 1.6f * punch * punch;

        Paint(backdrop);
        Paint(floor);
        backdrop.SetFloat("_Aspect", cam.aspect);
        floor.SetFloat("_Spot", FighterNdc * half);
    }

    // The backdrop and the floor know both sides: colour, light, flash, dread.
    void Paint(Material m) {
        m.SetColor("_ColA", spots[0].color);
        m.SetColor("_ColB", spots[1].color);
        m.SetFloat("_LitA", spots[0].lit);
        m.SetFloat("_LitB", spots[1].lit);
        m.SetFloat("_HitA", spots[0].hit);
        m.SetFloat("_HitB", spots[1].hit);
        m.SetVector("_Dread", new Vector4(spots[0].dread, spots[1].dread, 0f, 0f));
        m.SetFloat("_Split", split);
    }

    // ------------------------------------------------------------------ building it
    void Build() {
        cam = new GameObject("Stage Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        cam.transform.SetParent(transform, false);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.nearClipPlane = 0.2f;
        cam.farClipPlane = 60f;
        cam.cullingMask = ~((1 << Layers.IconStage) | (1 << 5));     // the menu itself is an overlay

        // The backdrop fills the view (and a little more) ten metres behind the fighters.
        backdrop = new Material(Resources.Load<Shader>("Select/Backdrop"));
        const float back = 10f;
        float h = 2f * (Distance + back) * Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad) * 1.08f;
        GameObject wall = ModelKit.Part(cam.transform, PrimitiveType.Quad, new Vector3(0f, 0f, Distance + back), new Vector3(h * 2.4f, h, 1f), backdrop);
        wall.AddComponent<BackdropFit>().Init(cam, h);
        ModelKit.Shadows(wall, false, false);

        key = new GameObject("Key").AddComponent<Light>();
        key.transform.SetParent(transform, false);
        key.transform.rotation = Quaternion.Euler(38f, 8f, 0f);
        key.type = LightType.Directional;
        key.color = new Color(1f, 0.95f, 0.88f);
        key.shadows = LightShadows.Soft;
        key.shadowStrength = 0.75f;
        key.cullingMask = ~(1 << Layers.IconStage);

        floor = new Material(Resources.Load<Shader>("Select/Floor"));
        GameObject ground = ModelKit.Part(transform, PrimitiveType.Quad, new Vector3(0f, -0.2f, 3.4f), new Vector3(30f, 13f, 1f), floor, new Vector3(90f, 0f, 0f));
        ModelKit.Shadows(ground, false, false);
        for (int i = 0; i < 2; i++) Pedestal(spots[i], i);

        for (int i = 0; i < 3; i++) {       // embers drifting up through the whole picture
            Transform at = ModelKit.Root("Embers", transform).transform;
            at.localPosition = new Vector3((i - 1) * 2.6f, -0.2f, 0.8f);
            Embers(at, i == 1 ? new Color(1f, 0.75f, 0.4f) : new Color(1f, 0.5f, 0.2f));
        }
        Fog();
    }

    void Pedestal(Spot s, int side) {
        s.root = ModelKit.Root("Spot " + side, transform).transform;
        Material stone = Mats.LitTex(TexKit.Block(BlockMaterial.Stone, side), new Color(0.42f, 0.43f, 0.5f), 0.3f);
        Material dark = Mats.Lit(new Color(0.12f, 0.12f, 0.15f), 0.4f);
        s.ring = new Material(Mats.Emissive(new Color(0.1f, 0.1f, 0.12f), Color.white));
        Transform r = ModelKit.Root("Pedestal", s.root).transform;
        ModelKit.MeshPart(r, WorldMeshes.Frustum(12, 0.86f, 0.82f, 0.1f), new Vector3(0f, -0.2f, 0f), Vector3.one, dark);
        ModelKit.MeshPart(r, WorldMeshes.Frustum(48, 0.79f, 0.79f, 0.03f), new Vector3(0f, -0.105f, 0f), Vector3.one, s.ring);
        ModelKit.MeshPart(r, WorldMeshes.Frustum(12, 0.77f, 0.73f, 0.08f), new Vector3(0f, -0.08f, 0f), Vector3.one, stone);
        s.rim = new GameObject("Rim").AddComponent<Light>();
        s.rim.transform.SetParent(s.root, false);
        s.rim.transform.localPosition = new Vector3((side == 0 ? -1f : 1f) * 0.75f, 1.5f, 1.05f);
        s.rim.type = LightType.Point;
        s.rim.range = 5f;
        s.rim.shadows = LightShadows.None;
        s.rim.cullingMask = ~(1 << Layers.IconStage);
    }

    // Thin mist crawling over the floor.
    void Fog() {
        Transform at = ModelKit.Root("Mist", transform).transform;
        at.localPosition = new Vector3(0f, 0f, 1.6f);
        ParticleSystem ps = at.gameObject.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = ps.main;
        main.duration = 10f;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 11f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(1.6f, 3f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new Color(0.55f, 0.6f, 0.75f, 0.06f);
        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 5f;
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(10f, 0.3f, 3.4f);
        ParticleSystem.VelocityOverLifetimeModule v = ps.velocityOverLifetime;
        v.enabled = true;
        v.x = new ParticleSystem.MinMaxCurve(0.08f, 0.26f);
        v.y = new ParticleSystem.MinMaxCurve(0f, 0.03f);
        v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        ParticleSystem.ColorOverLifetimeModule fade = ps.colorOverLifetime;
        fade.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
        fade.color = new ParticleSystem.MinMaxGradient(g);
        at.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mats.ParticleAlpha(TexKit.Smoke);
        ps.Play();
    }

    static void Embers(Transform at, Color color) {
        ParticleSystem ps = at.gameObject.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = ps.main;
        main.duration = 6f;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 6f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.034f);
        main.startColor = color;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 9f;
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(3f, 0.2f, 2.6f);
        ParticleSystem.VelocityOverLifetimeModule v = ps.velocityOverLifetime;
        v.enabled = true;
        v.space = ParticleSystemSimulationSpace.World;
        v.x = new ParticleSystem.MinMaxCurve(-0.12f, 0.2f);
        v.y = new ParticleSystem.MinMaxCurve(0.25f, 0.8f);
        v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        ParticleSystem.NoiseModule noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.25f;
        at.GetComponent<ParticleSystemRenderer>().sharedMaterial = FxAssets.Additive(TexKit.SoftCircle, 2.4f);
        ps.Play();
    }
}

// Keeps the backdrop exactly as wide as the view, whatever the window's shape.
public class BackdropFit : MonoBehaviour {
    Camera cam;
    float height;
    public void Init(Camera c, float h) { cam = c; height = h; }
    void LateUpdate() { transform.localScale = new Vector3(height * cam.aspect, height, 1f); }
}
