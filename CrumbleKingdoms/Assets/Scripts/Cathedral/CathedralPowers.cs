using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using K = CathedralKit.Kind;

// What the Musician does to the runner, with the keys 1-4 or by clicking the icons (CathedralHud): Pain throws a note
// sharpened to a blade; Beethoven, Paganini and Bach come and play, all three together if he likes. Each has its own cooldown.
public class CathedralPowers : MonoBehaviour {
    public enum Power { Pain, Beethoven, Paganini, Bach }
    public static readonly string[] Names = { "Pain", "Beethoven", "Paganini", "Bach" };
    static readonly float[] Cooldown = { 1.5f, 7f, 9.5f, 13f };      // from the moment of the cast
    static readonly float[] Lasts = { 0f, 5f, 4.7f, 5.2f };

    CathedralRun run;
    readonly float[] wait = new float[4];
    readonly Composer[] guests = new Composer[4];
    readonly float[] guestUntil = new float[4];
    float think = 1.6f;
    int blade;
    public event System.Action<Power> Cast;

    public static CathedralPowers Create(CathedralRun run) {
        CathedralPowers p = run.gameObject.AddComponent<CathedralPowers>();
        p.run = run;
        return p;
    }

    bool Human => run.master.IsHuman;
    // Not before the run has begun, not while the music holds its breath, not at the very end.
    public bool Allowed { get { float t = run.song.T; return !run.over && t > CathedralSong.Drop + 0.8f && t < CathedralSong.End - 1.6f && !(t > CathedralSong.Hush - 1.2f && t < CathedralSong.Second); } }
    // 1 = just used, 0 = ready.
    public float Waiting(int i) { return Mathf.Clamp01(wait[i] / Cooldown[i]); }
    public bool Ready(int i) { return Allowed && wait[i] <= 0f; }

    public bool Use(int i) {
        if (i < 0 || i > 3 || !Ready(i)) return false;
        wait[i] = Cooldown[i];
        Cast?.Invoke((Power)i);
        if (i == 0) { Pain(); return true; }
        if (guests[i] != null) guests[i].Leave();
        int others = 0;
        foreach (Composer c in guests) if (c != null) others++;
        guestUntil[i] = run.song.T + Lasts[i];
        guests[i] = Composer.Invite(run, (Power)i, Lasts[i], others);
        return true;
    }

    void Update() {
        float dt = run.song.Dt, t = run.song.T;
        if (dt <= 0f) return;
        for (int i = 0; i < 4; i++) {
            wait[i] = Mathf.Max(0f, wait[i] - dt);
            if (guests[i] != null && (t > guestUntil[i] || run.over)) { guests[i].Leave(); guests[i] = null; }
        }
        bool moon = guests[(int)Power.Beethoven] != null;
        run.runner.slow = Mathf.MoveTowards(run.runner.slow, moon ? 1f : 0f, dt * 2.5f);
        run.hall.moonUp = moon ? 1f : 0f;
        run.lighting.tint = Vector3.MoveTowards(run.lighting.tint, moon ? new Vector3(0.45f, 0.75f, 1.75f) : Vector3.one, dt * 1.6f);
        if (Human) {
            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) Use(0);
            if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) Use(1);
            if (k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame) Use(2);
            if (k.digit4Key.wasPressedThisFrame || k.numpad4Key.wasPressedThisFrame) Use(3);
        } else if (Allowed && (think -= dt) <= 0f) {
            float skill = run.master.setup.ai != null ? Mathf.InverseLerp(9f, 1f, run.master.setup.ai.aimError) : 0.6f;
            think = Random.Range(0.9f, 1.8f) * Mathf.Lerp(1.6f, 0.9f, skill);
            int pick = Random.value < 0.5f ? 0 : Random.Range(1, 4);
            if (!Use(pick)) Use(0);
        }
    }

    // A great book opens at the right edge, a page turns, and a note comes off it as an axe, a knife or a scythe.
    void Pain() {
        PainBook.Open(run, blade++ % 3);
    }

    void OnDestroy() { foreach (Composer c in guests) if (c != null) Destroy(c.gameObject); }
}

public class PainBook : MonoBehaviour {
    CathedralRun run;
    int look;
    float t, y;
    Transform cover, leaf;
    Material paper;
    bool thrown;

