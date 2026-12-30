using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Top-bar card for one fortress, drawn in the style of its character (HudTheme, HudPortrait): portrait, name in the team colour, commander HP and fortress
// integrity (with the defeat threshold marked). Glows while this fortress is shooting; greys out with a
// skull once it is defeated (and comes back if Dalí's clocks rewind the defeat). Under the card, status
// chips show the lasting effects on this fortress (TurnEffect.StatusOn) and "Slowed" while its throws are
// weakened; an effect with a meter (the Candidate's votes) gets a big bar of its own above them. Reads the
// fortress every frame, so it never misses a change.
public class HudFortressCard : MonoBehaviour {
    public const float Height = 108f;
    const float ChipHeight = 28f, ChipGap = 8f, ChipTop = 14f;
    static readonly Color SlowColor = WeaponDefs.Hex("8E9BFF");

    Fortress fortress;
    UIBar hpBar, wallBar;
    TextMeshProUGUI nameText, hpText, wallText;
    Image glow;
    CanvasGroup group;
    GameObject skull;
    RectTransform root, body, chipRow, portraitHolder;
    HeroClass shownClass;
    float cardWidth, defeatIntegrity;
    readonly List<Chip> chips = new List<Chip>();
    Meter meter;
    bool meterShown;
    int shownHP = -1, shownWall = -1;
    bool defeatedShown;
    float lift;

    public static HudFortressCard Create(Transform parent, Fortress f, float width, float defeatIntegrity) {
        RectTransform root = UIKit.Rect(parent, "Card " + f.DisplayName);
        root.Size(width, Height);
        HudFortressCard card = root.gameObject.AddComponent<HudFortressCard>();
        card.fortress = f;
        card.group = root.gameObject.AddComponent<CanvasGroup>();
        card.group.blocksRaycasts = false;
        card.Build(root, width, defeatIntegrity);
        return card;
    }

    void Build(RectTransform root, float width, float defeatIntegrity) {
        this.root = root;
        cardWidth = width;
        this.defeatIntegrity = defeatIntegrity;
        shownClass = fortress.HeroClass;
        Color team = fortress.TeamColor;
        HudTheme.Look look = HudTheme.Of(shownClass);
        body = UIKit.Rect(root, "Body").Fill();
        glow = UIKit.Img(body, UIKit.Shadow, UIKit.Alpha(team, 0f), "Glow");
        glow.rectTransform.Fill(-34f, -34f, -34f, -34f);
        RectTransform panel = UIKit.Rect(body, "Panel").Fill();
        HudTheme.Plate(panel, shownClass + "_Plate");
        float x = 114f, barW = width - x - 26f - 62f;
        hpBar = Row(panel, x, -50f, barW, look.health, look.corner, out hpText);
        wallBar = Row(panel, x, -78f, barW, look.walls, look.corner, out wallText);
        if (defeatIntegrity > 0f) {   // only when fortress ruin itself can lose the battle
            RectTransform marker = wallBar.AddMarker(defeatIntegrity, WeaponDefs.Hex("FF3B3B"));
            marker.sizeDelta = new Vector2(3f, 10f);
        }
        hpBar.SetValue(1f, true);
        wallBar.SetValue(1f, true);
        HudTheme.Plate(panel, shownClass + "_Glass");
        wallText.fontSize = 17f;             // "100%" has to fit beside the bar's end
        hpText.transform.SetAsLastSibling();
        wallText.transform.SetAsLastSibling();

        portraitHolder = UIKit.Rect(panel, "Portrait").Place(new Vector2(0f, 0.5f), new Vector2(52f - HudPortrait.Size * 0.5f, 0f), new Vector2(HudPortrait.Size, HudPortrait.Size));
        HudPortrait.Create(portraitHolder, shownClass, team).Fill();
        RectTransform skullBack = UIKit.Img(panel, UIKit.Circle, new Color(0.05f, 0.05f, 0.08f, 0.75f), "Defeated").rectTransform
                                       .Place(new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(80f, 80f));
        UIKit.Img(skullBack, UIKit.Icon(UIIcon.Skull), WeaponDefs.Hex("F1E9DA"), "Skull").rectTransform.Fill(16f, 16f, 16f, 16f);
        skull = skullBack.gameObject;
        skull.SetActive(false);

        nameText = UIKit.Label(panel, fortress.DisplayName, 24f, UIKit.Lighten(team, 0.72f), TextAlignmentOptions.Left);
        nameText.enableAutoSizing = true;   // keeps the "A/B/C" suffix of enemy names readable on narrow cards
        nameText.fontSizeMin = 12f;
        nameText.fontSizeMax = 24f;
        nameText.overflowMode = TextOverflowModes.Ellipsis;
        nameText.rectTransform.Place(new Vector2(0f, 1f), new Vector2(x, -10f), new Vector2(width - x - 38f, 30f));        // clear of the ornament in the corner

        // Status chips hang under the card (outside the scaled body, so the turn glow does not move them).
        chipRow = UIKit.Rect(root, "Chips");
        chipRow.Place(Vector2.zero, new Vector2(4f, -ChipTop - ChipHeight), new Vector2(width - 8f, ChipHeight));
    }

