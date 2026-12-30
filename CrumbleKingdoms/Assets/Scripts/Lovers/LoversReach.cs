using UnityEngine;

// The steps say where a hand goes; this finds a way for the arm that leads through nobody: not through a chest, a head or another arm, hers or his.
public static class LoversReach {
    struct Arm { public bool him; public int side; public Vector3 root, to, bend, elbow, wrist, tip, pushE, pushW; public float u, f, r, thin; }
    struct Trunk { public Vector3 at, head; public Quaternion turn, back; public bool him; }

    static readonly Arm[] arms = new Arm[4];                 // hers right, left, his right, left
    static readonly Trunk[] trunks = new Trunk[2];

    public static void Clear(ref Stance her, ref Stance him) {
        for (int p = 0; p < 2; p++) {
            Stance s = p == 0 ? her : him;
            Dancer.Size z = p == 0 ? Dancer.Hers : Dancer.His;
            Quaternion turn = Dancer.ChestTurn(s);
            trunks[p] = new Trunk { him = p == 1, turn = turn, back = Quaternion.Inverse(turn), at = Dancer.OnChest(s, p == 1, Vector3.zero), head = Dancer.OnChest(s, p == 1, Vector3.up * z.neck) + turn * Quaternion.Euler(-s.face.x, s.face.y, s.face.z) * new Vector3(0f, 0.235f, 0f) };
            for (int i = 0; i < 2; i++) arms[p * 2 + i] = new Arm { him = p == 1, side = i * 2 - 1, root = Dancer.Shoulder(s, p == 1, i * 2 - 1), to = i == 0 ? s.right : s.left, bend = Outward(i == 0 ? s.rightBend : s.leftBend, turn, i * 2 - 1), u = z.upper, f = z.fore, r = p == 0 ? 0.052f : 0.092f, thin = p == 0 ? 0.044f : 0.076f };
        }
        bool joined = (her.right - him.left).magnitude < 0.2f, both = (her.left - him.right).magnitude < 0.2f;
        for (int n = 0; n < 14; n++) {
            for (int i = 0; i < 4; i++) Fold(ref arms[i]);
            for (int i = 0; i < 4; i++) Feel(i, joined && (i == 0 || i == 3) ? 3 - i : both && (i == 1 || i == 2) ? 3 - i : -1);
            if (joined) arms[0].pushW = arms[3].pushW = arms[0].pushW + arms[3].pushW;
            if (both) arms[1].pushW = arms[2].pushW = arms[1].pushW + arms[2].pushW;
            for (int i = 0; i < 4; i++) {
                Arm a = arms[i];
                a.to = a.wrist + Vector3.ClampMagnitude(a.pushW * 0.4f, 0.05f);
                Vector3 off = a.elbow + Vector3.ClampMagnitude(a.pushE * 0.7f, 0.09f) - a.root, dir = (a.to - a.root).normalized;
                off = Vector3.ProjectOnPlane(off, dir);
                if (off.sqrMagnitude > 1e-5f) a.bend = Vector3.Lerp(a.bend, off.normalized, 0.7f).normalized;
                arms[i] = a;
            }
        }
        her.right = arms[0].to; her.left = arms[1].to; him.right = arms[2].to; him.left = arms[3].to;
        her.rightBend = arms[0].bend; her.leftBend = arms[1].bend; him.rightBend = arms[2].bend; him.leftBend = arms[3].bend;
    }

    // An elbow points away from its own body, whichever way that has turned.
    static Vector3 Outward(Vector3 bend, Quaternion turn, int side) {
        Vector3 b = Quaternion.Inverse(turn) * bend.normalized;
        b.x = side * Mathf.Max(b.x * side, 0.35f);
        return (turn * b).normalized;
    }

    static void Fold(ref Arm a) {
        Vector3 d = a.to - a.root;
        float far = Mathf.Clamp(d.magnitude, Mathf.Abs(a.u - a.f) + 0.05f, (a.u + a.f) * 0.99f), along = (a.u * a.u - a.f * a.f + far * far) / (2f * far);
        Vector3 dir = d.normalized;
        a.elbow = a.root + dir * along + Vector3.ProjectOnPlane(a.bend, dir).normalized * Mathf.Sqrt(Mathf.Max(0f, a.u * a.u - along * along));
        a.wrist = a.root + dir * far;
        a.tip = a.wrist + (a.wrist - a.elbow).normalized * (a.him ? 0.13f : 0.1f);
        a.pushE = a.pushW = Vector3.zero;
    }

    // What touches the arm pushes: near the elbow the elbow, near the hand the hand.
    static void Feel(int i, int holds) {
        Arm a = arms[i];
        for (int k = 0; k < 8; k++) {
            bool upper = k < 3;
            float t = upper ? 0.5f + 0.25f * k : k < 7 ? (k - 2) * 0.25f : 1.35f;
            Vector3 p = upper ? Vector3.Lerp(a.root, a.elbow, t) : k < 7 ? Vector3.Lerp(a.elbow, a.wrist, t) : a.tip, push = Vector3.zero;
            float r = upper ? a.r : k < 7 ? a.thin : a.thin * 0.6f;
            for (int o = 0; o < 2; o++) {
                bool own = trunks[o].him == a.him;
                if (!own || !upper || k > 0) push += Out(trunks[o], p, r);
                if (!own || !upper) { Vector3 d = p - trunks[o].head; float deep = r + 0.238f - d.magnitude; if (deep > 0f) push += d.normalized * deep; }
            }
            for (int j = 0; j < 4; j++) {
                if (j == i || arms[j].him == a.him) continue;
                bool hand = k >= 6;
                push += Off(p, r, arms[j].root, arms[j].elbow, arms[j].r) * 0.6f;
                if (!(hand && j == holds)) push += Off(p, r, arms[j].elbow, arms[j].wrist, arms[j].thin) * 0.6f;
            }
            if (upper) a.pushE += push * (0.6f * t / 0.75f);
            else if (k < 7) { a.pushE += push * (1f - t); a.pushW += push * t; }
            else a.pushW += push * 0.7f;
        }
        arms[i] = a;
    }

    static Vector3 Off(Vector3 p, float r, Vector3 a, Vector3 b, float s) {
        Vector3 ab = b - a, d = p - a - ab * Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
        float deep = r + s - d.magnitude;
        return deep > 0f ? d.normalized * deep : Vector3.zero;
    }

    // A trunk is an oval that widens towards the shoulders and closes at the neck.
    static Vector3 Out(in Trunk b, Vector3 p, float r) {
        Vector3 q = b.back * (p - b.at);
        float chest = b.him ? 0.33f : 0.28f, top = b.him ? 0.44f : 0.37f;
        if (q.y < -0.2f || q.y > top) return Vector3.zero;
        float k = Mathf.Clamp01(q.y / chest), x = b.him ? Mathf.Lerp(0.185f, 0.285f, k) : Mathf.Lerp(0.125f, 0.172f, k), z = x * 0.82f;
        if (q.y > chest) { float n = Mathf.InverseLerp(top, chest, q.y); x *= Mathf.Lerp(0.4f, 1f, n); z *= Mathf.Lerp(0.4f, 1f, n); }
        Vector3 e = new Vector3(q.x / x, 0f, q.z / z), flat = new Vector3(q.x, 0f, q.z);
        float m = e.magnitude;
        if (m < 1e-4f) return b.turn * Vector3.back * z;
        float deep = r + flat.magnitude / m - flat.magnitude;
        return deep > 0f ? b.turn * new Vector3(e.x / x, 0f, e.z / z).normalized * deep : Vector3.zero;
    }
}
