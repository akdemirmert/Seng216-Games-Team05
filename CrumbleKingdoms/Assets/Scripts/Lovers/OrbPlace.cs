using System.Collections.Generic;
using UnityEngine;

// What is left when the world is gone: little planets on a string, one step from the next, each a garden, a sea or a rose bed of its own. Down is wherever the nearest one is.
// One after the other they go the way the world went. Far behind them the two dance on.
public class OrbPlace : MonoBehaviour {
    public class Orb {
        public Vector2 c;
        public float r, gone = float.MaxValue;
        public Transform t;
        public Vector3 size = Vector3.one;
        public bool At(float time) { return time < gone; }
        public Vector2 Top => c + Vector2.up * r;
    }
    public const int Count = 46;
    const float First = LoversSong.Run + 7.4f;

    public readonly List<Orb> orbs = new List<Orb>();
    public LoversPair pair;
    LoversSong song;
    Transform far, moon;
    Material sky, floor, halo;
    readonly List<Material> mats = new List<Material>();

    public static OrbPlace Build(Transform stage, LoversSong song, Color team) {
        OrbPlace p = EmpressKit.Pivot("Little planets", stage, Vector3.zero).gameObject.AddComponent<OrbPlace>();
        p.song = song;
        p.Make(team);
        return p;
    }

    void Make(Color team) {
        far = EmpressKit.Pivot("Far", transform, Vector3.zero);
        sky = LoversHouse.Heaven(2f, 1f);
        LoversHouse.Vault(far, Vector3.zero, 130f, 61f, sky);
        floor = LoversHouse.Heaven(1f, 1f, true);
        CathedralKit.Quad(far, "Galaxy", new Vector3(13f, -11.6f, 40f), new Vector2(92f, 92f), floor, new Vector3(82f, 0f, 0f));
        moon = EmpressKit.Pivot("Old moon", far, new Vector3(-26f, 13f, 80f));
        LoversKit.Aydede(moon, Vector3.zero, 9f, Mats.Emissive(new Color(0.9f, 0.92f, 1f), new Color(0.2f, 0.21f, 0.34f), 0.3f), true);
        halo = LoversHouse.Heaven(3f, 1f, true);
        halo.SetColor("_Color", new Color(0.4f, 0.36f, 0.75f, 0.5f));
        CathedralKit.Quad(moon, "Halo", new Vector3(0f, 0f, 2f), Vector2.one * 40f, halo);
        CathedralKit.Plain(moon.gameObject);
        mats.Add(sky); mats.Add(floor); mats.Add(halo);
        Transform room = EmpressKit.Pivot("The two", far, new Vector3(14f, -11.5f, 36f));
        room.localScale = Vector3.one * 11f;
        pair = LoversPair.Create(room, team);
        pair.Go(LoversDance.Round);
        pair.Run(0f, 0f, true);

        System.Random r = new System.Random(5);
        float R(float a, float b) { return a + (float)r.NextDouble() * (b - a); }
        Vector2 at = Vector2.zero;
        float was = 0f, gone = First;
        for (int i = 0; i < Count; i++) {
            bool last = i == Count - 1;
            float size = i == 0 ? 2.9f : last ? 4f : R(1.35f, 2.5f);
            if (i > 0) {
                float up = Mathf.Clamp(R(-52f, 52f) - at.y * 3.2f, -58f, 58f) * Mathf.Deg2Rad;
                at += new Vector2(Mathf.Cos(up), Mathf.Sin(up)) * (was + size + R(1.5f, 2.35f));
            }
            Orb o = new Orb { c = at, r = size };
            if (!last) { o.gone = gone; gone += gone < LoversSong.Hush ? 2.35f : gone < LoversSong.Again ? 2.5f : 1.95f; }
            o.t = EmpressKit.Pivot("Planet", transform, at);
            Dress(o, i == 0 ? 0 : last ? 6 : 1 + (i * 5 + i / 7) % 7, r);
            CathedralKit.Plain(o.t.gameObject);
            orbs.Add(o);
            was = size;
        }
    }

