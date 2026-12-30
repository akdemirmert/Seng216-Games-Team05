using System;
using System.Collections;
using System.IO;
using UnityEngine;

// -lich look|act|weapons <folder>: photographs the Lich (model, icons, portrait), his act on the select screen and his four
// weapons at work, the dragon until it falls apart.
public class LichTest : MonoBehaviour {
    static string what, dir;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() {
        string[] args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-lich");
        if (at < 0 || at + 2 >= args.Length || dir != null) return;
        what = args[at + 1];
        dir = args[at + 2];
        Directory.CreateDirectory(dir);
        Application.runInBackground = true;
        DontDestroyOnLoad(new GameObject("[LichTest]").AddComponent<LichTest>().gameObject);
    }

    static IEnumerator Photo(string name) {
        yield return new WaitForEndOfFrame();
        Texture2D t = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(dir, name + ".png"), t.EncodeToPNG());
        Destroy(t);
    }

    static IEnumerator Until(Func<bool> done, float limit) { for (float t = 0f; t < limit && !done(); t += Time.unscaledDeltaTime) yield return null; }

    IEnumerator Battle(HeroClass rival, int seed) {
        GameSession.Mode = GameMode.Duel;
        GameSession.Duel = new DuelOptions { p1Class = HeroClass.Lich, p2Class = rival, p2Controller = ControllerType.Bot, botDifficulty = 0, theme = ArenaTheme.Meadow, night = false, wind = false, seed = seed, firstTeam = 0 };
        SceneFader.Load(GameSession.BattleScene);
        yield return new WaitForSecondsRealtime(2f);
        yield return Until(() => BattleManager.I != null && BattleManager.I.State == BattleState.Intro, 10f);
        BattleManager.I.SkipIntro();
        yield return Until(() => BattleManager.I.State == BattleState.Aiming && BattleManager.I.Human.Active != null, 30f);
        yield return new WaitForSecondsRealtime(0.8f);
    }

    static string State(Fortress f) {
        return "hp " + f.commander.hp.ToString("0") + ", walls " + (f.Integrity * 100f).ToString("0") + "%, blocks " + f.blocks.Count;
    }

    IEnumerator Start() {
        yield return new WaitForSecondsRealtime(1.5f);
        if (what == "look") {
            foreach (int slot in new[] { 0, 1, 2, 3 }) { Sprite s = IconRenderer.Weapon(WeaponDefs.ForClass(HeroClass.Lich, slot).id); File.WriteAllBytes(Path.Combine(dir, "icon" + slot + ".png"), s.texture.EncodeToPNG()); }
            File.WriteAllBytes(Path.Combine(dir, "cutout.png"), IconRenderer.Cutout(HeroClass.Lich).texture.EncodeToPNG());
            File.WriteAllBytes(Path.Combine(dir, "bust.png"), IconRenderer.Bust(HeroClass.Lich).texture.EncodeToPNG());
            yield return Battle(HeroClass.Soldier, 12);
            yield return Photo("arena");
            Vector3 p = BattleManager.I.fortresses[0].commander.transform.position;
            BattleCamera.I.enabled = false;
            foreach (int k in new[] { 0, 1 }) {
                Camera.main.transform.SetPositionAndRotation(p + (k == 0 ? new Vector3(0.1f, 1.1f, -4.6f) : new Vector3(2f, 1.5f, -3.4f)), k == 0 ? Quaternion.identity : Quaternion.Euler(6f, -30f, 0f));
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Photo("close" + k);
            }
            BattleCamera.I.enabled = true;
            yield return new WaitForSecondsRealtime(0.3f);
        } else if (what == "act") {
            FindAnyObjectByType<MainMenuUI>().Show("duel");
            yield return new WaitForSecondsRealtime(1f);
            MenuFighterPage page = null;
            foreach (MenuFighterPage q in FindObjectsByType<MenuFighterPage>()) page = q;
            typeof(MenuFighterPage).GetMethod("Point", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null, new[] { typeof(int), typeof(HeroClass) }, null).Invoke(page, new object[] { 0, HeroClass.Lich });
            for (int i = 0; i < 30; i++) { yield return new WaitForSecondsRealtime(0.3f); yield return Photo("act" + i.ToString("00")); }
        } else if (what == "weapons") {
            for (int slot = 0; slot < 4; slot++) {
                yield return Battle(HeroClass.Soldier, 12);
                BattleManager bm = BattleManager.I;
                Fortress me = bm.fortresses[0], foe = bm.fortresses[1];
                string before = State(foe);
                WeaponDef def = WeaponDefs.ForClass(HeroClass.Lich, slot);
                Vector3 aim = slot == 0 ? new Vector3(foe.commander.AimPoint.x, foe.TopPoint.y + 3f, 0f) : slot == 1 ? Tombstone.BotAim(me, foe) : foe.commander.AimPoint;
                bm.Human.SelectSlot(slot);
                Ballistics.Solve(me.LaunchOrigin, aim, def, 0f, slot == 0, out Vector3 v, 1f);
                bm.Human.SimulateAim(Ballistics.AngleOf(v, me.Facing), Mathf.InverseLerp(def.minSpeed, def.maxSpeed, v.magnitude));
                bm.Human.SimulateFire();
                yield return null;
                if (slot == 0) foreach (Projectile p in Projectile.Active) p.botActivateX = aim.x;
                for (int i = 0; i < 40 && bm.State == BattleState.Resolving; i++) { yield return new WaitForSecondsRealtime(0.3f); yield return Photo("w" + slot + "_" + i.ToString("00")); }
                Debug.Log("[Lich] " + def.title + ": " + before + " -> " + State(foe));
                for (int turn = 0; slot == 2 && turn < 3; turn++) {              // the dragon's own strikes
                    yield return Until(() => bm.State == BattleState.TurnStart && bm.Current == me || bm.State == BattleState.Finished, 60f);
                    for (int i = 0; i < 30 && bm.State == BattleState.TurnStart; i++) { yield return Photo("d" + turn + "_" + i.ToString("00")); yield return new WaitForSecondsRealtime(0.3f); }
                    yield return Until(() => bm.State == BattleState.Aiming && bm.Human.Active != null || bm.State == BattleState.Finished, 30f);
                    Debug.Log("[Lich] dragon turn " + turn + ": there " + (BoneDragon.Of(me) != null) + ", " + State(foe) + ", " + bm.State);
                    if (bm.State == BattleState.Finished) break;
                    bm.Human.SelectSlot(0);
                    bm.Human.SimulateAim(80f, 0.1f);
                    bm.Human.SimulateFire();
                }
            }
        }
        Debug.Log("[Lich] done");
        Application.Quit();
    }
}
