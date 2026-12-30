using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// What she does with the light and the dark. Each is a short act of hers (TitanActs.Run: the turn waits), then the blow.
//   Diamond Ring   the last ring of light, thrown over the castle; it closes
//   Baily's Beads  the nine points of light from the rim of the moon come down one after the other
//   Umbra          the shadow lies down on the castle and everything goes quiet; what it covered breaks when the light returns
//   Conjunction    she claps, and the sun and the moon meet where the enemy stands
static class EclipseWeapons {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register() {
        WeaponFactory.Register(WeaponId.DiamondRing, DiamondRing.Fire, DiamondRing.Model);
        WeaponFactory.Register(WeaponId.BailysBeads, BailysBeads.Fire, BailysBeads.Model);
        WeaponFactory.Register(WeaponId.Umbra, Umbra.Fire, Umbra.Model);
        WeaponFactory.Register(WeaponId.Conjunction, Conjunction.Fire, Conjunction.Model);
    }

    public static Material Dark => Mats.Lit(new Color(0.02f, 0.015f, 0.035f), 0.7f);

    public static void Strike(Component c, float amount, DamageType type, Vector3 at, Fortress owner, Vector3 push = default) {
        if (c is IDamageable d && d.IsAlive) d.ApplyDamage(new DamageInfo(amount, type, at, owner, push));
    }

    // Everything of the enemy's in a circle, once each: blocks and commanders.
    public static List<Component> In(Vector3 p, float r, Fortress owner) {
        List<Component> all = new List<Component>();
        foreach (Collider c in Physics.OverlapSphere(p, r, Layers.BlockMask | Layers.CommanderMask, QueryTriggerInteraction.Ignore)) {
            if (ProfessorKit.Own(c, owner)) continue;
            Commander man = c.GetComponentInParent<Commander>();
            Component it = man != null ? man : (Component)c.GetComponentInParent<Block>();
            if (it != null && !all.Contains(it)) all.Add(it);
        }
        return all;
    }

    public static void Rays(Vector3 p, int n, float speed, Color c) {
        for (int i = 0; i < n; i++) { float a = (i + 0.3f) * 2f * Mathf.PI / n; FxLayers.Ray.Emit(EmpressKit.Front(p), new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * speed * (i % 2 == 0 ? 1f : 0.6f), 0.35f, 0.4f, c); }
    }
}

public class DiamondRing : Projectile {
    const float Wide = 4.4f, Close = 0.95f, OnCommander = 18f;
    Transform ring;
    bool open;
    public override bool CanActivate => false;

    public static GameObject Model(Transform parent) { GameObject root = ModelKit.Root("Diamond ring", parent); Build(root.transform, 0.62f, 0.09f).localRotation = Quaternion.Euler(0f, 0f, 8f); return root; }

