using System.Collections.Generic;
using UnityEngine;

// The Twins: the same girl twice, one of the sun, one of the moon (TwinFigure), hand in hand. Same rig contract as CommanderModel (see EmpressLook.Frame):
// whatever moves the rig's arm moves the arm of the one whose turn it is. Their other self (HeroClass.Eclipse) is EclipseTitan; here only a small statue of her, for the pictures.
public static class TwinsLook {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register() {
        ClassLooks.Register(HeroClass.Twins, Build, TwinsHouse.Block, TwinsHouse.Decorate);
        ClassLooks.Register(HeroClass.Eclipse, BuildEclipse, TwinsHouse.Block, TwinsHouse.Decorate);
    }

    public static CommanderRig Build(Color team, int facing, Transform parent) {
        CommanderRig rig = EmpressLook.Frame(parent, facing, 1f, Vector3.zero, out _, out _);
        rig.armRest = 12f;
        rig.girth = 0.64f;
        rig.head.localPosition = new Vector3(0f, 0.94f, 0f);
        TwinsBody b = rig.gameObject.AddComponent<TwinsBody>();
        b.rig = rig;
        b.sun = TwinFigure.Create(rig.body.parent, TwinFigure.Who.Sun, Vector3.zero, 1f, team);
        b.moon = TwinFigure.Create(rig.body.parent, TwinFigure.Who.Moon, Vector3.zero, 1f, team);
        b.Pose(0f, true);
        rig.renderers = rig.GetComponentsInChildren<MeshRenderer>(true);
        return rig;
    }

    public static CommanderRig BuildEclipse(Color team, int facing, Transform parent) {
        CommanderRig rig = EmpressLook.Frame(parent, facing, 1f, Vector3.zero, out _, out _);
        TwinFigure f = TwinFigure.Create(rig.body, TwinFigure.Who.Eclipse, Vector3.zero, 1f, team);
        f.near.goal = new Vector3(0.3f, 1.0f, -0.16f);
        f.far.goal = new Vector3(-0.3f, 1.0f, -0.16f);
        f.Pose(0f, true);
        EclipseWings.Create(f.transform, true);
        rig.head.localPosition = new Vector3(0f, 1.232f, 0f);
        rig.renderers = rig.GetComponentsInChildren<MeshRenderer>(true);
        return rig;
    }
}

// Two girls and one rig. The sun stands on the left of the screen, the moon on the right, whichever way they fight.
public class TwinsBody : MonoBehaviour {
    const float Apart = 0.31f;
    public CommanderRig rig;
    public TwinFigure sun, moon;
    public bool moonsTurn, free, asleep;       // free = a scene moves them, asleep = they dream the woman of the eclipse
    Commander owner;
    Fortress place;
    float step, turned;

    public TwinFigure Active => moonsTurn ? moon : sun;

    void Start() { owner = GetComponentInParent<Commander>(); place = owner != null ? owner.fortress : null; }

    // Where one of them stands when nothing happens, in the rig's own space (mirrored with it).
    public float Side(TwinFigure f) { return (f == sun ? -Apart : Apart) * Mathf.Sign(transform.localScale.x); }

    void LateUpdate() { Pose(Time.deltaTime, false); }

