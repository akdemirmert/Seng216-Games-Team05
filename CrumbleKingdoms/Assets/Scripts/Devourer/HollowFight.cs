using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// The fight in front of the giant: forty-five seconds of things coming from above, from the left and from the right, laid on
// the hits of the song while it plays. What the Devourer's player adds is in HollowPowers.
public class HollowFight : MonoBehaviour {
    public const float Control = DevourerSong.Drop + 1.35f;     // from here on the rival can move

    public DevourerSong song;
    public CathedralLight lighting;
    public CathedralCamera cam;
    public CathedralHud hud;
    public HollowPlace place;
    public HollowPrey prey;
    public Fortress master, victim;
    public readonly List<Threat> threats = new List<Threat>();
    readonly List<Threat> coming = new List<Threat>();
    readonly List<int> last = new List<int>();
    float plan = DevourerSong.Drop + 2f, mouthUntil, ringAt, impactAt;
    bool roped;
    public bool over, devoured;
    public int Hits { get; private set; }
    public float Taken { get; private set; }

    public static HollowFight Create(Transform stage, DevourerSong song, HollowPlace place, Fortress master, Fortress victim) {
        HollowFight f = EmpressKit.Pivot("Fight", stage, Vector3.zero).gameObject.AddComponent<HollowFight>();
        f.song = song; f.place = place; f.master = master; f.victim = victim;
        f.prey = new HollowPrey(f, victim);
        return f;
    }

    static Vector3 W(Vector3 local) { return CathedralKit.Origin + local; }
    Color Gold => Color.Lerp(DevourerKit.GoldHdr, DevourerKit.BloodHdr, place.fury);
    public Color Glint => Color.Lerp(DevourerKit.Spark, DevourerKit.BloodSpark, place.fury);
    bool Second => song.T > DevourerSong.Second - 0.5f;

    // ------------------------------------------------------------------ what comes by itself
    public void Throw(Threat h) { h.fight = this; h.blind = prey.Overlooks(); coming.Add(h); }

    // The next hit of the song at or after t.
    static float OnBeat(float t) {
        foreach (SongClock.Beat b in DevourerSong.Beats) if (b.time >= t - 0.05f && b.power > 0.45f) return b.time < t + 0.35f ? b.time : t;
        return t;
    }

    float Slot(float x) { return Mathf.Clamp(x, -HollowPlace.Edge, HollowPlace.Edge); }

