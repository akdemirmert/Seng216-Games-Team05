using System.Collections;
using UnityEngine;

// Select screen: each of the Lovers calls the other one, who is far away. She sends a letter up and a star comes down; he draws a star and a moon comes to it.
public static partial class FighterActs {
    static IEnumerator Lovers(Fighter f) {
        LoverBody b = f.Rig.GetComponent<LoverBody>();
        float rest = f.Rig.armRest;
        b.holds = WeaponId.LoveLetter;
        yield return f.Wait(0.4f);
        yield return f.Over(0.45f, k => { f.Arm(Mathf.Lerp(rest, 128f, Fighter.Ease(k))); f.Look(8f * k, 10f * k); });          // a kiss on it
        Glint(f, V(0.2f, 1.3f, -0.4f), 0.45f, new Color(1f, 0.6f, 0.7f));
        f.Sound(LoversSounds.Chime, 0.35f, 1.2f);
        yield return f.Wait(0.25f);
        yield return f.Over(0.16f, k => f.Arm(Mathf.Lerp(128f, 172f, k)));
        b.empty = true;
        Transform bird = f.Prop("Bird"), paper = LoveLetter.Bird(bird, out Transform left, out Transform right);
        ModelKit.SetLayer(bird.gameObject, f.gameObject.layer);
        paper.localScale = Vector3.one * 0.42f;
        f.Sound(LoversSounds.Paper, 0.4f, 1.2f);
        f.Sound(LoversSounds.Flutter, 0.45f, 1.1f);
        Vector3 was = V(0.3f, 1.5f, -0.4f);
        yield return f.Over(2.1f, k => {                                          // once round her, and up
            float a = -0.4f - k * 7.4f, r = Mathf.Lerp(0.35f, 0.72f, Mathf.Clamp01(k * 3f));
            Vector3 p = V(Mathf.Cos(a) * r, 1.35f + 0.25f * S(k * 6f) + 1.5f * k * k * k, S(a) * r * 0.8f), d = p - was;
            was = p;
            bird.localPosition = p;
            if (d.sqrMagnitude > 1e-7f) bird.localRotation = Quaternion.Slerp(bird.localRotation, Quaternion.LookRotation(d) * Quaternion.Euler(0f, -90f, 0f), 0.4f);
            float flap = 34f * S(k * 60f);
            left.localRotation = Quaternion.Euler(-flap, 0f, 0f);
            right.localRotation = Quaternion.Euler(flap, 0f, 0f);
            f.Arm(Mathf.Lerp(172f, rest, Fighter.Ease(k * 2f)));
            f.Look(-6f - 14f * k, 20f * S(a));
        });
        bird.gameObject.SetActive(false);
        b.holds = WeaponId.Parasol;
        b.empty = false;
        f.Sound(LoversSounds.Open, 0.45f, 1.1f);
        Transform canopy = null;
        yield return f.Over(1.5f, k => {                                          // she waits under her parasol
            if (canopy == null && b.Thing != null) canopy = b.Thing.Find("Canopy");
            if (canopy != null) { canopy.localRotation = Quaternion.Euler(0f, 540f * k * k, 0f); float o = Mathf.Clamp01(k * 4f); canopy.localScale = V(Mathf.Lerp(0.25f, 1f, UIKit.EaseOutBack(o)), 1f, Mathf.Lerp(0.25f, 1f, UIKit.EaseOutBack(o))); }
            f.Arm(Mathf.Lerp(rest, 130f, Fighter.Ease(k * 3f)));
            f.Look(-12f, 8f, 5f * S(k * 6f));
        });
        b.empty = true;
        Transform star = f.Prop("Answer");                                        // his answer
        LoversArms.Star(star, Vector3.zero, 0.13f);
        ModelKit.SetLayer(star.gameObject, f.gameObject.layer);
        VFX.Trail(star, LoversKit.GoldHdr * 0.5f, 0.12f, 0.5f);
        yield return f.Over(1.2f, k => {
            f.Arm(Mathf.Lerp(130f, 78f, Fighter.Ease(k * 2f)), 14f);
            Vector3 hand = f.HandAt + V(0.05f, 0.14f, -0.05f);
            star.localPosition = Vector3.Lerp(V(1.1f, 2.9f, 0.3f), hand, 1f - (1f - k) * (1f - k)) + V(0.12f * S(k * 9f) * (1f - k), 0f);
            star.localRotation = Quaternion.Euler(0f, 0f, 500f * (1f - k));
            f.Look(Mathf.Lerp(-20f, 8f, k), 16f);
        });
        f.Sound(LoversSounds.Chime, 0.5f);
        Vector3 at = f.HandAt + V(0.05f, 0.14f, -0.05f);
        Glint(f, at + V(0f, 0f, -0.1f), 0.9f, LoversKit.Gold, 0.4f);
        for (int i = 0; i < 9; i++) FxLayers.Ember.Emit(f.At(at.x, at.y), V(Random.Range(-0.7f, 0.7f), Random.Range(0.4f, 1.3f)), 0.07f, 1f, LoversKit.RoseHdr * 0.6f);
        yield return f.Over(1.6f, k => { star.localPosition = f.HandAt + V(0.05f, 0.14f + 0.03f * S(k * 9f), -0.05f); star.localRotation = Quaternion.Euler(0f, 200f * k, 0f); f.Look(8f, 16f, 6f * S(k * 5f)); });
        yield return f.Over(0.35f, k => { star.localScale = Vector3.one * (1f - k); f.Arm(Mathf.Lerp(78f, rest, Fighter.Ease(k))); f.Look(8f * (1f - k), 16f * (1f - k)); });
        b.empty = false;
        b.holds = null;
        yield return f.Wait(0.6f);
    }

