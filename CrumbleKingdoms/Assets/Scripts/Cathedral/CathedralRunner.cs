using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Something on the course that does something to the runner. Where it is at any moment is a pure function of the song's time,
// so the bot can look ahead. Rects are in the run's plane: x along the nave, y up.
public abstract class Hazard {
    public float x, width = 1f, damage;              // centre and reach along the course; 0 damage = it only gets in the way
    public float until = float.MaxValue;             // gone after this moment of the song
    public string name;
    public bool blind;                               // the bot will not see this one coming
    public Transform root;

    public virtual void Build(Transform parent) { }
    public virtual void Tick(float t, float dt, CathedralRun run) { }
    public virtual bool Harm(float t, out Rect r) { r = default; return false; }          // touching this hurts
    public virtual bool Wall(float t, out Rect r) { r = default; return false; }          // this is solid: it carries him back
    public virtual float Wind(float t, Rect body) { return 0f; }                         // > 0: thrown up at this speed
    public virtual float Drag(float t, Rect body, bool grounded) { return 0f; }          // how much of his speed it takes
    public virtual float Shove(float t, Rect body) { return 0f; }                        // a push back, metres per second
    public virtual void OnHit(CathedralRun run) { }
    public virtual void Remove() { if (root != null) Object.Destroy(root.gameObject); }
}

public struct RunnerInput { public float axis; public bool jump, hold, down, dash; }

// Where he is and what he is doing. Copied freely: the bot runs copies of it into the future.
public struct RunnerState {
    public float off, y, vy;                         // how far ahead of (behind) the pace he is; height; climb speed
    public float coyote, buffer, dash, dashWait, safe, fling, shove, drop;
    public bool grounded, cutting;
    public float hurt;                               // damage taken in the last step
    public bool fell, caught;                        // into a pit; by the collapse behind him
    public Hazard by;
}

// The runner: how he moves, what can hurt him, his figure, and the hands (a player's or a bot's) that steer him.
public class CathedralRunner {
    public const float Gravity = 46f, JumpSpeed = 15.2f, Half = 0.34f, Tall = 1.7f, Left = -5f, Right = 7f;
    public const float DashTime = 0.22f, DashWait = 1.5f, MoveSpeed = 6.2f;
    public const float Scale = 1.25f;

    readonly CathedralRun run;
    public readonly Fortress f;
    public RunnerState s;
    public float slow;                               // 0..1: Beethoven
    public readonly Transform figure;
    readonly CommanderRig rig;
    readonly List<Transform> legs = new List<Transform>();
    Renderer[] skins;
    float stride, plan, lean;
    RunnerInput chosen;
    float jumpHeld;
    readonly float error;

    public CathedralRunner(CathedralRun run, Fortress f) {
        this.run = run;
        this.f = f;
        s.grounded = true;
        float skill = f.setup.ai != null ? Mathf.InverseLerp(9f, 1f, f.setup.ai.aimError) : 0.7f;
        error = Mathf.Lerp(0.26f, 0.05f, skill);
        figure = Figure(f, run.transform, out rig, legs);
        skins = figure.GetComponentsInChildren<Renderer>();
    }

    public float WorldX => run.Pace + s.off;
    public Vector3 Local => new Vector3(WorldX, s.y, 0f);
    public Vector3 World => CathedralKit.Origin + Local;
    public bool Human => f.IsHuman;

