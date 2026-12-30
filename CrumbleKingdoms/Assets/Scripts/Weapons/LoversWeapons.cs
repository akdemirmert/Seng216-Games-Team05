using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// What each of the Lovers does alone. Hers go round a wall, his go through it.
//   Love Letter   folds itself into a paper bird; a click and it dives; butterflies
//   Moon Parasol  opens over the enemy, wanders with the wind, rains silver
//   Music Box     everything round it has to dance as long as it plays
//   Briar Rose    takes root, climbs, pulls tight, blooms
//   Five Cuts     a star drawn into the castle with a sword as long as a house
//   The Charge    he rides there himself
//   Oath Shield   (OathWall) stands before the castle, goes where the shot goes, takes it back to him
//   Walking Star  cartwheels through on its five points
public static class LoversWeapons {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register() {
        Add<LoveLetter>(WeaponId.LoveLetter); Add<MoonParasol>(WeaponId.Parasol); Add<DancingBox>(WeaponId.MusicBox); Add<BriarRose>(WeaponId.BriarRose);
        Add<FiveCuts>(WeaponId.FiveCuts); Add<StarCharge>(WeaponId.Charge); Add<OathCast>(WeaponId.OathShield); Add<WalkingStar>(WeaponId.WalkingStar);
    }

    static void Add<T>(WeaponId id) where T : Projectile {
        WeaponFactory.Register(id, (f, d, at, v) => {
            LoverBody b = LoversKit.Body(f);
            if (b != null && id != WeaponId.FiveCuts) b.Thrown(2.2f);        // it has left the hand (the sword stays in it)
            WeaponFactory.Spawn<T>(d.title, f, d, at, v);
        }, p => Picture(p, id));
    }

    // For the icon: the thing they hold, as large as the picture; IconRenderer turns every weapon, most of these stand up straight.
    public static GameObject Picture(Transform parent, WeaponId id) {
        GameObject root = ModelKit.Root(id.ToString(), parent);
        bool points = id == WeaponId.FiveCuts || id == WeaponId.Charge || id == WeaponId.BriarRose;
        Transform turn = EmpressKit.Pivot("Turn", root.transform, Vector3.zero), t = LoversArms.Build(turn, id);
        Bounds b = default;
        bool any = false;
        foreach (MeshFilter m in t.GetComponentsInChildren<MeshFilter>()) {
            Bounds l = m.sharedMesh.bounds;
            for (int i = 0; i < 8; i++) {
                Vector3 c = turn.InverseTransformPoint(m.transform.TransformPoint(l.center + Vector3.Scale(l.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1))));
                if (!any) { b = new Bounds(c, Vector3.zero); any = true; } else b.Encapsulate(c);
            }
        }
        float s = (points ? 1.9f : 1.55f) / Mathf.Max(b.size.x, b.size.y);
        t.localPosition = -b.center * s;
        t.localScale = Vector3.one * s;
        turn.localRotation = points ? Quaternion.Euler(0f, 0f, -90f) : Quaternion.Inverse(Quaternion.Euler(12f, -28f, 38f)) * Quaternion.Euler(-6f, 14f, 0f);
        return root;
    }

    public static float Roof(Vector3 p, float r) {
        float y = p.y;
        for (int i = -2; i <= 2; i++) y = Mathf.Max(y, TwinsKit.Top(p.x + r * 0.5f * i, p.y + 14f, out _));
        return y;
    }

    public static void Petals(Vector3 p, int n, float speed, Color c) {
        for (int i = 0; i < n; i++) FxLayers.Ember.Emit(EmpressKit.Front(p), new Vector3(Random.Range(-1f, 1f), Random.Range(-0.2f, 1.2f), 0f) * speed, Random.Range(0.12f, 0.3f), Random.Range(0.6f, 1.3f), c);
    }

    public static void Stars(Vector3 p, int n, float speed, Color c) {
        for (int i = 0; i < n; i++) FxLayers.Star.Emit(EmpressKit.Front(p), (Vector3)Random.insideUnitCircle * speed, Random.Range(0.2f, 0.55f), Random.Range(0.5f, 1.1f), c);
    }
}

// Common to them: the thing flies, the first contact starts what it does (Act), and the turn waits for it.
public abstract class LoversDeed : Projectile {
    protected bool at;                                        // it has arrived
    protected Transform thing;
    public override bool CanActivate => false;

    protected Commander Foe => EmpressKit.NearestEnemy(owner);

    protected void Fly(WeaponId id, float scale, float mass, Vector3 velocity, float r, Color trail) {
        maxLifetime = 13f;
        thing = LoversArms.Build(transform, id);
        thing.localScale = Vector3.one * scale;
        SphereCollider c = gameObject.AddComponent<SphereCollider>();
        c.radius = r;
        AddBody(mass, velocity);
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
        VFX.Trail(transform, trail, r * 1.2f, 0.4f);
    }

    protected virtual void OnCollisionEnter(Collision c) { if (!finished && !at) Arrive(c.contactCount > 0 ? c.GetContact(0).point : transform.position); }

    protected void Arrive(Vector3 p) {
        at = true;
        RaiseImpact(p);
        Halt();
        StartCoroutine(Act(p));
    }

    protected abstract IEnumerator Act(Vector3 p);

    protected void Look(Vector3 p, float far, float seconds) { if (BattleCamera.I != null) BattleCamera.I.Shot(new Vector2(p.x, p.y), far, seconds); }
}

// ================================================================== hers
public class LoveLetter : LoversDeed {
    const float OnCommander = 5.4f, Dive = 31f;
    const int Butterflies = 16, OnHim = 3;
    Transform bird, left, right;
    bool diving;
    Vector3 goal;
    public override bool CanActivate => def != null && !activated && !finished && !at;

    protected override void OnLaunch(Vector3 velocity) {
        Fly(WeaponId.LoveLetter, 1.7f, 0.8f, velocity, 0.32f, LoversKit.RoseHdr * 0.4f);
        bird = Bird(transform, out left, out right);
        bird.localScale = Vector3.zero;
        LoversSounds.Play(LoversSounds.Paper, transform.position, 0.9f);
        LoversSounds.Play(LoversSounds.Flutter, transform.position, 0.6f);
    }

    // Folded paper: a pointed body, a neck with a beak, a tail, two wings with a crease.
    public static Transform Bird(Transform parent, out Transform left, out Transform right) {
        Transform t = EmpressKit.Pivot("Paper bird", parent, Vector3.zero);
        Material paper = Mats.Emissive(new Color(1f, 0.96f, 0.9f), new Color(0.14f, 0.12f, 0.12f), 0.15f), pink = Mats.Emissive(new Color(1f, 0.66f, 0.74f), new Color(0.2f, 0.06f, 0.08f), 0.2f);
        ModelKit.MeshPart(t, MeshKit.Cone(4, 0.2f, 0.75f), new Vector3(-0.1f, 0f, 0f), new Vector3(1f, 1f, 0.7f), paper, new Vector3(0f, 0f, -90f));
        ModelKit.MeshPart(t, MeshKit.Cone(4, 0.2f, 0.85f), new Vector3(-0.1f, 0f, 0f), new Vector3(1f, 1f, 0.5f), pink, new Vector3(0f, 0f, 70f));
        ModelKit.MeshPart(t, MeshKit.Cone(4, 0.1f, 0.5f), new Vector3(0.4f, 0.02f, 0f), new Vector3(1f, 1f, 0.6f), paper, new Vector3(0f, 0f, -38f));
        ModelKit.MeshPart(t, MeshKit.Cone(4, 0.07f, 0.26f), new Vector3(0.69f, 0.39f, 0f), new Vector3(1f, 1f, 0.6f), pink, new Vector3(0f, 0f, -115f));
        Mesh wing = LoversKit.Keep("paper wing", () => {
            List<Vector3> v = new List<Vector3> { new Vector3(0.35f, 0f, 0f), new Vector3(-0.32f, 0f, 0f), new Vector3(0.05f, 0.08f, 0.5f), new Vector3(-0.38f, 0f, 1.05f) };
            return MeshKit.FlatShaded(v, new List<int> { 0, 1, 2, 1, 3, 2, 0, 2, 3, 0, 2, 1, 1, 2, 3, 0, 3, 2 }, "Paper wing");
        });
        left = EmpressKit.Pivot("Left", t, new Vector3(0.05f, 0.08f, 0.04f));
        right = EmpressKit.Pivot("Right", t, new Vector3(0.05f, 0.08f, -0.04f));
        ModelKit.MeshPart(left, wing, Vector3.zero, Vector3.one, paper);
        ModelKit.MeshPart(right, wing, Vector3.zero, new Vector3(1f, 1f, -1f), paper);
        return t;
    }

