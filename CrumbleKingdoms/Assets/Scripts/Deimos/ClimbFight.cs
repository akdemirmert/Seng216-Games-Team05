using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Something he does up there. Where it hurts at any moment is a pure function of the song's time, so the bot can look ahead; everything shows itself first.
public abstract class ClimbThreat {
    public ClimbFight fight;
    public float damage, born, from, until, gone;            // on the stage from born to gone, dangerous between from and until
    public bool blind;                                       // the bot does not see this one coming
    protected static readonly Vector3 O = CathedralKit.Origin;

    public virtual void Build() { }
    public virtual void Tick(float t, float dt) { }
    public abstract bool Hits(float t, Rect body);
    public virtual void End() { }

    protected static bool Round(Rect body, float x, float y, float r) { float dx = x - Mathf.Clamp(x, body.xMin, body.xMax), dy = y - Mathf.Clamp(y, body.yMin, body.yMax); return dx * dx + dy * dy < r * r; }
    protected static bool At(float when, float t, float dt) { return t >= when && t - dt < when; }

    // A ring on the air where the blow will land, shrinking until it does.
    protected static void Warn(float x, float y, float r, float k, Color c) { FxLayers.Shock.Emit(O + new Vector3(x, y, -1.2f), Vector3.zero, r * (4.2f - 2f * k), 0.05f, c * (0.2f + 0.45f * k)); }
}

// Lava jumps up at x: a glow on the sea first.
public class Spout : ClimbThreat {
    const float Warning = 0.95f, High = 10.5f;
    float x;
    public static Spout New(float x, float t) { return new Spout { x = x, damage = 5f, born = t, from = t + Warning, until = t + Warning + 0.55f, gone = t + Warning + 0.7f }; }
    float Top(float t) { return ClimbPlace.Lava(t) + High * Mathf.Sin(Mathf.Clamp01((t - from) / 0.55f) * Mathf.PI); }
    public override bool Hits(float t, Rect b) { return Mathf.Abs(b.center.x - x) < 0.75f && b.yMin < Top(t); }
    public override void Tick(float t, float dt) {
        float y = ClimbPlace.Lava(t);
        if (t < from) { FxLayers.Glow.Emit(O + new Vector3(x, y + 0.2f, -0.8f), Vector3.zero, 1.2f + 2.4f * (t - born), 0.12f, DeimosKit.Hot * 0.8f); return; }
        if (At(from, t, dt)) DeimosSounds.Play(DeimosSounds.Stone, O + new Vector3(x, y, 0f), 0.35f, 0.6f);
        for (float h = y; h < Top(t); h += 0.55f) FxLayers.Fire.Emit(O + new Vector3(x + Random.Range(-0.35f, 0.35f), h, -0.8f), new Vector3(Random.Range(-0.6f, 0.6f), 1.5f, 0f), Random.Range(0.7f, 1.3f), 0.2f, Color.white);
    }
}

// 1: a piece of the broken world. Where it lands it stays, and can be stood on.
public class RockThrow : ClimbThreat {
    const float Fly = 0.62f;
    float x, y, hit;
    Vector3 start;
    Transform rock;
    DeimosGiant.Arm arm;
    public static RockThrow New(float t, float hit) { return new RockThrow { damage = 9f, born = t, hit = hit, from = hit - 0.1f, until = hit + 0.1f, gone = hit + 0.1f }; }

    public override void Build() {
        x = Mathf.Clamp(fight.prey.s.x + Random.Range(-0.6f, 0.6f), -ClimbPlace.Edge + 1.3f, ClimbPlace.Edge - 1.3f);
        y = fight.prey.s.y + 0.7f;
        arm = fight.Hand(true, gone);
        rock = EmpressKit.Pivot("Piece of the world", fight.transform, Vector3.zero);
        CathedralKit.Plain(ModelKit.MeshPart(rock, MeshKit.Rock(1.25f, 5, 0.3f, 2), Vector3.zero, new Vector3(1.15f, 0.9f, 1f), Mats.Lit(new Color(0.21f, 0.22f, 0.23f), 0.12f)));
        CathedralKit.Plain(ModelKit.MeshPart(rock, MeshKit.Rock(1.12f, 7, 0.36f, 2), Vector3.zero, new Vector3(1.1f, 0.9f, 1f), Mats.Emissive(new Color(0.4f, 0.14f, 0.04f), new Color(2.4f, 0.8f, 0.16f))));
        bool free = true;
        foreach (ClimbPlace.Slab s in fight.place.slabs) if (s.At(hit) && Mathf.Abs(s.y - y) < 1.2f && s.x0 < x + 1.7f && s.x1 > x - 1.7f) free = false;
        if (free) fight.place.Lay(x - 1.25f, x + 1.25f, y - 0.2f, -1).born = hit;
    }

