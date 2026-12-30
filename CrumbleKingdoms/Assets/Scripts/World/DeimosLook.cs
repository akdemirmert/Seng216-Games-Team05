using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Deimos: the hangman of the gods, built like the other commanders. A broad man in a leather apron, a wild brown mane and beard, cracked down his right side
// like an old statue, two broken spears in his back, and in his hands the weapon that is selected (DeimosArms). Same rig contract as CommanderModel (see EmpressLook.Frame).
public static class DeimosLook {
    static readonly Color Skin = new Color(0.8f, 0.53f, 0.37f), Hair = new Color(0.17f, 0.1f, 0.07f), Leather = new Color(0.33f, 0.19f, 0.11f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register() { ClassLooks.Register(HeroClass.Deimos, Build, DeimosHouse.Block, DeimosHouse.Decorate); }

    static GameObject Part(Transform t, Mesh m, Vector3 at, Vector3 scale, Material mat, Vector3 turn = default) { return ModelKit.MeshPart(t, m, at, scale, mat, turn); }
    static GameObject Box(Transform t, Vector3 at, Vector3 size, Material mat, Vector3 turn = default) { return ModelKit.Part(t, PrimitiveType.Cube, at, size, mat, turn); }

    public static CommanderRig Build(Color team, int facing, Transform parent) {
        CommanderRig rig = EmpressLook.Frame(parent, facing, 1.08f, Vector3.zero, out CommanderIdle idle, out Transform offArm);
        rig.armRest = 14f;
        rig.girth = 0.5f;
        DeimosBody life = rig.gameObject.AddComponent<DeimosBody>();
        Material skin = Mats.Lit(Skin, 0.3f), hair = Mats.Lit(Hair, 0.2f), leather = Mats.Lit(Leather, 0.25f), dark = Mats.Lit(new Color(0.17f, 0.12f, 0.1f), 0.2f), scar = Mats.Lit(new Color(0.95f, 0.62f, 0.52f), 0.3f);
        Vector3 octagon = new Vector3(0f, 22.5f, 0f);

        // legs, boots
        for (int s = -1; s <= 1; s += 2) {
            Part(rig.body, WorldMeshes.Frustum(6, 0.1f, 0.095f, 0.26f), new Vector3(s * 0.12f, 0.1f, 0f), Vector3.one, dark);
            Part(rig.body, WorldMeshes.Frustum(6, 0.115f, 0.1f, 0.15f), new Vector3(s * 0.12f, 0f, -0.03f), new Vector3(1f, 1f, 1.35f), leather);
        }

        // a chest like a barrel, broader above than below
        Transform t = idle.torso;
        Part(t, WorldMeshes.Frustum(8, 0.225f, 0.315f, 0.42f), new Vector3(0f, 0.44f, 0f), new Vector3(1f, 1f, 0.8f), skin, octagon);
        Part(t, WorldMeshes.Frustum(8, 0.315f, 0.19f, 0.1f), new Vector3(0f, 0.86f, 0f), new Vector3(1f, 1f, 0.8f), skin, octagon);
        for (int s = -1; s <= 1; s += 2) Part(t, WorldMeshes.Ball(0.13f), new Vector3(s * 0.115f, 0.78f, -0.17f), new Vector3(1f, 0.72f, 0.6f), skin);
        // the apron: from his belly to his shins, torn below; the belt in the player's colour
        Part(t, WorldMeshes.Frustum(8, 0.245f, 0.25f, 0.24f), new Vector3(0f, 0.32f, 0f), new Vector3(1f, 1f, 0.84f), leather, octagon);
        Box(t, new Vector3(0f, 0.6f, -0.205f), new Vector3(0.27f, 0.2f, 0.035f), leather, new Vector3(-7f, 0f, 0f));
        for (int i = 0; i < 4; i++) Box(t, new Vector3(-0.135f + 0.09f * i, 0.265f - 0.02f * (i * 3 % 4), -0.215f), new Vector3(0.094f, 0.3f + 0.05f * (i * 3 % 4), 0.03f), leather, new Vector3(4f, 0f, (i - 1.5f) * 2.5f));
        Part(t, WorldMeshes.Frustum(8, 0.262f, 0.262f, 0.075f), new Vector3(0f, 0.43f, 0f), new Vector3(1f, 1f, 0.85f), Mats.Lit(team, 0.3f), octagon);
        Box(t, new Vector3(0f, 0.467f, -0.225f), new Vector3(0.1f, 0.085f, 0.03f), DeimosKit.Iron);
        Box(t, new Vector3(-0.13f, 0.745f, -0.252f), new Vector3(0.018f, 0.15f, 0.012f), scar, new Vector3(0f, 0f, 38f));
        Box(t, new Vector3(-0.17f, 0.76f, -0.245f), new Vector3(0.016f, 0.12f, 0.012f), scar, new Vector3(0f, 0f, 38f));
        // what is left of two spears
        for (int s = 0; s < 2; s++) {
            Vector3 a = new Vector3(-0.17f - 0.07f * s, 0.8f + 0.05f * s, 0.14f), b = a + new Vector3(-0.14f - 0.05f * s, 0.34f - 0.09f * s, 0.12f);
            EmpressKit.Rod(t, a, b, 0.02f, 0.02f, DeimosKit.Wood);
            Part(t, MeshKit.Cone(5, 0.021f, 0.06f), b, Vector3.one, DeimosKit.Wood, new Vector3(0f, 0f, 30f));
        }

        rig.head.localPosition = new Vector3(0f, 0.945f, -0.02f);
        Head(rig.head, idle, life, skin, hair, scar);

        rig.armPivot.localPosition = new Vector3(0.315f, 0.86f, -0.17f);
        offArm.localPosition = new Vector3(-0.33f, 0.86f, -0.02f);
        Arm(rig.armPivot, skin, leather);
        Arm(offArm, skin, leather);
        Part(offArm, WorldMeshes.Frustum(6, 0.112f, 0.112f, 0.06f), new Vector3(0f, -0.2f, 0f), Vector3.one, Mats.Lit(team, 0.3f));
        life.Hold(rig, offArm);

        // the cracks in him: down the arm and over the chest from the start, the rest when he is hurt
        const float F = -0.262f;
        life.Crack(t, false, new Vector3(0.27f, 0.88f, -0.13f), new Vector3(0.19f, 0.8f, F + 0.01f), new Vector3(0.21f, 0.73f, F + 0.015f), new Vector3(0.1f, 0.7f, F + 0.005f));
        life.Crack(t, false, new Vector3(0.19f, 0.8f, F + 0.01f), new Vector3(0.1f, 0.82f, F), new Vector3(0.05f, 0.77f, F + 0.02f));
        life.Crack(t, true, new Vector3(0.05f, 0.77f, F + 0.02f), new Vector3(-0.03f, 0.83f, F + 0.04f), new Vector3(-0.1f, 0.79f, F), new Vector3(-0.2f, 0.86f, F + 0.07f));
        life.Crack(t, true, new Vector3(0.1f, 0.7f, F + 0.005f), new Vector3(0.17f, 0.62f, -0.215f), new Vector3(0.155f, 0.54f, -0.2f));
        const float Z = -0.1f;
        life.Crack(rig.armPivot, false, new Vector3(-0.02f, 0.06f, Z - 0.02f), new Vector3(0.04f, -0.03f, Z - 0.035f), new Vector3(-0.03f, -0.1f, Z - 0.02f), new Vector3(0.03f, -0.2f, Z - 0.012f), new Vector3(-0.01f, -0.29f, Z + 0.005f));
        life.Crack(rig.armPivot, true, new Vector3(-0.03f, -0.1f, Z - 0.02f), new Vector3(-0.07f, -0.17f, Z + 0.02f), new Vector3(-0.045f, -0.25f, Z + 0.015f));
        life.Crack(rig.armPivot, true, new Vector3(0.03f, -0.2f, Z - 0.012f), new Vector3(0.065f, -0.27f, Z + 0.025f), new Vector3(0.03f, -0.36f, Z + 0.015f), new Vector3(0.05f, -0.42f, Z + 0.02f));
        life.Crack(offArm, true, new Vector3(0.03f, 0.05f, Z - 0.025f), new Vector3(-0.03f, -0.03f, Z - 0.035f), new Vector3(0.03f, -0.12f, Z - 0.02f));
        life.Crack(offArm, true, new Vector3(0f, -0.27f, Z), new Vector3(0.04f, -0.33f, Z + 0.015f), new Vector3(-0.01f, -0.4f, Z + 0.01f));

        rig.renderers = rig.GetComponentsInChildren<MeshRenderer>(true);
        return rig;
    }

    static void Arm(Transform pivot, Material skin, Material leather) {
        Part(pivot, WorldMeshes.Ball(0.135f), Vector3.zero, Vector3.one, skin);
        Part(pivot, WorldMeshes.Frustum(6, 0.085f, 0.108f, 0.24f), new Vector3(0f, -0.25f, 0f), Vector3.one, skin);
        Part(pivot, WorldMeshes.Frustum(6, 0.078f, 0.1f, 0.18f), new Vector3(0f, -0.41f, 0f), Vector3.one, skin);
        Part(pivot, WorldMeshes.Ball(0.098f), new Vector3(0f, -0.47f, 0f), Vector3.one, skin);
    }

    static void Head(Transform h, CommanderIdle idle, DeimosBody life, Material skin, Material hair, Material scar) {
        Part(h, WorldMeshes.Ball(0.25f), new Vector3(0f, 0.24f, 0f), Vector3.one, skin);
        Transform eyes = EmpressKit.Pivot("Eyes", h, new Vector3(0f, 0.262f, 0f));
        idle.eyes = eyes;
        Material white = Mats.Emissive(new Color(0.95f, 0.97f, 0.93f), new Color(0.25f, 0.29f, 0.28f)), ink = Mats.Lit(new Color(0.05f, 0.05f, 0.06f), 0.7f);
        for (int s = -1; s <= 1; s += 2) {
            Part(eyes, WorldMeshes.Ball(0.044f), new Vector3(s * 0.086f, 0f, -0.212f), new Vector3(1.15f, 0.8f, 0.7f), white);
            Part(eyes, WorldMeshes.Ball(0.017f), new Vector3(s * 0.078f, -0.002f, -0.241f), Vector3.one, ink);
            Box(h, new Vector3(s * 0.092f, 0.308f, -0.234f), new Vector3(0.13f, 0.05f, 0.055f), hair, new Vector3(0f, s * -10f, s * 17f));        // brows, always down
            Part(h, WorldMeshes.Ball(0.06f), new Vector3(s * 0.25f, 0.24f, 0.01f), Vector3.one, skin);
            // beard: cheeks and moustache
            Part(h, WorldMeshes.Ball(0.105f), new Vector3(s * 0.135f, 0.115f, -0.135f), new Vector3(0.85f, 1.15f, 0.85f), hair, new Vector3(0f, 0f, s * 14f));
            Part(h, WorldMeshes.Ball(0.06f), new Vector3(s * 0.055f, 0.152f, -0.238f), new Vector3(1.35f, 0.55f, 0.6f), hair, new Vector3(0f, 0f, s * 20f));
        }
        Part(h, MeshKit.Cone(4, 0.042f, 0.13f), new Vector3(0f, 0.175f, -0.262f), new Vector3(0.8f, 1f, 0.75f), skin, new Vector3(14f, 45f, 0f));           // a straight nose
        Box(h, new Vector3(0f, 0.112f, -0.232f), new Vector3(0.075f, 0.022f, 0.03f), Mats.Lit(new Color(0.36f, 0.13f, 0.11f), 0.3f));
        // beard: three points down his chest
        Part(h, MeshKit.Cone(6, 0.12f, 0.36f), new Vector3(0f, 0.085f, -0.165f), new Vector3(1f, 1f, 0.7f), hair, new Vector3(190f, 0f, 0f));
        for (int s = -1; s <= 1; s += 2) Part(h, MeshKit.Cone(5, 0.085f, 0.24f), new Vector3(s * 0.085f, 0.075f, -0.15f), new Vector3(1f, 1f, 0.75f), hair, new Vector3(188f, 0f, s * -9f));
        // the mane: a cap, tufts that stand every way over his brow, locks down to his shoulders
        Part(h, WorldMeshes.Dome(9, 3, 0.272f), new Vector3(0f, 0.275f, 0.022f), new Vector3(1f, 1.02f, 1f), hair, new Vector3(-9f, 0f, 0f));
        float[,] tufts = { { -0.17f, 0.43f, -0.17f, 0.075f, 0.2f, -128f }, { -0.06f, 0.475f, -0.19f, 0.08f, 0.2f, -152f }, { 0.07f, 0.475f, -0.185f, 0.08f, 0.17f, 142f }, { 0.175f, 0.425f, -0.16f, 0.07f, 0.17f, 122f }, { -0.07f, 0.5f, 0.03f, 0.11f, 0.24f, 100f }, { 0.02f, 0.52f, 0.09f, 0.11f, 0.24f, 84f }, { 0.05f, 0.5f, 0.02f, 0.11f, 0.25f, -98f } };
        for (int i = 0; i < 7; i++) Part(h, MeshKit.Cone(5, tufts[i, 3], tufts[i, 4]), new Vector3(tufts[i, 0], tufts[i, 1], tufts[i, 2]), new Vector3(1f, 1f, 0.7f), hair, new Vector3(0f, 0f, tufts[i, 5]));
        for (int i = 0; i < 9; i++) {
            float a = (-118f + 29.5f * i) * Mathf.Deg2Rad, r = 0.235f, length = 0.4f + 0.09f * (i * 5 % 4) * 0.5f;
            Vector3 at = new Vector3(Mathf.Sin(a) * r, 0.33f, Mathf.Cos(a) * r + 0.015f);
            Part(h, WorldMeshes.Frustum(5, 0.026f, 0.082f, length), at + new Vector3(Mathf.Sin(a) * 0.055f, -length, Mathf.Cos(a) * 0.05f), Vector3.one, hair, new Vector3(Mathf.Cos(a) * -8f, 23f * i, Mathf.Sin(a) * 8f));
        }
        Box(h, new Vector3(-0.098f, 0.225f, -0.24f), new Vector3(0.017f, 0.1f, 0.012f), scar, new Vector3(0f, 0f, -10f));                                   // a scar through the left eye
        life.Crack(h, false, new Vector3(0.2f, 0.36f, -0.165f), new Vector3(0.165f, 0.27f, -0.205f), new Vector3(0.195f, 0.215f, -0.18f), new Vector3(0.155f, 0.17f, -0.2f));
        life.Crack(h, true, new Vector3(0.165f, 0.27f, -0.205f), new Vector3(0.13f, 0.22f, -0.225f), new Vector3(0.1f, 0.21f, -0.235f));
    }
}

// His hands and his cracks. The weapon that is selected is in his right hand, and his left one takes hold of it too wherever it gets there. The less health he
// has left, the more light there is in the cracks and the further they reach: at half of it, everywhere.
public class DeimosBody : MonoBehaviour {
    const float Lowest = -12f, Highest = 178f, Length = 0.47f, Longest = 1.35f, Shoulder = 0.16f;      // beyond the first two his arm would go into his chest, or his head
    // For each of DeimosArms.All: where it points (0 = up, -90 = at the enemy) with his arm down, and with it up; how far in front of him he holds it.
    static readonly Vector3[] Carry = { new Vector3(-20f, 6f, 12f), new Vector3(-80f, -38f, 38f), new Vector3(-52f, -14f, 18f), new Vector3(-10f, -24f, 14f) };

