using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Kind = CathedralKit.Kind;

// The cathedral from outside, at night: the west front with its two towers, a path between graves, dead trees, crows.
// Built round (0,0,0) of its own root; the front stands at z = 0 and looks towards -z, where the visitor comes from.
public class CathedralFront : MonoBehaviour {
    public const float DoorHalf = 2.7f, DoorSpring = 4.4f;
    Transform leftLeaf, rightLeaf;
    Material rose, light, night;
    readonly List<Material> windows = new List<Material>();
    readonly List<Transform> crows = new List<Transform>();
    readonly List<Vector3> crowDir = new List<Vector3>();
    readonly List<float> lit = new List<float>();
    readonly List<Material> ring = new List<Material>();
    float open, flying = -1f, knock, knockAt, roseLit, roseWanted, gone, blood;
    int woken;

    public static CathedralFront Build(Transform stage, Vector3 at) {
        Transform t = EmpressKit.Pivot("West front", stage, at);
        CathedralFront f = t.gameObject.AddComponent<CathedralFront>();
        f.Raise();
        return f;
    }

    void Raise() {
        Material wall = CathedralKit.Stone(Kind.Wall, CathedralKit.Ashlar * 0.8f), carved = CathedralKit.Stone(Kind.Carved, CathedralKit.Pale * 0.75f), slate = CathedralKit.Stone(Kind.Carved, CathedralKit.Slate);
        Mason w = new Mason(), c = new Mason(), s = new Mason();

        // the middle: a wall with the great door in it, the rose above, the gable
        w.Add(CathedralKit.Spandrel(8.5f, DoorHalf, 26f - DoorSpring, 2.4f), new Vector3(0f, DoorSpring, 1.2f), Vector3.one);
        for (int k = -1; k <= 1; k += 2) w.Box(new Vector3(k * (8.5f + DoorHalf) * 0.5f, DoorSpring * 0.5f, 1.2f), new Vector3(8.5f - DoorHalf, DoorSpring, 2.4f));
        w.Add(CathedralKit.Gable(9f, 11f, 2f), new Vector3(0f, 26f, 1.4f), Vector3.one);
        for (int i = 0; i < 4; i++) {                                              // the door's recessed arches
            float half = DoorHalf + 0.1f + i * 0.62f, z = 0.35f - i * 0.42f;
            c.Add(CathedralKit.Arch(half, 0.55f, 0.6f), new Vector3(0f, DoorSpring, z), Vector3.one);
            for (int k = -1; k <= 1; k += 2) c.Post(new Vector3(k * (half + 0.27f), 0f, z), 0.26f, 0.24f, DoorSpring, 8);
        }
        c.Add(CathedralKit.Gable(DoorHalf + 2.9f, 5.2f, 0.5f), new Vector3(0f, DoorSpring + 5.6f, -0.9f), Vector3.one);
        for (int k = -1; k <= 1; k += 2) c.Pinnacle(new Vector3(k * (DoorHalf + 3.1f), 0f, -0.9f), 0.9f, 15f);
        for (int k = 0; k < 11; k++) {                                             // a gallery of small arches under the rose
            float x = (k - 5) * 1.45f;
            c.Add(CathedralKit.Arch(0.5f, 0.16f, 0.4f, 6), new Vector3(x, 15.6f, -0.15f), Vector3.one).Post(new Vector3(x - 0.66f, 14f, -0.15f), 0.11f, 0.11f, 1.7f, 6);
        }
        c.Box(new Vector3(0f, 13.9f, -0.15f), new Vector3(17f, 0.35f, 0.9f)).Box(new Vector3(0f, 16.8f, -0.15f), new Vector3(17f, 0.35f, 0.9f)).Box(new Vector3(0f, 26f, -0.1f), new Vector3(17.4f, 0.5f, 1f));
        for (int k = 0; k < 24; k++) { float a = k * Mathf.PI / 12f; c.Box(new Vector3(Mathf.Cos(a) * 4.45f, 21.4f + Mathf.Sin(a) * 4.45f, -0.1f), new Vector3(0.7f, 1.25f, 0.6f), new Vector3(0f, 0f, a * Mathf.Rad2Deg)); }
        c.Pinnacle(new Vector3(0f, 36.6f, 1.4f), 0.8f, 5f);

        // the towers
        for (int k = -1; k <= 1; k += 2) {
            float x = k * 13.4f;
            w.Box(new Vector3(x, 21f, 4f), new Vector3(9.4f, 42f, 9.4f));
            foreach (float bx in new[] { -4.9f, 4.9f }) {                          // buttresses, stepping back as they rise
                w.Box(new Vector3(x + bx, 7f, -1.3f), new Vector3(1.6f, 14f, 2.6f)).Box(new Vector3(x + bx, 18f, -0.9f), new Vector3(1.4f, 10f, 1.8f)).Box(new Vector3(x + bx, 29f, -0.6f), new Vector3(1.2f, 14f, 1.2f));
                c.Pinnacle(new Vector3(x + bx, 36f, -0.7f), 1.3f, 8f).Pinnacle(new Vector3(x + bx, 42f, 8.2f), 1.3f, 8f);
            }
            foreach (float y in new[] { 14f, 28f, 42f }) c.Box(new Vector3(x, y, 4f), new Vector3(10.2f, 0.6f, 10.2f));
            s.Post(new Vector3(x, 42.3f, 4f), 5.4f, 0.12f, 21f, 8, new Vector3(0f, 22.5f, 0f));
            foreach (float bx in new[] { -2.1f, 2.1f }) {                          // tall belfry lights, a window at the foot
                c.Add(CathedralKit.Arch(1.25f, 0.4f, 0.8f), new Vector3(x + bx, 37.2f, -0.75f), Vector3.one).Box(new Vector3(x + bx + 1.45f, 33.6f, -0.75f), new Vector3(0.4f, 7.2f, 0.8f)).Box(new Vector3(x + bx - 1.45f, 33.6f, -0.75f), new Vector3(0.4f, 7.2f, 0.8f));
                s.Box(new Vector3(x + bx, 34.4f, -0.72f), new Vector3(2.5f, 8.6f, 0.1f));
                windows.Add(CathedralKit.Window(transform, new Vector3(x + bx, 21.2f, -0.75f), 2.5f, 9.4f, 3f + bx + k));
                c.Add(CathedralKit.Arch(1.25f, 0.35f, 0.7f), new Vector3(x + bx, 23.75f, -0.8f), Vector3.one);
            }
            windows.Add(CathedralKit.Window(transform, new Vector3(x, 6.4f, -0.75f), 3.4f, 9.6f, 11f + k));
            c.Add(CathedralKit.Arch(1.7f, 0.45f, 0.8f), new Vector3(x, 8.3f, -0.8f), Vector3.one);
            // the side aisles disappearing into the dark, flying buttresses over them
            w.Box(new Vector3(k * 24f, 8f, 20f), new Vector3(13f, 16f, 34f));
            for (int i = 0; i < 4; i++) { c.Pinnacle(new Vector3(k * 30.6f, 0f, 6f + i * 9f), 1.8f, 27f); c.Box(new Vector3(k * 24.5f, 21.5f, 6f + i * 9f), new Vector3(13.5f, 1f, 0.9f), new Vector3(0f, 0f, k * -33f)); }
        }
        w.Box(new Vector3(0f, 14f, 26f), new Vector3(17f, 28f, 44f));
        s.Add(CathedralKit.Gable(9.6f, 11f, 44f), new Vector3(0f, 27.6f, 25f), Vector3.one);
        for (int i = 0; i < 5; i++) w.Box(new Vector3(0f, -0.1f - 0.2f * i, -2.2f - 0.55f * i), new Vector3(13f + i * 1.1f, 0.2f, 6f));     // steps
        w.Build(transform, wall, "Walls");
        c.Build(transform, carved, "Carving");
        s.Build(transform, slate, "Roofs");

        rose = CathedralKit.Window(transform, new Vector3(0f, 21.4f, -0.12f), 8.6f, 8.6f, 5f, default, true);
        rose.SetFloat("_Power", 0f);
        foreach (Material m in windows) { m.SetFloat("_Power", 0f); lit.Add(0f); }
        for (int i = 0; i <= 8; i++) {                                              // the fire that will stand round the broken door
            float a = Mathf.Lerp(-1f, 1f, i / 8f), x = a * (DoorHalf + 1.2f), y = Mathf.Abs(a) > 0.9f ? 0f : DoorSpring * 0.6f + CathedralKit.ArchAt(a * DoorHalf, DoorHalf) * 1.1f;
            ring.Add(CathedralKit.Flame(transform, new Vector3(x, y, -1.7f), 4.6f, 8.5f, 0f, 1.3f, 0.8f));
        }

        // the doors, and the light that waits behind them
        light = Mats.Unlit(Color.white);
        light = new Material(light);
        light.SetColor("_BaseColor", Color.black);
        GameObject glow = ModelKit.MeshPart(transform, WorldMeshes.Quad(), new Vector3(0f, 5f, 2.3f), new Vector3(8f, 12f, 1f), light, default, "Inside");
        CathedralKit.Plain(glow);
        leftLeaf = Leaf(-1);
        rightLeaf = Leaf(1);

        Ground();
        night = MusicianKit.NewMat("Night");
        night.SetFloat("_Aspect", 2.4f);
        night.SetVector("_Moon", new Vector4(0.385f, 0.01f, 0.075f, 1.35f));
        CathedralKit.Quad(transform, "Night", new Vector3(0f, 100f, 200f), new Vector2(1100f, 460f), night);
    }

