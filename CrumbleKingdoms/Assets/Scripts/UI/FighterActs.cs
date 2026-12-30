using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// What each class does on the select screen while the player looks at it: one short routine per class, played over and
// over by its Fighter. Props are the classes' own weapons and toys. A class without an act of its own shows its four
// weapons circling round it. (Second half of the cast: FighterActsMore.cs.)
public static partial class FighterActs {
    public delegate IEnumerator Act(Fighter f);

    static readonly Dictionary<HeroClass, Act> acts = new Dictionary<HeroClass, Act> {
        { HeroClass.Soldier, Soldier }, { HeroClass.Wizard, Wizard }, { HeroClass.God, God }, { HeroClass.Vampire, Vampire },
        { HeroClass.Alien, Alien }, { HeroClass.Dali, Dali }, { HeroClass.Lich, Lich }, { HeroClass.Gambler, Gambler },
        { HeroClass.Candidate, Candidate }, { HeroClass.Empress, Empress }, { HeroClass.Musician, Musician }, { HeroClass.Devourer, Devourer },
        { HeroClass.Professor, Professor }, { HeroClass.Deimos, Deimos }, { HeroClass.Twins, Twins },
        { HeroClass.Lovers, Lovers }, { HeroClass.LoversHim, LoversHim },
    };

    public static void Register(HeroClass c, Act act) { acts[c] = act; }

    public static Act Of(HeroClass c) { return acts.TryGetValue(c, out Act a) ? a : Arsenal; }

    // ------------------------------------------------------------------ helpers
    static Vector3 V(float x, float y, float z = 0f) { return new Vector3(x, y, z); }

    static float S(float t) { return Mathf.Sin(t); }

    // A thing lying in (or floating over) a hand.
    static void Hold(Fighter f, Transform thing, Vector3 offset) {
        InHand h = thing.GetComponent<InHand>();
        if (h == null) h = thing.gameObject.AddComponent<InHand>();
        h.fighter = f;
        h.offset = offset;
        h.enabled = true;
        h.LateUpdate();
    }

    // Through the air from where it is to `to` (fighter space), `height` above the straight line.
    static IEnumerator Fly(Fighter f, Transform thing, Func<Vector3> to, float height, float seconds, Vector3 spin = default, Action<float> also = null) {
        InHand h = thing.GetComponent<InHand>();
        if (h != null) h.enabled = false;
        Vector3 from = thing.localPosition;
        Quaternion turn = thing.localRotation;
        yield return f.Over(seconds, k => {
            also?.Invoke(k);
            thing.localPosition = Vector3.Lerp(from, to(), k) + Vector3.up * (4f * height * k * (1f - k));
            thing.localRotation = turn * Quaternion.Euler(spin * k);
        });
    }

    // A star of light that blinks once.
    static void Glint(Fighter f, Vector3 at, float size, Color color, float seconds = 0.25f) {
        f.StartCoroutine(GlintRoutine(f, at, size, color, seconds));
    }

