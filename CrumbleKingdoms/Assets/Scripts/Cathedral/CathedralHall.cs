using System.Collections.Generic;
using UnityEngine;
using Kind = CathedralKit.Kind;

// What the run goes past: the floor's slabs (they drop away behind the runner), bay after bay of the arcade (whole at first,
// then cracked, in the end ruins that topple as he passes), far windows that burst on the hits, stones raining from the vault,
// fire below and, always in the middle of it, the organ with the giant at it.
public class CathedralHall : MonoBehaviour {
    public const float Tile = 2f;
    const float Bay = 14f, Z = 8.5f;
    const int Windows = 10;

    class Slab { public Transform t; public int index; public float fall = -1f, spin; }
    class BayPiece { public GameObject go; public Transform pier; public float x, topple = -1f, lean; public bool weak; }
    class Debris { public Transform t; public Vector3 v, spin; public float life; }

    CathedralRun run;
    CathedralOrgan organ;
    readonly List<Slab> slabs = new List<Slab>();
    readonly List<BayPiece> bays = new List<BayPiece>();
    readonly List<Debris> debris = new List<Debris>();
    readonly List<Material> glass = new List<Material>();
    readonly List<Transform> panes = new List<Transform>();
    readonly List<float> broken = new List<float>();
    Transform far, depths, behind;
    Material pyre, abyss, wake, night, moonShaft;
    Mesh slabMesh;
    Transform sky;
    public float openRoof;                              // 0..1: the vault is gone, the night shows
    public float moonUp;                                // 0..1: Beethoven's moon
    float moon;
    public CathedralOrgan Organ => organ;
    public Transform Far => far;                        // moves with the picture

    public static CathedralHall Build(CathedralRun run) {
        CathedralHall h = EmpressKit.Pivot("Hall", run.transform, Vector3.zero).gameObject.AddComponent<CathedralHall>();
        h.run = run;
        h.Raise();
        return h;
    }

    public void Adopt(CathedralOrgan o) { organ = o; o.transform.SetParent(far, false); o.transform.localPosition = new Vector3(4.4f, -2f, 31f); o.transform.localScale = Vector3.one * 0.84f; }

