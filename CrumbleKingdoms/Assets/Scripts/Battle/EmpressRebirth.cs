using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// A rival has killed the Empress. She falls like anybody else and the banner says so; then the sky goes out, two eyes open
// in it, and on the drop of her song she gets up as the Death Empress (HeroClass.DeathEmpress: 100 health, four other
// weapons). BattleManager plays this instead of the collapse of her fortress. If she died by her own hand (Blood Price) she
// stays dead. The scene follows the clip itself (VoidRealm.SongTime), so the drop always lands on her rising; Space or a
// click jumps ahead to it.
public class EmpressRebirth : MonoBehaviour {
    const float Rises = VoidRealm.Drop, Ends = Rises + 5.8f, Shut = 9.72f;
    const float LiftHeight = 3.4f;
    // The heart in the song's opening: it beats faster and faster up to the drop.
    static readonly float[] Beats = { 0.91f, 1.57f, 2.21f, 2.87f, 3.52f, 4.1f, 4.72f, 5.29f, 5.86f, 6.41f, 6.91f, 7.42f, 7.92f, 8.37f, 8.86f };

    Fortress f;
    Commander her;
    VoidRealm realm;
    Cinema cinema;
    float t, last;
    Vector3 corpse, feet;
    Quaternion lying;
    EmpressRisen risen;
    PentagramFx seal;
    ScreenShatter glass;

    public static bool Awaits(Fortress f) {
        return f.HeroClass == HeroClass.Empress && !f.defeated && f.commander != null && f.commander.dead && !f.commander.killedByOwnHand;
    }

    public static IEnumerator Play(Fortress f) {
        EmpressRebirth r = new GameObject("[Rebirth]").AddComponent<EmpressRebirth>();
        r.f = f;
        r.her = f.commander;
        yield return r.Run();
        Destroy(r.gameObject);
    }

    // True once, in the frame the scene's clock passes `when`.
    bool At(float when) { return last < when && t >= when; }

    IEnumerator Run() {
        feet = StandingPlace(f);
        corpse = her.transform.position;
        if (corpse.y < World.WaterY + 0.6f) corpse = feet;                  // the sea gives her back
        lying = her.transform.rotation;
        BattleCamera cam = BattleCamera.I;
        Vector2 stage = new Vector2(corpse.x, corpse.y);
        if (cam != null) cam.Shot(stage + Vector2.up * 1.5f, 21f, 0.8f);
        yield return new WaitForSecondsRealtime(0.9f);                      // "Empress defeated!" like for anybody

        BattleHUD.Cinematic = true;
        realm = VoidRealm.Open();
        realm.scene = true;
        realm.fade = realm.fadeWanted = 0f;
        realm.red = 0.15f;
        realm.ShutAll(50f);
        realm.atCamera = false;
        realm.stareAt = null;
        realm.songVolume = 1f;
        realm.StartSong();
        cinema = Cinema.Open();
        last = -1f;
        t = 0f;
        Vector3 hold = corpse;

        while (t < Ends) {
            // ---------------------------------------------------------- before the drop
            if (At(0.4f)) { realm.fadeWanted = 1f; realm.fadeSpeed = 0.34f; cinema.Bars(true); if (cam != null) cam.Shot(stage + Vector2.up * 6f, 34f, 6f); }
            foreach (float b in Beats) if (At(b)) Beat();
            if (At(1.2f)) EmpressSounds.Play(EmpressSounds.Whisper, null, 0.45f, 0.8f);
            if (At(3.52f)) { realm.OpenEye(0, 0.9f, 0.55f); realm.warp = 0.2f; }              // the sky is cut: one tear opens slowly...
            if (At(4.72f)) { realm.OpenEye(1, 8f, 0.3f); realm.warp = 0.35f; realm.Impact(); }   // ...the other all at once
            if (At(5.29f)) seal = PentagramFx.Spawn(corpse + new Vector3(0f, 2.6f, 1.4f), 3.6f, 4.3f, 60f, 10f, new Color(1.9f, 0.04f, 0.09f), default, 0f, 4.2f);
            if (At(5.86f)) { realm.stareAt = corpse; realm.OpenSmall(1); EmpressSounds.Play(EmpressSounds.Whisper, null, 0.8f); }
            if (At(6.41f)) { realm.Pupils(0.9f); if (cam != null) cam.Shot(stage + Vector2.up * 4.4f, 25f, 4.5f); }
            if (At(6.91f)) { realm.OpenSmall(2); realm.red = 0.4f; }
            if (At(7.42f) || At(8.37f)) Slice();
            if (At(7.92f)) { realm.OpenSmall(3); realm.red = 0.7f; EmpressSounds.Play(EmpressSounds.Whisper, null, 1f, 1.2f); }
            if (At(8.86f)) { Slice(); realm.OpenSmall(9); realm.stareAt = null; realm.atCamera = true; realm.Pupils(0f); realm.warp = 0.35f; }   // and then all of them look at you
            if (t > 5f && t < Rises) Tremble(Mathf.InverseLerp(5f, Rises, t));
            if (t > 6f && t < Rises) {                                      // something picks her up
                float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6f, 9.6f, t));
                hold = corpse + Vector3.up * LiftHeight * k + (Vector3)(Random.insideUnitCircle * 0.06f * k);
                Pose(hold, Quaternion.Slerp(lying, Quaternion.Euler(0f, 0f, -f.Facing * 14f * Mathf.Sin(t * 2f)), k));
            }
            if (At(Shut - 0.05f)) Runner.Run(ScreenShatter.Freeze(OnScreen(hold), 7, g => { if (t < Rises) glass = g; else if (g != null) Destroy(g.gameObject); }));   // the song holds its breath: the picture stands still...
            for (int i = 0; i < 4; i++) if (At(Shut + 0.04f + 0.06f * i) && glass != null) glass.Cut();                                            // ...and is cut to pieces