    public float extra;                                      // fury on top of that (a scene, a cast)
    public WeaponId? holds;                                  // what he holds; null = what his commander has selected
    readonly List<GameObject> later = new List<GameObject>();
    readonly Transform[] arms = new Transform[DeimosArms.All.Length];
    CommanderRig rig;
    Transform arm, off, hand;
    Vector3 offAt, armAt;
    Quaternion offTurn;
    Material light;
    Commander owner;
    float now = -1f, armDeg, weaponDeg, reachDeg, stretch = 1f, rightIn, leftIn;
    int held = -1;
    bool posed, beating, flung, both;

    public Transform Weapon => arms[held];

    public void Hold(CommanderRig rig, Transform offArm) {
        this.rig = rig;
        arm = rig.armPivot;
        hand = rig.hand;
        off = offArm;
        armAt = arm.localPosition;
        offAt = off.localPosition;
        offTurn = off.localRotation;
        rig.SetArm(rig.armRest);
        Apply();
    }

    // His arm (0 = down, 90 = at the enemy, 180 = up) and his weapon, until Rest.
    public void Pose(float armTo, float weapon, float reach = 14f) { posed = true; beating = false; armDeg = armTo; weaponDeg = weapon; reachDeg = reach; }
    public void Stretch(float k) { stretch = k; }
    // His fists: 0 = arms wide open, 1 = on his chest.
    public void Beat(float right, float left) { beating = true; rightIn = right; leftIn = left; }
    public void Rest() { posed = beating = flung = false; stretch = 1f; }

