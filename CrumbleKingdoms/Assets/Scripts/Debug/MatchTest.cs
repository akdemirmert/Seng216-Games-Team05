using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// -match <class> <rival> <F|button> <side 0/1> <folder>: he transforms on his first turn, by the key or by a click on the button; bots play the scene and the rest of
// the battle to its end. Writes match.txt, photographs, and the small one who runs in the scene from close by.
public class MatchTest : MonoBehaviour {
    static string dir, how;
    static HeroClass me, rival;
    static int side, errors;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() {
        string[] args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-match");
        if (at < 0 || at + 5 >= args.Length || dir != null) return;
        me = Enum.Parse<HeroClass>(args[at + 1]);
        rival = Enum.Parse<HeroClass>(args[at + 2]);
        how = args[at + 3];
        side = int.Parse(args[at + 4]);
        dir = args[at + 5];
        Directory.CreateDirectory(dir);
        Application.runInBackground = true;
        SaveData.Disabled = true;
        Application.logMessageReceived += (m, s, t) => { if (t == LogType.Error || t == LogType.Exception) { errors++; Note("ERROR " + m + " " + s.Split('\n')[0]); } };
        DontDestroyOnLoad(new GameObject("[MatchTest]").AddComponent<MatchTest>().gameObject);
    }

    static void Note(string s) { File.AppendAllText(Path.Combine(dir, "match.txt"), s + "\n"); }
    static IEnumerator Until(Func<bool> done, float limit) { for (float t = 0f; t < limit && !done(); t += Time.unscaledDeltaTime) yield return null; }
    static BattleManager Bm => BattleManager.I;
    static bool Mine => Bm != null && Bm.State == BattleState.Aiming && Bm.Human.Active != null && Bm.Current == Bm.fortresses[side];

    static string State() {
        string s = "turn " + Bm.Turn + ", " + Bm.State;
        foreach (Fortress f in Bm.fortresses) s += " | " + f.HeroClass + " hp " + f.commander.hp.ToString("0") + (f.CommanderAlive ? "" : " dead") + ", walls " + (f.Integrity * 100f).ToString("0") + "%";
        return s;
    }