    Transform Leaf(int side) {
        Transform hinge = EmpressKit.Pivot("Door", transform, new Vector3(side * DoorHalf, 0f, 0.75f));
        Material oak = CathedralKit.Stone(Kind.Wood, CathedralKit.Oak * 0.8f, true), iron = CathedralKit.Stone(Kind.Metal, CathedralKit.Iron, true, 0.8f);
        Mason m = new Mason(), b = new Mason();
        const int N = 6;
        for (int i = 0; i < N; i++) {                                              // planks under the arch
            float w = DoorHalf / N, x = DoorHalf - (i + 0.5f) * w, h = DoorSpring + CathedralKit.ArchAt(x, DoorHalf);
            m.Box(new Vector3(side * (x - DoorHalf), h * 0.5f, 0f), new Vector3(w * 0.94f, h, 0.22f));
        }
        foreach (float y in new[] { 1f, 2.7f, 4.4f }) b.Box(new Vector3(-side * DoorHalf * 0.48f, y, -0.14f), new Vector3(DoorHalf * 0.9f, 0.16f, 0.06f));
        b.Add(WorldMeshes.Frustum(10, 0.24f, 0.24f, 0.07f), new Vector3(-side * (DoorHalf - 0.42f), 2f, -0.15f), Vector3.one, new Vector3(-90f, 0f, 0f));
        m.Build(hinge, oak, "Planks");
        b.Build(hinge, iron, "Iron");
        return hinge;
    }

