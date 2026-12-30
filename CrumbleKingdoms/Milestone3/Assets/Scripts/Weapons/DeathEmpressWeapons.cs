using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Shadow Grasp: she raises her hand towards the nearest enemy and the Count foremost things of his turn to shadow, one
// after the other: blocks are simply gone. His commander counts as soon as nothing of his stands in front of him, once:
// KillChance that he goes the same way, otherwise def.damage.
public class EmpressGrasp : Projectile {
    const int Count = 5;
    const float KillChance = 0.3f;

    public override bool CanActivate => false;

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) {
        WeaponFactory.Spawn<EmpressGrasp>("Shadow Grasp", owner, def, origin, Vector3.zero);
    }

    // A clawed black hand, palm up, something red burning over it.
    public static GameObject Model(Transform parent) {
        GameObject root = ModelKit.Root("Shadow Grasp", parent);
        Transform h = EmpressKit.Pivot("Hand", root.transform, Vector3.zero, new Vector3(0f, 0f, -38f));
        Material m = EmpressKit.ShadowMat;
        ModelKit.MeshPart(h, WorldMeshes.Frustum(7, 0.11f, 0.16f, 0.34f), new Vector3(0f, -0.5f, 0f), Vector3.one, m);
        ModelKit.MeshPart(h, MeshKit.Rock(0.22f, 0, 0f, 2), new Vector3(0f, -0.1f, 0f), new Vector3(1f, 0.95f, 0.5f), m);
        for (int k = 0; k < 5; k++) {
            float a = k == 4 ? 68f : 24f - k * 17f;
            Vector3 d = Quaternion.Euler(0f, 0f, a) * Vector3.up, at = new Vector3(0f, -0.1f, 0f) + d * 0.17f;
            Vector3 mid = at + d * 0.2f, tip = mid + (Quaternion.Euler(0f, 0f, -a * 0.75f) * d) * 0.24f;
            EmpressKit.Rod(h, at, mid, 0.05f, 0.042f, m);
            EmpressKit.Rod(h, mid, tip, 0.042f, 0.004f, m);
        }
        ModelKit.MeshPart(h, MeshKit.Rock(0.09f, 0, 0f, 2), new Vector3(0.02f, 0.28f, -0.12f), Vector3.one, EmpressKit.IrisMat);
        return root;
    }

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 9f;
        StartCoroutine(Grasp());
    }

    IEnumerator Grasp() {
        Commander me = owner.commander, foe = EmpressKit.NearestEnemy(owner);
        if (me == null || foe == null) { Finish(true); yield break; }
        Fortress f = foe.fortress;
        EmpressSounds.Play(EmpressSounds.Raise, me.AimPoint, 1f);
        Vector3 palm = me.transform.position + new Vector3(owner.Facing * 0.9f, 2.1f, -1.5f);
        PentagramFx.Spawn(palm, 0.1f, 1.5f, 1.5f, 120f, EmpressKit.BloodHdr);
        ShadowWisp.Gather(transform, 10, 3.5f, 0.6f);
        transform.position = palm;
        for (float t = 0f; t < 0.55f; t += Time.deltaTime) {
            if (me.rig != null) me.rig.SetArm(Mathf.Lerp(me.rig.armRest, 112f, Mathf.SmoothStep(0f, 1f, t / 0.3f)));
            yield return null;
        }
        // The camera goes with her gaze.
        Vector3 there = new Vector3(foe.transform.position.x, f.transform.position.y + 5f, 0f), from = transform.position;
        for (float t = 0f; t < 0.4f; t += Time.deltaTime) { transform.position = Vector3.Lerp(from, there, Mathf.SmoothStep(0f, 1f, t / 0.4f)); yield return null; }
        yield return new WaitForSeconds(0.15f);

        bool taken = false;
        for (int i = 0; i < Count; i++) {
            Component next = Foremost(me, foe, taken);
            if (next == null) break;
            if (!impacted) RaiseImpact(next.transform.position);
            transform.position = Vector3.Lerp(transform.position, next.transform.position, 0.5f);
            if (me.rig != null) me.rig.SetArm(i % 2 == 0 ? 120f : 106f);
            BattleCamera.Shake(0.16f);
            if (next is Block b) ShadowPop.Of(b);
            else { taken = true; Take(foe); if (!foe.IsAlive) break; }
            yield return new WaitForSeconds(0.2f);
        }
        yield return new WaitForSeconds(0.35f);
        if (me != null) me.ResetPose();
        Finish(true);
    }

    // What stands closest to her on the enemy's side, looking the way she faces.
    static Component Foremost(Commander me, Commander foe, bool taken) {
        float x0 = me.transform.position.x;
        int dir = foe.transform.position.x >= x0 ? 1 : -1;
        Component best = null;
        float bestD = float.MaxValue;
        foreach (Block b in foe.fortress.blocks) {
            if (b == null || !b.IsAlive) continue;
            float d = (b.transform.position.x - x0) * dir - b.size.x * 0.5f;
            if (d > 0.5f && d < bestD) { bestD = d; best = b; }
        }
        if (foe.IsAlive && !taken) {
            float d = (foe.transform.position.x - x0) * dir - 0.4f;
            if (d < bestD) best = foe;
        }
        return best;
    }

    void Take(Commander foe) {
        Vector3 p = foe.AimPoint;
        PentagramFx.Spawn(EmpressKit.Front(p), 0.4f, 2.6f, 0.9f, 200f, EmpressKit.BloodHdr);
        SlashFx.Spawn(p, 3f, 0.4f, EmpressKit.BloodHdr, 7);
        bool gone = Random.value < KillChance;
        EmpressSounds.Play(EmpressSounds.Pop, p, 1f, gone ? 0.55f : 0.8f);
        foe.ApplyDamage(new DamageInfo(gone ? foe.maxHP + 1f : def.damage, DamageType.Magic, p, owner));
        if (gone && !foe.IsAlive) {
            foe.deathCause = "Taken by the shadow";
            ShadowPop.Spawn(foe.transform.position + Vector3.up * 0.8f, Quaternion.identity, MeshKit.Box(new Vector3(0.7f, 1.6f, 0.5f)), new Vector3(0.7f, 1.6f, 0.5f));
            if (foe.rig != null) foe.rig.gameObject.SetActive(false);
        }
    }

    protected override void OnLost() { Finish(true); }
}

