using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// -night <mode> <folder> [list]: looks for plain mistakes on the screen and on the ground, writes report.txt and photographs. Silent.
//   hud 0,1,2      a duel with each of these classes: texts, buttons, tooltips, who stands where, the floor broken under player 2
//   rise 9,10      the same after they have transformed (the rival cannot die in the scene)
//   levels 0,1,2   campaign levels: overview, every fortress, does it stand still
//   themes 0,1,2   (theme * 2 + night) sky, sea and islands from where the camera can get
//   menu           every page and tab
//   leave 10,11    the battle restarted out of the played part of a scene, and what is left over of it
//   end 0,1,2,3    a battle won or lost: banners, result screen, its buttons
//   match 0,1      a whole campaign level (0) and a whole duel (1) from the title page with mouse and keyboard events, result screen, once more, back to the menu
//   cam 0,1        bots with each of these classes: is the shot always in the picture
public class NightTest : MonoBehaviour {
    static string mode, dir;
    static int[] list;
    static int errors, found;
    static bool quiet;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() {
        string[] args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-night");
        if (at < 0 || at + 2 >= args.Length || dir != null) return;
        mode = args[at + 1];
        dir = args[at + 2];
        list = at + 3 < args.Length && char.IsDigit(args[at + 3][0]) ? args[at + 3].Split(',').Select(int.Parse).ToArray() : new[] { 0 };
        Directory.CreateDirectory(dir);
        Application.runInBackground = true;
        SaveData.Disabled = true;
        HeroClass saved = SaveData.LastClass;              // Next Level writes it whatever Disabled says
        Application.quitting += () => SaveData.LastClass = saved;
        Application.logMessageReceived += (m, s, t) => { if (t == LogType.Error || t == LogType.Exception) { errors++; Note("ERROR " + m + " " + s.Split('\n')[0]); } };
        DontDestroyOnLoad(new GameObject("[NightTest]").AddComponent<NightTest>().gameObject);
    }

    static void Note(string s) { File.AppendAllText(Path.Combine(dir, "report.txt"), s + "\n"); }
    static void Bad(string s) { found++; Note("  ! " + s); }
    void LateUpdate() { AudioListener.volume = 0f; }