    void Raise() {
        far = EmpressKit.Pivot("Far", transform, Vector3.zero);
        Material floor = CathedralKit.Stone(Kind.Floor, new Color(0.46f, 0.45f, 0.5f), false, 0.75f), wall = CathedralKit.Stone(Kind.Wall, CathedralKit.Ashlar), carved = CathedralKit.Stone(Kind.Carved, CathedralKit.Pale);

        slabMesh = new Mason().Box(new Vector3(0f, -1.1f, 0f), new Vector3(Tile - 0.015f, 2.2f, 6.6f)).Box(new Vector3(0f, -0.28f, -3.36f), new Vector3(Tile, 0.3f, 0.14f)).ToMesh("Slab");
        for (int i = 0; i < 26; i++) {
            GameObject go = ModelKit.MeshPart(transform, slabMesh, Vector3.zero, Vector3.one, floor, default, "Slab");
            CathedralKit.Plain(go);
            slabs.Add(new Slab { t = go.transform, index = int.MinValue });
        }
        // the floor beyond the course never breaks; it moves with the picture (its pattern stays put)
        new Mason().Box(new Vector3(0f, -0.3f, 21.5f), new Vector3(170f, 0.55f, 36f)).Build(far, floor, "Floor beyond");
        new Mason().Box(new Vector3(0f, -4.2f, 3.6f), new Vector3(170f, 8f, 0.3f)).Build(far, wall, "Foundation");

        // the far wall: windows sliding by slowly behind the organ
        Mason back = new Mason().Box(new Vector3(0f, 25f, 66f), new Vector3(300f, 54f, 2f));
        back.Build(far, wall, "Far wall");
        for (int i = 0; i < Windows; i++) {
            Transform p = EmpressKit.Pivot("Pane", far, Vector3.zero);
            glass.Add(CathedralKit.Window(p, new Vector3(0f, 22f, 64.6f), 10f, 34f, i * 4.7f));
            new Mason().Add(CathedralKit.Arch(5f, 1.3f, 2f), new Vector3(0f, 39f - 8.66f, 64.4f), Vector3.one).Box(new Vector3(-5.6f, 17.6f, 64.4f), new Vector3(1.3f, 25.6f, 2f)).Box(new Vector3(5.6f, 17.6f, 64.4f), new Vector3(1.3f, 25.6f, 2f)).Build(p, carved, "Frame");
            panes.Add(p);
            broken.Add(0f);
        }
        night = MusicianKit.NewMat("Night");
        night.SetFloat("_Aspect", 2.2f);
        sky = CathedralKit.Quad(far, "Night", new Vector3(0f, 46f, 64f), new Vector2(210f, 95f), night).transform;
        sky.gameObject.SetActive(false);

        Bays(wall, carved);

        abyss = CathedralKit.Flame(far, new Vector3(4f, -9.5f, 1.2f), 46f, 8.4f, 0f, 11f, 0.1f);
        abyss.SetColor("_Hot", new Color(0.8f, 0.16f, 0.02f));
        abyss.SetColor("_Cold", new Color(0.35f, 0.02f, 0.002f));
        pyre = CathedralKit.Flame(far, new Vector3(4f, -1.2f, 19f), 100f, 9f, 0f, 20f, 0.5f);
        wake = CathedralKit.Flame(far, new Vector3(-10.6f, -7f, -2.6f), 10.5f, 13.5f, 0f, 1.9f, 0.9f);
        for (int i = 0; i < 26; i++) {
            Transform d = ModelKit.MeshPart(transform, MeshKit.Rock(0.5f, i % 5, 0.3f, 1), Vector3.down * 50f, Vector3.one, CathedralObstacles.Rock, default, "Debris").transform;
            CathedralKit.Plain(d.gameObject);
            d.gameObject.SetActive(false);
            debris.Add(new Debris { t = d });
        }
        moonShaft = MusicianKit.NewMat("Shaft");
        moonShaft.SetColor("_Color", Color.black);
        for (int i = 0; i < 4; i++) CathedralKit.Quad(far, "Moonlight", new Vector3(-9f + i * 8f, 9f, 4.5f + i), new Vector2(4.4f, 30f), moonShaft, new Vector3(0f, 0f, -24f));
    }