// Descend: a thrown shard marks a place. She leaves hers, appears high over it and comes down on it at a slant.
public class EmpressShard : Projectile {
    const float Height = 7.5f, Slant = 7f, DiveTime = 0.2f;
    bool marked;

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) {
        WeaponFactory.Spawn<EmpressShard>("Shard", owner, def, origin, velocity);
    }

    // A black splinter with a red heart.
    public static GameObject Model(Transform parent) {
        GameObject root = ModelKit.Root("Shard", parent);
        Material m = EmpressKit.ShadowMat;
        ModelKit.MeshPart(root.transform, WorldMeshes.Frustum(4, 0.12f, 0f, 0.62f), Vector3.zero, new Vector3(1f, 1f, 0.6f), m, new Vector3(0f, 0f, -90f));
        ModelKit.MeshPart(root.transform, WorldMeshes.Frustum(4, 0.12f, 0f, 0.3f), Vector3.zero, new Vector3(1f, 1f, 0.6f), m, new Vector3(0f, 0f, 90f));
        for (int s = -1; s <= 1; s += 2)
            ModelKit.MeshPart(root.transform, WorldMeshes.Frustum(4, 0.06f, 0f, 0.36f), new Vector3(-0.05f, s * 0.07f, 0f), new Vector3(1f, 1f, 0.5f), m, new Vector3(0f, 0f, -90f + s * 38f));
        ModelKit.MeshPart(root.transform, MeshKit.Rock(0.075f, 0, 0f, 1), new Vector3(0f, 0f, -0.06f), Vector3.one, EmpressKit.IrisMat);
        return root;
    }

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 10f;
        EmpressSounds.Play(EmpressSounds.Seize, transform.position, 0.5f, 1.6f);
        Model(transform);
        SphereCollider c = gameObject.AddComponent<SphereCollider>();
        c.radius = 0.16f;
        AddBody(0.5f, velocity);
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
        VFX.Trail(transform, new Color(2.4f, 0.1f, 0.2f), 0.28f, 0.3f);
    }

    protected override void FixedUpdate() {
        if (marked) { age += Time.fixedDeltaTime; if (age > maxLifetime) Finish(true); return; }
        base.FixedUpdate();
        if (!finished && rb != null) FaceVelocity(rb.linearVelocity);
    }

    void OnCollisionEnter(Collision c) { Mark(c.contactCount > 0 ? c.GetContact(0).point : transform.position); }

    protected override void OnLost() {
        if (!marked && transform.position.y < World.WaterY + 1f && Mathf.Abs(transform.position.x) < World.ArenaHalfWidth) Mark(new Vector3(transform.position.x, World.WaterY, 0f));
        else Finish(true);
    }

    void Mark(Vector3 p) {
        if (marked || finished) return;
        marked = true;
        p.z = 0f;
        transform.position = p;
        rb.isKinematic = true;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
        RaiseImpact(p);
        StartCoroutine(Fall(p));
    }

    IEnumerator Fall(Vector3 p) {
        Commander me = owner.commander;
        PentagramFx.Spawn(EmpressKit.Front(p), 0.3f, 2.8f, 1.5f, 160f, EmpressKit.BloodHdr, default, 0f, 0.45f);
        // She goes: a burst of feathers where she stood.
        GameObject body = null;
        if (me != null && me.IsAlive) {
            if (me.rig != null) me.rig.gameObject.SetActive(false);
            FlameFx.Burst(me.AimPoint, 14, 8f, 0.34f);
            VFX.Dust(me.AimPoint, 1.6f, new Color(0.02f, 0.01f, 0.015f, 0.85f));
            EmpressSounds.Play(EmpressSounds.Dive, me.AimPoint, 0.8f, 1.3f);
        }
        yield return new WaitForSeconds(0.28f);
        int side = p.x >= (me != null ? me.transform.position.x : owner.transform.position.x) ? -1 : 1;
        Vector3 high = p + new Vector3(side * Slant, Height, 0f), dir = (p - high).normalized;
        body = ModelKit.Root("Descending");
        Transform pose = EmpressKit.Pivot("Pose", body.transform, new Vector3(0f, 0f, 0.9f));
        CommanderRig rig = EmpressLook.BuildRisen(owner.TeamColor, 1, pose);
        EmpressRisen life = rig.GetComponent<EmpressRisen>();
        body.transform.localScale = Vector3.one * 1.8f;
        body.transform.position = high;
        transform.position = p + new Vector3(side * 4f, 6f, 0f);                             // the camera looks up to her
        PentagramFx.Spawn(high + Vector3.back, 0.5f, 4.5f, 0.7f, -220f, EmpressKit.BloodHdr);
        EmpressSounds.Play(EmpressSounds.Raise, high, 0.8f, 1.4f);
        for (float t = 0f; t < 0.5f; t += Time.deltaTime) {
            float k = t / 0.5f;
            if (life != null) life.wingOpen = Mathf.Clamp01(k * 3f);
            body.transform.position = high + Vector3.up * 1.6f * Mathf.Sin(k * Mathf.PI * 0.5f);
            body.transform.rotation = Quaternion.Euler(0f, 0f, side * Mathf.Lerp(0f, -20f, k));
            yield return null;
        }
        // ...and down, head first, wings folded.
        GameObject trail = VFX.Trail(body.transform, new Color(3f, 0.12f, 0.2f), 2.4f, 0.3f);
        trail.transform.localPosition = new Vector3(0f, 0.9f, -0.4f);
        EmpressSounds.Play(EmpressSounds.Dive, p, 1f);
        if (life != null) life.wingOpen = 0.12f;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
        Vector3 start = body.transform.position;
        for (float t = 0f; t < DiveTime; t += Time.deltaTime) {
            float k = t / DiveTime;
            body.transform.position = Vector3.Lerp(start, p, k * k);
            body.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            transform.position = Vector3.Lerp(p + new Vector3(side * 4f, 6f, 0f), p, k);
            yield return null;
        }
        Slam(p, dir);
        Destroy(body);
        yield return new WaitForSeconds(0.55f);
        if (me != null && me.IsAlive && me.rig != null) {
            me.rig.gameObject.SetActive(true);
            ShadowWisp.Gather(me.rig.head != null ? me.rig.head : me.transform, 8, 2.5f, 0.4f);
            FlameFx.Burst(me.AimPoint, 6, 3f);
        }
        yield return new WaitForSeconds(0.25f);
        Finish(true);
    }

    void Slam(Vector3 p, Vector3 dir) {
        EmpressSounds.Play(EmpressSounds.Slam, p, 1f);
        Explosion.Create(p, def.radius, def.damage, def.force, owner, DamageType.Magic, BlastStyle.Void, 0.5f, false);   // her own blast: red and black
        Vector3 front = EmpressKit.Front(p);
        FxLayers.Flash.Emit(front, Vector3.zero, 15f, 0.16f, new Color(1f, 0.55f, 0.55f));
        FxLayers.Glow.Emit(front, Vector3.zero, 13f, 0.6f, new Color(1f, 0.04f, 0.08f));
        for (int i = 0; i < 3; i++) VFX.Sparks(p, new Color(2.6f, 0.2f, 0.25f), 40);
        for (int i = 0; i < 4; i++) VFX.Dust(p + (Vector3)Random.insideUnitCircle * 2f, 3f, new Color(0.03f, 0.01f, 0.015f, 0.85f));
        if (p.y <= World.WaterY + 0.1f) VFX.Splash(p, 4f);
        PentagramFx.Spawn(EmpressKit.Front(p), 1f, 6f, 1f, 90f, new Color(3.2f, 0.15f, 0.22f), default, 0f, 0.08f);
        SlashFx.Spawn(p, 8f, 0.6f, new Color(3.4f, 0.2f, 0.3f), 11, 30f);
        SlashFx.Spawn(p, 5f, 0.45f, new Color(2.6f, 0.6f, 0.7f), 7, -50f);
        FlameFx.Burst(p, 22, 12f, 0.4f);
        VFX.ScreenFlash(new Color(0.8f, 0.02f, 0.06f, 0.35f), 0.3f);
        VFX.LightFlash(p, new Color(1f, 0.1f, 0.15f), 14f, 18f, 0.5f);
        if (VoidRealm.I != null) VoidRealm.I.Impact();
        float along = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        CutFx.Spawn(p, along, 46f, 1.3f, 0.36f, 0.9f, 0.85f);
        CutFx.Spawn(p, along + 62f, 30f, 0.8f, 0.3f, 0f);
        CutFx.Spawn(p, along - 48f, 34f, 0.8f, 0.33f, 0f);
        TimeFX.SlowMo(0.25f, 0.16f);
        BattleCamera.Shake(0.9f);
    }

    protected override void OnDestroy() {
        base.OnDestroy();
        if (owner != null && owner.commander != null && owner.commander.IsAlive && owner.commander.rig != null) owner.commander.rig.gameObject.SetActive(true);
    }
}

