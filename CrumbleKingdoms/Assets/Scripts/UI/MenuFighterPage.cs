using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Choose your fighter: the whole cast in one row along the bottom, the fighters themselves large on the stage above it
// (FighterStage). Pointing at a portrait brings that fighter on, a click locks it in.
// Duel: player 1 chooses (left), then player 2 (right), then the row makes way for the arena and the rules, and FIGHT!
// Campaign: one choice; the right half explains the fighter's four weapons.
public class MenuFighterPage : MonoBehaviour {
    enum Step { First, Second, Arena }

    const float StripH = 196f, TileH = 164f, TileMaxW = 150f, TileGap = 10f, PlateH = 150f;

    class Tile { public RectTransform root; public Image face; public float lift; }

    // One side's name plate and cursor.
    class Corner {
        public int cursor = -1;                       // the tile this side points at
        public bool him;                              // on the Lovers: the man
        public bool locked;
        public HeroClass Hero => him && cursor == (int)HeroClass.Lovers ? HeroClass.LoversHim : (HeroClass)Mathf.Max(0, cursor);
        public RectTransform plate, frame;
        public CanvasGroup plateGroup, frameGroup;
        public Image[] icons;
        public TextMeshProUGUI name, tagline, who, ready, nobody;
        public float slide, pop;
        public Color team;
    }

    MainMenuUI menu;
    FighterStage stage;
    bool duel;
    DuelOptions options;
    Step step;
    float lockedAt;
    readonly List<Tile> tiles = new List<Tile>();
    readonly Corner[] corners = new Corner[2];
    RectTransform strip, arena, versus, couple;
    CanvasGroup arenaGroup, versusGroup, coupleGroup;
    readonly Image[] coupleRims = new Image[2];
    bool asking;                                      // the Lovers are chosen: the woman or the man?
    TextMeshProUGUI turn, hint, info;
    Image[] listIcons;
    TextMeshProUGUI[] listTitles, listTexts;
    GameObject skillRow;
    UIButton fight;
    float arenaIn, turnPop;

    public static MenuFighterPage Create(MainMenuUI menu, RectTransform page, FighterStage stage, bool duel) {
        MenuFighterPage p = page.gameObject.AddComponent<MenuFighterPage>();
        p.menu = menu;
        p.stage = stage;
        p.duel = duel;
        p.Build(page);
        return p;
    }

    // ------------------------------------------------------------------ opening, going back
    public void Open() {
        gameObject.SetActive(true);
        StopAllCoroutines();
        stage.Show(!duel);
        step = Step.First;
        arenaIn = 0f;
        foreach (Corner c in corners) {
            if (c == null) continue;
            c.cursor = -1;
            c.locked = false;
            c.slide = 0f;
        }
        asking = false;
        Say(0);
        Point(0, duel ? options.p1Class : menu.SelectedClass);
        Animate(0f);
        StartCoroutine(WarmIcons());
    }

    public void Close() {
        StopAllCoroutines();
        stage.Hide();
    }

    // One step back inside the page; false when there is none left and the menu should leave it.
    public bool StepBack() {
        if (duel && !fight.Interactable) return true;       // the fight is on
        if (asking) { asking = false; return true; }
        if (step == Step.First) return false;
        StopAllCoroutines();
        if (step == Step.Arena) {
            step = Step.Second;
            corners[1].locked = false;
            Say(1);
        } else {
            step = Step.First;
            corners[0].locked = corners[1].locked = false;
            corners[1].cursor = -1;
            stage.Set(1, null);
            stage.Part(false);
            Say(0);
        }
        return true;
    }

    // The planet of the chosen arena waits behind the stage: the camera dives into it when the fight starts.
    public void Preview() {
        if (Realm.Current != null) Realm.Current.Island(options.theme, options.night);
    }

    // ------------------------------------------------------------------ choosing
    int Side => step == Step.First ? 0 : 1;

    void Point(int side, HeroClass hero) {
        bool him = hero == HeroClass.LoversHim;
        Point(side, him ? (int)HeroClass.Lovers : (int)hero, him);
    }

