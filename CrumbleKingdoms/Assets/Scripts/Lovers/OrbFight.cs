using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Something the two of them send out there. Where it hurts at any moment is a pure function of the song's time, so the bot can look ahead; everything shows itself first.
public abstract class OrbThreat {
    public OrbFight fight;
    public float damage, born, from, until, gone;            // on the stage from born to gone, dangerous between from and until
    public bool blind;                                       // the bot does not see this one coming
    protected static readonly Vector3 O = CathedralKit.Origin;

    public virtual void Build() { }
    public virtual void Tick(float t, float dt) { }
    public abstract bool Hits(float t, OrbRunner.Body body);
    public virtual void End() { }

    // From a point to the body.
    protected static float To(in OrbRunner.Body b, Vector2 p) { Vector2 d = b.b - b.a; return (b.a + d * Mathf.Clamp01(Vector2.Dot(p - b.a, d) / d.sqrMagnitude) - p).magnitude - OrbRunner.Thick; }
    protected static bool At(float when, float t, float dt) { return t >= when && t - dt < when; }
    protected static void Warn(Vector2 p, float r, float k, Color c) { FxLayers.Shock.Emit(O + new Vector3(p.x, p.y, -1.2f), Vector3.zero, r * (4.2f - 2f * k), 0.05f, c * (0.2f + 0.45f * k)); }
}

// A star that has let go of the sky.
public class FallingStar : OrbThreat {
    const float Warning = 1f, R = 0.75f;
    Vector2 to, dir;
    Transform star;
    public static FallingStar New(float t) { return new FallingStar { damage = 5f, born = t, from = t + Warning - 0.05f, until = t + Warning + 0.12f, gone = t + Warning + 0.12f }; }

    public override void Build() {
        to = fight.prey.Now.a + new Vector2(Random.Range(0.5f, 2.6f), Random.Range(-0.4f, 1.2f));
        dir = new Vector2(Random.Range(-0.5f, 0.1f), -1f).normalized;
        star = EmpressKit.Pivot("Falling star", fight.transform, Vector3.zero);
        LoversArms.Star(star, Vector3.zero, 0.5f);
        VFX.Trail(star, LoversKit.GoldHdr * 0.5f, 0.5f, 0.4f);
        Place(born);
    }
    void Place(float t) { star.localPosition = (Vector3)(to - dir * (born + Warning - t) * 21f) + Vector3.back * 0.4f; }
    public override bool Hits(float t, OrbRunner.Body b) { return To(b, to) < R; }
    public override void Tick(float t, float dt) {
        Place(Mathf.Min(t, born + Warning));
        star.Rotate(0f, 0f, 700f * dt);
        if (t < from) Warn(to, R, (t - born) / Warning, LoversKit.Gold);
        if (At(born + Warning, t, dt)) { fight.Burst(to, 0.6f, LoversKit.Gold); LoversSounds.Play(LoversSounds.Chime, O + (Vector3)to, 0.3f, 1.3f); star.gameObject.SetActive(false); }
    }
    public override void End() { Object.Destroy(star.gameObject); }
}

// 1: a couple of light waltzes round the planet the rival is on, once and a bit. One has to let them pass underneath.
public class OrbWaltz : OrbThreat {
    const float Warning = 0.75f, Long = 2.7f, R = 0.62f;
    OrbPlace.Orb orb;
    float start, way;
    Transform two;
    public static OrbWaltz New(float t) { return new OrbWaltz { damage = 8f, born = t, from = t + Warning, until = t + Warning + Long, gone = t + Warning + Long + 0.4f }; }

