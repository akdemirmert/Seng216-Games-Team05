using System.Collections.Generic;
using UnityEngine;

// The Empress's two looks, registered with ClassLooks.
//   Empress: a pale young queen in a wine-red gown, long black hair, a thin silver tiara with a ruby, black gloves.
//   Death Empress: the same figure as a flat black silhouette with one burning line round it: two horns, two small white
//   eyes, wings of black fire.
// Same rig contract and chibi proportions as CommanderModel (faces -z turned a little towards the enemy, mirrored for
// facing -1, the throwing arm hangs along -y at rotation 0, no colliders).
public static class EmpressLook {
    const float BodyYaw = -15f, HeadYaw = -12f, NeckY = 0.94f, ArmLength = 0.44f;
    static readonly Vector3 ShoulderBody = new Vector3(0.21f, 0.87f, -0.02f);
    static readonly Color Skin = new Color(0.97f, 0.86f, 0.82f), Hair = new Color(0.055f, 0.035f, 0.05f);
    static readonly Color Gown = new Color(0.36f, 0.035f, 0.085f), Glove = new Color(0.07f, 0.05f, 0.065f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register() {
        ClassLooks.Register(HeroClass.Empress, BuildEmpress, (m, stage) => EmpressSkins.Block(m, stage, false), EmpressDecor.Apply);
        ClassLooks.Register(HeroClass.DeathEmpress, BuildRisen, (m, stage) => EmpressSkins.Block(m, stage, true), EmpressDecor.Apply);
    }

    internal static CommanderRig Frame(Transform parent, int facing, float scale, Vector3 offset, out CommanderIdle idle, out Transform offArm) {
        GameObject root = ModelKit.Root("Model", parent);
        root.transform.localScale = new Vector3(facing >= 0 ? 1f : -1f, 1f, 1f);
        CommanderRig rig = root.AddComponent<CommanderRig>();
        rig.armRest = 10f;
        idle = root.AddComponent<CommanderIdle>();
        Transform fig = Pivot("Figure", root.transform, offset);
        fig.localScale = Vector3.one * scale;
        Quaternion yaw = Quaternion.Euler(0f, BodyYaw, 0f);
        rig.body = Pivot("Body", fig, Vector3.zero, new Vector3(0f, BodyYaw, 0f));
        idle.torso = Pivot("Torso", rig.body, Vector3.zero);
        rig.head = Pivot("Head", rig.body, new Vector3(0f, NeckY, 0f), new Vector3(0f, HeadYaw, 0f));
        Vector3 shoulder = yaw * ShoulderBody;
        rig.armPivot = Pivot("ArmPivot", fig, shoulder);
        rig.hand = Pivot("Hand", rig.armPivot, new Vector3(0f, -ArmLength, 0f));
        offArm = Pivot("OffArm", rig.body, new Vector3(-ShoulderBody.x, ShoulderBody.y, -0.02f), new Vector3(0f, 0f, -12f));
        return rig;
    }

    // ------------------------------------------------------------------ alive
    public static CommanderRig BuildEmpress(Color team, int facing, Transform parent) {
        CommanderRig rig = Frame(parent, facing, 1f, Vector3.zero, out CommanderIdle idle, out Transform offArm);
        Material skin = Mats.Lit(Skin, 0.35f), hair = Mats.Lit(Hair, 0.6f), gown = Mats.Lit(Gown, 0.45f), glove = Mats.Lit(Glove, 0.5f);
        Material silver = Mats.Lit(new Color(0.8f, 0.82f, 0.88f), 0.8f, 0.8f), ruby = Mats.Emissive(new Color(0.8f, 0.02f, 0.08f), new Color(0.9f, 0.03f, 0.09f), 0.9f);
        Gowned(idle.torso, gown, Mats.Lit(new Color(0.16f, 0.015f, 0.04f), 0.4f), Mats.Lit(team, 0.4f), skin);
        Arm(rig.armPivot, gown, glove, skin);
        Arm(offArm, gown, glove, skin);

        Transform h = rig.head;
        Part(h, WorldMeshes.Ball(0.222f), new Vector3(0f, 0.235f, 0f), new Vector3(0.97f, 1.03f, 0.97f), skin);
        Transform eyes = Pivot("Eyes", h, new Vector3(0f, 0.235f, 0f));
        idle.eyes = eyes;
        Material iris = Mats.Lit(new Color(0.42f, 0.03f, 0.07f), 0.85f), lash = Mats.Lit(Hair, 0.3f);
        for (int s = -1; s <= 1; s += 2) {
            Part(eyes, WorldMeshes.Ball(0.036f), new Vector3(s * 0.08f, 0f, -0.2f), new Vector3(0.85f, 1.2f, 0.7f), iris);
            Part(eyes, WorldMeshes.Ball(0.011f), new Vector3(s * 0.08f + 0.012f, 0.016f, -0.226f), Vector3.one, Mats.Unlit(Color.white));
            Part(eyes, PrimitiveType.Cube, new Vector3(s * 0.085f, 0.046f, -0.213f), new Vector3(0.072f, 0.014f, 0.02f), lash, new Vector3(0f, 0f, s * 9f));
            Part(h, PrimitiveType.Cube, new Vector3(s * 0.083f, 0.315f, -0.205f), new Vector3(0.06f, 0.01f, 0.015f), lash, new Vector3(0f, 0f, s * -7f));
            // long locks over the shoulders
            Part(h, WorldMeshes.Frustum(5, 0.022f, 0.062f, 0.6f), new Vector3(s * 0.19f, -0.32f, -0.08f), Vector3.one, hair, new Vector3(0f, 0f, s * 3f));
            Part(h, WorldMeshes.Ball(0.1f), new Vector3(s * 0.125f, 0.365f, -0.135f), new Vector3(1.15f, 0.6f, 0.75f), hair, new Vector3(0f, 0f, s * -26f));
        }
        Part(h, WorldMeshes.Ball(0.02f), new Vector3(0f, 0.17f, -0.222f), Vector3.one, skin);                                                   // nose
        Part(h, WorldMeshes.Ball(0.026f), new Vector3(0f, 0.115f, -0.2f), new Vector3(1.3f, 0.55f, 0.6f), Mats.Lit(new Color(0.66f, 0.04f, 0.1f), 0.7f));   // lips
        Part(h, WorldMeshes.Dome(12, 4, 0.245f), new Vector3(0f, 0.262f, 0.018f), Vector3.one, hair);
        Transform back = Pivot("Hair", h, new Vector3(0f, 0.28f, 0.1f));
        Part(back, WorldMeshes.Frustum(8, 0.15f, 0.235f, 0.82f), new Vector3(0f, -0.8f, 0f), new Vector3(1f, 1f, 0.5f), hair);
        idle.cape = back;

        Transform crown = Pivot("Tiara", h, new Vector3(0f, 0.385f, -0.01f), new Vector3(-9f, 0f, 0f));
        Part(crown, WorldMeshes.Frustum(14, 0.228f, 0.232f, 0.022f), Vector3.zero, Vector3.one, silver);
        for (int k = -2; k <= 2; k++) {
            float a = k * 21f * Mathf.Deg2Rad;
            Part(crown, MeshKit.Cone(4, 0.022f, k == 0 ? 0.16f : 0.11f - 0.02f * Mathf.Abs(k)), new Vector3(Mathf.Sin(a) * 0.222f, 0.015f, -Mathf.Cos(a) * 0.222f), Vector3.one, silver);
        }
        Part(crown, WorldMeshes.Ball(0.026f), new Vector3(0f, 0.035f, -0.238f), new Vector3(0.9f, 1.3f, 0.6f), ruby);
        rig.renderers = rig.GetComponentsInChildren<MeshRenderer>(true);
        return rig;
    }

    // A bell skirt, a narrow waist with a team-coloured sash, a bodice, bare collarbones.
    static void Gowned(Transform t, Material gown, Material lace, Material sash, Material skin) {
        Vector3 turn = new Vector3(0f, 18f, 0f);
        Part(t, WorldMeshes.Frustum(10, 0.37f, 0.24f, 0.3f), new Vector3(0f, 0.02f, 0f), new Vector3(1f, 1f, 0.88f), gown, turn);
        Part(t, WorldMeshes.Frustum(10, 0.24f, 0.125f, 0.28f), new Vector3(0f, 0.32f, 0f), new Vector3(1f, 1f, 0.88f), gown, turn);
        Part(t, WorldMeshes.Frustum(10, 0.378f, 0.362f, 0.045f), new Vector3(0f, 0.015f, 0f), new Vector3(1f, 1f, 0.89f), lace, turn);
        for (int k = -1; k <= 1; k++)   // folds
            Part(t, PrimitiveType.Cube, new Vector3(k * 0.15f, 0.27f, -0.25f + 0.02f * Mathf.Abs(k)), new Vector3(0.02f, 0.46f, 0.02f), lace, new Vector3(-13f, 0f, k * 10f));
        Part(t, WorldMeshes.Frustum(10, 0.133f, 0.13f, 0.05f), new Vector3(0f, 0.575f, 0f), new Vector3(1f, 1f, 0.9f), sash, turn);
        Part(t, WorldMeshes.Frustum(10, 0.127f, 0.19f, 0.22f), new Vector3(0f, 0.62f, 0f), new Vector3(1f, 1f, 0.82f), gown, turn);
        Part(t, WorldMeshes.Frustum(10, 0.185f, 0.1f, 0.07f), new Vector3(0f, 0.84f, 0f), new Vector3(1f, 1f, 0.8f), skin, turn);
        Part(t, WorldMeshes.Frustum(8, 0.055f, 0.052f, 0.12f), new Vector3(0f, 0.89f, 0f), Vector3.one, skin);
    }

    static void Arm(Transform pivot, Material sleeve, Material glove, Material skin) {
        Part(pivot, WorldMeshes.Ball(0.078f), Vector3.zero, new Vector3(1f, 0.95f, 1f), sleeve);
        Part(pivot, WorldMeshes.Frustum(6, 0.04f, 0.047f, 0.16f), new Vector3(0f, -0.2f, 0f), Vector3.one, skin);
        Part(pivot, WorldMeshes.Frustum(6, 0.037f, 0.047f, 0.22f), new Vector3(0f, -0.4f, 0f), Vector3.one, glove);
        Part(pivot, WorldMeshes.Ball(0.052f), new Vector3(0f, -0.43f, 0f), Vector3.one, glove);
    }

    // ------------------------------------------------------------------ risen
    // A flat black silhouette with one burning line round it and nothing drawn inside: gown, long hair, two horns, two small
    // white eyes, and wings of black fire (the FlameWings shader). She stands a step in front of the walls (z), a hand above
    // the ground, so she is always seen whole.
    public static CommanderRig BuildRisen(Color team, int facing, Transform parent) {
        CommanderRig rig = Frame(parent, facing, 1.2f, new Vector3(0f, 0.12f, -1.12f), out CommanderIdle idle, out Transform offArm);
        EmpressRisen life = rig.gameObject.AddComponent<EmpressRisen>();
        Material black = EmpressKit.BlackMat;
        Gowned(idle.torso, black, black, black, black);
        Arm(rig.armPivot, black, black, black);
        Arm(offArm, black, black, black);
        for (int k = 0; k < 7; k++) {                                   // the hem ends in licks of fire
            float a = Mathf.Lerp(-82f, 82f, k / 6f) * Mathf.Deg2Rad;
            Vector3 at = new Vector3(Mathf.Sin(a) * 0.31f, 0.09f, -Mathf.Cos(a) * 0.2f), tip = at + new Vector3(Mathf.Sin(a) * 0.1f, -0.2f - 0.12f * ((k * 2) % 3), 0f);
            EmpressKit.Rod(idle.torso, at, tip, 0.085f, 0.002f, black);
        }
        Transform h = rig.head;
        Part(h, WorldMeshes.Ball(0.222f), new Vector3(0f, 0.235f, 0f), new Vector3(0.93f, 1.08f, 0.95f), black);
        Part(h, WorldMeshes.Dome(12, 4, 0.245f), new Vector3(0f, 0.262f, 0.018f), Vector3.one, black);
        Part(h, WorldMeshes.Frustum(10, 0.2f, 0.236f, 0.62f), new Vector3(0f, -0.34f, 0.1f), new Vector3(1f, 1f, 0.5f), black);
        for (int k = 0; k < 5; k++) {                                   // long hair, its ends blown outwards
            float a = k / 2f - 1f;
            Vector3 p0 = new Vector3(a * 0.17f, -0.2f, 0.1f), p1 = p0 + new Vector3(a * 0.1f, -0.3f + 0.05f * Mathf.Abs(a), 0f), p2 = p1 + new Vector3(a * 0.16f + (k == 2 ? 0.04f : 0f), -0.16f + 0.14f * Mathf.Abs(a), 0f);
            EmpressKit.Rod(h, p0, p1, 0.085f, 0.05f, black);
            EmpressKit.Rod(h, p1, p2, 0.052f, 0.002f, black);
        }
        for (int s = -1; s <= 1; s += 2) {                              // horns: six pieces each, curving out and up
            Vector3 at = new Vector3(s * 0.14f, 0.39f, 0.02f);
            float dir = 60f;
            for (int k = 0; k < 7; k++) {
                Vector3 d = new Vector3(s * Mathf.Sin(dir * Mathf.Deg2Rad), Mathf.Cos(dir * Mathf.Deg2Rad), 0f) * 0.1f;
                EmpressKit.Rod(h, at, at + d * 1.12f, 0.052f * (1f - k / 7.2f), 0.052f * (1f - (k + 1) / 7.2f), black);
                at += d;
                dir -= 18f;
            }
        }
        foreach (Transform t in new[] { rig.armPivot, offArm, h, idle.torso }) Fuse(t);

        Material white = Mats.Unlit(new Color(1f, 1f, 1f));
        idle.eyes = null;                                               // EmpressRisen blinks for her
        for (int s = -1; s <= 1; s += 2)
            life.eyes.Add(Part(h, WorldMeshes.Ball(0.02f), new Vector3(s * 0.072f, 0.235f, -0.232f), new Vector3(1.25f, 0.6f, 0.5f), white, new Vector3(0f, 0f, s * 16f)).transform);

        ModelKit.Shadows(rig.gameObject, false, false);
        rig.renderers = new Renderer[0];                                // nothing to flash: light does not stick to her
        if (parent != null && parent.root.name.StartsWith("[IconStage]")) return rig;   // a portrait: no room for the wings
        life.wings = EmpressKit.NewMat("FlameWings");
        GameObject wings = ModelKit.MeshPart(rig.body.parent, EmpressKit.WingSpace(), new Vector3(0f, 0.74f, 0.4f), Vector3.one * 1.3f, life.wings, default, "Wings");
        GameObject halo = ModelKit.MeshPart(rig.body.parent, WorldMeshes.Quad(), new Vector3(0f, 0.95f, 0.55f), new Vector3(4.6f, 4.6f, 1f), Mats.UnlitTransparent(new Color(0.8f, 0.01f, 0.04f, 0.26f), TexKit.SoftCircle), default, "Breath");
        life.halo = halo.transform;
        ModelKit.Shadows(wings, false, false);
        ModelKit.Shadows(halo, false, false);
        return rig;
    }

    // Melts every mesh under a joint into one, black, with eight copies pushed sideways behind it (see Silhouette.shader): one
    // line round the figure, none between its parts.
    static void Fuse(Transform joint) {
        List<CombineInstance> parts = new List<CombineInstance>();
        foreach (MeshFilter f in joint.GetComponentsInChildren<MeshFilter>()) {
            parts.Add(new CombineInstance { mesh = f.sharedMesh, transform = joint.worldToLocalMatrix * f.transform.localToWorldMatrix });
            Object.DestroyImmediate(f.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(f);
        }
        Mesh whole = new Mesh { name = "Silhouette", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        whole.CombineMeshes(parts.ToArray(), true, true);
        Part(joint, whole, Vector3.zero, Vector3.one, EmpressKit.BlackMat);
        foreach (Material line in EmpressKit.LineMats) Part(joint, whole, Vector3.zero, Vector3.one, line);
    }

    // ------------------------------------------------------------------ helpers
    static Transform Pivot(string name, Transform parent, Vector3 at, Vector3 euler = default) { return EmpressKit.Pivot(name, parent, at, euler); }

    static GameObject Part(Transform parent, Mesh mesh, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default) {
        return ModelKit.MeshPart(parent, mesh, pos, scale, m, euler);
    }

    static GameObject Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default) {
        return ModelKit.Part(parent, type, pos, scale, m, euler);
    }
}

// What keeps the risen Empress alive: the fire of her wings, her two eyes, her hovering.
public class EmpressRisen : MonoBehaviour {
    public Transform halo;
    public Material wings;
    public readonly List<Transform> eyes = new List<Transform>();
    public float wingOpen = 1f;      // 0 = gone out, 1 = burning
    public float beat = 1f;          // how hard the wings beat
    Commander owner;
    Transform figure;
    Vector3 rest, eyeScale;
    float seed, nextBlink, blinkUntil, phase;

    void Start() {
        owner = GetComponentInParent<Commander>();
        figure = transform.Find("Figure");
        if (figure != null) rest = figure.localPosition;
        if (eyes.Count > 0) eyeScale = eyes[0].localScale;
        seed = Random.value * 10f;
    }

    void LateUpdate() {
        bool alive = owner == null || owner.IsAlive;
        float t = Time.time + seed;
        if (figure != null && alive) figure.localPosition = rest + Vector3.up * (0.07f + 0.06f * Mathf.Sin(t * 1.7f));
        phase += Time.deltaTime * (2.2f + 1.4f * beat);
        if (wings != null) {
            float open = alive ? wingOpen : 0f;
            wings.SetFloat("_Open", open);
            wings.SetFloat("_Flap", Mathf.Lerp(-0.75f, 0.1f, Mathf.Clamp01(open)) + 0.11f * Mathf.Min(beat, 2.5f) * Mathf.Sin(phase));
        }
        if (halo != null) halo.localScale = new Vector3(4.6f, 4.6f, 1f) * (0.92f + 0.1f * Mathf.Sin(t * 1.1f)) * (alive ? 1f : 0f);
        if (Time.time >= nextBlink) { blinkUntil = Time.time + 0.12f; nextBlink = Time.time + Random.Range(2.5f, 6f); }
        foreach (Transform e in eyes) e.localScale = !alive || Time.time < blinkUntil ? new Vector3(eyeScale.x, eyeScale.y * 0.1f, eyeScale.z) : eyeScale;
        if (alive && owner != null && Random.value < Time.deltaTime * 18f)     // sparks from the wings
            FxLayers.Ember.Emit(owner.transform.position + new Vector3(Random.Range(-1.9f, 1.9f), Random.Range(0.6f, 2.4f), -1.3f), new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.8f, 2.2f), 0f),
                                Random.Range(0.05f, 0.14f), Random.Range(0.7f, 1.5f), new Color(1f, 0.07f, 0.1f));
    }

