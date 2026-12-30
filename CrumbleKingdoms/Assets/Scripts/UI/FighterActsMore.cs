using System.Collections;
using UnityEngine;

// The second half of the cast: Dalí, the Lich, Lucky Guy, the Candidate, the Empress and the Musician (see FighterActs.cs).
public static partial class FighterActs {
    static void DaliSay(Fighter f, DaliSound s, float volume) { DaliSounds.Play(s, f.transform.position, f.Round == 0 ? volume : volume * 0.3f); }

    // Twirls his mustache until it grows, draws a spiral in the air, and the spiral is a clock that melts away.
    static IEnumerator Dali(Fighter f) {
        Transform mustache = f.Rig.mustache.transform;
        yield return f.Over(0.35f, k => { f.Arm(Mathf.Lerp(8f, -118f, Fighter.Ease(k))); f.Look(-4f, 6f); });
        DaliSay(f, DaliSound.Regrow, 0.5f);
        yield return f.Over(1f, k => {
            float grow = 1f + 0.95f * UIKit.EaseOutBack(k), twirl = S(k * 25f) * (1f - k);
            mustache.localScale = V(grow, grow * (1f + 0.15f * twirl), 1f + 0.4f * k);
            mustache.localRotation = Quaternion.Euler(0f, 0f, 12f * twirl);
            f.Arm(-118f + 6f * S(k * 25f));
            f.Look(-4f, 6f, 5f * S(k * 12f));
        });
        Glint(f, f.Space.InverseTransformPoint(mustache.position) + V(0.2f, 0.12f, -0.15f), 0.5f, Color.white, 0.35f);
        yield return f.Over(0.3f, k => { f.Arm(Mathf.Lerp(-118f, 70f, Fighter.Ease(k))); f.Look(0f, 20f); });

        // the drawing
        Vector3 centre = V(0.86f, 1.32f, -0.45f), shoulder = f.Space.InverseTransformPoint(f.Rig.armPivot.position);
        Transform nib = f.Prop("Nib");
        nib.localPosition = centre + V(0.42f, 0f);
        VFX.Trail(nib, new Color(1f, 0.72f, 0.2f) * 1.7f, 0.075f, 1.5f);
        DaliSay(f, DaliSound.Brush, 0.6f);
        yield return f.Over(1.15f, k => {
            float a = k * Mathf.PI * 5f, r = Mathf.Lerp(0.42f, 0.03f, k);
            nib.localPosition = centre + V(Mathf.Cos(a) * r, S(a) * r);
            PointAt(f, nib.localPosition, shoulder);
            f.Look(-6f, 24f);
        });
        Transform clock = f.Prop("Clock");
        clock.localPosition = centre;
        SoftWatch watch = SoftWatch.Create(clock, 0.36f, 0f, true);
        watch.handSpeed = 900f;
        VFX.MagicBurst(f.At(centre.x, centre.y), DaliArt.Gold, 0.6f);
        DaliSay(f, DaliSound.Pop, 0.5f);
        yield return f.Over(0.3f, k => { clock.localScale = Vector3.one * Mathf.Max(0.01f, UIKit.EaseOutBack(k)); f.Arm(Mathf.Lerp(100f, 40f, k)); });
        for (int i = 0; i < 3; i++) {
            DaliSay(f, i % 2 == 0 ? DaliSound.Tick : DaliSound.Tock, 0.5f);
            float from = i / 3f;
            yield return f.Over(0.32f, k => { watch.melt = from + k / 3f; clock.localRotation = Quaternion.Euler(0f, 0f, 9f * S((from + k / 3f) * 10f)); });
        }
        yield return f.Over(0.4f, k => { clock.localPosition = centre + V(0f, -1.25f * k * k); clock.localScale = V(1f - 0.3f * k, 1f + 0.6f * k, 1f); f.Look(12f * k, 24f); });
        clock.gameObject.SetActive(false);
        VFX.Burst(f.At(centre.x, 0.05f, -0.5f), 22, 3f, 0.09f, 0.7f, DaliArt.Gold, 1f, false, TexKit.SoftCircle);
        Transform puddle = f.Prop("Puddle");
        puddle.localPosition = V(centre.x, -0.03f, -0.45f);
        for (int i = 0; i < 4; i++) ModelKit.MeshPart(puddle, WorldMeshes.Ball(0.14f - 0.025f * i), V(0.15f * S(i * 2.2f), 0f, 0.1f * S(i * 3.9f)), V(1.2f, 0.12f, 0.8f), Mats.Lit(DaliArt.Gold, 0.85f));
        DaliSay(f, DaliSound.Splat, 0.5f);
        // and a bow
        yield return f.Over(0.7f, k => {
            float s = S(k * Mathf.PI);
            f.Lean(20f * s);
            f.Look(14f * s);
            f.Arm(Mathf.Lerp(40f, 8f, k) - 70f * s);
            mustache.localScale = Vector3.one * Mathf.Lerp(1.95f, 1f, k);
        });
        yield return f.Wait(0.4f);
    }