    // On the ground of a planet, `deg` clockwise from its top; z > 0 lies behind whoever runs there.
    static Transform On(Orb o, float deg, float z, string name) {
        float a = deg * Mathf.Deg2Rad;
        Vector3 up = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f);
        float x = Mathf.Sqrt(Mathf.Max(0.05f, o.r * o.r - z * z));
        return EmpressKit.Pivot(name, o.t, up * (x - 0.03f) + Vector3.forward * z, new Vector3(0f, 0f, -deg));
    }

    static void Dress(Orb o, int kind, System.Random r) {
        float R(float a, float b) { return a + (float)r.NextDouble() * (b - a); }
        Color[] ground = { new Color(0.42f, 0.68f, 0.36f), new Color(0.74f, 0.88f, 1f), new Color(0.95f, 0.62f, 0.72f), new Color(0.6f, 0.6f, 0.72f), new Color(0.24f, 0.52f, 0.84f), new Color(0.62f, 0.44f, 0.82f), new Color(0.96f, 0.8f, 0.46f), new Color(0.5f, 0.74f, 0.42f) };
        Color[] below = { new Color(0.5f, 0.36f, 0.26f), new Color(0.46f, 0.62f, 0.86f), new Color(0.72f, 0.34f, 0.5f), new Color(0.42f, 0.42f, 0.55f), new Color(0.9f, 0.82f, 0.6f), new Color(0.4f, 0.28f, 0.6f), new Color(0.86f, 0.55f, 0.3f), new Color(0.46f, 0.36f, 0.3f) };
        LoversKit.Part(o.t, MeshKit.Rock(o.r, 0, 0f, 3), Vector3.zero, Vector3.one, Mats.Emissive(ground[kind], ground[kind] * 0.045f, kind == 1 || kind == 4 ? 0.6f : 0.1f));
        Material spot = Mats.Lit(below[kind], 0.1f), leaf = Mats.Lit(new Color(0.24f, 0.5f, 0.28f), 0.1f), bark = Mats.Lit(new Color(0.45f, 0.32f, 0.24f), 0.1f);
        for (int i = 0; i < 9; i++) {                         // patches, craters, islands: lids on the side we see
            Vector3 d = new Vector3(R(-0.9f, 0.9f), R(-0.9f, 0.9f), -R(0.35f, 1f)).normalized;
            LoversKit.Part(o.t, WorldMeshes.Dome(9, 2, 1f), d * o.r * 0.955f, new Vector3(1f, 0.32f, 1f) * o.r * R(0.14f, 0.3f), spot, Quaternion.FromToRotation(Vector3.up, d).eulerAngles);
        }
        int n = Mathf.RoundToInt(o.r * 3.4f);
        for (int i = 0; i < n; i++) {
            float deg = i * 360f / n + R(-12f, 12f), z = R(0.45f, o.r * 0.6f), s = R(0.75f, 1.2f);
            Transform p = On(o, deg, z, "Thing");
            p.localScale = Vector3.one * s;
            switch (kind) {
                case 0: case 7:
                    if (i % 3 == 0) { LoversKit.Part(p, WorldMeshes.Frustum(6, 0.07f, 0.05f, 0.6f), Vector3.zero, Vector3.one, bark); LoversKit.Part(p, WorldMeshes.Ball(0.36f), new Vector3(0f, 0.8f, 0f), new Vector3(1f, 0.9f, 1f), kind == 0 ? leaf : Mats.Lit(new Color(0.95f, 0.66f, 0.74f), 0.1f)); LoversKit.Part(p, WorldMeshes.Ball(0.24f), new Vector3(0.2f, 1.02f, -0.08f), Vector3.one, kind == 0 ? leaf : Mats.Lit(new Color(1f, 0.76f, 0.82f), 0.1f)); }
                    else for (int k = 0; k < 3; k++) { LoversKit.Part(p, WorldMeshes.Frustum(4, 0.012f, 0.01f, 0.2f), new Vector3(0.14f * k - 0.14f, 0f, 0.06f * k), Vector3.one, leaf); LoversKit.Part(p, WorldMeshes.Ball(0.055f), new Vector3(0.14f * k - 0.14f, 0.22f, 0.06f * k), Vector3.one, k % 2 == 0 ? LoversKit.StarStuff : LoversKit.Blush); }
                    break;
                case 1: { Material ice = Mats.Emissive(new Color(0.7f, 0.9f, 1f), new Color(0.06f, 0.14f, 0.24f), 0.8f); for (int k = 0; k < 3; k++) LoversKit.Part(p, MeshKit.Cone(5, 0.12f, 0.8f - 0.2f * k), new Vector3(0.13f * k - 0.1f, 0f, 0.05f * k), Vector3.one, ice, new Vector3(0f, 30f * k, 16f - 15f * k)); break; }
                case 2: for (int k = 0; k < 3; k++) { LoversKit.Part(p, WorldMeshes.Frustum(5, 0.022f, 0.018f, 0.4f + 0.1f * k), new Vector3(0.2f * k - 0.2f, 0f, 0.05f), Vector3.one, leaf); LoversArms.Bloom(p, new Vector3(0.2f * k - 0.2f, 0.4f + 0.1f * k, 0.05f), 0.13f); } break;
                case 3: if (i % 2 == 0) LoversKit.Part(p, WorldMeshes.Frustum(9, 0.36f, 0.26f, 0.14f), Vector3.zero, Vector3.one, spot); else LoversKit.Part(p, MeshKit.Rock(0.2f, i, 0.3f, 1), new Vector3(0f, 0.08f, 0f), Vector3.one, spot); break;
                case 4: LoversKit.Part(p, WorldMeshes.Dome(7, 2, 0.3f), new Vector3(0f, -0.04f, 0f), new Vector3(1.2f, 0.5f, 1f), spot); if (i % 2 == 0) { EmpressKit.Rod(p, new Vector3(0f, 0.1f, 0f), new Vector3(0.12f, 0.66f, 0f), 0.04f, 0.028f, bark); for (int k = 0; k < 5; k++) LoversKit.Part(p, WorldMeshes.Ball(0.1f), new Vector3(0.12f, 0.68f, 0f) + Quaternion.Euler(0f, 72f * k, 0f) * new Vector3(0.18f, -0.03f, 0f), new Vector3(1.8f, 0.4f, 0.7f), leaf, new Vector3(0f, 72f * k, -16f)); } break;
                case 5: LoversKit.Part(p, WorldMeshes.Frustum(7, 0.07f, 0.05f, 0.4f), Vector3.zero, Vector3.one, Mats.Lit(new Color(0.94f, 0.9f, 0.96f), 0.2f)); LoversKit.Part(p, WorldMeshes.Dome(9, 3, 0.26f), new Vector3(0f, 0.36f, 0f), new Vector3(1f, 0.8f, 1f), Mats.Emissive(new Color(0.5f, 0.85f, 1f), new Color(0.08f, 0.3f, 0.45f), 0.5f)); break;
                default: LoversKit.Part(p, LoversKit.Star5(), new Vector3(0f, 0.3f, 0f), Vector3.one * 0.24f, LoversKit.StarStuff); EmpressKit.Rod(p, Vector3.zero, new Vector3(0f, 0.2f, 0f), 0.02f, 0.02f, TwinsKit.SilverMetal); break;
            }
        }
        if (kind == 5 || kind == 6) for (int k = 0; k < 2; k++) ModelKit.MeshPart(o.t, TwinsKit.Hoop(0.035f), new Vector3(0f, 0f, 0.2f), new Vector3(1f, 1f, 0.3f) * o.r * (1.55f + 0.25f * k), Mats.Lit(k == 0 ? new Color(0.95f, 0.86f, 0.72f) : below[kind], 0.3f), new Vector3(78f, 14f, 0f));
    }

    // Whoever is three planets further on is followed: what lies behind goes sooner.
    public void Chase(int on, float t) { for (int i = 0; i < on - 2 && i < orbs.Count; i++) orbs[i].gone = Mathf.Min(orbs[i].gone, t + 0.9f + 0.25f * (on - 3 - i)); }

    public void Dance(float t, float dt, Vector2 eye) {
        far.localPosition = eye;                              // it is so far away that it comes along
        pair.Run(t, dt);
        sky.SetVector("_Shift", eye * 0.0012f);
        sky.SetFloat("_Beat", song.Kick);
        floor.SetFloat("_Beat", song.Kick * 0.6f);
        float bar = Mathf.Repeat(t, LoversSong.Bar) / LoversSong.Bar;
        floor.SetVector("_Ring", new Vector4(0.03f + 0.8f * bar, 0.7f * (1f - bar), 0f, 0f));
        moon.localRotation = Quaternion.Euler(0f, 0f, 4f * Mathf.Sin(t * 0.4f));
        foreach (Orb o in orbs) {
            if (o.t == null) continue;
            float left = o.gone - t;
            if (left > 1.7f) continue;
            if (left < -0.3f) { Destroy(o.t.gameObject); o.t = null; continue; }
            Vector3 p = CathedralKit.Origin + (Vector3)o.c;
            if (left > 0f) {                                  // it shivers, and stars run into it
                float k = 1f - left / 1.7f;
                o.t.localPosition = (Vector3)o.c + 0.07f * k * Random.insideUnitSphere;
                if (Random.value < dt * 50f) { Vector3 d = Random.insideUnitCircle.normalized; FxLayers.Ray.Emit(p + d * (o.r + 1.6f) + Vector3.back * 0.5f, -d * 5f, 0.16f, 0.3f, LoversKit.Silver * (0.4f + 0.6f * k)); }
                if (Random.value < dt * 5f) FxLayers.Shock.Emit(p + Vector3.back * 0.5f, Vector3.zero, o.r * 2.9f, 0.3f, LoversKit.Rose * (0.25f + 0.5f * k));
            } else {
                float k = Mathf.Clamp01(-left / 0.24f);
                o.t.localScale = Vector3.one * Mathf.Max(0.001f, 1f - k * k);
                o.t.localRotation = Quaternion.Euler(0f, 0f, 160f * k * k);
                if (left + dt >= 0f && Mathf.Abs(o.c.x - eye.x) < 24f) LoversSounds.Play(LoversSounds.Pit, p, 0.35f, 0.8f);
                if (k >= 1f && o.t.gameObject.activeSelf) { o.t.gameObject.SetActive(false); FxLayers.Flash.Emit(p, Vector3.zero, 1.2f, 0.16f, Color.white); FxLayers.Shock.Emit(p, Vector3.zero, 2.4f, 0.3f, LoversKit.Silver); }
            }
        }
    }

    void OnDestroy() { foreach (Material m in mats) Destroy(m); }
}
