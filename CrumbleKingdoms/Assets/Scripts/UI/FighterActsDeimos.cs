using System.Collections;
using UnityEngine;

// Select screen: one weapon after the other. He bats a stone across, knocks twice with the ram, holds the sun up in his mirror, and lifts the ground with the lever.
public static partial class FighterActs {
    static IEnumerator Deimos(Fighter f) {
        DeimosBody body = f.Rig.GetComponent<DeimosBody>();
        body.extra = 0f;

        // the column
        yield return Take(f, body, WeaponId.Pillar);
        Transform stone = DeimosKit.Boulder(f.Prop("Stone"), 0.17f).parent;
        Vector3 meet = V(1.35f, 1.25f);
        yield return f.Over(0.62f, k => {
            float e = Fighter.Ease(k);
            stone.localPosition = Vector3.Lerp(V(0.75f, 0.5f), meet, k) + Vector3.up * 1.1f * 4f * k * (1f - k) + Vector3.back * 0.5f;
            stone.localRotation = Quaternion.Euler(0f, 0f, 300f * k);
            body.Pose(Mathf.Lerp(40f, 165f, e), Mathf.Lerp(-20f, 72f, e));
            f.Lean(-11f * e);
            f.Look(8f * e, 14f * e);
        });
        yield return f.Over(0.08f, k => { body.Pose(Mathf.Lerp(165f, 82f, k * k), Mathf.Lerp(72f, -62f, k * k)); f.Lean(Mathf.Lerp(-11f, 12f, k)); });
        f.Sound(DeimosSounds.Fist, 0.7f, 1.2f);
        f.Sound(DeimosSounds.Stone, 0.6f, 1.1f);
        VFX.Dust(f.At(meet.x, meet.y), 0.5f);
        VFX.Ring(f.At(meet.x, meet.y), 0.9f, new Color(0.95f, 0.88f, 0.74f), 0.25f, 0.08f);
        yield return f.Over(0.4f, k => { stone.localPosition = meet + new Vector3(7f * k, 1.1f * k - 1.5f * k * k, -0.5f); body.Pose(74f, -86f); f.Lean(12f * (1f - k)); });
        stone.gameObject.SetActive(false);
        yield return f.Wait(0.35f);

        // the ram
        yield return Take(f, body, WeaponId.BatteringRam);
        for (int n = 0; n < 2; n++) {
            yield return f.Over(0.38f, k => { float e = Fighter.Ease(k); body.Pose(Mathf.Lerp(52f, 24f, e), -84f, 38f); f.Lean(-13f * e); });
            f.Sound(DeimosSounds.Swing, 0.5f, 0.9f);
            yield return f.Over(0.08f, k => { body.Pose(Mathf.Lerp(24f, 76f, k * k), -88f, 36f); f.Lean(Mathf.Lerp(-13f, 15f, k)); });
            Vector3 hit = f.At(2.05f, 0.75f);
            f.Sound(DeimosSounds.Fist, 0.7f + 0.2f * n, 1f - 0.1f * n);
            f.Sound(DeimosSounds.Stone, 0.5f);
            VFX.Chips(hit, BlockMaterial.Stone, 8 + 8 * n, Vector3.left * f.Dir);
            VFX.Dust(hit, 0.7f + 0.3f * n);
            VFX.Ring(hit, 1f + 0.6f * n, new Color(1f, 0.72f, 0.4f), 0.3f, 0.1f);
            yield return f.Over(0.2f, k => f.Lean(15f - 8f * k));
        }
        yield return f.Over(0.25f, k => { body.Pose(Mathf.Lerp(76f, 40f, k), -84f, 38f); f.Lean(7f * (1f - k)); });

        // the mirror
        yield return Take(f, body, WeaponId.BurningMirror);
        yield return f.Over(0.45f, k => { float e = Fighter.Ease(k); body.Pose(Mathf.Lerp(40f, 122f, e), Mathf.Lerp(-40f, 0f, e), 24f); f.Look(10f * e, 10f * e); });
        LineRenderer sun = Shaft(f, 0.9f, new Color(1f, 0.9f, 0.6f), 1.7f, 0.75f), beam = Shaft(f, 2f, new Color(1f, 0.76f, 0.34f), 0.75f, 0.3f);
        f.Sound(DeimosSounds.Sear, 0.55f);
        yield return f.Over(1.3f, k => {
            Vector3 disc = body.Weapon.Find("Tip").position + Vector3.back * 0.12f;
            float on = Mathf.Clamp01(k * 8f) * Mathf.Clamp01((1f - k) * 6f);
            sun.SetPosition(0, disc + new Vector3(-1.6f * f.Dir, 7f, 0f));
            sun.SetPosition(1, disc);
            beam.SetPosition(0, disc);
            beam.SetPosition(1, disc + new Vector3(9f * f.Dir, -1.6f + 1.4f * k, 0f));
            sun.widthMultiplier = on;
            beam.widthMultiplier = k < 0.15f ? 0f : on * (0.92f + 0.1f * S(k * 90f));
            FxLayers.Flash.Emit(disc, Vector3.zero, 1.3f * on, 0.05f, new Color(1f, 0.88f, 0.55f));
            body.Pose(122f + 0.8f * S(k * 60f), 0f, 24f);
        });
        sun.gameObject.SetActive(false);
        beam.gameObject.SetActive(false);
        yield return f.Over(0.25f, k => { body.Pose(Mathf.Lerp(122f, 40f, k), -40f * k, 24f); f.Look(10f * (1f - k), 10f * (1f - k)); });

        // the lever
        yield return Take(f, body, WeaponId.Lever);
        f.Sound(DeimosSounds.Swing, 0.5f, 1.1f);
        yield return f.Over(0.22f, k => { body.Pose(Mathf.Lerp(40f, 112f, k), Mathf.Lerp(-10f, -138f, k), 26f); f.Lean(6f * k); });
        f.Sound(DeimosSounds.Stone, 0.6f, 1.2f);
        VFX.Dust(f.At(1.55f, 0.08f), 0.5f);
        for (int n = 0; n < 2; n++) {
            f.Sound(DeimosSounds.Ice, 0.4f, 0.8f);
            yield return f.Over(0.36f, k => { float e = S(k * Mathf.PI); body.Pose(112f - 14f * e, -138f + 9f * e, 26f); f.Lean(6f - 7f * e + 0.8f * S(k * 70f)); f.Squash(1f - 0.05f * e); });
        }
        yield return f.Over(0.12f, k => { body.Pose(Mathf.Lerp(112f, 48f, k), Mathf.Lerp(-138f, -100f, k), 26f); f.Lean(6f - 14f * k); });
        body.extra = 0.6f;
        f.Sound(DeimosSounds.Fist, 0.9f, 0.85f);
        for (int i = 0; i < 3; i++) { VFX.Chips(f.At(1f + 0.4f * i, 0.1f), BlockMaterial.Stone, 9, Vector3.up); VFX.Dust(f.At(0.8f + 0.5f * i, 0.1f), 0.6f); }
        yield return f.Over(0.42f, k => { f.Lift(0.3f * S(k * Mathf.PI)); f.Lean(-8f * (1f - k)); });

        // and he looks across
        yield return f.Over(0.4f, k => { float e = Fighter.Ease(k); body.Pose(Mathf.Lerp(48f, 14f, e), Mathf.Lerp(-100f, -10f, e)); f.Look(-3f * e, 28f * e); f.Lean(5f * e); });
        yield return f.Wait(0.8f);
        body.extra = 0f;
        yield return f.Over(0.3f, k => { f.Look(-3f * (1f - k), 28f * (1f - k)); f.Lean(5f * (1f - k)); });
        yield return f.Wait(0.4f);
    }