    // The throwing arm points at a place in the fighter's space.
    static void PointAt(Fighter f, Vector3 at, Vector3 shoulder) { f.Arm(Mathf.Atan2(at.x - shoulder.x, shoulder.y - at.y) * Mathf.Rad2Deg); }

    // Calls a hand out of the ground to play catch with a skull. It squeezes too hard; he laughs.
    static IEnumerator Lich(Fighter f) {
        void Float() { f.Lift(0.1f + 0.035f * S(Time.time * 2.6f)); }
        Vector3 grave = V(1.12f, 0f, -0.1f);
        f.Sound(LichSounds.Rise, 0.5f);
        yield return f.Over(0.45f, k => { f.Lift(0.1f * Fighter.Ease(k)); f.Arm(Mathf.Lerp(8f, 96f, Fighter.Ease(k))); f.Look(8f, 20f); });
        VFX.Ring(f.At(grave.x, 0.05f), 0.9f, LichKit.Soul, 0.4f, 0.12f);
        LichKit.SoulBurst(f.At(grave.x, 0.1f), 0.5f);
        BoneHandModel bones = BoneHandModel.Create(f.Space, 0.27f, true);
        Transform claw = f.Own(bones.gameObject).transform;
        f.Sound(LichSounds.Rattle, 0.5f);
        yield return f.Over(0.5f, k => {
            Float();
            claw.localPosition = grave + V(0f, Mathf.LerpUnclamped(-1.1f, 0.62f, UIKit.EaseOutBack(k)));
            claw.localRotation = Quaternion.Euler(0f, 0f, 14f * S(k * 14f) * (1f - k));
            bones.SetCurl(1f - k);
            f.Arm(Mathf.Lerp(96f, 120f, k));
        });
        Transform skull = f.Prop("Skull"), face = ModelKit.Root("Face", skull).transform;
        BoneDragonModel.Skull(face);
        face.localScale = Vector3.one * 0.62f;
        face.localRotation = Quaternion.Euler(0f, 40f, 0f);
        Vector3 palm = V(0.05f, 0.16f, -0.08f), cup = grave + V(0f, 0.95f, -0.16f);
        Hold(f, skull, palm);
        VFX.Trail(skull, LichKit.Soul * 1.8f, 0.14f, 0.3f);
        yield return f.Over(0.25f, k => { Float(); skull.localScale = Vector3.one * Mathf.Max(0.01f, UIKit.EaseOutBack(k)); f.Arm(Mathf.Lerp(120f, 72f, Fighter.Ease(k))); });
        for (int i = 0; i < 2; i++) {
            yield return Fly(f, skull, () => cup, 0.55f, 0.42f, V(0f, 0f, -360f), k => { Float(); f.Arm(Mathf.Lerp(72f, 130f, Mathf.Clamp01(k * 4f))); f.Look(-8f * S(k * 3.1f), 24f); bones.SetCurl(0.1f); });
            f.Sound(LichSounds.Rattle, 0.3f);
            yield return f.Over(0.16f, k => { Float(); bones.SetCurl(0.1f + 0.4f * S(k * Mathf.PI)); claw.localRotation = Quaternion.Euler(0f, 0f, -14f * S(k * Mathf.PI)); });
            yield return Fly(f, skull, () => f.HandAt + palm, 0.6f, 0.42f, V(0f, 0f, 360f), k => { Float(); f.Arm(Mathf.Lerp(130f, 72f, Fighter.Ease(k))); f.Look(-8f * S(k * 3.1f), 24f); });
            Hold(f, skull, palm);
            yield return f.Over(0.14f, k => { Float(); f.Arm(72f - 14f * S(k * Mathf.PI)); });
        }
        yield return Fly(f, skull, () => cup + V(0f, 0.08f), 0.7f, 0.5f, V(0f, 0f, -720f), k => { Float(); f.Arm(Mathf.Lerp(72f, 135f, Mathf.Clamp01(k * 4f))); });
        f.Sound(LichSounds.Grind, 0.5f);
        yield return f.Over(0.3f, k => { Float(); bones.SetCurl(k * k); skull.localScale = V(1f + 0.2f * k, 1f - 0.35f * k, 1f); f.Arm(Mathf.Lerp(135f, 60f, Fighter.Ease(k))); });
        skull.gameObject.SetActive(false);
        LichKit.SoulBurst(f.At(cup.x, cup.y + 0.1f), 0.9f);
        LichKit.BoneScatter(f.At(cup.x, cup.y + 0.1f), 0.5f);
        f.Stage.Shake(0.4f);
        f.Sound(LichSounds.Breath, 0.4f);
        yield return f.Over(1.1f, k => {                                     // cackles, and the hand goes home
            Float();
            f.Look(-12f + 6f * S(k * 44f) * (1f - k), 0f, 5f * S(k * 9f));
            f.Squash(1f + 0.018f * S(k * 44f) * (1f - k));
            f.Arm(Mathf.Lerp(60f, 8f, Fighter.Ease(k)));
            claw.localPosition = grave + V(0f, Mathf.Lerp(0.62f, -1.4f, Mathf.Pow(Mathf.Clamp01(k * 1.5f - 0.4f), 2f)));
        });
        yield return f.Over(0.35f, k => f.Lift(0.1f * (1f - k)));
        yield return f.Wait(0.2f);
    }

