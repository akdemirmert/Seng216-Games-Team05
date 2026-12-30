using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// One fighter on the select screen (FighterStage): the class's own battle model, standing on its pedestal and showing
// off. What it does is its act (FighterActs): a loop of small, quick tricks, written in the fighter's own space, where +x
// is always towards the rival, so the same act plays on the left and, mirrored, on the right.
public class Fighter : MonoBehaviour {
    public HeroClass Hero { get; private set; }
    public int Dir { get; private set; }          // +1 = on the left, looking right
    public int Side => Dir > 0 ? 0 : 1;
    public Color Color { get; private set; }
    public FighterStage Stage { get; private set; }
    public int Round { get; private set; }        // how often the act has played
    public bool Chosen { get; private set; }      // locked in by its player

    public CommanderRig Rig { get; private set; }
    public Transform Space { get; private set; }  // where the act's props live (mirrored for the right side)
    public Transform Root => Rig.transform;
    public Transform Head => Rig.head;
    public Transform Hand => Rig.hand;
    public Transform OffArm { get; private set; }
    public Transform OffHand { get; private set; }

    struct Pose { public Transform t; public Vector3 at, scale; public Quaternion turn; }
    readonly List<Pose> rest = new List<Pose>();   // every joint as the model was built
    readonly List<GameObject> props = new List<GameObject>();
    Vector3 shoulder;
    Coroutine life;

    public static Fighter Create(FighterStage stage, Transform parent, HeroClass hero, Color team, int dir) {
        Fighter f = ModelKit.Root("Fighter " + hero, parent).AddComponent<Fighter>();
        f.Stage = stage;
        f.Hero = hero;
        f.Dir = dir;
        f.Color = ClassDefs.Get(hero).color;
        f.Rig = CommanderModel.Build(hero, team, dir, f.transform);
        f.Space = ModelKit.Root("Space", f.transform).transform;
        f.Space.localScale = new Vector3(dir, 1f, 1f);
        f.shoulder = f.Rig.armPivot.localPosition;
        f.OffArm = f.Find("OffArm");
        if (f.OffArm == null) f.OffArm = f.Rig.body;
        f.OffHand = ModelKit.Root("Off Hand", f.OffArm).transform;
        f.OffHand.localPosition = new Vector3(0f, -0.46f, 0f);
        foreach (Transform t in f.Rig.GetComponentsInChildren<Transform>(true))
            f.rest.Add(new Pose { t = t, at = t.localPosition, scale = t.localScale, turn = t.localRotation });
        return f;
    }

    // Slides in from its own edge of the screen, lands, and the show begins.
    public void Enter() { Play(Entrance()); }

    // Chosen: a flourish, then the show goes on from its start.
    public void Choose() { Chosen = true; Play(Flourish()); }

    void Play(IEnumerator first) {
        if (life != null) StopAllCoroutines();
        Reset();
        life = StartCoroutine(Live(first));
    }

    IEnumerator Live(IEnumerator first) {
        yield return first;
        for (Round = 0; ; Round++) {
            yield return FighterActs.Of(Hero)(this);
            Reset();
            yield return Wait(0.5f);
        }
    }

    IEnumerator Entrance() {
        VFX.Dust(At(-0.3f, 0.05f), 0.5f, new Color(Color.r * 0.4f, Color.g * 0.4f, Color.b * 0.4f, 0.5f));
        yield return Over(0.2f, k => {
            transform.localPosition = new Vector3(-Dir * 1.5f * (1f - k) * (1f - k), 0f, 0f);
            Lean(22f * (1f - k));
        });
        transform.localPosition = Vector3.zero;
        Rig.Flash(Color.Lerp(Color, Color.white, 0.5f), 0.3f);
        VFX.Ring(At(0f, 0.9f), 1.5f, Color, 0.35f, 0.12f);
        yield return Over(0.22f, k => { Lean(-7f * Mathf.Sin(k * Mathf.PI)); Squash(1f + 0.05f * Mathf.Sin(k * Mathf.PI)); });
        Lean(0f);
        Squash(1f);
    }

    IEnumerator Flourish() {
        Rig.Flash(Color.white, 0.45f);
        VFX.MagicBurst(At(0f, 1f), Color, 0.6f);
        VFX.Ring(At(0f, 0.9f), 2.6f, Color, 0.45f, 0.2f);
        VFX.LightFlash(At(0f, 1.2f, -0.6f), Color, 7f, 7f, 0.5f);
        yield return Over(0.16f, k => Squash(1f - 0.14f * k));
        yield return Over(0.42f, k => {
            float s = Mathf.Sin(k * Mathf.PI);
            Squash(Mathf.Lerp(0.86f, 1f, UIKit.EaseOutBack(k)));
            Lift(0.28f * s);
            Arm(Mathf.Lerp(Rig.armRest, 168f, UIKit.EaseOutBack(k)));
        });
        yield return Wait(0.35f);
        yield return Over(0.2f, k => Arm(Mathf.Lerp(168f, Rig.armRest, Ease(k))));
    }

