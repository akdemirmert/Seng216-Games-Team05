using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The Devourer's four weapons:
//   Bite           a pair of jaws that snaps shut on what it hits: blocks in its mouth are gone
//   Broken Chain   flies straight, through the first wall, wraps itself round what is behind and tears it back towards him
//   Hollow Howl    three rings of an empty stomach that lean on the enemy's walls
//   Devour         he opens his mouth at the world and a piece of it is gone (DevourerHunger); when there is nothing left to
//                  eat out there, the next thing thrown at him is dinner (DevourerMaw)
// What he really is comes out when he has eaten the last light in the sky: Scripts/Devourer.
static class DevourerWeapons {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register() {
        WeaponFactory.Register(WeaponId.Bite, BiteProjectile.Fire, BiteProjectile.Model);
        WeaponFactory.Register(WeaponId.BrokenChain, ChainProjectile.Fire, ChainProjectile.Model);
        WeaponFactory.Register(WeaponId.Howl, HowlRing.Fire, HowlRing.Model);
        WeaponFactory.Register(WeaponId.Swallow, SwallowCast.Fire, SwallowCast.Model);
    }

    public static DevourerBody Body(Fortress f) { return f != null && f.commander != null && f.commander.rig != null ? f.commander.rig.GetComponent<DevourerBody>() : null; }

    // A block goes into a mouth: it shrinks away to a point, without rubble.
    public static void Eat(Block b, Vector3 into) {
        MeshFilter f = b.GetComponentInChildren<MeshFilter>();
        Renderer r = b.GetComponentInChildren<Renderer>();
        if (f != null && r != null) Morsel.Spawn(f.sharedMesh, r.sharedMaterial, f.transform, into);
        VFX.Chips(b.transform.position, b.material, 6, Vector3.up);
        b.Vanish();
    }
}

public class Morsel : MonoBehaviour {
    Vector3 from, to, size;
    float t;

    public static void Spawn(Mesh mesh, Material m, Transform like, Vector3 to) {
        GameObject go = ModelKit.MeshPart(null, mesh, like.position, like.lossyScale, m, like.eulerAngles, "Morsel");
        go.layer = Layers.Effect;
        Morsel b = go.AddComponent<Morsel>();
        b.from = like.position; b.to = to; b.size = like.lossyScale;
    }

    void Update() {
        t += Time.deltaTime / 0.28f;
        if (t >= 1f) { Destroy(gameObject); return; }
        transform.position = Vector3.Lerp(from, to, t * t);
        transform.localScale = size * (1f - t * t);
        transform.Rotate(0f, 0f, 520f * Time.deltaTime);
    }
}

