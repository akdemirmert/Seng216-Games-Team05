using System;
using System.Collections;
using System.IO;
using UnityEngine;

// -menu pages|road|battle <folder>: photographs the menu's pages, every stop of the campaign road, and the way into a battle
// with its interface.
public class MenuTest : MonoBehaviour {
    static string what, dir;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() {
        string[] args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-menu");
        if (at < 0 || at + 2 >= args.Length || dir != null) return;
        what = args[at + 1];
        dir = args[at + 2];
        Directory.CreateDirectory(dir);
        Application.runInBackground = true;
        DontDestroyOnLoad(new GameObject("[MenuTest]").AddComponent<MenuTest>().gameObject);
    }

    static IEnumerator Photo(string name) {
        yield return new WaitForEndOfFrame();
        Texture2D t = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(dir, name + ".png"), t.EncodeToPNG());
        Destroy(t);
    }

    static UIButton Find(string name) { foreach (UIButton b in FindObjectsByType<UIButton>()) if (b.name == name) return b; return null; }
    static IEnumerator Until(Func<bool> done, float limit) { for (float t = 0f; t < limit && !done(); t += Time.unscaledDeltaTime) yield return null; }

    IEnumerator Start() {
        yield return new WaitForSecondsRealtime(1.5f);
        MainMenuUI ui = FindAnyObjectByType<MainMenuUI>();
        HeroClass was = SaveData.LastClass;
        if (what == "pages") {
            yield return Photo("title");
            Find("Button Duel  (1 v 1)").OnPointerEnter(new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current));
            Crumbs.Burst(new Vector2(Screen.width * 0.2f, Screen.height * 0.42f), UIKit.Secondary, 80f, 14);
            yield return new WaitForSecondsRealtime(0.16f);
            yield return Photo("title_hover");
            ui.Show("howto");
            yield return new WaitForSecondsRealtime(0.7f);
            yield return Photo("howto_way");
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Photo("howto");
            ui.Show("settings");
            yield return new WaitForSecondsRealtime(2.2f);
            yield return Photo("settings");
            ui.Show("class");
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Photo("class");
            ui.Show("duel");
            yield return new WaitForSecondsRealtime(1f);
            MenuFighterPage page = FindAnyObjectByType<MenuFighterPage>();
            var choose = typeof(MenuFighterPage).GetMethod("Choose", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            choose.Invoke(page, new object[] { 6 });
            yield return new WaitForSecondsRealtime(1f);
            choose.Invoke(page, new object[] { 9 });
            yield return new WaitForSecondsRealtime(2.2f);
            yield return Photo("arena");
            float worst = 0f, sum = 0f;
            int n = 0;
            ui.Show("title");
            yield return new WaitForSecondsRealtime(2f);
            for (; sum < 3f; n++) { yield return null; sum += Time.unscaledDeltaTime; worst = Mathf.Max(worst, Time.unscaledDeltaTime); }
            Debug.Log("[Menu] title: " + (n / sum).ToString("0") + " fps, slowest frame " + (worst * 1000f).ToString("0") + " ms");
        } else if (what == "road") {
            ui.Show("levels");
            yield return new WaitForSecondsRealtime(2.2f);
            for (int i = 0; i < LevelDefs.Count; i++) {
                Find("Level " + (i + 1)).onHover();
                yield return new WaitForSecondsRealtime(2.1f);
                yield return Photo("road" + (i + 1).ToString("00"));
            }
        } else {
            ui.Show("levels");
            yield return new WaitForSecondsRealtime(2.2f);
            ui.SelectedClass = HeroClass.Lich;
            Find("Level 1").onHover();
            yield return new WaitForSecondsRealtime(1.8f);
            Find("Level 1").onClick();
            for (int i = 0; i < 14; i++) { yield return Photo("fall" + i.ToString("00")); yield return new WaitForSecondsRealtime(0.1f); }
            yield return Until(() => BattleManager.I != null && BattleManager.I.State == BattleState.Intro, 20f);
            yield return new WaitForSecondsRealtime(0.7f);
            yield return Photo("intro");
            BattleManager.I.SkipIntro();
            BattleManager bm = BattleManager.I;
            yield return Until(() => bm.State == BattleState.TurnStart, 20f);
            for (int i = 0; i < 4; i++) { yield return Photo("turn" + i); yield return new WaitForSecondsRealtime(0.07f); }
            yield return Until(() => bm.State == BattleState.Aiming && bm.Human.Active != null, 30f);
            bm.Human.SimulateAim(48f, 0.97f);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Photo("aim");
            bm.fortresses[0].commander.ApplyDamage(new DamageInfo(35f, DamageType.Explosion, bm.fortresses[0].commander.AimPoint, bm.fortresses[1]));
            yield return new WaitForSecondsRealtime(0.18f);
            yield return Photo("hurt");
            UIButton pause = null;
            foreach (UIButton b in FindObjectsByType<UIButton>()) if (b.transform.Find("Slab/Icon") != null) pause = b;
            Debug.Log("[Menu] pause button " + (pause != null));
            if (pause != null) pause.onClick();
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Photo("pause");
            Find("Button Resume").onClick();
            yield return new WaitForSecondsRealtime(0.8f);
            foreach (Fortress f in bm.fortresses.ToArray())
                if (f != bm.fortresses[0]) f.commander.ApplyDamage(new DamageInfo(999f, DamageType.Explosion, f.commander.AimPoint, bm.fortresses[0]));
            bm.Human.SimulateAim(48f, 0.6f);
            bm.Human.SimulateFire();
            yield return Until(() => bm.State == BattleState.Finished, 40f);
            yield return new WaitForSecondsRealtime(4f);
            yield return Photo("result");
            Debug.Log("[Menu] battle " + bm.State + ", won " + bm.PlayerWon);
            UIButton home = Find("Button Main Menu") ?? Find("Button Menu");
            Debug.Log("[Menu] way home " + (home != null));
            if (home != null) home.onClick();
            yield return Until(() => FindAnyObjectByType<MainMenuUI>() != null, 15f);
            yield return new WaitForSecondsRealtime(3f);
            yield return Photo("home");
        }
        SaveData.LastClass = was;
        Debug.Log("[Menu] done");
        Application.Quit();
    }
}
