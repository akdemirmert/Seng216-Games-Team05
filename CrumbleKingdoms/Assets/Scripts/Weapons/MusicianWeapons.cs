using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The Musician's four ordinary weapons:
//   Staccato      three notes in quick succession, each bursts on what it hits
//   Crescendo     a straight wave of sound that grows as it travels
//   Metronome     sticks where it lands and beats four times, harder each time
//   Grand Piano   a note that calls a concert grand down on the place it hits
// His real weapon is the song that begins when his three pages are burnt: Scripts/Cathedral.
static class MusicianWeapons {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register() {
        WeaponFactory.Register(WeaponId.Staccato, StaccatoNote.Fire, StaccatoNote.Model);
        WeaponFactory.Register(WeaponId.Crescendo, CrescendoWave.Fire, CrescendoWave.Model);
        WeaponFactory.Register(WeaponId.Metronome, MetronomeProjectile.Fire, MetronomeProjectile.Model);
        WeaponFactory.Register(WeaponId.GrandPiano, PianoCall.Fire, p => MusicianKit.PianoModel(p, 0.62f));
    }
}

public static class MusicianKit {
    public static readonly Color Ivory = new Color(0.94f, 0.92f, 0.86f);
    static readonly Dictionary<string, Shader> shaders = new Dictionary<string, Shader>();
    static Mesh page;
    static Material ink;

    // A new material with one of his shaders (Resources/Musician). The caller owns it.
    public static Material NewMat(string shader) {
        if (!shaders.TryGetValue(shader, out Shader s) || s == null) shaders[shader] = s = Resources.Load<Shader>("Musician/" + shader);
        return new Material(s) { name = "Musician " + shader };
    }

    // Black with a cold white edge (the Empress's shadow shader in another light).
    public static Material Ink { get { if (ink == null) { ink = EmpressKit.NewMat("Shadow"); ink.SetColor("_Rim", new Color(1.1f, 1.2f, 1.7f)); } return ink; } }

