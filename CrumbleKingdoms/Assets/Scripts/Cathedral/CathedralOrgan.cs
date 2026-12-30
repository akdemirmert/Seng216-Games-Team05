using System.Collections.Generic;
using UnityEngine;
using Kind = CathedralKit.Kind;

// The Musician as he sees himself: a giant in a black coat and a huge hat, his back turned, playing an organ as tall as the
// building. His hands follow the song; the pipes glow with it; as the run goes on it all catches fire (Burn).
public class CathedralOrgan : MonoBehaviour {
    class Arm { public Figures.Limb limb; public float side, x, xWanted; }
    class Blaze { public Material m; public float from, size, power; }

    public CathedralSong song;
    public float burn;                       // 0..1: how much of it is on fire
    public float turn;                       // 0..1: he looks round over his shoulder
    public bool playing = true;
    Transform body, head, torso;
    readonly Arm[] arms = new Arm[2];
    readonly Material[] pipes = new Material[6];
    readonly List<Blaze> fires = new List<Blaze>();
    Material eyes, figure, rose;
    Transform rosePivot;
    readonly List<Transform> beams = new List<Transform>();
    Material beam;
    float strike, next, raised;              // raised, 0..1: his hands are off the keys, in the air on both sides of him

    public static CathedralOrgan Build(Transform stage, CathedralSong song) {
        Transform t = EmpressKit.Pivot("Organ", stage, Vector3.zero);
        CathedralOrgan o = t.gameObject.AddComponent<CathedralOrgan>();
        o.song = song;
        o.Raise();
        return o;
    }

