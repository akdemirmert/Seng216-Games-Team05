using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// How often each sister has thrown. Two and two, in any order, and the sky is theirs (EclipseRise).
public class TwinsCount : TurnEffect {
    public const int Each = 2;
    public int sun, moon;
    public bool called, risen;
    EclipseTitan titan;

    public static TwinsCount Of(Fortress f) {
        foreach (TurnEffect e in All) if (e is TwinsCount w && w.owner == f) return w;
        return null;
    }

    public static void Open(Fortress f) {
        TwinsCount c = new GameObject("Sun and moon").AddComponent<TwinsCount>();
        c.Init(f, null);
        c.createdTurn = -1;                            // it is as old as the battle: no clock takes it away
        if (f.HeroClass == HeroClass.Eclipse) c.Stand();
    }

    public static void Fired(Fortress f, WeaponDef def) {
        TwinsCount c = f.HeroClass == HeroClass.Twins ? Of(f) : null;
        if (c == null) return;
        if (def.slot < 2) c.sun = Mathf.Min(Each, c.sun + 1); else c.moon = Mathf.Min(Each, c.moon + 1);
    }

    public bool Ready => !risen && (called || sun >= Each && moon >= Each);
    public EclipseTitan Stand() { risen = true; called = false; return titan = EclipseTitan.Create(owner); }

    public override string StatusText => risen ? null : "Sun " + sun + "/" + Each + "  Moon " + moon + "/" + Each;
    public override Color StatusColor => sun > moon ? TwinsKit.Gold : moon > sun ? TwinsKit.Silver : new Color(1f, 0.88f, 0.7f);
    public override float StatusMeter => risen ? -1f : (sun + moon) / (2f * Each);

    public override int RewindState {
        get => sun | moon << 2 | (risen ? 16 : 0);
        set {
            if (risen && (value & 16) == 0) {
                risen = false;
                owner.setup.heroClass = HeroClass.Twins;
                if (titan != null) Destroy(titan.gameObject);
            }
            sun = value & 3;
            moon = value >> 2 & 3;
        }
    }

    void OnDestroy() { if (titan != null) Destroy(titan.gameObject); }
}

// Two and two. The sisters let go of each other's hand and turn back to back; one hauls the sun in from the left on threads of gold, the other one the moon from the right
// on threads of silver, a pull to every bar. Over the middle of the field the moon slides across the sun; as their hands meet, the last light goes out. Out of the black
// disc comes the one they dream. Everything waits for TwinsSounds' song. Space or a click jumps to the end.
public class EclipseRise : MonoBehaviour {
    const float Pull = TwinsSounds.Beat * 2f, First = TwinsSounds.FirstPull, Total = TwinsSounds.Total, Comes = TwinsSounds.Comes, Eyes = TwinsSounds.Eyes, Leaves = Eyes + 2.3f, Done = Eyes + 5.4f;
    const float Far = 30f, Radius = 8.5f;
    static readonly float[] Share = { 0.24f, 0.46f, 0.66f, 0.83f, 1f };

    Fortress f;
    TwinsBody girls;
    EclipseTitan titan;
    CathedralHud hud;
    TwinsTheme theme;
    Transform sun, moon;
    Material sunMat, sunGlow, moonMat, moonGlow;
    readonly List<LineRenderer> threads = new List<LineRenderer>();
    float t, last;
    Vector3 middle;

    public static bool Playing { get; private set; }

    public static bool Awaits(Fortress f) {
        TwinsCount c = f.defeated || !f.CommanderAlive || f.HeroClass != HeroClass.Twins ? null : TwinsCount.Of(f);
        return c != null && c.Ready;
    }

    public static IEnumerator Play(Fortress f) {
        EclipseTitan titan = TwinsCount.Of(f).Stand();
        if (!(GameSession.AutoPlay && TimeFX.Speed > 1.2f)) {
            EclipseRise r = new GameObject("[Eclipse]").AddComponent<EclipseRise>();
            r.f = f;
            r.titan = titan;
            r.girls = f.commander.rig.GetComponent<TwinsBody>();
            yield return r.Run();
            Destroy(r.gameObject);
        }
        f.setup.heroClass = HeroClass.Eclipse;
        f.selectedSlot = 0;
        for (int i = 0; i < 4; i++) f.cooldowns[i] = 0;
    }

