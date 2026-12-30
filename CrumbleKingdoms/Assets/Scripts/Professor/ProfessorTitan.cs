using System;
using System.Collections;
using UnityEngine;

// One of his enormous arms: upper arm, forearm and a hand that can close. Places are in the space of whatever it hangs on.
public class MightyArm {
    const float Upper = 3.5f, Fore = 3.3f;
    public const float HandSize = 0.72f;
    public GreatHand hand;
    public float size;
    Transform upper, fore;
    int side;

    public static MightyArm Create(Transform parent, int side, float size) {
        MightyArm a = new MightyArm { side = side, size = size };
        a.upper = ProfessorKit.Piece(parent, ProfessorKit.Part.Upper, Vector3.zero, Vector3.one).transform;
        a.fore = ProfessorKit.Piece(parent, ProfessorKit.Part.Fore, Vector3.zero, Vector3.one).transform;
        a.hand = GreatHand.Create(parent, "Hand", HandSize * size, ProfessorKit.Skin, side > 0, ProfessorKit.HandParts);      // the sculpted hand is a right one
        foreach (Renderer r in a.hand.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; r.receiveShadows = true; }
        return a;
    }

    // Shoulder and wrist decide everything; the elbow goes towards `pole`. A reach longer than the arm stretches it. Both bones
    // turn with the bend: the biceps looks into it, the point of the elbow out of it, and a hand in line with the forearm shows
    // its palm to the same side as the biceps.
    // turn = how the hand itself looks (null = in line with the forearm), roll = degrees the forearm turns its palm down.
    public void Bend(Vector3 shoulder, Vector3 wrist, Vector3 pole, Quaternion? turn = null, float roll = 0f) {
        float u = Upper * size, f = Fore * size;
        Vector3 d = wrist - shoulder;
        float dist = Mathf.Max(0.3f, d.magnitude), stretch = Mathf.Max(1f, dist / ((u + f) * 0.985f));
        u *= stretch; f *= stretch;
        Vector3 dir = d / dist, off = Vector3.ProjectOnPlane(pole - shoulder, dir).normalized;
        float along = (u * u - f * f + dist * dist) / (2f * dist);
        Vector3 elbow = shoulder + dir * along + off * Mathf.Sqrt(Mathf.Max(0f, u * u - along * along));
        Vector3 hinge = Vector3.Cross(dir, off), down = (wrist - elbow).normalized, back = Vector3.Cross(hinge, down);
        Quaternion palm = turn ?? Quaternion.LookRotation(Quaternion.AngleAxis(-roll * side, down) * back, down);
        // The forearm takes most of the hand's turn, the wrist only the rest of it.
        float twist = Vector3.SignedAngle(back, Vector3.ProjectOnPlane(palm * Vector3.forward, down), down);
        Set(upper, shoulder, elbow, Vector3.Cross(hinge, (elbow - shoulder).normalized), stretch);
        Set(fore, elbow, wrist, Quaternion.AngleAxis(twist * 0.6f, down) * back, stretch);
        hand.transform.localPosition = wrist + down * 0.1f * size;
        hand.transform.localRotation = palm;
    }

    // back = where the back of the arm looks
    void Set(Transform t, Vector3 from, Vector3 to, Vector3 back, float stretch) {
        t.localPosition = from;
        t.localRotation = Quaternion.LookRotation(back, from - to);
        t.localScale = new Vector3(size * side, size * stretch, size);
    }

    public void Show(bool on) { upper.gameObject.SetActive(on); fore.gameObject.SetActive(on); hand.gameObject.SetActive(on); }

    // Where the wrist has to be for the middle of the closed hand to be at `at`.
    public Vector3 WristFor(Vector3 at, Quaternion turn) { return at - turn * (GreatHand.Grip * HandSize * size); }

    // A hand whose palm looks along `palm` with the fingers towards `fingers`.
    public static Quaternion Facing(Vector3 palm, Vector3 fingers) { return Quaternion.LookRotation(-palm, fingers); }
}

// What gets up out of the sea behind the Professor: himself, about three times too much of everything, waist deep in it. He has the
// weapons and the player's aim (Commander.titan); the small one goes on standing in the fortress and taking the damage.
public class ProfessorTitan : Titan {
    const float Size = 2f, Back = 15f, Behind = 15f, Yaw = 50f, Deep = 23f;
    static readonly Vector3 Shoulder = new Vector3(3.05f, 6.1f, 0.1f), RestElbow = new Vector3(5.3f, 3.7f, -0.7f), RestWrist = new Vector3(4.3f, 1.6f, -3f), HeadAt = new Vector3(0f, 7.5f, -0.32f), Hip = new Vector3(1.22f, -0.55f, 0.12f), Knee = new Vector3(0f, -4.92f, 0f);
    static readonly Vector4 Standing = new Vector4(3f, 5f, 3f, 5f);

