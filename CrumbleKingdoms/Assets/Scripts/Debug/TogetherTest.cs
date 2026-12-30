using System;
using System.IO;
using UnityEngine;

// -together <folder> [seconds], beside a test that plays one of the four scenes (-deimos fall, -lovers scene, -devourer 40, -musician 40): throws all four powers in the same frame
// as soon as all are ready, writes down every moment in which one is ready but refused, and photographs what follows. Ends the game after that many seconds of the fight (0: never).
public class TogetherTest : MonoBehaviour {
    static string dir;
    static float limit;
    float next, began = -1f, refused;
    int casts, most;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() {
        string[] args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-together");
        if (at < 0 || dir != null) return;
        dir = args[at + 1];
        if (at + 2 < args.Length) float.TryParse(args[at + 2], out limit);
        Directory.CreateDirectory(dir);
        DontDestroyOnLoad(new GameObject("[TogetherTest]").AddComponent<TogetherTest>().gameObject);
    }

    static void Note(string s) { File.AppendAllText(Path.Combine(dir, "together.txt"), s + "\n"); }

    void Update() {
        ClimbFight climb = FindAnyObjectByType<ClimbFight>();
        OrbFight orb = FindAnyObjectByType<OrbFight>();
        HollowPowers hollow = FindAnyObjectByType<HollowPowers>();
        CathedralPowers choir = FindAnyObjectByType<CathedralPowers>();
        Func<int, bool> use = climb != null ? climb.Use : orb != null ? orb.Use : hollow != null ? hollow.Use : choir != null ? choir.Use : null;
        if (use == null) return;
        Func<int, float> wait = climb != null ? climb.Waiting : orb != null ? orb.Waiting : hollow != null ? hollow.Waiting : (Func<int, float>)choir.Waiting;
        bool allowed = climb != null ? climb.Allowed : orb != null ? orb.Allowed : hollow != null ? hollow.Allowed : choir.Allowed;
        if (!allowed) return;
        float now = Time.unscaledTime;
        if (began < 0f) began = now;
        Commander rival = climb != null ? climb.victim.commander : orb != null ? orb.victim.commander : hollow != null ? FindAnyObjectByType<HollowFight>().victim.commander : FindAnyObjectByType<CathedralRun>().victim.commander;
        rival.hp = Mathf.Max(rival.hp, 60f);
        int n = 0;
        string what = "";
        if (wait(0) + wait(1) + wait(2) + wait(3) <= 0f) for (int i = 0; i < 4; i++) {
            if (use(i)) { n++; what += " " + (i + 1); } else refused += Time.unscaledDeltaTime;
        }
        if (n > 0) { casts += n; most = Mathf.Max(most, n); Note((now - began).ToString("0.00") + " s:" + what); }
        if (now >= next) { next = now + 0.2f; StartCoroutine(Photo((now - began).ToString("00.00", System.Globalization.CultureInfo.InvariantCulture))); }
        if (limit > 0f && now - began > limit) { Note(casts + " casts, at most " + most + " in one frame, ready but refused for " + refused.ToString("0.00") + " s"); limit = -1f; Application.Quit(); }
    }

    System.Collections.IEnumerator Photo(string name) {
        yield return new WaitForEndOfFrame();
        Texture2D t = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(dir, "t" + name + ".jpg"), t.EncodeToJPG(80));
        Destroy(t);
    }
}
