using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// What they do together (LoversTitan). Each is a figure of their dance (TitanActs.Run: the turn waits), then the blow.
//   Waltz        he turns her out, and a couple of light flies from her hand and dances through the castle
//   Cradle Moon  the old man in the moon, on his back, takes a piece of the castle on his lap
//   Two Hearts   his and hers over the enemy; four beats
//   One Bow      both draw it; the arrow goes through everything there is
static class LoversTitanWeapons {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register() {
        WeaponFactory.Register(WeaponId.Waltz, (f, d, at, v) => Throw<WaltzCouple>(f, d, at, v, g => LoversArms.Couple(g, Vector3.down * 0.6f, 1.3f, TwinsKit.SilverLight, TwinsKit.GoldLight), LoversSounds.Waltz), p => LoversWeapons.Picture(p, WeaponId.Waltz));
        WeaponFactory.Register(WeaponId.Cradle, (f, d, at, v) => Throw<CradleMoon>(f, d, at, v, g => LoversKit.Aydede(g, Vector3.zero, 1f), LoversSounds.Lullaby), p => LoversWeapons.Picture(p, WeaponId.Cradle));
        WeaponFactory.Register(WeaponId.TwoHearts, TwoHearts.Fire, p => LoversWeapons.Picture(p, WeaponId.TwoHearts));
        WeaponFactory.Register(WeaponId.OneBow, OneArrow.Fire, p => LoversWeapons.Picture(p, WeaponId.OneBow));
    }

    public static float Up(Vector3 v) { return Mathf.Atan2(v.y, Mathf.Abs(v.x)) * Mathf.Rad2Deg; }

    // Out of the turn: what lay between them leaves her hand.
    static void Throw<T>(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity, System.Action<Transform> build, AudioClip sound) where T : Projectile {
        TitanActs.Run<LoversTitan>(owner, t => Act(t));
        IEnumerator Act(LoversTitan t) {
            const float Whole = 1.05f, Loose = 0.8f;
            float up = Mathf.Clamp(Up(velocity), -30f, 70f);
            Transform thing = EmpressKit.Pivot("In her hand", null, t.Hand);
            build(thing);
            ModelKit.SetLayer(thing.gameObject, Layers.Effect);
            t.Dance((float s, out Stance a, out Stance b) => LoversDance.Fling(Mathf.Clamp01(s / Whole), up, out a, out b));
            LoversSounds.Play(sound, origin, 0.8f);
            yield return TitanActs.Over(Whole * Loose, k => {
                thing.position = k < 0.86f ? t.Hand : Vector3.Lerp(t.Hand, origin, (k - 0.86f) / 0.14f);
                thing.localScale = new Vector3(owner.Facing, 1f, 1f) * Fighter.Ease(k);
                thing.Rotate(0f, 500f * Time.deltaTime, 0f);
                if (Random.value < 0.7f) FxLayers.Star.Emit(thing.position + (Vector3)Random.insideUnitCircle * 1.6f, Vector3.zero, Random.Range(0.2f, 0.5f), 0.6f, Random.value < 0.5f ? LoversKit.SilverHdr * 0.5f : LoversKit.GoldHdr * 0.45f);
            });
            Object.Destroy(thing.gameObject);
            LoversSounds.Play(LoversSounds.Whoosh, origin, 0.7f);
            WeaponFactory.Spawn<T>(def.title, owner, def, origin, velocity);
            if (BattleCamera.I != null) BattleCamera.I.FollowShot();
            yield return new WaitForSeconds(Whole * (1f - Loose) + 0.2f);
        }
    }
}

