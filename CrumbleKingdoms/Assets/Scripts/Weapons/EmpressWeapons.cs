using System.Collections.Generic;
using UnityEngine;

// The Empress: two classes in one. Alive she is weak on purpose (50 health, four simple tricks); when a rival kills her
// she rises as the Death Empress with four other weapons (Battle/EmpressRebirth.cs plays the scene and makes the change).
//   EmpressWeaponsPoison.cs   Poison Vial: blocks and commanders it touches rot for two more turns
//   EmpressWeaponsBeam.cs     Beam of Light (straight, bursts on what it touches) and Blood Price (costs her 10-15 health)
//   EmpressWeaponsEye.cs      Watching Eye: burns half of the enemy's throws out of the air for two enemy turns
//   DeathEmpressWeapons.cs    Shadow Grasp, Descend, Umbral Shell, Exile
//   EmpressFx.cs              pentagrams, cut shock waves, feathers, shadows   EmpressSounds.cs  her synthesised sounds
// Her looks are in World/EmpressLook.cs, the shaders and her music in Resources/Empress.
static class EmpressWeapons {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register() {
        WeaponFactory.Register(WeaponId.PoisonVial, EmpressVial.Fire, EmpressVial.Model);
        WeaponFactory.Register(WeaponId.LightBeam, EmpressBeam.Fire, EmpressBeam.Model);
        WeaponFactory.Register(WeaponId.BloodPrice, EmpressBlood.Fire, EmpressBlood.Model);
        WeaponFactory.Register(WeaponId.WatchingEye, EmpressEyeCast.Fire, EmpressEyeCast.Model);
        WeaponFactory.Register(WeaponId.ShadowGrasp, EmpressGrasp.Fire, EmpressGrasp.Model);
        WeaponFactory.Register(WeaponId.Descend, EmpressShard.Fire, EmpressShard.Model);
        WeaponFactory.Register(WeaponId.UmbralShell, EmpressShellCast.Fire, EmpressShellCast.Model);
        WeaponFactory.Register(WeaponId.Exile, EmpressExile.Fire, EmpressExile.Model);
    }
}

public static class EmpressKit {
    public static readonly Color Blood = new Color(0.62f, 0.02f, 0.06f);
    public static readonly Color BloodHdr = new Color(2.6f, 0.12f, 0.2f);
    public static readonly Color Venom = new Color(0.42f, 0.86f, 0.2f);
    public static readonly Color VenomHdr = new Color(0.9f, 2.6f, 0.4f);
    public static readonly Color Light = new Color(1f, 0.93f, 0.76f);
    public static readonly Color LightHdr = new Color(3.4f, 2.9f, 2f);
    public static readonly Color Bone = new Color(0.9f, 0.86f, 0.82f);
    public static readonly Color Ink = new Color(0.02f, 0.012f, 0.018f);

    static readonly Dictionary<string, Shader> shaders = new Dictionary<string, Shader>();
    static Material shadow, shadowDim;

    // A new material with one of her shaders (Resources/Empress). The caller owns it.
    public static Material NewMat(string shader) {
        if (!shaders.TryGetValue(shader, out Shader s) || s == null) shaders[shader] = s = Resources.Load<Shader>("Empress/" + shader);
        return new Material(s) { name = "Empress " + shader };
    }

    // The black of the Death Empress: no light, a burning edge (ShadowMat) or barely one (ShadowDimMat).
    public static Material ShadowMat { get { if (shadow == null) shadow = NewMat("Shadow"); return shadow; } }
    public static Material ShadowDimMat {
        get {
            if (shadowDim == null) { shadowDim = NewMat("Shadow"); shadowDim.SetColor("_Rim", new Color(0.55f, 0.03f, 0.05f)); }
            return shadowDim;
        }
    }

    // Flat black, and the eight pushed copies that draw the one line round it.
    static Material black;
    static Material[] lines;
    public static Material BlackMat { get { if (black == null) { black = NewMat("Silhouette"); black.renderQueue = 2005; } return black; } }
    public static Material[] LineMats {
        get {
            if (lines != null && lines[0] != null) return lines;
            lines = new Material[8];
            for (int i = 0; i < 8; i++) {
                float a = i * Mathf.PI / 4f;
                lines[i] = NewMat("Silhouette");
                lines[i].SetColor("_Color", new Color(1.9f, 0.08f, 0.12f));
                lines[i].SetVector("_Push", new Vector4(Mathf.Cos(a), Mathf.Sin(a), 0.013f, 0f));
                lines[i].SetFloat("_Depth", 0f);
                lines[i].renderQueue = 2004;
            }
            return lines;
        }
    }