    // ------------------------------------------------------------------ the instrument (z grows away from the viewer)
    void Raise() {
        Material oak = CathedralKit.Stone(Kind.Wood, CathedralKit.Oak * 0.75f), gold = CathedralKit.Stone(Kind.Metal, CathedralKit.Brass, false, 0.9f), black = CathedralKit.Stone(Kind.Plain, new Color(0.02f, 0.018f, 0.02f), false, 0.9f, 0f), ivory = CathedralKit.Stone(Kind.Plain, new Color(0.85f, 0.8f, 0.68f), false, 0.5f, 0f);
        Mason o = new Mason(), g = new Mason(), b = new Mason(), iv = new Mason();
        o.Box(new Vector3(0f, 5f, 13f), new Vector3(48f, 10f, 5f)).Box(new Vector3(0f, 8.2f, 8.4f), new Vector3(20f, 3.2f, 5f)).Box(new Vector3(0f, 3f, 8.8f), new Vector3(18f, 6f, 4f));
        for (int r = 0; r < 3; r++) {                                              // three manuals
            float y = 9.9f + r * 0.75f, z = 6.6f + r * 1.15f;
            o.Box(new Vector3(0f, y - 0.35f, z), new Vector3(18.6f, 0.7f, 1.7f));
            for (int k = 0; k < 42; k++) {
                iv.Box(new Vector3(-8.6f + k * 0.42f, y + 0.06f, z - 0.15f), new Vector3(0.39f, 0.16f, 1.3f));
                if (k % 7 != 2 && k % 7 != 6) b.Box(new Vector3(-8.39f + k * 0.42f, y + 0.2f, z + 0.15f), new Vector3(0.24f, 0.22f, 0.75f));
            }
        }
        for (int k = -1; k <= 1; k += 2) {                                         // stops, candle arms
            o.Box(new Vector3(k * 10.4f, 11.4f, 9f), new Vector3(2.4f, 5f, 2.6f), new Vector3(0f, k * 20f, 0f));
            for (int i = 0; i < 9; i++) iv.Add(WorldMeshes.Frustum(8, 0.2f, 0.26f, 0.35f), new Vector3(k * (9.75f + (i % 3) * 0.62f), 10f + (i / 3) * 1.1f, 7.75f), Vector3.one, new Vector3(-90f, 0f, 0f));
        }
        iv.Build(transform, ivory, "Ivory");
        b.Build(transform, black, "Ebony");

        // the pipes: five towers with flats between them
        Mason[] p = new Mason[6];
        for (int i = 0; i < 6; i++) p[i] = new Mason { smooth = 45f };
        Mason mouths = new Mason();
        for (int i = -21; i <= 21; i++) {
            float x = i * 1.12f, a = Mathf.Abs(i) / 21f;
            bool tower = Mathf.Abs(i) <= 3 || (Mathf.Abs(i) >= 10 && Mathf.Abs(i) <= 12) || Mathf.Abs(i) >= 18;
            float centre = Mathf.Abs(i) <= 3 ? 0f : Mathf.Abs(i) >= 18 ? 19.5f : 11f;
            float h = tower ? Mathf.Lerp(27f, 24f, a) - Mathf.Abs(Mathf.Abs(i) - centre) * 1.5f : 12f + 4f * Mathf.Abs(Mathf.Sin(i * 0.55f));
            if (Mathf.Abs(i) >= 18) h += 5f;
            float r = tower ? 0.53f : 0.46f, z = tower ? 11.2f - 0.5f * (1f - Mathf.Abs(Mathf.Abs(i) - centre) / 4f) : 12f;
            Mason m = p[(Mathf.Abs(i) * 5 + (i < 0 ? 3 : 0)) % 6];
            m.Post(new Vector3(x, 10f, z), 0.12f, r, 1.7f, 12).Post(new Vector3(x, 11.7f, z), r, r, h, 12);
            mouths.Box(new Vector3(x, 12.9f, z - r * 0.86f), new Vector3(r * 1.1f, 0.5f, 0.25f)).Box(new Vector3(x, 11.65f + h, z), new Vector3(r * 1.1f, 0.12f, r * 1.1f));
            g.Post(new Vector3(x, 11.7f + h - 0.5f, z), r * 1.08f, r * 1.08f, 0.35f, 12);
        }
        for (int i = 0; i < 6; i++) {
            pipes[i] = CathedralKit.NewStone(Kind.Metal, CathedralKit.Tin * (0.8f + 0.06f * i), false, 1f, 0.6f);
            p[i].Build(transform, pipes[i], "Pipes");
        }
        mouths.Build(transform, black, "Mouths");
        foreach (float x in new[] { -24.6f, -17.6f, -14.4f, -9.2f, -4.4f, 4.4f, 9.2f, 14.4f, 17.6f, 24.6f }) {     // the case between them
            float top = Mathf.Abs(x) > 17f ? 41f : Mathf.Abs(x) > 14f ? 34f : Mathf.Abs(x) < 5f ? 37f : 33f;
            o.Box(new Vector3(x, top * 0.5f, 12.6f), new Vector3(0.9f, top, 2.4f));
            g.Pinnacle(new Vector3(x, top, 12.6f), 1.2f, 9f);
        }
        foreach (Vector3 a in new[] { new Vector3(0f, 34f, 4f), new Vector3(-11.8f, 30f, 2.6f), new Vector3(11.8f, 30f, 2.6f), new Vector3(-21.1f, 37f, 3.2f), new Vector3(21.1f, 37f, 3.2f) }) {
            o.Add(CathedralKit.Arch(a.z, 0.7f, 2.2f), new Vector3(a.x, a.y, 12.4f), Vector3.one);
            g.Add(CathedralKit.Arch(a.z - 0.35f, 0.22f, 2.6f), new Vector3(a.x, a.y, 12.2f), Vector3.one);
            g.Pinnacle(new Vector3(a.x, a.y + a.z * 1.75f, 12.4f), 1.2f, 7f);
        }
        o.Box(new Vector3(0f, 18f, 15f), new Vector3(50f, 36f, 1f));
        g.Box(new Vector3(0f, 10.1f, 10.6f), new Vector3(49f, 0.35f, 0.6f)).Box(new Vector3(0f, 0.3f, 10.4f), new Vector3(49f, 0.6f, 0.6f));
        o.Build(transform, oak, "Case");
        g.Build(transform, gold, "Gilding");

        rosePivot = EmpressKit.Pivot("Rose", transform, new Vector3(0f, 47f, 24f));
        rose = CathedralKit.Window(rosePivot, Vector3.zero, 30f, 30f, 8f, default, true);
        rose.SetFloat("_Power", 1.3f);

        Giant();

        beam = MusicianKit.NewMat("Shaft");
        for (int i = 0; i < 9; i++) {                                              // light breaking out from behind him, on the hits
            Transform ray = EmpressKit.Pivot("Beam", transform, new Vector3(0f, 19f, 10.4f));
            CathedralKit.Quad(ray, "Light", new Vector3(0f, 26f, 0f), new Vector2(5.5f, 52f), beam, new Vector3(0f, 0f, 180f));
            beams.Add(ray);
        }

        // where it will burn, in the order it catches
        foreach (Vector4 f in new[] { new Vector4(-19f, 10f, 11f, 0.04f), new Vector4(20f, 10f, 13f, 0.1f), new Vector4(-9f, 10.5f, 9f, 0.18f), new Vector4(12f, 10.5f, 12f, 0.24f), new Vector4(-22f, 24f, 15f, 0.32f), new Vector4(5.5f, 10.5f, 10f, 0.38f),
                                      new Vector4(22f, 26f, 16f, 0.45f), new Vector4(-12f, 27f, 14f, 0.52f), new Vector4(0f, 33f, 18f, 0.6f), new Vector4(12f, 28f, 15f, 0.66f), new Vector4(-4f, 10.5f, 13f, 0.72f), new Vector4(-18f, 36f, 18f, 0.8f), new Vector4(18f, 38f, 18f, 0.86f) })
            fires.Add(new Blaze { m = CathedralKit.Flame(transform, new Vector3(f.x, f.y, 10.2f - 0.04f * f.x), f.z * 1.05f, f.z * 1.5f, 0f, 2.2f, 0.8f), from = f.w, size = f.z });
        fires.Add(new Blaze { m = CathedralKit.Flame(transform, new Vector3(0f, -1f, 8f), 60f, 12f, 0f, 9f, 0.6f), from = 0.55f });
        fires.Add(new Blaze { m = CathedralKit.Flame(transform, new Vector3(0f, 9f, 13.5f), 62f, 46f, 0f, 7f, 1f), from = 0.8f });
    }