public class BiteProjectile : Projectile {
    const float PerBlock = 0.25f, OnCommanders = 1f;
    Transform up, low;

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) {
        DevourerSounds.Play(DevourerSounds.Spit, origin, 0.7f);
        DevourerBody b = DevourerWeapons.Body(owner);
        if (b != null) b.Chew();
        WeaponFactory.Spawn<BiteProjectile>("Bite", owner, def, origin, velocity);
    }

    public static GameObject Model(Transform parent) {
        GameObject root = ModelKit.Root("Bite", parent);
        DevourerKit.Jaws(root.transform, 0.9f, out Transform u, out Transform l);
        u.localRotation = Quaternion.Euler(0f, 0f, 30f);
        l.localRotation = Quaternion.Euler(0f, 0f, -30f);
        return root;
    }

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 9f;
        DevourerKit.Jaws(transform, 0.95f, out up, out low);
        SphereCollider c = gameObject.AddComponent<SphereCollider>();
        c.radius = 0.34f;
        AddBody(2f, velocity);
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
        VFX.Trail(transform, new Color(1.6f, 0.8f, 0.25f), 0.4f, 0.3f);
    }

    void Update() {
        if (finished) return;
        FaceVelocity(Velocity);
        float a = 24f + 20f * Mathf.Sin(age * 22f);
        up.localRotation = Quaternion.Euler(0f, 0f, a);
        low.localRotation = Quaternion.Euler(0f, 0f, -a);
    }

    void OnCollisionEnter(Collision c) {
        if (finished) return;
        Vector3 p = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
        RaiseImpact(p);
        DevourerSounds.Play(DevourerSounds.Snap, p, 1f);
        List<Block> food = new List<Block>();
        foreach (Collider x in Physics.OverlapSphere(p, def.radius * 0.8f, Layers.BodiesMask, QueryTriggerInteraction.Ignore)) {
            Block b = x.GetComponentInParent<Block>();
            if (b != null && b.IsAlive && !food.Contains(b) && b.material != BlockMaterial.Explosive && (b.fortress == null || b.fortress.team != owner.team)) food.Add(b);
        }
        food.Sort((a, b) => Vector3.Distance(a.transform.position, p).CompareTo(Vector3.Distance(b.transform.position, p)));
        int ate = 0;
        foreach (Block b in food) {                          // the soft ones whole; of stone and iron only what fits
            if (ate >= 2 || b.hp > def.damage * 2.2f) continue;
            owner.damageDealt += b.hp;
            DevourerWeapons.Eat(b, p);
            ate++;
        }
        if (ate > 0) DevourerHunger.Feed(owner, ate * PerBlock);
        SlashFx.Spawn(p, 1.7f, 0.3f, DevourerKit.GoldHdr, 4);
        VFX.MagicBurst(p, DevourerKit.Ember, 0.8f);
        Explosion.Create(p, def.radius * 1.15f, def.damage, def.force, owner, DamageType.Crush, BlastStyle.Small, 0.1f, true, OnCommanders);
        Jaw.Close(p, c.relativeVelocity.x <= 0f ? 1f : -1f);
        Finish(true);
    }

    protected override void OnLost() { Finish(true); }
}

// The jaws stay for a moment, shut.
public class Jaw : MonoBehaviour {
    Transform up, low;
    float t, dir;

    public static void Close(Vector3 at, float dir, float size = 1.5f) {
        Jaw j = new GameObject("Jaws").AddComponent<Jaw>();
        j.dir = dir;
        j.transform.position = EmpressKit.Front(at);
        j.transform.localScale = new Vector3(dir, 1f, 1f);
        DevourerKit.Jaws(j.transform, size, out j.up, out j.low);
        ModelKit.SetLayer(j.gameObject, Layers.Effect);
    }

    void Update() {
        t += Time.deltaTime;
        float a = Mathf.Lerp(48f, -4f, Mathf.Clamp01(t / 0.09f)), k = Mathf.Clamp01((t - 0.22f) / 0.2f);
        up.localRotation = Quaternion.Euler(0f, 0f, a);
        low.localRotation = Quaternion.Euler(0f, 0f, -a);
        transform.localScale = new Vector3(dir, 1f, 1f) * Mathf.Max(0.001f, 1f - k * k);
        if (k >= 1f) Destroy(gameObject);
    }
}

