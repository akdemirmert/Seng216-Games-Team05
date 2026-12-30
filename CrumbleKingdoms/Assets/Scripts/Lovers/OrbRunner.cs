using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// The rival on the little planets. Left and right run round a planet, a jump goes straight up from it, and whichever planet is nearest then is where down is. Orbiting is copied freely: the bot
// runs copies of it into the future.
public class OrbRunner {
    const float Gravity = 33f, JumpSpeed = 13.6f, MoveSpeed = 7f, DashTime = CathedralRunner.DashTime, DashWait = CathedralRunner.DashWait;
    public const float Thick = 0.33f;

    readonly OrbFight fight;
    public readonly Fortress f;
    public Orbiting s;
    public readonly Transform figure;
    public bool held;                                        // carried by something
    readonly CommanderRig rig;
    readonly List<Transform> legs = new List<Transform>();
    readonly Renderer[] skins;
    float stride, lean, plan, jumpHeld, turn = -64f, roll, high, spin, flight = -1f;
    Vector2 from;
    readonly float error;
    RunnerInput chosen;

    public struct Orbiting {
        public int o, side, dashSide;                        // on (or over) which planet
        public float th, h, vt, vn;                          // degrees clockwise from its top; how high; how fast round it and away from it
        public float coyote, buffer, dash, dashWait, safe, hurt;
        public bool grounded, cutting, lost;
        public OrbThreat by;
    }

    // Where a body is: from the shins to the forehead.
    public struct Body { public Vector2 a, b; public float h; }

    public OrbRunner(OrbFight fight, Fortress f) {
        this.fight = fight;
        this.f = f;
        s.grounded = true;
        s.side = s.dashSide = 1;
        error = Mathf.Lerp(0.42f, 0.2f, f.setup.ai != null ? Mathf.InverseLerp(9f, 1f, f.setup.ai.aimError) : 0.7f);
        figure = CathedralRunner.Figure(f, fight.transform, out rig, legs);
        skins = figure.GetComponentsInChildren<Renderer>();
    }

    public bool Human => f.IsHuman;
    static Vector2 Up(float th) { return new Vector2(Mathf.Sin(th * Mathf.Deg2Rad), Mathf.Cos(th * Mathf.Deg2Rad)); }
    Vector2 Where(in Orbiting st) { OrbPlace.Orb o = fight.place.orbs[st.o]; return o.c + Up(st.th) * (o.r + st.h); }
    public Vector2 Local => Where(s) + Up(s.th) * high;
    public Vector2 Above => Up(s.th);
    public Vector3 World => CathedralKit.Origin + (Vector3)Local;
    public Body Now => Of(s);
    Body Of(in Orbiting st) { Vector2 p = Where(st), u = Up(st.th); return new Body { a = p + u * 0.35f, b = p + u * 1.35f, h = st.h }; }

    public void Drop(float height, float turning) { high = height; spin = turning; }