// Umbral Shell: the shadows around her fly in and close into a black shell. Like the Vampire's cloak it takes every hit of
// the first enemy turn that lands one, or lasts through two of her turns.
public class EmpressShellCast : Projectile {
    public override bool CanActivate => false;

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) {
        EmpressShell worn = EmpressShell.Of(owner);
        if (worn != null) worn.Cancel();
        WeaponFactory.Spawn<EmpressShellCast>("Umbral Shell", owner, def, owner.CommanderAlive ? owner.commander.AimPoint : origin, Vector3.zero);
    }

    public static GameObject Model(Transform parent) {
        GameObject root = ModelKit.Root("Umbral Shell", parent);
        ModelKit.MeshPart(root.transform, MeshKit.Rock(0.42f, 0, 0f, 3), Vector3.zero, Vector3.one, EmpressKit.ShadowMat);
        Material edge = EmpressKit.IrisMat;
        for (int k = 0; k < 14; k++) {
            float a = k * 137.5f, y = 1f - 2f * (k + 0.5f) / 14f, r = Mathf.Sqrt(1f - y * y);
            Vector3 d = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * r, y, Mathf.Sin(a * Mathf.Deg2Rad) * r), b = Vector3.Cross(d, Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            EmpressKit.Rod(root.transform, d * 0.425f - b * 0.1f, d * 0.43f + b * 0.1f, 0.012f, 0.004f, edge);
        }
        return root;
    }

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 5f;
        StartCoroutine(Absorb());
    }

    IEnumerator Absorb() {
        EmpressSounds.Play(EmpressSounds.Absorb, transform.position, 1f);
        Transform heart = owner.commander.rig != null && owner.commander.rig.head != null ? owner.commander.rig.head : transform;
        for (int i = 0; i < 5; i++) {
            ShadowWisp.Gather(heart, 9, 8f, 0.75f);
            yield return new WaitForSeconds(0.11f);
        }
        yield return new WaitForSeconds(0.35f);
        if (owner.CommanderAlive) EmpressShell.Create(owner);
        yield return new WaitForSeconds(0.45f);
        Finish(true);
    }

    protected override void OnLost() { Finish(true); }
}

