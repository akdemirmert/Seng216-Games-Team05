using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Kind = CathedralKit.Kind;
using Random = UnityEngine.Random;

// The Musician's battlefield after the concert: the stage of an opera house. The organ stands at the back of it, golden boxes run round it on both sides, the
// curtain is drawn back; the fortresses stand on two pieces of the stage, and between and before them is the pit, where an orchestra of ghosts plays on.
public class OperaStage : Battleground {
    const float Front = IslandBuilder.Front, Back = IslandBuilder.Back, Pit = -13f, Mist = World.WaterY - 1.2f, Rail = -20f, Wall = 112f;
    const float From = 38f, To = 104f, Bays = 11f;                                           // the boxes: along a bow round (0, 34), in degrees from the organ
    enum Dress { Panels, Coffers, Moulding, Damask, Velvet, Glass }

    class Page { public Transform t; public Vector3 at, v, spin; }
    class Player { public Figures.Guest guest; public float shift; }

    static readonly Dictionary<Mesh, Mesh> coarse = new Dictionary<Mesh, Mesh>();
    static readonly Color Gold = new Color(0.95f, 0.62f, 0.22f), Wine = new Color(0.3f, 0.012f, 0.03f), Warm = new Color(1f, 0.6f, 0.26f), Cold = new Color(0.3f, 0.62f, 1.5f);

    readonly Vector4[] lampAt = new Vector4[8], lampCol = new Vector4[8];
    readonly List<Page> pages = new List<Page>();
    readonly List<Player> players = new List<Player>();
    readonly List<Transform> hanging = new List<Transform>();
    readonly MeshBuilder lights = new MeshBuilder();                                          // every candle and lamp of the house
    CathedralOrgan organ;
    Material lamps, warmLight, mist, gold, wood;
    RenderTexture hall;
    float floor, fuse, again = 4f;

    public override string Fate => "Fell into the orchestra pit";
    public override SoundId Swallowed => SoundId.MagicCast;

    protected override ArenaPalette Light() {
        Color C(float r, float g, float b) { return new Color(r, g, b); }
        return new ArenaPalette {
            theme = ArenaTheme.Asgard, night = true, look = "_opera",
            zenith = C(0.03f, 0.012f, 0.02f), horizon = C(0.09f, 0.03f, 0.035f), belowHorizon = C(0.04f, 0.03f, 0.07f), haze = C(0.08f, 0.02f, 0.03f), fogDensity = 0f,
            light = C(1f, 0.9f, 0.76f), lightIntensity = 1.25f, lightEuler = new Vector3(46f, 28f, 0f), shadowStrength = 0.7f,
            ambientSky = C(0.4f, 0.33f, 0.34f), ambientEquator = C(0.44f, 0.31f, 0.27f), ambientGround = C(0.2f, 0.26f, 0.5f), reflections = 0.35f,
            top = C(0.42f, 0.2f, 0.1f), topDetail = C(0.5f, 0.26f, 0.13f), soil = C(0.6f, 0.4f, 0.16f), rock = C(0.4f, 0.2f, 0.12f), rockDark = C(0.2f, 0.09f, 0.06f), rockLight = C(0.5f, 0.3f, 0.18f), vein = C(0.8f, 0.55f, 0.2f),
            bloom = 0.75f, bloomThreshold = 1f, exposure = 0.05f, contrast = 16f, saturation = 8f, temperature = 4f, vignette = 0.34f, bloomTint = C(1f, 0.88f, 0.74f),
        };
    }

