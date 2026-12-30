using System.Collections.Generic;
using UnityEngine;
using K = CathedralKit.Kind;

// What stands in the runner's way. Which of it comes, and when, is chosen anew for every run.
// Dangerous: pipe spikes (a tuft or a row), a rolling cymbal, flame jets, a low chandelier, a swinging bell, a stone out of
// the vault, a pit. Only in the way: a fallen column, piled pews, spilt ink, a blast of organ wind, a wave of sound, a storm
// of pages, stones over an abyss, a balcony over a bed of spikes.
public static class CathedralObstacles {
    public enum Kind { Spikes, SpikeRow, Cymbal, Flames, Chandelier, Bell, Stone, Pit, Column, Pews, Ink, Wind, Wave, Pages, Bridge, Balcony }

    //                                       Spk  Row  Cym  Fla  Cha  Bel  Sto  Pit  Col  Pew  Ink  Win  Wav  Pag  Bri  Bal
    static readonly float[] Early = {        1.4f, 0.4f, 0.8f, 0.5f, 0.9f, 0.4f, 0.4f, 1f, 1.4f, 1f, 0.9f, 0.7f, 0.7f, 0.5f, 0.3f, 0.6f };
    static readonly float[] Late = {         0.8f, 1.3f, 1.1f, 1.3f, 1.1f, 1.2f, 1.3f, 1.1f, 0.6f, 0.7f, 0.5f, 0.8f, 0.8f, 0.5f, 1f, 0.9f };

    public static Kind Pick(float far, List<Kind> last) {
        float sum = 0f;
        for (int i = 0; i < Early.Length; i++) if (!last.Contains((Kind)i)) sum += Mathf.Lerp(Early[i], Late[i], far);
        float r = Random.value * sum;
        for (int i = 0; i < Early.Length; i++) {
            if (last.Contains((Kind)i)) continue;
            r -= Mathf.Lerp(Early[i], Late[i], far);
            if (r <= 0f) return (Kind)i;
        }
        return Kind.Spikes;
    }

    // Puts one down with its middle at x, reached at `at`. Returns how long (s) the runner is busy with it.
    public static float Place(CathedralRun run, Kind kind, float x, float at, float far) {
        float speed = run.SpeedAt(at);
        switch (kind) {
            case Kind.Spikes: run.Lay(new SpikeBed { x = x, width = 0.65f, damage = 7f, at = at, name = "Spikes" }); return 0.3f;
            case Kind.SpikeRow: run.Lay(new SpikeBed { x = x + 0.6f, width = 1.5f, damage = 8f, at = at, name = "Spikes" }); return 0.42f;
            case Kind.Cymbal: run.Lay(new Cymbal { x = x, width = 1f, damage = 8f, at = at, name = "Cymbal" }); return 0.35f;
            case Kind.Flames: for (int i = 0; i < (far > 0.45f ? 2 : 1); i++) run.Lay(new FlameJet { x = x + i * speed * 0.42f, width = 0.65f, damage = 6f, at = at + i * 0.42f, name = "Flames" }); return far > 0.45f ? 0.55f : 0.2f;
            case Kind.Chandelier: run.Lay(new Chandelier { x = x, width = 1.8f, damage = 7f, at = at, name = "Chandelier" }); return 0.4f;
            case Kind.Bell: run.Lay(new SwingBell { x = x, width = 7.5f, damage = 9f, at = at, name = "Bell" }); return 0.35f;
            case Kind.Stone: run.Lay(new VaultStone { x = x, width = 1.1f, damage = 9f, at = at, name = "Stone" }); return 0.35f;
            case Kind.Pit: { float w = Mathf.Lerp(3.2f, 4.6f, far * Random.value); run.Pit(Snap(x - w * 0.5f), Snap(x + w * 0.5f)); return 0.4f; }
            case Kind.Column: run.Lay(new Rubble { x = x, width = 1.3f, tall = 1.3f, look = 0, at = at, name = "Column" }); return 0.4f;
            case Kind.Pews: run.Lay(new Rubble { x = x, width = 0.8f, tall = 1.85f, look = 1, at = at, name = "Pews" }); return 0.4f;
            case Kind.Ink: run.Lay(new InkPool { x = x + 1f, width = 2.4f, at = at, name = "Ink" }); return 0.4f;
            case Kind.Wind: run.Lay(new OrganWind { x = x, width = 1.1f, at = at, name = "Organ wind" }); return 0.75f;
            case Kind.Wave: run.Lay(new SoundWave { x = x, width = 1f, at = at, name = "Wave" }); return 0.35f;
            case Kind.Pages: run.Lay(new PageStorm { x = x + speed * 0.9f, width = 9f, at = at, name = "Pages" }); return 0.1f;
            case Kind.Bridge: {
                float from = Snap(x - 1.4f), gap = 2.7f, stone = 2.6f;
                int n = far > 0.6f ? 3 : 2;
                for (int i = 0; i < n; i++) { float a = from + gap + i * (gap + stone), y = i % 2 == 0 ? 0.7f : 1.5f; run.Ledge(a, a + stone, y); run.Lay(new FloatingStone { x = a + stone * 0.5f, width = stone * 0.5f, y = y, at = at, name = "Stone" }); }
                float to = Snap(from + n * (gap + stone) + gap);
                run.Pit(from, to);
                return (to - x) / speed;
            }
            default: {
                float from = x + 2.6f, to = from + speed * 1.05f;
                run.Lay(new Rubble { x = x, width = 1f, tall = 1.15f, look = 0, at = at, name = "Column" });
                run.Ledge(from, to, 2.35f);
                run.Lay(new Balcony { x = (from + to) * 0.5f, width = (to - from) * 0.5f, at = at, name = "Balcony" });
                run.Lay(new SpikeBed { x = (from + to) * 0.5f + 0.4f, width = (to - from) * 0.5f - 0.9f, damage = 7f, at = at, name = "Spikes" });
                return (to - x) / speed + 0.1f;
            }
        }
    }

