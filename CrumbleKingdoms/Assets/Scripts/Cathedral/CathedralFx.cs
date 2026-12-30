using System.Collections.Generic;
using UnityEngine;
using K = CathedralKit.Kind;

// The loud part of the concert: blasts, staves of light racing out in rings or whipping across the picture, thunder, burning notes, meteors, whirls
// of fire. All positions are in the cathedral's own space.
public static class CathedralFx {
    public static readonly Color Cold = new Color(0.42f, 0.66f, 1.7f), Gold = new Color(1.7f, 0.8f, 0.2f), White = new Color(1.3f, 1.2f, 1.05f);

    static Vector3 W(Vector3 local) { return CathedralKit.Origin + local; }

    // A stave bent into a ring, racing outwards with its notes; the big ones come in pairs.
    public static void Rings(Vector3 at, float radius, int n, Color c, float life = 0.7f, Vector3 tilt = default) {
        StaffFx.Ring(W(at), radius, life * 1.5f, c, tilt);
        if (n > 2) Runner.DelayRealtime(0.12f, () => StaffFx.Ring(W(at), radius * 0.72f, life * 1.5f, c, tilt));
    }

    // A ribbon of music whips across the picture, in the plane through `at`. `width` is the height of the stave in metres.
    public static void Ribbon(Vector3 at, float length, float width, Color c, float volume = 0f, float life = 0.75f) { StaffFx.Ribbon(W(at), Random.Range(-26f, 26f), length, width, life, c, volume); }

    public static void Embers(Vector3 at, int n, Vector3 spread, float speed, float size = 0.24f) {
        for (int i = 0; i < n; i++)
            FxLayers.Ember.Emit(W(at + Vector3.Scale(Random.insideUnitSphere, spread)), new Vector3(Random.Range(-1f, 1f) * speed, Random.Range(0.1f, 1f) * speed, Random.Range(-1f, 0.2f) * speed), size * Random.Range(0.4f, 1.2f), Random.Range(0.8f, 2.2f), new Color(1f, Random.Range(0.28f, 0.55f), 0.1f));
    }

    public static void Smoke(Vector3 at, int n, float spread, float size, Color c) {
        for (int i = 0; i < n; i++) FxLayers.Dust.Emit(W(at + Random.insideUnitSphere * spread), Random.insideUnitSphere * spread * 0.8f + Vector3.up * spread * 0.4f, size * Random.Range(0.6f, 1.3f), Random.Range(0.9f, 2f), c);
    }

    // Fire, light, stones and sound from one point.
    public static void Blast(Vector3 at, float size, float volume = 0.7f) {
        Vector3 p = W(at);
        FxLayers.Flash.Emit(p, Vector3.zero, size * 5f, 0.22f, new Color(1f, 0.82f, 0.55f));
        for (int i = 0; i < 12; i++) FxLayers.Fire.Emit(p + Random.insideUnitSphere * size * 0.5f, Random.insideUnitSphere * size * 3.2f + Vector3.up * size, size * Random.Range(0.9f, 2f), Random.Range(0.5f, 1.1f), Color.white);
        for (int i = 0; i < 10; i++) FxLayers.Spark.Emit(p, Random.insideUnitSphere.normalized * size * Random.Range(6f, 14f), 0.12f * size, 0.7f, new Color(1f, 0.75f, 0.35f));
        Embers(at, 12, Vector3.one * size * 0.6f, size * 4f, 0.2f * Mathf.Sqrt(size));
        CathedralHall.Burst(p, Mathf.RoundToInt(4 + size * 2f), 4f + size * 2f);
        if (volume > 0f) SFX.Play(size > 2f ? SoundId.ExplosionBig : SoundId.ExplosionSmall, null, volume, 0.8f);
    }

    public static void Thunder(Vector3 from, Vector3 to, float width, float volume) {
        for (int i = 0; i < 3; i++) VFX.Bolt(W(from + Random.insideUnitSphere * 2f * i), W(to), i == 0 ? new Color(2.6f, 2.8f, 4f) : new Color(0.9f, 1.2f, 3f), width * (i == 0 ? 1f : 0.5f), 0.3f + 0.1f * i);
        if (volume > 0f) { SFX.Play(SoundId.LightningCrack, null, volume); SFX.Play(SoundId.Thunder, null, volume, 0.8f); }
    }

    // His music let loose: a swarm of burning notes and pages thrown out of `at` along `dir`.
    public static void Swarm(Transform parent, Vector3 at, Vector3 dir, int n, float speed) {
        for (int i = 0; i < n; i++) {
            Vector3 v = (dir + Random.insideUnitSphere * 0.75f) * speed * Random.Range(0.45f, 1.1f);
            Flying.Throw(parent, at + Random.insideUnitSphere * 1.5f, v, i % 3 == 0 ? Flying.What.Page : Flying.What.Note, Random.Range(0.7f, 1.6f));
        }
    }
}