// One, two, three.
public class WaltzCouple : LoversDeed {
    const float OnCommander = 6.5f, Way = 7.5f, Tall = 3.4f, Beat = 0.2f;
    const int Beats = 9;

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 13f;
        thing = EmpressKit.Pivot("Two", transform, Vector3.zero);
        LoversArms.Couple(thing, Vector3.down * 0.9f, 1.8f, TwinsKit.SilverLight, TwinsKit.GoldLight);
        SphereCollider c = gameObject.AddComponent<SphereCollider>();
        c.radius = 0.75f;
        AddBody(4f, velocity);
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
        VFX.Trail(transform, LoversKit.SilverHdr * 0.4f, 1.6f, 0.4f);
    }

    void Update() { if (!at) thing.localRotation = Quaternion.Euler(0f, -500f * age, 0f); }

    protected override IEnumerator Act(Vector3 p) {
        Vector3 from = transform.position, go = new Vector3(travelDir, 0f, 0f);
        Look(from + go * Way * 0.5f + Vector3.up, 27f, 0.5f);
        LoversSounds.Play(LoversSounds.Waltz, p, 1f, 1.3f);
        int beat = -1, hurt = 0;
        for (float t = 0f; t < Beats * Beat; ) {
            t += Time.fixedDeltaTime;
            float b = t / Beat, k = Mathf.Clamp01(t / (Beats * Beat));
            Vector3 c = from + go * Way * k + Vector3.up * (0.55f * Mathf.Sin(b * Mathf.PI * 2f / 3f));
            if (c.y < World.WaterY + 1f) c.y = World.WaterY + 1f;
            transform.position = c;
            thing.localScale = Vector3.one * Mathf.Lerp(1f, Tall / 1.8f, Mathf.Clamp01(t / 0.25f));
            thing.localRotation = Quaternion.Euler(0f, -620f * t, 7f * Mathf.Sin(b * Mathf.PI * 2f / 3f));
            float a = t * 13f;
            for (int s = 0; s < 2; s++) { Vector3 rim = new Vector3(Mathf.Cos(a + s * Mathf.PI), 0.55f * Mathf.Sin(a + s * Mathf.PI), 0f) * def.radius; FxLayers.Star.Emit(EmpressKit.Front(c + rim), Vector3.zero, Random.Range(0.35f, 0.7f), 0.6f, s == 0 ? LoversKit.SilverHdr * 0.6f : LoversKit.GoldHdr * 0.55f); }
            FxLayers.Glow.Emit(EmpressKit.Front(c), Vector3.zero, 5f, 0.06f, new Color(0.8f, 0.78f, 1f) * 0.5f);
            if ((int)b != beat && (int)b < Beats) {
                beat = (int)b;
                bool one = beat % 3 == 0;
                LoversSounds.Play(LoversSounds.Stamp, c, one ? 0.9f : 0.45f, one ? 0.95f : 1.3f);
                BattleCamera.Shake(one ? 0.3f : 0.12f);
                FxLayers.Shock.Emit(EmpressKit.Front(c), Vector3.zero, one ? def.radius * 3f : def.radius * 2f, 0.32f, one ? LoversKit.Gold : LoversKit.Silver);
                foreach (Component it in EclipseWeapons.In(c, def.radius, owner)) {
                    Vector3 d = it.transform.position - c;
                    d.z = 0f;
                    bool man = it is Commander;
                    if (man && (!one || hurt++ >= 3)) continue;
                    Vector3 side = new Vector3(d.y, -d.x, 0f).normalized;                    // whirled round, not blown away
                    Hit(it, man ? OnCommander : def.damage * (one ? 1.4f : 0.7f), DamageType.Magic, it.transform.position, owner, man ? go * 1.5f : (side * 0.8f + d.normalized * 0.4f + Vector3.up * 0.5f) * def.force);
                }
            }
            yield return new WaitForFixedUpdate();
        }
        Vector3 end = transform.position;
        LoversSounds.Play(LoversSounds.Shine, end, 0.8f, 1.2f);                                  // a bow, and they are gone
        for (float t = 0f; t < 0.25f; t += Time.deltaTime) { float k = t / 0.25f; thing.localScale = new Vector3(1f - k, 1f + k, 1f - k) * Tall / 1.8f; yield return null; }
        LoversWeapons.Stars(end, 40, 8f, LoversKit.SilverHdr * 0.6f);
        LoversWeapons.Petals(end, 16, 4f, LoversKit.RoseHdr * 0.4f);
        Finish(true);
    }
}

