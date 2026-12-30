using System.Collections;
using UnityEngine;

// Deimos's four weapons. For each of them he comes out of his castle himself, twice as tall, with the thing in his hands (DeimosArms):
//   Pillar  a temple column: he throws a boulder up and bats it through three walls
//   Ram     he carries it into the castle at a run and knocks three times, further in each time
//   Mirror  it collects the sun: a beam as wide as he is, that burns where it comes to a point
//   Lever   he puts it under the castle, hangs himself on it, and turns the whole thing over
static class DeimosWeapons {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register() {
        WeaponFactory.Register(WeaponId.Pillar, (f, d, at, v) => WeaponFactory.Spawn<PillarShot>("Pillar", f, d, at, v), p => DeimosArms.Picture(p, WeaponId.Pillar));
        WeaponFactory.Register(WeaponId.BatteringRam, (f, d, at, v) => WeaponFactory.Spawn<RamCharge>("Ram", f, d, at, v), p => DeimosArms.Picture(p, WeaponId.BatteringRam));
        WeaponFactory.Register(WeaponId.BurningMirror, (f, d, at, v) => WeaponFactory.Spawn<MirrorBeam>("Mirror", f, d, at, v), p => DeimosArms.Picture(p, WeaponId.BurningMirror));
        WeaponFactory.Register(WeaponId.Lever, (f, d, at, v) => WeaponFactory.Spawn<LeverHeave>("Lever", f, d, at, v), p => DeimosArms.Picture(p, WeaponId.Lever));
    }
}

// He himself, out of his castle for as long as a weapon takes; the place where he stands in it is empty meanwhile.
public class DeimosOut : MonoBehaviour {
    public const float Big = 2f;
    public DeimosBody body;
    CommanderRig rig, home;
    Fortress owner;
    int dir;
    Vector3 last;
    bool leaving;

    public static DeimosOut Come(Fortress owner, WeaponId weapon, int dir) {
        DeimosOut o = new GameObject("Deimos himself").AddComponent<DeimosOut>();
        o.owner = owner;
        o.dir = dir;
        o.rig = CommanderModel.Build(HeroClass.Deimos, owner.TeamColor, dir, o.transform);
        o.body = o.rig.GetComponent<DeimosBody>();
        o.body.holds = weapon;
        o.body.extra = 0.5f;
        o.last = owner.transform.position;
        o.transform.position = o.Home;
        ModelKit.SetLayer(o.gameObject, Layers.Effect);
        o.body.Apply();
        if (owner.commander != null) o.home = owner.commander.rig;
        if (o.home != null) o.home.gameObject.SetActive(false);
        VFX.Dust(o.Home + Vector3.up, 2f);
        DeimosSounds.Play(DeimosSounds.Swing, o.Home, 0.8f, 0.75f);
        return o;
    }

    Vector3 Home { get { if (owner != null && owner.commander != null) last = owner.commander.transform.position; return new Vector3(last.x, last.y, -1.4f); } }

    // The top of his castle (or of what is left of it) at x.
    public Vector3 Roof(float x) {
        float y = float.MinValue;
        for (int i = -1; i <= 1; i++) if (Physics.Raycast(new Vector3(x + 0.6f * i, 120f, 0f), Vector3.down, out RaycastHit hit, 240f, Layers.BlockMask | Layers.GroundMask, QueryTriggerInteraction.Ignore)) y = Mathf.Max(y, hit.point.y);
        return new Vector3(x, y > float.MinValue ? y : Home.y + 2f, -0.8f);
    }

    // towards: how far he leans at the enemy; arm: his right arm (0 = down, 90 = at the enemy); weapon: where it points (0 = up, -90 = at the enemy).
    public void Set(float towards, float arm, float weapon, float reach = 14f) {
        transform.rotation = Quaternion.Euler(0f, 0f, -towards * dir);
        body.Pose(arm, weapon + towards, reach);
        body.Apply();
    }

    public Vector3 Tip => body.Weapon.Find("Tip").position;
    public Vector3 Hand => rig.hand.position;
    public void Shift(Vector3 from, Vector3 to) { transform.position += new Vector3(to.x - from.x, to.y - from.y, 0f); }

