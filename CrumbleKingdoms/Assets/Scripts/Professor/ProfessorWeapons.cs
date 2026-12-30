using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The Professor's weapons, and those of his other self (ProfessorTitanWeapons.cs).
static class ProfessorWeapons {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register() {
        WeaponFactory.Register(WeaponId.AttendanceSheet, AttendanceSheet.Fire, AttendanceSheet.Model);
        WeaponFactory.Register(WeaponId.Bug, BugShot.Fire, BugShot.Model);
        WeaponFactory.Register(WeaponId.ForkBomb, ForkBomb.Fire, ForkBomb.Model);
        WeaponFactory.Register(WeaponId.BlueScreen, UpdateDisk.Fire, UpdateDisk.Model);
        WeaponFactory.Register(WeaponId.Bedrock, BedrockShot.Fire, BedrockShot.Model);
        WeaponFactory.Register(WeaponId.Thunderclap, ClapWave.Fire, ClapWave.Model);
        WeaponFactory.Register(WeaponId.ForcePush, ForcePush.Fire, ForcePush.Model);
        WeaponFactory.Register(WeaponId.MoonDrop, MoonShot.Fire, MoonShot.Model);
    }
}

// The signature sheet. In the air it is only paper; clicked, it lies flat on the wind and goes straight ahead like a blade.
public class AttendanceSheet : PiercingProjectile {
    const float DashSpeed = 56f;
    Transform sheet;
    float dash = -1f, seed;

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) { WeaponFactory.Spawn<AttendanceSheet>("Signature sheet", owner, def, origin, velocity); }

    public static GameObject Model(Transform parent) {
        GameObject root = ModelKit.Root("Signature sheet", parent);
        ProfessorKit.Sheet(root.transform, ProfessorKit.Page.Signatures, 1.2f, new Vector3(0f, 0f, 0.05f), new Vector3(0f, 0f, -38f));
        ProfessorKit.Pen(root.transform, new Vector3(0.18f, -0.12f, -0.12f), new Vector3(0f, 0f, 20f), 0.62f, new Color(0.06f, 0.16f, 0.6f));
        return root;
    }

    protected override void OnLaunch(Vector3 velocity) {
        damage = def.damage * 0.5f;                               // only paper
        commanderDamage = 8f;
        budget = 1.5f;
        sweepRadius = 0.2f;
        base.OnLaunch(velocity);
        seed = Random.value * 9f;
        sheet = ProfessorKit.Sheet(transform, ProfessorKit.Page.Signatures, 1.25f);
        VFX.Trail(transform, new Color(0.8f, 0.88f, 1f, 0.5f), 0.18f, 0.35f);
        ProfessorSounds.Play(ProfessorSounds.Paper, transform.position, 0.8f);
    }

    protected override void OnActivate() {
        dash = 0f;
        manualVelocity = new Vector3(travelDir * DashSpeed, 0f, 0f);
        gravityScale = windFactor = 0f;
        damage = def.damage;
        commanderDamage = 20f;
        passThroughCommanders = true;
        budget = def.pierce;
        slowPerCost = 0.05f;
        sweepRadius = 0.26f;
        VFX.Trail(transform, new Color(0.85f, 0.93f, 1f) * 2.2f, 0.62f, 0.32f);
        CutFx.Spawn(transform.position + Vector3.right * travelDir * 6f, 0f, 26f, 0.5f, 0.3f, 0f);
        FxLayers.Flash.Emit(EmpressKit.Front(transform.position), Vector3.zero, 1.8f, 0.1f, Color.white);
        ProfessorSounds.Play(ProfessorSounds.Dash, transform.position, 1f, Random.Range(0.96f, 1.05f));
        BattleCamera.Shake(0.15f);
    }

    void Update() {
        if (sheet == null || finished) return;
        float t = age * 7f + seed;
        if (dash < 0f) { sheet.localRotation = Quaternion.Euler(24f * Mathf.Sin(t * 1.3f), 38f * Mathf.Sin(t), 16f * Mathf.Sin(t * 0.7f) - 8f); return; }
        dash += Time.deltaTime;
        if (transform.position.x * travelDir > 44f) { Finish(true); return; }   // nobody left to sign
        float k = Mathf.Clamp01(dash * 9f);
        sheet.localRotation = Quaternion.Euler(Mathf.Lerp(0f, 66f, k), 0f, 90f + 4f * Mathf.Sin(dash * 60f));
        if (Random.value < Time.deltaTime * 90f)
            FxLayers.Ray.Emit(EmpressKit.Front(transform.position + (Vector3)Random.insideUnitCircle * 0.5f), new Vector3(travelDir * Random.Range(12f, 26f), 0f, 0f), 0.08f, 0.2f, new Color(1.4f, 1.8f, 2.6f));
    }
}