public class CradleMoon : LoversDeed {
    const float OnCommander = 20f, R = 3.1f, High = 6f;

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 13f;
        thing = EmpressKit.Pivot("Moon", transform, Vector3.zero);
        LoversKit.Aydede(thing, Vector3.zero, 1.1f);
        SphereCollider c = gameObject.AddComponent<SphereCollider>();
        c.radius = 0.9f;
        AddBody(5f, velocity);
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
        VFX.Trail(transform, LoversKit.SilverHdr * 0.4f, 1.6f, 0.5f);
    }

    void Update() { if (!at) thing.localRotation = Quaternion.Euler(0f, 0f, -260f * travelDir * age); }

    protected override IEnumerator Act(Vector3 p) {
        Vector3 low = new Vector3(p.x + travelDir * 0.9f, Mathf.Max(p.y - 0.4f, World.WaterY + 1.4f), 0f), top = low + Vector3.up * High;
        Look(low + Vector3.up * High * 0.5f, 30f, 0.6f);
        LoversSounds.Play(LoversSounds.Lullaby, p, 1f);
        Quaternion was = thing.localRotation;
        Vector3 from = transform.position;
        for (float t = 0f; t < 0.32f; t += Time.deltaTime) {                                     // he grows and lies down on his back
            float k = Fighter.Ease(t / 0.32f);
            transform.position = Vector3.Lerp(from, low + Vector3.down * 0.6f, k) + Vector3.back * 1.7f * k;
            thing.localScale = Vector3.one * Mathf.Lerp(1f, R / 1.1f, k);
            thing.localRotation = Quaternion.Slerp(was, Quaternion.Euler(0f, 0f, -90f), k);
            yield return null;
        }
        List<Rigidbody> cargo = new List<Rigidbody>();
        List<Vector3> place = new List<Vector3>();
        foreach (Component it in EclipseWeapons.In(low + Vector3.up * 0.3f, def.radius, owner)) {
            if (it is Commander) { Hit(it, OnCommander, DamageType.Impact, it.transform.position, owner, new Vector3(-travelDir, 2f, 0f)); continue; }
            Rigidbody r = ((Block)it).rb;
            if (r == null || r.isKinematic) continue;
            Vector3 d = r.worldCenterOfMass - low;
            cargo.Add(r);
            place.Add(new Vector3(Mathf.Clamp(d.x, -1.7f, 1.7f) * 0.8f, Mathf.Clamp(d.y, -0.6f, 2.4f) * 0.8f + 0.5f, 0f));
        }
        LoversSounds.Play(LoversSounds.Crash, p, 0.7f, 0.8f);
        BattleCamera.Shake(0.3f);
        VFX.Dust(low, 1.6f);
        const float Lift = 0.75f, Rock = 1.7f, Tip = 0.42f;
        float beat = 0f;
        for (float t = 0f; t < Lift + Rock + Tip; ) {
            float dt = Time.fixedDeltaTime;
            t += dt;
            float up = Mathf.SmoothStep(0f, 1f, t / Lift), rock = Mathf.Clamp01((t - Lift) / Rock), tip = Mathf.Clamp01((t - Lift - Rock) / Tip);
            float a = 27f * Mathf.Sin(rock * 2f * 2f * Mathf.PI) - travelDir * 125f * tip * tip;
            Vector3 c = Vector3.Lerp(low, top, up);
            Quaternion q = Quaternion.Euler(0f, 0f, a);
            transform.position = c + q * Vector3.down * 0.6f + Vector3.back * 1.7f;
            thing.localRotation = q * Quaternion.Euler(0f, 0f, -90f);
            if (tip < 0.75f) for (int i = 0; i < cargo.Count; i++) {
                Rigidbody r = cargo[i];
                if (r == null || r.isKinematic) continue;
                r.linearVelocity = Vector3.ClampMagnitude((c + q * place[i] - r.worldCenterOfMass) * 11f, 17f);
                r.angularVelocity *= 0.9f;
            }
            if (rock > 0f && t > beat) { beat = t + Rock / 4f; LoversSounds.Play(LoversSounds.Chime, c, 0.45f, 0.8f); }
            if (Random.value < 0.35f) FxLayers.Star.Emit(EmpressKit.Front(c) + (Vector3)Random.insideUnitCircle * R, Vector3.up * 0.5f, Random.Range(0.15f, 0.4f), 0.9f, LoversKit.SilverHdr * 0.5f);
            yield return new WaitForFixedUpdate();
        }
        foreach (Rigidbody r in cargo) if (r != null && !r.isKinematic) r.linearVelocity = new Vector3(travelDir * Random.Range(1f, 3.5f), -15f, 0f);
        LoversSounds.Play(LoversSounds.Whoosh, top, 0.8f, 0.8f);
        Quaternion last = thing.localRotation;
        for (float t = 0f; t < 0.5f; t += Time.deltaTime) { float k = t / 0.5f; thing.localScale = Vector3.one * R / 1.1f * (1f - k * k); thing.localRotation = last; transform.position += Vector3.up * 5f * Time.deltaTime; yield return null; }
        thing.gameObject.SetActive(false);
        Vector3 fell = low;
        int n = 0;
        foreach (Rigidbody r in cargo) if (r != null) {
            if (n++ == 0) fell = r.worldCenterOfMass;
            EclipseWeapons.Strike(r, def.damage * 1.2f, DamageType.Crush, r.worldCenterOfMass, owner);
        }
        if (n > 0) Explosion.Create(fell, def.radius, def.damage, def.force, owner, DamageType.Crush, BlastStyle.Small, 0.2f, true, 0.12f);
        LoversSounds.Play(LoversSounds.Crash, fell, 1f);
        Finish(true);
    }
}

