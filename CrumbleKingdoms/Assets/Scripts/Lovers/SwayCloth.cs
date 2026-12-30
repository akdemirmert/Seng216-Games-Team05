using System;
using System.Collections.Generic;
using UnityEngine;

// A piece of cloth (or a head of hair) that really hangs: rows of points from the edge it is sewn to down to its hem, held together by their distances, kept out of the limbs
// under it and drawn, gently, towards the shape it was cut in. Everything happens in the space of `room`, which must not turn.
public class SwayCloth : MonoBehaviour {
    public struct Limb { public Transform a, b; public float r; }

    public readonly List<Limb> limbs = new List<Limb>();
    public float gravity = 4.2f, damp = 0.965f;
    public Vector3 wind;                             // a steady pull, in room space
    public Vector3? drawn;                           // everything is sucked in here
    public float rise = 9f;                          // no point gets further above its place in the cut than this part of the cloth over it (a spin throws a skirt up, not over her head)
    public Vector3? wall;                            // somebody stands over there (a level direction, room space): no point goes further that way than wallAt, a little more to the sides of wallMid
    public Vector3 wallMid;
    public float wallAt;
    public float round;                              // > 0: the limbs are two legs (thigh, shin; thigh, shin) and the cloth hangs round both, this far from them: no point ever gets between them or past one
    Transform room, pin;
    int cols, rows;
    bool wrap;
    Vector3[] cut, p, old;                           // the shape in the pin's space; now and one step ago in the room's
    float[] down, across, slant, hold;
    Mesh mesh;
    Vector3[] vert, norm;
    public int slit = -1;                            // the cloth is open below row 1 between this column and the next
    public float[] gather;                           // how much of its length each column still has (gathered up by a hand)
    float owed;
    Vector3[] was;                                   // where the limbs were at the last step: both ends of each
    readonly List<(Transform t, int col, int row, float off)> sewn = new List<(Transform, int, int, float)>();

    // shape(u, v): where the point lies in the pin's space, u round it, v from the edge (0) to the hem (1). hold: how much of the way back to that shape it goes in a sixtieth of a second, at the edge and at the hem.
    public static SwayCloth Create(string name, Transform room, Transform pin, int cols, int rows, bool wrap, Func<float, float, Vector3> shape, Vector2 hold, Material m, int slit = -1) {
        GameObject g = ModelKit.Root(name, room);
        g.layer = room.gameObject.layer;
        SwayCloth c = g.AddComponent<SwayCloth>();
        c.room = room; c.pin = pin; c.cols = cols; c.rows = rows; c.wrap = wrap; c.slit = slit;
        c.gather = new float[cols];
        for (int i = 0; i < cols; i++) c.gather[i] = 1f;
        c.cut = new Vector3[cols * rows]; c.p = new Vector3[cols * rows]; c.old = new Vector3[cols * rows];
        c.down = new float[cols * rows]; c.across = new float[cols * rows]; c.slant = new float[cols * rows]; c.hold = new float[rows];
        for (int r = 0; r < rows; r++) {
            float v = r / (rows - 1f);
            c.hold[r] = Mathf.Lerp(hold.x, hold.y, Mathf.Sqrt(v));
            for (int i = 0; i < cols; i++) c.cut[r * cols + i] = shape(i / (wrap ? (float)cols : cols - 1f), v);
        }
        for (int r = 0; r < rows; r++) for (int i = 0; i < cols; i++) {
            int a = r * cols + i, n = r * cols + (i + 1) % cols;
            if (r > 0) { c.down[a] = (c.cut[a] - c.cut[a - cols]).magnitude; c.slant[a] = (c.cut[a] - c.cut[n - cols]).magnitude; }
            c.across[a] = (c.cut[a] - c.cut[n]).magnitude;
        }
        c.Weave(m);
        c.Settle();
        return c;
    }

    void Weave(Material m) {
        int wide = wrap ? cols : cols - 1, n = wide * (rows - 1) * 6;
        vert = new Vector3[n]; norm = new Vector3[n];
        Vector2[] uv = new Vector2[n];
        List<Vector3> rest = new List<Vector3>(n);
        int[] t = new int[n];
        int k = 0;
        for (int r = 0; r + 1 < rows; r++) for (int i = 0; i < wide; i++) foreach (int e in Quad) {
            int row = r + (e >> 1), col = i + (e & 1);
            uv[k] = new Vector2(col / (float)wide, row / (rows - 1f));
            rest.Add(cut[row * cols + col % cols]);
            t[k] = k++;
        }
        mesh = new Mesh { name = "Cloth" };
        mesh.MarkDynamic();
        mesh.vertices = vert; mesh.uv = uv; mesh.SetUVs(1, rest); mesh.triangles = t;
        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        gameObject.AddComponent<MeshRenderer>().sharedMaterial = m;
    }