    // A sheet of paper, one unit square, bent a little.
    public static Mesh PageMesh {
        get {
            if (page != null) return page;
            const int N = 8;
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> tri = new List<int>();
            for (int y = 0; y <= N; y++)
                for (int x = 0; x <= N; x++) {
                    float a = x / (float)N, b = y / (float)N;
                    v.Add(new Vector3(a - 0.5f, b - 0.5f, 0.13f * Mathf.Sin(a * 2.6f + b * 1.7f) - 0.09f));
                    uv.Add(new Vector2(a, b));
                }
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++) {
                    int i = y * (N + 1) + x;
                    tri.AddRange(new[] { i, i + N + 1, i + N + 2, i, i + N + 2, i + 1 });
                }
            page = new Mesh { name = "Page" };
            page.SetVertices(v);
            page.SetUVs(0, uv);
            page.SetTriangles(tri, 0);
            page.RecalculateNormals();
            page.RecalculateBounds();
            return page;
        }
    }

    // A quaver (or two beamed ones): heads, stems, flag. `s` is its height.
    public static void NoteModel(Transform root, float s, Material m, bool pair = false) {
        for (int k = 0; k < (pair ? 2 : 1); k++) {
            float x = pair ? (k - 0.5f) * s * 0.62f : 0f;
            ModelKit.MeshPart(root, MeshKit.Rock(0.19f, 0, 0f, 2), new Vector3(x - s * 0.08f, -s * 0.38f, 0f), new Vector3(1.1f, 0.75f, 0.6f) * s, m, new Vector3(0f, 0f, 22f));
            ModelKit.Part(root, PrimitiveType.Cube, new Vector3(x + s * 0.09f, 0f, 0f), new Vector3(0.05f, 0.8f, 0.06f) * s, m);
        }
        if (pair) ModelKit.Part(root, PrimitiveType.Cube, new Vector3(s * 0.09f, s * 0.38f, 0f), new Vector3(0.67f, 0.13f, 0.08f) * s, m);
        else {
            ModelKit.Part(root, PrimitiveType.Cube, new Vector3(s * 0.18f, s * 0.31f, 0f), new Vector3(0.24f, 0.08f, 0.06f) * s, m, new Vector3(0f, 0f, -38f));
            ModelKit.Part(root, PrimitiveType.Cube, new Vector3(s * 0.28f, s * 0.15f, 0f), new Vector3(0.2f, 0.06f, 0.05f) * s, m, new Vector3(0f, 0f, -74f));
        }
    }

    // A concert grand seen from the side: case, open lid, keys, three legs. `w` scales it (1 = 2.6 m long).
    public static GameObject PianoModel(Transform parent, float w) {
        GameObject root = ModelKit.Root("Grand piano", parent);
        Transform t = root.transform;
        t.localScale = Vector3.one * w;
        Material black = Mats.Lit(new Color(0.015f, 0.015f, 0.02f), 0.94f, 0.1f), ivory = Mats.Lit(Ivory, 0.6f), gold = Mats.Lit(new Color(0.75f, 0.55f, 0.22f), 0.75f, 0.85f);
        ModelKit.Part(t, PrimitiveType.Cube, new Vector3(-0.1f, 0f, 0f), new Vector3(2.1f, 0.42f, 1.3f), black);
        ModelKit.MeshPart(t, WorldMeshes.Frustum(16, 0.55f, 0.55f, 0.42f), new Vector3(0.9f, -0.21f, 0.1f), Vector3.one, black);
        ModelKit.Part(t, PrimitiveType.Cube, new Vector3(0f, 0.2f, 0f), new Vector3(2.15f, 0.05f, 1.22f), gold);
        ModelKit.Part(t, PrimitiveType.Cube, new Vector3(0.1f, 0.62f, 0.42f), new Vector3(2.3f, 0.05f, 1.15f), black, new Vector3(-52f, 0f, 0f));
        ModelKit.Part(t, PrimitiveType.Cube, new Vector3(-1.26f, -0.1f, 0f), new Vector3(0.34f, 0.16f, 1.3f), black);
        for (int k = 0; k < 14; k++) {
            ModelKit.Part(t, PrimitiveType.Cube, new Vector3(-1.28f, 0f, -0.58f + k * 0.089f), new Vector3(0.3f, 0.06f, 0.08f), ivory);
            if (k % 7 != 2 && k % 7 != 6) ModelKit.Part(t, PrimitiveType.Cube, new Vector3(-1.2f, 0.045f, -0.535f + k * 0.089f), new Vector3(0.18f, 0.06f, 0.045f), black);
        }
        foreach (Vector3 p in new[] { new Vector3(-0.95f, 0f, -0.5f), new Vector3(-0.95f, 0f, 0.5f), new Vector3(1.05f, 0f, 0.05f) })
            ModelKit.MeshPart(t, WorldMeshes.Frustum(6, 0.05f, 0.1f, 0.65f), p + Vector3.down * 0.85f, Vector3.one, black);
        return root;
    }
}

public class StaccatoNote : Projectile {
    const float OnCommanders = 0.55f;        // walls take all of it, a commander only this share
    public bool pair;

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) {
        GameObject hand = new GameObject("Staccato");
        hand.AddComponent<TurnActor>();
        Runner.Run(Play(hand, owner, def, velocity));
    }

    static IEnumerator Play(GameObject hand, Fortress owner, WeaponDef def, Vector3 velocity) {
        for (int i = 0; i < 3 && owner != null && owner.CommanderAlive; i++) {
            int n = i;
            MusicianSounds.Play(MusicianSounds.Key(n), owner.LaunchOrigin, 0.9f, 1.0001f);
            WeaponFactory.Spawn<StaccatoNote>("Note", owner, def, owner.LaunchOrigin, Quaternion.Euler(0f, 0f, (n - 1) * 1.1f) * velocity, p => p.pair = n == 2);
            yield return new WaitForSeconds(0.17f);
        }
        if (hand != null) Destroy(hand);
    }

    public static GameObject Model(Transform parent) {
        GameObject root = ModelKit.Root("Staccato", parent);
        for (int i = 0; i < 3; i++) {
            Transform t = EmpressKit.Pivot("Note", root.transform, new Vector3((i - 1) * 0.42f, (i - 1) * 0.12f, i * 0.05f), new Vector3(0f, 0f, -38f));
            MusicianKit.NoteModel(t, 0.62f, MusicianKit.Ink, i == 1);
        }
        return root;
    }

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 8f;
        MusicianKit.NoteModel(EmpressKit.Pivot("Note", transform, Vector3.zero), 0.7f, MusicianKit.Ink, pair);
        SphereCollider c = gameObject.AddComponent<SphereCollider>();
        c.radius = 0.2f;
        AddBody(1.2f, velocity);
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
        VFX.Trail(transform, new Color(0.7f, 0.8f, 1.6f), 0.22f, 0.25f);
    }

    void OnCollisionEnter(Collision c) {
        if (finished) return;
        Vector3 p = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
        RaiseImpact(p);
        VFX.MagicBurst(p, new Color(0.75f, 0.82f, 1f), 0.8f);
        Explosion.Create(p, def.radius, def.damage, def.force, owner, DamageType.Explosion, BlastStyle.Small, onCommanders: OnCommanders);
        Finish(true);
    }
}

