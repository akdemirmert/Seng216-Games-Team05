using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;

// -portraits <folder>: writes the cut-out picture of every class as a PNG, tries the select screen's choice, and quits.
public class PortraitSheet : MonoBehaviour {
    static string dir;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() {
        string[] args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-portraits");
        if (at < 0 || at + 1 >= args.Length || dir != null) return;
        dir = args[at + 1];
        Directory.CreateDirectory(dir);
        DontDestroyOnLoad(new GameObject("[PortraitSheet]").AddComponent<PortraitSheet>().gameObject);
    }

    IEnumerator Start() {
        yield return new WaitForSecondsRealtime(2f);
        foreach (HeroClass c in Enum.GetValues(typeof(HeroClass))) {
            Sprite s = IconRenderer.Cutout(c);
            if (s != null) File.WriteAllBytes(Path.Combine(dir, c + ".png"), s.texture.EncodeToPNG());
            yield return null;
        }
        Canvas canvas = UIKit.CreateCanvas(transform, "Sheet", 900);
        UIKit.Img(canvas.transform, null, new Color(0.35f, 0.5f, 0.7f), "Back").rectTransform.Fill();
        int at = 0;
        foreach (HeroClass c in Enum.GetValues(typeof(HeroClass))) {
            RectTransform t = HudPortrait.Create(canvas.transform, c, at % 2 == 0 ? new Color(0.25f, 0.55f, 1f) : new Color(0.95f, 0.32f, 0.3f));
            t.Place(new Vector2(0f, 1f), new Vector2(100f + at % 5 * 360f, -60f - at / 5 * 340f), new Vector2(HudPortrait.Size, HudPortrait.Size));
            t.pivot = new Vector2(0f, 1f);
            t.localScale = Vector3.one * 2.4f;
            at++;
        }
        yield return Photo("sheet");
        Destroy(canvas.gameObject);
        yield return Pick("duel", new[] { 2, 5 });
        yield return Pick("class", new[] { 3 });
        HeroClass[] pairs = { HeroClass.Soldier, HeroClass.Wizard, HeroClass.God, HeroClass.Vampire, HeroClass.Alien, HeroClass.Dali, HeroClass.Lich, HeroClass.Gambler,
                              HeroClass.Candidate, HeroClass.Empress, HeroClass.Musician, HeroClass.Devourer, HeroClass.DeathEmpress, HeroClass.Professor };
        for (int i = 0; i < pairs.Length; i += 2) {
            GameSession.Mode = GameMode.Duel;
            GameSession.Duel = new DuelOptions { p1Class = pairs[i], p2Class = pairs[i + 1], p2Controller = ControllerType.Bot, botDifficulty = 1, theme = ArenaTheme.Meadow, night = false, wind = false, seed = 12, firstTeam = 0 };
            yield return Battle("battle" + i / 2);
        }
        for (int i = 0; i < LevelDefs.Levels.Length; i++) {                      // a level with a crowd: the narrow cards
            if (LevelDefs.Levels[i].enemies.Length < 3) continue;
            GameSession.Mode = GameMode.Campaign;
            GameSession.LevelIndex = i;
            yield return Battle("crowd");
            break;
        }
        Application.Quit();
    }

    // One battle as it stands at the first aim, everyone a little hurt and slowed, so the cards show all they can.
    IEnumerator Battle(string name) {
        SceneFader.Load(GameSession.BattleScene);
        yield return new WaitForSecondsRealtime(3f);
        for (float t = 0f; t < 40f && (BattleManager.I == null || BattleManager.I.State != BattleState.Aiming); t += 0.5f) yield return new WaitForSecondsRealtime(0.5f);
        foreach (Fortress f in BattleManager.I.fortresses) {
            f.commander.hp = f.commander.maxHP * 0.62f;
            f.launchSpeedScale = 0.6f;
        }
        foreach (TurnEffect e in TurnEffect.All) if (e.StatusMeter >= 0f) e.GetType().GetField("votes", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.SetValue(e, 56f);
        foreach (TurnEffect e in TurnEffect.All) if (e is DevourerHunger) typeof(DevourerHunger).GetField("meals", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(e, 2.4f);
        yield return new WaitForSecondsRealtime(2.5f);
        yield return Photo(name);
    }

    static IEnumerator Photo(string name) {
        yield return new WaitForEndOfFrame();
        Texture2D t = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(dir, "_" + name + ".png"), t.EncodeToPNG());
        Destroy(t);
    }

    // Chooses a fighter for each side and runs the mouse over the others right after it: the choice has to stay.
    IEnumerator Pick(string panel, int[] choice) {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        FindAnyObjectByType<MainMenuUI>().Show(panel);
        yield return new WaitForSecondsRealtime(1.5f);
        MenuFighterPage page = FindAnyObjectByType<MenuFighterPage>();
        Type type = typeof(MenuFighterPage);
        MethodInfo point = type.GetMethod("Point", Any, null, new[] { typeof(int), typeof(int), typeof(bool) }, null), choose = type.GetMethod("Choose", Any);
        for (int side = 0; side < choice.Length; side++) {
            choose.Invoke(page, new object[] { choice[side] });
            if (side == choice.Length - 1)
                for (int i = 0; i < 6; i++) { point.Invoke(page, new object[] { side, (choice[side] + 1 + i) % Classes.Playable, false }); yield return new WaitForSecondsRealtime(0.1f); }
            object corner = ((Array)type.GetField("corners", Any).GetValue(page)).GetValue(side);
            int shown = (int)corner.GetType().GetField("cursor", Any).GetValue(corner);
            Debug.Log("[Pick] " + panel + " side " + (side + 1) + ": chose " + (HeroClass)choice[side] + ", shown " + (HeroClass)shown + (shown == choice[side] ? " OK" : " WRONG"));
            yield return new WaitForSecondsRealtime(1f);
        }
    }
}