    // He throws it away, over his shoulder.
    public void Fling() {
        Transform w = Instantiate(Weapon.gameObject, Weapon.position, Weapon.rotation).transform;
        w.localScale = Weapon.lossyScale;
        w.gameObject.AddComponent<Thrown>().velocity = new Vector3(-4f * Mathf.Sign(transform.lossyScale.x), 9f, -3f);
        flung = true;
    }

    class Thrown : MonoBehaviour {
        public Vector3 velocity;
        float age;
        void Update() {
            velocity += Vector3.down * 16f * Time.deltaTime;
            transform.position += velocity * Time.deltaTime;
            transform.Rotate(0f, 0f, 520f * Time.deltaTime, Space.World);
            if ((age += Time.deltaTime) > 3f) Destroy(gameObject);
        }
    }

    // After whoever moved the arm.
    void LateUpdate() { Apply(); }

    public void Apply() {
        WeaponId id = holds ?? (owner != null ? owner.fortress.SelectedWeapon.id : WeaponId.Lever);
        int want = Mathf.Max(0, System.Array.IndexOf(DeimosArms.All, id));
        if (want != held) {
            if (held >= 0) arms[held].gameObject.SetActive(false);
            held = want;
            if (arms[held] == null) { arms[held] = DeimosArms.Build(hand, id); ModelKit.SetLayer(arms[held].gameObject, gameObject.layer); }
        }
        if (Weapon.gameObject.activeSelf == flung) Weapon.gameObject.SetActive(!flung);
        if (rig.runs) { Weapon.rotation = rig.body.rotation * Quaternion.Euler(0f, 0f, Carry[held].x); return; }       // a runner's arm hangs from a shoulder of its own
        arm.localPosition = armAt;
        arm.localScale = Vector3.one;
        if (beating) {
            Reach(arm, armAt, Vector3.Lerp(new Vector3(0.72f, 1.02f, -0.3f), new Vector3(0.09f, 0.75f, -0.36f), rightIn));
            Reach(off, offAt, Vector3.Lerp(new Vector3(-0.72f, 1.02f, -0.2f), new Vector3(-0.09f, 0.71f, -0.36f), leftIn));
            both = true;
            return;
        }
        float weapon = weaponDeg;
        if (posed) Swing(armDeg, reachDeg);
        else {
            Vector3 c = Carry[held];
            float deg = Mathf.Repeat(rig.Arm + 90f, 360f) - 90f, up = owner != null ? Mathf.Clamp(deg, Lowest, Highest) : deg;
            bool dead = owner != null && !owner.IsAlive;     // then it hangs out of his hand
            weapon = dead ? -112f : Mathf.LerpUnclamped(c.x, c.y, Mathf.InverseLerp(14f, 170f, up));
            Swing(up, dead ? 12f : c.z);
        }
        Weapon.localRotation = Quaternion.Inverse(arm.localRotation * hand.localRotation) * Quaternion.Euler(0f, 0f, weapon);
        Weapon.localScale = new Vector3(1f + 0.3f * (stretch - 1f), stretch, 1f + 0.3f * (stretch - 1f));

        // the other hand
        Vector3 grip = off.parent.InverseTransformPoint(Weapon.Find("Grip").position), front = offAt + Vector3.back * Shoulder;
        bool can = !flung && (owner == null || owner.IsAlive) && (grip - front).magnitude < Length * Longest;
        if (can) Reach(off, front, grip);
        else if (both) { off.localPosition = offAt; off.localRotation = offTurn; off.localScale = Vector3.one; }
        both = can;
    }