    // A hoop of light with one great stone on it, upper right, as it looks in the last second before totality.
    static Transform Build(Transform parent, float r, float thick) {
        Transform t = EmpressKit.Pivot("Ring", parent, Vector3.zero);
        t.localScale = Vector3.one * r;
        ModelKit.MeshPart(t, TwinsKit.Hoop(thick), Vector3.zero, Vector3.one, TwinsKit.GoldLight);
        ModelKit.MeshPart(t, TwinsKit.Hoop(thick * 0.8f), new Vector3(0f, 0f, 0.02f), Vector3.one * 1.13f, EclipseWeapons.Dark);
        Vector3 d = new Vector3(0.72f, 0.72f, 0f);
        Material stone = Mats.Emissive(new Color(1f, 0.98f, 0.94f), new Color(3f, 2.7f, 2.2f));
        ModelKit.MeshPart(t, WorldMeshes.Ball(0.2f), d, Vector3.one, stone);
        ModelKit.MeshPart(t, WorldMeshes.Star(0.52f, 0.09f), d + Vector3.back * 0.12f, Vector3.one, stone);
        return t;
    }

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) { TitanActs.Run<EclipseTitan>(owner, t => Act(t, owner, def, origin, velocity)); }

    static IEnumerator Act(EclipseTitan t, Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) {
        TwinFigure h = t.her;
        float angle = Mathf.Atan2(velocity.y, Mathf.Abs(velocity.x)) * Mathf.Rad2Deg;
        Transform ring = Build(null, 0.01f, 0.06f);
        ModelKit.SetLayer(ring.gameObject, Layers.Effect);
        h.near.speed = 8f;
        h.near.goal = h.Reach(h.near, 152f, 0.96f, 0.3f);              // held up to the black sun
        h.yaw = 2f;
        TwinsSounds.Play(TwinsSounds.Halo, origin, 1f);
        yield return TitanActs.Over(0.6f, k => {
            t.Glow(1f - k);
            ring.position = t.Palm + Vector3.up * 1.6f * k + Vector3.back * 0.8f;
            ring.localScale = Vector3.one * Mathf.Lerp(0.1f, 1.5f, Fighter.Ease(k));
            ring.Rotate(0f, 0f, -300f * owner.Facing * Time.deltaTime);
        });
        h.near.speed = 24f;
        h.near.goal = h.Reach(h.near, Mathf.Clamp(angle, -30f, 60f) + 90f, 0.98f, 0.35f);
        h.yaw = -34f;
        TwinsSounds.Play(TwinsSounds.Blade, origin, 0.9f, 0.7f);
        Vector3 from = ring.position;
        yield return TitanActs.Over(0.14f, k => ring.position = Vector3.Lerp(from, origin, k * k));
        UnityEngine.Object.Destroy(ring.gameObject);
        WeaponFactory.Spawn<DiamondRing>("Diamond ring", owner, def, origin, velocity);
        if (BattleCamera.I != null) BattleCamera.I.FollowShot();
    }

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 12f;
        ring = Build(transform, 1.5f, 0.06f);
        SphereCollider c = gameObject.AddComponent<SphereCollider>();
        c.radius = 0.9f;
        AddBody(4f, velocity);
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
        VFX.Trail(transform, TwinsKit.Gold, 1.6f, 0.35f);
    }

    void Update() {
        ring.Rotate(0f, 0f, -420f * travelDir * Time.deltaTime);
        if (Random.value < Time.deltaTime * 40f) FxLayers.Ember.Emit(EmpressKit.Front(transform.position) + (Vector3)Random.insideUnitCircle.normalized * ring.localScale.x, Vector3.zero, Random.Range(0.12f, 0.35f), 0.7f, TwinsKit.GoldHdr * 0.5f);
    }

    void OnCollisionEnter(Collision c) {
        if (finished || open) return;
        open = true;
        Vector3 p = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
        RaiseImpact(p);
        Halt();
        StartCoroutine(Tighten(p + new Vector3(travelDir * 1.3f, 0.2f, 0f)));
    }

    // Wide open round the place, a breath, then shut. What the ring passes through is cut and drawn in.
    IEnumerator Tighten(Vector3 p) {
        Vector3 from = transform.position;
        TwinsSounds.Play(TwinsSounds.Halo, p, 0.9f, 0.8f);
        for (float t = 0f; t < 0.32f; t += Time.deltaTime) { float k = Fighter.Ease(t / 0.32f); transform.position = Vector3.Lerp(from, p, k) + Vector3.back * 1.6f * k; ring.localScale = Vector3.one * Mathf.Lerp(1.5f, Wide, k); yield return null; }
        yield return new WaitForSeconds(0.12f);
        TwinsSounds.Play(TwinsSounds.Blade, p, 1f, 0.8f);
        HashSet<Component> cut = new HashSet<Component>();
        bool man = false;
        for (float t = 0f; t < Close; ) {
            t += Time.fixedDeltaTime;
            float k = Mathf.Clamp01(t / Close), r = Mathf.Lerp(Wide, 0.5f, k * k);
            ring.localScale = Vector3.one * r;
            foreach (Component it in EclipseWeapons.In(p, r + 0.5f, owner)) {
                Vector3 d = it.transform.position - p;
                d.z = 0f;
                if (d.magnitude < r - 0.7f || !cut.Add(it)) continue;
                bool him = it is Commander;
                man |= him;
                Hit(it, him ? OnCommander : def.damage, DamageType.Pierce, it.transform.position, owner, -d.normalized * (him ? 2f : def.force));
                VFX.Sparks(it.transform.position, TwinsKit.GoldHdr, 7);
                if (Random.value < 0.5f) TwinsSounds.Play(TwinsSounds.Slice, it.transform.position, 0.55f, Random.Range(0.8f, 1f));
                BattleCamera.Shake(0.09f);
            }
            for (int i = 0; i < 2; i++) FxLayers.Ember.Emit(EmpressKit.Front(p) + (Vector3)Random.insideUnitCircle.normalized * r, Vector3.zero, Random.Range(0.2f, 0.5f), 0.4f, TwinsKit.GoldHdr * 0.6f);
            yield return new WaitForFixedUpdate();
        }
        TwinsSounds.Play(TwinsSounds.Join, p, 0.8f, 1.25f);
        FxLayers.Flash.Emit(EmpressKit.Front(p), Vector3.zero, 13f, 0.35f, new Color(1f, 0.95f, 0.85f));
        FxLayers.Shock.Emit(EmpressKit.Front(p), Vector3.zero, 13f, 0.5f, TwinsKit.Gold);
        EclipseWeapons.Rays(p, 14, 15f, new Color(1f, 0.9f, 0.7f));
        TimeFX.SlowMo(0.2f, 0.1f);
        Explosion.Create(p, def.radius, def.damage * 1.3f, def.force, owner, DamageType.Explosion, BlastStyle.Fire, 0.3f, true, man ? 0.28f : 0.45f);
        Finish(true);
    }
}

