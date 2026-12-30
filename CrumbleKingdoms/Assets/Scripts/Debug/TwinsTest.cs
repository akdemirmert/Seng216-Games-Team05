using System;
using System.Collections;
using System.IO;
using UnityEngine;

// -twins look|weapons|act|scene|call|right|icons <folder>: photographs the Twins in the arena (whole, close, in a throw, dead), each of their weapons (and writes down what every
// throw did), their act on the select screen, and the scene in which they bring sun and moon together with every power of the woman who comes out of it
// (call: started with the button and skipped; void: under the Death Empress's sky; right: both players have them).
public class TwinsTest : MonoBehaviour {
    static string what, dir;
    static int errors;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() {
        string[] args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-twins");
        if (at < 0 || at + 2 >= args.Length || dir != null) return;
        what = args[at + 1];
        dir = args[at + 2];
        Directory.CreateDirectory(dir);
        Application.runInBackground = true;
        Application.logMessageReceived += (m, s, t) => { if (t == LogType.Error || t == LogType.Exception) { errors++; Note("ERROR " + m + " " + s.Split('\n')[0]); } };
        DontDestroyOnLoad(new GameObject("[TwinsTest]").AddComponent<TwinsTest>().gameObject);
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

    IEnumerator Battle(HeroClass rival, ControllerType who = ControllerType.Human) {
        GameSession.Mode = GameMode.Duel;
        GameSession.Duel = new DuelOptions { p1Class = HeroClass.Twins, p2Class = rival, p2Controller = who, botDifficulty = 2, theme = ArenaTheme.Meadow, night = false, wind = false, seed = 12, firstTeam = 0 };
        SceneFader.Load(GameSession.BattleScene);
        yield return new WaitForSecondsRealtime(2f);
        yield return Until(() => Bm != null && Bm.State == BattleState.Intro, 10f);
        Bm.SkipIntro();
        yield return Turn(0);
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
        int me = Bm.Current == Bm.fortresses[0] ? 0 : 1;
        Fortress f = Bm.fortresses[me], foe = Bm.fortresses[1 - me];
        f.cooldowns[slot] = 0;
        WeaponDef def = f.Weapon(slot);
        Bm.Human.SelectSlot(slot);
        if (def.selfCast) Bm.Human.SimulateAim(45f, 0.5f);
        else {
            Bounds b = foe.GetBounds();
            Ballistics.Solve(f.LaunchOrigin, new Vector3(me == 0 ? b.min.x + 0.3f : b.max.x - 0.3f, Mathf.Lerp(b.min.y, b.max.y, 0.45f), 0f), def, 0f, false, out Vector3 v);
            Bm.Human.SimulateAim(Ballistics.AngleOf(v, f.Facing), Mathf.InverseLerp(def.minSpeed, def.maxSpeed, v.magnitude));
        }
        if (def.selfCast == false) { yield return new WaitForSecondsRealtime(0.5f); yield return Photo(name + "_aim"); }
        string before = State();
        Bm.Human.SimulateFire();
        for (int i = 0; i < 9; i++) { yield return new WaitForSecondsRealtime(0.32f); yield return Photo(name + "_" + i); }
        for (int i = 9; i < 40 && Bm.State == BattleState.Resolving && TurnActor.Count > 0; i++) { yield return Photo(name + "_" + i); yield return new WaitForSecondsRealtime(0.32f); }
        yield return Until(() => Bm.State != BattleState.Resolving, 25f);
        Note(name + ": " + before + "  ->  " + State());
        yield return Turn(1 - me);
        Bm.Human.SelectSlot(1);
        Bm.Human.SimulateAim(50f, 1f);                       // far over everything
        Bm.Human.SimulateFire();
        yield return Turn(me);
    }

    IEnumerator Scene() {
        yield return Battle(what == "void" ? HeroClass.Empress : HeroClass.Soldier);
        Fortress f = Bm.Current;
        if (what == "void") {
            yield return EmpressRebirth.Play(Bm.fortresses[1]);
            yield return new WaitForSecondsRealtime(1f);
        }
        if (what != "call") {
            TwinsCount c = TwinsCount.Of(f);
            c.sun = 2;
            c.moon = 1;
            Bm.Human.SelectSlot(2);
            Bm.Human.SimulateAim(50f, 1f);
            Bm.Human.SimulateFire();
        } else QuickTransform.Call();
        yield return Until(() => FindAnyObjectByType<EclipseRise>() != null, 30f);
        float t0 = Time.unscaledTime, longest = 0f, slow = 0f;
        int frames = 0;
        for (float next = 0f; FindAnyObjectByType<EclipseRise>() != null; ) {
            float t = Time.unscaledTime - t0;
            if (t >= next && (what != "call" || t > 14f)) { next = t + 0.3f; yield return Photo(t.ToString("00.00")); yield return null; continue; }
            frames++; slow += Time.unscaledDeltaTime; longest = Mathf.Max(longest, Time.unscaledDeltaTime);
            yield return null;
        }
        Note((frames / Mathf.Max(slow, 0.01f)).ToString("0") + " fps, longest frame " + (longest * 1000f).ToString("0") + " ms");
        yield return Photo("after");
        if (what != "call") {                                // (called with the button it is still their turn)
            yield return Turn(1);
            yield return Photo("rivals_turn");
            Bm.Human.SelectSlot(1);
            Bm.Human.SimulateAim(50f, 1f);
            Bm.Human.SimulateFire();
        }
        yield return Turn(0);
        EclipseTitan her = (EclipseTitan)f.commander.titan;
        if (what != "call") {
            Vector3 at = her.transform.position + new Vector3(0f, 6.5f, 0f);
            yield return Close(at, 26f, "her");
            yield return Close(her.Head, 9f, "herface");
            yield return Close(f.commander.transform.position + Vector3.up * 0.9f, 3.2f, "asleep");
            Bm.Human.SimulateAim(-10f, 0.6f); yield return new WaitForSecondsRealtime(0.8f); yield return Close(at, 26f, "heraimlow");
            Bm.Human.SimulateAim(75f, 0.6f); yield return new WaitForSecondsRealtime(0.8f); yield return Close(at, 26f, "heraimhigh");
            yield return Use(0, "ring");
            yield return Use(1, "beads");
            yield return Use(2, "umbra");
            yield return Use(3, "conjunction");
        } else {
            f.commander.ApplyDamage(new DamageInfo(999f, DamageType.Magic, f.commander.AimPoint, Bm.fortresses[1]));
            for (int i = 0; i < 12; i++) { yield return Photo("fall" + i.ToString("00")); yield return new WaitForSecondsRealtime(0.3f); }
        }
        Note("after: " + State() + ", state " + Bm.State);
    }

    IEnumerator Start() {
        yield return new WaitForSecondsRealtime(2.5f);
        if (what == "scene" || what == "call" || what == "void") yield return Scene();
        else if (what == "icons") {
            foreach (HeroClass c in new[] { HeroClass.Twins, HeroClass.Eclipse })
                for (int s = 0; s < 4; s++) {
                    Texture src = IconRenderer.Weapon((WeaponId)((int)c * 4 + s)).texture;
                    RenderTexture rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                    Graphics.Blit(src, rt);
                    RenderTexture.active = rt;
                    Texture2D t = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
                    t.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
                    RenderTexture.active = null;
                    File.WriteAllBytes(Path.Combine(dir, "icons_" + c + s + ".png"), t.EncodeToPNG());
                }
        }
        else if (what == "right") {                          // the ones on the right, against another pair that has already become Eclipse
            yield return Battle(HeroClass.Twins);
            QuickTransform.Call();
            yield return Until(() => FindAnyObjectByType<EclipseRise>() != null, 30f);
            yield return Until(() => FindAnyObjectByType<EclipseRise>() == null, 40f);
            yield return Turn(0);
            Bm.Human.SelectSlot(1);
            Bm.Human.SimulateAim(50f, 1f);
            Bm.Human.SimulateFire();
            yield return Turn(1);
            yield return Close(Bm.fortresses[1].commander.transform.position + Vector3.up * 0.85f, 3.4f, "whole");
            foreach (string n in new[] { "0wheel", "1glass", "2crescent" }) yield return Use(n[0] - '0', n);
            QuickTransform.Call();
            yield return Until(() => FindAnyObjectByType<EclipseRise>() != null, 30f);
            for (int i = 0; FindAnyObjectByType<EclipseRise>() != null; i++) { yield return Photo("scene" + i.ToString("00")); yield return new WaitForSecondsRealtime(0.7f); }
            yield return Turn(1);
            foreach (string n in new[] { "0ring", "1beads", "2umbra", "3conjunction" }) yield return Use(n[0] - '0', n);
        }
        else if (what == "act") {
            FindAnyObjectByType<MainMenuUI>().Show("duel");
            yield return new WaitForSecondsRealtime(1f);
            typeof(MenuFighterPage).GetMethod("Point", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(FindAnyObjectByType<MenuFighterPage>(), new object[] { 0, (int)HeroClass.Twins });
            UnityEngine.EventSystems.EventSystem.current.enabled = false;           // the real mouse may lie over another card
            for (int i = 0; i < 30; i++) { yield return Photo(i.ToString("00")); yield return new WaitForSecondsRealtime(0.2f); }
        } else if (what == "look") {
            yield return Battle(HeroClass.Soldier);
            Commander he = Bm.fortresses[0].commander;
            yield return Photo("arena");
            Vector3 at = he.transform.position + Vector3.up * 0.85f;
            yield return Close(at, 3.4f, "whole");
            yield return Close(at + Vector3.up * 0.55f, 1.9f, "face");
            for (int s = 0; s < 4; s += 2) {
                Bm.Human.SelectSlot(s);
                Bm.Human.SimulateAim(40f, 0.6f);
                yield return new WaitForSecondsRealtime(1.2f);
                yield return Close(at, 3.4f, "aim" + s);
                BattleCamera.I.enabled = false;
                Camera.main.transform.SetPositionAndRotation(at + new Vector3(0f, 0.25f, -3f), Quaternion.Euler(2f, 0f, 0f));
                he.PlayThrow();
                for (int i = 0; i < 6; i++) yield return Photo("throw" + s + i);
                yield return new WaitForSecondsRealtime(0.7f);
            }
            he.rig.SetArm(-70f);                             // CommanderRig.SetDead
            yield return Photo("zdead");
        } else {
            yield return Battle(HeroClass.Soldier);
            string[] names = { "wheel", "glass", "crescent", "tide" };
            for (int s = 0; s < 4; s++) {
                TwinsCount c = TwinsCount.Of(Bm.fortresses[0]);
                c.sun = c.moon = 0;
                yield return Use(s, names[s]);
            }
        }
        Note("done, errors " + errors);
        Application.Quit();
    }
}
