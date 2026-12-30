using UnityEngine;

// A pentagram that draws itself, turns, flies and fades. All timing in game time.
public class PentagramFx : MonoBehaviour {
    static readonly int DrawId = Shader.PropertyToID("_Draw"), AlphaId = Shader.PropertyToID("_Alpha");
    public float from = 1f, to = 1f, life = 1f, spin, drawTime = 0.25f, delay;
    public Vector3 velocity;
    Material mat;
    float t;

    public static PentagramFx Spawn(Vector3 pos, float from, float to, float life, float spin, Color hdr, Vector3 velocity = default,
                                    float delay = 0f, float drawTime = 0.25f, Vector3 tilt = default, float broken = 0f) {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(go.GetComponent<Collider>());
        go.name = "Pentagram";
        go.layer = Layers.Effect;
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(tilt);
        PentagramFx p = go.AddComponent<PentagramFx>();
        p.from = from; p.to = to; p.life = life; p.spin = spin; p.velocity = velocity; p.delay = delay; p.drawTime = drawTime;
        p.mat = EmpressKit.NewMat("Pentagram");
        p.mat.SetColor("_Color", hdr);
        p.mat.SetFloat("_Seed", Random.Range(0f, 50f));
        p.mat.SetFloat("_Broken", broken);
        MeshRenderer r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = p.mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        p.Apply();
        return p;
    }

    void Update() {
        t += Time.deltaTime;
        if (t >= delay + life) { Destroy(gameObject); return; }
        Apply();
    }

    void Apply() {
        float a = Mathf.Max(0f, t - delay), k = Mathf.Clamp01(a / life), ease = 1f - (1f - k) * (1f - k) * (1f - k);
        transform.localScale = Vector3.one * 2f * Mathf.Lerp(from, to, ease);
        transform.position += velocity * (t > delay ? Time.deltaTime * (1f - 0.6f * k) : 0f);
        transform.Rotate(0f, 0f, spin * Time.deltaTime * (1f - 0.5f * k), Space.Self);
        mat.SetFloat(DrawId, t < delay ? 0f : Mathf.Clamp01(a / Mathf.Max(0.01f, drawTime)));
        mat.SetFloat(AlphaId, t < delay ? 0f : Mathf.Clamp01((1f - k) * 2.2f));
    }

    void OnDestroy() { if (mat != null) Destroy(mat); }
}

// A shock wave in pieces: a broken ring of blades racing outwards.
public class SlashFx : MonoBehaviour {
    static readonly int AlphaId = Shader.PropertyToID("_Alpha"), ThickId = Shader.PropertyToID("_Thick");
    float radius, life, t, spin, start;
    Material mat;

    public static void Spawn(Vector3 pos, float radius, float life, Color hdr, int pieces = 9, float spin = 20f, float start = 0.15f, Vector3 tilt = default) {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(go.GetComponent<Collider>());
        go.name = "Slash wave";
        go.layer = Layers.Effect;
        go.transform.position = EmpressKit.Front(pos);
        go.transform.rotation = Quaternion.Euler(tilt) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        SlashFx s = go.AddComponent<SlashFx>();
        s.radius = radius; s.life = life; s.spin = spin; s.start = start;
        s.mat = EmpressKit.NewMat("Slash");
        s.mat.SetColor("_Color", hdr);
        s.mat.SetFloat("_Seed", Random.Range(0, 60));
        s.mat.SetFloat("_Count", pieces);
        MeshRenderer r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = s.mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        s.Apply();
    }

    void Update() {
        t += Time.deltaTime;
        if (t >= life) { Destroy(gameObject); return; }
        Apply();
    }

    void Apply() {
        float k = Mathf.Clamp01(t / life), ease = 1f - Mathf.Pow(1f - k, 2.6f);
        transform.localScale = Vector3.one * 2f * radius * Mathf.Lerp(start, 1f, ease);
        transform.Rotate(0f, 0f, spin * Time.deltaTime);
        mat.SetFloat(AlphaId, Mathf.Clamp01((1f - k) * 1.8f));
        mat.SetFloat(ThickId, Mathf.Lerp(0.075f, 0.022f, k));
    }

    void OnDestroy() { if (mat != null) Destroy(mat); }
}

// Flakes of black fire: smoke torn off her and red sparks.
public static class FlameFx {
    public static void Burst(Vector3 pos, int count, float speed, float size = 0.3f) {
        Vector3 p = EmpressKit.Front(pos);
        for (int i = 0; i < count; i++) {
            Vector2 d = Random.insideUnitCircle.normalized * Random.Range(0.3f, 1f) * speed;
            FxLayers.Ember.Emit(p + (Vector3)Random.insideUnitCircle * 0.5f, new Vector3(d.x, d.y * 0.8f + 1f, 0f), size * Random.Range(0.3f, 0.8f), Random.Range(0.6f, 1.5f), new Color(1f, 0.07f, 0.1f));
            if (i % 3 == 0) FxLayers.Smoke.Emit(p + (Vector3)Random.insideUnitCircle * 0.6f, new Vector3(d.x, d.y + 1f, 0f) * 0.3f, size * Random.Range(2.5f, 5f), Random.Range(0.5f, 1.1f), new Color(0.015f, 0.005f, 0.008f, 0.8f), Random.Range(-60f, 60f));
        }
    }
}

// "Shing": a straight cut through the picture. It flashes from one end to the other, hangs there a moment and closes.
public class CutFx : MonoBehaviour {
    static readonly int GrowId = Shader.PropertyToID("_Grow"), ThinId = Shader.PropertyToID("_Thin");
    float life, t;
    Material mat;