    // An arm of his that is told where to go: a place in the world, or one of his own space given for the left arm (the right
    // one mirrors it): x outwards, y up, z backwards. Neither = his fighting stance.
    public class Limb {
        public MightyArm arm;
        public int side;
        public Vector3? goal, pose;
        public Quaternion? turn, own;   // how the hand looks: in the world, in his own space
        public Vector3 elbow;           // local; where it points now
        public Quaternion wrist = Quaternion.identity;      // the hand against the forearm, now
        public float speed = 7f, turning = 13f, curl = 1f, roll, rolled;
        public Vector3 at;              // local, now
        public float[] fingers;         // each finger for itself (null = curl)
    }

    public Fortress f;
    public Limb left, right;            // he looks at the enemy and at us: the right arm is the nearer one to us, the left one is nearer to the enemy
    public float sunk = 1f, lift, twist, lean, flex, nod;      // nod: his chin goes down (degrees)
    public Vector4 legs = Standing;     // left thigh forwards, left knee bent, right thigh, right knee (degrees)
    Vector4 legsNow = Standing;
    readonly Transform[] thighs = new Transform[2], shins = new Transform[2];
    bool biceps;
    float twistNow, leanNow, nodNow;
    Transform head, eyes, torso;
    float x0, t, foamAt, blinkAt = 2f, aimed = -999f;
    float facing;

    public static ProfessorTitan Create(Fortress f) {
        ProfessorTitan p = new GameObject("Professor, the other one").AddComponent<ProfessorTitan>();
        p.f = f;
        p.Build();
        p.x0 = p.PlaceX;
        p.facing = f.Facing;
        f.commander.titan = p;
        p.Pose(0f, true);
        return p;
    }

    void Build() {
        torso = ProfessorKit.Piece(transform, ProfessorKit.Part.Torso, Vector3.zero, Vector3.one).transform;
        head = EmpressKit.Pivot("Head", transform, HeadAt, new Vector3(4f, 0f, 0f));
        eyes = ProfessorLook.Head(head, 1.12f);
        left = NewLimb(1);
        right = NewLimb(-1);
        ProfessorKit.Piece(transform, ProfessorKit.Part.Hips, Vector3.zero, Vector3.one);
        for (int i = 0; i < 2; i++) {
            thighs[i] = ProfessorKit.Piece(transform, ProfessorKit.Part.Thigh, Mirror(Hip, 1 - 2 * i), new Vector3(1 - 2 * i, 1f, 1f)).transform;
            shins[i] = ProfessorKit.Piece(thighs[i], ProfessorKit.Part.Shin, Knee, Vector3.one).transform;
        }
        ModelKit.SetLayer(gameObject, Layers.Effect);
    }

    Limb NewLimb(int side) {
        Limb l = new Limb { arm = MightyArm.Create(transform, side, 1f), side = side, at = Mirror(RestWrist, side) };
        l.elbow = Mirror(RestElbow - Shoulder, side).normalized;
        return l;
    }

    static Vector3 Mirror(Vector3 v, int side) { return new Vector3(v.x * side, v.y, v.z); }

    // The bust for the pictures of the HUD: the same figure, standing still.
    public static void Statue(Transform parent, float size, out Transform head) {
        Transform root = EmpressKit.Pivot("Bust", parent, Vector3.zero);
        root.localScale = Vector3.one * size;
        ProfessorKit.Piece(root, ProfessorKit.Part.Torso, Vector3.zero, Vector3.one);
        ProfessorKit.Piece(root, ProfessorKit.Part.Hips, Vector3.zero, Vector3.one);
        head = EmpressKit.Pivot("Head", root, HeadAt, new Vector3(4f, 0f, 0f));
        ProfessorLook.Head(head, 1.12f);
        foreach (int side in new[] { 1, -1 }) {
            MightyArm a = MightyArm.Create(root, side, 1f);
            a.hand.All(1f);
            a.hand.Apply();
            a.Bend(Mirror(Shoulder, side), Mirror(RestWrist, side), Mirror(Shoulder + (RestElbow - Shoulder) * 3f, side));
        }
    }

    // ------------------------------------------------------------------ where he is
    float PlaceX => f.transform.position.x - f.Facing * Back;
    public int Facing => f.Facing;
    public Vector3 Waist => new Vector3(x0, World.WaterY, Behind);
    public override Vector3 LaunchPoint => new Vector3(PlaceX + f.Facing * 8.5f, f.transform.position.y + 12.5f, 0f);
    public override Bounds Seen => new Bounds(new Vector3(PlaceX, 4f, 0f), new Vector3(16f, 21f, 1f));
    public Vector3 Glasses => head.TransformPoint(new Vector3(0f, 1.36f * 1.12f, -1.15f));
    public Transform Head => head;