    // Lays one pattern; returns when its last blow has fallen.
    float Lay(int kind, float t) {
        int dir = prey.s.x > 0.5f ? -1 : prey.s.x < -0.5f ? 1 : Random.value < 0.5f ? 1 : -1;
        bool hard = Second;
        switch (kind) {
            case 0: {                                                         // stars: one for him, the others where he might go
                float h = OnBeat(t + 0.85f);
                int n = hard ? 7 : 4;
                for (int i = 0; i < n; i++) Throw(StarFall.New(Slot(i == 0 ? prey.s.x : prey.s.x + (i % 2 == 0 ? 1f : -1f) * (1.4f + i * 1.25f) + Random.Range(-0.6f, 0.6f)), h + 0.13f * i));
                return h + 0.13f * n;
            }
            case 1: {                                                         // lances, one after the other: over, under, over
                float h = OnBeat(t + 0.7f);
                int n = hard ? 5 : 3;
                bool low = true;
                for (int i = 0; i < n; i++) {
                    Throw(Lance.New(hard && i % 2 == 1 ? -dir : dir, low ? 0.55f : 2.35f, h + i * (hard ? 0.5f : 0.58f)));
                    low = Random.value < 0.35f ? !low : low;
                }
                return h + (n - 1) * 0.55f + 0.3f;
            }
            case 2: {                                                         // the ground runs with light
                float h = OnBeat(t + 0.55f);
                Throw(GroundWave.New(-dir * (HollowPlace.Edge + 1f), dir, h));
                if (hard) Throw(GroundWave.New(dir * (HollowPlace.Edge + 1f), -dir, h + 0.75f));
                else Throw(GroundWave.New(-dir * (HollowPlace.Edge + 1f), dir, h + 0.9f));
                return h + 1.7f;
            }
            case 3: {                                                         // pillars in step, gaps between them; then the gaps
                float h = OnBeat(t + 0.8f), first = Random.Range(0f, 1.5f);
                int rows = hard ? 2 : 1;
                for (int r = 0; r < rows; r++)
                    for (int i = 0; i < 9; i++) Throw(Pillar.New(Slot(-dir * HollowPlace.Edge + dir * (first + i * 2.75f + r * 1.37f)), h + 0.085f * i + r * 0.72f));
                return h + 0.8f + (rows - 1) * 0.72f;
            }
            case 4: {                                                         // a hand wipes the ground
                float h = OnBeat(t + 0.9f);
                Throw(ClawSweep.New(dir, h));
                if (hard) Throw(ClawSweep.New(-dir, h + 1.05f));
                return h + (hard ? 1.8f : 0.8f);
            }
            case 5: {                                                         // pieces of the castles from both sides
                float h = OnBeat(t + 1.15f);
                int n = hard ? 6 : 4;
                for (int i = 0; i < n; i++) {
                    int s = i % 2 == 0 ? -1 : 1;
                    Throw(Thrown.New((Thrown.What)Random.Range(0, 5), new Vector3(s * 17f, Random.Range(1f, 5f), 1f), Slot(prey.s.x + (i == 0 ? 0f : s * (1.2f + i * 1.1f))), h + 0.2f * i, 1.1f, Random.Range(2.4f, 5f), 5f));
                }
                return h + 0.2f * n;
            }
            default: {                                                        // a child's game
                float h = OnBeat(t + 1.55f);
                roped = true;
                Throw(SkippingRope.New(h, 0.8577f, 5));
                return h + 0.8577f * 4f + 0.1f;
            }
        }
    }

    void Plan(float t) {
        if (t < plan || t > DevourerSong.End - 1.9f) return;
        if (t > DevourerSong.Hush - 1.4f && t < DevourerSong.Second - 0.75f) { plan = DevourerSong.Second - 0.75f; return; }
        int kind;
        do kind = !roped && t > 51f ? 6 : Random.Range(0, 6); while (last.Contains(kind));
        last.Add(kind);
        if (last.Count > 3) last.RemoveAt(0);
        float ends = Lay(kind, t), breath = Second ? 0.62f : Mathf.Lerp(0.5f, 0.15f, Mathf.InverseLerp(DevourerSong.Drop, DevourerSong.Hush, t));
        plan = ends - breath + (master.IsHuman ? 0.9f : 0f);             // a player throws enough of his own
    }

    public bool Roping { get { foreach (Threat h in threats) if (h is SkippingRope) return true; foreach (Threat h in coming) if (h is SkippingRope) return true; return false; } }
    bool Biting { get { foreach (Threat h in threats) if (h is GroundBite) return true; return false; } }

    // ------------------------------------------------------------------ every frame
    void Update() {
        float t = song.T, dt = song.Dt;
        if (dt <= 0f) return;
        if (!over && t > Control) Plan(t);
        for (int i = coming.Count - 1; i >= 0; i--) if (t >= coming[i].born) { coming[i].Build(); threats.Add(coming[i]); coming.RemoveAt(i); }
        for (int i = threats.Count - 1; i >= 0; i--) {
            threats[i].Tick(t, dt);
            if (t > threats[i].gone) { threats[i].Remove(); threats.RemoveAt(i); }
        }
        if (!over && t > Control) prey.Run(t, dt);
        // the giant watches him
        TitanBody b = place.titan;
        b.yaw = -Mathf.Clamp(prey.s.x * 2.6f, -32f, 32f);
        if (Biting) return;
        place.leanSpeed = 2.6f;
        place.lean = new Vector3(prey.s.x * 0.14f, 0f, 5f + 4f * song.Low);
        b.pitch = 12f;
        b.gape = t < mouthUntil ? 1.15f : 0.22f + 0.4f * song.Low;
    }