    // ------------------------------------------------------------------ shapes
    static Mesh Sheet(int nu, int nv, Func<float, float, Vector3> at, Func<float, float, Vector2> uv, Func<float, float, float> open = null) {
        MeshBuilder b = new MeshBuilder();
        for (int j = 0; j <= nv; j++)
            for (int i = 0; i <= nu; i++) { float u = i / (float)nu, v = j / (float)nv; b.Vertex(at(u, v), uv(u, v), new Color(open == null ? 1f : open(u, v), 1f, 1f)); }
        for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++) { int k = j * (nu + 1) + i; b.Quad(k, k + nu + 1, k + nu + 2, k + 1); }
        return b.ToMesh("Sheet");
    }

    Material Cloth(Dress kind, Color ground, float aspect = 1f, float sway = 0f, float glow = 0f) {
        Material m = Own(MusicianKit.NewMat("Opera"));
        m.SetFloat("_Kind", (float)kind);
        m.SetColor("_Ground", ground);
        m.SetColor("_Gold", Gold);
        m.SetFloat("_Aspect", aspect);
        m.SetFloat("_Sway", sway);
        m.SetFloat("_Glow", glow);
        return m;
    }

    void Lit(Vector3 at, float size, Color c) {
        float h = size * 0.5f;
        c.a = Random.value;
        lights.Quad(lights.Vertex(at + new Vector3(-h, -h), Vector2.zero, c), lights.Vertex(at + new Vector3(-h, h), Vector2.up, c), lights.Vertex(at + new Vector3(h, h), Vector2.one, c), lights.Vertex(at + new Vector3(h, -h), Vector2.right, c));
    }

    // ------------------------------------------------------------------ the two pieces of the stage
    protected override void Ground(ArenaPalette p) {
        wood = CathedralKit.Stone(Kind.Wood, CathedralKit.Oak);
        gold = CathedralKit.Stone(Kind.Metal, CathedralKit.Brass, false, 0.9f, 0f);
        lamps = Own(MusicianKit.NewMat("Lights"));
        Tops(p, IslandBuilder.Bottom + 60f, top => null, false);
        Material boards = Own(new Material(Mats.LitTex(Planks(), Color.white, 0.62f)));
        boards.SetTextureScale("_BaseMap", Vector2.one / 8f);
        foreach (MeshRenderer r in GetComponentsInChildren<MeshRenderer>()) if (r.name == "Top") r.sharedMaterial = boards;

        Mason panels = new Mason(), edge = new Mason(), shells = new Mason { smooth = 60f };
        void Panel(Vector3 a, Vector3 b, float low, float top) {                             // from a to b, whole panels about as wide as they are high
            float n = Mathf.Max(1f, Mathf.Round((top - low) / 6.2f)), m = Mathf.Max(1f, Mathf.Round((b - a).magnitude / ((top - low) / n * 1.03f)));
            panels.Add(Sheet(1, 1, (u, v) => Vector3.Lerp(a, b, u) + Vector3.up * Mathf.Lerp(low, top, v), (u, v) => new Vector2(u * m, v * n)), Vector3.zero, Vector3.one);
        }
        void Podium(float x0, float x1, float left, float right, float low, float top) {     // how far down each side is open (NaN: not at all)
            Panel(new Vector3(x0, 0f, Front), new Vector3(x1, 0f, Front), low, top - 0.55f);
            if (left < top - 1f) Panel(new Vector3(x0, 0f, Back), new Vector3(x0, 0f, Front), left, top - 0.55f);
            if (right < top - 1f) Panel(new Vector3(x1, 0f, Front), new Vector3(x1, 0f, Back), right, top - 0.55f);
            Vector3[] way = { new Vector3(x0 - 0.1f, 0f, Back), new Vector3(x0 - 0.1f, 0f, Front - 0.1f), new Vector3(x1 + 0.1f, 0f, Front - 0.1f), new Vector3(x1 + 0.1f, 0f, Back) }, outward = { Vector3.left, Vector3.back, Vector3.right };
            for (int i = 0; i < 3; i++) {
                if (i == 0 && float.IsNaN(left) || i == 2 && float.IsNaN(right)) continue;
                Vector3 a = way[i], b = way[i + 1], o = outward[i];
                edge.Add(Sheet(1, 8, (u, v) => Vector3.Lerp(a, b, u) + o * (0.34f * Mathf.Sin(v * Mathf.PI)) + Vector3.up * (top - 0.3f - 0.34f * Mathf.Cos(v * Mathf.PI)), (u, v) => new Vector2(u * (b - a).magnitude, v)), Vector3.zero, Vector3.one);
            }
            float w = x1 - x0 - 2.8f, step = w / Mathf.Max(1f, Mathf.Round(w / 2.7f));
            for (float x = x0 + 1.4f; x < x1 - 0.8f; x += step) {                            // footlights in their shells
                shells.Add(WorldMeshes.Dome(10, 4, 0.42f), new Vector3(x, top + 0.02f, Front - 0.12f), new Vector3(1f, 0.9f, 0.6f));
                Lit(new Vector3(x, top + 0.25f, Front + 0.2f), 1.7f, Warm * 0.62f);
            }
        }
        floor = 99f;
        foreach (Piece q in pieces) {
            floor = Mathf.Min(floor, q.y - 0.06f);
            Podium(q.x0, q.x1, q.y - 12.95f, q.y - 12.95f, q.y - 12.95f, q.y);
            for (int i = q.first; i <= q.last; i++) {
                IslandSpec s = islands[i];
                float left = IslandBuilder.SideBase(islands, i, true), right = IslandBuilder.SideBase(islands, i, false);
                if (s.topY > q.y + 0.6f) Podium(s.xMin, s.xMax, left < q.y ? q.y : left, right < q.y ? q.y : right, q.y, s.topY);
            }
        }
        panels.Build(transform, Cloth(Dress.Panels, Wine * 0.55f, 1.03f), "Panels");
        edge.Build(transform, Cloth(Dress.Moulding, Wine), "Edges");
        shells.Build(transform, gold, "Shells");
    }

    static Texture2D planks;
    static Texture2D Planks() {
        if (planks != null) return planks;
        const int N = 512, Rows = 14;
        planks = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "Stage boards", anisoLevel = 8, filterMode = FilterMode.Trilinear };
        Color[] px = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++) {
                float v = y / (float)N * Rows, f = v - Mathf.Floor(v), u = x / (float)N;
                int row = (int)v;
                float cut = TexKit.Hash(row, 3, 7), end = Mathf.Repeat(u - cut, 1f), half = end < 0.5f ? 0f : 1f, joint = Mathf.Min(Mathf.Min(f, 1f - f) * 9f, Mathf.Min(Mathf.Repeat(end, 0.5f), 0.5f - Mathf.Repeat(end, 0.5f)) * 130f);
                float grain = TexKit.Fbm(u * 6f, v * 5f, 70, 11 + row, 4), tone = 0.72f + 0.42f * TexKit.Hash(row, (int)half, 5);
                px[y * N + x] = new Color(0.4f, 0.185f, 0.085f) * (tone * (0.7f + 0.6f * grain) * Mathf.Lerp(0.3f, 1f, Mathf.Clamp01(joint)));
                px[y * N + x].a = 1f;
            }
        planks.SetPixels(px);
        planks.Apply(true);
        return planks;
    }

    // ------------------------------------------------------------------ the house
    protected override void Around() {
        Transform far = EmpressKit.Pivot("House", transform, Vector3.zero);
        warmLight = Own(MusicianKit.NewMat("Shaft"));

        organ = CathedralOrgan.Build(far, (CathedralSong)song);
        organ.transform.localPosition = new Vector3(0f, floor - 3.6f, 85f);
        organ.transform.Find("Musician").gameObject.SetActive(false);                       // he stands in his fortress
        organ.burn = 0.42f;

        Shell(far);
        for (int side = -1; side <= 1; side += 2) { Boxes(far, side); Curtain(side); }
        Valance();
        Orchestra();
        Stalls();
        Chandelier(far, new Vector3(-31f, floor + 25f, 42f), 7.4f);
        Chandelier(far, new Vector3(31f, floor + 25f, 42f), 7.4f);
        Chandelier(far, new Vector3(-21f, floor + 32f, 76f), 5.6f);
        Chandelier(far, new Vector3(21f, floor + 32f, 76f), 5.6f);

        for (int s = -1; s <= 1; s += 2) {                                                   // limelight from the flies
            CathedralKit.Quad(transform, "Limelight", new Vector3(s * 33f, floor + 24f, 10.5f), new Vector2(15f, 62f), warmLight, new Vector3(0f, 0f, s * -17f));
            CathedralKit.Quad(transform, "Limelight", new Vector3(s * 14f, floor + 24f, 11f), new Vector2(11f, 62f), warmLight, new Vector3(0f, 0f, s * 21f));
        }
        Material paper = Own(new Material(Mats.Unlit(new Color(0.8f, 0.68f, 0.5f))));
        for (int i = 0; i < 16; i++) {
            Page l = new Page { t = ModelKit.MeshPart(transform, MusicianKit.PageMesh, Vector3.zero, new Vector3(0.8f, 1.1f, 1f), paper, default, "Page").transform, at = new Vector3(Random.Range(-46f, 46f), Random.Range(-2f, 40f), Random.Range(12f, 40f)), spin = Random.insideUnitSphere * 90f };
            l.v = new Vector3(Random.Range(-0.6f, 0.6f), -Random.Range(0.7f, 1.6f), 0f);
            CathedralKit.Plain(l.t.gameObject);
            pages.Add(l);
        }
        CathedralKit.Plain(ModelKit.MeshPart(transform, lights.ToMesh("Lights"), Vector3.zero, Vector3.one, lamps, default, "Lights"));
        Shine();

        Material boards = Own(MusicianKit.NewMat("Boards"));
        hall = new RenderTexture(1024, 512, 24, RenderTextureFormat.ARGB32) { useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear, name = "Hall" };
        Picture(hall);
        boards.SetTexture("_Hall", hall);
        boards.SetVector("_Frame", new Vector4(0f, floor + 32f, 64f, 32f));
        boards.SetFloat("_Wall", 100f);
        ModelKit.MeshPart(transform, Sheet(1, 1, (u, v) => new Vector3(Mathf.Lerp(-90f, 90f, u), floor, Mathf.Lerp(Back, Wall, v)), (u, v) => Vector2.zero), Vector3.zero, Vector3.one, boards, default, "Stage");
        Plain("Stage");
    }

    void Plain(string name) { CathedralKit.Plain(transform.Find(name).gameObject); }

    // What the polished stage mirrors: the hall as it is seen from the front, taken when it opens and once more when everything is alight.
    void Picture(RenderTexture rt) {
        Camera cam = new GameObject("Hall camera").AddComponent<Camera>();
        cam.transform.position = new Vector3(0f, floor + 32f, 20f);
        cam.orthographic = true;
        cam.orthographicSize = 32f;
        cam.aspect = 2f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 140f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.enabled = false;
        UniversalRenderPipeline.SingleCameraRequest request = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
        rt.GenerateMips();
        Destroy(cam.gameObject);
    }

    // Walls, vault, the wall behind the organ, the great frame the curtain hangs in.
    void Shell(Transform far) {
        Material dark = Cloth(Dress.Damask, Wine * 0.42f), coffers = Cloth(Dress.Coffers, new Color(0.12f, 0.02f, 0.05f)), leaf = Cloth(Dress.Moulding, Wine), carved = CathedralKit.Stone(Kind.Carved, new Color(0.5f, 0.36f, 0.2f));
        new Mason().Add(Sheet(40, 24, (u, v) => new Vector3(-76f * Mathf.Cos(u * Mathf.PI), floor + 39f + 33f * Mathf.Sin(u * Mathf.PI), Mathf.Lerp(12f, Wall, v)), (u, v) => new Vector2(u * 16f, v * 15f)), Vector3.zero, Vector3.one).Build(far, coffers, "Vault");
        Mason walls = new Mason(), trim = new Mason { smooth = 50f }, ribs = new Mason();
        walls.Add(Sheet(1, 1, (u, v) => new Vector3(Mathf.Lerp(-120f, 120f, u), Mathf.Lerp(Pit, 90f, v), Wall), (u, v) => new Vector2(u * 240f, v * 103f)), Vector3.zero, Vector3.one);
        for (int s = -1; s <= 1; s += 2) walls.Add(Sheet(1, 1, (u, v) => new Vector3(s * 76f, Mathf.Lerp(Pit, floor + 40f, v), Mathf.Lerp(12f, Wall, u)), (u, v) => new Vector2(u * 100f, v * 53f)), Vector3.zero, Vector3.one);
        foreach (float z in new[] { 38f, 64f, 90f }) ribs.Add(Sheet(48, 4, (u, v) => new Vector3(-75.4f * Mathf.Cos(u * Mathf.PI), floor + 39f + 32.4f * Mathf.Sin(u * Mathf.PI) - 0.5f * Mathf.Sin(v * Mathf.PI), z + (v - 0.5f) * 3f), (u, v) => new Vector2(u * 170f, v)), Vector3.zero, Vector3.one);
        for (int s = -1; s <= 1; s += 2) {                                                   // the coloured windows on both sides of the organ
            float x = s * 34.5f;
            Material glass = Own(CathedralKit.Window(far, new Vector3(x, floor + 24f, Wall - 1.4f), 10f, 40f, 40f + s * 9.4f));
            glass.SetFloat("_Power", 1.15f);
            trim.Add(CathedralKit.Arch(5f, 1.1f, 2.4f), new Vector3(x, floor + 35.4f, Wall - 1f), Vector3.one);
            foreach (float e in new[] { -5.6f, 5.6f }) trim.Pier(new Vector3(x + e, floor, Wall - 1.2f), 0.75f, 35.4f, false);
        }
        trim.Build(far, carved, "Frames");
        Vector3 Open(float t) {                                                              // the opening of the stage, from its left foot over the top to the right one
            float a = t * Mathf.PI, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector3(-61f * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.42f), floor - 13f + 66f * Mathf.Pow(Mathf.Max(0f, s), 0.42f), 12.6f);
        }
        Vector3 Away(float t) { return (Open(t) - new Vector3(0f, floor + 8f, 12.6f)).normalized; }
        walls.Add(Sheet(60, 1, (u, v) => Open(u) + Away(u) * (2f + 320f * v), (u, v) => { Vector3 p = Open(u) + Away(u) * (2f + 320f * v); return new Vector2(p.x, p.y); }), Vector3.zero, Vector3.one);
        ribs.Add(Sheet(90, 6, (u, v) => Open(u) + Away(u) * (4.4f * v) + Vector3.back * (0.4f + 1.1f * Mathf.Sin(v * Mathf.PI)), (u, v) => new Vector2(u * 66f, v)), Vector3.zero, Vector3.one);
        walls.Build(far, dark, "Walls");
        ribs.Build(far, leaf, "Ribs");
        Mason steps = new Mason(), nose = new Mason();
        for (int i = 0; i < 4; i++) { steps.Box(new Vector3(0f, floor + 0.45f + i * 0.9f, 93f + i * 1.7f), new Vector3(62f - i * 3f, 0.9f, 32f)); nose.Box(new Vector3(0f, floor + 0.86f + i * 0.9f, 76.9f + i * 1.7f), new Vector3(62.2f - i * 3f, 0.14f, 0.24f)); }
        steps.Build(far, wood, "Steps");
        nose.Build(far, gold, "Step edges");
        new Mason().Add(Sheet(1, 1, (u, v) => new Vector3(Mathf.Lerp(-90f, 90f, u), floor - 6.2f * 2f * (1f - v), Back + 0.02f), (u, v) => new Vector2(u * 28f, v * 2f)), Vector3.zero, Vector3.one).Build(transform, Cloth(Dress.Panels, Wine * 0.4f, 6.43f / 6.2f), "Back of the pit");
    }

    static Vector3 Bow(int side, float degrees, float outwards, float y) { float a = degrees * Mathf.Deg2Rad; return new Vector3(side * (70f + outwards) * Mathf.Sin(a), y, 34f + (76f + outwards) * Mathf.Cos(a)); }

    // One side of the horseshoe: four tiers of boxes.
    void Boxes(Transform far, int side) {
        Mason panels = new Mason(), roll = new Mason(), leaf = new Mason(), inside = new Mason(), drapes = new Mason(), posts = new Mason { smooth = 60f };
        Func<float, float> A = u => Mathf.Lerp(From, To, u);
        const float Rise = 8.1f, Rail = 2.5f;
        Mesh Ring(float outwards, float y, float r, float stretch) { return Sheet(66, 8, (u, v) => Bow(side, A(u), outwards - r * Mathf.Sin(v * Mathf.PI), y - r * stretch * Mathf.Cos(v * Mathf.PI)), (u, v) => new Vector2(u * 84f, v)); }
        inside.Add(Sheet(44, 1, (u, v) => Bow(side, A(u), 0.3f, floor + 5.4f * v), (u, v) => new Vector2(u * 84f, v * 5.4f)), Vector3.zero, Vector3.one);
        for (int tier = 0; tier < 4; tier++) {
            float y = floor + 5.4f + tier * Rise, lean = 0.7f;
            panels.Add(Sheet(66, 6, (u, v) => Bow(side, A(u), -lean * Mathf.Sin(v * Mathf.PI * 0.8f), y + Rail * v), (u, v) => new Vector2(u * Bays, v)), Vector3.zero, Vector3.one);
            leaf.Add(Ring(0.1f, y - 0.25f, 0.55f, 0.9f), Vector3.zero, Vector3.one);
            roll.Add(Ring(-0.2f, y + Rail + 0.1f, 0.42f, 0.6f), Vector3.zero, Vector3.one);
            inside.Add(Sheet(44, 2, (u, v) => Bow(side, A(u), 4.6f, y + Rise * v), (u, v) => new Vector2(u * 90f, v * Rise), (u, v) => 0.35f + 0.65f * v), Vector3.zero, Vector3.one);
            inside.Add(Sheet(44, 1, (u, v) => Bow(side, A(u), 4.6f * v, y + Rise - 0.4f), (u, v) => new Vector2(u * 90f, v * 4.6f), (u, v) => 0.5f), Vector3.zero, Vector3.one);
            for (int i = 0; i <= Bays; i++) {
                float a = A(i / Bays), bay = (To - From) / Bays;
                posts.Post(Bow(side, a, 0f, y + Rail), 0.36f, 0.3f, Rise - Rail - 0.6f, 10).Post(Bow(side, a, 0f, y + Rise - 1.1f), 0.3f, 0.62f, 0.55f, 10).Post(Bow(side, a, 0f, y + Rail), 0.55f, 0.4f, 0.4f, 10);
                inside.Add(Sheet(1, 1, (u, v) => Bow(side, a, 0.35f + 4.3f * u, y + Rise * v), (u, v) => new Vector2(u * 4.3f, v * Rise), (u, v) => 0.45f), Vector3.zero, Vector3.one);
                Lit(Bow(side, a, -1.15f, y + 1.35f), 3.4f, Warm * 1.05f);
                if (i == (int)Bays) break;
                for (int s = 0; s < 2; s++)
                    drapes.Add(Sheet(10, 7, (u, v) => {
                        float wide = Mathf.Lerp(0.09f, 0.49f, Mathf.Pow(v, 1.7f)), k = s == 0 ? u * wide : 1f - u * wide;
                        return Bow(side, a + bay * k, 0.45f + 0.16f * Mathf.Sin(u * 22f), y + Rail - 0.2f + (Rise - Rail - 0.35f) * v);
                    }, (u, v) => new Vector2(1f - u, 3f + v * 5f)), Vector3.zero, Vector3.one);
                Lit(Bow(side, a + bay * 0.5f, 3.2f, y + Rise - 2.2f), 6.5f, new Color(1f, 0.36f, 0.14f) * 0.42f);
            }
        }
        float top = floor + 5.4f + 4f * Rise;
        leaf.Add(Ring(0.2f, top, 0.9f, 0.9f), Vector3.zero, Vector3.one);
        panels.Add(Sheet(66, 2, (u, v) => Bow(side, A(u), 0.2f, top + 0.8f + 2.6f * v), (u, v) => new Vector2(u * Bays, v)), Vector3.zero, Vector3.one);
        leaf.Add(Ring(0.2f, top + 3.7f, 0.5f, 0.8f), Vector3.zero, Vector3.one);
        panels.Build(far, Cloth(Dress.Panels, new Color(0.3f, 0.2f, 0.15f), 3f), "Parapets");
        roll.Build(far, Cloth(Dress.Damask, Wine), "Rests");
        leaf.Build(far, Cloth(Dress.Moulding, Wine), "Mouldings");
        inside.Build(far, Cloth(Dress.Damask, new Color(0.42f, 0.03f, 0.04f), 1f, 0f, 0.16f), "Boxes");
        drapes.Build(far, Cloth(Dress.Velvet, new Color(0.5f, 0.016f, 0.035f), 1f, 0f, 0.1f), "Drapes");
        posts.Build(far, gold, "Posts");
    }

    // ------------------------------------------------------------------ the curtain
    // One half of it, drawn back and tied to the side.
    void Curtain(int side) {
        const float Tie = 9.5f, High = 52f;
        float Inner(float y) { float k = (y - Tie) / (High - Tie); return y > Tie ? Mathf.Lerp(43f, 15f, Mathf.Pow(k, 1.55f)) : 43f - 2.6f * Mathf.Sin((Tie - y) / Tie * 1.7f); }
        Vector3 At(float u, float v) {
            float y = v * High, waist = Mathf.Exp(-Mathf.Pow((y - Tie) / 5f, 2f)), x = Mathf.Lerp(Inner(y), Mathf.Lerp(68f, 60f, waist), Mathf.Pow(u, 1f - 0.25f * waist));
            float fold = Mathf.Sin(u * 74f + 1.6f * Mathf.Sin(u * 9f)) + 0.35f * Mathf.Sin(u * 131f + 2f);
            return new Vector3(side * x, floor + y, 15.6f + fold * Mathf.Lerp(0.95f, 0.45f, waist) - 1.1f * waist);
        }
        Material velvet = Cloth(Dress.Velvet, new Color(0.62f, 0.014f, 0.035f), 1f, 1f, 0.03f);
        ModelKit.MeshPart(transform, Sheet(220, 40, At, (u, v) => new Vector2(u, v * High), (u, v) => Mathf.Lerp(0.42f, 1f, Mathf.InverseLerp(0.9f, -1f, Mathf.Sin(u * 74f + 1.6f * Mathf.Sin(u * 9f))))), Vector3.zero, Vector3.one, velvet, default, "Curtain " + side);
        Plain("Curtain " + side);
        new Mason().Add(Sheet(40, 6, (u, v) => { Vector3 p = At(u, Tie / High); return new Vector3(p.x, p.y + (v - 0.5f) * 1.5f - 1.2f * Mathf.Sin(u * Mathf.PI), 13.5f - 0.35f * Mathf.Sin(v * Mathf.PI)); }, (u, v) => new Vector2(u * 14f, v)), Vector3.zero, Vector3.one).Build(transform, Cloth(Dress.Moulding, Wine), "Cord");
        Mason tassel = new Mason { smooth = 60f };
        foreach (float x in new[] { 45.4f, 47.2f }) Tassel(tassel, new Vector3(side * x, floor + Tie - 0.6f - (x - 45f) * 0.5f, 13f), 1f);
        tassel.Build(transform, gold, "Tassels");
    }

    static void Tassel(Mason m, Vector3 at, float s) { m.Post(at + Vector3.down * 2.2f * s, 0.05f * s, 0.05f * s, 2.2f * s, 6).Add(MeshKit.Rock(0.42f * s, 0, 0f, 2), at + Vector3.down * 2.3f * s, Vector3.one).Post(at + Vector3.down * 4.6f * s, 0.62f * s, 0.3f * s, 2.1f * s, 14); }

    // The swags across the top.
    void Valance() {
        Mason cloth = new Mason(), tassels = new Mason { smooth = 60f };
        const int N = 7;
        const float Wide = 124f / N;
        float top = floor + 53f;
        for (int i = 0; i < N; i++) {
            float x0 = -62f + i * Wide;
            cloth.Add(Sheet(26, 26, (u, v) => {
                float hang = 1f - Mathf.Pow(Mathf.Abs(2f * u - 1f), 2.2f), y = v * (3.4f + 12.5f * hang);
                return new Vector3(x0 + Wide * u, top - y, 13.4f - 0.9f * hang * Mathf.Sin(v * 3f) - 0.42f * hang * Mathf.Sin(v * 34f));
            }, (u, v) => new Vector2(1f - v * 0.985f, 20f + u * 20f), (u, v) => Mathf.Lerp(0.55f, 1f, 0.5f + 0.5f * Mathf.Sin(v * 34f + 1.4f))), Vector3.zero, Vector3.one);
            if (i > 0) Tassel(tassels, new Vector3(x0, top - 3f, 12.4f), 1.7f);
        }
        cloth.Build(transform, Cloth(Dress.Velvet, new Color(0.62f, 0.014f, 0.035f), 1f, 0f, 0.03f), "Swags");
        tassels.Build(transform, gold, "Swag tassels");
    }

    // ------------------------------------------------------------------ the pit and its orchestra
    void Orchestra() {
        mist = Own(MusicianKit.NewMat("Mist"));
        Material veil = Own(MusicianKit.NewMat("Mist"));                                     // a thin one over the thick one
        veil.SetFloat("_Alpha", 0.4f);
        for (int i = 0; i < 2; i++) CathedralKit.Plain(ModelKit.MeshPart(transform, Sheet(1, 1, (u, v) => new Vector3(Mathf.Lerp(-150f, 150f, u), Mist + 0.6f * i, Mathf.Lerp(Rail - 0.6f, Back, v)), (u, v) => new Vector2(u, v)), Vector3.zero, Vector3.one, i == 0 ? mist : veil, default, "Mist"));
        float x0 = pieces[0].x0, x1 = pieces[pieces.Count - 1].x1, gap = 0f;
        foreach (Piece q in pieces) if (q.x1 < x1 - 0.1f) { gap = q.x1; break; }
        for (int i = 0; i < pieces.Count - 1; i++) if (Mathf.Abs(pieces[i].x1 + pieces[i + 1].x0) < Mathf.Abs(gap * 2f)) gap = (pieces[i].x1 + pieces[i + 1].x0) * 0.5f;
        if (pieces.Count == 2) gap = (pieces[0].x1 + pieces[1].x0) * 0.5f;

        Material[] ghosts = new Material[3];
        Color[] glow = { new Color(0.2f, 0.62f, 1.5f), new Color(0.42f, 0.4f, 1.7f), new Color(1.75f, 0.8f, 0.24f) };
        for (int i = 0; i < 3; i++) {
            Material m = ghosts[i] = Own(MusicianKit.NewMat("Ghost"));
            m.SetColor("_Color", glow[i]);
            m.SetColor("_Fill", glow[i] * 0.03f);
            m.SetFloat("_Show", 1f);
            m.SetFloat("_Foot", Mist - 0.7f);
            m.SetFloat("_Tall", 6f);
        }
        Mason stands = new Mason(), sheets = new Mason();
        for (int row = 0; row < 2; row++)
            for (int i = 0; i < 6; i++)
                for (int side = -1; side <= 1; side += 2) {
                    float x = side * (6.5f + i * 6.4f + row * 3.2f), z = -10f - row * 4.6f - 0.02f * Mathf.Abs(x);
                    if (row == 1 && i == 5) continue;
                    Play(CathedralPowers.Power.Paganini, new Vector3(x, Mist - 0.1f - row * 0.35f, z), 0.36f, ghosts[(i + row) % 2], i * 0.021f + row * 0.05f, side * 14f);
                    Vector3 stand = new Vector3(x - side * 1.6f, Mist, z - 1.9f);
                    stands.Post(stand + Vector3.down * 2f, 0.06f, 0.05f, 3.6f, 6).Box(stand + new Vector3(0f, 2f, 0.1f), new Vector3(1.5f, 0.95f, 0.08f), new Vector3(24f, 0f, 0f));
                    Lit(stand + new Vector3(0f, 2.65f, -0.1f), 1.9f, Warm * 0.75f);
                }
        Play(CathedralPowers.Power.Bach, new Vector3(gap, Mist + 0.5f, 5.2f), 0.6f, ghosts[2], 0f, 0f);                      // he conducts from between the two pieces
        stands.Build(transform, CathedralKit.Stone(Kind.Plain, new Color(0.03f, 0.025f, 0.03f), true, 0.5f, 0f), "Music stands");
    }

    void Play(CathedralPowers.Power who, Vector3 at, float scale, Material ghost, float shift, float turn) {
        Transform t = EmpressKit.Pivot("Ghost", transform, at, new Vector3(0f, turn, 0f));
        t.localScale = Vector3.one * scale;
        players.Add(new Player { guest = new Figures.Guest(who, t, ghost), shift = shift });
        foreach (MeshFilter f in t.GetComponentsInChildren<MeshFilter>()) f.sharedMesh = Coarse(f.sharedMesh);
        CathedralKit.Plain(t.gameObject);
    }

    // The same figure with a twentieth of its corners: these stand far away, and there are many of them.
    static Mesh Coarse(Mesh m) {
        if (coarse.TryGetValue(m, out Mesh c) && c != null) return c;
        const float Cell = 0.17f;
        Vector3[] v = m.vertices, n = m.normals;
        Color32[] col = m.colors32;
        int[] tri = m.triangles, to = new int[v.Length];
        Dictionary<Vector3Int, int> at = new Dictionary<Vector3Int, int>();
        List<Vector3> pos = new List<Vector3>(), nor = new List<Vector3>();
        List<Color32> tint = new List<Color32>();
        List<int> count = new List<int>(), left = new List<int>();
        for (int i = 0; i < v.Length; i++) {
            Vector3Int k = Vector3Int.RoundToInt(v[i] / Cell);
            if (!at.TryGetValue(k, out int j)) { at[k] = j = pos.Count; pos.Add(Vector3.zero); nor.Add(Vector3.zero); tint.Add(col[i]); count.Add(0); }
            pos[j] += v[i];
            nor[j] += n[i];
            count[j]++;
            to[i] = j;
        }
        for (int j = 0; j < pos.Count; j++) { pos[j] /= count[j]; nor[j] = nor[j].sqrMagnitude > 0.0001f ? nor[j].normalized : Vector3.up; }
        for (int i = 0; i < tri.Length; i += 3) { int a = to[tri[i]], b = to[tri[i + 1]], d = to[tri[i + 2]]; if (a != b && b != d && a != d) { left.Add(a); left.Add(b); left.Add(d); } }
        c = new Mesh { name = m.name + " coarse" };
        c.SetVertices(pos);
        c.SetNormals(nor);
        c.SetColors(tint);
        c.SetTriangles(left, 0);
        return coarse[m] = c;
    }

    // Rows of red chairs, their backs to us, and the rail that keeps the listeners out of the pit.
    void Stalls() {
        Mason seats = new Mason(), frames = new Mason { smooth = 40f }, rail = new Mason(), carpet = new Mason();
        carpet.Add(Sheet(1, 1, (u, v) => new Vector3(Mathf.Lerp(-300f, 300f, u), Pit, Mathf.Lerp(-150f, 13f, v)), (u, v) => new Vector2(u * 600f, v * 163f), (u, v) => 0.5f), Vector3.zero, Vector3.one);
        rail.Add(Sheet(1, 1, (u, v) => new Vector3(Mathf.Lerp(-150f, 150f, u), Mathf.Lerp(Pit, Mist + 0.5f, v), Rail - 0.6f), (u, v) => new Vector2(u * 26f, v)), Vector3.zero, Vector3.one);
        carpet.Add(Sheet(1, 8, (u, v) => new Vector3(Mathf.Lerp(-150f, 150f, u), Mist + 0.5f + 0.5f * Mathf.Sin(v * Mathf.PI), Rail - 0.6f + 0.7f * Mathf.Cos(v * Mathf.PI)), (u, v) => new Vector2(u * 300f, v)), Vector3.zero, Vector3.one);
        const float W = 1.45f, H = 3.9f;
        Vector2 Rim(float t) { float a = t * Mathf.PI, c = Mathf.Cos(a); return new Vector2(-W * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.5f), H * 0.62f + (H * 0.38f) * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a)), 0.6f)); }
        Mesh back = Sheet(12, 1, (u, v) => { Vector2 r = Rim(u); return new Vector3(r.x, Mathf.Lerp(0.6f, r.y, v), 0f); }, (u, v) => new Vector2(u * 3f, v * 4f), (u, v) => 0.35f + 0.65f * v);
        Mesh frame = Sheet(14, 6, (u, v) => { Vector2 r = Rim(u); float a = v * Mathf.PI * 2f; return new Vector3(r.x * (1f + 0.09f * Mathf.Cos(a)), r.y + 0.12f * Mathf.Cos(a), 0.16f * Mathf.Sin(a)); }, (u, v) => new Vector2(u * 8f, v));
        for (int row = 0; row < 11; row++)
            for (int i = -26; i <= 26; i++) {
                float x = (i + 0.5f * (row % 2)) * 3.25f;
                if (Mathf.Abs(x) < 2.4f) continue;                                          // the aisle
                Vector3 at = new Vector3(x, Pit - 0.4f + row * 0.1f, -24.5f - row * 4.4f + 0.0022f * x * x), turn = new Vector3(6f, -0.25f * x, 0f);
                seats.Add(back, at, Vector3.one, turn);
                frames.Add(frame, at, Vector3.one, turn);
            }
        seats.Build(transform, Cloth(Dress.Damask, new Color(0.34f, 0.014f, 0.03f)), "Seats");
        frames.Build(transform, Cloth(Dress.Moulding, Wine), "Seat frames");
        rail.Build(transform, Cloth(Dress.Panels, Wine * 0.5f, 2.2f), "Rail");
        carpet.Build(transform, Cloth(Dress.Damask, Wine * 0.6f), "Carpet");
    }

    // ------------------------------------------------------------------ chandeliers
    void Chandelier(Transform far, Vector3 at, float r) {
        Transform t = EmpressKit.Pivot("Chandelier", far, new Vector3(at.x, floor + 66f, at.z));       // it swings from the vault
        hanging.Add(t);
        float down = at.y - (floor + 66f);
        Mason metal = new Mason { smooth = 50f };
        MeshBuilder flames = new MeshBuilder(), glass = new MeshBuilder();
        Mesh Hoop(float radius, float thick, float y) { return Sheet(40, 6, (u, v) => { float a = u * Mathf.PI * 2f, b = v * Mathf.PI * 2f, q = radius + thick * Mathf.Cos(b); return new Vector3(Mathf.Cos(a) * q, y + thick * 1.6f * Mathf.Sin(b), Mathf.Sin(a) * q); }, (u, v) => new Vector2(u * 30f, v)); }
        metal.Post(new Vector3(0f, down + r * 1.3f, 0f), 0.09f, 0.09f, -down - r * 1.3f, 6).Post(new Vector3(0f, down - r * 0.2f, 0f), r * 0.07f, r * 0.05f, r * 1.5f, 10).Add(MeshKit.Rock(r * 0.13f, 0, 0f, 2), new Vector3(0f, down + r * 0.5f, 0f), Vector3.one).Add(MeshKit.Rock(r * 0.1f, 0, 0f, 2), new Vector3(0f, down + r * 1.05f, 0f), Vector3.one);
        void Bead(Vector3 p, float s) {
            Color id = new Color(1f, 1f, 1f);
            Vector2 uv = new Vector2(Random.value, 0f);
            Vector3[] c = { p + Vector3.up * s * 1.5f, p + Vector3.right * s, p + Vector3.forward * s, p + Vector3.left * s, p + Vector3.back * s, p + Vector3.down * s * 1.9f };
            for (int k = 1; k <= 4; k++) { int n = k % 4 + 1; glass.Triangle(glass.Vertex(c[0], uv, id), glass.Vertex(c[n], uv, id), glass.Vertex(c[k], uv, id)); glass.Triangle(glass.Vertex(c[5], uv, id), glass.Vertex(c[k], uv, id), glass.Vertex(c[n], uv, id)); }
        }
        void Candle(Vector3 p) {
            metal.Post(p, 0.1f, 0.3f, 0.3f, 8).Post(p + Vector3.up * 0.3f, 0.11f, 0.1f, 0.75f, 6);
            Color c = Warm * 1.05f;
            c.a = Random.value;
            Vector3 q = p + Vector3.up * 1.35f;
            const float S = 1.35f;
            flames.Quad(flames.Vertex(q + new Vector3(-S, -S), Vector2.zero, c), flames.Vertex(q + new Vector3(-S, S), Vector2.up, c), flames.Vertex(q + new Vector3(S, S), Vector2.one, c), flames.Vertex(q + new Vector3(S, -S), Vector2.right, c));
        }
        void Chain(Vector3 a, Vector3 b, float sag, int n, float s) { for (int i = 0; i <= n; i++) { float k = i / (float)n; Bead(Vector3.Lerp(a, b, k) + Vector3.down * sag * 4f * k * (1f - k), s * (0.75f + 0.5f * Mathf.Sin(k * Mathf.PI))); } }
        float[] radius = { 1f, 0.62f, 0.3f }, height = { 0f, 0.52f, 0.98f };
        int[] arms = { 16, 10, 6 };
        for (int k = 0; k < 3; k++) {
            metal.Add(Hoop(r * radius[k], 0.13f, down + r * height[k]), Vector3.zero, Vector3.one);
            for (int i = 0; i < arms[k]; i++) {
                float a = (i + 0.5f * (k % 2)) * Mathf.PI * 2f / arms[k], b = a + Mathf.PI * 2f / arms[k];
                Vector3 e = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r * radius[k] + Vector3.up * (down + r * height[k]), f = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * r * radius[k] + Vector3.up * (down + r * height[k]);
                Candle(e);
                Chain(e, f, r * 0.1f, 7, 0.13f);
                Chain(e, new Vector3(e.x * 0.12f, down + r * (height[k] + 0.5f), e.z * 0.12f), r * 0.14f, 14, 0.12f);
                if (k == 0) Chain(e, new Vector3(0f, down - r * 0.62f, 0f), r * 0.1f, 16, 0.13f);
                Bead(e + Vector3.down * 0.55f, 0.24f);
            }
        }
        Bead(new Vector3(0f, down - r * 0.72f, 0f), 0.6f);
        metal.Build(t, gold, "Gold");
        CathedralKit.Plain(ModelKit.MeshPart(t, glass.ToMesh("Glass"), Vector3.zero, Vector3.one, Cloth(Dress.Glass, Color.white), default, "Glass"));
        CathedralKit.Plain(ModelKit.MeshPart(t, flames.ToMesh("Candles"), Vector3.zero, Vector3.one, lamps, default, "Candles"));
    }

    // ------------------------------------------------------------------ light
    void Lamp(int i, Vector3 at, float range, Vector3 colour) { lampAt[i] = new Vector4(at.x, at.y, at.z, range); lampCol[i] = colour; }

    void Shine() {
        float kick = Kick, flicker = 0.96f + 0.04f * Mathf.Sin(Time.time * 6f) * Mathf.Sin(Time.time * 4.3f);
        Vector3 candle = new Vector3(1.35f, 0.78f, 0.36f) * (flicker + 0.2f * kick), ghost = new Vector3(0.12f, 0.42f, 1.25f) * (0.85f + 0.5f * kick);
        Lamp(0, new Vector3(-31f, floor + 30f, 36f), 62f, candle * 1.15f);
        Lamp(1, new Vector3(31f, floor + 30f, 36f), 62f, candle * 1.15f);
        Lamp(2, new Vector3(-30f, floor + 32f, 84f), 58f, candle);
        Lamp(3, new Vector3(30f, floor + 32f, 84f), 58f, candle);
        Lamp(4, new Vector3(-27f, floor - 0.4f, -13f), 26f, ghost * 1.1f + candle * 0.35f);
        Lamp(5, new Vector3(27f, floor - 0.4f, -13f), 26f, ghost * 1.1f + candle * 0.35f);
        Lamp(6, new Vector3(0f, floor - 3f, 2f), 24f, ghost * 1.4f);
        Lamp(7, new Vector3(0f, floor + 14f, 68f), 52f, new Vector3(1.3f, 0.62f, 0.24f) * (flicker + 0.4f * kick));
        Shader.SetGlobalVector("_CathO", new Vector4(0f, floor - 4f, 0f, 0f));
        Shader.SetGlobalVector("_CathFog", new Vector4(0.042f, 0.011f, 0.02f, 0.0046f));
        Shader.SetGlobalVector("_CathUp", new Vector3(0.09f, 0.06f, 0.07f));
        Shader.SetGlobalVector("_CathDown", new Vector3(0.1f, 0.055f, 0.05f));
        Shader.SetGlobalVector("_CathMoon", new Vector3(0.44f, 0.34f, 0.26f) * (1f + 0.2f * kick));
        Shader.SetGlobalVector("_CathMoonDir", new Vector3(-0.45f, 0.6f, -0.66f).normalized);
        Shader.SetGlobalVectorArray("_CathL", lampAt);
        Shader.SetGlobalVectorArray("_CathC", lampCol);
        Shader.SetGlobalFloat("_CathHeat", 0f);
        Shader.SetGlobalFloat("_CathBeat", kick);
        Shader.SetGlobalFloat("_CathLow", song != null ? song.Low : 0f);
    }

    void LateUpdate() { if (!BattleHUD.Cinematic) Shine(); }                                 // (a scene has a light of its own)

    void Update() {
        if (hall == null) return;
        float dt = Time.deltaTime, kick = Kick, t = song != null ? song.T : Time.time;
        warmLight.SetColor("_Color", new Color(0.17f, 0.115f, 0.07f) * (0.8f + 0.5f * kick));
        foreach (Player p in players) p.guest.Play(t + p.shift, kick);
        for (int i = 0; i < hanging.Count; i++) hanging[i].localRotation = Quaternion.Euler(0.7f * Mathf.Sin(Time.time * 0.6f + i), 4f * Mathf.Sin(Time.time * 0.13f + i * 2f), 0.9f * Mathf.Sin(Time.time * 0.5f + i * 1.7f));
        foreach (Page l in pages) {                                                          // his music, coming down from the flies
            if (l.at.y < floor) l.at = new Vector3(Random.Range(-46f, 46f), 44f, Random.Range(12f, 40f));
            l.at += (l.v + new Vector3(1.8f * Mathf.Sin(Time.time * 0.8f + l.spin.x), 0f, 0f)) * dt;
            l.t.localPosition = l.at;
            l.t.Rotate(l.spin * dt);
        }
        if (again > 0f && (again -= dt) <= 0f) Picture(hall);             // the organ has caught fire by now
        fuse -= dt;
        if (fuse > 0f) return;
        fuse = 0.07f;                                                                        // sparks of sound rising out of the pit, gold dust in the limelight
        FxLayers.Ember.Emit(new Vector3(Random.Range(-40f, 40f), Mist, Random.Range(-16f, -7f)), new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.8f, 2.6f) + 2f * kick, 0f), Random.Range(0.08f, 0.2f), Random.Range(1.5f, 3f), Cold);
        FxLayers.Ember.Emit(new Vector3(Random.Range(-40f, 40f), Random.Range(4f, 34f), Random.Range(10f, 24f)), new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.5f, 0.2f), 0f), Random.Range(0.06f, 0.14f), Random.Range(2f, 4f), Warm);
    }

    public override bool Swallow(Vector3 at, float size) {
        for (int i = 0; i < 5 + (int)(size * 4f); i++) {
            FxLayers.Smoke.Emit(at + new Vector3(Random.Range(-0.7f, 0.7f) * size, -0.6f, 0f), new Vector3(Random.Range(-2f, 2f), Random.Range(1f, 3.6f), 0f) * Mathf.Sqrt(size), size * Random.Range(0.8f, 1.6f), Random.Range(0.6f, 1.2f), new Color(0.2f, 0.42f, 0.9f, 0.5f));
            FxLayers.Spark.Emit(at, new Vector3(Random.Range(-4f, 4f), Random.Range(4f, 11f), 0f), Random.Range(0.08f, 0.18f), Random.Range(0.5f, 1.1f), Cold);
        }
        FxLayers.Glow.Emit(at, Vector3.zero, 3.4f * size, 0.6f, new Color(0.25f, 0.55f, 1f, 0.7f));
        return true;
    }

    protected override void OnDestroy() {
        base.OnDestroy();
        if (hall != null) hall.Release();
        Destroy(hall);
    }
}