// A bug: it hatches where it lands, and its children crawl to whatever is nearest and crash it.
public class BugShot : Projectile {
    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) { WeaponFactory.Spawn<BugShot>("Bug", owner, def, origin, velocity); }

    public static GameObject Model(Transform parent) {
        GameObject root = ModelKit.Root("Bug", parent);
        Beetle.Create(root.transform, 1.35f).transform.localRotation = Quaternion.Euler(0f, 0f, 28f);
        return root;
    }

    protected override void OnLaunch(Vector3 velocity) {
        Beetle.Create(transform, 1.15f).walking = true;
        SphereCollider c = gameObject.AddComponent<SphereCollider>();
        c.radius = 0.36f;
        AddBody(2f, velocity);
        rb.angularVelocity = new Vector3(0f, 0f, -travelDir * 5f);
        VFX.Trail(transform, ProfessorKit.CodeHdr, 0.24f, 0.4f);
        ProfessorSounds.Play(ProfessorSounds.Skitter, transform.position, 0.7f, 1.2f);
    }

    void OnCollisionEnter(Collision c) {
        if (finished) return;
        Vector3 p = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
        RaiseImpact(p);
        BugSwarm.Hatch(new Vector3(p.x, p.y, 0f), owner, def);
        Finish(true);
    }
}

// A beetle seen from above, its head along +x.
public class Beetle : MonoBehaviour {
    readonly Transform[] legs = new Transform[6];
    public bool walking;
    float t;

    public static Beetle Create(Transform parent, float size) {
        Transform root = EmpressKit.Pivot("Beetle", parent, Vector3.zero);
        root.localScale = Vector3.one * size;
        root.gameObject.layer = parent.gameObject.layer;
        Beetle b = root.gameObject.AddComponent<Beetle>();
        Material shell = Mats.Lit(new Color(0.78f, 0.06f, 0.05f), 0.75f), black = Mats.Lit(new Color(0.04f, 0.04f, 0.05f), 0.6f), eye = Mats.Emissive(ProfessorKit.Code, ProfessorKit.CodeHdr);
        ModelKit.Part(root, PrimitiveType.Sphere, new Vector3(-0.1f, 0f, 0f), new Vector3(0.74f, 0.6f, 0.4f), shell);
        ModelKit.Part(root, PrimitiveType.Cube, new Vector3(-0.12f, 0f, -0.1f), new Vector3(0.7f, 0.022f, 0.22f), black);
        foreach (int s in new[] { 1, -1 }) {
            ModelKit.Part(root, PrimitiveType.Sphere, new Vector3(0.02f, 0.13f * s, -0.15f), new Vector3(0.14f, 0.13f, 0.08f), black);
            ModelKit.Part(root, PrimitiveType.Sphere, new Vector3(-0.23f, 0.12f * s, -0.14f), new Vector3(0.16f, 0.14f, 0.08f), black);
            ModelKit.Part(root, PrimitiveType.Sphere, new Vector3(0.41f, 0.1f * s, -0.12f), Vector3.one * 0.1f, eye);
            EmpressKit.Rod(root, new Vector3(0.42f, 0.05f * s, -0.04f), new Vector3(0.62f, 0.17f * s, -0.06f), 0.015f, 0.01f, black);
            for (int i = 0; i < 3; i++) {
                Transform leg = b.legs[i * 2 + (s > 0 ? 0 : 1)] = EmpressKit.Pivot("Leg", root, new Vector3(0.2f - 0.23f * i, 0.2f * s, 0.05f), new Vector3(0f, 0f, (24f - 24f * i) * -s));
                EmpressKit.Rod(leg, Vector3.zero, new Vector3(0f, 0.22f * s, -0.04f), 0.03f, 0.024f, black);
                EmpressKit.Rod(leg, new Vector3(0f, 0.22f * s, -0.04f), new Vector3(-0.07f, 0.36f * s, 0.08f), 0.024f, 0.012f, black);
            }
        }
        ModelKit.Part(root, PrimitiveType.Sphere, new Vector3(0.32f, 0f, 0f), new Vector3(0.3f, 0.34f, 0.28f), black);
        return b;
    }