    // at: a point on the cut; angle in degrees; length and width in metres.
    public static void Spawn(Vector3 at, float angle, float length, float width, float life = 0.32f, float volume = 0.7f, float pitch = 1f) {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(go.GetComponent<Collider>());
        go.name = "Cut";
        go.layer = Layers.Effect;
        go.transform.position = at.x > 2000f ? at : new Vector3(at.x, at.y, Mathf.Min(at.z, -2.6f));
        go.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        go.transform.localScale = new Vector3(length, width, 1f);
        CutFx c = go.AddComponent<CutFx>();
        c.life = life;
        c.mat = EmpressKit.NewMat("Cut");
        c.mat.SetFloat("_Seed", Random.Range(0f, 90f));
        MeshRenderer r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = c.mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        c.Apply();
        if (volume > 0f) EmpressSounds.Play(EmpressSounds.Shing, at, volume, pitch * Random.Range(0.94f, 1.07f));
    }

    void Update() {
        if (TimeFX.Paused) return;
        t += Time.unscaledDeltaTime;
        if (t >= life) { Destroy(gameObject); return; }
        Apply();
    }

    void Apply() {
        mat.SetFloat(GrowId, Mathf.Clamp01(t / 0.045f) * 1.1f);
        float k = Mathf.Clamp01((t - life * 0.35f) / (life * 0.65f));
        mat.SetFloat(ThinId, (1f - k) * (1f - k));
    }

    void OnDestroy() { if (mat != null) Destroy(mat); }
}

// Something turned to shadow: a black copy of it stands there for a blink, splits and is sucked into a point.
public class ShadowPop : MonoBehaviour {
    const float Life = 0.42f;
    Vector3 size;
    float t, turn;

    public static void Of(Block b) {
        Spawn(b.transform.position, b.transform.rotation, MeshKit.Box(b.size), b.size);
        b.Vanish();
    }

    public static void Spawn(Vector3 pos, Quaternion rot, Mesh mesh, Vector3 size) {
        GameObject go = ModelKit.Root("Shadow");
        go.layer = Layers.Effect;
        go.transform.SetPositionAndRotation(pos, rot);
        ModelKit.Shadows(ModelKit.MeshPart(go.transform, mesh, Vector3.zero, Vector3.one * 1.02f, EmpressKit.ShadowMat), false, false);
        ShadowPop s = go.AddComponent<ShadowPop>();
        s.size = size;
        s.turn = Random.Range(-160f, 160f);
        float r = Mathf.Max(size.x, size.y);
        SlashFx.Spawn(pos, r * 1.15f, 0.26f, EmpressKit.BloodHdr, 5, 90f, 0.4f);
        VFX.Dust(pos, r * 0.5f, new Color(0.02f, 0.01f, 0.015f, 0.8f));
        FlameFx.Burst(pos, 5, 3.5f, 0.24f);
        CutFx.Spawn(pos, Random.Range(-75f, 75f), r * 4.5f, 0.55f, 0.3f, 0.45f, Random.Range(0.9f, 1.25f));
        EmpressSounds.Play(EmpressSounds.Pop, pos, 0.9f, Random.Range(0.8f, 1.15f));
    }

    void Update() {
        t += Time.deltaTime;
        float k = t / Life;
        if (k >= 1f) { Destroy(gameObject); return; }
        float s = k < 0.3f ? 1f + 0.08f * Mathf.Sin(k * 90f) : Mathf.Pow(1f - (k - 0.3f) / 0.7f, 2.2f);
        transform.localScale = new Vector3(s, s * (1f + 0.8f * k), s);
        transform.Rotate(0f, 0f, turn * Time.deltaTime * k);
        for (int i = 0; i < 2; i++)
            FxLayers.Ember.Emit(EmpressKit.Front(transform.position) + new Vector3((Random.value - 0.5f) * size.x, (Random.value - 0.5f) * size.y, 0f) * s,
                                new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0.6f, 2.4f), 0f), Random.Range(0.06f, 0.16f), Random.Range(0.4f, 0.9f), new Color(1f, 0.08f, 0.1f));
    }
}

// Shadows gathering: black wisps that fly in from around and end in a point.
public class ShadowWisp : MonoBehaviour {
    Transform to;
    Vector3 from, bend;
    float t, life;

    public static void Gather(Transform to, int count, float radius, float life) {
        for (int i = 0; i < count; i++) {
            GameObject go = ModelKit.Root("Wisp");
            go.layer = Layers.Effect;
            Vector2 d = Random.insideUnitCircle.normalized * Random.Range(0.55f, 1f) * radius;
            go.transform.position = EmpressKit.Front(to.position + (Vector3)d) + Vector3.back * Random.Range(0f, 0.8f);
            ModelKit.Shadows(ModelKit.MeshPart(go.transform, WorldMeshes.Ball(0.16f), Vector3.zero, new Vector3(1.9f, 0.7f, 0.7f), EmpressKit.ShadowMat), false, false);
            VFX.Trail(go.transform, new Color(0.9f, 0.03f, 0.07f), 0.16f, 0.22f);
            ShadowWisp w = go.AddComponent<ShadowWisp>();
            w.to = to;
            w.from = go.transform.position;
            w.bend = new Vector3(-d.y, d.x, 0f) * Random.Range(0.3f, 0.8f);
            w.life = life * Random.Range(0.6f, 1f);
        }
    }

    void Update() {
        t += Time.deltaTime;
        float k = t / life;
        if (k >= 1f || to == null) { Destroy(gameObject, 0.3f); enabled = false; return; }
        Vector3 goal = EmpressKit.Front(to.position), at = Vector3.Lerp(from, goal, k * k) + bend * Mathf.Sin(k * Mathf.PI) * (1f - k);
        Vector3 v = at - transform.position;
        if (v.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg);
        transform.position = at;
        transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.35f, k);
    }
}