    // Springs the deck from hand to hand, makes every card in the fan change its mind, and flips for it.
    static IEnumerator Gambler(Fighter f) {
        const int Deck = 14, Fan = 7, Faces = 3;
        PlayingCard Any() { return PlayingCard.FromIndex(Random.Range(0, 52)); }

        // the spring: a river of cards from one hand to the other
        Transform[] river = new Transform[Deck];
        for (int i = 0; i < Deck; i++) river[i] = f.Own(GamblerKit.Card(f.Space, Any(), 0.2f)).transform;
        f.Sound(GamblerSounds.Shuffle, 0.6f);
        yield return f.Over(1.55f, k => {
            float open = Fighter.Ease(Mathf.Clamp01(k * 5f)) * Fighter.Ease(Mathf.Clamp01((1f - k) * 5f));
            f.Arm(Mathf.Lerp(8f, 88f, open) + 7f * S(k * 18f));
            f.Off(Mathf.Lerp(-4f, -52f, open), 40f);
            f.Look(4f * open, 20f * S(k * 9f));
            f.Rig.prop.localScale = Vector3.one * (1f - open);                 // the fan he holds (and its thumb) does not follow his arm: put away meanwhile
            Vector3 a = f.HandAt + V(0.02f, 0.06f, -0.12f), b = f.OffHandAt + V(0f, 0.08f, -0.14f);
            for (int i = 0; i < Deck; i++) {
                float p = Mathf.Repeat(k * 3.4f + i / (float)Deck, 1f), q = k < 0.5f ? p : 1f - p;
                river[i].localPosition = Vector3.Lerp(a, b, q) + V(0f, 0.95f * open * 4f * q * (1f - q), -0.12f * S(q * Mathf.PI));
                river[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-70f, 70f, q)) * Quaternion.Euler(0f, 540f * q, 0f);
                river[i].localScale = Vector3.one * Mathf.Max(0.01f, open);
            }
        });
        foreach (Transform c in river) c.gameObject.SetActive(false);