// They hang on the rim of the black sun; she shakes them off.
public static class BailysBeads {
    const int Count = 9;
    const float Spread = 3.6f, OnCommander = 0.36f;

    public static GameObject Model(Transform parent) {
        GameObject root = ModelKit.Root("Baily's beads", parent);
        ModelKit.MeshPart(root.transform, WorldMeshes.Ball(0.5f), Vector3.zero, Vector3.one, EclipseWeapons.Dark);
        ModelKit.MeshPart(root.transform, TwinsKit.Hoop(0.03f), Vector3.zero, Vector3.one * 0.54f, TwinsKit.GoldLight);
        for (int i = 0; i < Count; i++) {
            float a = (-20f + i * 20f) * Mathf.Deg2Rad, r = 0.06f + 0.075f * Mathf.Sin((i + 0.5f) / Count * Mathf.PI);
            ModelKit.MeshPart(root.transform, WorldMeshes.Ball(r), new Vector3(Mathf.Cos(a), Mathf.Sin(a), -0.1f) * 0.56f, Vector3.one, TwinsKit.GoldLight);
        }
        return root;
    }

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) { TitanActs.Run<EclipseTitan>(owner, t => Act(t, owner, def, origin, velocity)); }

    static IEnumerator Act(EclipseTitan t, Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) {
        TwinFigure h = t.her;
        float F = owner.Facing;
        Vector3 land = TitanActs.Landing(owner, origin, velocity, def.gravityScale);
        h.near.goal = h.Reach(h.near, 158f, 0.97f, 0.1f);
        h.far.goal = h.Reach(h.far, 158f, 0.97f, 0.1f);
        h.nod = -12f;
        h.yaw = 0f;
        Transform[] beads = new Transform[Count];
        for (int i = 0; i < Count; i++) {
            beads[i] = ModelKit.MeshPart(null, WorldMeshes.Ball(1f), Vector3.zero, Vector3.zero, TwinsKit.GoldLight).transform;
            ModelKit.SetLayer(beads[i].gameObject, Layers.Effect);
        }
        Vector3 Rim(int i) { float a = (90f + F * (100f - 25f * i)) * Mathf.Deg2Rad; return t.sky.position + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * t.sunRadius * 1.04f + Vector3.back * 3f; }
        yield return new WaitForSeconds(0.25f);
        int lit = 0;
        yield return TitanActs.Over(0.75f, k => {                     // one after the other round the rim
            for (int i = 0; i < Count; i++) {
                float s = Mathf.Clamp01(k * (Count + 2) - i);
                if (s > 0f && lit == i) { lit++; TwinsSounds.Play(TwinsSounds.Silver, null, 0.35f, 0.8f + 0.09f * i); FxLayers.Flash.Emit(Rim(i), Vector3.zero, 3.4f, 0.25f, new Color(1f, 0.9f, 0.7f)); }
                beads[i].position = Rim(i);
                beads[i].localScale = Vector3.one * 0.5f * s;
            }
        });
        // both arms down towards the enemy
        h.near.speed = h.far.speed = 20f;
        h.near.goal = h.Reach(h.near, 78f, 0.98f, 0.35f);
        h.far.goal = h.Reach(h.far, 20f, 0.95f, 0.4f);
        h.nod = 6f;
        h.yaw = -36f;
        TitanActs.Look(land + Vector3.up * 6f, 44f, 0.9f);
        Vector3[] from = new Vector3[Count], top = new Vector3[Count];
        for (int i = 0; i < Count; i++) {
            from[i] = beads[i].position;
            int n = (i * 5 + 2) % Count;                              // not from left to right
            top[i] = new Vector3(land.x + ((n - 4f) / 4f) * Spread - F * 7f, land.y + 24f, 0f);
            VFX.Trail(beads[i], TwinsKit.Gold * 1.3f, 0.75f, 0.3f);
        }
        bool[] done = new bool[Count];
        const float Climb = 0.55f, Gap = 0.13f, Fall = 34f;
        for (float now = 0f; now < Climb + Count * Gap + 2.2f && System.Array.Exists(done, d => !d); ) {
            float dt = Time.fixedDeltaTime;
            now += dt;
            for (int i = 0; i < Count; i++) {
                float s = now - i * Gap;
                if (done[i] || s < 0f) continue;
                if (s < Climb) { float k = s / Climb; beads[i].position = Vector3.Lerp(from[i], top[i], Fighter.Ease(k)) + Vector3.up * 9f * Mathf.Sin(k * Mathf.PI); continue; }
                Vector3 v = new Vector3(F * 7f, -24f, 0f).normalized * Fall, p = beads[i].position;
                p.z = 0f;
                bool hit = false;
                RaycastHit best = default;
                foreach (RaycastHit c in Physics.SphereCastAll(p, 0.35f, v.normalized, v.magnitude * dt, Layers.BodiesMask | Layers.GroundMask, QueryTriggerInteraction.Ignore))
                    if (!ProfessorKit.Own(c.collider, owner) && c.collider.gameObject.layer != Layers.Debris && (!hit || c.distance < best.distance)) { best = c; hit = true; }
                p += v * dt;
                beads[i].position = p;
                if (hit) p = best.distance > 0f ? best.point : p;
                else if (p.y > World.WaterY) continue;
                done[i] = true;
                beads[i].GetComponent<MeshRenderer>().enabled = false;
                if (!hit) { VFX.Splash(p, 1.6f); continue; }
                Explosion.Create(p, def.radius, def.damage, def.force, owner, DamageType.Fire, BlastStyle.Small, 0.25f, true, OnCommander);
                TwinsSounds.Play(TwinsSounds.Bead, p, 0.75f, Random.Range(0.85f, 1.15f));
                FxLayers.Flash.Emit(EmpressKit.Front(p), Vector3.zero, 5f, 0.18f, new Color(1f, 0.9f, 0.7f));
                EclipseWeapons.Rays(p, 7, 8f, TwinsKit.Gold);
            }
            yield return new WaitForFixedUpdate();
        }
        foreach (Transform b in beads) if (b != null) UnityEngine.Object.Destroy(b.gameObject, 0.4f);
        yield return new WaitForSeconds(0.25f);
    }
}