    // ------------------------------------------------------------------ the player
    void Giant() {
        figure = MusicianKit.NewMat("Figure");
        eyes = new Material(Mats.Unlit(Color.white));
        eyes.SetColor("_BaseColor", Color.black);
        body = EmpressKit.Pivot("Musician", transform, Vector3.zero);
        Figures.Part(body, "GBench", figure);
        Figures.Part(body, "GLegs", figure);
        torso = EmpressKit.Pivot("Torso", body, new Vector3(0f, 6f, 0f));
        Figures.Part(torso, "GCoat", figure);
        head = EmpressKit.Pivot("Head", torso, new Vector3(0f, 12.8f, -0.15f));
        Figures.Part(head, "GHead", figure);
        Figures.Part(head, "GEyes", eyes);
        Figures.Part(head, "GHair", figure);
        Figures.Part(head, "GHat", figure, new Vector3(0f, 3.45f, -0.25f)).localRotation = Quaternion.Euler(7f, 0f, 5f);
        for (int i = 0; i < 2; i++) {
            float side = i == 0 ? -1f : 1f;
            arms[i] = new Arm { side = side, x = side * 3.5f, xWanted = side * 3.5f, limb = new Figures.Limb(body, figure, figure, "GUpper", "GFore", "GHand", 5.6f, 5.2f, i == 0) { pole = new Vector3(side * 2.4f, -2f, -1.2f) } };
        }
    }

    public Vector3 Head => head.position - CathedralKit.Origin;
    public Vector3 Heart => torso.TransformPoint(new Vector3(0f, 8f, -3f)) - CathedralKit.Origin;

