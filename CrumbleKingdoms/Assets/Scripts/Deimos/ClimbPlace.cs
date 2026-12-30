using System.Collections.Generic;
using UnityEngine;

// What is left when the world has burst: pieces of it hanging over a sea of lava that rises, and Deimos behind them, as tall as the sky, climbing after whoever
// climbs them. It lies where the other scenes lie (CathedralKit.Origin).
public class ClimbPlace : MonoBehaviour {
    public const float Edge = 10.5f, Step = 2.05f, GiantSize = 1.9f, GiantZ = 12f, Below = 12.5f;       // Below: how far his middle is under the middle of the picture
    const int Levels = 110;                                  // more than anybody climbs in the time he has
    const float Ahead = 11f;                                 // so far the lava lets itself be left behind; then it hurries
    static float hurry;

    public class Slab {
        public float x0, x1, y, born = float.MinValue, gone = float.MaxValue;              // moments of the song
        public int level;
        public Transform t;
        public float shake, fall;
        public float Middle => (x0 + x1) * 0.5f;
        public bool At(float time) { return time >= born && time < gone; }
    }

    public SongClock song;
    public readonly List<Slab> slabs = new List<Slab>();
    public DeimosGiant giant;
    public Transform core;
    public float eye, flash;                                 // the height of the middle of the picture; the fire below, flaring up
    Material sky, lava, coreMat;
    Transform sea;
    readonly List<Material> mats = new List<Material>();
    readonly List<(Transform t, Vector3 spin, float slow, float y)> drift = new List<(Transform, Vector3, float, float)>();
    Material rock, turf, hot;

    public static ClimbPlace Build(Transform stage, SongClock song) {
        ClimbPlace p = EmpressKit.Pivot("What is left", stage, Vector3.zero).gameObject.AddComponent<ClimbPlace>();
        p.song = song;
        p.Make();
        return p;
    }

    public static Material Behind(float kind) { Material m = new Material(Resources.Load<Shader>("Deimos/Storm")); m.SetFloat("_Kind", kind); return m; }

    // The lava: still while he finds his feet, then up, faster in the second half.
    public static float Lava(float t) {
        float s = Mathf.Max(0f, t - DeimosSong.Drop - 5f), late = Mathf.Max(0f, t - DeimosSong.Second);
        return -4.2f + s * 0.74f + late * 0.3f + hurry;
    }

    void Make() {
        hurry = 0f;
        mats.Add(sky = Behind(0f));
        mats.Add(lava = Behind(1f));
        CathedralKit.Quad(transform, "Storm", new Vector3(0f, 60f, 130f), new Vector2(900f, 520f), sky);
        sea = CathedralKit.Quad(transform, "Lava", new Vector3(0f, -4.2f, 60f), new Vector2(300f, 160f), lava, new Vector3(90f, 0f, 0f)).transform;
        rock = Mats.Lit(new Color(0.19f, 0.2f, 0.21f), 0.12f);
        turf = Mats.Lit(new Color(0.23f, 0.33f, 0.17f), 0.05f);
        hot = Mats.Emissive(new Color(0.3f, 0.09f, 0.03f), new Color(1.15f, 0.3f, 0.05f));
        System.Random r = new System.Random(77);
        float R(float a, float b) { return a + (float)r.NextDouble() * (b - a); }
        Lay(-4.5f, 4.5f, 0f, 0);
        float x = 0f;
        for (int n = 1; n < Levels; n++) {                   // a way up that can always be jumped, and a second piece beside it
            int side = n == 1 ? 1 : R(0f, 1f) < 0.62f ? (x > 0f ? -1 : 1) : (x > 0f ? 1 : -1);
            float w = R(2.5f, 3.6f);
            x = Mathf.Clamp(x + side * R(2.8f, 4.6f), -Edge + 2.4f, Edge - 2.4f);
            if (Mathf.Abs(x) > Edge - 2.5f) side = -side;
            Lay(x - w * 0.5f, x + w * 0.5f, n * Step, n);
            float w2 = R(2f, 3.2f), other = x > 0f ? x - w * 0.5f - R(2.2f, 4.2f) - w2 * 0.5f : x + w * 0.5f + R(2.2f, 4.2f) + w2 * 0.5f;
            Lay(other - w2 * 0.5f, other + w2 * 0.5f, n * Step + R(-0.25f, 0.25f), n);
        }
        for (int i = 0; i < 46; i++) {                       // the rest of the world, further off
            float z = R(24f, 90f), size = R(1f, 3.4f) * (0.5f + z * 0.03f);
            Transform t = EmpressKit.Pivot("Piece", transform, new Vector3(R(-1f, 1f) * (16f + z * 0.75f), R(-6f, 90f), z), new Vector3(R(0f, 360f), R(0f, 360f), 0f));
            CathedralKit.Plain(ModelKit.MeshPart(t, MeshKit.Rock(size, i % 9, 0.34f, 1), Vector3.zero, new Vector3(1.3f, 0.7f, 1f), rock));
            CathedralKit.Plain(ModelKit.MeshPart(t, MeshKit.Rock(size * 0.84f, i % 9, 0.3f, 1), new Vector3(0f, -size * 0.2f, 0f), new Vector3(1.3f, 0.7f, 1f), hot));
            drift.Add((t, new Vector3(R(-7f, 7f), R(-9f, 9f), R(-7f, 7f)), R(0.2f, 0.7f), t.localPosition.y));
        }
        giant = DeimosGiant.Create(transform, GiantSize);
        giant.fury = 1f;
        giant.fire = 0.9f;
        giant.Deepen();
        core = EmpressKit.Pivot("Core", transform, Vector3.zero);
        mats.Add(coreMat = new Material(Mats.Emissive(new Color(1f, 0.6f, 0.2f), new Color(9f, 4.6f, 1.5f))));
        CathedralKit.Plain(ModelKit.MeshPart(core, MeshKit.Rock(1.5f, 4, 0.1f, 3), Vector3.zero, Vector3.one, coreMat));
        core.gameObject.SetActive(false);
        Follow(1f);
    }

