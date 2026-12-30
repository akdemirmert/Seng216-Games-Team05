using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The campaign as a road: ten stones along the bottom of the screen, gold as far as you have come. Pointing at one brings its
// island into view and tells about the battle there; a click starts it.
public class MenuLevelPage {
    class Stone {
        public int index;
        public UIButton button;
        public Image node, ring;
        public TextMeshProUGUI number;
        public GameObject locked, starRow;
        public Image[] stars;
        public readonly List<Image> steps = new List<Image>();      // the road to it from the one before
    }

    readonly MainMenuUI menu;
    readonly List<Stone> stones = new List<Stone>();
    readonly RectTransform portraitSlot, foes;
    readonly TextMeshProUGUI className, starsText, title, place, story, wind, best;
    readonly Image modeBack, moon;
    readonly TextMeshProUGUI mode;
    int shownClass = -1, current = -1;

    public MenuLevelPage(MainMenuUI menu, RectTransform page) {
        this.menu = menu;
        Image shade = UIKit.Img(page, TexKit.ToSprite(TexKit.Gradient(new Color(0.008f, 0.01f, 0.025f, 0.92f), new Color(0.008f, 0.01f, 0.025f, 0f))), Color.white, "Shade");
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = new Vector2(1f, 0.46f);
        shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
        shade.rectTransform.SetAsFirstSibling();

        // who you play, and the stars so far
        RectTransform chip = UIKit.Panel(page, UIKit.PanelColor, 22f, false).Place(new Vector2(0f, 1f), new Vector2(60f, -132f), new Vector2(470f, 88f));
        portraitSlot = UIKit.Rect(chip, "Portrait").Place(new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(64f, 64f));
        UIKit.Label(chip, "PLAYING AS", 18f, UIKit.TextDim, TextAlignmentOptions.BottomLeft).rectTransform.Place(new Vector2(0f, 1f), new Vector2(92f, -12f), new Vector2(200f, 24f));
        className = UIKit.Label(chip, "", 32f, UIKit.TextColor, TextAlignmentOptions.TopLeft);
        className.rectTransform.Place(new Vector2(0f, 0f), new Vector2(92f, 12f), new Vector2(200f, 40f));
        UIButton change = UIKit.Button(chip, "Change", ButtonStyle.Secondary, () => menu.Open("class"), new Vector2(140f, 54f), 24f);
        ((RectTransform)change.transform).Place(new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(140f, 54f));
        RectTransform total = UIKit.Panel(page, UIKit.PanelColor, 22f, false).Place(new Vector2(0f, 1f), new Vector2(60f, -234f), new Vector2(220f, 70f));
        UIKit.Img(total, UIKit.Icon(UIIcon.Star), UIKit.Gold, "Star").rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(40f, 40f));
        starsText = UIKit.Label(total, "", 30f, UIKit.TextColor, TextAlignmentOptions.Left);
        starsText.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(74f, 0f), new Vector2(140f, 44f));

        // the battle pointed at
        RectTransform card = UIKit.Panel(page, UIKit.PanelColor, 22f).Place(new Vector2(1f, 1f), new Vector2(-60f, -150f), new Vector2(520f, 500f));
        title = UIKit.Title(card, "", 46f, Color.white, TextAlignmentOptions.TopLeft);
        title.AutoSize(28f, 46f);
        title.rectTransform.Place(new Vector2(0f, 1f), new Vector2(34f, -28f), new Vector2(452f, 60f));
        UIKit.Gradient(title, Color.white, WeaponDefs.Hex("FFB867"));
        place = UIKit.Label(card, "", 24f, UIKit.TextDim, TextAlignmentOptions.Left);
        place.rectTransform.Place(new Vector2(0f, 1f), new Vector2(34f, -92f), new Vector2(330f, 34f));
        moon = UIKit.Img(card, UIKit.Icon(UIIcon.Moon), WeaponDefs.Hex("C9D6FF"), "Moon");
        moon.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-150f, -96f), new Vector2(26f, 26f));
        modeBack = UIKit.RoundedImg(card, Color.white, 10f, "Mode");
        modeBack.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-34f, -90f), new Vector2(96f, 38f));
        mode = UIKit.Label(modeBack.transform, "", 24f, Color.white);
        mode.rectTransform.Fill();
        story = UIKit.Paragraph(card, "", 26f, UIKit.TextColor);
        story.rectTransform.Place(new Vector2(0f, 1f), new Vector2(34f, -146f), new Vector2(452f, 100f));
        UIKit.Label(card, "AGAINST", 19f, UIKit.TextDim, TextAlignmentOptions.Left).rectTransform.Place(new Vector2(0f, 1f), new Vector2(34f, -256f), new Vector2(200f, 26f));
        foes = UIKit.Row(card, 12f, TextAnchor.MiddleLeft);
        foes.Place(new Vector2(0f, 1f), new Vector2(34f, -286f), new Vector2(452f, 104f));
        wind = UIKit.Label(card, "", 24f, UIKit.TextDim, TextAlignmentOptions.Left);
        wind.rectTransform.Place(new Vector2(0f, 0f), new Vector2(34f, 62f), new Vector2(452f, 32f));
        best = UIKit.Label(card, "", 24f, UIKit.Gold, TextAlignmentOptions.Left);
        best.rectTransform.Place(new Vector2(0f, 0f), new Vector2(34f, 26f), new Vector2(452f, 32f));

        RectTransform road = UIKit.Rect(page, "Road").Place(new Vector2(0.5f, 0f), new Vector2(0f, 178f), new Vector2(1760f, 220f));
        for (int i = 0; i < LevelDefs.Count; i++) stones.Add(Lay(road, i));
        foreach (Stone s in stones) s.button.transform.SetAsLastSibling();          // the stones over the road

        menu.BackButton(menu.BottomBar(page), "class");
    }

    static Vector2 Spot(int i) { float k = i / (float)(LevelDefs.Count - 1); return new Vector2(Mathf.Lerp(-800f, 800f, k), 96f + 34f * Mathf.Sin(k * 9.2f + 0.6f)); }

    Stone Lay(RectTransform road, int i) {
        Stone s = new Stone { index = i };
        Vector2 at = Spot(i);
        if (i > 0) {
            Vector2 from = Spot(i - 1);
            for (int k = 1; k <= 5; k++) {
                Vector2 p = Vector2.Lerp(from, at, (k + 1.4f) / 8.8f) + Vector2.up * 7f * Mathf.Sin(k * 1.05f);
                Image step = UIKit.Img(road, RealmArt.Get("Chip"), Color.white, "Step");
                Middle(step.rectTransform, p, new Vector2(15f, 15f));
                step.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 67f * (k + i));
                s.steps.Add(step);
            }
        }
        RectTransform root = UIKit.Rect(road, "Level " + (i + 1));
        Middle(root, at, new Vector2(112f, 112f));
        s.node = UIKit.Img(root, RealmArt.Get("Node"), Color.white, "Node");
        s.node.rectTransform.Fill();
        s.node.raycastTarget = true;
        s.ring = UIKit.Img(root, UIKit.Ring, Color.clear, "Ring");
        s.ring.rectTransform.Fill(-9f, -9f, -9f, -9f);
        s.number = UIKit.Title(root, (i + 1).ToString(), 42f, UIKit.TextColor);
        s.number.rectTransform.Fill(0f, 2f, 0f, 0f);
        Image bolt = UIKit.Img(root, UIKit.Icon(UIIcon.Lock), UIKit.TextDim, "Lock");
        Middle(bolt.rectTransform, Vector2.zero, new Vector2(38f, 38f));
        s.locked = bolt.gameObject;
        RectTransform stars = UIKit.Row(root, 3f);
        stars.Place(new Vector2(0.5f, 0f), new Vector2(0f, -30f), new Vector2(110f, 30f));
        s.starRow = stars.gameObject;
        s.stars = new Image[3];
        for (int k = 0; k < 3; k++) { s.stars[k] = UIKit.Img(stars, UIKit.Icon(UIIcon.Star), Color.white, "Star"); s.stars[k].Size(26f, 26f); }
        s.button = root.gameObject.AddComponent<UIButton>();
        s.button.hoverScale = 1.12f;
        s.button.crumbs = UIKit.ThemeColor(LevelDefs.Levels[i].theme);
        s.button.onHover = () => Point(i);
        s.button.onClick = () => Play(i);
        return s;
    }

    static void Middle(RectTransform rt, Vector2 at, Vector2 size) {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = at;
        if (rt.parent.name.StartsWith("Level ")) { rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); }
    }

    public void Refresh() {
        starsText.text = SaveData.TotalStars + " / " + LevelDefs.Count * 3;
        if (shownClass != (int)menu.SelectedClass) {
            shownClass = (int)menu.SelectedClass;
            for (int i = portraitSlot.childCount - 1; i >= 0; i--) Object.Destroy(portraitSlot.GetChild(i).gameObject);
            UIKit.PortraitIcon(portraitSlot, menu.SelectedClass, 64f).Fill();
            ClassDef def = ClassDefs.Get(menu.SelectedClass);
            className.text = "<color=" + UIKit.HexOf(UIKit.Lighten(def.color, 0.3f)) + ">" + def.name + "</color>";
        }
        foreach (Stone s in stones) {
            bool open = SaveData.IsUnlocked(s.index);
            int earned = SaveData.GetStars(s.index);
            Color land = UIKit.ThemeColor(LevelDefs.Levels[s.index].theme);
            s.button.Interactable = open;
            s.locked.SetActive(!open);
            s.number.gameObject.SetActive(open);
            s.starRow.SetActive(open);
            s.node.color = open ? Color.Lerp(land, Color.white, 0.12f) : new Color(0.3f, 0.32f, 0.4f);
            for (int k = 0; k < 3; k++) s.stars[k].color = k < earned ? UIKit.Gold : new Color(1f, 1f, 1f, 0.18f);
            foreach (Image step in s.steps) step.color = open ? WeaponDefs.Hex("FFB867") : new Color(0.36f, 0.38f, 0.48f, 0.7f);
        }
    }

    // When the page opens: the battle pointed at last, or the furthest one that is open.
    public void ShowCurrent() {
        int i = current >= 0 ? current : Mathf.Clamp(SaveData.UnlockedCount - 1, 0, LevelDefs.Count - 1);
        current = -1;
        Point(i);
    }

    void Point(int i) {
        if (i == current || Realm.Falling) return;
        current = i;
        LevelDef L = LevelDefs.Levels[i];
        bool open = SaveData.IsUnlocked(i);
        foreach (Stone s in stones) s.ring.color = s.index == i ? UIKit.Alpha(UIKit.Gold, 0.95f) : Color.clear;
        title.text = L.name;
        place.text = "<color=" + UIKit.HexOf(UIKit.Lighten(UIKit.ThemeColor(L.theme), 0.3f)) + ">" + L.theme + (L.night ? " by night" : "") + "</color>";
        moon.gameObject.SetActive(L.night);
        modeBack.color = UIKit.ModeColor(L.enemies.Length);
        mode.text = L.ModeLabel;
        story.text = open ? L.subtitle : "Win level " + i + " to open the way.";
        for (int k = foes.childCount - 1; k >= 0; k--) Object.Destroy(foes.GetChild(k).gameObject);
        foreach (EnemyDef e in L.enemies) {
            RectTransform one = UIKit.Rect(foes, "Foe");
            one.Size(100f, 100f);
            UIKit.PortraitIcon(one, e.heroClass, 96f).Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96f, 96f));
            TooltipTrigger.Add(one, () => ClassDefs.Get(e.heroClass).name, () => ClassDefs.Get(e.heroClass).tagline);
        }
        wind.text = "Wind: <color=#F4F1EA>" + (L.wind <= 0f ? "calm" : "up to " + L.wind.ToString("0.0")) + "</color>";
        int stars = SaveData.GetStars(i);
        best.text = !open ? "" : stars > 0 ? "Best: " + stars + (stars == 1 ? " star" : " stars") : "Not won yet";
        if (Realm.Current != null) Realm.Current.Island(L.theme, L.night);
    }

    void Play(int index) {
        if (!SaveData.IsUnlocked(index)) return;
        GameSession.PlayerClass = menu.SelectedClass;
        GameSession.StartCampaignLevel(index);
    }
}
