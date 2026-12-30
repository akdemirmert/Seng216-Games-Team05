using System.Collections.Generic;
using UnityEngine;

// Deimos as large as dread makes him. The sculpted parts (DeimosKit.Part) on a small skeleton, posed from a few numbers: where each hand is wanted, whether it
// is a fist, where he looks, how far he leans. His front is -z, his feet are far below; 1 unit of his own space is `size` metres.
public class DeimosGiant : MonoBehaviour {
    const float UpperLength = 3f, ForeLength = 2.75f;
    static readonly Vector3 Neck = new Vector3(0f, 8.1f, -0.45f);

    public class Arm {
        public float side;
        public Transform upper, fore, fist, open;
        public Vector3 shoulder, pole, rest, at;             // in his own space
        public Vector3? reach;                               // where the wrist is wanted; null = rest
        public Quaternion? turn;                             // how the hand is held (his own space); null = straight on from the forearm
        public float speed = 9f;
        public bool shut = true;
        public bool over = true;                             // how a fist turns with the arm: palm to the front while it is raised, down when it points at us, the back of the hand when it hangs
        public float overNow = 1f;                           // (not while it holds somebody, and never the open hand)
        public Transform Hand => shut ? fist : open;
        public float busy;                                   // until that moment of the song somebody uses it
        public bool deep;                                    // comes out of the lava, and is not to be seen while nobody uses it
    }

    public readonly Arm left = new Arm { side = -1f }, right = new Arm { side = 1f };
    public Arm deepLeft, deepRight;                          // only where there is lava (Deepen)
    readonly List<Arm> arms = new List<Arm>();
    public Transform head, body;
    public float fury, fire, down, side, lean, bow;          // wanted: looks down / to his left, leans to his left, bows forward (degrees)
    readonly List<Material> skins = new List<Material>();
    float furyNow, downNow, sideNow, leanNow, bowNow, breath;

    public static DeimosGiant Create(Transform parent, float size) {
        DeimosGiant g = EmpressKit.Pivot("Deimos, risen", parent, Vector3.zero).gameObject.AddComponent<DeimosGiant>();
        g.transform.localScale = Vector3.one * size;
        g.Build();
        return g;
    }

    Material Skin(Vector4 zone) {
        Material m = DeimosKit.NewBody(zone, skins.Count * 3.7f);
        m.SetFloat("_Rim", 0.34f);
        m.SetColor("_BaseColor", new Color(0.64f, 0.56f, 0.53f));
        skins.Add(m);
        return m;
    }

    void Build() {
        Material plain = Skin(Vector4.zero);
        body = EmpressKit.Pivot("Body", transform, Vector3.zero);
        DeimosKit.Piece(body, DeimosKit.Part.Torso, Skin(new Vector4(2.2f, 6.9f, -1.1f, 2.3f)));
        DeimosKit.Piece(body, DeimosKit.Part.Legs, plain);
        head = EmpressKit.Pivot("Head", body, Neck);
        DeimosKit.Piece(head, DeimosKit.Part.Head, Skin(new Vector4(0.7f, 1.7f, -0.8f, 1.1f)));
        Limb(left, plain, plain);
        Limb(right, Skin(new Vector4(0f, -0.6f, 0f, 2.1f)), plain);
        Pose(0f);
    }

    // Two more, charred and full of cracks, for whatever his own hands have no time for. Whoever has the lava says where they come out of it.
    public void Deepen() {
        Material burnt = Skin(new Vector4(0f, -1.5f, 0f, 9f));
        burnt.SetColor("_BaseColor", new Color(0.34f, 0.27f, 0.25f));
        Limb(deepLeft = new Arm { side = -1f, deep = true }, burnt, burnt);
        Limb(deepRight = new Arm { side = 1f, deep = true }, burnt, burnt);
    }

    void Limb(Arm a, Material upper, Material fore) {
        arms.Add(a);
        a.shoulder = new Vector3(a.side * 3.6f, 6.45f, 0f);
        a.pole = new Vector3(a.side * 7.5f, 3f, 1.5f);
        a.rest = a.at = new Vector3(a.side * 4.6f, 1.4f, -1.6f);
        Vector3 mirror = new Vector3(a.side, 1f, 1f);
        a.upper = EmpressKit.Pivot("Upper arm", body, a.shoulder);
        DeimosKit.Piece(a.upper, DeimosKit.Part.Upper, upper).transform.localScale = mirror;
        a.fore = EmpressKit.Pivot("Forearm", body, a.shoulder);
        DeimosKit.Piece(a.fore, DeimosKit.Part.Fore, fore).transform.localScale = mirror;
        a.fist = EmpressKit.Pivot("Fist", body, a.at);
        DeimosKit.Piece(a.fist, DeimosKit.Part.Fist, fore).transform.localScale = mirror;
        a.open = EmpressKit.Pivot("Open hand", body, a.at);
        DeimosKit.Piece(a.open, DeimosKit.Part.Hand, fore).transform.localScale = mirror;
    }

