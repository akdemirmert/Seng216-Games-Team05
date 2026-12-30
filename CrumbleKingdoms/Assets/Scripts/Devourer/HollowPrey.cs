using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Where he is and what he is doing. Copied freely: the bot runs copies of it into the future.
public struct PreyState {
    public float x, y, vy, coyote, buffer, dash, dashWait, safe, drop;
    public int side, dashSide;
    public bool grounded, cutting, gone;                 // gone: fell off what is left of the ground
    public float hurt;
    public Threat by;
}

// The rival in front of the giant. The same keys as in the Musician's cathedral, but nobody runs: he moves freely over the
// slabs, jumps, drops, dashes (nothing touches him while he dashes). Where the ground has been eaten he falls, and that is it.
public class HollowPrey {
    const float Gravity = CathedralRunner.Gravity, JumpSpeed = CathedralRunner.JumpSpeed, DashTime = CathedralRunner.DashTime, DashWait = CathedralRunner.DashWait, MoveSpeed = 7.4f;
    public const float Half = CathedralRunner.Half, Tall = CathedralRunner.Tall, Deep = HollowPlace.WaterY - 0.3f;

    readonly HollowFight fight;
    public readonly Fortress f;
    public PreyState s;
    public readonly Transform figure;
    public bool held;                                    // in the giant's hand
    public float spin;                                   // turned head over heels (thrown, falling)
    readonly CommanderRig rig;
    readonly List<Transform> legs = new List<Transform>();
    readonly Renderer[] skins;
    float stride, lean, plan, jumpHeld, turn = -64f;
    readonly float error;
    RunnerInput chosen;

    public HollowPrey(HollowFight fight, Fortress f) {
        this.fight = fight;
        this.f = f;
        s.grounded = true;
        s.side = s.dashSide = 1;
        s.x = -2f;
        error = Mathf.Lerp(0.24f, 0.05f, f.setup.ai != null ? Mathf.InverseLerp(9f, 1f, f.setup.ai.aimError) : 0.7f);
        figure = CathedralRunner.Figure(f, fight.transform, out rig, legs);
        skins = figure.GetComponentsInChildren<Renderer>();
    }

    public bool Human => f.IsHuman;
    public Vector3 Local => new Vector3(s.x, s.y, 0f);
    public Vector3 World => CathedralKit.Origin + Local;
    public static Rect Body(float x, float y) { return new Rect(x - Half, y, Half * 2f, Tall); }

    // ------------------------------------------------------------------ one step of the rules (also used by the bot's look-ahead)
    void Step(ref PreyState st, RunnerInput i, float t, float dt, bool seeing) {
        st.hurt = 0f;
        st.by = null;
        st.safe = Mathf.Max(0f, st.safe - dt);
        st.dashWait = Mathf.Max(0f, st.dashWait - dt);
        st.buffer = i.jump ? 0.13f : Mathf.Max(0f, st.buffer - dt);
        st.coyote = st.grounded ? 0.09f : Mathf.Max(0f, st.coyote - dt);
        st.drop = Mathf.Max(0f, st.drop - dt);
        if (i.axis != 0f) st.side = i.axis > 0f ? 1 : -1;
        if (i.dash && st.dashWait <= 0f) { st.dash = DashTime; st.dashWait = DashWait; st.dashSide = st.side; st.safe = Mathf.Max(st.safe, DashTime + 0.06f); }
        float move = i.axis * MoveSpeed;
        if (st.dash > 0f) { st.dash -= dt; move = st.dashSide * 19f; st.vy = Mathf.Max(st.vy, 0f); }
        st.x = Mathf.Clamp(st.x + move * dt, -HollowPlace.Edge, HollowPlace.Edge);

        if (st.buffer > 0f && st.coyote > 0f) { st.vy = JumpSpeed; st.buffer = st.coyote = 0f; st.grounded = false; st.cutting = true; }
        if (st.cutting && !i.hold && st.vy > 5f) { st.vy *= 0.45f; st.cutting = false; }
        if (st.vy <= 0f) st.cutting = false;
        if (i.down) { if (st.grounded && st.y > 0.4f) { st.drop = 0.22f; st.grounded = false; } else if (!st.grounded) st.vy = Mathf.Min(st.vy, -19f); }
        float feet = st.y;
        if (st.dash <= 0f) { st.vy -= Gravity * dt; st.y += st.vy * dt; }
        st.grounded = false;
        if (st.vy <= 0.01f || st.dash > 0f) {
            float top = float.MinValue;
            foreach (HollowPlace.Slab p in fight.place.slabs) {
                if (t >= p.eaten || st.x < p.x0 - 0.16f || st.x > p.x1 + 0.16f || feet < p.y - 0.28f || p.high && st.drop > 0f) continue;
                top = Mathf.Max(top, p.y);
            }
            if (st.y <= top) { st.y = top; st.vy = 0f; st.grounded = true; }
        }
        if (st.y < Deep) { st.gone = true; return; }
        if (st.safe > 0f) return;
        Rect body = Body(st.x, st.y);
        foreach (Threat h in fight.threats) {
            if (seeing && h.blind || t < h.from || t > h.until || !h.Hits(t, body)) continue;
            st.by = h;
            st.hurt = h.damage;
            st.safe = 1.05f;
            break;
        }
    }