// Rings of sound: a straight front that gets taller and stronger; it stops at the first thing of the enemy's it meets.
public class CrescendoWave : Projectile {
    const float Full = 48f;                  // metres until it is as loud as it gets
    Vector3 dir;
    float travelled, nextRing;

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) {
        MusicianSounds.Play(MusicianSounds.Swell, origin, 1f, 1.0001f);
        WeaponFactory.Spawn<CrescendoWave>("Crescendo", owner, def, origin, velocity);
    }

    // The hairpin of the score: two lines that open, notes between them.
    public static GameObject Model(Transform parent) {
        GameObject root = ModelKit.Root("Crescendo", parent);
        Material m = Mats.Emissive(new Color(0.5f, 0.6f, 1f), new Color(0.9f, 1.2f, 2.8f));
        for (int s = -1; s <= 1; s += 2) EmpressKit.Rod(root.transform, new Vector3(-0.65f, 0f, 0f), new Vector3(0.65f, s * 0.42f, 0f), 0.03f, 0.055f, m);
        MusicianKit.NoteModel(EmpressKit.Pivot("Note", root.transform, new Vector3(0.32f, 0f, 0f), new Vector3(0f, 0f, -38f)), 0.45f, MusicianKit.Ink, true);
        return root;
    }

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 5f;
        manualVelocity = velocity;
        dir = velocity.normalized;
    }

    float Loud => Mathf.Clamp01(travelled / Full);

    protected override void FixedUpdate() {
        base.FixedUpdate();
        if (finished) return;
        float step = manualVelocity.magnitude * Time.fixedDeltaTime, r = Mathf.Lerp(0.5f, 1.5f, Loud);
        Vector3 from = transform.position;
        RaycastHit best = default;
        float at = float.MaxValue;
        foreach (RaycastHit h in Physics.SphereCastAll(from, r * 0.45f, dir, step, Layers.SolidMask, QueryTriggerInteraction.Ignore))
            if (h.distance < at && !IsOwnTeam(h.collider)) { at = h.distance; best = h; }
        if (at < float.MaxValue) { Burst(best.distance > 0f ? best.point : from); return; }
        transform.position = from + dir * step;
        travelled += step;
        if (travelled >= nextRing) {
            nextRing = travelled + 1.5f;
            SlashFx.Spawn(transform.position, r * 1.6f, 0.45f, Color.Lerp(new Color(0.5f, 0.7f, 1.8f), new Color(2.4f, 1.6f, 3f), Loud), 3, 0f, 0.7f, new Vector3(0f, 62f, 0f));
            FxLayers.Shock.Emit(EmpressKit.Front(transform.position), Vector3.zero, r * 3.4f, 0.4f, new Color(0.5f, 0.65f, 1f, 0.8f));
        }
    }

    void Burst(Vector3 p) {
        RaiseImpact(p);
        float k = Mathf.Lerp(0.45f, 1f, Loud);
        for (int i = 0; i < 3; i++) FxLayers.Shock.Emit(EmpressKit.Front(p), Vector3.zero, def.radius * (2f + i), 0.35f + 0.12f * i, new Color(0.6f, 0.7f, 1f));
        Explosion.Create(p, def.radius * Mathf.Lerp(0.7f, 1f, Loud), def.damage * k, def.force * k, owner, DamageType.Explosion, BlastStyle.Magic, 0.15f);
        MusicianSounds.Play(MusicianSounds.Chord, p, 0.6f + 0.4f * k);
        Finish(true);
    }

    protected override void OnLost() { Finish(true); }
}

