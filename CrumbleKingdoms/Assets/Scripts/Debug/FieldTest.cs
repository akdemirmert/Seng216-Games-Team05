using System;
using System.Collections;
using System.IO;
using UnityEngine;

// -field musician|devourer|deimos direct|scene|level|dead|bites <folder>: photographs the battlefield that comes after one of them has transformed (direct: without the
// scene before it; scene: the whole scene, with a rival who cannot die in it; level: direct, on terraces against three rivals; dead: the scene kills the rival, so there must be no such place; bites: which pieces of ground the Devourer eats in his scene), shots on it and things falling off it.
public class FieldTest : MonoBehaviour {
    static string who, how, dir;
    static int errors;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() {
        string[] args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-field");
        if (at < 0 || at + 3 >= args.Length || dir != null) return;
        who = args[at + 1];
        how = args[at + 2];
        dir = args[at + 3];
        Directory.CreateDirectory(dir);
        Application.runInBackground = true;
        Application.logMessageReceived += (m, s, t) => { if (t == LogType.Error || t == LogType.Exception) { errors++; Note("ERROR " + m + " " + s.Split('\n')[0]); } };
        DontDestroyOnLoad(new GameObject("[FieldTest]").AddComponent<FieldTest>().gameObject);
    }

    static void Note(string s) { File.AppendAllText(Path.Combine(dir, "report.txt"), s + "\n"); }