public class EmpressShell : TurnEffect {
    const int Turns = 2;
    const float Radius = 2.1f, FeedbackEvery = 0.3f;
    Commander commander;
    System.Func<DamageInfo, bool> shieldFn;
    Material mat;
    Transform ball;
    int ownerTurns, spentTurn = -1;
    float hit, grown, lastFeedback = -10f;
    bool breaking;

    public override string StatusText => "Shell " + Mathf.Max(1, Turns - ownerTurns);
    public override Color StatusColor => WeaponDefs.Hex("E01228");

    public static EmpressShell Of(Fortress f) {
        foreach (TurnEffect e in All) if (e is EmpressShell s && s.owner == f && !s.breaking) return s;
        return null;
    }

    public static EmpressShell Create(Fortress owner) {
        EmpressShell s = new GameObject("Umbral Shell").AddComponent<EmpressShell>();
        s.Init(owner, owner);
        s.commander = owner.commander;
        s.mat = EmpressKit.NewMat("Shell");
        s.ball = ModelKit.MeshPart(s.transform, ModelKit.Primitive(PrimitiveType.Sphere), Vector3.zero, Vector3.zero, s.mat).transform;
        ModelKit.Shadows(s.gameObject, false, false);
        s.shieldFn = s.Take;
        s.commander.shield = s.shieldFn;
        s.hit = 1f;
        s.Follow();
        Vector3 p = s.transform.position;
        SlashFx.Spawn(p, 4.5f, 0.5f, EmpressKit.BloodHdr, 8);
        VFX.LightFlash(p, new Color(1f, 0.08f, 0.12f), 9f, 10f, 0.4f);
        BattleCamera.Shake(0.35f);
        return s;
    }

