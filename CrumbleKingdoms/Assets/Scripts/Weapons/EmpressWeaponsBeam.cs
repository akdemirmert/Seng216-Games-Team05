using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The Beam of Light: no arc, no wind. Its head races along the aim line; everything of the enemy's that it touches is
// pushed along and bursts in light, up to def.pierce times. The beam hangs in the air behind it for a moment.
public class EmpressBeam : Projectile {
    const float HeadRadius = 0.16f, FadeTime = 0.4f, OnCommanders = 0.35f;   // up to four bursts can reach a commander
    LineRenderer core, glow;
    Vector3 from, dir;
    readonly HashSet<Component> touched = new HashSet<Component>();
    int bursts;

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) {
        EmpressSounds.Play(EmpressSounds.Beam, origin, 1f);
        VFX.MagicBurst(origin, EmpressKit.Light, 0.9f);
        VFX.LightFlash(origin, EmpressKit.Light, 8f, 10f, 0.3f);
        WeaponFactory.Spawn<EmpressBeam>("Beam of Light", owner, def, origin, velocity);
    }

    // A long shard of light with three smaller ones around it.
    public static GameObject Model(Transform parent) {
        GameObject root = ModelKit.Root("Beam of Light", parent);
        Material light = Mats.Emissive(EmpressKit.Light, EmpressKit.LightHdr * 0.8f), violet = Mats.Emissive(new Color(0.8f, 0.6f, 0.75f), new Color(1.6f, 0.7f, 1.2f));
        void Shard(Vector3 at, float l, float w, Material m) {
            ModelKit.MeshPart(root.transform, WorldMeshes.Frustum(4, w, 0f, l * 0.75f), at, Vector3.one, m, new Vector3(0f, 0f, -90f));
            ModelKit.MeshPart(root.transform, WorldMeshes.Frustum(4, w, 0f, l * 0.35f), at, Vector3.one, m, new Vector3(0f, 0f, 90f));
        }
        Shard(Vector3.zero, 1f, 0.11f, light);
        Shard(new Vector3(-0.1f, 0.2f, 0f), 0.5f, 0.05f, violet);
        Shard(new Vector3(-0.12f, -0.2f, 0f), 0.5f, 0.05f, violet);
        Shard(new Vector3(-0.35f, 0f, -0.1f), 0.4f, 0.05f, light);
        return root;
    }

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 3f;
        manualVelocity = velocity;
        dir = velocity.normalized;
        from = transform.position;
        glow = Line(0.75f, new Color(1f, 0.75f, 0.5f), 1.6f);
        core = Line(0.24f, Color.white, 4f);
        Show(1f);
    }

    LineRenderer Line(float width, Color c, float hdr) {
        GameObject go = ModelKit.Root("Beam", transform);
        LineRenderer l = go.AddComponent<LineRenderer>();
        l.sharedMaterial = FxAssets.Additive(FxAssets.Beam, hdr);
        l.useWorldSpace = true;
        l.positionCount = 2;
        l.widthMultiplier = width;
        l.startColor = l.endColor = c;
        l.numCapVertices = 4;
        l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        l.sortingOrder = FxLayers.OrderGlow;
        return l;
    }

    void Show(float k) {
        Vector3 a = EmpressKit.Front(from), b = EmpressKit.Front(transform.position);
        foreach (LineRenderer l in new[] { core, glow }) {
            l.SetPosition(0, a);
            l.SetPosition(1, b);
        }
        float pulse = 1f + 0.15f * Mathf.Sin(Time.time * 70f);
        core.widthMultiplier = 0.24f * k * pulse;
        glow.widthMultiplier = 0.75f * k * pulse;
    }

    void LateUpdate() { if (!finished) Show(1f); }

    protected override void FixedUpdate() {
        base.FixedUpdate();
        if (finished) return;
        float step = manualVelocity.magnitude * Time.fixedDeltaTime;
        Vector3 p = transform.position;
        RaycastHit[] hits = Physics.SphereCastAll(p, HeadRadius, dir, step, Layers.SolidMask, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit h in hits) {
            if (h.collider == null || IsOwnTeam(h.collider)) continue;
            Vector3 at = h.distance > 0f ? h.point : p;
            if (h.collider.gameObject.layer == Layers.Ground) { transform.position = at; Burst(at, null); End(); return; }
            Component what = (Component)h.collider.GetComponentInParent<Block>() ?? h.collider.GetComponentInParent<Commander>();
            if (what == null || !touched.Add(what)) continue;
            Burst(at, h.rigidbody);
            if (++bursts >= Mathf.RoundToInt(def.pierce)) { transform.position = at; End(); return; }
        }
        transform.position = p + dir * step;
        if (transform.position.y < World.WaterY) {
            VFX.Splash(new Vector3(transform.position.x, World.WaterY, 0f), 0.7f);
            End();
        }
    }

    void Burst(Vector3 at, Rigidbody body) {
        if (!impacted) RaiseImpact(at);
        if (body != null && !body.isKinematic) body.AddForceAtPosition(dir * def.force * Mathf.Pow(body.mass, 0.6f), at, ForceMode.Impulse);
        Explosion.Create(at, def.radius, def.damage, def.force, owner, DamageType.Magic, BlastStyle.Holy, 0.15f, true, OnCommanders);
    }

    protected override void OnLost() { End(); }

    void End() {
        if (finished) return;
        Finish(false);
        StartCoroutine(Fade());
    }

    IEnumerator Fade() {
        for (float t = 0f; t < FadeTime; t += Time.deltaTime) { Show(1f - t / FadeTime); yield return null; }
        Destroy(gameObject);
    }
}

