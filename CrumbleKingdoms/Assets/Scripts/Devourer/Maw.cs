using UnityEngine;

// We are in his mouth. Two rows of teeth, sculpted for this one look from very close (Resources/Devourer/Maw.bytes), hang on the
// camera and come into the picture from above and below. They wait there; then they shut, once (Snap), and tear open again on whatever is out
// there by then (Rip).
public class Maw : MonoBehaviour {
    const float Seen = 40f, Way = 21f, Hinge = 1.5f;      // the angle of view it is made for; degrees until the teeth are just out of sight; how far behind us it turns
    static Mesh[] parts;                                  // upper row, lower row

    Camera cam;
    Transform up, low;
    Material mat;
    GameObject night;
    float now = 1.25f, t, snapped = -1f, ripped = -1f, glow;
    public float open = 1.25f;                            // wanted: 1 = the tips are just out of the picture, 0 = shut
    public float breath;                                  // how much he trembles

    public static void Load() { if (parts == null || parts[0] == null) parts = DevourerKit.Read("Maw"); }

    public static Maw Open() {
        Load();
        Camera c = Camera.main;
        Maw m = EmpressKit.Pivot("His mouth, from inside", c.transform, Vector3.zero).gameObject.AddComponent<Maw>();
        m.cam = c;
        m.mat = DevourerKit.NewMat("Maw");
        m.up = EmpressKit.Pivot("Upper row", m.transform, Vector3.back * Hinge);
        CathedralKit.Plain(ModelKit.MeshPart(m.up, parts[0], Vector3.forward * Hinge, Vector3.one, m.mat));
        m.low = EmpressKit.Pivot("Lower row", m.transform, Vector3.back * Hinge);
        CathedralKit.Plain(ModelKit.MeshPart(m.low, parts[1], Vector3.forward * Hinge, Vector3.one, m.mat));
        m.night = CathedralKit.Quad(m.transform, "Nothing", new Vector3(0f, 0f, 3.8f), new Vector2(12f, 8f), Mats.Unlit(Color.black));
        m.night.SetActive(false);
        m.LateUpdate();
        return m;
    }

    public void Pulse(float k) { glow = Mathf.Max(glow, k); }
    public void Snap() { snapped = 0f; glow = 1.4f; night.SetActive(true); }
    public void Rip() { ripped = 0f; glow = 1.8f; night.SetActive(false); }

    void LateUpdate() {
        if (cam == null) { Destroy(gameObject); return; }
        float dt = TimeFX.Paused ? 0f : Time.unscaledDeltaTime;
        t += dt;
        if (ripped >= 0f) {
            ripped += dt;
            float k = Mathf.Clamp01(ripped / 0.24f);
            now = Mathf.Lerp(0f, 1.9f, k * k);
            if (k >= 1f) { Destroy(gameObject); return; }
        } else if (snapped >= 0f) {
            snapped += dt;
            now = snapped < 0.045f ? Mathf.Lerp(now, 0f, snapped / 0.045f) : 0.012f * Mathf.Abs(Mathf.Sin(t * 90f));            // shut, and grinding
        } else now = Mathf.Lerp(now, open, 1f - Mathf.Exp(-5f * dt));
        glow = Mathf.MoveTowards(glow, snapped >= 0f ? 0.8f : 0.16f, dt * 2.4f);
        mat.SetFloat("_Glow", glow);
        mat.SetFloat("_Out", snapped >= 0f ? Mathf.Clamp01(snapped * 6f) * 2.2f : 0.35f);

        float wide = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(Seen * 0.5f * Mathf.Deg2Rad), shiver = breath * 0.6f * (Mathf.PerlinNoise(t * 11f, 0.3f) - 0.5f);
        transform.localScale = new Vector3(wide, wide, 1f);
        up.localRotation = Quaternion.Euler(-Way * now - shiver, 0f, 1.4f * Mathf.Sin(t * 0.7f));
        low.localRotation = Quaternion.Euler(Way * now + shiver, 0f, -1.1f * Mathf.Sin(t * 0.9f));
    }

    void OnDestroy() { if (mat != null) Destroy(mat); }
}