    void Update() {
        if (at || rb == null) return;
        float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.5f, age));
        thing.localScale = Vector3.one * 1.7f * (1f - k);
        thing.localRotation = Quaternion.Euler(0f, 720f * age, 40f * k);
        bird.localScale = new Vector3(1f, 1f, 1f) * (1.15f * k);
        FaceVelocity(rb.linearVelocity);
        bird.localRotation = Quaternion.Euler(travelDir < 0 ? 180f : 0f, 0f, 0f) * Quaternion.Euler(diving ? 0f : -24f, 0f, 0f);
        float flap = diving ? 62f : 28f * Mathf.Sin(age * 13f) + 12f;
        left.localRotation = Quaternion.Euler(-flap, 0f, 0f);
        right.localRotation = Quaternion.Euler(flap, 0f, 0f);
        if (Random.value < Time.deltaTime * 14f) LoversWeapons.Petals(transform.position, 1, 0.6f, LoversKit.RoseHdr * 0.4f);
    }

    protected override void OnActivate() {
        diving = true;
        goal = Foe != null ? Foe.AimPoint : transform.position + Vector3.down * 9f;
        Camera cam = Camera.main;
        if (owner != null && owner.IsHuman && Mouse.current != null && cam != null) {
            Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
            if (ray.direction.z > 1e-3f) goal = ray.origin - ray.direction * (ray.origin.z / ray.direction.z);
        }
        goal.z = 0f;
        rb.useGravity = false;
        gravityScale = 1f;
        windFactor = 0f;
        LoversSounds.Play(LoversSounds.Whoosh, transform.position, 0.9f, 1.3f);
        FxLayers.Shock.Emit(EmpressKit.Front(transform.position), Vector3.zero, 2.4f, 0.3f, LoversKit.Rose);
    }

    protected override void FixedUpdate() {
        base.FixedUpdate();
        if (!diving || at || finished) return;
        Vector3 d = goal - transform.position;
        if (d.magnitude < 0.7f) { Arrive(transform.position); return; }
        rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, d.normalized * Dive, 0.35f);
    }

    protected override IEnumerator Act(Vector3 p) {
        bird.gameObject.SetActive(false);
        thing.gameObject.SetActive(false);
        Look(p + Vector3.up, 24f, 0.5f);
        LoversSounds.Play(LoversSounds.Paper, p, 1f, 0.8f);
        LoversSounds.Play(LoversSounds.Flutter, p, 1f);
        Explosion.Create(p, def.radius, def.damage, def.force, owner, DamageType.Impact, BlastStyle.Small, 0.3f, false, 0.25f);
        FxLayers.Flash.Emit(EmpressKit.Front(p), Vector3.zero, 3.6f, 0.2f, new Color(1f, 0.8f, 0.85f));
        FxLayers.Shock.Emit(EmpressKit.Front(p), Vector3.zero, 5f, 0.4f, LoversKit.Rose);
        LoversWeapons.Petals(p, 26, 6f, LoversKit.RoseHdr * 0.5f);
        BattleCamera.Shake(0.18f);
        List<Component> prey = EclipseWeapons.In(p, 5.2f, owner);
        int man = 0;
        Commander foe = Foe;
        Transform[] fly = new Transform[Butterflies], a = new Transform[Butterflies], b = new Transform[Butterflies];
        Vector3[] v = new Vector3[Butterflies];
        Component[] to = new Component[Butterflies];
        for (int i = 0; i < Butterflies; i++) {
            fly[i] = Butterfly(transform, i, out a[i], out b[i]);
            fly[i].position = p + (Vector3)Random.insideUnitCircle * 0.4f + Vector3.back * 1.4f;
            v[i] = (Vector3)Random.insideUnitCircle.normalized * Random.Range(4f, 9f) + Vector3.up * 3f;
            if (prey.Count > 0) to[i] = prey[Random.Range(0, prey.Count)];
        }
        int left = Butterflies;
        for (float t = 0f; t < 2.6f && left > 0; t += Time.deltaTime) {
            for (int i = 0; i < Butterflies; i++) {
                if (fly[i] == null) continue;
                Vector3 q = fly[i].position, wander = new Vector3(Mathf.Sin(t * 7f + i * 2.1f), Mathf.Cos(t * 9f + i * 1.3f), 0f) * 5f;
                bool hunts = t > 0.45f + 0.05f * i && to[i] != null && (!(to[i] is Block bl) || bl.IsAlive);
                Vector3 want = hunts ? (to[i].transform.position - q).normalized * 15f + wander * 0.6f : wander + Vector3.up * 1.2f;
                want.z = 0f;
                v[i] = Vector3.Lerp(v[i], want, Time.deltaTime * (hunts ? 7f : 3f));
                q += v[i] * Time.deltaTime;
                fly[i].position = new Vector3(q.x, q.y, -1.5f);
                fly[i].rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(v[i].y, v[i].x) * Mathf.Rad2Deg - 90f) * Quaternion.Euler(-35f, 0f, 0f);
                float flap = 58f * Mathf.Sin(t * 34f + i);
                a[i].localRotation = Quaternion.Euler(0f, flap, 0f); b[i].localRotation = Quaternion.Euler(0f, -flap, 0f);
                if (!hunts || ((Vector2)(to[i].transform.position - q)).magnitude > 0.75f) continue;
                Commander him = to[i] as Commander;
                if (him == null || man++ < OnHim) Hit(to[i], him != null ? OnCommander : def.damage * 0.62f, DamageType.Pierce, q, owner, v[i].normalized * 3f);
                LoversSounds.Play(LoversSounds.Snip, q, 0.7f, Random.Range(0.85f, 1.25f));
                FxLayers.Ray.Emit(EmpressKit.Front(q), v[i].normalized * 4f, 0.14f, 0.16f, LoversKit.RoseHdr * 0.6f);
                LoversWeapons.Petals(q, 5, 2.4f, LoversKit.RoseHdr * 0.5f);
                Destroy(fly[i].gameObject);
                fly[i] = null;
                left--;
            }
            yield return null;
        }
        for (float t = 0f; t < 0.25f; t += Time.deltaTime) { foreach (Transform f in fly) if (f != null) f.localScale *= 1f - Time.deltaTime * 8f; yield return null; }
        Finish(true);
    }

    static Transform Butterfly(Transform parent, int i, out Transform a, out Transform b) {
        Transform t = EmpressKit.Pivot("Butterfly", parent, Vector3.zero);
        t.localScale = Vector3.one * Random.Range(0.58f, 0.85f);
        Material m = i % 3 == 0 ? Mats.Emissive(new Color(1f, 0.95f, 0.9f), new Color(0.35f, 0.25f, 0.25f)) : i % 3 == 1 ? Mats.Emissive(new Color(1f, 0.5f, 0.62f), new Color(0.6f, 0.1f, 0.2f)) : Mats.Emissive(new Color(0.75f, 0.8f, 1f), new Color(0.25f, 0.3f, 0.7f));
        Mesh wing = LoversKit.Keep("butterfly", () => MeshKit.FlatShaded(new List<Vector3> { Vector3.zero, new Vector3(0.35f, 0.62f, 0f), new Vector3(0.78f, 0.55f, 0f), new Vector3(0.72f, 0.1f, 0f), new Vector3(0.5f, -0.42f, 0f), new Vector3(0.18f, -0.5f, 0f) },
            new List<int> { 0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 5, 0, 2, 1, 0, 3, 2, 0, 4, 3, 0, 5, 4 }, "Butterfly"));
        a = EmpressKit.Pivot("A", t, Vector3.zero); b = EmpressKit.Pivot("B", t, Vector3.zero);
        ModelKit.MeshPart(a, wing, Vector3.zero, Vector3.one, m); ModelKit.MeshPart(b, wing, Vector3.zero, new Vector3(-1f, 1f, 1f), m);
        ModelKit.MeshPart(t, WorldMeshes.Ball(0.08f), Vector3.zero, new Vector3(1f, 4f, 1f), LoversKit.Ink);
        ModelKit.Shadows(t.gameObject, false, false);
        ModelKit.SetLayer(t.gameObject, Layers.Effect);
        return t;
    }
}

public class MoonParasol : LoversDeed {
    const float Rain = 3.4f, Wide = 2.3f, OnCommander = 4f;
    Transform canopy;

    protected override void OnLaunch(Vector3 velocity) {
        Fly(WeaponId.Parasol, 1.5f, 1.2f, velocity, 0.35f, LoversKit.SilverHdr * 0.3f);
        canopy = thing.Find("Canopy");
        canopy.localScale = new Vector3(0.24f, 1.7f, 0.24f);                      // shut
        thing.localPosition = Vector3.zero;
        LoversSounds.Play(LoversSounds.Whoosh, transform.position, 0.8f, 1.2f);
    }

    void Update() {
        if (at || rb == null) return;
        FaceVelocity(rb.linearVelocity);
        thing.localRotation = Quaternion.Euler(0f, 900f * age, 0f) * Quaternion.identity;
        thing.localRotation = Quaternion.Euler(0f, 0f, -90f) * Quaternion.Euler(0f, 900f * age, 0f);
        thing.localPosition = Vector3.left * 0.6f;
    }

