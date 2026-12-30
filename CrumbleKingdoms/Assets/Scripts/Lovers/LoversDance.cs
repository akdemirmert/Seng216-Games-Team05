using UnityEngine;

// Every step the two of them take, as a function of the song's time (LoversSong: three beats to a bar, a bar is 1.8 seconds). Turning is given by `phi`, the direction from her to him.
public static class LoversDance {
    const float Bar = LoversSong.Bar, Start = LoversSong.Dance;

    static float S(float a, float b, float t) { return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t)); }
    static Vector3 D(float deg) { return new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad), 0f, Mathf.Sin(deg * Mathf.Deg2Rad)); }
    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

    // Both stand face to face, `apart` from hip to hip, round the point c. Hands are left to the caller.
    static void Facing(Vector3 c, float phi, float apart, out Stance her, out Stance him) {
        her = Dancer.Stand(false); him = Dancer.Stand(true);
        her.at = c - D(phi) * apart * 0.52f; him.at = c + D(phi) * apart * 0.48f;
        her.yaw = -90f - phi; him.yaw = 90f - phi;
    }

    // Down, up, up: the body in a waltz.
    static float Rise(float t) { float b = Mathf.Repeat(t - Start, Bar) / Bar; return 0.034f - 0.034f * Mathf.Cos(b * 2f * Mathf.PI); }

    // Ballroom hold: his right hand on her shoulder blade, hers on his arm, the other two joined at the side.
    static void Hold(ref Stance her, ref Stance him, float open) {
        him.right = Dancer.OnChest(her, false, V(0.2f, 0.17f, 0.12f));
        him.rightBend = Dancer.ChestTurn(him) * V(-1f, -0.25f, 0.1f);
        her.left = Dancer.OnChest(him, true, V(-0.34f, 0.5f, -0.08f));
        her.leftBend = Dancer.ChestTurn(her) * V(1f, 0.5f, 0.1f);
        Vector3 side = Dancer.ChestTurn(him) * Vector3.right, joined = (Dancer.OnChest(him, true, V(0f, 0.3f, 0f)) + Dancer.OnChest(her, false, V(0f, 0.36f, 0f))) * 0.5f + side * Mathf.Lerp(0.47f, 0.6f, open) - Vector3.up * 0.03f;
        Clasp(joined, ref her, ref him);
        him.leftBend = Dancer.ChestTurn(him) * V(0.5f, -1f, 0.2f); her.rightBend = Dancer.ChestTurn(her) * V(-0.5f, -1f, 0.2f);
        her.curl = him.curl = 0.42f;
    }

    // His left hand and her right one, palm in palm: the wrists stay a hand's length apart.
    static void Clasp(Vector3 at, ref Stance her, ref Stance him) {
        Vector3 way = V(him.at.x - her.at.x, 0f, him.at.z - her.at.z).normalized;
        him.left = at + way * 0.07f; her.right = at - way * 0.06f;
    }

    public static void Closed(Vector3 c, float phi, float rise, float sway, out Stance her, out Stance him) {
        Facing(c, phi, 0.46f, out her, out him);
        her.at.y = him.at.y = rise;
        her.tip = V(-3f, 0f, -sway); him.tip = V(2f, 0f, sway);
        her.arch = V(-13f, 0f, 0f); him.arch = V(-2f, 0f, 0f);
        her.face = V(8f, -24f, -9f); him.face = V(13f, -6f, 0f);
        Hold(ref her, ref him, 0f);
    }

    // ------------------------------------------------------------------ the whole of it
    public static void Whole(float t, out Stance her, out Stance him) {
        float bar = (t - Start) / Bar;
        // in turn: in each other's arms; she rolls out to his fingertips; turns under his hand; both whirl round, leaning back; he lifts her; in his arms again; as far apart as arms are long; back, and down
        float[] at = { 4f, 6f, 8f, 10f, 12.5f, 14f, 16f };
        int k = 0;
        while (k < at.Length && bar > at[k] - 0.18f) k++;
        Part(k, bar, t, out her, out him);
        float mix = k == 0 ? 1f : Mathf.InverseLerp(at[k - 1] - 0.18f, at[k - 1] + 0.3f, bar);
        if (mix < 1f) {
            Part(k - 1, bar, t, out Stance a, out Stance b);
            mix = Mathf.SmoothStep(0f, 1f, mix);
            her = Stance.Mix(a, her, mix); him = Stance.Mix(b, him, mix);
        }
        LoversReach.Clear(ref her, ref him);
    }

    // Where the couple points at the seams between the parts (degrees; it only ever grows, so that nobody snaps back).
    const float P0 = -60f, P1 = P0 + 720f, P2 = P1 + 60f, P3 = P2 + 60f, P4 = P3 + 1260f, P5 = P4 + 440f, P6 = P5 + 270f, P7 = 2880f + 180f;

    static void Part(int k, float bar, float t, out Stance her, out Stance him) {
        Vector3 c = V(0.35f * Mathf.Sin(bar * 0.55f), 0f, 0.25f * Mathf.Cos(bar * 0.55f) - 0.25f) * (1f - S(11f, 14f, bar));
        float rise = Rise(t);
        switch (k) {
            case 0: {
                float n = Mathf.Floor(bar), e = bar - n;                       // half a turn in a bar, most of it on the first beat
                Closed(c, P0 + (P1 - P0) * (n + Mathf.Lerp(e, Mathf.SmoothStep(0f, 1f, e), 0.75f)) / 4f, rise, 7f * Mathf.Sin(bar * Mathf.PI), out her, out him);
                return;
            }
            case 1: {                                                          // out she goes, one turn and a half in reverse, to the end of his arm
                float u = S(4f, 5f, bar), back = S(5.4f, 6.1f, bar), away = Mathf.Lerp(0.4f, 1.18f, u) - 0.5f * back;
                Facing(c, Mathf.Lerp(P1, P2, S(4f, 6f, bar)), away, out her, out him);
                her.yaw += 360f * u * (bar < 5.4f ? 1f : 1f) - 0f;
                her.at.y = him.at.y = rise * 0.7f;
                her.tip = V(-5f * u, 0f, 10f * u * (1f - back)); him.tip = V(-3f * u, 0f, -7f * u * (1f - back));
                her.arch = V(-10f, 22f * u, 0f); her.face = V(0f, -28f * u, 0f); him.face = V(4f, 0f, 0f);
                Vector3 mid = Vector3.Lerp(Dancer.OnChest(him, true, V(0.2f, 0.3f, -0.2f)), Dancer.OnChest(her, false, V(-0.2f, 0.3f, 0f)), 0.54f) + Vector3.up * 0.04f;
                Clasp(mid, ref her, ref him);
                float roll = Mathf.Sin(Mathf.Clamp01(bar - 4f) * Mathf.PI);        // while she rolls her hands lie on her heart and his is open for her
                roll = Mathf.SmoothStep(0f, 1f, roll * 1.5f);
                him.left = Vector3.Lerp(him.left, Dancer.OnChest(him, true, V(0.5f, 0.3f, -0.3f)), roll); her.right = Vector3.Lerp(her.right, Dancer.OnChest(her, false, V(-0.07f, 0.15f, -0.24f)), roll);
                her.left = Vector3.Lerp(Dancer.OnChest(her, false, V(0.5f, 0.4f, -0.04f)), Dancer.OnChest(her, false, V(0.08f, 0.2f, -0.25f)), roll); him.right = Dancer.OnChest(him, true, V(-0.78f, 0.4f, -0.05f));
                her.leftBend = V(0f, -1f, 0.3f); him.rightBend = V(0f, -1f, 0.3f);
                her.curl = 0.15f; him.curl = 0.3f;
                return;
            }
            case 2: {                                                          // three turns between his open arms
                Facing(c, Mathf.Lerp(P2, P3, S(6f, 8f, bar)), 0.68f, out her, out him);
                float spin = Mathf.Clamp01((bar - 6.05f) / 1.75f);
                her.yaw += 360f + 1080f * Mathf.Lerp(spin, Mathf.SmoothStep(0f, 1f, spin), 0.6f);
                her.at.y = 0.055f; him.at.y = -0.01f;
                her.arch = V(-6f, 0f, 0f); her.face = V(-10f, 0f, 0f); him.face = V(-12f, 0f, 0f); him.tip = V(3f, 0f, 0f);
                him.left = Dancer.OnChest(him, true, V(0.62f, 0.36f, -0.2f)); him.leftBend = Dancer.ChestTurn(him) * V(0.3f, -1f, 0.1f);
                him.right = Dancer.OnChest(him, true, V(-0.6f, 0.22f, -0.22f)); him.rightBend = Dancer.ChestTurn(him) * V(-0.3f, -1f, 0.1f);
                her.left = Dancer.OnChest(her, false, V(0.06f, 0.13f, -0.27f)); her.leftBend = Dancer.ChestTurn(her) * V(1f, -0.1f, -0.1f);
                her.right = Dancer.OnChest(her, false, V(-0.06f, 0.18f, -0.27f)); her.rightBend = Dancer.ChestTurn(her) * V(-1f, -0.1f, -0.1f);
                her.curl = 0.3f; him.curl = 0.4f;
                return;
            }
            case 3: {                                                          // both hands, arms as long as they are, leaning out: the whole sky turns
                float u = Mathf.Clamp01((bar - 7.82f) / 2.3f), phi = Mathf.Lerp(P3, P4, Mathf.Lerp(u, Mathf.SmoothStep(0f, 1f, u), 0.7f)), lean = S(7.9f, 8.5f, bar) * (1f - S(9.6f, 10f, bar));
                Facing(c, phi, Mathf.Lerp(0.6f, 0.98f, lean), out her, out him);
                her.yaw += 1440f;
                her.at.y = -0.03f - 0.03f * lean; him.at.y = -0.03f - 0.04f * lean;
                her.tip = V(-19f * lean, 0f, 0f); him.tip = V(-15f * lean, 0f, 0f);
                her.arch = V(-9f * lean, 0f, 0f); her.face = V(-14f * lean, 0f, 0f); him.face = V(4f, 0f, 0f);
                Vector3 side = Dancer.HipTurn(him) * Vector3.right, mid = Vector3.Lerp(her.at, him.at, 0.52f) + V(0f, 1.14f, 0f);
                Clasp(mid + side * 0.2f, ref her, ref him);
                him.right = him.left - side * 0.4f; her.left = her.right - side * 0.4f;
                him.leftBend = her.rightBend = side - Vector3.up; him.rightBend = her.leftBend = -side - Vector3.up;
                her.curl = him.curl = 0.62f;
                return;
            }
            case 4: {                                                          // up: he has her by the waist and turns; her arms round his neck, she looks down at him, her feet fly behind her
                float up = S(9.95f, 10.6f, bar) * (1f - S(11.75f, 12.5f, bar)), phi = Mathf.Lerp(P4, P5, (bar - 9.82f) / 2.98f);
                Facing(c, phi, Mathf.Lerp(0.46f, 0.42f, up), out her, out him);
                her.yaw += 1440f;
                her.at += Vector3.up * 0.4f * up; him.at.y = -0.02f * up;
                her.tip = V(13f * up, 0f, 0f); her.arch = V(-12f * up - 4f, 0f, 0f); her.face = V(24f * up, 0f, 0f);
                him.tip = V(-7f * up, 0f, 0f); him.arch = V(-5f * up, 0f, 0f); him.face = V(-26f * up, 0f, 0f);
                him.left = Dancer.OnChest(her, false, V(-0.22f, 0.05f, 0f)); him.right = Dancer.OnChest(her, false, V(0.22f, 0.05f, 0f));
                him.leftBend = Dancer.HipTurn(him) * V(1f, -0.3f, 0f); him.rightBend = Dancer.HipTurn(him) * V(-1f, -0.3f, 0f);
                her.left = Dancer.OnChest(him, true, V(-0.3f, 0.53f, -0.02f)); her.right = Dancer.OnChest(him, true, V(0.3f, 0.53f, -0.02f));
                her.leftBend = Dancer.HipTurn(her) * V(1f, -0.2f, 0f); her.rightBend = Dancer.HipTurn(her) * V(-1f, -0.2f, 0f);
                her.feet = S(0.03f, 0.22f, up);
                her.leftFoot = Dancer.OnHip(her, false, V(0.06f, -0.7f, 0.2f)); her.rightFoot = Dancer.OnHip(her, false, V(-0.05f, -0.62f, 0.27f));
                her.leftKnee = her.rightKnee = Dancer.HipTurn(her) * V(0f, -0.6f, -1f);
                her.curl = 0.3f; him.curl = 0.4f;
                return;
            }
            case 5: Closed(c, Mathf.Lerp(P5, P6, (bar - 12.32f) / 1.7f), rise, 6f * Mathf.Sin(bar * Mathf.PI), out her, out him); her.yaw += 1440f; return;
            case 6: {                                                          // as far apart as they can without letting go
                float u = S(13.85f, 14.9f, bar), pull = S(15.35f, 16f, bar), phi = Mathf.Lerp(P6, P7, S(13.8f, 15.2f, bar));
                Facing(c, phi, Mathf.Lerp(Mathf.Lerp(0.4f, 1.3f, u), 0.75f, pull), out her, out him);
                her.yaw += 1440f + 360f * u;
                her.at.y = him.at.y = -0.03f * u;
                her.tip = V(-14f * u * (1f - pull), 0f, 0f); him.tip = V(-13f * u * (1f - pull), 0f, 0f);
                her.arch = V(-8f, 26f * u, 0f); him.arch = V(-3f, -22f * u, 0f); her.face = V(0f, -30f * u, 0f); him.face = V(3f, 22f * u, 0f);
                Vector3 mid = Vector3.Lerp(Dancer.Shoulder(him, true, 1), Dancer.Shoulder(her, false, -1), 0.54f) + Vector3.up * Mathf.Lerp(0.05f, 0.42f * Mathf.Sin(u * Mathf.PI), 1f - Mathf.Abs(u * 2f - 1f));
                Clasp(mid, ref her, ref him);
                float roll = Mathf.SmoothStep(0f, 1f, Mathf.Sin(u * Mathf.PI) * 1.5f);
                him.left = Vector3.Lerp(him.left, Dancer.OnChest(him, true, V(0.5f, 0.3f, -0.3f)), roll); her.right = Vector3.Lerp(her.right, Dancer.OnChest(her, false, V(-0.07f, 0.15f, -0.24f)), roll);
                her.left = Vector3.Lerp(Dancer.OnChest(her, false, V(0.5f, 0.42f, 0f)), Dancer.OnChest(her, false, V(0.08f, 0.2f, -0.25f)), roll); him.right = Dancer.OnChest(him, true, V(-0.76f, 0.42f, 0f));
                her.leftBend = him.rightBend = V(0f, -1f, 0.2f);
                her.curl = 0.3f; him.curl = 0.4f;
                return;
            }
            default: Dip(t, out her, out him); her.yaw += 0f; return;
        }
    }

    // ------------------------------------------------------------------ she lets herself fall back over his arm, one foot on the floor; he has her other knee in his hand. He on the left of the picture, she on the right.
    public static float Gathered(float t) { return S(LoversSong.Dip + 0.9f, LoversSong.Kiss - 0.6f, t); }

    static void Dip(float t, out Stance her, out Stance him) {
        const float Turns = 2880f;                                             // where all that turning has brought them
        float near = S(LoversSong.Dip - 0.2f, LoversSong.Dip + 0.9f, t), down = S(LoversSong.Dip + 0.7f, LoversSong.Kiss - 0.5f, t), kiss = S(LoversSong.Kiss - 0.9f, LoversSong.Kiss, t), breath = 0.012f * Mathf.Sin((t - LoversSong.Kiss) * 1.5f);
        her = Dancer.Stand(false); him = Dancer.Stand(true);
        // she: her yaw ends at +90 (looking to the left), his at -90
        her.yaw = -90f - (Turns + 180f) + 1800f; him.yaw = 90f - (Turns + 180f);
        her.at = V(0.22f, Mathf.Lerp(0f, -0.2f, down) - breath, 0f);
        her.tip = V(Mathf.Lerp(-4f, -47f, down), 0f, 0f); her.arch = V(Mathf.Lerp(-6f, -15f, down), 0f, 0f); her.face = V(Mathf.Lerp(-4f, 24f, down), 0f, -13f * kiss);
        him.at = V(-0.2f, Mathf.Lerp(0f, -0.1f, down), 0f);
        him.tip = V(Mathf.Lerp(2f, 24f, down), 0f, 0f); him.arch = V(Mathf.Lerp(0f, 25f, down), 0f, 0f); him.face = V(Mathf.Lerp(12f, 8f, down), 0f, -15f * kiss);
        // his mouth comes to hers: whatever is missing, his whole body gives
        Vector3 gap = Dancer.Lips(her, false) - Dancer.Lips(him, true) + V(-0.13f, 0.12f, 0f) * (1f - kiss) - V(0.012f, -0.006f, 0f);
        him.at += V(gap.x, gap.y, gap.z) * Mathf.Lerp(0.55f, 1f, down);

        him.feet = down; him.leftFoot = V(0.2f, 0.075f, 0.36f); him.rightFoot = V(-0.6f, 0.11f, -0.06f); him.leftKnee = V(1f, 0.1f, 0.9f); him.rightKnee = V(0.55f, -0.2f, -0.5f);
        her.feet = down; her.rightFoot = V(0.14f, 0.07f, 0f); her.rightKnee = V(-1f, 0.1f, -0.3f);
        Vector3 hip = Dancer.HipAt(her, false), knee = V(-0.26f, 0.27f, -0.21f);           // her left leg, on our side: the knee at his waist
        her.leftKnee = V(-0.5f, 1f, -0.25f); her.leftFoot = Vector3.Lerp(V(0.06f, 0.07f, -0.1f), hip + knee + V(-0.21f, -0.29f, -0.01f), S(0f, 1f, down));

        Vector3 back = Dancer.OnChest(her, false, V(-0.02f, 0.15f, 0.17f));
        him.left = back; him.leftBend = V(0.2f, -0.6f, 1f);
        him.right = Vector3.Lerp(Dancer.OnHip(her, false, V(0.13f, 0.08f, 0.05f)), hip + knee * 0.8f + V(0.03f, -0.105f, -0.075f), down); him.rightBend = V(-0.7f, -0.4f, -1f);
        her.left = Vector3.Lerp(Dancer.OnChest(him, true, V(-0.24f, 0.4f, -0.08f)), Dancer.OnChest(him, true, V(-0.17f, 0.52f, -0.07f)), down); her.leftBend = V(0.3f, -0.8f, -1f);
        her.right = Dancer.OnChest(him, true, V(0.12f, 0.45f, 0.12f)); her.rightBend = V(0.5f, 0.2f, 1f);
        her.shut = him.shut = S(LoversSong.Kiss - 1.2f, LoversSong.Kiss - 0.4f, t);
        her.curl = 0.25f; him.curl = 0.35f;
    }

    // ------------------------------------------------------------------ afterwards: as long as they like
    // The waltz without an end; `t` is any time.
    public static void Round(float t, out Stance her, out Stance him) {
        float bar = t / Bar, n = Mathf.Floor(bar), e = bar - n;
        Closed(V(0.3f * Mathf.Sin(bar * 0.55f), 0f, 0.2f * Mathf.Cos(bar * 0.55f)), 40f + 180f * (n + Mathf.Lerp(e, Mathf.SmoothStep(0f, 1f, e), 0.75f)), 0.034f - 0.034f * Mathf.Cos(e * 2f * Mathf.PI), 6f * Mathf.Sin(bar * Mathf.PI), out her, out him);
        LoversReach.Clear(ref her, ref him);
    }

    // Towards an enemy on the right (+x), who stands `up` degrees above the horizon: he has his arm round her, their free hands lie one on the other and point there.
    public static void Point(float t, float up, out Stance her, out Stance him) {
        her = Dancer.Stand(false); him = Dancer.Stand(true);
        float breath = 0.006f * Mathf.Sin(t * 1.8f), a = up * Mathf.Deg2Rad;
        him.at = V(-0.2f, breath, 0.16f); her.at = V(0.17f, breath, -0.17f);
        him.yaw = -52f; her.yaw = -46f;
        him.tip = V(3f, 0f, 0f); her.tip = V(-2f, 0f, -4f); her.face = V(-up * 0.25f, -8f, -8f); him.face = V(2f - up * 0.25f, -8f, 4f);
        him.right = Dancer.OnHip(her, false, V(-0.15f, 0.12f, 0.06f)); him.rightBend = V(-0.6f, -0.5f, 0.6f);
        Vector3 dir = V(Mathf.Cos(a), Mathf.Sin(a), -0.22f).normalized, hand = Dancer.Shoulder(her, false, 1) + dir * 0.5f;
        her.left = hand; him.left = Vector3.Lerp(Dancer.Shoulder(him, true, 1) + dir * 0.6f, hand + V(-0.03f, -0.03f, 0.05f), 0.6f);
        her.leftBend = V(0f, -1f, -0.4f); him.leftBend = V(0f, -1f, 0.4f);
        her.right = Dancer.OnChest(him, true, V(-0.08f, 0.2f, -0.24f)); her.rightBend = V(-0.4f, -1f, -0.3f);
        her.curl = him.curl = 0.12f;
        LoversReach.Clear(ref her, ref him);
    }

    // k = 0: hands gathered at their hearts; 1: flung out towards the enemy. She turns once under his arm on the way.
    public static void Fling(float k, float up, out Stance her, out Stance him) {
        Point(0f, up, out Stance a, out Stance b);
        her = a; him = b;
        float wind = Mathf.Sin(Mathf.Clamp01(k / 0.72f) * Mathf.PI), go = S(0.6f, 0.86f, k);
        her.yaw = a.yaw - 360f * S(0.05f, 0.72f, k);
        her.at = Vector3.Lerp(V(-0.02f, 0.03f, -0.24f), V(0.42f, 0.02f, -0.12f), go); him.at = V(-0.24f - 0.05f * wind, -0.03f * wind, 0.08f);
        Vector3 over = her.at + V(-0.05f, 1.84f, 0.05f), heart = Dancer.OnChest(her, false, V(0.02f, 0.2f, -0.24f)), dir = V(Mathf.Cos(up * Mathf.Deg2Rad), Mathf.Sin(up * Mathf.Deg2Rad), -0.15f).normalized;
        him.left = Vector3.Lerp(over, Dancer.Shoulder(him, true, 1) + dir * 0.6f, go); her.right = Vector3.Lerp(over, him.left, go);
        her.rightBend = V(-0.5f, -0.6f, 0.3f);
        her.left = Vector3.Lerp(heart, Dancer.Shoulder(her, false, 1) + dir * 0.53f, go);
        him.right = Dancer.OnChest(him, true, Vector3.Lerp(V(-0.3f, 0.12f, -0.3f), V(-0.72f, 0.46f, 0f), go)); him.rightBend = V(-0.5f, -1f, 0f);
        her.tip = V(Mathf.Lerp(-3f, 12f, go), 0f, 0f); him.tip = V(Mathf.Lerp(-6f, 9f, go), 0f, 0f);
        her.curl = Mathf.Lerp(0.6f, 0.05f, go); him.curl = 0.3f;
        LoversReach.Clear(ref her, ref him);
    }

    // One bow: he holds it, she stands at his shoulder, and both have a hand on the string when it goes back. draw 0..1, then loose.
    public static Vector3 Grip(float up) { return V(0f, 1.32f, -0.2f) + Quaternion.Euler(0f, 0f, up) * V(0.62f, 0f, 0f); }
    public static void Bow(float draw, float up, out Stance her, out Stance him) {
        her = Dancer.Stand(false); him = Dancer.Stand(true);
        him.at = V(-0.02f, -0.03f, 0.18f); her.at = V(-0.7f, -0.01f, 0.16f);
        him.yaw = -14f; her.yaw = -62f;
        him.tip = V(-3f * draw, 0f, 0f); her.tip = V(-3f * draw, 0f, 0f); him.face = V(-up * 0.4f, -52f, 0f); her.face = V(-up * 0.4f, -14f, 0f);
        Vector3 grip = Grip(up), nock = Vector3.Lerp(grip, V(0f, 1.32f, -0.2f) + Quaternion.Euler(0f, 0f, up) * V(-0.12f, 0f, 0f), draw);
        him.left = grip + V(0f, -0.03f, 0f); him.leftBend = V(0.4f, -1f, 0.1f);
        him.right = nock + V(-0.02f, -0.03f, -0.02f); him.rightBend = V(-1f, -0.8f, -0.5f);
        her.left = Vector3.Lerp(Dancer.OnChest(him, true, V(-0.4f, 0.5f, 0f)), nock + V(-0.08f, 0.05f, 0.02f), S(0.5f, 0.95f, draw)); her.leftBend = V(0.2f, -0.6f, 1f);
        her.right = Dancer.OnChest(her, false, V(-0.05f, 0.18f, -0.26f)); her.rightBend = V(-0.4f, -1f, -0.4f);
        her.curl = him.curl = 0.7f;
    }

    // ------------------------------------------------------------------ the one who comes: leaning down over the edge of the clouds, a hand stretched out to `goal` (all in the giant's own space). grip 0..1.
    public static Stance Down(bool him, Vector3 shoulder, Vector3 goal, float grip, float lift) {
        Stance s = Dancer.Stand(him);
        s.tip = V(Mathf.Lerp(66f, 40f, lift), 0f, 0f); s.arch = V(Mathf.Lerp(14f, 4f, lift), him ? -8f : 8f, 0f); s.face = V(Mathf.Lerp(-34f, 6f, lift), 0f, him ? 9f : -9f);
        int side = him ? -1 : 1;                                                // his right, her left: the arm that is nearer to the middle
        s.at += shoulder - Dancer.Shoulder(s, him, side);
        Vector3 other = Dancer.OnChest(s, him, V(-side * 0.42f, 0.36f, -0.34f));
        if (side > 0) { s.left = goal; s.right = other; } else { s.right = goal; s.left = other; }
        s.leftBend = V(0.7f, 0.2f, 0.5f); s.rightBend = V(-0.7f, 0.2f, 0.5f);
        s.feet = 1f; s.leftFoot = Dancer.OnHip(s, him, V(0.1f, -0.72f, 0.12f)); s.rightFoot = Dancer.OnHip(s, him, V(-0.1f, -0.72f, 0.1f));
        s.leftKnee = s.rightKnee = Dancer.HipTurn(s) * V(0f, 0f, -1f);
        s.curl = grip;
        return s;
    }

    // Both hands held out like a bowl in front of the heart; what lies in them is at `Bowl`.
    public static Vector3 Bowl(bool him) { return V(0f, him ? 1.3f : 1.16f, -0.36f); }
    public static Stance Cup(bool him, float open) {
        Stance s = Dancer.Stand(him);
        Vector3 b = Bowl(him);
        s.left = b + V(0.075f + 0.3f * open, -0.1f, 0.02f); s.right = b + V(-0.075f - 0.3f * open, -0.1f, 0.02f);
        s.leftBend = V(0.7f, -1f, 0f); s.rightBend = V(-0.7f, -1f, 0f);
        s.face = V(20f - 26f * open, 0f, 0f); s.curl = 0.3f;
        return s;
    }

    // ------------------------------------------------------------------ standing still, for a picture: his arm round her, her hand on his heart, both looking at us
    public static void Portrait(float t, out Stance her, out Stance him) {
        her = Dancer.Stand(false); him = Dancer.Stand(true);
        him.at = V(0.29f, 0f, 0.06f); her.at = V(-0.29f, 0f, -0.04f);
        him.yaw = 16f; her.yaw = -24f;
        him.tip = V(0f, 0f, 1f); her.tip = V(0f, 0f, -1f); her.arch = V(-4f, 0f, -1f);
        her.face = V(2f, 6f, -3f); him.face = V(6f, 0f, 2f);
        him.right = Dancer.OnHip(her, false, V(-0.14f, 0.14f, 0.02f)); him.rightBend = V(-0.6f, -0.4f, 1f);
        her.left = Dancer.OnChest(him, true, V(0.02f, 0.25f, -0.27f)); her.leftBend = V(0.4f, -1f, -0.3f);
        him.left = V(0.62f, 0.93f, -0.05f);
        her.right = V(-0.5f, 0.86f, -0.12f);
        her.curl = him.curl = 0.25f;
        LoversReach.Clear(ref her, ref him);
    }
}