    // The Empress has risen: another character, another card.
    void Rebuild() {
        for (int i = root.childCount - 1; i >= 0; i--) Destroy(root.GetChild(i).gameObject);
        chips.Clear();
        meter = null;
        meterShown = defeatedShown = false;
        shownHP = shownWall = -1;
        group.alpha = 1f;
        Build(root, cardWidth, defeatIntegrity);
    }

    static UIBar Row(RectTransform panel, float x, float y, float barW, Color high, float corner, out TextMeshProUGUI value) {
        UIBar bar = UIBar.Create(panel, high, UIKit.Danger, 14f, corner);
        ((RectTransform)bar.transform).Place(new Vector2(0f, 1f), new Vector2(x + 26f, y), new Vector2(barW, 14f));
        value = UIKit.Label(panel, "", 20f, UIKit.TextColor, TextAlignmentOptions.Right);
        value.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-12f, y + 6f), new Vector2(58f, 26f));
        return bar;
    }

    void Update() {
        if (fortress == null) return;
        if (fortress.HeroClass != shownClass) Rebuild();
        Commander c = fortress.commander;
        float hp = c != null ? Mathf.Max(0f, c.hp) : 0f;
        float maxHP = c != null && c.maxHP > 0f ? c.maxHP : 1f;
        hpBar.SetValue(hp / maxHP);
        int hpInt = Mathf.CeilToInt(hp);
        if (hpInt != shownHP) { shownHP = hpInt; hpText.text = hpInt.ToString(); }

        float wall = fortress.Integrity;
        wallBar.SetValue(wall);
        int wallInt = Mathf.RoundToInt(wall * 100f);
        if (wallInt != shownWall) { shownWall = wallInt; wallText.text = wallInt + "%"; }

        BattleManager bm = BattleManager.I;
        bool current = bm != null && bm.Current == fortress && !fortress.defeated;
        float pulse = 0.55f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f);
        glow.color = UIKit.Alpha(glow.color, Mathf.Lerp(glow.color.a, current ? pulse : 0f, UIKit.Approach(10f)));
        lift = Mathf.Lerp(lift, current ? 1f : 0f, UIKit.Approach(10f));
        body.localScale = Vector3.one * (1f + 0.05f * lift);

        if (fortress.defeated) MarkDefeated();
        else if (defeatedShown && fortress.CommanderAlive) ShowDefeated(false);   // a time rewind undid the defeat
        UpdateChips();
    }

    // Greys the card out with a skull (called by the HUD on FortressDefeated; also caught by polling).
    public void MarkDefeated() { ShowDefeated(true); }

    void ShowDefeated(bool on) {
        if (defeatedShown == on) return;
        defeatedShown = on;
        skull.SetActive(on);
        group.alpha = on ? 0.55f : 1f;
        nameText.fontStyle = on ? FontStyles.Strikethrough : FontStyles.Normal;
        HudTheme.Look look = HudTheme.Of(shownClass);
        hpBar.SetColors(on ? UIKit.Disabled : look.health, on ? UIKit.Disabled : UIKit.Danger);
        wallBar.SetColors(on ? UIKit.Disabled : look.walls, on ? UIKit.Disabled : UIKit.Danger);
    }

    // One chip per lasting effect shown on this fortress, plus "Slowed"; the first effect with a meter goes to the big bar
    // instead, and the chips move down under it. Chips are pooled and texts are only reassigned when they change, so the
    // per-frame poll does not allocate.
    void UpdateChips() {
        int used = 0;
        bool metered = false;
        if (!fortress.defeated) {
            List<TurnEffect> effects = TurnEffect.All;
            for (int i = 0; i < effects.Count; i++) {
                TurnEffect e = effects[i];
                if (e == null || e.StatusOn != fortress) continue;
                string text = e.StatusText;
                if (string.IsNullOrEmpty(text)) continue;
                float m = e.StatusMeter;
                if (m >= 0f && !metered) {
                    metered = true;
                    meter ??= Meter.Create(root, cardWidth, shownClass);
                    meter.Show(text, e.StatusColor, m);
                } else GetChip(used++).Show(text, e.StatusColor);
            }
            if (fortress.launchSpeedScale < 0.999f) GetChip(used++).Show("Slowed", SlowColor);
        }
        for (int i = used; i < chips.Count; i++) chips[i].Hide();
        float x = 0f, y = 0f;
        for (int i = 0; i < used; i++) {                 // side by side; what does not fit under the card goes on the next line
            float w = chips[i].Width;
            if (x > 0f && x + w > cardWidth - 8f) { x = 0f; y -= ChipHeight + 4f; }
            chips[i].Place(x, y, w);
            x += w + ChipGap;
        }
        if (meter != null) {
            if (!metered) meter.Hide();
            meter.Tick();
        }
        if (metered != meterShown) {
            meterShown = metered;
            chipRow.anchoredPosition = new Vector2(4f, -ChipTop - ChipHeight - (metered ? Meter.Height + 10f : 0f));
        }
    }

    Chip GetChip(int index) {
        while (chips.Count <= index) chips.Add(Chip.Create(chipRow, shownClass));
        return chips[index];
    }

    // A small label in the style of the character, his emblem at its left end; the text in the effect's colour. Sized by its text.
    class Chip {
        const float Left = 33f, Right = 13f;
        GameObject root;
        TextMeshProUGUI label;
        string text;
        Color color = Color.clear;

        public float Width => Left + label.preferredWidth + Right;

        public static Chip Create(RectTransform row, HeroClass hero) {
            RectTransform rt = UIKit.Rect(row, "Chip");
            Chip c = new Chip { root = rt.gameObject };
            HudTheme.Tag(rt, hero + "_Tag");
            c.label = UIKit.Label(rt, "", 17f, UIKit.TextColor, TextAlignmentOptions.Left);
            c.label.rectTransform.Fill(Left, 0f, 0f, 0f);
            return c;
        }

        public void Place(float x, float y, float width) {
            ((RectTransform)root.transform).Place(new Vector2(0f, 1f), new Vector2(x, y), new Vector2(width, ChipHeight));
        }

        public void Show(string t, Color c) {
            if (!root.activeSelf) root.SetActive(true);
            if (t != text) { text = t; label.text = t; }
            if (c != color) {
                color = c;
                label.color = UIKit.Lighten(c, 0.6f);
            }
        }

        public void Hide() { if (root.activeSelf) root.SetActive(false); }
    }

    // The big bar under the card for an effect with a meter: a campaign banner for the Candidate's votes, a long mouth for the
    // Devourer's hunger. A fill that eases up to the value (lit along its top, shaded along its foot), marks that light up
    // once passed, the effect's text on the left and the percent on the right. Passing a mark makes it pulse.
    class Meter {
        public const float Height = 32f;
        const float Edge = 4f;        // frame width
        static readonly Color MarkGold = WeaponDefs.Hex("FFD34D");

        RectTransform rt, fill;
        Image fillImage;
        Image[] marks;                // the Candidate's tiers of votes, the Devourer's meals
        Color reached;
        TextMeshProUGUI label, value;
        Color color = Color.clear;
        string text;
        float shown, target, pulse;
        int passed, shownPercent = -1;

        int Marks => marks.Length;

        public static Meter Create(RectTransform card, float width, HeroClass hero) {
            bool mouth = hero == HeroClass.Devourer;
            string style = mouth ? "Hunger" : "Votes";
            Meter m = new Meter { marks = new Image[mouth ? DevourerHunger.Full - 1 : 4], reached = mouth ? WeaponDefs.Hex("FFF0CC") : MarkGold };
            m.rt = UIKit.Rect(card, "Meter").Place(Vector2.zero, new Vector2(4f, -ChipTop - Height), new Vector2(width - 8f, Height));
            HudTheme.Banner(m.rt, style + "_Plate");
            RectTransform well = UIKit.Rect(m.rt, "Well").Fill(Edge, Edge, Edge, Edge);
            m.fillImage = UIKit.Img(well, null, Color.white, "Fill");
            m.fill = m.fillImage.rectTransform;
            m.fill.anchorMin = Vector2.zero;
            m.fill.anchorMax = new Vector2(0f, 1f);
            m.fill.offsetMin = m.fill.offsetMax = Vector2.zero;
            Band(m.fill, 0.62f, 1f, new Color(1f, 1f, 1f, 0.24f), "Lit");      // the top of the fill catches the light
            Band(m.fill, 0f, 0.22f, new Color(0f, 0f, 0f, 0.25f), "Shade");     // its foot is in shadow
            HudTheme.Banner(m.rt, style + "_Glass");
            for (int i = 0; i < m.Marks; i++) {
                float x = (i + 1) / (float)(m.Marks + 1);
                m.marks[i] = UIKit.Img(well, HudTheme.Art(mouth ? "Bitten" : "Star"), Color.white, "Mark");
                m.marks[i].rectTransform.Place(new Vector2(x, 0.5f), Vector2.zero, new Vector2(21f, 21f));
                m.marks[i].rectTransform.pivot = new Vector2(0.5f, 0.5f);
            }
            m.label = UIKit.Title(m.rt, "", 19f, Color.white, TextAlignmentOptions.Left);
            m.label.rectTransform.Fill(14f, 0f, 70f, 0f);
            m.value = UIKit.Title(m.rt, "", 21f, MarkGold, TextAlignmentOptions.Right);
            m.value.rectTransform.Fill(70f, 0f, 12f, 0f);
            foreach (Graphic g in m.rt.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
            return m;
        }

        // A full-width band of the fill between two heights (0..1).
        static void Band(RectTransform fill, float from, float to, Color c, string name) {
            Image i = UIKit.Img(fill, null, c, name);
            i.rectTransform.anchorMin = new Vector2(0f, from);
            i.rectTransform.anchorMax = new Vector2(1f, to);
            i.rectTransform.offsetMin = i.rectTransform.offsetMax = Vector2.zero;
        }

        public void Show(string t, Color c, float meter01) {
            if (!rt.gameObject.activeSelf) {
                rt.gameObject.SetActive(true);
                shown = Mathf.Clamp01(meter01);   // appears at its value, without a pulse for every mark below it
                passed = Mathf.FloorToInt(shown * (Marks + 1) + 1e-4f);
            }
            target = Mathf.Clamp01(meter01);
            if (t != text) { text = t; label.text = t.ToUpperInvariant(); }
            if (c != color) {
                color = c;
                fillImage.color = c;
            }
            int percent = Mathf.FloorToInt(target * 100f + 1e-3f);
            if (percent != shownPercent) { shownPercent = percent; value.text = percent + "%"; }
        }

        public void Hide() { if (rt.gameObject.activeSelf) rt.gameObject.SetActive(false); }

        public void Tick() {
            if (!rt.gameObject.activeSelf) return;
            shown = Mathf.Abs(target - shown) < 0.001f ? target : Mathf.Lerp(shown, target, UIKit.Approach(4f));
            fill.anchorMax = new Vector2(shown, 1f);
            fill.offsetMax = Vector2.zero;
            fillImage.enabled = shown > 0.01f;
            int now = Mathf.FloorToInt(shown * (Marks + 1) + 1e-4f);
            if (now > passed) {   // a new mark (a new tier of votes): pulse, glow and a shine across
                passed = now;
                pulse = 1f;
            }
            for (int i = 0; i < Marks; i++) marks[i].color = i < passed ? reached : new Color(0.45f, 0.5f, 0.6f, 0.85f);
            pulse = Mathf.MoveTowards(pulse, 0f, Time.unscaledDeltaTime * 1.6f);
            float s = 1f + 0.06f * pulse * pulse;
            rt.localScale = new Vector3(s, s, 1f);
            fillImage.color = Color.Lerp(color, Color.white, 0.5f * pulse);
        }
    }
}
