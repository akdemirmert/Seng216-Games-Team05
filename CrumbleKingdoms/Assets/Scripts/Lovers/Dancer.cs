using System.Collections.Generic;
using UnityEngine;

// How one of the two stands: everything in the space the pair dances in (metres of theirs, the floor at y = 0). Degrees are the way a dancer would say them: tip.x and arch.x and face.x bend forward.
public struct Stance {
    public Vector3 at;                  // the point under the hips; y = how far they are above their usual height
    public float yaw;                   // 0 looks at us (-z), 90 to the left (-x), -90 to the right
    public Vector3 tip, arch, face;     // the whole body; the chest against the hips; the head against the chest (forward, turn, sideways)
    public Vector3 left, right;         // the wrists. left = her or his own left hand
    public Vector3 leftBend, rightBend; // where the elbows point
    public float feet;                  // 0 = they step by themselves, 1 = as told below
    public Vector3 leftFoot, rightFoot, leftKnee, rightKnee;
    public float shut, curl;            // eyes; fingers

    public static Stance Mix(in Stance a, in Stance b, float k) {
        return new Stance { at = Vector3.Lerp(a.at, b.at, k), yaw = Mathf.Lerp(a.yaw, b.yaw, k), tip = Vector3.Lerp(a.tip, b.tip, k), arch = Vector3.Lerp(a.arch, b.arch, k), face = Vector3.Lerp(a.face, b.face, k),
            left = Vector3.Lerp(a.left, b.left, k), right = Vector3.Lerp(a.right, b.right, k), leftBend = Vector3.Lerp(a.leftBend, b.leftBend, k), rightBend = Vector3.Lerp(a.rightBend, b.rightBend, k), feet = Mathf.Lerp(a.feet, b.feet, k),
            leftFoot = Vector3.Lerp(a.leftFoot, b.leftFoot, k), rightFoot = Vector3.Lerp(a.rightFoot, b.rightFoot, k), leftKnee = Vector3.Lerp(a.leftKnee, b.leftKnee, k), rightKnee = Vector3.Lerp(a.rightKnee, b.rightKnee, k),
            shut = Mathf.Lerp(a.shut, b.shut, k), curl = Mathf.Lerp(a.curl, b.curl, k) };
    }
}

// One of the Lovers as tall as a planet, dressed for a ball: the head is the one she or he always had, the body has joints, and coat and gown are cut from the same night.
public class Dancer : MonoBehaviour {
    public class Size { public float hip, waist, shoulder, wide, neck, upper, fore, thigh, shin, foot; }
    public static readonly Size Hers = new Size { hip = 0.8f, waist = 0.075f, shoulder = 0.34f, wide = 0.168f, neck = 0.415f, upper = 0.265f, fore = 0.255f, thigh = 0.385f, shin = 0.375f, foot = 0.07f };
    public static readonly Size His = new Size { hip = 0.93f, waist = 0.06f, shoulder = 0.4f, wide = 0.262f, neck = 0.485f, upper = 0.315f, fore = 0.305f, thigh = 0.45f, shin = 0.435f, foot = 0.075f };

    public bool him;
    public Stance now;
    public Transform pelvis, chest, head;
    public SwayCloth cloth, locks;
    public LoversHand leftHand, rightHand;
    float hem = 1f;                                      // how much of the gown's length there is
    public float gathered;                               // her gown over the left leg: how far his hand has drawn it up
    Size z;
    Transform eyes;
    readonly Transform[] upper = new Transform[2], fore = new Transform[2], thigh = new Transform[2], shin = new Transform[2], foot = new Transform[2];
    readonly Vector3[] planted = new Vector3[2], from = new Vector3[2], ground = new Vector3[2];
    readonly float[] stepping = { 1f, 1f }, turned = new float[2];
    float blink = 2f, life;
    Vector3 last;
    float clear = 1f;                                // 0 while the two rush past each other: then his legs do not push her gown
    readonly List<Material> own = new List<Material>();

    public Dancer other;                             // whoever this one dances with
    public float smile;                              // 0..1
    TwinFigure face;

    public static Dancer Create(Transform room, bool him, Color team) {
        Dancer d = EmpressKit.Pivot(him ? "He" : "She", room, Vector3.zero).gameObject.AddComponent<Dancer>();
        d.him = him;
        d.z = him ? His : Hers;
        d.Build(team, room);
        return d;
    }