    static IEnumerator Photo(string name) {
        yield return new WaitForEndOfFrame();
        Texture2D t = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(dir, name + ".jpg"), t.EncodeToJPG(80));
        Destroy(t);
    }

    // The one who runs: a figure that belongs to no fortress.
    static IEnumerator Runner(string name) {
        Transform who = null;
        foreach (CommanderRig r in FindObjectsByType<CommanderRig>()) if (Bm.fortresses.TrueForAll(f => f.commander == null || f.commander.rig != r) && r.GetComponentInChildren<Renderer>() != null) who = r.transform;
        Camera main = Camera.main;
        if (who == null || main == null) yield break;
        Vector3 at = who.position + Vector3.up * 0.9f, from = main.transform.position;
        if (Vector3.Dot(at - from, main.transform.forward) < 1f) yield break;
        Camera c = new GameObject("Near").AddComponent<Camera>();
        RenderTexture rt = new RenderTexture(300, 300, 24);
        c.CopyFrom(main);
        c.targetTexture = rt;
        c.transform.SetPositionAndRotation(from, main.orthographic ? main.transform.rotation : Quaternion.LookRotation(at - from));
        if (main.orthographic) { c.orthographicSize = 1.8f; c.transform.position = at - main.transform.forward * 40f; }
        else c.fieldOfView = 2f * Mathf.Rad2Deg * Mathf.Atan(1.8f / Vector3.Distance(at, from));
        yield return new WaitForEndOfFrame();
        RenderTexture.active = rt;
        Texture2D t = new Texture2D(300, 300, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0f, 0f, 300f, 300f), 0, 0);
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(dir, "near_" + name + ".jpg"), t.EncodeToJPG(85));
        c.targetTexture = null;
        Destroy(t);
        Destroy(c.gameObject);
        Destroy(rt);
    }

    static IEnumerator Click() {
        UIButton button = null;
        foreach (UIButton b in FindObjectsByType<UIButton>()) if (b.label != null && b.label.text.StartsWith("TRANSFORM")) button = b;
        if (button == null) { Note("BUTTON MISSING"); yield break; }
        Mouse mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
        if (!mouse.enabled) InputSystem.EnableDevice(mouse);
        RectTransform rt = (RectTransform)button.transform;
        Vector2 at = RectTransformUtility.WorldToScreenPoint(null, rt.TransformPoint(rt.rect.center));
        for (int step = 0; step < 3; step++) for (int i = 0; i < 6; i++) { InputSystem.QueueStateEvent(mouse, new MouseState { position = at }.WithButton(MouseButton.Left, step == 1)); yield return null; }
    }

    static IEnumerator Key_F() {
        Keyboard k = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
        if (!k.enabled) InputSystem.EnableDevice(k);
        InputSystem.QueueStateEvent(k, new KeyboardState(Key.F));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(k, new KeyboardState());
    }

    IEnumerator Start() {
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        yield return new WaitForSecondsRealtime(2.5f);
        GameSession.Mode = GameMode.Duel;
        GameSession.Duel = new DuelOptions { p1Class = side == 0 ? me : rival, p2Class = side == 0 ? rival : me, p2Controller = side == 0 ? ControllerType.Bot : ControllerType.Human, botDifficulty = 2, theme = ArenaTheme.Meadow, night = false, wind = true, seed = 12, firstTeam = side };
        SceneFader.Load(GameSession.BattleScene);
        yield return new WaitForSecondsRealtime(2f);
        yield return Until(() => Bm != null && Bm.State == BattleState.Intro, 10f);
        Bm.SkipIntro();
        yield return Until(() => Mine, 45f);
        yield return new WaitForSecondsRealtime(1.2f);
        Note(me + " against " + rival + ", " + how + ", side " + side + ": " + State());
        yield return Photo("0_before");
        float pressed = Time.realtimeSinceStartup;
        for (int i = 0; i < 4 && !QuickTransform.Called && !BattleHUD.Cinematic; i++) {
            if (i > 0) Note("pressed again");
            if (how == "F") yield return Key_F(); else yield return Click();
            yield return new WaitForSecondsRealtime(0.3f);
        }
        if (!QuickTransform.Called && !BattleHUD.Cinematic) Note("NOTHING HAPPENED by " + how);
        GameSession.AutoPlay = true;
        yield return Until(() => BattleHUD.Cinematic, 15f);
        float start = Time.realtimeSinceStartup;
        Note(BattleHUD.Cinematic ? "scene on after " + (start - pressed).ToString("0.0") + " s" : "SCENE NEVER CAME");
        while (BattleHUD.Cinematic && Time.realtimeSinceStartup - start < 200f) {
            string at = (Time.realtimeSinceStartup - start).ToString("000.0").Replace(',', '.');
            yield return Photo("1_scene_" + at);
            yield return Runner(at);
            yield return new WaitForSecondsRealtime(0.8f);
        }
        Note((BattleHUD.Cinematic ? "SCENE STUCK" : "scene over") + " after " + (Time.realtimeSinceStartup - start).ToString("0") + " s: " + State());
        for (int i = 0; i < 6 && Bm.State != BattleState.Finished; i++) { yield return Photo("2_after_" + i); yield return new WaitForSecondsRealtime(1.2f); }
        TimeFX.Speed = 3f;
        float began = Time.realtimeSinceStartup, moved = began;
        int turn = Bm.Turn, photos = 0;
        while (Bm.State != BattleState.Finished && Time.realtimeSinceStartup - began < 200f) {
            if (Bm.Turn != turn) { turn = Bm.Turn; moved = Time.realtimeSinceStartup; if (turn % 2 == 0 && photos < 30) { yield return new WaitForSecondsRealtime(0.9f); yield return Photo("3_turn_" + turn.ToString("00")); photos++; } }
            if (Time.realtimeSinceStartup - moved > 60f) { Note("NO NEW TURN for a minute: " + State()); break; }
            yield return null;
        }
        TimeFX.Speed = 1f;
        Note((Bm.State == BattleState.Finished ? "finished" : "NOT FINISHED") + " after " + (Time.realtimeSinceStartup - began).ToString("0") + " s: " + State() + ", winner " + (Bm.Winner != null ? Bm.Winner.fortresses[0].HeroClass.ToString() : "-"));
        yield return new WaitForSecondsRealtime(4f);
        yield return Photo("4_result");
        Note("done, errors " + errors);
        Application.Quit();
    }
}