    public override void Build() {
        orb = fight.place.orbs[fight.prey.s.o];
        way = fight.prey.s.side > 0 ? -1f : 1f;               // they come towards whoever runs
        start = fight.prey.s.th - way * 165f;
        two = EmpressKit.Pivot("Couple", fight.transform, Vector3.zero);
        LoversArms.Couple(two, Vector3.zero, 1.15f, TwinsKit.SilverLight, TwinsKit.GoldLight);
        CathedralKit.Plain(two.gameObject);
        LoversSounds.Play(LoversSounds.Waltz, null, 0.5f);
    }
    float Th(float t) { return start + way * 455f * Mathf.Clamp01((t - from) / Long); }
    Vector2 Spot(float t, float h) { float a = Th(t) * Mathf.Deg2Rad; return orb.c + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * (orb.r + h); }
    public override bool Hits(float t, OrbRunner.Body b) { return orb.At(t) && To(b, Spot(t, 0.45f)) < R * 0.62f; }
    public override void Tick(float t, float dt) {
        bool there = orb.At(t);
        float size = there ? Mathf.Clamp01((t - born) / Warning) * Mathf.Clamp01((gone - t) / 0.4f) : 0f;
        two.localScale = Vector3.one * Mathf.Max(0.001f, size);
        two.localPosition = (Vector3)Spot(t, 0f) + Vector3.back * 0.25f;
        two.localRotation = Quaternion.Euler(0f, 0f, -Th(t)) * Quaternion.Euler(0f, 420f * t, 0f);
        if (!there) return;
        Vector3 p = O + (Vector3)Spot(t, 0.6f) + Vector3.back * 0.6f;
        FxLayers.Glow.Emit(p, Vector3.zero, 2.3f * size, 0.06f, new Color(0.8f, 0.78f, 1f) * 0.5f);
        if (Random.value < dt * 60f) FxLayers.Star.Emit(p + (Vector3)Random.insideUnitCircle * 0.6f, Vector3.zero, Random.Range(0.1f, 0.3f), 0.7f, Random.value < 0.5f ? LoversKit.GoldHdr * 0.5f : LoversKit.SilverHdr * 0.5f);
        if (t < from) Warn(Spot(t, 0.6f), 0.7f, (t - born) / Warning, LoversKit.Silver);
    }
    public override void End() { Object.Destroy(two.gameObject); }
}

// 2: the old moon on its long string: past, and back again.
public class OrbCradle : OrbThreat {
    const float Warning = 1.05f, Swing = 1.25f, Long = 10f, R = 1.15f;
    Vector2 hang;
    float side;
    Transform moon;
    LineRenderer line;
    public static OrbCradle New(float t) { return new OrbCradle { damage = 9f, born = t, from = t + Warning - Swing * 0.5f, until = t + Warning + Swing * 1.5f, gone = t + Warning + Swing * 1.6f }; }

    public override void Build() {
        hang = fight.prey.Now.b + Vector2.up * Long;
        side = Random.value < 0.5f ? 1f : -1f;
        moon = EmpressKit.Pivot("Old moon", fight.transform, Vector3.zero);
        LoversKit.Aydede(moon, Vector3.zero, 1.35f);
        CathedralKit.Plain(moon.gameObject);
        VFX.Trail(moon, LoversKit.SilverHdr * 0.35f, 1.2f, 0.3f);
        line = new GameObject("String").AddComponent<LineRenderer>();
        line.transform.SetParent(fight.transform, false);
        line.useWorldSpace = false;
        line.sharedMaterial = FxAssets.Additive(FxAssets.Beam, 1.4f);
        line.positionCount = 25;
        line.widthMultiplier = 0.16f;
        LoversSounds.Play(LoversSounds.Lullaby, null, 0.5f, 1.2f);
    }
    float Angle(float t) { return side * 78f * Mathf.Cos(Mathf.PI * Mathf.Clamp((t - born - Warning) / Swing + 0.5f, 0f, 2f)); }
    Vector2 Spot(float t) { float a = Angle(t) * Mathf.Deg2Rad; return hang + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * Long; }
    public override bool Hits(float t, OrbRunner.Body b) { return To(b, Spot(t)) < R; }
    public override void Tick(float t, float dt) {
        moon.localPosition = (Vector3)Spot(t) + Vector3.back * 0.5f;
        moon.localRotation = Quaternion.Euler(0f, 0f, Angle(t) - 90f);
        moon.localScale = Vector3.one * Mathf.Clamp01((t - born) / 0.4f) * Mathf.Clamp01((gone - t) / 0.12f);
        float k = Mathf.Clamp01((t - born) / (Warning * 0.8f));                 // the way it will take
        Color c = LoversKit.Silver * (t < from ? 0.25f + 0.5f * k : 0.25f);
        line.startColor = line.endColor = c;
        for (int i = 0; i < 25; i++) { float a = Mathf.Lerp(-78f, 78f, i / 24f) * k * Mathf.Deg2Rad; line.SetPosition(i, new Vector3(hang.x + Mathf.Sin(a) * Long, hang.y - Mathf.Cos(a) * Long, -0.6f)); }
        if (At(born + Warning, t, dt) || At(born + Warning + Swing, t, dt)) LoversSounds.Play(LoversSounds.Whoosh, null, 0.5f, 1.1f);
    }
    public override void End() { Object.Destroy(moon.gameObject); Object.Destroy(line.gameObject); }
}