    // One bay = a pier and the arch to the next one. Three states of repair, shared meshes.
    void Bays(Material wall, Material carved) {
        Mesh pier = new Mason { smooth = 50f }.Pier(Vector3.zero, 0.95f, 10f).ToMesh("Pier"), stump = new Mason { smooth = 50f }.Pier(Vector3.zero, 0.95f, 5.2f).Add(MeshKit.Rock(0.9f, 4, 0.3f, 1), new Vector3(0.1f, 5.3f, 0f), new Vector3(1f, 0.7f, 1f)).ToMesh("Stump");
        float w = Bay * 0.5f - 1f;
        Mesh arch = new Mason().Add(CathedralKit.Arch(w, 0.8f, 1.9f), new Vector3(Bay * 0.5f, 10.4f, 0f), Vector3.one).Add(CathedralKit.Arch(w - 0.45f, 0.3f, 2.3f), new Vector3(Bay * 0.5f, 10.4f, 0f), Vector3.one).Box(new Vector3(Bay * 0.5f, 22.4f, 0f), new Vector3(Bay, 0.5f, 2f)).ToMesh("Bay arch");
        Mesh span = new Mason().Add(CathedralKit.Spandrel(Bay * 0.5f, w, 12f, 1.3f), new Vector3(Bay * 0.5f, 10.4f, 0f), Vector3.one).ToMesh("Bay wall");
        Mason half = new Mason();                                    // what is left of an arch: its beginnings, the wall torn off above
        half.Add(CathedralKit.Arch(w, 0.8f, 1.9f, 12, 0.5f), new Vector3(Bay * 0.5f, 10.4f, 0f), Vector3.one);
        for (int i = 0; i < 9; i++) { float a = i / 8f; half.Box(new Vector3(0.4f + a * 2.6f, 11.1f + a * 2.2f, 0f), new Vector3(1.5f, 2.4f - a * 1.2f, 1.2f), new Vector3(0f, 0f, 12f * Mathf.Sin(i * 4f))); if (i < 6) half.Box(new Vector3(Bay - 0.4f - a * 2.4f, 11f + a * 1.6f, 0f), new Vector3(1.4f, 2f - a, 1.2f), new Vector3(0f, 0f, 14f * Mathf.Sin(i * 3f))); }
        Mesh ruin = half.ToMesh("Ruined bay");
        int n = Mathf.CeilToInt((run.PaceAt(CathedralSong.End + 2f) + 60f) / Bay);
        for (int i = -2; i < n; i++) {
            float x = i * Bay, at = Reached(x);
            int state = at < 44f ? 0 : at < 54f ? (i % 3 == 0 ? 1 : 0) : at < CathedralSong.Second ? (i % 2 == 0 ? 2 : 1) : 2;
            GameObject go = EmpressKit.Pivot("Bay", transform, new Vector3(x, 0f, Z)).gameObject;
            Transform p = ModelKit.MeshPart(go.transform, state == 2 ? stump : pier, Vector3.zero, Vector3.one, carved, default, "Pier").transform;
            if (state == 0) { ModelKit.MeshPart(go.transform, arch, Vector3.zero, Vector3.one, carved); ModelKit.MeshPart(go.transform, span, Vector3.zero, Vector3.one, wall); }
            else if (state == 1) ModelKit.MeshPart(go.transform, ruin, Vector3.zero, Vector3.one, wall);
            CathedralKit.Plain(go);
            go.SetActive(false);
            bays.Add(new BayPiece { go = go, pier = p, x = x, weak = state > 0 && Random.value < 0.75f });
        }
    }

    float Reached(float x) { for (float t = CathedralSong.Drop; t < CathedralSong.End + 4f; t += 0.5f) if (run.PaceAt(t) >= x) return t; return CathedralSong.End + 4f; }

    // Stones and dust out of one place.
    public static void Burst(Vector3 at, int n, float speed) {
        for (int i = 0; i < n; i++) {
            FxLayers.Chunks(BlockMaterial.Stone).EmitChunk(at + Random.insideUnitSphere * 0.5f, new Vector3(Random.Range(-1f, 1f) * speed, Random.Range(0.3f, 1.2f) * speed, Random.Range(-0.6f, 0.3f) * speed), Vector3.one * Random.Range(0.1f, 0.42f), Random.Range(0.7f, 1.5f));
            FxLayers.Dust.Emit(at + Random.insideUnitSphere * 0.8f, new Vector3(Random.Range(-2f, 2f), Random.Range(0.3f, 2f), 0f), Random.Range(1.2f, 2.8f), Random.Range(0.7f, 1.4f), new Color(0.5f, 0.47f, 0.48f, 0.5f));
        }
    }

    // A stone falls out of the vault somewhere in the middle distance (never on the course itself).
    public void Drop(float size) {
        foreach (Debris d in debris) {
            if (d.life > 0f) continue;
            float z = Random.value < 0.75f ? Random.Range(5f, 24f) : Random.Range(-5.5f, -4f);
            d.t.localPosition = new Vector3(run.Pace + Random.Range(-10f, 26f), Random.Range(17f, 24f), z);
            d.t.localScale = new Vector3(Random.Range(0.7f, 1.8f), Random.Range(0.6f, 1.2f), Random.Range(0.7f, 1.5f)) * size;
            d.v = new Vector3(Random.Range(-1f, 1f), -Random.Range(2f, 8f), 0f);
            d.spin = Random.insideUnitSphere * 220f;
            d.life = 3f;
            d.t.gameObject.SetActive(true);
            return;
        }
    }