    void Step(ref Orbiting st, RunnerInput i, float t, float dt, bool seeing) {
        List<OrbPlace.Orb> orbs = fight.place.orbs;
        st.hurt = 0f;
        st.by = null;
        OrbPlace.Orb o = orbs[st.o];
        if (!o.At(t)) {                                      // it has gone the way of the world, and whoever stands on it nearly goes with it
            int near = -1;
            float best = float.MaxValue;
            Vector2 p = Where(st);
            for (int n = 0; n < orbs.Count; n++) if (orbs[n].At(t + 0.5f)) { float d = (orbs[n].c - p).magnitude - orbs[n].r; if (d < best) { best = d; near = n; } }
            if (st.h < 0.25f || near < 0 || best > 6f) { st.lost = true; return; }
            Over(ref st, near);
            o = orbs[st.o];
        }
        st.safe = Mathf.Max(0f, st.safe - dt);
        st.dashWait = Mathf.Max(0f, st.dashWait - dt);
        st.buffer = i.jump ? 0.13f : Mathf.Max(0f, st.buffer - dt);
        st.coyote = st.grounded ? 0.09f : Mathf.Max(0f, st.coyote - dt);
        if (i.axis != 0f) st.side = i.axis > 0f ? 1 : -1;
        if (i.dash && st.dashWait <= 0f) { st.dash = DashTime; st.dashWait = DashWait; st.dashSide = st.side; st.safe = Mathf.Max(st.safe, DashTime + 0.06f); }
        if (st.dash > 0f) { st.dash -= dt; st.vt = st.dashSide * 18f; st.vn = Mathf.Max(st.vn, 0f); if (st.dash <= 0f) st.vt = st.dashSide * MoveSpeed; }
        else st.vt = Mathf.MoveTowards(st.vt, i.axis * MoveSpeed, dt * (st.grounded ? 95f : 42f));
        if (st.buffer > 0f && st.coyote > 0f) { st.vn = JumpSpeed; st.buffer = st.coyote = 0f; st.grounded = false; st.cutting = true; }
        if (st.cutting && !i.hold && st.vn > 5f) { st.vn *= 0.45f; st.cutting = false; }
        if (st.vn <= 0f) st.cutting = false;
        if (i.down && !st.grounded) st.vn = Mathf.Min(st.vn, -19f);
        st.th = Mathf.Repeat(st.th + st.vt / (o.r + st.h) * Mathf.Rad2Deg * dt, 360f);
        if (!st.grounded && st.dash <= 0f) { st.vn -= Gravity * dt; st.h += st.vn * dt; }
        if (st.h <= 0f) { st.h = 0f; st.vn = 0f; st.grounded = true; }
        else if (!st.grounded) {                             // down is where the nearest one is
            Vector2 p = Where(st);
            for (int n = Mathf.Max(0, st.o - 2); n < Mathf.Min(orbs.Count, st.o + 3); n++)
                if (n != st.o && orbs[n].At(t + 0.3f) && (orbs[n].c - p).magnitude - orbs[n].r < st.h - 0.15f) { Over(ref st, n); break; }
        }
        if (st.safe > 0f) return;
        Body body = Of(st);
        foreach (OrbThreat h in fight.threats) {
            if (seeing && h.blind || t < h.from || t > h.until || !h.Hits(t, body)) continue;
            st.by = h;
            st.hurt = h.damage;
            st.safe = 1.05f;
            break;
        }
    }