    protected override IEnumerator Act(Vector3 p) {
        Vector3 from = transform.position, hang = new Vector3(p.x - travelDir * 1.2f, LoversWeapons.Roof(p, 3f) + 3.4f, -0.6f);
        Quaternion lay = transform.rotation;
        thing.localPosition = Vector3.zero;
        thing.localRotation = Quaternion.identity;
        Look(new Vector3(p.x, (p.y + hang.y) * 0.5f + 1f, 0f), Mathf.Max(27f, (hang.y - p.y) * 1.9f + 15f), 0.7f);
        TwinsKit.Arm(owner, 60f);
        for (float t = 0f; t < 0.55f; t += Time.deltaTime) {                       // up, and open
            float k = Mathf.SmoothStep(0f, 1f, t / 0.55f), o = Fighter.Ease(Mathf.InverseLerp(0.3f, 0.55f, t));
            transform.position = Vector3.Lerp(from, hang, k);
            transform.rotation = Quaternion.Slerp(lay * Quaternion.Euler(0f, 0f, -90f), Quaternion.Euler(0f, 0f, 0f), k);
            thing.localScale = Vector3.one * Mathf.Lerp(1.5f, Wide / 0.44f * 0.62f, k);
            canopy.localScale = Vector3.Lerp(new Vector3(0.24f, 1.7f, 0.24f), new Vector3(1.62f, 1.25f, 1.62f), o);
            if (t < 0.3f && t + Time.deltaTime >= 0.3f) { LoversSounds.Play(LoversSounds.Open, transform.position, 1f); LoversWeapons.Stars(transform.position + Vector3.up * 2f, 16, 5f, LoversKit.SilverHdr * 0.5f); }
            yield return null;
        }
        List<Transform> drops = new List<Transform>();
        float next = 0f, last = 0f;
        Commander foe = Foe;
        Vector3 c = hang;
        for (float t = 0f; t < Rain || drops.Count > 0; t += Time.deltaTime) {
            bool rains = t < Rain;
            if (rains) {
                c.x += (travelDir * 0.75f + BattleManager.Wind * 0.18f) * Time.deltaTime;
                transform.position = c + new Vector3(0f, 0.22f * Mathf.Sin(t * 2.2f), 0f);
                transform.rotation = Quaternion.Euler(-10f, 0f, 7f * Mathf.Sin(t * 1.7f) - BattleManager.Wind);
                canopy.localRotation = Quaternion.Euler(0f, 120f * t, 0f);
                TwinsKit.Arm(owner, 150f + 8f * Mathf.Sin(t * 5f));                     // she turns hers, it turns
                for (next -= Time.deltaTime; next <= 0f; next += 0.05f) {
                    Transform d = ModelKit.MeshPart(null, WorldMeshes.Ball(0.17f), new Vector3(c.x + Random.Range(-1f, 1f) * Wide * 1.3f, c.y + 2.2f, 0f), new Vector3(0.75f, 2.6f, 0.75f), TwinsKit.SilverLight).transform;
                    d.gameObject.layer = Layers.Effect;
                    drops.Add(d);
                }
            } else {                                                              // it shuts and goes with the wind
                float k = Mathf.Clamp01((t - Rain) / 0.5f);
                canopy.localScale = Vector3.Lerp(new Vector3(1.62f, 1.25f, 1.62f), new Vector3(0.24f, 1.7f, 0.24f), k * 2f);
                transform.position += new Vector3(travelDir * 3f, 12f, 0f) * (k * Time.deltaTime);
                thing.localScale *= 1f - Time.deltaTime * 2.6f * k;
            }
            for (int i = drops.Count - 1; i >= 0; i--) {
                Vector3 a = drops[i].position, b = a + Vector3.down * 24f * Time.deltaTime;
                FxLayers.Glow.Emit(a + Vector3.back * 0.3f, Vector3.zero, 1.1f, 0.05f, LoversKit.SilverHdr * 0.22f);
                float hit = TwinsKit.Top(a.x, a.y, out Collider what);
                if (b.y > hit) { drops[i].position = b; continue; }
                Vector3 q = new Vector3(a.x, hit, 0f);
                Destroy(drops[i].gameObject);
                drops.RemoveAt(i);
                FxLayers.Star.Emit(EmpressKit.Front(q), Vector3.zero, 1.3f, 0.3f, LoversKit.SilverHdr * 0.6f);
                if (Random.value < 0.4f) FxLayers.Shock.Emit(EmpressKit.Front(q), Vector3.zero, 2.2f, 0.3f, LoversKit.Silver);
                for (int s = 0; s < 3; s++) FxLayers.Droplet.Emit(EmpressKit.Front(q), new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(2f, 5f), 0f), Random.Range(0.08f, 0.16f), 0.5f, new Color(0.85f, 0.92f, 1f, 0.9f));
                if (Time.time > last + 0.06f) { last = Time.time; LoversSounds.Play(LoversSounds.Drop, q, 0.6f, new[] { 1f, 1.122f, 1.26f, 1.498f, 1.682f }[Random.Range(0, 5)] * 0.75f); BattleCamera.Shake(0.05f); }
                if (hit <= World.WaterY + 0.1f) continue;
                Explosion.Create(q + Vector3.down * 0.15f, def.radius, def.damage, def.force, owner, DamageType.Impact, BlastStyle.Small, 0.1f, false, 0f);
                if (foe != null && foe.IsAlive && what != null && what.GetComponentInParent<Commander>() == foe) Hit(foe, OnCommander, DamageType.Impact, q, owner, Vector3.zero);
            }
            yield return null;
        }
        if (owner != null && owner.CommanderAlive) owner.commander.ResetPose();
        Finish(true);
    }
}

public class DancingBox : LoversDeed {
    const float OnCommander = 4.5f, Beats = 9f;
    Transform disc;

    protected override void OnLaunch(Vector3 velocity) {
        Fly(WeaponId.MusicBox, 1.9f, 3f, velocity, 0.36f, LoversKit.SilverHdr * 0.25f);
        thing.localPosition = Vector3.down * 0.3f;
        disc = thing.Find("Disc");
        disc.localScale = new Vector3(1f, 0.05f, 1f);                             // the two of them are still inside
        disc.localPosition = new Vector3(0f, 0.1f, 0f);
        LoversSounds.Play(LoversSounds.Chime, transform.position, 0.8f);
    }

    void Update() { if (!at) thing.localRotation = Quaternion.Euler(0f, 0f, -300f * travelDir * age); }

