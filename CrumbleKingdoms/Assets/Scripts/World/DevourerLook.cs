using System.Collections.Generic;
using UnityEngine;

// The Devourer: a starving child in a hood much too big, an empty bowl in one hand, an iron collar with the rest of a chain.
// Under the hood there is no face, only a mouth. He grows with everything he eats (DevourerBody.Show); after the last light
// in the sky he stays what he has become (Risen). Same rig contract as CommanderModel (see EmpressLook.Frame).
public static class DevourerLook {
    static readonly Color Skin = new Color(0.62f, 0.56f, 0.52f), Wood = new Color(0.34f, 0.2f, 0.11f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register() { ClassLooks.Register(HeroClass.Devourer, Build, DevourerSkins.Block, DevourerDecor.Apply); }

    public static CommanderRig Build(Color team, int facing, Transform parent) {
        CommanderRig rig = EmpressLook.Frame(parent, facing, 1f, Vector3.zero, out CommanderIdle idle, out Transform offArm);
        DevourerBody life = rig.gameObject.AddComponent<DevourerBody>();
        Material cloth = life.Cloth(new Color(0.15f, 0.12f, 0.115f)), dark = life.Cloth(new Color(0.085f, 0.07f, 0.07f)), skin = Mats.Lit(Skin, 0.25f), nail = Mats.Lit(new Color(0.13f, 0.1f, 0.1f), 0.5f);
        Material iron = DevourerKit.Iron, black = Mats.Unlit(Color.black), accent = Mats.Lit(team, 0.3f);
        Transform t = idle.torso, h = rig.head;
        Vector3 turn = new Vector3(0f, 15f, 0f);

        // legs like sticks, bare feet
        for (int s = -1; s <= 1; s += 2) {
            Part(rig.body, WorldMeshes.Frustum(6, 0.026f, 0.034f, 0.34f), new Vector3(s * 0.085f, 0.03f, 0f), Vector3.one, skin);
            Part(rig.body, WorldMeshes.Ball(0.038f), new Vector3(s * 0.085f, 0.19f, -0.01f), Vector3.one, skin);
            Part(rig.body, WorldMeshes.Ball(0.055f), new Vector3(s * 0.09f, 0.03f, -0.035f), new Vector3(0.85f, 0.5f, 1.6f), skin);
        }
        // the rag: hangs from the shoulders, torn below; a rope round nothing of a waist, a patch in the player's colour
        Part(t, WorldMeshes.Frustum(14, 0.31f, 0.165f, 0.46f), new Vector3(0f, 0.17f, 0.01f), new Vector3(1f, 1f, 0.85f), cloth, turn);
        Part(t, WorldMeshes.Frustum(14, 0.16f, 0.215f, 0.28f), new Vector3(0f, 0.6f, 0f), new Vector3(1f, 1f, 0.82f), cloth, turn);
        Part(t, WorldMeshes.Frustum(14, 0.24f, 0.1f, 0.1f), new Vector3(0f, 0.85f, 0f), new Vector3(1f, 1f, 0.85f), dark, turn);
        Part(t, DevourerKit.Ring, new Vector3(0f, 0.615f, 0f), new Vector3(0.36f, 0.31f, 0.4f), Mats.Lit(new Color(0.45f, 0.36f, 0.22f), 0.1f), new Vector3(90f, 0f, 0f));
        Part(t, PrimitiveType.Cube, new Vector3(-0.1f, 0.44f, -0.212f), new Vector3(0.11f, 0.12f, 0.012f), accent, new Vector3(-13f, 12f, 7f));
        // the collar, and what is left of the chain, down to the ground behind him
        Part(t, DevourerKit.Ring, new Vector3(0f, 0.93f, -0.01f), new Vector3(0.34f, 0.34f, 0.95f), iron, new Vector3(84f, 0f, 0f));
        Transform chain = EmpressKit.Pivot("Chain", t, new Vector3(0.02f, 0.9f, -0.18f));
        life.chain = chain;
        for (int i = 0; i < 9; i++) {
            float k = i / 8f;
            Vector3 at = new Vector3(-0.16f * k * k - 0.36f * Mathf.Max(0f, k - 0.75f) * 4f * 0.25f, -0.82f * Mathf.Min(1f, k * 1.22f), -0.1f - 0.05f * Mathf.Sin(k * 3f));
            Part(chain, DevourerKit.Link, at, Vector3.one * 0.13f, iron, new Vector3(0f, i % 2 == 0 ? 20f : 110f, k * -24f));
        }

        Limb(rig.armPivot, dark, skin, nail, life);
        Limb(offArm, dark, skin, nail, life);
        // the bowl
        Transform bowl = EmpressKit.Pivot("Bowl", offArm, new Vector3(0.02f, -0.55f, -0.1f), new Vector3(0f, 0f, 12f));
        Part(bowl, WorldMeshes.Frustum(14, 0.07f, 0.145f, 0.085f), new Vector3(0f, -0.03f, 0f), Vector3.one, Mats.Lit(Wood, 0.2f));
        Part(bowl, WorldMeshes.Frustum(14, 0.128f, 0.128f, 0.004f), new Vector3(0f, 0.054f, 0f), Vector3.one, black);
        life.bowl = bowl;

        // the hood: far too big, a peak falling back; inside it black, and the mouth
        Part(h, MeshKit.Rock(0.262f, 0, 0f, 2), new Vector3(0f, 0.225f, 0.035f), new Vector3(1f, 1.1f, 1f), dark);
        Part(h, WorldMeshes.Frustum(12, 0.2f, 0.01f, 0.42f), new Vector3(0f, 0.31f, 0.1f), Vector3.one, dark, new Vector3(52f, 0f, 0f));
        Part(h, DevourerKit.Ring, new Vector3(0f, 0.215f, -0.165f), new Vector3(0.47f, 0.53f, 1.5f), dark, new Vector3(-7f, 0f, 0f));
        Part(h, MeshKit.Rock(0.205f, 0, 0f, 2), new Vector3(0f, 0.215f, -0.125f), new Vector3(0.95f, 1.07f, 0.66f), black);
        for (int s = -1; s <= 1; s += 2) Part(h, WorldMeshes.Frustum(6, 0.02f, 0.075f, 0.26f), new Vector3(s * 0.185f, -0.09f, -0.08f), Vector3.one, dark, new Vector3(0f, 0f, s * 6f));
        life.Teeth(EmpressKit.Pivot("Mouth", h, new Vector3(0f, 0.165f, -0.262f)));

        rig.renderers = rig.GetComponentsInChildren<MeshRenderer>(true);
        life.rig = rig;
        life.figure = rig.body.parent;
        life.Show(0f, true);
        return rig;
    }

    // An arm too long for him: bone, an elbow, long fingers.
    static void Limb(Transform pivot, Material cloth, Material skin, Material nail, DevourerBody life) {
        Part(pivot, WorldMeshes.Frustum(8, 0.095f, 0.06f, 0.15f), new Vector3(0f, -0.13f, 0f), Vector3.one, cloth);
        Part(pivot, WorldMeshes.Frustum(6, 0.026f, 0.032f, 0.22f), new Vector3(0f, -0.29f, 0f), Vector3.one, skin);
        Part(pivot, WorldMeshes.Ball(0.037f), new Vector3(0f, -0.28f, 0f), Vector3.one, skin);
        Part(pivot, WorldMeshes.Frustum(6, 0.021f, 0.03f, 0.2f), new Vector3(0f, -0.47f, 0f), Vector3.one, skin);
        Transform hand = EmpressKit.Pivot("Fingers", pivot, new Vector3(0f, -0.47f, 0f));
        Part(hand, WorldMeshes.Ball(0.042f), new Vector3(0f, -0.02f, 0f), new Vector3(1f, 1.1f, 0.6f), skin);
        for (int k = -1; k <= 2; k++) {
            Vector3 a = new Vector3((k - 0.5f) * 0.024f, -0.045f, 0f), b = a + new Vector3((k - 0.5f) * 0.02f, -0.085f, -0.012f);
            EmpressKit.Rod(hand, a, b, 0.012f, 0.009f, skin);
            EmpressKit.Rod(hand, b, b + new Vector3((k - 0.5f) * 0.008f, -0.05f, 0.02f), 0.009f, 0.001f, nail);
        }
        life.hands.Add(hand);
    }

    static GameObject Part(Transform parent, Mesh mesh, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default) { return ModelKit.MeshPart(parent, mesh, pos, scale, m, euler); }
    static GameObject Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default) { return ModelKit.Part(parent, type, pos, scale, m, euler); }
}