    void Follow() { transform.position = commander.transform.position + new Vector3(0f, 1.05f, -1f); }

    void Update() {
        if (commander == null || (!commander.IsAlive && !breaking)) { StartCoroutine(Break()); return; }
        if (!breaking) Follow();
        grown = Mathf.MoveTowards(grown, 1f, Time.deltaTime * 4f);
        hit = Mathf.MoveTowards(hit, 0f, Time.deltaTime * 2.5f);
        if (!breaking) ball.localScale = Vector3.one * 2f * Radius * (1f - Mathf.Pow(1f - grown, 3f)) * (1f + 0.02f * Mathf.Sin(Time.time * 4f) + 0.07f * hit);
        mat.SetFloat("_Hit", hit);
    }

    bool Take(DamageInfo d) {
        if (breaking) return false;
        BattleManager bm = BattleManager.I;
        if (spentTurn < 0 && bm != null && bm.Current != null && bm.Current.team != owner.team) spentTurn = bm.Turn;
        hit = 1f;
        if (Time.time >= lastFeedback + FeedbackEvery) {
            lastFeedback = Time.time;
            VFX.FloatingText(commander.transform.position + Vector3.up * 3f, "NOTHING", new Color(1f, 0.25f, 0.3f), 1.15f);
            EmpressSounds.Play(EmpressSounds.Block, commander.AimPoint, 0.9f);
            SlashFx.Spawn(transform.position, 3.2f, 0.3f, EmpressKit.BloodHdr, 5);
        }
        return true;
    }

