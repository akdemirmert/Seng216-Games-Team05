using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// -quick: presses F (or, for the Devourer, the button with the mouse) in four battles (each one who transforms as the player, then a transforming rival) and logs how soon the
// scene is on, what came out of it and whose turn it is afterwards.
public class QuickTest : MonoBehaviour {
    static bool on;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() {
        if (on || Array.IndexOf(Environment.GetCommandLineArgs(), "-quick") < 0) return;
        on = true;
        DontDestroyOnLoad(new GameObject("[QuickTest]").AddComponent<QuickTest>().gameObject);
    }

    IEnumerator Start() {
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        yield return new WaitForSecondsRealtime(2f);
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hands") >= 0) {      // -quick -hands: two people at one keyboard, do all keys work in the scene and after it?
            string[] args = Environment.GetCommandLineArgs();
            int only = Array.IndexOf(args, "-hands") + 1, i = 0;                     // -hands 0..5: just that one
            only = only < args.Length && int.TryParse(args[only], out int which) ? which : -1;
            foreach (bool byF in new[] { true, false }) foreach (HeroClass c in new[] { HeroClass.Musician, HeroClass.Devourer, HeroClass.Empress }) if (i++ == only || only < 0) yield return Hands(c, byF);
            // 6.. the opening skipped with Space or the mouse, two who both transform, the rival transformed on somebody's turn
            if (only == 6) yield return Hands(HeroClass.Musician, true, HeroClass.Musician, 1);
            if (only == 7) yield return Hands(HeroClass.Devourer, true, HeroClass.Musician, 1);
            if (only == 8) yield return Hands(HeroClass.Musician, true, HeroClass.Devourer, 2);
            if (only == 9) yield return Hands(HeroClass.Empress, true, HeroClass.Devourer, 1);
            Application.Quit();
            yield break;
        }
        string[] a = Environment.GetCommandLineArgs();                                 // -quick Professor: just him, on either side
        int at = Array.IndexOf(a, "-quick") + 1;
        if (at < a.Length && Enum.TryParse(a[at], out HeroClass one)) {
            yield return Try(one, HeroClass.Soldier);
            yield return Try(HeroClass.Soldier, one);
            Application.Quit();
            yield break;
        }
        yield return Try(HeroClass.Empress, HeroClass.Soldier);
        yield return Try(HeroClass.Soldier, HeroClass.Empress);
        yield return Try(HeroClass.Musician, HeroClass.Soldier);
        yield return Try(HeroClass.Devourer, HeroClass.Soldier);
        Application.Quit();
    }

    IEnumerator Try(HeroClass me, HeroClass rival) {
        GameSession.Mode = GameMode.Duel;
        GameSession.Duel = new DuelOptions { p1Class = me, p2Class = rival, p2Controller = ControllerType.Bot, botDifficulty = 1, theme = ArenaTheme.Meadow, night = false, wind = false, seed = 12, firstTeam = 0 };
        SceneFader.Load(GameSession.BattleScene);
        yield return new WaitForSecondsRealtime(3f);
        yield return Until(() => BattleManager.I != null && BattleManager.I.State == BattleState.Aiming && BattleManager.I.Human.Active != null, 40f);
        yield return new WaitForSecondsRealtime(1f);
        BattleManager bm = BattleManager.I;
        foreach (Fortress f in bm.fortresses) if (f.HeroClass == HeroClass.Soldier) f.commander.hp = f.commander.maxHP = 900f;      // has to live through it
        int turn = bm.Turn;
        Keyboard k = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
        if (!k.enabled) InputSystem.EnableDevice(k);
        UIButton button = null;
        foreach (UIButton b in FindObjectsByType<UIButton>()) if (b.label != null && b.label.text.StartsWith("TRANSFORM")) button = b;
        Debug.Log("[Quick] " + me + " against " + rival + ": button " + (button != null ? button.label.text : "MISSING"));
        yield return new WaitForEndOfFrame();
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        System.IO.File.WriteAllBytes("D:/ClaudeData/tmp/portre/quick_" + me + ".png", shot.EncodeToPNG());
        Destroy(shot);
        float from = Time.realtimeSinceStartup;
        if (me == HeroClass.Devourer && button != null) {
            Mouse mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
            if (!mouse.enabled) InputSystem.EnableDevice(mouse);
            Vector2 at = RectTransformUtility.WorldToScreenPoint(null, ((RectTransform)button.transform).TransformPoint(((RectTransform)button.transform).rect.center));
            for (int step = 0; step < 3; step++) {          // there, down, up
                for (int i = 0; i < 6; i++) { InputSystem.QueueStateEvent(mouse, new MouseState { position = at }.WithButton(MouseButton.Left, step == 1)); yield return null; }
            }
        } else {
            InputSystem.QueueStateEvent(k, new KeyboardState(Key.F));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(k, new KeyboardState());
        }
        yield return Until(() => BattleHUD.Cinematic, 10f);
        string line = "[Quick] " + me + " against " + rival + ": scene " + (BattleHUD.Cinematic ? "on after " + (Time.realtimeSinceStartup - from).ToString("0.0") + " s" : "NEVER CAME");
        yield return Until(() => bm.State == BattleState.Finished || !BattleHUD.Cinematic && bm.State == BattleState.Aiming, 150f);
        Debug.Log(line + ", over after " + (Time.realtimeSinceStartup - from).ToString("0") + " s, now " + bm.State + ", turn " + turn + " -> " + bm.Turn + " of " + (bm.Current != null ? bm.Current.HeroClass.ToString() : "-") +
                  ", classes " + bm.fortresses[0].HeroClass + " / " + bm.fortresses[1].HeroClass + ", alive " + bm.fortresses[0].CommanderAlive + " / " + bm.fortresses[1].CommanderAlive + ", can aim " + (bm.Human.Active != null) + ", button " + (QuickTransform.Who(bm) == null ? "gone" : "still there"));
    }

    Keyboard k;
    IEnumerator Tap(Key key, int frames = 3) {
        InputSystem.QueueStateEvent(k, new KeyboardState(key));
        for (int i = 0; i < frames; i++) yield return null;
        InputSystem.QueueStateEvent(k, new KeyboardState());
        for (int i = 0; i < 3; i++) yield return null;
    }

    IEnumerator Hands(HeroClass c, bool byF, HeroClass rival = HeroClass.Soldier, int skip = 0) {
        string log = "[Hands] " + c + " against " + rival + (byF ? " by F" : " the usual way") + (skip == 1 ? ", skipped with Space" : skip == 2 ? ", skipped with the mouse" : "");
        GameSession.Mode = GameMode.Duel;
        GameSession.Duel = new DuelOptions { p1Class = c, p2Class = rival, p2Controller = ControllerType.Human, theme = ArenaTheme.Meadow, night = false, wind = false, seed = 12, firstTeam = byF ? 0 : 1 };
        SceneFader.Load(GameSession.BattleScene);
        yield return new WaitForSecondsRealtime(3f);
        yield return Until(() => BattleManager.I != null && BattleManager.I.State == BattleState.Aiming && BattleManager.I.Human.Active != null, 40f);
        yield return new WaitForSecondsRealtime(2.5f);
        BattleManager bm = BattleManager.I;
        bm.fortresses[1].commander.hp = bm.fortresses[1].commander.maxHP = 900f;
        k = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
        if (!k.enabled) InputSystem.EnableDevice(k);
        if (byF) yield return Tap(Key.F);
        else {                                                  // the rival's throw ends, then it comes by itself
            if (c == HeroClass.Musician) for (int i = 0; i < 3; i++) MusicBook.Of(bm.fortresses[0]).BurnOne();
            else if (c == HeroClass.Devourer) DevourerHunger.Of(bm.fortresses[0]).Fill();
            else bm.fortresses[0].commander.Die("test");
            bm.Human.SelectSlot(0); bm.Human.SimulateAim(45f, 0f); bm.Human.SimulateFire();
        }
        yield return Until(() => BattleHUD.Cinematic, 15f);
        if (skip > 0) {
            for (int n = 0; n < 5; n++) {
                yield return new WaitForSecondsRealtime(0.8f);
                if (skip == 1) yield return Tap(Key.Space);
                else {
                    Mouse mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
                    if (!mouse.enabled) InputSystem.EnableDevice(mouse);
                    Vector2 at = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
                    for (int step = 0; step < 3; step++) for (int i = 0; i < 3; i++) { InputSystem.QueueStateEvent(mouse, new MouseState { position = at }.WithButton(MouseButton.Left, step == 1)); yield return null; }
                }
            }
        }
        if (c == HeroClass.Musician) {
            yield return Until(() => FindAnyObjectByType<CathedralPowers>() != null && FindAnyObjectByType<CathedralPowers>().Allowed, 60f);
            CathedralPowers p = FindAnyObjectByType<CathedralPowers>();
            CathedralRun run = FindAnyObjectByType<CathedralRun>();
            int cast = 0;
            p.Cast += x => cast++;
            for (int i = 0; i < 4; i++) yield return Tap(Key.Digit1 + i);
            float y = run.runner.s.y, high = y;
            yield return Until(() => run.runner.s.grounded, 2f);
            InputSystem.QueueStateEvent(k, new KeyboardState(Key.Space));
            for (int i = 0; i < 25; i++) { yield return null; high = Mathf.Max(high, run.runner.s.y); }
            InputSystem.QueueStateEvent(k, new KeyboardState());
            log += ": master's casts " + cast + "/4, runner jumps " + (high > y + 0.5f) + ", humans " + run.master.IsHuman + "/" + run.runner.Human;
        } else if (c == HeroClass.Devourer) {
            yield return Until(() => FindAnyObjectByType<HollowPowers>() != null && FindAnyObjectByType<HollowPowers>().Allowed, 60f);
            HollowPowers p = FindAnyObjectByType<HollowPowers>();
            HollowFight fight = FindAnyObjectByType<HollowFight>();
            int cast = 0;
            for (int i = 0; i < 4; i++) { bool ready = p.Ready(i); yield return Tap(Key.Digit1 + i); if (ready && !p.Ready(i)) cast++; }
            float y = fight.prey.s.y, high = y;
            InputSystem.QueueStateEvent(k, new KeyboardState(Key.Space));
            for (int i = 0; i < 25; i++) { yield return null; high = Mathf.Max(high, fight.prey.s.y); }
            InputSystem.QueueStateEvent(k, new KeyboardState());
            log += ": master's casts " + cast + "/4, prey jumps " + (high > y + 0.5f) + ", humans " + fight.master.IsHuman + "/" + fight.prey.Human;
        }
        SongClock song = c == HeroClass.Empress ? null : FindAnyObjectByType<SongClock>();
        int frames = 0, still = 0;
        for (float t = 0f; song != null && t < 5f; t += Time.unscaledDeltaTime) { frames++; if (song.Dt <= 0f) still++; yield return null; }
        if (frames > 0) log += ", the clock stood still in " + still + " of " + frames + " frames";
        for (int player = 0; player < 2; player++) {             // and back in the arena, one turn each
            yield return Until(() => bm.State == BattleState.Finished || !BattleHUD.Cinematic && bm.State == BattleState.Aiming && bm.Human.Active != null, 150f);
            if (bm.Human.Active == null) { log += "; no turn (" + bm.State + ")"; break; }
            yield return new WaitForSecondsRealtime(2.5f);
            Fortress a = bm.Human.Active;
            string works = "";
            for (int i = 3; i >= 0; i--) { bool ready = a.IsReady(i); yield return Tap(Key.Digit1 + i); works += ready ? (a.selectedSlot == i ? "+" : "NO") : "-"; }
            for (int i = 0; i < 4 && a.SelectedWeapon.selfCast; i++) if (a.IsReady(i) && !a.Weapon(i).selfCast) yield return Tap(Key.Digit1 + i);
            if (!a.SelectedWeapon.selfCast) { yield return Tap(Key.UpArrow, 20); works += bm.Human.HasAim ? " aim+" : " aim NO"; }
            yield return Tap(Key.Space);
            yield return new WaitForSecondsRealtime(0.4f);
            log += "; " + a.DisplayName + " (" + a.HeroClass + ") slots " + works + ", fires " + (bm.State != BattleState.Aiming || bm.Human.Active != a);
        }
        Debug.Log(log);
    }

    static IEnumerator Until(Func<bool> done, float limit) { for (float t = 0f; t < limit && !done(); t += Time.unscaledDeltaTime) yield return null; }
}