    public override bool Hits(float t, Rect b) { return Round(b, x, y, 1.25f); }

    public override void Tick(float t, float dt) {
        DeimosGiant.Arm a = arm;
        Vector3 to = new Vector3(x, y, 0f);
        Warn(x, y, 1.25f, Mathf.InverseLerp(born, hit, t), DeimosKit.Hot);
        if (t < hit - Fly) {                                 // up over his shoulder
            float k = Mathf.InverseLerp(born, hit - Fly, t);
            a.shut = false;
            a.speed = 12f;
            fight.Reach(a, a.deep ? new Vector3(10f + 2f * k, y - 7f + 9f * k, 6f) : new Vector3(8f + 3f * k, fight.place.eye + 1f + 6f * k, 9f + 3f * k));
            start = fight.place.giant.Grip(a) - O;
            rock.localPosition = start;
        } else {
            float k = Mathf.Clamp01((t - hit + Fly) / Fly);
            fight.Reach(a, new Vector3(Mathf.Lerp(10f, x * 0.5f + 2f, k), fight.place.eye + 5f - 5f * k, 5f));
            rock.localPosition = Vector3.Lerp(start, to, k) + Vector3.up * 2.2f * Mathf.Sin(k * Mathf.PI);
            FxLayers.Ember.Emit(O + rock.localPosition, Random.insideUnitSphere, 0.2f, 0.5f, DeimosKit.Hot);
        }
        rock.Rotate(300f * dt, 120f * dt, 200f * dt);
        if (!At(hit, t, dt)) return;
        fight.Burst(to, 1.1f, DeimosKit.Hot);
        DeimosSounds.Play(DeimosSounds.Fist, O + to, 0.9f, 1.15f);
        fight.cam.Shake(0.3f);
    }

    public override void End() { if (rock != null) Object.Destroy(rock.gameObject); fight.Free(arm); }
}

// 2: one of his quick punches. What it touches of the pieces breaks.
public class Punch : ClimbThreat {
    const float Radius = 1.45f;
    float x, y, hit;
    DeimosGiant.Arm arm;
    public static Punch New(float hit, DeimosGiant.Arm arm) { return new Punch { damage = 7f, hit = hit, arm = arm, born = hit - 0.55f, from = hit - 0.04f, until = hit + 0.12f, gone = hit + 0.2f }; }

    public override void Build() {
        x = Mathf.Clamp(fight.prey.s.x + fight.prey.s.side * (fight.prey.s.grounded ? 0.4f : 1.2f), -ClimbPlace.Edge, ClimbPlace.Edge);
        y = fight.prey.s.y + 0.7f;
        foreach (ClimbPlace.Slab s in fight.place.slabs) if (Round(Rect.MinMaxRect(s.x0, s.y - 0.5f, s.x1, s.y), x, y, Radius * 0.85f)) fight.place.Doom(s, hit);
    }

    public override bool Hits(float t, Rect b) { return Round(b, x, y, Radius); }