    public static Material EyeBallMat => Mats.Lit(new Color(0.93f, 0.88f, 0.84f), 0.75f);
    public static Material IrisMat => Mats.Emissive(new Color(0.7f, 0.04f, 0.06f), new Color(1.8f, 0.1f, 0.12f), 0.6f);
    public static Material PupilMat => Mats.Lit(new Color(0.01f, 0.005f, 0.005f), 0.9f);
    public static Material BloodMat => Mats.Emissive(Blood, new Color(0.5f, 0.01f, 0.03f), 0.85f);

    // Effects are drawn just in front of the blocks (see VFX.FrontZ).
    // In the Musician's cathedral, far from the arena, they stay where they are.
    public static Vector3 Front(Vector3 p) { return p.x > 2000f ? p : new Vector3(p.x, p.y, Mathf.Min(p.z, VFX.FrontZ)); }

    // The nearest enemy commander still standing (by where he is, not where his fortress is).
    public static Commander NearestEnemy(Fortress f) {
        Commander best = null;
        float bestD = float.MaxValue;
        if (BattleManager.I == null || f.commander == null) return null;
        foreach (Fortress e in BattleManager.I.EnemiesOf(f)) {
            if (!e.CommanderAlive) continue;
            float d = Mathf.Abs(e.commander.transform.position.x - f.commander.transform.position.x);
            if (d < bestD) { bestD = d; best = e.commander; }
        }
        return best;
    }

    public static Transform Pivot(string name, Transform parent, Vector3 at, Vector3 euler = default) {
        Transform t = ModelKit.Root(name, parent).transform;
        t.localPosition = at;
        t.localRotation = Quaternion.Euler(euler);
        return t;
    }

    // An eyeball of radius r looking along the pivot's -z: ball, veins, iris, slit. Returns the ball's pivot.
    public static Transform EyeBall(Transform parent, Vector3 at, float r) {
        Transform t = Pivot("Eyeball", parent, at);
        ModelKit.MeshPart(t, MeshKit.Rock(r, 0, 0f, 2), Vector3.zero, Vector3.one, EyeBallMat);
        ModelKit.MeshPart(t, MeshKit.Rock(r * 0.56f, 0, 0f, 2), new Vector3(0f, 0f, -r * 0.62f), new Vector3(1f, 1f, 0.72f), IrisMat);
        ModelKit.MeshPart(t, MeshKit.Rock(r * 0.4f, 0, 0f, 1), new Vector3(0f, 0f, -r * 0.83f), new Vector3(0.3f, 1.05f, 0.6f), PupilMat);
        for (int k = 0; k < 9; k++) {                       // burst veins running round from the back
            float a = k * 40f * Mathf.Deg2Rad, b = a + 0.35f * Mathf.Sin(k * 2.1f);
            Vector3 p0 = new Vector3(Mathf.Cos(a) * 0.72f, Mathf.Sin(a) * 0.72f, 0.7f) * r, p1 = new Vector3(Mathf.Cos(b) * 0.93f, Mathf.Sin(b) * 0.93f, -0.34f) * r;
            Rod(t, p0 * 1.02f, p1 * 1.02f, r * 0.035f, r * 0.012f, BloodMat);
        }
        return t;
    }

    // A tapered rod from a to b.
    public static Transform Rod(Transform parent, Vector3 a, Vector3 b, float r0, float r1, Material m) {
        Transform t = Pivot("Rod", parent, a);
        Vector3 d = b - a;
        t.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
        ModelKit.MeshPart(t, WorldMeshes.Frustum(5, r0, r1, d.magnitude), Vector3.zero, Vector3.one, m);
        return t;
    }

    static Mesh wingSpace;

    // The quad FlameWings draws on: wing space, the root of both wings at (0,0).
    public static Mesh WingSpace() {
        if (wingSpace != null) return wingSpace;
        wingSpace = new Mesh { name = "Wing space" };
        wingSpace.vertices = new[] { new Vector3(-2.5f, -1.3f, 0f), new Vector3(-2.5f, 1.9f, 0f), new Vector3(2.5f, 1.9f, 0f), new Vector3(2.5f, -1.3f, 0f) };
        wingSpace.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
        wingSpace.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        wingSpace.RecalculateNormals();
        wingSpace.RecalculateBounds();
        return wingSpace;
    }
}