// How much of him there is. 0 = the child, 1 = as much as a hood can hold.
public class DevourerBody : MonoBehaviour {
    public const float Small = 0.76f, Big = 1.22f, Size = 0.235f;
    public CommanderRig rig;
    public Transform figure, chain, bowl;
    public readonly List<Transform> hands = new List<Transform>();
    readonly List<Material> cloth = new List<Material>();
    readonly List<Transform> upper = new List<Transform>(), lower = new List<Transform>();
    Transform mouth, maw;
    Material glow;
    float want, now, chew;
    public float gape;                                    // 0..1, wanted: opens his mouth
    public float jut;                                     // metres his teeth stand out (when something is between them)
    float gapeNow;
    Commander owner;
    TitanBody risen;

    public Material Cloth(Color c) {
        Material m = DevourerKit.NewMat("Cloak");
        m.SetColor("_Color", c);
        if (cloth.Count == 0) m.SetFloat("_Ragged", 0f);   // only the long rag is torn
        cloth.Add(m);
        return m;
    }

    public void Teeth(Transform at) {
        mouth = at;
        Material tooth = Mats.Lit(DevourerKit.Bone, 0.45f);
        glow = DevourerKit.NewMat("Ray");
        glow.SetFloat("_Kind", 6f);
        glow.SetColor("_Color", new Color(1.2f, 0.5f, 0.14f));
        maw = CathedralKit.Quad(mouth, "Maw", new Vector3(0f, 0f, 0.03f), new Vector2(0.24f, 0.14f), glow).transform;
        for (int s = 0; s < 2; s++) {
            Transform row = EmpressKit.Pivot(s == 0 ? "Upper teeth" : "Lower teeth", mouth, Vector3.zero);
            (s == 0 ? upper : lower).Add(row);
            float d = s == 0 ? -1f : 1f;
            for (int i = -4; i <= 4 - s; i++) {                                   // the lower ones stand in the gaps of the upper
                float k = i + 0.5f * s, x = k * 0.027f, bend = 0.045f * (k * k / 16f);
                EmpressKit.Rod(row, new Vector3(x, bend - d * 0.012f, 0.02f * (k * k / 16f)), new Vector3(x * 0.96f, bend + d * (i % 2 == 0 ? 0.058f : 0.038f), -0.004f), 0.0135f, 0.001f, tooth);
            }
        }
    }

