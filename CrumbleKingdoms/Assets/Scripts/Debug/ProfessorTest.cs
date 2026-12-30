using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// -prof look|act|weapons|catch|mirror|card|spell|giant|eyes|rise|rise2|damage|damage2 <folder>: photographs the Professor (model, icons, portraits), his act on the
// select screen, his four weapons, the hand that catches a copied weapon (in the air, the same with him on the right, a card, a spell) with his rising, and
// the four weapons of his other self. eyes: the big one in the Death Empress's dark. rise (rise2: from the right) is the rising alone, also seen from close by; there and in giant the arms are
// measured: how deep they are in the chest, elbows, wrists and palms that no arm can do, and jumps from one picture to the next.
// damage, damage2: each weapon of the big one straight at the commander, three rivals, whole walls every time: what it costs him.
public class ProfessorTest : MonoBehaviour {
    static string what, dir;
    static int side;                                       // where he stands

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() {
        string[] args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-prof");
        if (at < 0 || at + 2 >= args.Length || dir != null) return;
        what = args[at + 1];
        dir = args[at + 2];
        side = what == "mirror" || what == "rise2" || what == "giant2" ? 1 : 0;
        if (what == "giant2") what = "giant";                  // the same from the other side
        Directory.CreateDirectory(dir);
        Application.runInBackground = true;
        DontDestroyOnLoad(new GameObject("[ProfessorTest]").AddComponent<ProfessorTest>().gameObject);
    }

