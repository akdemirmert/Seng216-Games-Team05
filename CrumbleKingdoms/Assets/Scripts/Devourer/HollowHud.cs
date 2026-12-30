using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The screen during the fight: the giant's name over a long bar that runs out with the song, the rival's health and dash, the
// Devourer's four powers as buttons (click them, or 1-4), the pieces of ground he may still eat, a reminder of the keys.
public class HollowHud : MonoBehaviour {
    class Slot { public RectTransform shade; public Image frame, glow; public CanvasGroup group; public float pulse; }

    HollowFight fight;
    HollowPowers powers;
    CanvasGroup all, keys;
    RectTransform hpFill, dashFill, boss, bossGlow;
    Image hpGhost, bossFill;
    TextMeshProUGUI hpText;
    readonly Slot[] slots = new Slot[4];
    readonly Image[] bites = new Image[HollowPowers.Bites];
    float ghost = 1f, wanted = 1f, keysUntil;
    static readonly Color Amber = new Color(1f, 0.74f, 0.34f), Red = new Color(0.86f, 0.12f, 0.16f);

    public static HollowHud Open(HollowFight fight, HollowPowers powers) {
        Canvas c = UIKit.CreateCanvas(null, "[Devourer's screen]", 858);
        HollowHud h = c.gameObject.AddComponent<HollowHud>();
        h.fight = fight;
        h.powers = powers;
        powers.Cast += i => { if (h != null && h.slots[i] != null) h.slots[i].pulse = 1f; };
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

        // the giant: his name, and how long he still has
        boss = UIKit.Rect(p, "Devourer").Place(new Vector2(0.5f, 1f), new Vector2(120f, -30f), new Vector2(920f, 64f));
        Image shade = UIKit.Img(boss, UIKit.Shadow, new Color(0f, 0f, 0f, 0.85f), "Shade");
        shade.rectTransform.Place(new Vector2(0f, 1f), new Vector2(-46f, 26f), new Vector2(380f, 92f));
        TextMeshProUGUI name = CathedralHud.Text(boss, "Name", 34f, new Color(1f, 0.95f, 0.86f));
        name.text = "The Devourer";
        name.alignment = TextAlignmentOptions.Left;
        name.characterSpacing = 6f;
        name.rectTransform.Place(new Vector2(0f, 1f), new Vector2(4f, 4f), new Vector2(600f, 42f));
        Image back = UIKit.Img(boss, null, new Color(0f, 0f, 0f, 0.65f), "Back");
        back.rectTransform.Place(new Vector2(0f, 0f), Vector2.zero, new Vector2(920f, 14f));
        bossFill = UIKit.Img(boss, null, Amber, "Left");
        bossFill.rectTransform.Place(new Vector2(0f, 0f), new Vector2(2f, 2f), new Vector2(916f, 10f));
        Image tip = UIKit.Img(boss, UIKit.Shadow, new Color(1f, 0.8f, 0.4f, 0.8f), "Tip");
        bossGlow = tip.rectTransform.Place(new Vector2(0f, 0f), Vector2.zero, new Vector2(60f, 46f));

        if (fight.master.IsHuman) Powers(p);
        if (fight.victim.IsHuman) Keys(p);
    }

    void Powers(Transform p) {
        const float S = 96f, Gap = 20f;
        RectTransform bar = UIKit.Rect(p, "Powers").Place(new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(S * 4f + Gap * 3f, S + 34f));
        for (int i = 0; i < 4; i++) {
            int n = i;
            Slot s = slots[i] = new Slot();
            RectTransform r = UIKit.Rect(bar, HollowPowers.Names[i]).Place(new Vector2(0f, 1f), new Vector2(i * (S + Gap), 0f), new Vector2(S, S));
            s.group = r.gameObject.AddComponent<CanvasGroup>();
            s.glow = UIKit.Img(r, UIKit.Shadow, new Color(1f, 0.7f, 0.3f, 0f), "Glow");
            s.glow.rectTransform.Fill(-22f, -22f, -22f, -22f);
            Image back = UIKit.RoundedImg(r, UIKit.SlotColor, 20f, "Back");
            back.rectTransform.Fill();
            back.raycastTarget = true;
            Sprite icon = Icon(i);
            if (icon != null) UIKit.Img(r, icon, Color.white, "Icon").rectTransform.Fill(6f, 6f, 6f, 6f);
            s.shade = UIKit.Wait(r, S - 8f);
            s.frame = UIKit.Img(r, UIKit.Outline, new Color(1f, 0.9f, 0.7f, 0.8f), "Frame");
            s.frame.pixelsPerUnitMultiplier = back.pixelsPerUnitMultiplier;
            s.frame.rectTransform.Fill();
            UIKit.KeyCap(r, (i + 1).ToString()).Place(new Vector2(0f, 1f), new Vector2(-8f, 10f), new Vector2(34f, 34f));
            UIKit.Label(bar, HollowPowers.Names[i], 24f, UIKit.TextColor).rectTransform.Place(new Vector2(0f, 0f), new Vector2(i * (S + Gap), 0f), new Vector2(S, 30f));
            if (i == 3) for (int k = 0; k < bites.Length; k++) { bites[k] = UIKit.Img(r, UIKit.Circle, Amber, "Bite"); bites[k].rectTransform.Place(new Vector2(1f, 1f), new Vector2(-10f - k * 20f, -10f), new Vector2(15f, 15f)); }
            UIButton b = r.gameObject.AddComponent<UIButton>();
            b.hoverScale = 1.08f;
            b.onClick = () => powers.Use(n);
        }
    }