    // A copy of his commander's figure on legs that can walk.
    public static Transform Figure(Fortress f, Transform parent, out CommanderRig rig, List<Transform> legs) {
        Transform holder = EmpressKit.Pivot("Runner", parent, Vector3.zero);
        rig = CommanderModel.Build(f.HeroClass, f.TeamColor, 1, holder);
        rig.transform.localScale = Vector3.one * Scale;
        ModelKit.SetLayer(holder.gameObject, Layers.Effect);
        MusicSheets pages = holder.GetComponentInChildren<MusicSheets>();
        if (pages != null) pages.gameObject.SetActive(false);
        // legs: the small pieces low down at either side of the body hang from a hip of their own
        Transform body = rig.body;
        Transform[] hips = { EmpressKit.Pivot("Hip", body, new Vector3(-0.1f, 0.4f, 0f)), EmpressKit.Pivot("Hip", body, new Vector3(0.1f, 0.4f, 0f)) };
        foreach (MeshFilter m in body.GetComponentsInChildren<MeshFilter>()) {
            if (m.transform.parent != body && m.transform.parent != body.Find("Torso")) continue;
            Bounds b = m.sharedMesh.bounds;
            Vector3 c = body.InverseTransformPoint(m.transform.TransformPoint(b.center)), top = body.InverseTransformPoint(m.transform.TransformPoint(b.max));
            if (top.y > 0.5f || Mathf.Abs(c.x) < 0.045f || Mathf.Abs(c.x) > 0.24f || c.y > 0.32f) continue;
            m.transform.SetParent(hips[c.x < 0f ? 0 : 1], true);
        }
        foreach (Transform h in hips) if (h.childCount > 0) legs.Add(h);
        // The throwing arm turns towards the enemy at his side: here it swings to and fro, like the other one.
        Transform off = null;
        foreach (Transform t in body.GetComponentsInChildren<Transform>(true)) if (t.name == "OffArm") off = t;
        Vector3 at = off != null ? off.localPosition : new Vector3(-0.27f, 0.86f, 0f);
        rig.armPivot.SetParent(EmpressKit.Pivot("Shoulder", body, new Vector3(-at.x, at.y, at.z), new Vector3(0f, 90f, 0f)), false);
        rig.armPivot.localPosition = Vector3.zero;
        rig.runs = true;
        return holder;
    }

