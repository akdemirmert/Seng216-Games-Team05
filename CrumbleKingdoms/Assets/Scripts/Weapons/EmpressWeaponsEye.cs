using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The Watching Eye, cast on herself: an eyeball on small bat wings flies up beside her and stays for two enemy turns.
// Each enemy turn it throws a coin: heads, and everything that enemy has in the air is burned down on its way in.
public class EmpressEyeCast : Projectile {
    const float Time1 = 0.95f;
    EmpressEyeModel eye;
    Vector3 from;
    float t;

    public override bool CanActivate => false;

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) {
        EmpressSounds.Play(EmpressSounds.EyeOpen, origin, 1f);
        EmpressEye old = EmpressEye.Of(owner);
        if (old != null) old.Cancel();
        WeaponFactory.Spawn<EmpressEyeCast>("Watching Eye", owner, def, origin, Vector3.zero);
    }

    public static GameObject Model(Transform parent) {
        GameObject root = ModelKit.Root("Watching Eye", parent);
        EmpressEyeModel m = EmpressEyeModel.Create(root.transform, false);
        m.transform.localRotation = Quaternion.Euler(0f, 25f, -30f);
        return root;
    }

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 5f;
        from = transform.position;
        eye = EmpressEyeModel.Create(transform, true);
        VFX.MagicBurst(from, EmpressKit.Blood, 0.8f);
    }

    void Update() {
        if (finished) return;
        if (!owner.CommanderAlive) { Finish(true); return; }
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / Time1), s = k * k * (3f - 2f * k);
        transform.position = Vector3.Lerp(from, EmpressEye.Perch(owner), s) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.2f;
        eye.transform.localScale = Vector3.one * Mathf.Lerp(0.2f, 1.35f, Mathf.Sqrt(k));
        if (k < 1f) return;
        EmpressEye.Create(owner, eye);
        eye = null;
        Finish(true);
    }

    protected override void OnLost() { Finish(true); }
}

// The eyeball itself: it blinks, flaps, trails nerves and looks at `lookAt`.
public class EmpressEyeModel : MonoBehaviour {
    public Vector3 lookAt;
    public bool hasTarget;
    Transform ball, lidTop, lidLow, wingL, wingR;
    readonly List<Transform> nerves = new List<Transform>();
    float seed, nextBlink, blink;
    bool live;

    public static EmpressEyeModel Create(Transform parent, bool live) {
        EmpressEyeModel m = ModelKit.Root("Eye", parent).AddComponent<EmpressEyeModel>();
        m.live = live;
        m.Build();
        return m;
    }

    void Build() {
        Material flesh = Mats.Lit(new Color(0.42f, 0.05f, 0.08f), 0.6f), dark = Mats.Lit(new Color(0.13f, 0.03f, 0.05f), 0.4f);
        ball = EmpressKit.EyeBall(transform, Vector3.zero, 0.34f);
        lidTop = EmpressKit.Pivot("Lid", transform, Vector3.zero);
        ModelKit.MeshPart(lidTop, WorldMeshes.Dome(14, 4, 0.37f), Vector3.zero, Vector3.one, flesh, new Vector3(18f, 0f, 0f));
        lidLow = EmpressKit.Pivot("Lid", transform, Vector3.zero);
        ModelKit.MeshPart(lidLow, WorldMeshes.Dome(14, 4, 0.37f), Vector3.zero, Vector3.one, flesh, new Vector3(-28f, 0f, 180f));
        for (int s = -1; s <= 1; s += 2) {          // bat wings: three fingers and the skin between them
            Transform w = EmpressKit.Pivot("Wing", transform, new Vector3(s * 0.3f, 0.12f, 0.1f));
            Vector3[] tips = { new Vector3(0.75f, 0.42f, 0f), new Vector3(0.82f, 0.02f, 0f), new Vector3(0.55f, -0.32f, 0f) };
            List<Vector3> v = new List<Vector3> { Vector3.zero };
            foreach (Vector3 tip in tips) { Vector3 q = new Vector3(tip.x * s, tip.y, tip.z); v.Add(q); EmpressKit.Rod(w, Vector3.zero, q, 0.028f, 0.008f, dark); }
            List<int> tri = new List<int> { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 };
            ModelKit.MeshPart(w, MeshKit.FlatShaded(v, tri, "Eye wing"), Vector3.zero, Vector3.one, flesh);
            if (s < 0) wingL = w; else wingR = w;
        }
        for (int k = 0; k < 5; k++) {               // nerves hanging out of the back
            Transform p = EmpressKit.Pivot("Nerve", transform, new Vector3((k - 2) * 0.07f, -0.22f, 0.2f), new Vector3(0f, 0f, 180f + (k - 2) * 12f));
            nerves.Add(p);
            Transform q = p;
            for (int i = 0; i < 3; i++) {
                ModelKit.MeshPart(q, WorldMeshes.Frustum(5, 0.026f - 0.007f * i, 0.019f - 0.007f * i, 0.17f), Vector3.zero, Vector3.one, EmpressKit.BloodMat);
                q = EmpressKit.Pivot("Nerve", q, Vector3.up * 0.16f, new Vector3(0f, 0f, (k % 2 == 0 ? 1f : -1f) * 10f));
                nerves.Add(q);
            }
        }
        ModelKit.Shadows(gameObject, live, live);
        seed = Random.value * 10f;
        Lids(0f);
    }

    void Lids(float shut) {
        lidTop.localRotation = Quaternion.Euler(Mathf.Lerp(26f, -42f, shut), 0f, 0f);
        lidLow.localRotation = Quaternion.Euler(Mathf.Lerp(-20f, 26f, shut), 0f, 0f);
    }