// 3: two hearts beat, and with each beat the ground of every planet near them. Whoever is in the air does not feel it.
public class OrbHearts : OrbThreat {
    public const float Gap = 1.2f, Near = 13f;
    const float Width = 0.1f;
    float first;
    int beats;
    Vector2 mid;
    Transform a, b;
    public static OrbHearts New(float t, int beats) {
        float first = Mathf.Ceil((t + 1.1f) / LoversSong.Step) * LoversSong.Step;
        return new OrbHearts { damage = 6f, born = t, first = first, beats = beats, from = first - Width, until = first + Gap * (beats - 1) + Width, gone = first + Gap * (beats - 1) + 0.5f };
    }
    public override void Build() {
        mid = fight.prey.Now.a;
        a = Heart(new Color(0.72f, 0.82f, 1f), new Color(0.3f, 0.42f, 0.9f), 1);
        b = Heart(new Color(1f, 0.42f, 0.5f), new Color(0.8f, 0.1f, 0.24f), -1);
    }
    Transform Heart(Color c, Color glow, int side) {
        Transform t = EmpressKit.Pivot("Heart", fight.transform, Vector3.zero);
        LoversKit.Part(t, LoversArms.Heart(), Vector3.zero, Vector3.one, Mats.Emissive(c, glow, 0.6f), new Vector3(0f, 0f, 12f * side));
        CathedralKit.Plain(t.gameObject);
        return t;
    }
    float Off(float t) { float k = (t - first) / Gap, n = Mathf.Clamp(Mathf.Round(k), 0f, beats - 1); return (k - n) * Gap; }       // since, or until, the nearest beat
    public override bool Hits(float t, OrbRunner.Body body) { return Mathf.Abs(Off(t)) < Width && body.h < 0.5f && (body.a - mid).magnitude < Near; }
    public override void Tick(float t, float dt) {
        mid = Vector2.Lerp(mid, fight.prey.Now.a, 1f - Mathf.Exp(-1.6f * dt));
        float off = Off(t), pulse = 1f + 0.4f * Mathf.Exp(-Mathf.Abs(off) * 9f), show = Mathf.Clamp01((t - born) / 0.4f) * Mathf.Clamp01((gone - t) / 0.3f);
        a.localPosition = new Vector3(mid.x - 4.4f, mid.y + 4.6f, 2f); b.localPosition = new Vector3(mid.x + 4.4f, mid.y + 4.6f, 2f);
        a.localScale = b.localScale = Vector3.one * 1.25f * pulse * show;
        float k = off < 0f ? Mathf.Clamp01(1f + off / 0.7f) : 0f;                // the ring that closes on the ground: jump when it touches
        foreach (OrbPlace.Orb o in fight.place.orbs) {
            if (!o.At(t) || (o.c - mid).magnitude > Near) continue;
            Vector3 p = O + (Vector3)o.c + Vector3.back * 0.4f;
            if (k > 0f) FxLayers.Shock.Emit(p, Vector3.zero, o.r * Mathf.Lerp(4.6f, 2.35f, k), 0.05f, LoversKit.Rose * (0.15f + 0.6f * k));
            if (Mathf.Abs(off) <= dt * 0.5f || off > 0f && off - dt <= 0f) { FxLayers.Shock.Emit(p, Vector3.zero, o.r * 3.6f, 0.3f, LoversKit.Rose); for (int i = 0; i < 14; i++) { float g = i * Mathf.PI / 7f; Vector3 d = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f); FxLayers.Ray.Emit(p + d * o.r, d * 3f, 0.2f, 0.25f, LoversKit.Rose); } }
        }
        if (off > 0f && off - dt <= 0f) { LoversSounds.Play(LoversSounds.Heart, null, 0.9f); fight.cam.Shake(0.22f); }
    }
    public override void End() { Object.Destroy(a.gameObject); Object.Destroy(b.gameObject); }
}