    static readonly int[] Quad = { 0, 1, 2, 1, 3, 2 };     // bit 0 = one column on, bit 1 = one row down

    // Something small sewn onto it, off = how far in front of it.
    public void Sew(Transform t, int col, int row, float off) { sewn.Add((t, col, row, off)); }
    public void Show(bool on) { gameObject.SetActive(on); foreach (var s in sewn) s.t.gameObject.SetActive(on); }

    // To where it would have come to rest.
    public void Settle(int steps = 70) {
        for (int i = 0; i < p.Length; i++) p[i] = old[i] = Place(i);
        was = Ends();
        for (int i = 0; i < steps; i++) Step(was, was);
        Show();
    }

    Vector3 Place(int i) {
        float g = gather[i % cols];
        return room.InverseTransformPoint(pin.TransformPoint(g < 1f ? Vector3.Lerp(cut[i % cols], cut[i], g) : cut[i]));
    }

    public void Run(float dt) {
        owed = Mathf.Min(owed + dt, 0.07f);
        int n = Mathf.CeilToInt(owed * 60f);
        if (n > 0) {
            Vector3[] end = Ends();
            for (int s = n; s > 0; s--) {
                Vector3[] next = new Vector3[end.Length];
                for (int k = 0; k < next.Length; k++) next[k] = Vector3.Lerp(was[k], end[k], 1f / s);
                Step(was, next);
                was = next;
            }
            owed -= n / 60f;
        }
        Show();
    }

    Vector3[] Ends() {
        Vector3[] e = new Vector3[limbs.Count * 2];
        for (int k = 0; k < limbs.Count; k++) { e[k * 2] = room.InverseTransformPoint(limbs[k].a.position); e[k * 2 + 1] = room.InverseTransformPoint(limbs[k].b.position); }
        return e;
    }

    // Where the leg whose thigh is limb k is at this height.
    static Vector3 Leg(Vector3[] at, int k, float y) {
        int e = y > at[k * 2 + 1].y ? k * 2 : k * 2 + 2;
        return Vector3.Lerp(at[e], at[e + 1], Mathf.InverseLerp(at[e].y, at[e + 1].y, y));
    }