    // Pits end where the floor's slabs do.
    static float Snap(float x) { return Mathf.Round(x / CathedralHall.Tile) * CathedralHall.Tile; }

    // shared looks
    public static Material Tin => CathedralKit.Stone(K.Metal, CathedralKit.Tin, true, 1f, 0f);
    public static Material Brass => CathedralKit.Stone(K.Metal, CathedralKit.Brass, true, 1f, 0f);
    public static Material Iron => CathedralKit.Stone(K.Metal, CathedralKit.Iron, true, 0.9f, 0f);
    public static Material Rock => CathedralKit.Stone(K.Carved, CathedralKit.Pale, true);
    public static Material Oak => CathedralKit.Stone(K.Wood, CathedralKit.Oak * 1.3f, true);
    public static readonly Color Danger = new Color(2.6f, 0.4f, 0.1f);

    // A pool of light on the floor: this one hurts.
    public static void Glow(Transform root, Vector3 at, float w, float d, Color c) {
        CathedralKit.Quad(root, "Glow", at + Vector3.up * 0.035f, new Vector2(w, d), FxAssets.Additive(FxAssets.Glow, 1f), new Vector3(90f, 0f, 0f));
        MeshRenderer r = root.GetChild(root.childCount - 1).GetComponent<MeshRenderer>();
        r.sharedMaterial = Mats.ParticleAdditive(FxAssets.Glow);
        r.GetComponent<MeshFilter>().sharedMesh = Tinted(c);
    }
    static readonly Dictionary<Color, Mesh> tinted = new Dictionary<Color, Mesh>();
    static Mesh Tinted(Color c) {                                    // the additive particle material takes its colour from the vertices
        if (tinted.TryGetValue(c, out Mesh m) && m != null) return m;
        m = Object.Instantiate(WorldMeshes.Quad());
        m.colors = new[] { c, c, c, c };
        return tinted[c] = m;
    }

    public static Transform Root(Transform parent, string name, float x) { return EmpressKit.Pivot(name, parent, new Vector3(x, 0f, 0f)); }
}

abstract class TimedHazard : Hazard {
    public float at;                                    // when the runner gets there at his pace
    protected float Before(float t) { return at - t; }
}