    public static void Open(CathedralRun run, int look) {
        PainBook b = EmpressKit.Pivot("Book", run.transform, Vector3.zero).gameObject.AddComponent<PainBook>();
        b.run = run;
        b.look = look;
        b.y = Mathf.Clamp(run.runner.s.y, 0f, 4f) + 1.1f;
        b.Build();
    }

    void Build() {
        paper = MusicianKit.NewMat("Paper");
        paper.SetFloat("_Glow", 0.5f);
        paper.SetFloat("_Seed", Random.Range(0f, 40f));
        cover = EmpressKit.Pivot("Cover", transform, Vector3.zero, new Vector3(12f, 30f, 0f));
        for (int s = -1; s <= 1; s += 2) {
            Transform half = EmpressKit.Pivot("Half", cover, Vector3.zero, new Vector3(0f, s * 24f, 0f));
            CathedralKit.Plain(ModelKit.Part(half, PrimitiveType.Cube, new Vector3(s * 0.95f, 0f, 0.12f), new Vector3(1.95f, 2.7f, 0.12f), MusicianKit.Ink));
            CathedralKit.Plain(ModelKit.MeshPart(half, MusicianKit.PageMesh, new Vector3(s * 0.92f, 0f, -0.02f), new Vector3(1.8f, 2.5f, 0.6f), paper));
        }
        leaf = EmpressKit.Pivot("Leaf", cover, Vector3.zero);
        CathedralKit.Plain(ModelKit.MeshPart(leaf, MusicianKit.PageMesh, new Vector3(0.92f, 0f, 0f), new Vector3(1.8f, 2.5f, 0.6f), paper));
        MusicianSounds.Play(EmpressSounds.Cut, null, 0.3f, 1.5f);
        Place();
    }

    void Place() {
        float show = Mathf.SmoothStep(0f, 1f, t / 0.16f) * Mathf.SmoothStep(0f, 1f, (0.95f - t) / 0.25f);
        transform.localPosition = new Vector3(run.Pace + 12.2f, y + 0.4f + 0.1f * Mathf.Sin(t * 14f), 0.6f);
        transform.localScale = Vector3.one * Mathf.Max(0.001f, show) * 1.1f;
        leaf.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-22f, -158f, Mathf.SmoothStep(0f, 1f, (t - 0.1f) / 0.32f)), 0f);
    }

    void Update() {
        t += run.song.Dt;
        if (!thrown && t > 0.42f) {
            thrown = true;
            Blade b = new Blade { name = "Pain", look = look, damage = Random.Range(5, 9), from = run.Pace + 11.4f, born = run.song.T, width = 40f, y = Mathf.Clamp(run.runner.s.y, 0f, 4f) + (look == 1 ? 0.95f : 0.8f) };
            b.x = run.Pace + 4f;
            run.Throw(b);
            MusicianSounds.Play(MusicianSounds.Blade, transform.position, 0.7f);
        }
        if (t > 0.95f) { Destroy(gameObject); return; }
        Place();
    }

    void OnDestroy() { if (paper != null) Destroy(paper); }
}

class Blade : Hazard {
    const float Speed = 7.5f;
    public int look;
    public float from, born, y;
    Transform spin;
    float X(float t) { return from - Speed * (t - born); }
    float Y(float t) { float k = t - born; return look == 1 ? y : y + 1.2f * Mathf.Sin(k * 3.2f) * (look == 0 ? 1f : 0.7f); }