    // Puts one of his hands somewhere (the place's own space). elbow: where the forearm comes from, seen from the wrist.
    public void Hand(int arm, Vector3 at, float speed, Vector3? elbow = null) {
        TitanBody.Arm a = place.titan.arms[arm];
        a.reach = place.titan.Local(W(at));
        a.elbow = elbow.HasValue ? place.titan.transform.InverseTransformDirection(elbow.Value).normalized : (Vector3?)null;
        a.speed = speed;
    }
    // One of the two hands on that side (0 left, 1 right) for whatever begins now: the one that has nothing to do.
    public int Take(int arm, float until) {
        if (song.T < place.titan.arms[arm].busy) arm ^= 2;
        place.titan.arms[arm].busy = until;
        return arm;
    }
    public void Busy(int arm, float until) { place.titan.arms[arm].busy = until; }
    public void Free(int arm) { TitanBody.Arm a = place.titan.arms[arm]; a.reach = null; a.elbow = null; a.speed = 6f; }

    public void Open(float seconds) { mouthUntil = song.T + seconds; }

    // ------------------------------------------------------------------ the picture
    public void Burst(Vector3 at, float size) {
        Vector3 p = W(at);
        Color c = Glint;
        FxLayers.Flash.Emit(p, Vector3.zero, size * 3.6f, 0.15f, c);
        FxLayers.Glow.Emit(p, Vector3.zero, size * 5f, 0.45f, c * 0.6f);
        for (int i = 0; i < 9 * size; i++) FxLayers.Spark.Emit(p, new Vector3(Random.Range(-9f, 9f), Random.Range(3f, 13f), Random.Range(-3f, 1f)) * Mathf.Sqrt(size), Random.Range(0.06f, 0.14f), Random.Range(0.35f, 0.7f), c);
        for (int i = 0; i < 8 * size; i++) FxLayers.Ember.Emit(p + Random.insideUnitSphere * size * 0.6f, new Vector3(Random.Range(-4f, 4f), Random.Range(1f, 8f), 0f), Random.Range(0.08f, 0.22f), Random.Range(0.7f, 1.6f), c);
        SlashFx.Spawn(p, size * 2.6f, 0.34f, Gold, 5, 20f, 0.15f, new Vector3(78f, 0f, 0f));
        FxLayers.Shock.Emit(p, Vector3.zero, size * 4.4f, 0.3f, c * 0.5f);
    }