    public void Look(float far, float seconds, float ahead = 0f) { if (BattleCamera.I != null) BattleCamera.I.Shot(new Vector2(transform.position.x + ahead * dir, transform.position.y + 1.6f), far, seconds); }

    public IEnumerator Leap(System.Func<Vector3> to, float high, float time, float size) {
        Vector3 from = transform.position;
        float was = transform.localScale.x;
        for (float t = 0f; t < time; t += Time.deltaTime) {
            float k = t / time;
            transform.position = Vector3.Lerp(from, to(), k) + Vector3.up * high * 4f * k * (1f - k);
            transform.localScale = Vector3.one * Mathf.Lerp(was, size, Mathf.SmoothStep(0f, 1f, k));
            yield return null;
        }
        transform.position = to();
        transform.localScale = Vector3.one * size;
        VFX.Dust(transform.position, 1.8f);
        DeimosSounds.Play(DeimosSounds.Stone, transform.position, 0.7f, 0.9f);
        BattleCamera.Shake(0.22f);
    }

    public IEnumerator GoHome(float high, float time) {
        body.Rest();
        transform.rotation = Quaternion.identity;
        DeimosSounds.Play(DeimosSounds.Swing, transform.position, 0.8f, 0.8f);
        yield return Leap(() => Home, high, time, 1f);
        Destroy(gameObject);
    }

    public void Leave(float wait) { if (!leaving) StartCoroutine(Away(wait)); leaving = true; }
    IEnumerator Away(float wait) { yield return new WaitForSeconds(wait); yield return GoHome(1.2f, 0.4f); }

    void OnDestroy() {
        if (home == null) return;
        home.gameObject.SetActive(true);
        if (owner != null && owner.CommanderAlive) owner.commander.ResetPose();
    }
}

public abstract class DeimosDeed : Projectile {
    protected DeimosOut he;
    protected bool struckHim;                                // their commander is hurt once by it
    public override bool CanActivate => false;

    protected void Strike(Commander man, float damage, Vector3 at) {
        if (man == null || struckHim) return;
        struckHim = true;
        Hit(man, damage, DamageType.Crush, at, owner, Vector3.right * travelDir * 6f);
    }

    // The same throw from somewhere else: it is where it would have been by the time it gets to the enemy.
    protected Vector3 Aimed(Vector3 from, Vector3 v) {
        Commander foe = EmpressKit.NearestEnemy(owner);
        float far = foe != null ? Mathf.Abs(foe.transform.position.x - transform.position.x) - 3f : 30f, time = Mathf.Clamp(far / Mathf.Max(3f, Mathf.Abs(v.x)), 0.4f, 4f);
        return v + (transform.position - from) / time;
    }

    void OnDisable() { if (he != null && he.gameObject.activeInHierarchy) he.Leave(0f); }      // caught in mid-air by somebody: he goes home without it
}