    void Point(int side, int tile, bool him = false) {
        if (step == Step.Arena || corners[side].locked || corners[side].cursor == tile && corners[side].him == him) return;      // chosen is chosen, wherever the mouse goes
        Corner c = corners[side];
        c.cursor = tile;
        c.him = him;
        c.slide = 0f;
        HeroClass hero = c.Hero;
        ClassDef def = ClassDefs.Get(hero);
        stage.Set(side, hero);
        SFX.Play(SoundId.KnifeThrow, null, 0.35f, 0.7f);
        c.name.text = def.name.ToUpperInvariant();
        UIKit.Gradient(c.name, Color.white, UIKit.Lighten(def.color, 0.25f));
        c.tagline.text = def.tagline;
        for (int i = 0; i < 4; i++) c.icons[i].sprite = IconRenderer.Weapon(WeaponDefs.ForClass(hero, i).id);
        if (info == null) return;
        info.text = def.description;
        for (int i = 0; i < 4; i++) {
            WeaponDef w = WeaponDefs.ForClass(hero, i);
            listIcons[i].sprite = c.icons[i].sprite;
            listTitles[i].text = w.title + (w.cooldown > 0 ? "   <size=70%><color=#9AA3BA>CD " + w.cooldown + "</color></size>" : "");
            listTitles[i].color = UIKit.Lighten(def.color, 0.4f);
            listTexts[i].text = w.description;
        }
    }

    void Choose(int tile) {
        if (step == Step.Arena || Time.unscaledTime < lockedAt + 0.35f) return;     // a double click is one choice
        int side = Side;
        if (corners[side].locked) return;
        Corner c = corners[side];
        if (tile == (int)HeroClass.Lovers && !asking) {                             // two in one tile: which of them?
            if (c.cursor != tile) Point(side, tile);
            asking = true;
            lockedAt = Time.unscaledTime;
            SFX.Play(SoundId.UIClick, null, 0.7f);
            return;
        }
        if (c.cursor != tile) Point(side, tile);
        asking = false;
        HeroClass hero = c.Hero;
        c.locked = true;
        c.pop = 1f;
        lockedAt = Time.unscaledTime;
        stage.Choose(side);
        Color color = ClassDefs.Get(hero).color;
        VFX.ScreenFlash(UIKit.Alpha(UIKit.Lighten(color, 0.6f), 0.2f), 0.22f);
        SFX.Play(SoundId.HammerHit, null, 0.6f, 0.75f);
        SFX.Play(SoundId.ExplosionSmall, null, 0.35f, 0.6f);
        if (!duel) {
            menu.SelectedClass = hero;
            StartCoroutine(After(1.5f, () => menu.Open("levels")));
        } else if (side == 0) {
            options.p1Class = hero;
            step = Step.Second;
            stage.Part(true);
            SFX.Play(SoundId.LightningCrack, null, 0.45f, 0.8f);
            Say(1);
            StartCoroutine(After(0.7f, () => { if (corners[1].cursor < 0) Point(1, options.p2Class); }));
        } else {
            options.p2Class = hero;
            StartCoroutine(After(0.9f, () => { step = Step.Arena; Say(2); Preview(); }));
        }
    }

    static IEnumerator After(float seconds, System.Action act) {
        yield return new WaitForSecondsRealtime(seconds);
        act();
    }

    // The line at the top of the screen: whose turn it is.
    void Say(int what) {
        turn.text = what == 2 ? "READY?" : duel ? "PLAYER " + (what + 1) : "CAMPAIGN";
        hint.text = what == 2 ? "PICK THE BATTLEGROUND" : "CHOOSE YOUR FIGHTER";
        turn.color = what == 2 || !duel ? UIKit.Gold : UIKit.Lighten(LevelDefs.TeamColors[what], 0.3f);
        turnPop = 1f;
    }

    void Fight() {
        fight.Interactable = false;
        stage.Choose(0);
        stage.Choose(1);
        turn.text = "FIGHT!";
        hint.text = "";
        turn.color = Color.white;
        UIKit.Gradient(turn, WeaponDefs.Hex("FFF0B8"), WeaponDefs.Hex("E5301E"));
        turn.fontStyle = FontStyles.Italic | FontStyles.Bold;
        turn.fontSize = 270f;
        turn.rectTransform.anchoredPosition = new Vector2(0f, -430f);
        turnPop = 2f;
        SFX.Play(SoundId.Thunder, null, 0.7f);
        SFX.Play(SoundId.HammerHit, null, 0.8f, 0.6f);
        VFX.ScreenFlash(new Color(1f, 1f, 1f, 0.6f), 0.4f);
        GameSession.Duel = new DuelOptions {
            p1Class = options.p1Class, p2Class = options.p2Class, p2Controller = options.p2Controller,
            botDifficulty = options.botDifficulty, theme = options.theme, night = options.night, wind = options.wind,
            p2Health200 = options.p2Health200, seed = Random.Range(1, 1000000),
        };
        StartCoroutine(After(1.1f, () => {
            VFX.ScreenFlash(new Color(1f, 1f, 1f, 0.8f), 0.5f);
            stage.Hide();
            GameSession.StartDuel();
        }));
    }