    // The one who throws stands on the enemy's side: if she does not, they change places first, round each other. They let go of each other's hand only for that.
    public void Pose(float dt, bool now) {
        if (free) return;
        bool alive = owner == null || owner.IsAlive, aiming = place != null && BattleManager.I != null && BattleManager.I.State == BattleState.Aiming && BattleManager.I.Current == place;
        if (aiming) moonsTurn = place.selectedSlot >= 2;
        float deg = Mathf.Repeat(rig.Arm + 90f, 360f) - 90f;                     // -90 .. 270
        bool acts = alive && !asleep && Mathf.Abs(deg - rig.armRest) > 6f;
        step = now ? 0f : Mathf.MoveTowards(step, acts ? 1f : 0f, dt * 6f);
        turned = Mathf.MoveTowards(now ? 0f : turned, alive && !asleep && (acts || aiming) && Side(Active) < 0f ? 1f : 0f, dt * 2.8f);
        float round = Mathf.SmoothStep(0f, 1f, turned) * Mathf.PI, forward = Mathf.SmoothStep(0f, 1f, step);
        foreach (TwinFigure f in new[] { sun, moon }) {
            bool active = f == Active;
            float x = Side(f) * Mathf.Cos(round), z = (active ? -0.3f : 0.3f) * Mathf.Sin(round);
            Vector3 at = new Vector3(x, asleep ? 0.12f + 0.03f * Mathf.Sin(Time.time * 1.3f + x) : 0f, z - (active ? 0.12f * forward : 0f));
            f.transform.localPosition = at;
            TwinFigure.Arm inner = x < 0f ? f.near : f.far;
            f.limp = !alive;
            f.shut = !alive || asleep;
            f.near.goal = f.far.goal = null;
            f.near.speed = f.far.speed = 14f;
            f.yaw = x < 0f ? -24f : -6f;
            f.look = active || step < 0.3f ? 0f : -18f;                                               // the other one watches her
            f.nod = asleep ? 14f : Mathf.DeltaAngle(0f, rig.head.localEulerAngles.x);
            f.tilt = asleep ? 6f * Mathf.Sign(x) : Mathf.DeltaAngle(0f, rig.head.localEulerAngles.z);
            if (!alive) continue;
            if (Mathf.Abs(Mathf.Cos(round)) > 0.9f) inner.goal = new Vector3(-Mathf.Sign(x) * (Mathf.Abs(x) - 0.04f), asleep ? 0.61f : 0.58f, -0.1f);     // hand in hand
            if (active && acts && Mathf.Cos(round) * Side(f) > 0f) {
                f.near.speed = 30f;
                f.near.goal = f.Reach(f.near, Mathf.Min(deg, 150f), 0.97f, deg > 120f ? 0.35f : 0.2f);
                f.yaw = deg > 200f ? 4f : -26f;
            }
        }
        rig.armPivot.localPosition = Active.transform.localPosition + Active.Shoulder(1);
    }

    // For a picture of the two: cheek to cheek, so that both fit into it.
    public void Close() {
        free = true;
        foreach (TwinFigure f in new[] { sun, moon }) {
            float x = Side(f);
            f.transform.localPosition = new Vector3(x * 0.68f, f == sun ? 0f : -0.02f, f == sun ? 0f : 0.1f);
            f.yaw = -12f - 10f * Mathf.Sign(x);
            f.tilt = 7f * Mathf.Sign(x);
            f.Pose(0f, true);
        }
    }

    // The arm on this side of the screen (-1 left, 1 right).
    public TwinFigure.Arm Hand(TwinFigure g, float side) { return side * Mathf.Sign(transform.localScale.x) > 0f ? g.near : g.far; }

    // Fetching sun and moon (`free`), every part 0..1: they look at each other; let go and turn back to back; haul, hand over hand; join their palms over their heads; sleep.
    public void Haul(float glance, float apart, float haul, float join, float sleep) {
        float s = Mathf.Sign(transform.localScale.x);
        Vector3 P(float x, float y, float z) { return new Vector3(x * s, y, z); }
        haul *= 1f - join;
        foreach (TwinFigure g in new[] { sun, moon }) {
            float w = g == sun ? -1f : 1f;                                                             // her side of the screen
            TwinFigure.Arm outer = Hand(g, w), inner = Hand(g, -w);
            g.transform.localPosition = P(w * Mathf.Lerp(Mathf.Lerp(Apart, 0.27f + 0.05f * haul, apart), 0.3f, join), sleep * (0.12f + 0.03f * Mathf.Sin(Time.time * 1.3f + w)), 0f);
            g.near.speed = g.far.speed = 16f;
            g.limp = false;
            g.shut = sleep > 0.3f;
            // towards her sister, away from her, towards her again
            float turn = Mathf.Lerp(Mathf.Lerp(-42f * glance, 46f, apart), -62f, join) * (1f - sleep) + 6f * sleep;
            g.yaw = -turn * w * s;
            g.look = -w * s * Mathf.Lerp(-26f * glance, 12f, apart) * (1f - join) * (1f - sleep);
            g.nod = Mathf.Lerp(-10f * apart * (1f - join) + 6f * haul, 14f, sleep);
            g.tilt = 6f * w * s * sleep;
            g.lean = 0f;
            Vector3 hold = P(-w * 0.27f, Mathf.Lerp(0.58f, 0.61f, sleep), -0.1f);
            if (apart <= 0f) { inner.goal = hold; outer.goal = null; continue; }                       // hand in hand
            if (join > 0f) {                                                                           // palm on palm between them
                Vector3 meet = P(-w * 0.27f, Mathf.Lerp(0.69f, 0.78f, join), -0.22f);
                inner.goal = Vector3.Lerp(meet, hold, sleep);
                outer.goal = sleep > 0.5f ? (Vector3?)null : Vector3.Lerp(meet + P(w * 0.05f, -0.06f, -0.05f), P(w * 0.28f, 0.5f, -0.09f), sleep * 2f);
                continue;
            }
            outer.goal = Vector3.Lerp(P(w * 0.44f, 1.09f, -0.12f), P(w * 0.22f, 0.76f, -0.26f), haul);
            inner.goal = Vector3.Lerp(P(w * 0.24f, 0.91f, -0.28f), P(w * 0.03f, 0.67f, -0.28f), haul);
        }
    }
}