public class ChainProjectile : Projectile {
    const float Behind = 4.5f;                               // how far it still flies after the first wall
    const float OnCommanders = 0.75f;
    Transform head;
    Chain links;
    bool pierced, pulling;
    float left;
    Collider through;
    Vector3 hand;

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) {
        DevourerSounds.Play(DevourerSounds.Rattle, origin, 1f);
        WeaponFactory.Spawn<ChainProjectile>("Broken chain", owner, def, origin, velocity);
    }

    // The iron collar with its spikes.
    public static Transform Head(Transform parent, float s, Material m = null) {
        if (m == null) m = DevourerKit.Iron;
        Transform t = EmpressKit.Pivot("Collar", parent, Vector3.zero);
        ModelKit.MeshPart(t, DevourerKit.Ring, Vector3.zero, new Vector3(0.62f, 0.62f, 1.6f) * s, m);
        for (int k = 0; k < 5; k++) {
            float a = (k * 72f + 18f) * Mathf.Deg2Rad;
            Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            EmpressKit.Rod(t, d * 0.28f * s, d * 0.52f * s, 0.055f * s, 0.004f, m);
        }
        return t;
    }

    public static GameObject Model(Transform parent) {
        GameObject root = ModelKit.Root("Broken chain", parent);
        Head(root.transform, 0.9f, DevourerKit.Worn).localPosition = new Vector3(0.42f, 0.16f, 0f);
        for (int i = 0; i < 6; i++) ModelKit.MeshPart(root.transform, DevourerKit.Link, new Vector3(0.08f - 0.16f * i, 0.02f - 0.05f * i + 0.02f * i * i, 0f), Vector3.one * 0.26f, DevourerKit.Worn, new Vector3(i % 2 == 0 ? 0f : 80f, 0f, 78f));
        return root;
    }

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 6f;
        manualVelocity = velocity;
        hand = transform.position;
        head = Head(transform, 1f);
        links = DevourerKit.NewChain(null, 150, 0.42f, DevourerKit.Rust);
        left = Behind;
    }

    void LateUpdate() {
        if (links == null) return;
        Vector3 from = owner != null && owner.CommanderAlive && owner.commander.rig != null ? owner.commander.rig.hand.position : hand;
        links.Between(from, transform.position, Vector3.down * (pulling ? 0f : 0.5f));
        head.Rotate(0f, 0f, 900f * Time.deltaTime);
    }

    protected override void FixedUpdate() {
        if (pulling) return;
        base.FixedUpdate();
        if (finished) return;
        float step = manualVelocity.magnitude * Time.fixedDeltaTime, at = float.MaxValue;
        Vector3 dir = manualVelocity.normalized, from = transform.position;
        RaycastHit best = default;
        foreach (RaycastHit h in Physics.SphereCastAll(from, 0.3f, dir, step, Layers.SolidMask, QueryTriggerInteraction.Ignore))
            if (h.distance < at && h.collider != through && !IsOwnTeam(h.collider)) { at = h.distance; best = h; }
        if (at < float.MaxValue) {
            Vector3 p = best.distance > 0f ? best.point : from;
            Block b = best.collider.GetComponentInParent<Block>();
            if (!pierced && b != null) {                     // straight through the first one
                pierced = true;
                through = best.collider;
                RaiseImpact(p);
                SFX.Play(SoundId.HammerHit, p, 0.8f, 0.8f);
                VFX.Sparks(p, DevourerKit.Ember, 18);
                Hit(b, def.damage * 1.1f, DamageType.Impact, p, owner, dir * 3f);
            } else { transform.position = p; StartCoroutine(Tear(p)); return; }
        }
        transform.position = from + dir * step;
        if (pierced && (left -= step) <= 0f) StartCoroutine(Tear(transform.position));
    }

    // Wrapped round everything there; then it all comes back his way.
    IEnumerator Tear(Vector3 p) {
        pulling = true;
        if (!impacted) RaiseImpact(p);
        DevourerSounds.Play(DevourerSounds.Rattle, p, 1f, 1.3f);
        VFX.Ring(p, def.radius, DevourerKit.Ember, 0.25f, 0.2f);
        yield return new WaitForSeconds(0.22f);
        float back = owner != null ? Mathf.Sign(owner.transform.position.x - p.x) : -travelDir;
        Explosion.Create(p, def.radius, def.damage, def.force * 0.25f, owner, DamageType.Crush, BlastStyle.Small, 0.1f, true, OnCommanders);
        HashSet<Rigidbody> seen = new HashSet<Rigidbody>();
        foreach (Collider c in Physics.OverlapSphere(p, def.radius * 1.25f, Layers.BodiesMask, QueryTriggerInteraction.Ignore)) {
            Rigidbody r = c.attachedRigidbody;
            if (r == null || r.isKinematic || !seen.Add(r) || IsOwnTeam(c)) continue;
            float k = Mathf.Clamp01(1.3f - Vector3.Distance(r.worldCenterOfMass, p) / (def.radius * 1.6f)) * (c.gameObject.layer == Layers.Commander ? 0.45f : 1f);
            r.AddForce(new Vector3(back, 0.28f, 0f) * def.force * k * Mathf.Pow(r.mass, 0.45f), ForceMode.Impulse);
        }
        DevourerSounds.Play(DevourerSounds.Snap, p, 1f, 0.7f);
        Vector3 from = transform.position;
        for (float t = 0f; t < 0.4f; t += Time.deltaTime) {
            Vector3 home = owner != null && owner.CommanderAlive ? owner.LaunchOrigin : hand;
            transform.position = Vector3.Lerp(from, home, t / 0.4f * (t / 0.4f));
            yield return null;
        }
        Finish(true);
    }

    protected override void OnDestroy() { base.OnDestroy(); if (links != null) Destroy(links.gameObject); }
    protected override void OnLost() { Finish(true); }
}