    // 0..1; quietly = at once.
    public void Show(float grown, bool quietly = false) {
        want = Mathf.Clamp01(grown);
        if (quietly) { now = want; Apply(); }
    }
    public void Chew() { chew = 0.9f; }
    public float Grown => now;
    public Vector3 Mouth => risen != null ? risen.Mouth : mouth.position;
    public bool Risen => risen != null;

    void Start() { owner = GetComponentInParent<Commander>(); }

    // After the scene: the giant, as large as a commander may be. The child's parts are put away, not thrown away.
    public void Rise() {
        if (risen != null) return;
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true)) r.enabled = false;
        risen = TitanBody.Create(figure, false, Size);
        risen.transform.localPosition = new Vector3(0f, 0.5f, -1.35f);             // a step in front of his walls
        ModelKit.SetLayer(risen.gameObject, gameObject.layer);
        risen.gape = 0.5f;
        rig.renderers = new Renderer[0];
        figure.localScale = Vector3.one;
    }

    void Update() {
        float dt = Time.deltaTime;
        if (risen != null) {
            bool dead = owner != null && !owner.IsAlive;
            risen.gape = Mathf.Lerp(0.35f, 1f, gape);
            risen.pitch = dead ? 45f : 0f;
            risen.haloPower = Mathf.MoveTowards(risen.haloPower, dead ? 0f : 1.1f, dt);
            float arm = rig.Arm * Mathf.Deg2Rad;                     // the throwing arm aims and throws with the rig
            Vector3 d = new Vector3(Mathf.Sin(arm), -Mathf.Cos(arm), 0f);
            risen.arms[1].reach = risen.arms[1].shoulder + d * 6.2f + Vector3.back * 1.6f;
            risen.arms[1].speed = 24f;
            risen.Pose(dt);
            if (!HollowLight.Taken) HollowLight.Set(Vector3.zero, -999f, risen, Size, 0f, 0f, 1f, 0f);
            return;
        }
        if (Mathf.Abs(now - want) > 0.001f) now = Mathf.MoveTowards(now, want, dt * 0.35f);
        chew = Mathf.Max(0f, chew - dt);
        gapeNow = Mathf.Lerp(gapeNow, chew > 0f ? 0.5f + 0.5f * Mathf.Sin(chew * 30f) : gape, 1f - Mathf.Exp(-18f * dt));
        Apply();
    }

    void Apply() {
        if (figure == null) return;
        figure.localScale = Vector3.one * Mathf.Lerp(Small, Big, now);
        foreach (Material m in cloth) m.SetFloat("_Eaten", now);
        float wide = Mathf.Lerp(0.8f, 1.55f, now), open = 0.016f + 0.02f * now + gapeNow * Mathf.Lerp(0.05f, 0.1f, now);
        mouth.localScale = new Vector3(wide, Mathf.Lerp(0.9f, 1.3f, now), 1f);
        upper[0].localPosition = new Vector3(0f, open, -jut);
        lower[0].localPosition = new Vector3(0f, -open, -jut);
        glow.SetFloat("_Alpha", 0.15f + 0.7f * now + 0.5f * gapeNow);
        maw.localScale = new Vector3(0.26f, 0.06f + open * 2.6f, 1f);
        foreach (Transform h in hands) h.localScale = Vector3.one * Mathf.Lerp(1f, 1.9f, now);
    }

    void OnDestroy() { foreach (Material m in cloth) Destroy(m); if (glow != null) Destroy(glow); }
}