    // On the hits of the song the whole place answers: light shoots out of the water far away, stars come down, the halo flares.
    public void OnHit(float power) {
        if (song.T < DevourerSong.Drop - 0.02f || over) return;
        bool hush = song.T > DevourerSong.Hush && song.T < DevourerSong.Second - 0.1f;
        cam.Shake(hush ? 0.02f : 0.06f + 0.16f * power * power);
        if (hush || power < 0.5f) return;
        place.titan.flare = Mathf.Max(place.titan.flare, 0.5f * power);
        if (song.T > ringAt) { ringAt = song.T + 0.3f; place.Ring(new Vector3(Random.Range(-9f, 9f), 0f, 9f + Random.Range(0f, 14f)), power); }
        int n = Second ? 3 : 1;
        for (int i = 0; i < n; i++) {
            float z = Random.Range(22f, 80f), x = Random.Range(-1f, 1f) * (14f + z * 0.75f);
            if (Random.value < 0.6f) { HollowFx.Pillar(new Vector3(x, HollowPlace.WaterY, z), Random.Range(2.5f, 7f) * (0.6f + z * 0.018f), 34f + z * 0.6f, Random.Range(0.5f, 0.9f), Gold * 0.7f); place.Ring(new Vector3(x, 0f, z), 1f); }
            else HollowFx.Comet(new Vector3(x + Random.Range(-18f, 18f), 46f, z), new Vector3(x, HollowPlace.WaterY, z), 0.5f, Gold * 0.9f, () => { if (place != null) place.Ring(new Vector3(x, 0f, z), 1.3f); });
        }
        if (power < 0.7f) return;
        lighting.warp = Mathf.Max(lighting.warp, 0.16f * power);
        if (Random.value < (Second ? 0.55f : 0.25f)) {                        // lightning out of the halo into the water
            Vector3 h = place.titan.halo.position, to = W(new Vector3(Random.Range(-26f, 26f), HollowPlace.WaterY, Random.Range(14f, 34f)));
            VFX.Bolt(h + Random.insideUnitSphere * 4f, to, Gold * 1.4f, 0.5f, 0.35f);
            place.Ring(to - CathedralKit.Origin, 1.2f);
        }
        if (power > 0.97f && song.T > impactAt) { impactAt = song.T + 2.2f; lighting.Impact(0.04f); cam.Roll(Random.value < 0.5f ? 2f : -2f); place.Pull(4); }
    }

    // The whole place at once: the drop, the second drop, the end.
    public void Explode(float power) {
        DevourerSounds.Play(DevourerSounds.Roar, null, 0.9f, power > 1f ? 0.85f : 1f);
        DevourerSounds.Play(DevourerSounds.Slam, null, 1f, 0.7f);
        lighting.Impact(0.1f);
        lighting.flash = 0.5f * power;
        lighting.warp = 1f;
        cam.Shake(1f);
        place.titan.flare = 2f;
        for (int i = 0; i < 4; i++) { int k = i; Runner.DelayRealtime(0.12f * i, () => { if (place != null) place.Ring(new Vector3(0f, 0f, 13f), 2f - 0.3f * k); }); }
        for (int i = 0; i < 12; i++) { float a = i / 12f * Mathf.PI * 2f, r = 17f + 9f * (i % 3); HollowFx.Pillar(new Vector3(Mathf.Cos(a) * r * 1.5f, HollowPlace.WaterY, 26f + Mathf.Sin(a) * r * 0.7f), 4f, 46f, 0.8f + 0.06f * i, Gold); }
        for (int i = 0; i < 120; i++) FxLayers.Ember.Emit(W(new Vector3(Random.Range(-18f, 18f), Random.Range(-2f, 10f), Random.Range(-2f, 14f))), new Vector3(Random.Range(-6f, 6f), Random.Range(3f, 14f), 0f), Random.Range(0.1f, 0.3f), Random.Range(1f, 2.2f), Glint);
        Vector3 c = place.titan.hole.position;
        for (int i = 0; i < 3; i++) SlashFx.Spawn(c + Vector3.back * 2f, 16f + 9f * i, 0.9f, Gold, 9, 12f, 0.1f);
    }