    // The arm this far up, and the hand towards the viewer.
    void Swing(float deg, float reach) {
        Vector3 d = Quaternion.Euler(0f, 0f, deg) * Vector3.down;
        arm.localRotation = Quaternion.AngleAxis(reach, Vector3.Cross(d, Vector3.back)) * Quaternion.Euler(0f, 0f, deg);
    }

    static void Reach(Transform which, Vector3 shoulder, Vector3 to) {
        Vector3 d = to - shoulder;
        which.localPosition = shoulder;
        which.localRotation = Quaternion.FromToRotation(Vector3.down, d);
        which.localScale = new Vector3(1f, Mathf.Clamp(d.magnitude / Length, 0.6f, Longest), 1f);
    }

    // A crooked crack in him, black, with the light deep inside it. late: only when he is hurt.
    public void Crack(Transform on, bool late, params Vector3[] p) {
        if (light == null) light = new Material(Mats.Emissive(new Color(0.2f, 0.08f, 0.05f), Color.black)) { name = "Deimos cracks" };
        for (int i = 0; i + 1 < p.Length; i++) {
            float r = 0.0135f * (1f - 0.55f * i / p.Length);
            GameObject g = EmpressKit.Rod(on, p[i], p[i + 1], r * 1.25f, r * 1.05f, Mats.Lit(new Color(0.13f, 0.055f, 0.04f), 0.1f)).gameObject;
            EmpressKit.Rod(g.transform, Vector3.zero, Vector3.up * (p[i + 1] - p[i]).magnitude, r * 0.62f, r * 0.5f, light).position += on.TransformVector(Vector3.back * r * 0.85f);
            if (late) { later.Add(g); g.SetActive(false); }
        }
    }