public class MetronomeProjectile : Projectile {
    const int Beats = 4;
    const float First = 0.55f, Gap = 0.5f;
    Transform needle, host;
    bool stuck;
    Vector3 offset;

    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) { WeaponFactory.Spawn<MetronomeProjectile>("Metronome", owner, def, origin, velocity); }

    public static GameObject Model(Transform parent) { return Build(parent, out _); }

    static GameObject Build(Transform parent, out Transform needle) {
        GameObject root = ModelKit.Root("Metronome", parent);
        Material wood = Mats.Lit(new Color(0.3f, 0.13f, 0.06f), 0.7f), dark = Mats.Lit(new Color(0.06f, 0.03f, 0.02f), 0.6f), gold = Mats.Lit(new Color(0.85f, 0.65f, 0.28f), 0.75f, 0.85f);
        ModelKit.MeshPart(root.transform, WorldMeshes.Frustum(4, 0.36f, 0.13f, 0.72f), new Vector3(0f, -0.34f, 0f), new Vector3(1f, 1f, 0.75f), wood, new Vector3(0f, 45f, 0f));
        ModelKit.Part(root.transform, PrimitiveType.Cube, new Vector3(0f, -0.35f, 0f), new Vector3(0.6f, 0.07f, 0.45f), dark);
        ModelKit.Part(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.02f, -0.155f), new Vector3(0.13f, 0.5f, 0.02f), dark, new Vector3(11f, 0f, 0f));
        needle = EmpressKit.Pivot("Needle", root.transform, new Vector3(0f, -0.2f, -0.215f));
        ModelKit.Part(needle, PrimitiveType.Cube, new Vector3(0f, 0.34f, 0f), new Vector3(0.022f, 0.72f, 0.015f), gold);
        ModelKit.Part(needle, PrimitiveType.Cube, new Vector3(0f, 0.46f, 0f), new Vector3(0.1f, 0.1f, 0.03f), gold);
        return root;
    }

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 12f;
        Build(transform, out needle);
        BoxCollider c = gameObject.AddComponent<BoxCollider>();
        c.size = new Vector3(0.45f, 0.6f, 0.4f);
        AddBody(1.6f, velocity);
        rb.angularVelocity = new Vector3(0f, 0f, -travelDir * 4f);
    }

    void OnCollisionEnter(Collision c) {
        if (stuck || finished) return;
        stuck = true;
        Vector3 p = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
        RaiseImpact(p);
        rb.isKinematic = true;
        GetComponent<Collider>().enabled = false;
        host = c.transform;
        offset = host.InverseTransformPoint(transform.position);
        transform.rotation = Quaternion.identity;
        StartCoroutine(Tick());
    }

    IEnumerator Tick() {
        float t = 0f;
        for (int i = 0; i < Beats; i++) {
            float at = First + i * Gap;
            while (t < at) {
                t += Time.deltaTime;
                if (host != null) transform.position = host.TransformPoint(offset);
                needle.localRotation = Quaternion.Euler(0f, 0f, 34f * Mathf.Cos((t - First) / Gap * Mathf.PI));
                yield return null;
            }
            float k = (i + 1f) / Beats;
            Vector3 p = transform.position;
            MusicianSounds.Play(MusicianSounds.Tick, p, 1f, 0.9f + 0.12f * i);
            FxLayers.Shock.Emit(EmpressKit.Front(p), Vector3.zero, def.radius * 2.2f * k, 0.3f, new Color(1f, 0.75f, 0.35f));
            Explosion.Create(p, def.radius * Mathf.Lerp(0.6f, 1f, k), def.damage * Mathf.Lerp(0.35f, 1f, k), def.force * Mathf.Lerp(0.4f, 1f, k), owner, DamageType.Explosion, i == Beats - 1 ? BlastStyle.Fire : BlastStyle.Small);
        }
        Finish(true);
    }

    protected override void OnLost() { Finish(true); }
}

