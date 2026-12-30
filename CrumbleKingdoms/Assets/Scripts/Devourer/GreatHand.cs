using UnityEngine;

// A hand that can close: palm with its forearm, four fingers of three bones, a thumb (sculpted in pieces, Resources/Devourer/
// Hand.bytes). The wrist is at the origin, the fingers point up, the palm looks along -z; what it holds lies at Grip.
public class GreatHand : MonoBehaviour {
    public static readonly Vector3 Grip = new Vector3(0f, 1.55f, -1.28f);
    static readonly Vector3[] Roots = { new Vector3(-0.8f, 2.02f, 0f), new Vector3(-0.28f, 2.26f, 0f), new Vector3(0.25f, 2.22f, 0f), new Vector3(0.74f, 1.96f, 0f) };
    static readonly float[,] Lengths = { { 1.12f, 0.82f }, { 1.3f, 0.95f }, { 1.22f, 0.9f }, { 0.96f, 0.7f } };
    static readonly float[,] HumanLengths = { { 0.92f, 0.68f }, { 1.2f, 0.88f }, { 1.3f, 0.95f }, { 1.16f, 0.84f } };
    static readonly float[] Splay = { 11f, 4f, -3f, -11f };
    const float Thick = 1.42f;
    static Mesh[] parts;                                  // palm, bone, tip

    public readonly float[] curl = new float[5];          // 0 = open, 1 = shut; the last is the thumb
    readonly Transform[,] joints = new Transform[5, 3];

    public static void Load() { if (parts == null || parts[0] == null) parts = DevourerKit.Read("Hand"); }

    public static GreatHand Create(Transform parent, string name, float size, Material skin, bool mirrored = false, Mesh[] parts = null) {
        float[,] lengths = parts == null ? Lengths : HumanLengths;
        if (parts == null) { Load(); parts = GreatHand.parts; }       // palm, bone, tip: somebody else's hand (the Professor's) or the usual one
        GreatHand h = EmpressKit.Pivot(name, parent, Vector3.zero).gameObject.AddComponent<GreatHand>();
        h.transform.localScale = new Vector3(mirrored ? -size : size, size, size);
        Piece(h.transform, parts[0], Vector3.one, skin);
        for (int i = 0; i < 5; i++) {
            Transform at = h.transform;
            for (int j = 0; j < 3; j++) {
                float length = j == 2 ? 1f : i == 4 ? (j == 0 ? 0.95f : 0.8f) : lengths[i, j];
                Vector3 from = j > 0 ? new Vector3(0f, i == 4 ? (j == 1 ? 0.95f : 0.8f) : lengths[i, j - 1], 0f) : i == 4 ? new Vector3(0.98f, 0.62f, -0.08f) : Roots[i];
                Transform t = h.joints[i, j] = EmpressKit.Pivot("Joint", at, from);
                Piece(t, parts[j == 2 ? 2 : 1], new Vector3(Thick, length, Thick), skin);
                at = t;
            }
        }
        h.Apply();
        return h;
    }

    static void Piece(Transform parent, Mesh mesh, Vector3 scale, Material skin) { CathedralKit.Plain(ModelKit.MeshPart(parent, mesh, Vector3.zero, scale, skin, default, "Bone")); }

    public void All(float k) { for (int i = 0; i < 5; i++) curl[i] = k; }

    public void Apply() {
        for (int i = 0; i < 4; i++) {
            float k = curl[i];
            joints[i, 0].localRotation = Quaternion.Euler(0f, 0f, Splay[i] * (1f - 0.75f * k)) * Quaternion.Euler(Mathf.LerpUnclamped(14f, -66f, k), 0f, 0f);
            joints[i, 1].localRotation = Quaternion.Euler(Mathf.LerpUnclamped(-16f, -74f, k), 0f, 0f);
            joints[i, 2].localRotation = Quaternion.Euler(Mathf.LerpUnclamped(-20f, -58f, k), 0f, 0f);
        }
        float c = curl[4];
        joints[4, 0].localRotation = Quaternion.Euler(Mathf.LerpUnclamped(0f, -58f, c), Mathf.LerpUnclamped(0f, -20f, c), Mathf.LerpUnclamped(-56f, -4f, c));
        joints[4, 1].localRotation = joints[4, 2].localRotation = Quaternion.Euler(Mathf.LerpUnclamped(-8f, -30f, c), 0f, Mathf.LerpUnclamped(6f, 40f, c));
    }
}