    void Update() {
        if (!walking) return;
        t += Time.deltaTime;
        for (int i = 0; i < 6; i++) {
            int s = i % 2 == 0 ? 1 : -1;
            legs[i].localRotation = Quaternion.Euler(0f, 0f, (24f - 24f * (i / 2)) * -s + 22f * Mathf.Sin(t * 34f + i * Mathf.PI));
        }
    }
}

public class BugSwarm : MonoBehaviour {
    const int Count = 6, Bites = 2;
    static readonly string[] errors = { "NullReference", "StackOverflow", "undefined", "NaN", "IndexOutOfRange", "Segfault" };
    readonly Dictionary<Rigidbody, int> taken = new Dictionary<Rigidbody, int>();
    Fortress by;
    WeaponDef def;
    int left = Count;

    public static void Hatch(Vector3 at, Fortress by, WeaponDef def) {
        GameObject go = new GameObject("Bugs");
        go.AddComponent<TurnActor>();
        BugSwarm s = go.AddComponent<BugSwarm>();
        s.by = by;
        s.def = def;
        FxLayers.Shock.Emit(EmpressKit.Front(at), Vector3.zero, 4.5f, 0.3f, ProfessorKit.CodeHdr * 0.5f);
        Pixels(at, 18, 7f);
        VFX.FloatingText(at + Vector3.up * 3.4f, errors[Random.Range(0, errors.Length)], ProfessorKit.Code, 1.1f);
        ProfessorSounds.Play(ProfessorSounds.Skitter, at, 1f);
        BattleCamera.Shake(0.25f);
        for (int i = 0; i < Count; i++) s.StartCoroutine(s.Crawl(at, i));
    }

    public static void Pixels(Vector3 at, int count, float speed) {
        for (int i = 0; i < count; i++) FxLayers.Chunks(BlockMaterial.Glass).EmitChunk(EmpressKit.Front(at), new Vector3(Random.Range(-1f, 1f), Random.Range(-0.3f, 1.1f), -0.2f) * speed, Vector3.one * Random.Range(0.08f, 0.2f), Random.Range(0.4f, 0.9f));
        for (int i = 0; i < count; i++) FxLayers.Ember.Emit(EmpressKit.Front(at), new Vector3(Random.Range(-1f, 1f), Random.Range(-0.6f, 1f), 0f) * speed, Random.Range(0.12f, 0.3f), 0.5f, ProfessorKit.CodeHdr);
    }

    // What this bug goes for: the commander if there is one in reach (half of them), else the nearest thing with the fewest bugs on it.
    Rigidbody Prey(Vector3 from, bool commander) {
        Rigidbody best = null;
        float least = float.MaxValue;
        foreach (Collider c in Physics.OverlapSphere(from, def.radius, Layers.BodiesMask, QueryTriggerInteraction.Ignore)) {
            Rigidbody rb = c.attachedRigidbody;
            if (rb == null || ProfessorKit.Own(c, by)) continue;
            IDamageable d = rb.GetComponent<IDamageable>();
            if (d == null || !d.IsAlive) continue;
            if (d is Commander) { if (commander) return rb; continue; }
            taken.TryGetValue(rb, out int bugs);
            float far = Vector2.Distance(rb.worldCenterOfMass, from) + bugs * 2.5f;
            if (far < least) { least = far; best = rb; }
        }
        return best;
    }