    // The limbs go from where they were to where they are in quarters: a quick leg would jump over the cloth.
    void Step(Vector3[] from, Vector3[] to) {
        const float h = 1f / 60f;
        for (int i = 0; i < cols; i++) old[i] = p[i] = Place(i);
        for (int i = cols; i < p.Length; i++) {
            Vector3 v = (p[i] - old[i]) * damp;
            old[i] = p[i];
            p[i] += v + (Vector3.down * gravity + wind) * (h * h);
            Vector3 place = Place(i);
            p[i] = Vector3.Lerp(p[i], place, hold[i / cols]);
            p[i].y = Mathf.Min(p[i].y, place.y + rise * down[i] * (i / cols));
            if (drawn.HasValue) p[i] = Vector3.Lerp(p[i], drawn.Value, 0.02f);
        }
        if (round > 0f) for (int i = cols; i < p.Length; i++) {          // in a rush the cloth goes along with the nearer leg, or it would be torn
            Vector3 l = Leg(from, 0, p[i].y), r = Leg(from, 2, p[i].y), lr = r - l;
            lr.y = 0f;
            Vector3 go = Vector3.Lerp(Leg(to, 0, p[i].y) - l, Leg(to, 2, p[i].y) - r, Vector3.Dot(p[i] - l, lr) / Mathf.Max(1e-6f, lr.sqrMagnitude));
            go.y = 0f;
            go -= Vector3.ClampMagnitude(go, 0.025f);
            p[i] += go; old[i] += go;
        }
        int n = limbs.Count;
        Vector3[] at = new Vector3[n * 2];
        for (int turn = 0; turn < 4; turn++) {
            for (int k = 0; k < at.Length; k++) at[k] = Vector3.Lerp(from[k], to[k], (turn + 1) * 0.25f);
            for (int r = 1; r < rows; r++) for (int i = 0; i < cols; i++) {
                int q = r * cols + i, next = r * cols + (i + 1) % cols;
                Tie(q - cols, q, down[q] * gather[i], r > 1 ? 0.25f : 0f, 1f);
                if (!wrap && i == cols - 1 || i == slit && r > 1) continue;
                Tie(q, next, across[q], 0.5f, 0.25f);
                if (r > 2 || i != slit) Tie(next - cols, q, slant[q] * 1.02f, r > 1 ? 0.3f : 0f, 0f);
            }
            for (int i = cols; i < p.Length; i++) for (int k = 0; k < n; k++) {
                Vector3 a = at[k * 2], ab = at[k * 2 + 1] - a, d = p[i] - a - ab * Mathf.Clamp01(Vector3.Dot(p[i] - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                float m = d.magnitude;
                if (m < limbs[k].r && m > 1e-5f) p[i] += d * (limbs[k].r / m - 1f);
            }
            if (round > 0f) for (int i = cols; i < p.Length; i++) {
                Vector3 l = Leg(at, 0, p[i].y), lr = Leg(at, 2, p[i].y) - l, d = p[i] - l;
                lr.y = d.y = 0f;
                d -= lr * Mathf.Clamp01(Vector3.Dot(d, lr) / Mathf.Max(1e-6f, lr.sqrMagnitude));
                float m = d.magnitude;
                if (m < round && m > 1e-5f) p[i] += d * (round / m - 1f);
            }
            if (wall.HasValue) for (int i = cols; i < p.Length; i++) {
                Vector3 way = wall.Value;
                float stop = round > 0f ? Mathf.Max(wallAt, Mathf.Max(Vector3.Dot(Leg(at, 0, p[i].y), way), Vector3.Dot(Leg(at, 2, p[i].y), way)) + 0.08f) : wallAt;      // it is not pushed into her own legs
                float over = Vector3.Dot(p[i], way) - stop - 0.9f * Mathf.Max(0f, Mathf.Abs(Vector3.Dot(p[i] - wallMid, new Vector3(way.z, 0f, -way.x))) - 0.21f);
                if (over > 0f) p[i] -= way * over;
            }
        }
    }

    // Two points no further apart than `rest` (nearer: only `spring` of it back); share = how much of it the first one gives.
    void Tie(int i, int j, float rest, float share, float spring) {
        Vector3 d = p[j] - p[i];
        float m = d.magnitude;
        if (m < 1e-6f) return;
        float k = (m - rest) / m * (m > rest ? 1f : spring);
        p[i] += d * (k * share);
        p[j] -= d * (k * (1f - share));
    }

    void Show() {
        int wide = wrap ? cols : cols - 1, k = 0;
        for (int r = 0; r + 1 < rows; r++) for (int i = 0; i < wide; i++) {
            int a = r * cols + i, b = r * cols + (i + 1) % cols, c = a + cols, d = b + cols;
            if (i == slit && r > 0) { for (int e = 0; e < 6; e++) vert[k++] = p[a]; continue; }
            Vector3 n0 = Vector3.Cross(p[b] - p[a], p[c] - p[a]).normalized, n1 = Vector3.Cross(p[d] - p[b], p[c] - p[b]).normalized;
            for (int e = 0; e < 6; e++) { vert[k] = p[e == 0 ? a : e == 1 || e == 3 ? b : e == 4 ? d : c]; norm[k++] = e < 3 ? n0 : n1; }
        }
        mesh.vertices = vert; mesh.normals = norm;
        mesh.RecalculateBounds();
        foreach (var s in sewn) {
            int q = s.row * cols + s.col, l = s.row * cols + (s.col + cols - 1) % cols, r = s.row * cols + (s.col + 1) % cols;
            Vector3 up = p[q - cols] - p[q], n = Vector3.Cross(p[r] - p[l], up).normalized;
            if (Vector3.Dot(n, p[q] - Middle(s.row)) < 0f) n = -n;
            s.t.localPosition = p[q] + n * s.off;
            if (n.sqrMagnitude > 0.5f && up.sqrMagnitude > 1e-8f) s.t.localRotation = Quaternion.LookRotation(-n, up);
        }
    }

    Vector3 Middle(int row) { Vector3 m = Vector3.zero; for (int i = 0; i < cols; i++) m += p[row * cols + i]; return m / cols; }

    void OnDestroy() { if (Application.isPlaying) Destroy(mesh); }
}
