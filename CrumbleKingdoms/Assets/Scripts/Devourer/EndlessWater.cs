using System.Collections.Generic;
using UnityEngine;

// The Devourer's place behind the last light: the two pieces of ground hang over still water without an end. The sun he swallowed stands over it as a broken
// halo with nothing in its middle, and whatever is left of the world drifts there and goes in.
public class EndlessWater : Battleground {
    static readonly Vector3 Sun = new Vector3(0f, 62f, 330f);
    const float Thick = 2.6f;

    class Drifter { public Transform t; public float angle, radius, speed, size, pulled; public Vector3 spin; }

    readonly List<Drifter> drifters = new List<Drifter>();
    readonly List<Transform> halos = new List<Transform>();
    readonly List<Material> light = new List<Material>();
    readonly Vector4[] rings = new Vector4[10];
    int nextRing;
    float fuse;

    public override string Fate => "Sank into the endless water";
    public override SoundId Swallowed => SoundId.Splash;

    protected override ArenaPalette Light() {
        Color C(float r, float g, float b) { return new Color(r, g, b); }
        return new ArenaPalette {
            theme = ArenaTheme.Volcano, night = true, look = "_endless",                   // dark ground with sparks in it
            zenith = C(0.03f, 0.035f, 0.1f), horizon = C(0.3f, 0.18f, 0.08f), belowHorizon = C(0.1f, 0.07f, 0.07f), haze = C(0.05f, 0.04f, 0.07f), fogDensity = 0f,
            light = C(0.78f, 0.8f, 1f), lightIntensity = 0.95f, lightEuler = new Vector3(38f, 30f, 0f), shadowStrength = 0.7f,
            ambientSky = C(0.27f, 0.28f, 0.44f), ambientEquator = C(0.42f, 0.33f, 0.27f), ambientGround = C(0.5f, 0.34f, 0.17f), reflections = 0.55f,
            top = C(0.17f, 0.18f, 0.25f), topDetail = C(0.3f, 0.29f, 0.37f), soil = C(0.13f, 0.13f, 0.18f), rock = C(0.2f, 0.2f, 0.27f), rockDark = C(0.09f, 0.09f, 0.13f), rockLight = C(0.33f, 0.32f, 0.4f), vein = C(0.8f, 0.5f, 0.2f),
            bloom = 0.85f, bloomThreshold = 1f, exposure = 0.05f, contrast = 14f, saturation = 6f, temperature = 2f, vignette = 0.3f, bloomTint = C(1f, 0.9f, 0.75f),
        };
    }

    Material Stone(Color tint, float lip, float top, float haze, bool twin, float seed = 0f) {
        Material m = Own(DevourerKit.NewMat("Slab"));
        m.SetColor("_Tint", tint);
        m.SetFloat("_Lip", lip);
        m.SetFloat("_Top", top);
        m.SetFloat("_Seed", seed);
        m.SetFloat("_Crack", lip > 0f ? 1f : 0f);
        m.SetFloat("_Haze", haze);
        m.SetFloat("_Mirror", twin ? 1f : 0f);
        if (twin) m.renderQueue = 1994;
        return m;
    }

    protected override void Ground(ArenaPalette p) {
        HollowLight.Taken = true;
        Shine();
        Color tint = new Color(0.24f, 0.24f, 0.31f);
        Tops(p, Thick, top => Stone(tint, 0.6f, top, 0f, false, top));
        foreach (Piece q in pieces) {
            Mesh m = Torn(q, 3.2f, q.first * 5 + 9);
            HollowPlace.Show(transform, m, Vector3.zero, Vector3.one, Stone(tint, 1f, q.y - 0.9f, 0f, false, q.first), Stone(tint, 0f, 0f, 0f, true, q.first), default, "Torn ground");
        }
    }

