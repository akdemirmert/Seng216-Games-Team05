using System.Collections.Generic;
using UnityEngine;

// What Deimos leaves of the world. The two pieces of ground with the fortresses hang in space, molten where they were torn off; behind them the planet
// they come from is still flying apart round its open core, and its rocks come past.
public class ShatteredWorld : Battleground {
    const float Radius = 58f, Thick = 3f;
    static readonly Vector3 Planet = new Vector3(3f, 30f, 290f);

    class Rock { public Transform t; public Vector3 at, v, spin; public float size, age; public bool burning; }

    readonly List<Rock> flying = new List<Rock>();
    readonly List<(Transform t, Vector3 at, float swing)> pebbles = new List<(Transform, Vector3, float)>();
    readonly List<(Transform t, Vector3 dir, float far, Vector3 spin)> shards = new List<(Transform, Vector3, float, Vector3)>();
    BrokenWorld world;
    Transform ring;
    Material stone, core;
    float fuse;

    public override string Fate => "Lost among the stars";
    public override SoundId Swallowed => SoundId.FireIgnite;

    protected override ArenaPalette Light() {
        ArenaPalette p = ArenaPalette.For(ArenaBuilder.Theme, ArenaBuilder.IsNight);      // it is still the same ground
        p.zenith = new Color(0.02f, 0.05f, 0.06f); p.horizon = new Color(0.015f, 0.02f, 0.03f); p.belowHorizon = new Color(0.16f, 0.06f, 0.02f); p.haze = Color.black;
        p.fogDensity = 0f;
        p.light = new Color(0.9f, 0.97f, 1f); p.lightIntensity = 1.35f; p.lightEuler = new Vector3(41f, 48f, 0f); p.shadowStrength = 0.85f;
        p.ambientSky = new Color(0.3f, 0.36f, 0.42f); p.ambientEquator = new Color(0.34f, 0.3f, 0.3f); p.ambientGround = new Color(0.72f, 0.32f, 0.12f); p.reflections = 0.35f;
        p.bloom = 0.9f; p.bloomThreshold = 1f; p.bloomTint = Color.white; p.colorFilter = Color.white; p.exposure = 0.05f; p.contrast = 14f; p.saturation = 8f; p.temperature = 0f; p.vignette = 0.28f;
        return p;
    }

    Material Torn(Color tint, float cool, float deep, bool local, float grain, float heat = 1f) {
        Material m = Own(new Material(Resources.Load<Shader>("Deimos/Torn")) { name = "Torn rock" });
        m.SetColor("_Tint", tint);
        m.SetFloat("_Cool", cool);
        m.SetFloat("_Deep", deep);
        m.SetFloat("_Heat", heat);
        m.SetFloat("_Local", local ? 1f : 0f);
        m.SetFloat("_Grain", grain);
        return m;
    }

    protected override void Ground(ArenaPalette p) {
        Color tint = Color.Lerp(p.rock, new Color(0.3f, 0.29f, 0.29f), 0.45f);
        Tops(p, Thick, top => Torn(tint, -99f, 1f, false, 1f));
        List<float> xs = new List<float>();
        foreach (Fortress f in BattleManager.I.fortresses) xs.Add(f.transform.position.x);
        for (int i = 0; i < islands.Count; i++) PropKit.Scatter(transform, p, islands[i], xs, new System.Random(i + 3));
        stone = Torn(tint, 9999f, 1f, true, 1f);
        System.Random r = new System.Random(4);
        foreach (Piece q in pieces) {
            float deep = Mathf.Min(13f, (q.x1 - q.x0) * 0.46f);
            CathedralKit.Plain(ModelKit.MeshPart(transform, Torn(q, deep, q.first * 5 + 2), Vector3.zero, Vector3.one, Torn(tint, q.y - 2.4f, deep * 0.95f, false, 1f), default, "Torn ground"));
            for (int i = 0; i < 16; i++) {                    // what broke off with it still hangs round it
                float x = R(r, q.x0 - 3f, q.x1 + 3f), size = R(r, 0.18f, 0.8f), z = R(r, -4f, 10f);
                Vector3 at = new Vector3(x, q.y - R(r, 5f, 9f) - deep * Mathf.Sin(Mathf.PI * Mathf.InverseLerp(q.x0 - 3f, q.x1 + 3f, x)) * 0.8f, z);
                Transform t = ModelKit.MeshPart(transform, MeshKit.Rock(1f, 1 + i % 6, 0.32f, 1), at, new Vector3(1.3f, 0.8f, 1f) * size, stone, new Vector3(R(r, 0f, 360f), R(r, 0f, 360f), 0f), "Pebble").transform;
                CathedralKit.Plain(t.gameObject);
                pebbles.Add((t, at, R(r, 0f, 6f)));
            }
        }
    }

