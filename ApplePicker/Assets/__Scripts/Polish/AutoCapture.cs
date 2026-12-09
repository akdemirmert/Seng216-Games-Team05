#if DEVELOPMENT_BUILD
using System.Collections;
using System.IO;
using UnityEngine;

// Development builds only: run the player with  -capture <folder>  to play a short
// scripted session and save screenshots (start screen, mid-run, game over).
// Used to check the build without a person at the keyboard; not in release builds.
public class AutoCapture : MonoBehaviour {
    static string folder;
    static int shot;
    static bool started;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() {
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) {
            if (args[i] == "-capture") folder = args[i + 1];
        }
        if (folder == null || started) return;
        started = true;
        Directory.CreateDirectory(folder);
        Application.runInBackground = true;   // keep running if the window loses focus
        Application.quitting += () => Debug.Log("[AutoCapture] quitting:\n" + System.Environment.StackTrace);
        GameObject go = new GameObject("AutoCapture");
        DontDestroyOnLoad(go);
        go.AddComponent<AutoCapture>();
    }

    bool steer;

    IEnumerator Start() {
        yield return new WaitForSecondsRealtime(1.5f);
        yield return Save("1_start");
        FindAnyObjectByType<GameFlow>().Begin();
        steer = true;
        yield return new WaitForSecondsRealtime(5.5f);
        yield return Save("2_play");
        yield return new WaitForSecondsRealtime(1.2f);
        yield return Save("3_play");
        steer = false;                      // stop catching so the run ends
        float t = 0f;
        while (t < 40f && !GameOverShowing()) { t += Time.unscaledDeltaTime; yield return null; }
        Debug.Log("[AutoCapture] game over showing: " + GameOverShowing() + " after " + t.ToString("0.0") + " s");
        yield return new WaitForSecondsRealtime(1.0f);
        yield return Save("4_gameover");
        Application.Quit();
    }

    // Runs after Basket.Update, so this position is what the physics step sees
    void LateUpdate() {
        if (!steer) return;
        Apple target = null;
        foreach (Apple a in FindObjectsByType<Apple>(FindObjectsSortMode.None)) {
            if (target == null || a.transform.position.y < target.transform.position.y) target = a;
        }
        if (target == null) return;
        foreach (Basket b in FindObjectsByType<Basket>(FindObjectsSortMode.None)) {
            Vector3 p = b.transform.position;
            p.x = target.transform.position.x;
            b.transform.position = p;
        }
    }

    static bool GameOverShowing() {
        GameFlow f = FindAnyObjectByType<GameFlow>();
        return f != null && f.gameOverPanel.activeInHierarchy;
    }

    // Capture, then wait until the file exists so the next step cannot change the frame first
    static IEnumerator Save(string name) {
        shot++;
        string path = Path.Combine(folder, name + ".png");
        ScreenCapture.CaptureScreenshot(path);
        float t = 0f;
        while (!File.Exists(path) && t < 5f) { t += Time.unscaledDeltaTime; yield return null; }
        yield return new WaitForSecondsRealtime(0.2f);
        Debug.Log("[AutoCapture] saved " + path + " " + File.Exists(path));
    }
}
#endif
