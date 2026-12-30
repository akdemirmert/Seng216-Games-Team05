using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// -deimos look|weapons|act|scene|fall|keys <folder>: photographs Deimos in the arena (whole, close, nearly at half his health), each of his weapons (and writes down
// what every throw did), his act on the select screen, and the scene in which he breaks the world, with every power of the giant against a bot
// (fall: started with the button of the battle screen, against a person who does nothing; keys: the same with both of them on the keyboard).
public class DeimosTest : MonoBehaviour {
    static string what, dir;
    static int errors;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() {
        string[] args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-deimos");
        if (at < 0 || at + 2 >= args.Length || dir != null) return;
        what = args[at + 1];
        second = what == "scene2";                             // the scene from the other side, played by bots
        if (second) what = "scene";
        dir = args[at + 2];
        Directory.CreateDirectory(dir);
        Application.runInBackground = true;
        Application.logMessageReceived += (m, s, t) => { if (t == LogType.Error || t == LogType.Exception) { errors++; Note("ERROR " + m + " " + s.Split('\n')[0]); } };
        DontDestroyOnLoad(new GameObject("[DeimosTest]").AddComponent<DeimosTest>().gameObject);
    }

    static void Note(string s) { File.AppendAllText(Path.Combine(dir, what + ".txt"), s + "\n"); }