    // ------------------------------------------------------------------ what happens to him
    public void Jumped() {
        MusicianSounds.Play(MusicianSounds.Jump, prey.World, 0.3f);
        for (int i = 0; i < 4; i++) FxLayers.Droplet.Emit(prey.World + new Vector3(Random.Range(-0.3f, 0.3f), 0.1f, -0.4f), new Vector3(Random.Range(-2f, 2f), Random.Range(1f, 3f), 0f), Random.Range(0.06f, 0.12f), 0.4f, new Color(0.8f, 0.8f, 1f));
    }
    public void Landed() {
        cam.Shake(0.04f);
        place.Ring(new Vector3(prey.s.x, 0f, 0f), 0.22f);
        for (int i = 0; i < 7; i++) FxLayers.Droplet.Emit(prey.World + new Vector3(Random.Range(-0.4f, 0.4f), 0.1f, -0.4f), new Vector3(Random.Range(-3.5f, 3.5f), Random.Range(1f, 3.5f), 0f), Random.Range(0.06f, 0.12f), 0.45f, new Color(0.8f, 0.8f, 1f));
    }
    public void Dashed() {
        MusicianSounds.Play(MusicianSounds.Dash, prey.World, 0.6f);
        lighting.warp = Mathf.Max(lighting.warp, 0.25f);
        for (int i = 0; i < 9; i++) FxLayers.Ray.Emit(prey.World + new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(0.1f, 1.8f), -0.5f), new Vector3(prey.s.dashSide * Random.Range(5f, 10f), 0f, 0f), Random.Range(0.08f, 0.2f), 0.25f, new Color(0.75f, 0.85f, 1f));
    }

    void Damage(float amount) {
        Hits++;
        Taken += amount;
        victim.commander.shield = null;                                      // what protects him outside does not reach in here
        victim.commander.ApplyDamage(new DamageInfo(amount, DamageType.Magic, victim.commander.AimPoint, master));
        if (!victim.CommanderAlive) over = true;
    }

    public void Hurt(float amount, Threat by) {
        if (by is Grab g) { prey.s.safe = 2.5f; g.Catch(song.T); return; }
        Damage(amount);
        Vector3 p = prey.World + Vector3.up * 1.1f;
        by.OnHit(p);
        SFX.Play(SoundId.Hurt, p, 0.8f);
        DevourerSounds.Play(DevourerSounds.Snap, p, 0.5f, 1.3f);
        cam.Shake(0.45f);
        cam.Roll(Random.value < 0.5f ? 2.6f : -2.6f);
        lighting.warp = Mathf.Max(lighting.warp, 0.5f);
        VFX.ScreenFlash(new Color(0.8f, 0.02f, 0.02f, 0.26f), 0.28f);
        VFX.Sparks(p, new Color(1f, 0.35f, 0.2f), 16);
        CathedralText.Spawn(p + Vector3.up * 1.3f, "-" + Mathf.RoundToInt(amount), new Color(1f, 0.32f, 0.26f), 1f);
        place.titan.flare = 1f;                                              // he liked that
    }

    // The hand has thrown him down.
    public void Slammed(Grab g, float x) {
        prey.held = false;
        prey.spin = 0f;
        prey.s.x = x; prey.s.y = 0f; prey.s.vy = 8f; prey.s.grounded = false; prey.s.safe = 1.3f;
        Damage(g.damage);
        Vector3 at = new Vector3(x, 0.2f, -0.5f);
        Burst(at, 2.4f);
        CathedralHall.Burst(W(at), 16, 10f);
        place.Ring(at, 1.8f);
        DevourerSounds.Play(DevourerSounds.Slam, null, 1f);
        SFX.Play(SoundId.Hurt, null, 0.9f);
        lighting.Impact(0.08f);
        lighting.warp = 1f;
        cam.Shake(0.9f);
        VFX.ScreenFlash(new Color(0.8f, 0.02f, 0.02f, 0.35f), 0.35f);
        CathedralText.Spawn(prey.World + Vector3.up * 2.4f, "-" + Mathf.RoundToInt(g.damage), new Color(1f, 0.25f, 0.2f), 1.5f);
    }

    // Off what is left of the ground: one mouthful.
    public void Fell() {
        if (over) return;
        over = devoured = true;
        Vector3 at = new Vector3(prey.s.x, HollowPlace.WaterY + 0.6f, 0f);
        DevourerSounds.Play(DevourerSounds.Gulp, null, 1f, 0.6f);
        DevourerSounds.Play(DevourerSounds.Snap, null, 1f, 0.45f);
        Burst(at, 2.6f);
        place.Ring(at, 2f);
        Transform jaws = EmpressKit.Pivot("Last bite", transform, at);
        Jaw.Close(W(at), 1f, 4.4f);
        prey.figure.gameObject.SetActive(false);
        Destroy(jaws.gameObject);
        lighting.Impact(0.14f);
        lighting.warp = 1f;
        cam.Shake(1f);
        Damage(Mathf.Max(1f, victim.commander.hp) + 1f);
        over = true;
    }

    public void Clear() { foreach (Threat h in threats) h.Remove(); threats.Clear(); coming.Clear(); for (int i = 0; i < 4; i++) Free(i); foreach (HollowPlace.Slab s in place.slabs) s.doom = s.shake = 0f; }
    void OnDestroy() { foreach (Threat h in threats) h.Remove(); }
}