// Organ pipes, broken off sharp, shooting out of the floor.
class SpikeBed : TimedHazard {
    Transform spikes;
    bool sounded;
    float Up(float t) { return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.15f, 0.85f, Before(t))); }

    public override void Build(Transform parent) {
        root = CathedralObstacles.Root(parent, name, x);
        spikes = EmpressKit.Pivot("Pipes", root, Vector3.zero);
        Mason m = new Mason { smooth = 50f };
        int n = Mathf.Max(3, Mathf.RoundToInt(width * 2f / 0.42f));
        for (int i = 0; i < n; i++) {
            float px = Mathf.Lerp(-width, width, (i + 0.5f) / n), h = 1.18f + 0.3f * Mathf.Sin(i * 2.4f);
            for (int z = -1; z <= 1; z++) { float q = h * (z == 0 ? 1f : 0.8f); Vector3 p = new Vector3(px + z * 0.08f, 0f, z * 0.62f), lean = new Vector3(0f, 0f, Mathf.Sin(i * 5f + z) * 7f); m.Post(p, 0.2f, 0.17f, q * 0.55f, 8, lean).Post(p + Vector3.up * q * 0.55f, 0.17f, 0f, q * 0.5f, 8, lean); }
        }
        m.Build(spikes, CathedralObstacles.Tin, "Pipes");
        CathedralObstacles.Glow(root, Vector3.zero, width * 2f + 2.4f, 4.4f, new Color(1.5f, 0.28f, 0.05f));
    }

    public override void Tick(float t, float dt, CathedralRun run) {
        spikes.localPosition = Vector3.up * (Up(t) - 1f) * 1.7f;
        if (!sounded && Before(t) < 1.1f) { sounded = true; MusicianSounds.Play(MusicianSounds.Blade, root.position, 0.35f, 0.8f); }
    }
    public override bool Harm(float t, out Rect r) { r = new Rect(x - width + 0.12f, 0f, width * 2f - 0.24f, 1.05f); return Up(t) > 0.6f; }
}

// A huge cymbal on its edge, rolling the other way.
class Cymbal : TimedHazard {
    const float Speed = 4f, R = 0.85f;
    Transform disc;
    float X(float t) { return x + Speed * Before(t); }
    public override void Build(Transform parent) {
        width = 12f;
        root = CathedralObstacles.Root(parent, name, x);
        disc = EmpressKit.Pivot("Disc", root, Vector3.up * R);
        new Mason { smooth = 40f }.Add(WorldMeshes.Frustum(28, R, R * 0.3f, 0.1f), new Vector3(0f, 0f, 0.02f), Vector3.one, new Vector3(-90f, 0f, 0f)).Add(WorldMeshes.Frustum(28, R, R * 0.3f, 0.1f), new Vector3(0f, 0f, -0.02f), Vector3.one, new Vector3(90f, 0f, 0f))
            .Add(MeshKit.Rock(R * 0.28f, 0, 0f, 2), new Vector3(0f, 0f, -0.06f), new Vector3(1f, 1f, 0.6f)).Box(new Vector3(0f, R * 0.5f, -0.09f), new Vector3(0.05f, R * 0.7f, 0.03f)).Build(disc, CathedralObstacles.Brass, "Cymbal");
    }
    public override void Tick(float t, float dt, CathedralRun run) {
        root.localPosition = new Vector3(X(t), 0f, 0f);
        disc.localRotation = Quaternion.Euler(0f, 14f, Speed * t / R * Mathf.Rad2Deg * 1.6f);
        if (Random.value < dt * 34f) FxLayers.Spark.Emit(root.position + new Vector3(R * 0.2f, 0.06f, -0.2f), new Vector3(Random.Range(3f, 8f), Random.Range(1f, 4f), 0f), Random.Range(0.05f, 0.1f), 0.35f, new Color(1f, 0.75f, 0.35f));
    }
    public override bool Harm(float t, out Rect r) { r = new Rect(X(t) - R * 0.72f, 0.05f, R * 1.44f, R * 1.65f); return true; }
}

