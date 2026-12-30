using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The one thing the Professor does not put up with. He remembers what every rival threw last; the same weapon again, and a hand
// comes out of the sea: it catches the thing in the air and crushes it, or, when it was a card (or a spell on the rival himself),
// reaches right up to the camera and takes it away. After that he gets up (ProfessorRise) and stays up.
public class CopyWatch : TurnEffect {
    public bool pending, risen;
    readonly Dictionary<Fortress, WeaponDef> last = new Dictionary<Fortress, WeaponDef>();
    ProfessorTitan titan;

    public static CopyWatch Of(Fortress f) {
        foreach (TurnEffect e in All) if (e is CopyWatch w && w.owner == f) return w;
        return null;
    }

    public static void Open(Fortress f) {
        CopyWatch w = new GameObject("Copy watch").AddComponent<CopyWatch>();
        w.Init(f, null);
        w.createdTurn = -1;                            // he never stops watching, whatever the clocks do
        if (f.HeroClass == HeroClass.ProfessorGiant) w.Stand().sunk = 0f;
    }

    public ProfessorTitan Stand() { risen = true; pending = false; return titan = ProfessorTitan.Create(owner); }
    public void Call() { pending = true; }

    // Who would catch this rival with this weapon now.
    public static CopyWatch Catcher(Fortress f, WeaponId id) {
        foreach (TurnEffect e in All)
            if (e is CopyWatch w && !w.risen && !w.pending && w.owner.team != f.team && w.owner.CommanderAlive && w.last.TryGetValue(f, out WeaponDef d) && d.id == id) return w;
        return null;
    }

    // Caught before anything is thrown: a card just picked from the deck (cmd is still null then), or a spell on himself.
    public static CopyWatch Before(Fortress f, ShotCommand cmd) {
        WeaponDef def = f.Weapon(cmd != null ? cmd.slot : f.selectedSlot);
        if (cmd == null ? !(f.IsHuman && f.CommanderAlive && def.id == WeaponId.DeckOfFate && GamblerHand.Of(f).HasCard) : !(def.selfCast || def.id == WeaponId.DeckOfFate)) return null;
        return Catcher(f, def.id);
    }

    public static void Fired(Fortress f, WeaponDef def) {
        CopyWatch eye = Catcher(f, def.id);
        if (eye != null) eye.StartCoroutine(eye.Catch(f));
        eye?.last.Remove(f);
        if (eye != null) return;
        foreach (TurnEffect e in All) if (e is CopyWatch w && w.owner.team != f.team) w.last[f] = def;
    }

    // ------------------------------------------------------------------ on the HUD, and when time is turned back
    public override string StatusText {
        get {
            if (risen) return null;
            foreach (KeyValuePair<Fortress, WeaponDef> k in last) if (k.Key != null && !k.Key.defeated) return "No copying: " + k.Value.name;
            return "Watching";
        }
    }
    public override Color StatusColor => new Color(1f, 0.5f, 0.45f);

    public override int RewindState {
        get => risen ? 1 : 0;
        set {
            if (value != 0 || !risen) return;
            risen = false;
            owner.setup.heroClass = HeroClass.Professor;
            if (titan != null) Destroy(titan.gameObject);
        }
    }

    // ------------------------------------------------------------------ the hand in the air
    const float Size = 1.7f, Reach = 0.4f, FrontZ = -7.2f;

    // The hand comes up between us and the islands, never through one: the same place in the picture, but in front of the rock.
    static Vector3 InFront(Vector3 p) {
        Vector3 c = Camera.main.transform.position;
        return Vector3.LerpUnclamped(c, p, (FrontZ - c.z) / (p.z - c.z));
    }

    static Vector3 Ahead(Projectile p, float s) { return p.transform.position + p.Velocity * s + 0.5f * s * s * Ballistics.Accel(p.gravityScale, BattleManager.Wind * p.windFactor); }

