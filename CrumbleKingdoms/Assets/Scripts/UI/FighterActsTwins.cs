using System.Collections;
using UnityEngine;

// Select screen: they glance at each other, turn back to back, and one hauls a small sun in from the left, the other one a small moon from the right, until the two lie
// over each other above their heads.
public static partial class FighterActs {
    static IEnumerator Twins(Fighter f) {
        TwinsBody b = f.Rig.GetComponent<TwinsBody>();
        b.free = true;
        const float R = 0.3f, High = 2.02f, Pull = 0.62f;
        Transform hold = f.Prop("Sun and moon");
        Material sunMat = TwinsKit.Sky("SkySun", Color.clear), moonMat = TwinsKit.Sky("SkyMoon", Color.clear), ringMat = TwinsKit.Sky("SkyCorona", Color.clear, true, 1f);
        TwinsKit.Disc(hold, "Corona", V(0f, High, 0.36f), R / 0.15f, ringMat);
        Transform sun = TwinsKit.Disc(hold, "Sun", V(0f, 9f), R * 2f / 0.72f, sunMat), moon = TwinsKit.Disc(hold, "Moon", V(0f, 9f), R * 2.06f / 0.96f, moonMat);
        moonMat.renderQueue = sunMat.renderQueue + 1;
        hold.gameObject.AddComponent<Discarded>().these = new[] { sunMat, moonMat, ringMat };
        ModelKit.SetLayer(hold.gameObject, f.gameObject.layer);
        void Sky(float way, float seen) {
            float x = Mathf.Lerp(1.15f, 0f, way) * Mathf.Sign(f.Space.lossyScale.x), y = High - 0.5f * (1f - way) * (1f - way), near = Mathf.Clamp01(1f - 1.15f * (1f - way) / (R * 1.3f));
            sun.localPosition = V(-x, y, 0.34f);
            moon.localPosition = V(x, y + 0.02f, 0.32f);
            sunMat.SetColor("_Color", new Color(2.1f, 1.7f, 1.3f, seen));
            Color c = Color.Lerp(new Color(1.25f, 1.35f, 1.65f), new Color(0.02f, 0.015f, 0.04f), near);
            c.a = seen;
            moonMat.SetColor("_Color", c);
        }
        yield return f.Over(0.9f, k => b.Haul(Fighter.Ease(k * 2f), 0f, 0f, 0f, 0f));
        yield return f.Over(0.45f, k => b.Haul(1f, Fighter.Ease(k), 0f, 0f, 0f));
        float[] at = { 0f, 0.36f, 0.7f, 1f };
        for (int n = 0; n < 3; n++) {
            f.Sound(TwinsSounds.Pull, 0.45f, 1.5f + 0.1f * n);
            f.Sound(n % 2 == 0 ? TwinsSounds.Gold : TwinsSounds.Silver, 0.35f, 1f + 0.12f * n);
            yield return f.Over(Pull, k => {
                float h = k < 0.55f ? Fighter.Ease(k / 0.45f) : n == 2 ? 1f : 1f - Fighter.Ease((k - 0.55f) / 0.45f);
                b.Haul(1f, 1f, h, n == 2 ? Fighter.Ease((k - 0.45f) / 0.55f) : 0f, 0f);
                Sky(Mathf.Lerp(at[n], at[n + 1], 1f - (1f - k) * (1f - k)), n == 0 ? Mathf.Clamp01(k * 3f) : 1f);
            });
        }
        Vector3 top = f.At(0f, High, 0.1f);
        f.Sound(TwinsSounds.Join, 0.6f, 1.2f);
        FxLayers.Flash.Emit(top + new Vector3(0.7f, 0.7f, 0f) * R, Vector3.zero, 1.7f, 0.35f, new Color(1f, 0.95f, 0.85f));
        VFX.Ring(top, 1.7f, TwinsKit.Gold, 0.5f, 0.1f);
        yield return f.Over(1.7f, k => {
            float c = Fighter.Ease(k * 5f) * (1f - Fighter.Ease((k - 0.75f) / 0.25f));
            b.Haul(1f, 1f, 0f, 1f, 0f);
            Sky(1f, 1f - Fighter.Ease((k - 0.75f) / 0.25f));
            ringMat.SetColor("_Color", new Color(1.5f, 1.35f, 1.15f, c));
        });
        hold.gameObject.SetActive(false);
        yield return f.Over(0.5f, k => b.Haul(1f, 1f, 0f, 1f - Fighter.Ease(k), 0f));
        yield return f.Over(0.4f, k => b.Haul(1f - k, 1f - Fighter.Ease(k), 0f, 0f, 0f));
        b.free = false;
        yield return f.Wait(1.2f);
    }
}

// Materials that go when their object goes.
public class Discarded : MonoBehaviour {
    public Material[] these;
    void OnDestroy() { foreach (Material m in these) Destroy(m); }
}