    void OnDestroy() { if (wings != null) Destroy(wings); }
}

// Block skins. Alive: the ordinary blocks in the dusky plum and rose of a young queen's house. Risen: the same blocks
// burnt black, with red light in the cracks (more of it the more they are broken).
public static class EmpressSkins {
    static readonly Material[,,] made = new Material[2, 6, 3];
    static Texture2D cracks;

    public static Material Block(BlockMaterial m, int stage, bool risen) {
        if (m == BlockMaterial.Ice || m == BlockMaterial.Explosive || GameAssets.I == null) return null;
        int r = risen ? 1 : 0;
        if (made[r, (int)m, stage] != null) return made[r, (int)m, stage];
        Texture2D tex = TexKit.Block(m, stage);
        Material mat;
        if (m == BlockMaterial.Glass) mat = Mats.Transparent(risen ? new Color(0.5f, 0.05f, 0.08f, 0.9f) : new Color(1f, 0.62f, 0.72f, 0.95f), 0.93f, tex);
        else if (!risen) mat = Mats.LitTex(tex, m == BlockMaterial.Wood ? new Color(0.5f, 0.3f, 0.33f) : m == BlockMaterial.Metal ? new Color(0.72f, 0.6f, 0.66f) : new Color(0.83f, 0.68f, 0.75f), 0.22f);
        else {
            mat = new Material(GameAssets.I.litEmissive) { name = "Death Empress " + m + " " + stage };
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", new Color(0.2f, 0.15f, 0.17f));
            mat.SetTexture("_EmissionMap", Cracks);
            mat.SetColor("_EmissionColor", new Color(2.2f, 0.07f, 0.12f) * (0.65f + 0.55f * stage));
            mat.SetFloat("_Smoothness", 0.3f);
        }
        return made[r, (int)m, stage] = mat;
    }

