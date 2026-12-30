using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The concert's screen: black bars, the quotation, names; during the run the runner's health, how far the song is, the
// Musician's four powers as buttons (click them, or 1-4) and a reminder of the keys.
public class CathedralHud : MonoBehaviour {
    class Slot { public RectTransform root, shade; public Image frame, glow; public CanvasGroup group; public float pulse; }

    CathedralRun run;
    CathedralPowers powers;
    RectTransform top, low, hpFill, dashFill, note;
    Image black, hpGhost;
    CanvasGroup play, quote, keys, title;
    TextMeshProUGUI quoteText, hpText, titleText, titleSub, skip;
    Image titleShade;
    readonly Slot[] slots = new Slot[4];
    float bars, barsWanted, quoteAt = -1f, playWanted, titleAt = -99f, blackNow, blackWanted, blackSpeed = 2f, ghost = 1f, keysUntil;
    string line = "";
    static TMP_FontAsset serif;

    public static CathedralHud Open() {
        Canvas c = UIKit.CreateCanvas(null, "[Cathedral screen]", 860);
        CathedralHud h = c.gameObject.AddComponent<CathedralHud>();
        h.Build(c.transform);
        return h;
    }

    // An old book face if the machine has one, the game's own otherwise.
    static TMP_FontAsset Serif {
        get {
            if (serif != null) return serif;
            foreach (string f in new[] { "Palatino Linotype", "Garamond", "Georgia", "Times New Roman" }) {
                try { serif = TMP_FontAsset.CreateFontAsset(f, "Regular"); } catch (System.Exception) { serif = null; }
                if (serif != null) return serif;
            }
            return serif = TMP_Settings.defaultFontAsset;
        }
    }

    public static TextMeshProUGUI Text(Transform parent, string name, float size, Color color) {
        TextMeshProUGUI t = UIKit.Rect(parent, name).gameObject.AddComponent<TextMeshProUGUI>();
        if (Serif != null) t.font = Serif;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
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

    void Build(Transform root) {
        play = UIKit.Rect(root, "Play").Fill().gameObject.AddComponent<CanvasGroup>();
        play.alpha = 0f;
        play.blocksRaycasts = false;
        black = UIKit.Img(root, null, new Color(0f, 0f, 0f, 0f), "Black");
        black.rectTransform.Fill(-20f, -20f, -20f, -20f);
        black.raycastTarget = false;
        top = Bar(root, 1f);
        low = Bar(root, 0f);

        quote = UIKit.Rect(root, "Quote").Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -250f), new Vector2(1800f, 300f)).gameObject.AddComponent<CanvasGroup>();
        quote.alpha = 0f;
        quoteText = Text(quote.transform, "Words", 66f, new Color(0.95f, 0.93f, 0.9f));
        quoteText.rectTransform.Fill();
        quoteText.fontStyle = FontStyles.Italic;
        quoteText.characterSpacing = 4f;