public static class TwoHearts {
    const float OnCommander = 6f, Beat = 0.62f;

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) { TitanActs.Run<LoversTitan>(owner, t => Act(t, owner, def, origin, velocity)); }

    static Transform Make(Color c, Color glow, float turn) {
        Transform t = EmpressKit.Pivot("Heart", null, Vector3.zero);
        LoversKit.Part(t, LoversArms.Heart(), Vector3.zero, Vector3.one, Mats.Emissive(c, glow, 0.6f), new Vector3(0f, 0f, turn));
        ModelKit.SetLayer(t.gameObject, Layers.Effect);
        return t;
    }

    static IEnumerator Act(LoversTitan t, Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) {
        float up = Mathf.Clamp(LoversTitanWeapons.Up(velocity), -30f, 70f), R = def.radius, F = owner.Facing;
        Vector3 land = TitanActs.Landing(owner, origin, velocity, def.gravityScale) + new Vector3(F * 1.6f, 0.4f, 0f);
        Transform hers = Make(new Color(0.72f, 0.82f, 1f), new Color(0.3f, 0.42f, 0.9f), 10f), his = Make(new Color(1f, 0.42f, 0.5f), new Color(0.8f, 0.1f, 0.24f), -10f);
        t.Dance((float s, out Stance a, out Stance b) => LoversDance.Fling(Mathf.Clamp01(s / 1.05f), up, out a, out b));
        yield return TitanActs.Over(0.84f, k => {
            hers.position = t.Hand; his.position = t.HisHand;
            hers.localScale = his.localScale = Vector3.one * 0.7f * Fighter.Ease(k) * (1f + 0.15f * Mathf.Max(0f, Mathf.Sin(k * 14f)));
        });
        LoversSounds.Play(LoversSounds.Whoosh, origin, 0.7f);
        TitanActs.Look(land + Vector3.up * 1.5f, 32f, 0.8f);
        Vector3 a0 = hers.position, b0 = his.position, left = land + new Vector3(-F * R, 1.2f, -2.2f), right = land + new Vector3(F * R, 1.2f, -2.2f);
        yield return TitanActs.Over(0.85f, k => {
            float e = Fighter.Ease(k);
            hers.position = Vector3.Lerp(a0, left, e) + Vector3.up * 5f * Mathf.Sin(k * Mathf.PI);
            his.position = Vector3.Lerp(b0, right, e) + Vector3.up * 8f * Mathf.Sin(k * Mathf.PI);
            hers.localScale = his.localScale = Vector3.one * Mathf.Lerp(0.7f, 1.35f, e);
            FxLayers.Star.Emit(hers.position, Vector3.zero, 0.5f, 0.5f, LoversKit.SilverHdr * 0.5f); FxLayers.Star.Emit(his.position, Vector3.zero, 0.5f, 0.5f, LoversKit.RoseHdr * 0.5f);
        });
        for (int n = 0; n < 4; n++) {
            bool mine = n == 0 || n >= 2, yours = n >= 1, last = n == 3;
            // first they pull, one after the other; then both, and at the end both push
            foreach (Component it in EclipseWeapons.In(land, R, owner)) {
                Vector3 p = it.transform.position, d = p - land;
                d.z = 0f;
                Vector3 dir = last ? d.normalized + Vector3.up * 0.35f : n == 2 ? -d.normalized + Vector3.up * 0.2f : new Vector3(mine ? -F : F, 0.45f, 0f);
                bool man = it is Commander;
                EclipseWeapons.Strike(it, man ? OnCommander : def.damage * (last ? 1.6f : 1f), DamageType.Magic, p, owner, dir * (man ? 1.6f : def.force * (last ? 1.3f : 0.8f)));
            }
            LoversSounds.Play(LoversSounds.Heart, land, 1f, last ? 0.85f : 1f);
            BattleCamera.Shake(last ? 0.6f : 0.3f);
            if (mine) FxLayers.Shock.Emit(hers.position, Vector3.zero, 9f, 0.4f, LoversKit.Silver);
            if (yours) FxLayers.Shock.Emit(his.position, Vector3.zero, 9f, 0.4f, LoversKit.Rose);
            if (n >= 2) FxLayers.Shock.Emit(EmpressKit.Front(land), Vector3.zero, R * 3f, 0.5f, LoversKit.Rose);
            if (last) { LoversWeapons.Petals(land, 40, 7f, LoversKit.RoseHdr * 0.5f); LoversWeapons.Stars(land, 24, 8f, LoversKit.SilverHdr * 0.5f); FxLayers.Flash.Emit(EmpressKit.Front(land), Vector3.zero, 9f, 0.25f, new Color(1f, 0.75f, 0.82f)); TimeFX.SlowMo(0.3f, 0.12f); }
            yield return TitanActs.Over(last ? 0.45f : Beat, k => {
                float pulse = 1.35f * (1f + 0.45f * Mathf.Exp(-k * 7f)), near = n >= 2 ? Mathf.SmoothStep(0f, 0.55f, k) : 0f;
                hers.localScale = Vector3.one * (mine ? pulse : 1.35f) * (last ? 1f - k : 1f);
                his.localScale = Vector3.one * (yours ? pulse : 1.35f) * (last ? 1f - k : 1f);
                hers.position = Vector3.Lerp(left, land + new Vector3(0f, 1.2f, -2.2f), last ? 0.55f + 0.45f * k : near); his.position = Vector3.Lerp(right, land + new Vector3(0f, 1.2f, -2.2f), last ? 0.55f + 0.45f * k : near);
            });
        }
        Object.Destroy(hers.gameObject);
        Object.Destroy(his.gameObject);
        yield return new WaitForSeconds(0.25f);
    }
}