    // ------------------------------------------------------------------ what the acts use
    // Every joint back as it was built, every prop gone.
    void Reset() {
        foreach (GameObject p in props) if (p != null) { p.SetActive(false); Destroy(p); }
        props.Clear();
        foreach (Pose p in rest) {
            if (p.t == null) continue;
            p.t.localPosition = p.at;
            p.t.localRotation = p.turn;
            p.t.localScale = p.scale;
        }
        transform.localPosition = Vector3.zero;
        Rig.gameObject.SetActive(true);
        if (Rig.TryGetComponent(out DeimosBody his)) his.Rest();
        Rig.SetArm(Rig.armRest);
        if (Rig.TryGetComponent(out TwinsBody twins)) twins.free = false;
        if (Rig.TryGetComponent(out LoverBody lover)) { lover.holds = null; lover.empty = false; }
        Stage.Dread(Side, 0f);
    }

    public GameObject Own(GameObject prop) { props.Add(prop); return prop; }

    public Transform Prop(string name, Transform parent = null) { return Own(ModelKit.Root(name, parent != null ? parent : Space)).transform; }

    // A weapon's model, scaled so that its longest side is `size` metres.
    public Transform Weapon(WeaponId id, float size) {
        Transform holder = Prop("Prop " + id);
        GameObject m = WeaponFactory.CreateModel(id, holder);
        float longest = 0.01f;
        foreach (MeshRenderer r in m.GetComponentsInChildren<MeshRenderer>()) longest = Mathf.Max(longest, r.bounds.size.x, r.bounds.size.y);
        m.transform.localScale *= size / longest;
        return holder;
    }

    public Transform Find(string joint) {
        foreach (Transform t in Rig.GetComponentsInChildren<Transform>(true)) if (t.name == joint) return t;
        return null;
    }

    // World position of a point in the fighter's space.
    public Vector3 At(float x, float y, float z = -0.4f) { return Space.TransformPoint(new Vector3(x, y, z)); }

    public Vector3 HandAt => Space.InverseTransformPoint(Rig.hand.position);
    public Vector3 OffHandAt => Space.InverseTransformPoint(OffHand.position);

    // 0 = hanging, 90 = pointing at the rival, 180 = straight up; `reach` swings it towards the viewer.
    public void Arm(float deg, float reach = 0f) { Rig.SetArm(deg, reach); }

    // After Arm: the whole arm this far round towards the viewer, so that something big in the hand passes in front of him.
    public void Ahead(float deg) { Rig.armPivot.localRotation = Quaternion.Euler(0f, deg, 0f) * Rig.armPivot.localRotation; }

    // The other arm: 0 = hanging, negative = out and up on the far side.
    public void Off(float deg, float reach = 0f) { OffArm.localRotation = Quaternion.Euler(reach, 0f, deg); }

    // Head: down, towards the rival, tilted.
    public void Look(float down, float side = 0f, float tilt = 0f) { Rig.head.localRotation = Quaternion.Euler(-down, -12f - side, tilt); }

    public void Turn(float deg) {
        Rig.body.localRotation = Quaternion.Euler(0f, -15f - deg, 0f);
        Rig.armPivot.localPosition = Quaternion.Euler(0f, -deg, 0f) * shoulder;
    }
    public void Lift(float y) { Rig.transform.localPosition = new Vector3(Rig.transform.localPosition.x, y, Rig.transform.localPosition.z); }
    public void Lean(float towardsRival) { Rig.transform.localRotation = Quaternion.Euler(0f, 0f, -towardsRival * Dir); }
    public void Squash(float height) { Rig.transform.localScale = new Vector3(Dir * (2f - height), height, 1f); }

    // A trick's sounds are loud the first time and fade into the background as it repeats.
    float Loud => Round == 0 ? 1f : 0.3f;
    public void Sound(AudioClip clip, float volume, float pitch = 1f) { SFX.PlayClip(clip, transform.position, volume * Loud, pitch); }
    public void Sound(SoundId id, float volume, float pitch = 1f) { SFX.Play(id, transform.position, volume * Loud, pitch); }

    public static float Ease(float k) { return Mathf.SmoothStep(0f, 1f, k); }

    // Runs `step` with 0..1 over `seconds`, the last call always with 1.
    public IEnumerator Over(float seconds, Action<float> step) {
        for (float t = 0f; t < seconds; t += Time.deltaTime) { step(t / seconds); yield return null; }
        step(1f);
    }

    public IEnumerator Wait(float seconds) { yield return Over(seconds, k => { }); }
}