// His house: what is left of one. The ordinary blocks, starved of their colour.
public static class DevourerSkins {
    static readonly Dictionary<int, Material> made = new Dictionary<int, Material>();

    public static Material Block(BlockMaterial m, int stage) {
        if (m == BlockMaterial.Ice || m == BlockMaterial.Explosive || GameAssets.I == null) return null;
        int key = (int)m * 4 + stage;
        if (made.TryGetValue(key, out Material mat) && mat != null) return mat;
        Texture2D tex = TexKit.Block(m, stage);
        if (m == BlockMaterial.Glass) mat = Mats.Transparent(new Color(0.75f, 0.62f, 0.45f, 0.95f), 0.9f, tex);
        else mat = Mats.LitTex(tex, m == BlockMaterial.Wood ? new Color(0.42f, 0.34f, 0.29f) : m == BlockMaterial.Metal ? new Color(0.56f, 0.48f, 0.42f) : new Color(0.6f, 0.54f, 0.49f), 0.12f);
        return made[key] = mat;
    }
}

// Gnawed ribs on the turrets, empty bowls for shields, broken chains where others have torches.
public static class DevourerDecor {
    public static void Apply(Fortress f) {
        FortressPlan plan = f.blueprint as FortressPlan;
        if (plan != null && f.blocks.Count == plan.blocks.Count)
            foreach (DecorAnchor a in plan.decor) {
                Block host = a.block >= 0 && a.block < f.blocks.Count ? f.blocks[a.block] : null;
                if (host == null) continue;
                if (a.kind == DecorKind.TurretRoof) Ribs(host, a.local);
                else if (a.kind == DecorKind.Torch) Hang(host.transform, a.local);
                else if (a.kind == DecorKind.Shield) Bowl(host.transform, a.local);
            }
        if (BattleManager.I == null) return;                  // the menu's backdrop: looks only
        DevourerHunger.Open(f);
        DevourerSounds.WarmUp();
        DevourerSong.Preload();
    }

    static void Ribs(Block turret, Vector3 at) {
        Transform root = EmpressKit.Pivot("Ribs", turret.transform, at);
        Material bone = Mats.Lit(new Color(0.74f, 0.67f, 0.54f), 0.3f);
        float r = 0.5f * Mathf.Min(turret.size.x, turret.size.z);
        for (int k = 0; k < 3; k++)
            for (int s = -1; s <= 1; s += 2) {
                Vector3 p = new Vector3(s * r * 0.95f, 0f, (k - 1) * r * 0.6f), q = p + new Vector3(s * 0.16f, 0.55f - 0.06f * k, 0f), e = new Vector3(s * 0.1f, 1.12f - 0.1f * k, p.z);
                EmpressKit.Rod(root, p, q, 0.075f, 0.06f, bone);
                EmpressKit.Rod(root, q, e, 0.06f, 0.008f, bone);
            }
        Transform flag = turret.transform.Find("Flag");
        if (flag != null) flag.localPosition = at + Vector3.up * 0.9f;
    }

    static void Hang(Transform host, Vector3 at) {
        Transform root = EmpressKit.Pivot("Broken chain", host, at + new Vector3(0f, 0.2f, -0.1f));
        for (int i = 0; i < 5; i++) ModelKit.MeshPart(root, DevourerKit.Link, new Vector3(0.012f * (i % 2), -0.115f * i, 0f), Vector3.one * 0.16f, DevourerKit.Rust, new Vector3(0f, i % 2 == 0 ? 15f : 105f, 4f * i));
    }

    static void Bowl(Transform host, Vector3 at) {
        Transform root = EmpressKit.Pivot("Empty bowl", host, at + new Vector3(0f, 0f, -0.04f), new Vector3(-90f, 0f, 0f));
        ModelKit.MeshPart(root, WorldMeshes.Frustum(16, 0.12f, 0.24f, 0.11f), Vector3.zero, Vector3.one, Mats.Lit(new Color(0.34f, 0.2f, 0.11f), 0.2f));
        ModelKit.MeshPart(root, WorldMeshes.Frustum(16, 0.215f, 0.215f, 0.004f), new Vector3(0f, 0.11f, 0f), Vector3.one, Mats.Unlit(Color.black));
    }
}