    public static void Model(Transform t, int look, Material m) {
        Mason b = new Mason();
        if (look == 0) {                                                  // an axe whose blade is a pair of beamed notes
            b.Box(new Vector3(0f, -0.1f, 0f), new Vector3(0.11f, 2.1f, 0.11f)).Add(MeshKit.Rock(0.24f, 0, 0f, 2), new Vector3(-0.12f, -1.05f, 0f), new Vector3(1.2f, 0.85f, 0.6f), new Vector3(0f, 0f, 22f));
            for (int s = -1; s <= 1; s += 2) b.Add(MeshKit.Wedge(new Vector3(1.15f, 0.72f, 0.1f)), new Vector3(s * 0.75f, 0.62f, 0f), Vector3.one, new Vector3(0f, 0f, s * 90f)).Box(new Vector3(s * 0.24f, 0.62f, 0f), new Vector3(0.5f, 0.42f, 0.12f));
        } else if (look == 1) {                                           // a knife: the stem is the blade
            b.Add(WorldMeshes.Frustum(4, 0.2f, 0f, 1.7f), new Vector3(-0.1f, 0f, 0f), new Vector3(1f, 1f, 0.3f), new Vector3(0f, 0f, 90f)).Box(new Vector3(0.02f, 0f, 0f), new Vector3(0.1f, 0.62f, 0.14f)).Box(new Vector3(0.35f, 0f, 0f), new Vector3(0.6f, 0.12f, 0.12f)).Add(MeshKit.Rock(0.2f, 0, 0f, 2), new Vector3(0.72f, 0f, 0f), new Vector3(1.2f, 0.85f, 0.6f));
        } else {                                                          // a scythe: the flag of the quaver
            b.Box(new Vector3(0f, -0.1f, 0f), new Vector3(0.1f, 2.2f, 0.1f)).Add(MeshKit.Rock(0.24f, 0, 0f, 2), new Vector3(-0.12f, -1.1f, 0f), new Vector3(1.2f, 0.85f, 0.6f));
            for (int i = 0; i < 6; i++) { float a = 10f + i * 17f; b.Add(WorldMeshes.Frustum(4, 0.2f - i * 0.03f, 0.17f - i * 0.032f, 0.36f), new Vector3(-Mathf.Sin(a * Mathf.Deg2Rad) * 1.15f, Mathf.Cos(a * Mathf.Deg2Rad) * 1.15f - 0.15f, 0f), new Vector3(1f, 1f, 0.35f), new Vector3(0f, 0f, 90f + a)); }
        }
        b.Build(t, m, "Blade");
    }

    public override void Build(Transform parent) {
        root = CathedralObstacles.Root(parent, name, X(born));
        spin = EmpressKit.Pivot("Spin", root, Vector3.zero);
        Model(spin, look, MusicianKit.Ink);
        VFX.Trail(spin, new Color(1.5f, 1.6f, 2.6f), look == 1 ? 0.3f : 0.9f, 0.16f);
    }
    public override void Tick(float t, float dt, CathedralRun run) {
        root.localPosition = new Vector3(X(t), Y(t), -0.1f);
        spin.localRotation = look == 1 ? Quaternion.Euler(t * 700f, 0f, 0f) : Quaternion.Euler(0f, 0f, (t - born) * 820f);
        if (X(t) < run.Pace - 13f) until = t - 1f;
    }
    public override bool Harm(float t, out Rect r) { float h = look == 1 ? 0.34f : 1.1f, w = look == 1 ? 1.5f : 1.1f; r = new Rect(X(t) - w * 0.5f, Y(t) - h * 0.5f, w, h); return true; }
    public override void OnHit(CathedralRun run) { until = run.song.T; Vector3 p = root.position; FxLayers.Shock.Emit(p + Vector3.back, Vector3.zero, 4f, 0.3f, Color.white); VFX.Sparks(p, Color.white, 12); }
}

// A ghost of a composer in the middle distance, playing.
public class Composer : MonoBehaviour {
    CathedralRun run;
    CathedralPowers.Power who;
    Material ghost;
    Figures.Guest guest;
    Demon devil;
    float born, lasts, show, next, loud, release = -1f;
    int count;
    bool leaving;

    static Vector3 Spot(CathedralPowers.Power p) { return p == CathedralPowers.Power.Beethoven ? new Vector3(-8.4f, -0.6f, 15f) : p == CathedralPowers.Power.Paganini ? new Vector3(0.6f, -0.4f, 14.5f) : new Vector3(8f, 0.2f, 16f); }

    public static Composer Invite(CathedralRun run, CathedralPowers.Power p, float lasts, int others) {
        Composer c = EmpressKit.Pivot(p.ToString(), run.transform, Vector3.zero).gameObject.AddComponent<Composer>();
        c.run = run; c.who = p; c.lasts = lasts; c.born = run.song.T; c.loud = 1f / (1f + 0.5f * others);
        c.Appear();
        return c;
    }

