using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// What his other self does with those arms. Each weapon is a short act of ProfessorTitan's (the turn waits for it), then the blow. (Run, Over, Landing...: also for EclipseWeapons.)
static class TitanActs {
    // Runs `act` while the turn waits; afterwards he goes back to his stance.
    public static void Run<T>(Fortress owner, Func<T, IEnumerator> act) where T : Titan {
        T t = owner.commander != null ? owner.commander.titan as T : null;
        if (t == null) return;
        TurnActor hold = new GameObject("Titan at work").AddComponent<TurnActor>();
        t.Begin();
        Runner.Run(Do());
        IEnumerator Do() {
            yield return act(t);
            if (hold != null) UnityEngine.Object.Destroy(hold.gameObject);
            yield return new WaitForSeconds(0.45f);
            if (t != null) t.Free();
        }
    }

    public static IEnumerator Over(float seconds, Action<float> each) {
        for (float t = 0f; t < seconds; ) { t += Time.deltaTime; each(Mathf.Clamp01(t / seconds)); yield return null; }
    }

    // Where a throw from here would come down: the enemy, the ground or the sea.
    public static Vector3 Landing(Fortress owner, Vector3 origin, Vector3 velocity, float gravityScale) {
        Vector3 p = origin, v = velocity, a = Ballistics.Accel(gravityScale, 0f);
        for (int i = 0; i < 900; i++) {
            Vector3 q = p + v * Ballistics.Dt;
            v += a * Ballistics.Dt;
            Vector3 d = q - p;
            RaycastHit best = default;
            bool any = false;
            foreach (RaycastHit h in Physics.RaycastAll(p, d.normalized, d.magnitude, Layers.BodiesMask | Layers.GroundMask, QueryTriggerInteraction.Ignore))
                if (!ProfessorKit.Own(h.collider, owner) && h.collider.gameObject.layer != Layers.Debris && (!any || h.distance < best.distance)) { best = h; any = true; }
            if (any) return best.point;
            if (q.y <= World.WaterY) return new Vector3(q.x, World.WaterY, 0f);
            p = q;
        }
        return p;
    }

    // Walls take the blast as usual, but they save nobody from a blow as big as the house: an enemy commander within half of `reach` takes `man`, further out
    // less. The blow goes `down` metres below p.
    public static void Blow(Vector3 p, WeaponDef def, float share, float man, float reach, Fortress owner, BlastStyle style, float upward, float down = 0f) {
        foreach (Fortress e in BattleManager.I.EnemiesOf(owner)) {
            if (!e.CommanderAlive) continue;
            Vector3 at = e.commander.AimPoint;
            float k = Mathf.Clamp01(2f - 2f * Vector2.Distance(at, new Vector2(p.x, Mathf.Clamp(at.y, p.y - down, p.y))) / reach);
            e.commander.ApplyDamage(new DamageInfo(man * share * k, DamageType.Impact, at, owner));
        }
        Explosion.Create(p, def.radius, def.damage * share, def.force, owner, DamageType.Impact, style, upward, onCommanders: 0f);
    }

    public static float Ground(float x) { return World.GroundAt(x, out float y) ? y : World.WaterY; }
    public static void Look(Vector3 at, float far, float seconds) { if (BattleCamera.I != null) BattleCamera.I.Shot(new Vector2(at.x, at.y), far, seconds); }
}

// A piece of the island, thrown. It bounces once.
public class BedrockShot : Projectile {
    const float Radius = 1.7f;
    int hits;
    float hitAt;

    public static GameObject Model(Transform parent) {
        GameObject root = ModelKit.Root("Bedrock", parent);
        Rock(root.transform, 0.72f);
        return root;
    }