    protected override IEnumerator Act(Vector3 p) {
        float floor = TwinsKit.Top(p.x, p.y + 0.6f, out _);
        transform.position = new Vector3(p.x, Mathf.Max(floor, World.WaterY) + 0.3f, -0.9f);
        thing.localRotation = Quaternion.identity;
        Vector3 c = transform.position + Vector3.up * 1.9f;
        c.z = 0f;
        Look(c + Vector3.up * 0.8f, 25f, 0.7f);
        LoversSounds.Play(LoversSounds.Stamp, p, 0.7f, 1.3f);
        Transform ghosts = LoversArms.Couple(transform, Vector3.zero, 0.01f, LightOf(new Color(0.75f, 0.82f, 1f), 0.9f), LightOf(new Color(1f, 0.83f, 0.5f), 0.9f));
        for (float t = 0f; t < 0.4f; t += Time.deltaTime) {
            float k = Fighter.Ease(t / 0.4f);
            disc.localScale = new Vector3(1f, Mathf.Max(0.05f, k), 1f);
            disc.localPosition = new Vector3(0f, Mathf.Lerp(0.1f, 0.18f, k), 0f);
            yield return null;
        }
        LoversSounds.Play(LoversSounds.Tune, p, 1f);
        // everything of his round it takes a partner
        List<Rigidbody> dancers = new List<Rigidbody>();
        List<Vector2> place = new List<Vector2>();                                // angle, distance
        foreach (Component it in EclipseWeapons.In(c, def.radius, owner)) {
            Rigidbody r = it is Commander cm ? cm.rb : ((Block)it).rb;
            if (r == null || r.isKinematic) continue;
            Vector3 d = r.worldCenterOfMass - c;
            dancers.Add(r);
            place.Add(new Vector2(Mathf.Atan2(d.y, d.x), Mathf.Clamp(d.magnitude, 1.5f, def.radius)));
        }
        float whole = Beats * LoversSounds.TuneBeat;
        int beat = -1;
        for (float t = 0f; t < whole; ) {
            float dt = Time.fixedDeltaTime, in_ = Mathf.Clamp01(t / 0.5f), b = t / LoversSounds.TuneBeat;
            t += dt;
            if ((int)b != beat) {
                beat = (int)b;
                FxLayers.Shock.Emit(EmpressKit.Front(c), Vector3.zero, beat % 3 == 0 ? 7.5f : 4.5f, 0.45f, beat % 3 == 0 ? LoversKit.Gold : LoversKit.Silver);
                BattleCamera.Shake(beat % 3 == 0 ? 0.12f : 0.05f);
                foreach (Rigidbody r in dancers) if (r != null && beat % 3 == 0) {
                    Component it = r.GetComponent<Commander>();
                    Hit(it != null ? it : r, it != null ? OnCommander : def.damage * 0.4f, DamageType.Crush, r.position, owner, Vector3.zero);
                }
                LoversWeapons.Stars(c, 5, 5f, LoversKit.GoldHdr * 0.4f);
            }
            float turn = travelDir * -2.5f * t, hop = 0.42f * Mathf.Abs(Mathf.Sin(b * Mathf.PI));
            for (int i = 0; i < dancers.Count; i++) {
                Rigidbody r = dancers[i];
                if (r == null || r.isKinematic) continue;
                float a = place[i].x + turn * 1.25f, d = place[i].y * (1f + 0.1f * Mathf.Sin(b * Mathf.PI * 2f / 3f));
                Vector3 want = c + new Vector3(Mathf.Cos(a) * d, Mathf.Sin(a) * d * 0.72f + 0.9f + hop, 0f);
                r.linearVelocity = Vector3.Lerp(r.linearVelocity, Vector3.ClampMagnitude((want - r.worldCenterOfMass) * 7f, 11f), in_);
                r.angularVelocity = new Vector3(0f, 0f, 1.6f * Mathf.Sin(b * Mathf.PI));
            }
            ghosts.localScale = Vector3.one * 2.5f * Fighter.Ease(Mathf.Min(1f, t / 0.4f));
            ghosts.localPosition = new Vector3(0f, 0.2f + 0.14f * Mathf.Abs(Mathf.Sin(b * Mathf.PI)), -0.3f);
            ghosts.localRotation = Quaternion.Euler(0f, -230f * t, 6f * Mathf.Sin(b * Mathf.PI * 2f / 3f));
            disc.localRotation = Quaternion.Euler(0f, -230f * t, 0f);
            if (Random.value < 0.4f) FxLayers.Star.Emit(EmpressKit.Front(c) + (Vector3)Random.insideUnitCircle * def.radius, Vector3.up * 0.7f, Random.Range(0.15f, 0.4f), 0.7f, Random.value < 0.5f ? LoversKit.SilverHdr * 0.5f : LoversKit.GoldHdr * 0.4f);
            yield return new WaitForFixedUpdate();
        }
        // the lid falls shut in the middle of the last bar
        LoversSounds.Play(LoversSounds.Pit, p, 0.9f, 0.7f);
        LoversSounds.Play(LoversSounds.Crash, p, 0.9f, 1.1f);
        FxLayers.Flash.Emit(EmpressKit.Front(c), Vector3.zero, 5f, 0.2f, new Color(0.9f, 0.86f, 1f));
        BattleCamera.Shake(0.45f);
        foreach (Rigidbody r in dancers) {
            if (r == null || r.isKinematic) continue;
            Commander man = r.GetComponent<Commander>();
            Vector3 d = (r.worldCenterOfMass - c).normalized;
            r.linearVelocity = man != null ? new Vector3(0f, 1.5f, 0f) : d * def.force + Vector3.down * 5f;
            Hit(man != null ? man : (Component)r, man != null ? OnCommander : def.damage, DamageType.Crush, r.position, owner, Vector3.zero);
        }
        for (float t = 0f; t < 0.3f; t += Time.deltaTime) { ghosts.localScale *= 1f - Time.deltaTime * 9f; transform.localScale = Vector3.one * (1f - t / 0.3f); yield return null; }
        VFX.MagicBurst(p, LoversKit.Silver, 0.8f);
        Finish(true);
    }

    public static Material LightOf(Color c, float k) { return Mats.Emissive(c, c * (k * 1.6f)); }
}

public class BriarRose : LoversDeed {
    const float OnCommander = 4.5f, Grow = 1.15f;
    const int Vines = 6, Pulls = 3;

    class Vine { public List<Vector3> path = new List<Vector3>(); public List<Component> held = new List<Component>(); public List<Transform> parts = new List<Transform>(); public Transform bud; }

    protected override void OnLaunch(Vector3 velocity) {
        Fly(WeaponId.BriarRose, 1.6f, 1.2f, velocity, 0.3f, new Color(1.6f, 0.1f, 0.25f));
        thing.localRotation = Quaternion.Euler(0f, 0f, -90f);
        LoversSounds.Play(LoversSounds.Whoosh, transform.position, 0.7f, 1.4f);
    }

    void Update() {
        if (at || rb == null) return;
        FaceVelocity(rb.linearVelocity);
        if (Random.value < Time.deltaTime * 16f) LoversWeapons.Petals(transform.position, 1, 0.8f, new Color(1.7f, 0.12f, 0.3f));
    }

    protected override IEnumerator Act(Vector3 p) {
        transform.position = new Vector3(p.x, p.y, -0.9f);
        transform.rotation = Quaternion.identity;
        thing.localRotation = Quaternion.Euler(0f, 0f, -14f * travelDir);
        Look(p + Vector3.up * 1.2f, 23f, 0.6f);
        List<Component> near = EclipseWeapons.In(p, 6f, owner), free = new List<Component>(near);
        Commander foe = Foe;
        Material green = Mats.Lit(new Color(0.12f, 0.36f, 0.2f), 0.35f), thorn = Mats.Lit(new Color(0.45f, 0.5f, 0.25f), 0.4f);
        List<Vine> vines = new List<Vine>();
        for (int n = 0; n < Vines; n++) {                                         // each goes from one thing to the next that is close and nobody has yet
            Vine v = new Vine();
            Vector3 q = p, heading = Quaternion.Euler(0f, 0f, 90f - travelDir * Mathf.Lerp(-55f, 80f, n / (Vines - 1f))) * Vector3.right;
            v.path.Add(p + Vector3.down * 0.2f);
            for (int s = 0; s < 4; s++) {
                Component best = null;
                float score = 3.1f;
                foreach (Component c in free) {
                    Vector3 d = c.transform.position - q;
                    d.z = 0f;
                    float w = d.magnitude - 1.1f * Vector3.Dot(d.normalized, heading);
                    if (d.magnitude > 0.2f && w < score) { score = w; best = c; }
                }
                Vector3 to;
                if (best != null) { free.Remove(best); v.held.Add(best); to = best.transform.position; heading = Vector3.Lerp(heading, (to - q).normalized, 0.5f).normalized; }
                else to = q + (Quaternion.Euler(0f, 0f, Random.Range(-35f, 35f)) * heading) * 1.1f;
                to.z = 0f;
                Vector3 side = Vector3.Cross((to - q).normalized, Vector3.forward);
                for (int k = 1; k <= 4; k++) v.path.Add(Vector3.Lerp(q, to, k / 4f) + side * (0.34f * Mathf.Sin(k / 4f * Mathf.PI) * (s % 2 == 0 ? 1f : -1f)));
                q = to;
            }
            for (int i = 0; i + 1 < v.path.Count; i++) {
                float r = Mathf.Lerp(0.15f, 0.05f, i / (float)v.path.Count);
                Vector3 z = Vector3.back * (0.98f + 0.05f * (n % 3)), a = v.path[i] + z, b = v.path[i + 1] + z;
                Transform t = EmpressKit.Pivot("Stem", transform, transform.InverseTransformPoint(a));
                t.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
                float l = (b - a).magnitude;
                ModelKit.MeshPart(t, WorldMeshes.Frustum(6, r, r * 0.9f, l), Vector3.zero, Vector3.one, green);
                ModelKit.MeshPart(t, WorldMeshes.Ball(r), Vector3.zero, Vector3.one, green);
                for (int s = -1; s <= 1; s += 2) ModelKit.MeshPart(t, MeshKit.Cone(4, r * 0.55f, 0.24f), new Vector3(s * r * 0.7f, l * (0.35f + 0.3f * (s + 1) * 0.5f), 0f), Vector3.one, thorn, new Vector3(0f, 0f, -s * 66f));
                if (i % 3 == 1) ModelKit.MeshPart(t, WorldMeshes.Ball(0.17f), new Vector3(0.2f * (i % 2 == 0 ? 1f : -1f), l * 0.5f, -0.03f), new Vector3(1.3f, 0.55f, 0.25f), Mats.Lit(new Color(0.17f, 0.5f, 0.27f), 0.35f), new Vector3(0f, 0f, i % 2 == 0 ? 30f : -30f));
                t.localScale = Vector3.zero;
                v.parts.Add(t);
            }
            v.bud = LoversArms.Bloom(transform, transform.InverseTransformPoint(v.path[v.path.Count - 1] + Vector3.back * 1.1f), 0.001f);
            vines.Add(v);
        }
        ModelKit.SetLayer(gameObject, Layers.Effect);
        LoversSounds.Play(LoversSounds.Creep, p, 1f);
        for (float t = 0f; t < Grow; t += Time.deltaTime) {
            foreach (Vine v in vines) for (int i = 0; i < v.parts.Count; i++) {
                float k = Mathf.Clamp01(t / Grow * (v.parts.Count + 1f) - i);
                v.parts[i].localScale = new Vector3(Mathf.Sqrt(k), k, Mathf.Sqrt(k));
            }
            BattleCamera.Shake(0.02f);
            yield return null;
        }
        bool man = false;
        for (int n = 0; n < Pulls; n++) {                                         // tight, tighter
            LoversSounds.Play(LoversSounds.Squeeze, p, 0.9f, 1f - 0.08f * n);
            BattleCamera.Shake(0.14f + 0.05f * n);
            foreach (Vine v in vines) foreach (Component c in v.held) {
                if (c == null) continue;
                bool him = c is Commander;
                man |= him;
                Hit(c, him ? OnCommander : def.damage * 0.5f, DamageType.Crush, c.transform.position, owner, (p - c.transform.position).normalized * (him ? 0.5f : 2.5f));
                VFX.Dust(c.transform.position, 0.5f);
            }
            for (float t = 0f; t < 0.3f; t += Time.deltaTime) {
                float s = 1f + 0.35f * Mathf.Sin(t / 0.3f * Mathf.PI);
                foreach (Vine v in vines) foreach (Transform part in v.parts) part.localScale = new Vector3(s, 1f, s);
                yield return null;
            }
        }
        for (float t = 0f; t < 0.4f; t += Time.deltaTime) { foreach (Vine v in vines) v.bud.localScale = Vector3.one * 0.42f * Fighter.Ease(t / 0.4f); yield return null; }
        for (int n = 0; n < Vines; n++) {                                         // and blooms, one after the other
            Vector3 b = vines[n].path[vines[n].path.Count - 1];
            LoversSounds.Play(LoversSounds.Bloom, b, 0.75f, 0.9f + 0.09f * n);
            Explosion.Create(b, def.radius, def.damage, def.force, owner, DamageType.Magic, BlastStyle.Small, 0.3f, false, man ? 0f : 0.2f);
            FxLayers.Shock.Emit(EmpressKit.Front(b), Vector3.zero, 4.4f, 0.35f, LoversKit.Rose);
            FxLayers.Flash.Emit(EmpressKit.Front(b), Vector3.zero, 2.6f, 0.18f, new Color(1f, 0.5f, 0.55f));
            LoversWeapons.Petals(b, 18, 6f, new Color(1.9f, 0.14f, 0.34f));
            BattleCamera.Shake(0.2f);
            vines[n].bud.gameObject.SetActive(false);
            yield return new WaitForSeconds(0.1f);
        }
        for (float t = 0f; t < 0.45f; t += Time.deltaTime) { foreach (Vine v in vines) foreach (Transform part in v.parts) part.localScale = new Vector3(1f, 1f, 1f) * (1f - t / 0.45f); thing.localScale = Vector3.one * 1.6f * (1f - t / 0.45f); yield return null; }
        Finish(true);
    }
}