// One of the three rings.
public class HowlRing : Projectile {
    const float Share = 0.42f;                               // of the weapon's damage, each
    Vector3 dir;
    float travelled, nextRing;

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) {
        GameObject voice = new GameObject("Howl");
        voice.AddComponent<TurnActor>();
        Runner.Run(Cry(voice, owner, def, velocity));
    }

    static IEnumerator Cry(GameObject voice, Fortress owner, WeaponDef def, Vector3 velocity) {
        DevourerBody b = DevourerWeapons.Body(owner);
        if (b != null) b.gape = 1f;
        DevourerSounds.Play(DevourerSounds.Howl, owner.LaunchOrigin, 1f);
        for (int i = 0; i < 3 && owner != null && owner.CommanderAlive; i++) {
            WeaponFactory.Spawn<HowlRing>("Howl", owner, def, owner.LaunchOrigin, velocity);
            BattleCamera.Shake(0.2f);
            yield return new WaitForSeconds(0.3f);
        }
        if (b != null) b.gape = 0f;
        if (voice != null) Destroy(voice);
    }

    public static GameObject Model(Transform parent) {
        GameObject root = ModelKit.Root("Howl", parent);
        Material m = Mats.Emissive(new Color(0.45f, 0.38f, 0.9f), new Color(1.1f, 0.8f, 2.6f));
        for (int i = 0; i < 3; i++) ModelKit.MeshPart(root.transform, DevourerKit.Ring, new Vector3(-0.4f + i * 0.38f, 0f, 0f), Vector3.one * (0.45f + 0.32f * i), m, new Vector3(0f, 68f, 0f));
        return root;
    }

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 5f;
        manualVelocity = velocity;
        dir = velocity.normalized;
    }

    protected override void FixedUpdate() {
        base.FixedUpdate();
        if (finished) return;
        float step = manualVelocity.magnitude * Time.fixedDeltaTime, r = Mathf.Lerp(0.5f, 1.7f, travelled / 40f), at = float.MaxValue;
        Vector3 from = transform.position, p = from;
        foreach (RaycastHit h in Physics.SphereCastAll(from, r * 0.4f, dir, step, Layers.SolidMask, QueryTriggerInteraction.Ignore))
            if (h.distance < at && !IsOwnTeam(h.collider)) { at = h.distance; p = h.distance > 0f ? h.point : from; }
        if (at < float.MaxValue) {
            RaiseImpact(p);
            for (int i = 0; i < 2; i++) FxLayers.Shock.Emit(EmpressKit.Front(p), Vector3.zero, def.radius * (1.6f + i), 0.35f + 0.12f * i, new Color(0.6f, 0.5f, 1f));
            Explosion.Create(p, def.radius, def.damage * Share, def.force, owner, DamageType.Explosion, BlastStyle.Magic, 0.12f);
            Finish(true);
            return;
        }
        transform.position = from + dir * step;
        travelled += step;
        if (travelled < nextRing) return;
        nextRing = travelled + 1.3f;
        SlashFx.Spawn(transform.position, r * 1.7f, 0.5f, Color.Lerp(DevourerKit.VioletHdr, DevourerKit.GoldHdr, travelled / 60f), 2, 0f, 0.75f, new Vector3(0f, 62f, 0f));
    }

    protected override void OnLost() { Finish(true); }
}