    public override void Tick(float t, float dt) {
        DeimosGiant g = fight.place.giant;
        DeimosGiant.Arm a = arm;
        a.shut = true;
        Vector3 to = new Vector3(x, y, 0f), back = a.deep ? new Vector3(a.side * 9f, y - 6f, 7f) : new Vector3(a.side * 9f, fight.place.eye + 2f, 14f);
        bool out_ = t > hit - 0.11f && t < hit + 0.1f;
        a.speed = out_ ? 34f : 13f;
        fight.Reach(a, out_ ? to + Vector3.forward * 2.4f : back);
        if (t < hit) Warn(x, y, Radius, Mathf.InverseLerp(born, hit, t), DeimosKit.Dread);
        if (!At(hit, t, dt)) return;
        fight.Burst(to, 1f, DeimosKit.Dread);
        DeimosSounds.Play(DeimosSounds.Fist, O + to, 0.9f, Random.Range(0.95f, 1.1f));
        g.lean = 5f * a.side;
        fight.cam.Shake(0.3f);
    }

    public override void End() { fight.Free(arm); fight.place.giant.lean = 0f; }
}

// 3: his open hand. Whom it closes on is beaten against the walls and the ground: right, left, down.
public class HandGrab : ClimbThreat {
    float x, y, hit, caught = -1f, level;
    Vector2 taken;                                           // where the hand got him
    int blow;
    public static HandGrab New(float t) { return new HandGrab { damage = 0f, born = t, hit = t + 1f, from = t + 0.95f, until = t + 1.12f, gone = t + 1.45f }; }
    DeimosGiant.Arm arm;

    public override void Build() { arm = fight.Hand(false, gone); x = fight.prey.s.x; y = fight.prey.s.y + 0.8f; DeimosSounds.Play(DeimosSounds.Rumble, null, 0.5f, 1.3f); }
    public override bool Hits(float t, Rect b) { return caught < 0f && Round(b, x, y, 1.6f); }

    public void Catch(float t) {
        caught = t;
        level = fight.place.eye;
        taken = new Vector2(fight.prey.s.x, fight.prey.s.y);
        gone = arm.busy = t + 2.7f;
        fight.prey.held = true;
        DeimosSounds.Play(DeimosSounds.Stone, null, 0.9f, 0.8f);
        fight.hud.Title("HOLD STILL", "");
    }

    static readonly float[] Blows = { 0.75f, 1.35f, 1.95f };

    public override void Tick(float t, float dt) {
        DeimosGiant.Arm a = arm;
        a.over = false;                                      // his fingers in front of whom he holds
        float eye = level;
        if (caught < 0f) {
            if (t < hit - 0.45f) { x = Mathf.Lerp(x, fight.prey.s.x, dt * 5f); y = Mathf.Lerp(y, fight.prey.s.y + 0.8f, dt * 5f); }       // it follows him, until it goes
            a.shut = t > hit + 0.02f;
            bool go = t > hit - 0.28f;
            a.speed = go ? 15f : 8f;
            fight.Reach(a, go ? new Vector3(x, y, 1.6f) : new Vector3(-11f, y + 2f, 5f));
            if (t < hit) Warn(x, y, 1.6f, Mathf.InverseLerp(born, hit, t), Color.white);
            return;
        }
        float k = t - caught;
        a.shut = true;
        a.speed = 16f;
        Vector3 to = k < 0.2f ? new Vector3(taken.x, taken.y + 0.9f, 1f) : k < 0.45f ? new Vector3(0f, eye + 3f, 1f) : k < Blows[0] ? new Vector3(9.5f, eye + 1f, 1f) : k < Blows[1] ? new Vector3(-9.5f, eye + 1f, 1f) : k < 1.62f ? new Vector3(0f, eye + 6f, 1f) : new Vector3(0f, eye - 4f, 1f);
        fight.Reach(a, to);
        Climber p = fight.prey;
        if (!p.held) return;                                 // he has let go
        Vector3 grip = fight.place.giant.Grip(a) - O;
        Vector2 at = Vector2.Lerp(taken, new Vector2(grip.x, grip.y - 0.9f), Mathf.SmoothStep(0f, 1f, k / 0.4f));
        p.s.x = at.x; p.s.y = at.y;
        p.spin = Mathf.Sin(t * 30f) * 25f;
        for (int i = blow; i < 3 && k >= Blows[i]; i++) {
            blow = i + 1;
            fight.Burst(grip, 2f, DeimosKit.Hot);
            fight.lighting.warp = 1f;
            fight.cam.Shake(0.8f);
            fight.cam.Roll(i == 0 ? -4f : i == 1 ? 4f : 0f);
            DeimosSounds.Play(DeimosSounds.Fist, null, 1f, 0.85f);
            if (i == 2) { fight.lighting.Impact(0.07f); Drop(); }
            fight.Damage(5f);
        }
    }