    void Start() { owner = GetComponentInParent<Commander>(); }

    void Update() {
        float hurt = owner != null && owner.IsAlive ? Mathf.Clamp01((1f - owner.hp / Mathf.Max(1f, owner.maxHP)) * 2f) : 0f, want = Mathf.Clamp01(hurt * hurt * 0.8f + extra);
        now = now < 0f ? want : Mathf.MoveTowards(now, want, Time.deltaTime * 1.5f);
        light.SetColor("_EmissionColor", new Color(2.1f, 0.62f, 0.1f) * (1.1f * now * (1f + 0.1f * Mathf.Sin(Time.time * 9f))));
        for (int i = 0; i < later.Count; i++) { bool on = now > 0.08f + 0.6f * i / later.Count; if (later[i].activeSelf != on) later[i].SetActive(on); }
    }

    void OnDestroy() { Destroy(light); }
}

// His house: dark stone, black iron, old oak. Iron spikes on the turrets, bowls of cold fire where others have torches, a ram's head on the walls.
public static class DeimosHouse {
    static readonly Dictionary<int, Material> made = new Dictionary<int, Material>();

    public static Material Block(BlockMaterial m, int stage) {
        if (m == BlockMaterial.Ice || m == BlockMaterial.Explosive || GameAssets.I == null) return null;
        int key = (int)m * 4 + stage;
        if (made.TryGetValue(key, out Material mat) && mat != null) return mat;
        Texture2D tex = TexKit.Block(m, stage);
        if (m == BlockMaterial.Glass) mat = Mats.Transparent(new Color(0.45f, 0.85f, 0.82f, 0.92f), 0.9f, tex);
        else mat = Mats.LitTex(tex, m == BlockMaterial.Wood ? new Color(0.5f, 0.38f, 0.29f) : m == BlockMaterial.Metal ? new Color(0.4f, 0.5f, 0.5f) : new Color(0.5f, 0.56f, 0.6f), 0.16f);
        return made[key] = mat;
    }