    protected override void Around() {
        CathedralKit.Quad(transform, "Stars", new Vector3(0f, 40f, 900f), new Vector2(2700f, 1500f), Own(ClimbPlace.Behind(2f)));
        System.Random r = new System.Random(12);

        // the planet: two halves gaping round the core, shards of its crust round them, a ring of rubble
        Transform far = EmpressKit.Pivot("Far mountains", transform, Vector3.zero);
        Transform tilt = EmpressKit.Pivot("Planet", far, Planet, new Vector3(14f, 0f, -24f));
        world = BrokenWorld.Create(tilt, Vector3.zero, Radius);
        world.crack = 1f; world.heat = 0.55f; world.split = 1.05f; world.gap = 0.05f; world.reach = 2.6f;
        core = Torn(new Color(0.3f, 0.2f, 0.15f), 9999f, 1f, true, 0.13f);
        world.Core.GetComponentInChildren<MeshRenderer>().sharedMaterial = core;
        Material crust = Torn(new Color(0.2f, 0.22f, 0.23f), 9999f, 1f, true, 0.09f), small = Torn(new Color(0.22f, 0.23f, 0.24f), 9999f, 1f, true, 0.3f);
        for (int i = 0; i < 70; i++) {
            bool big = i < 14;
            Vector3 d = new Vector3(R(r, -1f, 1f), R(r, -0.8f, 0.9f), R(r, -0.9f, 0.3f)).normalized;
            float size = big ? R(r, 7f, 15f) : R(r, 1.6f, 6f), from = Radius * (big ? R(r, 1.35f, 2.2f) : R(r, 1.1f, 2.9f));
            Transform t = ModelKit.MeshPart(tilt, MeshKit.Rock(1f, i % 12, 0.36f, big ? 2 : 1), d * from, new Vector3(R(r, 0.9f, 1.6f), R(r, 0.45f, 0.8f), R(r, 0.8f, 1.2f)) * size, big ? crust : small, new Vector3(R(r, 0f, 360f), R(r, 0f, 360f), 0f), "Shard").transform;
            CathedralKit.Plain(t.gameObject);
            shards.Add((t, d, from, new Vector3(R(r, -4f, 4f), R(r, -4f, 4f), R(r, -4f, 4f)) * (big ? 0.7f : 2f)));
        }
        ring = EmpressKit.Pivot("Ring", far, Planet, new Vector3(-17f, 0f, 13f));
        Mason rubble = new Mason();
        for (int i = 0; i < 420; i++) {
            float a = R(r, 0f, Mathf.PI * 2f), at = Radius * (1.9f + 0.75f * R(r, 0f, 1f) * R(r, 0.3f, 1f)), size = R(r, 0.5f, 2.2f);
            rubble.Add(MeshKit.Rock(1f, 1 + i % 6, 0.32f, 0), new Vector3(Mathf.Cos(a) * at, R(r, -2.5f, 2.5f), Mathf.Sin(a) * at), new Vector3(1.4f, 0.8f, 1f) * size, new Vector3(R(r, 0f, 360f), R(r, 0f, 360f), 0f));
        }
        rubble.Build(ring, Torn(new Color(0.42f, 0.36f, 0.31f), 9999f, 1f, false, 0.2f, 0.5f), "Rubble");
        Glow(far, Planet + new Vector3(0f, 0f, 60f), 520f, new Color(0.55f, 0.17f, 0.04f));
        Glow(far, Planet + new Vector3(0f, 0f, -Radius * 0.4f), 150f, new Color(0.75f, 0.3f, 0.08f));

        // dust between the pieces and far below them
        Transform dust = EmpressKit.Pivot("Clouds", transform, Vector3.zero);
        Belt(dust, new Vector3(0f, -13.5f, -7f), new Vector2(210f, 17f), 1f, 0.75f);
        Belt(dust, new Vector3(0f, -11f, 16f), new Vector2(300f, 24f), -0.6f, 0.9f);
        Belt(dust, new Vector3(0f, -16f, 60f), new Vector2(480f, 48f), 0.4f, 1f);
        Belt(dust, new Vector3(0f, -40f, 170f), new Vector2(900f, 110f), -0.2f, 1f);

        Transform rocks = EmpressKit.Pivot("Embers", transform, Vector3.zero);
        for (int i = 0; i < 46; i++) {
            Rock k = new Rock { t = ModelKit.MeshPart(rocks, MeshKit.Rock(1f, i % 12, 0.34f, 1), Vector3.zero, Vector3.one, stone, default, "Rock").transform, burning = i % 6 == 0 };
            CathedralKit.Plain(k.t.gameObject);
            Launch(k);
            k.age = Random.Range(0f, 14f);
            k.at += k.v * k.age;
            flying.Add(k);
        }
    }