// One stave of light (Staff.shader): a ring or a ribbon.
public class StaffFx : MonoBehaviour {
    float t, life, radius;
    bool ring;
    Material mat;

    static StaffFx Make(Vector3 at, Quaternion turn, float life, Color c, bool ring) {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(go.GetComponent<Collider>());
        go.name = ring ? "Stave ring" : "Stave ribbon";
        go.layer = Layers.Effect;
        go.transform.SetPositionAndRotation(at, turn);
        StaffFx s = go.AddComponent<StaffFx>();
        s.life = life; s.ring = ring;
        s.mat = MusicianKit.NewMat("Staff");
        s.mat.SetFloat("_Kind", ring ? 0f : 1f);
        s.mat.SetColor("_Color", c);
        s.mat.SetFloat("_Seed", Random.Range(0f, 80f));
        go.GetComponent<MeshRenderer>().sharedMaterial = s.mat;
        CathedralKit.Plain(go);
        return s;
    }

    public static void Ring(Vector3 at, float radius, float life, Color c, Vector3 tilt = default) {
        StaffFx s = Make(at, Quaternion.Euler(tilt) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)), life, c, true);
        s.radius = radius;
        s.Apply();
    }

    public static void Ribbon(Vector3 at, float angle, float length, float width, float life, Color c, float volume) {
        StaffFx s = Make(at, Quaternion.Euler(0f, 0f, angle + (Random.value < 0.5f ? 180f : 0f)), life, c, false);
        s.transform.localScale = new Vector3(length, width * 2.75f, 1f);              // the quad is wider than the stave: it swings
        s.mat.SetFloat("_Aspect", length / (width * 2.75f));
        s.Apply();
        if (volume > 0f) MusicianSounds.Play(MusicianSounds.Strum, null, volume, Random.Range(0.94f, 1.12f));
    }

    void Update() {
        if (TimeFX.Paused) return;
        t += Time.unscaledDeltaTime;
        if (t >= life) { Destroy(gameObject); return; }
        Apply();
    }

    void Apply() {
        float k = Mathf.Clamp01(t / life);
        mat.SetFloat("_Shake", Mathf.Exp(-k * 3.2f) * 1.6f);
        if (ring) {
            transform.localScale = Vector3.one * 2f * radius * Mathf.Lerp(0.12f, 1.15f, 1f - Mathf.Pow(1f - k, 2.4f));
            transform.Rotate(0f, 0f, 26f * Time.unscaledDeltaTime, Space.Self);
            mat.SetFloat("_Alpha", Mathf.Clamp01((1f - k) * 1.6f) * Mathf.Clamp01(k * 14f));
        } else {
            mat.SetFloat("_Run", Mathf.Lerp(0f, 2.1f, 1f - Mathf.Pow(1f - k, 1.7f)));
            mat.SetFloat("_Alpha", Mathf.Clamp01((1f - k) * 2.5f));
        }
    }

    void OnDestroy() { if (mat != null) Destroy(mat); }
}

// A thing flying through the picture: a plank of the door, a note, a page, a burning rock.
public class Flying : MonoBehaviour {
    public enum What { Note, Page, Plank, Meteor }
    static readonly Material[] paper = new Material[3];
    What what;
    Vector3 v, spin;
    float life, size, floor = float.MinValue;
    Material fire;

    public static Flying Throw(Transform parent, Vector3 at, Vector3 velocity, What what, float size, float floor = float.MinValue) {
        Flying f = EmpressKit.Pivot(what.ToString(), parent, at).gameObject.AddComponent<Flying>();
        f.what = what; f.v = velocity; f.size = size; f.floor = floor;
        f.spin = Random.insideUnitSphere * (what == What.Plank ? 620f : 260f);
        f.life = what == What.Meteor ? 4f : Random.Range(1.6f, 2.8f);
        f.Build();
        return f;
    }

