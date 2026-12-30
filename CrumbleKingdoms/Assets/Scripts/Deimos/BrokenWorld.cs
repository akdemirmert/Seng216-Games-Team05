using System.Collections.Generic;
using UnityEngine;

// The world as a ball under his fists: two halves and what glows between them. Crack 0..1 runs the cracks out from where he strikes, Gap is the rift there (half as
// wide as that, radius 1) and Reach how far round the world it has run (radians); Split 0..1 pulls the halves apart, Burst throws it into pieces.
public class BrokenWorld : MonoBehaviour {
    public float crack, heat, split, gap, reach;
    public readonly Transform[] half = new Transform[2];
    readonly Material[] mats = new Material[2];
    Transform core;
    public float near;                                       // 1: we stand on it, so its cracks and fields are drawn finer
    Material coreMat;
    readonly List<(Transform t, Vector3 speed, Vector3 spin)> pieces = new List<(Transform, Vector3, Vector3)>();
    bool burst;

    public static BrokenWorld Create(Transform parent, Vector3 middle, float radius) {
        BrokenWorld w = EmpressKit.Pivot("World", parent, middle).gameObject.AddComponent<BrokenWorld>();
        w.transform.localScale = Vector3.one * radius;
        Shader s = Resources.Load<Shader>("Deimos/World");
        for (int i = 0; i < 2; i++) {
            w.mats[i] = new Material(s) { name = "Deimos world" };
            w.mats[i].SetFloat("_Side", i == 0 ? -1f : 1f);
            w.half[i] = EmpressKit.Pivot(i == 0 ? "Left half" : "Right half", w.transform, Vector3.zero);
            CathedralKit.Plain(ModelKit.MeshPart(w.half[i], MeshKit.Rock(1f, 0, 0f, 5), Vector3.zero, Vector3.one, w.mats[i]));
        }
        w.core = EmpressKit.Pivot("Core", w.transform, Vector3.zero);
        w.coreMat = Mats.Emissive(new Color(1f, 0.5f, 0.15f), new Color(3f, 1.25f, 0.3f));
        CathedralKit.Plain(ModelKit.MeshPart(w.core, MeshKit.Rock(0.42f, 3, 0.05f, 3), Vector3.zero, Vector3.one, w.coreMat));
        w.Apply();
        return w;
    }

    public Transform Core => core;

    // The edge of the rift under his right (1) or left (-1) hand, in the world.
    public Vector3 Lip(float side) { return half[side < 0f ? 0 : 1].TransformPoint(new Vector3(side * gap, 0.99f, -0.12f)); }

    void Apply() {
        for (int i = 0; i < 2; i++) {
            float s = i == 0 ? -1f : 1f, e = split * split;
            half[i].localPosition = new Vector3(s * 0.55f * e, -0.06f * e, 0f);
            half[i].localRotation = Quaternion.Euler(0f, 0f, -s * 17f * e);                  // they open at the top, where his fists went in
            mats[i].SetFloat("_Crack", crack);
            mats[i].SetFloat("_Heat", heat);
            mats[i].SetFloat("_Gap", gap);
            mats[i].SetFloat("_Reach", Mathf.Max(reach, 0.001f));
            mats[i].SetFloat("_Near", near);
        }
        core.localScale = Vector3.one * (0.9f + 0.25f * split);
    }

    public void Burst(int seed = 5) {
        if (burst) return;
        burst = true;
        System.Random r = new System.Random(seed);
        float R(float a, float b) { return a + (float)r.NextDouble() * (b - a); }
        Material rock = Mats.Lit(new Color(0.13f, 0.14f, 0.15f), 0.15f), hot = Mats.Emissive(new Color(0.4f, 0.16f, 0.06f), new Color(2.6f, 0.95f, 0.22f));
        for (int i = 0; i < 90; i++) {
            Vector3 d = new Vector3(R(-1f, 1f), R(-1f, 1f), R(-1f, 0.6f)).normalized;
            float size = R(0.05f, 0.22f) * (i < 8 ? 1.6f : 1f);
            Transform t = EmpressKit.Pivot("Piece", transform, d * R(0.45f, 0.95f), new Vector3(R(0f, 360f), R(0f, 360f), 0f));
            CathedralKit.Plain(ModelKit.MeshPart(t, MeshKit.Rock(size, i % 12, 0.35f, 1), Vector3.zero, Vector3.one, rock));
            CathedralKit.Plain(ModelKit.MeshPart(t, MeshKit.Rock(size * 0.86f, i % 12, 0.3f, 1), -t.InverseTransformDirection(transform.TransformDirection(d)) * size * 0.3f, Vector3.one, hot));
            pieces.Add((t, d * R(0.5f, 1.7f), new Vector3(R(-90f, 90f), R(-90f, 90f), R(-90f, 90f))));
        }
        foreach (Transform h in half) h.gameObject.SetActive(false);
    }

    void Update() {
        if (!burst) { Apply(); return; }
        float dt = Time.deltaTime;
        core.localScale *= Mathf.Exp(-3.2f * dt);
        for (int i = 0; i < pieces.Count; i++) {
            var p = pieces[i];
            p.t.localPosition += p.speed * dt;
            p.t.Rotate(p.spin * dt);
            pieces[i] = (p.t, p.speed * Mathf.Exp(-0.9f * dt), p.spin);
        }
    }

    void OnDestroy() { foreach (Material m in mats) Destroy(m); }
}