// 4: one arrow, right through the sky. The line follows whoever it is meant for, then it stands still, then it comes.
public class OrbArrow : OrbThreat {
    const float Aim = 1.15f, Set = 0.5f, Fly = 0.16f, Wide = 0.5f, Far = 34f;
    Vector2 p, d;
    LineRenderer line;
    Transform arrow;
    float loose;
    bool gone_;
    public static OrbArrow New(float t) { float l = t + Aim + Set; return new OrbArrow { damage = 14f, born = t, loose = l, from = l - 0.02f, until = l + Fly, gone = l + 0.5f }; }
    public override void Build() {
        float a = Random.Range(12f, 40f) * Mathf.Deg2Rad;
        d = new Vector2(-Mathf.Cos(a), Random.value < 0.6f ? Mathf.Sin(a) : -Mathf.Sin(a));
        line = new GameObject("Line").AddComponent<LineRenderer>();
        line.transform.SetParent(fight.transform, false);
        line.useWorldSpace = false;
        line.sharedMaterial = FxAssets.Additive(FxAssets.Beam, 2f);
        line.positionCount = 2;
        arrow = EmpressKit.Pivot("Arrow", fight.transform, Vector3.zero, new Vector3(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg));
        EmpressKit.Rod(arrow, new Vector3(-3f, 0f, 0f), Vector3.zero, 0.09f, 0.09f, TwinsKit.SilverLight);
        LoversKit.Part(arrow, LoversKit.Star5(), new Vector3(0.2f, 0f, 0f), Vector3.one * 0.6f, TwinsKit.GoldLight, new Vector3(0f, 0f, -90f));
        arrow.gameObject.SetActive(false);
        VFX.Trail(arrow, LoversKit.GoldHdr, 0.9f, 0.4f);
        LoversSounds.Play(LoversSounds.Draw, null, 0.8f);
        p = fight.prey.Now.a;
    }
    float Side(Vector2 q) { return Mathf.Abs((q.x - p.x) * d.y - (q.y - p.y) * d.x); }
    public override bool Hits(float t, OrbRunner.Body b) {
        float s0 = (b.a.x - p.x) * d.y - (b.a.y - p.y) * d.x, s1 = (b.b.x - p.x) * d.y - (b.b.y - p.y) * d.x;
        return s0 * s1 < 0f || Mathf.Min(Mathf.Abs(s0), Mathf.Abs(s1)) < Wide + OrbRunner.Thick;
    }
    public override void Tick(float t, float dt) {
        if (t < loose - Set) { OrbRunner.Body b = fight.prey.Now; p = Vector2.Lerp(p, (b.a + b.b) * 0.5f, 1f - Mathf.Exp(-9f * dt)); }
        float k = Mathf.Clamp01((t - born) / Aim), after = Mathf.Clamp01((t - loose) / 0.45f), blink = t > loose - Set && t < loose ? 0.6f + 0.4f * Mathf.Sin(t * 60f) : 1f;
        Color c = (t < loose ? Color.Lerp(LoversKit.Silver * 0.3f, LoversKit.Rose, k) * blink : LoversKit.Gold * 1.6f * (1f - after));
        line.startColor = line.endColor = c;
        line.widthMultiplier = t < loose ? 0.12f + 0.1f * k : 1.5f * (1f - after);
        line.SetPosition(0, (Vector3)(p - d * Far) + Vector3.back * 0.6f); line.SetPosition(1, (Vector3)(p + d * Far) + Vector3.back * 0.6f);
        if (t < loose) return;
        if (!gone_) { gone_ = true; arrow.gameObject.SetActive(true); LoversSounds.Play(LoversSounds.Loose, null, 0.9f); fight.cam.Shake(0.4f); LoversWeapons.Stars(O + (Vector3)p, 24, 7f, LoversKit.GoldHdr * 0.5f); }
        arrow.localPosition = (Vector3)(p + d * Mathf.Lerp(-Far, Far, (t - loose) / Fly)) + Vector3.back * 0.7f;
    }
    public override void End() { Object.Destroy(line.gameObject); Object.Destroy(arrow.gameObject); }
}