    static IEnumerator Photo(string name) {
        yield return new WaitForEndOfFrame();
        Texture2D t = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(dir, name + ".jpg"), t.EncodeToJPG(88));
        Destroy(t);
    }

    static IEnumerator Until(Func<bool> done, float limit) { for (float t = 0f; t < limit && !done(); t += Time.unscaledDeltaTime) yield return null; }
    static WaitForSecondsRealtime Wait(float s) { return new WaitForSecondsRealtime(s); }
    static BattleManager Bm => BattleManager.I;
    static bool Mine => Bm != null && Bm.State == BattleState.Aiming && Bm.Human.Active != null;

    // ------------------------------------------------------------------ the screen
    static float Alpha(Component c) {
        float a = 1f;
        for (Transform t = c.transform; t != null; t = t.parent) if (t.TryGetComponent(out CanvasGroup g)) a *= g.alpha;
        return a;
    }

    static Rect OnScreen(RectTransform rt, Vector3 min, Vector3 max) {
        Vector3 a = rt.TransformPoint(min), b = rt.TransformPoint(max), c = rt.TransformPoint(new Vector3(min.x, max.y)), d = rt.TransformPoint(new Vector3(max.x, min.y));
        float x0 = Mathf.Min(Mathf.Min(a.x, b.x), Mathf.Min(c.x, d.x)), x1 = Mathf.Max(Mathf.Max(a.x, b.x), Mathf.Max(c.x, d.x));
        float y0 = Mathf.Min(Mathf.Min(a.y, b.y), Mathf.Min(c.y, d.y)), y1 = Mathf.Max(Mathf.Max(a.y, b.y), Mathf.Max(c.y, d.y));
        return Rect.MinMaxRect(x0, y0, x1, y1);
    }

    static string Where(Transform t) {
        string s = t.name;
        for (int i = 0; i < 4 && t.parent != null; i++) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }

    static bool Off(Rect r) { return r.xMin < -2f || r.yMin < -2f || r.xMax > Screen.width + 2f || r.yMax > Screen.height + 2f; }
    static string Say(Rect r) { return "(" + r.xMin.ToString("0") + "," + r.yMin.ToString("0") + " " + r.width.ToString("0") + "x" + r.height.ToString("0") + ")"; }
    static float Share(Rect a, Rect b) {
        float w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
        return w <= 0f || h <= 0f ? 0f : w * h / Mathf.Max(1f, Mathf.Min(a.width * a.height, b.width * b.height));
    }

    static readonly HashSet<string> told = new HashSet<string>();
    static void Tell(string s) { if (told.Add(s)) Bad(s); }

    static void Screen_(string at) {
        told.Clear();
        Note("-- " + at);
        List<(string name, Rect r, Transform t, int order)> texts = new List<(string, Rect, Transform, int)>(), buttons = new List<(string, Rect, Transform, int)>();
        foreach (TextMeshProUGUI t in FindObjectsByType<TextMeshProUGUI>()) {
            if (!t.isActiveAndEnabled || string.IsNullOrWhiteSpace(t.text) || t.color.a * Alpha(t) < 0.4f || t.canvas == null || !t.canvas.isRootCanvas && t.canvas.rootCanvas == null) continue;
            t.ForceMeshUpdate();
            string shown = t.GetParsedText();
            if (string.IsNullOrWhiteSpace(shown)) continue;
            string name = "\"" + (shown.Length > 46 ? shown.Substring(0, 46) + "..." : shown).Replace("\n", " / ") + "\"";
            Bounds b = t.textBounds;
            Rect r = OnScreen(t.rectTransform, b.min, b.max), box = t.rectTransform.rect;
            float unit = Mathf.Max(0.01f, t.rectTransform.lossyScale.x);
            if (t.isTextTruncated) Tell("cut off: " + name + " in " + Where(t.transform));
            if (b.size.x > box.width + 3f && box.width > 0f) Tell("wider than its place by " + (b.size.x - box.width).ToString("0") + ": " + name + " in " + Where(t.transform));
            if (b.size.y > box.height + 8f && box.height > 0f && t.textWrappingMode != TextWrappingModes.NoWrap) Tell("taller than its place by " + (b.size.y - box.height).ToString("0") + ": " + name + " in " + Where(t.transform));
            if (Off(r)) Tell("off the screen " + Say(r) + ": " + name + " in " + Where(t.transform));
            if (t.fontSize * unit < 8.5f * Screen.height / 720f) Tell("tiny, " + (t.fontSize * unit * 1080f / Screen.height).ToString("0.0") + " of 1080: " + name + " in " + Where(t.transform));
            foreach (char c in shown) if (!char.IsWhiteSpace(c) && c != '\u200B' && !t.font.HasCharacter(c, true)) Tell("no such letter in the font: " + (int)c + " in " + name);
            texts.Add((name, r, t.transform, t.canvas.rootCanvas.sortingOrder));
        }
        foreach (UIButton b in FindObjectsByType<UIButton>()) {
            if (!b.isActiveAndEnabled || Alpha(b) < 0.4f) continue;
            RectTransform rt = (RectTransform)b.transform;
            Rect r = OnScreen(rt, rt.rect.min, rt.rect.max);
            if (r.width > Screen.width * 0.9f) continue;
            string name = "button " + b.name + (b.label != null ? " \"" + b.label.text + "\"" : "");
            if (Off(r)) Tell("off the screen " + Say(r) + ": " + name);
            buttons.Add((name, r, b.transform, rt.GetComponentInParent<Canvas>().rootCanvas.sortingOrder));
        }
        for (int i = 0; i < texts.Count; i++) for (int j = i + 1; j < texts.Count; j++)
            if (texts[i].order == texts[j].order && Share(texts[i].r, texts[j].r) > 0.12f) Tell("text over text: " + texts[i].name + Say(texts[i].r) + " and " + texts[j].name + Say(texts[j].r));
        for (int i = 0; i < buttons.Count; i++) {
            for (int j = i + 1; j < buttons.Count; j++)
                if (buttons[i].order == buttons[j].order && Share(buttons[i].r, buttons[j].r) > 0.06f && !buttons[i].t.IsChildOf(buttons[j].t) && !buttons[j].t.IsChildOf(buttons[i].t)) Tell("button over button: " + buttons[i].name + Say(buttons[i].r) + " and " + buttons[j].name + Say(buttons[j].r));
            foreach (var t in texts)
                if (t.order == buttons[i].order && !t.t.IsChildOf(buttons[i].t) && Share(t.r, buttons[i].r) > 0.12f) Tell("text over button: " + t.name + Say(t.r) + " and " + buttons[i].name + Say(buttons[i].r));
        }
    }

    // ------------------------------------------------------------------ the ground
    static void Stand(string at) {
        foreach (Fortress f in Bm.fortresses) {
            Commander c = f.commander;
            if (c == null || c.dead) { Note("   " + at + " " + f.DisplayName + " " + f.HeroClass + ": dead, " + (c != null ? c.deathCause : "none")); continue; }
            Vector3 feet = c.transform.position;
            float under = float.MinValue;
            string on = "nothing";
            foreach (RaycastHit h in Physics.SphereCastAll(feet + Vector3.up * 1f, 0.2f, Vector3.down, 8f, Layers.GroundMask | Layers.BlockMask))
                if (h.distance > 0f && h.point.y > under) { under = h.point.y; on = h.collider.name; }
            float deepest = 0f;
            string into = "";
            foreach (Collider o in Physics.OverlapCapsule(feet + Vector3.up * 0.32f, feet + Vector3.up * 1.28f, 0.31f, Layers.GroundMask | Layers.BlockMask))
                if (Physics.ComputePenetration(c.col, c.transform.position, c.transform.rotation, o, o.transform.position, o.transform.rotation, out _, out float d) && d > deepest) { deepest = d; into = o.name; }
            float low = float.MaxValue, high = float.MinValue;
            string lowest = "";
            if (c.rig != null)
                foreach (Renderer r in c.rig.GetComponentsInChildren<Renderer>()) {
                    if (!r.enabled || !(r is MeshRenderer || r is SkinnedMeshRenderer) || r.bounds.size.y > 5f || r.bounds.size.sqrMagnitude < 1e-6f) continue;
                    if (r.bounds.min.y < low) { low = r.bounds.min.y; lowest = r.name; }
                    high = Mathf.Max(high, r.bounds.max.y);
                }
            string s = "   " + at + " " + f.DisplayName + " " + f.HeroClass + ": feet " + feet.y.ToString("0.00") + " on " + on + " " + (feet.y - under).ToString("0.00") + ", figure from " + (low - feet.y).ToString("0.00") + " (" + lowest + ") to " + (high - feet.y).ToString("0.00");
            Note(s);
            if (feet.y - under > 0.12f || feet.y - under < -0.08f) Bad(f.HeroClass + " stands " + (feet.y - under).ToString("0.00") + " over " + on);
            if (deepest > 0.06f) Bad(f.HeroClass + " is " + deepest.ToString("0.00") + " inside " + into);
            if (low - feet.y < -0.12f) Bad(f.HeroClass + ": " + lowest + " is " + (feet.y - low).ToString("0.00") + " under the floor");
            if (low - feet.y > 0.2f) Bad(f.HeroClass + " hangs " + (low - feet.y).ToString("0.00") + " over the floor");
        }
    }

    static IEnumerator Look(Vector3 at, Vector3 euler, float far, string name) {
        BattleCamera.I.enabled = false;
        Quaternion q = Quaternion.Euler(euler);
        Camera.main.transform.SetPositionAndRotation(at - q * Vector3.forward * far, q);
        yield return Wait(0.25f);
        yield return Photo(name);
        BattleCamera.I.enabled = true;
    }

    static IEnumerator Fight(bool skip = true) {
        BattleManager old = Bm;
        SceneFader.Load(GameSession.BattleScene);
        yield return Until(() => Bm != null && Bm != old && Bm.State == BattleState.Intro, 25f);
        yield return Wait(0.8f);
        if (!skip) yield break;
        Bm.SkipIntro();
        yield return Until(() => Mine, 20f);
        yield return Wait(2.1f);            // the hot-seat card is gone
    }

    static void Duel(int a, int b, int look, bool bots = false) {
        GameSession.Mode = GameMode.Duel;
        GameSession.Duel = new DuelOptions { p1Class = (HeroClass)a, p2Class = (HeroClass)b, p2Controller = bots ? ControllerType.Bot : ControllerType.Human, botDifficulty = 3, theme = (ArenaTheme)(look % 5), night = look / 5 % 2 == 1, wind = true, seed = 12 + a, firstTeam = 0 };
    }

    static TooltipTrigger Slot(int i) {
        foreach (TooltipTrigger t in FindObjectsByType<TooltipTrigger>()) if (t.name == "Slot " + (i + 1)) return t;
        return null;
    }

    // ------------------------------------------------------------------ the modes
    IEnumerator Hud() {
        foreach (int c in list) {
            int other = (c + 5) % Classes.Playable;
            Duel(c, other, c);
            string n = ((HeroClass)c).ToString();
            yield return Fight(false);
            yield return Photo(n + "_intro");
            Bm.SkipIntro();
            yield return Until(() => Bm.State == BattleState.TurnStart, 10f);
            yield return Wait(0.5f);
            yield return Photo(n + "_ready");
            yield return Until(() => Mine, 20f);
            yield return Wait(2.1f);
            Bm.Human.SimulateAim(62f, 0.88f);
            yield return Wait(0.6f);
            Screen_(n + " vs " + (HeroClass)other + ", aiming");
            Stand("start");
            yield return Photo(n + "_aim");
            int longest = 0;
            for (int i = 0; i < 4; i++) if (Bm.Current.Weapon(i).description.Length > Bm.Current.Weapon(longest).description.Length) longest = i;
            for (int i = 0; i < 4; i++) {
                TooltipTrigger t = Slot(i);
                t.OnPointerEnter(new PointerEventData(EventSystem.current));
                yield return Wait(0.3f);
                Screen_(n + " tooltip " + (i + 1));
                if (i == longest) yield return Photo(n + "_tip");
                t.OnPointerExit(new PointerEventData(EventSystem.current));
            }
            foreach (Fortress f in Bm.fortresses) {
                float s = f.Facing;
                yield return Look(f.commander.transform.position + new Vector3(0f, 0.9f, 0f), new Vector3(6f, 14f * s, 0f), 8f, n + (f.index == 0 ? "_left" : "_right_" + f.HeroClass));
            }
            // the floor breaks under both of them
            foreach (Fortress f in Bm.fortresses) { f.commander.maxHP = f.commander.hp = 9999f; foreach (Block b in f.blocks.ToArray()) if (b != null) b.Crumble(); }
            yield return Wait(4f);
            Stand("floor gone");
            foreach (Fortress f in Bm.fortresses) yield return Look(f.commander.transform.position + new Vector3(0f, 0.9f, 0f), new Vector3(6f, 14f * f.Facing, 0f), 8f, n + (f.index == 0 ? "_downleft" : "_downright"));
        }
    }

    IEnumerator Rise() {
        foreach (int c in list) {
            Duel(c, c == 0 ? 2 : 0, c == (int)HeroClass.Deimos ? 0 : c);
            string n = ((HeroClass)c).ToString();
            yield return Fight();
            foreach (Fortress f in Bm.fortresses) if (f.index == 1) f.commander.maxHP = f.commander.hp = 99999f;
            Bm.fortresses[0].commander.maxHP = Bm.fortresses[0].commander.hp = c == (int)HeroClass.Empress ? 50f : 500f;
            Screen_(n + " before");
            if (c == (int)HeroClass.Professor) { QuickTransform.Call(); }
            else QuickTransform.Call();
            yield return Until(() => BattleHUD.Cinematic, 25f);
            Note(n + ": scene " + BattleHUD.Cinematic);
            float began = Time.unscaledTime;
            yield return Until(() => !BattleHUD.Cinematic, 260f);
            Note(n + ": scene over after " + (Time.unscaledTime - began).ToString("0") + " s, time scale " + Time.timeScale + ", " + Bm.State + ", now " + Bm.fortresses[0].HeroClass);
            for (int i = 0; i < 4; i++) { yield return Wait(0.6f); yield return Photo(n + "_back" + i); }
            for (int turn = 0; turn < 4; turn++) {
                yield return Until(() => Mine || Bm.State == BattleState.Finished, 40f);
                if (!Mine) { Note(n + ": " + Bm.State); break; }
                yield return Wait(2.3f);
                if (!Mine) continue;
                Fortress f = Bm.Current;
                int slot = f.index == 0 ? turn / 2 : 0;
                f.cooldowns[slot] = 0;
                Bm.Human.SelectSlot(slot);
                yield return Wait(0.2f);
                Bm.Human.SimulateAim(50f, 0.7f);
                yield return Wait(0.7f);
                Screen_(n + " after, turn " + turn + " of " + f.HeroClass);
                Stand("after");
                yield return Photo(n + "_after" + turn);
                if (turn == 0) foreach (Fortress g in Bm.fortresses) yield return Look(g.commander.transform.position + new Vector3(0f, 0.9f, 0f), new Vector3(6f, 14f * g.Facing, 0f), 8f, n + (g.index == 0 ? "_afterleft" : "_afterright"));
                if (f.SelectedWeapon.selfCast) Bm.Human.GetType().GetMethod("FireNow", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(Bm.Human, null); else Bm.Human.SimulateFire();
                yield return Wait(1.5f);
                yield return Photo(n + "_shot" + turn);
                yield return Until(() => Bm.State != BattleState.Resolving, 30f);
            }
        }
    }

    // How far does every fortress of a level slide sideways once it is awake, and does it come to rest?
    IEnumerator Slide() {
        foreach (int w0 in list) {
            int v = w0 % 100, how = w0 / 100;
            GameSession.Mode = GameMode.Campaign; GameSession.LevelIndex = v; GameSession.PlayerClass = (HeroClass)((v * 3 + 1) % Classes.Playable);
            yield return Fight();
            yield return Wait(0.5f);
            Block[][] all = Bm.fortresses.Select(f => f.blocks.ToArray()).ToArray();
            float[][] was = all.Select(a => a.Select(b => b.transform.position.x).ToArray()).ToArray();
            foreach (Block[] a in all) foreach (Block b in a) {
                if (how > 0) { b.rb.solverIterations = new[] { 0, 12, 40, 80, 120, 200 }[how]; b.rb.solverVelocityIterations = new[] { 0, 4, 10, 20, 30, 50 }[how]; }
                b.rb.WakeUp();
            }
            Physics.simulationMode = SimulationMode.Script;            // what a step costs with everything awake
            System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
            double most = 0.0;
            for (int i = 0; i < 25; i++) { double was0 = clock.Elapsed.TotalMilliseconds; Physics.Simulate(Time.fixedDeltaTime); most = Math.Max(most, clock.Elapsed.TotalMilliseconds - was0); }
            Physics.simulationMode = SimulationMode.FixedUpdate;
            string s = "slide " + (v + 1) + " how " + how + " (" + all.Sum(a => a.Length) + " blocks, a step " + (clock.Elapsed.TotalMilliseconds / 25.0).ToString("0.00") + " ms, at most " + most.ToString("0.00") + "):";
            foreach (float t in new[] { 1f, 2f, 4f, 5f }) {
                yield return new WaitForSeconds(t);
                s += " |";
                for (int k = 0; k < all.Length; k++) { float w = 0f; for (int i = 0; i < all[k].Length; i++) if (all[k][i] != null && Mathf.Abs(all[k][i].transform.position.x - was[k][i]) > Mathf.Abs(w)) w = all[k][i].transform.position.x - was[k][i]; s += " " + w.ToString("0.00"); }
            }
            Note(s + " | awake " + all.Sum(a => a.Count(b => b != null && !b.rb.IsSleeping())) + ", lost " + all.Sum(a => a.Count(b => b == null)));
            foreach (Fortress f in Bm.fortresses) {
                string l = "     " + f.DisplayName + " (" + f.setup.style + ", tier " + f.setup.tier + "): him " + f.commander.rb.linearVelocity.magnitude.ToString("0.00") + (f.commander.rb.IsSleeping() ? " asleep" : "");
                foreach (Block b in f.blocks.Where(b => b != null && !b.rb.IsSleeping()).OrderByDescending(b => b.rb.linearVelocity.magnitude).Take(4)) l += "; " + b.name + " " + b.size.ToString("0.0") + " at " + b.transform.localPosition.ToString("0.0") + " v " + b.rb.linearVelocity.ToString("0.00") + " spin " + b.rb.angularVelocity.z.ToString("0.00");
                Note(l);
            }
        }
    }

    IEnumerator Levels() {
        foreach (int i in list) {
            GameSession.Mode = GameMode.Campaign;
            GameSession.LevelIndex = i;
            GameSession.PlayerClass = (HeroClass)((i * 3 + 1) % Classes.Playable);
            yield return Fight(false);
            string n = "level" + (i + 1).ToString("00");
            Vector3[][] was = Bm.fortresses.Select(f => f.blocks.Select(b => b.transform.position).ToArray()).ToArray();
            Block[][] all = Bm.fortresses.Select(f => f.blocks.ToArray()).ToArray();
            yield return Photo(n + "_intro");
            Bm.SkipIntro();
            yield return Until(() => Mine, 20f);
            yield return Wait(2.4f);
            Screen_(n + " with " + GameSession.PlayerClass);
            Stand("start");
            yield return Photo(n + "_over");
            foreach (Fortress f in Bm.fortresses)
                yield return Look(f.GetBounds().center, new Vector3(4f, 0f, 0f), 22f, n + "_f" + f.index + "_" + f.HeroClass);
            foreach (Fortress f in Bm.fortresses) foreach (Block b in f.blocks) b.rb.WakeUp();
            yield return Wait(5f);
            for (int k = 0; k < all.Length; k++) {
                float worst = 0f;
                int lost = 0;
                string which = "";
                for (int b = 0; b < all[k].Length; b++) {
                    if (all[k][b] == null) { lost++; continue; }
                    float d = Vector3.Distance(all[k][b].transform.position, was[k][b]);
                    if (d > 0.1f) which += " " + all[k][b].name + was[k][b].ToString("0.0") + "->" + all[k][b].transform.position.ToString("0.0") + all[k][b].size.ToString("0.0");
                    worst = Mathf.Max(worst, d);
                }
                Note("   " + Bm.fortresses[k].DisplayName + ": walls " + (Bm.fortresses[k].Integrity * 100f).ToString("0") + "%, moved at most " + worst.ToString("0.00") + ", lost " + lost);
                if (worst > 0.12f || lost > 0) Bad(n + " " + Bm.fortresses[k].DisplayName + " does not stand still: " + worst.ToString("0.00") + ", lost " + lost + which);
            }
            yield return Look(Bm.fortresses[0].GetBounds().center, new Vector3(4f, 0f, 0f), 22f, n + "_woken");
            if (Bm.fortresses.Count > 2) {                     // a crowd of effects on everybody
                foreach (Fortress f in Bm.fortresses) { for (int k = 0; k < 4; k++) { Fake e = new GameObject("Fake").AddComponent<Fake>(); e.on = f; e.text = new[] { "Poison 2", "Slowed 1", "Anteater 4", "Music 3" }[k]; } f.launchSpeedScale = 0.75f; }
                yield return Wait(0.5f);
                Screen_(n + " many effects");
                yield return Photo(n + "_chips");
            }
        }
    }

    class Fake : TurnEffect { public Fortress on; public string text; public override Fortress StatusOn => on; public override string StatusText => text; }

    IEnumerator Themes() {
        foreach (int i in list) {
            GameSession.Mode = GameMode.Duel;
            GameSession.Duel = new DuelOptions { p1Class = HeroClass.Soldier, p2Class = HeroClass.Wizard, p2Controller = ControllerType.Human, theme = (ArenaTheme)(i / 2), night = i % 2 == 1, wind = false, seed = 7, firstTeam = 0 };
            yield return Fight();
            string n = (ArenaTheme)(i / 2) + (i % 2 == 1 ? "Night" : "");
            yield return Photo(n + "_over");
            yield return Look(new Vector3(0f, 10f, 0f), new Vector3(4f, 0f, 0f), 110f, n + "_far");
            yield return Look(new Vector3(-24f, 3f, 0f), new Vector3(4f, 0f, 0f), 34f, n + "_left");
            yield return Look(new Vector3(24f, 0f, 0f), new Vector3(4f, 0f, 0f), 18f, n + "_right");
            yield return Look(new Vector3(0f, 75f, 0f), new Vector3(4f, 0f, 0f), 34f, n + "_high");
            yield return Look(new Vector3(130f, 8f, 0f), new Vector3(4f, 0f, 0f), 34f, n + "_edge");
            yield return Look(new Vector3(-130f, 8f, 0f), new Vector3(4f, 0f, 0f), 110f, n + "_edgefar");
        }
    }

    IEnumerator Menu() {
        yield return Wait(2f);
        MainMenuUI ui = FindAnyObjectByType<MainMenuUI>();
        BindingFlags all = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        foreach (string page in new[] { "title", "class", "levels", "settings", "duel", "howto" }) {
            ui.Show(page);
            yield return Wait(2.2f);
            Screen_("page " + page);
            yield return Photo("page_" + page);
        }
        foreach (string tab in new[] { "Rules", "Weapons" }) {
            foreach (UIButton b in FindObjectsByType<UIButton>()) if (b.name == "Button " + tab) b.onClick();
            yield return Wait(0.6f);
            Screen_("howto " + tab);
            yield return Photo("howto_" + tab);
        }
        for (int i = 1; i < 7; i++) {
            UIButton next = null;
            foreach (UIButton b in FindObjectsByType<UIButton>()) if (b.transform.parent.name == "Pager" && ((RectTransform)b.transform).anchorMin.x > 0.5f) next = b;
            next.onClick();
            yield return Wait(0.4f);
            Screen_("howto weapons " + (i + 1));
            yield return Photo("howto_Weapons" + (i + 1));
        }
        ui.Show("levels");
        yield return Wait(1f);
        for (int i = 0; i < LevelDefs.Count; i++) {
            foreach (UIButton b in FindObjectsByType<UIButton>()) if (b.name == "Level " + (i + 1)) b.onHover();
            yield return Wait(i == 9 ? 2.2f : 0.5f);
            Screen_("road " + (i + 1));
            if (i % 3 == 0) yield return Photo("road" + (i + 1));
        }
        ui.Show("settings");
        yield return Wait(1f);
        foreach (UIButton b in FindObjectsByType<UIButton>()) if (b.name == "Button Reset progress") b.onClick();
        yield return Wait(0.5f);
        Screen_("settings, sure?");
        yield return Photo("settings_sure");
        ui.Show("duel");
        yield return Wait(1f);
        MenuFighterPage fp = FindObjectsByType<MenuFighterPage>().First(p => p.isActiveAndEnabled);
        MethodInfo choose = typeof(MenuFighterPage).GetMethod("Choose", all);
        choose.Invoke(fp, new object[] { 10 });
        yield return Wait(1f);
        Screen_("duel, second");
        yield return Photo("duel_second");
        choose.Invoke(fp, new object[] { 14 });
        yield return Wait(2.2f);
        Screen_("duel, arena");
        yield return Photo("duel_arena");
    }

    static UIButton Pressed(string name) { foreach (UIButton b in FindObjectsByType<UIButton>()) if (b.name == name && b.isActiveAndEnabled) return b; return null; }

    IEnumerator Leave() {
        foreach (int c in list) {
            Duel(c, 0, c);
            string n = ((HeroClass)c).ToString();
            yield return Fight();
            foreach (Fortress f in Bm.fortresses) f.commander.maxHP = f.commander.hp = 99999f;
            QuickTransform.Call();
            yield return Until(() => BattleHUD.Fighting, 200f);
            Note(n + ": played part " + BattleHUD.Fighting);
            yield return Wait(3f);
            BattleHUD hud = FindAnyObjectByType<BattleHUD>();
            BindingFlags all = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(BattleHUD).GetMethod("Pause", all).Invoke(hud, null);
            yield return Wait(0.8f);
            Screen_(n + " paused in the scene");
            yield return Photo(n + "_pause");
            BattleManager old = Bm;
            Pressed("Button Restart").onClick();
            yield return Until(() => Bm != null && Bm != old && Bm.State == BattleState.Intro, 25f);
            yield return Wait(1.2f);
            yield return Photo(n + "_intro");
            Bm.SkipIntro();
            yield return Until(() => Mine, 20f);
            yield return Wait(2.4f);
            Note(n + " restarted: cinematic " + BattleHUD.Cinematic + ", fighting " + BattleHUD.Fighting + ", scale " + Time.timeScale + ", gravity " + Physics.gravity.y + ", field " + (Battleground.I != null) + ", called " + QuickTransform.Called + ", class " + Bm.fortresses[0].HeroClass);
            Screen_(n + " restarted");
            yield return Photo(n + "_again");
            foreach (GameObject g in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) if (g.activeInHierarchy) Note("      root " + g.name);
            typeof(BattleHUD).GetMethod("Pause", all).Invoke(FindAnyObjectByType<BattleHUD>(), null);
            yield return Wait(0.8f);
            Screen_(n + " paused");
            yield return Photo(n + "_menu");
            Pressed("Button Settings").onClick();
            yield return Wait(0.4f);
            Screen_(n + " pause settings");
            yield return Photo(n + "_settings");
            Pressed("Button Back").onClick();
            yield return Wait(0.2f);
            Pressed("Button Main Menu").onClick();
            yield return Until(() => FindAnyObjectByType<MainMenuUI>() != null, 15f);
            yield return Wait(3f);
            Note(n + " menu: scale " + Time.timeScale + ", cinematic " + BattleHUD.Cinematic);
            Screen_(n + " back in the menu");
            yield return Photo(n + "_home");
        }
    }

    IEnumerator Ended(string n) {
        yield return Until(() => Bm.State == BattleState.Collapse, 20f);
        yield return Wait(0.7f);
        Screen_(n + " banner");
        yield return Photo(n + "_banner");
        yield return Until(() => Bm.State == BattleState.Finished, 20f);
        yield return Wait(4f);
        Screen_(n + " result");
        yield return Photo(n + "_result");
    }

    IEnumerator Press(string button, string n) {
        BattleManager old = Bm;
        UIButton b = Pressed(button);
        if (b == null) { Bad(n + ": no " + button); yield break; }
        b.onClick();
        yield return Until(() => Bm != null && Bm != old && Bm.State == BattleState.Intro || FindAnyObjectByType<MainMenuUI>() != null, 20f);
        yield return Wait(2.5f);
        Note("   " + n + ", " + button + ": " + (Bm != null && Bm != old ? Bm.Setup.title + " / " + Bm.Setup.subtitle : "menu") + ", scale " + Time.timeScale);
        yield return Photo(n + "_" + button.Replace("Button ", "").Replace(" ", ""));
    }

    IEnumerator End() {
        foreach (int k in list) {
            string n = new[] { "hotseat", "bot", "won", "lost" }[k];
            if (k < 2) Duel(1, 10, 3, k == 1);
            else { GameSession.Mode = GameMode.Campaign; GameSession.LevelIndex = k == 2 ? 7 : 8; GameSession.PlayerClass = HeroClass.Dali; }
            yield return Fight();
            if (k == 1) {                               // whose transformation does the button talk about on the bot's turn?
                Bm.Human.SelectSlot(1);
                foreach (Fortress f in Bm.fortresses) f.commander.maxHP = f.commander.hp = 9999f;
                Note("   his turn: " + FindObjectsByType<UIButton>().Where(b => b.label != null && b.label.text.StartsWith("TRANSFORM")).Select(b => b.label.text).FirstOrDefault());
                Bm.Human.SimulateAim(40f, 0.3f);
                yield return Wait(0.3f);
                Bm.Human.SimulateFire();
                yield return Until(() => Bm.State == BattleState.Aiming && !Bm.Current.IsHuman, 40f);
                yield return Wait(0.3f);
                Note("   the bot's turn: " + FindObjectsByType<UIButton>().Where(b => b.label != null && b.label.text.StartsWith("TRANSFORM")).Select(b => b.label.text).FirstOrDefault());
                Screen_(n + " aims");
                yield return Photo(n + "_aims");
                yield return Until(() => Mine, 60f);
            }
            if (k == 2) {                               // the clocks
                Bm.Human.SimulateAim(40f, 0.3f);
                yield return Wait(0.3f);
                Bm.Human.SimulateFire();
                yield return Until(() => Bm.State == BattleState.Aiming && !Bm.Current.IsHuman, 60f);
                yield return Until(() => Mine, 90f);
                Note("   back: " + Bm.RewindTime(Bm.fortresses[0]));
                yield return Wait(0.8f);
                Screen_(n + " clocks");
                yield return Photo(n + "_clocks");
                yield return Until(() => Mine, 60f);
                yield return Wait(2f);
            }
            foreach (Fortress f in Bm.fortresses) if (f.CommanderAlive && (k == 3 ? f.index == 0 : f.index > 0)) f.commander.Die("Crushed by falling blocks");
            Bm.Human.SimulateAim(60f, 0.2f);
            yield return Wait(0.3f);
            if (Mine) Bm.Human.SimulateFire();
            yield return Ended(n);
            if (k == 2) { yield return Press("Button Next Level", n); Bm.SkipIntro(); yield return Until(() => Mine, 20f); continue; }
            yield return Press(k == 3 ? "Button Retry" : "Button Rematch", n);
            Bm.SkipIntro();
            yield return Until(() => Mine || Bm.State == BattleState.Aiming, 20f);
            foreach (Fortress f in Bm.fortresses) if (f.CommanderAlive && f.index > 0) f.commander.Die("Crushed by falling blocks");
            yield return Until(() => Bm.State == BattleState.Finished || Mine, 60f);
            if (Mine) { Bm.Human.SimulateAim(60f, 0.2f); yield return Wait(0.3f); Bm.Human.SimulateFire(); }
            yield return Until(() => Bm.State == BattleState.Finished, 60f);
            yield return Wait(4f);
            yield return Press("Button Menu", n + "2");
            Screen_(n + " back in the menu");
        }
    }

    // ------------------------------------------------------------------ a person at the mouse
    static Mouse Hand => Mouse.current ?? InputSystem.AddDevice<Mouse>();
    static IEnumerator Move(Vector2 at, bool down, int frames) { for (int i = 0; i < frames; i++) { InputSystem.QueueStateEvent(Hand, new MouseState { position = at }.WithButton(MouseButton.Left, down)); yield return null; } }
    static IEnumerator Tap(Vector2 at) { yield return Move(at, false, 5); yield return Move(at, true, 4); yield return Move(at, false, 4); }
    static IEnumerator Hit(Key k) {
        Keyboard kb = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
        if (!kb.enabled) { Note("   (the keyboard was asleep: window without focus)"); InputSystem.EnableDevice(kb); }
        InputSystem.QueueStateEvent(kb, new KeyboardState(k));
        yield return null; yield return null;
        InputSystem.QueueStateEvent(kb, new KeyboardState());
        yield return null;
    }

    static List<RaycastResult> Under(Vector2 at) {
        List<RaycastResult> hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = at }, hits);
        return hits;
    }

    // A click with the mouse on a button, by its name or by the start of its text.
    IEnumerator Click(string what) {
        UIButton b = null;
        yield return Until(() => (b = FindObjectsByType<UIButton>().FirstOrDefault(x => x.isActiveAndEnabled && x.Interactable && Alpha(x) > 0.9f && (x.name == what || x.label != null && x.label.text.StartsWith(what)))) != null, 8f);
        if (b == null) { Bad("no button " + what); yield break; }
        RectTransform rt = (RectTransform)b.transform;
        Vector2 at = rt.TransformPoint(rt.rect.center);
        List<RaycastResult> hits = Under(at);
        if (hits.Count == 0 || !hits[0].gameObject.transform.IsChildOf(rt)) Bad("button " + what + " lies under " + (hits.Count == 0 ? "nothing" : Where(hits[0].gameObject.transform)));
        yield return Tap(at);
        Note("   clicked " + what);
    }

    static string Sides() { return string.Join(" | ", Bm.fortresses.Select(f => f.DisplayName + " " + f.HeroClass + " hp " + (f.commander != null && !f.commander.dead ? f.commander.hp.ToString("0") : "dead") + " walls " + (f.Integrity * 100f).ToString("0") + "%")); }

    // His turn: a weapon by its key, the bow drawn with the mouse, a second click where the weapon has one.
    IEnumerator Throw(int n) {
        Fortress me = Bm.Current;
        List<int> ready = new List<int>();
        for (int i = 0; i < 4; i++) if (me.IsReady(i)) ready.Add(i);
        int slot = ready[n % ready.Count];
        yield return Hit(Key.Digit1 + slot);
        if (me.selectedSlot != slot) Bad("key " + (slot + 1) + " did not take the weapon");
        WeaponDef def = me.SelectedWeapon;
        Fortress foe = Bm.EnemiesOf(me).OrderBy(f => Mathf.Abs(f.transform.position.x - me.transform.position.x)).First();
        Vector3 aim = foe.CommanderAlive ? foe.commander.AimPoint : foe.TopPoint;
        Vector2 press = new Vector2(Screen.width * 0.5f, Screen.height * 0.62f);
        if (Under(press).Count > 0) Note("   something of the screen lies in the middle: " + Where(Under(press)[0].gameObject.transform));
        if (def.selfCast) yield return Tap(press);
        else {
            Ballistics.Solve(me.LaunchOrigin, aim, def, BattleManager.Wind, def.arc == ArcPreference.High, out Vector3 v, me.launchSpeedScale);
            float angle = Ballistics.AngleOf(v, me.Facing) + UnityEngine.Random.Range(-1.5f, 1.5f), power = Mathf.Clamp(Mathf.InverseLerp(me.MinSpeed(def), me.MaxSpeed(def), v.magnitude), 0.07f, 1f);
            Vector2 pull = Quaternion.Euler(0f, 0f, angle) * Vector2.right * power * Screen.height * 0.32f;
            pull.x *= me.Facing;
            yield return Move(press, false, 3);
            yield return Move(press, true, 3);
            for (int i = 1; i <= 12; i++) yield return Move(press - pull * i / 12f, true, 1);
            yield return Move(press - pull, true, 8);
            if (!Bm.Human.HasAim || Mathf.Abs(Bm.Human.AngleDeg - Mathf.Clamp(angle, -25f, 89f)) > 1.5f || Mathf.Abs(Bm.Human.Power01 - power) > 0.03f) Bad("drag of " + angle.ToString("0") + " deg, " + (power * 100f).ToString("0") + " % gave " + Bm.Human.AngleDeg.ToString("0") + ", " + (Bm.Human.Power01 * 100f).ToString("0"));
            if (n < 3) { Screen_("aiming " + def.id); yield return Photo(shotName + "_aim" + n); }
            yield return Move(press - pull, false, 3);
        }
        yield return Until(() => Bm.State != BattleState.Aiming || Bm.Current != me, 3f);
        if (Bm.State == BattleState.Aiming && Bm.Current == me) Bad(def.id + ": nothing was thrown");
        int clicks = 0;
        for (float t = 0f; t < 25f && Bm.State == BattleState.Resolving; t += Time.unscaledDeltaTime) {
            Projectile p = Projectile.Active.FirstOrDefault(x => x != null && x.owner == me && x.CanActivate);
            if (p != null && clicks < 2 && (aim.x - p.transform.position.x) * me.Facing < 2.5f) { clicks++; yield return Tap(press); Note("   second click on " + def.id); }
            yield return null;
        }
        Note("   threw " + def.id);
    }

    string shotName;
    IEnumerator Match() {
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        foreach (int k in list) {
            bool duel = k == 1;
            shotName = duel ? "duel" : "level";
            if (FindAnyObjectByType<MainMenuUI>() == null) { Bad("not in the menu"); yield break; }
            yield return Wait(1.5f);
            BattleManager old = Bm;
            yield return Click(duel ? "Duel" : "Campaign");
            yield return Wait(2f);
            yield return Click(duel ? "Tile God" : "Tile Vampire");
            if (duel) {
                yield return Wait(1.6f);
                yield return Click("Tile Lich");
                yield return Wait(2.2f);
                yield return Click("Bot");
                yield return Wait(0.4f);
                yield return Click("Frost");
                yield return Wait(1f);
                Screen_("duel, before the fight");
                yield return Photo("duel_menu");
                yield return Click("FIGHT!");
            } else {
                yield return Wait(4f);
                Screen_("the road");
                yield return Photo("level_menu");
                yield return Click("Level 4");
            }
            yield return Until(() => Bm != null && Bm != old && Bm.State == BattleState.Intro, 30f);
            if (Bm == null || Bm == old) { Bad(shotName + ": no battle"); yield break; }
            yield return Wait(1f);
            Note("   " + Bm.Setup.title + " / " + Bm.Setup.subtitle);
            Screen_(shotName + " intro");
            yield return Photo(shotName + "_intro");
            yield return Tap(new Vector2(Screen.width * 0.5f, Screen.height * 0.4f));
            yield return Whole(shotName);
            yield return Wait(4f);
            Screen_(shotName + " result");
            yield return Photo(shotName + "_result");
            Note("   " + string.Join(" / ", FindObjectsByType<TextMeshProUGUI>().Where(x => x.isActiveAndEnabled && x.GetComponentInParent<HudResultScreen>() != null).Select(x => x.text)));
            old = Bm;
            yield return Click(duel ? "Rematch" : "Retry");
            yield return Until(() => Bm != null && Bm != old && Bm.State == BattleState.Intro, 30f);
            yield return Wait(1f);
            Note("   again: " + Bm.Setup.title + " / " + Bm.Setup.subtitle + ", scale " + Time.timeScale + ", " + Sides());
            yield return Photo(shotName + "_again");
            yield return Tap(new Vector2(Screen.width * 0.5f, Screen.height * 0.4f));
            yield return Until(() => Mine, 60f);
            yield return Wait(2f);
            Screen_(shotName + " again");
            Stand("again");
            yield return Throw(0);
            yield return Wait(1f);
            yield return Hit(Key.Escape);
            yield return Wait(1f);
            Note("   Esc: scale " + Time.timeScale);
            Screen_(shotName + " paused");
            yield return Photo(shotName + "_pause");
            yield return Click("Main Menu");
            yield return Until(() => FindAnyObjectByType<MainMenuUI>() != null, 15f);
            yield return Wait(3f);
            Note("   menu: scale " + Time.timeScale + ", cinematic " + BattleHUD.Cinematic);
            yield return Photo(shotName + "_home");
            for (int i = 0; i < 4 && Pressed("Button Campaign") == null; i++) { yield return Hit(Key.Escape); yield return Wait(1.2f); }
            Screen_(shotName + " title");
            yield return Photo(shotName + "_title");
        }
    }

    // The battle to its end.
    IEnumerator Whole(string n) {
        int mine = 0, turn = -1;
        Bm.ShotFired += (f, d) => Note("   > " + f.DisplayName + " fires " + d.id);
        foreach (Fortress f in Bm.fortresses) {
            Fortress who = f;
            who.commander.Hurt += a => Note("   > " + who.DisplayName + " -" + a.ToString("0.0") + " at " + who.commander.transform.position.ToString("0.0"));
            who.commander.Died += c => Note("   > " + who.DisplayName + " dies: " + c.deathCause + " at " + c.transform.position.ToString("0.0") + ", speed " + c.rb.linearVelocity.ToString("0.0"));
        }
        float began = Time.realtimeSinceStartup, moved = began;
        while (Bm.State != BattleState.Finished && Time.realtimeSinceStartup - began < 600f) {
            if (Bm.Turn != turn) {
                turn = Bm.Turn; moved = Time.realtimeSinceStartup;
                Note("turn " + turn + ": " + Sides());
                if (mine >= 4) TimeFX.Speed = 2f;
            }
            if (Mine) {
                yield return Wait(1.2f);
                if (!Mine) continue;
                Screen_(n + " turn " + turn);
                Stand("turn " + turn);
                if (mine % 3 == 0) yield return Photo(n + "_turn" + turn.ToString("00"));
                yield return Throw(mine++);
            }
            if (Time.realtimeSinceStartup - moved > 75f) { Bad("no new turn for 75 s, " + Bm.State + ", " + Sides()); break; }
            yield return null;
        }
        TimeFX.Speed = 1f;
        Note((Bm.State == BattleState.Finished ? "finished" : "NOT FINISHED") + " after " + (Time.realtimeSinceStartup - began).ToString("0") + " s, turn " + Bm.Turn + ": " + Sides());
    }

    IEnumerator Cam() {
        foreach (int c in list) {
            GameSession.AutoPlay = true;
            Duel(c, 0, c, true);
            BattleManager old = Bm;
            SceneFader.Load(GameSession.BattleScene);
            yield return Until(() => Bm != null && Bm != old && Bm.State == BattleState.Intro, 25f);
            foreach (Fortress f in Bm.fortresses) { f.commander.maxHP = f.commander.hp = 9999f; if (f.setup.ai == null) f.setup.ai = AIProfile.FromSkill(0.9f); }
            Bm.SkipIntro();
            for (int slot = 0; slot < 4; slot++) {
                GameSession.ForcedSlot = slot;
                foreach (Fortress f in Bm.fortresses) for (int k = 0; k < 4; k++) f.cooldowns[k] = 0;
                yield return Until(() => Bm.State == BattleState.Resolving && Bm.Current.index == 0, 60f);
                float lost = 0f, worst = 0f, far = 0f;
                bool took = false;
                string who = "";
                while (Bm != null && Bm.State == BattleState.Resolving && Bm.Current.index == 0) {
                    bool all = true, any = false;
                    foreach (Projectile p in Projectile.Active) {
                        if (p == null || !p.cameraFollows) continue;
                        any = true;
                        Vector3 v = Camera.main.WorldToViewportPoint(p.transform.position);
                        float o = Mathf.Max(Mathf.Max(-v.x, v.x - 1f), Mathf.Max(-v.y, v.y - 1f));
                        if (o < 0f) all = false; else { far = Mathf.Max(far, o); who = p.name; }
                    }
                    lost = any && all ? lost + Time.unscaledDeltaTime : 0f;
                    if (lost > worst) { worst = lost; if (worst > 0.35f && !took) { took = true; yield return Photo((HeroClass)c + "_" + slot + "_lost"); } }
                    yield return null;
                }
                string s = (HeroClass)c + " " + WeaponDefs.ForClass((HeroClass)c, slot).id + ": out of the picture " + worst.ToString("0.00") + " s, by " + far.ToString("0.00");
                if (worst > 0.35f) Bad(s + " " + who); else Note("   " + s);
                Stand("after " + slot);
            }
            GameSession.ForcedSlot = -1;
            GameSession.AutoPlay = false;
        }
    }

    IEnumerator Start() {
        yield return Wait(2f);
        Note(mode + " " + string.Join(",", list) + " at " + Screen.width + "x" + Screen.height);
        switch (mode) {
            case "hud": yield return Hud(); break;
            case "rise": yield return Rise(); break;
            case "levels": yield return Levels(); break;
            case "slide": yield return Slide(); break;
            case "themes": yield return Themes(); break;
            case "menu": yield return Menu(); break;
            case "leave": yield return Leave(); break;
            case "cam": yield return Cam(); break;
            case "end": yield return End(); break;
            case "match": yield return Match(); break;
        }
        Note("done, found " + found + ", errors " + errors);
        Application.Quit();
    }
}