// What the Devourer's player does, with the keys 1-4 or by clicking the icons (HollowHud).
public class HollowPowers : MonoBehaviour {
    public static readonly string[] Names = { "Chain", "Spit", "Grab", "Devour" };
    static readonly float[] Cooldown = { 2.6f, 4.6f, 8f, 12f };
    public const int Bites = 3;                              // how often he may eat the ground

    HollowFight fight;
    readonly float[] wait = new float[4];
    float think = 1f;
    public int BitesLeft { get; private set; } = Bites;
    public event System.Action<int> Cast;

    public static HollowPowers Create(HollowFight fight) {
        HollowPowers p = fight.gameObject.AddComponent<HollowPowers>();
        p.fight = fight;
        p.wait[3] = 5f;                                      // not before the rival has found his feet
        return p;
    }

    public bool Allowed { get { float t = fight.song.T; return !fight.over && t > HollowFight.Control + 0.5f && t < DevourerSong.End - 1.9f && !(t > DevourerSong.Hush - 0.9f && t < DevourerSong.Second - 0.3f); } }
    public float Waiting(int i) { return i == 3 && BitesLeft <= 0 ? 1f : Mathf.Clamp01(wait[i] / Cooldown[i]); }
    public bool Ready(int i) { return Allowed && wait[i] <= 0f && !(i == 3 && BitesLeft <= 0) && (fight.master.IsHuman || !((i == 0 || i == 2) && (fight.prey.held || i == 0 && fight.Roping))); }      // only the bot leaves room between them

    public bool Use(int i) {
        if (i < 0 || i > 3 || !Ready(i)) return false;
        float t = fight.song.T;
        HollowPrey p = fight.prey;
        if (i == 0) fight.Throw(ChainThrow.New(p.s.x > 0f ? 1 : -1, Mathf.Clamp(p.s.y, 0f, 3.4f) + 0.85f, t + 0.5f));
        else if (i == 1) Spit(t);
        else if (i == 2) fight.Throw(Grab.New(t, p.s.x, p.s.x > 0f ? 3 : 2));
        else {
            HollowPlace.Slab s = fight.place.Morsel(t);
            if (s == null) return false;
            BitesLeft--;
            fight.Throw(GroundBite.New(s, t));
        }
        wait[i] = Cooldown[i];
        Cast?.Invoke(i);
        return true;
    }

    // What he has eaten comes out again: the trees, the towers, the moon.
    void Spit(float t) {
        Vector3 mouth = fight.place.titan.Mouth - CathedralKit.Origin;
        List<int> order = new List<int> { 0, 1, 2, 3, 4, 5, 6, 7 };
        for (int i = 0; i < 8; i++) {
            int k = order[Random.Range(0, order.Count)];
            order.Remove(k);
            float x = Mathf.Clamp(fight.prey.s.x + (k - 3.5f) * 1.75f + Random.Range(-0.4f, 0.4f), -HollowPlace.Edge, HollowPlace.Edge);
            fight.Throw(Thrown.New((Thrown.What)(i % 5), mouth, x, t + 1.15f + 0.13f * i, 1.05f, Random.Range(0.4f, 2f), 6f));
        }
        fight.Open(1.25f);
        fight.place.titan.flare = 1.4f;
        DevourerSounds.Play(DevourerSounds.Spit, null, 1f, 0.6f);
        DevourerSounds.Play(DevourerSounds.Howl, null, 0.5f, 1.1f);
        Vector3 w = fight.place.titan.Mouth;
        for (int i = 0; i < 40; i++) FxLayers.Ember.Emit(w, new Vector3(Random.Range(-9f, 9f), Random.Range(-8f, 5f), Random.Range(-16f, -5f)), Random.Range(0.15f, 0.4f), Random.Range(0.5f, 1.1f), DevourerKit.Spark);
        fight.cam.Shake(0.4f);
    }