    // On the best piece near the middle of the picture, on his feet.
    void Drop() {
        Climber p = fight.prey;
        ClimbPlace.Slab best = null;
        float far = float.MaxValue, want = Mathf.Max(ClimbPlace.Lava(fight.song.T) + 6f, level - 1f);
        foreach (ClimbPlace.Slab s in fight.place.slabs) if (s.At(fight.song.T) && s.gone > fight.song.T + 2f && Mathf.Abs(s.y - want) < far) { far = Mathf.Abs(s.y - want); best = s; }
        p.held = false;
        p.spin = 0f;
        if (best != null) { p.s.x = best.Middle; p.s.y = best.y + 0.05f; }
        p.s.vy = 7f; p.s.grounded = false; p.s.safe = 1.6f;
        gone = fight.song.T + 0.3f;
    }

    public override void End() { if (fight.prey.held) Drop(); fight.Free(arm); arm.shut = arm.over = true; }
}

// 4: the core of the world, held up like a lamp. Whatever its light reaches burns; behind (below) a piece there is shade.
public class CoreBurn : ClimbThreat {
    public const float Warning = 1.5f, Long = 3f;
    Vector2 at;
    Material pane;
    Transform quad;
    static readonly Vector4[] rows = new Vector4[32];
    public static CoreBurn New(float t) { return new CoreBurn { damage = 7f, born = t, from = t + Warning, until = t + Warning + Long, gone = t + Warning + Long + 0.3f }; }

    public override void Build() {
        at = new Vector2(fight.prey.s.x > 0f ? -2.5f : 2.5f, fight.place.eye + 10.5f);
        pane = new Material(Resources.Load<Shader>("Deimos/CoreLight"));
        quad = CathedralKit.Quad(fight.transform, "Light of the core", new Vector3(0f, at.y - 8f, 1.5f), new Vector2(60f, 44f), pane).transform;
        fight.place.core.gameObject.SetActive(true);
        DeimosSounds.Play(DeimosSounds.Rumble, null, 1f, 0.7f);
        fight.hud.Title("THE CORE", "find shade");
    }

    // Is this point in the shadow of a piece, seen from the core?
    bool Shaded(float x, float y, float t) {
        foreach (ClimbPlace.Slab s in fight.place.slabs) {
            if (!s.At(t) || s.y <= y + 0.02f || s.y >= at.y) continue;
            float cx = x + (at.x - x) * (s.y - y) / (at.y - y);
            if (cx > s.x0 && cx < s.x1) return true;
        }
        return false;
    }

    public override bool Hits(float t, Rect b) { return !Shaded(b.center.x, b.center.y, t); }

    public override void Tick(float t, float dt) {
        DeimosGiant g = fight.place.giant;
        float k = Mathf.Clamp01((t - born) / Warning), on = t < from ? 0f : Mathf.Clamp01((t - from) / 0.15f) * Mathf.Clamp01((until - t) / 0.2f);
        Vector3 c = new Vector3(at.x, Mathf.Lerp(fight.place.eye - 9f, at.y, Mathf.SmoothStep(0f, 1f, k * 1.25f)), 3f);
        foreach (DeimosGiant.Arm a in new[] { g.left, g.right }) if (t > a.busy) { a.shut = false; a.speed = 10f; fight.Reach(a, c + new Vector3(a.side * 1.7f, -1.2f, 1.2f)); }
        fight.place.core.localPosition = c + 0.06f * on * Random.insideUnitSphere;
        fight.place.core.Rotate(20f * dt, 50f * dt, 0f);
        fight.place.core.localScale = Vector3.one * (1f + 0.25f * on + 0.1f * fight.song.Kick);
        int n = 0;
        foreach (ClimbPlace.Slab s in fight.place.slabs) if (s.At(t) && n < rows.Length && Mathf.Abs(s.y - at.y + 9f) < 13f) rows[n++] = new Vector4(s.x0, s.x1, s.y, 0f);
        pane.SetVectorArray("_S", rows);
        pane.SetInt("_N", n);
        pane.SetVector("_Core", new Vector4(c.x, c.y, 0f, 0f));
        pane.SetFloat("_K", k);
        pane.SetFloat("_Lava", ClimbPlace.Lava(t));
        pane.SetFloat("_On", on);
        fight.lighting.Lamp(2, O + c + Vector3.back * 3f, 26f, new Vector3(2.4f, 1.1f, 0.4f) * (0.4f * k + on));
        if (At(from, t, dt)) { DeimosSounds.Play(DeimosSounds.Fist, null, 0.9f, 0.8f); fight.lighting.flash = 0.5f; fight.cam.Shake(0.5f); }
    }