    public static void Decorate(Fortress f) {
        FortressPlan plan = f.blueprint as FortressPlan;
        if (plan != null && f.blocks.Count == plan.blocks.Count)
            foreach (DecorAnchor a in plan.decor) {
                Block host = a.block >= 0 && a.block < f.blocks.Count ? f.blocks[a.block] : null;
                if (host == null) continue;
                if (a.kind == DecorKind.TurretRoof) Spike(host, a.local);
                else if (a.kind == DecorKind.Torch) Bowl(host.transform, a.local);
                else if (a.kind == DecorKind.Shield) Crest(host.transform, a.local);
            }
        if (BattleManager.I != null) { DeimosSounds.WarmUp(); DeimosKit.LoadGiant(); }
    }

    static void Spike(Block turret, Vector3 at) {
        Transform root = EmpressKit.Pivot("Spike", turret.transform, at);
        float w = Mathf.Min(turret.size.x, turret.size.z);
        ModelKit.MeshPart(root, WorldMeshes.Pyramid(w * 0.56f, w * 0.56f, 0.55f), Vector3.zero, Vector3.one, Mats.Lit(new Color(0.16f, 0.2f, 0.22f), 0.3f));
        EmpressKit.Rod(root, new Vector3(0f, 0.4f, 0f), new Vector3(0f, 1.25f, 0f), 0.06f, 0.008f, DeimosKit.Iron);
        Transform flag = turret.transform.Find("Flag");
        if (flag != null) flag.localPosition = at + Vector3.up * 0.5f;
    }

