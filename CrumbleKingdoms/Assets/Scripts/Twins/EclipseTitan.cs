using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Whom the Twins dream when the moon lies over the sun: a woman as tall as a castle in black and gold, six wings on her back, the black sun in its gloriole behind her head. She hangs over the sea behind their
// island, takes the aim and throws (Commander.titan); the two of them sleep in the fortress, and that is where she can be hurt.
public class EclipseTitan : Titan {
    public const float Size = 7.2f, High = 8.4f, Behind = 14f, HaloRadius = 4.3f;
    const float Back = 12f;

    public Fortress f;
    public TwinFigure her;
    public EclipseWings wings;
    public Transform sky;                    // the black sun and its light, wherever it is just now
    public float show = 1f, corona = 1f;     // how much of her, and of it, is there
    public Vector3? place, sunAt;            // a scene puts her, and it, somewhere else
    public float sunRadius = HaloRadius;
    Material disc, ring, glow;
    Transform halo, glory, light1, light2;
    Material palm;
    float x0, t, aimed = -999f, aimAngle, bright;
    bool leaving;
    Totality dark;

    public static EclipseTitan Create(Fortress f) {
        EclipseTitan e = new GameObject("Eclipse").AddComponent<EclipseTitan>();
        e.f = f;
        e.x0 = e.PlaceX;
        e.her = TwinFigure.Create(e.transform, TwinFigure.Who.Eclipse, Vector3.zero, 1f, f.TeamColor);
        e.her.near.speed = e.her.far.speed = 6f;
        e.wings = EclipseWings.Create(e.her.transform, false);
        ModelKit.SetLayer(e.gameObject, Layers.Effect);
        e.sky = new GameObject("Black sun").transform;
        e.halo = TwinsKit.Disc(e.sky, "Corona", new Vector3(0f, 0f, 0.01f), 1f / 0.15f, e.ring = TwinsKit.Sky("SkyCorona", Color.white, true, 1f));
        TwinsKit.Disc(e.sky, "Glow", new Vector3(0f, 0f, 0.02f), 9f, e.glow = new Material(FxAssets.Additive(FxAssets.Glow, 1f)));
        TwinsKit.Disc(e.sky, "Disc", Vector3.zero, 2.04f / 0.96f, e.disc = TwinsKit.Sky("SkyMoon", new Color(0.012f, 0.009f, 0.022f, 1f)));
        e.disc.renderQueue = e.ring.renderQueue + 1;
        e.glory = Gloriole(e.sky);
        ModelKit.SetLayer(e.sky.gameObject, Layers.Effect);
        e.palm = new Material(FxAssets.Additive(FxAssets.Glow, 1f));
        e.light1 = TwinsKit.Disc(e.transform, "Light in her hand", Vector3.zero, 0.5f, e.palm);
        e.light2 = TwinsKit.Disc(e.transform, "Core", Vector3.zero, 0.16f, e.palm);
        e.dark = Totality.Open();
        f.commander.titan = e;
        TwinsBody b = f.commander.rig != null ? f.commander.rig.GetComponent<TwinsBody>() : null;
        if (b != null) b.asleep = true;
        e.Pose(0f, true);
        return e;
    }

    // Two hoops round the black sun, the moon from new to full between them, rays all round.
    static Transform Gloriole(Transform sky) {
        Transform g = EmpressKit.Pivot("Gloriole", sky, new Vector3(0f, 0f, 0.06f));
        Material gold = TwinsKit.GoldMetal, silver = TwinsKit.SilverLight;
        ModelKit.MeshPart(g, TwinsKit.Hoop(0.011f), Vector3.zero, Vector3.one * 1.3f, gold);
        ModelKit.MeshPart(g, TwinsKit.Hoop(0.007f), Vector3.zero, Vector3.one * 1.52f, gold);
        for (int i = 0; i < 48; i++) {
            Quaternion q = Quaternion.Euler(0f, 0f, i * 7.5f);
            ModelKit.MeshPart(g, MeshKit.Cone(4, i % 4 == 0 ? 0.03f : 0.014f, i % 4 == 0 ? 0.5f : i % 2 == 0 ? 0.24f : 0.13f), q * new Vector3(0f, 1.52f, 0f), Vector3.one, gold, new Vector3(0f, 0f, i * 7.5f));
        }
        for (int i = 0; i < 12; i++) {
            float full = 1f - Mathf.Abs(i - 6f) / 6f;
            Transform at = EmpressKit.Pivot("Phase", g, Quaternion.Euler(0f, 0f, i * 30f) * new Vector3(0f, 1.41f, 0f), new Vector3(0f, 0f, i * 30f + (i < 6 ? 0f : 180f)));
            if (full > 0.9f) ModelKit.MeshPart(at, WorldMeshes.Disc(18, 0.06f), Vector3.zero, Vector3.one, silver);
            else ModelKit.MeshPart(at, TwinsKit.Sickle(), Vector3.zero, new Vector3(0.062f, 0.062f, 0.05f), full < 0.1f ? gold : silver);
        }
        ModelKit.Shadows(g.gameObject, false, false);
        return g;
    }