// A minute of running over the little planets. The four powers are the player's (keys 1-4 or the buttons in OrbHud) or the bot's: the same four they have in the battle; the stars fall by themselves.
public class OrbFight : MonoBehaviour {
    public const float Control = LoversSong.Run + 2f;
    static readonly float[] Cooldown = { 4.5f, 5.5f, 9f, 11f };
    const float Sucked = 10f;
    public static string Name(int i) { return WeaponDefs.ForClass(HeroClass.LoversOne, i).name; }

    public LoversSong song;
    public CathedralLight lighting;
    public CathedralCamera cam;
    public CathedralHud hud;
    public OrbPlace place;
    public OrbRunner prey;
    public Fortress master, victim;
    public readonly List<OrbThreat> threats = new List<OrbThreat>();
    readonly float[] wait = { 0f, 2f, 5f, 8f };
    float think = 1.4f, star = Control + 3f, busy, rest, drawn;
    int last = -1;
    Transform bow;
    public Vector2 pan;                                      // where the picture is
    public bool over;
    public int Hits { get; private set; }
    public int Falls { get; private set; }
    public float Taken { get; private set; }
    public event System.Action<int> Cast;

    public static OrbFight Create(Transform stage, LoversSong song, OrbPlace place, Fortress master, Fortress victim) {
        OrbFight f = EmpressKit.Pivot("Fight", stage, Vector3.zero).gameObject.AddComponent<OrbFight>();
        f.song = song; f.place = place; f.master = master; f.victim = victim;
        f.prey = new OrbRunner(f, victim);
        return f;
    }

    // ------------------------------------------------------------------ their powers
    public bool Allowed => !over && song.T > Control + 0.8f && song.T < LoversSong.End - 3f;
    public float Waiting(int i) { return Mathf.Clamp01(wait[i] / Cooldown[i]); }
    public bool Ready(int i) { return Allowed && wait[i] <= 0f && (master.IsHuman || song.T > busy && !prey.held); }      // only the bot leaves room between them

    public bool Use(int i) {
        if (i < 0 || i > 3 || !Ready(i)) return false;
        float t = song.T;
        OrbThreat h = i == 0 ? OrbWaltz.New(t) : i == 1 ? OrbCradle.New(t) : i == 2 ? OrbHearts.New(t, t > LoversSong.Again ? 4 : 3) : (OrbThreat)OrbArrow.New(t);
        busy = i == 0 ? t + 1.6f : i == 1 ? t + 2.2f : h.gone;
        Send(h);
        float at = t, long_ = i == 3 ? h.from - t : 0.9f;
        if (i == 3) {
            drawn = t + long_;
            place.pair.Go((float now, out Stance a, out Stance b) => LoversDance.Bow(Mathf.Clamp01((now - at) / long_) * (now > at + long_ ? 0f : 1f), 18f, out a, out b));
            if (bow == null) { bow = LoversArms.GreatBow(place.pair.transform); LoversArms.Hold(bow, 18f); }
            bow.gameObject.SetActive(true);
        } else if (t > drawn) {                              // whoever draws a bow has no hand free: the rest comes without a gesture
            if (bow != null) bow.gameObject.SetActive(false);
            place.pair.Go((float now, out Stance a, out Stance b) => LoversDance.Fling(Mathf.Clamp01((now - at) / long_), 10f, out a, out b));
        }
        rest = Mathf.Max(t + long_, drawn) + 0.7f;
        wait[i] = Cooldown[i];
        last = i;
        Cast?.Invoke(i);
        return true;
    }