// ================================================================== his
public class FiveCuts : LoversDeed {
    const float R = 3.1f, OnCommander = 4.5f, Long = 2.7f;

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 12f;
        thing = LoversArms.Star(transform, Vector3.zero, 0.3f);
        SphereCollider c = gameObject.AddComponent<SphereCollider>();
        c.radius = 0.3f;
        AddBody(1.6f, velocity);
        VFX.Trail(transform, LoversKit.GoldHdr * 0.5f, 0.5f, 0.45f);
        LoversSounds.Play(LoversSounds.Cut, transform.position, 0.9f, 0.9f);
    }

    void Update() { if (!at) thing.Rotate(0f, 0f, -700f * travelDir * Time.deltaTime); }

    protected override IEnumerator Act(Vector3 p) {
        thing.gameObject.SetActive(false);
        Vector3 c = p + new Vector3(travelDir * 1.1f, 0.5f, 0f);
        Look(c, 24f, 0.6f);
        Transform sword = EmpressKit.Pivot("Sword of light", transform, Vector3.zero);
        LoversArms.Sword(sword);
        ModelKit.SetLayer(sword.gameObject, Layers.Effect);
        ModelKit.Shadows(sword.gameObject, false, false);
        // the five points in the order in which one draws a star
        Vector3[] tip = new Vector3[6];
        for (int i = 0; i < 6; i++) { float a = (90f + 144f * i * -travelDir) * Mathf.Deg2Rad; tip[i] = c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * R; }
        LineRenderer line = new GameObject("Star").AddComponent<LineRenderer>();
        line.transform.SetParent(transform, false);
        line.sharedMaterial = FxAssets.Additive(FxAssets.Beam, 2f);
        line.widthMultiplier = 0.5f;
        line.numCornerVertices = 2;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.startColor = line.endColor = LoversKit.Gold;
        Vector3 Z(Vector3 v) { v.z = VFX.FrontZ - 0.1f; return v; }
        for (float t = 0f; t < 0.25f; t += Time.deltaTime) { sword.position = Z(tip[0]) + Vector3.up * 1.5f * (1f - t / 0.25f); sword.rotation = Quaternion.Euler(0f, 0f, -20f * travelDir); sword.localScale = Vector3.one * Long * Fighter.Ease(t / 0.25f); yield return null; }
        for (int n = 0; n < 5; n++) {
            Vector3 a = tip[n], b = tip[n + 1], d = (b - a).normalized;
            float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            HashSet<Component> cut = new HashSet<Component>();
            LoversSounds.Play(LoversSounds.Cut, a, 1f, 0.85f + 0.07f * n);
            const float Time_ = 0.13f;
            for (float t = 0f; t < Time_; ) {
                t += Time.fixedDeltaTime;
                float k = Mathf.Clamp01(t / Time_), e = k * k * (3f - 2f * k);
                Vector3 q = Vector3.Lerp(a, b, e);
                TwinsKit.Arm(owner, n % 2 == 0 ? Mathf.Lerp(170f, 40f, e) : Mathf.Lerp(40f, 170f, e));       // he does it over there, it happens here
                sword.position = Z(q) - d * 0.2f;
                sword.rotation = Quaternion.Euler(0f, 0f, angle - 90f + (n % 2 == 0 ? 62f : -62f));
                line.positionCount = n + 2;
                for (int i = 0; i <= n; i++) line.SetPosition(i, Z(tip[i]));
                line.SetPosition(n + 1, Z(q));
                foreach (Component it in EclipseWeapons.In(q, 0.75f, owner)) {
                    if (!cut.Add(it)) continue;
                    bool him = it is Commander;
                    Hit(it, him ? OnCommander : def.damage * 2f, DamageType.Pierce, it.transform.position, owner, d * (him ? 1.5f : 5f));
                    FxLayers.Ray.Emit(EmpressKit.Front(it.transform.position), d * 6f, 0.2f, 0.2f, LoversKit.GoldHdr * 0.5f);
                    VFX.Sparks(it.transform.position, LoversKit.Gold, 6);
                }
                for (int i = 0; i < 2; i++) FxLayers.Star.Emit(EmpressKit.Front(q), (Vector3)Random.insideUnitCircle * 2f, Random.Range(0.2f, 0.45f), 0.6f, LoversKit.GoldHdr * 0.5f);
                yield return new WaitForFixedUpdate();
            }
            BattleCamera.Shake(0.2f);
            yield return new WaitForSeconds(0.05f);
        }
        for (float t = 0f; t < 0.28f; t += Time.deltaTime) { sword.position += Vector3.up * 16f * Time.deltaTime; sword.localScale *= 1f - 3f * Time.deltaTime; line.widthMultiplier = Mathf.Lerp(0.5f, 1.5f, t / 0.28f); yield return null; }
        sword.gameObject.SetActive(false);
        LoversSounds.Play(LoversSounds.Shine, c, 1f);
        VFX.ScreenFlash(new Color(1f, 0.92f, 0.7f, 0.35f), 0.3f);
        VFX.LightFlash(c, LoversKit.Gold, 10f, 14f, 0.5f);
        Transform star = ModelKit.MeshPart(transform, LoversKit.Star5(), Vector3.zero, Vector3.one, Mats.Emissive(new Color(1f, 0.9f, 0.6f), new Color(3f, 2.1f, 0.9f))).transform;
        star.position = Z(c);
        star.gameObject.layer = Layers.Effect;
        for (int i = 0; i < 5; i++) FxLayers.Ray.Emit(EmpressKit.Front(c), (tip[i] - c).normalized * 9f, 0.5f, 0.4f, LoversKit.Gold);
        LoversWeapons.Stars(c, 40, 10f, LoversKit.GoldHdr * 0.6f);
        Explosion.Create(c, R + def.radius * 0.4f, def.damage * 3.4f, def.force, owner, DamageType.Magic, BlastStyle.Holy, 0.3f, true, 0.18f);
        for (float t = 0f; t < 0.35f; t += Time.deltaTime) { float k = t / 0.35f; star.localScale = Vector3.one * R * Mathf.Lerp(0.6f, 1.25f, Fighter.Ease(k)) * (k < 0.6f ? 1f : (1f - k) / 0.4f); line.widthMultiplier = 1.5f * (1f - k); yield return null; }
        if (owner != null && owner.CommanderAlive) owner.commander.ResetPose();
        Finish(true);
    }
}