    // ------------------------------------------------------------------ where things are, before anything has moved (for the hand of the other one)
    public static Quaternion HipTurn(in Stance s) { return Quaternion.Euler(0f, s.yaw, 0f) * Quaternion.Euler(-s.tip.x, 0f, s.tip.z) * Quaternion.Euler(0f, s.tip.y, 0f); }
    public static Quaternion ChestTurn(in Stance s) { return HipTurn(s) * Quaternion.Euler(-s.arch.x, s.arch.y, s.arch.z); }
    public static Vector3 HipAt(in Stance s, bool him) { return s.at + Vector3.up * (him ? His : Hers).hip; }
    // A point of the hips or the chest, in the room. The chest is measured from the waist, the hips from the hip joints; x to the left of the screen when it looks at us is its right.
    public static Vector3 OnHip(in Stance s, bool him, Vector3 p) { return HipAt(s, him) + HipTurn(s) * p; }
    public static Vector3 OnChest(in Stance s, bool him, Vector3 p) { return OnHip(s, him, Vector3.up * (him ? His : Hers).waist) + ChestTurn(s) * p; }
    public static Vector3 Shoulder(in Stance s, bool him, int side) { Size z = him ? His : Hers; return OnChest(s, him, new Vector3(side * z.wide, z.shoulder, 0f)); }
    public static Vector3 Lips(in Stance s, bool him) { return OnChest(s, him, Vector3.up * (him ? His : Hers).neck) + ChestTurn(s) * Quaternion.Euler(-s.face.x, s.face.y, s.face.z) * new Vector3(0f, 0.112f, -0.21f); }

    // ------------------------------------------------------------------ the figures
    static Transform Part(Transform t, Mesh m, Vector3 at, Vector3 scale, Material mat, Vector3 turn = default) { return LoversKit.Part(t, m, at, scale, mat, turn); }
    static Transform Box(Transform t, Vector3 at, Vector3 size, Material mat, Vector3 turn = default) { return LoversKit.Box(t, at, size, mat, turn); }
    Material Cloth(Color top, Color hem, float stars, bool hangs) { Material m = LoversKit.NightCloth(top, hem, stars); m.SetFloat("_Cloth", hangs ? 1f : 0f); own.Add(m); return m; }

    static readonly Color Deep = new Color(0.045f, 0.06f, 0.22f), Violet = new Color(0.3f, 0.26f, 0.68f);