    // ------------------------------------------------------------------ hands
    static RunnerInput Keys() {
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
        new RunnerInput(), new RunnerInput { axis = -1f }, new RunnerInput { axis = 1f }, new RunnerInput { jump = true, hold = true }, new RunnerInput { jump = true },
        new RunnerInput { jump = true, hold = true, axis = -1f }, new RunnerInput { jump = true, hold = true, axis = 1f }, new RunnerInput { dash = true, axis = -1f }, new RunnerInput { dash = true, axis = 1f }, new RunnerInput { down = true },
    };

    // Tries each idea on a copy of himself for the next second and takes the one that hurts least.
    RunnerInput Think(float t, float dt) {
        plan -= dt;
        jumpHeld -= dt;
        if (plan > 0f) { chosen.jump = chosen.dash = chosen.down = false; if (jumpHeld > 0f) chosen.hold = true; return chosen; }
        plan = 0.06f;
        const float D = 1f / 32f;
        float best = float.MaxValue;
        int pick = 0;
        for (int n = 0; n < Ideas.Length; n++) {
            if (Ideas[n].jump && !s.grounded && s.coyote <= 0f || Ideas[n].dash && s.dashWait > 0f || Ideas[n].down && s.grounded && s.y < 0.4f) continue;
            for (int still = 0; still < 2; still++) {                        // keep going that way, or stop after a third of a second
                if (still == 1 && Ideas[n].axis == 0f) break;
                PreyState c = s;
                RunnerInput i = Ideas[n];
                if (!s.grounded && jumpHeld > 0f) i.hold = true;
                float cost = n == 0 ? 0f : n >= 7 && n <= 8 ? 1.4f : n >= 3 ? 0.5f : 0.15f;
                for (int k = 0; k < 34; k++) {
                    Step(ref c, i, t + k * D, D, true);
                    cost += c.hurt * (1f - k * 0.012f);
                    if (c.gone) { cost += 300f; break; }
                    i.jump = i.dash = i.down = false;
                    if (still == 1 && k > 9) i.axis = 0f;
                }
                if (!c.gone && !fight.place.FloorAt(c.x, t + 2.2f)) cost += c.y > 1.8f && c.grounded ? 1f : 14f;        // not there: it is about to be eaten, or is
                cost += 0.02f * c.x * c.x;
                if (cost < best) { best = cost; pick = n; }
            }
        }
        chosen = Ideas[pick];
        if (chosen.jump) jumpHeld = chosen.hold ? 0.36f : 0f;
        else if (jumpHeld > 0f) chosen.hold = true;
        return chosen;
    }

    // The bot fails to notice some of what comes.
    public bool Overlooks() { return !Human && Random.value < error; }

    public void Run(float t, float dt) {
        if (held) { Pose(dt, true); return; }
        RunnerInput i = Human ? Keys() : Think(t, dt);
        bool air = !s.grounded;
        float climb = s.vy, hurt = 0f;
        int steps = Mathf.Clamp(Mathf.CeilToInt(dt / 0.012f), 1, 8);
        Threat by = null;
        for (int n = 0; n < steps && !s.gone; n++) {
            Step(ref s, i, t + dt * n / steps, dt / steps, false);
            hurt += s.hurt;
            if (s.by != null) by = s.by;
            i.jump = i.dash = i.down = false;
        }
        if (s.vy > 12f && climb <= 1f) fight.Jumped();
        if (air && s.grounded && climb < -9f) fight.Landed();
        if (s.dash > 0f && s.dash > DashTime - dt * 1.5f && s.dashWait > DashWait - dt * 1.5f) fight.Dashed();
        if (by != null) fight.Hurt(hurt, by);
        Pose(dt, false);
        if (s.gone) fight.Fell();
    }

    public void Pose(float dt, bool limp) {
        figure.localPosition = Local;
        turn = Mathf.Lerp(turn, s.side > 0 ? -64f : 64f, 1f - Mathf.Exp(-18f * dt));
        bool air = !s.grounded || limp, runs = Mathf.Abs(chosen.axis) > 0f && !Human || Human && Moving();
        stride += dt * 17f;
        float want = s.dash > 0f ? -32f * s.dashSide : air ? Mathf.Clamp(-s.vy * 0.9f, -13f, 16f) * s.side : runs ? -9f * s.side : 0f;
        lean = Mathf.Lerp(lean, want, 1f - Mathf.Exp(-16f * dt));
        rig.transform.localRotation = Quaternion.Euler(0f, 0f, lean + spin) * Quaternion.Euler(0f, turn, 0f);
        if (air) {
            for (int i = 0; i < legs.Count; i++) legs[i].localRotation = Quaternion.Euler(i == 0 ? 42f : -34f, 0f, 0f);
            rig.SetArm(limp ? 150f + 20f * Mathf.Sin(stride) : 80f);
            if (rig.body != null) rig.body.localPosition = Vector3.zero;
        } else CathedralRunner.Stride(rig, legs, stride, runs ? 48f : 3f);
        bool show = s.safe <= 0f || s.dash > 0f || limp || Mathf.Repeat(Time.unscaledTime * 12f, 1f) < 0.62f;
        foreach (Renderer r in skins) if (r != null) r.enabled = show;
    }

    static bool Moving() {
        Keyboard k = Keyboard.current;
        return k != null && (k.dKey.isPressed || k.rightArrowKey.isPressed) != (k.aKey.isPressed || k.leftArrowKey.isPressed);
    }
}
