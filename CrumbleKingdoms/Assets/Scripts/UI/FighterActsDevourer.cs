using System.Collections;
using UnityEngine;

// The Devourer on the select screen: looks into his bowl, finds nothing, and eats what there is: a tree, a cloud, a mountain,
// in the end the moon. With every bite he grows, the stage gets darker, and then he looks at the rival.
public static partial class FighterActs {
    static IEnumerator Devourer(Fighter f) {
        DevourerBody body = f.Rig.GetComponent<DevourerBody>();
        body.Show(0f, true);
        body.gape = 0f;
        yield return f.Over(0.5f, k => { float e = Fighter.Ease(k); f.Off(-26f * e, 58f * e); f.Look(26f * e, -18f * e); f.Arm(Mathf.Lerp(10f, 4f, e)); });
        yield return f.Over(0.5f, k => { f.Off(-26f + 9f * S(k * 18f), 58f); f.Look(26f, -18f, 5f * S(k * 9f)); });        // shakes it: empty
        yield return f.Over(0.35f, k => { float e = Fighter.Ease(k); f.Off(-26f * (1f - e) - 12f * e, 58f * (1f - e)); f.Look(26f * (1f - e) - 8f * e, Mathf.Lerp(-18f, 22f, e)); });
        Material leaf = Mats.Lit(new Color(0.23f, 0.46f, 0.17f), 0.2f), bark = Mats.Lit(new Color(0.36f, 0.25f, 0.16f), 0.1f), cloud = Mats.Emissive(new Color(0.85f, 0.88f, 1f), new Color(0.35f, 0.38f, 0.5f)), rock = Mats.Lit(new Color(0.42f, 0.43f, 0.5f), 0.2f), snow = Mats.Lit(Color.white, 0.4f);
        for (int n = 0; n < 4; n++) {
            Transform dish = f.Prop("Dish " + n);
            if (n == 0) { ModelKit.MeshPart(dish, WorldMeshes.Frustum(6, 0.05f, 0.035f, 0.3f), V(0f, -0.36f), Vector3.one, bark); for (int i = 0; i < 3; i++) ModelKit.MeshPart(dish, MeshKit.Cone(8, 0.26f - 0.06f * i, 0.32f), V(0f, -0.12f + 0.17f * i), Vector3.one, leaf); }
            else if (n == 1) for (int i = -2; i <= 2; i++) ModelKit.MeshPart(dish, WorldMeshes.Ball(0.2f - 0.035f * Mathf.Abs(i)), V(i * 0.15f, 0.03f * (2 - Mathf.Abs(i))), V(1f, 0.8f, 0.8f), cloud);
            else if (n == 2) for (int i = 0; i < 3; i++) { float h = i == 1 ? 0.62f : 0.42f; Vector3 at = V((i - 1) * 0.27f, -0.25f, i == 1 ? 0.08f : 0f); ModelKit.MeshPart(dish, MeshKit.Cone(6, 0.28f, h), at, Vector3.one, rock); ModelKit.MeshPart(dish, MeshKit.Cone(6, 0.105f, h * 0.36f), at + V(0f, h * 0.65f), Vector3.one, snow); }
            else { Material moon = DevourerKit.NewMat("Light"); CathedralKit.Quad(dish, "Moon", Vector3.zero, Vector2.one * 2.1f, moon); dish.gameObject.AddComponent<OwnedMaterial>().material = moon; }
            Vector3 from = V(1.15f, n == 0 ? 0.75f : 1.75f, -0.1f);
            float size = n == 3 ? 1.25f : 1f, grown = n / 4f;
            yield return f.Over(0.26f, k => { dish.localPosition = from + V(0f, 0.05f * S(k * 6f)); dish.localScale = Vector3.one * Mathf.Max(0.001f, size * UIKit.EaseOutBack(k)); f.Look(n == 0 ? 4f : -12f, 24f); });
            body.gape = 1f;
            if (n % 2 == 0) f.Sound(DevourerSounds.Howl, 0.28f, 1.7f + 0.2f * n);
            float hold = n == 3 ? 0.75f : 0.2f;
            yield return f.Over(hold, k => { dish.localPosition = from + V(0.02f * S(k * 60f), 0.02f * S(k * 47f)); f.Lean(-7f * k); if (n == 3) f.Stage.Dread(f.Side, 0.75f * k); });
            yield return f.Over(0.2f, k => {
                Vector3 mouth = f.Space.InverseTransformPoint(body.Mouth) + V(0f, 0f, -0.06f);
                dish.localPosition = Vector3.Lerp(from, mouth, k * k);
                dish.localScale = Vector3.one * Mathf.Max(0.001f, size * (1f - 0.94f * k * k));
                f.Lean(Mathf.Lerp(-7f, 12f, k));
            });
            dish.gameObject.SetActive(false);
            body.gape = 0f;
            body.Chew();
            body.Show((n + 1) / 4f);
            f.Sound(DevourerSounds.Snap, 0.55f, 1.1f - 0.1f * n);
            VFX.Ring(body.Mouth, 0.55f + 0.12f * n, DevourerKit.Ember, 0.3f, 0.07f);
            VFX.Sparks(body.Mouth, DevourerKit.Ember, 8 + 3 * n);
            yield return f.Over(0.36f, k => { f.Lean(12f * (1f - k)); f.Squash(1f + 0.07f * S(k * Mathf.PI * 2f) * (1f - k)); f.Look(6f * S(k * 19f), 10f); });
            f.Squash(1f);
        }
        f.Sound(DevourerSounds.Gulp, 0.6f, 0.8f);
        yield return f.Wait(0.35f);
        // and now the rival
        yield return f.Over(0.45f, k => { float e = Fighter.Ease(k); f.Look(-4f * e, 30f * e, 14f * e); f.Arm(Mathf.Lerp(8f, 78f, e)); f.Off(-12f - 40f * e, 20f * e); f.Lean(10f * e); });
        body.gape = 1f;
        f.Sound(DevourerSounds.Howl, 0.5f, 0.9f);
        for (int i = 0; i < 3; i++) { VFX.Ring(body.Mouth, 1.5f + 0.7f * i, DevourerKit.Ember, 0.45f, 0.1f); yield return f.Over(0.24f, k => f.Look(-4f + 3f * S(k * 30f), 30f, 14f)); }
        body.gape = 0f;
        yield return f.Over(0.5f, k => { f.Stage.Dread(f.Side, 0.75f * (1f - k)); f.Lean(10f * (1f - k)); f.Arm(Mathf.Lerp(78f, 10f, k)); f.Off(-52f * (1f - k)); });
        body.Show(0f);
        yield return f.Wait(0.9f);
    }
}

// A material that goes when its object goes.
public class OwnedMaterial : MonoBehaviour {
    public Material material;
    void OnDestroy() { if (material != null) Destroy(material); }
}