    void Build(Color team, Transform room) {
        Material night = Cloth(Deep, Violet, 0.8f, false), hanging = Cloth(Deep, Violet, 1f, true), silver = TwinsKit.SilverMetal, sash = Mats.Lit(team, 0.45f), skin = Mats.Lit(him ? new Color(0.9f, 0.66f, 0.5f) : new Color(0.98f, 0.84f, 0.77f), 0.35f);
        Material white = Mats.Lit(new Color(0.95f, 0.96f, 1f), 0.45f), shoe = him ? Mats.Lit(new Color(0.03f, 0.03f, 0.07f), 0.9f) : TwinsKit.SilverMetal, glove = him ? white : Mats.Lit(new Color(0.86f, 0.9f, 1f), 0.75f);
        pelvis = EmpressKit.Pivot("Hips", transform, new Vector3(0f, z.hip, 0f));
        chest = EmpressKit.Pivot("Chest", pelvis, new Vector3(0f, z.waist, 0f));
        // the head comes from the small figure, whole
        TwinFigure small = TwinFigure.Create(transform, him ? TwinFigure.Who.Knight : TwinFigure.Who.Moon, Vector3.zero, 1f, team, true);
        small.enabled = false;
        face = small;
        head = small.head;
        head.SetParent(chest, false);
        head.localPosition = new Vector3(0f, z.neck, 0f);
        eyes = small.eyes;
        Transform oldHair = small.hair;
        small.gameObject.SetActive(false);
        Limbs(night, shoe, skin, glove, silver);
        if (him) Coat(night, silver, sash, white, skin);
        else Bodice(night, silver, sash, skin);

        now = Stand(him);
        Pose(0f, true);
        if (him) {                                             // two tails, sewn to the back of his waist
            cloth = SwayCloth.Create("Tails", room, pelvis, 10, 9, false, (u, v) => {
                float side = u * 2f - 1f, a = (Mathf.Lerp(108f, 52f, v) * side + Mathf.Sign(side) * 5f * v) * Mathf.Deg2Rad, r = 0.185f + 0.09f * v, end = 0.7f - 0.16f * side * side;
                return new Vector3(Mathf.Sin(a) * r * 1.12f, 0.075f - end * v, Mathf.Cos(a) * r * 0.95f + 0.01f + 0.05f * v);
            }, new Vector2(0.1f, 0.014f), hanging, 4);
        } else {                                               // a ball gown to the floor
            const int Cols = 24, Rows = 11;
            cloth = SwayCloth.Create("Gown", room, pelvis, Cols, Rows, true, (u, v) => {
                float a = u * 2f * Mathf.PI, r = 0.125f + 0.4f * Mathf.Pow(v, 0.62f), fold = 1f + 0.05f * v * Mathf.Cos(u * 2f * Mathf.PI * 12f);
                return new Vector3(Mathf.Sin(a) * r * fold, 0.09f - 0.86f * v, -Mathf.Cos(a) * r * fold * 0.95f);
            }, new Vector2(0.12f, 0.012f), hanging);
            cloth.rise = 0.3f;
            for (int k = 0; k < 8; k++) {                      // the moons on her hem
                Transform at = EmpressKit.Pivot("Moon", room, Vector3.zero);
                LoversKit.Aydede(at, new Vector3(0.012f, 0f, 0f), 0.072f);
                cloth.Sew(at, (k * 3 + 1) % Cols, Rows - 3, 0.018f);
            }
            oldHair.gameObject.SetActive(false);
            Material waves = HerHair.Hanging();
            own.Add(waves);
            locks = SwayCloth.Create("Hair", room, head, 17, 14, false, HerHair.Fall, new Vector2(0.5f, 0.07f), waves);      // over the back of her head and down to just below her shoulders
            locks.gravity = 7f;
            Transform skull = Joint(head, HerHair.Skull);
            locks.limbs.Add(new SwayCloth.Limb { a = skull, b = skull, r = 0.247f });
            locks.limbs.Add(new SwayCloth.Limb { a = Joint(chest, new Vector3(-0.1f, 0.3f, 0f)), b = Joint(chest, new Vector3(0.1f, 0.3f, 0f)), r = 0.115f });
            locks.limbs.Add(new SwayCloth.Limb { a = chest, b = Joint(chest, new Vector3(0f, 0.25f, 0f)), r = 0.165f });
        }
        for (int s = 0; s < 2; s++) {
            cloth.limbs.Add(new SwayCloth.Limb { a = thigh[s], b = shin[s], r = him ? 0.115f : 0.1f });
            cloth.limbs.Add(new SwayCloth.Limb { a = shin[s], b = foot[s], r = him ? 0.09f : 0.075f });
        }
    }

    // Seen from below, over the edge of a cloud: nothing from the knees down.
    public void Lie() {
        hem = 0.22f;
        for (int s = 0; s < 2; s++) { shin[s].gameObject.SetActive(false); foot[s].gameObject.SetActive(false); }
        foreach (Transform t in transform.parent) if (t.name == "Moon") t.gameObject.SetActive(false);
    }

    // The cloth hangs in the room, not on the figure: it has to come and go with it.
    public void Show(bool on) { gameObject.SetActive(on); cloth.Show(on); if (locks != null) locks.Show(on); }

    static Transform Joint(Transform parent, Vector3 at) { return EmpressKit.Pivot("Joint", parent, at); }

