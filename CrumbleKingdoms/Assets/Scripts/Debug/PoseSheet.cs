using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// -poses <folder>: every class as it stands on its wall, in all the poses of a throw, eight to a picture and from the back too; then it quits.
// -poses <folder> -run: as the small figure that runs in the scenes instead, at four moments of a stride, hit and falling.
public class PoseSheet : MonoBehaviour {
    static string dir;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() {
        string[] args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-poses");
        if (at < 0 || at + 1 >= args.Length || dir != null) return;
        dir = args[at + 1];
        Directory.CreateDirectory(dir);
        DontDestroyOnLoad(new GameObject("[PoseSheet]").AddComponent<PoseSheet>().gameObject);
    }

    IEnumerator Start() {
        yield return new WaitForSecondsRealtime(2f);
        foreach (Canvas c in FindObjectsByType<Canvas>()) c.gameObject.SetActive(false);
        Transform place = new GameObject("Place").transform;
        place.position = new Vector3(0f, -400f, 0f);
        Camera cam = new GameObject("Pose camera").AddComponent<Camera>();
        cam.depth = 100f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.45f, 0.6f, 0.78f);
        cam.fieldOfView = 20f;
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-run") >= 0) { yield return Runners(place, cam); Application.Quit(); yield break; }
        for (int half = 0; half < 2; half++) {
            List<CommanderRig> cast = new List<CommanderRig>();
            for (int i = 0; i < 8; i++) {
                Transform spot = new GameObject("Spot").transform;
                spot.SetParent(place, false);
                spot.localPosition = new Vector3(-3.3f + 2.2f * (i % 4), i < 4 ? 0.1f : -2.35f, 0f);
                cast.Add(CommanderModel.Build((HeroClass)(half * 8 + i), LevelDefs.TeamColors[i % 2], i % 2 == 0 ? 1 : -1, spot));
            }
            foreach (float deg in new[] { 1000f, 60f, 90f, 125f, 150f, 185f, 235f, 40f, -70f }) {
                foreach (CommanderRig r in cast) r.SetArm(deg > 500f ? r.armRest : deg);
                yield return new WaitForSecondsRealtime(0.5f);
                for (int back = 0; back < (deg > 500f || deg == 150f ? 3 : 1); back++) {
                    if (back > 0)       // each of them turned on its own spot
                        foreach (CommanderRig r in cast) r.transform.parent.localRotation = Quaternion.Euler(0f, back == 1 ? 65f : 180f, 0f);
                    cam.transform.position = place.position + new Vector3(0f, 0.2f, -14f);
                    cam.transform.rotation = Quaternion.identity;
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    Texture2D t = ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(dir, half + "_" + (deg > 500f ? "rest" : deg.ToString("0")) + (back == 0 ? "" : back == 1 ? "_side" : "_back") + ".png"), t.EncodeToPNG());
                    Destroy(t);
                }
                foreach (CommanderRig r in cast) r.transform.parent.localRotation = Quaternion.identity;
            }
            foreach (CommanderRig r in cast) Destroy(r.transform.parent.gameObject);
            yield return null;
        }
        Application.Quit();
    }

    IEnumerator Runners(Transform place, Camera cam) {
        for (int half = 0; half < 2; half++) {
            List<CommanderRig> cast = new List<CommanderRig>();
            List<List<Transform>> legs = new List<List<Transform>>();
            for (int i = 0; i < 8; i++) {
                Fortress f = new GameObject("Runner's owner").AddComponent<Fortress>();
                f.enabled = false;
                f.setup = new FortressSetup { heroClass = (HeroClass)(half * 8 + i), teamColor = LevelDefs.TeamColors[i % 2] };
                List<Transform> two = new List<Transform>();
                Transform figure = CathedralRunner.Figure(f, place, out CommanderRig rig, two);
                figure.localPosition = new Vector3(-3.3f + 2.2f * (i % 4), i < 4 ? 0.1f : -2.35f, 0f);
                figure.localRotation = Quaternion.identity;
                cast.Add(rig);
                legs.Add(two);
            }
            for (int step = 0; step < 6; step++) {
                float until = Time.unscaledTime + 0.4f;
                while (Time.unscaledTime < until) {
                    for (int i = 0; i < 8; i++)
                        if (step < 4) CathedralRunner.Stride(cast[i], legs[i], step * Mathf.PI / 2f, 48f);
                        else cast[i].SetArm(step == 4 ? 80f : 160f);
                    yield return null;
                }
                cam.transform.position = place.position + new Vector3(0f, 0.2f, -14f);
                yield return new WaitForEndOfFrame();
                Texture2D t = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(dir, "run" + half + "_" + step + ".png"), t.EncodeToPNG());
                Destroy(t);
            }
            foreach (CommanderRig r in cast) Destroy(r.transform.parent.gameObject);
            yield return null;
        }
    }
}

