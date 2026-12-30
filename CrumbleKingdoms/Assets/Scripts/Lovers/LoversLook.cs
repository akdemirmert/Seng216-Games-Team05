using System.Collections.Generic;
using UnityEngine;

// The Lovers as commanders. She is the moon of the Twins (TwinFigure), only that her moons have a face; he is a knight (Knight). One of them stands on the wall: the other
// one is far away until it matters (LoversRise). What they are together (HeroClass.LoversOne) is LoversTitan; here only a small statue of it, for the pictures.
public static class LoversLook {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register() {
        ClassLooks.Register(HeroClass.Lovers, (team, facing, parent) => Build(TwinFigure.Who.Moon, team, facing, parent), LoversHouse.Block, LoversHouse.Decorate);
        ClassLooks.Register(HeroClass.LoversHim, (team, facing, parent) => Build(TwinFigure.Who.Knight, team, facing, parent), LoversHouse.Block, LoversHouse.Decorate);
        ClassLooks.Register(HeroClass.LoversOne, BuildOne, LoversHouse.Block, LoversHouse.Decorate);
    }

    static CommanderRig Build(TwinFigure.Who who, Color team, int facing, Transform parent) {
        bool him = who == TwinFigure.Who.Knight;
        CommanderRig rig = EmpressLook.Frame(parent, facing, him ? 1.06f : 1f, Vector3.zero, out _, out _);
        rig.armRest = 12f;
        rig.girth = 0.42f;
        LoverBody b = rig.gameObject.AddComponent<LoverBody>();
        b.rig = rig;
        b.figure = TwinFigure.Create(rig.body.parent, who, Vector3.zero, 1f, team, true);
        rig.head.localPosition = b.figure.head.localPosition;
        b.Pose(0f, true);
        rig.renderers = rig.GetComponentsInChildren<MeshRenderer>(true);
        return rig;
    }

    static CommanderRig BuildOne(Color team, int facing, Transform parent) {
        CommanderRig rig = EmpressLook.Frame(parent, facing, 1f, Vector3.zero, out _, out _);
        LoversPair p = LoversPair.Create(rig.body.parent, team);
        p.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
        p.At(LoversDance.Portrait, 0f, true);
        rig.head.localPosition = new Vector3(0f, 1.38f, 0f);
        rig.renderers = rig.GetComponentsInChildren<MeshRenderer>(true);
        return rig;
    }
}