    void Ground() {
        Material earth = CathedralKit.Stone(Kind.Plain, new Color(0.075f, 0.085f, 0.095f), false, 0.05f, 0f), path = CathedralKit.Stone(Kind.Wall, new Color(0.24f, 0.25f, 0.3f), false, 0.5f, 0f);
        Material grave = CathedralKit.Stone(Kind.Carved, new Color(0.3f, 0.31f, 0.35f), false, 0.2f, 0f), bark = CathedralKit.Stone(Kind.Plain, new Color(0.02f, 0.02f, 0.025f), false, 0.1f, 0f), iron = CathedralKit.Stone(Kind.Metal, CathedralKit.Iron * 0.6f, false, 0.6f, 0f);
        new Mason().Box(new Vector3(0f, -1.4f, -20f), new Vector3(260f, 1f, 130f)).Build(transform, earth, "Earth");
        new Mason().Box(new Vector3(0f, -0.93f, -28f), new Vector3(5.4f, 0.14f, 50f)).Build(transform, path, "Path");
        Mason g = new Mason(), b = new Mason(), l = new Mason();
        Random.State keep = Random.state;
        Random.InitState(77);
        for (int i = 0; i < 46; i++) {
            float x = (i % 2 == 0 ? -1f : 1f) * Random.Range(5.2f, 30f), z = Random.Range(-40f, -7f), h = Random.Range(0.8f, 1.7f), lean = Random.Range(-11f, 11f);
            if (i % 3 == 0) g.Box(new Vector3(x, -0.9f + h * 0.7f, z), new Vector3(0.22f, h * 1.4f, 0.2f), new Vector3(0f, 0f, lean)).Box(new Vector3(x, -0.9f + h, z), new Vector3(0.9f, 0.22f, 0.2f), new Vector3(0f, 0f, lean));
            else { g.Box(new Vector3(x, -0.9f + h * 0.4f, z), new Vector3(0.95f, h * 0.8f, 0.25f), new Vector3(Random.Range(-6f, 6f), 0f, lean)); g.Add(WorldMeshes.Frustum(12, 0.475f, 0.475f, 0.25f), new Vector3(x, -0.9f + h * 0.8f, z + 0.125f), Vector3.one, new Vector3(-90f, 0f, 0f)); }
        }
        foreach (Vector3 at in new[] { new Vector3(-11f, -1f, -24f), new Vector3(13.5f, -1f, -17f), new Vector3(-24f, -1f, -13f), new Vector3(25f, -1f, -30f) }) Tree(b, at, 0f, 0.42f, 3.4f, 5);
        Random.state = keep;
        for (int i = 0; i < 3; i++) for (int k = -1; k <= 1; k += 2) {              // lanterns along the path
            Vector3 p = new Vector3(k * 3.7f, -0.9f, -9f - i * 8.5f);
            l.Post(p, 0.09f, 0.06f, 2.7f, 6).Box(p + Vector3.up * 2.75f, new Vector3(0.42f, 0.06f, 0.42f)).Box(p + Vector3.up * 3.35f, new Vector3(0.5f, 0.08f, 0.5f));
            CathedralKit.Flame(transform, p + Vector3.up * 2.76f, 0.5f, 0.75f, 0.8f, 1f, 0f);
        }
        g.Build(transform, grave, "Graves");
        b.Build(transform, bark, "Trees");
        l.Build(transform, iron, "Lanterns");

        Material feather = CathedralKit.Stone(Kind.Plain, new Color(0.004f, 0.004f, 0.006f), true, 0f, 0f, default, true);
        for (int i = 0; i < 26; i++) {                                             // crows on the ridge and the arches
            Transform c = EmpressKit.Pivot("Crow", transform, new Vector3(Random.Range(-17f, 17f), Random.Range(27f, 43f), -1.6f));
            for (int k = -1; k <= 1; k += 2) ModelKit.MeshPart(EmpressKit.Pivot("Wing", c, Vector3.zero), WorldMeshes.Pyramid(0.42f, 0.16f, 0.03f), new Vector3(k * 0.4f, 0f, 0f), Vector3.one, feather);
            c.localScale = Vector3.one * Random.Range(1f, 1.8f);
            CathedralKit.Plain(c.gameObject);
            crows.Add(c);
            crowDir.Add(new Vector3(Random.Range(-9f, 9f), Random.Range(3f, 9f), Random.Range(-16f, -5f)));
        }
    }