public class PillarShot : DeimosDeed {
    const float Size = 0.62f, OnCommander = 26f;
    const int Walls = 3;
    SphereCollider own;
    Transform stone;
    Vector3 before, wall;
    bool flying;
    int walls;

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 14f;
        stone = DeimosKit.Boulder(transform, Size);
        stone.gameObject.SetActive(false);
        StartCoroutine(Bat(velocity));
    }

    IEnumerator Bat(Vector3 shot) {
        he = DeimosOut.Come(owner, WeaponId.Pillar, travelDir);
        Vector3 roof = he.Roof(transform.position.x - 0.8f * travelDir);
        yield return null;
        yield return he.Leap(() => roof, 1.6f, 0.36f, DeimosOut.Big);
        he.Look(15f, 0.5f, 2f);
        he.Set(10f, 84f, -58f);                              // where the column will meet it
        Vector3 meet = he.Tip + Vector3.right * travelDir * 0.5f;
        he.Set(0f, 60f, -20f);
        shot = Aimed(meet, shot);
        stone.gameObject.SetActive(true);
        DeimosSounds.Play(DeimosSounds.Swing, meet, 0.6f, 1.2f);
        const float Up = 0.62f, Swing = 0.1f;
        for (float t = 0f; t < Up + Swing; t += Time.deltaTime) {
            float k = t / (Up + Swing), e = Mathf.SmoothStep(0f, 1f, t / Up), s = Mathf.Clamp01((t - Up) / Swing);
            transform.position = meet + new Vector3(-1.2f * travelDir * (1f - k), -1.8f * (1f - k) + 2.6f * 4f * k * (1f - k), -0.6f);
            stone.Rotate(0f, 0f, 200f * Time.deltaTime);
            he.Set(Mathf.Lerp(Mathf.Lerp(0f, -13f, e), 16f, s), Mathf.Lerp(Mathf.Lerp(60f, 168f, e), 84f, s * s), Mathf.Lerp(Mathf.Lerp(-20f, 74f, e), -58f, s * s));
            yield return null;
        }
        transform.position = new Vector3(meet.x, meet.y, 0f);
        he.Set(18f, 72f, -84f);
        DeimosSounds.Play(DeimosSounds.Fist, meet, 1f, 1.15f);
        DeimosSounds.Play(DeimosSounds.Stone, meet, 1f, 1.1f);
        DeimosKit.Crash(meet, 1.4f);
        VFX.Chips(meet, BlockMaterial.Stone, 14, Vector3.right * travelDir);
        BattleCamera.Shake(0.5f);

        own = gameObject.AddComponent<SphereCollider>();
        own.radius = Size * 0.85f;
        AddBody(9f, shot);
        rb.angularVelocity = new Vector3(0f, 0f, -9f * travelDir);
        IgnoreOwnTeam();
        before = shot;
        flying = true;
        VFX.Trail(transform, new Color(0.95f, 0.88f, 0.74f), 0.6f, 0.3f);
        he.Leave(0.45f);
        yield return new WaitForSeconds(0.12f);
        if (BattleCamera.I != null) BattleCamera.I.FollowShot();
    }

    protected override void FixedUpdate() {
        base.FixedUpdate();
        if (flying && !finished) before = rb.linearVelocity;
    }

    void OnCollisionEnter(Collision c) {
        if (!flying || finished) return;
        Vector3 p = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
        Strike(c.collider.GetComponentInParent<Commander>(), OnCommander, p);
        bool land = c.collider.gameObject.layer == Layers.Ground;
        if (impacted && !land && ((Vector2)(p - wall)).magnitude < 0.8f) {      // still the same wall, or what flies off it
            Physics.IgnoreCollision(c.collider, own);
            rb.linearVelocity = before;
            return;
        }
        if (!impacted) RaiseImpact(p);
        wall = p;
        DeimosSounds.Play(DeimosSounds.Stone, p, 1f);
        DeimosKit.Crash(p, 1.5f);
        BattleCamera.Shake(0.35f);
        Explosion.Create(p, def.radius, def.damage * (1f - 0.2f * walls), def.force, owner, DamageType.Crush, BlastStyle.Small, 0.15f, false, struckHim ? 0f : 0.5f);
        if (land || ++walls >= Walls || Mathf.Abs(before.x) < 4f) {
            VFX.Chips(transform.position, BlockMaterial.Stone, 18, Vector3.up);
            DeimosKit.Crash(transform.position, 1.8f);
            Finish(true);
            return;
        }
        Physics.IgnoreCollision(c.collider, own);            // through it, and on
        rb.linearVelocity = before = before * 0.86f;
    }
}