    public override void End() {
        if (quad != null) Object.Destroy(quad.gameObject);
        Object.Destroy(pane);
        fight.lighting.Lamp(2, Vector3.zero, 1f, Vector3.zero);
        fight.place.core.gameObject.SetActive(false);
        DeimosGiant g = fight.place.giant;
        foreach (DeimosGiant.Arm a in new[] { g.left, g.right }) if (fight.song.T > a.busy) { a.shut = true; fight.Free(a); }
    }
}

// Forty-five seconds of climbing away from him. The four powers are the player's (keys 1-4 or the buttons in ClimbHud) or the bot's; the lava spits by itself.
public class ClimbFight : MonoBehaviour {
    public const float Control = DeimosSong.Drop + 1.5f;
    public static readonly string[] Names = { "Rock", "Fists", "Grab", "Core" };
    static readonly float[] Cooldown = { 3f, 4.6f, 8f, 13f };
    const float LavaBurn = 10f;

    public DeimosSong song;
    public CathedralLight lighting;
    public CathedralCamera cam;
    public CathedralHud hud;
    public ClimbPlace place;
    public Climber prey;
    public Fortress master, victim;
    public readonly List<ClimbThreat> threats = new List<ClimbThreat>();
    readonly List<ClimbThreat> coming = new List<ClimbThreat>();
    readonly float[] wait = { 0f, 1.5f, 5f, 9f };
    float think = 1f, spit = Control + 2f, busy;
    int last = -1;
    float foot;                                              // the piece he last stood on
    public float pan;                                        // how far the picture has gone sideways with him
    public bool over, fell;
    public int Hits { get; private set; }
    public float Taken { get; private set; }
    public event System.Action<int> Cast;

    public static ClimbFight Create(Transform stage, DeimosSong song, ClimbPlace place, Fortress master, Fortress victim) {
        ClimbFight f = EmpressKit.Pivot("Fight", stage, Vector3.zero).gameObject.AddComponent<ClimbFight>();
        f.song = song; f.place = place; f.master = master; f.victim = victim;
        f.prey = new Climber(f, victim);
        return f;
    }

    // ------------------------------------------------------------------ his powers
    public bool Allowed => !over && song.T > Control + 0.5f && song.T < DeimosSong.End - 3f;
    public float Waiting(int i) { return Mathf.Clamp01(wait[i] / Cooldown[i]); }
    public bool Ready(int i) { return Allowed && wait[i] <= 0f && (master.IsHuman || song.T > busy && !prey.held); }      // only the bot leaves room between them

    public bool Use(int i) {
        if (i < 0 || i > 3 || !Ready(i)) return false;
        float t = song.T;
        if (i == 0) { Throw(RockThrow.New(t, DeimosSong.OnBeat(t + 1f))); busy = t + 1.1f; }
        else if (i == 1) {
            float h = DeimosSong.OnBeat(t + 0.6f);
            int n = t > DeimosSong.Second ? 4 : 3;
            DeimosGiant.Arm right = Hand(true, h + 0.3f * n), left = Hand(false, h + 0.3f * n);
            for (int k = 0; k < n; k++) Throw(Punch.New(h + 0.3f * k, k % 2 == 0 ? right : left));
            busy = h + 0.3f * n;
        } else if (i == 2) { Throw(HandGrab.New(t)); busy = t + 1.4f; }
        else { Throw(CoreBurn.New(t)); busy = t + CoreBurn.Warning + CoreBurn.Long + 0.3f; }
        wait[i] = Cooldown[i];
        last = i;
        Cast?.Invoke(i);
        return true;
    }