    // A place given from his own point of view, in metres of his own size: x towards the enemy, y up from the water, z away from us.
    public Vector3 Around(float x, float y, float z) { return new Vector3(x0 + f.Facing * x, World.WaterY + y, Behind + z); }

    public override void Aim(float angle) { aimed = Time.time; aimAngle = angle; }
    float aimAngle;
    public override void Rest() { aimed = -999f; }
    public override void Begin() { busy = true; right.goal = null; }                  // the aim is over, his arm belongs to the act

    // Both arms up, fists to the head ("double biceps").
    public void Biceps(bool on) { biceps = on; }

    public override void Free() {
        biceps = false;
        left.goal = right.goal = left.pose = right.pose = null; left.turn = right.turn = left.own = right.own = null; left.curl = right.curl = 1f; left.speed = right.speed = 7f; left.turning = right.turning = 13f; left.roll = right.roll = 0f; left.fingers = right.fingers = null; twist = lean = nod = 0f; legs = Standing; busy = false;
    }

    void LateUpdate() {
        if (f == null) { Destroy(gameObject); return; }
        float dt = Time.deltaTime;
        t += dt;
        if (!busy && !leaving) {
            if (!f.CommanderAlive || f.defeated) StartCoroutine(Leave());
            else if (Mathf.Abs(PlaceX - x0) > 2f) StartCoroutine(Move());
        }
        Pose(dt, false);
    }

    bool leaving;

    // The small one has fallen: the big one goes under.
    IEnumerator Leave() {
        leaving = true;
        yield return Sink(1f, 1.6f);
        gameObject.SetActive(false);
    }

    // The Empress has exiled him to the other island: he dives and comes up behind it.
    IEnumerator Move() {
        leaving = true;
        yield return Sink(1f, 0.7f);
        x0 = PlaceX;
        yield return Sink(0f, 0.9f);
        leaving = false;
    }

    // The throwing hand drawn back behind his shoulder, away from where it will throw.
    public Vector3 Cocked(Vector3 dir) { return Around(-7.5f, 16f, -6.5f) - dir * 2.5f; }