public class RamCharge : DeimosDeed {
    const float OnCommander = 25f;
    const int Knocks = 3;
    bool flying, landed;
    Vector3 flight;

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 14f;
        StartCoroutine(Run(velocity));
    }

    // The ram's forehead is where the throw is; he hangs behind it.
    void Carry(float lean, float weapon) {
        he.Set(lean, 88f + lean * 0.6f, weapon, 30f);
        he.Shift(he.Tip, transform.position);
    }

    IEnumerator Run(Vector3 shot) {
        he = DeimosOut.Come(owner, WeaponId.BatteringRam, travelDir);
        Vector3 roof = he.Roof(transform.position.x - 1.2f * travelDir);
        yield return null;
        yield return he.Leap(() => roof, 1.6f, 0.36f, DeimosOut.Big);
        he.Look(15f, 0.5f, 1.5f);
        for (float t = 0f; t < 0.5f; t += Time.deltaTime) {  // he draws it back, and stamps
            float k = Mathf.SmoothStep(0f, 1f, t / 0.5f);
            he.Set(-12f * k, Mathf.Lerp(50f, 34f, k), Mathf.Lerp(-80f, -74f, k), 34f);
            yield return null;
        }
        he.Set(20f, 92f, -90f, 30f);
        Vector3 from = he.Tip;
        shot = Aimed(from, shot);
        transform.position = new Vector3(from.x, from.y, 0f);
        flight = shot;
        SphereCollider c = gameObject.AddComponent<SphereCollider>();
        c.radius = 0.5f;
        AddBody(6f, shot);
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
        IgnoreOwnTeam();
        flying = true;
        DeimosSounds.Play(DeimosSounds.Swing, from, 1f, 0.65f);
        DeimosSounds.Play(DeimosSounds.Stone, roof, 0.8f, 0.8f);
        VFX.Dust(roof, 2.6f);
        BattleCamera.Shake(0.35f);
        VFX.Trail(transform, new Color(1f, 0.72f, 0.4f), 0.8f, 0.3f);
        yield return new WaitForSeconds(0.1f);
        if (BattleCamera.I != null) BattleCamera.I.FollowShot();
    }

    void LateUpdate() {
        if (!flying || landed) return;
        if (rb.linearVelocity.sqrMagnitude > 0.1f) flight = rb.linearVelocity;
        float a = Mathf.Clamp(Mathf.Atan2(flight.y, Mathf.Abs(flight.x)) * Mathf.Rad2Deg, -60f, 50f);
        Carry(34f - a * 0.6f, a - 90f);
    }

    void OnCollisionEnter(Collision c) {
        if (finished || landed || !flying) return;
        landed = true;
        Vector3 p = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
        RaiseImpact(p);
        Halt();
        StartCoroutine(Knock(c.collider.GetComponentInParent<Commander>()));
    }

    IEnumerator Knock(Commander man) {
        Vector3 at = transform.position;
        he.Look(19f, 0.4f, 3f);
        for (int n = 0; n < Knocks; n++) {
            Vector3 a = at + Vector3.right * travelDir * (1.5f * n - (n == 0 ? 0f : 1.6f)), b = at + Vector3.right * travelDir * (1.5f * n + 0.5f);
            if (n > 0) {
                Vector3 was = transform.position;
                for (float t = 0f; t < 0.2f; t += Time.deltaTime) { float k = Mathf.SmoothStep(0f, 1f, t / 0.2f); transform.position = Vector3.Lerp(was, a, k); Carry(Mathf.Lerp(24f, -14f, k), -90f); yield return null; }
                DeimosSounds.Play(DeimosSounds.Swing, a, 0.7f, 0.9f);
            }
            for (float t = 0f; t < 0.07f; t += Time.deltaTime) { float k = t / 0.07f; transform.position = Vector3.Lerp(a, b, k * k); Carry(Mathf.Lerp(-14f, 24f, k), -90f); yield return null; }
            transform.position = b;
            Carry(24f, -90f);
            Vector3 p = b + Vector3.right * travelDir * 0.3f;
            DeimosSounds.Play(DeimosSounds.Fist, p, 1f, 0.95f + 0.08f * n);
            DeimosSounds.Play(DeimosSounds.Stone, p, 0.8f);
            DeimosKit.Crash(p, 2f + 0.4f * n);
            BattleCamera.Shake(0.55f + 0.1f * n);
            Commander near = man != null ? man : EmpressKit.NearestEnemy(owner);
            if (near != null && ((Vector2)(near.AimPoint - p)).magnitude < 2.8f) Strike(near, OnCommander, p);
            Explosion.Create(p, def.radius, def.damage, def.force, owner, DamageType.Crush, BlastStyle.Small, 0.1f, false, struckHim ? 0f : 0.35f);
            yield return new WaitForSeconds(0.1f);
        }
        yield return new WaitForSeconds(0.3f);
        yield return he.GoHome(7f, 0.85f);
        Finish(true);
    }

    protected override void OnLost() {
        if (landed || !flying) return;
        landed = true;
        if (transform.position.y < World.WaterY) VFX.Splash(transform.position, 2.4f);
        Halt();
        StartCoroutine(Wet());
    }
    IEnumerator Wet() { yield return he.GoHome(7f, 0.85f); Finish(true); }
}