    public override IEnumerator OnTurnStart(Fortress shooter) {
        if (breaking) yield break;
        if (shooter == owner) ownerTurns++;
        int turn = BattleManager.I != null ? BattleManager.I.Turn : int.MaxValue;
        if ((spentTurn >= 0 && turn > spentTurn) || ownerTurns >= Turns) yield return Break();
    }

    IEnumerator Break() {
        if (breaking) yield break;
        breaking = true;
        Release();
        EmpressSounds.Play(EmpressSounds.Block, transform.position, 0.8f, 0.7f);
        FlameFx.Burst(transform.position, 12, 7f);
        SlashFx.Spawn(transform.position, 5f, 0.45f, EmpressKit.BloodHdr, 12);
        Vector3 s = ball.localScale;
        for (float t = 0f; t < 0.25f; t += Time.deltaTime) {
            ball.localScale = s * (1f + 1.2f * t);
            mat.SetFloat("_Alpha", 1f - t / 0.25f);
            yield return null;
        }
        Destroy(gameObject);
    }

    void Release() { if (commander != null && commander.shield == shieldFn) commander.shield = null; }
    public override void Cancel() { Release(); base.Cancel(); }
    void OnDestroy() { Release(); if (mat != null) Destroy(mat); }
}

// Exile: she flies at the nearest enemy commander, seizes him and hurls him into her walls; his place and his walls are
// hers now, hers are his (Fortress.SwapBases). Both turn round (Fortress.displaced lets a commander among his enemies aim
// either way). He takes about def.damage and breaks the blocks he crashes into.
public class EmpressExile : Projectile {
    const float CrashRadius = 1.5f;