    static IEnumerator Photo(string name) {
        yield return new WaitForEndOfFrame();
        Texture2D t = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(dir, name + ".jpg"), t.EncodeToJPG(88));
        Destroy(t);
    }

    static IEnumerator Until(Func<bool> done, float limit) { for (float t = 0f; t < limit && !done(); t += Time.unscaledDeltaTime) yield return null; }
    static BattleManager Bm => BattleManager.I;

    static IEnumerator Turn() {
        yield return Until(() => Bm.State == BattleState.Aiming && Bm.Human.Active != null, 60f);
        yield return new WaitForSecondsRealtime(0.6f);
    }

    static string State() {
        string s = Bm.State + ": ";
        foreach (Fortress f in Bm.fortresses) s += f.HeroClass + " hp " + f.commander.hp.ToString("0") + " walls " + (f.Integrity * 100f).ToString("0") + "% | ";
        return s;
    }

    static void Enter() {
        if (who == "musician") { CathedralSong s = CathedralSong.Create(); s.Play(); s.Seek(70f); Battleground.Enter<OperaStage>(s); }
        else if (who == "devourer") { DevourerSong s = DevourerSong.Create(); s.Play(); s.Seek(40f); Battleground.Enter<EndlessWater>(s); }
        else { DeimosSong s = DeimosSong.Create(); s.Play(); s.Seek(40f); Battleground.Enter<ShatteredWorld>(s); }
    }

    static IEnumerator Fps(string name) {
        float longest = 0f, sum = 0f;
        int n = 0;
        yield return new WaitForSecondsRealtime(0.5f);
        while (sum < 3f) { yield return null; sum += Time.unscaledDeltaTime; longest = Mathf.Max(longest, Time.unscaledDeltaTime); n++; }
        Note(name + ": " + (n / sum).ToString("0") + " fps, longest frame " + (longest * 1000f).ToString("0") + " ms");
    }

    static IEnumerator Look(Vector3 at, Vector3 euler, float far, string name) {
        BattleCamera.I.enabled = false;
        Quaternion q = Quaternion.Euler(euler);
        Camera.main.transform.SetPositionAndRotation(at - q * Vector3.forward * far, q);
        yield return new WaitForSecondsRealtime(0.4f);
        yield return Photo(name);
        BattleCamera.I.enabled = true;
    }

    static IEnumerator Shoot(int slot, float angle, float power, string name) {
        yield return Turn();
        Bm.Current.cooldowns[slot] = 0;
        Bm.Human.SelectSlot(slot);
        Bm.Human.SimulateAim(angle, power);
        yield return new WaitForSecondsRealtime(0.4f);
        yield return Photo(name + "_aim");
        Bm.Human.SimulateFire();
        for (int i = 0; i < 9; i++) { yield return new WaitForSecondsRealtime(0.45f); yield return Photo(name + "_" + i); }
        yield return Until(() => Bm.State != BattleState.Resolving, 25f);
        Note(name + " -> " + State());
    }

    // Devours as often as he may, against a bot.
    static IEnumerator Bites() {
        Bm.fortresses[1].commander.maxHP = Bm.fortresses[1].commander.hp = 9999f;
        QuickTransform.Call();
        yield return Until(() => FindAnyObjectByType<CathedralLight>() != null, 60f);
        FindAnyObjectByType<DevourerSong>().Seek(19.3f);
        yield return Until(() => FindAnyObjectByType<HollowPowers>() != null, 30f);
        HollowPlace place = FindAnyObjectByType<HollowPlace>();
        int[] picked = new int[place.slabs.Count];
        for (int i = 0; i < 6000; i++) picked[place.slabs.IndexOf(place.Morsel(0f))]++;
        Note("6000 first bites, per piece: " + string.Join(" ", picked));
        HollowPowers powers = FindAnyObjectByType<HollowPowers>();
        string order = "";
        powers.Cast += i => { if (i != 3) return; int last = 0; for (int k = 0; k < place.slabs.Count; k++) if (place.slabs[k].eaten < 9999f && (place.slabs[last].eaten > 9999f || place.slabs[k].eaten > place.slabs[last].eaten)) last = k; order += " " + last; };
        for (int n = 0; powers != null && BattleHUD.Cinematic;) {
            powers.Use(3);
            if (order.Length / 2 > n) { n++; yield return new WaitForSecondsRealtime(2.2f); yield return Photo("bite_" + n); }
            yield return null;
        }
        Note("eaten in this order:" + order + ", rival " + (Bm.fortresses[1].CommanderAlive ? "alive" : "dead") + ", errors " + errors);
    }

    IEnumerator Start() {
        yield return new WaitForSecondsRealtime(2.5f);
        HeroClass hero = who == "musician" ? HeroClass.Musician : who == "devourer" ? HeroClass.Devourer : HeroClass.Deimos;
        if (how == "level") { GameSession.Mode = GameMode.Campaign; GameSession.PlayerClass = hero; GameSession.LevelIndex = 9; }
        else {
            GameSession.Mode = GameMode.Duel;
            GameSession.Duel = new DuelOptions { p1Class = hero, p2Class = HeroClass.Soldier, p2Controller = how == "bites" ? ControllerType.Bot : ControllerType.Human, botDifficulty = 2, theme = who == "deimos" ? ArenaTheme.Meadow : ArenaTheme.Desert, night = false, wind = false, seed = 12, firstTeam = 0 };
        }
        SceneFader.Load(GameSession.BattleScene);
        yield return new WaitForSecondsRealtime(2f);
        yield return Until(() => Bm != null && Bm.State == BattleState.Intro, 10f);
        Bm.SkipIntro();
        yield return Turn();
        if (how == "dead") {
            Bm.fortresses[1].commander.hp = 1f;
            QuickTransform.Call();
            yield return Until(() => Bm.State == BattleState.Finished || Battleground.I != null, 200f);
            yield return Photo("end");
            Note(State() + (Battleground.I == null ? "no new place" : "WRONG: a new place") + ", errors " + errors);
            Application.Quit();
            yield break;
        }
        if (how == "bites") { yield return Bites(); Application.Quit(); yield break; }
        if (how != "scene") {
            yield return Fps("arena");
            Enter();
        } else {
            foreach (Fortress f in Bm.fortresses) if (f.HeroClass != hero) f.commander.maxHP = f.commander.hp = 99999f;
            QuickTransform.Call();
            yield return Until(() => BattleHUD.Cinematic, 20f);
            yield return Until(() => Battleground.I != null, 200f);
            for (int i = 0; i < 10; i++) { yield return Photo("back_" + i); yield return new WaitForSecondsRealtime(0.4f); }
            Note("after the scene: " + State());
            yield return Turn();
        }
        BattleCamera.I.Overview();
        yield return new WaitForSecondsRealtime(1.5f);
        for (int i = 0; i < 3; i++) { yield return Photo("over_" + i); yield return new WaitForSecondsRealtime(1.2f); }
        yield return Fps("field");
        yield return Look(new Vector3(0f, 4f, 0f), new Vector3(3f, 0f, 0f), 95f, "wide");
        yield return Look(new Vector3(-24f, -1f, 0f), new Vector3(2f, 0f, 0f), 26f, "left");
        yield return Look(new Vector3(24f, -4f, 0f), new Vector3(-6f, -24f, 0f), 30f, "right");
        yield return Shoot(0, 48f, 0.72f, "hit");
        if (how != "level") yield return Shoot(1, 20f, 0.25f, "short");
        Bm.fortresses[Bm.fortresses.Count - 1].commander.transform.position = new Vector3(4f, 6f, 0f);      // over the edge
        for (int i = 0; i < 8; i++) { yield return new WaitForSecondsRealtime(0.2f); yield return Photo("fall_" + i); }
        Note("fell: " + Bm.fortresses[Bm.fortresses.Count - 1].commander.deathCause);
        Note("done, errors " + errors);
        Application.Quit();
    }
}