public class StarCharge : LoversDeed {
    const float Deep = 8f, OnCommander = 22.5f;
    StarHorse horse;
    CommanderRig home;

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 12f;
        horse = StarHorse.Create(transform, owner != null ? owner.TeamColor : Color.white, travelDir, 1.35f);
        SphereCollider c = gameObject.AddComponent<SphereCollider>();
        c.radius = 0.75f;
        AddBody(6f, velocity);
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
        VFX.Trail(transform, LoversKit.GoldHdr * 0.35f, 1.5f, 0.6f);
        if (owner != null && owner.CommanderAlive && owner.commander.titan == null) { home = owner.commander.rig; home.gameObject.SetActive(false); }       // he is not at home
        LoversSounds.Play(LoversSounds.Hooves, transform.position, 1f);
        LoversSounds.Play(LoversSounds.Whoosh, transform.position, 0.8f, 0.8f);
        LoversWeapons.Stars(transform.position, 24, 6f, LoversKit.GoldHdr * 0.5f);
    }

    void Update() {
        if (!at && rb != null) {
            Vector3 v = rb.linearVelocity;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(Mathf.Atan2(v.y, Mathf.Abs(v.x)) * Mathf.Rad2Deg, -50f, 45f) * travelDir);
            if ((int)(age / 1.6f) != (int)((age - Time.deltaTime) / 1.6f)) LoversSounds.Play(LoversSounds.Hooves, transform.position, 0.8f);
        }
        if (at && horse == null) return;
        for (int i = 0; i < 2; i++) if (Random.value < Time.deltaTime * 60f) FxLayers.Star.Emit(EmpressKit.Front(transform.position) + new Vector3(Random.Range(-1.2f, 1f), Random.Range(-1.4f, 0.4f), 0f), new Vector3(-travelDir * 2f, 0f, 0f), Random.Range(0.15f, 0.45f), 0.8f, Random.value < 0.5f ? LoversKit.GoldHdr * 0.5f : LoversKit.SilverHdr * 0.4f);
    }

    protected override IEnumerator Act(Vector3 p) {
        Look(p + new Vector3(travelDir * 2f, 1.2f, 0f), 25f, 0.5f);
        float angle = Mathf.Clamp(Mathf.DeltaAngle(0f, transform.eulerAngles.z) * travelDir, -24f, 8f), gone = 0f, hold = 0f;
        Vector3 q = transform.position, d = new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad) * travelDir, Mathf.Sin(angle * Mathf.Deg2Rad), 0f);
        transform.rotation = Quaternion.Euler(0f, 0f, angle * travelDir);
        LoversSounds.Play(LoversSounds.Crash, p, 1f);
        BattleCamera.Shake(0.5f);
        FxLayers.Shock.Emit(EmpressKit.Front(p), Vector3.zero, 6f, 0.35f, LoversKit.Gold);
        HashSet<Component> hit = new HashSet<Component>();
        bool man = false;
        while (gone < Deep && q.y > World.WaterY + 0.4f) {
            float dt = Time.fixedDeltaTime;
            foreach (Component it in EclipseWeapons.In(q + d * 1.7f, def.radius * 0.75f, owner)) {
                if (!hit.Add(it)) continue;
                bool him = it is Commander;
                man |= him;
                float left = 1f - 0.45f * gone / Deep;
                Hit(it, him ? OnCommander : def.damage * left, DamageType.Crush, it.transform.position, owner, d * (him ? 5f : def.force) + Vector3.up * 2f);
                VFX.Sparks(it.transform.position, LoversKit.Gold, 8);
                VFX.Dust(it.transform.position, 0.7f);
                LoversSounds.Play(LoversSounds.Crash, it.transform.position, 0.5f, Random.Range(1.1f, 1.4f));
                BattleCamera.Shake(0.2f);
                hold = 0.04f;
            }
            hold -= dt;
            float step = (hold > 0f ? 5f : 15f) * dt;
            q += d * step;
            gone += step;
            if (World.GroundAt(q.x, out float g)) q.y = Mathf.Max(q.y, g + 1.35f);
            transform.position = q;
            yield return new WaitForFixedUpdate();
        }
        horse.rearing = true;                                                     // up on its hind legs, and gone
        LoversSounds.Play(LoversSounds.Chime, q, 0.9f);
        for (float t = 0f; t < 0.55f; t += Time.deltaTime) { transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(angle, 42f, Fighter.Ease(t / 0.55f)) * travelDir); yield return null; }
        LoversWeapons.Stars(q, 60, 8f, LoversKit.GoldHdr * 0.5f);
        LoversWeapons.Stars(q, 30, 6f, LoversKit.SilverHdr * 0.5f);
        FxLayers.Flash.Emit(EmpressKit.Front(q), Vector3.zero, 5f, 0.25f, new Color(1f, 0.9f, 0.65f));
        Destroy(horse.gameObject);
        horse = null;
        yield return new WaitForSeconds(0.25f);
        Back();
        Finish(true);
    }

    void Back() {
        if (home == null) return;
        home.gameObject.SetActive(true);
        home = null;
        if (owner == null || !owner.CommanderAlive) return;
        owner.commander.ResetPose();
        LoversWeapons.Stars(owner.commander.AimPoint, 24, 5f, LoversKit.GoldHdr * 0.5f);
        FxLayers.Flash.Emit(EmpressKit.Front(owner.commander.AimPoint), Vector3.zero, 3f, 0.2f, new Color(1f, 0.9f, 0.65f));
    }

    void OnDisable() { Back(); }
}

// A horse made of night with a mane of gold, and he on it with his lance. It runs towards +x (mirrored for the other side); the middle of its body is at the origin.
public class StarHorse : MonoBehaviour {
    public bool rearing;
    readonly Transform[] legs = new Transform[4], shins = new Transform[4];
    readonly List<Transform> mane = new List<Transform>();
    Transform neck, tail, trunk, lance;
    TwinFigure rider;
    float t;

    public static StarHorse Create(Transform parent, Color team, int dir, float size) {
        StarHorse h = EmpressKit.Pivot("Star horse", parent, Vector3.zero).gameObject.AddComponent<StarHorse>();
        h.transform.localScale = new Vector3(dir * size, size, size);
        h.Build(team);
        ModelKit.SetLayer(h.gameObject, Layers.Effect);
        return h;
    }

