using System.Collections;
using UnityEngine;

// Select screen: he looks over his glasses, throws the signature sheet at the rival, and shows what happens to copies: a hand
// as big as himself comes up, catches one and crushes it.
public static partial class FighterActs {
    static IEnumerator Professor(Fighter f) {
        // the glasses
        yield return f.Over(0.4f, k => { float e = Fighter.Ease(k); f.Arm(Mathf.Lerp(13f, 20f, e), 128f * e); f.Look(-9f * e, 8f * e); });
        ProfessorKit.Glint(f.Head, V(0.1f, 0.38f, -0.34f), 0.75f, 0.45f);
        f.Sound(ProfessorSounds.Ting, 0.45f, 1.1f);
        yield return f.Wait(0.45f);
        yield return f.Over(0.3f, k => { float e = Fighter.Ease(k); f.Arm(Mathf.Lerp(20f, -30f, e), 128f * (1f - e)); f.Look(-9f * (1f - e), 8f); });

        // the sheet: up, and away
        Transform sheet = f.Prop("Sheet");
        Transform paper = ProfessorKit.Sheet(sheet, ProfessorKit.Page.Signatures, 0.62f);
        f.Sound(ProfessorSounds.Paper, 0.6f);
        Hold(f, sheet, V(0.05f, 0.12f, -0.12f));
        yield return f.Over(0.3f, k => f.Arm(Mathf.Lerp(-30f, 95f, Fighter.Ease(k))));
        yield return Fly(f, sheet, () => V(0.75f, 1.65f, -0.35f), 0.25f, 0.55f, default, k => { paper.localRotation = Quaternion.Euler(20f * S(k * 9f), 34f * S(k * 12f), 0f); f.Arm(Mathf.Lerp(95f, 60f, k)); f.Look(10f * k, 14f); });
        f.Sound(ProfessorSounds.Dash, 0.7f);
        f.Own(VFX.Trail(sheet, new Color(0.85f, 0.93f, 1f) * 2f, 0.34f, 0.25f));
        yield return Fly(f, sheet, () => V(4.6f, 1.65f, -0.35f), 0f, 0.2f, default, k => { paper.localRotation = Quaternion.Euler(66f, 0f, 90f); f.Arm(Mathf.Lerp(60f, 84f, k)); f.Lean(9f * k); });
        sheet.gameObject.SetActive(false);
        yield return f.Over(0.4f, k => { f.Lean(9f * (1f - k)); f.Arm(Mathf.Lerp(84f, 13f, k)); f.Look(10f * (1f - k), 14f * (1f - k)); });

        // somebody sends him a copy of it
        Transform copy = f.Prop("Copy");
        ProfessorKit.Sheet(copy, ProfessorKit.Page.Zero, 0.62f);
        Transform den = f.Prop("The hand");
        MightyArm arm = MightyArm.Create(den, -1, 0.3f);
        ModelKit.SetLayer(den.gameObject, f.Root.gameObject.layer);
        Vector3 at = V(1.05f, 1.5f, -0.1f), root = V(1.0f, -2.6f, 0.2f), pole = V(-3f, -0.6f, 1f);
        Quaternion turn = MightyArm.Facing(new Vector3(0.75f, 0f, -0.65f).normalized, Vector3.up);
        void Hand(float y, float curl) { arm.hand.All(curl); arm.hand.Apply(); arm.Bend(root, arm.WristFor(at + Vector3.up * y, turn), pole, turn); }
        Hand(-3f, 0f);
        yield return f.Over(0.42f, k => {
            copy.localPosition = Vector3.Lerp(V(4.4f, 1.7f, -0.1f), at, k);
            copy.localRotation = Quaternion.Euler(0f, 0f, 360f * k);
            Hand(-3f * (1f - Mathf.Clamp01(k * 1.6f - 0.6f)), -0.1f);
            f.Look(0f, 22f * k);
        });
        f.Sound(ProfessorSounds.Grab, 0.8f);
        f.Squash(0.94f);
        yield return f.Over(0.12f, k => Hand(0f, Mathf.Lerp(-0.1f, 0.6f, k)));
        yield return f.Over(0.35f, k => { Hand(0.01f * S(k * 90f), 0.6f); f.Squash(Mathf.Lerp(0.94f, 1f, k)); });
        copy.gameObject.SetActive(false);
        f.Sound(ProfessorSounds.Crush, 0.8f);
        ProfessorKit.Scraps(f.At(at.x, at.y), 12, 2.6f);
        yield return f.Over(0.3f, k => Hand(0.02f * S(k * 80f) * (1f - k), 1f));
        Quaternion shut = turn;
        yield return f.Over(1.25f, k => {                     // no, no, no; he shakes his head to it
            arm.hand.curl[3] = Mathf.Lerp(1f, -0.1f, k * 6f);
            arm.hand.Apply();
            float w = Mathf.Clamp01(k * 6f), swing = S(k * 17f);
            turn = Quaternion.Slerp(shut, MightyArm.Facing(Vector3.back, Vector3.up), w) * Quaternion.Euler(0f, 0f, 16f * swing * w);
            arm.Bend(root, arm.WristFor(at, shut), pole, turn);
            f.Look(-4f, 14f + 11f * swing);
            f.Arm(Mathf.Lerp(13f, 44f, w) + 6f * swing, 40f * w);
        });
        yield return f.Over(0.35f, k => { arm.Bend(root, arm.WristFor(at + Vector3.down * 3.2f * k * k, shut), pole, turn); f.Look(0f, 14f * (1f - k)); f.Arm(Mathf.Lerp(44f, 13f, k), 40f * (1f - k)); });
        den.gameObject.SetActive(false);
        yield return f.Wait(0.9f);
    }
}