            // ---------------------------------------------------------- the drop
            if (At(Rises)) Rise(hold);
            if (At(Rises + 0.35f)) Hit(1);
            if (At(Rises + 0.86f)) Hit(2);
            if (At(Rises + 1.5f)) { Hit(3); if (cam != null) cam.Shot(new Vector2(feet.x, feet.y + 4.5f), 24f, 1.6f); }
            if (At(Rises + 2f)) { realm.atCamera = false; realm.stareAt = Rival(); }
            if (At(Rises + 2.3f)) Hit(2);
            if (At(Rises + 3.2f)) Hit(1);
            if (At(Rises + 4.35f)) Hit(3);
            if (t > Rises && t < Ends) {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Rises + 2.8f, Rises + 4.9f, t));
                Pose(Vector3.Lerp(hold, feet, k) + Vector3.up * 0.25f * Mathf.Sin((t - Rises) * 2.2f) * (1f - k), Quaternion.identity);
                if (risen != null) { risen.wingOpen = Mathf.Min(1.12f, Mathf.InverseLerp(Rises, Rises + 0.22f, t) * 1.12f); risen.beat = Mathf.Lerp(3f, 1f, k); }
                if (Random.value < Time.unscaledDeltaTime * 30f) Ember(1f);
            }
            if (At(Rises + 4.8f)) { cinema.Bars(false); if (cam != null) cam.Overview(); }
            yield return null;
            Advance();
            if (t < Shut - 0.4f && Skipped()) { t = last = Shut - 0.35f; realm.Seek(t); realm.fade = 1f; hold = corpse + Vector3.up * LiftHeight; }
        }

        her.rb.isKinematic = false;
        her.Restore(feet, her.maxHP);
        VFX.Dust(feet, 1.4f, new Color(0.05f, 0.01f, 0.02f, 0.8f));
        realm.scene = false;
        realm.atCamera = false;
        realm.stareAt = null;
        BattleHUD.Cinematic = false;
        Destroy(cinema.gameObject);
    }

    // The clip is the clock; without sound the clock runs by itself.
    void Advance() {
        last = t;
        if (TimeFX.Paused) return;
        float own = t + Mathf.Min(Time.unscaledDeltaTime, 0.1f), song = realm.SongTime;
        t = song >= 0f && Mathf.Abs(song - own) < 0.5f ? Mathf.Max(t, Mathf.Lerp(own, song, 0.5f)) : own;
    }

    static bool Skipped() {
        return (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) || (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame));
    }

    void Pose(Vector3 p, Quaternion r) {
        if (!her.rb.isKinematic) { her.rb.linearVelocity = Vector3.zero; her.rb.isKinematic = true; }
        her.rb.position = p;
        her.rb.rotation = r;
        her.transform.SetPositionAndRotation(p, r);
    }

    // ------------------------------------------------------------------ before
    void Beat() {
        EmpressSounds.Play(EmpressSounds.Heart, null, 0.4f + 0.05f * t, 1f);
        if (t > 4.6f) realm.Dart();
        realm.burst = Mathf.Max(realm.burst, 0.12f + t * 0.055f);
        BattleCamera.Shake(0.1f + 0.028f * t);
    }

    // Stones and embers leave the ground, dust trickles out of every wall on the map.
    void Tremble(float k) {
        BattleCamera.Shake(Time.unscaledDeltaTime * (1.5f + 1.1f * k));
        int n = Random.value < k ? 3 : 1;
        for (int i = 0; i < n; i++) Ember(k);
        if (Random.value < Time.unscaledDeltaTime * 10f * k) {
            Fortress any = BattleManager.I.fortresses[Random.Range(0, BattleManager.I.fortresses.Count)];
            if (any.blocks.Count > 0) { Block b = any.blocks[Random.Range(0, any.blocks.Count)]; if (b != null) VFX.Dust(b.transform.position, 0.6f); }
        }
    }

    void Ember(float k) {
        Fortress any = BattleManager.I.fortresses[Random.Range(0, BattleManager.I.fortresses.Count)];
        Vector3 p = (Random.value < 0.6f ? her.fortress.transform.position : any.transform.position) + new Vector3(Random.Range(-11f, 11f), Random.Range(-0.5f, 1f), Random.Range(-3f, 0.5f));
        FxLayers.Ember.Emit(p, new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(1.5f, 5f) * (0.4f + k), 0f), Random.Range(0.08f, 0.24f), Random.Range(1f, 2.2f), new Color(1f, 0.09f, 0.1f));
    }

    // ------------------------------------------------------------------ the drop
    void Rise(Vector3 at) {
        Debug.Log("[Siege] the Empress rises at " + t.ToString("0.000") + " s, the song is at " + realm.SongTime.ToString("0.000") + " s");
        if (glass != null) glass.Break();
        if (seal != null) Destroy(seal.gameObject);
        ClearGround();
        her.RiseAs(HeroClass.DeathEmpress, feet);
        risen = her.rig.GetComponent<EmpressRisen>();
        if (risen != null) risen.wingOpen = 0f;
        for (int i = 0; i < 4; i++) f.cooldowns[i] = 0;
        f.selectedSlot = 0;
        foreach (Block b in f.blocks) if (b != null && b.IsAlive) { b.Extinguish(); b.Reskin(HeroClass.DeathEmpress); }
        Pose(at, Quaternion.identity);

        realm.fade = realm.fadeWanted = 1f;
        realm.SlamOpen();
        realm.red = 1f;
        realm.burst = 2.4f;
        realm.warp = 1f;
        realm.Impact();
        EmpressSounds.Play(EmpressSounds.Rise, null, 1f, 1.0001f);
        VFX.ScreenFlash(new Color(1f, 0.92f, 0.92f, 0.55f), 0.22f);
        BattleCamera.Shake(1f);
        TimeFX.SlowMo(0.35f, 0.35f);
        if (BattleCamera.I != null) BattleCamera.I.Shot(new Vector2(at.x, at.y + 1.6f), 12.5f, 0.28f);
        cinema.Title("DEATH EMPRESS");

        Vector3 c = at + new Vector3(0f, 1.2f, 0f);
        PentagramFx.Spawn(c + Vector3.forward * 1.5f, 0.5f, 6.5f, 4.6f, 34f, new Color(2f, 0.05f, 0.1f), default, 0f, 0.1f);
        Vector3 ground = new Vector3(feet.x, feet.y + 0.06f, -1f);
        PentagramFx.Spawn(ground, 1f, 7.5f, 4.4f, 50f, new Color(2.4f, 0.08f, 0.14f), default, 0f, 0.15f, new Vector3(86f, 0f, 0f));
        for (int i = 0; i < 9; i++) {                                       // pentagrams hurled out on every side
            float a = (i * 40f + Random.Range(-10f, 10f)) * Mathf.Deg2Rad;
            Vector3 v = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.75f + 0.15f, -0.25f) * Random.Range(16f, 30f);
            PentagramFx.Spawn(c, 0.3f, Random.Range(1.4f, 3f), Random.Range(1.2f, 2f), Random.Range(-420f, 420f), new Color(3f, 0.14f, 0.22f), v, i * 0.02f, 0.05f,
                              new Vector3(Random.Range(-50f, 50f), Random.Range(-60f, 60f), 0f), 0.4f);
        }
        Waves(c, 4, 1f);
        FlameFx.Burst(c, 60, 17f, 0.42f);
        VFX.LightFlash(c, new Color(1f, 0.1f, 0.14f), 22f, 40f, 1.2f);
        for (int i = 0; i < 90; i++) Ember(1f);
        foreach (Fortress any in BattleManager.I.fortresses)                // the whole map jumps (far too little to break anything)
            foreach (Block b in any.blocks) if (b != null && b.rb != null && !b.rb.isKinematic) b.rb.AddForce(Vector3.up * Random.Range(0.3f, 1.1f), ForceMode.VelocityChange);
    }

    void Waves(Vector3 c, int n, float k) {
        for (int i = 0; i < n; i++) {
            float r = (9f + 9f * i) * k;
            Color col = i % 2 == 0 ? new Color(3f, 0.1f, 0.18f) : new Color(2.2f, 0.35f, 0.42f);
            int pieces = 7 + 2 * i, at = i;
            Runner.DelayRealtime(0.05f * i, () => SlashFx.Spawn(c, r, 0.75f + 0.12f * at, col, pieces, at % 2 == 0 ? 35f : -45f, 0.06f, new Vector3(at * 9f - 12f, at * 14f - 20f, 0f)));
        }
    }

    // One of the hits that follow the drop.
    void Hit(int n) {
        Vector3 c = her.transform.position + Vector3.up * 1.2f;
        BattleCamera.Shake(0.55f);
        realm.Impact();
        for (int i = 0; i < n; i++) Runner.DelayRealtime(0.07f * i, Slice);
        realm.burst = Mathf.Max(realm.burst, 1.3f);
        realm.warp = Mathf.Max(realm.warp, 0.5f);
        Waves(c, 2, 0.8f + 0.3f * n);
        cinema.Jolt();
        VFX.ScreenFlash(new Color(0.75f, 0f, 0.04f, 0.28f), 0.25f);
        for (int i = 0; i < 2 + n; i++) {
            float a = Random.Range(0f, Mathf.PI * 2f);
            PentagramFx.Spawn(c, 0.2f, Random.Range(1.5f, 4f), 1.5f, Random.Range(-300f, 300f), new Color(2.8f, 0.12f, 0.2f), new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.6f + 0.2f, 0f) * Random.Range(9f, 22f), 0f, 0.06f,
                              new Vector3(Random.Range(-40f, 40f), Random.Range(-50f, 50f), 0f), 0.5f);
        }
        FlameFx.Burst(c, 10, 11f, 0.35f);
    }

    // A cut right across the picture, through where she is.
    void Slice() {
        if (her == null) return;
        Vector3 p = her.transform.position + new Vector3(Random.Range(-4f, 4f), Random.Range(-1f, 4f), 0f);
        CutFx.Spawn(p, Random.Range(-70f, 70f), 75f, 1.1f, 0.3f, 0.75f);
    }

    static Vector2 OnScreen(Vector3 p) {
        Vector3 v = Camera.main != null ? Camera.main.WorldToViewportPoint(p + Vector3.up) : new Vector3(0.5f, 0.5f, 1f);
        return new Vector2(Mathf.Clamp(v.x, 0.2f, 0.8f), Mathf.Clamp(v.y, 0.2f, 0.8f));
    }

    Vector3? Rival() {
        Commander c = EmpressKit.NearestEnemy(f);
        return c != null ? c.AimPoint : (Vector3?)null;
    }

    // ------------------------------------------------------------------ where she stands afterwards
    // Where she fell if that is on land, else her old chamber; on top of whatever lies there.
    public static Vector3 StandingPlace(Fortress f) {
        Vector3 p = f.commander.transform.position;
        bool land = p.y > World.WaterY + 1f && Physics.Raycast(new Vector3(p.x, p.y + 1f, 0f), Vector3.down, out _, 80f, Layers.GroundMask);
        if (!land) p = f.transform.TransformPoint(f.blueprint.commanderSpot);
        if (Physics.SphereCast(new Vector3(p.x, p.y + 1.2f, 0f), 0.25f, Vector3.down, out RaycastHit hit, 80f, Layers.GroundMask | Layers.BlockMask, QueryTriggerInteraction.Ignore))
            p.y = hit.point.y;
        return new Vector3(p.x, p.y + 0.03f, 0f);
    }

    // Blocks lying where her body goes turn to shadow.
    void ClearGround() {
        foreach (Collider c in Physics.OverlapCapsule(feet + Vector3.up * 0.45f, feet + Vector3.up * 1.35f, 0.34f, Layers.BlockMask, QueryTriggerInteraction.Ignore)) {
            Block b = c.GetComponentInParent<Block>();
            if (b != null && b.IsAlive) ShadowPop.Of(b);
        }
    }

    void OnDestroy() { BattleHUD.Cinematic = false; if (cinema != null) Destroy(cinema.gameObject); if (glass != null && t < Rises) Destroy(glass.gameObject); }

    // ------------------------------------------------------------------ bars, black and the name
    class Cinema : MonoBehaviour {
        RectTransform top, low, nameRoot;
        Image black;
        TextMeshProUGUI[] words;
        float bars, barsWanted, titleAt = -1f, jolt;

        public static Cinema Open() {
            Canvas c = UIKit.CreateCanvas(null, "[Rebirth screen]", 850);
            Cinema s = c.gameObject.AddComponent<Cinema>();
            s.top = Bar(c.transform, 1f);
            s.low = Bar(c.transform, 0f);
            s.nameRoot = UIKit.Rect(c.transform, "Name").Place(new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(1900f, 260f));
            s.words = new TextMeshProUGUI[3];
            Color[] cols = { new Color(0.95f, 0.02f, 0.07f), new Color(0.2f, 0.75f, 0.85f, 0.55f), new Color(1f, 0.97f, 0.97f) };
            for (int i = 0; i < 3; i++) {
                TextMeshProUGUI w = UIKit.Rect(s.nameRoot, "Word").Fill().gameObject.AddComponent<TextMeshProUGUI>();
                if (TMP_Settings.defaultFontAsset != null) w.font = TMP_Settings.defaultFontAsset;
                w.fontSize = 104f;
                w.fontStyle = FontStyles.Bold;
                w.characterSpacing = 20f;
                w.alignment = TextAlignmentOptions.Center;
                w.textWrappingMode = TextWrappingModes.NoWrap;
                w.color = cols[i];
                w.raycastTarget = false;
                s.words[i] = w;
            }
            s.nameRoot.gameObject.SetActive(false);
            s.black = UIKit.Img(c.transform, null, new Color(0f, 0f, 0f, 0f), "Black");
            s.black.rectTransform.Fill(-20f, -20f, -20f, -20f);
            s.black.raycastTarget = false;
            return s;
        }

        static RectTransform Bar(Transform parent, float anchorY) {
            Image i = UIKit.Img(parent, null, Color.black, "Bar");
            i.raycastTarget = false;
            RectTransform r = i.rectTransform;
            r.anchorMin = new Vector2(0f, anchorY);
            r.anchorMax = new Vector2(1f, anchorY);
            r.pivot = new Vector2(0.5f, anchorY);
            r.anchoredPosition = Vector2.zero;
            r.sizeDelta = new Vector2(40f, 0f);
            return r;
        }

        public void Bars(bool on) { barsWanted = on ? 1f : 0f; }
        public void Black(float a) { black.color = new Color(0f, 0f, 0f, a); }
        public void Jolt() { jolt = 1f; }
        public void Title(string text) {
            foreach (TextMeshProUGUI w in words) w.text = text;
            titleAt = Time.unscaledTime;
            jolt = 1f;
            nameRoot.gameObject.SetActive(true);
        }

        void Update() {
            float dt = Time.unscaledDeltaTime;
            bars = Mathf.MoveTowards(bars, barsWanted, dt * 1.4f);
            float h = 118f * Mathf.SmoothStep(0f, 1f, bars);
            top.sizeDelta = low.sizeDelta = new Vector2(40f, h);
            jolt = Mathf.MoveTowards(jolt, 0f, dt * 3.2f);
            if (titleAt < 0f) return;
            float a = Time.unscaledTime - titleAt, alpha = Mathf.Clamp01(a * 20f) * Mathf.Clamp01((3.4f - a) * 1.6f);
            float j = 4f + 46f * jolt * jolt;
            for (int i = 0; i < 3; i++) {
                words[i].rectTransform.anchoredPosition = i == 2 ? Random.insideUnitCircle * j * 0.12f : new Vector2((i == 0 ? -1f : 1f) * j * Random.Range(0.4f, 1f), Random.Range(-0.35f, 0.35f) * j);
                Color c = words[i].color;
                c.a = alpha * (i == 1 ? 0.55f : 1f) * (Random.value < 0.06f + jolt * 0.2f ? 0.2f : 1f);
                words[i].color = c;
                words[i].characterSpacing = 20f + a * 4f;
            }
            nameRoot.localScale = Vector3.one * (1f + 0.35f * jolt * jolt);
        }
    }
}