    void Build(Color team) {
        Material coat = Mats.Emissive(new Color(0.16f, 0.2f, 0.52f), new Color(0.02f, 0.03f, 0.1f), 0.5f), gold = LoversKit.StarStuff, cloth = Mats.Lit(team, 0.35f);
        trunk = EmpressKit.Pivot("Trunk", transform, Vector3.zero);
        Transform P(Transform to, Mesh m, Vector3 at, Vector3 s, Material mat, Vector3 turn = default) { return ModelKit.MeshPart(to, m, at, s, mat, turn).transform; }
        P(trunk, WorldMeshes.Ball(0.36f), new Vector3(-0.42f, 0.02f, 0f), new Vector3(1.05f, 1f, 0.85f), coat);
        P(trunk, WorldMeshes.Ball(0.37f), new Vector3(0.4f, 0.03f, 0f), new Vector3(1f, 1.05f, 0.85f), coat);
        P(trunk, WorldMeshes.Frustum(8, 0.33f, 0.34f, 0.85f), new Vector3(-0.42f, 0f, 0f), new Vector3(1f, 1f, 0.85f), coat, new Vector3(0f, 0f, -90f));
        P(trunk, WorldMeshes.Frustum(8, 0.365f, 0.365f, 0.42f), new Vector3(-0.24f, 0.01f, 0f), new Vector3(1f, 1f, 0.87f), cloth, new Vector3(0f, 0f, -90f));      // a saddle cloth in the player's colour
        for (int s = 0; s < 2; s++) P(trunk, WorldMeshes.Frustum(8, 0.372f, 0.372f, 0.035f), new Vector3(-0.255f + 0.42f * s, 0.01f, 0f), new Vector3(1f, 1f, 0.87f), gold, new Vector3(0f, 0f, -90f));
        neck = EmpressKit.Pivot("Neck", trunk, new Vector3(0.58f, 0.2f, 0f), new Vector3(0f, 0f, -42f));
        P(neck, WorldMeshes.Frustum(7, 0.25f, 0.15f, 0.62f), Vector3.zero, new Vector3(1f, 1f, 0.7f), coat);
        Transform head = EmpressKit.Pivot("Head", neck, new Vector3(0f, 0.62f, 0f), new Vector3(0f, 0f, -72f));
        P(head, WorldMeshes.Ball(0.17f), Vector3.zero, new Vector3(1f, 1.1f, 0.8f), coat);
        P(head, WorldMeshes.Frustum(7, 0.155f, 0.095f, 0.4f), new Vector3(0f, 0.02f, 0f), new Vector3(1f, 1f, 0.8f), coat);
        P(head, WorldMeshes.Ball(0.1f), new Vector3(0f, 0.42f, 0f), new Vector3(1f, 0.8f, 0.9f), coat);
        P(head, LoversKit.Star5(), new Vector3(-0.02f, 0.06f, -0.145f), Vector3.one * 0.07f, gold);
        for (int s = -1; s <= 1; s += 2) {
            P(head, WorldMeshes.Ball(0.03f), new Vector3(-0.05f, 0.14f, s * 0.12f), Vector3.one, Mats.Emissive(Color.white, new Color(1.2f, 1.1f, 0.8f)));
            P(head, MeshKit.Cone(4, 0.05f, 0.17f), new Vector3(-0.13f, -0.06f, s * 0.07f), new Vector3(1f, 1f, 0.6f), coat, new Vector3(0f, 0f, 62f));
        }
        for (int i = 0; i < 7; i++) { Transform m = EmpressKit.Pivot("Lock", neck, new Vector3(-0.17f + 0.02f * (i % 2), 0.08f + 0.092f * i, 0f), new Vector3(0f, 0f, 108f)); P(m, MeshKit.Cone(4, 0.1f, 0.5f), Vector3.zero, new Vector3(1f, 1f, 0.45f), gold); mane.Add(m); }
        tail = EmpressKit.Pivot("Tail", trunk, new Vector3(-0.76f, 0.16f, 0f), new Vector3(0f, 0f, 104f));
        for (int i = -1; i <= 1; i++) P(tail, MeshKit.Cone(5, 0.13f, 0.95f - 0.12f * Mathf.Abs(i)), Vector3.zero, new Vector3(1f, 1f, 0.6f), gold, new Vector3(0f, 0f, i * 13f));
        for (int i = 0; i < 4; i++) {
            bool front = i < 2;
            legs[i] = EmpressKit.Pivot("Leg", trunk, new Vector3(front ? 0.5f : -0.52f, -0.16f, i % 2 == 0 ? -0.2f : 0.2f));
            P(legs[i], WorldMeshes.Frustum(6, 0.075f, 0.14f, 0.45f), new Vector3(0f, -0.45f, 0f), Vector3.one, coat);
            shins[i] = EmpressKit.Pivot("Shin", legs[i], new Vector3(0f, -0.45f, 0f));
            P(shins[i], WorldMeshes.Ball(0.08f), Vector3.zero, Vector3.one, coat);
            P(shins[i], WorldMeshes.Frustum(6, 0.055f, 0.07f, 0.42f), new Vector3(0f, -0.42f, 0f), Vector3.one, coat);
            P(shins[i], WorldMeshes.Frustum(6, 0.095f, 0.07f, 0.11f), new Vector3(0.01f, -0.5f, 0f), Vector3.one, gold);
        }
        rider = TwinFigure.Create(trunk, TwinFigure.Who.Knight, new Vector3(-0.06f, 0.16f, 0f), 0.82f, team, true);
        rider.transform.localRotation = Quaternion.Euler(0f, -52f, 0f);
        lance = LoversArms.Build(trunk, WeaponId.Charge);
        lance.localPosition = new Vector3(0.12f, 0.62f, -0.42f);
        lance.localRotation = Quaternion.Euler(0f, 0f, -86f);
        lance.localScale = Vector3.one * 1.15f;
        rider.near.goal = rider.transform.InverseTransformPoint(lance.position);
        rider.far.goal = rider.transform.InverseTransformPoint(trunk.TransformPoint(new Vector3(0.42f, 0.55f, 0.05f)));
        rider.near.speed = rider.far.speed = 40f;
        rider.yaw = 0f;
    }

    void Update() {
        t += Time.deltaTime;
        float w = t * 15.7f;                                                      // the beat of its hooves
        trunk.localPosition = new Vector3(0f, 0.08f * Mathf.Sin(w), 0f);
        trunk.localRotation = Quaternion.Euler(0f, 0f, rearing ? 0f : 5f * Mathf.Sin(w + 0.9f));
        neck.localRotation = Quaternion.Euler(0f, 0f, -42f - 7f * Mathf.Sin(w + 0.5f));
        tail.localRotation = Quaternion.Euler(0f, 0f, 104f + 9f * Mathf.Sin(w - 1f));
        for (int i = 0; i < mane.Count; i++) mane[i].localRotation = Quaternion.Euler(0f, 0f, 108f + 9f * Mathf.Sin(w - 0.6f * i));
        for (int i = 0; i < 4; i++) {
            float p = w + (i < 2 ? 0f : 2.6f) + (i % 2) * 0.7f;
            bool front = i < 2;
            legs[i].localRotation = Quaternion.Euler(0f, 0f, rearing ? front ? 62f + 14f * Mathf.Sin(w + i) : -34f : 52f * Mathf.Sin(p) + (front ? 12f : -8f));
            shins[i].localRotation = Quaternion.Euler(0f, 0f, rearing ? front ? -95f : 22f : front ? -52f * Mathf.Clamp01(0.55f + Mathf.Cos(p)) : -48f * Mathf.Clamp01(0.4f + Mathf.Cos(p)));
        }
    }
}

public class OathCast : LoversDeed {
    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 6f;
        StartCoroutine(Act(transform.position));
    }

    protected override IEnumerator Act(Vector3 p) {
        OathWall old = OathWall.Of(owner);
        if (old != null) old.Cancel();
        OathWall w = OathWall.Create(owner, def, p);
        Look(w.Post(0f) + Vector3.up, 24f, 0.6f);
        yield return new WaitForSeconds(1f);
        Finish(true);
    }
}

// The shield itself. During the enemy's turn it goes where his shot goes; when its owner is next, it goes to him.
public class OathWall : TurnEffect {
    const float Far = 5.4f, Size = 5.2f, Quick = 17f, Most = 90f, OnCommander = 11.7f;
    WeaponDef def;
    Transform face;
    Rigidbody rb;
    float held, hit, angle, ring;
    bool leaving;

    public override string StatusText => leaving ? null : held > 0f ? "Oath +" + Mathf.RoundToInt(held) : "Oath";
    public override Color StatusColor => LoversKit.Gold;

    public static OathWall Of(Fortress f) { foreach (TurnEffect e in All) if (e is OathWall w && w.owner == f && !w.leaving) return w; return null; }

    public static OathWall Create(Fortress owner, WeaponDef def, Vector3 from) {
        OathWall w = new GameObject("Oath shield") { layer = Layers.Ground }.AddComponent<OathWall>();         // it stops what the ground stops
        w.Init(owner, owner);
        w.def = def;
        w.face = EmpressKit.Pivot("Shield", w.transform, Vector3.zero);
        Transform s = LoversArms.Shield(w.face, 0.34f);
        s.localPosition = Vector3.zero;
        w.face.localScale = Vector3.one * Size;
        ModelKit.SetLayer(w.face.gameObject, Layers.Effect);
        w.rb = w.gameObject.AddComponent<Rigidbody>();
        w.rb.isKinematic = true;
        BoxCollider b = w.gameObject.AddComponent<BoxCollider>();
        b.size = new Vector3(0.6f, 3.6f, 2f);
        foreach (Block x in owner.blocks) if (x != null && x.box != null) Physics.IgnoreCollision(b, x.box);
        if (owner.commander != null && owner.commander.col != null) Physics.IgnoreCollision(b, owner.commander.col);
        w.transform.position = from;
        Projectile.AnyImpact += w.Caught;
        LoversSounds.Play(LoversSounds.Ward, from, 1f);
        LoversWeapons.Stars(from, 26, 7f, LoversKit.GoldHdr * 0.5f);
        w.StartCoroutine(w.Rise(from));
        return w;
    }

    float grown;
    IEnumerator Rise(Vector3 from) { for (float t = 0f; t < 0.7f; t += Time.deltaTime) { grown = Fighter.Ease(t / 0.7f); yield return null; } grown = 1f; }

