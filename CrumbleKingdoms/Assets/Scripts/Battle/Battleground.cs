using System.Collections.Generic;
using UnityEngine;

// Where the battle goes on after somebody has transformed and it is not over: not in the arena, but in the place the scene has made of the world
// (ShatteredWorld, OperaStage, EndlessWater). The ground under the fortresses keeps its height and its edges, so nothing that stands on it
// notices; what it is made of, everything round it and the light are new. The last one to transform decides.
public abstract class Battleground : MonoBehaviour {
    const float Upright = 1.4f;                               // so far down a torn piece still has its old edge
    static readonly string[] Dressing = { "Cliff front", "Cliff left", "Cliff right", "Top", "Lip", "Rock", "Props" };

    public static Battleground I { get; private set; }

    protected struct Piece { public float x0, x1, y; public int first, last; }

    protected SongClock song;
    protected readonly List<Material> mats = new List<Material>();
    protected readonly List<IslandSpec> islands = new List<IslandSpec>();
    protected readonly List<Transform> grounds = new List<Transform>();
    protected readonly List<Piece> pieces = new List<Piece>();     // islands that touch are one piece of ground; y: the top of the lowest

    // Is there still a battle after the scene?
    public static bool Needed(Fortress master, Fortress victim) {
        return victim.CommanderAlive || BattleManager.I.fortresses.Exists(f => f.team != master.team && f.CommanderAlive);
    }

    public static void Enter<T>(SongClock song) where T : Battleground {
        GameObject arena = GameObject.Find("Arena");
        if (arena == null) return;
        foreach (MonoBehaviour m in FindObjectsByType<MonoBehaviour>()) if (m is Night || m is Totality || m is SunlitArena) DestroyImmediate(m.gameObject);      // they remember the old light
        if (VoidRealm.I != null) VoidRealm.I.Suspend(true);
        if (I != null) DestroyImmediate(I.gameObject);
        T b = new GameObject("Battleground").AddComponent<T>();
        b.song = song;
        b.islands.AddRange(BattleManager.I.Setup.islands);
        foreach (Transform t in arena.transform) {
            if (t.gameObject.layer == Layers.Ground) {
                b.grounds.Add(t);
                foreach (Transform c in t) if (System.Array.IndexOf(Dressing, c.name) >= 0) Destroy(c.gameObject);
            } else Destroy(t.gameObject);
        }
        b.transform.SetParent(arena.transform, false);
        I = b;
        b.Join();
        ArenaPalette p = b.Light();
        ArenaBuilder.Safely("ground", () => b.Ground(p));
        ArenaBuilder.Safely("place", b.Around);
        ArenaLighting.Apply(p);
    }

    void Join() {
        for (int i = 0; i < islands.Count; i++) {
            IslandSpec s = islands[i];
            if (pieces.Count > 0 && s.xMin < pieces[pieces.Count - 1].x1 + 0.05f) {
                Piece p = pieces[pieces.Count - 1];
                pieces[pieces.Count - 1] = new Piece { x0 = p.x0, x1 = Mathf.Max(p.x1, s.xMax), y = Mathf.Min(p.y, s.topY), first = p.first, last = i };
            } else pieces.Add(new Piece { x0 = s.xMin, x1 = s.xMax, y = s.topY, first = i, last = i });
        }
    }

    // ------------------------------------------------------------------ what a place has to say
    protected abstract ArenaPalette Light();
    protected abstract void Ground(ArenaPalette p);
    protected abstract void Around();
    public abstract string Fate { get; }                       // of a commander who falls off
    public abstract SoundId Swallowed { get; }                 // instead of a splash
    public abstract bool Swallow(Vector3 at, float size);      // something has fallen in (at the height of the old sea); false: the usual splash will do

    // ------------------------------------------------------------------ ground
    // The tops, and the steps between terraces down to the lowest of their piece. The ground goes `thick` metres below that.
    protected void Tops(ArenaPalette p, float thick, System.Func<float, Material> rock, bool lip = true) {
        foreach (Piece piece in pieces)
            for (int i = piece.first; i <= piece.last; i++) {
                IslandSpec s = islands[i];
                Transform t = grounds[i];
                float low = piece.y - thick, left = IslandBuilder.SideBase(islands, i, true), right = IslandBuilder.SideBase(islands, i, false), top = s.topY;
                BoxCollider box = t.GetComponent<BoxCollider>();
                box.center = new Vector3((s.xMin + s.xMax) * 0.5f, (top + low) * 0.5f, box.center.z);
                box.size = new Vector3(s.xMax - s.xMin, top - low, box.size.z);
                if (left < piece.y) left = piece.y;                                   // NaN: a neighbour covers that side
                if (right < piece.y) right = piece.y;
                IslandBuilder.TopCap(transform, p, s, !float.IsNaN(left), !float.IsNaN(right));
                if (lip) IslandBuilder.Lip(transform, p, s, float.IsNaN(left) ? 0f : top - left + 2f, float.IsNaN(right) ? 0f : top - right + 2f, i * 7);
                if (top < piece.y + 0.01f) continue;
                Material m = rock(top);
                if (m == null) continue;                                              // the place builds its steps itself
                Face(s.xMin, s.xMax, piece.y - 0.5f, top, m, i);
                if (left < top) IslandBuilder.Face(transform, m, "Step", 9, Steps(top - left), Vector3.left, 0.25f, i + 1, (u, v) => new Vector3(s.xMin, Mathf.Lerp(left, top - 0.03f, v), Mathf.Lerp(IslandBuilder.Back, IslandBuilder.Front, u)));
                if (right < top) IslandBuilder.Face(transform, m, "Step", 9, Steps(top - right), Vector3.right, 0.25f, i + 2, (u, v) => new Vector3(s.xMax, Mathf.Lerp(right, top - 0.03f, v), Mathf.Lerp(IslandBuilder.Front, IslandBuilder.Back, u)));
            }
    }