    // Torn out by hand: rock below, a crust of earth and grass on top.
    public static Transform Rock(Transform parent, float r) {
        Transform t = EmpressKit.Pivot("Rock", parent, Vector3.zero);
        t.localScale = Vector3.one * r;
        ModelKit.MeshPart(t, MeshKit.Rock(1f, 41, 0.2f, 1), Vector3.zero, Vector3.one, Mats.Lit(new Color(0.42f, 0.38f, 0.35f), 0.1f));
        ModelKit.MeshPart(t, MeshKit.Rock(0.62f, 12, 0.25f, 1), new Vector3(0.52f, -0.42f, -0.25f), Vector3.one, Mats.Lit(new Color(0.34f, 0.31f, 0.29f), 0.1f));
        ModelKit.MeshPart(t, MeshKit.Rock(0.55f, 33, 0.25f, 1), new Vector3(-0.6f, -0.2f, -0.3f), Vector3.one, Mats.Lit(new Color(0.48f, 0.43f, 0.38f), 0.1f));
        ModelKit.MeshPart(t, MeshKit.Rock(0.86f, 7, 0.15f, 1), new Vector3(0.02f, 0.44f, 0f), new Vector3(1.06f, 0.55f, 1.06f), Mats.Lit(new Color(0.34f, 0.22f, 0.13f), 0.05f));
        ModelKit.MeshPart(t, MeshKit.Rock(0.86f, 21, 0.14f, 1), new Vector3(0.02f, 0.62f, 0f), new Vector3(1f, 0.42f, 1f), Mats.Lit(new Color(0.3f, 0.52f, 0.2f), 0.05f));
        return t;
    }

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) { TitanActs.Run<ProfessorTitan>(owner, t => Act(t, owner, def, origin, velocity)); }

    static IEnumerator Act(ProfessorTitan t, Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) {
        float F = owner.Facing, x = t.Waist.x + F * 5f;
        Vector3 spot = new Vector3(x, TitanActs.Ground(x), 6f);
        ProfessorTitan.Limb arm = t.right;
        arm.speed = 11f;
        arm.curl = 0f;
        arm.goal = spot + new Vector3(0f, 4f, 1f);
        arm.roll = 95f;                                            // the palm down
        t.twist = 14f;
        t.lean = 16f;
        yield return new WaitForSeconds(0.38f);
        arm.curl = 0.55f;
        arm.goal = spot + new Vector3(0f, 1.6f, 1f);
        ProfessorSounds.Play(ProfessorSounds.Dig, spot, 1f);
        BattleCamera.Shake(0.55f);
        VFX.Dust(spot + Vector3.back * 3f, 5f);
        yield return new WaitForSeconds(0.16f);
        Transform rock = Rock(null, Radius);
        ModelKit.SetLayer(rock.gameObject, Layers.Effect);
        for (int i = 0; i < 16; i++) FxLayers.Chunks(BlockMaterial.Stone).EmitChunk(spot + Vector3.back * 2f + Random.insideUnitSphere, new Vector3(Random.Range(-5f, 5f), Random.Range(4f, 12f), -1f), Vector3.one * Random.Range(0.15f, 0.5f), 1.3f);
        arm.goal = t.Cocked(velocity.normalized);
        arm.roll = 0f;
        arm.speed = 9f;
        t.lean = -7f;
        t.twist = -14f;
        yield return TitanActs.Over(0.46f, k => { rock.position = t.HandAt(arm); if (Random.value < 0.4f) FxLayers.Dust.Emit(rock.position, Vector3.down * 2f, 0.7f, 0.7f, new Color(0.5f, 0.4f, 0.3f, 0.5f)); });
        ProfessorSounds.Play(ProfessorSounds.Whoosh, origin, 1f);
        arm.goal = t.Around(5.5f, 16f, -9f) + velocity.normalized * 1.5f;
        arm.roll = 70f;
        arm.speed = 26f;
        t.lean = 12f;
        t.twist = 20f;
        yield return TitanActs.Over(0.13f, k => rock.position = Vector3.Lerp(t.HandAt(arm), origin, k * k));
        UnityEngine.Object.Destroy(rock.gameObject);
        arm.curl = 0.1f;
        WeaponFactory.Spawn<BedrockShot>("Bedrock", owner, def, origin, velocity);
        if (BattleCamera.I != null) BattleCamera.I.FollowShot();
    }

    protected override void OnLaunch(Vector3 velocity) {
        Rock(transform, Radius);
        SphereCollider c = gameObject.AddComponent<SphereCollider>();
        c.radius = Radius * 0.9f;
        AddBody(9f, velocity);
        rb.angularVelocity = new Vector3(0f, 0f, -travelDir * 3f);
        VFX.Emitter(transform, new Color(0.45f, 0.38f, 0.3f, 0.6f), 0.7f, 14f);
    }

    protected override void OnLost() {
        if (transform.position.y < World.KillY + 1f) VFX.Splash(transform.position, 4f);
        base.OnLost();
    }

    void OnCollisionEnter(Collision c) {
        if (finished || (hits > 0 && age < hitAt + 0.16f)) return;
        Vector3 p = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
        RaiseImpact(p);
        hits++;
        hitAt = age;
        TitanActs.Blow(p, def, hits == 1 ? 1f : 0.6f, 17f, 6f, owner, BlastStyle.Small, 0.3f);
        VFX.Dust(p, 3.5f);
        ProfessorSounds.Play(ProfessorSounds.Rock, p, 1f, hits == 1 ? 1f : 1.15f);
        BattleCamera.Shake(0.5f);
        if (hits == 1) { rb.linearVelocity = new Vector3(travelDir * 8f, 5f, 0f); return; }
        for (int i = 0; i < 18; i++) FxLayers.Chunks(BlockMaterial.Stone).EmitChunk(EmpressKit.Front(p) + Random.insideUnitSphere, new Vector3(Random.Range(-8f, 8f), Random.Range(2f, 10f), -1f), Vector3.one * Random.Range(0.2f, 0.7f), 1.5f);
        Finish(true);
    }
}

