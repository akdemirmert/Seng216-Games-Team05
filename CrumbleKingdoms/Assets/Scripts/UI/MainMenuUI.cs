using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Main menu scene: title, class select, campaign map, duel setup, how to play and settings. All of it is built from code;
// behind it is the Realm, whose camera goes to another place with every page. The pages themselves live in MenuFighterPage
// (class select and duel), MenuLevelPage and MenuHowToPage.
public class MainMenuUI : MonoBehaviour {
    public HeroClass SelectedClass { get; set; }   // campaign class, shared by the class and level pages

    readonly Dictionary<string, UIFade> pages = new Dictionary<string, UIFade>();
    Canvas canvas;
    string current;
    bool built, shownByCall;
    MenuLevelPage levelPage;
    MenuFighterPage classPage, duelPage;
    Realm realm;

    void Start() {
        EnsureBuilt();
        Music.PlayMenu();
        if (!shownByCall) Open(string.IsNullOrEmpty(GameSession.MenuStartPanel) ? "title" : GameSession.MenuStartPanel, true);
        GameSession.MenuStartPanel = null;
    }

    // Opens a page by name: "title", "class", "levels", "duel", "howto", "settings" (used by the playtest too).
    public void Show(string panel) {
        shownByCall = true;
        EnsureBuilt();
        Open(panel, false);
    }

    public void Open(string key, bool instant = false) {
        if (key == null || !pages.ContainsKey(key)) key = "title";
        if (Fighters(current) != null && key != current) Fighters(current).Close();
        if (Fighters(key) != null) Fighters(key).Open();
        if (key == "levels") levelPage.Refresh();
        foreach (KeyValuePair<string, UIFade> p in pages) p.Value.Show(p.Key == key, instant);
        current = key;
        switch (key) {                                       // where the camera goes
            case "levels": levelPage.ShowCurrent(); break;
            case "duel": duelPage.Preview(); break;
            case "howto": realm.Close(); break;
            case "settings": realm.Aside(); break;
            case "class": realm.Far(); break;
            default: realm.Title(); break;
        }
        Tooltip.Hide();
    }

    MenuFighterPage Fighters(string key) { return key == "class" ? classPage : key == "duel" ? duelPage : null; }

    void Update() {
        Keyboard kb = Keyboard.current;
        if (kb == null || !built || Realm.Falling || !kb.escapeKey.wasPressedThisFrame) return;
        if (Fighters(current) != null && Fighters(current).StepBack()) { SFX.Play(SoundId.UIBack); return; }
        string back = current == "levels" ? "class" : current == "title" ? null : "title";
        if (back == null) return;
        SFX.Play(SoundId.UIBack);
        Open(back);
    }

    void EnsureBuilt() {
        if (built) return;
        built = true;
        SelectedClass = SaveData.LastClass;
        UIKit.EnsureEventSystem();
        realm = Realm.Create(transform);
        canvas = UIKit.CreateCanvas(transform, "Menu Canvas", 10);
        realm.menu = canvas.gameObject.AddComponent<CanvasGroup>();
        BuildTitle(Page("title", null));
        FighterStage stage = FighterStage.Create(transform);
        classPage = MenuFighterPage.Create(this, Page("class", null), stage, false);
        levelPage = new MenuLevelPage(this, Page("levels", "Campaign", 0f));
        duelPage = MenuFighterPage.Create(this, Page("duel", null), stage, true);
        new MenuHowToPage(this, Page("howto", "How to play", 0.35f));
        BuildSettings(Page("settings", "Settings", 0.2f));
        foreach (UIFade f in pages.Values) f.Show(false, true);
    }