    static IEnumerator Photo(string name) {
        yield return new WaitForEndOfFrame();
        Texture2D t = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(dir, what + "_" + name + ".jpg"), t.EncodeToJPG(85));
        Destroy(t);
    }

    static IEnumerator Until(Func<bool> done, float limit) { for (float t = 0f; t < limit && !done(); t += Time.unscaledDeltaTime) yield return null; }

    static IEnumerator Film(string name, int count, float every) {
        for (int i = 0; i < count; i++) { yield return Photo(name + i.ToString("00")); yield return new WaitForSecondsRealtime(every); }
    }

    static BattleManager Bm => BattleManager.I;

    IEnumerator Battle(HeroClass me, HeroClass rival) {
        GameSession.Mode = GameMode.Duel;
        GameSession.Duel = new DuelOptions { p1Class = side == 0 ? me : rival, p2Class = side == 0 ? rival : me, p2Controller = ControllerType.Human, theme = ArenaTheme.Meadow, night = false, wind = false, seed = 12, firstTeam = side };
        SceneFader.Load(GameSession.BattleScene);
        yield return new WaitForSecondsRealtime(2f);
        yield return Until(() => Bm != null && Bm.State == BattleState.Intro, 10f);
        Bm.SkipIntro();
        yield return Turn(side);
    }

    // Until this side may aim.
    static IEnumerator Turn(int side) {
        yield return Until(() => Bm.State == BattleState.Aiming && Bm.Human.Active != null && Bm.Current == Bm.fortresses[side], 45f);
        yield return new WaitForSecondsRealtime(0.8f);
    }

    static void Throw(int slot, float? angle = null, float power = 0.6f) {
        Fortress f = Bm.Current, foe = Bm.EnemiesOf(f)[0];
        WeaponDef def = f.Weapon(slot);
        Bm.Human.SelectSlot(slot);
        if (def.selfCast) { Bm.Human.SimulateAim(45f, 0.5f); Bm.Human.SimulateFire(); return; }
        if (angle.HasValue) Bm.Human.SimulateAim(angle.Value, power);
        else if (def.gravityScale <= 0f) Bm.Human.SimulateAim(Ballistics.AngleOf(foe.commander.AimPoint - f.LaunchOrigin, f.Facing), 1f);
        else {
            Ballistics.Solve(f.LaunchOrigin, foe.commander.AimPoint - Vector3.right * (def.id == WeaponId.AttendanceSheet ? 9f * f.Facing : 0f), def, 0f, false, out Vector3 v, 1f);
            Bm.Human.SimulateAim(Ballistics.AngleOf(v, f.Facing), Mathf.InverseLerp(def.minSpeed, def.maxSpeed, v.magnitude));
        }
        Bm.Human.SimulateFire();
    }

    static string State() {
        string s = "";
        foreach (Fortress f in Bm.fortresses) s += f.HeroClass + " hp " + f.commander.hp.ToString("0") + " walls " + (f.Integrity * 100f).ToString("0") + "% | ";
        return s;
    }

    IEnumerator Click(float after) {
        if (after == 0f) yield return Until(() => Projectile.Active.Exists(p => p.Velocity.y < 0f && p.transform.position.y < Bm.fortresses[1].commander.AimPoint.y + 0.2f), 4f);      // the sheet, level with the commander
        else yield return new WaitForSecondsRealtime(after);
        foreach (Projectile p in Projectile.Active.ToArray()) p.TryActivate();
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

    static string act = "standing";

    // How deep his arms are in his chest (metres of the model; he is twice as large), the worst of every quarter of a second.
    static IEnumerator Measure() {
        yield return Until(() => Bm != null && Bm.fortresses != null && Bm.fortresses.Count > side && Bm.fortresses[side].commander != null && Bm.fortresses[side].commander.titan != null, 60f);
        ProfessorTitan titan = (ProfessorTitan)Bm.fortresses[side].commander.titan;
        Transform torso = titan.transform.Find("Torso");
        float[,] table = new float[80, 24];
        int Slot(Vector3 p) { return Mathf.Clamp((int)((Mathf.Atan2(p.z, p.x) / Mathf.PI + 1f) * 12f), 0, 23); }
        foreach (Vector3 v in torso.GetComponent<MeshFilter>().sharedMesh.vertices) {
            int y = Mathf.Clamp((int)(v.y * 5f) + 20, 0, 79), a = Slot(v);
            table[y, a] = Mathf.Max(table[y, a], new Vector2(v.x, v.z).magnitude);
        }
        string[] names = { "left upper", "left fore", "left hand", "right upper", "right fore", "right hand" };
        float[] worst = new float[6];
        float from = Time.unscaledTime, next = from + 0.25f;
        Quaternion[] before = new Quaternion[6];
        Dictionary<string, float> wrong = new Dictionary<string, float>();
        void Wrong(string what, float much) { wrong.TryGetValue(what, out float old); wrong[what] = Mathf.Max(old, much); }
        bool clapped = false;
        while (titan != null) {
            yield return new WaitForEndOfFrame();
            if (!clapped && FindAnyObjectByType<ClapWave>() != null) { clapped = true; Debug.Log("[Prof] at the clap the wrists are " + Vector3.Distance(titan.left.at, titan.right.at).ToString("0.00") + " apart (palm on palm = 0.72), last frame " + (Time.unscaledDeltaTime * 1000f).ToString("0") + " ms"); }
            for (int arm = 0; arm < 2; arm++) {
                Transform u = torso.parent.GetChild(2 + arm * 3), f = torso.parent.GetChild(3 + arm * 3), h = torso.parent.GetChild(4 + arm * 3);
                Vector3 V(Transform t, Vector3 v) { return t.localRotation * v; }
                Vector3 du = V(u, Vector3.down), df = V(f, Vector3.down), back = V(u, Vector3.forward), hinge = Vector3.Cross(du, back);
                string n = arm == 0 ? "left " : "right ";
                if (Vector3.Dot(df, back) > 0.05f) Wrong(n + "ELBOW backwards", Vector3.Dot(df, back) * 90f);
                float wrist = Vector3.Angle(df, V(h, Vector3.up)), palm = -Vector3.SignedAngle(Vector3.Cross(hinge, df), Vector3.ProjectOnPlane(V(h, Vector3.forward), df), df) * (arm == 0 ? 1f : -1f);
                if (wrist > 75f) Wrong(n + "WRIST", wrist);
                if (palm < -40f && palm > -155f) Wrong(n + "PALM", palm + 360f);
                for (int part = 0; part < 3; part++) {
                    Quaternion now = torso.parent.GetChild(2 + arm * 3 + part).localRotation;
                    float jump = Quaternion.Angle(now, before[arm * 3 + part]) * Mathf.Min(1f, 0.0167f / Mathf.Max(0.001f, Time.deltaTime));
                    if (before[arm * 3 + part] != default && jump > 32f) Wrong(names[arm * 3 + part] + " JUMP", jump);
                    before[arm * 3 + part] = now;
                }
            }
            for (int part = 0; part < 6; part++)
                foreach (MeshFilter mf in torso.parent.GetChild(2 + part).GetComponentsInChildren<MeshFilter>()) {
                    Vector3[] vs = mf.sharedMesh.vertices;
                    for (int i = 0; i < vs.Length; i += 5) {
                        if (part % 3 == 0 && vs[i].y > -1.9f) continue;                  // the shoulder's half belongs there
                        Vector3 p = torso.InverseTransformPoint(mf.transform.TransformPoint(vs[i]));
                        worst[part] = Mathf.Max(worst[part], table[Mathf.Clamp((int)(p.y * 5f) + 20, 0, 79), Slot(p)] - new Vector2(p.x, p.z).magnitude);
                    }
                }
            if (Time.unscaledTime < next) continue;
            string line = "";
            for (int i = 0; i < 6; i++) { if (worst[i] > 0.15f) line += "  " + names[i] + " " + worst[i].ToString("0.0"); worst[i] = 0f; }
            foreach (KeyValuePair<string, float> w in wrong) line += "  " + w.Key + " " + w.Value.ToString("0");
            wrong.Clear();
            if (line != "") Debug.Log("[Prof] " + act + " at " + (next - from).ToString("0.00") + ":" + line);
            next += 0.25f;
        }
    }

    // The rising from close by, in front of him.
    static IEnumerator Beside(string name, int count, float every) {
        ProfessorTitan titan = (ProfessorTitan)Bm.fortresses[side].commander.titan;
        Camera c = new GameObject("Beside").AddComponent<Camera>();
        RenderTexture rt = new RenderTexture(560, 560, 24);
        c.CopyFrom(Camera.main);
        c.orthographic = false;
        c.fieldOfView = 40f;
        c.targetTexture = rt;
        Quaternion q = Quaternion.Euler(4f, (act == "Thunderclap" ? -62f : -18f) * titan.Facing, 0f);      // the clap: from in front of him
        for (int i = 0; i < count; i++) {
            yield return null;
            c.transform.SetPositionAndRotation(titan.transform.position + Vector3.up * 11f - q * Vector3.forward * 50f, q);
            yield return new WaitForEndOfFrame();
            RenderTexture.active = rt;
            Texture2D t = new Texture2D(560, 560, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0f, 0f, 560f, 560f), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(dir, what + "_" + name + "b" + i.ToString("00") + ".jpg"), t.EncodeToJPG(85));
            Destroy(t);
            yield return new WaitForSecondsRealtime(every);
        }
        c.targetTexture = null;
        Destroy(c.gameObject);
        Destroy(rt);
    }

    IEnumerator Start() {
        yield return new WaitForSecondsRealtime(1.5f);
        if (what == "look") {
            foreach (HeroClass c in new[] { HeroClass.Professor, HeroClass.ProfessorGiant }) {
                for (int slot = 0; slot < 4; slot++) File.WriteAllBytes(Path.Combine(dir, "icon_" + c + slot + ".png"), IconRenderer.Weapon(WeaponDefs.ForClass(c, slot).id).texture.EncodeToPNG());
                File.WriteAllBytes(Path.Combine(dir, "cutout_" + c + ".png"), IconRenderer.Cutout(c).texture.EncodeToPNG());
                File.WriteAllBytes(Path.Combine(dir, "bust_" + c + ".png"), IconRenderer.Bust(c).texture.EncodeToPNG());
            }
            System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew();
            foreach (AudioClip c in ProfessorSounds.All()) {
                if (c == ProfessorSounds.Theme) continue;            // a file, not made here
                float[] d = new float[c.samples];
                Debug.Log("[Prof] sound " + c.name + " " + c.length.ToString("0.0") + " s, made in " + w.ElapsedMilliseconds + " ms");
                c.GetData(d, 0);
                byte[] raw = new byte[d.Length * 4];
                Buffer.BlockCopy(d, 0, raw, 0, raw.Length);
                File.WriteAllBytes(Path.Combine(dir, c.name + ".f32"), raw);
                w.Restart();
            }
            yield return Battle(HeroClass.Professor, HeroClass.Soldier);
            yield return Photo("arena");
            yield return Close(Bm.fortresses[0].commander.transform.position + Vector3.up, 4.4f, "close");
        } else if (what == "act") {
            FindAnyObjectByType<MainMenuUI>().Show("duel");
            yield return new WaitForSecondsRealtime(1f);
            MenuFighterPage page = null;
            foreach (MenuFighterPage q in FindObjectsByType<MenuFighterPage>()) page = q;
            typeof(MenuFighterPage).GetMethod("Point", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(page, new object[] { 0, (int)HeroClass.Professor });
            UnityEngine.EventSystems.EventSystem.current.enabled = false;           // the real mouse may lie over another card
            yield return Film("", 26, 0.27f);
        } else if (what == "weapons" || what == "giant") {
            if (what == "giant") StartCoroutine(Measure());
            yield return Battle(what == "giant" ? HeroClass.ProfessorGiant : HeroClass.Professor, HeroClass.Soldier);
            if (what == "giant") {
                yield return Photo("arena");
                yield return Close(((ProfessorTitan)Bm.fortresses[side].commander.titan).Waist + Vector3.up * 11f, 34f, "close");
            }
            for (int slot = 0; slot < 4; slot++) {
                string before = State();
                WeaponDef def = Bm.Current.Weapon(slot);
                if (what == "giant") {                             // the aiming arm, up and down
                    act = "aiming";
                    Bm.Human.SelectSlot(slot);
                    foreach (float a in slot == 0 ? new[] { 10f, 80f, 45f } : new[] { 45f }) { for (float t = 0f; t < 0.7f; t += Time.unscaledDeltaTime) { Bm.fortresses[side].commander.titan.Aim(a); yield return null; } yield return Photo("aim" + a); }
                    act = def.title;
                    StartCoroutine(Beside(slot + "_", 24, 0.1f));
                }
                Throw(slot);
                if (def.CanActivate) StartCoroutine(Click(slot == 0 ? 0f : 0.95f));
                yield return Film(slot + "_", what == "giant" ? 18 : 12, 0.17f);
                if (slot < 3) yield return Turn(1 - side);
                yield return Photo(slot + "_after");
                Debug.Log("[Prof] " + def.title + ": " + before + " -> " + State());
                if (slot == 3) break;
                Bm.fortresses[1 - side].commander.hp = Bm.fortresses[1 - side].commander.maxHP;
                Throw(slot % 2 == 0 ? 0 : 2, 88f, 0.1f);
                yield return Turn(side);
            }
        } else if (what.StartsWith("damage")) {
            foreach (HeroClass rival in what == "damage" ? new[] { HeroClass.Soldier, HeroClass.Wizard, HeroClass.Vampire } : new[] { HeroClass.Gambler, HeroClass.Twins, HeroClass.God })
                for (int slot = 0; slot < 4; slot++) {
                    TimeFX.Speed = 1f;
                    yield return Battle(HeroClass.ProfessorGiant, rival);
                    Commander him = Bm.fortresses[1].commander;
                    him.maxHP = him.hp = 500f;
                    string hits = "";
                    him.Hurt += a => hits += " " + a.ToString("0.0");
                    TimeFX.Speed = 3f;
                    string title = Bm.Current.Weapon(slot).title;
                    Throw(slot);
                    yield return new WaitForSecondsRealtime(0.5f);
                    yield return Until(() => Bm.State != BattleState.Resolving && Bm.State != BattleState.Collapse, 20f);
                    Debug.Log("[Prof] " + title + " at " + rival + ": " + (500f - him.hp).ToString("0") + " (" + hits + " ), walls " + (Bm.fortresses[1].Integrity * 100f).ToString("0") + "%" + (him.IsAlive ? "" : ", DEAD"));
                }
        } else if (what == "eyes") {
            Application.targetFrameRate = 15; QualitySettings.vSyncCount = 0;        // a slow computer
            StartCoroutine(Measure());
            yield return Battle(HeroClass.ProfessorGiant, HeroClass.DeathEmpress); VoidRealm.Open();
            yield return new WaitForSecondsRealtime(5f);
            for (int n = 0; n < 2; n++) {
                yield return Film("s" + n + "_", 3, 1f);
                Throw(n);
                yield return Film("t" + n + "_", 8, 0.3f);
                if (n == 1) break;
                yield return Turn(1);
                Throw(0, 88f, 0.1f);
                yield return Turn(0);
            }
        } else if (what.StartsWith("rise")) {
            yield return Battle(HeroClass.Professor, HeroClass.Soldier);
            QuickTransform.Call();
            StartCoroutine(Measure());
            yield return Until(() => Bm.fortresses[side].commander.titan != null, 12f);
            act = "rising";
            StartCoroutine(Beside("", 60, 0.16f));
            yield return Film("r", 60, 0.16f);
            yield return Turn(side);
            yield return Photo("after");
            ProfessorTheme song = FindAnyObjectByType<ProfessorTheme>();      // it goes on into the battle
            AudioSource at = song != null ? song.GetComponent<AudioSource>() : null;
            Debug.Log("[Prof] song in the battle: " + (at == null ? "gone" : at.time.ToString("0.0") + " of " + at.clip.length.ToString("0.0") + " s, playing " + at.isPlaying));
            float last = 0f;
            yield return Until(() => { if (at != null && at.isPlaying) last = at.time; return song == null; }, 90f);
            yield return new WaitForSecondsRealtime(2f);
            string now = "";
            foreach (AudioSource s in FindObjectsByType<AudioSource>()) if (s.isPlaying && s.clip != null) now += s.clip.name + " ";
            Debug.Log("[Prof] song ended at " + last.ToString("0.0") + " s, now playing: " + now);
        } else {                                               // the rival copies himself
            HeroClass rival = what == "card" ? HeroClass.Gambler : what == "spell" ? HeroClass.Empress : HeroClass.Wizard;
            yield return Battle(HeroClass.Professor, rival);
            int slot = 0;
            for (int i = 0; i < 4; i++) { WeaponDef d = WeaponDefs.ForClass(rival, i); if (d.cooldown == 0 && (what != "card" || d.id == WeaponId.DeckOfFate) && (what != "spell" || d.selfCast)) slot = i; }
            for (int n = 0; n < 2; n++) {
                Throw(n, 88f, 0.1f);
                yield return Turn(1 - side);
                Bm.Human.SelectSlot(slot);
                yield return new WaitForSecondsRealtime(1f);
                if (what == "card") {
                    yield return Photo("fan" + n);
                    FindAnyObjectByType<GamblerChoiceUI>().PickCard(2);
                    if (n == 0) yield return new WaitForSecondsRealtime(1.6f);
                }
                if (n == 1) { Debug.Log("[Prof] before: " + State()); if (what == "card") break; }
                Throw(slot);
                if (n == 0) yield return Turn(side);
            }
            yield return Film("a", 34, what != "card" ? 0.12f : 0.15f);
            yield return Until(() => Bm.fortresses[side].commander.titan != null, 12f);
            yield return Film("r", 46, 0.17f);
            yield return Turn(side);
            yield return Photo("after");
            Debug.Log("[Prof] after: " + State() + " cooldowns " + string.Join(",", Bm.fortresses[side].cooldowns) + " / " + string.Join(",", Bm.fortresses[1 - side].cooldowns) + ", busy " + TurnActor.Count + ", cinematic " + BattleHUD.Cinematic);
            Bm.Human.SimulateAim(38f, 0.7f);
            yield return new WaitForSecondsRealtime(2f);
            yield return Photo("aim");
            Throw(0);
            yield return Film("t", 8, 0.3f);
            yield return Turn(1 - side);
            Bm.fortresses[side].commander.ApplyDamage(new DamageInfo(20f, DamageType.Explosion, Vector3.zero, Bm.fortresses[1 - side]));
            Debug.Log("[Prof] the small one was hit: " + State());
            Bm.fortresses[side].commander.ApplyDamage(new DamageInfo(900f, DamageType.Explosion, Vector3.zero, Bm.fortresses[1 - side]));
            Throw(slot == 0 ? 1 : 0, 88f, 0.1f);
            yield return Film("end", 10, 0.6f);
            Debug.Log("[Prof] at the end: " + Bm.State);
        }
        Debug.Log("[Prof] done");
        Application.Quit();
    }
}