public static class Umbra {
    const float OnCommander = 25f;

    public static GameObject Model(Transform parent) {
        GameObject root = ModelKit.Root("Umbra", parent);
        ModelKit.MeshPart(root.transform, WorldMeshes.Ball(0.56f), Vector3.zero, Vector3.one, EclipseWeapons.Dark);
        ModelKit.MeshPart(root.transform, TwinsKit.Hoop(0.05f), new Vector3(0f, 0f, 0.1f), Vector3.one * 0.6f, TwinsKit.GoldLight);
        for (int i = 0; i < 12; i++) {
            float a = i * Mathf.PI / 6f + 0.2f, far = i % 3 == 0 ? 1.05f : 0.85f;
            Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0.1f);
            EmpressKit.Rod(root.transform, d * 0.62f, d * far, 0.06f, 0.004f, TwinsKit.GoldLight);
        }
        return root;
    }

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) { TitanActs.Run<EclipseTitan>(owner, t => Act(t, owner, def, origin, velocity)); }

    static IEnumerator Act(EclipseTitan t, Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) {
        TwinFigure h = t.her;
        float F = owner.Facing, R = def.radius;
        Vector3 land = TitanActs.Landing(owner, origin, velocity, def.gravityScale) + new Vector3(F * R * 0.35f, 0f, 0f);
        Material black = TwinsKit.Sky("SkyMoon", new Color(0.004f, 0.002f, 0.012f, 0f)), ring = TwinsKit.Sky("SkyCorona", Color.clear, true, 1.4f);
        Transform shade = new GameObject("Umbra").transform;
        shade.localScale = Vector3.one * R * 1.12f;
        TwinsKit.Disc(shade, "Corona", new Vector3(0f, 0f, 0.05f), 1f / 0.15f, ring);
        TwinsKit.Disc(shade, "Shadow", Vector3.zero, 2.04f / 0.96f, black);
        black.renderQueue = 3100;
        ring.renderQueue = 3099;
        ModelKit.SetLayer(shade.gameObject, Layers.Effect);
        void Paint(float k, float light) { black.SetColor("_Color", new Color(0.004f, 0.002f, 0.012f, 0.86f * k)); ring.SetColor("_Color", new Color(1.5f, 1.3f, 1.05f, light)); }

        // Her open hand passes over the light; the shadow goes where the hand goes.
        h.near.speed = 7f;
        h.near.goal = new Vector3(0.02f, 1.2f, -0.34f);
        h.yaw = 6f;
        TwinsSounds.Play(TwinsSounds.Hush, null, 1f);
        yield return new WaitForSeconds(0.35f);
        TitanActs.Look(land + Vector3.up * 1.5f, 36f, 0.9f);
        h.near.speed = 5f;
        h.near.goal = h.Reach(h.near, 92f, 0.98f, 0.4f);
        h.yaw = -36f;
        Vector3 from = land + new Vector3(-F * 20f, 5f, 0f);
        yield return TitanActs.Over(0.95f, k => { float e = Fighter.Ease(k); shade.position = Vector3.Lerp(from, land, e) + Vector3.back * 3.4f; Paint(Mathf.Clamp01(k * 2f), 0.5f * k); });
        // Nothing moves. Only the crown of light round it.
        yield return TitanActs.Over(0.8f, k => {
            Paint(1f, 0.5f + 0.35f * k);
            shade.localScale = Vector3.one * R * (1.12f - 0.06f * k);
            if (Random.value < 0.4f) FxLayers.Star.Emit(shade.position + (Vector3)Random.insideUnitCircle * R + Vector3.back * 0.2f, Vector3.zero, Random.Range(0.2f, 0.6f), 0.5f, new Color(0.8f, 0.85f, 1f));
        });
        // She opens her hand upwards, and the light comes back.
        h.near.speed = 22f;
        h.near.goal = h.Reach(h.near, 140f, 0.98f, 0.3f);
        t.Glow(1f);
        yield return new WaitForSeconds(0.12f);
        TwinsSounds.Play(TwinsSounds.Break, land, 1f);
        TwinsSounds.Play(TwinsSounds.Flare, land, 0.6f, 0.8f);
        VFX.ScreenFlash(new Color(1f, 0.93f, 0.8f, 0.4f), 0.25f);
        FxLayers.Flash.Emit(EmpressKit.Front(land), Vector3.zero, R * 3.4f, 0.3f, new Color(1f, 0.92f, 0.78f));
        FxLayers.Shock.Emit(EmpressKit.Front(land), Vector3.zero, R * 3.4f, 0.55f, TwinsKit.Gold);
        EclipseWeapons.Rays(land, 18, 18f, new Color(1f, 0.88f, 0.62f));
        BattleCamera.Shake(0.75f);
        TimeFX.SlowMo(0.25f, 0.12f);
        foreach (Component it in EclipseWeapons.In(land, R, owner)) {
            Vector3 at = it.transform.position, away = at - land;
            away.z = 0f;
            bool him = it is Commander;
            EclipseWeapons.Strike(it, him ? OnCommander : def.damage, DamageType.Magic, at, owner, away.normalized * (him ? 2f : def.force) + Vector3.up * 1.5f);
            EclipseWeapons.Rays(at, 3, 5f, TwinsKit.Gold);
        }
        yield return TitanActs.Over(0.35f, k => { Paint(1f - k, 0.85f * (1f - k) * (1f - k)); shade.localScale = Vector3.one * R * (1.06f + 1.2f * k); });
        t.Glow(0f);
        Object.Destroy(shade.gameObject);
        Object.Destroy(black);
        Object.Destroy(ring);
        yield return new WaitForSeconds(0.3f);
    }
}