// Moves one of the two on the wall: the rig's arm moves the real one, and in that hand is what is selected.
[DefaultExecutionOrder(60)]
public class LoverBody : MonoBehaviour {
    // For each slot: where the thing points at rest and with the arm up (0 = up, -90 = at the enemy); where the hand is at rest.
    static readonly Vector2[] HerCarry = { new Vector2(-6f, -40f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(-16f, -58f) }, HisCarry = { new Vector2(16f, -48f), new Vector2(-7f, -84f), new Vector2(0f, 0f), new Vector2(0f, 0f) };
    static readonly Vector3[] HerHand = { new Vector3(0.31f, 0.64f, -0.24f), new Vector3(0.34f, 0.72f, -0.2f), new Vector3(0.29f, 0.6f, -0.26f), new Vector3(0.31f, 0.66f, -0.23f) }, HisHand = { new Vector3(0.5f, 0.62f, -0.24f), new Vector3(0.5f, 0.6f, -0.2f), new Vector3(0.36f, 0.68f, -0.36f), new Vector3(0.48f, 0.64f, -0.26f) };

    public CommanderRig rig;
    public TwinFigure figure;
    public bool free;                                    // a scene moves the figure
    public bool empty;                                   // nothing in the hand
    public WeaponId? holds;                              // what she or he holds; null = what is selected
    readonly Transform[] things = new Transform[4];
    Commander owner;
    int held = -1;
    float gone;

    public bool Him => figure.who == TwinFigure.Who.Knight;
    public Transform Thing => held >= 0 ? things[held] : null;

    void Start() { owner = GetComponentInParent<Commander>(); }
    void LateUpdate() { Pose(Time.deltaTime, false); }

    // It has just left the hand; the next one is there after so many seconds.
    public void Thrown(float seconds) { gone = seconds; }

    public void Pose(float dt, bool now) {
        TwinFigure f = figure;
        bool alive = owner == null || owner.IsAlive;
        HeroClass me = Him ? HeroClass.LoversHim : HeroClass.Lovers;
        WeaponId first = (WeaponId)((int)me * 4), id = holds ?? (owner != null && owner.fortress.HeroClass == me ? owner.fortress.SelectedWeapon.id : first);
        int want = Mathf.Clamp((int)id - (int)first, 0, 3);
        if (want != held) {
            if (held >= 0) things[held].gameObject.SetActive(false);
            held = want;
            if (things[held] == null) { things[held] = LoversArms.Build(f.transform, (WeaponId)((int)first + held)); ModelKit.SetLayer(things[held].gameObject, gameObject.layer); }
        }
        gone = Mathf.Max(0f, gone - dt);
        bool shown = !empty && gone <= 0f, parasol = shown && alive && !Him && held == 1;
        if (Thing.gameObject.activeSelf != shown) Thing.gameObject.SetActive(shown);
        Thing.localScale = Vector3.MoveTowards(now ? Vector3.one : Thing.localScale, shown ? Vector3.one : Vector3.zero, now ? 9f : dt * 5f);
        float deg = Mathf.Repeat(rig.Arm + 90f, 360f) - 90f, up = Mathf.InverseLerp(20f, 120f, deg);
        if (!free) {
            bool acts = alive && Mathf.Abs(deg - rig.armRest) > 6f;
            f.limp = f.shut = !alive;
            f.near.speed = acts ? 28f : 13f;
            f.far.speed = 13f;
            f.near.goal = acts ? f.Reach(f.near, parasol ? Mathf.Lerp(118f, 140f, Mathf.InverseLerp(60f, 158f, deg)) : Mathf.Min(deg, 158f), 0.97f, Mathf.Lerp(0.55f, 0.22f, up)) : (Him ? HisHand : HerHand)[held];
            f.far.goal = Him ? (Vector3?)null : held == 2 && !acts ? new Vector3(0.12f, 0.6f, -0.3f) : (Vector3?)null;
            f.yaw = acts ? -26f : -15f;
            f.nod = Mathf.DeltaAngle(0f, rig.head.localEulerAngles.x);
            f.tilt = Mathf.DeltaAngle(0f, rig.head.localEulerAngles.z);
        }
        if (now) f.Pose(0f, true);
        Vector2 c = (Him ? HisCarry : HerCarry)[held];
        Thing.localPosition = f.transform.InverseTransformPoint(f.Palm(f.near));
        Thing.localRotation = Quaternion.Euler(0f, Him && held == 2 ? -20f : 0f, alive ? Mathf.Lerp(c.x, c.y, up) : -110f);
        // her parasol: on her shoulder and open behind her head, or, with the hand up, over her head (the room in the castle is only 1.55 m wide)
        if (parasol) {
            float over = Mathf.InverseLerp(0.8f, 1.1f, Thing.localPosition.y);
            Thing.localRotation = Quaternion.Slerp(Quaternion.Euler(74f, 0f, 6f), Quaternion.Euler(0f, 0f, 15f), over);
            Thing.localPosition += Thing.localRotation * Vector3.up * Mathf.Lerp(0.07f, -0.1f, over);       // where along the stick she holds it
        }
        rig.armPivot.localPosition = f.Shoulder(1);
    }
}

// Two of them as tall as the sky, one space for both. Everything that moves them goes through here.
public class LoversPair : MonoBehaviour {
    public delegate void Steps(float t, out Stance her, out Stance him);
    public Dancer she, he;
    Steps doing;
    Stance herWas, himWas;
    float mixed = 1f;

    public static LoversPair Create(Transform parent, Color team) {
        LoversPair p = EmpressKit.Pivot("The Lovers", parent, Vector3.zero).gameObject.AddComponent<LoversPair>();
        p.she = Dancer.Create(p.transform, false, team);
        p.he = Dancer.Create(p.transform, true, team);
        p.she.other = p.he; p.he.other = p.she;
        p.she.smile = p.he.smile = 1f;
        return p;
    }

    // From whatever they are doing over into these steps.
    public void Go(Steps steps) { herWas = she.now; himWas = he.now; mixed = doing == null ? 1f : 0f; doing = steps; }