// Their fortress: ivory stone and midnight wood; golden suns over the left half, silver moons over the right one.
public static class TwinsHouse {
    static readonly Dictionary<int, Material> made = new Dictionary<int, Material>();

    public static Material Block(BlockMaterial m, int stage) {
        if (m == BlockMaterial.Ice || m == BlockMaterial.Explosive || GameAssets.I == null) return null;
        int key = (int)m * 4 + stage;
        if (made.TryGetValue(key, out Material mat) && mat != null) return mat;
        Texture2D tex = TexKit.Block(m, stage);
        if (m == BlockMaterial.Glass) mat = Mats.Transparent(new Color(0.85f, 0.85f, 1f, 0.9f), 0.95f, tex);
        else mat = Mats.LitTex(tex, m == BlockMaterial.Wood ? new Color(0.42f, 0.46f, 0.85f) : m == BlockMaterial.Metal ? new Color(1f, 0.82f, 0.48f) : new Color(1f, 0.96f, 0.9f), 0.25f);
        return made[key] = mat;
    }

    public static void Decorate(Fortress f) {
        FortressPlan plan = f.blueprint as FortressPlan;
        if (plan != null && f.blocks.Count == plan.blocks.Count)
            foreach (DecorAnchor a in plan.decor) {
                Block host = a.block >= 0 && a.block < f.blocks.Count ? f.blocks[a.block] : null;
                if (host == null) continue;
                bool sun = host.transform.position.x + a.local.x < f.transform.position.x;
                if (a.kind == DecorKind.TurretRoof) Finial(host, a.local, sun);
                else if (a.kind == DecorKind.Torch) Lantern(host.transform, a.local, sun);
                else if (a.kind == DecorKind.Shield) Seal(host.transform, a.local, sun);
            }
        TwinsCount.Open(f);
        if (BattleManager.I != null) Runner.Run(TwinsSounds.WarmUp());
        IconRenderer.Portrait(HeroClass.Eclipse);             // the pictures of what they may become
        IconRenderer.Cutout(HeroClass.Eclipse);
        for (int i = 0; i < 4; i++) IconRenderer.Weapon(WeaponDefs.ForClass(HeroClass.Eclipse, i).id);
    }

    static Material Metal(bool sun) { return sun ? Mats.Lit(new Color(0.95f, 0.68f, 0.24f), 0.75f, 0.7f) : Mats.Lit(new Color(0.75f, 0.81f, 0.93f), 0.75f, 0.7f); }
    static Material Light(bool sun) { return sun ? Mats.Emissive(new Color(1f, 0.8f, 0.4f), new Color(2.2f, 1.3f, 0.45f)) : Mats.Emissive(new Color(0.8f, 0.9f, 1f), new Color(0.9f, 1.3f, 2f)); }