    // ------------------------------------------------------------------ where she is
    float PlaceX => f.transform.position.x - f.Facing * Back;
    public Vector3 Home => new Vector3(x0, World.WaterY + High, Behind);
    public Vector3 Head => her.head.position + Vector3.up * 0.19f * Size;
    public override Vector3 LaunchPoint => new Vector3(PlaceX + f.Facing * 4.5f, World.WaterY + High + 9.4f, 0f);
    public override Bounds Seen => new Bounds(new Vector3(PlaceX, World.WaterY + 10.5f, 0f), new Vector3(15f, 23f, 1f));
    public Vector3 Local(Vector3 w) { return her.transform.InverseTransformPoint(w); }
    public Vector3 Palm => her.Palm(her.near);
    public Totality Dark => dark;

    public override void Aim(float angle) { aimed = Time.time; aimAngle = angle; }
    public override void Rest() { aimed = -999f; }
    public override void Begin() { busy = true; wings.Beat(); }
    public override void Free() { busy = false; her.near.speed = her.far.speed = 6f; her.lean = her.nod = her.look = her.tilt = 0f; her.yaw = -15f; bright = 0f; }
    public void Glow(float k) { bright = k; }

    // Both hands a little open, as if she held the light up.
    public void Calm() { float s = 0.012f * Mathf.Sin(t * 1.1f); her.near.goal = new Vector3(0.31f, 0.97f + s, -0.17f); her.far.goal = new Vector3(-0.31f, 0.95f - s, -0.17f); }

    void LateUpdate() {
        if (f == null) { Destroy(gameObject); return; }
        t += Time.deltaTime;
        if (!busy && !leaving) {
            if (!f.CommanderAlive || f.defeated) StartCoroutine(Leave());
            else if (Mathf.Abs(PlaceX - x0) > 2f) StartCoroutine(Move());
        }
        Pose(Time.deltaTime, false);
    }