// A grating that spits fire on and off. It has just gone out when a runner who keeps the pace gets there.
class FlameJet : TimedHazard {
    const float Period = 0.95f, On = 0.5f;
    Material fire;
    float power;
    bool lit;
    float Phase(float t) { return Mathf.Repeat(t - at + 0.16f, Period); }      // 0 = it goes out
    bool Burning(float t) { return Phase(t) > Period - On; }
    public override void Build(Transform parent) {
        root = CathedralObstacles.Root(parent, name, x);
        Mason m = new Mason().Box(new Vector3(0f, 0.03f, 0f), new Vector3(1.5f, 0.07f, 1.9f));
        for (int i = 0; i < 5; i++) m.Box(new Vector3(-0.56f + i * 0.28f, 0.09f, 0f), new Vector3(0.09f, 0.07f, 1.8f));
        m.Build(root, CathedralObstacles.Iron, "Grating");
        CathedralObstacles.Glow(root, Vector3.zero, 3.2f, 4f, new Color(1.7f, 0.42f, 0.08f));
        fire = CathedralKit.Flame(root, Vector3.zero, 2.1f, 4.6f, 0f, 1.2f, 0.1f);
    }
    public override void Tick(float t, float dt, CathedralRun run) {
        bool on = Burning(t);
        if (on && !lit) MusicianSounds.Play(MusicianSounds.Jet, root.position, 0.45f);
        lit = on;
        power = Mathf.MoveTowards(power, on ? 1f : Phase(t) > Period - On - 0.2f ? 0.22f : 0.07f, dt * (on ? 12f : 7f));
        fire.SetFloat("_Power", power);
    }
    public override bool Harm(float t, out Rect r) { r = new Rect(x - 0.5f, 0f, 1f, 3.5f); return Phase(t) > Period - On + 0.05f; }
    public override void Remove() { base.Remove(); Object.Destroy(fire); }
}

// Hangs at the height of a man in the air: keep your feet on the ground.
class Chandelier : TimedHazard {
    readonly List<Material> flames = new List<Material>();
    public override void Build(Transform parent) {
        root = CathedralObstacles.Root(parent, name, x);
        root.localPosition += Vector3.up * 16f;
        Mason m = new Mason().Box(new Vector3(0f, -6f, 0f), new Vector3(0.07f, 12f, 0.07f));
        for (int k = 0; k < 2; k++) {
            float y = -13.15f + k * 0.85f, r = k == 0 ? 1.65f : 0.95f;
            for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8f; m.Box(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r * 0.6f), new Vector3(0.09f, 0.13f, r * 0.42f), new Vector3(0f, -a * Mathf.Rad2Deg, 0f)); if (i % 4 == 0) EmpressRod(m, new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r * 0.6f), new Vector3(0f, -11.6f, 0f)); }
            for (int i = 0; i < (k == 0 ? 7 : 4); i++) { float q = Mathf.Lerp(-r, r, i / (k == 0 ? 6f : 3f)); m.Post(new Vector3(q, y, -0.3f), 0.05f, 0.045f, 0.3f, 6); }
            flames.Add(CathedralKit.Flame(root, new Vector3(0f, y + 0.28f, -0.32f), r * 2.3f, 0.8f, 0.85f, k == 0 ? 7f : 4f, 0f));
        }
        for (int i = 0; i < 7; i++) m.Post(new Vector3(-1.5f + i * 0.5f, -13.2f, -0.2f), 0f, 0.07f, 0.02f, 6).Add(WorldMeshes.Frustum(6, 0.08f, 0f, 0.42f), new Vector3(-1.5f + i * 0.5f, -13.18f, -0.1f), Vector3.one, new Vector3(180f, 0f, 0f));   // thorns underneath
        m.Build(root, CathedralObstacles.Iron, "Chandelier");
    }
    static void EmpressRod(Mason m, Vector3 a, Vector3 b) { m.Add(WorldMeshes.Frustum(5, 0.03f, 0.03f, (b - a).magnitude), a, Vector3.one, Quaternion.FromToRotation(Vector3.up, b - a).eulerAngles); }
    public override void Tick(float t, float dt, CathedralRun run) { root.localRotation = Quaternion.Euler(0f, 0f, 1.4f * Mathf.Sin(t * 2.2f + x)); }
    public override bool Harm(float t, out Rect r) { r = new Rect(x - 1.6f, 2.45f, 3.2f, 1.9f); return true; }
    public override void Remove() { base.Remove(); foreach (Material m in flames) Object.Destroy(m); }
}