    static void Tree(Mason m, Vector3 at, float lean, float r, float length, int depth) {
        Vector3 dir = Quaternion.Euler(0f, 0f, lean) * Vector3.up;
        m.Post(at, r, r * 0.66f, length, 5, new Vector3(0f, 0f, lean));
        if (depth == 0) return;
        for (int k = -1; k <= 1; k += 2) Tree(m, at + dir * length * 0.97f, lean + k * Random.Range(16f, 46f), r * 0.64f, length * Random.Range(0.6f, 0.85f), depth - 1);
    }

    // The next window wakes (with a note of the piano).
    public bool Wake() {
        if (woken >= windows.Count) return false;
        lit[woken] = 1f;
        Vector3 at = transform.localPosition + new Vector3(woken % 5 == 4 ? (woken < 5 ? -13.4f : 13.4f) : 0f, 0f, 0f);
        woken++;
        return true;
    }
    public void WakeRose() { roseWanted = 1f; }
    public void Blood(float k) { blood = k; }
    // Something hits the doors from inside.
    public void Knock(float power) { knock = power; knockAt = Time.unscaledTime; }
    public bool Broken => gone > 0f;

    // ...and goes through them.
    public void BlowDoors() {
        if (gone > 0f) return;
        gone = 0.001f;
        leftLeaf.gameObject.SetActive(false);
        rightLeaf.gameObject.SetActive(false);
        for (int i = 0; i < 46; i++)
            Flying.Throw(transform, new Vector3(Random.Range(-DoorHalf, DoorHalf), Random.Range(0.4f, 8f), -0.4f), new Vector3(Random.Range(-9f, 9f), Random.Range(1f, 12f), Random.Range(-46f, -12f)), Flying.What.Plank, Random.Range(0.5f, 1.15f));
        CathedralFx.Swarm(transform, new Vector3(0f, 4.5f, -1f), new Vector3(0f, 0.35f, -1f), 44, 26f);
    }
    public void Scare() { if (flying < 0f) flying = 0f; }
    public float Opening => Mathf.SmoothStep(0f, 1f, open);