    void Build() {
        Transform t = transform;
        switch (what) {
            case What.Note: MusicianKit.NoteModel(t, 1.1f * size, MusicianKit.Ink, Random.value < 0.5f); VFX.Trail(t, new Color(2.2f, 0.9f, 0.25f), 0.3f * size, 0.22f); break;
            case What.Page:
                int i = Random.Range(0, 3);
                if (paper[i] == null) { paper[i] = MusicianKit.NewMat("Paper"); paper[i].SetFloat("_Seed", 40f + 5f * i); paper[i].SetFloat("_Burn", 0.12f + 0.12f * i); paper[i].SetFloat("_Glow", 0.35f); }
                ModelKit.MeshPart(t, MusicianKit.PageMesh, Vector3.zero, new Vector3(0.75f, 1f, 1f) * size, paper[i]);
                break;
            case What.Plank:
                ModelKit.Part(t, PrimitiveType.Cube, Vector3.zero, new Vector3(0.46f, Random.Range(1.4f, 4.4f), 0.2f) * size, CathedralKit.Stone(K.Wood, CathedralKit.Oak, true));
                if (Random.value < 0.6f) fire = CathedralKit.Flame(t, Vector3.zero, 1.5f * size, 2.4f * size, 0.9f, 1f, 0.3f);
                break;
            default:
                ModelKit.MeshPart(t, MeshKit.Rock(0.8f * size, Random.Range(0, 5), 0.3f, 1), Vector3.zero, Vector3.one, CathedralKit.Stone(K.Plain, new Color(0.08f, 0.03f, 0.02f), true, 0.1f, 3f, new Color(0.9f, 0.2f, 0.03f)));
                fire = CathedralKit.Flame(t, Vector3.zero, 2.8f * size, 7.5f * size, 1f, 1f, 0.8f);
                Transform tail = t.GetChild(t.childCount - 1);
                tail.localPosition = Vector3.zero;
                break;
        }
        CathedralKit.Plain(gameObject);
        if (what == What.Meteor) { transform.rotation = Quaternion.FromToRotation(Vector3.down, v.normalized); transform.GetChild(1).localPosition = Vector3.up * 3.2f * size; spin = Vector3.zero; }
    }

    void Update() {
        float dt = TimeFX.Paused ? 0f : Time.unscaledDeltaTime;
        life -= dt;
        if (what == What.Plank) v += Vector3.down * 13f * dt;
        else if (what != What.Meteor) v = Vector3.Lerp(v, v * 0.6f + new Vector3(Mathf.Sin(Time.unscaledTime * 5f + size * 9f), 2f, 0f), dt * 1.2f);
        transform.localPosition += v * dt;
        transform.Rotate(spin * dt, Space.Self);
        if (what == What.Meteor && Random.value < dt * 40f) FxLayers.Ember.Emit(transform.position + Random.insideUnitSphere * size, -v * 0.12f + Random.insideUnitSphere * 2f, Random.Range(0.1f, 0.32f) * size, 0.9f, new Color(1f, 0.42f, 0.1f));
        bool down = transform.localPosition.y < floor;
        if (down && what == What.Meteor) { CathedralFx.Blast(transform.localPosition + transform.parent.localPosition, 1.5f * size, 0.22f); life = 0f; }
        if (life <= 0f) Destroy(gameObject);
    }

    void OnDestroy() { if (fire != null) Destroy(fire); }
}

// A whirl of fire, standing on the floor in the middle distance.
public class FireWhirl : MonoBehaviour {
    const int Rings = 9;
    readonly List<Transform> parts = new List<Transform>();
    readonly List<Material> mats = new List<Material>();
    float seed, power;
    public float wanted = 1f;

    public static FireWhirl Raise(Transform parent, Vector3 at) {
        FireWhirl w = EmpressKit.Pivot("Fire whirl", parent, at).gameObject.AddComponent<FireWhirl>();
        w.seed = Random.value * 20f;
        for (int i = 0; i < Rings; i++) {
            Transform t = EmpressKit.Pivot("Ring", w.transform, Vector3.zero);
            w.mats.Add(CathedralKit.Flame(t, new Vector3(0f, -2.6f, 0f), 3f + i * 1.15f, 7.5f, 0f, 1.3f, 0.7f));
            w.parts.Add(t);
        }
        return w;
    }

    void Update() {
        float dt = TimeFX.Paused ? 0f : Time.unscaledDeltaTime, t = Time.unscaledTime * 5.5f + seed;
        power = Mathf.MoveTowards(power, wanted, dt * 0.8f);
        for (int i = 0; i < Rings; i++) {
            parts[i].localPosition = new Vector3(Mathf.Sin(t - i * 0.75f) * (0.5f + 0.24f * i), i * 2.7f, Mathf.Cos(t - i * 0.75f) * 0.6f);
            parts[i].localRotation = Quaternion.Euler(0f, 0f, 24f * Mathf.Cos(t - i * 0.75f));
            mats[i].SetFloat("_Power", Mathf.Clamp01(power * 1.6f - i * 0.07f));
        }
        if (Random.value < dt * 30f * power) CathedralFx.Embers(transform.position - CathedralKit.Origin + Vector3.up * Random.Range(1f, 20f), 1, Vector3.one * 2f, 6f, 0.4f);
    }

    void OnDestroy() { foreach (Material m in mats) Destroy(m); }
}