    void Limbs(Material night, Material shoe, Material skin, Material glove, Material silver) {
        for (int s = 0; s < 2; s++) {
            int side = s == 0 ? -1 : 1;                        // 0 = the side of -x when they look at us
            upper[s] = Joint(transform, Vector3.zero); fore[s] = Joint(transform, Vector3.zero);
            thigh[s] = Joint(transform, Vector3.zero); shin[s] = Joint(transform, Vector3.zero); foot[s] = Joint(transform, Vector3.zero);
            if (him) {
                Part(upper[s], WorldMeshes.Ball(0.112f), Vector3.zero, Vector3.one, night);
                Part(upper[s], WorldMeshes.Frustum(7, 0.074f, 0.1f, z.upper), new Vector3(0f, -z.upper, 0f), Vector3.one, night);
                Part(upper[s], WorldMeshes.Ball(0.088f), new Vector3(0f, -0.15f, -0.02f), new Vector3(1f, 1.35f, 1f), night);
                Part(upper[s], WorldMeshes.Dome(10, 3, 0.128f), new Vector3(0f, 0.012f, 0f), new Vector3(1f, 0.5f, 1f), silver);                      // epaulettes
                for (int k = 0; k < 9; k++) Part(upper[s], WorldMeshes.Frustum(4, 0.006f, 0.011f, 0.05f), Quaternion.Euler(0f, 40f * k, 0f) * new Vector3(0f, -0.035f, 0.122f), Vector3.one, silver);
                Part(fore[s], WorldMeshes.Ball(0.074f), Vector3.zero, Vector3.one, night);
                Part(fore[s], WorldMeshes.Frustum(7, 0.066f, 0.08f, z.fore - 0.03f), new Vector3(0f, -z.fore + 0.03f, 0f), Vector3.one, night);
                Part(fore[s], WorldMeshes.Frustum(7, 0.073f, 0.071f, 0.055f), new Vector3(0f, -z.fore + 0.04f, 0f), Vector3.one, silver);
                Part(fore[s], WorldMeshes.Frustum(7, 0.058f, 0.058f, 0.035f), new Vector3(0f, -z.fore + 0.01f, 0f), Vector3.one, glove);
                Part(thigh[s], WorldMeshes.Ball(0.112f), Vector3.zero, Vector3.one, night);
                Part(thigh[s], WorldMeshes.Frustum(7, 0.078f, 0.112f, z.thigh), new Vector3(0f, -z.thigh, 0f), Vector3.one, night);
                Part(shin[s], WorldMeshes.Ball(0.079f), Vector3.zero, Vector3.one, night);
                Part(shin[s], WorldMeshes.Frustum(7, 0.064f, 0.079f, z.shin), new Vector3(0f, -z.shin, 0f), Vector3.one, night);
                Box(thigh[s], new Vector3(side * 0.094f, -z.thigh * 0.5f, 0f), new Vector3(0.012f, z.thigh, 0.026f), silver, new Vector3(0f, 0f, side * -4f));      // a silver line down the trousers
                Box(shin[s], new Vector3(side * 0.071f, -z.shin * 0.5f, 0f), new Vector3(0.012f, z.shin, 0.024f), silver, new Vector3(0f, 0f, side * -2f));
                Part(foot[s], WorldMeshes.Frustum(7, 0.07f, 0.052f, 0.075f), new Vector3(0f, -z.foot, -0.045f), new Vector3(0.95f, 1f, 1.75f), shoe);
            } else {
                Part(upper[s], WorldMeshes.Ball(0.062f), Vector3.zero, Vector3.one, skin);
                Part(upper[s], WorldMeshes.Frustum(7, 0.041f, 0.052f, z.upper), new Vector3(0f, -z.upper, 0f), Vector3.one, skin);
                Part(upper[s], WorldMeshes.Frustum(8, 0.075f, 0.062f, 0.06f), new Vector3(0f, -0.105f, 0f), Vector3.one, night);                      // sleeves that have slipped off her shoulders
                Part(upper[s], WorldMeshes.Frustum(8, 0.079f, 0.076f, 0.014f), new Vector3(0f, -0.115f, 0f), Vector3.one, silver);
                Part(fore[s], WorldMeshes.Ball(0.043f), Vector3.zero, Vector3.one, glove);                                                             // long gloves
                Part(upper[s], WorldMeshes.Frustum(7, 0.0445f, 0.05f, 0.075f), new Vector3(0f, -z.upper, 0f), Vector3.one, glove);
                Part(fore[s], WorldMeshes.Frustum(7, 0.031f, 0.043f, z.fore), new Vector3(0f, -z.fore, 0f), Vector3.one, glove);
                Part(thigh[s], WorldMeshes.Frustum(7, 0.058f, 0.08f, z.thigh), new Vector3(0f, -z.thigh, 0f), Vector3.one, skin);
                Part(shin[s], WorldMeshes.Ball(0.058f), Vector3.zero, Vector3.one, skin);
                Part(shin[s], WorldMeshes.Frustum(7, 0.036f, 0.057f, z.shin), new Vector3(0f, -z.shin, 0f), Vector3.one, skin);
                Part(foot[s], WorldMeshes.Frustum(6, 0.044f, 0.036f, 0.06f), new Vector3(0f, -z.foot + 0.012f, -0.05f), new Vector3(0.9f, 1f, 2f), shoe);
                Part(foot[s], WorldMeshes.Frustum(5, 0.01f, 0.022f, 0.06f), new Vector3(0f, -z.foot, 0.04f), Vector3.one, shoe);
            }
            LoversHand h = LoversHand.Create(fore[s], new Vector3(0f, -z.fore, 0f), side, glove, him ? 1f : 0.76f);
            if (s == 0) rightHand = h; else leftHand = h;      // who looks at us has his right hand on the left of the screen
        }
    }