    void Update() {
        float dt = TimeFX.Paused ? 0f : Time.unscaledDeltaTime;
        if (open > 0f) open = Mathf.MoveTowards(open, 1f, dt / 2.3f);
        float since = Time.unscaledTime - knockAt, bulge = knock * Mathf.Exp(-since * 7f) * Mathf.Cos(since * 34f), k = Opening;
        if (gone > 0f) gone = Mathf.MoveTowards(gone, 1f, dt * 1.4f);
        leftLeaf.localRotation = Quaternion.Euler(0f, 15f * bulge - 78f * k, 0f);                     // outwards, like a chest
        rightLeaf.localRotation = Quaternion.Euler(0f, -15f * bulge + 78f * k, 0f);
        float inside = Mathf.Max(gone > 0f ? 1f : 0f, knock * Mathf.Exp(-since * 2.2f), k);
        light.SetColor("_BaseColor", new Color(2.6f, 1.1f, 0.32f) * inside);
        for (int i = 0; i < windows.Count; i++) { lit[i] = Mathf.MoveTowards(lit[i], lit[i] > 0f ? 0.5f : 0f, dt * 0.7f); windows[i].SetFloat("_Power", lit[i] * 2.6f); windows[i].SetFloat("_Fire", blood * 0.8f); }
        roseLit = Mathf.MoveTowards(roseLit, roseWanted, dt * 2.2f);
        rose.SetFloat("_Power", roseLit * (2f + 1.5f * blood));
        rose.SetFloat("_Fire", blood);
        rose.SetFloat("_Break", gone * 0.45f);
        foreach (Material m in ring) m.SetFloat("_Power", gone);
        night.SetFloat("_Blood", blood);
        night.SetFloat("_Red", blood * 0.75f);
        if (flying >= 0f) flying += dt;
        for (int i = 0; i < crows.Count; i++) {
            float own = flying - i * 0.035f, flap = own > 0f ? Mathf.Sin(own * 21f + i) * 48f : 12f;
            if (own > 0f) crows[i].localPosition += (crowDir[i] + Vector3.up * 2f * own) * dt;
            crows[i].GetChild(0).localRotation = Quaternion.Euler(0f, 0f, -flap);
            crows[i].GetChild(1).localRotation = Quaternion.Euler(0f, 0f, flap);
        }
    }

    void OnDestroy() { foreach (Material m in windows) Destroy(m); foreach (Material m in ring) Destroy(m); Destroy(rose); Destroy(light); Destroy(night); }
}

// The nave the visitor walks up: two rows of piers, pointed vaults, windows, candles that light themselves along his way,
// and at the far end the organ. Runs along +z from the doors at z = 0.
public class CathedralNave : MonoBehaviour {
    public const float Length = 84f, Half = 8f;
    const float Bay = 9f, PierHeight = 13f;

    class Candle { public Material flame; public float z, wanted, power; }
    readonly List<Candle> candles = new List<Candle>();
    readonly List<Material> glass = new List<Material>(), shafts = new List<Material>();
    readonly List<Candle> towers = new List<Candle>();
    Transform left, right;
    float shut = 1f, shutWanted, glassPower = 0.25f;
    int struck;
    Material sealing;
    Material outside;