    static IEnumerator Photo(string name) {
        yield return new WaitForEndOfFrame();
        Texture2D t = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(dir, what + "_" + name + ".jpg"), t.EncodeToJPG(85));
        Destroy(t);
    }

    static IEnumerator Until(Func<bool> done, float limit) { for (float t = 0f; t < limit && !done(); t += Time.unscaledDeltaTime) yield return null; }
    static BattleManager Bm => BattleManager.I;
    static bool second;
    static int Me => second || what == "right" ? 1 : 0;                // the job "right" is "weapons" from the other side

    IEnumerator Battle(HeroClass rival, ControllerType who = ControllerType.Human) {
        GameSession.Mode = GameMode.Duel;
        GameSession.Duel = new DuelOptions { p1Class = Me == 0 ? HeroClass.Deimos : rival, p2Class = Me == 0 ? rival : HeroClass.Deimos, p2Controller = who, botDifficulty = 2, theme = ArenaTheme.Meadow, night = false, wind = false, seed = 12, firstTeam = Me };
        SceneFader.Load(GameSession.BattleScene);
        yield return new WaitForSecondsRealtime(2f);
        yield return Until(() => Bm != null && Bm.State == BattleState.Intro, 10f);
        Bm.SkipIntro();
        yield return Turn(Me);
    }

    static IEnumerator Turn(int side) {
        yield return Until(() => Bm.State == BattleState.Aiming && Bm.Human.Active != null && Bm.Current == Bm.fortresses[side], 45f);
        yield return new WaitForSecondsRealtime(0.6f);
    }

    static string State() {
        string s = "";
        foreach (Fortress f in Bm.fortresses) s += f.HeroClass + " hp " + f.commander.hp.ToString("0") + " walls " + (f.Integrity * 100f).ToString("0") + "% | ";
        return s;
    }

    IEnumerator Close(Vector3 at, float far, string name) {
        BattleCamera.I.enabled = false;
        for (int k = 0; k < 2; k++) {
            Quaternion q = Quaternion.Euler(3f, k == 0 ? 0f : -32f, 0f);
            Camera.main.transform.SetPositionAndRotation(at - q * Vector3.forward * far, q);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Photo(name + k);
        }
        BattleCamera.I.enabled = true;
    }

    // One throw of his at the enemy's walls (always the same spot), and the rival's empty turn after it.
    IEnumerator Use(int slot, string name) {
        Fortress f = Bm.Current, foe = Bm.fortresses[1 - Me];
        f.cooldowns[slot] = 0;
        WeaponDef def = f.Weapon(slot);
        Bm.Human.SelectSlot(slot);
        if (def.selfCast) Bm.Human.SimulateAim(45f, 0.5f);
        else {
            Bounds b = foe.GetBounds();
            Ballistics.Solve(f.LaunchOrigin, new Vector3(Me == 0 ? b.min.x + 0.3f : b.max.x - 0.3f, Mathf.Lerp(b.min.y, b.max.y, 0.45f), 0f), def, 0f, false, out Vector3 v);
            Bm.Human.SimulateAim(Ballistics.AngleOf(v, f.Facing), Mathf.InverseLerp(def.minSpeed, def.maxSpeed, v.magnitude));
        }
        string before = State();
        Bm.Human.SimulateFire();
        for (int i = 0; i < 16; i++) { yield return new WaitForSecondsRealtime(0.2f); yield return Photo(name + "_" + i.ToString("00")); }
        yield return Until(() => Bm.State != BattleState.Resolving, 25f);
        Note(name + ": " + before + "  ->  " + State());
        yield return Turn(1 - Me);
        Bm.Human.SelectSlot(1);
        Bm.Human.SimulateAim(50f, 1f);                       // far over everything
        Bm.Human.SimulateFire();
        yield return Turn(Me);
    }

    float pressed, said, said2, said3, eyeWas, seen;

    // One hand climbs (towards the next piece above him), the other one uses the powers.
    void Press(ClimbFight fight, float t) {
        if (t > said) { said = t + 2f; Note(t.ToString("0.0") + " s: x " + fight.prey.s.x.ToString("0.0") + ", feet " + fight.prey.s.y.ToString("0.0") + ", lava " + ClimbPlace.Lava(t).ToString("0.0") + ", hp " + Bm.fortresses[1].commander.hp.ToString("0") + ", threats " + fight.threats.Count); }
        Climber p = fight.prey;
        ClimbPlace.Slab next = null;
        foreach (ClimbPlace.Slab c in fight.place.slabs) if (c.At(t) && c.y > p.s.y + (p.s.grounded ? 0.6f : -0.3f) && c.y < p.s.y + 2.5f && (next == null || Mathf.Abs(c.Middle - p.s.x) < Mathf.Abs(next.Middle - p.s.x))) next = c;
        System.Collections.Generic.List<Key> down = new System.Collections.Generic.List<Key>();
        if (next != null && Mathf.Abs(next.Middle - p.s.x) > 0.4f) down.Add(next.Middle < p.s.x ? Key.A : Key.D);
        if (p.s.grounded && t > pressed + 0.42f && next != null && Mathf.Max(next.x0 - p.s.x, p.s.x - next.x1) < 3f) pressed = t;
        if (t < pressed + 0.36f) down.Add(Key.Space);
        if (Mathf.Repeat(t, 0.5f) < 0.1f) down.Add(Key.Digit1 + (int)(t * 0.7f) % 4);
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(down.ToArray()));
    }

    // Where he is in the picture (0..1 both ways) while he can move.
    Vector2 least, most;
    float high;
    void Watch(ClimbFight fight, float t) {
        if (fight.over || t < ClimbFight.Control + 0.1f) { least = Vector2.one * 9f; most = -least; return; }
        Vector2 v = Camera.main.WorldToViewportPoint(fight.prey.World + Vector3.up * 0.85f);
        if ((v.y < 0.12f || v.y > 0.9f || v.x < 0.1f || v.x > 0.9f) && t > said3) { said3 = t + 0.5f; Note(t.ToString("0.00") + " s: near the edge " + v + (fight.prey.held ? ", held" : ", free") + ", feet " + fight.prey.s.y.ToString("0.0") + ", eye " + fight.place.eye.ToString("0.0")); }
        float eye = fight.place.eye, speed = Mathf.Abs(eye - eyeWas) / Mathf.Max(Time.deltaTime, 0.004f);
        if (seen > 0f && speed > 40f && Mathf.Abs(eye - eyeWas) > 1f) Note(t.ToString("0.00") + " s: the picture jumps " + (eye - eyeWas).ToString("0.0") + " m" + (fight.prey.held ? ", held" : ", free"));
        eyeWas = eye;
        seen = t;
        least = Vector2.Min(least, v);
        most = Vector2.Max(most, v);
        high = Mathf.Max(high, fight.prey.s.y - ClimbPlace.Lava(t));
        string where = "in the picture: x " + least.x.ToString("0.00") + ".." + most.x.ToString("0.00") + ", y " + least.y.ToString("0.00") + ".." + most.y.ToString("0.00") + "; highest above the lava " + high.ToString("0.0") + " m, feet " + fight.prey.s.y.ToString("0");
        if (t > said2) { said2 = t + 10f; Note(t.ToString("0.0") + " s, " + where); }
    }

    // Half of his health goes; the next throw ends in the scene. The powers one after the other as soon as they are ready.
    IEnumerator Scene() {
        bool keys = what == "keys", idle = keys || second || what == "fall";
        yield return Battle(HeroClass.Soldier, idle ? ControllerType.Human : ControllerType.Bot);
        Fortress f = Bm.Current;
        if (keys) {                                          // the test's window is rarely the one in front
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Keyboard k = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            if (!k.enabled) InputSystem.EnableDevice(k);
        }
        if (idle) { QuickTransform.Call(); GameSession.AutoPlay = second; }
        else {
            f.commander.hp = f.commander.maxHP * 0.5f;
            Bm.Human.SelectSlot(0);
            Bm.Human.SimulateAim(50f, 1f);
            Bm.Human.SimulateFire();
        }
        yield return Until(() => FindAnyObjectByType<WorldBreaker>() != null && FindAnyObjectByType<DeimosSong>() != null, 30f);
        DeimosSong song = FindAnyObjectByType<DeimosSong>();
        float next = 0f, longest = 0f, slow = 0f;
        int power = 0, frames = 0, photos = 0;
        while (FindAnyObjectByType<WorldBreaker>() != null) {
            float t = song != null ? song.T : 99f;
            ClimbFight fight = FindAnyObjectByType<ClimbFight>();
            if (!idle && fight != null && fight.Use(power)) { Note(t.ToString("0.00") + " s: " + ClimbFight.Names[power] + ", hp " + Bm.fortresses[1 - Me].commander.hp.ToString("0") + ", feet " + fight.prey.s.y.ToString("0.0") + ", lava " + ClimbPlace.Lava(t).ToString("0.0")); power = (power + 1) % 4; }
            if (keys && fight != null && fight.Allowed) Press(fight, t);
            if (fight != null) Watch(fight, t);
            bool blow = song != null && System.Array.Exists(DeimosSong.Near, b => song.Last < b && t >= b);
            if (t >= next || blow) { next = t + (t < DeimosSong.Drop ? 0.3f : 0.5f); yield return Photo(t.ToString("00.00")); photos++; }
            else if (t > 1f) { frames++; slow += Time.unscaledDeltaTime; if (Time.unscaledDeltaTime > 0.1f) Note("slow frame at " + t.ToString("0.00") + " s: " + (Time.unscaledDeltaTime * 1000f).ToString("0") + " ms"); longest = Mathf.Max(longest, Time.unscaledDeltaTime); }
            yield return null;
        }
        Note(photos + " photos, " + (frames / Mathf.Max(slow, 0.01f)).ToString("0") + " fps between them, longest frame " + (longest * 1000f).ToString("0") + " ms");
        yield return new WaitForSecondsRealtime(2f);
        yield return Photo("after");
        Note("after: " + State() + ", state " + Bm.State);
    }

    IEnumerator Start() {
        yield return new WaitForSecondsRealtime(2.5f);
        if (what == "scene" || what == "fall" || what == "keys") {
            yield return Scene();
            Note("done, errors " + errors);
            Application.Quit();
            yield break;
        }
        if (what == "act") {
            FindAnyObjectByType<MainMenuUI>().Show("duel");
            yield return new WaitForSecondsRealtime(1f);
            typeof(MenuFighterPage).GetMethod("Point", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(FindAnyObjectByType<MenuFighterPage>(), new object[] { 0, (int)HeroClass.Deimos });
            UnityEngine.EventSystems.EventSystem.current.enabled = false;           // the real mouse may lie over another card
            for (int i = 0; i < 40; i++) { yield return Photo(i.ToString("00")); yield return new WaitForSecondsRealtime(0.2f); }
            Note("done, errors " + errors);
            Application.Quit();
            yield break;
        }
        yield return Battle(HeroClass.Soldier);
        Commander he = Bm.fortresses[0].commander;
        if (what == "look") {
            yield return Photo("arena");
            Vector3 at = he.transform.position + Vector3.up * 0.85f;
            yield return Close(at, 3.4f, "whole");
            yield return Close(at + Vector3.up * 0.3f, 1.9f, "face");
            he.hp = he.maxHP * 0.52f;
            yield return new WaitForSecondsRealtime(1f);
            yield return Close(at, 3.4f, "hurt");
            BattleCamera.I.enabled = false;                  // each weapon in his hands: at rest, aimed, as high as he can aim; and when he is dead
            Camera.main.transform.SetPositionAndRotation(at + new Vector3(0.1f, 0.25f, -3.1f), Quaternion.Euler(2f, 0f, 0f));
            for (int w = 0; w < 4; w++) {
                Bm.Human.SelectSlot(w);
                he.ResetPose();
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Photo("arm" + w + "_rest");
                he.rig.SetArm(125f);
                yield return new WaitForSecondsRealtime(0.4f);
                he.rig.SetArm(125f);
                yield return Photo("arm" + w + "_aim");
                he.rig.SetArm(185f);
                yield return Photo("arm" + w + "_high");
            }
            he.dead = true;
            he.rig.SetDead();
            yield return null;
            yield return Photo("zdead");
        } else {
            for (int i = 0; i < 4; i++) { int w = what == "lever" ? 3 - i : i; yield return Use(w, WeaponDefs.ForClass(HeroClass.Deimos, w).name.ToLower()); }
        }
        Note("done, errors " + errors);
        Application.Quit();
    }
}