    static IEnumerator GlintRoutine(Fighter f, Vector3 at, float size, Color color, float seconds) {
        Transform q = f.Prop("Glint");
        q.localPosition = at;
        q.localScale = Vector3.zero;
        GameObject star = ModelKit.MeshPart(q, WorldMeshes.Quad(), Vector3.zero, Vector3.one, FxAssets.Additive(TexKit.Star, 4f));
        ModelKit.Shadows(star, false, false);
        MaterialPropertyBlock b = new MaterialPropertyBlock();
        b.SetColor("_BaseColor", color * 4f);
        star.GetComponent<MeshRenderer>().SetPropertyBlock(b);
        yield return f.Over(seconds, k => {
            if (q == null) return;
            q.localScale = Vector3.one * (size * S(k * Mathf.PI));
            q.localRotation = Quaternion.Euler(0f, 0f, 90f * k);
        });
        if (q != null) q.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------ the cast
    // Juggles a live bomb, throws it over his shoulder, and does not look at the explosion.
    static IEnumerator Soldier(Fighter f) {
        Transform bomb = f.Prop("Bomb"), model = ModelKit.Root("Model", bomb).transform;
        SoldierWeapons.BuildBomb(model, out Transform fuse, out _, out Renderer band);
        model.localScale = Vector3.one * 0.5f;
        Vector3 palm = V(0.04f, 0.17f, -0.03f);
        Hold(f, bomb, palm);
        yield return f.Over(0.28f, k => { f.Arm(Mathf.Lerp(8f, 62f, Fighter.Ease(k))); bomb.localScale = Vector3.one * Mathf.Max(0.01f, UIKit.EaseOutBack(k)); });
        for (int i = 0; i < 3; i++) {
            float high = 0.42f + 0.3f * i, time = 0.5f + 0.12f * i;
            yield return f.Over(0.13f, k => f.Arm(62f - 16f * k));
            f.Sound(SoundId.KnifeThrow, 0.25f, 0.8f + 0.12f * i);
            yield return Fly(f, bomb, () => f.HandAt + palm, high, time, V(0f, 0f, -360f * (i + 1)), k => {
                f.Arm(Mathf.Lerp(46f, 96f, Mathf.Clamp01(k * 5f)) - 34f * Mathf.Clamp01(k * 1.6f - 0.6f));
                f.Look(-24f * S(k * Mathf.PI), 8f);
                f.Squash(1f + 0.03f * S(k * Mathf.PI));
            });
            bomb.localRotation = Quaternion.identity;
            Hold(f, bomb, palm);
            f.Sound(SoundId.Stick, 0.3f);
            yield return f.Over(0.1f, k => { f.Arm(62f - 14f * S(k * Mathf.PI)); f.Squash(1f - 0.03f * S(k * Mathf.PI)); });
        }
        // The fuse runs out.
        f.Sound(SoundId.Fuse, 0.5f);
        yield return f.Over(0.75f, k => {
            bool blink = (int)(k * 12f) % 2 == 0;
            band.sharedMaterial = SoldierWeapons.BandMaterial(blink);
            fuse.localScale = V(1f, 1f - 0.9f * k, 1f);
            if (blink && UnityEngine.Random.value < 0.4f) VFX.Sparks(f.Space.TransformPoint(bomb.localPosition + V(0f, 0.24f)), new Color(1f, 0.7f, 0.3f), 2);
            f.Look(14f, 26f);
            f.Lean(-4f * k);
        });
        f.Sound(SoundId.Launch, 0.4f);
        yield return f.Over(0.1f, k => f.Arm(Mathf.Lerp(62f, 30f, k)));
        yield return Fly(f, bomb, () => V(0.25f, 2.3f, 8.5f), 1.1f, 0.62f, V(0f, 0f, 900f), k => {
            float e = Fighter.Ease(Mathf.Clamp01(k * 2f));
            f.Arm(Mathf.Lerp(30f, 205f, e));
            f.Look(0f, -20f * e);
            f.Lean(Mathf.Lerp(-4f, 5f, e));
        });
        bomb.gameObject.SetActive(false);
        Vector3 blast = f.At(0.25f, 2.3f, 8.5f);
        VFX.Burst(blast, 60, 7f, 1.5f, 0.9f, new Color(1f, 0.42f, 0.1f), 0.1f, true, TexKit.SoftCircle);
        VFX.Burst(blast, 40, 12f, 0.35f, 1.1f, new Color(1f, 0.8f, 0.4f), 1f, true);
        VFX.LightFlash(f.At(0.1f, 1.8f, 1.6f), new Color(1f, 0.55f, 0.2f), 22f, 9f, 0.8f);
        f.Sound(SoundId.ExplosionBig, 0.45f, 0.9f);
        f.Stage.Shake(0.75f);
        yield return f.Over(0.35f, k => { f.Arm(Mathf.Lerp(205f, 8f, Fighter.Ease(k))); f.Look(10f * k, 6f); f.Lean(5f * (1f - k)); });
        yield return f.Over(0.9f, k => f.Look(10f, 6f, 3f * S(k * 12f) * (1f - k)));
    }

    // Conducts fire, storm and void round himself, and blinks away so fast that his hat stays behind.
    static IEnumerator Wizard(Fighter f) {
        Transform[] orbs = { f.Weapon(WeaponId.Fireball, 0.34f), f.Weapon(WeaponId.Lightning, 0.36f), f.Weapon(WeaponId.VoidOrb, 0.34f) };
        Color[] hues = { new Color(1f, 0.5f, 0.15f), new Color(0.45f, 0.75f, 1f), new Color(0.65f, 0.3f, 1f) };
        Color violet = new Color(0.6f, 0.4f, 1f);
        for (int i = 0; i < 3; i++) { orbs[i].localPosition = V(0f, 1f); VFX.Trail(orbs[i], hues[i] * 1.6f, 0.13f, 0.35f); }
        f.Sound(SoundId.MagicCast, 0.5f);
        float turn = 0f;
        yield return f.Over(2.7f, k => {
            turn += Time.deltaTime * Mathf.Lerp(2.4f, 10f, k * k);
            float r = Mathf.Lerp(0.2f, 0.92f, Fighter.Ease(Mathf.Clamp01(k * 4f))) * Mathf.Lerp(1f, 0.8f, k);
            for (int i = 0; i < 3; i++) {
                float a = turn + i * 2.094f;
                orbs[i].localPosition = V(Mathf.Cos(a) * r, 1.02f + 0.3f * S(a + 0.6f), S(a) * r * 0.75f - 0.1f);
                orbs[i].localRotation = Quaternion.Euler(0f, 0f, turn * 60f);
                orbs[i].localScale = Vector3.one * Mathf.Max(0.01f, Mathf.Clamp01(k * 5f));
            }
            f.Arm(Mathf.Lerp(8f, 108f, Fighter.Ease(Mathf.Clamp01(k * 4f))) + 24f * S(turn * 0.9f));
            f.Lift(0.05f * S(k * Mathf.PI));
            f.Look(-4f, 10f * S(turn * 0.5f));
        });
        f.Sound(SoundId.Portal, 0.4f, 1.3f);
        Vector3[] from = { orbs[0].localPosition, orbs[1].localPosition, orbs[2].localPosition };
        yield return f.Over(0.28f, k => { for (int i = 0; i < 3; i++) orbs[i].localPosition = Vector3.Lerp(from[i], V(0.1f, 1f, -0.5f), k * k); f.Arm(Mathf.Lerp(108f, 150f, k)); });
        foreach (Transform o in orbs) o.gameObject.SetActive(false);
        VFX.MagicBurst(f.At(0f, 1f), violet, 1.1f);
        f.Sound(SoundId.VoidBurst, 0.45f, 1.2f);

        Transform hat = f.Find("Hat");
        Transform left = f.Own(UnityEngine.Object.Instantiate(hat.gameObject, f.Space)).transform;
        left.SetPositionAndRotation(hat.position, hat.rotation);
        Vector3 home = left.localPosition;
        Quaternion level = left.localRotation;
        f.Rig.gameObject.SetActive(false);
        yield return f.Over(0.95f, k => {      // where did he go?
            float look = k < 0.2f ? 0f : 34f * S((k - 0.2f) * 11f);
            left.localPosition = home + V(0f, 0.04f * S(k * 14f) - 0.06f * k);
            left.localRotation = level * Quaternion.Euler(0f, look, look * 0.4f);
        });
        f.Rig.gameObject.SetActive(true);
        f.Arm(8f);
        f.Lift(0f);
        f.Look(0f);
        hat.localScale = Vector3.zero;
        VFX.MagicBurst(f.At(0f, 0.8f), violet, 0.8f);
        f.Sound(SoundId.Portal, 0.4f, 1.6f);
        yield return f.Over(0.16f, k => left.localPosition = home + V(0f, 0.42f * k));
        yield return f.Over(0.2f, k => left.localPosition = home + V(0f, 0.42f * (1f - k * k)));
        left.gameObject.SetActive(false);
        f.Sound(SoundId.Stick, 0.4f, 0.8f);
        yield return f.Over(0.3f, k => {
            float s = S(k * Mathf.PI);
            f.Squash(1f - 0.07f * s);
            hat.localScale = V(1f + 0.12f * s, 1f - 0.2f * s, 1f + 0.12f * s);
        });
        yield return f.Wait(0.5f);
    }

    // Rises on his own light, takes the lightning in his hand, and calls the hammer down.
    static IEnumerator God(Fighter f) {
        Color blue = new Color(1.6f, 2.6f, 4f);
        f.Sound(SoundId.MagicCast, 0.45f, 0.8f);
        yield return f.Over(0.6f, k => { float e = Fighter.Ease(k); f.Lift(0.3f * e); f.Arm(Mathf.Lerp(8f, 84f, e)); f.Off(Mathf.Lerp(-10f, -84f, e)); f.Look(-10f * e); });
        for (int i = 0; i < 3; i++) {
            float a = 110f + i * 30f;
            yield return f.Over(0.16f, k => { f.Arm(Mathf.Lerp(a - 30f, a, k)); f.Lift(0.3f + 0.02f * S(Time.time * 4f)); });
            Vector3 hand = f.HandAt;
            VFX.Bolt(f.At(hand.x + 0.9f - 0.8f * i, 3.4f, 0.3f), f.At(hand.x, hand.y, hand.z), blue, 0.11f, 0.22f);
            VFX.LightFlash(f.At(hand.x, hand.y + 0.4f, 0f), new Color(0.6f, 0.8f, 1f), 9f, 7f, 0.25f);
            f.Sound(i == 2 ? SoundId.Thunder : SoundId.LightningCrack, 0.35f);
            f.Stage.Shake(0.3f);
            yield return f.Wait(0.17f);
        }
        Transform hammer = f.Weapon(WeaponId.Mjolnir, 0.66f);
        hammer.GetChild(0).localPosition += V(0.34f, 0f);                     // he holds it by the handle
        hammer.localPosition = V(2.1f, 2.9f, -0.3f);
        VFX.Trail(hammer, new Color(1.2f, 2f, 3f), 0.24f, 0.25f);
        f.Sound(SoundId.HammerReturn, 0.5f);
        yield return Fly(f, hammer, () => f.HandAt, 0.25f, 0.42f, V(0f, 0f, 1080f), k => f.Look(-16f, 22f));
        hammer.localRotation = Quaternion.Euler(0f, 0f, 90f);
        Hold(f, hammer, V(0f, 0.08f, -0.05f));
        f.Sound(SoundId.ImpactMetal, 0.5f);
        VFX.Sparks(f.Space.TransformPoint(f.HandAt), new Color(0.7f, 0.9f, 1f), 12);
        yield return f.Over(0.35f, k => { f.Arm(170f + 12f * S(k * Mathf.PI)); f.Lift(0.3f + 0.1f * k); });
        yield return f.Over(0.11f, k => {
            f.Lift(0.4f * (1f - k));
            f.Arm(Mathf.Lerp(170f, 48f, k));
            f.Ahead(45f * k);
            f.Off(Mathf.Lerp(-84f, -30f, k));
            f.Lean(10f * k);
            hammer.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(90f, -50f, k));
        });
        f.Sound(SoundId.HammerHit, 0.6f);
        f.Stage.Shake(0.9f);
        VFX.Ring(f.At(0.5f, 0.1f), 1.9f, new Color(0.7f, 0.9f, 1f), 0.4f, 0.16f);
        VFX.Dust(f.At(0.5f, 0f), 0.5f);
        for (int i = 0; i < 4; i++) VFX.Bolt(f.At(0.6f, 0.4f, -0.5f), f.At(0.6f + (i - 1.5f) * 0.55f, 0f, -0.5f), blue, 0.05f, 0.18f);
        yield return f.Over(0.3f, k => { f.Squash(1f - 0.08f * S(k * Mathf.PI)); f.Look(6f, 10f); });
        // a twirl round the hand, and back to the sky with it
        f.Lean(0f);
        f.Sound(SoundId.KnifeThrow, 0.35f, 0.7f);
        yield return f.Over(0.6f, k => { f.Arm(Mathf.Lerp(48f, 92f, Fighter.Ease(k))); f.Ahead(45f); hammer.localRotation = Quaternion.Euler(0f, 0f, -50f - 860f * k); });
        yield return Fly(f, hammer, () => V(1.1f, 3.6f, 0.4f), 0f, 0.3f, V(0f, 0f, 500f), k => { f.Arm(Mathf.Lerp(92f, 160f, k)); f.Ahead(45f * (1f - k)); f.Look(-14f * k); });
        hammer.gameObject.SetActive(false);
        yield return f.Over(0.4f, k => { f.Arm(Mathf.Lerp(160f, 8f, Fighter.Ease(k))); f.Off(Mathf.Lerp(-30f, -10f, k)); f.Look(-14f * (1f - k)); });
        yield return f.Wait(0.4f);
    }

