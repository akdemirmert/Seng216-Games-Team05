using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

// Automatic play-test, used only when the player is started with  -autotest <folder>  (never in normal play).
// Phase 1 (45 s): the ship lines up under enemies firing all the time and flies to any PowerUp; its shield is topped up so
// it survives. Phase 2: it stops firing and flies into enemies until it dies, then the test checks that the scene
// restarts with a fresh ship. Screenshots and report.txt go to the folder; errors and exceptions are counted.
public class AutoTest : MonoBehaviour {
    string dir;
    float t0;
    int errors, sceneLoads, maxGuns, maxScore, shots;
    float diedAt = -1f;
    readonly HashSet<string> enemyTypes = new HashSet<string>(), weaponTypes = new HashSet<string>();
    readonly Dictionary<string, int> absorbed = new Dictionary<string, int>();
    readonly List<string> errorLines = new List<string>(), notes = new List<string>();
    readonly HashSet<int> shotsTaken = new HashSet<int>();
    bool spawnedBoss, done;
    Enemy aim;

    static bool InReach(Vector3 p) { return Mathf.Abs(p.x) < 28f && p.y < 38f && p.y > -15f; }

    static readonly FieldInfo FireField = typeof(Hero).GetField("fireEvent", BindingFlags.Instance | BindingFlags.NonPublic);
    static readonly FieldInfo ShieldField = typeof(Hero).GetField("_shieldLevel", BindingFlags.Instance | BindingFlags.NonPublic);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() {
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) {
            if (args[i] == "-autotest") {
                Application.runInBackground = true;   // keep testing even if the window loses focus
                GameObject go = new GameObject("_AutoTest");
                DontDestroyOnLoad(go);
                go.AddComponent<AutoTest>().dir = args[i + 1];
            }
        }
    }

    void Awake() {
        Application.logMessageReceived += OnLog;
        SceneManager.sceneLoaded += (s, m) => { sceneLoads++; if (sceneLoads > 0) notes.Add("scene reloaded at " + (Time.time - t0).ToString("F1") + " s"); };
    }

    void Start() {
        Directory.CreateDirectory(dir);
        t0 = Time.time;
        Main main = FindAnyObjectByType<Main>();
        if (main != null) main.enemySpawnPerSecond = 1.2f;   // more traffic for the test
    }

    void OnLog(string msg, string stack, LogType type) {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) {
            errors++;
            if (errorLines.Count < 20) errorLines.Add(type + ": " + msg);
        }
        if (msg.StartsWith("Absorbed PowerUp: ")) {
            string k = msg.Substring(18);
            absorbed[k] = absorbed.TryGetValue(k, out int n) ? n + 1 : 1;
        }
    }

    void Update() {
        if (done) return;
        float t = Time.time - t0;
        Hero hero = Hero.S;

        foreach (Enemy e in FindObjectsByType<Enemy>()) enemyTypes.Add(e.GetType().Name);

        if (t > 2f && !spawnedBoss) {   // make sure the boss shows up at least once
            spawnedBoss = true;
            Main main = FindAnyObjectByType<Main>();
            foreach (GameObject p in main.prefabEnemies) {
                if (p.GetComponent<Enemy_4>() != null) {
                    Instantiate(p).transform.position = new Vector3(0f, 40f + 8f, 0f);
                    break;
                }
            }
        }

        if (t < 45f) {
            if (hero != null) {
                // stay alive
                if (hero.shieldLevel < 2f) ShieldField.SetValue(hero, 4f);
                // go for the nearest PowerUp, otherwise sweep along the bottom of the screen
                PowerUp best = null;
                float bestD = float.MaxValue;
                foreach (PowerUp p in FindObjectsByType<PowerUp>()) {
                    float d = (p.transform.position - hero.transform.position).sqrMagnitude;
                    if (d < bestD) { bestD = d; best = p; }
                }
                // otherwise line up under the lowest enemy that is on screen
                Vector3 target = new Vector3(Mathf.Sin(t * 0.7f) * 22f, -25f, 0f);
                if (best != null) {
                    target = best.transform.position;
                } else {
                    // keep shooting the same enemy until it is gone or out of reach, then pick the lowest one
                    if (aim == null || !InReach(aim.transform.position)) {
                        aim = null;
                        float lowest = float.MaxValue;
                        foreach (Enemy e in FindObjectsByType<Enemy>()) {
                            Vector3 ep = e.transform.position;
                            if (InReach(ep) && ep.y < lowest) { lowest = ep.y; aim = e; }
                        }
                    }
                    if (aim != null) target = new Vector3(aim.transform.position.x, -25f, 0f);
                }
                target.z = 0f;
                hero.transform.position = Vector3.MoveTowards(hero.transform.position, target, 45f * Time.deltaTime);
                // hold the trigger
                var fire = FireField.GetValue(hero) as Hero.WeaponFireDelegate;
                if (fire != null) fire();
                int guns = 0;
                foreach (Weapon w in hero.weapons) if (w.type != eWeaponType.none) { guns++; weaponTypes.Add(w.type.ToString()); }
                maxGuns = Mathf.Max(maxGuns, guns);
            }
            Shot(t, 10); Shot(t, 25); Shot(t, 40);
        } else if (diedAt < 0f) {
            if (hero == null) {
                diedAt = t;
                notes.Add("hero died at " + t.ToString("F1") + " s");
            } else {
                ShieldField.SetValue(hero, Mathf.Min(hero.shieldLevel, 0f));
                Enemy nearest = null;
                float bestD = float.MaxValue;
                foreach (Enemy e in FindObjectsByType<Enemy>()) {
                    float d = (e.transform.position - hero.transform.position).sqrMagnitude;
                    if (d < bestD) { bestD = d; nearest = e; }
                }
                if (nearest != null) {
                    Vector3 target = nearest.transform.position;
                    target.z = 0f;
                    hero.transform.position = Vector3.MoveTowards(hero.transform.position, target, 60f * Time.deltaTime);
                }
                if (t > 100f) Finish("hero did not die within 55 s of phase 2");
            }
        } else if (t > diedAt + 6f) {
            // the scene should have reloaded with a new ship carrying a single blaster
            Hero h = Hero.S;
            if (h == null) {
                Finish("no Hero after the restart");
            } else {
                int guns = 0;
                foreach (Weapon w in h.weapons) if (w.type != eWeaponType.none) guns++;
                notes.Add("after restart: Hero present, shield " + h.shieldLevel + ", guns " + guns + " (" + h.weapons[0].type + ")");
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, "shot_restart.png"));
                Finish(null);
            }
        }
        maxScore = Mathf.Max(maxScore, ReadScore());
    }

    void Shot(float t, int at) {
        if (t >= at && !shotsTaken.Contains(at)) {
            shotsTaken.Add(at);
            shots++;
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "shot_" + at.ToString("D2") + ".png"));
        }
    }

    static int ReadScore() {
        FieldInfo f = typeof(HUD).GetField("score", BindingFlags.Static | BindingFlags.NonPublic);
        return f != null ? (int)f.GetValue(null) : 0;
    }

    void Finish(string failure) {
        done = true;
        var sb = new StringBuilder();
        sb.AppendLine("RESULT: " + (failure == null && errors == 0 && sceneLoads >= 1 ? "PASS" : "FAIL" + (failure != null ? " - " + failure : "")));
        sb.AppendLine("errors/exceptions: " + errors);
        foreach (string e in errorLines) sb.AppendLine("  " + e);
        sb.AppendLine("scene reloads seen: " + sceneLoads);
        sb.AppendLine("enemy types seen: " + string.Join(", ", enemyTypes));
        sb.AppendLine("weapon types used: " + string.Join(", ", weaponTypes) + "; most guns at once: " + maxGuns);
        var ab = new List<string>();
        foreach (var kv in absorbed) ab.Add(kv.Key + " x" + kv.Value);
        sb.AppendLine("PowerUps absorbed: " + (ab.Count > 0 ? string.Join(", ", ab) : "none"));
        sb.AppendLine("best score: " + maxScore);
        foreach (string n in notes) sb.AppendLine(n);
        File.WriteAllText(Path.Combine(dir, "report.txt"), sb.ToString());
        Invoke(nameof(Quit), 1f);   // let the last screenshot finish
    }

    void Quit() { Application.Quit(); }
}