        title = UIKit.Rect(root, "Title").Place(new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(1600f, 170f)).gameObject.AddComponent<CanvasGroup>();
        title.alpha = 0f;
        titleShade = UIKit.Img(title.transform, UIKit.Shadow, new Color(0f, 0f, 0.04f, 0.75f), "Shade");
        titleShade.type = Image.Type.Simple;           // stretched, so that its edges are wide and soft
        titleShade.rectTransform.Fill(0f, -110f, 0f, -110f);
        titleText = Text(title.transform, "Name", 84f, new Color(1f, 0.97f, 0.92f));
        titleText.rectTransform.Place(new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1600f, 104f));
        titleText.characterSpacing = 14f;
        titleSub = Text(title.transform, "Work", 34f, new Color(0.85f, 0.8f, 0.72f));
        titleSub.fontStyle = FontStyles.Italic;
        titleSub.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(1600f, 44f));

        skip = Text(root, "Skip", 24f, new Color(1f, 1f, 1f, 0.4f));
        skip.rectTransform.Place(new Vector2(1f, 0f), new Vector2(-40f, 42f), new Vector2(340f, 34f));
        skip.alignment = TextAlignmentOptions.Right;
        skip.text = "Space to skip";
        skip.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------ the scenes
    public void Bars(bool on) { barsWanted = on ? 1f : 0f; }
    public void Black(float to, float perSecond = 2f) { blackWanted = to; blackSpeed = perSecond; if (perSecond > 50f) blackNow = to; }
    public void Skippable(bool on) { skip.gameObject.SetActive(on); }
    public void Quote(string text) { line = text; quoteAt = text == null ? -1f : Time.unscaledTime; }
    // shade: something dark behind the words, for a scene with a bright sky
    public void Title(string name, string work, bool shade = false) { titleText.text = name; titleSub.text = work; titleShade.enabled = shade; titleAt = Time.unscaledTime; }

    // ------------------------------------------------------------------ the run
    public void Play(CathedralRun run, CathedralPowers powers) {
        this.run = run;
        this.powers = powers;
        playWanted = 1f;
        play.blocksRaycasts = run.master.IsHuman;
        Transform p = play.transform;

        // the runner: portrait, name, health, dash
        RectTransform card = UIKit.Panel(p, UIKit.PanelColor, 22f).Place(new Vector2(0f, 1f), new Vector2(26f, -24f), new Vector2(460f, 104f));
        HudPortrait.Create(card, run.victim.HeroClass, run.victim.TeamColor).Place(new Vector2(0f, 0.5f), new Vector2(52f - HudPortrait.Size * 0.5f, 0f), new Vector2(HudPortrait.Size, HudPortrait.Size));
        UIKit.Label(card, run.victim.DisplayName, 28f, UIKit.TextColor, TextAlignmentOptions.Left).rectTransform.Place(new Vector2(0f, 1f), new Vector2(112f, -10f), new Vector2(230f, 36f));
        hpText = UIKit.Label(card, "", 28f, UIKit.TextColor, TextAlignmentOptions.Right);
        hpText.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-18f, -10f), new Vector2(100f, 36f));
        RectTransform trough = UIKit.RoundedImg(card, new Color(0f, 0f, 0f, 0.55f), 8f, "Trough").rectTransform.Place(new Vector2(0f, 0f), new Vector2(112f, 30f), new Vector2(330f, 20f));
        hpGhost = UIKit.RoundedImg(trough, new Color(1f, 0.85f, 0.6f), 8f, "Lost");
        hpGhost.rectTransform.Place(new Vector2(0f, 0.5f), Vector2.zero, new Vector2(330f, 20f));
        hpFill = UIKit.RoundedImg(trough, new Color(0.86f, 0.12f, 0.16f), 8f, "Health").rectTransform.Place(new Vector2(0f, 0.5f), Vector2.zero, new Vector2(330f, 20f));
        RectTransform dash = UIKit.RoundedImg(card, new Color(0f, 0f, 0f, 0.5f), 4f, "Dash").rectTransform.Place(new Vector2(0f, 0f), new Vector2(112f, 15f), new Vector2(330f, 8f));
        dashFill = UIKit.RoundedImg(dash, new Color(0.6f, 0.82f, 1f), 4f, "Ready").rectTransform.Place(new Vector2(0f, 0.5f), Vector2.zero, new Vector2(330f, 8f));

        // the song: five lines, a note travelling along them
        RectTransform staff = UIKit.Rect(p, "Song").Place(new Vector2(1f, 1f), new Vector2(-34f, -34f), new Vector2(430f, 60f));
        for (int i = 0; i < 5; i++) { Image l = UIKit.Img(staff, null, new Color(1f, 0.97f, 0.9f, 0.5f), "Line"); l.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, (i - 2) * 10f), new Vector2(430f, 1.6f)); }
        TextMeshProUGUI clef = Text(staff, "End", 40f, new Color(1f, 0.97f, 0.9f, 0.85f));
        clef.text = "||";
        clef.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(8f, 0f), new Vector2(30f, 54f));
        note = UIKit.Img(staff, UIKit.Circle, new Color(1f, 0.82f, 0.45f), "Note").rectTransform.Place(new Vector2(0f, 0.5f), Vector2.zero, new Vector2(17f, 14f));
        UIKit.Img(note, null, new Color(1f, 0.82f, 0.45f), "Stem").rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(0f, 18f), new Vector2(2.6f, 36f));

        if (run.master.IsHuman) Powers(p);
        if (run.victim.IsHuman) Keys(p);
    }

    void Powers(Transform p) {
        const float S = 118f, Gap = 18f;
        RectTransform bar = UIKit.Rect(p, "Powers").Place(new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(S * 4f + Gap * 3f, S + 34f));
        for (int i = 0; i < 4; i++) {
            int n = i;
            Slot s = slots[i] = new Slot();
            s.root = UIKit.Rect(bar, CathedralPowers.Names[i]).Place(new Vector2(0f, 1f), new Vector2(i * (S + Gap), 0f), new Vector2(S, S));
            s.group = s.root.gameObject.AddComponent<CanvasGroup>();
            s.glow = UIKit.Img(s.root, UIKit.Shadow, new Color(1f, 0.7f, 0.3f, 0f), "Glow");
            s.glow.rectTransform.Fill(-22f, -22f, -22f, -22f);
            Image back = UIKit.RoundedImg(s.root, UIKit.SlotColor, 20f, "Back");
            back.rectTransform.Fill();
            back.raycastTarget = true;
            Sprite icon = Icon(i);
            if (icon != null) UIKit.Img(s.root, icon, Color.white, "Icon").rectTransform.Fill(6f, 6f, 6f, 6f);
            s.shade = UIKit.Wait(s.root, S - 8f);
            s.frame = UIKit.Img(s.root, UIKit.Outline, new Color(1f, 0.9f, 0.7f, 0.8f), "Frame");
            s.frame.pixelsPerUnitMultiplier = back.pixelsPerUnitMultiplier;
            s.frame.rectTransform.Fill();
            UIKit.KeyCap(s.root, (i + 1).ToString()).Place(new Vector2(0f, 1f), new Vector2(-8f, 10f), new Vector2(34f, 34f));
            TextMeshProUGUI name = UIKit.Label(bar, CathedralPowers.Names[i], 24f, UIKit.TextColor);
            name.rectTransform.Place(new Vector2(0f, 0f), new Vector2(i * (S + Gap), 0f), new Vector2(S, 30f));
            UIButton b = s.root.gameObject.AddComponent<UIButton>();
            b.hoverScale = 1.08f;
            b.onClick = () => powers.Use(n);
        }
    }

    static Sprite Icon(int i) {
        return IconRenderer.Custom("power " + i, holder => {
            if (i == 0) { Blade.Model(EmpressKit.Pivot("Axe", holder, Vector3.zero, new Vector3(0f, 0f, 28f)), 0, MusicianKit.Ink); return; }
            Color c = i == 1 ? new Color(0.55f, 0.72f, 1f) : i == 2 ? new Color(0.95f, 0.42f, 0.36f) : new Color(1f, 0.84f, 0.5f);
            new Figures.Guest((CathedralPowers.Power)i, holder, Mats.Lit(c, 0.35f));
        }, i == 0 ? Color.white : i == 1 ? new Color(0.35f, 0.55f, 1f) : i == 2 ? new Color(1f, 0.25f, 0.15f) : new Color(1f, 0.7f, 0.25f), i > 0);
    }

    void Keys(Transform p) {
        RectTransform k = UIKit.Panel(p, UIKit.PanelColor, 18f).Place(new Vector2(0f, 0f), new Vector2(26f, 26f), new Vector2(390f, 150f));
        keys = k.gameObject.AddComponent<CanvasGroup>();
        keysUntil = CathedralSong.Drop + 9f;
        string[,] rows = { { "SPACE / W", "jump" }, { "A   D", "move" }, { "S", "drop down" }, { "SHIFT", "dash" } };
        for (int i = 0; i < 4; i++) {
            UIKit.Label(k, rows[i, 0], 24f, UIKit.Gold, TextAlignmentOptions.Right).rectTransform.Place(new Vector2(0f, 1f), new Vector2(14f, -12f - i * 32f), new Vector2(150f, 30f));
            UIKit.Label(k, rows[i, 1], 24f, UIKit.TextColor, TextAlignmentOptions.Left, false).rectTransform.Place(new Vector2(0f, 1f), new Vector2(182f, -12f - i * 32f), new Vector2(190f, 30f));
        }
    }

    public void Flash(int i) { if (slots[i] != null) slots[i].pulse = 1f; }
    public void EndPlay() { playWanted = 0f; play.blocksRaycasts = false; }

    void Update() {
        float dt = Time.unscaledDeltaTime, now = Time.unscaledTime;
        bars = Mathf.MoveTowards(bars, barsWanted, dt * 1.6f);
        top.sizeDelta = low.sizeDelta = new Vector2(40f, 112f * Mathf.SmoothStep(0f, 1f, bars));
        blackNow = Mathf.MoveTowards(blackNow, blackWanted, dt * blackSpeed);
        black.color = new Color(0f, 0f, 0f, blackNow);

        if (quoteAt >= 0f) {                                        // written out letter by letter
            int n = Mathf.Clamp(Mathf.FloorToInt((now - quoteAt) * 15f), 0, line.Length);
            quoteText.text = line.Substring(0, n) + "<alpha=#00>" + line.Substring(n);
            quote.alpha = Mathf.MoveTowards(quote.alpha, 1f, dt * 4f);
        } else quote.alpha = Mathf.MoveTowards(quote.alpha, 0f, dt * 1.4f);

        float age = now - titleAt;
        title.alpha = Mathf.Clamp01(age * 7f) * Mathf.Clamp01((2.3f - age) * 2f);
        titleText.characterSpacing = 14f + age * 5f;
        title.transform.localScale = Vector3.one * (1f + 0.25f * Mathf.Exp(-Mathf.Max(0f, age) * 14f));

        play.alpha = Mathf.MoveTowards(play.alpha, playWanted, dt * 3f);
        if (run == null || play.alpha <= 0f) return;
        Commander c = run.victim.commander;
        float hp = c != null && c.maxHP > 0f ? Mathf.Clamp01((c.dead ? 0f : c.hp) / c.maxHP) : 0f;
        ghost = Mathf.MoveTowards(Mathf.Max(ghost, hp), hp, dt * 0.35f);
        hpFill.sizeDelta = new Vector2(330f * hp, 20f);
        hpGhost.rectTransform.sizeDelta = new Vector2(330f * ghost, 20f);
        hpText.text = Mathf.CeilToInt(c != null && !c.dead ? c.hp : 0f).ToString();
        dashFill.sizeDelta = new Vector2(330f * (1f - Mathf.Clamp01(run.runner.s.dashWait / CathedralRunner.DashWait)), 8f);
        float far = Mathf.InverseLerp(CathedralSong.Drop, CathedralSong.End, run.song.T);
        note.anchoredPosition = new Vector2(far * 404f, 10f * Mathf.Sin(run.song.T * 5f) + 6f * run.song.Kick);
        if (keys != null) keys.alpha = Mathf.MoveTowards(keys.alpha, run.song.T < keysUntil ? 1f : 0f, dt * 2f);
        for (int i = 0; i < 4; i++) {
            Slot s = slots[i];
            if (s == null) continue;
            bool ready = powers.Ready(i);
            s.shade.sizeDelta = new Vector2(110f, 110f * powers.Waiting(i));
            s.group.alpha = Mathf.MoveTowards(s.group.alpha, powers.Allowed ? 1f : 0.4f, dt * 4f);
            s.pulse = Mathf.MoveTowards(s.pulse, 0f, dt * 2.5f);
            s.glow.color = new Color(1f, 0.72f, 0.32f, ready ? 0.3f + 0.2f * Mathf.Sin(now * 5f) + s.pulse * 0.5f : s.pulse * 0.8f);
            s.frame.color = new Color(1f, 0.9f, 0.7f, ready ? 0.95f : 0.3f);
        }
    }
}