    protected override void Around() {
        CathedralKit.Quad(transform, "Night sky", new Vector3(0f, 250f, 700f), new Vector2(4200f, 2400f), Own(DevourerKit.NewMat("Sky")));
        CathedralKit.Quad(transform, "Water", new Vector3(0f, World.WaterY, 280f), new Vector2(2600f, 860f), Own(DevourerKit.NewMat("Water")), new Vector3(90f, 0f, 0f));
        CathedralKit.Quad(transform, "Surface", new Vector3(0f, World.WaterY, 50f), new Vector2(700f, 360f), Own(DevourerKit.NewMat("Lid")), new Vector3(90f, 0f, 0f));

        for (int twin = 0; twin < 2; twin++) {                                              // the swallowed sun, and nothing in it
            Transform t = EmpressKit.Pivot("Halo", transform, Sun);
            Material h = Own(DevourerKit.NewMat("Halo")), o = Own(DevourerKit.NewMat("Hole"));
            h.SetFloat("_Mirror", twin);
            o.SetFloat("_Mirror", twin);
            o.SetFloat("_Violet", 0.5f);
            if (twin == 1) { h.renderQueue = 1992; o.renderQueue = 1993; }
            else { h.renderQueue = 1990; o.renderQueue = 1991; }
            CathedralKit.Quad(t, "Ring", Vector3.zero, Vector2.one * 270f, h);
            CathedralKit.Quad(transform, "Nothing", Sun + Vector3.back, Vector2.one * 84f, o);
            halos.Add(t);
            light.Add(h);
        }

        Color faint = new Color(0.07f, 0.075f, 0.12f), clear = new Color(0.15f, 0.15f, 0.2f);
        Material far = Stone(faint, 0f, 0f, 0.8f, false), farTwin = Stone(faint, 0f, 0f, 0.8f, true), near = Stone(clear, 0f, 0f, 0.6f, false, 3f), nearTwin = Stone(clear, 0f, 0f, 0.6f, true, 3f);
        void Ruin(Mesh m, Vector3 at, Vector3 euler, bool close = false) { HollowPlace.Show(transform, m, at, Vector3.one, close ? near : far, close ? nearTwin : farTwin, euler); }
        Ruin(HollowPlace.Arch(88f, 11f, 70f, 0, 18, 1), new Vector3(0f, 14f, 250f), new Vector3(0f, 5f, 0f));
        Ruin(HollowPlace.Arch(30f, 5.4f, 34f, 5, 18, 2), new Vector3(-88f, 2f, 118f), new Vector3(0f, 24f, 5f));
        Ruin(HollowPlace.Arch(33f, 5.6f, 36f, 0, 12, 3), new Vector3(94f, 0f, 130f), new Vector3(0f, -22f, -6f));
        Ruin(HollowPlace.Arch(62f, 9f, 50f, 0, 18, 4), new Vector3(-190f, 4f, 270f), new Vector3(0f, 18f, -4f));
        Ruin(HollowPlace.Arch(66f, 9f, 50f, 0, 18, 5), new Vector3(205f, 2f, 290f), new Vector3(0f, -14f, 3f));
        Ruin(HollowPlace.Arch(13f, 2.4f, 16f, 0, 10, 6), new Vector3(55f, -3f, 44f), new Vector3(0f, -30f, -8f), true);
        Ruin(HollowPlace.Arch(12f, 2.2f, 16f, 8, 18, 7), new Vector3(-57f, -4f, 40f), new Vector3(0f, 32f, 9f), true);
        Vector4[] towers = { new Vector4(-9f, 58f, 3.2f, 10f), new Vector4(14f, 74f, 3.8f, 13f), new Vector4(-44f, 70f, 5f, 26f), new Vector4(49f, 82f, 5.6f, 31f), new Vector4(-26f, 128f, 6f, 26f), new Vector4(34f, 150f, 7f, 34f), new Vector4(-120f, 170f, 12f, 66f), new Vector4(136f, 190f, 12f, 78f) };
        for (int i = 0; i < towers.Length; i++) {
            Vector4 q = towers[i];
            Ruin(HollowPlace.Tower(10, q.z, q.w, 20 + i), new Vector3(q.x, World.WaterY - 3f, q.y), new Vector3(i % 3 == 0 ? 6f : -4f, i * 37f, (i % 2 == 0 ? 1f : -1f) * (7f + 3f * (i % 3))), q.y < 80f);
        }

        Material stone = Stone(new Color(0.26f, 0.26f, 0.33f), 0f, 0f, 0.55f, false, 5f), twinStone = Stone(new Color(0.26f, 0.26f, 0.33f), 0f, 0f, 0.55f, true, 5f);
        Mesh cube = ModelKit.Primitive(PrimitiveType.Cube), tower = HollowPlace.Tower(8, 0.5f, 1.1f, 77);
        for (int i = 0; i < 64; i++) {
            Mesh m = i % 9 == 4 ? tower : i % 3 == 0 ? cube : MeshKit.Rock(0.6f, 1 + i % 6, 0.35f, 1);
            Drifter d = new Drifter { angle = Random.Range(0f, 360f), radius = Random.Range(40f, 210f), speed = Random.Range(3f, 7f), size = Random.Range(2f, 8f), spin = Random.insideUnitSphere * 26f };
            d.t = HollowPlace.Show(transform, m, Vector3.zero, Vector3.one, stone, i % 3 == 0 ? twinStone : null, Random.insideUnitSphere * 180f, "Drifting").transform;
            drifters.Add(d);
        }
    }