    static int Steps(float height) { return Mathf.Max(2, Mathf.CeilToInt(height / 1.6f)); }

    void Face(float x0, float x1, float low, float top, Material m, int seed) {
        IslandBuilder.Face(transform, m, "Terrace", Mathf.Max(2, Mathf.CeilToInt((x1 - x0) / 1.6f)), Steps(top - low), Vector3.back, 0.4f, seed, (u, v) => new Vector3(Mathf.Lerp(x0, x1, u), Mathf.Lerp(low, top - 0.03f, v), IslandBuilder.Front));
    }

    // The underside of a piece torn out of the ground: upright below the turf, then running together to crags up to `deep` metres down.
    protected static Mesh Torn(Piece piece, float deep, int seed) {
        const int Around = 12;
        const float Front = IslandBuilder.Front, Back = IslandBuilder.Back;
        int n = Mathf.CeilToInt((piece.x1 - piece.x0) / 1.4f);
        Vector3[,] p = new Vector3[n + 1, Around + 1];
        for (int i = 0; i <= n; i++) {
            float k = i / (float)n, x = Mathf.Lerp(piece.x0, piece.x1, k), hump = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(k, 0.03f, 0.97f)), 0.75f);
            float low = Upright + 0.8f + deep * hump * (0.35f + 1.05f * Mathf.PerlinNoise(x * 0.24f + seed, 0.5f)), mid = Mathf.Lerp(Front, Back, 0.45f + 0.25f * (Mathf.PerlinNoise(x * 0.3f, seed + 0.5f) - 0.5f));
            for (int j = 0; j <= Around; j++) {                 // from the front edge of the top under it to the back edge
                float side = j / (float)Around * 2f - 1f, w = 1f - Mathf.Abs(side), edge = side < 0f ? Front : Back, q = Mathf.InverseLerp(0.17f, 1f, w);
                float d = w < 0.17f ? w / 0.17f * Upright : Mathf.Lerp(Upright, low, Mathf.Pow(q, 0.8f)), z = Mathf.Lerp(edge, mid, Mathf.Pow(q, 1.4f));
                Vector3 at = new Vector3(x, piece.y - 0.03f - d, z);
                if (q > 0f) {
                    float wide = Mathf.Clamp01(q * 3f), inward = (d - Upright) * 0.45f;
                    at += new Vector3(Mathf.PerlinNoise(x * 0.9f + seed, d * 0.8f) - 0.5f, (Mathf.PerlinNoise(d * 0.9f, x * 0.8f + seed) - 0.5f) * 0.8f, Mathf.Sign(side) * (Mathf.PerlinNoise(x * 0.45f + side * 3f, d * 0.5f + seed) - 0.35f) * 2.2f * (1f - q)) * wide;
                    at.x = Mathf.Clamp(at.x, piece.x0 + inward * (1f - Mathf.Clamp01(k * 5f)), piece.x1 - inward * (1f - Mathf.Clamp01((1f - k) * 5f)));
                }
                p[i, j] = at;
            }
        }
        MeshBuilder b = new MeshBuilder();
        System.Func<Vector3, Vector2> uv = v => new Vector2(v.x + v.z, v.y);
        for (int i = 0; i < n; i++) for (int j = 0; j < Around; j++) b.FacetQuad(p[i, j + 1], p[i, j], p[i + 1, j], p[i + 1, j + 1], uv);
        for (int j = 0; j < Around / 2; j++) {
            b.FacetQuad(p[0, Around - j - 1], p[0, Around - j], p[0, j], p[0, j + 1], uv);
            b.FacetQuad(p[n, j + 1], p[n, j], p[n, Around - j], p[n, Around - j - 1], uv);
        }
        return b.ToMesh("Torn ground");
    }

    protected Material Own(Material m) { mats.Add(m); return m; }
    protected float Kick => song != null ? song.Kick : 0f;
    protected static float R(System.Random r, float a, float b) { return IslandBuilder.Rand(r, a, b); }

    protected virtual void OnDestroy() {
        if (I == this) I = null;
        foreach (Material m in mats) if (m != null) Destroy(m);
    }
}
