using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;

// -lovers look|weapons|scene|one|right|dead|act|icons <folder> [-him]: photographs the Lovers in the arena, each weapon, the choice between the two, the scene with the run over the
// planets (scene: whole; one: called with the button and skipped, then both together with their four powers; right: the same from the right, against another pair; dead: the rival does not make it; kill, sea: a single blow, or the sea, takes the player from full health; esc: the hand, the bowl, and the pause menu in the run).
public class LoversTest : MonoBehaviour {
    static string what, dir;
    static int errors;
    static bool him;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() {
        string[] args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-lovers");
        if (at < 0 || at + 2 >= args.Length || dir != null) return;
        what = args[at + 1];
        dir = args[at + 2];
        him = Array.IndexOf(args, "-him") >= 0;
        Directory.CreateDirectory(dir);
        Application.runInBackground = true;
        Application.logMessageReceived += (m, s, t) => { if (t == LogType.Error || t == LogType.Exception) { errors++; Note("ERROR " + m + " " + s.Split('\n')[0]); } else if (m.StartsWith("[Siege] the ")) Note(m); };
        DontDestroyOnLoad(new GameObject("[LoversTest]").AddComponent<LoversTest>().gameObject);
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

    static HeroClass Me => him ? HeroClass.LoversHim : HeroClass.Lovers;

    IEnumerator Battle(HeroClass rival, ControllerType who = ControllerType.Human, HeroClass? first = null) {
        GameSession.Mode = GameMode.Duel;
        GameSession.Duel = new DuelOptions { p1Class = first ?? Me, p2Class = rival, p2Controller = who, botDifficulty = 2, theme = ArenaTheme.Meadow, night = false, wind = false, seed = 12, firstTeam = 0 };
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
            Vector3 at = def.id == WeaponId.OneBow ? foe.commander.AimPoint : new Vector3(me == 0 ? b.min.x + 0.3f : b.max.x - 0.3f, Mathf.Lerp(b.min.y, b.max.y, 0.45f), 0f);
            Ballistics.Solve(f.LaunchOrigin, at, def, 0f, false, out Vector3 v);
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

    // Watches the scene, throws their four powers at whoever runs.
    IEnumerator Watch(float every, float after = 0f) {
        yield return Until(() => FindAnyObjectByType<LoversRise>() != null, 30f);
        float t0 = Time.unscaledTime, longest = 0f, worst = 0f, slow = 0f, use = 0f;
        int frames = 0, n = 0;
        for (float next = 0f; FindAnyObjectByType<LoversRise>() != null; ) {
            float t = Time.unscaledTime - t0;
            OrbFight fight = FindAnyObjectByType<OrbFight>();
            if (fight != null && fight.Allowed && t > use) { if (fight.Use(n % 4)) n++; use = t + 0.4f; }
            if (t >= next && t >= after) { next = t + every; yield return Photo(t.ToString("000.0", System.Globalization.CultureInfo.InvariantCulture)); yield return null; continue; }
            frames++; slow += Time.unscaledDeltaTime; if (Time.unscaledDeltaTime > longest) { longest = Time.unscaledDeltaTime; worst = t; }
            yield return null;
        }
        Note((frames / Mathf.Max(slow, 0.01f)).ToString("0") + " fps, longest frame " + (longest * 1000f).ToString("0") + " ms, at " + worst.ToString("0.0") + " s");
        yield return Photo("after");
    }

    IEnumerator Empty() { Bm.Human.SelectSlot(1); Bm.Human.SimulateAim(50f, 1f); Bm.Human.SimulateFire(); yield return null; }

    IEnumerator Together(int me) {
        Fortress f = Bm.fortresses[me];
        LoversTitan t = (LoversTitan)f.commander.titan;
        Vector3 at = t.transform.position + new Vector3(0f, 6f, 0f);
        yield return Photo("arena");
        yield return Close(at, 25f, "both");
        yield return Close(f.commander.transform.position + Vector3.up * 0.9f, 3.4f, "small");
        Bm.Human.SimulateAim(10f, 0.6f); yield return new WaitForSecondsRealtime(0.8f); yield return Close(at, 25f, "aim");
        yield return Use(0, "waltz");
        yield return Use(1, "cradle");
        yield return Use(2, "hearts");
        yield return Use(3, "bow");
    }

    IEnumerator Start() {
        yield return new WaitForSecondsRealtime(2.5f);
        if (what == "scene" || what == "dead") {
            yield return Battle(HeroClass.Soldier, ControllerType.Bot);
            Commander me = Bm.fortresses[0].commander;
            if (what == "dead") Bm.fortresses[1].commander.hp = 8f;
            me.ApplyDamage(new DamageInfo(me.maxHP * 0.72f, DamageType.Magic, me.AimPoint, Bm.fortresses[1]));
            Note("hp " + me.hp + " of " + me.maxHP);
            yield return Empty();
            yield return Watch(what == "dead" ? 1f : 0.45f, what == "dead" ? 55f : 0f);
            yield return new WaitForSecondsRealtime(2f);
            yield return Photo("later");
            Note("after: " + State() + ", state " + Bm.State);
        } else if (what == "kill" || what == "sea") {
            yield return Battle(HeroClass.Soldier);
            yield return Empty();
            Commander me = Bm.fortresses[0].commander;
            if (what == "sea") me.rb.position = me.transform.position = new Vector3(0f, World.WaterY - 1f, 0f);
            else me.ApplyDamage(new DamageInfo(999f, DamageType.Magic, me.AimPoint, Bm.fortresses[1]));
            yield return new WaitForSecondsRealtime(0.3f);
            Note("fallen: " + State() + ", " + me.deathCause);
            for (int i = 0; i < 36; i++) { yield return Photo(i.ToString("00")); yield return new WaitForSecondsRealtime(0.5f); }
            yield return Skipping();
            yield return new WaitForSecondsRealtime(2f);
            yield return Photo("later");
            Note("after: " + State() + ", state " + Bm.State);
        } else if (what == "esc") {
            yield return Battle(HeroClass.Soldier);
            yield return Empty();
            Commander me = Bm.fortresses[0].commander;
            me.ApplyDamage(new DamageInfo(me.maxHP * 0.72f, DamageType.Magic, me.AimPoint, Bm.fortresses[1]));
            yield return Until(() => FindAnyObjectByType<LoversRise>() != null, 30f);
            LoversRise r = FindAnyObjectByType<LoversRise>();
            yield return Until(() => FindAnyObjectByType<LoversSong>() != null, 9f);
            LoversSong song = FindAnyObjectByType<LoversSong>();
            for (float next = 7f; next < 21f; next += 0.6f) { yield return Until(() => song.T >= next, 30f); yield return Photo(next.ToString("00.0", System.Globalization.CultureInfo.InvariantCulture)); }
            typeof(LoversRise).GetField("skipped", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(r, true);
            yield return Until(() => FindAnyObjectByType<OrbFight>() != null && FindAnyObjectByType<OrbFight>().Allowed, 40f);
            MethodInfo esc = typeof(BattleHUD).GetMethod("HandleEscape", BindingFlags.Instance | BindingFlags.NonPublic);
            BattleHUD h = FindAnyObjectByType<BattleHUD>();
            esc.Invoke(h, new object[] { Bm.Human });
            yield return new WaitForSecondsRealtime(0.6f);
            float at = song.T;
            yield return Photo("paused");
            yield return new WaitForSecondsRealtime(1f);
            Note("Esc: paused " + TimeFX.Paused + ", the song stood still " + (song.T == at));
            esc.Invoke(h, new object[] { Bm.Human });
            yield return new WaitForSecondsRealtime(1f);
            Note("Esc again: paused " + TimeFX.Paused + ", the song goes on " + (song.T > at));
            yield return Photo("resumed");
        } else if (what == "one") {
            yield return Battle(HeroClass.Soldier);
            Bm.fortresses[1].commander.maxHP = Bm.fortresses[1].commander.hp = 400f;      // stands still for a whole song
            QuickTransform.Call();
            yield return Skipping();
            yield return Turn(0);
            yield return Together(0);
            Commander me = Bm.fortresses[0].commander;
            me.ApplyDamage(new DamageInfo(999f, DamageType.Magic, me.AimPoint, Bm.fortresses[1]));
            for (int i = 0; i < 12; i++) { yield return Photo("fall" + i.ToString("00")); yield return new WaitForSecondsRealtime(0.3f); }
        } else if (what == "right") {
            yield return Battle(him ? HeroClass.Lovers : HeroClass.LoversHim);
            yield return Empty();
            yield return Turn(1);
            Bm.fortresses[0].commander.maxHP = Bm.fortresses[0].commander.hp = 400f;
            QuickTransform.Call();
            yield return Skipping();
            yield return Turn(1);
            yield return Together(1);
        } else if (what == "icons") {
            foreach (HeroClass c in new[] { HeroClass.Lovers, HeroClass.LoversHim, HeroClass.LoversOne })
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
        } else if (what == "act") {
            FindAnyObjectByType<MainMenuUI>().Show("duel");
            yield return new WaitForSecondsRealtime(1f);
            MenuFighterPage page = FindAnyObjectByType<MenuFighterPage>();
            void Do(string method, params object[] a) { Array.Find(typeof(MenuFighterPage).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic), m => m.Name == method && m.GetParameters().Length == a.Length).Invoke(page, a); }
            UnityEngine.EventSystems.EventSystem.current.enabled = false;           // the real mouse may lie over another card
            Do("Point", 0, (int)HeroClass.Lovers, false);
            for (int i = 0; i < 16; i++) { yield return Photo("her" + i.ToString("00")); yield return new WaitForSecondsRealtime(0.25f); }
            Do("Choose", (int)HeroClass.Lovers);
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Photo("popup0");
            Do("Point", 0, (int)HeroClass.Lovers, true);
            for (int i = 0; i < 16; i++) { yield return Photo("popup_him" + i.ToString("00")); yield return new WaitForSecondsRealtime(0.25f); }
            Do("Choose", (int)HeroClass.Lovers);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Photo("chosen");
        } else if (what == "look") {
            yield return Battle(HeroClass.Soldier);
            Commander c = Bm.fortresses[0].commander;
            yield return Photo("arena");
            Vector3 at = c.transform.position + Vector3.up * 0.85f;
            for (int s = 0; s < 4; s++) {
                Bm.Human.SelectSlot(s);
                yield return new WaitForSecondsRealtime(0.8f);
                yield return Close(at, 3.4f, "rest" + s);
                if (s == 2 && him) continue;
                Bm.Human.SimulateAim(40f, 0.6f);
                yield return new WaitForSecondsRealtime(0.8f);
                yield return Close(at, 3.4f, "aim" + s);
            }
        } else {
            yield return Battle(HeroClass.Soldier);
            for (int s = 0; s < 4; s++) yield return Use(s, s + Bm.fortresses[0].Weapon(s).title.Replace(" ", ""));
        }
        Note("done, errors " + errors);
        Application.Quit();
    }

    IEnumerator Skipping() {
        yield return Until(() => FindAnyObjectByType<LoversRise>() != null, 30f);
        yield return new WaitForSecondsRealtime(1.5f);
        LoversRise r = FindAnyObjectByType<LoversRise>();
        typeof(LoversRise).GetField("skipped", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(r, true);
        yield return Watch(1.5f);
    }
}