    // A turn of the cloak, and he is bats; the bats are him again, with a glass in his hand.
    static IEnumerator Vampire(Fighter f) {
        Color blood = new Color(0.75f, 0.03f, 0.08f);
        f.Sound(VampireSounds.CloakFlap, 0.6f);
        yield return f.Over(0.42f, k => { f.Root.localRotation = Quaternion.Euler(0f, -360f * k * k * f.Dir, 0f); f.Squash(1f - 0.1f * k); });
        f.Rig.gameObject.SetActive(false);
        VFX.Dust(f.At(0f, 0.9f), 1f, VampireKit.Smoke);
        VFX.MagicBurst(f.At(0f, 0.95f), blood, 0.7f);
        f.Sound(VampireSounds.Screech, 0.4f);
        f.Sound(VampireSounds.Flutter, 0.5f);
        const int Bats = 11;
        Transform[] bats = new Transform[Bats];
        for (int i = 0; i < Bats; i++) bats[i] = f.Own(VampireKit.Bat(f.Space, 0.3f + 0.07f * (i % 4)).gameObject).transform;
        yield return f.Over(1.5f, k => {
            float r = S(Mathf.Pow(k, 0.7f) * Mathf.PI);
            for (int i = 0; i < Bats; i++) {
                float a = i * 2.4f + k * (7f + i % 3) * (i % 2 == 0 ? 1f : -1f);
                bats[i].localPosition = V(Mathf.Cos(a) * r * (0.5f + 0.07f * i), 0.95f + S(a * 1.3f + i) * r * 0.75f, S(a) * r * 0.6f - 0.2f);
                bats[i].localRotation = Quaternion.Euler(0f, 0f, 22f * S(a));
            }
        });
        foreach (Transform b in bats) b.gameObject.SetActive(false);
        f.Rig.gameObject.SetActive(true);
        f.Root.localRotation = Quaternion.identity;
        VFX.Dust(f.At(0f, 0.9f), 0.9f, VampireKit.Smoke);
        f.Sound(VampireSounds.CloakFlap, 0.5f, 0.85f);

        Transform cup = f.Prop("Goblet");
        Material gold = VampireKit.GoldMetal;
        ModelKit.MeshPart(cup, WorldMeshes.Frustum(10, 0.075f, 0.03f, 0.025f), V(0f, -0.13f), Vector3.one, gold);
        ModelKit.MeshPart(cup, WorldMeshes.Frustum(8, 0.016f, 0.016f, 0.1f), V(0f, -0.11f), Vector3.one, gold);
        ModelKit.MeshPart(cup, WorldMeshes.Frustum(10, 0.04f, 0.095f, 0.13f), V(0f, -0.02f), Vector3.one, gold);
        ModelKit.MeshPart(cup, WorldMeshes.Frustum(10, 0.084f, 0.086f, 0.006f), V(0f, 0.108f), Vector3.one, Mats.Emissive(blood, blood * 2.4f));
        Hold(f, cup, V(0.02f, 0.1f, -0.06f));
        yield return f.Over(0.35f, k => {
            f.Squash(Mathf.Lerp(0.9f, 1f, UIKit.EaseOutBack(k)));
            f.Arm(Mathf.Lerp(8f, 66f, Fighter.Ease(k)));
            cup.localScale = Vector3.one * Mathf.Max(0.01f, UIKit.EaseOutBack(k));
        });
        yield return f.Over(0.55f, k => { f.Look(6f, 18f); cup.localRotation = Quaternion.Euler(0f, 0f, 12f * S(k * 12f)); });       // swirls it
        yield return f.Over(0.4f, k => { float e = Fighter.Ease(k); f.Arm(Mathf.Lerp(66f, -168f, e), -64f * e); f.Look(Mathf.Lerp(6f, -6f, k)); });   // to his lips
        f.Sound(VampireSounds.Slurp, 0.5f);
        yield return f.Over(0.55f, k => { float s = S(k * Mathf.PI); f.Look(-6f - 18f * s); f.Lean(-5f * s); cup.localRotation = Quaternion.Euler(0f, 0f, 62f * s); });
        yield return f.Over(0.35f, k => { float e = Fighter.Ease(k); f.Arm(Mathf.Lerp(-168f, 70f, e), -64f * (1f - e)); f.Look(0f); });
        Vector3 at = cup.localPosition;
        cup.gameObject.SetActive(false);
        VFX.MagicBurst(f.Space.TransformPoint(at), blood, 0.3f);
        Transform last = f.Own(VampireKit.Bat(f.Space, 0.4f).gameObject).transform;
        f.Sound(VampireSounds.Flutter, 0.35f, 1.2f);
        yield return f.Over(0.7f, k => { last.localPosition = at + V(1.1f * k, 1.6f * k * k + 0.1f * S(k * 14f), -0.5f * k); f.Arm(Mathf.Lerp(70f, 8f, Fighter.Ease(k))); f.Look(-12f * k, 16f); });
        yield return f.Wait(0.35f);
    }