    void Update() {
        float dt = TimeFX.Paused ? 0f : Time.unscaledDeltaTime, t = song.T;
        float mid = song.Mid, kick = song.Kick;
        strike = Mathf.MoveTowards(strike, 0f, dt * 5f);
        if (kick > 0.45f && t > next) {                                           // every strong hit throws both hands somewhere else
            next = t + 0.16f;
            strike = 1f;
            foreach (Arm a in arms) a.xWanted = a.side * Random.Range(0.8f, 8f);
        }
        float wild = Mathf.InverseLerp(20f, CathedralSong.Drop, t), sway = Mathf.Sin(t * 1.9f) * Mathf.Lerp(1.2f, 4f, wild), look = Mathf.SmoothStep(0f, 1f, turn);
        torso.localRotation = Quaternion.Euler(Mathf.Lerp(2f, 7f, wild) + strike * 5f * wild, look * 28f, sway);
        head.localRotation = Quaternion.Euler(Mathf.Lerp(8f, 2f, look) + strike * 12f * wild * (1f - look), look * 118f, -sway * 0.6f + look * -6f);
        raised = Mathf.MoveTowards(raised, playing ? 0f : 1f, dt * (playing ? 6f : 4f));
        float up = Mathf.SmoothStep(0f, 1f, raised);
        for (int i = 0; i < 2; i++) {
            Arm a = arms[i];
            if (playing) a.x = Mathf.Lerp(a.x, a.xWanted + Mathf.Sin(t * (5f + i) + i * 2f) * Mathf.Lerp(0.5f, 1.4f, mid), 1f - Mathf.Exp(-13f * dt));
            float lift = Mathf.Abs(Mathf.Sin(t * (7f + i * 1.7f) + i)) * (0.3f + 1.1f * mid) + (1f - strike) * 0.5f * wild;
            a.limb.shoulder = torso.localPosition + torso.localRotation * new Vector3(a.side * 3.9f, 10.4f, 0f);
            a.limb.pole = new Vector3(a.side * (2.4f - 1.4f * up), -2f, -1.2f);
            a.limb.Reach(Vector3.Lerp(new Vector3(a.x, 11.2f + lift, 3.3f), new Vector3(a.side * 9f, 17f, 3f), up), Quaternion.Euler(Mathf.Lerp(6f + 12f * lift, -58f, up), a.side * -6f, 5f * mid * Mathf.Sin(t * 11f + i) * (1f - up)));
        }
        eyes.SetColor("_BaseColor", Color.Lerp(Color.white * 5f, new Color(7f, 2.2f, 0.5f), burn * 1.2f - 0.3f) * Mathf.InverseLerp(0.35f, 0.9f, turn));

        for (int i = 0; i < 6; i++) {
            float v = CathedralSong.At(i % 3, t - 0.02f * i), hot = Mathf.SmoothStep(0f, 1f, burn);
            pipes[i].SetColor("_Emit", V(Vector3.Lerp(new Vector3(0.1f, 0.15f, 0.42f), new Vector3(1.1f, 0.24f, 0.03f), hot) * v * v * (0.45f + 0.55f * burn) * (playing ? 1f : 0f)));
        }
        for (int i = 0; i < beams.Count; i++) beams[i].localRotation = Quaternion.Euler(0f, 0f, (i - 4) * 27f + 13f * Mathf.Sin(t * 0.9f + i * 1.3f));
        float strong = (playing ? 1f : 0f) * Mathf.InverseLerp(CathedralSong.Drop - 0.1f, CathedralSong.Drop, t) * kick * kick;
        beam.SetColor("_Color", Color.Lerp(new Color(0.3f, 0.42f, 1.05f), new Color(1.3f, 0.5f, 0.14f), burn * 1.6f) * strong * (t > CathedralSong.Second ? 1.1f : 0.75f));
        foreach (Blaze f in fires) {
            f.power = Mathf.MoveTowards(f.power, burn > f.from ? Mathf.Clamp01(0.45f + (burn - f.from) * 2.2f) : 0f, dt * 0.55f);
            f.m.SetFloat("_Power", f.power * (0.92f + 0.12f * kick));
        }
        rose.SetFloat("_Fire", Mathf.Clamp01(burn * 1.3f - 0.25f));
        rosePivot.localRotation = Quaternion.Euler(0f, 0f, t * 1.5f);
    }

    public void Snuff() { burn = 0f; foreach (Blaze f in fires) f.power = 0f; }
    public void ShatterRose(float k) { rose.SetFloat("_Break", k); }

    static Color V(Vector3 v) { return new Color(v.x, v.y, v.z); }

    void OnDestroy() { foreach (Material m in pipes) Destroy(m); foreach (Blaze f in fires) Destroy(f.m); Destroy(eyes); Destroy(figure); Destroy(rose); Destroy(beam); }
}