// The great bell, torn half loose, sweeping across the way. It is high on one side when he passes at his pace.
class SwingBell : TimedHazard {
    const float Pivot = 9.6f, Length = 7.6f, Period = 1.9f;
    float lastSide;
    Vector2 At(float t) { float a = 66f * Mathf.Deg2Rad * Mathf.Cos((t - at) * Mathf.PI * 2f / Period); return new Vector2(x + Mathf.Sin(a) * Length, Pivot - Mathf.Cos(a) * Length); }
    public override void Build(Transform parent) {
        root = CathedralObstacles.Root(parent, name, x);
        root.localPosition += Vector3.up * Pivot;
        new Mason().Box(new Vector3(0f, -Length * 0.45f, 0f), new Vector3(0.12f, Length * 0.9f, 0.12f)).Box(Vector3.zero, new Vector3(1.2f, 0.3f, 0.5f)).Build(root, CathedralObstacles.Iron, "Chain");
        Mason b = new Mason { smooth = 50f };
        b.Post(new Vector3(0f, -Length - 0.95f, 0f), 1.12f, 0.98f, 0.22f, 20).Post(new Vector3(0f, -Length - 0.74f, 0f), 0.94f, 0.62f, 0.95f, 20).Post(new Vector3(0f, -Length + 0.2f, 0f), 0.62f, 0.32f, 0.35f, 20).Post(new Vector3(0f, -Length + 0.5f, 0f), 0.14f, 0.12f, 0.35f, 8)
            .Add(MeshKit.Rock(0.24f, 0, 0f, 1), new Vector3(0f, -Length - 1.1f, 0f), Vector3.one);
        b.Build(root, CathedralObstacles.Brass, "Bell");
    }
    public override void Tick(float t, float dt, CathedralRun run) {
        Vector2 p = At(t);
        root.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(p.x - x, Pivot - p.y) * Mathf.Rad2Deg);
        float side = Mathf.Sign(p.x - x);
        if (side != lastSide && lastSide != 0f && Mathf.Abs(x - run.Pace) < 16f) { MusicianSounds.Play(MusicianSounds.Bell, root.position, 0.4f); FxLayers.Shock.Emit(CathedralKit.Origin + new Vector3(p.x, p.y, -1f), Vector3.zero, 5f, 0.4f, new Color(1f, 0.75f, 0.4f, 0.6f)); }
        lastSide = side;
    }
    public override bool Harm(float t, out Rect r) { Vector2 p = At(t); r = new Rect(p.x - 0.8f, p.y - 0.95f, 1.6f, 1.6f); return true; }
}

// A boss stone from the vault. Its shadow comes first; afterwards it lies there, in the way.
class VaultStone : TimedHazard {
    const float Fall = 0.5f, Early = 0.42f, High = 15f, Top = 0.95f;
    Transform rock;
    Material shade;
    bool landed;
    float Y(float t) { float k = Mathf.Clamp01((t - (at - Early - Fall)) / Fall); return High * (1f - k * k); }
    public override void Build(Transform parent) {
        root = CathedralObstacles.Root(parent, name, x);
        rock = EmpressKit.Pivot("Rock", root, Vector3.up * High);
        new Mason().Add(MeshKit.Rock(1f, 7, 0.22f, 1), new Vector3(0f, 0.4f, 0f), new Vector3(1.05f, 0.72f, 1f)).Box(new Vector3(0.2f, 0.75f, 0f), new Vector3(1f, 0.35f, 1.1f), new Vector3(0f, 0f, 8f)).Build(rock, CathedralObstacles.Rock, "Boss stone");
        shade = new Material(Mats.UnlitTransparent(new Color(0f, 0f, 0f, 0.7f), TexKit.SoftCircle));
        CathedralKit.Quad(root, "Shadow", new Vector3(0f, 0.05f, 0f), new Vector2(3.4f, 2.6f), shade, new Vector3(90f, 0f, 0f));
    }
    public override void Tick(float t, float dt, CathedralRun run) {
        float y = Y(t);
        rock.localPosition = Vector3.up * y;
        rock.localRotation = Quaternion.Euler(0f, 20f, y * 9f);
        rock.gameObject.SetActive(Before(t) < Early + Fall + 0.05f);
        shade.SetColor("_BaseColor", new Color(0f, 0f, 0f, 0.8f * Mathf.InverseLerp(1.8f, 1f, Before(t))));
        if (y > 0f || landed) return;
        landed = true;
        MusicianSounds.Play(MusicianSounds.Crumble, root.position, 0.7f);
        run.cam.Shake(0.28f);
        CathedralHall.Burst(root.position, 9, 6f);
    }
    public override bool Harm(float t, out Rect r) { float y = Y(t); r = new Rect(x - 0.85f, y, 1.7f, 1.2f); return y > 0.02f && y < High - 0.5f; }
    public override bool Wall(float t, out Rect r) { r = new Rect(x - 0.9f, 0f, 1.8f, Top); return Y(t) <= 0.02f; }
    public override void Remove() { base.Remove(); Object.Destroy(shade); }
}