public class PianoCall : Projectile {
    public static void Fire(Fortress owner, WeaponDef def, Vector3 origin, Vector3 velocity) { WeaponFactory.Spawn<PianoCall>("Calling note", owner, def, origin, velocity); }

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 9f;
        MusicianKit.NoteModel(EmpressKit.Pivot("Note", transform, Vector3.zero), 0.75f, MusicianKit.Ink, true);
        SphereCollider c = gameObject.AddComponent<SphereCollider>();
        c.radius = 0.22f;
        AddBody(1.2f, velocity);
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
        VFX.Trail(transform, new Color(1.4f, 1.3f, 1f), 0.22f, 0.3f);
    }

    void OnCollisionEnter(Collision c) {
        if (finished || impacted) return;
        Vector3 p = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
        RaiseImpact(p);
        MusicianSounds.Play(MusicianSounds.Key(2), p, 1f);
        VFX.MagicBurst(p, MusicianKit.Ivory, 0.7f);
        WeaponFactory.Spawn<FallingPiano>("Grand piano", owner, def, new Vector3(p.x, p.y + 26f, 0f), Vector3.down * 4f);
        Finish(true);
    }

    protected override void OnLost() { Finish(true); }
}

// Half a tonne of piano.
public class FallingPiano : Projectile {
    const float Fall = 34f;
    const float OnCommanders = 0.6f;         // walls take all of it, a commander only this share
    float speed = 4f;
    Transform model;

    protected override void OnLaunch(Vector3 velocity) {
        maxLifetime = 6f;
        manualVelocity = velocity;
        model = MusicianKit.PianoModel(transform, 1.15f).transform;
        MusicianSounds.Play(MusicianSounds.Fall, transform.position, 0.9f, 1.0001f);
    }

    protected override void FixedUpdate() {
        base.FixedUpdate();
        if (finished) return;
        speed += Fall * Time.fixedDeltaTime;
        manualVelocity = Vector3.down * speed;
        float step = speed * Time.fixedDeltaTime;
        model.localRotation = Quaternion.Euler(0f, 18f, -9f + age * 9f);
        bool hits = Physics.BoxCast(transform.position, new Vector3(1.1f, 0.3f, 0.5f), Vector3.down, out RaycastHit hit, Quaternion.identity, step + 0.5f, Layers.SolidMask, QueryTriggerInteraction.Ignore);
        if (hits || transform.position.y < World.WaterY) { Crash(hits ? new Vector3(transform.position.x, hit.point.y, 0f) : transform.position); return; }
        transform.position += Vector3.down * step;
    }

    void Crash(Vector3 p) {
        MusicianSounds.Play(MusicianSounds.Crash, p, 1f, 1.0001f);
        BattleCamera.Shake(0.7f);
        for (int i = 0; i < 16; i++)
            FxLayers.CharChunks.EmitChunk(p + new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(0f, 0.8f), -0.8f), new Vector3(Random.Range(-7f, 7f), Random.Range(3f, 11f), -1f), new Vector3(Random.Range(0.1f, 0.7f), 0.06f, Random.Range(0.08f, 0.3f)), Random.Range(1f, 2f));
        for (int i = 0; i < 12; i++)
            FxLayers.Star.Emit(EmpressKit.Front(p) + (Vector3)Random.insideUnitCircle * 1.4f, new Vector3(Random.Range(-4f, 4f), Random.Range(2f, 8f), 0f), Random.Range(0.2f, 0.5f), 0.9f, MusicianKit.Ivory);
        Explosion.Create(p + Vector3.up * 0.2f, def.radius, def.damage, def.force, owner, DamageType.Crush, BlastStyle.Small, 0.1f, onCommanders: OnCommanders);
        Finish(true);
    }

    protected override void OnLost() { Finish(true); }
}