    // His coat: broad, closed over a white shirt, lapels of silver, the star over his heart, the player's colour across it.
    void Coat(Material night, Material silver, Material sash, Material white, Material skin) {
        Vector3 octagon = new Vector3(0f, 22.5f, 0f), deep = new Vector3(1f, 1f, 0.76f);
        Part(pelvis, WorldMeshes.Frustum(8, 0.175f, 0.182f, 0.16f), new Vector3(0f, -0.08f, 0f), deep, night, octagon);
        Part(chest, WorldMeshes.Frustum(8, 0.186f, 0.292f, 0.33f), new Vector3(0f, 0f, 0f), deep, night, octagon);
        Part(chest, WorldMeshes.Frustum(8, 0.292f, 0.12f, 0.105f), new Vector3(0f, 0.33f, 0f), deep, night, octagon);
        Part(chest, WorldMeshes.Frustum(8, 0.193f, 0.19f, 0.045f), new Vector3(0f, -0.02f, 0f), deep, silver, octagon);
        Part(chest, WorldMeshes.Ball(0.2f), new Vector3(0f, 0.245f, -0.085f), new Vector3(1.2f, 0.85f, 0.72f), night);                                       // a broad chest
        for (int s = -1; s <= 1; s += 2) {
            Box(chest, new Vector3(s * 0.062f, 0.235f, -0.232f), new Vector3(0.055f, 0.26f, 0.016f), silver, new Vector3(-9f, s * 14f, s * -17f));            // lapels
            Box(chest, new Vector3(s * 0.1f, 0.352f, -0.17f), new Vector3(0.07f, 0.085f, 0.016f), silver, new Vector3(22f, s * 26f, s * -34f));
        }
        Box(chest, new Vector3(0f, 0.27f, -0.214f), new Vector3(0.1f, 0.2f, 0.02f), white, new Vector3(-6f, 0f, 0f));
        for (int k = 0; k < 3; k++) Part(chest, WorldMeshes.Ball(0.012f), new Vector3(0f, 0.115f - 0.05f * k, -0.205f + 0.012f * k), Vector3.one, silver);
        for (int s = -1; s <= 1; s += 2) Part(chest, MeshKit.Cone(4, 0.032f, 0.07f), new Vector3(0f, 0.388f, -0.205f), new Vector3(1f, 1f, 0.6f), silver, new Vector3(0f, 0f, s * 90f));      // a bow tie
        Part(chest, WorldMeshes.Frustum(7, 0.092f, 0.09f, 0.075f), new Vector3(0f, 0.41f, 0f), Vector3.one, white);
        Part(chest, WorldMeshes.Frustum(7, 0.084f, 0.084f, 0.09f), new Vector3(0f, 0.44f, 0f), Vector3.one, skin);
        Part(chest, LoversKit.Star5(), new Vector3(0.165f, 0.262f, -0.232f), Vector3.one * 0.058f, LoversKit.StarStuff, new Vector3(0f, -18f, 0f));
        Box(chest, new Vector3(-0.01f, 0.16f, -0.205f), new Vector3(0.05f, 0.46f, 0.014f), sash, new Vector3(-12f, 0f, 40f));
        Box(chest, new Vector3(0f, 0.165f, 0.169f), new Vector3(0.05f, 0.4f, 0.014f), sash, new Vector3(12.7f, 0f, 38f));
    }