    IEnumerator Crawl(Vector3 at, int index) {
        Beetle bug = Beetle.Create(transform, 0.8f);
        ModelKit.SetLayer(bug.gameObject, Layers.Effect);
        bug.walking = true;
        float turn = 60f * index + Random.Range(-15f, 15f);
        Vector3 p = at + Vector3.back * 1.45f, side = Quaternion.Euler(0f, 0f, turn) * Vector3.right;
        void Put(Vector3 to) {
            Vector3 way = to - p;
            if (way.sqrMagnitude > 1e-6f) turn = Mathf.LerpAngle(turn, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg, 1f - Mathf.Exp(-16f * Time.deltaTime));
            p = to;
            bug.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, 0f, turn));
        }
        for (float t = 0f; t < 0.16f; ) { t += Time.deltaTime; bug.transform.localScale = Vector3.one * 0.8f * Mathf.Clamp01(t / 0.12f); Put(p + side * 7f * Time.deltaTime); yield return null; }
        for (int bite = 0; bite < Bites; bite++) {
            Rigidbody prey = Prey(p + Vector3.forward * 1.45f, index % 2 == 0);
            if (prey == null) break;
            taken.TryGetValue(prey, out int bugs);
            taken[prey] = bugs + 1;
            Vector3 spot = (Vector3)Random.insideUnitCircle * 0.3f, goal = prey.worldCenterOfMass;
            for (float t = 0f; t < 1f; ) {
                t += Time.deltaTime;
                if (prey != null) goal = prey.worldCenterOfMass;
                Vector3 way = new Vector3(goal.x + spot.x, goal.y + spot.y, -1.45f) - p;
                if (way.magnitude < 0.15f) break;
                Vector3 dir = way.normalized;
                Put(p + (dir + new Vector3(-dir.y, dir.x, 0f) * 0.45f * Mathf.Sin(t * 19f + index)) * Mathf.Min(way.magnitude, 11f * Time.deltaTime));
                yield return null;
            }
            for (float t = 0f; t < 0.14f; t += Time.deltaTime) { bug.transform.position = p + (Vector3)Random.insideUnitCircle * 0.07f; yield return null; }
            if (prey == null) continue;
            IDamageable d = prey.GetComponent<IDamageable>();
            Vector3 push = new Vector3(Random.Range(-0.6f, 0.6f), 0.7f, 0f) * def.force;
            if (!prey.isKinematic) prey.AddForce(push * Mathf.Pow(prey.mass, 0.4f), ForceMode.Impulse);
            if (d != null && d.IsAlive) d.ApplyDamage(new DamageInfo(d is Commander ? def.damage * 0.068f : def.damage, DamageType.Magic, prey.worldCenterOfMass, by, push));
            Pixels(p, 5, 5f);
            FxLayers.Flash.Emit(p, Vector3.zero, 1.3f, 0.08f, ProfessorKit.Code);
            ProfessorSounds.Play(ProfessorSounds.Bite, p, 0.7f, Random.Range(0.85f, 1.2f));
            BattleCamera.Shake(0.12f);
        }
        for (float t = 0f; t < 0.16f; t += Time.deltaTime) { bug.transform.localScale = Vector3.one * 0.8f * (1f - t / 0.16f); yield return null; }
        Destroy(bug.gameObject);
        if (--left == 0) Destroy(gameObject);
    }
}

// The fork bomb: a process that starts two of itself, which start two of themselves...
public class ForkBomb : Projectile {
    const int Forks = 3;                    // 1 -> 2 -> 4 -> 8
    int forks = Forks;
    float next = -1f;