    static Sprite Icon(int i) {
        return IconRenderer.Custom("devourer power " + i, holder => {
            if (i == 0) { Transform t = EmpressKit.Pivot("Chain", holder, Vector3.zero, new Vector3(0f, 0f, 30f)); ChainProjectile.Model(t); }
            else if (i == 1) {
                for (int k = 0; k < 4; k++) ModelKit.MeshPart(holder, MeshKit.Rock(0.2f - 0.02f * k, 2 + k, 0.3f, 2), new Vector3(0.42f - 0.3f * k, -0.3f + 0.18f * k + 0.05f * k * k, 0f), Vector3.one, Mats.Emissive(new Color(0.5f, 0.3f, 0.16f), new Color(1.5f, 0.6f, 0.15f) * (1f - 0.2f * k)));
            } else if (i == 2) {
                Material m = Mats.Lit(new Color(0.3f, 0.3f, 0.46f), 0.4f);
                ModelKit.MeshPart(holder, DevourerKit.Body(DevourerKit.Part.Fore), new Vector3(0f, 0.95f, 0f), Vector3.one * 0.24f, m);
            } else {
                DevourerKit.Jaws(EmpressKit.Pivot("Jaws", holder, Vector3.zero, new Vector3(0f, 50f, 0f)), 1.15f, out Transform u, out Transform l);
                u.localRotation = Quaternion.Euler(0f, 0f, 34f);
                l.localRotation = Quaternion.Euler(0f, 0f, -34f);
            }
        }, i == 0 ? new Color(0.7f, 0.65f, 0.6f) : i == 1 ? new Color(1f, 0.6f, 0.2f) : i == 2 ? new Color(0.55f, 0.45f, 1f) : new Color(1f, 0.25f, 0.12f), false);
    }

    void Keys(Transform p) {
        RectTransform k = UIKit.Panel(p, UIKit.PanelColor, 18f).Place(new Vector2(0f, 0f), new Vector2(26f, 26f), new Vector2(390f, 150f));
        keys = k.gameObject.AddComponent<CanvasGroup>();
        keysUntil = DevourerSong.Drop + 10f;
        string[,] rows = { { "SPACE / W", "jump" }, { "A   D", "move" }, { "S", "drop down" }, { "SHIFT", "dash through" } };
        for (int i = 0; i < 4; i++) {
            UIKit.Label(k, rows[i, 0], 24f, UIKit.Gold, TextAlignmentOptions.Right).rectTransform.Place(new Vector2(0f, 1f), new Vector2(14f, -12f - i * 32f), new Vector2(150f, 30f));
            UIKit.Label(k, rows[i, 1], 24f, UIKit.TextColor, TextAlignmentOptions.Left, false).rectTransform.Place(new Vector2(0f, 1f), new Vector2(182f, -12f - i * 32f), new Vector2(190f, 30f));
        }
    }

    public void Close() { wanted = 0f; all.blocksRaycasts = false; }

    void Update() {
        float dt = Time.unscaledDeltaTime, now = Time.unscaledTime;
        all.alpha = Mathf.MoveTowards(all.alpha, wanted, dt * 3f);
        if (fight == null || wanted <= 0f) return;
        Commander c = fight.victim.commander;
        float hp = c != null && c.maxHP > 0f ? Mathf.Clamp01((c.dead ? 0f : c.hp) / c.maxHP) : 0f;
        ghost = Mathf.MoveTowards(Mathf.Max(ghost, hp), hp, dt * 0.35f);
        hpFill.sizeDelta = new Vector2(330f * hp, 20f);
        hpGhost.rectTransform.sizeDelta = new Vector2(330f * ghost, 20f);
        hpText.text = Mathf.CeilToInt(c != null && !c.dead ? c.hp : 0f).ToString();
        dashFill.sizeDelta = new Vector2(330f * (1f - Mathf.Clamp01(fight.prey.s.dashWait / CathedralRunner.DashWait)), 8f);
        float left = 1f - Mathf.InverseLerp(HollowFight.Control, DevourerSong.End, fight.song.T);
        bossFill.rectTransform.sizeDelta = new Vector2(916f * left, 10f);
        bossFill.color = Color.Lerp(Amber, new Color(1f, 0.2f, 0.12f), fight.place.fury);
        bossGlow.anchoredPosition = new Vector2(916f * left - 28f, -16f);
        bossGlow.localScale = Vector3.one * (1f + 0.5f * fight.song.Kick);
        boss.localScale = Vector3.one * (1f + 0.012f * fight.song.Kick);
        if (keys != null) keys.alpha = Mathf.MoveTowards(keys.alpha, fight.song.T < keysUntil ? 1f : 0f, dt * 2f);
        for (int i = 0; i < bites.Length; i++) if (bites[i] != null) bites[i].color = i < powers.BitesLeft ? Amber : new Color(1f, 1f, 1f, 0.15f);
        for (int i = 0; i < 4; i++) {
            Slot s = slots[i];
            if (s == null) continue;
            bool ready = powers.Ready(i);
            s.shade.sizeDelta = new Vector2(88f, 88f * powers.Waiting(i));
            s.group.alpha = Mathf.MoveTowards(s.group.alpha, powers.Allowed && !(i == 3 && powers.BitesLeft <= 0) ? 1f : 0.4f, dt * 4f);
            s.pulse = Mathf.MoveTowards(s.pulse, 0f, dt * 2.5f);
            s.glow.color = new Color(1f, 0.72f, 0.32f, ready ? 0.3f + 0.2f * Mathf.Sin(now * 5f) + s.pulse * 0.5f : s.pulse * 0.8f);
            s.frame.color = new Color(1f, 0.9f, 0.7f, ready ? 0.95f : 0.3f);
        }
    }
}