// One clap. What leaves his hands goes straight through everything, weaker behind every wall.
public class ClapWave : Projectile {
    const float OnCommander = 15f;
    const float Speed = 62f, Far = 78f, Thick = 1.1f;
    readonly HashSet<Rigidbody> seen = new HashSet<Rigidbody>();
    readonly LineRenderer[] arcs = new LineRenderer[3];
    Vector3 start, dir;
    float gone;

    public static GameObject Model(Transform parent) {
        GameObject root = ModelKit.Root("Thunderclap", parent);
        Transform t = EmpressKit.Pivot("Hands", root.transform, new Vector3(-0.2f, 0f, 0f), new Vector3(0f, 0f, -38f));
        foreach (int side in new[] { 1, -1 }) {
            GreatHand h = GreatHand.Create(t, "Hand", 0.24f, ProfessorKit.Skin, side < 0, ProfessorKit.HandParts);
            h.transform.localPosition = new Vector3(side * 0.3f, -0.45f, 0f);
            h.transform.localRotation = Quaternion.Euler(0f, side * 62f, side * 9f);
            h.All(-0.2f);
            h.Apply();
        }
        Material air = Mats.Emissive(new Color(0.6f, 0.85f, 1f), new Color(1.2f, 2f, 3f));
        for (int i = 0; i < 7; i++) {
            float a = (90f + (i - 3) * 24f) * Mathf.Deg2Rad;
            Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            EmpressKit.Rod(t, d * 0.78f + Vector3.up * 0.1f, d * (i % 2 == 0 ? 1.08f : 0.98f) + Vector3.up * 0.1f, 0.03f, 0.008f, air);
        }
        return root;
    }

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) { TitanActs.Run<ProfessorTitan>(owner, t => Act(t, owner, def, origin, velocity)); }

    static IEnumerator Act(ProfessorTitan t, Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) {
        void Hands(float shut) {                                                 // 0 = wide open, 1 = palm on palm in front of him
            t.left.pose = t.right.pose = Vector3.Slerp(new Vector3(7.2f, 7.6f, -1.8f), new Vector3(0.36f, 7.2f, -4.9f), shut);
            foreach (ProfessorTitan.Limb l in new[] { t.left, t.right }) l.own = ProfessorTitan.Own(l.side, new Vector3(-1f, 0f, -0.5f * (1f - shut)), Vector3.Lerp(new Vector3(0.25f, 1f, -0.35f), new Vector3(0f, 0.7f, -1f), shut));
        }
        t.left.curl = t.right.curl = -0.1f;
        t.left.speed = t.right.speed = 9f;
        Hands(0f);
        t.lean = -9f;
        yield return new WaitForSeconds(0.5f);
        ProfessorSounds.Play(ProfessorSounds.Whoosh, origin, 1f);
        t.left.speed = t.right.speed = t.left.turning = t.right.turning = 60f;
        t.left.curl = t.right.curl = 0.07f;
        t.lean = 8f;
        t.twist = 18f;
        yield return TitanActs.Over(0.14f, k => Hands(k * k));
        for (int i = 0; i < 30 && !t.Joined; i++) yield return null;             // no bang before the hands have met, however few pictures there are
        TimeFX.SlowMo(0.2f, 0.12f);
        ProfessorSounds.Play(ProfessorSounds.Clap, null, 1f);
        BattleCamera.Shake(1f);
        VFX.ScreenFlash(new Color(0.85f, 0.95f, 1f, 0.5f), 0.18f);
        Vector3 eye = Camera.main.transform.position, bang = (t.HandAt(t.left) + t.HandAt(t.right)) / 2f;
        bang = eye + (bang - eye) * ((VFX.FrontZ - eye.z) / (bang.z - eye.z));   // in front of everything, seen where his hands are
        for (int i = 0; i < 3; i++) FxLayers.Shock.Emit(bang, Vector3.zero, 8f + 7f * i, 0.4f + 0.12f * i, new Color(0.8f, 0.93f, 1f, 0.8f));
        WeaponFactory.Spawn<ClapWave>("Thunderclap", owner, def, origin, velocity);
        if (BattleCamera.I != null) BattleCamera.I.FollowShot();
    }

    float Half => 2.4f + 0.11f * gone;

    protected override void OnLaunch(Vector3 velocity) {
        start = transform.position;
        dir = velocity.normalized;
        manualVelocity = dir * Speed;
        for (int i = 0; i < arcs.Length; i++) { arcs[i] = ProfessorKit.Line(transform, "Front", 0.5f - 0.13f * i, new Color(1.1f, 1.8f, 2.6f) * (1f - 0.25f * i)); arcs[i].positionCount = 21; }
        Draw();
    }

    void Draw() {
        Vector3 up = Vector3.Cross(Vector3.forward, dir);
        for (int i = 0; i < arcs.Length; i++) {
            arcs[i].enabled = gone > 4f;                                         // it comes out of his hands
            for (int k = 0; k < 21; k++) {
                float s = k / 10f - 1f;
                arcs[i].SetPosition(k, transform.position + up * s * Half * (1f - 0.09f * i) - dir * (s * s * Half * 0.55f + i * 1.5f) + new Vector3(0f, 0.12f * Mathf.Sin(age * 50f + k), -2f));
            }
        }
    }

    protected override void FixedUpdate() {
        if (finished) return;
        age += Time.fixedDeltaTime;
        float step = Speed * Time.fixedDeltaTime;
        gone += step;
        transform.position = start + dir * gone;
        Quaternion turn = Quaternion.LookRotation(Vector3.forward, Vector3.Cross(Vector3.forward, dir));
        foreach (Collider c in Physics.OverlapBox(transform.position - dir * Thick, new Vector3(Thick + step * 0.5f, Half, 2.5f), turn, Layers.BodiesMask, QueryTriggerInteraction.Ignore)) {
            if (c.attachedRigidbody == null || seen.Contains(c.attachedRigidbody) || ProfessorKit.Own(c, owner)) continue;
            float left = 1f / (1f + 0.045f * seen.Count);
            if (!impacted) { RaiseImpact(c.bounds.center); TitanActs.Look(c.bounds.center + dir * 6f, 42f, 0.6f); BattleCamera.Shake(0.7f); ProfessorSounds.Play(ProfessorSounds.Rock, c.bounds.center, 0.8f); }
            ProfessorKit.Blow(c, c.gameObject.layer == Layers.Commander ? OnCommander : def.damage * left, (dir + Vector3.up * 0.25f) * def.force * left, owner, DamageType.Impact, seen);
        }
        if (Random.value < 0.8f) FxLayers.Ray.Emit(transform.position + Vector3.Cross(Vector3.forward, dir) * Random.Range(-1f, 1f) * Half + Vector3.back * 2f, dir * Random.Range(20f, 45f), 0.12f, 0.22f, new Color(1f, 1.5f, 2.2f));
        if (World.GroundAt(transform.position.x, out float ground) && transform.position.y - Half < ground + 0.5f) VFX.Dust(new Vector3(transform.position.x, ground, 0f), 2f);
        else if (transform.position.y - Half < World.WaterY + 0.5f && Random.value < 0.4f) VFX.Splash(new Vector3(transform.position.x, World.WaterY, -1f), 2f);
        if (gone > Far || transform.position.y < World.WaterY - 2f) Finish(true);
    }

    void Update() { if (!finished) Draw(); }
}