    void Appear() {
        ghost = MusicianKit.NewMat("Ghost");
        Color edge = who == CathedralPowers.Power.Beethoven ? new Color(0.28f, 0.62f, 2f) : who == CathedralPowers.Power.Paganini ? new Color(1.9f, 0.1f, 0.07f) : new Color(1.75f, 0.74f, 0.2f);
        ghost.SetColor("_Color", edge);
        ghost.SetColor("_Fill", new Color(edge.r * 0.02f, edge.g * 0.02f, edge.b * 0.025f));
        ghost.SetFloat("_Show", 0f);
        ghost.SetFloat("_Foot", Spot(who).y);
        ghost.SetFloat("_Tall", 13f);
        guest = new Figures.Guest(who, transform, ghost);
        CathedralKit.Plain(gameObject);
        AudioClip play = who == CathedralPowers.Power.Beethoven ? MusicianSounds.Moonlight : who == CathedralPowers.Power.Paganini ? MusicianSounds.Caprice : MusicianSounds.Toccata;
        MusicianSounds.Play(play, null, (who == CathedralPowers.Power.Bach ? 0.3f : 0.4f) * loud, 1.0001f);       // under the song, not over it
        run.lighting.Impact(0.05f);
        run.lighting.warp = Mathf.Max(run.lighting.warp, 0.4f);
        next = born + (who == CathedralPowers.Power.Paganini ? 0.9f : 0.7f);
        if (who == CathedralPowers.Power.Paganini) devil = Demon.Rise(run);
        LateUpdate();
    }

    public void Leave() { leaving = true; }

    // ------------------------------------------------------------------ the performance
    void LateUpdate() {
        float t = run.song.T, dt = run.song.Dt, age = t - born;
        show = Mathf.MoveTowards(show, leaving ? 0f : 1f, dt * (leaving ? 2.4f : 2.8f));
        ghost.SetFloat("_Show", show);
        if (leaving && show <= 0f) { Destroy(gameObject); return; }
        Vector3 at = Spot(who);
        transform.localPosition = new Vector3(run.Pace + 4.6f + at.x - 1.6f * Mathf.Clamp01(age / lasts), at.y - 2.5f * (1f - show) * (1f - show), at.z);
        transform.localScale = Vector3.one * (who == CathedralPowers.Power.Bach ? 1.22f : 1.12f);
        guest.Play(t, run.song.Kick);
        if (devil != null && leaving) devil.Leave();
        if (release > 0f && t >= release) {                                  // it leaves his hand
            release = -1f;
            float[] lanes = { 0.55f, 2.5f, 0.55f, 1.6f, 3f };
            Vector3 palm = devil != null ? devil.Palm : new Vector3(run.Pace + 13f, 4f, 0f);
            Fireball f = new Fireball { name = "Hellfire", damage = 5f, born = t, from = palm.x, high = palm.y, deep = palm.z, y = lanes[(count + Random.Range(0, 2)) % 5], width = 40f };
            f.x = run.Pace + 4f;
            run.Throw(f);
            MusicianSounds.Play(MusicianSounds.Jet, null, 0.5f, 1.2f);
            run.cam.Shake(0.12f);
        }
        if (leaving || t < next || run.over) return;
        if (who == CathedralPowers.Power.Paganini && count < 5) {
            next = t + 0.78f;
            release = t + Demon.Windup;
            if (devil != null) devil.Throw();
            count++;
        } else if (who == CathedralPowers.Power.Bach && age < lasts - 0.8f) {
            next = t + 0.24f;
            float land = t + 0.95f;
            FallingNote n = new FallingNote { name = "Note", damage = 4f, born = t, x = run.PaceAt(land) + Random.Range(-4.5f, 8f), width = 1f, pair = count % 2 == 0 };
            run.Throw(n);
            count++;
        }
    }

    void OnDestroy() { Destroy(ghost); if (devil != null) devil.Leave(); }
}