public class OneArrow : Projectile {
    const float OnCommander = 32f, Drawn = 1.15f, Hold = 0.25f;
    readonly HashSet<Component> pierced = new HashSet<Component>();
    Transform arrow;
    int through;
    public override bool CanActivate => false;

    static Transform Arrow(Transform parent, float s) {
        Transform t = EmpressKit.Pivot("Arrow", parent, Vector3.zero);
        t.localScale = Vector3.one * s;
        EmpressKit.Rod(t, new Vector3(-2.4f, 0f, 0f), new Vector3(0.4f, 0f, 0f), 0.07f, 0.07f, TwinsKit.SilverLight);
        LoversKit.Part(t, LoversKit.Star5(), new Vector3(0.6f, 0f, 0f), Vector3.one * 0.55f, TwinsKit.GoldLight, new Vector3(0f, 0f, -90f));
        for (int i = 0; i < 3; i++) LoversKit.Part(t, LoversArms.Heart(), new Vector3(-2.2f + 0.35f * i, 0f, 0f), new Vector3(0.24f, 0.24f, 0.2f), Mats.Emissive(new Color(1f, 0.42f, 0.5f), new Color(0.8f, 0.1f, 0.24f), 0.6f), new Vector3(0f, 0f, -90f));
        return t;
    }

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) { TitanActs.Run<LoversTitan>(owner, t => Act(t, owner, def, origin, velocity)); }

    static IEnumerator Act(LoversTitan t, Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) {
        float up = Mathf.Clamp(LoversTitanWeapons.Up(velocity), -30f, 70f);
        t.Bow(true, up);
        t.Dance((float s, out Stance a, out Stance b) => LoversDance.Bow(s < Drawn + Hold ? Fighter.Ease(Mathf.Clamp01(s / Drawn)) : 0f, up, out a, out b));
        LoversSounds.Play(LoversSounds.Draw, origin, 1f);
        yield return TitanActs.Over(Drawn + Hold, k => {
            Vector3 d = (Vector3)Random.insideUnitCircle.normalized * Random.Range(2f, 5f);
            FxLayers.Ray.Emit(origin + d, -d * 2.4f, Random.Range(0.15f, 0.3f), 0.35f, Random.value < 0.5f ? LoversKit.Silver : LoversKit.Rose);
            FxLayers.Glow.Emit(origin, Vector3.zero, 1f + 3f * k, 0.06f, new Color(1f, 0.85f, 0.9f) * (0.3f + 0.5f * k));
        });
        t.Loosed();
        LoversSounds.Play(LoversSounds.Loose, origin, 1f);
        BattleCamera.Shake(0.5f);
        FxLayers.Flash.Emit(origin, Vector3.zero, 6f, 0.2f, new Color(1f, 0.92f, 0.95f));
        for (int i = 0; i < 2; i++) FxLayers.Shock.Emit(origin, Vector3.zero, 6f + 5f * i, 0.4f + 0.15f * i, i == 0 ? LoversKit.Silver : LoversKit.Rose);
        WeaponFactory.Spawn<OneArrow>(def.title, owner, def, origin, velocity);
        if (BattleCamera.I != null) BattleCamera.I.FollowShot();
        yield return new WaitForSeconds(0.7f);
    }

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 7f;
        manualVelocity = velocity;
        arrow = Arrow(transform, 1f);
        Turn();
        VFX.Trail(transform, LoversKit.GoldHdr * 0.8f, 1f, 0.5f);
    }

    void Turn() { arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(manualVelocity.y, manualVelocity.x) * Mathf.Rad2Deg); }

    protected override void FixedUpdate() {
        base.FixedUpdate();
        if (finished) return;
        float dt = Time.fixedDeltaTime;
        manualVelocity += Vector3.down * World.Gravity * gravityScale * dt;
        Vector3 a = transform.position, b = a + manualVelocity * dt, dir = manualVelocity.normalized;
        foreach (Collider c in Physics.OverlapCapsule(a, b, 0.55f, Layers.BlockMask | Layers.CommanderMask, QueryTriggerInteraction.Ignore)) {
            if (ProfessorKit.Own(c, owner)) continue;
            Commander man = c.GetComponentInParent<Commander>();
            Component it = man != null ? man : (Component)c.GetComponentInParent<Block>();
            if (it == null || !pierced.Add(it)) continue;
            if (through++ == 0) { RaiseImpact(b); TimeFX.SlowMo(0.25f, 0.1f); BattleCamera.Shake(0.6f); }
            Vector3 p = it.transform.position;
            Hit(it, man != null ? OnCommander : def.damage, DamageType.Pierce, p, owner, dir * (man != null ? 2.5f : def.force));
            VFX.Sparks(p, LoversKit.GoldHdr, 7);
            FxLayers.Shock.Emit(EmpressKit.Front(b), Vector3.zero, 4.5f, 0.35f, through % 2 == 0 ? LoversKit.Silver : LoversKit.Rose);
            if (through % 2 == 1) Explosion.Create(b, def.radius, def.damage * 0.45f, def.force * 0.7f, owner, DamageType.Magic, BlastStyle.Holy, 0.2f, false, 0f);
        }
        transform.position = b;
        Turn();
        FxLayers.Ember.Emit(b + (Vector3)Random.insideUnitCircle * 0.4f, -manualVelocity * 0.05f, Random.Range(0.15f, 0.35f), 0.9f, LoversKit.RoseHdr * 0.5f);
        FxLayers.Star.Emit(b + (Vector3)Random.insideUnitCircle * 0.3f, Vector3.zero, Random.Range(0.2f, 0.5f), 0.8f, LoversKit.GoldHdr * 0.5f);
        if (b.y > World.WaterY) return;
        if (Battleground.I == null) VFX.Splash(b, 1.6f);
        LoversWeapons.Petals(b, 24, 5f, LoversKit.RoseHdr * 0.5f);
        LoversSounds.Play(LoversSounds.Chime, b, 0.7f);
        Finish(true);
    }
}