    public static CathedralNave Build(Transform stage, Vector3 at) {
        Transform t = EmpressKit.Pivot("Nave", stage, at);
        CathedralNave n = t.gameObject.AddComponent<CathedralNave>();
        n.Raise();
        return n;
    }

    void Raise() {
        Material wall = CathedralKit.Stone(Kind.Wall, CathedralKit.Ashlar), carved = CathedralKit.Stone(Kind.Carved, CathedralKit.Pale), floor = CathedralKit.Stone(Kind.Floor, new Color(0.5f, 0.48f, 0.52f), false, 0.7f), iron = CathedralKit.Stone(Kind.Metal, CathedralKit.Brass, false, 0.8f), oak = CathedralKit.Stone(Kind.Wood, CathedralKit.Oak);
        Material carpet = CathedralKit.Stone(Kind.Plain, new Color(0.23f, 0.012f, 0.03f), false, 0.05f, 0f);
        Mason w = new Mason(), c = new Mason(), m = new Mason(), o = new Mason();
        c.smooth = 45f;
        int bays = Mathf.CeilToInt((Length - 18f) / Bay);
        for (int i = 0; i <= bays; i++) {
            float z = i * Bay;
            for (int k = -1; k <= 1; k += 2) {
                c.Pier(new Vector3(k * Half, 0f, z), 0.85f, PierHeight);
                c.Post(new Vector3(k * (Half - 0.2f), PierHeight, z), 0.34f, 0.3f, 7f, 6);
                // half of a vault rib: from the capital up to the ridge
                Vector3 p = new Vector3(k * (Half - 0.2f), 20f, z);
                for (int s = 1; s <= 8; s++) {
                    float a = s / 8f; Vector3 q = new Vector3(k * (Half - 0.2f) * (1f - a), 20f + CathedralKit.ArchAt((Half - 0.2f) * (1f - a), Half) * 0.8f, z);
                    c.Add(WorldMeshes.Frustum(6, 0.3f, 0.3f, (q - p).magnitude), p, Vector3.one, Quaternion.FromToRotation(Vector3.up, q - p).eulerAngles);
                    p = q;
                }
                if (i == bays) continue;
                float mid = z + Bay * 0.5f;
                // arcade, triforium, window
                c.Add(CathedralKit.Arch(Bay * 0.5f - 0.95f, 0.7f, 1.5f), new Vector3(k * Half, 8.4f, mid), Vector3.one, new Vector3(0f, 90f, 0f));
                w.Add(CathedralKit.Spandrel(Bay * 0.5f, Bay * 0.5f - 0.95f, 8.6f, 1.1f), new Vector3(k * Half, 8.4f, mid), Vector3.one, new Vector3(0f, 90f, 0f));
                c.Box(new Vector3(k * (Half - 0.6f), 16.9f, mid), new Vector3(0.5f, 0.35f, Bay));
                w.Box(new Vector3(k * (Half + 8f), 7f, mid), new Vector3(1f, 14f, Bay)).Box(new Vector3(k * (Half + 0.2f), 22.5f, mid), new Vector3(0.8f, 11.2f, Bay));
                glass.Add(CathedralKit.Window(transform, new Vector3(k * (Half + 7.4f), 6.6f, mid), 4.4f, 10f, i * 3.1f + k, new Vector3(0f, k * 90f, 0f)));
                glass.Add(CathedralKit.Window(transform, new Vector3(k * (Half - 0.25f), 22.6f, mid), 4.6f, 9.4f, i * 2.3f + k + 20f, new Vector3(0f, k * 90f, 0f)));
                if (k > 0) {                                                                                // moonlight from the right
                    Material sh = MusicianKit.NewMat("Shaft");
                    sh.SetColor("_Color", new Color(0.1f, 0.14f, 0.3f));
                    sh.SetFloat("_Seed", i * 4.1f);
                    CathedralKit.Quad(transform, "Moonlight", new Vector3(1.6f, 11.5f, mid), new Vector2(3.4f, 27f), sh, new Vector3(0f, 0f, 0f));
                    transform.GetChild(transform.childCount - 1).localRotation = Quaternion.Euler(0f, 24f, -32f);
                    shafts.Add(sh);
                }
                for (int r = 0; r < 3; r++) {                                                               // pews
                    float pz = z + 2.2f + r * 2.3f, px = k * 4.6f;
                    if (pz > Length - 26f) continue;
                    o.Box(new Vector3(px, 0.5f, pz), new Vector3(4.2f, 0.1f, 0.6f)).Box(new Vector3(px, 0.85f, pz + 0.32f), new Vector3(4.2f, 0.75f, 0.08f));
                    o.Box(new Vector3(px - 2.05f, 0.6f, pz + 0.05f), new Vector3(0.12f, 1.2f, 0.75f)).Box(new Vector3(px + 2.05f, 0.6f, pz + 0.05f), new Vector3(0.12f, 1.2f, 0.75f));
                }
            }
            foreach (float side in new[] { -1f, 1f }) Stand(m, new Vector3(side * 2.15f, 0f, z + 1.2f));
        }
        // the vault's shell, the floor, the wall with the doors
        Mason v = new Mason();
        for (int k = -1; k <= 1; k += 2) {
            Vector2 p = new Vector2(k * Half, 20.2f);
            for (int s = 1; s <= 8; s++) {
                float a = s / 8f; Vector2 q = new Vector2(k * Half * (1f - a), 20.2f + CathedralKit.ArchAt(Half * (1f - a), Half) * 0.82f), d = q - p;
                v.Box(new Vector3((p.x + q.x) * 0.5f, (p.y + q.y) * 0.5f + 0.2f, Length * 0.5f - 6f), new Vector3(d.magnitude + 0.1f, 0.3f, Length), new Vector3(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg));
                p = q;
            }
        }
        v.Build(transform, CathedralKit.Stone(Kind.Carved, new Color(0.3f, 0.31f, 0.4f)), "Vault");
        new Mason().Box(new Vector3(0f, -0.25f, Length * 0.5f), new Vector3(60f, 0.5f, Length + 30f)).Build(transform, floor, "Floor");
        new Mason().Box(new Vector3(0f, 0.01f, Length * 0.5f - 12f), new Vector3(2.6f, 0.03f, Length - 24f)).Build(transform, carpet, "Carpet");
        w.Add(CathedralKit.Spandrel(Half + 9f, CathedralFront.DoorHalf, 26f, 1.2f), new Vector3(0f, CathedralFront.DoorSpring, -0.6f), Vector3.one);
        for (int k = -1; k <= 1; k += 2) w.Box(new Vector3(k * 9.85f, CathedralFront.DoorSpring * 0.5f, -0.6f), new Vector3(14.3f, CathedralFront.DoorSpring, 1.2f));
        w.Box(new Vector3(0f, 22f, Length + 16f), new Vector3(90f, 60f, 1.5f)).Box(new Vector3(-27f, 22f, Length - 4f), new Vector3(1.5f, 60f, 42f)).Box(new Vector3(27f, 22f, Length - 4f), new Vector3(1.5f, 60f, 42f)).Box(new Vector3(0f, 44f, Length - 2f), new Vector3(60f, 1.5f, 40f));   // the choir round the organ
        w.Build(transform, wall, "Walls");
        c.Build(transform, carved, "Carving");
        m.Build(transform, iron, "Candlesticks");
        o.Build(transform, oak, "Pews");
        left = Leaf(-1);
        right = Leaf(1);
        left.gameObject.SetActive(false);                                  // they lie in pieces outside
        right.gameObject.SetActive(false);
        for (int i = 0; i < 7; i++) for (int k = -1; k <= 1; k += 2) towers.Add(new Candle { flame = CathedralKit.Flame(transform, new Vector3(k * 5.9f, -0.4f, 9f + i * 9f), 4.4f, 13f, 0f, 1.5f, 0.6f), z = 9f + i * 9f });
        sealing = CathedralKit.Flame(transform, new Vector3(0f, -0.5f, 1.4f), 17f, 15f, 0f, 4f, 0.8f);
        outside = new Material(Mats.Unlit(Color.white));
        outside.SetColor("_BaseColor", new Color(0.12f, 0.18f, 0.42f));
        CathedralKit.Plain(ModelKit.MeshPart(transform, WorldMeshes.Quad(), new Vector3(0f, 5f, -3f), new Vector3(16f, 14f, 1f), outside, new Vector3(0f, 180f, 0f), "The night outside"));
    }