    static Texture2D Cracks {
        get {
            if (cracks != null) return cracks;
            const int S = 256;
            Color[] px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++) {
                    float u = x / (float)S, v = y / (float)S;
                    float w = TexKit.Fbm(u * 6f, v * 6f, 6, 71, 3) * 0.16f;
                    float n = 1f - Mathf.Abs(TexKit.Fbm((u + w) * 4f, (v + w) * 4f, 4, 72, 3) * 2f - 1f);
                    float k = Mathf.Pow(Mathf.Clamp01(n), 46f) * Mathf.Clamp01((TexKit.Fbm(u * 3f, v * 3f, 3, 73, 2) - 0.36f) * 4f);
                    px[y * S + x] = new Color(k, k, k, 1f);
                }
            cracks = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = "Empress cracks", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
            cracks.SetPixels(px);
            cracks.Apply(true, true);
            return cracks;
        }
    }
}

// Her fortress: slim dark spires on the turrets, candles on the walls, a rose-red star of five points as the emblem.
// FortressDecor has already placed the team flag and banners.
public static class EmpressDecor {
    public static void Apply(Fortress f) {
        FortressPlan plan = f.blueprint as FortressPlan;
        if (plan != null && f.blocks.Count == plan.blocks.Count)
            foreach (DecorAnchor a in plan.decor) {
                Block host = a.block >= 0 && a.block < f.blocks.Count ? f.blocks[a.block] : null;
                if (host == null) continue;
                if (a.kind == DecorKind.TurretRoof) Spire(host, a.local);
                else if (a.kind == DecorKind.Torch) Candles(host.transform, a.local);
                else if (a.kind == DecorKind.Shield) Emblem(host.transform, a.local);
            }
        EmpressSounds.WarmUp();        // an Empress is in this battle: get her sounds ready
        VoidRealm.Preload();           // ...her music, and the icons of what she may become
        IconRenderer.Portrait(HeroClass.DeathEmpress);
        IconRenderer.Cutout(HeroClass.DeathEmpress);
        for (int i = 0; i < 4; i++) IconRenderer.Weapon(WeaponDefs.ForClass(HeroClass.DeathEmpress, i).id);
    }