        // the fan: seven cards, each with three faces up its sleeve
        Transform fan = f.Prop("Open Fan");
        GameObject[,] cards = new GameObject[Fan, Faces];
        Transform[] slots = new Transform[Fan];
        for (int i = 0; i < Fan; i++) {
            slots[i] = ModelKit.Root("Slot", fan).transform;
            for (int n = 0; n < Faces; n++) {
                cards[i, n] = GamblerKit.Card(slots[i], Any(), 0.34f);
                cards[i, n].SetActive(n == 0);
            }
        }
        Hold(f, fan, V(0.02f, 0.02f, -0.14f));
        f.Sound(GamblerSounds.CardFlick, 0.6f);
        yield return f.Over(2.1f, k => {
            float open = UIKit.EaseOutBack(Mathf.Clamp01(k * 6f)) * Fighter.Ease(Mathf.Clamp01((1f - k) * 8f));
            f.Arm(Mathf.Lerp(8f, 74f, Mathf.Clamp01(k * 6f)));
            f.Look(2f, 16f);
            for (int i = 0; i < Fan; i++) {
                float flips = Mathf.Clamp(k * 9f - 1f - i * 0.14f, 0f, 6f), part = flips - Mathf.Floor(flips);
                int face = Mathf.FloorToInt(flips + 0.5f) % Faces;
                for (int n = 0; n < Faces; n++) if (cards[i, n].activeSelf != (n == face)) cards[i, n].SetActive(n == face);
                Quaternion roll = Quaternion.Euler(0f, 0f, Mathf.Lerp(58f, -58f, i / (Fan - 1f)) * open);
                slots[i].localPosition = roll * V(0f, 0.3f) + V(0f, 0f, -0.012f * i);
                slots[i].localRotation = roll * Quaternion.Euler(0f, (part < 0.5f ? part : part - 1f) * 180f, 0f);
                slots[i].localScale = Vector3.one * Mathf.Max(0.01f, Mathf.Clamp01(k * 8f));
            }
            if (Random.value < Time.deltaTime * 9f) f.Sound(GamblerSounds.CardFlip, 0.22f);
        });
        fan.gameObject.SetActive(false);