    // Weapon icons are rendered on first use: one per frame now, so pointing at a new fighter never stutters.
    IEnumerator WarmIcons() {
        for (int i = 0; i < Classes.Playable * 4; i++) {
            yield return null;
            IconRenderer.Weapon(WeaponDefs.ForClass((HeroClass)(i / 4), i % 4).id);
        }
        for (int i = 0; i < 4; i++) { yield return null; IconRenderer.Weapon(WeaponDefs.ForClass(HeroClass.LoversHim, i).id); }
    }

    // ------------------------------------------------------------------ motion
    void Update() { Animate(Time.unscaledDeltaTime); }

    void Animate(float dt) {
        float t = Time.unscaledTime;
        arenaIn = Mathf.MoveTowards(arenaIn, step == Step.Arena ? 1f : 0f, dt * 3.5f);
        float a = Mathf.SmoothStep(0f, 1f, arenaIn);
        strip.anchoredPosition = new Vector2(0f, -(StripH + 60f) * a);
        if (duel) {
            arena.anchoredPosition = new Vector2(0f, -(StripH + 60f) * (1f - a));
            arenaGroup.blocksRaycasts = step == Step.Arena;
            fight.gameObject.SetActive(arenaIn > 0.5f && fight.Interactable);
            fight.transform.localScale = Vector3.one * (UIKit.EaseOutBack(Mathf.Clamp01(arenaIn * 2f - 1f)) * (fight.Interactable ? 1f + 0.025f * Mathf.Sin(t * 5f) : 1f));
            bool facing = step != Step.First && fight.Interactable;
            versusGroup.alpha = Mathf.MoveTowards(versusGroup.alpha, facing ? 1f : 0f, dt * 5f);
            versus.localScale = Vector3.one * (Mathf.Lerp(2.4f, 1f, versusGroup.alpha) * (1f + 0.03f * Mathf.Sin(t * 3f)));
        }
        coupleGroup.alpha = Mathf.MoveTowards(coupleGroup.alpha, asking ? 1f : 0f, dt * 6f);
        coupleGroup.blocksRaycasts = asking;
        couple.localScale = Vector3.one * Mathf.Lerp(0.8f, 1f, UIKit.EaseOutBack(coupleGroup.alpha));
        for (int i = 0; i < 2; i++) coupleRims[i].color = asking && corners[Side].him == (i == 1) ? UIKit.Gold : new Color(1f, 1f, 1f, 0.12f);
        turnPop = Mathf.MoveTowards(turnPop, 0f, dt * 4f);
        turn.rectTransform.localScale = Vector3.one * (1f + 0.45f * turnPop * turnPop);

        for (int i = 0; i < tiles.Count; i++) {
            Tile tile = tiles[i];
            bool pointed = step != Step.Arena && corners[Side].cursor == i, held = corners[0].cursor == i && corners[0].locked || duel && corners[1].cursor == i && corners[1].locked;
            tile.lift = Mathf.Lerp(tile.lift, pointed ? 1f : held ? 0.45f : 0f, 1f - Mathf.Exp(-16f * dt));
            tile.root.localScale = Vector3.one * (1f + 0.1f * tile.lift);
            tile.root.anchoredPosition = new Vector2(tile.root.anchoredPosition.x, 12f + 12f * tile.lift);
            tile.face.color = Color.Lerp(new Color(0.55f, 0.57f, 0.65f), Color.white, tile.lift);
        }
        for (int side = 0; side < corners.Length; side++) {
            Corner c = corners[side];
            if (c == null) continue;
            bool on = c.cursor >= 0;
            c.slide = Mathf.MoveTowards(c.slide, on ? 1f : 0f, dt * 4.5f);
            c.pop = Mathf.MoveTowards(c.pop, 0f, dt * 2.6f);
            float e = 1f - Mathf.Pow(1f - c.slide, 3f), sign = side == 0 ? -1f : 1f;
            c.plate.anchoredPosition = new Vector2(sign * 260f * (1f - e), StripH + 8f);
            c.plateGroup.alpha = e;
            c.name.rectTransform.localScale = Vector3.one * (1f + 0.22f * c.pop * c.pop);
            c.ready.gameObject.SetActive(c.locked);
            c.ready.rectTransform.localScale = Vector3.one * (1f + 1.6f * c.pop * c.pop);
            if (c.nobody != null) c.nobody.color = UIKit.Alpha(c.team, on ? 0f : 0.16f + 0.05f * Mathf.Sin(t * 2f));
            c.frameGroup.alpha = on ? 1f : 0f;
            if (!on) continue;
            RectTransform target = tiles[c.cursor].root;
            float follow = c.frameGroup.alpha < 0.5f ? 1f : 1f - Mathf.Exp(-26f * dt);
            c.frame.anchoredPosition = Vector2.Lerp(c.frame.anchoredPosition, target.anchoredPosition, dt <= 0f ? 1f : follow);
            c.frame.localScale = target.localScale;
        }
    }