    // Her bodice, cut from the same night, bare shoulders, the moon where he has the star.
    void Bodice(Material night, Material silver, Material sash, Material skin) {
        Vector3 turn = new Vector3(0f, 18f, 0f), flat = new Vector3(1f, 1f, 0.82f);
        Part(pelvis, WorldMeshes.Frustum(10, 0.15f, 0.118f, 0.12f), new Vector3(0f, -0.02f, 0f), flat, night, turn);
        Part(chest, WorldMeshes.Frustum(10, 0.117f, 0.17f, 0.24f), new Vector3(0f, 0.02f, 0f), flat, night, turn);
        Part(chest, WorldMeshes.Frustum(10, 0.176f, 0.17f, 0.024f), new Vector3(0f, 0.25f, 0f), flat, silver, turn);
        Part(chest, WorldMeshes.Frustum(10, 0.168f, 0.155f, 0.06f), new Vector3(0f, 0.265f, 0f), new Vector3(1f, 1f, 0.8f), skin, turn);
        Part(chest, WorldMeshes.Frustum(10, 0.155f, 0.07f, 0.055f), new Vector3(0f, 0.325f, 0f), new Vector3(1f, 1f, 0.8f), skin, turn);
        Part(chest, WorldMeshes.Frustum(8, 0.053f, 0.05f, 0.1f), new Vector3(0f, 0.365f, 0f), Vector3.one, skin);
        Part(chest, WorldMeshes.Frustum(10, 0.126f, 0.123f, 0.05f), new Vector3(0f, -0.012f, 0f), new Vector3(1f, 1f, 0.9f), sash, turn);
        for (int s = -1; s <= 1; s += 2) Part(chest, MeshKit.Cone(4, 0.045f, 0.11f), new Vector3(0f, 0.015f, 0.125f), new Vector3(1f, 1f, 0.5f), sash, new Vector3(0f, 0f, s * 105f));      // a bow behind her
        LoversKit.Aydede(chest, new Vector3(0.008f, 0.225f, -0.152f), 0.05f);
        for (int k = -2; k <= 2; k++) if (k != 0) Part(chest, WorldMeshes.Ball(0.0085f), new Vector3(k * 0.036f, 0.345f - 0.012f * Mathf.Abs(k), -0.1f + 0.012f * Mathf.Abs(k)), Vector3.one, TwinsKit.SilverLight);     // pearls
        Part(chest, WorldMeshes.Ball(0.011f), new Vector3(0f, 0.336f, -0.112f), Vector3.one, TwinsKit.SilverLight);
    }

    public static Stance Stand(bool him) {
        Size z = him ? His : Hers;
        return new Stance { at = Vector3.zero, left = new Vector3(z.wide + 0.16f, z.hip + 0.02f, -0.06f), right = new Vector3(-z.wide - 0.16f, z.hip + 0.02f, -0.06f), leftBend = new Vector3(0.6f, -0.3f, 0.7f), rightBend = new Vector3(-0.6f, -0.3f, 0.7f),
            leftFoot = new Vector3(0.09f, z.foot, 0f), rightFoot = new Vector3(-0.09f, z.foot, 0f), leftKnee = new Vector3(0.2f, 0f, -1f), rightKnee = new Vector3(-0.2f, 0f, -1f) };
    }

    // ------------------------------------------------------------------ moving
    public void Pose(float dt, bool atOnce) {
        life += dt;
        Stance s = now;
        Quaternion hips = HipTurn(s);
        pelvis.localPosition = HipAt(s, him);
        pelvis.localRotation = hips;
        chest.localRotation = Quaternion.Euler(-s.arch.x + 0.8f * Mathf.Sin(life * 1.7f), s.arch.y, s.arch.z);
        head.localRotation = Quaternion.Euler(-s.face.x, s.face.y, s.face.z);
        blink -= dt;
        if (blink < 0f) blink = Random.Range(2.4f, 5f);
        eyes.localScale = new Vector3(1f, Mathf.Lerp(blink < 0.1f && !atOnce ? 0.12f : 1f, 0.12f, s.shut), 1f);
        for (int i = 0; i < 2; i++) {
            int side = i == 0 ? -1 : 1;
            Vector3 shoulder = Shoulder(s, him, side), wrist = i == 0 ? s.right : s.left, bend = i == 0 ? s.rightBend : s.leftBend;
            Reach(upper[i], fore[i], shoulder, wrist, bend, z.upper, z.fore);
            Vector3 hip = OnHip(s, him, new Vector3(side * (him ? 0.095f : 0.075f), -0.02f, 0f)), told = i == 0 ? s.rightFoot : s.leftFoot, knee = i == 0 ? s.rightKnee : s.leftKnee;
            Vector3 own = Walk(i, side, s, dt, atOnce);
            if (other != null) own = Apart(own, s, him, other.now);
            Vector3 at = Vector3.Lerp(own, told, s.feet), ahead = Quaternion.Euler(0f, s.yaw, 0f) * new Vector3(side * (him ? 0.6f : 1.6f), 0f, -1f);
            Reach(thigh[i], shin[i], hip, at, Vector3.Lerp(ahead, knee, s.feet), z.thigh, z.shin);
            Vector3 ankle = shin[i].localPosition + shin[i].localRotation * (Vector3.down * z.shin), toes = Vector3.Lerp(Quaternion.Euler(0f, turned[i], 0f) * Vector3.back, Vector3.ProjectOnPlane(knee, Vector3.up).normalized + Vector3.down * 0.5f, s.feet);
            float heel = Mathf.Clamp01((ankle.y - z.foot) * 6f);                                         // up on the toes
            foot[i].localPosition = ankle;
            if (toes.sqrMagnitude > 1e-4f) foot[i].localRotation = Quaternion.LookRotation(-(toes + Vector3.down * heel), Vector3.up);
        }
        leftHand.Curl(s.curl); rightHand.Curl(s.curl);
        face.Smile(smile);
        clear = atOnce ? 1f : (s.at - last).magnitude > 1.2f * dt ? 0f : Mathf.Min(1f, clear + dt * 3f);
        last = s.at;
        if (cloth == null) return;
        if (!him) for (int i = 0; i < cloth.gather.Length; i++) cloth.gather[i] = hem * (1f - 0.42f * gathered * Mathf.SmoothStep(0f, 1f, 1.25f - Mathf.Abs(i / (float)cloth.gather.Length - 0.19f) * 5.2f));
        if (!him) cloth.round = gathered > 0f ? 0f : 0.09f;
        if (!him && other != null) Room();
        if (atOnce) { cloth.Settle(); if (locks != null) locks.Settle(); }
        else { cloth.Run(dt); if (locks != null) locks.Run(dt); }
    }