    public void Squint() { blink = 1f; }

    void Update() {
        if (!live) return;
        float t = Time.time + seed;
        wingL.localRotation = Quaternion.Euler(0f, 0f, -24f * Mathf.Sin(t * 13f));
        wingR.localRotation = Quaternion.Euler(0f, 0f, 24f * Mathf.Sin(t * 13f));
        for (int i = 0; i < nerves.Count; i++)
            if (i % 4 != 0) nerves[i].localRotation = Quaternion.Euler(0f, 0f, 14f * Mathf.Sin(t * 3f - i * 0.8f));
        if (Time.time > nextBlink) { blink = 1f; nextBlink = Time.time + Random.Range(1.2f, 3.6f); }
        blink = Mathf.MoveTowards(blink, 0f, Time.deltaTime * 6f);
        Lids(Mathf.Sin(blink * Mathf.PI));
        Vector3 d = hasTarget ? lookAt - transform.position : new Vector3(Mathf.Sin(t * 0.9f) * 2f, Mathf.Sin(t * 1.3f), -3f);
        d.z = Mathf.Min(d.z, -0.35f * new Vector2(d.x, d.y).magnitude - 0.5f);      // the iris always shows
        ball.rotation = Quaternion.Slerp(ball.rotation, Quaternion.LookRotation(-d.normalized), 1f - Mathf.Exp(-14f * Time.deltaTime));
    }
}

public class EmpressEye : TurnEffect {
    const int Turns = 2;
    const float Chance = 0.5f, Reach = 15f;
    EmpressEyeModel model;
    int ownerTurns, judgedTurn = -1;
    bool deny, told, leaving;

    public override int RewindState { get => ownerTurns; set => ownerTurns = value; }
    public override string StatusText => "Eye " + Mathf.Max(1, Turns - ownerTurns);
    public override Color StatusColor => WeaponDefs.Hex("D94B6A");

    public static EmpressEye Of(Fortress f) {
        foreach (TurnEffect e in All) if (e is EmpressEye eye && eye.owner == f && !eye.leaving) return eye;
        return null;
    }

    public static Vector3 Perch(Fortress f) {
        Vector3 p = f.commander.transform.position;
        return new Vector3(p.x + f.Facing * 2.4f, Mathf.Max(p.y, f.TopPoint.y) + 2.6f, -0.9f);
    }

    public static EmpressEye Create(Fortress owner, EmpressEyeModel model) {
        EmpressEye e = new GameObject("Watching Eye").AddComponent<EmpressEye>();
        e.Init(owner, owner);
        e.transform.position = Perch(owner);
        e.model = model;
        model.transform.SetParent(e.transform, true);
        return e;
    }

    void Update() {
        if (leaving) return;
        if (!owner.CommanderAlive) { StartCoroutine(Leave()); return; }
        transform.position = Vector3.Lerp(transform.position, Perch(owner) + new Vector3(Mathf.Sin(Time.time * 0.8f) * 0.5f, Mathf.Sin(Time.time * 1.9f) * 0.25f, 0f), 1f - Mathf.Exp(-3f * Time.deltaTime));
        model.hasTarget = false;
        BattleManager bm = BattleManager.I;
        if (bm == null) return;
        if (bm.Current != null && bm.Current.team != owner.team && bm.Current.CommanderAlive) { model.hasTarget = true; model.lookAt = bm.Current.commander.AimPoint; }
        foreach (Projectile p in Projectile.Active.ToArray()) {
            if (p == null || p.finished || p.owner == null || p.owner.team == owner.team || p.def == null || p.def.selfCast) continue;
            model.hasTarget = true;
            model.lookAt = p.transform.position;
            if (judgedTurn != bm.Turn) { judgedTurn = bm.Turn; deny = Random.value < Chance; told = false; }
            float near = Mathf.Abs(p.transform.position.x - owner.commander.transform.position.x);
            if (near > Reach) continue;
            if (deny) Burn(p);
            else if (!told) {
                told = true;
                model.Squint();
                VFX.FloatingText(transform.position + Vector3.up * 0.9f, "MISSED", new Color(0.75f, 0.7f, 0.72f), 0.9f);
            }
        }
    }

    void Burn(Projectile p) {
        Vector3 at = p.transform.position;
        EmpressSounds.Play(EmpressSounds.Zap, at, 1f);
        VFX.Bolt(transform.position + Vector3.back * 0.4f, at, EmpressKit.BloodHdr, 0.28f, 0.3f);
        SlashFx.Spawn(at, 2f, 0.4f, EmpressKit.BloodHdr, 5);
        VFX.MagicBurst(at, new Color(1f, 0.15f, 0.2f), 1.2f);
        VFX.Dust(at, 0.8f, new Color(0.08f, 0.03f, 0.04f, 0.8f));
        VFX.FloatingText(at + Vector3.up, "DENIED", new Color(1f, 0.25f, 0.3f), 1.3f);
        BattleCamera.Shake(0.25f);
        p.Finish(true);
    }

    public override IEnumerator OnTurnStart(Fortress shooter) {
        if (shooter == owner && ++ownerTurns >= Turns && !leaving) yield return Leave();
    }

    IEnumerator Leave() {
        leaving = true;
        EmpressSounds.Play(EmpressSounds.EyeOpen, transform.position, 0.5f, 1.4f);
        for (float t = 0f; t < 0.35f; t += Time.deltaTime) {
            transform.localScale = Vector3.one * (1f - t / 0.35f);
            transform.position += Vector3.up * Time.deltaTime * 3f;
            yield return null;
        }
        VFX.MagicBurst(transform.position, EmpressKit.Blood, 0.6f);
        Destroy(gameObject);
    }
}