        // heads or tails
        Transform coin = f.Prop("Coin"), body = GamblerKit.Coin(coin, 0.13f);
        Vector3 thumb = V(0.02f, 0.1f, -0.1f);
        Hold(f, coin, thumb);
        yield return f.Over(0.2f, k => f.Arm(74f - 14f * k));
        f.Sound(GamblerSounds.CoinFlip, 0.7f);
        bool glinted = false;
        yield return Fly(f, coin, () => f.HandAt + thumb, 1.05f, 1.05f, default, k => {
            body.localRotation = Quaternion.Euler(360f * 7f * k, 0f, 0f);
            f.Arm(Mathf.Lerp(60f, 92f, Mathf.Clamp01(k * 8f)) - 20f * Mathf.Clamp01(k * 2f - 1f));
            f.Look(-26f * S(k * Mathf.PI), 14f);
            if (!glinted && k > 0.5f) { glinted = true; Glint(f, coin.localPosition + V(0f, 0f, -0.2f), 0.8f, new Color(1f, 0.85f, 0.4f)); }
        });
        Hold(f, coin, thumb);
        f.Sound(GamblerSounds.CoinLand, 0.6f);
        bool heads = Random.value < 0.5f;
        yield return f.Over(0.3f, k => {
            body.localRotation = Quaternion.Euler(0f, heads ? 0f : 180f, 0f);
            coin.localScale = Vector3.one * (1f + 0.9f * UIKit.EaseOutBack(k));
            f.Arm(72f + 6f * k);
            f.Look(4f, 16f);
        });
        GamblerKit.Sparkle(f.At(coin.localPosition.x, coin.localPosition.y), 0.5f);
        f.Sound(heads ? GamblerSounds.Lucky : GamblerSounds.NoLuck, 0.4f);
        yield return f.Over(0.55f, k => f.Look(heads ? -4f : 12f, 4f, heads ? 8f * S(k * 12f) : -8f * k));
        coin.gameObject.SetActive(false);
        Transform hat = f.Find("Hat");                                        // tips his hat either way
        Vector3 brim = hat.localPosition;
        Quaternion worn = hat.localRotation;
        yield return f.Over(0.7f, k => {
            float s = S(k * Mathf.PI);
            hat.localPosition = brim + V(0.05f * s, 0.2f * s, -0.05f * s);
            hat.localRotation = worn * Quaternion.Euler(-18f * s, 0f, 22f * s);
            f.Arm(Mathf.Lerp(78f, 8f, k) + 80f * s);
            f.Lean(8f * s);
        });
        yield return f.Wait(0.35f);
    }

    // A lectern, a storm of flashbulbs and confetti, his name in the air, and the stamp comes down on it.
    static IEnumerator Candidate(Fighter f) {
        Transform desk = f.Prop("Lectern");
        ModelKit.Part(desk, PrimitiveType.Cube, V(0f, 0.3f), V(0.56f, 0.6f, 0.3f), CandidateKit.NavyMat);
        ModelKit.Part(desk, PrimitiveType.Cube, V(0f, 0.62f), V(0.68f, 0.06f, 0.4f), CandidateKit.GoldMat);
        ModelKit.Part(desk, PrimitiveType.Cube, V(0f, 0.04f), V(0.64f, 0.08f, 0.36f), CandidateKit.TealMat);
        ModelKit.MeshPart(desk, CandidateStamp.Mark, V(0f, 0.32f, -0.156f), V(0.17f * f.Dir, 0.17f, 1f), CandidateKit.TealGlowMat);
        for (int s = -1; s <= 1; s += 2) {
            EmpressKit.Rod(desk, V(s * 0.12f, 0.64f, 0.05f), V(s * 0.05f, 0.86f, -0.02f), 0.01f, 0.01f, CandidateKit.NavyMat);
            ModelKit.MeshPart(desk, WorldMeshes.Ball(0.035f), V(s * 0.05f, 0.87f, -0.02f), V(1f, 1.4f, 1f), Mats.Lit(new Color(0.15f, 0.15f, 0.17f), 0.4f));
        }
        Vector3 spot = V(0.82f, 0f, -0.45f);
        f.Sound(CandidateSounds.StampWhoosh, 0.35f, 1.3f);
        yield return f.Over(0.35f, k => { desk.localPosition = spot + V(0f, -0.9f * (1f - UIKit.EaseOutBack(k))); f.Arm(Mathf.Lerp(8f, 80f, Fighter.Ease(k))); });
        f.Sound(CandidateSounds.Cheer, 0.5f);
        float nextFlash = 0f, nextPop = 0f;
        Color[] paper = { CandidateKit.Teal, CandidateKit.Gold, Color.white, new Color(0.9f, 0.2f, 0.3f) };
        yield return f.Over(1.9f, k => {
            f.Arm(112f + 34f * Mathf.Abs(S(k * 15f)));                         // pumps his fist
            f.Squash(1f + 0.025f * Mathf.Abs(S(k * 15f)));
            f.Turn(14f * S(k * 5f));
            f.Look(-5f, 22f * S(k * 5f));
            if ((nextFlash -= Time.deltaTime) <= 0f) {
                nextFlash = Random.Range(0.06f, 0.16f);
                Vector3 at = V(Random.Range(-1f, 1.5f), Random.Range(-0.05f, 0.3f), -0.95f);
                Glint(f, at, Random.Range(0.16f, 0.34f), Color.white * 0.5f, 0.14f);
                VFX.LightFlash(f.At(at.x, at.y + 0.6f, 0f), Color.white, 3f, 4f, 0.1f);
            }
            if ((nextPop -= Time.deltaTime) <= 0f) {
                nextPop = 0.16f;
                ParticleSystem ps = VFX.Burst(f.At(Random.Range(-0.8f, 1.2f), 2.35f, -0.3f), 10, 1.5f, 0.06f, 2.2f, paper[Random.Range(0, 4)], 0.12f, false, TexKit.White);
                var spin = ps.rotationOverLifetime;
                spin.enabled = true;
                spin.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
            }
        });
        // signs the air
        f.Turn(0f);
        Vector3 start = V(0.5f, 1.2f, -0.6f), shoulder = f.Space.InverseTransformPoint(f.Rig.armPivot.position);
        Transform nib = f.Prop("Ink");
        nib.localPosition = start;
        VFX.Trail(nib, new Color(0.25f, 1.6f, 1.9f), 0.05f, 1.6f);
        f.Sound(CandidateSounds.PenScribble, 0.5f);
        yield return f.Over(0.95f, k => {
            nib.localPosition = start + V(0.85f * k + 0.06f * S(k * 31f), 0.17f * S(k * 31f + 1f) * (1f - 0.6f * k) + 0.1f * k);
            PointAt(f, nib.localPosition, shoulder);
            f.Look(0f, 24f);
        });
        Transform stamp = f.Prop("Stamp");
        CandidateStamp.Build(stamp, 0.95f);
        f.Sound(CandidateSounds.StampWhoosh, 0.4f);
        yield return f.Over(0.28f, k => { stamp.localPosition = spot + V(0f, Mathf.Lerp(3.2f, 0.66f, k * k)); f.Arm(Mathf.Lerp(100f, 150f, k)); f.Look(-14f * (1f - k), 24f); });
        f.Sound(CandidateSounds.StampThump, 0.7f);
        f.Stage.Shake(0.8f);
        CandidateStamp.Spatter(f.At(spot.x, 0.7f), 8, 4f);
        VFX.Dust(f.At(spot.x, 0.1f), 0.5f);
        yield return f.Over(0.4f, k => {
            float s = S(k * Mathf.PI);
            desk.localScale = V(1f + 0.12f * s, 1f - 0.2f * s, 1f + 0.12f * s);
            f.Arm(Mathf.Lerp(150f, 40f, Fighter.Ease(k)));
            f.Lean(7f * s);
        });
        yield return f.Over(0.45f, k => { stamp.localPosition = spot + V(0f, Mathf.Lerp(0.66f, 3.4f, k * k)); desk.localPosition = spot + V(0f, -1f * k * k); f.Arm(Mathf.Lerp(40f, 8f, k)); });
        yield return f.Wait(0.3f);
    }

    // A quiet young queen with a vial and a pet eye. For a blink, the other one shows. Once she is chosen, the other one
    // answers first.
    static IEnumerator Empress(Fighter f) {
        bool answer = f.Chosen && f.Round == 0;
        CommanderRig other = EmpressLook.BuildRisen(LevelDefs.TeamColors[f.Side], f.Dir, f.transform);
        f.Own(other.gameObject);
        other.transform.localPosition = new Vector3(0f, -0.05f, 0.6f);
        other.transform.localScale = new Vector3(0.76f * f.Dir, 0.76f, 0.76f);          // her wings have to fit the side
        other.gameObject.SetActive(false);
        void Other(bool on) { other.gameObject.SetActive(on); f.Rig.gameObject.SetActive(!on); f.Stage.Dread(f.Side, on ? 1f : 0f); }

        if (!answer) {
            Transform vial = f.Weapon(WeaponId.PoisonVial, 0.36f);
            Hold(f, vial, V(0.04f, 0.26f, -0.1f));
            Transform eye = f.Prop("Eye"), ball = EmpressKit.EyeBall(eye, Vector3.zero, 0.15f);
            f.Sound(EmpressSounds.EyeOpen, 0.4f);
            float swirl = 0f;
            yield return f.Over(3.1f, k => {
                float open = Fighter.Ease(Mathf.Clamp01(k * 6f)) * Fighter.Ease(Mathf.Clamp01((1f - k) * 8f));
                swirl += Time.deltaTime;
                f.Arm(Mathf.Lerp(10f, 66f, open) + 3f * S(swirl * 3f));
                f.Off(-12f - 16f * open);
                vial.localRotation = Quaternion.Euler(0f, 0f, 90f + 16f * S(swirl * 4f));
                vial.localScale = Vector3.one * Mathf.Max(0.01f, open);
                float a = k * 9f + 1.2f;                                          // the eye goes round her; she follows it
                eye.localPosition = V(Mathf.Cos(a) * 0.72f, 1.5f + 0.16f * S(a * 1.7f), S(a) * 0.55f - 0.1f);
                eye.localScale = Vector3.one * Mathf.Max(0.01f, open);
                ball.localRotation = Quaternion.Euler(-14f + 10f * S(swirl * 2.3f), -30f * S(swirl * 1.6f), 0f);
                f.Look(-4f, 26f * Mathf.Cos(a), 5f * S(a));
                if (Random.value < Time.deltaTime * 8f) VFX.Sparks(f.Space.TransformPoint(vial.localPosition), EmpressKit.Venom, 1);
            });
            vial.gameObject.SetActive(false);
            eye.gameObject.SetActive(false);
            yield return f.Over(0.45f, k => f.Look(6f * k, 0f, 14f * Fighter.Ease(k)));   // her head tips to one side...
        }
        foreach (float flicker in new[] { 0.07f, 0.1f }) {
            Other(true);
            f.Sound(EmpressSounds.Zap, 0.25f, 0.6f);
            yield return f.Wait(flicker);
            Other(false);
            f.Look(6f, 0f, 14f);
            yield return f.Wait(0.09f);
        }
        Other(true);
        f.Sound(EmpressSounds.Shing, 0.5f);
        f.Sound(EmpressSounds.Heart, 0.6f);
        f.Stage.Shake(1f);
        VFX.Ring(f.At(0f, 1f), 2.6f, new Color(1f, 0.05f, 0.1f), 0.4f, 0.25f);
        yield return f.Wait(answer ? 2.2f : 1.1f);
        Other(false);
        f.Sound(EmpressSounds.Zap, 0.25f, 0.5f);
        yield return f.Over(0.9f, k => f.Look(6f * (1f - k), 0f, 14f * (1f - Fighter.Ease(Mathf.Clamp01(k * 2f - 0.8f)))));
        yield return f.Wait(0.3f);
    }

    // Plays on keys that are not there, and the notes climb. For the last chord he only raises his hands: the piano comes.
    static IEnumerator Musician(Fighter f) {
        const int Keys = 15;
        int[] tune = { 0, 4, 7, 10, 12, 10, 7, 4, 2, 5, 8, 12, 14 };                  // which key, left to right
        Material ivory = Mats.Emissive(MusicianKit.Ivory, new Color(0.5f, 0.55f, 0.8f)), lit = Mats.Emissive(Color.white, new Color(1.6f, 1.9f, 3.2f));
        Transform board = f.Prop("Keys");
        Transform[] keys = new Transform[Keys];
        Renderer[] faces = new Renderer[Keys];
        Vector3 KeyAt(int i) { float x = (i - (Keys - 1) * 0.5f) / Keys; return V(0.14f + x * 1.35f, 0.74f + 0.22f * x * x, -0.62f + 0.55f * x * x); }
        for (int i = 0; i < Keys; i++) {
            keys[i] = ModelKit.Root("Key", board).transform;
            faces[i] = ModelKit.Part(keys[i], PrimitiveType.Cube, Vector3.zero, V(0.078f, 0.03f, 0.26f), ivory).GetComponent<Renderer>();
            if (i % 7 != 2 && i % 7 != 6) ModelKit.Part(keys[i], PrimitiveType.Cube, V(0.045f, 0.025f, 0.05f), V(0.04f, 0.04f, 0.15f), MusicianKit.Ink);
            keys[i].localPosition = KeyAt(i);
            keys[i].localScale = Vector3.zero;
        }
        ModelKit.Shadows(board.gameObject, false, false);
        f.Sound(MusicianSounds.Strum, 0.4f);
        yield return f.Over(0.55f, k => {                                              // the keyboard rolls out under his hands
            for (int i = 0; i < Keys; i++) keys[i].localScale = Vector3.one * Mathf.Max(0f, UIKit.EaseOutBack(Mathf.Clamp01(k * 2.4f - i * 0.1f)));
            f.Arm(Mathf.Lerp(8f, 42f, Fighter.Ease(k)), 46f * k);
            f.Off(Mathf.Lerp(-10f, 24f, Fighter.Ease(k)), 46f * k);
            f.Look(10f * k);
        });
        for (int n = 0; n < tune.Length; n++) {
            int key = tune[n];
            bool right = key > 6;
            faces[key].sharedMaterial = lit;
            f.Sound(MusicianSounds.Key(1), 0.45f, Mathf.Pow(2f, new[] { 0, 2, 3, 5, 7, 8, 10, 12, 14, 15, 17, 19, 20, 22, 24 }[key] / 12f) * 0.75f);
            f.StartCoroutine(Climb(f, KeyAt(key) + V(0f, 0.1f), n % 3 == 2));
            float from = KeyAt(key).x;
            yield return f.Over(Mathf.Lerp(0.24f, 0.13f, n / 12f), k => {
                float press = S(k * Mathf.PI);
                keys[key].localPosition = KeyAt(key) + V(0f, -0.045f * press);
                if (right) f.Arm(30f + 34f * from, 50f - 12f * press); else f.Off(26f + 30f * from, 50f - 12f * press);
                f.Look(8f - 5f * press, 22f * from, 4f * S(n * 1.3f));
                f.Lean(3f * from);
            });
            faces[key].sharedMaterial = ivory;
        }
        f.Sound(MusicianSounds.Swell, 0.5f);
        Vector3 spot = V(1.02f, 0.3f, 0.1f);
        yield return f.Over(0.7f, k => {
            float e = Fighter.Ease(k);
            for (int i = 0; i < Keys; i++) { keys[i].localPosition = KeyAt(i) + V(0f, 1.4f * k * k * (0.6f + 0.4f * S(i * 2.1f)), 0f); keys[i].localScale = Vector3.one * (1f - e); }
            f.Arm(Mathf.Lerp(45f, 162f, e), 20f * (1f - e));
            f.Off(Mathf.Lerp(20f, -150f, e), 20f * (1f - e));
            f.Look(-16f * e);
            f.Lift(0.05f * e);
        });
        Transform grand = f.Prop("Grand");
        MusicianKit.PianoModel(grand, 0.46f);
        grand.localRotation = Quaternion.Euler(0f, 24f, 0f);
        yield return f.Over(0.2f, k => {
            grand.localPosition = spot + V(0f, 3.6f * (1f - k * k));
            f.Arm(Mathf.Lerp(162f, 52f, k * k));
            f.Off(Mathf.Lerp(-150f, -40f, k * k));
            f.Look(Mathf.Lerp(-16f, 10f, k), 12f * k);
            f.Lift(0.05f * (1f - k));
        });
        f.Sound(MusicianSounds.Chord, 0.6f);
        f.Sound(MusicianSounds.Crash, 0.4f);
        f.Stage.Shake(1f);
        VFX.Dust(f.At(spot.x, 0.05f), 0.8f);
        VFX.Ring(f.At(spot.x, 0.3f), 2.1f, new Color(0.75f, 0.85f, 1.4f), 0.4f, 0.16f);
        for (int i = 0; i < 7; i++) f.StartCoroutine(Climb(f, spot + V(0.22f * (i - 3), 0.25f, -0.4f), i % 2 == 0));
        yield return f.Over(0.35f, k => { float s = S(k * Mathf.PI); grand.localScale = V(1f + 0.08f * s, 1f - 0.16f * s, 1f + 0.08f * s); f.Squash(1f - 0.05f * s); f.Arm(52f + 20f * k); });
        yield return f.Wait(0.35f);
        Transform hat = f.Find("Hat");                                                 // a touch to the brim
        Quaternion worn = hat.localRotation;
        yield return f.Over(0.8f, k => {
            float s = S(k * Mathf.PI);
            hat.localRotation = worn * Quaternion.Euler(-14f * s, 0f, 10f * s);
            f.Arm(Mathf.Lerp(72f, 8f, k) + 70f * s, 10f * s);
            f.Off(Mathf.Lerp(-40f, -10f, k));
            f.Look(16f * s, 10f);
            f.Lean(9f * s);
        });
        f.Sound(MusicianSounds.Key(0), 0.35f);
        VFX.MagicBurst(f.At(spot.x, 0.4f), new Color(0.65f, 0.72f, 1f), 0.5f);
        for (int i = 0; i < 5; i++) f.StartCoroutine(Climb(f, spot + V(0.2f * (i - 2), 0.1f, -0.4f), i % 2 == 1));
        yield return f.Over(0.25f, k => grand.localScale = Vector3.one * Mathf.Max(0.01f, 1f - k * k));
        grand.gameObject.SetActive(false);
        yield return f.Wait(0.5f);
    }

    // A note of light that rises, sways and is gone.
    static IEnumerator Climb(Fighter f, Vector3 from, bool pair) {
        Transform note = f.Prop("Note");
        MusicianKit.NoteModel(note, 0.24f, Mats.Emissive(new Color(0.75f, 0.82f, 1f), new Color(1.1f, 1.4f, 2.6f)), pair);
        ModelKit.Shadows(note.gameObject, false, false);
        float seed = Random.value * 6f, high = Random.Range(0.9f, 1.5f);
        yield return f.Over(Random.Range(1f, 1.5f), k => {
            if (note == null) return;
            note.localPosition = from + V(0.14f * S(k * 7f + seed) * k + 0.25f * k, high * k, 0f);
            note.localRotation = Quaternion.Euler(0f, 0f, 16f * S(k * 8f + seed));
            float size = Mathf.Max(0.01f, Mathf.Clamp01(k * 8f) * Fighter.Ease(Mathf.Clamp01((1f - k) * 3f)));
            note.localScale = V(size * f.Dir, size, size);
        });
        if (note != null) note.gameObject.SetActive(false);
    }
}