    public IEnumerator Sink(float to, float seconds) {
        float from = sunk;
        VFX.Splash(new Vector3(x0, World.WaterY, Behind - 4f), 5f);
        ProfessorSounds.Play(ProfessorSounds.Burst, Waist, 0.8f);
        for (float k = 0f; k < 1f; ) { k = Mathf.Min(1f, k + Time.deltaTime / seconds); sunk = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, k)); yield return null; }
    }

    // ------------------------------------------------------------------ the pose of this frame
    void Pose(float dt, bool now) {
        facing = f != null ? f.Facing : facing;
        float breath = Mathf.Sin(t * 1.7f);
        transform.localScale = new Vector3(facing * Size, Size, Size);
        transform.position = new Vector3(x0, World.WaterY - 0.6f - Deep * sunk + lift + 0.12f * breath, Behind);
        float soft = now ? 1f : 1f - Mathf.Exp(-11f * dt);
        twistNow = Mathf.Lerp(twistNow, twist, soft);
        leanNow = Mathf.Lerp(leanNow, lean, soft);
        nodNow = Mathf.Lerp(nodNow, nod, soft);
        transform.rotation = Quaternion.Euler(0f, -(Yaw + twistNow) * facing, 0f) * Quaternion.Euler(leanNow, 0f, 0f);
        float chest = 1f + 0.01f * breath + 0.035f * flex;
        torso.localScale = new Vector3(chest, 1f, chest);
        head.localPosition = HeadAt + new Vector3(0f, 0.04f * breath, 0f);
        head.localRotation = Quaternion.Euler(4f - nodNow + 1.2f * Mathf.Sin(t * 0.9f), 9f * Mathf.Sin(t * 0.37f), 2f * Mathf.Sin(t * 0.53f));
        legsNow = Vector4.Lerp(legsNow, legs, now ? 1f : 1f - Mathf.Exp(-9f * dt));
        for (int i = 0; i < 2; i++) {
            thighs[i].localRotation = Quaternion.Euler(0f, 0f, 5f * (1 - 2 * i)) * Quaternion.Euler(legsNow[i * 2], 0f, 0f);
            shins[i].localRotation = Quaternion.Euler(-legsNow[i * 2 + 1], 0f, 0f);
        }
        blinkAt -= dt;
        eyes.localScale = new Vector3(1f, blinkAt < 0.12f && blinkAt > 0f ? 0.1f : 1f, 1f);
        if (blinkAt < 0f) blinkAt = UnityEngine.Random.Range(2f, 5f);
        flex = Mathf.MoveTowards(flex, 0f, dt * 4f);

        bool aiming = Time.time < aimed + 0.25f && !busy;
        if (!busy) right.goal = aiming ? Cocked(Quaternion.Euler(0f, 0f, aimAngle * facing) * Vector3.right * facing) : (Vector3?)null;
        if (aiming) right.speed = 9f;
        Follow(left, dt, now, breath);
        Follow(right, dt, now, breath);

        if (sunk > 0.9f || lift > 2f) return;
        foamAt -= dt;
        if (foamAt > 0f) return;                       // the sea does not leave him alone
        foamAt = 0.12f;
        Vector3 at = new Vector3(x0 + UnityEngine.Random.Range(-8f, 8f), World.WaterY + 0.15f, Behind - 5.5f + UnityEngine.Random.Range(-1f, 1f));
        FxLayers.Foam.Emit(at, new Vector3(0f, 0.2f, 0f), UnityEngine.Random.Range(1.4f, 2.8f), 1.4f, new Color(1f, 1f, 1f, 0.5f));
    }

    // How far from the middle a wrist has to stay to be outside of him: chest and head (his own space).
    static Vector3 Clear(Vector3 p) {
        if (p.y < 6.9f) {
            Vector2 q = new Vector2(p.x / 3.7f, p.z / 3f);
            float k = q.magnitude;
            if (k < 1f && k > 0.01f) { p.x /= k; p.z /= k; }
        }
        Vector3 d = p - (HeadAt + Vector3.up * 1.5f);
        return d.magnitude < 2.6f ? p + d.normalized * (2.6f - d.magnitude) : p;
    }

    // Where a human elbow goes: down and out while the hand is low, out and a little forward when it is above the shoulder.
    static Vector3 ElbowFor(Vector3 reach) {
        float up = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.1f, 0.75f, reach.normalized.y));
        return Vector3.Lerp(new Vector3(0.66f, -0.71f, -0.05f), new Vector3(1f, -0.05f, -0.3f), up);
    }

    void Follow(Limb l, float dt, bool now, float breath) {
        float Soft(float rate) { return now ? 1f : 1f - Mathf.Exp(-rate * dt); }
        Vector3 shoulder = Mirror(Shoulder, l.side) + new Vector3(0f, 0.05f * breath, 0f);
        bool flexing = biceps && !l.goal.HasValue && !l.pose.HasValue;
        Vector3 goal = l.goal.HasValue ? transform.InverseTransformPoint(l.goal.Value)
                     : Mirror(l.pose ?? (flexing ? new Vector3(4.6f, 9.2f, -0.9f) : RestWrist + new Vector3(0f, 0.12f * Mathf.Sin(t * 1.7f - 0.5f), 0.1f * Mathf.Sin(t * 1.1f + l.side))), l.side);
        l.at = Clear(shoulder + Vector3.Slerp(l.at - shoulder, goal - shoulder, Soft(l.speed)));      // around the shoulder, never through it
        l.elbow = Vector3.Slerp(l.elbow, Mirror(flexing ? new Vector3(1f, 0.05f, 0f) : ElbowFor(Mirror(l.at - shoulder, l.side)), l.side), Soft(12f)).normalized;
        for (int i = 0; i < 5; i++) l.arm.hand.curl[i] = Mathf.Lerp(l.arm.hand.curl[i], l.fingers != null ? l.fingers[i] : l.curl, Soft(14f));
        l.arm.hand.Apply();

        l.rolled = Mathf.Lerp(l.rolled, l.roll, Soft(10f));
        l.arm.Bend(shoulder, l.at, shoulder + l.elbow * 10f, null, l.rolled);
        Quaternion inline = l.arm.hand.transform.localRotation, turn = inline;
        if (l.own.HasValue) turn = l.own.Value;
        else if (l.turn.HasValue) turn = Quaternion.LookRotation(transform.InverseTransformVector(l.turn.Value * Vector3.forward), transform.InverseTransformVector(l.turn.Value * Vector3.up));      // from the world into his (mirrored) space
        l.wrist = Quaternion.Slerp(l.wrist, Quaternion.Inverse(inline) * turn, Soft(l.turning));
        if (Quaternion.Angle(l.wrist, Quaternion.identity) > 1f) l.arm.Bend(shoulder, l.at, shoulder + l.elbow * 10f, inline * l.wrist);
    }

    // A hand in his own space: where the palm looks and where the fingers point, given for the left hand (the right one mirrors it).
    public static Quaternion Own(int side, Vector3 palm, Vector3 fingers) { return MightyArm.Facing(Mirror(palm, side).normalized, Mirror(fingers, side).normalized); }

    // Palm on palm (the wrists are 0.72 apart then).
    public bool Joined => left.at.x - right.at.x < 0.8f;

    public Vector3 HandAt(Limb l) { return l.arm.hand.transform.TransformPoint(GreatHand.Grip); }

    void OnDestroy() { if (f != null && f.commander != null && f.commander.titan == this) f.commander.titan = null; }
}