    Transform Leaf(int side) {
        Transform hinge = EmpressKit.Pivot("Door", transform, new Vector3(side * CathedralFront.DoorHalf, 0f, -0.1f));
        new Mason().Box(new Vector3(-side * CathedralFront.DoorHalf * 0.5f, 4.4f, 0f), new Vector3(CathedralFront.DoorHalf, 8.8f, 0.2f)).Build(hinge, CathedralKit.Stone(Kind.Wood, CathedralKit.Oak, true), "Planks");
        return hinge;
    }

    void Stand(Mason m, Vector3 at) {
        m.Post(at, 0.24f, 0.2f, 0.08f, 8).Post(at, 0.045f, 0.035f, 1.5f, 6).Box(at + Vector3.up * 1.5f, new Vector3(0.62f, 0.05f, 0.08f));
        for (int k = -1; k <= 1; k++) m.Post(at + new Vector3(k * 0.27f, 1.5f, 0f), 0.035f, 0.032f, 0.24f, 6);
        Material f = CathedralKit.Flame(transform, at + Vector3.up * 1.7f, 1.05f, 0.62f, 0f, 2.4f, 0f);
        candles.Add(new Candle { flame = f, z = at.z });
    }

    // All candles up to `z` burn.
    public void LightTo(float z) { foreach (Candle c in candles) if (c.z <= z) c.wanted = 0.85f; }
    public void BlowOut() {
        foreach (Candle c in candles) { c.wanted = 0f; c.power = 0f; }
        foreach (Candle c in towers) { c.wanted = 0f; c.power = 0f; }
        sealing.SetFloat("_Power", 0f);
        shutWanted = shut = 0f;
        glassPower = 0.06f;
    }
    // A pair of columns of fire shoots up, further in with every call. Returns where (z), -1 when all burn.
    public float Strike() {
        if (struck >= towers.Count / 2) return -1f;
        for (int k = 0; k < 2; k++) { towers[struck * 2 + k].wanted = 0.55f; towers[struck * 2 + k].power = 1.25f; }
        glassPower = Mathf.Min(1.1f, glassPower + 0.16f);
        return towers[struck++ * 2].z;
    }
    public void Flare() { foreach (Candle c in towers) if (c.wanted > 0f) c.power = 1.3f; }
    // Fire shuts the way back.
    public void Seal() { shutWanted = 1f; }
    public float LastLit { get { float z = 0f; foreach (Candle c in candles) if (c.wanted > 0f) z = Mathf.Max(z, c.z); return z; } }
    public bool Shut => shut >= 1f;

    void Update() {
        float dt = TimeFX.Paused ? 0f : Time.unscaledDeltaTime;
        shut = Mathf.MoveTowards(shut, shutWanted, dt * 5f);
        left.localRotation = Quaternion.Euler(0f, 80f * (1f - shut), 0f);
        right.localRotation = Quaternion.Euler(0f, -80f * (1f - shut), 0f);
        foreach (Candle c in candles) {
            c.power = Mathf.MoveTowards(c.power, c.wanted, dt * 3f);
            c.flame.SetFloat("_Power", c.power);
        }
        foreach (Candle c in towers) { c.power = Mathf.MoveTowards(c.power, c.wanted, dt * 1.1f); c.flame.SetFloat("_Power", c.power); }
        if (shutWanted > 0f) sealing.SetFloat("_Power", shut);
        foreach (Material g in glass) g.SetFloat("_Power", glassPower);
    }

    void Start() { shut = 0f; }

    void OnDestroy() { foreach (Candle c in candles) Destroy(c.flame); foreach (Candle c in towers) Destroy(c.flame); Destroy(sealing); foreach (Material g in glass) Destroy(g); foreach (Material s in shafts) Destroy(s); Destroy(outside); }
}