public class MirrorBeam : DeimosDeed {
    const float Burns = 1.9f, Every = 0.1f, OnCommander = 3f, Sweep = 0.9f, Far = 70f;
    const int MostFires = 4;
    LineRenderer sun, beam, core;
    int fires;

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 14f;
        StartCoroutine(Shine(velocity.normalized));
    }

    LineRenderer Line(float hdr, Color c, float from, float to) {
        LineRenderer l = ModelKit.Root("Light", transform).AddComponent<LineRenderer>();
        l.sharedMaterial = FxAssets.Additive(FxAssets.Beam, hdr);
        l.useWorldSpace = true;
        l.positionCount = 2;
        l.widthCurve = new AnimationCurve(new Keyframe(0f, from), new Keyframe(1f, to));
        l.startColor = l.endColor = c;
        l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        l.sortingOrder = FxLayers.OrderGlow;
        l.enabled = false;
        return l;
    }

    // The first thing on the way that is not his.
    bool First(Vector3 from, Vector3 dir, out RaycastHit first) {
        first = default;
        float best = float.MaxValue;
        foreach (RaycastHit h in Physics.SphereCastAll(new Vector3(from.x, from.y, 0f), 0.22f, dir, Far, Layers.BlockMask | Layers.CommanderMask | Layers.GroundMask, QueryTriggerInteraction.Ignore))
            if (h.distance > 0.01f && h.distance < best && !IsOwnTeam(h.collider)) { best = h.distance; first = h; }
        return best < float.MaxValue;
    }

    IEnumerator Shine(Vector3 aim) {
        he = DeimosOut.Come(owner, WeaponId.BurningMirror, travelDir);
        Vector3 origin = transform.position, roof = he.Roof(origin.x - 0.8f * travelDir);
        Vector3 goal = First(origin, aim, out RaycastHit hit) ? hit.point : origin + aim * 40f;
        yield return null;
        yield return he.Leap(() => roof, 1.6f, 0.36f, DeimosOut.Big);
        he.Look(15f, 0.5f, 1f);
        for (float t = 0f; t < 0.45f; t += Time.deltaTime) { float k = Mathf.SmoothStep(0f, 1f, t / 0.45f); he.Set(-6f * k, Mathf.Lerp(40f, 122f, k), Mathf.Lerp(-40f, 0f, k), 24f); yield return null; }

        Vector3 disc = he.Tip, sky = disc + new Vector3(-9f * travelDir, 40f, 0f);
        sun = Line(0.9f, new Color(1f, 0.9f, 0.6f), 5f, 1.7f);
        sun.enabled = true;
        DeimosSounds.Play(DeimosSounds.Sear, disc, 1f);
        for (float t = 0f; t < 0.4f; t += Time.deltaTime) {  // the light finds him
            float k = t / 0.4f;
            sun.SetPosition(0, EmpressKit.Front(sky));
            sun.SetPosition(1, EmpressKit.Front(Vector3.Lerp(sky, disc, Mathf.Min(1f, k * 2f))));
            sun.widthMultiplier = 0.4f + 0.6f * k;
            FxLayers.Flash.Emit(EmpressKit.Front(disc), Vector3.zero, 1f + 3f * k, 0.06f, new Color(1f, 0.86f, 0.5f));
            yield return null;
        }
        beam = Line(1.7f, new Color(1f, 0.74f, 0.3f), 1.7f, 0.5f);
        core = Line(3.2f, new Color(1f, 0.95f, 0.8f), 1f, 0.2f);
        beam.enabled = core.enabled = true;
        BattleCamera.Shake(0.4f);
        float next = 0f;
        Vector3 end = goal;
        for (float t = 0f; t < Burns; t += Time.deltaTime) {
            Vector3 to = goal + Vector3.up * Mathf.Lerp(-Sweep, 0.5f * Sweep, Mathf.SmoothStep(0f, 1f, t / Burns)), dir = to - disc;
            dir.z = 0f;
            dir.Normalize();
            he.Set(-6f + 2f * Mathf.Sin(t * 34f) * 0.4f, 122f, 0f, 24f);
            bool on = First(disc, dir, out hit);
            end = on ? new Vector3(hit.point.x, hit.point.y, 0f) : disc + dir * Far;
            if (t > 0.05f && BattleCamera.I != null && !impacted) { RaiseImpact(goal); BattleCamera.I.Shot(Vector2.Lerp(disc, end, 0.62f) + Vector2.up, Mathf.Clamp(Mathf.Abs(end.x - disc.x) * 0.95f, 20f, 36f), 0.7f); }
            Vector3 a = EmpressKit.Front(disc), b = EmpressKit.Front(end);
            foreach (LineRenderer l in new[] { beam, core }) { l.SetPosition(0, a); l.SetPosition(1, b); l.widthMultiplier = 0.92f + 0.12f * Mathf.Sin(t * 80f); }
            FxLayers.Flash.Emit(a, Vector3.zero, 3.4f, 0.05f, new Color(1f, 0.88f, 0.55f));
            if (on) {
                FxLayers.Flash.Emit(b, Vector3.zero, Random.Range(1.6f, 2.6f), 0.06f, new Color(1f, 0.7f, 0.3f));
                FxLayers.Ember.Emit(b, new Vector3(-travelDir * Random.Range(1f, 7f), Random.Range(-1f, 7f), 0f), Random.Range(0.1f, 0.26f), 0.7f, new Color(1f, 0.6f, 0.2f));
                if (Random.value < Time.deltaTime * 30f) FxLayers.Fire.Emit(b, new Vector3(Random.Range(-1f, 1f), Random.Range(1f, 4f), 0f), Random.Range(0.6f, 1.4f), 0.4f, Color.white);
                if (Random.value < Time.deltaTime * 14f) FxLayers.Smoke.Emit(b, new Vector3(Random.Range(-0.5f, 0.5f), 2f, 0f), Random.Range(1.4f, 2.6f), 1.2f, new Color(0.2f, 0.18f, 0.17f, 0.6f));
            }
            if (on && t >= next) {
                next += Every;
                Block block = hit.collider.GetComponentInParent<Block>();
                Commander man = hit.collider.GetComponentInParent<Commander>();
                if (block != null) {
                    if (block.def.flammable && !block.IsBurning && fires < MostFires) { fires++; block.Ignite(3f, owner); }
                    Hit(block, def.damage, block.def.flammable ? DamageType.Fire : DamageType.Crush, end, owner, dir * 3f);      // stone does not burn, it bursts
                }
                if (man != null) Hit(man, OnCommander, DamageType.Fire, end, owner, Vector3.zero);
                BattleCamera.Shake(0.08f);
            }
            yield return null;
        }
        // what it has been pointing at does not hold any longer
        DeimosSounds.Play(DeimosSounds.Fist, end, 1f, 1.1f);
        Explosion.Create(end + (end - disc).normalized * 0.5f, def.radius, def.damage * 2.5f, def.force, owner, DamageType.Crush, BlastStyle.Fire, 0.3f, true, 0.5f);
        for (float t = 0f; t < 0.25f; t += Time.deltaTime) { foreach (LineRenderer l in new[] { sun, beam, core }) l.widthMultiplier = 1f - t / 0.25f; yield return null; }
        sun.enabled = beam.enabled = core.enabled = false;
        yield return new WaitForSeconds(0.35f);
        yield return he.GoHome(1.2f, 0.4f);
        Finish(true);
    }
}

