using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The Twins' four weapons, two for each of them.
//   Sun Wheel      a wheel of gold with the rays for teeth: lands, saws through what stands in front of it, bursts
//   Burning Glass  a lens as wide as a tower; the point of light under it walks over the castle
//   Crescent       the new moon as a blade: through the castle, round behind it, through it again and home into her hand
//   Spring Tide    the moon lifts the sea behind the enemy and lets it run through him
static class TwinsWeapons {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register() {
        WeaponFactory.Register(WeaponId.SunWheel, SunWheel.Fire, SunWheel.Model);
        WeaponFactory.Register(WeaponId.BurningGlass, BurningGlass.Fire, BurningGlass.Model);
        WeaponFactory.Register(WeaponId.Crescent, CrescentShot.Fire, CrescentShot.Model);
        WeaponFactory.Register(WeaponId.SpringTide, SpringTide.Fire, SpringTide.Model);
    }
}

public class SunWheel : Projectile {
    const float R = 0.78f, OnCommander = 27f, Speed = 8.5f, Far = 8f;
    const int Bites = 7;
    Transform wheel;
    bool rolling;
    float spin = -520f;
    public override bool CanActivate => false;

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) {
        TwinsSounds.Play(TwinsSounds.Gold, origin, 0.9f);
        WeaponFactory.Spawn<SunWheel>("Sun wheel", owner, def, origin, velocity);
    }

    public static GameObject Model(Transform parent) { GameObject root = ModelKit.Root("Sun wheel", parent); Build(root.transform, 0.62f); return root; }

    // Two hoops, twelve spokes that go on through the rim as teeth, and a small sun for a hub.
    static Transform Build(Transform parent, float r) {
        Transform t = EmpressKit.Pivot("Wheel", parent, Vector3.zero);
        t.localScale = Vector3.one * r;
        Material gold = TwinsKit.GoldMetal, light = TwinsKit.GoldLight;
        ModelKit.MeshPart(t, TwinsKit.Hoop(0.07f), Vector3.zero, Vector3.one * 0.86f, gold);
        ModelKit.MeshPart(t, TwinsKit.Hoop(0.045f), Vector3.zero, Vector3.one * 0.52f, light);
        ModelKit.MeshPart(t, WorldMeshes.Ball(0.26f), Vector3.zero, new Vector3(1f, 1f, 0.7f), light);
        for (int i = 0; i < 12; i++) {
            float a = i * Mathf.PI / 6f;
            Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            EmpressKit.Rod(t, d * 0.2f, d * 0.86f, 0.035f, 0.05f, gold);
            ModelKit.MeshPart(t, MeshKit.Cone(4, 0.12f, i % 2 == 0 ? 0.36f : 0.24f), d * 0.88f, Vector3.one, i % 2 == 0 ? light : gold, new Vector3(0f, 0f, i * 30f - 90f));
        }
        return t;
    }

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 12f;
        wheel = Build(transform, R);
        SphereCollider c = gameObject.AddComponent<SphereCollider>();
        c.radius = R * 0.8f;
        AddBody(3f, velocity);
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
        VFX.Trail(transform, TwinsKit.Gold, 0.8f, 0.35f);
    }

    void Update() {
        if (wheel != null) wheel.Rotate(0f, 0f, spin * travelDir * Time.deltaTime);
        if (Random.value < Time.deltaTime * 40f) FxLayers.Ember.Emit(EmpressKit.Front(transform.position) + (Vector3)Random.insideUnitCircle * R, Vector3.zero, Random.Range(0.1f, 0.28f), 0.6f, TwinsKit.GoldHdr * 0.5f);
    }

    void OnCollisionEnter(Collision c) {
        if (finished || rolling) return;
        rolling = true;
        Vector3 p = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
        RaiseImpact(p);
        Halt();
        StartCoroutine(Roll());
    }

    IEnumerator Roll() {
        spin = -1300f;
        HashSet<Component> bitten = new HashSet<Component>();
        Vector3 p = transform.position;
        float gone = 0f, fall = 0f, hold = 0f;
        int bites = 0;
        while (gone < Far && bites < Bites && p.y > World.WaterY + 0.3f) {
            float dt = Time.fixedDeltaTime;
            hold -= dt;
            Collider next = null;                            // the nearest thing it has not been through yet
            float best = 99f;
            if (hold <= 0f) foreach (Collider x in Physics.OverlapSphere(p + Vector3.right * travelDir * 0.35f, R * 1.1f, Layers.BlockMask | Layers.CommanderMask, QueryTriggerInteraction.Ignore)) {
                Component c = IsOwnTeam(x) ? null : Thing(x);
                float far = c == null || bitten.Contains(c) ? 99f : (x.ClosestPoint(p) - p).sqrMagnitude;
                if (far < best) { best = far; next = x; }
            }
            if (next != null) {
                Component it = Thing(next);
                Commander man = it as Commander;
                bitten.Add(it);
                Vector3 at = next.ClosestPoint(p);
                Hit(it, man != null ? OnCommander : def.damage, man != null ? DamageType.Fire : DamageType.Pierce, at, owner, Vector3.right * travelDir * (man != null ? 5f : 9f));      // a saw: fire alone does next to nothing to stone
                bites = man != null ? Bites : bites + 1;
                hold = 0.1f;                                 // it has to work for it
                TwinsSounds.Play(TwinsSounds.Saw, at, 0.8f, Random.Range(0.9f, 1.15f));
                BattleCamera.Shake(0.14f);
                for (int i = 0; i < 16; i++) FxLayers.Spark.Emit(EmpressKit.Front(at), new Vector3(-travelDir * Random.Range(2f, 11f), Random.Range(1f, 10f), 0f), Random.Range(0.08f, 0.2f), 0.5f, TwinsKit.GoldHdr);
            }
            float floor = Floor(p);
            fall = p.y - floor > 0.05f ? fall - World.Gravity * dt : 0f;
            p.y = Mathf.Max(floor, p.y + fall * dt);
            float step = Speed * (hold > 0f ? 0.4f : 1f) * dt;
            p.x += travelDir * step;
            gone += step;
            transform.position = p;
            yield return new WaitForFixedUpdate();
        }
        if (p.y <= World.WaterY + 0.3f) { VFX.Splash(p, 1.6f); Finish(true); yield break; }
        for (float t = 0f; t < 0.22f; t += Time.deltaTime) { wheel.localScale = Vector3.one * R * (1f + 0.7f * t / 0.22f); yield return null; }
        TwinsSounds.Play(TwinsSounds.Flare, p, 1f);
        FxLayers.Flash.Emit(EmpressKit.Front(p), Vector3.zero, 6f, 0.22f, new Color(1f, 0.85f, 0.5f));
        FxLayers.Shock.Emit(EmpressKit.Front(p), Vector3.zero, 7f, 0.4f, TwinsKit.Gold);
        for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6f; FxLayers.Ray.Emit(EmpressKit.Front(p), new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 7f, 0.3f, 0.35f, TwinsKit.Gold); }
        Explosion.Create(p, def.radius, def.damage * 1.15f, def.force, owner, DamageType.Explosion, BlastStyle.Fire, 0.35f, true, bites >= Bites && Struck(bitten) ? 0f : 0.55f);
        Finish(true);
    }

    static Component Thing(Collider x) { Commander man = x.GetComponentInParent<Commander>(); return man != null ? man : (Component)x.GetComponentInParent<Block>(); }
    static bool Struck(HashSet<Component> s) { foreach (Component c in s) if (c is Commander) return true; return false; }

    // What it can stand on: ground or a roof below its middle, not the wall it is sawing at.
    static float Floor(Vector3 p) {
        float best = World.WaterY;
        foreach (RaycastHit h in Physics.RaycastAll(p, Vector3.down, 40f, Layers.GroundMask | Layers.BlockMask, QueryTriggerInteraction.Ignore)) if (h.point.y > best) best = h.point.y;
        return best + R * 0.95f;
    }
}