// -close <folder>, together with another test: both commanders from close by, side by side, a picture whenever one of them moves an arm.
// -close <folder> -dead: every class falls, two by two; then it quits.
public class CloseUp : MonoBehaviour {
    static string dir;
    readonly Camera[] cams = new Camera[2];
    float next;
    int taken, state;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() {
        string[] args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-close");
        if (at < 0 || at + 1 >= args.Length || dir != null) return;
        dir = args[at + 1];
        DontDestroyOnLoad(new GameObject("[CloseUp]").AddComponent<CloseUp>().gameObject);
    }

    IEnumerator Start() {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-dead") < 0) yield break;
        yield return new WaitForSecondsRealtime(2f);
        for (int c = 0; c < Classes.Playable; c += 2) {
            BattleManager old = BattleManager.I;
            GameSession.Duel = new DuelOptions { p1Class = (HeroClass)c, p2Class = (HeroClass)(c + 1), p2Controller = ControllerType.Bot, botDifficulty = 1, theme = (ArenaTheme)(c / 2 % 5), seed = 12 + c };
            GameSession.StartDuel();
            float limit = Time.unscaledTime + 25f;
            while (Time.unscaledTime < limit && (BattleManager.I == null || BattleManager.I == old || BattleManager.I.State != BattleState.Aiming)) yield return null;
            yield return new WaitForSecondsRealtime(0.5f);
            foreach (Fortress f in BattleManager.I.fortresses) f.commander.Die("a test");
            for (int k = 0; k < 6; k++) {
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Take();
            }
        }
        Application.Quit();
    }

    void LateUpdate() {
        BattleManager bm = BattleManager.I;
        if (bm == null || bm.fortresses.Count < 2 || taken > 95) return;
        foreach (Canvas c in FindObjectsByType<Canvas>()) if (c.isRootCanvas) c.enabled = false;
        int now = 0;
        for (int i = 0; i < 2; i++) {
            if (cams[i] == null) {
                cams[i] = new GameObject("Close-up").AddComponent<Camera>();
                cams[i].depth = 100f + i;
                cams[i].rect = new Rect(0.5f * i, 0f, 0.5f, 1f);
                cams[i].fieldOfView = 20f;
            }
            Commander who = bm.fortresses[i].commander;
            cams[i].transform.position = who.transform.position + new Vector3(0f, who.IsAlive ? 1.05f : 0.4f, -7.5f);
            if (who.rig != null && who.titan == null) now = now * 31 + Mathf.RoundToInt(who.rig.Arm / 9f) * 7 + (who.IsAlive ? 0 : 5);
        }
        if (Time.unscaledTime < next || now == state || Array.IndexOf(Environment.GetCommandLineArgs(), "-dead") >= 0) return;
        next = Time.unscaledTime + 0.09f;
        state = now;
        StartCoroutine(Take());
    }

    IEnumerator Take() {
        yield return new WaitForEndOfFrame();
        Texture2D t = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(dir, "c_" + (taken++).ToString("00") + ".jpg"), t.EncodeToJPG(88));
        Destroy(t);
    }
}