    // How far her gown may come towards him: to the front of his legs, unless one of them is meant to be under it (the kiss).
    void Room() {
        Vector3 way = other.now.at - now.at;
        way.y = 0f;
        cloth.wall = null;
        if (other.now.feet > 0.01f || way.magnitude < 0.05f) return;
        way = way.normalized;
        cloth.wall = way;
        cloth.wallAt = 9f;
        cloth.wallMid = other.now.at;
        for (int i = 0; i < 2; i++) foreach ((Transform t, float r) in new[] { (other.thigh[i], 0.125f), (other.shin[i], 0.1f), (other.foot[i], 0.1f) }) cloth.wallAt = Mathf.Min(cloth.wallAt, Vector3.Dot(t.localPosition, way) - r);
        cloth.wallAt += 0.6f * (1f - clear);
    }

    // Keeps a foot on its own side of the middle between the two, or they would stand in each other's shoes.
    public static Vector3 Apart(Vector3 p, in Stance s, bool him, in Stance other) {
        Vector3 way = new Vector3(s.at.x - other.at.x, 0f, s.at.z - other.at.z);
        float far = way.magnitude, over = Mathf.Min(him ? 0.19f : 0.13f, far * 0.42f) - Vector3.Dot(p - (s.at + other.at) * 0.5f, way / Mathf.Max(0.01f, far));
        return far > 0.01f && over > 0f ? p + way / far * over : p;
    }

    // A foot stays where it was put down until the body has gone too far from it, then it makes a step.
    Vector3 Walk(int i, int side, in Stance s, float dt, bool atOnce) {
        Vector3 speed = dt > 1e-4f ? Vector3.ClampMagnitude((s.at - last) / dt, 2.5f) : Vector3.zero, want = new Vector3(s.at.x, z.foot, s.at.z) + Quaternion.Euler(0f, s.yaw, 0f) * new Vector3(side * 0.085f, 0f, 0f) + new Vector3(speed.x, 0f, speed.z) * 0.14f;
        if (atOnce) { planted[i] = ground[i] = want; turned[i] = s.yaw; stepping[i] = 1f; return want; }
        bool other = stepping[1 - i] >= 0.75f;
        if (stepping[i] >= 1f && other && ((want - planted[i]).magnitude > 0.13f || Mathf.Abs(turned[i] - s.yaw) > 32f)) { stepping[i] = 0f; from[i] = planted[i]; }
        if (stepping[i] < 1f) {
            stepping[i] = Mathf.Min(1f, stepping[i] + dt / 0.2f);
            float k = Mathf.SmoothStep(0f, 1f, stepping[i]);
            turned[i] = Mathf.Lerp(turned[i], s.yaw, k);
            planted[i] = Vector3.Lerp(from[i], want, k) + Vector3.up * (0.055f * Mathf.Sin(k * Mathf.PI));
        }
        return planted[i] + Vector3.up * Mathf.Max(0f, s.at.y);
    }

    static void Reach(Transform a, Transform b, Vector3 root, Vector3 to, Vector3 pole, float u, float f) {
        Vector3 d = to - root;
        float dist = Mathf.Clamp(d.magnitude, Mathf.Abs(u - f) + 0.05f, (u + f) * 0.998f), along = (u * u - f * f + dist * dist) / (2f * dist);
        Vector3 dir = d.sqrMagnitude > 1e-8f ? d.normalized : Vector3.down, off = Vector3.ProjectOnPlane(pole, dir);
        off = off.sqrMagnitude > 1e-6f ? off.normalized : Vector3.Cross(dir, Vector3.right).normalized;
        Vector3 mid = root + dir * along + off * Mathf.Sqrt(Mathf.Max(0f, u * u - along * along)), end = root + dir * dist, hinge = Vector3.Cross(dir, off);
        Bone(a, root, mid, hinge);
        Bone(b, mid, end, hinge);
    }