public class BurningGlass : Projectile {
    const float High = 7f, Wide = 2.5f, Walk = 2.5f, Reach = 6f, OnCommander = 8f;
    const int Bursts = 9;
    Transform glass;
    LineRenderer above, below;
    bool open;
    public override bool CanActivate => false;

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) {
        TwinsSounds.Play(TwinsSounds.Gold, origin, 0.8f, 1.2f);
        WeaponFactory.Spawn<BurningGlass>("Burning glass", owner, def, origin, velocity);
    }

    public static GameObject Model(Transform parent) {
        GameObject root = ModelKit.Root("Burning glass", parent);
        Transform t = Build(root.transform, 0.5f, 0.85f);
        t.localPosition = new Vector3(0.12f, 0.14f, 0f);
        t.localRotation = Quaternion.Euler(-80f, 0f, 0f) * Quaternion.Euler(0f, 20f, 0f);
        return root;
    }

    // Lies flat (the light goes through it from above): rim with rays, lens, handle towards -x.
    static Transform Build(Transform parent, float r, float full = 0.34f) {
        Transform t = EmpressKit.Pivot("Glass", parent, Vector3.zero);
        t.localScale = Vector3.one * r;
        Material gold = TwinsKit.GoldMetal;
        ModelKit.MeshPart(t, TwinsKit.Hoop(0.075f), Vector3.zero, Vector3.one, gold, new Vector3(90f, 0f, 0f));
        ModelKit.MeshPart(t, WorldMeshes.Ball(0.98f), Vector3.zero, new Vector3(1f, 0.14f, 1f), Mats.Transparent(new Color(1f, 0.93f, 0.72f, full), 0.97f));
        for (int i = 0; i < 16; i++) {
            float a = i * Mathf.PI / 8f + 0.196f;
            Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            ModelKit.MeshPart(t, MeshKit.Cone(4, 0.07f, i % 2 == 0 ? 0.3f : 0.18f), d * 1.04f, Vector3.one, i % 2 == 0 ? TwinsKit.GoldLight : gold).transform.localRotation = Quaternion.FromToRotation(Vector3.up, d);
        }
        EmpressKit.Rod(t, new Vector3(-1.05f, 0f, 0f), new Vector3(-1.4f, 0f, 0f), 0.06f, 0.09f, gold);
        EmpressKit.Rod(t, new Vector3(-1.4f, 0f, 0f), new Vector3(-2.35f, 0f, 0f), 0.09f, 0.11f, Mats.Lit(new Color(0.97f, 0.93f, 0.84f), 0.6f));
        ModelKit.MeshPart(t, WorldMeshes.Ball(0.14f), new Vector3(-2.42f, 0f, 0f), Vector3.one, gold);
        return t;
    }

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 12f;
        ModelKit.MeshPart(transform, WorldMeshes.Ball(0.2f), Vector3.zero, Vector3.one, TwinsKit.GoldLight);
        SphereCollider c = gameObject.AddComponent<SphereCollider>();
        c.radius = 0.25f;
        AddBody(1.4f, velocity);
        VFX.Trail(transform, TwinsKit.GoldHdr * 0.6f, 0.4f, 0.4f);
    }

    void OnCollisionEnter(Collision c) {
        if (finished || open) return;
        open = true;
        Vector3 p = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
        RaiseImpact(p);
        Halt();
        foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        StartCoroutine(Burn(p));
    }

    LineRenderer Beam(string name) {
        LineRenderer l = new GameObject(name).AddComponent<LineRenderer>();
        l.transform.SetParent(transform, false);
        l.sharedMaterial = FxAssets.Additive(FxAssets.Beam, 1.4f);
        l.positionCount = 2;
        l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return l;
    }

    void Shine(LineRenderer l, Vector3 a, Vector3 b, float wa, float wb, float k) {
        a.z = b.z = VFX.FrontZ + 0.2f;
        l.SetPosition(0, a); l.SetPosition(1, b);
        l.startWidth = wa; l.endWidth = wb;
        l.startColor = new Color(1f, 0.82f, 0.45f) * (0.35f * k); l.endColor = new Color(1f, 0.88f, 0.6f) * (l == below ? k : 0.35f * k);
    }

    // She holds hers up; the great one over there does what hers does.
    IEnumerator Burn(Vector3 p) {
        TwinFigure girl = TwinsKit.Thrower(owner);
        Transform hers = null;
        if (girl != null) { hers = Build(girl.near.Hand, 0.13f); hers.localPosition = new Vector3(0f, -0.3f, 0f); hers.localRotation = Quaternion.Euler(0f, 0f, 90f); ModelKit.SetLayer(hers.gameObject, Layers.Effect); }
        float from = p.x - travelDir * 1.6f, top = p.y + High, next = 0f;
        glass = Build(transform, Wide);
        ModelKit.SetLayer(glass.gameObject, Layers.Effect);
        if (BattleCamera.I != null) BattleCamera.I.Shot(new Vector2(p.x + travelDir * 1.5f, p.y + 3.4f), 32f, 0.8f);
        above = Beam("Sunlight");
        below = Beam("Focus");
        TwinsSounds.Play(TwinsSounds.Lens, p, 1f);
        int done = 0;
        bool man = false;
        Commander foe = EmpressKit.NearestEnemy(owner);
        for (float t = 0f; t < Walk + 0.95f; t += Time.deltaTime) {
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Min(t / 0.45f, (Walk + 0.95f - t) / 0.4f)), w = Mathf.Clamp01((t - 0.5f) / Walk), x = from + travelDir * Reach * w;
            float hit = TwinsKit.Top(x, top - 1f, out Collider what);
            Vector3 lens = new Vector3(Mathf.Lerp(p.x, x, 0.6f), top, 0f), focus = new Vector3(x, hit, 0f);
            TwinsKit.Arm(owner, Mathf.Lerp(128f, 104f, w));
            glass.position = lens + Vector3.up * (1f - k) * 3f;
            glass.localScale = Vector3.one * Wide * k;
            glass.rotation = Quaternion.Euler(-38f + 3f * Mathf.Sin(t * 3f), travelDir > 0 ? 0f : 180f, travelDir * (x - lens.x) * 3f);
            Shine(above, lens + new Vector3(-(x - lens.x) * 1.2f, 16f, 0f), lens, Wide * 1.9f, Wide * 1.9f, k);
            Shine(below, lens, focus, Wide * 1.85f, 0.3f, t > 0.35f ? k : 0f);
            if (t > 0.45f && k > 0.5f) {
                Vector3 f = EmpressKit.Front(focus);
                FxLayers.Glow.Emit(f, Vector3.zero, Random.Range(1f, 1.8f), 0.12f, new Color(1f, 0.85f, 0.55f));
                if (Random.value < 0.5f) FxLayers.Ember.Emit(f, new Vector3(Random.Range(-2f, 2f), Random.Range(2f, 6f), 0f), Random.Range(0.08f, 0.2f), 0.7f, TwinsKit.GoldHdr);
                if (Random.value < 0.25f) FxLayers.Smoke.Emit(f, new Vector3(0f, 1.6f, 0f), Random.Range(0.6f, 1.2f), 1.1f, new Color(0.3f, 0.26f, 0.24f, 0.5f));
            }
            next -= Time.deltaTime;
            if (t > 0.5f && done < Bursts && next <= 0f) {
                next = Walk / Bursts;
                done++;
                if (hit > World.WaterY) {
                    Explosion.Create(focus + Vector3.down * 0.25f, def.radius, def.damage, def.force, owner, DamageType.Fire, BlastStyle.Small, 0.15f, false, 0f);
                    TwinsSounds.Play(TwinsSounds.Saw, focus, 0.35f, 0.6f);
                    VFX.Sparks(focus, TwinsKit.GoldHdr, 8);
                    if (foe != null && foe.IsAlive && (what != null && what.GetComponentInParent<Commander>() == foe || (foe.AimPoint - focus).magnitude < 1.5f)) { Hit(foe, OnCommander, DamageType.Fire, focus, owner, Vector3.zero); man = true; }
                    BattleCamera.Shake(man ? 0.16f : 0.09f);
                    man = false;
                } else FxLayers.Dust.Emit(focus, Vector3.up * 2f, 1.6f, 1f, new Color(1f, 1f, 1f, 0.5f));       // the sea steams
            }
            yield return null;
        }
        if (hers != null) Destroy(hers.gameObject);
        if (owner != null && owner.CommanderAlive) owner.commander.ResetPose();
        Finish(true);
    }
}