    // ------------------------------------------------------------------ helpers for the pages
    // Full-screen page, the space behind it darkened by `dim`, with a heading (null = neither).
    public RectTransform Page(string key, string heading, float dim = 0.5f) {
        RectTransform root = UIKit.Rect(canvas.transform, "Page " + key).Fill();
        pages[key] = root.gameObject.AddComponent<UIFade>();
        if (heading == null) return root;
        if (dim > 0f) UIKit.Img(root, null, new Color(0.01f, 0.012f, 0.03f, dim), "Dim").rectTransform.Fill();
        UIKit.TopShade(root);
        TextMeshProUGUI h = UIKit.Title(root, heading.ToUpperInvariant(), 66f, UIKit.TextColor);
        h.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(1400f, 86f));
        h.characterSpacing = 4f;
        UIKit.Gradient(h, Color.white, WeaponDefs.Hex("FFB867"));
        for (int s = -1; s <= 1; s += 2) {                   // a worn line to each side of it
            Image line = UIKit.Img(root, UIKit.SideFade(s < 0), UIKit.Alpha(WeaponDefs.Hex("FFB867"), 0.6f), "Line");
            line.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(s * (h.preferredWidth * 0.5f + 190f), -76f), new Vector2(300f, 3f));
            UIKit.Img(root, RealmArt.Get("Gem"), WeaponDefs.Hex("FFB867"), "Gem").rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(s * (h.preferredWidth * 0.5f + 34f), -66f), new Vector2(22f, 22f));
        }
        return root;
    }

    // Row of navigation buttons at the bottom centre of a page.
    public RectTransform BottomBar(RectTransform page) {
        RectTransform row = UIKit.Row(page, 24f);
        row.Place(new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(1200f, 90f));
        return row;
    }

    public UIButton BackButton(Transform parent, string target) {
        UIButton b = UIKit.Button(parent, "Back", ButtonStyle.Secondary, () => Open(target), new Vector2(230f, 80f), 34f);
        b.clickSound = SoundId.UIBack;
        return b;
    }

    // ------------------------------------------------------------------ title page
    // Name and choices down the left side, the hole burns on the right.
    void BuildTitle(RectTransform page) {
        Image shade = UIKit.Img(page, UIKit.SideFade(false), new Color(0.008f, 0.01f, 0.025f, 0.82f), "Shade");
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = new Vector2(0.56f, 1f);
        shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;

        RectTransform logo = UIKit.Rect(page, "Logo").Place(new Vector2(0f, 1f), new Vector2(112f, -84f), new Vector2(1000f, 330f));
        for (int i = 0; i < 2; i++) {
            TextMeshProUGUI t = UIKit.Title(logo, i == 0 ? "CRUMBLE" : "KINGDOMS", i == 0 ? 178f : 132f, Color.white, TextAlignmentOptions.TopLeft);
            t.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, i == 0 ? 0f : -168f), new Vector2(1000f, 200f));
            t.characterSpacing = i == 0 ? 3f : 5.5f;
            UIKit.Gradient(t, i == 0 ? WeaponDefs.Hex("FFF6E2") : WeaponDefs.Hex("FFD9A0"), i == 0 ? WeaponDefs.Hex("FFB24E") : WeaponDefs.Hex("E0622A"));
            if (i == 0) t.gameObject.AddComponent<CrumblingWord>();
        }

        RectTransform column = UIKit.Column(page, 15f, TextAnchor.UpperLeft);
        column.Place(new Vector2(0f, 1f), new Vector2(122f, -436f), new Vector2(480f, 560f));
        UIKit.Button(column, "Campaign", ButtonStyle.Primary, () => Open("class"), new Vector2(440f, 98f), 46f);
        UIKit.Button(column, "Duel  (1 v 1)", ButtonStyle.Secondary, () => Open("duel"), new Vector2(440f, 80f), 34f);
        UIKit.Button(column, "How to Play", ButtonStyle.Secondary, () => Open("howto"), new Vector2(440f, 80f), 34f);
        UIKit.Button(column, "Settings", ButtonStyle.Secondary, () => Open("settings"), new Vector2(440f, 80f), 34f);
        UIButton quit = UIKit.Button(column, "Quit", ButtonStyle.Ghost, Application.Quit, new Vector2(440f, 70f), 30f);
        quit.clickSound = SoundId.UIBack;
    }

    // ------------------------------------------------------------------ settings page
    void BuildSettings(RectTransform page) {
        RectTransform panel = UIKit.Panel(page, UIKit.PanelColor, 24f);
        panel.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(900f, 540f));
        RectTransform column = UIKit.Column(panel, 10f, TextAnchor.MiddleCenter);
        column.Fill(40f, 30f, 40f, 30f);
        SettingsPanel.Build(column, true, () => levelPage.Refresh());
        BackButton(BottomBar(page), "title");
    }
}

// The word comes apart at its end: the last letters have slipped and hang there, stirring a little.
public class CrumblingWord : MonoBehaviour {
    TextMeshProUGUI text;
    static readonly Vector3[] Slip = { new Vector3(1f, -5f, -1.5f), new Vector3(5f, -15f, 5f), new Vector3(15f, -34f, -12f) };   // x, y, degrees

    void Awake() { text = GetComponent<TextMeshProUGUI>(); }

    void LateUpdate() {
        text.ForceMeshUpdate();
        TMP_TextInfo info = text.textInfo;
        int n = info.characterCount;
        float t = Time.unscaledTime;
        for (int i = 0; i < Slip.Length; i++) {
            int k = n - Slip.Length + i;
            if (k < 0 || !info.characterInfo[k].isVisible) continue;
            int m = info.characterInfo[k].materialReferenceIndex, v = info.characterInfo[k].vertexIndex;
            Vector3[] p = info.meshInfo[m].vertices;
            Vector3 c = (p[v] + p[v + 2]) * 0.5f, off = new Vector3(Slip[i].x, Slip[i].y + (i + 1) * 1.6f * Mathf.Sin(t * 0.9f + i));
            Quaternion q = Quaternion.Euler(0f, 0f, Slip[i].z + (i + 1) * 0.7f * Mathf.Sin(t * 0.7f + i * 1.7f));
            for (int j = 0; j < 4; j++) p[v + j] = c + off + q * (p[v + j] - c);
        }
        text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
    }
}