// A drum of a fallen column, or pews piled up: solid, not dangerous. Whoever runs into it is carried back.
class Rubble : TimedHazard {
    public float tall;
    public int look;
    public override void Build(Transform parent) {
        root = CathedralObstacles.Root(parent, name, x);
        Mason m = new Mason();
        if (look == 0) {
            float r = tall * 0.5f;
            m.Add(WorldMeshes.Frustum(12, r, r, width * 2f), new Vector3(width, r, 0.3f), Vector3.one, new Vector3(0f, 0f, 90f)).Add(WorldMeshes.Frustum(12, r * 1.16f, r * 1.16f, 0.25f), new Vector3(width, r, 0.3f), Vector3.one, new Vector3(0f, 0f, 90f));
            for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4f; m.Add(WorldMeshes.Frustum(6, 0.13f, 0.13f, width * 2f), new Vector3(width, r + Mathf.Sin(a) * r * 0.95f, 0.3f + Mathf.Cos(a) * r * 0.95f), Vector3.one, new Vector3(0f, 0f, 90f)); }
            m.Add(MeshKit.Rock(0.4f, 3, 0.25f, 1), new Vector3(-width - 0.2f, 0.16f, -0.9f), Vector3.one).Add(MeshKit.Rock(0.3f, 5, 0.25f, 1), new Vector3(width * 0.4f, 0.1f, -1.1f), Vector3.one);
            m.Build(root, CathedralObstacles.Rock, "Drum");
        } else {
            for (int k = 0; k < 4; k++) {
                float y = k * 0.46f, turn = k % 2 == 0 ? 3f : -4f;
                m.Box(new Vector3(0f, y + 0.2f, 0f), new Vector3(width * 2f, 0.1f, 2.3f), new Vector3(0f, turn * 2f, turn)).Box(new Vector3(width * 0.8f, y + 0.36f, 0f), new Vector3(0.1f, 0.42f, 2.3f), new Vector3(0f, turn * 2f, turn)).Box(new Vector3(0f, y + 0.12f, -1.05f), new Vector3(width * 2f, 0.38f, 0.1f), new Vector3(0f, turn * 2f, turn));
            }
            m.Build(root, CathedralObstacles.Oak, "Pews");
        }
    }
    public override bool Wall(float t, out Rect r) { r = new Rect(x - width, 0f, width * 2f, tall); return true; }
}