    // The rival's projectile that is about to get here.
    Projectile Coming(Fortress thief) {
        float line = owner.transform.position.x + owner.Facing * 15f;
        foreach (Projectile p in Projectile.Active) {
            if (p == null || p.finished || p.owner != thief || p.age < 0.12f) continue;
            Vector3 q = Ahead(p, Reach);
            if ((q.x - line) * owner.Facing < 0f && q.y < 17f) return p;
            Vector3 way = q - p.transform.position;
            if (way.sqrMagnitude > 0.01f && Physics.Raycast(p.transform.position, way.normalized, out RaycastHit hit, way.magnitude * 1.25f, Layers.BlockMask | Layers.GroundMask, QueryTriggerInteraction.Ignore) && !p.IsOwnTeam(hit.collider)) return p;
        }
        return null;
    }

    IEnumerator Catch(Fortress thief) {
        TurnActor hold = new GameObject("The hand").AddComponent<TurnActor>();
        pending = true;
        Projectile prey = null;
        for (float idle = 0f, all = 0f; idle < 0.35f && all < 9f; all += Time.deltaTime) {
            prey = Coming(thief);
            if (prey != null) break;
            bool any = false;
            foreach (Projectile p in Projectile.Active) any |= p != null && p.owner == thief && !p.finished;
            idle = any || TurnActor.Count > 1 ? 0f : idle + Time.deltaTime;
            yield return null;
        }

        float dir = owner.Facing;
        Vector3 meet = prey != null ? Ahead(prey, Reach) : new Vector3(owner.transform.position.x + dir * 15f, 5f, 0f);
        meet.y = Mathf.Max(meet.y, World.WaterY + 2f);
        Vector3 root = new Vector3(meet.x - dir * 1.5f, World.WaterY - 9f, FrontZ - 1.5f), water = new Vector3(root.x, World.WaterY, FrontZ - 1f);
        MightyArm arm = MightyArm.Create(hold.transform, dir > 0f ? -1 : 1, Size);
        ModelKit.SetLayer(hold.gameObject, Layers.Effect);
        Vector3 pole = root + new Vector3(-dir * 14f, 9f, 3f);
        // the palm towards what is coming, the fingers up
        Vector3 from = prey != null && prey.Velocity.sqrMagnitude > 4f ? -prey.Velocity.normalized : new Vector3(dir, 0.3f, 0f);
        if (from.y > 0.8f) from = new Vector3(dir * 0.7f, 0.7f, 0f);
        from = (from + Vector3.back * 0.55f).normalized;
        Quaternion turn = MightyArm.Facing(from, Vector3.ProjectOnPlane(Vector3.up + Vector3.right * -dir * 0.25f, from).normalized);

        VFX.Splash(water, 5f);
        ProfessorSounds.Play(ProfessorSounds.Burst, water, 1f);
        ProfessorSounds.Play(ProfessorSounds.Whoosh, water, 0.8f);
        BattleCamera.Shake(0.5f);
        TimeFX.SlowMo(0.45f, 0.75f);
        if (BattleCamera.I != null) BattleCamera.I.Shot(new Vector2(meet.x, Mathf.Max(meet.y - 1f, 1f)), 36f, 0.35f);
        void Hand(Vector3 grip, float curl) {
            arm.hand.All(curl);
            arm.hand.Apply();
            arm.Bend(root, arm.WristFor(grip, turn), pole, turn);
        }

        Vector3 low = new Vector3(root.x, World.WaterY - 5f, water.z), at = low;
        for (float t = 0f; t < Reach; ) {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / Reach), e = 1f - (1f - k) * (1f - k);
            Vector3 aim = InFront(prey != null && !prey.finished ? Vector3.Lerp(meet, prey.transform.position, k * k) : meet);
            at = Vector3.Lerp(low, aim, e);
            Hand(at, -0.12f);
            if (k < 0.6f) FxLayers.Droplet.Emit(at + Random.insideUnitSphere * 2f, new Vector3(Random.Range(-3f, 3f), Random.Range(0f, 5f), 0f), Random.Range(0.15f, 0.4f), 0.9f, new Color(0.8f, 0.92f, 1f, 0.9f));
            yield return null;
        }