    public Slab Lay(float x0, float x1, float y, int level) {
        Slab s = new Slab { x0 = x0, x1 = x1, y = y, level = level };
        slabs.Add(s);
        return s;
    }

    // Its rock is made shortly before it comes into the picture; the piece itself has been there all along.
    void Shape(Slab s) {
        s.t = EmpressKit.Pivot("Piece of the world", transform, new Vector3(s.Middle, s.y, 0f));
        float w = s.x1 - s.x0;
        int seed = slabs.IndexOf(s);
        ModelKit.MeshPart(s.t, MeshKit.Box(new Vector3(w, 0.22f, 2.2f)), new Vector3(0f, -0.11f, 0f), Vector3.one, turf);
        int n = Mathf.Max(2, Mathf.RoundToInt(w / 0.95f));
        for (int i = 0; i < n; i++) {                        // rock below, still glowing where it was torn off
            float k = (i + 0.5f) / n - 0.5f, deep = 0.75f * (1f - 1.4f * k * k);
            ModelKit.MeshPart(s.t, MeshKit.Rock(0.62f, (seed + i) % 11, 0.3f, 1), new Vector3(k * (w - 0.35f), -0.45f, 0f), new Vector3(1.05f, 0.55f + deep, 1.35f), rock);
            ModelKit.MeshPart(s.t, MeshKit.Rock(0.44f, (seed + i) % 11, 0.3f, 1), new Vector3(k * (w - 0.5f), -0.72f - deep * 0.35f, 0f), new Vector3(1f, 0.5f + deep, 1.2f), hot);
        }
        CathedralKit.Plain(s.t.gameObject);
    }

    // This piece breaks at that moment, unless somebody would then be left without a way up: then it only shakes.
    public void Doom(Slab s, float when) {
        s.shake = 1f;
        if (s == slabs[0] && Lava(when) < s.y - 2f) return;   // the first one holds until the lava is on its way: time to find the first jump
        float was = s.gone;
        s.gone = Mathf.Min(was, when);
        if (s.level >= 0 && !Open(s.level, when)) s.gone = was;
    }