public class LeverHeave : DeimosDeed {
    const float OnCommander = 17f, Stretch = 2f, Wide = 7f;
    Vector3 pivot;                                           // the stone it lies on
    float floor, arm = 4.6f;                                 // how much of the lever is on his side of it

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 16f;
        travelDir = owner.Facing;
        StartCoroutine(Heave());
    }

    // The lever at this angle, he on the end of it: he hangs there as long as it is too high for him.
    void Hold(float angle, float lean) {
        Vector3 end = pivot + new Vector3(-travelDir * Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad), 0f) * arm;
        float size = 1.08f * DeimosOut.Big, cos = Mathf.Clamp((0.86f - (end.y - floor) / size) / 0.47f, -0.97f, 0.9f);
        he.Set(lean, Mathf.Acos(cos) * Mathf.Rad2Deg + lean * 0.5f, -angle - 90f, 20f);
        he.Shift(he.Hand, end);
    }

    IEnumerator Heave() {
        Commander foe = EmpressKit.NearestEnemy(owner);
        if (foe == null) { Finish(true); yield break; }
        Fortress f = foe.fortress;
        float near = foe.transform.position.x - travelDir, back = foe.transform.position.x + travelDir;      // where his castle begins and ends; not the rubble round it
        foreach (Block b in f.blocks) if (b != null && b.IsAlive && Mathf.Abs(b.transform.position.x - foe.transform.position.x) < Wide) {
            Bounds r = b.rend.bounds;
            near = travelDir > 0 ? Mathf.Min(near, r.min.x) : Mathf.Max(near, r.max.x);
            back = travelDir > 0 ? Mathf.Max(back, r.max.x) : Mathf.Min(back, r.min.x);
        }
        World.GroundAt(near + travelDir * 0.5f, out floor);
        pivot = new Vector3(near - travelDir * 0.75f, floor + 0.62f, 0f);
        while ((foe.transform.position.x - pivot.x) * travelDir > 2f && !World.GroundAt(pivot.x - travelDir * 3.8f, out _)) pivot.x += 0.2f * travelDir;      // room for him between it and the shore
        transform.position = pivot;
        he = DeimosOut.Come(owner, WeaponId.Lever, travelDir);
        yield return null;
        he.Look(16f, 0.4f);
        const float Steep = 47f;
        while (arm > 3f && !World.GroundAt(pivot.x - travelDir * (arm + 0.8f), out _)) arm -= 0.2f;
        Vector3 land = new Vector3(pivot.x - travelDir * arm * Mathf.Cos(Steep * Mathf.Deg2Rad), floor + 1f, -1.6f);
        yield return new WaitForSeconds(0.25f);
        Vector3 from = he.transform.position;
        for (float t = 0f; t < 0.8f; t += Time.deltaTime) {  // one leap across the water, and it grows in his hands
            float k = t / 0.8f;
            he.transform.position = Vector3.Lerp(from, land, k) + Vector3.up * 6f * 4f * k * (1f - k);
            he.transform.localScale = Vector3.one * Mathf.Lerp(1f, DeimosOut.Big, k);
            he.Look(20f, 0.15f, 1.5f + 3f * k);
            he.body.Stretch(Mathf.Lerp(1f, Stretch, k));
            he.Set(12f, Mathf.Lerp(60f, 165f, k), Mathf.Lerp(20f, -Steep - 90f, k));
            yield return null;
        }
        he.body.Stretch(Stretch);
        if (BattleCamera.I != null) BattleCamera.I.Shot(new Vector2(pivot.x, floor + 4.2f), 21f, 1.1f);
        Transform rock = DeimosKit.Boulder(transform, 0.62f);
        rock.position = new Vector3(pivot.x, floor + 0.12f, -1.6f);
        Hold(Steep, 0f);
        Vector3 corner = new Vector3(near, floor + 0.1f, 0f);
        RaiseImpact(corner);
        DeimosSounds.Play(DeimosSounds.Stone, corner, 1f, 0.8f);
        DeimosKit.Crash(corner, 1.5f);
        BattleCamera.Shake(0.4f);
        yield return new WaitForSeconds(0.18f);

        float[] down = { 35f, 26f }, slip = { 43f, 33f };
        float angle = Steep;
        for (int n = 0; n < 2; n++) {                        // it creaks; it gives; not yet
            float start = angle;
            DeimosSounds.Play(DeimosSounds.Rumble, corner, 0.9f, 1.2f + 0.15f * n);
            DeimosSounds.Play(DeimosSounds.Ice, corner, 0.8f, 0.7f);
            Toss(f, foe, back, 0.12f + 0.07f * n);
            for (float t = 0f; t < 0.42f; t += Time.deltaTime) {
                angle = Mathf.Lerp(start, down[n], Mathf.Sin(t / 0.42f * Mathf.PI * 0.5f)) + 0.5f * Mathf.Sin(t * 90f);
                Hold(angle, 4f * Mathf.Sin(t * 60f));
                if (Random.value < Time.deltaTime * 40f) VFX.Dust(corner + new Vector3(travelDir * Random.Range(0f, 4f), 0.1f, 0f), 0.6f);
                BattleCamera.Shake(0.05f);
                yield return null;
            }
            for (float t = 0f; t < 0.12f; t += Time.deltaTime) { angle = Mathf.Lerp(down[n], slip[n], t / 0.12f); Hold(angle, 0f); yield return null; }
        }
        if (BattleCamera.I != null) BattleCamera.I.Shot(new Vector2(foe.transform.position.x - travelDir * 2f, floor + 5.5f), 27f, 0.5f);
        bool tossed = false;
        for (float t = 0f; t < 0.24f; t += Time.deltaTime) {
            float k = t / 0.24f;
            Hold(Mathf.Lerp(slip[1], 1f, k * k), 26f * k);
            if (!tossed && k > 0.55f) {
                tossed = true;
                DeimosSounds.Play(DeimosSounds.Rip, corner, 1f, 1.1f);
                DeimosSounds.Play(DeimosSounds.Fist, corner, 1f, 0.8f);
                Explosion.Create(corner + Vector3.right * travelDir * 0.8f, def.radius, def.damage, 2f, owner, DamageType.Crush, BlastStyle.Small, 0.5f, false, 0f);
                Toss(f, foe, back, 1f);
                Strike(foe, OnCommander, foe.AimPoint);
                for (int i = 0; i < 6; i++) DeimosKit.Crash(corner + Vector3.right * travelDir * 1.3f * i, 1.7f);
                BattleCamera.Shake(0.9f);
            }
            yield return null;
        }
        Hold(1f, 26f);
        yield return new WaitForSeconds(0.9f);
        rock.gameObject.SetActive(false);
        VFX.Dust(rock.position, 1f);
        he.body.Stretch(1f);
        yield return he.GoHome(8f, 0.85f);
        Finish(true);
    }

    // The whole castle turns about its far corner, all in one piece, as a floor does when somebody lifts the near end of it.
    void Toss(Fortress f, Commander foe, float back, float power) {
        float turn = def.force * power / Mathf.Max(3f, Mathf.Abs(back - pivot.x));
        void Lift(Rigidbody r, float share) {
            Vector3 d = r.worldCenterOfMass - new Vector3(back, floor, 0f);
            r.linearVelocity = new Vector3(travelDir * Mathf.Max(0f, d.y) * turn * 0.6f, Mathf.Max(0f, -d.x * travelDir) * turn, 0f) * share;
            r.angularVelocity = new Vector3(0f, 0f, -travelDir * turn * share);
        }
        foreach (Block b in f.blocks) if (b != null && b.IsAlive && b.rb != null && !b.rb.isKinematic && Mathf.Abs(b.transform.position.x - foe.transform.position.x) < Wide) Lift(b.rb, 1f);
        if (foe.IsAlive && !foe.rb.isKinematic) Lift(foe.rb, 0.6f);
    }
}