    public void Run(float t, float dt, bool atOnce = false) {
        doing(t, out Stance her, out Stance him);
        if (atOnce) mixed = 1f;
        mixed = Mathf.Min(1f, mixed + dt / 0.34f);
        if (mixed < 1f) {
            float k = Mathf.SmoothStep(0f, 1f, mixed);
            herWas.yaw = her.yaw + Mathf.DeltaAngle(her.yaw, herWas.yaw); himWas.yaw = him.yaw + Mathf.DeltaAngle(him.yaw, himWas.yaw);
            her = Stance.Mix(herWas, her, k); him = Stance.Mix(himWas, him, k);
        }
        she.now = her; he.now = him;
        she.gathered = 0f;
        he.Pose(dt, atOnce); she.Pose(dt, atOnce);           // her gown makes room for his legs
    }

    public void At(Steps steps, float t, bool atOnce, float dt = 0f) {
        steps(t, out she.now, out he.now);
        she.gathered = steps == LoversDance.Whole ? LoversDance.Gathered(t) : 0f;
        he.Pose(dt, atOnce);
        she.Pose(dt, atOnce);
    }
}

// Their fortress: white stone and rosewood, a crescent and a star on every tower, roses on the walls.
public static class LoversHouse {
    static readonly Dictionary<int, Material> made = new Dictionary<int, Material>();

    public static Material Block(BlockMaterial m, int stage) {
        if (m == BlockMaterial.Ice || m == BlockMaterial.Explosive || GameAssets.I == null) return null;
        int key = (int)m * 4 + stage;
        if (made.TryGetValue(key, out Material mat) && mat != null) return mat;
        Texture2D tex = TexKit.Block(m, stage);
        if (m == BlockMaterial.Glass) mat = Mats.Transparent(new Color(1f, 0.72f, 0.82f, 0.9f), 0.95f, tex);
        else mat = Mats.LitTex(tex, m == BlockMaterial.Wood ? new Color(0.72f, 0.36f, 0.42f) : m == BlockMaterial.Metal ? new Color(0.72f, 0.8f, 1f) : new Color(0.93f, 0.92f, 1f), 0.25f);
        return made[key] = mat;
    }

    public static Material Heaven(float kind, float wide = 1.78f, bool add = false) {
        Material m = new Material(Resources.Load<Shader>("Lovers/Heaven")) { name = "Heaven" };
        m.SetFloat("_Kind", kind);
        m.SetFloat("_Long", wide);
        if (add) { m.SetFloat("_Dst", 1f); m.renderQueue = 3000; }
        return m;
    }

    // Space on the inside of a bowl round `at`, so that no edge of it shows wherever the camera turns. per: how many degrees one picture of it is high.
    public static GameObject Vault(Transform parent, Vector3 at, float radius, float per, Material m) {
        const int rings = 14, around = 40;
        const float widest = 135f;
        Vector3[] v = new Vector3[rings * (around + 1) + 1];
        Vector2[] uv = new Vector2[v.Length];
        int[] tri = new int[(rings * 2 - 1) * around * 3];
        v[0] = Vector3.forward; uv[0] = Vector2.one * 0.5f;
        int n = 0;
        for (int i = 0; i < rings; i++)
            for (int j = 0; j <= around; j++) {
                float off = widest * (i + 1f) / rings, a = j * Mathf.PI * 2f / around;
                Vector2 way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                int k = 1 + i * (around + 1) + j;
                v[k] = (Vector3)(way * Mathf.Sin(off * Mathf.Deg2Rad)) + Vector3.forward * Mathf.Cos(off * Mathf.Deg2Rad);
                uv[k] = Vector2.one * 0.5f + way * off / per;
                if (j == around) continue;
                if (i == 0) { tri[n++] = 0; tri[n++] = k + 1; tri[n++] = k; continue; }
                int b = k - around - 1;
                tri[n++] = b; tri[n++] = b + 1; tri[n++] = k; tri[n++] = k; tri[n++] = b + 1; tri[n++] = k + 1;
            }
        Mesh mesh = new Mesh { name = "Vault", vertices = v, uv = uv, triangles = tri };
        mesh.RecalculateBounds();
        GameObject go = ModelKit.MeshPart(parent, mesh, at, Vector3.one * radius, m, default, "Space");
        CathedralKit.Plain(go);
        return go;
    }