public class SwallowCast : Projectile {
    public override bool CanActivate => false;

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) {
        DevourerMaw old = DevourerMaw.Of(owner);
        if (old != null) old.Cancel();
        WeaponFactory.Spawn<SwallowCast>("Devour", owner, def, owner.CommanderAlive ? owner.commander.AimPoint : origin, Vector3.zero);
    }

    public static GameObject Model(Transform parent) {
        GameObject root = ModelKit.Root("Swallow", parent);
        DevourerMaw.Build(root.transform, 0.62f);
        return root;
    }

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 9f;
        StartCoroutine(Open());
    }

    IEnumerator Open() {
        DevourerHunger h = DevourerHunger.Of(owner);
        if (h != null && !h.played && !h.Finished) {
            yield return h.Eat();
            Finish(true);
            yield break;
        }
        for (int i = 0; i < 4; i++) if (owner.Weapon(i).id == def.id) owner.cooldowns[i] = 4;      // a shot swallowed whole is worth more waiting
        DevourerSounds.Play(DevourerSounds.Howl, transform.position, 0.8f, 1.35f);
        DevourerBody b = DevourerWeapons.Body(owner);
        if (b != null) b.gape = 1f;
        yield return new WaitForSeconds(0.45f);
        if (owner.CommanderAlive) DevourerMaw.Create(owner);
        yield return new WaitForSeconds(0.7f);
        if (b != null) b.gape = 0f;
        Finish(true);
    }

    protected override void OnLost() { Finish(true); }
}

// The open mouth over his house: a ring of teeth round a hole. It takes one shot, or closes after two of his turns.
public class DevourerMaw : TurnEffect {
    const int Turns = 2;
    const float Reach = 5.2f, Health = 20f;
    int ownerTurns;
    bool leaving;
    float t;
    Material hole;

    public override int RewindState { get => ownerTurns; set => ownerTurns = value; }
    public override string StatusText => "Mouth " + Mathf.Max(1, Turns - ownerTurns);
    public override Color StatusColor => WeaponDefs.Hex("FF6A3C");

    public static DevourerMaw Of(Fortress f) {
        foreach (TurnEffect e in All) if (e is DevourerMaw m && m.owner == f && !m.leaving) return m;
        return null;
    }

    static Vector3 Perch(Fortress f) {
        Vector3 p = f.commander.transform.position;
        return new Vector3(p.x + f.Facing * 2.6f, Mathf.Max(p.y + 1.6f, f.TopPoint.y + 0.4f), -1f);
    }

    public static Material Build(Transform root, float r) {
        Material m = DevourerKit.NewMat("Hole"), tooth = Mats.Lit(DevourerKit.Bone, 0.5f);
        m.SetFloat("_Violet", 0.2f);
        CathedralKit.Quad(root, "Hole", Vector3.zero, Vector2.one * 2.3f * r, m);
        for (int k = 0; k < 18; k++) {
            float a = k * 20f * Mathf.Deg2Rad, l = k % 2 == 0 ? 0.46f : 0.3f;
            Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            EmpressKit.Rod(root, d * r * 1.02f + Vector3.back * 0.02f, d * r * (1f - l) + Vector3.back * 0.12f * r, 0.085f * r, 0.004f, tooth);
            ModelKit.MeshPart(root, WorldMeshes.Ball(0.16f * r), d * r * 1.06f, new Vector3(1.1f, 1.1f, 0.7f), EmpressKit.ShadowMat);
        }
        return m;
    }