    // Where it stands, a degrees above the level.
    public Vector3 Post(float a) {
        Vector3 c = owner.commander != null ? owner.commander.AimPoint : owner.transform.position + Vector3.up * 3f;
        return c + new Vector3(owner.Facing * Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad), 0f) * Far;
    }

    void FixedUpdate() {
        if (leaving || owner == null) return;
        if (!owner.CommanderAlive) { Cancel(); return; }
        float want = 6f + 4f * Mathf.Sin(Time.time * 0.9f);
        Vector3 c = owner.commander.AimPoint;
        float near = 26f;
        foreach (Projectile p in Projectile.Active) {
            if (p == null || p.owner == null || p.owner.team == owner.team || p.finished || p.impacted) continue;
            Vector3 d = p.transform.position - c;
            if (d.magnitude >= near || Vector3.Dot(p.Velocity, d) > 0f) continue;
            near = d.magnitude;
            want = Mathf.Atan2(d.y, d.x * owner.Facing) * Mathf.Rad2Deg;
        }
        angle = Mathf.MoveTowards(angle, Mathf.Clamp(want, -25f, 110f), Quick / Far * Mathf.Rad2Deg * Time.fixedDeltaTime);
        rb.MovePosition(Vector3.MoveTowards(rb.position, Post(angle), 26f * Time.fixedDeltaTime));
        rb.MoveRotation(Quaternion.Euler(0f, 0f, owner.Facing * angle));
    }

    void Update() {
        hit = Mathf.MoveTowards(hit, 0f, Time.deltaTime * 2.5f);
        ring += Time.deltaTime;
        if (!leaving) face.localScale = Vector3.one * Size * grown * (1f + 0.015f * Mathf.Sin(ring * 2.4f) + 0.1f * hit);
        face.localRotation = Quaternion.Inverse(transform.rotation) * Quaternion.Euler(0f, (leaving ? 0f : -52f) * (owner != null ? owner.Facing : 1), 0f);      // it looks at him, and a little at us
        if (Random.value < Time.deltaTime * 8f) FxLayers.Star.Emit(EmpressKit.Front(transform.position) + (Vector3)Random.insideUnitCircle * 1.8f, Vector3.up * 0.5f, Random.Range(0.15f, 0.35f), 0.8f, LoversKit.GoldHdr * 0.4f);
    }

    void Caught(Projectile p, Vector3 at) {
        if (leaving || owner == null || p == null || p.owner == null || p.owner.team == owner.team || ((Vector2)(at - transform.position)).magnitude > 2.4f) return;
        held = Mathf.Min(Most, held + (p.def != null ? p.def.damage : 20f));
        hit = 1f;
        LoversSounds.Play(LoversSounds.Ward, at, 1f, 1.25f);
        FxLayers.Shock.Emit(EmpressKit.Front(at), Vector3.zero, 6f, 0.4f, LoversKit.Gold);
        LoversWeapons.Stars(at, 20, 7f, LoversKit.GoldHdr * 0.5f);
        VFX.FloatingText(transform.position + Vector3.up * 2.6f, "HELD", LoversKit.Gold, 1.1f);
        BattleCamera.Shake(0.2f);
    }

    public override IEnumerator OnTurnStart(Fortress shooter) {
        if (leaving || shooter == null || shooter.team != owner.team) yield break;
        Commander foe = EmpressKit.NearestEnemy(owner);
        leaving = true;
        GetComponent<Collider>().enabled = false;
        if (foe == null) { Destroy(gameObject); yield break; }
        Vector3 a = transform.position, b = foe.AimPoint;
        int dir = b.x >= a.x ? 1 : -1;
        if (BattleCamera.I != null) BattleCamera.I.Shot(new Vector2((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f + 2f), Mathf.Abs(a.x - b.x) + 14f, 0.4f);
        LoversSounds.Play(LoversSounds.Whoosh, a, 1f, 0.8f);
        rb.interpolation = RigidbodyInterpolation.None;
        for (float t = 0f; t < 0.3f; t += Time.deltaTime) { transform.position = a - new Vector3(dir * 1.4f * Mathf.Sin(t / 0.3f * Mathf.PI * 0.5f), 0f, 0f); face.localScale = Vector3.one * Size * (1f + 0.2f * t / 0.3f); yield return null; }
        a = transform.position;
        for (float t = 0f; t < 0.62f; t += Time.deltaTime) {
            float k = t / 0.62f;
            transform.position = Vector3.Lerp(a, b, k) + new Vector3(0f, 4.5f * 4f * k * (1f - k), -1.2f);
            face.Rotate(0f, 0f, 0f);
            transform.rotation = Quaternion.Euler(0f, 0f, -dir * 1080f * k);
            FxLayers.Star.Emit(EmpressKit.Front(transform.position), (Vector3)Random.insideUnitCircle * 2f, 0.5f, 0.6f, LoversKit.GoldHdr * 0.4f);
            yield return null;
        }
        LoversSounds.Play(LoversSounds.Shine, b, 1f, 0.85f);
        Explosion.Create(b + Vector3.down * 0.4f, def.radius, def.damage + held, def.force, owner, DamageType.Impact, BlastStyle.Holy, 0.35f, true, 0f);
        if (foe.IsAlive) foe.ApplyDamage(new DamageInfo(OnCommander + 0.125f * held, DamageType.Impact, b, owner, new Vector3(dir * 4f, 2f, 0f)));
        LoversWeapons.Stars(b, 40, 9f, LoversKit.GoldHdr * 0.6f);
        face.gameObject.SetActive(false);
        yield return new WaitForSeconds(0.7f);
        Destroy(gameObject);
    }

    void OnDestroy() { Projectile.AnyImpact -= Caught; }
}

public class WalkingStar : LoversDeed {
    const float R = 1.35f, OnCommander = 8f, Step = 0.34f;
    const int Steps = 7;

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 13f;
        thing = LoversArms.Star(transform, Vector3.zero, R);
        SphereCollider c = gameObject.AddComponent<SphereCollider>();
        c.radius = R * 0.72f;
        AddBody(4f, velocity);
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
        VFX.Trail(transform, LoversKit.GoldHdr * 0.4f, 1.6f, 0.4f);
        LoversSounds.Play(LoversSounds.Chime, transform.position, 1f, 0.8f);
    }

    void Update() { if (!at) thing.Rotate(0f, 0f, -420f * travelDir * Time.deltaTime); }

    protected override IEnumerator Act(Vector3 p) {
        Vector3 foot = new Vector3(transform.position.x, TwinsKit.Top(transform.position.x, transform.position.y + 0.8f, out _), 0f), from = transform.position;
        float turn = thing.localEulerAngles.z, up = Mathf.Round((turn - 36f) / 72f) * 72f + 36f;           // on one point: one of them straight down
        Look(foot + new Vector3(travelDir * 3f, 2f, 0f), 27f, 0.6f);
        for (float t = 0f; t < 0.16f; t += Time.deltaTime) { float k = t / 0.16f; transform.position = Vector3.Lerp(from, foot + Vector3.up * R, k); thing.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(turn, up, k)); yield return null; }
        bool man = false;
        Stamp(foot, 1f, ref man);
        float chord = 2f * R * Mathf.Sin(36f * Mathf.Deg2Rad) * 0.86f;
        for (int n = 0; n < Steps; n++) {
            Vector3 next = foot + Vector3.right * travelDir * chord;
            float top = TwinsKit.Top(next.x, foot.y + 2.6f, out _);
            if (top <= World.WaterY + 0.2f) { yield return Drown(foot, n); yield break; }
            next.y = Mathf.Max(top, foot.y - 6f);
            float time = Step + 0.05f * Mathf.Max(0f, foot.y - next.y);
            for (float t = 0f; t < time; t += Time.deltaTime) {
                float k = t / time, e = k * k * 0.6f + k * 0.4f;
                transform.position = Vector3.Lerp(foot, next, e) + Vector3.up * (R + 0.55f * Mathf.Sin(k * Mathf.PI) + (next.y < foot.y ? (foot.y - next.y) * (e - e * e) : 0f));
                thing.localRotation = Quaternion.Euler(0f, 0f, up - travelDir * 72f * (n + e));
                yield return null;
            }
            foot = next;
            Stamp(foot, 1f, ref man);
            foot.y = Mathf.Min(foot.y, TwinsKit.Top(foot.x, foot.y + 0.3f, out _));             // what it stood on may be gone
        }
        Vector3 c = transform.position;
        LoversSounds.Play(LoversSounds.Shine, c, 0.9f, 1.15f);
        for (float t = 0f; t < 0.2f; t += Time.deltaTime) { thing.localScale = Vector3.one * (1f + 0.5f * t / 0.2f); yield return null; }
        thing.gameObject.SetActive(false);
        LoversWeapons.Stars(c, 50, 9f, LoversKit.GoldHdr * 0.6f);
        Explosion.Create(c, def.radius * 1.4f, def.damage * 2f, def.force, owner, DamageType.Magic, BlastStyle.Holy, 0.35f, true, man ? 0f : 0.25f);
        Finish(true);
    }

    void Stamp(Vector3 foot, float power, ref bool man) {
        LoversSounds.Play(LoversSounds.Stamp, foot, 0.9f, Random.Range(0.92f, 1.08f));
        FxLayers.Shock.Emit(EmpressKit.Front(foot), Vector3.zero, 3.6f, 0.3f, LoversKit.Gold);
        LoversWeapons.Stars(foot, 9, 5f, LoversKit.GoldHdr * 0.5f);
        VFX.Dust(foot, 0.8f);
        BattleCamera.Shake(0.22f);
        Explosion.Create(foot + Vector3.down * 0.35f, def.radius, def.damage * 1.9f * power, def.force, owner, DamageType.Crush, BlastStyle.Small, 0.2f, false, 0f);
        Commander foe = Foe;
        if (foe == null || ((Vector2)(foe.AimPoint - foot)).magnitude > 1.7f) return;
        Hit(foe, OnCommander, DamageType.Crush, foot, owner, Vector3.right * travelDir * 2f);
        man = true;
    }

    IEnumerator Drown(Vector3 foot, int n) {
        Vector3 a = transform.position, b = new Vector3(foot.x + travelDir * 2f, World.WaterY, 0f);
        for (float t = 0f; t < 0.5f; t += Time.deltaTime) { float k = t / 0.5f; transform.position = Vector3.Lerp(a, b, k) + Vector3.up * 1.2f * Mathf.Sin(k * Mathf.PI); thing.Rotate(0f, 0f, -300f * travelDir * Time.deltaTime); yield return null; }
        VFX.Splash(b, 1.8f);
        Finish(true);
    }
}