class Fireball : Hazard {
    const float Speed = 5.5f;
    const float Drop = 0.42f;                                    // seconds from his hand down to its height
    public float from, born, y, high, deep;
    Material fire;
    float X(float t) { return from - Speed * (t - born); }
    float Y(float t) { return Mathf.Lerp(high, y, Mathf.SmoothStep(0f, 1f, (t - born) / Drop)); }
    public override void Build(Transform parent) {
        root = CathedralObstacles.Root(parent, name, X(born));
        CathedralKit.Plain(ModelKit.MeshPart(root, MeshKit.Rock(0.36f, 2, 0.2f, 1), Vector3.zero, Vector3.one, CathedralKit.Stone(K.Plain, Color.black, true, 0f, 0f, new Color(4f, 1.5f, 0.3f))));
        fire = CathedralKit.Flame(root, Vector3.zero, 1.5f, 2.8f, 1f, 1f, 0.4f);
        root.GetChild(1).localPosition = new Vector3(1f, 0f, 0f);
        root.GetChild(1).localRotation = Quaternion.Euler(0f, 0f, -90f);                // it streams out behind
    }
    public override void Tick(float t, float dt, CathedralRun run) {
        root.localPosition = new Vector3(X(t), Y(t), Mathf.Lerp(deep, -0.2f, (t - born) / Drop));
        if (Random.value < dt * 30f) FxLayers.Ember.Emit(root.position, new Vector3(Random.Range(0f, 4f), Random.Range(-1f, 2f), 0f), Random.Range(0.08f, 0.2f), 0.6f, new Color(1f, 0.4f, 0.1f));
        if (X(t) < run.Pace - 13f) until = t - 1f;
    }
    public override bool Harm(float t, out Rect r) { r = new Rect(X(t) - 0.34f, Y(t) - 0.34f, 0.68f, 0.68f); return t > born + Drop * 0.8f; }
    public override void OnHit(CathedralRun run) { until = run.song.T; VFX.Sparks(root.position, new Color(1f, 0.5f, 0.15f), 14); }
    public override void Remove() { base.Remove(); Object.Destroy(fire); }
}

// One of Bach's notes: it falls on whatever is under it, a roof over your head included.
class FallingNote : Hazard {
    const float High = 14f, Time0 = 0.95f;
    public float born;
    public bool pair;
    Material beam;
    float stop;
    float Y(float t) { float k = (t - born) / Time0; return High * (1f - 0.65f * k - 0.35f * k * k); }      // at the floor after Time0
    public override void Build(Transform parent) {
        root = CathedralObstacles.Root(parent, name, x);
        Transform n = EmpressKit.Pivot("Note", root, Vector3.zero, new Vector3(0f, 0f, Random.Range(-14f, 14f)));
        MusicianKit.NoteModel(n, 1.15f, MusicianKit.Ink, pair);
        CathedralKit.Plain(n.gameObject);
        VFX.Trail(n, new Color(2.2f, 1.6f, 0.6f), 0.4f, 0.14f);
        beam = MusicianKit.NewMat("Shaft");
        beam.SetColor("_Color", new Color(0.9f, 0.65f, 0.25f));
    }
    public override void Tick(float t, float dt, CathedralRun run) {
        if (beam != null && root.parent != null && root.childCount == 1) CathedralKit.Quad(root, "Warning", Vector3.zero, new Vector2(0.5f, 15f), beam);
        stop = run.FloorAt(x, t) ? 0f : -9f;
        foreach (Vector4 p in run.Ledges) if (x > p.x && x < p.y) stop = Mathf.Max(stop, p.z);
        foreach (Hazard h in run.Hazards) if (h != this && Mathf.Abs(h.x - x) < h.width + 1f && h.Wall(t, out Rect w) && x > w.xMin && x < w.xMax) stop = Mathf.Max(stop, w.yMax);
        float y = Y(t);
        root.localPosition = new Vector3(x, y, -0.2f);
        if (root.childCount > 1) root.GetChild(1).position = CathedralKit.Origin + new Vector3(x, stop + 7.5f, 0.6f);
        beam.SetColor("_Color", new Color(0.9f, 0.65f, 0.25f) * (0.35f + 0.65f * Mathf.Clamp01((t - born) / Time0)));
        if (y > stop + 0.35f && y > -7f) return;
        Vector3 at = root.position;
        for (int i = 0; i < 5; i++) FxLayers.Star.Emit(at + Vector3.back, new Vector3(Random.Range(-4f, 4f), Random.Range(1f, 5f), 0f), Random.Range(0.2f, 0.5f), 0.5f, new Color(1f, 0.8f, 0.4f));
        FxLayers.Shock.Emit(at + Vector3.back, Vector3.zero, 1.8f, 0.25f, new Color(1f, 0.75f, 0.35f));
        until = t - 1f;
    }
    public override bool Harm(float t, out Rect r) { float y = Y(t); r = new Rect(x - 0.4f, y - 0.5f, 0.8f, 0.95f); return y > stop + 0.2f; }
    public override void OnHit(CathedralRun run) { until = run.song.T; }
    public override void Remove() { base.Remove(); Object.Destroy(beam); }
}