    void Throw(ClimbThreat h) { h.fight = this; h.blind = prey.Overlooks(); coming.Add(h); }

    void Hands(float dt) {
        for (int i = 0; i < 4; i++) wait[i] = Mathf.Max(0f, wait[i] - dt);
        if (master.IsHuman) {
            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (k.digit1Key.wasPressedThisFrame) Use(0);
            if (k.digit2Key.wasPressedThisFrame) Use(1);
            if (k.digit3Key.wasPressedThisFrame) Use(2);
            if (k.digit4Key.wasPressedThisFrame) Use(3);
            return;
        }
        think -= dt;
        if (think > 0f) return;
        think = Random.Range(0.35f, 0.8f);
        int from = Random.Range(0, 4);
        for (int i = 0; i < 4; i++) { int n = (from + i) % 4; if (n != last && Use(n)) return; }
    }

    // ------------------------------------------------------------------ every frame
    void Update() {
        float t = song.T, dt = song.Dt;
        if (dt <= 0f) return;
        if (Allowed) {
            Hands(dt);
            if (t > spit) { spit = t + (t > DeimosSong.Second ? 1.7f : 2.6f); Throw(Spout.New(Mathf.Clamp(prey.s.x + Random.Range(-3f, 3f), -ClimbPlace.Edge, ClimbPlace.Edge), t)); }
        }
        for (int i = coming.Count - 1; i >= 0; i--) if (t >= coming[i].born) { coming[i].Build(); threats.Add(coming[i]); coming.RemoveAt(i); }
        for (int i = threats.Count - 1; i >= 0; i--) { threats[i].Tick(t, dt); if (t > threats[i].gone) { threats[i].End(); threats.RemoveAt(i); } }
        if (!over && t > Control) prey.Run(t, dt);
        FxLayers.Glow.Emit(prey.World + new Vector3(0f, 0.85f, 0.7f), Vector3.zero, 3.4f, 0.05f, new Color(0.75f, 0.95f, 1f) * 0.3f);       // so that he is found at a glance
        if (t > Control && !prey.held && prey.s.grounded) place.Chase(prey.s.y, dt);
        float lava = ClimbPlace.Lava(t);
        if (t > Control) {                                   // the picture goes where he goes, however fast he climbs; a jump alone does not move it
            foot = prey.s.grounded || prey.held ? prey.s.y : Mathf.Clamp(foot, prey.s.y - 2.6f, prey.s.y);
            place.eye = Mathf.Lerp(place.eye, Mathf.Max(foot + 1f, lava + 3.5f), 1f - Mathf.Exp(-6f * dt));
            if (!prey.held) place.eye = Mathf.Clamp(place.eye, prey.s.y - 4.5f, prey.s.y + 4f);
        }
        pan = Mathf.Lerp(pan, prey.s.x * 0.35f, 1f - Mathf.Exp(-7f * dt));
        place.giant.side = Mathf.Clamp(prey.s.x * 2.4f, -26f, 26f);
        place.giant.down = 14f + Mathf.Clamp((place.eye - prey.s.y) * 2f, -8f, 14f);
    }

    // The hand on that side for whatever begins now, or, if it has something to do already, one out of the lava: no power waits for another.
    public DeimosGiant.Arm Hand(bool right, float until) {
        DeimosGiant.Arm a = right ? place.giant.right : place.giant.left;
        if (song.T < a.busy) {
            a = right ? place.giant.deepRight : place.giant.deepLeft;
            Burst(new Vector3(a.side * 9f, ClimbPlace.Lava(song.T) + 0.5f, 6f), 2f, DeimosKit.Hot);
            DeimosSounds.Play(DeimosSounds.Stone, null, 0.6f, 0.6f);
        }
        a.busy = until;
        return a;
    }
    public void Reach(DeimosGiant.Arm a, Vector3 at) { a.reach = place.giant.Local(CathedralKit.Origin + at); }
    public void Free(DeimosGiant.Arm a) { a.reach = null; a.speed = 6f; }