// The Blood Price: she opens her palm with a dagger and loses 10-15 health. Nothing else happens. If it kills her, she
// died by her own hand (Commander.killedByOwnHand) and does not rise.
public class EmpressBlood : Projectile {
    const int Least = 10, Most = 15;
    GameObject blade;

    public override bool CanActivate => false;

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) {
        WeaponFactory.Spawn<EmpressBlood>("Blood Price", owner, def, owner.CommanderAlive ? owner.commander.AimPoint : origin, Vector3.zero);
    }

    // A slim dagger, its edge wet.
    public static GameObject Model(Transform parent) {
        GameObject root = ModelKit.Root("Dagger", parent);
        Material steel = Mats.Lit(new Color(0.82f, 0.84f, 0.9f), 0.85f, 0.8f), dark = Mats.Lit(new Color(0.12f, 0.06f, 0.08f), 0.5f);
        ModelKit.MeshPart(root.transform, WorldMeshes.Frustum(4, 0.075f, 0f, 0.62f), new Vector3(0.02f, 0f, 0f), new Vector3(1f, 1f, 0.35f), steel, new Vector3(0f, 0f, -90f));
        ModelKit.MeshPart(root.transform, WorldMeshes.Frustum(4, 0.05f, 0f, 0.4f), new Vector3(0.245f, -0.012f, -0.012f), new Vector3(1f, 1f, 0.35f), EmpressKit.BloodMat, new Vector3(0f, 0f, -90f));
        ModelKit.Part(root.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.05f, 0.3f, 0.07f), dark);
        ModelKit.MeshPart(root.transform, WorldMeshes.Frustum(6, 0.034f, 0.03f, 0.24f), Vector3.zero, Vector3.one, dark, new Vector3(0f, 0f, 90f));
        ModelKit.MeshPart(root.transform, WorldMeshes.Ball(0.05f), new Vector3(-0.27f, 0f, 0f), Vector3.one, EmpressKit.BloodMat);
        for (int k = 0; k < 3; k++) ModelKit.MeshPart(root.transform, WorldMeshes.Ball(0.04f - 0.008f * k), new Vector3(0.5f - 0.13f * k, -0.14f - 0.07f * (k % 2), 0f), new Vector3(0.8f, 1.3f, 0.8f), EmpressKit.BloodMat);
        return root;
    }

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 4f;
        StartCoroutine(Cut());
    }

    IEnumerator Cut() {
        Commander c = owner.commander;
        Vector3 side = new Vector3(owner.Facing * 0.55f, 0.25f, -1.1f);
        blade = Model(transform);
        blade.transform.localScale = Vector3.one * 0.9f;
        for (float t = 0f; t < 0.3f; t += Time.deltaTime) {
            float k = t / 0.3f;
            blade.transform.localPosition = side + Vector3.up * (0.9f - 0.9f * k * k);
            blade.transform.localRotation = Quaternion.Euler(0f, 0f, owner.Facing > 0 ? -70f + 30f * k : -110f - 30f * k);
            yield return null;
        }
        EmpressSounds.Play(EmpressSounds.Cut, transform.position, 1f);
        yield return new WaitForSeconds(0.12f);
        Vector3 p = c != null ? c.AimPoint : transform.position;
        SlashFx.Spawn(p, 1.5f, 0.3f, EmpressKit.BloodHdr, 3, 0f, 0.5f);
        VFX.Burst(EmpressKit.Front(p), 46, 6.5f, 0.15f, 0.9f, new Color(0.55f, 0.01f, 0.03f), 2.2f, false, TexKit.SoftCircle);
        BattleCamera.Shake(0.15f);
        if (c != null && c.IsAlive) c.ApplyDamage(new DamageInfo(Random.Range(Least, Most + 1), DamageType.Pierce, p, owner));
        Destroy(blade);
        yield return new WaitForSeconds(0.5f);
        Finish(true);
    }

    protected override void OnLost() { Finish(true); }
}