    public override bool CanActivate => false;

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) {
        WeaponFactory.Spawn<EmpressExile>("Exile", owner, def, origin, Vector3.zero);
    }

    // A pale little figure held by a black claw.
    public static GameObject Model(Transform parent) {
        GameObject root = ModelKit.Root("Exile", parent);
        Transform t = EmpressKit.Pivot("Tilt", root.transform, Vector3.zero, new Vector3(0f, 0f, -38f));
        Material pale = Mats.Lit(new Color(0.85f, 0.8f, 0.8f), 0.4f), black = EmpressKit.ShadowMat;
        Transform man = EmpressKit.Pivot("Man", t, new Vector3(0f, -0.1f, 0f), new Vector3(0f, 0f, 24f));
        ModelKit.MeshPart(man, MeshKit.Rock(0.12f, 0, 0f, 2), new Vector3(0f, 0.28f, 0f), Vector3.one, pale);
        ModelKit.MeshPart(man, WorldMeshes.Frustum(7, 0.08f, 0.12f, 0.3f), new Vector3(0f, -0.1f, 0f), Vector3.one, pale);
        for (int s = -1; s <= 1; s += 2) {
            EmpressKit.Rod(man, new Vector3(s * 0.1f, 0.15f, 0f), new Vector3(s * 0.3f, 0.02f, 0f), 0.035f, 0.025f, pale);
            EmpressKit.Rod(man, new Vector3(s * 0.05f, -0.1f, 0f), new Vector3(s * 0.12f, -0.38f, 0f), 0.04f, 0.03f, pale);
        }
        EmpressKit.Rod(t, new Vector3(0f, 0.95f, 0.02f), new Vector3(0f, 0.45f, 0.02f), 0.13f, 0.1f, black);
        for (int k = 0; k < 4; k++) {
            float x = (k - 1.5f) * 0.15f;
            EmpressKit.Rod(t, new Vector3(x * 0.5f, 0.5f, -0.08f), new Vector3(x * 1.5f, 0.24f, -0.17f), 0.045f, 0.038f, black);
            EmpressKit.Rod(t, new Vector3(x * 1.5f, 0.24f, -0.17f), new Vector3(x * 0.9f, -0.04f, -0.2f), 0.038f, 0.004f, black);
        }
        return root;
    }

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 9f;
        StartCoroutine(Seize());
    }

    IEnumerator Seize() {
        Commander me = owner.commander, foe = EmpressKit.NearestEnemy(owner);
        if (me == null || !me.IsAlive || foe == null) { Finish(true); yield break; }
        Fortress f = foe.fortress;
        Vector3 mine = me.transform.position, his = foe.transform.position;
        int dir = his.x >= mine.x ? 1 : -1;
        Vector3 landing = CrashPoint(owner, dir);
        EmpressRisen life = me.rig != null ? me.rig.GetComponent<EmpressRisen>() : null;
        Hold(me, true);
        Hold(foe, true);

        // She goes...
        EmpressSounds.Play(EmpressSounds.Seize, mine, 1f);
        FlameFx.Burst(me.AimPoint, 12, 7f);
        GameObject trail = VFX.Trail(me.transform, new Color(2.8f, 0.1f, 0.18f), 1.5f, 0.35f);
        trail.transform.localPosition = new Vector3(0f, 1f, -1f);
        if (life != null) { life.wingOpen = 0.35f; life.beat = 0f; }
        Vector3 grab = his + new Vector3(-dir * 0.9f, 0.5f, 0f);
        for (float t = 0f; t < 0.48f; t += Time.deltaTime) {
            float k = t / 0.48f, e = k * k * (3f - 2f * k);
            Vector3 p = Vector3.Lerp(mine, grab, e) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 5f;
            Place(me, p, -dir * 35f * Mathf.Sin(k * Mathf.PI));
            transform.position = p;
            yield return null;
        }
        RaiseImpact(his);
        TimeFX.SlowMo(0.15f, 0.22f);
        BattleCamera.Shake(0.6f);
        CutFx.Spawn(foe.AimPoint, dir * 28f, 34f, 0.9f, 0.32f, 0.8f);
        if (VoidRealm.I != null) VoidRealm.I.Impact();
        SlashFx.Spawn(foe.AimPoint, 4f, 0.4f, EmpressKit.BloodHdr, 7);
        PentagramFx.Spawn(EmpressKit.Front(foe.AimPoint), 0.5f, 3f, 0.8f, 180f, EmpressKit.BloodHdr);
        if (life != null) { life.wingOpen = 1f; life.beat = 2f; }

        // ...lifts him out through his own roof...
        for (float t = 0f; t < 0.5f; t += Time.deltaTime) {
            float k = t / 0.5f;
            Vector3 up = his + Vector3.up * 7f * Mathf.SmoothStep(0f, 1f, k);
            Place(foe, up, 0f);
            Place(me, up + new Vector3(-dir * 0.9f, 0.5f, 0f), 0f);
            transform.position = up;
            yield return null;
        }
        // ...and hurls him at her island while she sinks into his place.
        EmpressSounds.Play(EmpressSounds.Dive, his, 1f);
        Vector3 top = foe.transform.position, hers = me.transform.position;
        GameObject smoke = VFX.Emitter(foe.transform, new Color(0.06f, 0.02f, 0.03f), 0.6f, 30f);
        for (float t = 0f; t < 0.85f; t += Time.deltaTime) {
            float k = t / 0.85f;
            Vector3 p = Vector3.Lerp(top, landing, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 9f;
            Place(foe, p, dir * 720f * k);
            Place(me, Vector3.Lerp(hers, his, Mathf.SmoothStep(0f, 1f, k * 1.2f)), 0f);
            transform.position = p;
            yield return null;
        }
        if (smoke != null) Destroy(smoke);
        if (trail != null) Destroy(trail);
        Place(foe, landing, 0f);
        Place(me, his, 0f);
        float roof = foe.launchHeight;
        foe.launchHeight = 2.05f;      // he throws from open ground, she from where he did
        me.launchHeight = roof;
        Hold(foe, false);
        Hold(me, false);
        Fortress.SwapBases(owner, f);
        owner.Face(-dir);
        f.Face(dir);
        VFX.Dust(landing, 3f);
        SlashFx.Spawn(landing + Vector3.up, 3.5f, 0.4f, EmpressKit.BloodHdr, 8);
        SFX.Play(SoundId.ExplosionSmall, landing, 1f, 0.7f);
        BattleCamera.Shake(0.8f);
        foreach (Collider c in Physics.OverlapSphere(landing + new Vector3(-dir * 0.3f, -0.8f, 0f), CrashRadius, Layers.BlockMask)) {
            Block b = c.GetComponent<Block>();
            if (b == null || !b.IsAlive) continue;
            Vector3 kick = (b.transform.position - landing).normalized * 3f + new Vector3(-dir * 2f, 1f, 0f);
            b.Break(new DamageInfo(b.hp, DamageType.Impact, landing, owner, kick * Mathf.Max(1f, b.rb.mass)));
        }
        // Magic: impacts do not count for a moment after Hold lets him go.
        foe.ApplyDamage(new DamageInfo(Random.Range(def.damage - 2f, def.damage + 2f), DamageType.Magic, landing, owner));
        if (!foe.IsAlive) foe.deathCause = "Dashed against the walls";
        if (life != null) life.beat = 1f;
        FlameFx.Burst(me.AimPoint, 8, 4f);
        yield return new WaitForSeconds(0.5f);
        Finish(true);
    }

    static void Place(Commander c, Vector3 p, float turn) {
        c.rb.position = p;
        c.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, 0f, turn));
    }

    static void Hold(Commander c, bool held) {
        c.col.enabled = !held;
        if (held) { c.rb.linearVelocity = Vector3.zero; c.rb.isKinematic = true; return; }
        c.rb.isKinematic = false;
        c.Restore(c.transform.position, c.hp);      // upright, at rest, a moment's grace from crushing
    }

    // The top of the front wall of `f` on the side `dir`; open ground in front of it when nothing stands there any more.
    static Vector3 CrashPoint(Fortress f, int dir) {
        float ground = f.transform.position.y;
        for (float d = f.blueprint.width * 0.5f + 0.5f; d > -f.blueprint.width * 0.5f; d -= 0.25f) {
            float x = f.transform.position.x + dir * d;
            if (TopAt(x) < ground + 1.5f) continue;
            x -= dir * 0.6f;
            return new Vector3(x, Mathf.Max(TopAt(x), ground) + 0.03f, 0f);
        }
        return OpenGround(f, dir);
    }

    static float TopAt(float x) {
        return Physics.SphereCast(new Vector3(x, 70f, 0f), 0.35f, Vector3.down, out RaycastHit top, 120f, Layers.BlockMask) ? top.point.y : float.MinValue;
    }

    // Free ground in front of the walls of `f` on the side `dir`, or the top of whatever lies there.
    static Vector3 OpenGround(Fortress f, int dir) {
        float edge = f.transform.position.x + dir * Mathf.Max(3f, f.blueprint.width * 0.5f);
        for (float x = edge + dir * 1.6f; Mathf.Abs(x - f.transform.position.x) > 1f; x -= dir * 0.7f)
            if (Physics.Raycast(new Vector3(x, 70f, 0f), Vector3.down, out RaycastHit ground, 120f, Layers.GroundMask) && ground.point.y > World.WaterY + 1f) {
                float y = ground.point.y;
                if (Physics.SphereCast(new Vector3(x, 70f, 0f), 0.35f, Vector3.down, out RaycastHit top, 120f, Layers.GroundMask | Layers.BlockMask)) y = Mathf.Max(y, top.point.y);
                return new Vector3(x, y + 0.03f, 0f);
            }
        return f.transform.position + Vector3.up * 0.1f;
    }

    protected override void OnLost() { Finish(true); }
}
