using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// The rival on the pieces of the world: the keys of the other scenes, but the way is up. Lands on a piece from above, passes through it from below. The lava
// burns and throws him back up. PreyState is copied freely: the bot runs copies of it into the future.
public class Climber {
    const float Gravity = CathedralRunner.Gravity, JumpSpeed = CathedralRunner.JumpSpeed, DashTime = CathedralRunner.DashTime, DashWait = CathedralRunner.DashWait, MoveSpeed = 7.4f;
    const float Half = CathedralRunner.Half, Tall = CathedralRunner.Tall;

    readonly ClimbFight fight;
    public readonly Fortress f;
    public ClimbState s;
    public readonly Transform figure;
    public bool held;                                        // in his hand
    public float spin;
    readonly CommanderRig rig;
    readonly List<Transform> legs = new List<Transform>();
    readonly Renderer[] skins;
    float stride, lean, plan, jumpHeld, burning, turn = -64f;
    readonly float error;
    RunnerInput chosen;

    public struct ClimbState {
        public float x, y, vy, coyote, buffer, dash, dashWait, safe, drop, hurt;
        public int side, dashSide;
        public bool grounded, cutting, gone;
        public ClimbThreat by;
    }

    public Climber(ClimbFight fight, Fortress f) {
        this.fight = fight;
        this.f = f;
        s.grounded = true;
        s.side = s.dashSide = 1;
        error = Mathf.Lerp(0.42f, 0.2f, f.setup.ai != null ? Mathf.InverseLerp(9f, 1f, f.setup.ai.aimError) : 0.7f);
        figure = CathedralRunner.Figure(f, fight.transform, out rig, legs);
        skins = figure.GetComponentsInChildren<Renderer>();
    }

    public bool Human => f.IsHuman;
    public Vector3 Local => new Vector3(s.x, s.y, 0f);
    public Vector3 World => CathedralKit.Origin + Local;
    public static Rect Body(float x, float y) { return new Rect(x - Half, y, Half * 2f, Tall); }

    void Step(ref ClimbState st, RunnerInput i, float t, float dt, bool seeing) {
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
        st.x = Mathf.Clamp(st.x + move * dt, -ClimbPlace.Edge, ClimbPlace.Edge);
        if (st.buffer > 0f && st.coyote > 0f) { st.vy = JumpSpeed; st.buffer = st.coyote = 0f; st.grounded = false; st.cutting = true; }
        if (st.cutting && !i.hold && st.vy > 5f) { st.vy *= 0.45f; st.cutting = false; }
        if (st.vy <= 0f) st.cutting = false;
        if (i.down) { if (st.grounded) { st.drop = 0.22f; st.grounded = false; } else st.vy = Mathf.Min(st.vy, -19f); }
        float feet = st.y;
        if (st.dash <= 0f) { st.vy -= Gravity * dt; st.y += st.vy * dt; }
        st.grounded = false;
        if ((st.vy <= 0.01f || st.dash > 0f) && st.drop <= 0f) {
            float top = float.MinValue;
            foreach (ClimbPlace.Slab p in fight.place.slabs) if (p.At(t) && st.x > p.x0 - 0.16f && st.x < p.x1 + 0.16f && feet > p.y - 0.28f) top = Mathf.Max(top, p.y);
            if (st.y <= top) { st.y = top; st.vy = 0f; st.grounded = true; }
        }
        if (st.y < ClimbPlace.Lava(t) - 0.2f) { st.gone = true; return; }
        if (st.safe > 0f) return;
        Rect body = Body(st.x, st.y);
        foreach (ClimbThreat h in fight.threats) {
            if (seeing && h.blind || t < h.from || t > h.until || !h.Hits(t, body)) continue;
            st.by = h;
            st.hurt = seeing && h is HandGrab ? 15f : h.damage;    // his hand itself does not hurt, what follows does
            st.safe = 1.05f;
            break;
        }
    }

    static RunnerInput Keys() {
        Keyboard k = Keyboard.current;
        RunnerInput i = default;
        if (k == null) return i;
        if (k.dKey.isPressed || k.rightArrowKey.isPressed) i.axis += 1f;
        if (k.aKey.isPressed || k.leftArrowKey.isPressed) i.axis -= 1f;
        i.jump = k.spaceKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame;
        i.hold = k.spaceKey.isPressed || k.wKey.isPressed || k.upArrowKey.isPressed;
        i.down = k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame;
        i.dash = k.leftShiftKey.wasPressedThisFrame || k.rightShiftKey.wasPressedThisFrame;
        return i;
    }

    static readonly RunnerInput[] Ideas = {
        new RunnerInput(), new RunnerInput { axis = -1f }, new RunnerInput { axis = 1f }, new RunnerInput { jump = true, hold = true }, new RunnerInput { jump = true, hold = true, axis = -1f }, new RunnerInput { jump = true, hold = true, axis = 1f },
        new RunnerInput { dash = true, axis = -1f }, new RunnerInput { dash = true, axis = 1f }, new RunnerInput { down = true } };