        // Got it: everything of his that is in the air goes into the fist.
        Transform fist = EmpressKit.Pivot("Fist", hold.transform, at);
        List<Transform> caught = new List<Transform>();
        void Gather() {
            foreach (Projectile p in Projectile.Active.ToArray()) {
                if (p == null || p.owner != thief || p.finished) continue;
                if (caught.Count > 0 && (p.transform.position.x - at.x) * dir > 9f) continue;       // still on its way
                p.Seize(fist);
                caught.Add(p.transform);
            }
        }
        Gather();
        bool got = caught.Count > 0;
        Vector3 rest = at + new Vector3(-dir * 1.6f, 0.3f, 0f);
        ProfessorSounds.Play(ProfessorSounds.Grab, at, 1f);
        BattleCamera.Shake(0.45f);
        if (got) {
            TimeFX.SlowMo(0.12f, 0.3f);
            FxLayers.Shock.Emit(at + Vector3.back * 3f, Vector3.zero, 9f, 0.4f, new Color(1f, 1f, 1f, 0.8f));
            FxLayers.Flash.Emit(at + Vector3.back * 3f, Vector3.zero, 4f, 0.12f, Color.white);
        }
        for (float t = 0f; t < 0.75f; ) {
            t += Time.deltaTime;
            Gather();
            float k = Mathf.Clamp01(t / 0.22f);
            at = Vector3.Lerp(at, rest, 1f - Mathf.Exp(-9f * Time.deltaTime)) + (t > 0.35f ? (Vector3)Random.insideUnitCircle * 0.05f : Vector3.zero);
            fist.position = at;
            foreach (Transform c in caught) if (c != null) c.localPosition = Vector3.Lerp(c.localPosition, Vector3.zero, 1f - Mathf.Exp(-16f * Time.deltaTime));
            Hand(at, Mathf.Lerp(-0.12f, got ? 0.62f : 0f, k));
            yield return null;
        }

        // Crush.
        Gather();
        foreach (Transform c in caught) if (c != null) Destroy(c.gameObject);
        ProfessorSounds.Play(ProfessorSounds.Crush, at, 1f);
        if (got) {
            Vector3 p = at + Vector3.back * 2.5f;
            WeaponDef def = thief.SelectedWeapon;
            VFX.Sparks(p, def.color, 34);
            VFX.Dust(p, 3f);
            for (int i = 0; i < 12; i++) FxLayers.Chunks(BlockMaterial.Metal).EmitChunk(p, new Vector3(Random.Range(-7f, 7f), Random.Range(-2f, 8f), Random.Range(-3f, 0f)), Vector3.one * Random.Range(0.1f, 0.3f), 1.1f);
            FxLayers.Shock.Emit(p, Vector3.zero, 12f, 0.45f, def.color);
        }
        BattleCamera.Shake(0.7f);
        VFX.FloatingText(at + Vector3.up * 5f, "COPIED!", new Color(1f, 0.35f, 0.3f), 2.4f);
        for (float t = 0f; t < 0.4f; ) { t += Time.deltaTime; Gather(); Hand(at + (Vector3)Random.insideUnitCircle * 0.08f * (1f - t / 0.4f), 1f); yield return null; }

        // No, no, no. (The forefinger is the one next to the thumb.)
        Quaternion open = turn;
        Vector3 wrist = arm.WristFor(at, turn);
        for (float t = 0f; t < 1.15f; ) {
            t += Time.deltaTime;
            Gather();
            foreach (Transform c in caught) if (c != null) Destroy(c.gameObject);
            arm.hand.curl[3] = Mathf.MoveTowards(arm.hand.curl[3], -0.1f, Time.deltaTime * 6f);
            arm.hand.Apply();
            float w = Mathf.Clamp01(t / 0.2f);
            turn = Quaternion.Slerp(open, MightyArm.Facing(Vector3.back, Vector3.up), w) * Quaternion.Euler(0f, 0f, 17f * w * Mathf.Sin(t * 13f));
            arm.Bend(root, wrist, pole, turn);
            yield return null;
        }