public class CrescentShot : Projectile {
    const float Size = 1.05f, Deep = 7.5f, OnCommander = 19f;
    Transform blade;
    bool cutting;
    readonly HashSet<Component> struck = new HashSet<Component>();
    public override bool CanActivate => false;

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) {
        TwinsSounds.Play(TwinsSounds.Silver, origin, 0.9f);
        TwinsSounds.Play(TwinsSounds.Blade, origin, 0.8f);
        WeaponFactory.Spawn<CrescentShot>("Crescent", owner, def, origin, velocity);
    }

    public static GameObject Model(Transform parent) {
        GameObject root = ModelKit.Root("Crescent", parent);
        Transform t = Build(root.transform, 0.72f);
        t.localPosition = new Vector3(-0.12f, 0f, 0f);
        t.localRotation = Quaternion.Euler(0f, 0f, 24f);
        return root;
    }

    static Transform Build(Transform parent, float r) {
        Transform t = EmpressKit.Pivot("Blade", parent, Vector3.zero);
        t.localScale = Vector3.one * r;
        ModelKit.MeshPart(t, TwinsKit.Sickle(), Vector3.zero, Vector3.one, TwinsKit.SilverMetal);
        ModelKit.MeshPart(t, TwinsKit.Sickle(), new Vector3(0.05f, 0f, 0.03f), new Vector3(1.04f, 1.03f, 0.5f), TwinsKit.SilverLight);
        ModelKit.MeshPart(t, WorldMeshes.Star(0.17f, 0.05f), new Vector3(0.1f, 0.1f, -0.02f), Vector3.one, TwinsKit.SilverLight);
        return t;
    }

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 11f;
        blade = Build(transform, Size);
        SphereCollider c = gameObject.AddComponent<SphereCollider>();
        c.radius = 0.55f;
        AddBody(2f, velocity);
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
        VFX.Trail(transform, TwinsKit.Silver, 1.1f, 0.3f);
    }

    void Update() {
        blade.Rotate(0f, 0f, -1050f * travelDir * Time.deltaTime);
        if (Random.value < Time.deltaTime * 30f) FxLayers.Star.Emit(EmpressKit.Front(transform.position) + (Vector3)Random.insideUnitCircle, Vector3.zero, Random.Range(0.15f, 0.4f), 0.5f, TwinsKit.SilverHdr * 0.5f);
    }

    void OnCollisionEnter(Collision c) {
        if (finished || cutting) return;
        cutting = true;
        Vector3 dir = c.relativeVelocity.sqrMagnitude > 1f ? -c.relativeVelocity : Vector3.right * travelDir;
        RaiseImpact(c.contactCount > 0 ? c.GetContact(0).point : transform.position);
        Halt();
        StartCoroutine(Cut(Mathf.Clamp(Mathf.Atan2(dir.y, Mathf.Abs(dir.x)) * Mathf.Rad2Deg, -24f, 8f)));
    }

    // In, round behind, back a little higher, home.
    IEnumerator Cut(float angle) {
        Vector3 a = transform.position, d = new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad) * travelDir, Mathf.Sin(angle * Mathf.Deg2Rad), 0f), b = a + d * Deep;
        if (World.GroundAt(b.x, out float g)) b.y = Mathf.Max(b.y, g + 0.7f);
        yield return Along(k => Vector3.Lerp(a, b, k), Deep / 17f, 1f);
        Vector3 home = owner != null && owner.CommanderAlive ? owner.LaunchOrigin : a - d * 20f, c = b + Vector3.up * 2.3f;
        TwinsSounds.Play(TwinsSounds.Blade, b, 0.8f, 1.15f);
        yield return Along(k => (b + c) * 0.5f + new Vector3(Mathf.Sin(k * Mathf.PI) * 1.9f * travelDir, -Mathf.Cos(k * Mathf.PI) * 1.15f, 0f), 0.3f, 0f);
        struck.Clear();
        Vector3 e = a + Vector3.up * 1.4f;
        yield return Along(k => Vector3.Lerp(c, e, k), Vector3.Distance(c, e) / 17f, 0.7f);
        yield return Along(k => Vector3.Lerp(e, home, k) + Vector3.up * 3f * Mathf.Sin(k * Mathf.PI), Mathf.Max(0.15f, Vector3.Distance(e, home) / 42f), 0f);
        TwinFigure girl = TwinsKit.Thrower(owner);
        if (girl != null) {                                  // and into her hand
            TwinsKit.Arm(owner, 118f);
            yield return Along(k => Vector3.Lerp(home, girl.Palm(girl.near), k), 0.14f, 0f);
            TwinsSounds.Play(TwinsSounds.Silver, home, 0.7f, 1.3f);
            FxLayers.Flash.Emit(EmpressKit.Front(girl.Palm(girl.near)), Vector3.zero, 1.6f, 0.2f, TwinsKit.Silver);
            for (int i = 0; i < 10; i++) FxLayers.Star.Emit(EmpressKit.Front(girl.Palm(girl.near)), (Vector3)Random.insideUnitCircle * 3f, Random.Range(0.15f, 0.4f), 0.6f, TwinsKit.SilverHdr * 0.6f);
            blade.gameObject.SetActive(false);
            yield return new WaitForSeconds(0.2f);
            if (owner.CommanderAlive) owner.commander.ResetPose();
        }
        Finish(true);
    }

    IEnumerator Along(System.Func<float, Vector3> path, float seconds, float power) {
        float t = 0f, held = 0f;
        while (t < seconds) {
            held -= Time.fixedDeltaTime;
            t += Time.fixedDeltaTime * (held > 0f ? 0.3f : 1f);
            transform.position = path(Mathf.Clamp01(t / seconds));
            if (power > 0f) {
                bool shook = false;
                foreach (Collider x in Physics.OverlapSphere(transform.position, def.radius * 0.8f, Layers.BlockMask | Layers.CommanderMask, QueryTriggerInteraction.Ignore)) {
                    if (IsOwnTeam(x)) continue;
                    Commander man = x.GetComponentInParent<Commander>();
                    Component it = man != null ? man : (Component)x.GetComponentInParent<Block>();
                    if (it == null || !struck.Add(it)) continue;
                    Vector3 at = x.ClosestPoint(transform.position), v = (path(Mathf.Clamp01(t / seconds + 0.05f)) - transform.position).normalized;
                    Hit(it, (man != null ? OnCommander : def.damage) * power, DamageType.Pierce, at, owner, v * def.force);
                    held = 0.035f;
                    shook = true;
                    float turn = Random.Range(-40f, 40f) * Mathf.Deg2Rad;
                    FxLayers.Ray.Emit(EmpressKit.Front(at), new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), 0f) * 5f, 0.16f, 0.16f, TwinsKit.SilverHdr * 0.5f);
                    VFX.Sparks(at, TwinsKit.Silver, 5);
                }
                if (shook) { TwinsSounds.Play(TwinsSounds.Slice, transform.position, 0.65f, Random.Range(0.9f, 1.15f)); BattleCamera.Shake(0.1f); }
            }
            yield return new WaitForFixedUpdate();
        }
    }
}