public static class Conjunction {
    const float R = 3.4f, OnCommander = 30f;

    public static GameObject Model(Transform parent) {
        GameObject root = ModelKit.Root("Conjunction", parent);
        TwinsHouse.Emblem(root.transform, new Vector3(-0.36f, 0f, 0f), 0.72f, true);
        ModelKit.MeshPart(root.transform, WorldMeshes.Ball(0.42f), new Vector3(0.34f, 0f, -0.2f), Vector3.one, Mats.Emissive(new Color(0.72f, 0.8f, 0.95f), new Color(0.25f, 0.4f, 0.75f)));
        ModelKit.MeshPart(root.transform, WorldMeshes.Star(0.3f, 0.06f), new Vector3(0f, 0f, -0.7f), Vector3.one, Mats.Emissive(Color.white, new Color(3f, 2.7f, 2.2f)));
        return root;
    }

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) { TitanActs.Run<EclipseTitan>(owner, t => Act(t, owner, def)); }

    static IEnumerator Act(EclipseTitan t, Fortress owner, WeaponDef def) {
        TwinFigure h = t.her;
        float F = owner.Facing;
        Commander foe = EmpressKit.NearestEnemy(owner);
        if (foe == null) yield break;
        Vector3 p = foe.AimPoint;
        p.z = 0f;
        Material sunMat = TwinsKit.Sky("SkySun", Color.clear), moonMat = TwinsKit.Sky("SkyMoon", Color.clear);
        Transform hold = new GameObject("Conjunction").transform;
        Transform sun = TwinsKit.Disc(hold, "Sun", Vector3.zero, R * 2f / 0.72f, sunMat), moon = TwinsKit.Disc(hold, "Moon", Vector3.zero, R * 2.06f / 0.96f, moonMat);
        sunMat.renderQueue = 3098;
        moonMat.renderQueue = 3099;
        ModelKit.SetLayer(hold.gameObject, Layers.Effect);
        void Place(float apart, float k) {
            sun.position = p + new Vector3(-apart, 0f, -3.2f);
            moon.position = p + new Vector3(apart, 0f, -3.4f);
            sunMat.SetColor("_Color", new Color(2.1f, 1.7f, 1.3f, k));
            moonMat.SetColor("_Color", new Color(1.2f, 1.3f, 1.6f, k));
        }
        // the sun in one hand, the moon in the other
        h.near.speed = h.far.speed = 7f;
        h.near.goal = h.Reach(h.near, 104f, 0.97f, 0.25f);
        h.far.goal = h.Reach(h.far, -104f, 0.97f, 0.25f);
        h.yaw = 0f;
        h.nod = 5f;
        TwinsSounds.Play(TwinsSounds.Gold, null, 0.8f);
        TwinsSounds.Play(TwinsSounds.Silver, null, 0.8f);
        yield return TitanActs.Over(0.7f, k => {
            FxLayers.Glow.Emit(h.Palm(F > 0f ? h.far : h.near) + Vector3.back, Vector3.zero, 3.2f * k, 0.1f, new Color(1f, 0.7f, 0.3f));
            FxLayers.Glow.Emit(h.Palm(F > 0f ? h.near : h.far) + Vector3.back, Vector3.zero, 3.2f * k, 0.1f, new Color(0.6f, 0.8f, 1f));
        });
        TitanActs.Look(p + Vector3.up * 1f, 46f, 0.6f);
        TwinsSounds.Play(TwinsSounds.Pull, null, 1f);
        yield return TitanActs.Over(0.75f, k => { float e = Fighter.Ease(k); Place(Mathf.Lerp(17f, 11.5f, e), e); BattleCamera.Shake(0.05f * k); });
        // and together
        const float Clap = 0.34f;
        h.near.speed = h.far.speed = 40f;
        Vector3 a0 = h.near.at, b0 = h.far.at;
        List<Component> pushed = new List<Component>();
        yield return TitanActs.Over(Clap, k => {
            float e = k * k * k;
            h.near.goal = Vector3.Slerp(a0, new Vector3(0.028f, 1.12f, -0.27f), e);
            h.far.goal = Vector3.Slerp(b0, new Vector3(-0.028f, 1.12f, -0.27f), e);
            Place(11.5f * (1f - e), 1f);
            foreach (int s in new[] { -1, 1 }) {                      // they shove the castle in from both sides
                Vector3 c = p + new Vector3(s * 11.5f * (1f - e), 0f, 0f);
                foreach (Component it in EclipseWeapons.In(c, R * 0.9f, owner)) {
                    if (pushed.Contains(it) || it is Commander) continue;
                    pushed.Add(it);
                    EclipseWeapons.Strike(it, def.damage * 0.3f, s < 0 ? DamageType.Fire : DamageType.Impact, it.transform.position, owner, new Vector3(-s * 7f, 1f, 0f));
                }
            }
        });
        TwinsSounds.Play(TwinsSounds.Join, null, 1f);
        BattleCamera.Shake(1f);
        TimeFX.SlowMo(0.12f, 0.2f);
        VFX.ScreenFlash(new Color(1f, 0.95f, 0.85f, 0.8f), 0.4f);
        Vector3 hands = (h.Palm(h.near) + h.Palm(h.far)) * 0.5f;
        FxLayers.Flash.Emit(hands + Vector3.back * 2f, Vector3.zero, 9f, 0.35f, new Color(1f, 0.92f, 0.78f));
        FxLayers.Shock.Emit(hands + Vector3.back * 2f, Vector3.zero, 12f, 0.5f, TwinsKit.Gold);
        for (int i = 0; i < 3; i++) FxLayers.Shock.Emit(EmpressKit.Front(p), Vector3.zero, 16f + 11f * i, 0.45f + 0.18f * i, i == 1 ? TwinsKit.Silver : TwinsKit.Gold);
        EclipseWeapons.Rays(p, 22, 26f, new Color(1f, 0.92f, 0.75f));
        Explosion.Create(p, def.radius, def.damage, def.force, owner, DamageType.Explosion, BlastStyle.Fire, 0.4f, true, 0f);
        if (foe != null && foe.IsAlive) EclipseWeapons.Strike(foe, OnCommander, DamageType.Magic, foe.AimPoint, owner, Vector3.up * 1.5f);
        // for a moment there is an eclipse over there, too
        Material ring = TwinsKit.Sky("SkyCorona", Color.white, true, 1.5f);
        TwinsKit.Disc(hold, "Corona", p + new Vector3(0f, 0f, -3.1f), R / 0.15f, ring);
        ring.renderQueue = 3097;
        ModelKit.SetLayer(hold.gameObject, Layers.Effect);
        yield return TitanActs.Over(0.9f, k => {
            float gone = 1f - Fighter.Ease(Mathf.Clamp01(k * 1.6f - 0.6f));
            sunMat.SetColor("_Color", Color.clear);
            moonMat.SetColor("_Color", new Color(0.01f, 0.008f, 0.02f, gone));
            ring.SetColor("_Color", new Color(1.7f, 1.5f, 1.25f, gone));
        });
        Object.Destroy(hold.gameObject);
        Object.Destroy(sunMat);
        Object.Destroy(moonMat);
        Object.Destroy(ring);
    }
}