    // His saucer fetches a cow, then gives him a lift too. His head does not mind which way it faces.
    static IEnumerator Alien(Fighter f) {
        Transform ship = f.Prop("Saucer"), tilt = ModelKit.Root("Tilt", ship).transform;
        AlienKit.Saucer(tilt, true, false, out Transform hull, out _);
        tilt.localScale = Vector3.one * 0.78f;
        Transform beam = ModelKit.Root("Beam", ship).transform;
        GameObject cone = ModelKit.MeshPart(beam, WorldMeshes.Frustum(24, 0.5f, 0.13f, 1.95f), V(0f, -2.07f), Vector3.one, Mats.UnlitTransparent(new Color(0.45f, 1f, 0.65f, 0.17f)));
        ModelKit.Shadows(cone, false, false);
        beam.gameObject.SetActive(false);
        Light glow = AlienKit.Glow(ship, AlienKit.Beam, 0f, 3f);
        glow.transform.localPosition = V(0f, -0.5f, -0.3f);
        void Hover(Vector3 at, float lean) {
            ship.localPosition = at + V(0f, 0.04f * S(Time.time * 3f));
            tilt.localRotation = Quaternion.Euler(0f, 0f, lean);
            hull.Rotate(0f, 240f * Time.deltaTime, 0f);
        }
        Vector3 left = V(0.95f, 1.95f, 0.1f), over = V(0.02f, 2.16f, -0.1f);
        f.Sound(AlienSounds.Zoom, 0.4f);
        yield return f.Over(0.55f, k => {
            Hover(Vector3.LerpUnclamped(V(2.6f, 3.6f, 1f), left, UIKit.EaseOutBack(k)), 24f * (1f - k));
            f.Look(-12f, 24f);
            f.Arm(Mathf.Lerp(8f, 150f, Fighter.Ease(k)));
        });
        beam.gameObject.SetActive(true);
        glow.intensity = 4f;
        f.Sound(AlienSounds.BeamOn, 0.4f);
        Transform cow = f.Weapon(WeaponId.Cow, 0.62f);
        f.Sound(AlienSounds.Moo, 0.5f);
        yield return f.Over(1.5f, k => {
            Hover(left, 2f * S(k * 9f));
            float flicker = 1f + 0.05f * S(Time.time * 30f);
            beam.localScale = V(flicker, 1f, flicker);
            cow.localPosition = V(0.95f, Mathf.Lerp(-0.5f, 1.35f, Fighter.Ease(k)));
            cow.localRotation = Quaternion.Euler(12f * S(k * 8f), 400f * k, 18f * S(k * 11f));
            f.Arm(150f + 16f * S(k * 22f));                                    // waves at it
            f.Look(-4f, 24f);
        });
        f.Sound(AlienSounds.Abduct, 0.4f);
        yield return f.Over(0.22f, k => { Hover(left, 0f); cow.localPosition = V(0.95f, Mathf.Lerp(1.35f, 1.9f, k)); cow.localScale = Vector3.one * Mathf.Max(0.01f, 1f - k); });
        cow.gameObject.SetActive(false);
        VFX.MagicBurst(f.At(0.95f, 1.9f), AlienKit.Beam, 0.4f);
        yield return f.Over(0.4f, k => { Hover(Vector3.Lerp(left, over, Fighter.Ease(k)), 12f * S(k * Mathf.PI)); f.Look(-18f * k, 24f * (1f - k)); f.Arm(Mathf.Lerp(150f, 30f, k)); });
        f.Sound(AlienSounds.BeamHum, 0.35f);
        glow.intensity = 1.2f;                                                 // the glass of his helmet is close now
        yield return f.Over(1.5f, k => {
            float up = Fighter.Ease(Mathf.Clamp01(k * 3f)) * Fighter.Ease(Mathf.Clamp01((1f - k) * 6f));
            Hover(over, 0f);
            f.Lift(0.24f * up + 0.02f * S(k * 20f) * up);
            f.Arm(30f + 50f * up + 8f * S(k * 16f));
            f.Off(-8f - 60f * up + 8f * S(k * 14f));
            f.Look(0f, 720f * Fighter.Ease(Mathf.Clamp01((k - 0.25f) * 1.9f)));
        });
        beam.gameObject.SetActive(false);
        glow.intensity = 0f;
        f.Look(0f);
        f.Sound(AlienSounds.Zoom, 0.45f, 1.2f);
        yield return f.Over(0.4f, k => { Hover(Vector3.Lerp(over, V(1.9f, 4.2f, 2.5f), k * k), -26f * k); f.Look(-14f * (1f - k), 20f); });
        ship.gameObject.SetActive(false);
        yield return f.Wait(0.5f);
    }