// git push --force: his arm goes under here and comes up over there.
public class ForcePush : MonoBehaviour {
    public static GameObject Model(Transform parent) {
        GameObject root = ModelKit.Root("Force push", parent);
        Transform t = EmpressKit.Pivot("Fist", root.transform, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, -38f));
        GreatHand h = GreatHand.Create(t, "Hand", 0.42f, ProfessorKit.Skin, false, ProfessorKit.HandParts);
        h.transform.localPosition = new Vector3(0f, -0.62f, 0f);
        h.All(1f);
        h.Apply();
        ProfessorKit.Piece(t, ProfessorKit.Part.Fore, new Vector3(0f, -2.5f, 0f), new Vector3(0.55f, -0.55f, 0.55f));
        Material code = Mats.Emissive(ProfessorKit.Code, ProfessorKit.CodeHdr);
        foreach (int side in new[] { 1, -1 })                         // pushed, whether it wants to or not
            for (int i = 0; i < 2; i++) {
                Vector3 tip = new Vector3(side * 0.86f, 0.55f - 0.42f * i, -0.1f);
                foreach (int half in new[] { 1, -1 }) EmpressKit.Rod(t, tip, tip + new Vector3(half * 0.2f, -0.24f, 0f), 0.05f, 0.05f, code);
            }
        return root;
    }

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) { TitanActs.Run<ProfessorTitan>(owner, t => Act(t, owner, def, origin, velocity)); }

    static IEnumerator Act(ProfessorTitan t, Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) {
        float F = owner.Facing;
        Vector3 land = TitanActs.Landing(owner, origin, velocity, def.gravityScale);
        ProfessorTitan.Limb arm = t.right;
        arm.speed = 10f;
        arm.pose = new Vector3(4.6f, 10.4f, -1f);
        t.lean = -6f;
        yield return new WaitForSeconds(0.32f);
        arm.pose = null;
        arm.goal = t.Around(4f, -4f, -7f);                         // down past the wrist
        arm.speed = 17f;
        t.lean = 20f;
        t.twist = 14f;
        yield return new WaitForSeconds(0.14f);
        Vector3 water = new Vector3(t.Waist.x + F * 4f, World.WaterY, 7f);
        VFX.Splash(water, 5f);
        ProfessorSounds.Play(ProfessorSounds.Burst, water, 0.9f);
        BattleCamera.Shake(0.4f);
        yield return new WaitForSeconds(0.2f);

        // Something runs along under the sea, and the ground over there does not like it.
        float ground = TitanActs.Ground(land.x);
        TitanActs.Look(new Vector3(land.x, Mathf.Max(land.y, ground) + 2f), 36f, 0.5f);
        ProfessorSounds.Play(ProfessorSounds.Boil, land, 0.7f, 1.5f);
        const string command = "$ git push --force";
        GameObject shell = new GameObject("Shell");
        TMPro.TextMeshPro typed = ProfessorKit.Terminal(shell.transform, "", new Vector3(land.x - F * 9f, Mathf.Max(land.y, ground) + 5.5f, -3f), new Vector2(13f, 2.4f), 1.1f);
        yield return TitanActs.Over(0.62f, k => {
            if (typed != null) typed.text = command.Substring(0, Mathf.CeilToInt(command.Length * Mathf.Min(1f, k * 1.25f)));
            if (Random.value < 0.5f) VFX.Dust(new Vector3(land.x + Random.Range(-2f, 2f), ground, -2f), 1.2f);
            FxLayers.Chunks(BlockMaterial.Stone).EmitChunk(new Vector3(land.x + Random.Range(-2f, 2f), ground + 0.1f, -2.5f), Vector3.up * Random.Range(2f, 6f) * k, Vector3.one * 0.15f, 0.6f);
            if (Random.value < 0.2f) BattleCamera.Shake(0.12f);
        });

        GameObject go = new GameObject("Force push");
        MightyArm fist = MightyArm.Create(go.transform, F > 0f ? 1 : -1, 1.75f);
        ModelKit.SetLayer(go, Layers.Effect);
        fist.hand.All(1f);
        fist.hand.Apply();
        float top = Mathf.Max(land.y, ground) + 3.2f;
        Vector3 root = new Vector3(land.x - F * 1.5f, ground - 13f, 0.5f);
        Quaternion turn = MightyArm.Facing(new Vector3(-F * 0.25f, 0f, -1f).normalized, Vector3.up);
        void At(float y) { fist.Bend(root + Vector3.up * Mathf.Max(0f, y - 6f - ground), new Vector3(land.x, y, 0f), root + new Vector3(-F * 12f, 5f, 0f), turn); }
        yield return TitanActs.Over(0.09f, k => At(Mathf.Lerp(ground - 6f, top - 2.5f, k)));
        ProfessorSounds.Play(ProfessorSounds.Rock, land, 1f, 0.9f);
        VFX.Dust(new Vector3(land.x, ground, -2f), 6f);
        if (ground <= World.WaterY) VFX.Splash(new Vector3(land.x, ground, -1f), 5f);
        TimeFX.SlowMo(0.15f, 0.12f);
        TitanActs.Blow(new Vector3(land.x, land.y - 0.3f, 0f), def, 1f, 24f, 7f, owner, BlastStyle.Small, 1.5f, Mathf.Max(0f, land.y - ground));
        BattleCamera.Shake(0.8f);
        for (int i = 0; i < 20; i++) FxLayers.Chunks(BlockMaterial.Stone).EmitChunk(new Vector3(land.x + Random.Range(-2f, 2f), ground, -2f), new Vector3(Random.Range(-6f, 6f), Random.Range(6f, 16f), -1f), Vector3.one * Random.Range(0.2f, 0.6f), 1.5f);
        yield return TitanActs.Over(0.12f, k => At(Mathf.Lerp(top - 2.5f, top, k * (2f - k))));
        yield return TitanActs.Over(0.55f, k => At(top + 0.1f * Mathf.Sin(k * 20f) * (1f - k)));
        UnityEngine.Object.Destroy(shell);
        yield return TitanActs.Over(0.32f, k => At(Mathf.Lerp(top, ground - 9f, k * k)));
        UnityEngine.Object.Destroy(go);
    }
}