    static void Bowl(Transform host, Vector3 at) {
        Transform root = EmpressKit.Pivot("Bowl", host, at + new Vector3(0f, 0f, -0.13f));
        ModelKit.MeshPart(root, WorldMeshes.Frustum(8, 0.06f, 0.15f, 0.11f), Vector3.zero, Vector3.one, DeimosKit.Iron);
        for (int k = 0; k < 3; k++) ModelKit.MeshPart(root, MeshKit.Cone(4, 0.055f, 0.2f + 0.08f * (k % 2)), new Vector3(0.055f * (k - 1), 0.09f, 0f), Vector3.one, DeimosKit.Glow, new Vector3(0f, 30f * k, (1 - k) * 16f));
    }

    static void Crest(Transform host, Vector3 at) {
        Transform root = EmpressKit.Pivot("Crest", host, at + new Vector3(0f, 0f, -0.05f));
        ModelKit.MeshPart(root, WorldMeshes.Frustum(8, 0.33f, 0.3f, 0.05f), Vector3.zero, Vector3.one, Mats.Lit(new Color(0.15f, 0.36f, 0.37f), 0.3f), new Vector3(-90f, 0f, 0f));
        DeimosArms.RamHead(root, new Vector3(0f, -0.04f, -0.04f), 0.8f).localRotation = Quaternion.LookRotation(Vector3.right, Vector3.back);
    }
}