    bool At(float when) { return last < when && t >= when; }
    static float Ease(float a, float b, float x) { return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x)); }
    static bool Skipped() { return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame || Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame); }

    // How far the two are on their way (0..1): each pull brings them on quickly, then they hang on the threads for a moment.
    static float Way(float at) {
        int n = Mathf.FloorToInt((at - First) / Pull);
        if (n < 0) return 0f;
        if (n >= Share.Length) return 1f;
        float k = Mathf.Clamp01((at - First - n * Pull) / (Pull * (n == Share.Length - 1 ? 1f : 0.72f))), from = n == 0 ? 0f : Share[n - 1];
        return Mathf.Lerp(from, Share[n], n == Share.Length - 1 ? k * k * (3f - 2f * k) : 1f - (1f - k) * (1f - k) * (1f - k));
    }
    // 0 = arms stretched out for the next pull, 1 = the thread at their hearts.
    static float Hauled(float at) { float k = Mathf.Repeat(at - First, Pull) / Pull; return at < First ? 0f : k < 0.6f ? Mathf.SmoothStep(0f, 1f, k / 0.45f) : 1f - Mathf.SmoothStep(0f, 1f, (k - 0.6f) / 0.4f); }

    static float HalfWidth(float z) {
        Camera c = Camera.main;
        return c == null ? 60f : Mathf.Tan(c.fieldOfView * 0.5f * Mathf.Deg2Rad) * c.aspect * (z - c.transform.position.z);
    }

    IEnumerator Run() {
        BattleCamera cam = BattleCamera.I;
        middle = new Vector3(0f, 21f, Far);
        BattleHUD.Cinematic = Playing = true;
        hud = CathedralHud.Open();
        hud.Bars(true);
        Build();
        titan.busy = girls.free = true;
        titan.show = titan.corona = titan.wings.spread = 0f;
        titan.sunAt = middle + Vector3.back * 0.5f;
        titan.sunRadius = Radius;
        titan.Dark.wanted = 0.001f;
        girls.asleep = false;
        Vector3 us = f.commander.transform.position + Vector3.up * 1.05f, mid = new Vector3(0f, 10f, 0f);
        if (cam != null) cam.Shot(us + Vector3.up * 0.15f, 5.2f, 0.9f);
        yield return new WaitForSecondsRealtime(0.25f);
        theme = TwinsTheme.Open();
        t = 0f;
        last = -1f;
        float wide = 60f, startX = 90f;

        while (t < Done) {
            if (At(0.5f)) hud.Quote("Now?");
            if (At(1.7f)) hud.Quote("Now.");
            if (At(2.7f)) { hud.Quote(null); if (cam != null) cam.Shot(mid, wide, 1f); }
            if (At(First - 0.05f)) startX = Mathf.Max(55f, HalfWidth(Far) + Radius * 1.3f);
            if (t < First - 0.05f) startX = 400f;
            for (int n = 0; n < Share.Length; n++) if (At(First + n * Pull)) {
                TwinsSounds.Play(TwinsSounds.Pull, null, 0.8f, 0.94f + 0.04f * n);
                BattleCamera.Shake(0.16f + 0.05f * n);
            }
            if (At(First + Pull * 2f - 0.3f) && cam != null) cam.Shot(us + Vector3.up * 0.55f, 7.5f, 0.7f);        // the two of them at work
            if (At(First + Pull * 3f - 0.15f) && cam != null) cam.Shot(new Vector2(middle.x, 13f), 58f, 0.9f);
            Bodies(startX);
            Girls();
            Threads();
            if (At(Total - 1.2f)) titan.Dark.speed = 0.9f;
            if (t > First) titan.Dark.wanted = t < Total - 1.2f ? 0.55f * Way(t) : 1f;

            if (At(Total)) Blackout();
            if (t > Total) titan.corona = Mathf.Max(titan.corona, Ease(Total, Total + 0.7f, t));
            if (At(Total + 0.45f)) { hud.Title("ECLIPSE", "they dream her together", true); if (cam != null) cam.Shot(new Vector2(middle.x, middle.y - 1f), 26f, 1.8f); }
            if (t > Comes - 0.1f) Her(cam);
            yield return null;
            last = t;
            if (!TimeFX.Paused) t = theme != null ? Mathf.Max(t, theme.T) : t + Time.unscaledDeltaTime;
            if (t > 0.6f && t < Leaves && Skipped()) {
                if (last < Total) Blackout();
                t = last = Leaves;
                if (theme != null) theme.Seek(t);
                hud.Quote(null);
                titan.Dark.k = titan.Dark.wanted = 1f;
                titan.corona = 1f;
                if (cam != null) cam.Overview();
            }
        }
        titan.show = titan.corona = titan.wings.spread = 1f;
        titan.place = titan.sunAt = null;
        titan.sunRadius = EclipseTitan.HaloRadius;
        titan.her.shut = false;
        titan.Dark.wanted = 1f;
        titan.Dark.speed = 0.6f;
        titan.Free();
        girls.free = false;
        girls.asleep = true;
        BattleHUD.Cinematic = false;
    }

    // ------------------------------------------------------------------ the sky
    void Build() {
        sun = TwinsKit.Disc(transform, "The sun", Vector3.one * 999f, Radius * 2f / 0.72f, sunMat = TwinsKit.Sky("SkySun", new Color(2.2f, 1.8f, 1.35f, 1f)));
        TwinsKit.Disc(sun, "Shine", new Vector3(0f, 0f, 0.5f), 3f, sunGlow = new Material(FxAssets.Additive(FxAssets.Glow, 1f)));
        moon = TwinsKit.Disc(transform, "The moon", Vector3.one * 999f, Radius * 2.06f / 0.96f, moonMat = TwinsKit.Sky("SkyMoon", new Color(1.3f, 1.4f, 1.7f, 1f)));
        TwinsKit.Disc(moon, "Shine", new Vector3(0f, 0f, 0.5f), 2.2f, moonGlow = new Material(FxAssets.Additive(FxAssets.Glow, 1f)));
        sunGlow.renderQueue = moonGlow.renderQueue = sunMat.renderQueue - 1;
        moonMat.renderQueue = sunMat.renderQueue + 1;
        for (int i = 0; i < 8; i++) {
            LineRenderer l = new GameObject("Thread").AddComponent<LineRenderer>();
            l.transform.SetParent(transform, false);
            l.sharedMaterial = FxAssets.Additive(FxAssets.Beam, 1.2f);
            l.positionCount = 14;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.enabled = false;
            threads.Add(l);
        }
    }

    void Bodies(float startX) {
        float way = Way(t), lift = Mathf.Sin(way * Mathf.PI) * 3f, shake = t > First && t < Total ? 0.1f * Mathf.Sin(t * 23f) : 0f;
        sun.position = Vector3.Lerp(new Vector3(-startX, 6f, Far), middle, way) + new Vector3(0f, lift + shake, 0f);
        moon.position = Vector3.Lerp(new Vector3(startX, 27f, Far - 0.4f), middle + Vector3.back * 0.4f, way) + new Vector3(0f, lift - shake, 0f);
        float near = Mathf.Clamp01(1f - (sun.position - moon.position).magnitude / (Radius * 2.6f)), gone = t > Total ? 1f : 0f;
        sunMat.SetColor("_Color", new Color(2.2f, 1.8f, 1.35f, 1f - gone));
        sunGlow.SetColor("_BaseColor", new Color(1f, 0.6f, 0.22f) * 0.75f * (1f - 0.75f * near) * (1f - gone));
        Color lit = Color.Lerp(new Color(1.3f, 1.4f, 1.7f), new Color(0.03f, 0.025f, 0.06f), near * 1.15f);           // the light is behind it now
        lit.a = 1f - Ease(Total + 0.6f, Total + 0.8f, t);
        moonMat.SetColor("_Color", lit);
        moonGlow.SetColor("_BaseColor", new Color(0.35f, 0.5f, 1f) * 0.45f * (1f - near) * (1f - gone));
        if (t > First && t < Total && Random.value < 0.7f) {
            FxLayers.Ember.Emit(sun.position + (Vector3)Random.insideUnitCircle.normalized * Radius + Vector3.back * 2f, new Vector3(-3f, 0f, 0f), Random.Range(0.4f, 1.1f), 1.2f, TwinsKit.GoldHdr * 0.5f);
            FxLayers.Star.Emit(moon.position + (Vector3)Random.insideUnitCircle.normalized * Radius + Vector3.back * 2f, new Vector3(3f, 0f, 0f), Random.Range(0.5f, 1.4f), 1.2f, TwinsKit.SilverHdr * 0.5f);
        }
        if (t > Total - 0.75f && t < Total + 0.35f)                                                                    // the last light through the valleys of the moon
            for (int i = 0; i < 9; i++) {
                float a = (62f + i * 13f - 60f * Ease(Total - 0.75f, Total + 0.2f, t)) * Mathf.Deg2Rad, s = (i % 3 == 0 ? 2.6f : 1.5f) * (1f - Ease(Total, Total + 0.35f, t));
                FxLayers.Flash.Emit(middle + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * Radius * 1.02f + Vector3.back * 3f, Vector3.zero, s, 0.06f, new Color(1f, 0.9f, 0.7f));
            }
    }

    void Blackout() {
        TwinsSounds.Play(TwinsSounds.Join, null, 1f);
        Vector3 d = middle + new Vector3(0.7f, 0.72f, 0f) * Radius + Vector3.back * 4f;                               // the diamond on the ring
        FxLayers.Flash.Emit(d, Vector3.zero, 26f, 0.7f, new Color(1f, 0.95f, 0.85f));
        for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f + 0.2f; FxLayers.Ray.Emit(d, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (i % 2 == 0 ? 26f : 13f), 0.7f, 0.6f, new Color(1f, 0.9f, 0.7f)); }
        FxLayers.Shock.Emit(middle + Vector3.back * 3f, Vector3.zero, 70f, 1.1f, TwinsKit.Gold);
        VFX.ScreenFlash(new Color(1f, 0.95f, 0.85f, 0.55f), 0.35f);
        BattleCamera.Shake(0.9f);
        titan.Dark.HideBodies();
        titan.Dark.k = Mathf.Max(titan.Dark.k, 0.7f);
    }

    // ------------------------------------------------------------------ the two of them
    void Girls() {
        girls.Haul(Ease(0.2f, 0.8f, t), Ease(2.3f, 3.1f, t), Hauled(t), Ease(Total - 0.55f, Total, t), Ease(Total + 1f, Total + 2f, t));
        if (At(Total)) {
            Vector3 hands = girls.sun.Palm(girls.Hand(girls.sun, 1f));
            FxLayers.Flash.Emit(hands + Vector3.back, Vector3.zero, 3f, 0.4f, new Color(1f, 0.9f, 0.75f));
            FxLayers.Shock.Emit(hands + Vector3.back, Vector3.zero, 5f, 0.5f, TwinsKit.Gold);
        }
    }

    // From her hand to her star, slack while she reaches, taut while she hauls.
    void Threads() {
        bool on = t > First - 0.45f && t < Total;
        for (int i = 0; i < threads.Count; i++) {
            LineRenderer l = threads[i];
            l.enabled = on;
            if (!on) continue;
            bool s = i < threads.Count / 2;
            TwinFigure g = s ? girls.sun : girls.moon;
            float w = s ? -1f : 1f, n = i % 4 - 1.5f, slack = (1f - Hauled(t)) * 0.8f + 0.12f, a = (90f + w * -90f + n * 26f) * Mathf.Deg2Rad, reach = Ease(First - 0.45f, First, t);
            Vector3 from = g.Palm(girls.Hand(g, w)), to = (s ? sun : moon).position + new Vector3(-Mathf.Cos(a) * -1f, Mathf.Sin(a), 0f) * Radius * 0.93f;
            to = Vector3.Lerp(from, to, reach);
            for (int k = 0; k < l.positionCount; k++) {
                float q = k / (l.positionCount - 1f);
                l.SetPosition(k, Vector3.Lerp(from, to, q) + new Vector3(0f, (-slack * 5f + n * 0.7f + 0.35f * Mathf.Sin(q * 9f + t * 7f + i)) * Mathf.Sin(q * Mathf.PI), 0f));
            }
            l.startWidth = 0.05f; l.endWidth = 0.55f;
            Color c = (s ? new Color(1f, 0.68f, 0.25f) : new Color(0.6f, 0.78f, 1f)) * (0.55f + 0.6f * Hauled(t));
            l.startColor = c; l.endColor = c * 0.8f;
        }
    }

    // ------------------------------------------------------------------ her
    void Her(BattleCamera cam) {
        TwinFigure h = titan.her;
        Vector3 born = new Vector3(0f, middle.y - 1.42f * EclipseTitan.Size, 24f), near = new Vector3(0f, born.y, 7f), home = titan.Home;
        float come = Ease(Comes, Eyes - 0.4f, t), go = Ease(Leaves, Done - 0.5f, t), open = Ease(Eyes - 0.1f, Eyes + 0.5f, t);
        if (At(Comes)) TwinsSounds.Play(TwinsSounds.Hush, null, 0.7f);
        titan.show = Ease(Comes, Comes + 2.4f, t);
        titan.place = Vector3.Lerp(Vector3.Lerp(born, near, come), home, go) + new Vector3(0f, 0f, 9f) * Mathf.Sin(go * Mathf.PI);
        Vector3 halo = titan.Head + new Vector3(0f, 0f, 2.6f);
        titan.sunAt = Vector3.Lerp(middle + Vector3.back * 0.5f, halo, Mathf.Max(come * come, go));
        titan.sunRadius = Mathf.Lerp(Radius, EclipseTitan.HaloRadius, come * come);
        if (titan.show < 1f) titan.Embers(4);
        h.shut = t < Eyes;
        if (t > Eyes - 0.05f) titan.wings.spread = 1f;                // folded about her until she looks
        h.nod = Mathf.Lerp(20f, 0f, open);
        h.yaw = Mathf.Lerp(0f, -15f, go);
        h.near.speed = h.far.speed = 5f;
        // hands crossed over her heart, then thrown open
        Vector3 cross = new Vector3(-0.07f, 1.09f, -0.27f), wide = new Vector3(0.36f, 1.2f, -0.12f), calm = new Vector3(0.31f, 0.97f, -0.17f);
        Vector3 goal = Vector3.Lerp(Vector3.Lerp(cross, wide, open), calm, go);
        h.near.goal = goal;
        h.far.goal = new Vector3(-goal.x, goal.y + (1f - open) * 0.05f, goal.z - (1f - open) * 0.045f);
        if (At(Comes + 0.5f) && cam != null) cam.Shot(new Vector2(0f, middle.y - 1f), 14f, 2.6f);
        if (At(Eyes - 0.9f) && cam != null) cam.Shot(new Vector2(0f, middle.y + 0.1f), 4f, 1.2f);
        if (At(Eyes)) {
            TwinsSounds.Play(TwinsSounds.Flare, null, 0.8f, 0.8f);
            VFX.ScreenFlash(new Color(1f, 0.8f, 0.5f, 0.4f), 0.3f);
            FxLayers.Shock.Emit(titan.Head + Vector3.back * 2f, Vector3.zero, 26f, 0.8f, TwinsKit.Gold);
            BattleCamera.Shake(0.7f);
            hud.Quote("Look at me.");
        }
        if (At(Eyes + 0.9f) && cam != null) cam.Shot(new Vector2(0f, middle.y - 5f), 34f, 1.4f);
        if (At(Leaves)) { hud.Quote(null); if (cam != null) cam.Overview(); }
        if (At(Done - 1f)) hud.Bars(false);
    }

    void OnDestroy() {
        Playing = false;
        if (hud != null) Destroy(hud.gameObject);
        foreach (Material m in new[] { sunMat, sunGlow, moonMat, moonGlow }) Destroy(m);
    }
}