    // A low dome, and on it the sun with its rays or a standing crescent.
    static void Finial(Block turret, Vector3 at, bool sun) {
        Transform root = EmpressKit.Pivot(sun ? "Sun" : "Moon", turret.transform, at);
        float w = Mathf.Min(turret.size.x, turret.size.z);
        ModelKit.MeshPart(root, WorldMeshes.Dome(14, 5, w * 0.5f), Vector3.zero, new Vector3(1f, 0.8f, 1f), sun ? Mats.Lit(new Color(0.96f, 0.9f, 0.76f), 0.4f) : Mats.Lit(new Color(0.16f, 0.19f, 0.42f), 0.5f));
        ModelKit.MeshPart(root, WorldMeshes.Frustum(14, w * 0.52f, w * 0.52f, 0.06f), Vector3.zero, Vector3.one, Metal(sun));
        EmpressKit.Rod(root, new Vector3(0f, w * 0.38f, 0f), new Vector3(0f, w * 0.62f, 0f), 0.025f, 0.018f, Metal(sun));
        Emblem(root, new Vector3(0f, w * 0.62f + 0.2f, 0f), 0.2f, sun);
        Transform flag = turret.transform.Find("Flag");
        if (flag != null) flag.localPosition = at + Vector3.up * (w * 0.62f + 0.45f);
    }

    public static void Emblem(Transform parent, Vector3 at, float r, bool sun) {
        Transform t = EmpressKit.Pivot("Emblem", parent, at);
        if (sun) {
            ModelKit.MeshPart(t, WorldMeshes.Ball(r * 0.52f), Vector3.zero, new Vector3(1f, 1f, 0.55f), Light(true));
            for (int i = 0; i < 12; i++) {
                float a = i * 30f * Mathf.Deg2Rad;
                ModelKit.MeshPart(t, MeshKit.Cone(4, r * 0.13f, r * (i % 2 == 0 ? 0.55f : 0.34f)), new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f) * r * 0.55f, Vector3.one, Metal(true), new Vector3(0f, 0f, -i * 30f));
            }
        } else {
            for (int i = 0; i < 13; i++) {                     // a crescent of beads, thick in the middle, open to the upper right
                float k = i / 12f, a = Mathf.Lerp(-35f, 215f, k) * Mathf.Deg2Rad + Mathf.PI * 0.75f;
                ModelKit.MeshPart(t, WorldMeshes.Ball(r * (0.07f + 0.24f * Mathf.Sin(k * Mathf.PI))), new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r * 0.72f, new Vector3(1f, 1f, 0.6f), Light(false));
            }
        }
    }

    static void Lantern(Transform host, Vector3 at, bool sun) {
        Transform root = EmpressKit.Pivot("Lantern", host, at + new Vector3(0f, 0f, -0.12f));
        EmpressKit.Rod(root, new Vector3(0f, 0.2f, 0.1f), new Vector3(0f, 0.2f, -0.06f), 0.014f, 0.014f, Metal(sun));
        ModelKit.MeshPart(root, WorldMeshes.Ball(0.1f), new Vector3(0f, 0.06f, -0.06f), Vector3.one, Light(sun));
        ModelKit.MeshPart(root, WorldMeshes.Frustum(8, 0.075f, 0.03f, 0.06f), new Vector3(0f, 0.13f, -0.06f), Vector3.one, Metal(sun));
        ModelKit.MeshPart(root, WorldMeshes.Frustum(8, 0.03f, 0.06f, 0.05f), new Vector3(0f, -0.07f, -0.06f), Vector3.one, Metal(sun));
    }

    static void Seal(Transform host, Vector3 at, bool sun) {
        Transform root = EmpressKit.Pivot("Seal", host, at + new Vector3(0f, 0f, -0.05f));
        ModelKit.MeshPart(root, WorldMeshes.Frustum(24, 0.3f, 0.3f, 0.05f), Vector3.zero, Vector3.one, sun ? Mats.Lit(new Color(0.97f, 0.92f, 0.8f), 0.4f) : Mats.Lit(new Color(0.13f, 0.16f, 0.38f), 0.5f), new Vector3(-90f, 0f, 0f));
        Emblem(root, new Vector3(0f, 0f, -0.07f), 0.21f, sun);
    }
}