    public override bool CanActivate => forks == Forks && next < 0f && base.CanActivate;

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) { WeaponFactory.Spawn<ForkBomb>("Fork bomb", owner, def, origin, velocity); }

    public static GameObject Model(Transform parent) {
        GameObject root = ModelKit.Root("Fork bomb", parent);
        Transform t = EmpressKit.Pivot("Upright", root.transform, Vector3.zero, new Vector3(0f, 0f, -38f));      // upright in the tilted icon
        Process(EmpressKit.Pivot("Back", t, new Vector3(0.34f, 0.3f, 0.6f)), 0.85f);
        Process(EmpressKit.Pivot("Front", t, new Vector3(-0.16f, -0.14f, 0f)), 1.05f);
        return root;
    }

    // One running process: a dark box with a prompt on its face.
    static void Process(Transform t, float size) {
        ModelKit.Part(t, PrimitiveType.Cube, Vector3.zero, Vector3.one * size, Mats.Lit(new Color(0.03f, 0.05f, 0.05f), 0.6f));
        Material glow = Mats.Emissive(ProfessorKit.Code, ProfessorKit.CodeHdr);
        float h = size * 0.5f, w = size * 0.045f, z = -h - 0.012f;
        foreach (int s in new[] { 1, -1 }) {
            EmpressKit.Rod(t, new Vector3(-h, h * s, -h), new Vector3(h, h * s, -h), w, w, glow);
            EmpressKit.Rod(t, new Vector3(h * s, -h, -h), new Vector3(h * s, h, -h), w, w, glow);
            EmpressKit.Rod(t, new Vector3(-h * 0.55f, h * 0.4f * s, z), new Vector3(-h * 0.05f, 0f, z), w * 1.3f, w * 1.3f, glow);       // >
        }
        EmpressKit.Rod(t, new Vector3(h * 0.1f, -h * 0.4f, z), new Vector3(h * 0.6f, -h * 0.4f, z), w * 1.3f, w * 1.3f, glow);            // _
    }

    protected override void OnLaunch(Vector3 velocity) {
        float size = 0.55f + 0.13f * forks;
        Process(EmpressKit.Pivot("Process", transform, Vector3.zero), size);
        gameObject.AddComponent<BoxCollider>().size = Vector3.one * size * 0.9f;
        AddBody(2f, velocity);
        rb.angularVelocity = new Vector3(0f, 0f, -travelDir * 2.5f);
        VFX.Trail(transform, ProfessorKit.CodeHdr * 0.7f, size * 0.4f, 0.25f);
    }

    protected override void OnActivate() { Fork(); }

    protected override void FixedUpdate() {
        base.FixedUpdate();
        if (!finished && next >= 0f && (next -= Time.fixedDeltaTime) <= 0f) Fork();
    }

    void Fork() {
        Vector3 p = transform.position, v = rb.linearVelocity, across = new Vector3(-v.y, v.x, 0f).normalized;
        int born = forks - 1;
        foreach (int s in new[] { 1, -1 })
            WeaponFactory.Spawn<ForkBomb>("Process", owner, def, p + across * 0.4f * s, Quaternion.Euler(0f, 0f, s * (4f + 2.5f * born)) * v, b => { b.forks = born; b.next = born > 0 ? 0.13f : -1f; });
        if (forks == Forks) VFX.FloatingText(p + Vector3.up * 2f, "fork()", ProfessorKit.Code, 1.3f);
        FxLayers.Flash.Emit(EmpressKit.Front(p), Vector3.zero, 1.6f, 0.08f, ProfessorKit.Code);
        ProfessorSounds.Play(ProfessorSounds.Fork, p, 0.8f, 1f + 0.25f * (Forks - forks));
        BattleCamera.Shake(0.1f);
        Finish(true);
    }

    void OnCollisionEnter(Collision c) {
        if (finished) return;
        Vector3 p = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
        RaiseImpact(p);
        bool whole = forks == Forks;                                            // nobody clicked: one crash instead of eight
        Explosion.Create(p, def.radius * (whole ? 1.4f : 1f), def.damage * (whole ? 1.3f : 1f), def.force, owner, DamageType.Explosion, BlastStyle.Small);
        BugSwarm.Pixels(p, 6, 6f);
        Finish(true);
    }
}