public class SpringTide : Projectile {
    const float OnCommander = 22f, Run = 1.75f, Back = 8.5f, Through = 7f;
    static Mesh wall;
    const float Before = -6.2f, After = 5.5f;             // in front of the island and behind the castle
    Material water, deep, moonlight, halo;
    Transform near, far;
    bool open;
    public override bool CanActivate => false;

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) {
        TwinsSounds.Play(TwinsSounds.Silver, origin, 0.9f, 0.75f);
        WeaponFactory.Spawn<SpringTide>("Spring tide", owner, def, origin, velocity);
    }

    public static GameObject Model(Transform parent) {       // the picture: the wave itself with the moon over it
        GameObject root = ModelKit.Root("Spring tide", parent);
        Transform t = EmpressKit.Pivot("Upright", root.transform, Vector3.zero);
        t.localRotation = Quaternion.Inverse(Quaternion.Euler(12f, -28f, 38f));          // IconRenderer turns every weapon; the sea stays level
        Mesh m = Instantiate(Wall());
        m.RecalculateBounds();
        if (picture == null) { picture = new Material(Resources.Load<Shader>("Twins/Wave")) { name = "Twins wave" }; picture.SetFloat("_Alpha", 1f); }
        ModelKit.MeshPart(t, m, new Vector3(0.42f, -0.62f, 0f), new Vector3(0.52f, 1.3f, 1f), picture);
        ModelKit.MeshPart(t, WorldMeshes.Ball(0.24f), new Vector3(-0.5f, 0.5f, 0.1f), Vector3.one, TwinsKit.SilverMetal);
        return root;
    }
    static Material picture;

    // The cut through a breaking wave, 1 high, its hollow towards +x.
    static Mesh Wall() {
        if (wall != null) return wall;
        Vector2[] front = { new Vector2(1.12f, 0f), new Vector2(0.82f, 0.09f), new Vector2(0.56f, 0.26f), new Vector2(0.4f, 0.47f), new Vector2(0.43f, 0.67f), new Vector2(0.62f, 0.83f), new Vector2(0.9f, 0.86f), new Vector2(1.13f, 0.72f) };
        Vector2[] back = { new Vector2(-2.5f, 0f), new Vector2(-1.8f, 0.12f), new Vector2(-1.15f, 0.34f), new Vector2(-0.55f, 0.6f), new Vector2(-0.02f, 0.86f), new Vector2(0.5f, 1.02f), new Vector2(0.95f, 0.99f), new Vector2(1.17f, 0.74f) };
        const int N = 44, K = 14;
        List<Vector3> v = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>(), wide = new List<Vector2>();
        List<int> t = new List<int>();
        for (int i = 0; i <= N; i++) {
            Vector2 a = Curve(front, i / (float)N), b = Curve(back, i / (float)N);
            for (int j = 0; j <= K; j++) {
                v.Add(Vector2.Lerp(a, b, j / (float)K));
                uv.Add(new Vector2(j / (float)K, i / (float)N));
                wide.Add(new Vector2((b - a).magnitude, 0f));
                if (i < N && j < K) { int q = i * (K + 1) + j; t.AddRange(new[] { q, q + 1, q + K + 1, q + 1, q + K + 2, q + K + 1 }); }
            }
        }
        wall = new Mesh { name = "Standing sea" };
        wall.SetVertices(v); wall.SetUVs(0, uv); wall.SetUVs(1, wide); wall.SetTriangles(t, 0);
        wall.bounds = new Bounds(Vector3.zero, Vector3.one * 60f);
        return wall;
    }

    static Vector2 Curve(Vector2[] p, float k) {             // through all the points
        float x = k * (p.Length - 1);
        int i = Mathf.Min((int)x, p.Length - 2);
        Vector2 a = p[Mathf.Max(i - 1, 0)], b = p[i], c = p[i + 1], d = p[Mathf.Min(i + 2, p.Length - 1)];
        x -= i;
        return 0.5f * (2f * b + (c - a) * x + (2f * a - 5f * b + 4f * c - d) * x * x + (3f * b - a - 3f * c + d) * x * x * x);
    }

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 13f;
        ModelKit.MeshPart(transform, WorldMeshes.Ball(0.24f), Vector3.zero, Vector3.one, TwinsKit.SilverLight);
        SphereCollider c = gameObject.AddComponent<SphereCollider>();
        c.radius = 0.28f;
        AddBody(1.4f, velocity);
        VFX.Trail(transform, TwinsKit.SilverHdr * 0.5f, 0.45f, 0.45f);
    }

    void OnCollisionEnter(Collision c) {
        if (finished || open) return;
        open = true;
        Vector3 p = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
        RaiseImpact(p);
        Halt();
        foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        StartCoroutine(Flood(p));
    }

    IEnumerator Flood(Vector3 p) {
        float d = -travelDir, high = Mathf.Clamp(p.y + 3.4f, 3.5f, 13f), start = p.x - d * Back, end = p.x + d * Through;
        Transform moon = TwinsKit.Disc(transform, "Moon", Vector3.zero, 4.2f, moonlight = TwinsKit.Sky("SkyMoon", new Color(1.25f, 1.35f, 1.6f, 0f)));
        Transform ring = TwinsKit.Disc(moon, "Light", new Vector3(0f, 0f, 0.1f), 3.4f, halo = new Material(FxAssets.Additive(FxAssets.Glow, 1f)));
        CathedralKit.Plain(moon.gameObject);
        if (BattleCamera.I != null) BattleCamera.I.Shot(new Vector2(p.x - d * 1.5f, Mathf.Max(p.y, 0f) + 2.5f), 38f, 0.8f);
        water = new Material(Resources.Load<Shader>("Twins/Wave")) { name = "Twins wave" };
        deep = new Material(water);
        deep.SetFloat("_Depth", 1f);
        deep.SetFloat("_Alpha", 1f);
        deep.renderQueue = 2990;                             // before the castle's glass and the smoke
        near = ModelKit.MeshPart(transform, Wall(), Vector3.zero, Vector3.zero, water).transform;
        far = ModelKit.MeshPart(transform, Wall(), Vector3.zero, Vector3.zero, deep).transform;
        CathedralKit.Plain(near.gameObject);
        CathedralKit.Plain(far.gameObject);
        ModelKit.SetLayer(gameObject, Layers.Effect);
        TwinsSounds.Play(TwinsSounds.Tide, p, 1f);
        float depth = high - World.WaterY;
        const float Up = 1.15f;
        Vector3 hangs = new Vector3(start + d * 1.5f, World.WaterY + depth + 5.5f, 1.5f);
        // The moon comes down over the sea behind him, and the sea goes to it.
        for (float t = 0f; t < Up; t += Time.deltaTime) {
            float k = t / Up, s = Mathf.SmoothStep(0f, 1f, k);
            TwinsKit.Arm(owner, Mathf.Lerp(40f, 150f, s));
            Light(moon, ring, hangs + Vector3.up * 4f * (1f - s), Mathf.Clamp01(k * 2.5f));
            Stand(start, d, depth * s * s);
            if (Random.value < 0.6f) FxLayers.Droplet.Emit(new Vector3(start + Random.Range(-3f, 3f), World.WaterY, -3f), new Vector3(0f, Random.Range(5f, 12f) * s, 0f), Random.Range(0.15f, 0.35f), 0.9f, new Color(0.8f, 0.92f, 1f, 0.9f));
            BattleCamera.Shake(0.04f * s);
            yield return null;
        }
        // Let go: through the castle, back towards us.
        TwinsSounds.Play(TwinsSounds.Crash, p, 0.9f);
        HashSet<Component> wet = new HashSet<Component>();
        for (float t = 0f; t < Run; ) {
            float dt = Time.fixedDeltaTime, k = Mathf.Clamp01(t / Run), e = k * k * (1.6f - 0.6f * k), x = Mathf.Lerp(start, end, e), h = depth * (1f - 0.42f * Mathf.Clamp01((k - 0.55f) / 0.45f)), front = x + d * 2.4f, tall = World.WaterY + h;
            t += dt;
            TwinsKit.Arm(owner, Mathf.Lerp(150f, 70f, Mathf.Clamp01(k * 3f)));
            Light(moon, ring, hangs + Vector3.right * (x - start) * 0.35f, 1f - Mathf.Clamp01((k - 0.7f) / 0.3f));
            Stand(x, d, h);
            foreach (Collider c in Physics.OverlapBox(new Vector3(front - d * 1.4f, (World.WaterY + tall) * 0.5f, 0f), new Vector3(1.6f, h * 0.5f, 2f), Quaternion.identity, Layers.BodiesMask, QueryTriggerInteraction.Ignore)) {
                Rigidbody r = c.attachedRigidbody;
                if (r == null || r.isKinematic || IsOwnTeam(c)) continue;
                Commander man = c.GetComponentInParent<Commander>();
                if (man == null && (front - p.x) * d < 0.5f) r.AddForce(new Vector3(d * 13f, 6f, 0f), ForceMode.Acceleration);     // it throws the castle down, it does not carry him out to sea
                Component it = man != null ? man : (Component)c.GetComponentInParent<Block>();
                if (it == null || !wet.Add(it)) continue;
                Vector3 at = c.ClosestPoint(new Vector3(front, c.bounds.center.y, 0f));
                Hit(it, man != null ? OnCommander : def.damage, DamageType.Impact, at, owner, new Vector3(d * (man != null ? 0.5f : def.force), 2f, 0f));
                VFX.Splash(new Vector3(at.x, at.y, -1f), 0.8f);
                BattleCamera.Shake(0.12f);
            }
            for (int i = 0; i < 4; i++) {                    // spray out of the lip, foam at the foot
                FxLayers.Droplet.Emit(new Vector3(front + d * Random.Range(-0.5f, 1.6f), tall - h * Random.Range(0.05f, 0.3f), Before - 0.3f), new Vector3(d * Random.Range(5f, 13f), Random.Range(-1f, 5f), 0f), Random.Range(0.12f, 0.4f), 0.8f, new Color(0.88f, 0.95f, 1f, 0.9f));
                if (i < 2) FxLayers.Foam.Emit(new Vector3(front + d * Random.Range(-1f, 3f), World.WaterY + Random.Range(0f, 1f), Before - 0.4f), new Vector3(d * 4f, 0.5f, 0f), Random.Range(1f, 2.4f), 0.7f, new Color(0.95f, 0.98f, 1f, 0.6f));
            }
            yield return new WaitForFixedUpdate();
        }
        float last = near.position.x, left = depth * 0.58f;
        for (float t = 0f; t < 0.7f; t += Time.deltaTime) { float k = t / 0.7f; Stand(last + d * 2f * k, d, left * (1f - k * k)); yield return null; }
        if (owner != null && owner.CommanderAlive) owner.commander.ResetPose();
        Finish(true);
    }

    void Stand(float x, float d, float height) {
        float wide = Mathf.Lerp(2.6f, 3.9f, height / 16f);
        near.position = new Vector3(x, World.WaterY - 0.25f, Before);
        far.position = new Vector3(x + d * 1.1f, World.WaterY - 0.25f, After);
        near.localScale = far.localScale = new Vector3(d * wide, Mathf.Max(0.01f, height), 1f);
    }

    void Light(Transform moon, Transform ring, Vector3 at, float k) {
        moon.position = at;
        moonlight.SetColor("_Color", new Color(1.25f, 1.35f, 1.6f, k));
        halo.SetColor(TintId, new Color(0.35f, 0.5f, 0.9f) * k);
    }
    static readonly int TintId = Shader.PropertyToID("_BaseColor");

    protected override void OnDestroy() { base.OnDestroy(); Destroy(water); Destroy(deep); Destroy(moonlight); Destroy(halo); }
}