    void Pose(float dt, bool now) {
        transform.localScale = new Vector3(f.Facing * Size, Size, Size);
        transform.position = (place ?? Home) + new Vector3(0f, 0.32f * Mathf.Sin(t * 0.8f), 0f);
        bool aiming = Time.time < aimed + 0.25f && !busy;
        if (!busy) {
            Calm();
            her.near.speed = aiming ? 9f : 6f;
            if (aiming) her.near.goal = her.Reach(her.near, Mathf.Clamp(aimAngle, -30f, 60f) + 90f, 0.94f, 0.3f);
            her.yaw = aiming ? -26f : -15f;
            bright = Mathf.MoveTowards(bright, aiming ? 1f : 0f, dt * 4f);
        }
        if (now) her.Pose(0f, true);
        her.paint.SetFloat("_Show", show);
        float pulse = 1f + 0.12f * Mathf.Sin(t * 9f);
        light1.position = light2.position = Palm + Vector3.back * 0.6f;
        light1.gameObject.SetActive(bright > 0.01f);
        light2.gameObject.SetActive(bright > 0.01f);
        light1.localScale = Vector3.one * 0.62f * bright * pulse;
        light2.localScale = Vector3.one * 0.2f * bright * pulse;
        palm.SetColor("_BaseColor", new Color(1f, 0.62f, 0.24f) * 1.5f);
        sky.position = sunAt ?? Head + new Vector3(0f, 0f, 2.6f);
        sky.localScale = Vector3.one * sunRadius;
        halo.localRotation = Quaternion.Euler(0f, 0f, -8f * f.Facing);
        wings.show = show;
        if (now) wings.spread = 1f;
        wings.Pose(dt, sky.position, sunRadius * Mathf.Clamp01(corona));
        glory.localScale = Vector3.one * Mathf.Max(0.001f, Mathf.SmoothStep(0f, 1f, wings.Now) * show);
        glory.localRotation = Quaternion.Euler(0f, 0f, 4f * t);
        ring.SetColor("_Color", new Color(1.5f, 1.35f, 1.15f, Mathf.Clamp01(corona)) * (1f + 0.07f * Mathf.Sin(t * 1.7f)));
        glow.SetColor("_BaseColor", new Color(0.55f, 0.27f, 0.08f) * 0.55f * corona);
        disc.SetColor("_Color", new Color(0.012f, 0.009f, 0.022f, Mathf.Clamp01(corona * 1.5f)));
        if (show > 0.9f && Random.value < dt * 5f) FxLayers.Ember.Emit(transform.position + new Vector3(Random.Range(-3f, 3f), Random.Range(-6.5f, 1f), -2f), new Vector3(0f, Random.Range(0.4f, 1.4f), 0f), Random.Range(0.12f, 0.3f), 2f, TwinsKit.GoldHdr * 0.4f);
    }

    // They have fallen, and with them the dream.
    IEnumerator Leave() {
        leaving = true;
        dark.Close();
        dark = null;
        her.shut = true;
        her.nod = 16f;
        for (float k = 0f; k < 1f; ) { k = Mathf.Min(1f, k + Time.deltaTime / 1.9f); show = 1f - Mathf.SmoothStep(0f, 1f, k); corona = 1f - Mathf.Clamp01(k * 1.4f - 0.4f); Embers(3); yield return null; }
        gameObject.SetActive(false);
        sky.gameObject.SetActive(false);
    }

    public void Embers(int n) { for (int i = 0; i < n; i++) FxLayers.Ember.Emit(transform.position + new Vector3(Random.Range(-2.6f, 2.6f), Random.Range(-7f, 11f), -2f), new Vector3(Random.Range(-1f, 1f), Random.Range(1f, 4f), 0f), Random.Range(0.12f, 0.4f), 1.4f, TwinsKit.GoldHdr * 0.6f); }

    // Their island is another one now (the Empress's Exile): she goes over there.
    IEnumerator Move() {
        leaving = true;
        Vector3 from = Home, to = new Vector3(PlaceX, from.y, from.z);
        for (float k = 0f; k < 1f; ) { k = Mathf.Min(1f, k + Time.deltaTime / 1.8f); place = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, k)) + new Vector3(0f, 5f, 6f) * Mathf.Sin(k * Mathf.PI); yield return null; }
        x0 = PlaceX;
        place = null;
        leaving = false;
    }

    void OnDestroy() {
        if (dark != null) dark.Close();
        if (sky != null) Destroy(sky.gameObject);
        foreach (Material m in new[] { disc, ring, glow, palm }) Destroy(m);
        if (f == null || f.commander == null || f.commander.titan != this) return;
        f.commander.titan = null;
        TwinsBody b = f.commander.rig != null ? f.commander.rig.GetComponent<TwinsBody>() : null;
        if (b != null) b.asleep = false;
    }
}

// Daylight during a total eclipse: a violet sky with stars in the middle of the day and a sunset all round the horizon. One for the whole arena, however many want it.
public class Totality : MonoBehaviour {
    static Totality one;
    int users;
    public float wanted = 1f, speed = 0.6f, k;
    Light sun;
    float power;
    Color color, sky, equator, ground, fog;
    readonly List<(Material m, Color day, Color dark)> skies = new List<(Material, Color, Color)>();
    readonly List<Renderer> bodies = new List<Renderer>();

    public static Totality Open() {
        if (one == null) { one = new GameObject("[Totality]").AddComponent<Totality>(); one.Remember(); }
        one.users++;
        one.wanted = 1f;
        return one;
    }