// The disk with the update on it. Where it lands, everything stops.
public class UpdateDisk : Projectile {
    static readonly Color Blue = new Color(0.02f, 0.2f, 0.66f);

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) { WeaponFactory.Spawn<UpdateDisk>("Disk", owner, def, origin, velocity); }

    public static GameObject Model(Transform parent) {
        GameObject root = ModelKit.Root("Blue screen", parent);
        BlueScreen.Monitor(EmpressKit.Pivot("Upright", root.transform, Vector3.zero, new Vector3(0f, 0f, -38f)), 1.7f, true);      // upright in the tilted icon
        return root;
    }

    protected override void OnLaunch(Vector3 velocity) {
        Material body = Mats.Lit(Blue, 0.4f), steel = Mats.Lit(new Color(0.75f, 0.78f, 0.82f), 0.8f, 0.8f), label = Mats.Lit(new Color(0.94f, 0.94f, 0.9f), 0.2f);
        ModelKit.Part(transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.84f, 0.84f, 0.1f), body);
        foreach (int s in new[] { 1, -1 }) {
            ModelKit.Part(transform, PrimitiveType.Cube, new Vector3(0f, 0.27f, 0.052f * s), new Vector3(0.44f, 0.28f, 0.02f), steel);
            ModelKit.Part(transform, PrimitiveType.Cube, new Vector3(0f, -0.19f, 0.052f * s), new Vector3(0.62f, 0.4f, 0.02f), label);
        }
        gameObject.AddComponent<BoxCollider>().size = new Vector3(0.8f, 0.8f, 0.3f);
        AddBody(1.6f, velocity);
        rb.angularVelocity = new Vector3(0f, 0f, -travelDir * 9f);
        VFX.Trail(transform, new Color(0.3f, 0.9f, 2.6f), 0.26f, 0.45f);
    }

    void OnCollisionEnter(Collision c) {
        if (finished) return;
        Vector3 p = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
        RaiseImpact(p);
        BlueScreen.Drop(new Vector3(p.x, p.y, 0f), owner, def);
        Finish(true);
    }
}

// A monitor the size of a house comes down on the spot, hangs for a moment, and crashes.
public class BlueScreen : MonoBehaviour {
    const float High = 5f;

    // `height` tall, its middle at the parent's; returns the line that counts.
    public static TMPro.TextMeshPro Monitor(Transform t, float height, bool icon = false) {
        float w = height * 1.4f;
        Material frame = Mats.Lit(new Color(0.07f, 0.07f, 0.09f), 0.5f);
        ModelKit.Part(t, PrimitiveType.Cube, Vector3.zero, new Vector3(w, height, height * 0.1f), frame);
        ModelKit.Part(t, PrimitiveType.Cube, new Vector3(0f, 0f, -height * 0.045f), new Vector3(w * 0.94f, height * 0.9f, height * 0.03f), Mats.Emissive(new Color(0.01f, 0.2f, 0.62f), new Color(0.02f, 0.3f, 0.95f)));
        ModelKit.Part(t, PrimitiveType.Cube, new Vector3(0f, -height * 0.58f, 0f), new Vector3(w * 0.12f, height * 0.2f, height * 0.08f), frame);
        ModelKit.Part(t, PrimitiveType.Cube, new Vector3(0f, -height * 0.68f, -height * 0.03f), new Vector3(w * 0.42f, height * 0.05f, height * 0.26f), frame);
        TMPro.TextMeshPro Line(string text, float x, float y, float size) {
            TMPro.TextMeshPro l = GamblerKit.Text(t, text, new Vector3(x * height, y * height, -height * 0.075f), size * height, Color.white);
            if (l != null) { l.alignment = TMPro.TextAlignmentOptions.Left; l.rectTransform.sizeDelta = new Vector2(w * 0.8f, size * height * 1.4f); }
            return l;
        }
        Line(":(", 0f, icon ? 0f : 0.2f, icon ? 0.6f : 0.34f);
        if (icon) return null;
        Line("Your castle ran into a problem.", 0f, -0.08f, 0.075f);
        return Line("0% complete", 0f, -0.24f, 0.075f);
    }

