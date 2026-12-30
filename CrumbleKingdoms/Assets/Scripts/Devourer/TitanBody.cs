using System.Collections.Generic;
using UnityEngine;

// What the child becomes: a starving giant without a face, only a mouth. Torso, skull, jaw and four arms are sculpted meshes
// (DevourerKit.Body) on a small skeleton; a hole turns in his open chest and the sun he swallowed stands behind his head as a
// broken halo. Everything is posed from a few numbers: how far the mouth is open, where the head looks, where each hand is.
// In the endless water he has a mirrored twin (the shaders flip it). Also used, small, for the Devourer back in the arena.
public class TitanBody : MonoBehaviour {
    public static readonly Vector3 Hole = new Vector3(0f, 4.75f, -1.05f), Neck = new Vector3(0f, 8.75f, -0.75f);
    const float UpperLength = 3.4f, ForeLength = 3.3f, HeadSize = 1.3f;

    public class Arm {
        public Vector3 shoulder, pole, rest;             // in the body's space
        public float size, roll, side;
        public Transform upper, fore, palm;
        public Vector3 at;                               // where the wrist is now
        public Vector3? reach;                           // where it is wanted (body space); null = rest
        public Vector3? elbow;                           // the forearm comes from this direction (seen from the wrist) instead of bending by itself
        public float speed = 7f;
        public float busy;                               // until that moment of the song somebody uses it
    }

    public readonly Arm[] arms = new Arm[4];             // 0, 1: the lower pair (left, right); 2, 3: the raised pair
    public Transform head, jaw, halo, hole;
    public float gape = 0.25f, pitch, yaw, tilt;          // wanted: mouth 0..1, head down, head to his left, head on the side
    public float flare, pull, haloPower = 1f, holeOpen = 1f, headSize = 1f;
    float gapeNow = 0.25f, pitchNow, yawNow, tiltNow, throat, sway;
    readonly List<Material> skins = new List<Material>();
    Material headSkin, headTwin, haloMat, haloTwin, holeMat, holeTwin;
    bool mirrored;

    public static TitanBody Create(Transform parent, bool mirrored, float size) {
        TitanBody b = EmpressKit.Pivot("Devourer, risen", parent, Vector3.zero).gameObject.AddComponent<TitanBody>();
        b.transform.localScale = Vector3.one * size;
        b.mirrored = mirrored;
        b.Build(size);
        return b;
    }

    Material Skin(bool twin, float size, bool throaty = false) {
        Material m = DevourerKit.NewMat("Titan");
        m.SetFloat("_Mirror", twin ? 1f : 0f);
        m.SetFloat("_Scale", size);
        m.SetFloat("_Wet", mirrored ? 1f : 0f);
        if (twin) m.renderQueue = 1995;
        skins.Add(m);
        return m;
    }

    void Piece(Transform parent, DevourerKit.Part part, Material m, Material twin, Vector3 scale) {
        CathedralKit.Plain(ModelKit.MeshPart(parent, DevourerKit.Body(part), Vector3.zero, scale, m, default, part.ToString()));
        if (twin != null) CathedralKit.Plain(ModelKit.MeshPart(parent, DevourerKit.Body(part), Vector3.zero, scale, twin, default, part + " in the water"));
    }