    public void Close() { if (--users <= 0) wanted = 0f; }

    void Remember() {
        sun = RenderSettings.sun;
        if (sun != null) { power = sun.intensity; color = sun.color; }
        sky = RenderSettings.ambientSkyColor; equator = RenderSettings.ambientEquatorColor; ground = RenderSettings.ambientGroundColor; fog = RenderSettings.fogColor;
        GameObject arena = GameObject.Find("Arena");
        if (arena == null) return;
        foreach (Transform x in arena.GetComponentsInChildren<Transform>(true)) {
            Renderer r = x.GetComponent<Renderer>();
            if (r == null) continue;
            Color? dark = x.name == "Horizon haze" ? new Color(0.95f, 0.42f, 0.16f) : null;
            if (dark == null) {
                Color? dim = x.name == "Sky gradient" ? new Color(0.13f, 0.1f, 0.24f) : x.name == "Cloud" ? new Color(0.3f, 0.22f, 0.36f) : x.name == "Near hills" || x.name == "Mountains" || x.name == "Far mountains" ? new Color(0.3f, 0.25f, 0.42f)
                           : r.sharedMaterial != null && r.sharedMaterial.name.StartsWith("Sea ") ? new Color(0.45f, 0.4f, 0.62f) : (Color?)null;
                if (dim != null && r.sharedMaterial.HasProperty("_BaseColor")) dark = r.sharedMaterial.GetColor("_BaseColor") * dim.Value;
            }
            if (dark != null) { Material m = r.material; Color day = m.GetColor("_BaseColor"), d = dark.Value; d.a = day.a; skies.Add((m, day, d)); }
            else if (r.enabled && (x.name.StartsWith("Sun") || x.name.StartsWith("Moon"))) bodies.Add(r);       // the painted one goes: there is only one sun
        }
    }

    public void HideBodies() { foreach (Renderer r in bodies) if (r != null) r.enabled = false; }

    void Update() {
        k = Mathf.MoveTowards(k, wanted, Time.deltaTime * speed);
        if (k > 0.3f) HideBodies();
        if (k <= 0f && wanted <= 0f) { Destroy(gameObject); return; }
        Color c = new Color(0.66f, 0.6f, 0.95f);
        if (sun != null) { sun.intensity = Mathf.Lerp(power, power * 0.72f, k); sun.color = Color.Lerp(color, new Color(0.86f, 0.78f, 1f), k * 0.8f); }
        RenderSettings.ambientSkyColor = Color.Lerp(sky, sky * c * 0.8f, k);
        RenderSettings.ambientEquatorColor = Color.Lerp(equator, equator * new Color(1f, 0.72f, 0.62f) * 0.85f, k);
        RenderSettings.ambientGroundColor = Color.Lerp(ground, ground * new Color(1f, 0.7f, 0.55f) * 0.8f, k);
        RenderSettings.fogColor = Color.Lerp(fog, new Color(0.34f, 0.16f, 0.13f), k);
        foreach ((Material m, Color day, Color dark) in skies) m.SetColor("_BaseColor", Color.Lerp(day, dark, k));
        if (k > 0.5f && Camera.main != null && Random.value < Time.deltaTime * 14f) {
            Ray r = Camera.main.ViewportPointToRay(new Vector3(Random.value, Random.Range(0.45f, 1f), 0f));
            FxLayers.Star.Emit(r.GetPoint(160f), Vector3.zero, Random.Range(0.8f, 2.2f), Random.Range(1.5f, 3.5f), new Color(0.8f, 0.85f, 1f) * k);
        }
    }

    void OnDestroy() {
        if (one == this) one = null;
        if (sun != null) { sun.intensity = power; sun.color = color; }
        foreach ((Material m, Color day, Color _) in skies) if (m != null) m.SetColor("_BaseColor", day);
        foreach (Renderer r in bodies) if (r != null) r.enabled = true;
        RenderSettings.ambientSkyColor = sky; RenderSettings.ambientEquatorColor = equator; RenderSettings.ambientGroundColor = ground; RenderSettings.fogColor = fog;
    }
}