    // ------------------------------------------------------------------ building the page
    void Build(RectTransform page) {
        DuelOptions last = GameSession.Duel ?? new DuelOptions();
        options = new DuelOptions {
            p1Class = last.p1Class, p2Class = last.p2Class, p2Controller = last.p2Controller, botDifficulty = last.botDifficulty,
            theme = last.theme, night = last.night, wind = last.wind, p2Health200 = last.p2Health200,
        };
        if (duel) {
            versus = UIKit.Rect(page, "Versus").Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 70f), new Vector2(400f, 260f));
            versusGroup = versus.gameObject.AddComponent<CanvasGroup>();
            versusGroup.alpha = 0f;
            versusGroup.blocksRaycasts = false;
            UIKit.Img(versus, UIKit.Glow, new Color(1f, 0.45f, 0.1f, 0.4f), "Glow").rectTransform.Fill(-60f, -60f, -60f, -60f);
            TextMeshProUGUI vs = UIKit.Title(versus, "VS", 210f, Color.white);
            vs.fontStyle = FontStyles.Italic | FontStyles.Bold;
            vs.rectTransform.Fill();
            UIKit.Gradient(vs, WeaponDefs.Hex("FFF0B8"), WeaponDefs.Hex("F0571E"));
        }
        Plate(page, 0);
        if (duel) Plate(page, 1);
        else WeaponList(page);
        Strip(page);
        Couple(page);
        if (duel) Arena(page);

        UIKit.TopShade(page);
        turn = UIKit.Title(page, "", 76f, Color.white);
        turn.characterSpacing = 6f;
        turn.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(1200f, 92f));
        turn.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        turn.rectTransform.anchoredPosition = new Vector2(0f, -70f);
        hint = UIKit.Label(page, "", 28f, UIKit.TextColor);
        hint.characterSpacing = 14f;
        hint.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -118f), new Vector2(1200f, 40f));

        UIButton back = UIKit.Button(page, "Back", ButtonStyle.Secondary, () => { if (!StepBack()) menu.Open("title"); }, new Vector2(170f, 60f), 28f);
        back.clickSound = SoundId.UIBack;
        ((RectTransform)back.transform).Place(new Vector2(0f, 1f), new Vector2(30f, -28f), new Vector2(170f, 60f));
    }

    // The cast, side by side along the bottom edge.
    void Strip(RectTransform page) {
        strip = UIKit.Rect(page, "Cast");
        strip.anchorMin = Vector2.zero;
        strip.anchorMax = new Vector2(1f, 0f);
        strip.pivot = new Vector2(0.5f, 0f);
        strip.sizeDelta = new Vector2(0f, StripH);
        Ledge(strip);
        int n = Classes.Playable;
        float w = Mathf.Min(TileMaxW, (1860f - TileGap * (n - 1)) / n);
        for (int i = 0; i < n; i++) {
            ClassDef def = ClassDefs.Get((HeroClass)i);
            Tile tile = new Tile { root = UIKit.Rect(strip, "Tile " + def.name) };
            tile.root.Place(new Vector2(0.5f, 0f), new Vector2((i - (n - 1) * 0.5f) * (w + TileGap), 12f), new Vector2(w, TileH));
            Image back = UIKit.Img(tile.root, null, UIKit.Darken(def.color, 0.8f), "Back");
            back.rectTransform.Fill();
            back.raycastTarget = true;
            RectTransform window = UIKit.Rect(tile.root, "Window").Fill(3f, 3f, 3f, 3f);
            window.gameObject.AddComponent<RectMask2D>();
            tile.face = UIKit.Img(window, IconRenderer.Bust((HeroClass)i, (HeroClass)i == HeroClass.Lovers), Color.white, "Bust");
            tile.face.rectTransform.Place(new Vector2(0.5f, 1f), Vector2.zero, new Vector2(TileH, TileH));
            UIKit.Img(window, UIKit.VerticalGradient(new Color(0f, 0f, 0f, 0.92f), new Color(0f, 0f, 0f, 0f)), Color.white, "Shade").rectTransform
                 .Place(new Vector2(0.5f, 0f), Vector2.zero, new Vector2(w, 62f));
            TextMeshProUGUI name = UIKit.Label(tile.root, def.name.ToUpperInvariant(), 21f, UIKit.Lighten(def.color, 0.45f));
            name.AutoSize(13f, 21f);
            name.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 5f), new Vector2(w - 12f, 28f));
            UIButton b = tile.root.gameObject.AddComponent<UIButton>();
            b.hoverScale = b.pressScale = 1f;                          // the page moves the tiles itself
            b.clickSound = null;
            int index = i;
            b.onHover = () => { if (!asking) Point(Side, index); };
            b.onClick = () => { if (index != (int)HeroClass.Lovers) asking = false; Choose(index); };
            tiles.Add(tile);
        }
        for (int side = 1; side >= 0; side--) if (corners[side] != null) Cursor(corners[side], side, w);
    }

    // The Lovers are two: the woman or the man?
    void Couple(RectTransform page) {
        couple = UIKit.Rect(page, "Woman or man").Place(new Vector2(0.5f, 0.5f), new Vector2(duel ? 0f : -178f, 40f), new Vector2(460f, 330f));
        coupleGroup = couple.gameObject.AddComponent<CanvasGroup>();
        coupleGroup.alpha = 0f;
        UIKit.RoundedImg(couple, new Color(0.015f, 0.018f, 0.035f, 0.94f), 22f, "Back").rectTransform.Fill();
        UIKit.Label(couple, "WHO WILL YOU PLAY?", 30f, UIKit.Lighten(ClassDefs.Get(HeroClass.Lovers).color, 0.4f)).rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(440f, 40f));
        for (int i = 0; i < 2; i++) {
            HeroClass hero = i == 0 ? HeroClass.Lovers : HeroClass.LoversHim;
            RectTransform card = UIKit.Rect(couple, hero.ToString()).Place(new Vector2(0.5f, 0f), new Vector2(i == 0 ? -106f : 106f, 18f), new Vector2(196f, 250f));
            Image back = UIKit.RoundedImg(card, UIKit.Darken(ClassDefs.Get(hero).color, 0.8f), 16f, "Back");
            back.rectTransform.Fill();
            back.raycastTarget = true;
            UIKit.Img(card, IconRenderer.Bust(hero), Color.white, "Bust").rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(180f, 180f));
            UIKit.Label(card, i == 0 ? "WOMAN" : "MAN", 34f, Color.white).rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(190f, 48f));
            coupleRims[i] = UIKit.Img(card, UIKit.Outline, Color.white, "Border");
            coupleRims[i].pixelsPerUnitMultiplier = 2f;
            coupleRims[i].rectTransform.Fill();
            UIButton b = card.gameObject.AddComponent<UIButton>();
            b.hoverScale = 1.05f;
            b.clickSound = null;
            bool him = i == 1;
            b.onHover = () => { if (asking) Point(Side, (int)HeroClass.Lovers, him); };
            b.onClick = () => { if (!asking) return; Point(Side, (int)HeroClass.Lovers, him); Choose((int)HeroClass.Lovers); };
        }
    }

    // A player's cursor: a hard frame in the team's colour round the tile, with a tag on top.
    void Cursor(Corner c, int side, float w) {
        c.frame = UIKit.Rect(strip, "Cursor " + (side + 1));
        c.frame.Place(new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(w, TileH));
        c.frameGroup = c.frame.gameObject.AddComponent<CanvasGroup>();
        c.frameGroup.blocksRaycasts = false;
        Color color = UIKit.Lighten(c.team, 0.15f);
        const float T = 6f;
        float grow = side == 0 ? T : 0f;                               // both on one tile: player 1's frame goes round player 2's
        Bar(new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(-grow, -grow), new Vector2(grow, T - grow));
        Bar(new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(-grow, grow - T), new Vector2(grow, grow));
        Bar(new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(-grow, -grow), new Vector2(T - grow, grow));
        Bar(new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(grow - T, -grow), new Vector2(grow, grow));
        Image tag = UIKit.Img(c.frame, null, color, "Tag");
        tag.rectTransform.Place(new Vector2(side == 0 ? 0f : 1f, 1f), new Vector2(side == 0 ? -grow : 0f, side == 0 ? grow : 0f), new Vector2(54f, 28f));
        UIKit.Label(tag.transform, duel ? "P" + (side + 1) : "YOU", 22f, UIKit.TextOn(color)).rectTransform.Fill();

        void Bar(Vector2 min, Vector2 max, Vector2 low, Vector2 high) {
            RectTransform r = UIKit.Img(c.frame, null, color, "Bar").rectTransform;
            r.anchorMin = min;
            r.anchorMax = max;
            r.offsetMin = low;
            r.offsetMax = high;
        }
    }

    // Dark ground with a thin golden edge: what the cast and the arena panel stand on.
    static void Ledge(RectTransform on) {
        Image ground = UIKit.Img(on, UIKit.VerticalGradient(new Color(0.015f, 0.018f, 0.03f, 0.98f), new Color(0.04f, 0.045f, 0.07f, 0.9f)), Color.white, "Ground");
        ground.rectTransform.Fill(0f, -8f, 0f, 0f);
        ground.raycastTarget = true;
        Image edge = UIKit.Img(on, null, WeaponDefs.Hex("C98E3A"), "Edge");
        edge.rectTransform.anchorMin = new Vector2(0f, 1f);
        edge.rectTransform.anchorMax = Vector2.one;
        edge.rectTransform.offsetMin = new Vector2(0f, -3f);
        edge.rectTransform.offsetMax = Vector2.zero;
    }

    // Name, motto and weapons of one side, above the row.
    void Plate(RectTransform page, int side) {
        Corner c = new Corner { team = LevelDefs.TeamColors[side] };
        corners[side] = c;
        Vector2 outer = new Vector2(side, 0f);
        float sign = side == 0 ? 1f : -1f;
        TextAlignmentOptions align = side == 0 ? TextAlignmentOptions.Left : TextAlignmentOptions.Right;
        if (side == 1) {
            c.nobody = UIKit.Title(page, "?", 430f, c.team);
            c.nobody.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(533f, 110f), new Vector2(500f, 560f));
        }
        c.plate = UIKit.Rect(page, "Plate " + (side + 1)).Place(outer, new Vector2(0f, StripH), new Vector2(930f, PlateH));
        c.plateGroup = c.plate.gameObject.AddComponent<CanvasGroup>();
        Image shade = UIKit.Img(c.plate, UIKit.VerticalGradient(new Color(0f, 0f, 0f, 0.85f), new Color(0f, 0f, 0f, 0f)), Color.white, "Shade");
        RectTransform sr = shade.rectTransform;                        // the ramp, turned so that it fades towards the middle
        sr.anchorMin = sr.anchorMax = sr.pivot = new Vector2(0.5f, 0.5f);
        sr.sizeDelta = new Vector2(PlateH, 930f);
        sr.localEulerAngles = new Vector3(0f, 0f, side == 0 ? -90f : 90f);
        Image edge = UIKit.Img(c.plate, null, c.team, "Team");
        edge.rectTransform.Place(outer, Vector2.zero, new Vector2(10f, PlateH));

        Image tab = UIKit.Img(c.plate, null, UIKit.Darken(c.team, 0.25f), "Tab");
        tab.rectTransform.Place(new Vector2(side, 1f), new Vector2(sign * 10f, 32f), new Vector2(164f, 32f));
        c.who = UIKit.Label(tab.transform, "", 21f, Color.white);
        c.who.rectTransform.Fill();
        c.name = UIKit.Title(c.plate, "", 98f, Color.white, align);
        c.name.AutoSize(50f, 98f);
        c.name.rectTransform.Place(new Vector2(side, 1f), new Vector2(sign * 44f, -2f), new Vector2(540f, 104f));
        c.tagline = UIKit.Label(c.plate, "", 25f, UIKit.TextColor, align, false);
        c.tagline.fontStyle = FontStyles.Italic;
        c.tagline.rectTransform.Place(outer, new Vector2(sign * 46f, 12f), new Vector2(560f, 32f));

        c.icons = new Image[4];
        for (int i = 0; i < 4; i++) {
            Image icon = c.icons[i] = UIKit.Img(c.plate, null, Color.white, "Weapon " + i);
            icon.rectTransform.Place(new Vector2(1f - side, 0.5f), new Vector2(-sign * (16f + (3 - (side == 0 ? i : 3 - i)) * 76f), 0f), new Vector2(68f, 68f));
            icon.gameObject.SetActive(duel);
            icon.raycastTarget = true;
            int slot = i;
            TooltipTrigger.Add(icon, () => WeaponDefs.ForClass(c.Hero, slot).title,
                               () => UIKit.WeaponInfo(WeaponDefs.ForClass(c.Hero, slot)));
        }
        c.ready = UIKit.Title(c.plate, "READY", 52f, UIKit.Gold);
        c.ready.fontStyle = FontStyles.Italic | FontStyles.Bold;
        c.ready.rectTransform.Place(new Vector2(side, 1f), new Vector2(sign * 196f, 52f), new Vector2(200f, 60f));
        c.ready.rectTransform.localEulerAngles = new Vector3(0f, 0f, sign * 4f);
        NameSides();
    }

    void NameSides() {
        corners[0].who.text = duel ? "PLAYER 1" : "YOUR FIGHTER";
        if (corners[1] != null) corners[1].who.text = options.p2Controller == ControllerType.Bot ? "PLAYER 2 · BOT" : "PLAYER 2";
    }

    // Campaign: what the fighter is about and what his four weapons do.
    void WeaponList(RectTransform page) {
        RectTransform panel = UIKit.Rect(page, "Weapons").Place(new Vector2(1f, 0.5f), new Vector2(-60f, 66f), new Vector2(800f, 640f));
        Image shade = UIKit.Img(panel, UIKit.Rounded, new Color(0.01f, 0.012f, 0.022f, 0.72f), "Shade");
        shade.rectTransform.Fill();
        info = UIKit.Paragraph(panel, "", 25f, UIKit.TextColor);
        info.AutoSize(17f, 25f);
        info.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(740f, 104f));
        listIcons = new Image[4];
        listTitles = new TextMeshProUGUI[4];
        listTexts = new TextMeshProUGUI[4];
        for (int i = 0; i < 4; i++) {
            float y = -140f - i * 122f;
            listIcons[i] = UIKit.Img(panel, null, Color.white, "Weapon " + i);
            listIcons[i].rectTransform.Place(new Vector2(0f, 1f), new Vector2(30f, y), new Vector2(104f, 104f));
            listTitles[i] = UIKit.Label(panel, "", 30f, Color.white, TextAlignmentOptions.Left);
            listTitles[i].rectTransform.Place(new Vector2(0f, 1f), new Vector2(154f, y), new Vector2(616f, 36f));
            listTexts[i] = UIKit.Paragraph(panel, "", 21f, UIKit.TextDim);
            listTexts[i].AutoSize(15f, 21f);
            listTexts[i].rectTransform.Place(new Vector2(0f, 1f), new Vector2(154f, y - 37f), new Vector2(626f, 82f));
        }
    }

    // ------------------------------------------------------------------ the arena and the rules of the duel
    void Arena(RectTransform page) {
        arena = UIKit.Rect(page, "Arena");
        arena.anchorMin = Vector2.zero;
        arena.anchorMax = new Vector2(1f, 0f);
        arena.pivot = new Vector2(0.5f, 0f);
        arena.sizeDelta = new Vector2(0f, StripH);
        arenaGroup = arena.gameObject.AddComponent<CanvasGroup>();
        Ledge(arena);
        RectTransform table = UIKit.Rect(arena, "Table").Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1860f, StripH));

        RectTransform who = UIKit.Row(table, 12f, TextAnchor.MiddleLeft);
        who.Place(new Vector2(0f, 1f), new Vector2(0f, -22f), new Vector2(520f, 60f));
        UIKit.Label(who, "Player 2", 26f, UIKit.TextDim, TextAlignmentOptions.Left, false).Size(112f, 54f);
        UIChoice.Row(who, new[] { "Human", "Bot" }, (int)options.p2Controller, UIKit.Gold, new Vector2(140f, 54f), 26f,
                     i => { options.p2Controller = (ControllerType)i; skillRow.SetActive(i == (int)ControllerType.Bot); NameSides(); });
        RectTransform skill = UIKit.Row(table, 8f, TextAnchor.MiddleLeft);
        skill.Place(new Vector2(0f, 0f), new Vector2(0f, 24f), new Vector2(520f, 58f));
        UIChoice.Row(skill, LevelDefs.BotDifficultyNames, Mathf.Clamp(options.botDifficulty, 0, 3), UIKit.Gold, new Vector2(116f, 50f), 23f,
                     i => options.botDifficulty = i);
        skillRow = skill.gameObject;
        skillRow.SetActive(options.p2Controller == ControllerType.Bot);

        RectTransform themes = UIKit.Row(table, 12f);
        themes.Place(new Vector2(0.5f, 0.5f), new Vector2(50f, 0f), new Vector2(910f, 132f));
        UIChoice choice = new UIChoice(Color.white);
        int count = System.Enum.GetValues(typeof(ArenaTheme)).Length;
        Image[] borders = new Image[count];
        for (int i = 0; i < count; i++) choice.Add(ThemeTile(themes, (ArenaTheme)i, out borders[i]));
        choice.styler = (i, on) => borders[i].color = on ? UIKit.Lighten(UIKit.ThemeColor((ArenaTheme)i), 0.3f) : new Color(1f, 1f, 1f, 0.06f);
        choice.Select((int)options.theme, false);
        choice.onChange = i => { options.theme = (ArenaTheme)i; Preview(); };

        Rule(table, "Night", -260f, options.night, v => { options.night = v; Preview(); });
        Rule(table, "Wind", -134f, options.wind, v => options.wind = v);
        Rule(table, "200 HP", -8f, options.p2Health200, v => options.p2Health200 = v);

        fight = UIKit.Button(page, "FIGHT!", ButtonStyle.Danger, Fight, new Vector2(360f, 108f), 60f);
        ((RectTransform)fight.transform).Place(new Vector2(0.5f, 0f), new Vector2(0f, StripH + 120f), new Vector2(360f, 108f));
        fight.clickSound = null;
    }

    static UIButton ThemeTile(Transform parent, ArenaTheme theme, out Image border) {
        RectTransform tile = UIKit.Rect(parent, theme.ToString());
        tile.Size(172f, 128f);
        Image back = UIKit.RoundedImg(tile, UIKit.SlotColor, 16f, "Back");
        back.rectTransform.Fill();
        back.raycastTarget = true;
        Color c = UIKit.ThemeColor(theme);
        Image swatch = UIKit.RoundedImg(tile, c, 12f, "Swatch");
        swatch.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(150f, 66f));
        Image sheen = UIKit.RoundedImg(swatch.transform, new Color(1f, 1f, 1f, 0.22f), 8f, "Sheen");
        sheen.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        sheen.rectTransform.anchorMax = Vector2.one;
        sheen.rectTransform.offsetMin = new Vector2(4f, 0f);
        sheen.rectTransform.offsetMax = new Vector2(-4f, -4f);
        UIKit.Label(tile, theme.ToString(), 24f, UIKit.TextColor).rectTransform
             .Place(new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(170f, 36f));
        border = UIKit.Img(tile, UIKit.Outline, Color.white, "Border");
        border.pixelsPerUnitMultiplier = 2f;
        border.rectTransform.Fill();
        UIButton b = tile.gameObject.AddComponent<UIButton>();
        b.hoverScale = 1.05f;
        return b;
    }

    static void Rule(RectTransform table, string label, float x, bool value, System.Action<bool> onChange) {
        RectTransform col = UIKit.Column(table, 10f, TextAnchor.MiddleCenter);
        col.Place(new Vector2(1f, 0.5f), new Vector2(x, 0f), new Vector2(118f, 120f));
        UIKit.Label(col, label, 26f, UIKit.TextColor).Size(118f, 36f);
        UISwitch.Create(col, value, UIKit.Good, onChange);
    }
}
