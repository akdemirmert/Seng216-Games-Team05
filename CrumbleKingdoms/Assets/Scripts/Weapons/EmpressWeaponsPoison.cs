using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The Poison Vial: it shatters on the first thing it touches. Every enemy block within def.radius starts to rot; an enemy
// commander it can reach (hit, or splashed with nothing in between) takes 7-8 damage. Both suffer the same again at the
// start of the victim's next two turns (EmpressPoison).
public class EmpressVial : Projectile {
    GameObject trail;

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) {
        WeaponFactory.Spawn<EmpressVial>("Poison Vial", owner, def, origin, velocity);
    }

    // A round flask with a long neck and a cork, glowing green.
    public static GameObject Model(Transform parent) {
        GameObject root = ModelKit.Root("Poison Vial", parent);
        Transform t = EmpressKit.Pivot("Flask", root.transform, Vector3.zero, new Vector3(0f, 0f, -90f));
        Material glass = Mats.Transparent(new Color(0.75f, 1f, 0.7f, 0.35f), 0.95f), venom = Mats.Emissive(EmpressKit.Venom, EmpressKit.VenomHdr * 0.7f, 0.8f);
        ModelKit.MeshPart(t, MeshKit.Rock(0.2f, 0, 0f, 2), Vector3.zero, Vector3.one, venom);
        ModelKit.MeshPart(t, MeshKit.Rock(0.235f, 0, 0f, 2), Vector3.zero, Vector3.one, glass);
        ModelKit.MeshPart(t, WorldMeshes.Frustum(8, 0.07f, 0.06f, 0.2f), new Vector3(0f, 0.19f, 0f), Vector3.one, glass);
        ModelKit.MeshPart(t, WorldMeshes.Frustum(8, 0.05f, 0.05f, 0.12f), new Vector3(0f, 0.17f, 0f), Vector3.one, venom);
        ModelKit.MeshPart(t, WorldMeshes.Frustum(8, 0.055f, 0.065f, 0.1f), new Vector3(0f, 0.37f, 0f), Vector3.one, Mats.Lit(new Color(0.45f, 0.28f, 0.16f), 0.2f));
        ModelKit.MeshPart(t, WorldMeshes.Frustum(8, 0.082f, 0.082f, 0.03f), new Vector3(0f, 0.36f, 0f), Vector3.one, Mats.Lit(new Color(0.8f, 0.82f, 0.88f), 0.8f, 0.8f));
        return root;
    }

    protected override void OnLaunch(Vector3 velocity) {
        Model(transform);
        SphereCollider c = gameObject.AddComponent<SphereCollider>();
        c.radius = 0.2f;
        AddBody(0.6f, velocity);
        rb.angularVelocity = new Vector3(0f, 0f, -travelDir * 9f);
        trail = VFX.Emitter(transform, EmpressKit.Venom, 0.22f, 26f);
    }

    void OnCollisionEnter(Collision c) {
        if (finished) return;
        Vector3 p = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
        Shatter(p, c.collider != null ? c.collider.GetComponentInParent<Commander>() : null);
    }

    protected override void OnLost() {
        if (transform.position.y < World.WaterY) VFX.Splash(new Vector3(transform.position.x, World.WaterY, 0f), 0.6f);
        Finish(true);
    }

    void Shatter(Vector3 p, Commander struck) {
        RaiseImpact(p);
        EmpressSounds.Play(EmpressSounds.Vial, p, 1f);
        VFX.MagicBurst(p, EmpressKit.Venom, 1.1f);
        VFX.Dust(p, def.radius, new Color(0.35f, 0.75f, 0.2f, 0.55f));
        ParticleSystem drops = VFX.Burst(EmpressKit.Front(p), 34, 8f, 0.16f, 0.8f, EmpressKit.VenomHdr, 1.4f, true);
        if (drops != null) drops.gameObject.name = "Venom";
        BattleCamera.Shake(0.12f);

        Dictionary<Fortress, EmpressPoison> made = new Dictionary<Fortress, EmpressPoison>();
        EmpressPoison For(Fortress f) {
            if (!made.TryGetValue(f, out EmpressPoison e)) made[f] = e = EmpressPoison.Create(owner, f, def);
            return e;
        }
        HashSet<Component> seen = new HashSet<Component>();
        foreach (Collider c in Physics.OverlapSphere(p, def.radius, Layers.BlockMask | Layers.CommanderMask, QueryTriggerInteraction.Ignore)) {
            if (IsOwnTeam(c)) continue;
            Block b = c.GetComponentInParent<Block>();
            if (b != null && b.IsAlive && b.fortress != null && seen.Add(b)) For(b.fortress).Add(b);
            Commander m = c.GetComponentInParent<Commander>();
            if (m != null && m.IsAlive && seen.Add(m) && (m == struck || Explosion.Cover(p, m.AimPoint) >= 1f)) For(m.fortress).Add(m);
        }
        foreach (EmpressPoison e in made.Values) e.Bite();
        Finish(true);
    }
}