// Spilt ink: it holds the feet.
class InkPool : TimedHazard {
    Transform film;
    public override void Build(Transform parent) {
        root = CathedralObstacles.Root(parent, name, x);
        Mason m = new Mason();
        for (int i = 0; i < 9; i++) m.Add(WorldMeshes.Frustum(18, 0.75f + 0.3f * Mathf.Sin(i * 2.7f), 0.6f, 0.05f), new Vector3(Mathf.Lerp(-width + 0.6f, width - 0.6f, i / 8f), 0.01f + i * 0.002f, 0.9f * Mathf.Sin(i * 1.9f)), new Vector3(1f, 1f, 0.8f));
        film = m.Build(root, CathedralKit.Stone(K.Plain, new Color(0.006f, 0.006f, 0.012f), true, 2.4f, 0f), "Ink").transform;
        new Mason().Add(WorldMeshes.Frustum(8, 0.32f, 0.3f, 0.6f), new Vector3(width + 0.2f, 0.32f, 0.7f), Vector3.one, new Vector3(0f, 25f, 82f)).Build(root, CathedralKit.Stone(K.Plain, new Color(0.1f, 0.12f, 0.2f), true, 1.6f, 0f), "Inkwell");
    }
    public override float Drag(float t, Rect b, bool grounded) { return grounded && b.yMin < 0.1f && b.center.x > x - width && b.center.x < x + width ? 0.5f : 0f; }
    public override void Tick(float t, float dt, CathedralRun run) {
        float rx = run.runner.WorldX;
        if (run.runner.s.grounded && Mathf.Abs(rx - x) < width && Random.value < dt * 30f) FxLayers.Dust.Emit(CathedralKit.Origin + new Vector3(rx, 0.1f, -0.5f), new Vector3(Random.Range(-3f, 1f), Random.Range(2f, 4f), 0f), Random.Range(0.15f, 0.35f), 0.4f, new Color(0.01f, 0.01f, 0.02f, 0.95f));
    }
}

// Pipes let into the floor; their wind throws him up to the vault.
class OrganWind : TimedHazard {
    bool blown;
    public override void Build(Transform parent) {
        root = CathedralObstacles.Root(parent, name, x);
        Mason m = new Mason();
        for (int i = -2; i <= 2; i++) for (int z = -1; z <= 1; z++) m.Post(new Vector3(i * 0.4f, 0f, z * 0.6f), 0.17f, 0.19f, 0.16f, 10);
        m.Build(root, CathedralObstacles.Tin, "Mouths");
        Material sh = new Material(MusicianKit.NewMat("Shaft"));
        sh.SetColor("_Color", new Color(0.35f, 0.6f, 1.1f));
        CathedralKit.Quad(root, "Wind", new Vector3(0f, 4.4f, -0.3f), new Vector2(2.6f, 9f), sh, new Vector3(0f, 0f, 180f));
    }
    public override float Wind(float t, Rect b) { return b.yMin < 0.5f && b.center.x > x - 0.9f && b.center.x < x + 0.9f ? 18.5f : 0f; }
    public override void Tick(float t, float dt, CathedralRun run) {
        if (Random.value < dt * 26f) FxLayers.Ray.Emit(root.position + new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(0f, 1.5f), -0.4f), new Vector3(0f, Random.Range(5f, 9f), 0f), Random.Range(0.05f, 0.12f), 0.5f, new Color(0.55f, 0.75f, 1f, 0.7f));
        if (!blown && Wind(t, new Rect(run.runner.WorldX - 0.3f, run.runner.s.y, 0.6f, 1.7f)) > 0f) { blown = true; MusicianSounds.Play(MusicianSounds.Blow, root.position, 0.8f); run.lighting.warp = Mathf.Max(run.lighting.warp, 0.2f); }
    }
}

// A ring of sound from the organ, rolling along the floor against him: over it, or be pushed back.
class SoundWave : TimedHazard {
    const float Speed = 9f;
    Transform ring;
    Material mat;
    float X(float t) { return x + Speed * Before(t); }
    public override void Build(Transform parent) {
        width = 22f;
        root = CathedralObstacles.Root(parent, name, x);
        ring = EmpressKit.Pivot("Ring", root, Vector3.up * 0.1f);
        mat = MusicianKit.NewMat("Staff");                              // a little stave bent round, half of it over the floor
        mat.SetColor("_Color", new Color(0.7f, 1.1f, 2.8f));
        mat.SetFloat("_Seed", Random.Range(0f, 50f));
        CathedralKit.Quad(ring, "Wave", Vector3.zero, new Vector2(3.6f, 3.6f), mat);
    }
    public override void Tick(float t, float dt, CathedralRun run) {
        root.localPosition = new Vector3(X(t), 0f, 0f);
        ring.localRotation = Quaternion.Euler(0f, 0f, t * 320f);
        ring.localScale = Vector3.one * (1f + 0.1f * Mathf.Sin(t * 30f));
        if (X(t) < run.Pace - 13f) until = t;
    }
    public override float Shove(float t, Rect b) { float q = X(t); return b.yMin < 1.1f && b.xMax > q - 0.35f && b.xMin < q + 0.35f ? 15f : 0f; }
    public override void Remove() { base.Remove(); Object.Destroy(mat); }
}

