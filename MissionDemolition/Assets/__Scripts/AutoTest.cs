using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

// Testing only, not part of the game: it does nothing unless the player is started with "-autotest <folder>". Then it
// checks the camera views, plays every level by itself (aimed shots at the goal, at most 6 per level), saves screenshots
// and report.txt in that folder, and quits.
public class AutoTest : MonoBehaviour {
    const int MaxShots = 6;

    string dir;
    readonly StringBuilder report = new StringBuilder();
    int errors;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() {
        string[] args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-autotest");
        if (i < 0 || i + 1 >= args.Length) return;
        Application.runInBackground = true;   // keep playing when the window loses focus
        AutoTest t = new GameObject("AutoTest").AddComponent<AutoTest>();
        t.dir = args[i + 1];
    }

    IEnumerator Start() {
        Directory.CreateDirectory(dir);
        Application.logMessageReceived += (msg, stack, type) => {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) {
                errors++;
                report.AppendLine("ERROR " + msg);
            }
        };
        Invoke(nameof(GiveUp), 300f);
        MissionDemolition md = FindAnyObjectByType<MissionDemolition>();
        Slingshot sling = FindAnyObjectByType<Slingshot>();

        yield return new WaitForSeconds(3f);
        Snap("0_show_both");
        md.SwitchView("Show Castle");
        yield return new WaitForSeconds(2.5f);
        Snap("0_show_castle");
        md.SwitchView("Show Slingshot");
        yield return new WaitForSeconds(2.5f);
        Snap("0_show_slingshot");

        for (int level = 0; level < md.levelMax; level++) {
            while (md.level != level || md.mode != GameMode.playing) yield return null;
            yield return new WaitForSeconds(level == 0 ? 0.2f : 2.5f);
            int shots = 0;
            while (!Goal.goalMet && shots < MaxShots) {
                Fire(sling, shots);
                shots++;
                yield return new WaitForSeconds(0.8f);
                if (shots == 1) Snap((level + 1) + "_a_flight");
                float until = Time.time + 10f;
                while (FollowCam.POI != null && FollowCam.POI.CompareTag("Projectile") && !Goal.goalMet && Time.time < until)
                    yield return null;
                yield return new WaitForSeconds(0.4f);
                if (shots == 1) Snap((level + 1) + "_b_after_first_shot");
            }
            if (Goal.goalMet) {
                report.AppendLine("level " + (level + 1) + ": goal hit with shot " + shots + " (Shots Taken shows " + md.shotsTaken + ")");
            } else {
                report.AppendLine("level " + (level + 1) + ": goal not hit in " + MaxShots + " shots, set by the test to go on");
                Goal.goalMet = true;
            }
            yield return new WaitForSeconds(0.7f);
            Snap((level + 1) + "_c_goal");
        }
        float t0 = Time.time;
        while (md.level != 0 && Time.time < t0 + 5f) yield return null;
        report.AppendLine("after the last level: level " + (md.level + 1) + " (mode " + md.mode + ")");
        Finish("done");
    }

    // A shot at the goal of the current castle, at a different angle every try (40, 47, 54... degrees).
    void Fire(Slingshot sling, int attempt) {
        Goal goal = FindAnyObjectByType<Goal>();
        Vector3 from = Slingshot.LAUNCH_POS, to = goal.transform.position;
        float angle = (40f + 7f * attempt) * Mathf.Deg2Rad;
        float dx = to.x - from.x, dy = to.y - from.y, g = -Physics.gravity.y;
        float d = 2f * Mathf.Cos(angle) * Mathf.Cos(angle) * (dx * Mathf.Tan(angle) - dy);
        float maxSpeed = sling.GetComponent<SphereCollider>().radius * sling.velocityMult;
        float speed = d > 0f ? Mathf.Min(Mathf.Sqrt(g * dx * dx / d), maxSpeed) : maxSpeed;
        GameObject p = Instantiate(sling.prefabProjectile, from, Quaternion.identity);
        p.GetComponent<Rigidbody>().linearVelocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * speed;
        FollowCam.POI = p;
        MissionDemolition.ShotFired();
    }

    void Snap(string name) {
        ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
    }

    void GiveUp() { Finish("timeout"); }

    void Finish(string status) {
        File.WriteAllText(Path.Combine(dir, "report.txt"), "status: " + status + "\nerrors: " + errors + "\n" + report);
        Application.Quit();
    }
}