// What the vial left on one fortress. Bites once when it lands and again at the start of the victim's next Turns turns.
public class EmpressPoison : TurnEffect {
    const int Turns = 2;
    const float BlockShare = 0.3f;      // of a block's full health, every bite

    class Sick { public Block block; public GameObject film; }
    readonly List<Sick> blocks = new List<Sick>();
    Commander commander;
    GameObject fumes;
    WeaponDef def;
    int left = Turns;

    public override int RewindState { get => left; set => left = value; }
    public override string StatusText => (commander != null ? "Poison " : "Rot ") + left;
    public override Color StatusColor => EmpressKit.Venom;

    public static EmpressPoison Create(Fortress owner, Fortress target, WeaponDef def) {
        EmpressPoison e = new GameObject("Poison").AddComponent<EmpressPoison>();
        e.Init(owner, target);
        e.def = def;
        return e;
    }

    public void Add(Block b) {
        GameObject film = ModelKit.Root("Rot", b.transform);
        ModelKit.Shadows(ModelKit.MeshPart(film.transform, MeshKit.Box(b.size + Vector3.one * 0.05f), Vector3.zero, Vector3.one,
                                           Mats.Transparent(new Color(0.3f, 0.85f, 0.12f, 0.38f), 0.9f)), false, false);
        VFX.Emitter(film.transform, new Color(0.5f, 1f, 0.2f), 0.16f, 5f);
        blocks.Add(new Sick { block = b, film = film });
    }

    public void Add(Commander c) {
        commander = c;
        fumes = VFX.Emitter(EmpressKit.Pivot("Fumes", c.transform, Vector3.up * 0.9f), new Color(0.5f, 1f, 0.2f), 0.24f, 14f);
    }

    public void Bite() {
        Vector3 at = Vector3.zero;
        foreach (Sick s in blocks.ToArray()) {
            if (s.block == null || !s.block.IsAlive) { blocks.Remove(s); continue; }
            at = s.block.transform.position;
            VFX.Sparks(at, EmpressKit.VenomHdr, 4);
            s.block.ApplyDamage(new DamageInfo(s.block.maxHP * BlockShare, DamageType.Magic, at, owner));
        }
        if (commander != null && commander.IsAlive) {
            at = commander.AimPoint;
            VFX.MagicBurst(at, EmpressKit.Venom, 0.7f);
            commander.ApplyDamage(new DamageInfo(Random.Range(def.damage - 0.5f, def.damage + 0.5f), DamageType.Magic, at, owner));
        }
        if (at != Vector3.zero) EmpressSounds.Play(EmpressSounds.Rot, at, 0.8f);
    }

    public override IEnumerator OnTurnStart(Fortress shooter) {
        if (shooter != target || left <= 0) yield break;
        left--;
        Bite();
        yield return new WaitForSeconds(0.45f);
        if (left <= 0) Cancel();
    }

    public override void Cancel() {
        foreach (Sick s in blocks) if (s.film != null) Destroy(s.film);
        if (fumes != null) Destroy(fumes.transform.parent != null ? fumes.transform.parent.gameObject : fumes);
        base.Cancel();
    }
}