    static void Bone(Transform t, Vector3 from, Vector3 to, Vector3 hinge) {
        Vector3 down = (to - from).normalized;
        t.localPosition = from;
        t.localRotation = Quaternion.LookRotation(Vector3.Cross(hinge, down), -down);
    }

    void OnDestroy() { if (Application.isPlaying) foreach (Material m in own) Destroy(m); }
}

// A hand with fingers that close: the wrist at the pivot, fingers down, the palm towards the body, the thumb in front (-z).
public class LoversHand : MonoBehaviour {
    readonly Transform[] joints = new Transform[14];
    int side;
    float curl = -1f;

    public static LoversHand Create(Transform parent, Vector3 at, int side, Material m, float size) {
        LoversHand h = EmpressKit.Pivot("Hand", parent, at).gameObject.AddComponent<LoversHand>();
        h.transform.localScale = Vector3.one * size;
        h.side = side;
        ModelKit.MeshPart(h.transform, WorldMeshes.Frustum(6, 0.062f, 0.045f, 0.105f), new Vector3(0f, -0.1f, 0f), new Vector3(0.55f, 1f, 1f), m);
        ModelKit.MeshPart(h.transform, WorldMeshes.Ball(0.05f), Vector3.zero, new Vector3(0.8f, 0.8f, 0.9f), m);
        float[] length = { 0.036f, 0.041f, 0.039f, 0.031f };
        int n = 0;
        for (int f = 0; f < 4; f++) {
            Transform t = EmpressKit.Pivot("Finger", h.transform, new Vector3(0f, -0.096f, -0.041f + 0.027f * f));
            for (int k = 0; k < 3; k++) {
                float l = length[f] * (1f - 0.12f * k), r = 0.0145f - 0.0018f * k;
                h.joints[n++] = t;
                ModelKit.MeshPart(t, WorldMeshes.Frustum(5, r * 0.88f, r, l), new Vector3(0f, -l, 0f), Vector3.one, m);
                ModelKit.MeshPart(t, WorldMeshes.Ball(r), Vector3.zero, Vector3.one, m);
                if (k == 2) ModelKit.MeshPart(t, WorldMeshes.Ball(r * 0.86f), new Vector3(0f, -l, 0f), Vector3.one, m);
                else t = EmpressKit.Pivot("Joint", t, new Vector3(0f, -l, 0f));
            }
        }
        Transform thumb = EmpressKit.Pivot("Thumb", h.transform, new Vector3(-side * 0.006f, -0.03f, -0.042f));
        for (int k = 0; k < 2; k++) {
            h.joints[n++] = thumb;
            ModelKit.MeshPart(thumb, WorldMeshes.Frustum(5, 0.0135f, 0.0165f, 0.042f), new Vector3(0f, -0.042f, 0f), Vector3.one, m);
            ModelKit.MeshPart(thumb, WorldMeshes.Ball(0.0165f), Vector3.zero, Vector3.one, m);
            if (k == 1) ModelKit.MeshPart(thumb, WorldMeshes.Ball(0.0125f), new Vector3(0f, -0.042f, 0f), Vector3.one, m);
            else thumb = EmpressKit.Pivot("Joint", thumb, new Vector3(0f, -0.042f, 0f));
        }
        h.Curl(0.25f);
        return h;
    }

    // 0 = open, 1 = a fist.
    public void Curl(float k) {
        if (Mathf.Abs(k - curl) < 0.004f) return;
        curl = k;
        for (int f = 0; f < 4; f++) for (int j = 0; j < 3; j++) joints[f * 3 + j].localRotation = Quaternion.Euler(j == 0 ? (1.5f - f) * 5f * (1f - k) : 0f, 0f, -side * Mathf.Lerp(5f + 3f * f * (j == 0 ? 1f : 0.4f), j == 0 ? 72f : 82f, k));
        joints[12].localRotation = Quaternion.Euler(Mathf.Lerp(38f, 14f, k), 0f, -side * Mathf.Lerp(12f, 46f, k));
        joints[13].localRotation = Quaternion.Euler(Mathf.Lerp(-8f, -20f, k), 0f, -side * Mathf.Lerp(8f, 34f, k));
    }
}