    public static void Decorate(Fortress f) {
        FortressPlan plan = f.blueprint as FortressPlan;
        if (plan != null && f.blocks.Count == plan.blocks.Count)
            foreach (DecorAnchor a in plan.decor) {
                Block host = a.block >= 0 && a.block < f.blocks.Count ? f.blocks[a.block] : null;
                if (host == null) continue;
                if (a.kind == DecorKind.TurretRoof) Roof(host, a.local);
                else if (a.kind == DecorKind.Torch) Lamp(host.transform, a.local);
                else if (a.kind == DecorKind.Shield) Wreath(host.transform, a.local);
            }
        if (f.HeroClass == HeroClass.LoversOne) LoversTitan.Create(f);
        if (BattleManager.I != null) Runner.Run(LoversSounds.WarmUp());
        IconRenderer.Portrait(HeroClass.LoversOne);
        IconRenderer.Cutout(HeroClass.LoversOne);
        for (int i = 0; i < 4; i++) IconRenderer.Weapon(WeaponDefs.ForClass(HeroClass.LoversOne, i).id);
    }

    static void Roof(Block turret, Vector3 at) {
        Transform root = EmpressKit.Pivot("Roof", turret.transform, at);
        float w = Mathf.Min(turret.size.x, turret.size.z);
        ModelKit.MeshPart(root, WorldMeshes.Frustum(10, w * 0.56f, 0.03f, 0.72f), Vector3.zero, Vector3.one, Mats.Lit(new Color(0.14f, 0.17f, 0.46f), 0.45f));
        ModelKit.MeshPart(root, WorldMeshes.Frustum(10, w * 0.59f, w * 0.57f, 0.06f), Vector3.zero, Vector3.one, TwinsKit.SilverMetal);
        LoversKit.Aydede(root, new Vector3(0.02f, 0.93f, 0f), 0.22f);
        Transform flag = turret.transform.Find("Flag");
        if (flag != null) flag.localPosition = at + Vector3.up * 1.2f;
    }

    static void Lamp(Transform host, Vector3 at) {
        Transform root = EmpressKit.Pivot("Lamp", host, at + new Vector3(0f, 0f, -0.12f));
        EmpressKit.Rod(root, new Vector3(0f, 0.2f, 0.1f), new Vector3(0f, 0.2f, -0.06f), 0.014f, 0.014f, TwinsKit.SilverMetal);
        EmpressKit.Rod(root, new Vector3(0f, 0.2f, -0.06f), new Vector3(0f, 0.12f, -0.06f), 0.006f, 0.006f, TwinsKit.SilverMetal);
        ModelKit.MeshPart(root, LoversKit.Star5(), new Vector3(0f, 0.02f, -0.06f), Vector3.one * 0.12f, Mats.Emissive(new Color(1f, 0.85f, 0.5f), new Color(2f, 1.25f, 0.45f)));
    }

    static void Wreath(Transform host, Vector3 at) {
        Transform root = EmpressKit.Pivot("Wreath", host, at + new Vector3(0f, 0f, -0.04f));
        Material leaf = Mats.Lit(new Color(0.13f, 0.42f, 0.24f), 0.3f);
        for (int i = 0; i < 14; i++) { float a = i * 360f / 14f; ModelKit.MeshPart(root, WorldMeshes.Ball(0.07f), Quaternion.Euler(0f, 0f, a) * new Vector3(0f, 0.25f, 0f), new Vector3(1.35f, 0.6f, 0.45f), leaf, new Vector3(0f, 0f, a + (i % 2 == 0 ? 26f : -26f))); }
        for (int i = 0; i < 5; i++) LoversArms.Bloom(root, Quaternion.Euler(0f, 0f, 72f * i + 18f) * new Vector3(0f, 0.25f, 0f) + Vector3.back * 0.04f, 0.075f).localRotation = Quaternion.Euler(-90f, 0f, 0f);
        ModelKit.MeshPart(root, LoversArms.Heart(), new Vector3(0f, -0.01f, -0.03f), Vector3.one * 0.11f, Mats.Emissive(new Color(1f, 0.4f, 0.5f), new Color(0.4f, 0.05f, 0.12f), 0.6f));
    }
}