    public static void Create(Fortress owner) {
        DevourerMaw m = new GameObject("Open mouth").AddComponent<DevourerMaw>();
        m.Init(owner, owner);
        m.transform.position = Perch(owner);
        m.hole = Build(m.transform, 1.05f);
        m.transform.localScale = Vector3.zero;
        VFX.MagicBurst(m.transform.position, DevourerKit.Ember, 1f);
    }

    void Update() {
        if (leaving) return;
        if (!owner.CommanderAlive) { Cancel(); return; }
        t += Time.deltaTime;
        transform.position = Vector3.Lerp(transform.position, Perch(owner) + Vector3.up * 0.15f * Mathf.Sin(t * 1.6f), 1f - Mathf.Exp(-4f * Time.deltaTime));
        transform.localScale = Vector3.one * UIKit.EaseOutBack(Mathf.Clamp01(t * 2.4f)) * (1f + 0.05f * Mathf.Sin(t * 5f));
        transform.Rotate(0f, 0f, -22f * Time.deltaTime);
        foreach (Projectile p in Projectile.Active.ToArray()) {
            if (p == null || p.finished || p.owner == null || p.owner.team == owner.team || p.def == null || p.def.selfCast) continue;
            if (Vector2.Distance(p.transform.position, transform.position) > Reach && Vector2.Distance(p.transform.position, owner.commander.AimPoint) > Reach) continue;
            StartCoroutine(Dinner(p));
            return;
        }
    }

    IEnumerator Dinner(Projectile p) {
        leaving = true;
        hole.SetFloat("_Pull", 1f);
        Vector3 from = p.transform.position;
        DevourerSounds.Play(DevourerSounds.Pull, transform.position, 0.6f, 2.2f);
        for (int i = 0; i < 14; i++) {
            Vector3 a = Vector3.Lerp(from, transform.position, i / 14f) + (Vector3)Random.insideUnitCircle * 0.5f;
            FxLayers.Ray.Emit(EmpressKit.Front(a), (transform.position - a) * 3f, 0.2f, 0.3f, DevourerKit.Spark);
        }
        VFX.MagicBurst(from, DevourerKit.Ember, 0.7f);
        p.Finish(true);
        Transform bite = ModelKit.MeshPart(null, WorldMeshes.Ball(0.3f), from, Vector3.one, Mats.Emissive(Color.white, DevourerKit.GoldHdr)).transform;
        for (float k = 0f; k < 0.22f; k += Time.deltaTime) { bite.position = Vector3.Lerp(from, transform.position, k / 0.22f); yield return null; }
        Destroy(bite.gameObject);
        DevourerSounds.Play(DevourerSounds.Snap, transform.position, 1f);
        DevourerSounds.Play(DevourerSounds.Gulp, transform.position, 1f);
        VFX.FloatingText(transform.position + Vector3.up * 1.6f, "SWALLOWED", DevourerKit.Ember, 1.5f);
        FxLayers.Shock.Emit(EmpressKit.Front(transform.position), Vector3.zero, 6f, 0.4f, DevourerKit.Ember);
        BattleCamera.Shake(0.4f);
        if (owner.CommanderAlive) owner.commander.Heal(Health);
        for (float k = 0f; k < 0.16f; k += Time.deltaTime) { transform.localScale = new Vector3(1f + k * 2f, Mathf.Max(0.02f, 1f - k / 0.16f), 1f); yield return null; }
        Destroy(gameObject);
    }

    public override IEnumerator OnTurnStart(Fortress shooter) {
        if (shooter == owner && ++ownerTurns >= Turns && !leaving) Cancel();
        yield break;
    }

    public override void Cancel() { leaving = true; VFX.MagicBurst(transform.position, DevourerKit.Ember, 0.6f); Destroy(gameObject); }
    void OnDestroy() { if (hole != null) Destroy(hole); }
}