    // ------------------------------------------------------------------ the picture, and what happens to him
    public void Dust(Vector3 at, int n) { for (int i = 0; i < n; i++) FxLayers.Dust.Emit(CathedralKit.Origin + at + new Vector3(Random.Range(-0.4f, 0.4f), 0.1f, -0.5f), new Vector3(Random.Range(-2f, 2f), Random.Range(0.4f, 1.5f), 0f), Random.Range(0.3f, 0.6f), 0.5f, new Color(0.5f, 0.45f, 0.4f, 0.6f)); }

    public void Burst(Vector3 at, float size, Color c) {
        Vector3 p = CathedralKit.Origin + at + Vector3.back;
        FxLayers.Flash.Emit(p, Vector3.zero, size * 3.4f, 0.14f, c);
        FxLayers.Shock.Emit(p, Vector3.zero, size * 5f, 0.32f, c);
        for (int i = 0; i < 10 * size; i++) FxLayers.Spark.Emit(p, new Vector3(Random.Range(-9f, 9f), Random.Range(-3f, 11f), Random.Range(-3f, 1f)), Random.Range(0.06f, 0.14f), Random.Range(0.3f, 0.7f), c);
        for (int i = 0; i < 6 * size; i++) FxLayers.CharChunks.EmitChunk(p, new Vector3(Random.Range(-7f, 7f), Random.Range(1f, 8f), Random.Range(-3f, 0f)), Vector3.one * Random.Range(0.15f, 0.4f), 1f);
    }

    public void Damage(float amount) {
        Hits++;
        Taken += amount;
        victim.commander.shield = null;                      // what protects him outside does not reach in here
        victim.commander.ApplyDamage(new DamageInfo(amount, DamageType.Magic, victim.commander.AimPoint, master));
        SFX.Play(SoundId.Hurt, prey.World, 0.8f);
        VFX.ScreenFlash(new Color(0.8f, 0.02f, 0.02f, 0.26f), 0.28f);
        CathedralText.Spawn(prey.World + Vector3.up * 2.4f, "-" + Mathf.RoundToInt(amount), new Color(1f, 0.32f, 0.26f), 1.1f);
        if (!victim.CommanderAlive) over = true;
    }

    public void Hurt(float amount, ClimbThreat by) {
        if (by is HandGrab g) { prey.s.safe = 3.2f; g.Catch(song.T); return; }
        Damage(amount);
        cam.Shake(0.45f);
        cam.Roll(Random.value < 0.5f ? 2.6f : -2.6f);
        lighting.warp = Mathf.Max(lighting.warp, 0.5f);
        VFX.Sparks(prey.World + Vector3.up, new Color(1f, 0.35f, 0.2f), 16);
    }

    // The lava burns him and throws him out again, high enough to find the next piece.
    public void Fell() {
        if (over) return;
        Vector3 at = new Vector3(prey.s.x, ClimbPlace.Lava(song.T) + 0.4f, 0f);
        Burst(at, 2.4f, DeimosKit.Hot);
        for (int i = 0; i < 30; i++) FxLayers.Fire.Emit(CathedralKit.Origin + at, new Vector3(Random.Range(-3f, 3f), Random.Range(3f, 11f), 0f), Random.Range(0.8f, 1.8f), 0.6f, Color.white);
        DeimosSounds.Play(DeimosSounds.Fist, null, 0.8f, 0.6f);
        cam.Shake(0.6f);
        Damage(LavaBurn);
        if (!over) { prey.Leap(ClimbPlace.Lava(song.T)); return; }
        fell = true;
        prey.figure.gameObject.SetActive(false);
        lighting.Impact(0.1f);
    }

    public void OnHit(float power) {
        if (power > 0.9f) { cam.Shake(0.08f); if (Random.value < 0.4f) { place.flash = 1f; DeimosSounds.Play(DeimosSounds.Stone, null, 0.2f, Random.Range(0.6f, 0.8f)); } }
    }

    public void Clear() { foreach (ClimbThreat h in threats) h.End(); threats.Clear(); coming.Clear(); }
}