    void Build(float size) {
        Material skin = Skin(false, size), twin = mirrored ? Skin(true, size) : null;
        headSkin = Skin(false, size);
        headTwin = mirrored ? Skin(true, size) : null;
        Piece(transform, DevourerKit.Part.Torso, skin, twin, Vector3.one);
        head = EmpressKit.Pivot("Head", transform, Neck);
        head.localScale = Vector3.one * HeadSize;
        Piece(head, DevourerKit.Part.Skull, headSkin, headTwin, Vector3.one);
        jaw = EmpressKit.Pivot("Jaw", head, Vector3.zero);
        Piece(jaw, DevourerKit.Part.Jaw, headSkin, headTwin, Vector3.one);
        for (int i = 0; i < 4; i++) {
            float s = i % 2 == 0 ? -1f : 1f;
            bool low = i < 2;
            Arm a = arms[i] = new Arm {
                side = s, size = low ? 1.1f : 0.9f, roll = low ? 0f : 0.5f,
                shoulder = new Vector3(s * (low ? 2.2f : 1.55f), low ? 6.8f : 5.4f, low ? 0f : 0.3f),
                pole = new Vector3(s * (low ? 5.2f : 4.3f), low ? 4.9f : 6.5f, low ? -0.6f : 1f),
                rest = new Vector3(s * (low ? 4.7f : 6.1f), low ? 1.75f : 9.7f, low ? -3.4f : -0.2f),
            };
            a.at = a.rest;
            a.upper = EmpressKit.Pivot("Upper arm", transform, a.shoulder);
            a.upper.localScale = Vector3.one * a.size;
            Piece(a.upper, DevourerKit.Part.Upper, skin, twin, new Vector3(s, 1f, 1f));
            a.fore = EmpressKit.Pivot("Forearm", transform, a.shoulder);
            a.fore.localScale = Vector3.one * a.size;
            Piece(a.fore, DevourerKit.Part.Fore, skin, twin, new Vector3(s, 1f, 1f));
            a.palm = EmpressKit.Pivot("Palm", a.fore, new Vector3(0f, -4.1f, -0.35f));
        }
        halo = EmpressKit.Pivot("Halo", transform, new Vector3(0f, 10.4f, 2.4f));
        haloMat = DevourerKit.NewMat("Halo");
        CathedralKit.Quad(halo, "Halo", Vector3.zero, Vector2.one * 24f, haloMat);
        hole = EmpressKit.Pivot("Hole", transform, Hole);
        holeMat = DevourerKit.NewMat("Hole");
        CathedralKit.Quad(hole, "Hole", Vector3.zero, new Vector2(2.5f, 3.6f), holeMat);
        if (mirrored) {
            haloTwin = DevourerKit.NewMat("Halo");
            haloTwin.SetFloat("_Mirror", 1f);
            haloTwin.renderQueue = 1992;
            CathedralKit.Quad(halo, "Halo in the water", Vector3.zero, Vector2.one * 24f, haloTwin);
            holeTwin = DevourerKit.NewMat("Hole");
            holeTwin.SetFloat("_Mirror", 1f);
            holeTwin.renderQueue = 1997;
            CathedralKit.Quad(hole, "Hole in the water", Vector3.zero, new Vector2(2.5f, 3.6f), holeTwin);
        }
        Pose(0f);
    }

    // Where his mouth is, in the world.
    public Vector3 Mouth => head.TransformPoint(new Vector3(0f, -0.25f, -1.2f));
    public Vector3 Local(Vector3 world) { return transform.InverseTransformPoint(world); }

    // One step of the pose. He breathes, leans after his head; hands travel to where they are wanted.
    public void Pose(float dt, float beat = 0f) {
        sway += dt;
        float k = 1f - Mathf.Exp(-9f * dt);
        gapeNow = Mathf.Lerp(gapeNow, gape, 1f - Mathf.Exp(-(gape < gapeNow ? 34f : 15f) * dt));
        pitchNow = Mathf.Lerp(pitchNow, pitch, 1f - Mathf.Exp(-14f * dt));
        yawNow = Mathf.Lerp(yawNow, yaw, k);
        tiltNow = Mathf.Lerp(tiltNow, tilt, k);
        flare = Mathf.MoveTowards(flare, 0f, dt * Mathf.Max(0.8f, flare * 3f));
        pull = Mathf.MoveTowards(pull, 0f, dt * 0.8f);
        throat = Mathf.Lerp(throat, gapeNow, k);
        head.localRotation = Quaternion.Euler(6f - pitchNow + 2f * Mathf.Sin(sway * 0.9f) + 4f * beat, yawNow + 3f * Mathf.Sin(sway * 0.47f), tiltNow + 2.5f * Mathf.Sin(sway * 0.61f));
        head.localScale = Vector3.one * HeadSize * headSize;
        jaw.localRotation = Quaternion.Euler(Mathf.LerpUnclamped(-2f, -66f, gapeNow) - 5f * beat * gapeNow, 0f, 0f);
        for (int i = 0; i < 4; i++) {
            Arm a = arms[i];
            Vector3 idle = new Vector3(Mathf.Sin(sway * 0.8f + i * 1.7f) * 0.3f, Mathf.Sin(sway * 1.1f + i * 2.3f) * 0.35f + 0.25f * beat, Mathf.Cos(sway * 0.7f + i) * 0.25f);
            a.at = Vector3.Lerp(a.at, a.reach ?? a.rest + idle, 1f - Mathf.Exp(-a.speed * dt));
            Bend(a);
        }
        foreach (Material m in skins) m.SetFloat("_Flare", flare);
        headSkin.SetFloat("_Throat", throat * (0.75f + 0.5f * beat));
        if (headTwin != null) headTwin.SetFloat("_Throat", throat);
        haloMat.SetFloat("_Power", haloPower * (1f + flare));
        holeMat.SetFloat("_Open", holeOpen);
        holeMat.SetFloat("_Pull", pull);
        if (haloTwin != null) { haloTwin.SetFloat("_Power", haloPower); holeTwin.SetFloat("_Open", holeOpen); holeTwin.SetFloat("_Pull", pull); }
        halo.localRotation = Quaternion.Euler(0f, 0f, sway * 3.2f);
    }