    public static void Drop(Vector3 at, Fortress by, WeaponDef def) {
        GameObject go = new GameObject("Blue screen");
        go.AddComponent<TurnActor>();
        go.AddComponent<BlueScreen>().StartCoroutine(go.GetComponent<BlueScreen>().Run(at, by, def));
    }

    // Everything of the enemy's around the spot; walls are no cover from a system error.
    static void Hurt(Vector3 at, float radius, float damage, float force, Fortress by, DamageType type) {
        HashSet<Rigidbody> seen = new HashSet<Rigidbody>();
        foreach (Collider c in Physics.OverlapSphere(at, radius, Layers.BodiesMask, QueryTriggerInteraction.Ignore)) {
            Vector3 way = c.bounds.center - at;
            float k = 1f - 0.65f * Mathf.Clamp01(way.magnitude / radius);
            ProfessorKit.Blow(c, damage * k, (way.normalized + Vector3.up * 0.5f) * force * k, by, type, seen);
        }
    }

    IEnumerator Run(Vector3 at, Fortress by, WeaponDef def) {
        Vector3 rest = new Vector3(at.x, at.y + High * 0.72f, -2.1f);
        TMPro.TextMeshPro count = Monitor(transform, High);
        ModelKit.SetLayer(gameObject, Layers.Effect);
        if (BattleCamera.I != null) BattleCamera.I.Shot(new Vector2(at.x, at.y + 3f), 34f, 0.3f);
        ProfessorSounds.Play(ProfessorSounds.Whoosh, at, 0.8f, 1.3f);
        for (float t = 0f; t < 0.34f; ) {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.34f);
            transform.position = rest + Vector3.up * 24f * (1f - k * k);
            transform.rotation = Quaternion.Euler(0f, 0f, 7f * (1f - k));
            yield return null;
        }
        Hurt(at, def.radius * 0.6f, def.damage * 0.35f, def.force * 0.4f, by, DamageType.Impact);
        VFX.Dust(new Vector3(at.x, at.y, -2f), 5f);
        ProfessorSounds.Play(ProfessorSounds.Rock, at, 0.8f, 1.2f);
        ProfessorSounds.Play(ProfessorSounds.Panic, at, 1f);
        BattleCamera.Shake(0.6f);
        TimeFX.SlowMo(0.05f, 0.4f);                                             // everything has stopped responding
        for (float t = 0f; t < 0.75f; ) {
            t += Time.deltaTime;
            if (count != null) count.text = Mathf.RoundToInt(100f * Mathf.Clamp01(t / 0.7f)) + "% complete";
            transform.position = rest + (t > 0.45f ? (Vector3)Random.insideUnitCircle * 0.09f : Vector3.zero);
            yield return null;
        }
        Vector3 c = rest + Vector3.back * 0.4f;
        for (int i = 0; i < 34; i++) {
            Vector3 q = c + new Vector3(Random.Range(-0.65f, 0.65f), Random.Range(-0.45f, 0.45f), 0f) * High;
            FxLayers.Chunks(i % 3 == 0 ? BlockMaterial.Metal : BlockMaterial.Glass).EmitChunk(q, (q - c) * Random.Range(1.5f, 4f) + new Vector3(0f, 3f, -2f), new Vector3(Random.Range(0.2f, 0.6f), Random.Range(0.2f, 0.5f), 0.08f), Random.Range(0.8f, 1.5f));
            FxLayers.Ember.Emit(q, (q - c) * 3f, Random.Range(0.2f, 0.5f), 0.6f, new Color(0.3f, 1f, 3.2f));
        }
        FxLayers.Shock.Emit(c, Vector3.zero, 13f, 0.45f, new Color(0.3f, 0.7f, 1.6f));
        Hurt(at, def.radius, def.damage * 0.65f, def.force, by, DamageType.Magic);
        VFX.Explosion(at, def.radius * 0.7f, BlastStyle.Small);
        ProfessorSounds.Play(ProfessorSounds.Crush, at, 1f, 0.8f);
        BattleCamera.Shake(0.7f);
        Destroy(gameObject);
    }
}