    public void BreakWindow() {
        int pick = -1;
        float best = 60f;
        for (int i = 0; i < panes.Count; i++) { float a = Mathf.Abs(panes[i].localPosition.x); if (broken[i] <= 0f && a < best && a > 17f) { best = a; pick = i; } }
        if (pick < 0) return;
        broken[pick] = 0.02f;
        Vector3 at = panes[pick].position + new Vector3(0f, 22f, 63f);
        for (int i = 0; i < 26; i++) FxLayers.Star.Emit(at + new Vector3(Random.Range(-4f, 4f), Random.Range(-14f, 14f), 0f), new Vector3(Random.Range(-5f, 5f), Random.Range(-9f, 3f), -8f), Random.Range(0.8f, 2.2f), Random.Range(0.8f, 1.6f), Color.HSVToRGB(Random.value, 0.7f, 1f));
        MusicianSounds.Play(EmpressSounds.Shatter, null, 0.28f);
    }

    void Update() {
        float t = run.song.T, dt = run.song.Dt, x = run.Pace, kick = run.song.Kick;
        far.localPosition = new Vector3(x, 0f, 0f);
        float heat = run.lighting.heat;

        // slabs: a window of them round the picture; those behind the runner let go
        int first = Mathf.FloorToInt((x - 15f) / Tile);
        for (int n = 0; n < slabs.Count; n++) {
            Slab s = slabs[n];
            int i = first + (((n - first) % slabs.Count) + slabs.Count) % slabs.Count;
            if (i != s.index) {
                s.index = i;
                s.fall = -1f;
                s.spin = Random.Range(-1f, 1f);
                s.t.localPosition = new Vector3((i + 0.5f) * Tile, 0f, 0f);
                s.t.localRotation = Quaternion.identity;
                s.t.gameObject.SetActive(run.FloorAt((i + 0.5f) * Tile, t));
            }
            float back = x - 5.9f - 0.9f * Mathf.Abs(s.spin);
            if (s.fall < 0f && t > CathedralSong.Drop && (i + 1) * Tile < back) { s.fall = 0f; if (s.t.gameObject.activeSelf && Random.value < 0.5f) Burst(s.t.position + Vector3.up * 0.2f, 3, 4f); }
            if (s.fall < 0f && t > CathedralSong.Drop) s.t.localPosition = new Vector3((i + 0.5f) * Tile, 0.26f * kick * kick * Mathf.Min(0f, Mathf.Sin(i * 0.85f - t * 19f)), 0f);      // the bass runs through the floor
            if (s.fall >= 0f && s.fall < 2.5f) {
                s.fall += dt;
                s.t.localPosition = new Vector3((i + 0.5f) * Tile, -15f * s.fall * s.fall, 0f);
                s.t.localRotation = Quaternion.Euler(s.spin * 25f * s.fall, 0f, s.spin * 48f * s.fall);
            }
        }

        foreach (BayPiece b in bays) {
            bool near = b.x > x - 42f && b.x < x + 52f;
            if (b.go.activeSelf != near) b.go.SetActive(near);
            if (!near) continue;
            if (b.weak && b.topple < 0f && b.x < x - 1f && (kick > 0.5f || b.x < x - 5f)) { b.topple = 0f; b.lean = Random.value < 0.5f ? -1f : 1f; MusicianSounds.Play(MusicianSounds.Crumble, CathedralKit.Origin + new Vector3(b.x, 4f, Z), 0.4f); Burst(CathedralKit.Origin + new Vector3(b.x, 7f, Z - 1f), 8, 5f); run.cam.Shake(0.12f); }
            if (b.topple >= 0f && b.topple < 1.6f) {
                b.topple += dt;
                float a = Mathf.Min(86f, 60f * b.topple * b.topple);
                b.go.transform.localRotation = Quaternion.Euler(b.lean * a * 0.35f + a * 0.5f, 0f, b.lean * a * 0.7f);
                b.go.transform.localPosition = new Vector3(b.x, -3.5f * b.topple * b.topple, Z + 1.5f * b.topple);
            }
        }

        // far windows: slower than the rest, wrapped round
        const float Gap = 17f;
        for (int i = 0; i < panes.Count; i++) {
            float px = Mathf.Repeat(i * Gap - x * 0.22f + Windows * Gap * 0.5f, Windows * Gap) - Windows * Gap * 0.5f;
            if (Mathf.Abs(px - panes[i].localPosition.x) > Gap) broken[i] = t > CathedralSong.Hush ? Random.Range(0.3f, 0.9f) : 0f;
            panes[i].localPosition = new Vector3(px, 0f, 0f);
            if (broken[i] > 0f && broken[i] < 0.85f) broken[i] = Mathf.MoveTowards(broken[i], 0.85f, dt * 1.6f);
            glass[i].SetFloat("_Break", broken[i]);
            glass[i].SetFloat("_Fire", Mathf.Clamp01(heat * 1.2f - 0.15f));
            glass[i].SetFloat("_Power", 1.15f + 0.5f * kick);
        }

        foreach (Debris d in debris) {
            if (d.life <= 0f) continue;
            d.life -= dt;
            d.v += Vector3.down * 30f * dt;
            d.t.localPosition += d.v * dt;
            d.t.Rotate(d.spin * dt);
            if (d.t.localPosition.y < 0.2f && d.t.localPosition.z > 3.4f) { Burst(d.t.position, 3, 4f); d.life = 0f; }
            if (d.life <= 0f || d.t.localPosition.y < -12f) { d.life = 0f; d.t.gameObject.SetActive(false); }
        }

        abyss.SetFloat("_Power", Mathf.Clamp01(0.25f + heat));
        pyre.SetFloat("_Power", Mathf.Clamp01((heat - 0.35f) * 1.5f) * (0.85f + 0.2f * kick));
        wake.SetFloat("_Power", t < CathedralSong.Drop ? 0f : Mathf.Clamp01(0.35f + heat) * (t > CathedralSong.Hush && t < CathedralSong.Second ? 0.3f : 1f));

        moon = Mathf.MoveTowards(moon, moonUp, dt * 0.9f);
        float roof = Mathf.Max(openRoof, moon);
        bool show = roof > 0.01f;
        if (sky.gameObject.activeSelf != show) sky.gameObject.SetActive(show);
        sky.localPosition = new Vector3(4f, Mathf.Lerp(120f, 43f, Mathf.SmoothStep(0f, 1f, roof)), 60f);
        night.SetVector("_Moon", new Vector4(0.34f, Mathf.Lerp(-0.75f, -0.14f, Mathf.SmoothStep(0f, 1f, Mathf.Max(moon, openRoof))), 0.115f, 0.62f));
        night.SetFloat("_Red", Mathf.Clamp01(heat - 0.3f) * (1f - 0.8f * moon));
        night.SetFloat("_Blood", Mathf.Clamp01(openRoof - moon));
        moonShaft.SetColor("_Color", new Color(0.2f, 0.3f, 0.75f) * moon * 0.8f);

        if (dt > 0f && t > CathedralSong.Drop) {                     // sparks rising, dust falling, more of both as it goes on
            if (Random.value < dt * (8f + 55f * heat)) FxLayers.Ember.Emit(CathedralKit.Origin + new Vector3(x + Random.Range(-14f, 22f), Random.Range(-2f, 9f), Random.Range(-4f, 12f)), new Vector3(Random.Range(-6f, -1f), Random.Range(1f, 5f), 0f), Random.Range(0.06f, 0.22f), Random.Range(0.8f, 2f), Color.Lerp(new Color(0.6f, 0.75f, 1f), new Color(1f, 0.42f, 0.1f), Mathf.Clamp01(heat * 3f)));
            if (Random.value < dt * (1.2f + 7f * heat)) Drop(Random.Range(0.5f, 1.3f));
        }
    }

    void OnDestroy() { foreach (Material m in glass) Destroy(m); Destroy(pyre); Destroy(abyss); Destroy(wake); Destroy(night); Destroy(moonShaft); }
}