    static void Spire(Block turret, Vector3 at) {
        Transform root = EmpressKit.Pivot("Spire", turret.transform, at);
        float r = 0.5f * Mathf.Min(turret.size.x, turret.size.z) * 1.15f;
        Material slate = Mats.Lit(new Color(0.2f, 0.11f, 0.15f), 0.4f), silver = Mats.Lit(new Color(0.8f, 0.82f, 0.88f), 0.8f, 0.8f);
        ModelKit.MeshPart(root, WorldMeshes.Frustum(8, r, 0f, 1.5f), Vector3.zero, Vector3.one, slate);
        ModelKit.MeshPart(root, WorldMeshes.Frustum(8, r + 0.05f, r + 0.03f, 0.06f), Vector3.zero, Vector3.one, silver);
        Transform flag = turret.transform.Find("Flag");
        if (flag != null) flag.localPosition = at + Vector3.up * 1.2f;
    }

    static void Candles(Transform host, Vector3 at) {
        Transform root = EmpressKit.Pivot("Candles", host, at + new Vector3(0f, 0f, -0.1f));
        Material wax = Mats.Lit(new Color(0.93f, 0.88f, 0.8f), 0.4f);
        for (int k = -1; k <= 1; k++) {
            float h = k == 0 ? 0.24f : 0.16f;
            ModelKit.MeshPart(root, WorldMeshes.Frustum(6, 0.03f, 0.028f, h), new Vector3(k * 0.09f, 0f, 0f), Vector3.one, wax);
            ModelKit.MeshPart(root, WorldMeshes.Ball(0.024f), new Vector3(k * 0.09f, h + 0.035f, 0f), new Vector3(0.8f, 1.7f, 0.8f), Mats.Emissive(new Color(1f, 0.7f, 0.3f), new Color(3f, 1.7f, 0.6f)));
        }
    }

    static void Emblem(Transform host, Vector3 at) {
        Transform root = EmpressKit.Pivot("Star", host, at + new Vector3(0f, 0.06f, -0.03f));
        Material silver = Mats.Lit(new Color(0.75f, 0.76f, 0.82f), 0.75f, 0.7f);
        Vector3 Tip(int k) { float a = (90f + k * 144f) * Mathf.Deg2Rad; return new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.2f; }
        for (int k = 0; k < 5; k++) EmpressKit.Rod(root, Tip(k), Tip(k + 1), 0.012f, 0.012f, silver);
        for (int k = 0; k < 16; k++) {
            float a = k * 22.5f * Mathf.Deg2Rad, b = a + 22.5f * Mathf.Deg2Rad;
            EmpressKit.Rod(root, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.21f, new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0f) * 0.21f, 0.013f, 0.013f, silver);
        }
    }
}