    // Does a way lead further up from every piece of this height and of the one below it? (3.2 m sideways while going up a level, 4.2 m on the same one.)
    bool Open(int level, float when) {
        List<Slab> near = slabs.FindAll(s => s.level >= level - 1 && s.level <= level + 1 && s.level >= 0 && s.gone > when);
        foreach (Slab start in near) {
            if (start.level > level) continue;
            List<Slab> seen = new List<Slab> { start };
            for (int i = 0; i < seen.Count && seen[seen.Count - 1].level <= level; i++)
                foreach (Slab b in near) {
                    if (seen.Contains(b) || b.level != seen[i].level && b.level != seen[i].level + 1) continue;
                    if (Mathf.Max(b.x0 - seen[i].x1, seen[i].x0 - b.x1) > (b.level == seen[i].level ? 4.2f : 3.2f)) continue;
                    seen.Add(b);
                    if (b.level > level) break;
                }
            if (seen[seen.Count - 1].level <= level) return false;
        }
        return true;
    }

    // Whoever climbs faster than it rises has it at his heels again soon.
    public void Chase(float feet, float dt) { hurry += Mathf.Max(0f, feet - Lava(song.T) - Ahead) * 1.6f * dt; }

    public void Follow(float k) {
        giant.transform.localPosition = Vector3.Lerp(giant.transform.localPosition, new Vector3(0f, eye - Below, GiantZ), k);
    }

    void Update() {
        float t = song.T, dt = song.Dt;
        if (dt <= 0f) return;
        Follow(1f - Mathf.Exp(-3f * dt));
        float high = Lava(t);
        foreach (DeimosGiant.Arm a in new[] { giant.deepLeft, giant.deepRight }) {
            a.shoulder = giant.Local(CathedralKit.Origin + new Vector3(a.side * 9f, high - 5f, 7f));
            a.rest = a.shoulder + Vector3.up;
            a.pole = a.shoulder + new Vector3(a.side * 4f, 1f, 1f);
        }
        giant.Pose(dt, 0.5f * song.Kick);
        sea.localPosition = new Vector3(0f, high, 60f);
        lava.SetFloat("_Beat", song.Kick);
        sky.SetFloat("_Beat", song.Kick);
        sky.SetFloat("_Rise", eye);
        flash = Mathf.MoveTowards(flash, 0f, dt * 3f);
        sky.SetFloat("_Flash", flash);
        transform.Find("Storm").localPosition = new Vector3(0f, eye + 40f, 130f);
        foreach (var d in drift) { d.t.Rotate(d.spin * dt); Vector3 p = d.t.localPosition; p.y = d.y + 96f * Mathf.Max(0f, Mathf.Ceil((eye - 45f - d.y) / 96f)) + 1.2f * Mathf.Sin(t * d.slow + d.y); d.t.localPosition = p; }
        foreach (Slab s in slabs) {
            if (Mathf.Abs(s.y - eye) > 17f) { if (s.t != null && s.t.gameObject.activeSelf) s.t.gameObject.SetActive(false); continue; }
            if (s.t == null) Shape(s);
            bool here = t >= s.born;
            if (t >= s.gone && t - dt < s.gone) for (int i = 0; i < 12; i++) FxLayers.CharChunks.EmitChunk(CathedralKit.Origin + new Vector3(Random.Range(s.x0, s.x1), s.y - 0.4f, -0.5f), new Vector3(Random.Range(-5f, 5f), Random.Range(0f, 6f), -1f), Vector3.one * Random.Range(0.2f, 0.5f), 1.2f);
            if (t >= s.gone) { s.fall += 26f * dt; s.t.localPosition += Vector3.down * s.fall * dt; s.t.Rotate(20f * dt, 0f, (s.Middle > 0f ? -50f : 50f) * dt); here = s.t.localPosition.y > high - 3f; }
            else {
                s.shake = Mathf.MoveTowards(s.shake, 0f, dt * 2f);
                s.t.localPosition = new Vector3(s.Middle + s.shake * 0.12f * Mathf.Sin(t * 70f), s.y - 0.05f * song.Kick, 0f);
                if (s.y < high - 1.5f) here = false;
            }
            if (s.t.gameObject.activeSelf != here) s.t.gameObject.SetActive(here);
        }
        for (int i = 0; i < 2; i++) if (Random.value < dt * 26f) FxLayers.Ember.Emit(CathedralKit.Origin + new Vector3(Random.Range(-15f, 15f), Mathf.Max(high, eye - 11f), Random.Range(-3f, 9f)), new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(2.5f, 6f), 0f), Random.Range(0.07f, 0.2f), Random.Range(1.6f, 3.2f), DeimosKit.Hot);
    }

    void OnDestroy() { foreach (Material m in mats) Destroy(m); }
}