    void Send(OrbThreat h) { h.fight = this; h.blind = prey.Overlooks(); h.Build(); threats.Add(h); }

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
        think = Random.Range(0.5f, 1.1f);
        int first = Random.Range(0, 4);
        for (int i = 0; i < 4; i++) { int n = (first + i) % 4; if (n != last && Use(n)) return; }
    }

    // ------------------------------------------------------------------ every frame
    void Update() {
        float t = song.T, dt = song.Dt;
        if (dt <= 0f) return;
        if (Allowed) {
            Hands(dt);
            if (t > star) { star = t + (t > LoversSong.Again ? 1.7f : t > LoversSong.Hush ? 3.4f : 2.7f); Send(FallingStar.New(t)); }
        }
        if (rest > 0f && bow != null) LoversArms.Nock(bow, t < drawn);
        if (rest > 0f && t > rest) { rest = 0f; place.pair.Go(LoversDance.Round); if (bow != null) bow.gameObject.SetActive(false); }
        for (int i = threats.Count - 1; i >= 0; i--) { threats[i].Tick(t, dt); if (t > threats[i].gone) { threats[i].End(); threats.RemoveAt(i); } }
        if (!over && t > Control) prey.Run(t, dt);
        FxLayers.Glow.Emit(CathedralKit.Origin + (Vector3)(prey.Eye + prey.Above * 0.85f) + Vector3.forward * 0.7f, Vector3.zero, 3.4f, 0.05f, new Color(0.85f, 0.85f, 1f) * 0.3f);       // so that they are found at a glance
        OrbPlace.Orb on = place.orbs[prey.s.o], next = place.orbs[Mathf.Min(prey.s.o + 1, place.orbs.Count - 1)];
        Vector2 want = prey.Eye * 0.55f + on.c * 0.45f + Vector2.ClampMagnitude(next.c - on.c, 5f) * 0.45f;
        pan = Vector2.Lerp(pan, want, 1f - Mathf.Exp(-4.5f * dt));
        Vector2 off = prey.Eye - pan;                         // whatever happens, whoever runs is in the picture
        pan += new Vector2(off.x - Mathf.Clamp(off.x, -7.5f, 7.5f), off.y - Mathf.Clamp(off.y, -3.6f, 3.6f));
        place.Dance(t, dt, pan);
    }

    // ------------------------------------------------------------------ the picture, and what happens to whoever runs
    public void Dust(Vector2 at, int n) { for (int i = 0; i < n; i++) FxLayers.Dust.Emit(CathedralKit.Origin + new Vector3(at.x, at.y, -0.5f) + (Vector3)Random.insideUnitCircle * 0.35f, Random.insideUnitCircle * 1.4f, Random.Range(0.25f, 0.5f), 0.5f, new Color(0.8f, 0.78f, 0.95f, 0.5f)); }

    public void Burst(Vector2 at, float size, Color c) {
        Vector3 p = CathedralKit.Origin + new Vector3(at.x, at.y, -1f);
        FxLayers.Flash.Emit(p, Vector3.zero, size * 3.4f, 0.14f, c);
        FxLayers.Shock.Emit(p, Vector3.zero, size * 5f, 0.32f, c);
        LoversWeapons.Stars(p, Mathf.RoundToInt(18 * size), 6f, c * 0.8f);
    }

    public void Damage(float amount) {
        Hits++;
        Taken += amount;
        victim.commander.shield = null;                      // what protects outside does not reach in here
        victim.commander.ApplyDamage(new DamageInfo(amount, DamageType.Magic, victim.commander.AimPoint, master));
        SFX.Play(SoundId.Hurt, prey.World, 0.8f);
        VFX.ScreenFlash(new Color(0.8f, 0.05f, 0.2f, 0.24f), 0.28f);
        CathedralText.Spawn(CathedralKit.Origin + (Vector3)(prey.Eye + prey.Above * 2.2f), "-" + Mathf.RoundToInt(amount), new Color(1f, 0.4f, 0.5f), 1.1f);
        if (!victim.CommanderAlive) over = true;
    }

    public void Hurt(float amount, OrbThreat by) {
        Damage(amount);
        cam.Shake(0.4f);
        cam.Roll(Random.value < 0.5f ? 2.4f : -2.4f);
        VFX.Sparks(prey.World + (Vector3)prey.Above, LoversKit.Rose, 14);
    }

    public void Fell() {
        if (over) return;
        Falls++;
        Burst(prey.Local, 1.3f, LoversKit.Silver);
        LoversSounds.Play(LoversSounds.Whoosh, null, 0.7f, 1.3f);
        cam.Shake(0.5f);
        prey.Throw(song.T);
        Damage(Sucked);
    }

    public void Clear() { foreach (OrbThreat h in threats) h.End(); threats.Clear(); }
}