    public Vector3 Local(Vector3 world) { return body.InverseTransformPoint(world); }
    public Vector3 Eyes => head.TransformPoint(new Vector3(0f, 1.1f, -1.2f));
    // The middle of a closed hand, in the world.
    public Vector3 Grip(Arm a) { return a.Hand.TransformPoint(new Vector3(0f, -0.7f, -0.45f)); }

    static float Ease(float now, float want, float rate, float dt) { return Mathf.Lerp(now, want, 1f - Mathf.Exp(-rate * dt)); }

    public void Pose(float dt, float beat = 0f) {
        breath += dt;
        furyNow = Ease(furyNow, fury, 5f, dt);
        downNow = Ease(downNow, down, 8f, dt);
        sideNow = Ease(sideNow, side, 8f, dt);
        leanNow = Ease(leanNow, lean, 9f, dt);
        bowNow = Ease(bowNow, bow, 11f, dt);
        float air = Mathf.Sin(breath * 1.6f);
        body.localRotation = Quaternion.Euler(-bowNow, 0f, leanNow);
        body.localPosition = new Vector3(0f, 0.05f * air + 0.12f * beat, 0f);
        head.localRotation = Quaternion.Euler(-downNow + bowNow * 0.6f + 1.2f * air, sideNow, -leanNow * 0.5f);
        foreach (Arm a in arms) {
            bool rests = a.deep && a.reach == null && (a.at - a.rest).sqrMagnitude < 0.2f;
            a.upper.gameObject.SetActive(!rests);
            a.fore.gameObject.SetActive(!rests);
            if (rests) { a.at = a.rest; a.fist.gameObject.SetActive(false); a.open.gameObject.SetActive(false); continue; }
            Vector3 idle = a.rest + new Vector3(0f, 0.12f * air, 0.1f * Mathf.Sin(breath * 0.9f + a.side));
            a.at = Vector3.Lerp(a.at, a.reach ?? idle, 1f - Mathf.Exp(-a.speed * dt));
            a.overNow = Mathf.MoveTowards(a.overNow, a.over && a.shut ? 1f : 0f, dt * 6f);
            Bend(a);
        }
        foreach (Material m in skins) { m.SetFloat("_Fury", Mathf.Clamp01(furyNow + 0.25f * beat)); m.SetFloat("_Fire", fire); }
    }

    // Two bones from the shoulder to the wrist, the elbow towards its pole. What is out of reach is reached by stretching both a little.
    void Bend(Arm a) {
        Vector3 d = a.at - a.shoulder;
        float dist = Mathf.Max(0.9f, d.magnitude), stretch = Mathf.Max(1f, dist / ((UpperLength + ForeLength) * 0.985f)), u = UpperLength * stretch, f = ForeLength * stretch;
        Vector3 dir = d.normalized, pole = Vector3.ProjectOnPlane(a.pole - a.shoulder, dir).normalized;
        float along = (u * u - f * f + dist * dist) / (2f * dist);
        Vector3 elbow = a.shoulder + dir * along + pole * Mathf.Sqrt(Mathf.Max(0f, u * u - along * along)), wrist = a.shoulder + dir * dist;
        Quaternion q = Set(a.upper, a.shoulder, elbow, stretch);
        q = Set(a.fore, elbow, wrist, stretch);
        a.fist.gameObject.SetActive(a.shut);
        a.open.gameObject.SetActive(!a.shut);
        a.Hand.localPosition = wrist;
        a.Hand.localRotation = a.turn ?? Quaternion.Slerp(q, Over((elbow - wrist).normalized), a.overNow);
    }

    // The wrist straight, and the hand turning with the arm: its axis across stays where it is.
    static Quaternion Over(Vector3 up) { return Quaternion.LookRotation(Vector3.Cross(Vector3.ProjectOnPlane(Vector3.left, up).normalized, up), up); }

    static Quaternion Set(Transform t, Vector3 from, Vector3 to, float stretch) {
        Vector3 up = (from - to).normalized, ahead = Vector3.ProjectOnPlane(Vector3.forward, up);
        if (ahead.sqrMagnitude < 0.02f) ahead = Vector3.ProjectOnPlane(Vector3.up, up);     // pointing straight at us
        t.localPosition = from;
        t.localScale = new Vector3(1f, stretch, 1f);
        return t.localRotation = Quaternion.LookRotation(ahead, up);
    }

    void OnDestroy() { foreach (Material m in skins) Destroy(m); }
}