    // Tries each idea on a copy of himself for the next second and takes the one that hurts least and leads up.
    RunnerInput Think(float t, float dt) {
        plan -= dt;
        jumpHeld -= dt;
        if (plan > 0f) { chosen.jump = chosen.dash = chosen.down = false; if (jumpHeld > 0f) chosen.hold = true; return chosen; }
        plan = 0.06f;
        const float D = 1f / 32f;
        float best = float.MaxValue, goal = Mathf.Max(ClimbPlace.Lava(t + 2f) + 7.5f, fight.place.eye - 1f);
        int pick = 0;
        for (int n = 0; n < Ideas.Length; n++) {
            if (Ideas[n].jump && !s.grounded && s.coyote <= 0f || Ideas[n].dash && s.dashWait > 0f || Ideas[n].down && !s.grounded) continue;
            for (int still = 0; still < 3; still++) {        // keep going that way, or stop after a fifth or two fifths of a second
                if (still > 0 && Ideas[n].axis == 0f) break;
                ClimbState c = s;
                RunnerInput i = Ideas[n];
                if (!s.grounded && jumpHeld > 0f) i.hold = true;
                float cost = n == 0 ? 0f : n >= 6 && n <= 7 ? 1.5f : 0.2f;
                for (int k = 0; k < 34; k++) {
                    Step(ref c, i, t + k * D, D, true);
                    cost += c.hurt * (1f - k * 0.012f);
                    if (c.gone) { cost += 60f; break; }
                    i.jump = i.dash = i.down = false;
                    if (still == 1 && k > 6 || still == 2 && k > 12) i.axis = 0f;
                }
                if (!c.gone) cost += Way(c, goal, t + 1.05f);
                if (cost < best) { best = cost; pick = n; }
            }
        }
        chosen = Ideas[pick];
        if (chosen.jump) jumpHeld = 0.36f;
        else if (jumpHeld > 0f) chosen.hold = true;
        return chosen;
    }

    // How far this is from where he wants to be: every metre he is too low, and the way to the next piece above him.
    float Way(ClimbState c, float goal, float t) {
        float feet = c.grounded ? c.y : c.y - 2.4f, cost = c.grounded ? 0f : 3f, near = 9f, room = c.y - ClimbPlace.Lava(t + 1.5f);
        if (room < 3.5f) cost += 14f * (3.5f - room);        // no shade is worth staying in the lava for
        if (feet >= goal) return cost + 0.05f * Mathf.Abs(c.x);
        foreach (ClimbPlace.Slab p in fight.place.slabs) if (p.At(t) && p.y > feet + 0.6f && p.y < feet + 2.45f) near = Mathf.Min(near, Mathf.Max(0f, Mathf.Max(p.x0 - c.x, c.x - p.x1)));
        return cost + 2.4f * (goal - feet) + (0.5f + 1.2f * Mathf.Max(0f, 3.5f - room)) * near;      // the closer the lava, the more the way up is worth
    }

    public bool Overlooks() { return !Human && Random.value < error; }

    public void Run(float t, float dt) {
        if (held) { Pose(dt, true); return; }
        RunnerInput i = Human ? Keys() : Think(t, dt);
        bool air = !s.grounded;
        float climb = s.vy, hurt = 0f;
        int steps = Mathf.Clamp(Mathf.CeilToInt(dt / 0.012f), 1, 8);
        ClimbThreat by = null;
        for (int n = 0; n < steps && !s.gone; n++) {
            Step(ref s, i, t + dt * n / steps, dt / steps, false);
            hurt += s.hurt;
            if (s.by != null) by = s.by;
            i.jump = i.dash = i.down = false;
        }
        if (s.vy > 12f && climb <= 1f) { MusicianSounds.Play(MusicianSounds.Jump, World, 0.3f); fight.Dust(Local, 4); }
        if (air && s.grounded && climb < -9f) { fight.cam.Shake(0.04f); fight.Dust(Local, 6); }
        if (s.dash > DashTime - dt * 1.5f && s.dashWait > DashWait - dt * 1.5f) MusicianSounds.Play(MusicianSounds.Dash, World, 0.6f);
        if (by != null) fight.Hurt(hurt, by);
        Pose(dt, false);
        if (s.gone) fight.Fell();
    }

    public void Leap(float from) {
        s.gone = s.grounded = s.cutting = false;
        s.y = from;
        s.vy = 27f;
        s.dash = s.drop = 0f;
        s.safe = 1.8f;
        burning = 1.1f;
    }

    public void Pose(float dt, bool limp) {
        if (burning > 0f) { burning -= dt; for (int i = 0; i < 2; i++) FxLayers.Fire.Emit(World + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.1f, 1.2f), -0.6f), new Vector3(Random.Range(-0.6f, 0.6f), 1.2f, 0f), Random.Range(0.4f, 0.9f), 0.3f, Color.white); }
        figure.localPosition = Local;
        turn = Mathf.Lerp(turn, s.side > 0 ? -64f : 64f, 1f - Mathf.Exp(-18f * dt));
        bool air = !s.grounded || limp, runs = Human ? Keys().axis != 0f : chosen.axis != 0f;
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
}