// Up he goes, and down it comes.
public class MoonShot : MonoBehaviour {
    const float Radius = 5.2f;

    public static GameObject Model(Transform parent) {
        GameObject root = ModelKit.Root("Moon", parent);
        Moon(root.transform, 0.95f);
        return root;
    }

    public static Transform Moon(Transform parent, float r) {
        Transform t = EmpressKit.Pivot("Moon", parent, Vector3.zero);
        t.localScale = Vector3.one * r;
        ModelKit.MeshPart(t, MeshKit.Rock(1f, 90, 0.018f, 3), Vector3.zero, Vector3.one, Mats.Emissive(new Color(0.8f, 0.79f, 0.7f), new Color(0.3f, 0.29f, 0.24f), 0.1f));
        Material crater = Mats.Emissive(new Color(0.52f, 0.51f, 0.47f), new Color(0.12f, 0.12f, 0.1f), 0.1f), edge = Mats.Emissive(new Color(0.93f, 0.92f, 0.83f), new Color(0.36f, 0.35f, 0.3f), 0.1f);
        System.Random rng = new System.Random(4);
        for (int i = 0; i < 26; i++) {                          // evenly over the ball, never two sizes the same
            float y = 1f - 2f * (i + 0.5f) / 26f, a = i * 2.39996f, q = Mathf.Sqrt(1f - y * y), s = 0.08f + 0.2f * (float)rng.NextDouble();
            Vector3 n = new Vector3(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q);
            Quaternion turn = Quaternion.FromToRotation(Vector3.up, n);
            GameObject rim = ModelKit.MeshPart(t, WorldMeshes.Frustum(18, 1f, 0.8f, 0.2f), n * (0.985f - s * s * 0.5f), new Vector3(s * 1.16f, s * 0.6f, s * 1.16f), edge);
            GameObject pit = ModelKit.MeshPart(t, WorldMeshes.Frustum(18, 1f, 0.9f, 0.2f), n * (0.992f - s * s * 0.5f), new Vector3(s * 0.86f, s * 0.66f, s * 0.86f), crater);
            rim.transform.localRotation = pit.transform.localRotation = turn;
        }
        return t;
    }

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) { TitanActs.Run<ProfessorTitan>(owner, t => Act(t, owner, def, origin, velocity)); }

    static IEnumerator Act(ProfessorTitan t, Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) {
        float F = owner.Facing;
        Vector3 land = TitanActs.Landing(owner, origin, velocity, def.gravityScale), sea = t.Waist + Vector3.back * 5f;
        // down...
        t.left.pose = t.right.pose = new Vector3(5.4f, 2.4f, -2.6f);             // hands on the water, either side
        t.nod = 16f;
        t.legs = new Vector4(75f, 110f, 75f, 110f);
        yield return TitanActs.Over(0.45f, k => t.sunk = 0.3f * Mathf.SmoothStep(0f, 1f, k));
        // ...and up, out of the picture
        for (int i = -1; i <= 1; i++) VFX.Splash(sea + Vector3.right * i * 5f, 5f);
        ProfessorSounds.Play(ProfessorSounds.Burst, null, 1f);
        ProfessorSounds.Play(ProfessorSounds.Whoosh, null, 1f, 0.8f);
        BattleCamera.Shake(0.8f);
        const float High = 58f;
        Vector3 sky = new Vector3(t.Waist.x + F * 6f, World.WaterY + High + 15f, 0f);
        TitanActs.Look(sky + Vector3.down * 4.5f, 74f, 0.75f);
        t.left.pose = t.right.pose = null;
        t.nod = -2f;                                         // (further back, his neck comes through his jaw)
        t.legs = new Vector4(68f, 88f, -6f, 12f);              // off one leg, the other knee up
        t.Biceps(true);
        Transform moon = Moon(null, Radius);
        ModelKit.SetLayer(moon.gameObject, Layers.Effect);
        Vector3 hung = new Vector3(t.Waist.x + F * 2f, sky.y + 11.5f, 14f);
        moon.position = hung + Vector3.up * 8f;
        yield return TitanActs.Over(0.75f, k => {
            t.sunk = Mathf.Lerp(0.3f, 0f, k * 3f);
            t.lift = High * (1f - (1f - k) * (1f - k));
            Trail(t);
            moon.position = Vector3.Lerp(hung + Vector3.up * 8f, hung, k);
            moon.Rotate(0f, 30f * Time.deltaTime, 0f, Space.World);
        });
        // He has it.
        t.Biceps(false);
        ProfessorSounds.Play(ProfessorSounds.Grab, null, 1f);
        t.left.curl = t.right.curl = 0.15f;
        t.left.speed = t.right.speed = 12f;
        t.legs = new Vector4(-14f, 50f, -24f, 34f);            // bent back like a bow
        Vector3 held = moon.position;
        void Hold() {
            Vector3 left = t.transform.TransformVector(Vector3.right).normalized;             // one hand on either side of it, from his point of view
            foreach (ProfessorTitan.Limb l in new[] { t.left, t.right }) {                 // the palm on its skin, the fingers up along it
                Vector3 side = left * l.side, up = side * 0.2f + Vector3.up * 0.98f, n = side * 0.98f + Vector3.down * 0.2f;
                l.turn = MightyArm.Facing(-n, up);
                l.goal = moon.position + n * (Radius + 1.9f) - up * 2.2f;
            }
        }
        yield return TitanActs.Over(0.5f, k => {
            moon.position = Vector3.Lerp(held, hung + new Vector3(-F * 5f, 2f, 0f), Mathf.SmoothStep(0f, 1f, k));
            t.lean = -14f * k;
            t.lift = High + 1.5f * Mathf.Sin(k * Mathf.PI);
            Hold();
            Trail(t);
        });
        ProfessorSounds.Play(ProfessorSounds.Whoosh, null, 1f, 0.7f);
        BattleCamera.Shake(0.5f);
        t.lean = 22f;
        t.legs = new Vector4(48f, 18f, 30f, 10f);
        Vector3 from = moon.position, gone = from + new Vector3(F * 22f, -14f, -14f);
        yield return TitanActs.Over(0.28f, k => { moon.position = Vector3.Lerp(from, gone, k * k); if (k < 0.45f) Hold(); Trail(t); });
        t.left.goal = t.right.goal = null;
        t.left.turn = t.right.turn = null;

        // And there it comes.
        t.StartCoroutine(Fall(t, sea));
        Vector3 above = new Vector3(land.x - F * 19f, land.y + 40f, 0f);
        TitanActs.Look(land + Vector3.up * 11f, 54f, 0.35f);
        GameObject tail = VFX.Trail(moon, new Color(1f, 0.9f, 0.65f) * 1.6f, Radius * 1.5f, 0.45f);
        float spin = 0f;
        yield return TitanActs.Over(0.95f, k => {
            moon.position = Vector3.Lerp(above, land + Vector3.up * Radius * 0.35f, k * k * 0.6f + k * 0.4f);
            moon.rotation = Quaternion.Euler(0f, 0f, -F * (spin += 90f * Time.deltaTime));
            for (int i = 0; i < 3; i++) FxLayers.Ember.Emit(moon.position + Random.insideUnitSphere * Radius + Vector3.back * 2f, new Vector3(-F * 4f, 12f, 0f), Random.Range(0.2f, 0.6f), 0.7f, new Color(2.4f, 1.5f, 0.6f));
            FxLayers.Fire.Emit(moon.position + new Vector3(F * 1.6f, -Radius * 0.7f, -3f) + Random.insideUnitSphere * 2f, new Vector3(-F * 8f, 20f, 0f), 2.6f, 0.4f, new Color(1f, 0.7f, 0.35f, 0.8f));
            if (Random.value < 0.35f) BattleCamera.Shake(0.1f + 0.15f * k);
        });
        TimeFX.SlowMo(0.12f, 0.2f);
        VFX.ScreenFlash(new Color(1f, 0.97f, 0.85f, 0.85f), 0.4f);
        ProfessorSounds.Play(ProfessorSounds.Moon, null, 1f);
        BattleCamera.Shake(1f);
        TitanActs.Blow(new Vector3(land.x, Mathf.Max(land.y - 2f, TitanActs.Ground(land.x) + 0.5f), 0f), def, 1f, 47f, 10f, owner, BlastStyle.Fire, 0.5f);
        VFX.Dust(land, 6f, new Color(0.85f, 0.83f, 0.74f, 0.7f));
        for (int i = 0; i < 2; i++) FxLayers.Shock.Emit(EmpressKit.Front(land), Vector3.zero, 20f + 14f * i, 0.5f + 0.2f * i, new Color(1f, 0.96f, 0.8f, 0.9f));
        for (int i = 0; i < 34; i++) {
            Vector3 v = new Vector3(Random.Range(-1f, 1f), Random.Range(0.1f, 1.3f), Random.Range(-0.4f, 0f)) * Random.Range(7f, 17f);
            FxLayers.Chunks(BlockMaterial.Stone).EmitChunk(EmpressKit.Front(land) + Random.insideUnitSphere * 2.5f, v, Vector3.one * Random.Range(0.3f, 1.3f), Random.Range(1.2f, 2.2f));
        }
        if (land.y <= World.WaterY + 0.1f) for (int i = -1; i <= 1; i++) VFX.Splash(land + new Vector3(i * 3f, 0f, -1f), 5f);
        UnityEngine.Object.Destroy(tail);
        UnityEngine.Object.Destroy(moon.gameObject);
        while (t != null && t.lift > 0.01f) yield return null;
        yield return new WaitForSeconds(0.3f);
    }

    // The water that runs off his legs.
    static void Trail(ProfessorTitan t) {
        Vector3 foot = t.Waist + Vector3.up * (t.lift - 2.5f);
        for (int i = 0; i < 4; i++) FxLayers.Droplet.Emit(foot + new Vector3(Random.Range(-5f, 5f), Random.Range(-17f, 0f), -4f), new Vector3(Random.Range(-2f, 2f), Random.Range(-14f, -4f), 0f), Random.Range(0.3f, 0.8f), 0.9f, new Color(0.85f, 0.94f, 1f, 0.9f));
    }

    static IEnumerator Fall(ProfessorTitan t, Vector3 sea) {
        yield return new WaitForSeconds(0.9f);
        t.lean = t.nod = 0f;
        t.legs = new Vector4(24f, 40f, 4f, 10f);
        float from = t.lift;
        yield return TitanActs.Over(0.85f, k => t.lift = from * (1f - k * k));
        for (int i = -1; i <= 1; i++) VFX.Splash(sea + Vector3.right * i * 5f, 5f);
        ProfessorSounds.Play(ProfessorSounds.Burst, null, 1f);
        BattleCamera.Shake(0.6f);
        yield return TitanActs.Over(0.7f, k => t.sunk = 0.28f * Mathf.Sin(k * Mathf.PI) * (1f - 0.4f * k));
        t.sunk = 0f;
    }
}