    // Two bones from the shoulder to the hand, the elbow towards its pole; arms that have to reach further than they can, stretch.
    void Bend(Arm a) {
        float u = UpperLength * a.size, f = ForeLength * a.size;
        if (a.elbow.HasValue) {
            Vector3 e = a.at + a.elbow.Value * f;
            Set(a.upper, a.shoulder, e, a.size, Vector3.Distance(a.shoulder, e) / u, 0f);
            Set(a.fore, e, a.at, a.size, 1f, 0f);
            return;
        }
        Vector3 d = a.at - a.shoulder;
        float dist = Mathf.Max(0.5f, d.magnitude), stretch = Mathf.Max(1f, dist / ((u + f) * 0.985f));
        u *= stretch; f *= stretch;
        Vector3 dir = d / dist, pole = Vector3.ProjectOnPlane(a.pole - a.shoulder, dir).normalized;
        float along = (u * u - f * f + dist * dist) / (2f * dist), out2 = Mathf.Sqrt(Mathf.Max(0f, u * u - along * along));
        Vector3 elbow = a.shoulder + dir * along + pole * out2;
        Set(a.upper, a.shoulder, elbow, a.size, stretch, 0f);
        Set(a.fore, elbow, a.at, a.size, stretch, -a.roll * a.side * 57.3f);
    }

    static void Set(Transform t, Vector3 from, Vector3 to, float size, float stretch, float roll) {
        Vector3 down = (to - from).normalized, front = Vector3.ProjectOnPlane(Mathf.Abs(down.z) < 0.95f ? Vector3.forward : Vector3.up, down).normalized;
        t.localPosition = from;
        t.localRotation = Quaternion.LookRotation(front, -down) * Quaternion.Euler(0f, roll, 0f);
        t.localScale = new Vector3(size, size * stretch, size);
    }

    public void Dress(bool sunlit) { halo.gameObject.SetActive(sunlit); }

    void OnDestroy() { foreach (Material m in skins) Destroy(m); foreach (Material m in new[] { haloMat, haloTwin, holeMat, holeTwin }) if (m != null) Destroy(m); }
}

// The globals of HollowCommon.cginc: where his light comes from. Whoever shows him sets them every frame.
public static class HollowLight {
    public static bool Taken;                             // the endless water is on the screen and sets them itself
    static readonly int OId = Shader.PropertyToID("_HlO"), HoleId = Shader.PropertyToID("_HlHole"), HaloId = Shader.PropertyToID("_HlHalo"), StateId = Shader.PropertyToID("_HlState"), RingsId = Shader.PropertyToID("_HlRings");

    public static void Set(Vector3 origin, float water, TitanBody body, float size, float beat, float fury, float strength, float hunger, Vector4[] rings = null, Vector3? lamp = null, float reach = 0f) {
        Shader.SetGlobalVector(OId, new Vector4(origin.x, origin.y, origin.z, water));
        Vector3 hole = body != null ? body.hole.position : origin + Vector3.up * 9999f, halo = body != null ? body.halo.position : origin + new Vector3(0f, 14f, 40f);
        if (lamp.HasValue) hole = halo = lamp.Value;                          // a single light of its own
        Shader.SetGlobalVector(HoleId, new Vector4(hole.x, hole.y, hole.z, lamp.HasValue ? reach : 2.6f * size));
        Shader.SetGlobalVector(HaloId, new Vector4(halo.x, halo.y, halo.z, 6f * size));
        Shader.SetGlobalVector(StateId, new Vector4(beat, fury, strength, hunger));
        if (rings != null) Shader.SetGlobalVectorArray(RingsId, rings);
    }
}