    void Glow(Transform parent, Vector3 at, float size, Color c) {
        Material m = Own(new Material(Mats.ParticleAdditive(FxAssets.Glow)));
        m.SetColor("_BaseColor", c);
        CathedralKit.Quad(parent, "Glow", at, Vector2.one * size, m);
    }

    void Belt(Transform parent, Vector3 at, Vector2 size, float speed, float alpha) {
        Material m = Own(new Material(Resources.Load<Shader>("Deimos/Belt")) { name = "Dust of the world" });
        m.SetFloat("_Seed", at.z * 1.37f);
        m.SetFloat("_Speed", speed);
        m.SetFloat("_Alpha", alpha);
        m.SetFloat("_Long", size.x / size.y);
        CathedralKit.Quad(parent, "Dust", at, size, m);
    }

    // Out of the planet, past the battle: to the sides, over it and under it, never through it.
    void Launch(Rock k) {
        float a = Random.Range(0f, Mathf.PI * 2f), off = Random.Range(42f, 130f);
        Vector3 to = new Vector3(Mathf.Cos(a) * off * 1.5f, 10f + Mathf.Sin(a) * off * 0.8f, 18f), from = Planet + Random.insideUnitSphere * Radius * 0.7f;
        k.at = from;
        k.v = (to - from).normalized * Random.Range(10f, 30f) * (k.burning ? 1.7f : 1f);
        k.spin = Random.insideUnitSphere * 60f;
        k.size = Random.Range(0.7f, 3.4f);
        k.age = 0f;
        k.t.localScale = Vector3.zero;
    }

    void Update() {
        float dt = Time.deltaTime, t = Time.time, kick = Kick;
        if (world == null) return;
        world.heat = 0.5f + 0.35f * kick;
        core.SetFloat("_Heat", 2.6f + 1.2f * kick);
        world.split = 1.05f + 0.03f * Mathf.Sin(t * 0.4f) + 0.03f * kick;
        world.transform.localRotation = Quaternion.Euler(0f, 0f, 4f * Mathf.Sin(t * 0.07f));
        ring.Rotate(0f, 1.6f * dt, 0f, Space.Self);
        for (int i = 0; i < shards.Count; i++) {
            (Transform s, Vector3 dir, float far, Vector3 spin) = shards[i];
            s.localPosition = dir * (far + 5f * Mathf.Sin(t * 0.13f + i) + 1.5f * kick);
            s.Rotate(spin * dt);
        }
        foreach ((Transform p, Vector3 at, float swing) in pebbles) {
            p.localPosition = at + Vector3.up * 0.45f * Mathf.Sin(t * 0.5f + swing);
            p.Rotate(0f, 9f * dt, 4f * dt);
        }
        foreach (Rock k in flying) {
            k.age += dt;
            k.at += k.v * dt;
            if (k.at.z < 18f) { Launch(k); continue; }
            k.t.localPosition = k.at;
            k.t.localScale = new Vector3(1.35f, 0.8f, 1f) * k.size * Mathf.Clamp01(k.age * 0.5f);
            k.t.Rotate(k.spin * dt);
            if (k.burning && k.at.z < 220f && Random.value < dt * 26f) FxLayers.Fire.Emit(k.at + Random.insideUnitSphere * k.size * 0.5f, k.v * 0.25f, k.size * Random.Range(1.1f, 1.9f), Random.Range(0.4f, 0.9f), new Color(1f, 0.6f, 0.3f, 0.7f));
        }
        fuse -= dt;
        if (fuse > 0f) return;
        fuse = 0.05f;                                         // embers rising out of the dust
        FxLayers.Ember.Emit(new Vector3(Random.Range(-60f, 60f), Random.Range(-16f, -4f), Random.Range(-4f, 40f)), new Vector3(Random.Range(0.4f, 2.4f), Random.Range(0.4f, 1.8f), 0f), Random.Range(0.1f, 0.3f), Random.Range(2.5f, 5f), new Color(1f, 0.5f, 0.18f));
    }

    // It burns up in the dust between the pieces.
    public override bool Swallow(Vector3 at, float size) {
        FxLayers.Glow.Emit(at, Vector3.down * 2f, 1.6f * size, 0.45f, new Color(1f, 0.45f, 0.14f, 0.8f));
        for (int i = 0; i < 5 + (int)(size * 5f); i++) FxLayers.Ember.Emit(at + (Vector3)Random.insideUnitCircle * size * 0.5f, new Vector3(Random.Range(-3f, 3f), Random.Range(-3f, 3f), 0f), Random.Range(0.12f, 0.3f), Random.Range(0.6f, 1.5f), new Color(1f, 0.55f, 0.2f));
        FxLayers.Dust.Emit(at, Vector3.down, 1.4f * size, 0.9f, new Color(0.3f, 0.24f, 0.22f, 0.5f));
        return true;
    }
}