    // A class with no act of its own: its four weapons circle round it.
    static IEnumerator Arsenal(Fighter f) {
        Transform[] w = new Transform[4];
        for (int i = 0; i < 4; i++) w[i] = f.Weapon(WeaponDefs.ForClass(f.Hero, i).id, 0.42f);
        f.Sound(SoundId.MagicCast, 0.4f);
        yield return f.Over(5f, k => {
            float open = Fighter.Ease(Mathf.Clamp01(k * 6f)) * Fighter.Ease(Mathf.Clamp01((1f - k) * 6f));
            for (int i = 0; i < 4; i++) {
                float a = k * 11f + i * Mathf.PI * 0.5f;
                w[i].localPosition = V(Mathf.Cos(a) * 0.85f * open, 1.05f + 0.22f * S(a), S(a) * 0.6f * open);
                w[i].localRotation = Quaternion.Euler(0f, 0f, 25f * S(a * 0.5f));
                w[i].localScale = Vector3.one * Mathf.Max(0.01f, open);
            }
            f.Arm(Mathf.Lerp(8f, 110f + 14f * S(k * 16f), open));
        });
    }
}

// Keeps a prop over a fighter's throwing hand.
public class InHand : MonoBehaviour {
    public Fighter fighter;
    public Vector3 offset;

    public void LateUpdate() { transform.localPosition = fighter.HandAt + offset; }
}