// His pages, loose in the air between you and the way ahead.
class PageStorm : TimedHazard {
    readonly List<Transform> pages = new List<Transform>();
    static readonly Material[] paper = new Material[4];
    public override void Build(Transform parent) {
        root = CathedralObstacles.Root(parent, name, x);
        for (int i = 0; i < 46; i++) {
            if (paper[i % 4] == null) { paper[i % 4] = MusicianKit.NewMat("Paper"); paper[i % 4].SetFloat("_Seed", 20f + i * 3f); }
            Transform p = ModelKit.MeshPart(root, MusicianKit.PageMesh, new Vector3(Random.Range(-9f, 16f), Random.Range(0f, 8f), Random.Range(-5f, 2.5f)), new Vector3(0.6f, 0.82f, 1f) * Random.Range(0.8f, 1.35f), paper[i % 4], default, "Page").transform;
            CathedralKit.Plain(p.gameObject);
            pages.Add(p);
        }
    }
    public override void Tick(float t, float dt, CathedralRun run) {
        for (int i = 0; i < pages.Count; i++) {
            Transform p = pages[i];
            p.localPosition += new Vector3(-7f - i % 5, 1.6f * Mathf.Sin(t * 3f + i), 0.4f * Mathf.Cos(t * 2f + i)) * dt;
            p.localRotation = Quaternion.Euler(t * (130f + i * 7f), t * (90f + i * 11f), t * 60f + i * 30f);
        }
    }
}

class FloatingStone : TimedHazard {
    public float y;
    Transform slab;
    public override void Build(Transform parent) {
        root = CathedralObstacles.Root(parent, name, x);
        slab = EmpressKit.Pivot("Slab", root, Vector3.up * y);
        new Mason().Box(new Vector3(0f, -0.2f, 0f), new Vector3(width * 2f, 0.4f, 3.4f)).Add(MeshKit.Rock(1f, 9, 0.28f, 1), new Vector3(0f, -0.85f, 0f), new Vector3(width * 0.85f, 0.75f, 1.2f)).Build(slab, CathedralObstacles.Rock, "Stone");
    }
    public override void Tick(float t, float dt, CathedralRun run) { slab.localRotation = Quaternion.Euler(0f, 0f, 1.6f * Mathf.Sin(t * 1.7f + x)); }
}

class Balcony : TimedHazard {
    public override void Build(Transform parent) {
        root = CathedralObstacles.Root(parent, name, x);
        Mason m = new Mason().Box(new Vector3(0f, 2.2f, 0.2f), new Vector3(width * 2f, 0.3f, 2.8f)).Box(new Vector3(0f, 2.02f, -1.15f), new Vector3(width * 2f, 0.12f, 0.2f));
        int n = Mathf.Max(2, Mathf.RoundToInt(width * 2f / 3f));
        for (int i = 0; i <= n; i++) m.Post(new Vector3(Mathf.Lerp(-width + 0.3f, width - 0.3f, i / (float)n), 0f, 1.5f), 0.2f, 0.16f, 2.1f, 8);
        for (int i = 0; i < n * 4; i++) m.Post(new Vector3(Mathf.Lerp(-width + 0.2f, width - 0.2f, (i + 0.5f) / (n * 4)), 2.35f, 1.5f), 0.06f, 0.06f, 0.7f, 6);
        m.Box(new Vector3(0f, 3.1f, 1.5f), new Vector3(width * 2f, 0.12f, 0.22f));
        m.Build(root, CathedralObstacles.Rock, "Balcony");
    }
}