    // His light (HollowCommon.cginc): the halo is all there is.
    void Shine() {
        HollowLight.Taken = true;
        HollowLight.Set(Vector3.zero, World.WaterY, null, 1f, Kick, 0f, 1f, 0f, rings, Sun, 1f);
    }

    void LateUpdate() { if (!BattleHUD.Cinematic) Shine(); }

    void Update() {
        float dt = Time.deltaTime;
        for (int i = 0; i < rings.Length; i++) if (rings[i].w > 0f) { rings[i].z += dt; if (rings[i].z > 3.5f) rings[i].w = 0f; }
        foreach (Transform h in halos) h.Rotate(0f, 0f, 1.4f * dt);
        foreach (Drifter d in drifters) {                                                   // round and round, always closer, and in
            d.radius -= dt * (2f + 260f / Mathf.Max(18f, d.radius));
            d.angle += dt * d.speed * 80f / Mathf.Max(20f, d.radius);
            if (d.radius < 9f) { d.radius = Random.Range(170f, 230f); d.angle = Random.Range(0f, 360f); }
            float a = d.angle * Mathf.Deg2Rad, k = Mathf.InverseLerp(9f, 60f, d.radius) * Mathf.InverseLerp(230f, 190f, d.radius);
            Vector3 at = Sun + new Vector3(Mathf.Cos(a) * d.radius * 1.25f, Mathf.Sin(a) * d.radius * 0.42f, -Mathf.Sin(a) * d.radius * 0.9f - 6f);
            at.y = Mathf.Max(at.y, World.WaterY + d.size);
            d.t.localPosition = at;
            d.t.localScale = Vector3.one * d.size * k;
            d.t.Rotate(d.spin * dt);
        }
        fuse -= dt;
        if (fuse > 0f) return;
        fuse = 0.06f;                                                                       // gold dust rising from the water
        FxLayers.Ember.Emit(new Vector3(Random.Range(-60f, 60f), Random.Range(World.WaterY, 4f), Random.Range(-6f, 46f)), new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.5f, 1.8f), 0f), Random.Range(0.1f, 0.26f), Random.Range(2f, 4f), new Color(1f, 0.75f, 0.35f));
    }

    // The usual splash; and a wave runs over the water.
    public override bool Swallow(Vector3 at, float size) {
        rings[nextRing] = new Vector4(at.x, at.z, 0f, Mathf.Clamp01(0.3f + 0.4f * size));
        nextRing = (nextRing + 1) % rings.Length;
        return false;
    }

    protected override void OnDestroy() {
        base.OnDestroy();
        HollowLight.Taken = false;
    }
}