    public static void Stride(CommanderRig rig, List<Transform> legs, float phase, float reach) {
        for (int i = 0; i < legs.Count; i++) legs[i].localRotation = Quaternion.Euler((i == 0 ? 1f : -1f) * Mathf.Sin(phase) * reach, 0f, 0f);
        if (rig.body != null) rig.body.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Cos(phase)) * 0.07f * Mathf.Min(1f, reach / 30f), 0f);
        rig.SetArm(rig.armRest + Mathf.Sin(phase) * reach * 0.9f);
    }

    // ------------------------------------------------------------------ one step of the rules (also used by the bot's look-ahead)
    static Rect Body(float x, float y) { return new Rect(x - Half, y, Half * 2f, Tall); }

    public void Step(ref RunnerState st, RunnerInput i, float t, float dt, bool seeing) {
        st.hurt = 0f;
        st.fell = st.caught = false;
        st.by = null;
        float pace = run.PaceAt(t), x = pace + st.off, speed = run.SpeedAt(t), k = 1f - 0.27f * slow;
        st.safe = Mathf.Max(0f, st.safe - dt);
        st.fling = Mathf.Max(0f, st.fling - dt);
        st.dashWait = Mathf.Max(0f, st.dashWait - dt);
        st.buffer = i.jump ? 0.13f : Mathf.Max(0f, st.buffer - dt);
        st.coyote = st.grounded ? 0.09f : Mathf.Max(0f, st.coyote - dt);
        st.drop = Mathf.Max(0f, st.drop - dt);
        st.shove = Mathf.MoveTowards(st.shove, 0f, dt * 26f);
        if (i.dash && st.dashWait <= 0f) { st.dash = DashTime; st.dashWait = DashWait; st.safe = Mathf.Max(st.safe, DashTime + 0.06f); }

        // along the course
        Rect body = Body(x, st.y);
        float move = i.axis * MoveSpeed * k, drag = 0f, wind = 0f;
        foreach (Hazard h in run.Hazards) {
            if (seeing && h.blind || Mathf.Abs(h.x - x) > h.width + 3f) continue;
            drag = Mathf.Max(drag, h.Drag(t, body, st.grounded));
            wind = Mathf.Max(wind, h.Wind(t, body));
            float push = h.Shove(t, body);
            if (push > 0f && st.safe <= 0f) st.shove = Mathf.Max(st.shove, push);
        }
        if (slow > 0f) move -= speed * 0.24f * slow;                              // he cannot keep the pace
        else if (Mathf.Approximately(i.axis, 0f)) move -= Mathf.Clamp(st.off * 0.9f, -1.6f, 1.6f);
        move -= drag * speed + st.shove;
        if (st.dash > 0f) { st.dash -= dt; move += 17f; st.vy = Mathf.Max(st.vy, 0f); }
        float was = st.off;
        st.off = Mathf.Min(st.off + move * dt, Right);

        // up and down
        if (st.buffer > 0f && st.coyote > 0f) { st.vy = JumpSpeed * Mathf.Lerp(1f, 0.93f, slow); st.buffer = st.coyote = 0f; st.grounded = false; st.cutting = true; }
        if (st.cutting && !i.hold && st.vy > 5f) { st.vy *= 0.45f; st.cutting = false; }
        if (st.vy <= 0f) st.cutting = false;
        if (wind > 0f) { st.vy = Mathf.Max(st.vy, wind); st.grounded = false; st.cutting = false; }
        if (i.down) { if (st.grounded && st.y > 0.4f) { st.drop = 0.22f; st.grounded = false; } else if (!st.grounded) st.vy = Mathf.Min(st.vy, -19f); }
        float feet = st.y;
        if (st.dash <= 0f) { st.vy -= Gravity * Mathf.Lerp(1f, 0.82f, slow) * dt; st.y += st.vy * dt; }
        x = run.PaceAt(t + dt) + st.off;
        bool stood = st.grounded;
        st.grounded = false;

        // what he stands on: the floor, ledges, the tops of solid things
        if (st.vy <= 0.01f || st.dash > 0f) {
            float top = float.MinValue;
            if (feet >= -0.35f && run.FloorAt(x, t)) top = 0f;
            if (st.drop <= 0f) foreach (Vector4 p in run.Ledges) if (x + Half * 0.6f > p.x && x - Half * 0.6f < p.y && feet >= p.z - 0.25f) top = Mathf.Max(top, p.z);
            foreach (Hazard h in run.Hazards) if (Mathf.Abs(h.x - x) < h.width + 3f && h.Wall(t, out Rect w) && x + Half * 0.8f > w.xMin && x - Half * 0.8f < w.xMax && feet >= w.yMax - 0.4f) top = Mathf.Max(top, w.yMax);
            if (st.y <= top) { st.y = top; st.vy = 0f; st.grounded = true; }
        }
        // solid things in front of him do not move: the pace leaves him behind
        if (st.fling <= 0f)
            foreach (Hazard h in run.Hazards) {
                if (seeing && h.blind || Mathf.Abs(h.x - x) > h.width + 3f || !h.Wall(t, out Rect w) || st.y >= w.yMax - 0.12f || st.y + Tall <= w.yMin) continue;
                if (x + Half > w.xMin && x < w.center.x) { st.off -= x + Half - w.xMin; x = w.xMin - Half; }
            }

        if (st.y < -5.5f) { st.fell = true; Hurt(ref st, 6f, null, 1.5f); st.y = 0.6f; st.vy = 17f; st.fling = 0.7f; st.off = Mathf.Max(st.off, -2f); st.drop = 0f; }
        if (st.off < Left) { st.caught = true; Hurt(ref st, 6f, null, 1.5f); st.off = -3.2f; st.y = Mathf.Max(st.y, 0.4f); st.vy = 13.5f; st.fling = 0.9f; st.shove = 0f; }
        if (st.safe <= 0f) {
            body = Body(x, st.y);
            foreach (Hazard h in run.Hazards) {
                if (seeing && h.blind || Mathf.Abs(h.x - x) > h.width + 3f || !h.Harm(t, out Rect r) || !r.Overlaps(body)) continue;
                st.by = h;
                Hurt(ref st, h.damage, h, 1f);
                break;
            }
        }
    }

    static void Hurt(ref RunnerState st, float amount, Hazard by, float safe) { if (amount <= 0f) return; st.hurt += amount; st.safe = safe; st.by = by; }

    // ------------------------------------------------------------------ hands
    RunnerInput Keys() {
        Keyboard k = Keyboard.current;
        if (k == null) return default;
        RunnerInput i = default;
        if (k.dKey.isPressed || k.rightArrowKey.isPressed) i.axis += 1f;
        if (k.aKey.isPressed || k.leftArrowKey.isPressed) i.axis -= 1f;
        i.jump = k.spaceKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame;
        i.hold = k.spaceKey.isPressed || k.wKey.isPressed || k.upArrowKey.isPressed;
        i.down = k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame;
        i.dash = k.leftShiftKey.wasPressedThisFrame || k.rightShiftKey.wasPressedThisFrame;
        return i;
    }

    static readonly RunnerInput[] Ideas = {
        new RunnerInput(), new RunnerInput { jump = true, hold = true }, new RunnerInput { jump = true }, new RunnerInput { dash = true },
        new RunnerInput { axis = 1f }, new RunnerInput { axis = -1f }, new RunnerInput { down = true }, new RunnerInput { jump = true, hold = true, axis = 1f },
    };

    // Tries each idea on a copy of himself for the next second and takes the one that hurts least.
    RunnerInput Think(float t, float dt) {
        plan -= dt;
        jumpHeld -= dt;
        if (plan > 0f) { chosen.jump = chosen.dash = chosen.down = false; return chosen; }
        plan = 0.05f;
        const float D = 1f / 40f;
        float best = float.MaxValue;
        int pick = 0;
        for (int n = 0; n < Ideas.Length; n++) {
            if (Ideas[n].jump && !s.grounded && s.coyote <= 0f || Ideas[n].dash && s.dashWait > 0f || Ideas[n].down && s.grounded && s.y < 0.4f) continue;
            RunnerState c = s;
            RunnerInput i = Ideas[n];
            if (n == 0 && jumpHeld > 0f) i.hold = true;
            float cost = n == 0 ? 0f : n == 3 ? 1.1f : n == 6 ? 0.9f : 0.35f;
            for (int k = 0; k < 40; k++) {
                Step(ref c, i, t + k * D, D, true);
                cost += c.hurt * (1f - k * 0.012f);
                i.jump = i.dash = i.down = false;
                if (k > 14) i.axis = 0f;
            }
            cost += Mathf.Max(0f, -c.off - 1f) * 0.5f + Mathf.Max(0f, c.off - 2.5f) * 0.3f;
            if (cost < best) { best = cost; pick = n; }
        }
        chosen = Ideas[pick];
        if (chosen.jump) jumpHeld = chosen.hold ? 0.4f : 0f;
        else if (jumpHeld > 0f) chosen.hold = true;
        return chosen;
    }

    // The bot fails to notice some of what comes (decided once, when the course is laid).
    public bool Overlooks() { return !Human && Random.value < error; }

    public void Run(float t, float dt) {
        RunnerInput i = Human ? Keys() : Think(t, dt);
        bool air = !s.grounded;
        float climb = s.vy;
        int steps = Mathf.Clamp(Mathf.CeilToInt(dt / 0.012f), 1, 8);
        float hurt = 0f;
        bool fell = false, caught = false;
        Hazard by = null;
        for (int n = 0; n < steps; n++) {
            Step(ref s, i, t + dt * n / steps, dt / steps, false);
            hurt += s.hurt; fell |= s.fell; caught |= s.caught;
            if (s.by != null) by = s.by;
            i.jump = i.dash = i.down = false;
        }
        if (s.vy > 12f && climb <= 1f && !fell && !caught) run.Jumped(this);
        if (air && s.grounded && climb < -9f) run.Landed(this);
        if (s.dash > DashTime - dt * 1.5f && s.dash > 0f && s.dashWait > DashWait - dt * 1.5f) run.Dashed(this);
        if (hurt > 0f) run.Hurt(this, hurt, by, fell, caught);
        Pose(dt);
    }

    void Pose(float dt) {
        figure.localPosition = Local;
        stride += dt * Mathf.Lerp(17f, 12f, slow);
        bool air = !s.grounded;
        float want = s.dash > 0f ? -32f : air ? Mathf.Clamp(-s.vy * 0.9f, -13f, 16f) : -9f;
        lean = Mathf.Lerp(lean, want, 1f - Mathf.Exp(-16f * dt));
        rig.transform.localRotation = Quaternion.Euler(0f, 0f, lean) * Quaternion.Euler(0f, -64f, 0f);
        if (air) { for (int i = 0; i < legs.Count; i++) legs[i].localRotation = Quaternion.Euler(i == 0 ? 42f : -34f, 0f, 0f); rig.SetArm(80f); if (rig.body != null) rig.body.localPosition = Vector3.zero; }
        else Stride(rig, legs, stride, 48f);
        bool show = s.safe <= 0f || s.dash > 0f || Mathf.Repeat(Time.unscaledTime * 12f, 1f) < 0.62f;
        foreach (Renderer r in skins) if (r != null) r.enabled = show;
    }
}
