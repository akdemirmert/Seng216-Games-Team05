using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The screen during the climb: the rival's health and dash, how long the giant still has, his four powers as buttons, a reminder of the keys.
public class ClimbHud : MonoBehaviour {
    class Slot { public RectTransform shade; public Image frame, glow; public CanvasGroup group; public float pulse; }

    ClimbFight fight;
    CanvasGroup all, keys;
    RectTransform hpFill, dashFill, tip;
    Image hpGhost, left;
    TextMeshProUGUI hpText;
    readonly Slot[] slots = new Slot[4];
    float ghost = 1f, wanted = 1f;
    static readonly Color Teal = new Color(0.31f, 0.89f, 0.84f), Red = new Color(0.86f, 0.12f, 0.16f);

    public static ClimbHud Open(ClimbFight fight) {
        Canvas c = UIKit.CreateCanvas(null, "[Deimos's screen]", 858);
        ClimbHud h = c.gameObject.AddComponent<ClimbHud>();
        h.fight = fight;
        fight.Cast += i => { if (h != null && h.slots[i] != null) h.slots[i].pulse = 1f; };
        h.Build(c.transform);
        return h;
    }

    void Build(Transform root) {
        all = UIKit.Rect(root, "Play").Fill().gameObject.AddComponent<CanvasGroup>();
        all.alpha = 0f;
        all.blocksRaycasts = fight.master.IsHuman;
        Transform p = all.transform;
        RectTransform card = UIKit.Panel(p, UIKit.PanelColor, 22f).Place(new Vector2(0f, 1f), new Vector2(26f, -24f), new Vector2(460f, 104f));
        HudPortrait.Create(card, fight.victim.HeroClass, fight.victim.TeamColor).Place(new Vector2(0f, 0.5f), new Vector2(52f - HudPortrait.Size * 0.5f, 0f), new Vector2(HudPortrait.Size, HudPortrait.Size));
        UIKit.Label(card, fight.victim.DisplayName, 28f, UIKit.TextColor, TextAlignmentOptions.Left).rectTransform.Place(new Vector2(0f, 1f), new Vector2(112f, -10f), new Vector2(230f, 36f));
        hpText = UIKit.Label(card, "", 28f, UIKit.TextColor, TextAlignmentOptions.Right);
        hpText.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-18f, -10f), new Vector2(100f, 36f));
        RectTransform trough = UIKit.RoundedImg(card, new Color(0f, 0f, 0f, 0.55f), 8f, "Trough").rectTransform.Place(new Vector2(0f, 0f), new Vector2(112f, 30f), new Vector2(330f, 20f));
        hpGhost = UIKit.RoundedImg(trough, new Color(1f, 0.85f, 0.6f), 8f, "Lost");
        hpGhost.rectTransform.Place(new Vector2(0f, 0.5f), Vector2.zero, new Vector2(330f, 20f));
        hpFill = UIKit.RoundedImg(trough, Red, 8f, "Health").rectTransform.Place(new Vector2(0f, 0.5f), Vector2.zero, new Vector2(330f, 20f));
        RectTransform dash = UIKit.RoundedImg(card, new Color(0f, 0f, 0f, 0.5f), 4f, "Dash").rectTransform.Place(new Vector2(0f, 0f), new Vector2(112f, 15f), new Vector2(330f, 8f));
        dashFill = UIKit.RoundedImg(dash, new Color(0.6f, 0.82f, 1f), 4f, "Ready").rectTransform.Place(new Vector2(0f, 0.5f), Vector2.zero, new Vector2(330f, 8f));

        RectTransform boss = UIKit.Rect(p, "Deimos").Place(new Vector2(0.5f, 1f), new Vector2(120f, -30f), new Vector2(920f, 64f));
        UIKit.Img(boss, UIKit.Shadow, new Color(0f, 0f, 0f, 0.85f), "Shade").rectTransform.Place(new Vector2(0f, 1f), new Vector2(-46f, 26f), new Vector2(300f, 92f));
        TextMeshProUGUI name = CathedralHud.Text(boss, "Name", 34f, new Color(0.88f, 1f, 0.98f));
        name.text = "Deimos";
        name.alignment = TextAlignmentOptions.Left;
        name.characterSpacing = 6f;
        name.rectTransform.Place(new Vector2(0f, 1f), new Vector2(4f, 4f), new Vector2(600f, 42f));
        UIKit.Img(boss, null, new Color(0f, 0f, 0f, 0.65f), "Back").rectTransform.Place(new Vector2(0f, 0f), Vector2.zero, new Vector2(920f, 14f));
        left = UIKit.Img(boss, null, Teal, "Left");
        left.rectTransform.Place(new Vector2(0f, 0f), new Vector2(2f, 2f), new Vector2(916f, 10f));
        tip = UIKit.Img(boss, UIKit.Shadow, new Color(0.5f, 1f, 0.95f, 0.8f), "Tip").rectTransform.Place(new Vector2(0f, 0f), Vector2.zero, new Vector2(60f, 46f));
        if (fight.master.IsHuman) Powers(p);
        if (fight.victim.IsHuman) Keys(p);
    }

    void Powers(Transform p) {
        const float S = 96f, Gap = 20f;
        RectTransform bar = UIKit.Rect(p, "Powers").Place(new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(S * 4f + Gap * 3f, S + 34f));
        for (int i = 0; i < 4; i++) {
            int n = i;
            Slot s = slots[i] = new Slot();
            RectTransform r = UIKit.Rect(bar, ClimbFight.Names[i]).Place(new Vector2(0f, 1f), new Vector2(i * (S + Gap), 0f), new Vector2(S, S));
            s.group = r.gameObject.AddComponent<CanvasGroup>();
            s.glow = UIKit.Img(r, UIKit.Shadow, new Color(0.4f, 1f, 0.9f, 0f), "Glow");
            s.glow.rectTransform.Fill(-22f, -22f, -22f, -22f);
            Image back = UIKit.RoundedImg(r, UIKit.SlotColor, 20f, "Back");
            back.rectTransform.Fill();
            back.raycastTarget = true;
            Sprite icon = Icon(i);
            if (icon != null) UIKit.Img(r, icon, Color.white, "Icon").rectTransform.Fill(6f, 6f, 6f, 6f);
            s.shade = UIKit.Wait(r, S - 8f);
            s.frame = UIKit.Img(r, UIKit.Outline, new Color(0.7f, 1f, 0.96f, 0.8f), "Frame");
            s.frame.pixelsPerUnitMultiplier = back.pixelsPerUnitMultiplier;
            s.frame.rectTransform.Fill();
            UIKit.KeyCap(r, (i + 1).ToString()).Place(new Vector2(0f, 1f), new Vector2(-8f, 10f), new Vector2(34f, 34f));
            UIKit.Label(bar, ClimbFight.Names[i], 24f, UIKit.TextColor).rectTransform.Place(new Vector2(0f, 0f), new Vector2(i * (S + Gap), 0f), new Vector2(S, 30f));
            UIButton b = r.gameObject.AddComponent<UIButton>();
            b.hoverScale = 1.08f;
            b.onClick = () => fight.Use(n);
        }
    }

    static Sprite Icon(int i) {
        return IconRenderer.Custom("deimos power " + i, holder => {
            Material rock = Mats.Lit(new Color(0.36f, 0.38f, 0.4f), 0.12f), hot = Mats.Emissive(new Color(0.5f, 0.2f, 0.06f), new Color(3f, 1.2f, 0.3f));
            if (i == 0) { ModelKit.MeshPart(holder, MeshKit.Rock(0.62f, 5, 0.3f, 2), Vector3.zero, Vector3.one, rock); ModelKit.MeshPart(holder, MeshKit.Rock(0.57f, 7, 0.36f, 2), Vector3.zero, Vector3.one, hot); }
            else if (i == 3) ModelKit.MeshPart(holder, MeshKit.Rock(0.6f, 4, 0.1f, 3), Vector3.zero, Vector3.one, hot);
            else {
                Transform t = EmpressKit.Pivot("Hand", holder, new Vector3(0f, i == 1 ? 0.4f : 0.5f, 0f), i == 1 ? new Vector3(0f, 25f, 0f) : new Vector3(0f, 0f, 180f));
                if (i == 2) t.localPosition = new Vector3(0f, -0.5f, 0f);
                t.localScale = Vector3.one * (i == 1 ? 0.62f : 0.5f);
                Material skin = DeimosKit.NewBody(new Vector4(0f, 0f, 0f, 2f));
                skin.SetFloat("_Fury", 0.4f);
                skin.SetFloat("_Fire", 0.8f);
                skin.SetFloat("_Rim", 1f);
                DeimosKit.Piece(t, i == 1 ? DeimosKit.Part.Fist : DeimosKit.Part.Hand, skin);
            }
        }, i == 0 ? new Color(0.7f, 0.5f, 0.3f) : i == 3 ? new Color(1f, 0.4f, 0.1f) : new Color(0.2f, 0.6f, 0.6f), false);
    }

    void Keys(Transform p) {
        RectTransform k = UIKit.Panel(p, UIKit.PanelColor, 18f).Place(new Vector2(0f, 0f), new Vector2(26f, 26f), new Vector2(390f, 150f));
        keys = k.gameObject.AddComponent<CanvasGroup>();
        string[,] rows = { { "SPACE / W", "jump, climb" }, { "A   D", "move" }, { "S", "drop down" }, { "SHIFT", "dash through" } };
        for (int i = 0; i < 4; i++) {
            UIKit.Label(k, rows[i, 0], 24f, UIKit.Gold, TextAlignmentOptions.Right).rectTransform.Place(new Vector2(0f, 1f), new Vector2(14f, -12f - i * 32f), new Vector2(150f, 30f));
            UIKit.Label(k, rows[i, 1], 24f, UIKit.TextColor, TextAlignmentOptions.Left, false).rectTransform.Place(new Vector2(0f, 1f), new Vector2(182f, -12f - i * 32f), new Vector2(190f, 30f));
        }
    }

    public void Close() { wanted = 0f; all.blocksRaycasts = false; }

    void Update() {
        float dt = Time.unscaledDeltaTime;
        all.alpha = Mathf.MoveTowards(all.alpha, wanted, dt * 3f);
        if (fight == null || wanted <= 0f) return;
        Commander c = fight.victim.commander;
        float hp = c != null && c.maxHP > 0f && !c.dead ? Mathf.Clamp01(c.hp / c.maxHP) : 0f;
        ghost = Mathf.MoveTowards(Mathf.Max(ghost, hp), hp, dt * 0.35f);
        hpFill.sizeDelta = new Vector2(330f * hp, 20f);
        hpGhost.rectTransform.sizeDelta = new Vector2(330f * ghost, 20f);
        hpText.text = Mathf.CeilToInt(c != null && !c.dead ? c.hp : 0f).ToString();
        dashFill.sizeDelta = new Vector2(330f * (1f - Mathf.Clamp01(fight.prey.s.dashWait / CathedralRunner.DashWait)), 8f);
        float still = 1f - Mathf.InverseLerp(ClimbFight.Control, DeimosSong.End, fight.song.T);
        left.rectTransform.sizeDelta = new Vector2(916f * still, 10f);
        left.color = Color.Lerp(new Color(1f, 0.4f, 0.12f), Teal, still * 1.4f);
        tip.anchoredPosition = new Vector2(916f * still - 28f, -16f);
        tip.localScale = Vector3.one * (1f + 0.5f * fight.song.Kick);
        if (keys != null) keys.alpha = Mathf.MoveTowards(keys.alpha, fight.song.T < DeimosSong.Drop + 10f ? 1f : 0f, dt * 2f);
        for (int i = 0; i < 4; i++) {
            Slot s = slots[i];
            if (s == null) continue;
            s.shade.sizeDelta = new Vector2(88f, 88f * fight.Waiting(i));
            s.group.alpha = Mathf.MoveTowards(s.group.alpha, fight.Allowed ? 1f : 0.4f, dt * 4f);
            s.pulse = Mathf.MoveTowards(s.pulse, 0f, dt * 2.5f);
            s.glow.color = new Color(0.4f, 1f, 0.9f, s.pulse * 0.9f + (fight.Ready(i) ? 0.12f : 0f));
            s.frame.color = new Color(0.7f, 1f, 0.96f, fight.Ready(i) ? 0.9f : 0.3f);
        }
    }
}