    // He reaches behind him, and has the next one.
    static IEnumerator Take(Fighter f, DeimosBody body, WeaponId id) {
        yield return f.Over(0.14f, k => { body.Pose(Mathf.Lerp(40f, 150f, k), 40f + 90f * k); f.Lean(-5f * k); });
        body.holds = id;
        f.Sound(DeimosSounds.Swing, 0.35f, 1.4f);
        bool level = id == WeaponId.BatteringRam;
        yield return f.Over(0.2f, k => { float e = Fighter.Ease(k); body.Pose(Mathf.Lerp(150f, level ? 52f : 40f, e), Mathf.Lerp(130f, level ? -84f : id == WeaponId.BurningMirror ? -40f : id == WeaponId.Lever ? -10f : -20f, e), Mathf.Lerp(14f, level ? 38f : 20f, e)); f.Lean(-5f * (1f - e)); });
        yield return f.Wait(0.3f);
    }

    static LineRenderer Shaft(Fighter f, float hdr, Color c, float from, float to) {
        LineRenderer l = f.Prop("Light").gameObject.AddComponent<LineRenderer>();
        l.sharedMaterial = FxAssets.Additive(FxAssets.Beam, hdr);
        l.useWorldSpace = true;
        l.positionCount = 2;
        l.widthCurve = new AnimationCurve(new Keyframe(0f, from), new Keyframe(1f, to));
        l.startColor = l.endColor = c;
        l.widthMultiplier = 0f;
        l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        l.sortingOrder = FxLayers.OrderGlow;
        return l;
    }
}