    static IEnumerator LoversHim(Fighter f) {
        LoverBody b = f.Rig.GetComponent<LoverBody>();
        float rest = f.Rig.armRest;
        b.holds = WeaponId.FiveCuts;
        yield return f.Over(0.4f, k => { f.Arm(Mathf.Lerp(rest, 150f, Fighter.Ease(k))); f.Look(0f, 16f * k); });
        Vector3 c = V(0.92f, 1.32f, -0.45f), shoulder = f.Space.InverseTransformPoint(f.Rig.armPivot.position);
        const float R = 0.36f;
        Vector3[] tip = new Vector3[6];
        for (int i = 0; i < 6; i++) { float a = (90f - 144f * i) * Mathf.Deg2Rad; tip[i] = c + V(Mathf.Cos(a), S(a)) * R; }
        LineRenderer line = f.Prop("Cuts").gameObject.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.sharedMaterial = FxAssets.Additive(FxAssets.Beam, 2f);
        line.widthMultiplier = 0.09f;
        line.startColor = line.endColor = LoversKit.Gold;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        for (int n = 0; n < 5; n++) {
            int now = n;
            f.Sound(LoversSounds.Cut, 0.4f, 1f + 0.08f * n);
            yield return f.Over(0.17f, k => {
                Vector3 q = Vector3.Lerp(tip[now], tip[now + 1], k * k * (3f - 2f * k));
                line.positionCount = now + 2;
                for (int i = 0; i <= now; i++) line.SetPosition(i, tip[i]);
                line.SetPosition(now + 1, q);
                PointAt(f, q, shoulder);
                f.Look(-4f, 20f);
            });
            yield return f.Wait(0.05f);
        }
        f.Sound(LoversSounds.Shine, 0.4f, 1.3f);
        Glint(f, c + V(0f, 0f, -0.1f), 1.5f, LoversKit.Gold, 0.4f);
        line.gameObject.SetActive(false);
        Transform star = f.Prop("Star"), moon = f.Prop("Moon");
        LoversArms.Star(star, Vector3.zero, 0.2f);
        LoversKit.Aydede(moon, Vector3.zero, 0.24f);
        ModelKit.SetLayer(star.gameObject, f.gameObject.layer);
        ModelKit.SetLayer(moon.gameObject, f.gameObject.layer);
        star.localPosition = c;
        moon.localPosition = V(1.3f, 3f, 0.2f);
        yield return f.Over(0.5f, k => { f.Arm(Mathf.Lerp(60f, 70f, k), 10f); star.localScale = Vector3.one * UIKit.EaseOutBack(k); });
        yield return f.Over(3.3f, k => {                                          // she comes down to it, and they dance
            float a = k * k * 15f, near = Fighter.Ease(k * 2.4f), up = 1.7f * Mathf.Pow(Mathf.Clamp01((k - 0.68f) / 0.32f), 2f);
            Vector3 o = V(Mathf.Cos(a), 0.35f * S(a), 0.8f * S(a)) * (0.27f * near), mid = c + V(0f, 0.05f + up);
            star.localPosition = mid - o;
            moon.localPosition = Vector3.Lerp(V(1.3f, 3f, 0.2f), mid + o, near);
            star.localRotation = Quaternion.Euler(0f, 0f, 200f * k);
            moon.localRotation = Quaternion.Euler(0f, 0f, 10f * S(k * 12f));
            f.Arm(Mathf.Lerp(70f, 96f, Fighter.Ease((k - 0.6f) * 3f)), 10f);
            f.Look(-6f - 16f * up, 20f);
            if (Random.value < 0.35f) FxLayers.Star.Emit(f.At(mid.x + 0.4f * Random.Range(-1f, 1f), mid.y + 0.4f * Random.Range(-1f, 1f)), Vector3.zero, 0.1f, 0.6f, Random.value < 0.5f ? LoversKit.GoldHdr * 0.5f : LoversKit.SilverHdr * 0.5f);
        });
        f.Sound(LoversSounds.Chime, 0.35f);
        star.gameObject.SetActive(false);
        moon.gameObject.SetActive(false);
        yield return f.Over(0.4f, k => f.Arm(Mathf.Lerp(96f, rest, Fighter.Ease(k))));
        b.holds = null;
        yield return f.Wait(1f);
    }
}