    void Update() {
        float dt = fight.song.Dt, t = fight.song.T;
        if (dt <= 0f) return;
        if (t > HollowFight.Control) for (int i = 0; i < 4; i++) wait[i] = Mathf.Max(0f, wait[i] - dt);
        if (fight.master.IsHuman) {
            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) Use(0);
            if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) Use(1);
            if (k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame) Use(2);
            if (k.digit4Key.wasPressedThisFrame || k.numpad4Key.wasPressedThisFrame) Use(3);
        } else if (Allowed && (think -= dt) <= 0f) {
            float skill = fight.master.setup.ai != null ? Mathf.InverseLerp(9f, 1f, fight.master.setup.ai.aimError) : 0.6f;
            think = Random.Range(1.1f, 2.1f) * Mathf.Lerp(1.5f, 0.9f, skill);
            if (Use(3)) return;
            if (!Use(Random.Range(0, 3))) Use(0);
        }
    }
}

// Light in the distance: pillars that shoot up out of the water, stars that fall into it.
public class HollowFx : MonoBehaviour {
    Material mat;
    float t, life, length;
    bool comet;
    Vector3 from, to;
    System.Action done;

    static HollowFx Make(int kind, Color c, float life) {
        Transform q = DevourerKit.Light(null, kind, c, out Material m, kind == 1 ? "Far pillar" : "Far star");
        HollowFx f = q.gameObject.AddComponent<HollowFx>();
        f.mat = m; f.life = life;
        m.renderQueue = 1990 + 1;                            // behind everything that stands here
        return f;
    }

    public static void Pillar(Vector3 at, float wide, float high, float life, Color c) {
        HollowFx f = Make(1, c, life);
        f.transform.position = CathedralKit.Origin + at + Vector3.up * high * 0.48f;
        f.transform.localScale = new Vector3(wide * 2.4f, high, 1f);
        f.Update();
    }

    public static void Comet(Vector3 from, Vector3 to, float life, Color c, System.Action done) {
        HollowFx f = Make(2, c, life);
        f.comet = true; f.from = from; f.to = to; f.done = done;
        f.length = 22f;
        Vector3 d = to - from;
        f.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        f.transform.localScale = new Vector3(f.length, 3.4f, 1f);
        f.mat.SetFloat("_Aspect", 6f);
        f.Update();
    }

    void Update() {
        t += TimeFX.Paused ? 0f : Time.unscaledDeltaTime;
        float k = t / life;
        if (comet) {
            Vector3 d = (to - from).normalized;
            transform.position = CathedralKit.Origin + Vector3.Lerp(from, to, Mathf.Min(1f, k)) - d * length * 0.43f;
            if (k >= 1f && done != null) { done(); done = null; Pillar(to, 2.4f, 12f, 0.45f, mat.GetColor("_Color")); }
            mat.SetFloat("_Alpha", k < 1f ? Mathf.Clamp01(k * 6f) : 0f);
        } else {
            mat.SetFloat("_K", Mathf.Clamp01(k * 9f) * 0.42f * Mathf.Clamp01((1f - k) * 1.8f));
            mat.SetFloat("_Alpha", Mathf.Clamp01((1f - k) * 2f));
        }
        if (k >= 1f) Destroy(gameObject);
    }

    void OnDestroy() { if (mat != null) Destroy(mat); }
}