        // And under.
        VFX.Splash(water, 3f);
        for (float t = 0f; t < 0.45f; ) { t += Time.deltaTime; float k = Mathf.Clamp01(t / 0.45f); arm.Bend(root + Vector3.down * 8f * k, Vector3.Lerp(wrist, low + Vector3.down * 6f, k * k), pole, turn); yield return null; }
        Destroy(hold.gameObject);
    }

    // ------------------------------------------------------------------ the hand at the camera
    public IEnumerator Snatch(Fortress f, ShotCommand cmd) {
        WeaponDef def = f.Weapon(cmd != null ? cmd.slot : f.selectedSlot);
        bool card = def.id == WeaponId.DeckOfFate;
        PlayingCard picked = card ? GamblerHand.Of(f).TakeCard() : default;
        if (cmd != null) f.selectedSlot = cmd.slot;
        f.Consume(f.selectedSlot);
        last.Remove(f);
        pending = true;
        f.commander.ResetPose();
        BattleHUD.Cinematic = true;

        // Everything here hangs on the camera: x right, y up, z away from us.
        Transform stage = EmpressKit.Pivot("At the camera", Camera.main.transform, Vector3.zero);
        Transform thing = EmpressKit.Pivot("Caught", stage, new Vector3(0f, -4f, 6f));
        if (card) GamblerKit.Card(thing, picked, 1.7f);
        else {
            GameObject model = WeaponFactory.CreateModel(def.id, thing);
            if (model != null) model.transform.localScale *= 1.3f;
        }
        float side = -owner.Facing;                     // he reaches in from his own half of the picture
        MightyArm arm = MightyArm.Create(stage, side < 0f ? 1 : -1, 1.15f);
        ModelKit.SetLayer(stage.gameObject, Layers.Effect);
        Vector3 here = new Vector3(0f, 0.15f, 6f), far = new Vector3(side * 9f, -11f, 34f), shoulder = new Vector3(side * 7f, -9f, 19f), pole = new Vector3(side * 16f, -14f, 12f);
        Quaternion turn = MightyArm.Facing(new Vector3(0f, 0.1f, -1f).normalized, new Vector3(-side * 0.3f, 1f, 0.1f).normalized);
        void Hand(Vector3 grip, float curl, Quaternion q) { arm.hand.All(curl); arm.hand.Apply(); arm.Bend(shoulder, arm.WristFor(grip, q), pole, q); }
        arm.Show(false);

        SFX.Play(card ? SoundId.UIClick : SoundId.TurnStart, null, 0.7f);
        yield return Over(0.4f, k => { thing.localPosition = Vector3.Lerp(new Vector3(0f, -4f, 6f), here, UIKit.EaseOutBack(k)); thing.localRotation = Quaternion.Euler(0f, 360f * (1f - k), 0f); });
        yield return Over(0.35f, k => thing.localPosition = here + Vector3.up * 0.05f * Mathf.Sin(k * 6f));

        arm.Show(true);                                 // out of the sea, a long way off, and all the way up to the glass
        ProfessorSounds.Play(ProfessorSounds.Burst, null, 0.7f);
        ProfessorSounds.Play(ProfessorSounds.Whoosh, null, 1f);
        Vector3 before = here + new Vector3(side * 0.5f, -0.2f, 0.9f);
        yield return Over(0.55f, k => {
            float e = k * k * (3f - 2f * k);
            Hand(Vector3.Lerp(far, before, e * e), -0.2f, Quaternion.Slerp(Quaternion.Euler(35f, 0f, side * 30f) * turn, turn, e));
            thing.localRotation = Quaternion.Euler(0f, 0f, 3f * Mathf.Sin(k * 40f) * k);
        });
        yield return Over(0.13f, k => Hand(Vector3.Lerp(before, here, k), Mathf.Lerp(-0.2f, 0.55f, k), turn));
        ProfessorSounds.Play(ProfessorSounds.Grab, null, 1f);
        BattleCamera.Shake(0.6f);
        VFX.FloatingText(stage.TransformPoint(new Vector3(-side * 1.9f, 0.9f, 5.2f)), "COPIED!", new Color(1f, 0.35f, 0.3f), 0.6f);
        yield return Over(0.45f, k => Hand(here + (Vector3)Random.insideUnitCircle * 0.02f, 0.55f, turn));

        for (int i = thing.childCount - 1; i >= 0; i--) Destroy(thing.GetChild(i).gameObject);        // crushed to a ball
        GameObject ball = ModelKit.MeshPart(thing, MeshKit.Rock(0.42f, 5, 0.3f, 2), Vector3.zero, Vector3.one, Mats.Lit(card ? GamblerKit.Paper : def.color, 0.2f), default, "Crumpled");
        ModelKit.SetLayer(ball, Layers.Effect);
        ProfessorSounds.Play(ProfessorSounds.Crush, null, 1f);
        BattleCamera.Shake(0.5f);
        yield return Over(0.4f, k => Hand(here + (Vector3)Random.insideUnitCircle * 0.035f * (1f - k), Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(k * 4f)), turn));

        // Over his shoulder with it.
        Vector3 back = new Vector3(side * 3.6f, 1.6f, 9f), away = new Vector3(-side * 2.5f, 1.2f, 13f);
        yield return Over(0.3f, k => { Vector3 p = Vector3.Lerp(here, back, k * (2f - k)); Hand(p, 1f, turn); thing.localPosition = p; });
        yield return Over(0.14f, k => { Vector3 p = Vector3.Lerp(back, away, k); Hand(p, 1f - k, turn); thing.localPosition = p; });
        ProfessorSounds.Play(ProfessorSounds.Dash, null, 0.9f, 0.8f);
        Vector3 star = new Vector3(-side * 17f, 13f, 46f);
        yield return Over(0.55f, k => {
            thing.localPosition = Vector3.Lerp(away, star, k);
            thing.localRotation = Quaternion.Euler(900f * k, 700f * k, 0f);
            thing.localScale = Vector3.one * Mathf.Max(0.05f, 1f - k * 0.7f);
            Hand(away + new Vector3(0f, -1.5f * k, 0f), 0f, turn);
        });
        ball.SetActive(false);
        ProfessorKit.Glint(thing, Vector3.zero, 7f, 0.6f);
        ProfessorSounds.Play(ProfessorSounds.Ting, null, 0.9f);

        // No, no, no.
        Vector3 from = away + new Vector3(0f, -1.5f, 0f), shown = new Vector3(side * 0.9f, -0.6f, 8f);
        yield return Over(1.15f, k => {
            for (int i = 0; i < 5; i++) arm.hand.curl[i] = Mathf.MoveTowards(arm.hand.curl[i], i == 3 ? -0.1f : 1f, Time.deltaTime * 7f);
            arm.hand.Apply();
            Quaternion q = turn * Quaternion.Euler(0f, 0f, 16f * Mathf.Sin(k * 15f) * Mathf.Clamp01(k * 5f));
            arm.Bend(shoulder, arm.WristFor(Vector3.Lerp(from, shown, Mathf.SmoothStep(0f, 1f, k * 3f)), turn), pole, q);
        });
        yield return Over(0.35f, k => { shoulder += Vector3.down * 30f * Time.deltaTime; arm.Bend(shoulder, arm.WristFor(Vector3.Lerp(shown, far, k * k), turn), pole, turn); });
        Destroy(stage.gameObject);
        BattleHUD.Cinematic = false;
    }

    static IEnumerator Over(float seconds, System.Action<float> each) {
        for (float t = 0f; t < seconds; ) { t += Time.deltaTime; each(Mathf.Clamp01(t / seconds)); yield return null; }
    }

}