    // The same place and the same speed, seen from another planet.
    void Over(ref Orbiting st, int n) {
        Vector2 p = Where(st), u = Up(st.th), v = new Vector2(u.y, -u.x) * st.vt + u * st.vn;
        OrbPlace.Orb o = fight.place.orbs[n];
        Vector2 w = (p - o.c).normalized;
        st.o = n;
        st.th = Mathf.Repeat(Mathf.Atan2(w.x, w.y) * Mathf.Rad2Deg, 360f);
        st.h = Mathf.Max(0.01f, (p - o.c).magnitude - o.r);
        st.vt = Vector2.Dot(v, new Vector2(w.y, -w.x));
        st.vn = Vector2.Dot(v, w);
        st.grounded = st.cutting = false;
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

    // Tries each idea on a copy for the next second and takes the one that hurts least and leads on.
    RunnerInput Think(float t, float dt) {
        plan -= dt;
        jumpHeld -= dt;
        if (plan > 0f) { chosen.jump = chosen.dash = chosen.down = false; if (jumpHeld > 0f) chosen.hold = true; return chosen; }
        plan = 0.06f;
        const float D = 1f / 32f;
        float best = float.MaxValue;
        int pick = 0;
        for (int n = 0; n < Ideas.Length; n++) {
            if (Ideas[n].jump && !s.grounded && s.coyote <= 0f || Ideas[n].dash && s.dashWait > 0f || Ideas[n].down && s.grounded) continue;
            for (int still = 0; still < 3; still++) {        // keep going that way, or stop after a fifth or two fifths of a second
                if (still > 0 && Ideas[n].axis == 0f) break;
                Orbiting c = s;
                RunnerInput i = Ideas[n];
                if (!s.grounded && jumpHeld > 0f) i.hold = true;
                float cost = n == 0 ? 0f : n == 6 || n == 7 ? 1.5f : 0.2f;
                for (int k = 0; k < 34; k++) {
                    Step(ref c, i, t + k * D, D, true);
                    cost += c.hurt * (1f - k * 0.012f);
                    if (c.lost) { cost += 60f; break; }
                    i.jump = i.dash = i.down = false;
                    if (still == 1 && k > 6 || still == 2 && k > 12) i.axis = 0f;
                }
                if (!c.lost) cost += Way(c, t + 1.05f);
                if (cost < best) { best = cost; pick = n; }
            }
        }
        chosen = Ideas[pick];
        if (chosen.jump) jumpHeld = 0.4f;
        else if (jumpHeld > 0f) chosen.hold = true;
        return chosen;
    }

    // How far this is from where one should be: on a planet that lasts, and on this one where the next is nearest.
    float Way(in Orbiting c, float t) {
        List<OrbPlace.Orb> orbs = fight.place.orbs;
        int want = 0;
        while (want < orbs.Count - 1 && orbs[want].gone < t + 2.4f) want++;
        float cost = c.grounded ? 0f : 0.8f;
        if (c.o >= want) return cost + (c.o > want + 2 ? 3f : 0f);
        Vector2 d = orbs[c.o + 1].c - orbs[c.o].c;
        float hurry = Mathf.Clamp(1.6f - (orbs[c.o].gone - t), 0f, 1.6f);
        return cost + (6f + 6f * hurry) * (want - c.o) + 1.3f * Mathf.Abs(Mathf.DeltaAngle(c.th, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg)) * Mathf.Deg2Rad * orbs[c.o].r;
    }

    public bool Overlooks() { return !Human && Random.value < error; }

    public void Run(float t, float dt) {
        if (flight >= 0f) { Fly(t, dt); return; }
        RunnerInput i = Human ? Keys() : Think(t, dt);
        bool air = !s.grounded;
        float was = s.vn, hurt = 0f;
        int steps = Mathf.Clamp(Mathf.CeilToInt(dt / 0.012f), 1, 8);
        OrbThreat by = null;
        for (int n = 0; n < steps && !s.lost; n++) {
            Step(ref s, i, t + dt * n / steps, dt / steps, false);
            hurt += s.hurt;
            if (s.by != null) by = s.by;
            i.jump = i.dash = i.down = false;
        }
        if (s.vn > 11f && was <= 1f) { MusicianSounds.Play(MusicianSounds.Jump, World, 0.3f); fight.Dust(Local, 4); }
        if (air && s.grounded) { fight.Dust(Local, 6); fight.place.Chase(s.o, t); }
        if (s.dash > DashTime - dt * 1.5f && s.dashWait > DashWait - dt * 1.5f) MusicianSounds.Play(MusicianSounds.Dash, World, 0.6f);
        if (by != null) fight.Hurt(hurt, by);
        Pose(dt, false);
        if (s.lost) fight.Fell();
    }

    // The planet went and took them along for a moment: thrown out again, on to the next that will last.
    public void Throw(float t) {
        from = Local;
        flight = 0f;
        held = true;
        List<OrbPlace.Orb> orbs = fight.place.orbs;
        int n = 0;
        while (n < orbs.Count - 1 && orbs[n].gone < t + 4f) n++;
        s = new Orbiting { o = n, side = 1, dashSide = 1, grounded = true, safe = 2.4f };
    }

    void Fly(float t, float dt) {
        flight += dt / 1f;
        float k = Mathf.Clamp01(flight);
        Vector2 to = Where(s), p = Vector2.Lerp(from, to, Mathf.SmoothStep(0f, 1f, k)) + Vector2.up * 4.5f * Mathf.Sin(k * Mathf.PI);
        Pose(dt, true);
        figure.localPosition = p;
        figure.localRotation = Quaternion.Euler(0f, 0f, -540f * k);
        carried = p;
        if (Random.value < dt * 40f) FxLayers.Star.Emit(CathedralKit.Origin + (Vector3)p + Vector3.up * 0.8f, Random.insideUnitSphere, Random.Range(0.1f, 0.3f), 0.8f, LoversKit.SilverHdr * 0.5f);
        if (flight < 1f) return;
        flight = -1f;
        held = false;
        roll = 0f;
        fight.Dust(to, 8);
    }
    Vector2 carried;
    public Vector2 Eye => held ? carried : Local;

    public void Pose(float dt, bool limp) {
        figure.localPosition = Local;
        roll = Mathf.LerpAngle(roll, -s.th, 1f - Mathf.Exp(-15f * dt));
        figure.localRotation = Quaternion.Euler(0f, 0f, roll);
        turn = Mathf.Lerp(turn, s.side > 0 ? -64f : 64f, 1f - Mathf.Exp(-18f * dt));
        bool air = !s.grounded || limp, runs = Human ? Keys().axis != 0f : chosen.axis != 0f;
        stride += dt * 17f;
        float want = s.dash > 0f ? -32f * s.dashSide : air ? Mathf.Clamp(-s.vn * 0.9f, -13f, 16f) * s.side : runs ? -9f * s.side : 0f;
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
