using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// Automated playtest (development aid, not part of normal play). Start the player with
//   CrumbleKingdoms.exe -autotest <folder>
// It walks through the menu panels, fires every weapon in bot-vs-bot duels, plays one player turn
// through the real aiming code, opens 1v2/1v3 campaign levels, saves screenshots and writes
// report.txt (errors, exceptions, frame rate) into the folder, then quits.
public class AutoPlaytest : MonoBehaviour {
    static string dir;

    int errors, warnings;
    readonly List<string> errorLines = new List<string>();
    readonly List<string> notes = new List<string>();
    readonly Dictionary<Fortress, int> turnsTaken = new Dictionary<Fortress, int>();
    bool impactSeen;
    bool forceSlots;
    int benchSlot = -1;                     // slot the bots must use during the benchmark (-1 = their choice)
    BattleManager hooked;
    int lastCaptured;                       // turn number of the last captured turn
    string lastLabel;                       // that turn's shooter and weapon
    readonly Dictionary<Fortress, float> lastIntegrity = new Dictionary<Fortress, float>(), lastHP = new Dictionary<Fortress, float>();
    readonly Dictionary<Fortress, int[]> losses = new Dictionary<Fortress, int[]>();   // blocks broken, sunk, vanished
    readonly HashSet<Block> watched = new HashSet<Block>();
    float fpsWindow, worstFps = 999f, fpsSum;
    int fpsFrames, fpsSamples;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() {
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-autotest") dir = args[i + 1];
        if (dir == null || FindAnyObjectByType<AutoPlaytest>() != null) return;
        Directory.CreateDirectory(dir);
        GameObject go = new GameObject("[AutoPlaytest]");
        DontDestroyOnLoad(go);
        go.AddComponent<AutoPlaytest>();
    }

    void Awake() {
        Application.runInBackground = true;
        SaveData.Disabled = true;
        Application.logMessageReceived += OnLog;
        Projectile.AnyImpact += OnImpact;
    }

    void OnDestroy() {
        Application.logMessageReceived -= OnLog;
        Projectile.AnyImpact -= OnImpact;
        if (hooked != null) hooked.TurnStarted -= OnTurnStarted;
    }

    void OnLog(string msg, string stack, LogType type) {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) {
            errors++;
            if (errorLines.Count < 60) {
                string s = stack ?? "";
                int cut = s.IndexOf('\n', Math.Min(s.Length, 1));
                errorLines.Add(type + ": " + msg + (s.Length > 0 ? "\n    at " + s.Substring(0, Math.Min(s.Length, 400)).Replace("\n", "\n    ") : ""));
            }
        } else if (type == LogType.Warning) warnings++;
    }

    void OnImpact(Projectile p, Vector3 point) { impactSeen = true; }

    void Update() {
        if (SceneManager.GetActiveScene().name != GameSession.BattleScene) return;
        fpsWindow += Time.unscaledDeltaTime;
        fpsFrames++;
        if (fpsWindow >= 0.5f) {
            float fps = fpsFrames / fpsWindow;
            worstFps = Mathf.Min(worstFps, fps);
            fpsSum += fps;
            fpsSamples++;
            fpsWindow = 0f;
            fpsFrames = 0;
        }
    }

    IEnumerator Start() {
        // -quick: four duels (classes 0v1, 2v3, 4v5, 6v7) fire every weapon once; skips the rest.
        // -only N: just the weapon duel of class N against class N+1.
        // -bench T [-classes 3,5]: weapon damage benchmark (see Bench), T trials per weapon.
        // -duels N [-classes 3,5] [-rivals 0,1]: full bot duels of those classes against every other class, or those (see DuelSeries).
        string[] args = Environment.GetCommandLineArgs();
        int bench = Array.IndexOf(args, "-bench"), duels = Array.IndexOf(args, "-duels");
        StartCoroutine(Watchdog(Time.realtimeSinceStartup + (bench >= 0 || duels >= 0 ? 7200f : 1500f)));
        TimeFX.Speed = 1.4f;
        if (bench >= 0 || duels >= 0) {
            int at = bench >= 0 ? bench : duels;
            int count = at + 1 < args.Length && int.TryParse(args[at + 1], out int t0) ? Mathf.Clamp(t0, 1, 10) : 3;
            List<int> classes = new List<int>();
            int ci = Array.IndexOf(args, "-classes");
            if (ci >= 0 && ci + 1 < args.Length)
                foreach (string s in args[ci + 1].Split(',')) if (int.TryParse(s, out int c1) && c1 >= 0 && c1 < Classes.Count) classes.Add(c1);
            if (classes.Count == 0) for (int c = 0; c < Classes.Playable; c++) classes.Add(c);
            int ri = Array.IndexOf(args, "-rivals");
            if (ri >= 0 && ri + 1 < args.Length) rivals = new List<string>(args[ri + 1].Split(','));
            yield return new WaitForSecondsRealtime(2f);
            yield return bench >= 0 ? Bench(count, classes) : DuelSeries(count, classes);
            Finish("done");
            yield break;
        }
        if (Array.IndexOf(args, "-gambler") >= 0) {   // -gambler: just the Gambler's card and coin pickers, as a player sees them
            yield return new WaitForSecondsRealtime(2f);
            yield return GamblerChoices();
            Finish("done");
            yield break;
        }
        if (Array.IndexOf(args, "-empress") >= 0) {   // -empress: both forms of the Empress, her rebirth, her death by her own hand
            yield return new WaitForSecondsRealtime(2f);
            yield return Empress();
            Finish("done");
            yield break;
        }
        int hunger = Array.IndexOf(args, "-devourer");
        if (hunger >= 0) {   // -devourer [N]: 0 his weapons and the vanishing arena; 1.. the whole scene between two bots; 20.. the fight only; 40 a person is him, 41 a person dodges
            yield return new WaitForSecondsRealtime(2f);
            yield return Devourer(hunger + 1 < args.Length && int.TryParse(args[hunger + 1], out int way) ? way : 0);
            Finish("done");
            yield break;
        }
        int concert = Array.IndexOf(args, "-musician");
        if (concert >= 0) {   // -musician [N]: the Musician's weapons and his last concert (N > 0: skip to the run; both are bots)
            yield return new WaitForSecondsRealtime(2f);
            yield return Musician(concert + 1 < args.Length && int.TryParse(args[concert + 1], out int how) ? how : 0);
            Finish("done");
            yield break;
        }
        if (Array.IndexOf(args, "-direct") >= 0) {   // -direct: the Musician's weapons straight onto a commander with nothing around him
            yield return Direct();
            Finish("done");
            yield break;
        }
        if (Array.IndexOf(args, "-exile") >= 0) {   // -exile: who owns which walls after the Death Empress's Exile
            yield return new WaitForSecondsRealtime(2f);
            yield return Exile();
            Finish("done");
            yield break;
        }
        if (Array.IndexOf(args, "-musics") >= 0) {   // -musics: the Empress's song and the Musician's in one battle, in both orders
            yield return new WaitForSecondsRealtime(2f);
            yield return TwoMusics(true);
            yield return TwoMusics(false);
            Finish("done");
            yield break;
        }
        int cast = Array.IndexOf(args, "-select");
        if (cast >= 0) {   // -select [0-3]: the whole cast on the select screen (or a quarter of it), then a duel chosen by clicks
            yield return new WaitForSecondsRealtime(2f);
            yield return SelectScreen(cast + 1 < args.Length && int.TryParse(args[cast + 1], out int quarter) ? quarter : -1);
            Finish("done");
            yield break;
        }
        if (Array.IndexOf(args, "-health") >= 0) {   // -health: the duel page's 200 HP switch, on and off
            yield return new WaitForSecondsRealtime(2f);
            yield return HealthSwitch(true);
            yield return HealthSwitch(false);
            Finish("done");
            yield break;
        }
        bool quick = Array.IndexOf(args, "-quick") >= 0;
        int only = Array.IndexOf(args, "-only");
        if (only >= 0 && only + 1 < args.Length && int.TryParse(args[only + 1], out int c0)) {
            yield return new WaitForSecondsRealtime(2f);
            yield return WeaponDuel(Mathf.Clamp(c0, 0, Classes.Playable - 1));
            Finish("done");
            yield break;
        }
        yield return Menus();
        for (int c = 0; c < Classes.Playable; c += quick ? 2 : 1) yield return WeaponDuel(c);
        if (!quick) {
            yield return HumanTurn();
            yield return GamblerChoices();
            yield return FullDuel();
            foreach (int level in new[] { 3, 7, 9 }) yield return CampaignLevel(level);
        }
        Finish("done");
    }

    // ------------------------------------------------------------------ scenarios
    IEnumerator Menus() {
        yield return new WaitForSecondsRealtime(3f);
        yield return Shot("m1_title");
        MainMenuUI ui = FindAnyObjectByType<MainMenuUI>();
        if (ui == null) { notes.Add("no MainMenuUI in the menu scene"); yield break; }
        string[] panels = { "class", "levels", "duel", "howto", "settings" };
        for (int i = 0; i < panels.Length; i++) {
            ui.Show(panels[i]);
            yield return new WaitForSecondsRealtime(1.3f);
            yield return Shot("m" + (i + 2) + "_" + panels[i]);
        }
        ui.Show("title");
    }

    // Bot vs bot duel where each side uses slot 1, 2, 3, 4 in order, so every weapon fires.
    IEnumerator WeaponDuel(int c) {
        GameSession.AutoPlay = true;
        GameSession.Duel = new DuelOptions {
            p1Class = (HeroClass)c, p2Class = (HeroClass)((c + 1) % Classes.Playable), p2Controller = ControllerType.Bot, botDifficulty = 2,
            theme = (ArenaTheme)((c * 2 + 1) % 5), night = c == 2, wind = c != 0, seed = 11 + c,
        };
        forceSlots = true;
        yield return LoadBattle(GameSession.StartDuel);
        BattleManager bm = BattleManager.I;
        yield return new WaitForSecondsRealtime(1.2f);
        yield return Shot("w" + c + "_0_intro");
        for (int t = 0; t < 8 && Alive(bm); t++) yield return CaptureTurn(bm, "w" + c);
        if (Alive(bm)) NoteChanges(bm, "w" + c);
        forceSlots = false;
        GameSession.ForcedSlot = -1;
    }

    // One turn played through HumanShotController (aim computed with the real ballistics).
    IEnumerator HumanTurn() {
        GameSession.AutoPlay = false;
        GameSession.PlayerClass = HeroClass.Soldier;
        yield return LoadBattle(() => GameSession.StartCampaignLevel(0));
        BattleManager bm = BattleManager.I;
        yield return WaitFor(() => !Alive(bm) || (bm.State == BattleState.Aiming && bm.Human.Active != null), 30f);
        if (!Alive(bm) || bm.Human.Active == null) { notes.Add("human turn never started"); GameSession.AutoPlay = true; yield break; }
        Fortress me = bm.Human.Active;
        bm.Human.SelectSlot(2);
        Fortress enemy = bm.EnemiesOf(me)[0];
        WeaponDef def = me.SelectedWeapon;
        Ballistics.Solve(me.LaunchOrigin, enemy.commander.AimPoint, def, 0f, def.arc == ArcPreference.High, out Vector3 v);
        bm.Human.SimulateAim(Ballistics.AngleOf(v, me.Facing), Mathf.InverseLerp(def.minSpeed, def.maxSpeed, v.magnitude));
        yield return new WaitForSecondsRealtime(0.8f);
        yield return Shot("h1_player_aim");
        bm.Human.SimulateFire();
        yield return new WaitForSeconds(0.8f);
        yield return Shot("h2_player_shot_flying");
        yield return WaitFor(() => !Alive(bm) || bm.State != BattleState.Resolving, 25f);
        yield return Shot("h3_after_player_shot");
        GameSession.AutoPlay = true;    // the bot takes over the player's side from here
        yield return CaptureTurn(bm, "h");
    }

    // The Gambler's questions before he aims, on a human turn: the fan of face-down cards, a card picked, the coins, and
    // the chip with the card he holds.
    IEnumerator GamblerChoices() {
        GameSession.AutoPlay = false;
        GameSession.PlayerClass = HeroClass.Gambler;
        yield return LoadBattle(() => GameSession.StartCampaignLevel(0));
        BattleManager bm = BattleManager.I;
        yield return WaitFor(() => !Alive(bm) || (bm.State == BattleState.Aiming && bm.Human.Active != null), 30f);
        GamblerChoiceUI ui = FindAnyObjectByType<GamblerChoiceUI>();
        if (!Alive(bm) || bm.Human.Active == null || ui == null) { notes.Add("gambler pickers: no human turn or no picker UI"); GameSession.AutoPlay = true; yield break; }
        Fortress me = bm.Human.Active;
        bm.Human.SelectSlot(1);   // Deck of Fate
        yield return new WaitForSecondsRealtime(1.2f);
        yield return Shot("g1_card_fan");
        ui.PickCard(2);
        yield return new WaitForSecondsRealtime(1f);
        yield return Shot("g2_card_picked");
        bm.Human.SelectSlot(2);   // Heads or Tails
        yield return new WaitForSecondsRealtime(0.8f);
        yield return Shot("g3_coins");
        ui.CallCoin(true);
        yield return new WaitForSecondsRealtime(0.8f);
        bm.Human.SelectSlot(1);   // back to the cards: the chip shows the one he holds
        yield return new WaitForSecondsRealtime(0.8f);
        yield return Shot("g4_held_card");
        GamblerHand hand = GamblerHand.Of(me);
        notes.Add("gambler pickers: holds " + (hand.HasCard ? hand.Card.Name : "no card") + ", called " + (hand.HasCall ? (hand.CallHeads ? "heads" : "tails") : "nothing") +
                  ", aim " + (HumanShotController.ChoiceFor(me) == null ? "free" : "held"));
        GameSession.AutoPlay = true;
    }

    // The Empress as a player has her: her four weapons, a rival's killing blow, the rebirth frame by frame, the Death
    // Empress's four weapons (Exile twice, the second time in a 1 v 3), then a death by Blood Price that must stick.
    IEnumerator Empress() {
        TimeFX.Speed = 1f;
        MainMenuUI ui = FindAnyObjectByType<MainMenuUI>();
        if (ui != null) foreach (string panel in new[] { "class", "duel" }) { ui.Show(panel); yield return new WaitForSecondsRealtime(1.3f); yield return Shot("e00_" + panel); }
        yield return EmpressBattle(() => {
            GameSession.Mode = GameMode.Duel;
            GameSession.Duel = new DuelOptions { p1Class = HeroClass.Empress, p2Class = HeroClass.Soldier, p2Controller = ControllerType.Bot, botDifficulty = 1, theme = ArenaTheme.Meadow, night = false, wind = false, seed = 12, firstTeam = 0 };
        });
        BattleManager bm = BattleManager.I;
        Fortress me = bm.fortresses[0];
        int[] order = { 0, 1, 3, 2 };
        for (int i = 0; i < order.Length && Alive(bm) && bm.State != BattleState.Finished; i++) { if (me.CommanderAlive) me.commander.hp = me.commander.maxHP; yield return EmpressTurn(bm, order[i], "e1" + i); }
        yield return EmpressKill(bm, me, "e2");
        for (int i = 0; i < 4 && Alive(bm) && bm.State != BattleState.Finished; i++) {
            foreach (Fortress x in bm.fortresses) if (x.CommanderAlive) x.commander.hp = x.commander.maxHP;
            if (me.CommanderAlive) me.commander.hp = me.commander.maxHP = 900f;   // the scenario is about the weapons, not about surviving
            yield return EmpressTurn(bm, i, "e3" + i);
            notes.Add("after weapon " + i + ": her x " + me.commander.transform.position.x.ToString("0.0") + " facing " + me.Facing + ", foe x " + bm.fortresses[1].commander.transform.position.x.ToString("0.0") + " hp " + bm.fortresses[1].commander.hp.ToString("0.0") + " blocks " + bm.fortresses[1].blocks.Count);
        }
        yield return EmpressTurn(bm, 0, "e34");   // from his island, looking back

        yield return EmpressBattle(() => { GameSession.Mode = GameMode.Campaign; GameSession.LevelIndex = 7; GameSession.PlayerClass = HeroClass.Empress; });
        bm = BattleManager.I;
        me = bm.fortresses[0];
        yield return EmpressKill(bm, me, "e4");
        if (me.CommanderAlive) me.commander.hp = me.commander.maxHP = 900f;
        yield return EmpressTurn(bm, 3, "e43");
        yield return EmpressTurn(bm, 1, "e44");
        yield return EmpressTurn(bm, 2, "e45");

        yield return EmpressBattle(() => { GameSession.Mode = GameMode.Campaign; GameSession.LevelIndex = 0; GameSession.PlayerClass = HeroClass.Empress; });
        bm = BattleManager.I;
        me = bm.fortresses[0];
        me.commander.hp = 9f;
        yield return EmpressTurn(bm, 2, "e50");
        yield return new WaitForSecondsRealtime(3f);
        yield return Shot("e59_own_hand");
        notes.Add("death by her own hand: alive " + me.CommanderAlive + ", class " + me.HeroClass + ", battle " + bm.State);
    }

    IEnumerator Devourer(int how) {
        TimeFX.Speed = 1f;
        HeroClass[] rivals = { HeroClass.Soldier, HeroClass.Wizard, HeroClass.God, HeroClass.Vampire, HeroClass.Alien, HeroClass.Candidate, HeroClass.Musician };
        ArenaTheme[] themes = { ArenaTheme.Meadow, ArenaTheme.Asgard, ArenaTheme.Frost, ArenaTheme.Volcano, ArenaTheme.Desert };
        yield return EmpressBattle(() => {
            GameSession.Mode = GameMode.Duel;
            GameSession.Duel = new DuelOptions { p1Class = how == 41 ? HeroClass.Soldier : HeroClass.Devourer, p2Class = how == 41 ? HeroClass.Devourer : rivals[how % rivals.Length], p2Controller = ControllerType.Bot, botDifficulty = 2, theme = themes[how % themes.Length], night = how % 2 == 1 };
            GameSession.AutoPlay = how > 0 && how < 40;
        });
        BattleManager bm = BattleManager.I;
        Fortress me = bm.fortresses[0], foe = bm.fortresses[1], he = how == 41 ? foe : me;
        foreach (Fortress f in bm.fortresses) f.commander.maxHP = f.commander.hp = how == 0 ? 900f : 100f;
        if (how == 0) {
            BattleCamera.I.enabled = false;
            Camera.main.transform.position = he.commander.transform.position + new Vector3(0.3f, 1f, -4.2f);
            Camera.main.transform.rotation = Quaternion.identity;
            yield return WaitFor(() => bm.State == BattleState.Aiming && bm.Human.Active != null, 60f);
            yield return Shot("d00_close");
            DevourerBody body = he.commander.GetComponentInChildren<DevourerBody>();
            foreach (float g in new[] { 0.5f, 1f }) { body.Show(g, true); body.gape = g; yield return new WaitForSecondsRealtime(0.4f); yield return Shot("d01_grown" + g); }
            body.Show(0.2f, true); body.gape = 0f;
            BattleCamera.I.enabled = true;
            yield return EmpressTurn(bm, 3, "d13");
            for (int i = 0; i < 26 && bm.State != BattleState.Aiming || bm.Human.Active == null; i++) { yield return Shot("d14_" + i.ToString("00")); yield return new WaitForSecondsRealtime(0.45f); if (i > 40) break; }
            for (int s = 0; s < 3; s++) yield return EmpressTurn(bm, s, "d1" + s);
            notes.Add("after one Devour and one Bite: " + "level " + DevourerHunger.Of(he).Level);
            DevourerHunger.Of(he).played = true;                // nothing left out there: the mouth waits for a shot
            yield return EmpressTurn(bm, 3, "d16");
            for (int i = 0; i < 22; i++) { yield return Shot("d17_" + i.ToString("00")); yield return new WaitForSecondsRealtime(0.45f); }
            DevourerHunger h = DevourerHunger.Of(he);           // a bite out of a wall is the last he needs: the scene has to come at once
            h.played = false;
            DevourerHunger.Feed(he, 3.9f - h.Level);
            int bite = bm.Turn;
            for (int i = 0; i < 4 && FindAnyObjectByType<DevourerSong>() == null; i++) { bite = bm.Turn; yield return EmpressTurn(bm, 0, "d18_" + i); notes.Add("bite " + i + ": level " + h.Level + ", turn " + bm.Turn); yield return new WaitForSecondsRealtime(4f); }
            notes.Add("full by a bite: level " + h.Level + ", scene " + (FindAnyObjectByType<DevourerSong>() != null) + ", turn " + bm.Turn);
            yield break;
        }
        DevourerHunger.Feed(he, 4f);
        if (how >= 40) UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
        if (how == 41) { yield return WaitFor(() => bm.State == BattleState.Aiming && bm.Human.Active != null, 60f); bm.Human.SelectSlot(0); bm.Human.SimulateAim(45f, 0f); bm.Human.SimulateFire(); }
        yield return WaitFor(() => FindAnyObjectByType<DevourerSong>() != null, 90f);
        DevourerSong song = FindAnyObjectByType<DevourerSong>();
        if (how >= 20) { yield return WaitFor(() => FindAnyObjectByType<CathedralLight>() != null, 30f); song.Seek(19.3f); }
        float next = 0f, act = 0f;
        int turn = 0, frames = 0;
        double spent = 0;
        float worst = 0f, drop = 0f;
        UnityEngine.InputSystem.Keyboard k = UnityEngine.InputSystem.Keyboard.current ?? UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
        if (!k.enabled) UnityEngine.InputSystem.InputSystem.EnableDevice(k);
        while (song != null && BattleHUD.Cinematic) {
            float t = song.T;
            if (t > 20.9f && t < 21.6f) drop = Mathf.Max(drop, song.Dt);
            if (t > 24f && t < 66f) { frames++; spent += Time.unscaledDeltaTime; worst = Mathf.Max(worst, Time.unscaledDeltaTime); }
            if (t >= next) { next = t + (how < 10 && t > 6f && t < 13.4f ? 0.12f : how < 10 && t > 19.3f && t < 21.5f ? 0.04f : t < 23f ? 0.45f : 0.7f); yield return Shot("s" + (t * 100f).ToString("00000")); }
            if (how >= 40 && t >= act && t > 23f && t < 65f) {
                act = t + 0.9f;
                UnityEngine.InputSystem.Key key = how == 40 ? UnityEngine.InputSystem.Key.Digit1 + turn % 4 : turn % 4 == 3 ? UnityEngine.InputSystem.Key.LeftShift : turn % 4 == 1 ? UnityEngine.InputSystem.Key.D : UnityEngine.InputSystem.Key.Space;
                turn++;
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(k, new UnityEngine.InputSystem.LowLevel.KeyboardState(key));
                for (int i = 0; i < 9; i++) yield return null;
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(k, new UnityEngine.InputSystem.LowLevel.KeyboardState());
            }
            yield return null;
        }
        notes.Add("worst frame at the drop " + (drop * 1000f).ToString("0") + " ms");
        notes.Add("the fight: " + (frames / Math.Max(0.01, spent)).ToString("0") + " fps, worst frame " + (worst * 1000f).ToString("0") + " ms, rival hp " + (how == 41 ? me : foe).commander.hp + ", battle " + bm.State);
        for (int i = 0; i < 3; i++) { yield return new WaitForSecondsRealtime(1.5f); yield return Shot("z" + i); }
        notes.Add("afterwards: battle " + bm.State + ", turn " + bm.Turn + ", camera " + BattleCamera.I.enabled + ", song " + (song != null ? song.T.ToString("0.0") : "gone"));
    }

    // 40: a person is the Musician (clicks the four icons, then the keys) against a bot; 41: a person runs (keys pressed for him).
    IEnumerator Hands(int how) {
        TimeFX.Speed = 1f;
        yield return EmpressBattle(() => {
            GameSession.Mode = GameMode.Duel;
            GameSession.Duel = new DuelOptions { p1Class = how == 40 ? HeroClass.Musician : HeroClass.Soldier, p2Class = how == 40 ? HeroClass.Vampire : HeroClass.Musician, p2Controller = ControllerType.Bot, botDifficulty = 2, theme = ArenaTheme.Meadow, night = false, wind = false, seed = 12, firstTeam = 0 };
        });
        BattleManager bm = BattleManager.I;
        Fortress me = bm.fortresses[0], foe = bm.fortresses[1], artist = how == 40 ? me : foe;
        foe.commander.maxHP = foe.commander.hp = 100f;
        BattleCamera.I.enabled = false;
        Camera.main.transform.position = artist.commander.transform.position + new Vector3(how == 40 ? 0.3f : -0.3f, 1.3f, -5.5f);
        Camera.main.transform.rotation = Quaternion.identity;
        yield return WaitFor(() => bm.State == BattleState.Aiming && bm.Human.Active != null, 60f);
        yield return Shot("h0_close");
        BattleCamera.I.enabled = true;
        for (int i = 0; i < 3; i++) MusicBook.Of(artist).BurnOne();
        bm.Human.SelectSlot(0); bm.Human.SimulateAim(45f, 0f); bm.Human.SimulateFire();
        yield return WaitFor(() => FindAnyObjectByType<CathedralLight>() != null, 60f);
        CathedralSong song = FindAnyObjectByType<CathedralSong>();
        song.Seek(31.8f);
        yield return WaitFor(() => song.T > 34f, 30f);
        CathedralRun run = FindAnyObjectByType<CathedralRun>();
        CathedralPowers powers = FindAnyObjectByType<CathedralPowers>();
        notes.Add("runner human " + run.runner.Human + ", musician human " + run.master.IsHuman + ", buttons " + FindObjectsByType<UIButton>().Length);
        int casts = 0, jumps = 0;
        UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;   // the test's window is rarely the one in front
        powers.Cast += p => { casts++; notes.Add("  cast " + p + " at " + song.T.ToString("0.00") + (Application.isFocused ? "" : ", window in the background")); };
        UnityEngine.InputSystem.Keyboard k = UnityEngine.InputSystem.Keyboard.current ?? UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
        if (!k.enabled) { notes.Add("keyboard was off (window in the background): on again"); UnityEngine.InputSystem.InputSystem.EnableDevice(k); }
        float next = 0f, act = 0f;
        int turn = 0;
        while (song != null && BattleHUD.Cinematic) {
            if (song.T >= next) { next = song.T + (song.T < 41f ? 0.22f : 1.7f); yield return Shot("h" + (song.T * 10f).ToString("0000")); }
            if (song.T >= act && song.T < 74f) {
                act = song.T + 1.1f;
                if (how == 40) {
                    if (turn < 8) { foreach (UIButton b in FindObjectsByType<UIButton>()) if (b.name == CathedralPowers.Names[(turn + 2) % 4]) b.onClick(); }
                    else UnityEngine.InputSystem.InputSystem.QueueStateEvent(k, new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.Digit1 + turn % 4));
                } else UnityEngine.InputSystem.InputSystem.QueueStateEvent(k, new UnityEngine.InputSystem.LowLevel.KeyboardState(turn % 4 == 3 ? UnityEngine.InputSystem.Key.LeftShift : UnityEngine.InputSystem.Key.Space));
                turn++;
                float y0 = run.runner.s.y;
                for (int i = 0; i < 9; i++) yield return null;
                if (how == 41 && run.runner.s.y > y0 + 0.3f) jumps++;
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(k, new UnityEngine.InputSystem.LowLevel.KeyboardState());
            }
            yield return null;
        }
        notes.Add("casts " + casts + ", jumps by key " + jumps + ", runner " + (run == null ? "-" : run.Hits + " hits") + ", alive: musician " + artist.CommanderAlive + ", runner " + (artist == me ? foe : me).CommanderAlive);
        for (int i = 0; i < 4; i++) { yield return new WaitForSecondsRealtime(2f); yield return Shot("z" + i); notes.Add("battle " + bm.State + ", turn " + bm.Turn + ", camera " + BattleCamera.I.enabled + ", speed " + Time.timeScale); }
    }

    IEnumerator Musician(int how) {
        bool full = false;
        TimeFX.Speed = 1f;
        MainMenuUI ui = FindAnyObjectByType<MainMenuUI>();
        if (how == 0 && ui != null) foreach (string panel in new[] { "class", "duel" }) { ui.Show(panel); yield return new WaitForSecondsRealtime(1.3f); yield return Shot("m00_" + panel); }
        if (how >= 40) { yield return Hands(how); yield break; }
        if (how >= 20) { how -= 20; full = true; }        // 20 + N: rival N, the whole concert from its first note, no weapons before
        HeroClass[] rivals = { HeroClass.Soldier, HeroClass.Wizard, HeroClass.God, HeroClass.Vampire, HeroClass.Alien, HeroClass.Candidate, HeroClass.Gambler };
        yield return EmpressBattle(() => {
            GameSession.Mode = GameMode.Duel;
            GameSession.AutoPlay = how > 0 || full;
            GameSession.Duel = new DuelOptions { p1Class = HeroClass.Musician, p2Class = rivals[how % rivals.Length], p2Controller = ControllerType.Bot, botDifficulty = how == 0 ? 1 : 2, theme = ArenaTheme.Frost, night = true, wind = false, seed = 12, firstTeam = 0, p2Health200 = how == 0 };
        });
        BattleManager bm = BattleManager.I;
        Fortress me = bm.fortresses[0], foe = bm.fortresses[1];
        foe.commander.maxHP = foe.commander.hp = how == 0 ? 200f : 100f;
        if (how == 0) {
            yield return Shot("m01_arena");
            BattleCamera.I.Frame(new Bounds(me.commander.transform.position + Vector3.up, Vector3.one * 2f), 1.2f, true);
            BattleCamera.I.enabled = false;
            Camera.main.transform.position = me.commander.transform.position + new Vector3(0.3f, 1.4f, -6.5f);
            Camera.main.transform.rotation = Quaternion.identity;
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Shot("m02_close");
            BattleCamera.I.enabled = true;
            for (int i = 0; i < 4 && Alive(bm) && bm.State != BattleState.Finished; i++) { me.commander.hp = me.commander.maxHP; MusicBook.Of(me).RewindState = 0; yield return EmpressTurn(bm, i, "m1" + i); if (!Alive(bm) || bm.State == BattleState.Finished) yield break; notes.Add("foe hp " + foe.commander.hp.ToString("0") + " walls " + (foe.Integrity * 100f).ToString("0") + " %, his book " + (MusicBook.Of(me) != null ? MusicBook.Of(me).StatusText : "-")); }
            foe.commander.hp = foe.commander.maxHP;
        }
        yield return WaitFor(() => (bm.State == BattleState.Aiming && (how > 0 || bm.Human.Active != null)) || bm.State == BattleState.Finished, 60f);
        if (how == 0) MusicBook.Of(me).RewindState = 0;
        for (int i = 0; i < 3; i++) if (!MusicBook.Of(me).Finished) { MusicBook.Of(me).BurnOne(); if (how == 0 && i == 0) { yield return new WaitForSecondsRealtime(0.5f); yield return Shot("m20_burn"); } }
        if (how == 0) { bm.Human.SelectSlot(0); bm.Human.SimulateAim(45f, 0f); bm.Human.SimulateFire(); }
        yield return WaitFor(() => FindAnyObjectByType<CathedralSong>() != null, 40f);
        CathedralSong song = FindAnyObjectByType<CathedralSong>();
        if (song == null) { notes.Add("no concert"); yield break; }
        float next = 0f, last = Time.realtimeSinceStartup;
        float[] sum = new float[5], worst = new float[5];
        int[] count = new int[5];
        bool sought = false, stood = false;
        float off = 0f, since = 0f;
        AudioSource heard = song.GetComponent<AudioSource>();
        GameSession.AutoPlay = true;                                                  // both sides of the run are played by bots here
        while (song != null && BattleHUD.Cinematic) {
            CathedralRun run = FindAnyObjectByType<CathedralRun>();
            if (how > 0 && !full && !sought && song.T > 1.5f && FindAnyObjectByType<CathedralLight>() != null) { sought = true; song.Seek(31.5f); }
            if (heard.isPlaying && heard.time > 0f && since > 0.3f) off = Mathf.Max(off, Mathf.Abs(song.T - heard.time));
            since += Time.unscaledDeltaTime;
            if (!stood && song.T > (full ? 3f : 40f)) { stood = true; notes.Add("picture and song apart before the standstill: " + (off * 1000f).ToString("0") + " ms"); System.Threading.Thread.Sleep(2400); off = since = 0f; yield return null; yield return null; since = 0f; }
            float t = song.T, gap = t < 13f ? 1.1f : t < 34f ? 0.42f : 0.95f;
            if (t >= next) { next = t + gap; yield return Shot("s" + (t * 10f).ToString("0000")); last = Time.realtimeSinceStartup; }
            yield return null;
            float now = Time.realtimeSinceStartup, frame = now - last;
            last = now;
            int part = t < 6.5f ? 0 : t < 19f ? 1 : t < 33f ? 2 : t < 62f ? 3 : 4;
            sum[part] += frame; count[part]++; worst[part] = Mathf.Max(worst[part], frame);
        }
        for (int i = 0; i < 5; i++) if (count[i] > 0) notes.Add("  " + new[] { "words", "outside", "inside", "run", "inferno" }[i] + ": " + (count[i] / sum[i]).ToString("0") + " fps, slowest frame " + (worst[i] * 1000f).ToString("0") + " ms");
        notes.Add("picture and song apart after a standstill of 2.4 s: " + (off * 1000f).ToString("0") + " ms");
        notes.Add("concert over at " + (song != null ? song.T.ToString("0.0") : "-") + ", foe " + (foe.CommanderAlive ? foe.commander.hp.ToString("0") + " hp" : "dead") + ", musician " + (me.CommanderAlive ? "alive" : "dead"));
        yield return new WaitForSecondsRealtime(1f);
        yield return Shot("t_after1");
        yield return new WaitForSecondsRealtime(4f);
        yield return Shot("t_after2");
        notes.Add("battle " + bm.State + ", winner " + (bm.Winner != null ? bm.Winner.fortresses[0].DisplayName : "-") + ", song still playing: " + (song != null ? song.T.ToString("0.0") : "no"));
        GameSession.AutoPlay = false;
    }

    // Every music that is playing right now, by the object it plays on (whatever the volume: the tests run without sound).
    static List<string> Heard() {
        List<string> on = new List<string>();
        foreach (AudioSource a in FindObjectsByType<AudioSource>())
            if (a.isPlaying && a.clip != null && a.clip.length > 8f && !a.clip.name.ToLowerInvariant().Contains("ambien")) on.Add(a.gameObject.name + "/" + a.clip.name);
        on.Sort();
        return on;
    }

    // Watches the music every frame and writes down each change, and how long more than one played.
    IEnumerator Listen(Func<bool> until) {
        string last = null;
        float from = Time.realtimeSinceStartup, both = 0f;
        while (!until()) {
            List<string> on = Heard();
            string now = on.Count == 0 ? "silence" : string.Join(" + ", on);
            if (now != last) { notes.Add("  " + (Time.realtimeSinceStartup - from).ToString("0.00") + " s: " + now); last = now; }
            if (on.Count > 1) both += Time.unscaledDeltaTime;
            yield return null;
        }
        notes.Add("  more than one at once: " + both.ToString("0.00") + " s");
    }

    IEnumerator TwoMusics(bool herFirst) {
        TimeFX.Speed = 1f;
        notes.Add(herFirst ? "her rebirth, then his concert" : "his concert, then her rebirth");
        yield return EmpressBattle(() => {
            GameSession.Mode = GameMode.Duel;
            GameSession.Duel = new DuelOptions { p1Class = HeroClass.Empress, p2Class = HeroClass.Musician, p2Controller = ControllerType.Bot, botDifficulty = 1, theme = ArenaTheme.Meadow, night = false, wind = false, seed = 12, firstTeam = 0 };
        });
        bool over = false;
        Coroutine ear = StartCoroutine(Listen(() => over));
        BattleManager bm = BattleManager.I;
        Fortress her = bm.fortresses[0], him = bm.fortresses[1];
        for (int part = 0; part < 2; part++) {
            notes.Add(part == 0 == herFirst ? " rebirth:" : " concert:");
            if (part == 0 == herFirst) {
                yield return EmpressKill(bm, her, "y" + (herFirst ? 0 : 1));
                continue;
            }
            yield return WaitFor(() => bm.State == BattleState.Aiming && bm.Human.Active != null, 60f);
            her.commander.hp = her.commander.maxHP = 900f;
            for (int i = 0; i < 3; i++) MusicBook.Of(him).BurnOne();
            bm.Human.SelectSlot(0); bm.Human.SimulateAim(45f, 0f); bm.Human.SimulateFire();
            yield return WaitFor(() => FindAnyObjectByType<CathedralLight>() != null, 60f);
            FindAnyObjectByType<CathedralSong>().Seek(72f);
            yield return WaitFor(() => !BattleHUD.Cinematic, 60f);
            notes.Add(" back in the arena, her hp " + her.commander.hp.ToString("0"));
            yield return new WaitForSecondsRealtime(4f);
        }
        yield return new WaitForSecondsRealtime(3f);
        if (herFirst) {                                             // his song runs out: the arena's own music, not hers
            notes.Add(" his song ends:");
            FindAnyObjectByType<CathedralSong>().Seek(10000f);
            yield return new WaitForSecondsRealtime(6f);
        }
        over = true;
        yield return ear;
    }

    static UIButton FindButton(string objectName) {
        foreach (UIButton b in FindObjectsByType<UIButton>()) if (b.name == objectName) return b;
        return null;
    }

    static UIButton TileOf(HeroClass c) { return FindButton("Tile " + ClassDefs.Get(c).name); }

    // Every fighter's act from its entrance on, half of them on the right side; then a duel set up with clicks alone.
    IEnumerator SelectScreen(int quarter) {
        MainMenuUI ui = FindAnyObjectByType<MainMenuUI>();
        ui.Show("class");
        yield return new WaitForSecondsRealtime(1.6f);
        yield return Shot("s0_campaign");
        TileOf(HeroClass.Dali).onClick();
        yield return new WaitForSecondsRealtime(2.6f);
        yield return Shot("s0_levels");
        notes.Add("campaign: chose " + ui.SelectedClass + ", space camera " + (Camera.main != null ? Camera.main.name : "none"));
        ui.Show("duel");
        yield return new WaitForSecondsRealtime(1.5f);
        int frames = Time.frameCount;
        float clock = Time.realtimeSinceStartup;
        yield return new WaitForSecondsRealtime(4f);
        notes.Add("select screen fps: " + ((Time.frameCount - frames) / (Time.realtimeSinceStartup - clock)).ToString("0"));
        ui.Show("duel");
        yield return new WaitForSecondsRealtime(1.2f);
        for (int side = 0; side < 2; side++) {
            for (int i = side; i < Classes.Playable; i += 2) {
                if (quarter >= 0 && (side != quarter / 2 || i / (Classes.Playable / 2) != quarter % 2)) continue;
                HeroClass c = (HeroClass)i;
                TileOf(side == 0 ? HeroClass.Candidate : HeroClass.Soldier).onHover();
                TileOf(c).onHover();
                float start = Time.time;
                for (int k = 0; k < 14; k++) {
                    while (Time.time < start + 0.1f + k * 0.5f) yield return null;
                    yield return Shot("s1_" + i + c + "_" + k.ToString("00"));
                }
            }
            if (quarter >= 0 && side == 1) yield break;
            if (side == 0) {
                TileOf(HeroClass.Lich).onClick();
                yield return new WaitForSecondsRealtime(0.15f);
                yield return Shot("s2_lock_a");
                yield return new WaitForSecondsRealtime(0.3f);
                yield return Shot("s2_lock_b");
                yield return new WaitForSecondsRealtime(1f);
            }
        }
        TileOf(HeroClass.Empress).onClick();
        yield return new WaitForSecondsRealtime(0.12f);
        yield return Shot("s3_lock_a");
        for (int k = 0; k < 4; k++) {
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Shot("s3_lock_b" + k);
        }
        MenuFighterPage page = FindAnyObjectByType<MenuFighterPage>();      // the one that is open
        bool one = page.StepBack();
        yield return new WaitForSecondsRealtime(0.8f);
        yield return Shot("s3_back");
        bool two = page.StepBack();
        yield return new WaitForSecondsRealtime(0.8f);
        yield return Shot("s3_back2");
        notes.Add("back: " + one + ", " + two + ", then " + page.StepBack());
        TileOf(HeroClass.Wizard).onHover();
        TileOf(HeroClass.Vampire).onClick();
        yield return new WaitForSecondsRealtime(1.2f);
        TileOf(HeroClass.Vampire).onClick();
        yield return new WaitForSecondsRealtime(2.2f);
        yield return Shot("s3_mirror");
        yield return LoadBattle(() => StartCoroutine(PressFight()));
        BattleManager bm = BattleManager.I;
        notes.Add("duel (Vampire twice): " + bm.fortresses[0].HeroClass + " against " + bm.fortresses[1].HeroClass + ", sun " + (RenderSettings.sun != null) + ", camera " + (Camera.main != null));
        yield return new WaitForSecondsRealtime(1f);
        yield return Shot("s5_battle");
    }

    IEnumerator PressFight() {
        FindButton("Button FIGHT!").onClick();
        for (int k = 0; k < 8; k++) {
            yield return new WaitForSecondsRealtime(0.28f);
            yield return Shot("s4_fight" + k);
        }
    }

    // Clicks the duel page's 200 HP switch and FIGHT! as a player would; then player 2 rises as the Death Empress.
    IEnumerator HealthSwitch(bool on) {
        if (SceneManager.GetActiveScene().name != GameSession.MenuScene) GameSession.ToMenu();
        yield return WaitFor(() => SceneManager.GetActiveScene().name == GameSession.MenuScene && FindAnyObjectByType<MainMenuUI>() != null, 20f);
        yield return new WaitForSecondsRealtime(1f);
        FindAnyObjectByType<MainMenuUI>().Show("duel");
        yield return new WaitForSecondsRealtime(1.3f);
        TileOf(HeroClass.Soldier).onClick();
        yield return new WaitForSecondsRealtime(1.3f);
        TileOf(HeroClass.Wizard).onClick();
        yield return new WaitForSecondsRealtime(1.8f);
        UISwitch s = null;
        foreach (UISwitch x in FindObjectsByType<UISwitch>()) if (x.transform.parent.GetComponentInChildren<TMPro.TextMeshProUGUI>().text == "200 HP") s = x;
        notes.Add("switch found " + (s != null) + ", was " + s.Value);
        s.GetComponent<UIButton>().onClick();
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Shot("h_" + (on ? "on" : "off"));
        yield return LoadBattle(() => FindButton("Button FIGHT!").onClick());
        yield return new WaitForSecondsRealtime(1f);
        Commander a = BattleManager.I.fortresses[0].commander, c = BattleManager.I.fortresses[1].commander;
        notes.Add("switch " + (on ? "on" : "off") + ": player 1 " + a.fortress.HeroClass + " " + a.hp + "/" + a.maxHP + ", player 2 " + c.fortress.HeroClass + " " + c.hp + "/" + c.maxHP);
        yield return Shot("h_battle_" + (on ? "on" : "off"));
        c.RiseAs(HeroClass.DeathEmpress, c.transform.position);
        notes.Add("  risen as the Death Empress " + c.hp + "/" + c.maxHP);
    }

    // She changes places with a Soldier bot. Then her Grasp must eat the walls he stands before, his shots must hit the
    // walls she stands in, a rewind must undo it, and a second Exile must bring both home.
    IEnumerator Exile() {
        TimeFX.Speed = 1f;
        yield return EmpressBattle(() => {
            GameSession.Mode = GameMode.Duel;
            GameSession.Duel = new DuelOptions { p1Class = HeroClass.Empress, p2Class = HeroClass.Soldier, p2Controller = ControllerType.Bot, botDifficulty = 1, theme = ArenaTheme.Meadow, night = false, wind = false, seed = 12, firstTeam = 0 };
        });
        BattleManager bm = BattleManager.I;
        Fortress me = bm.fortresses[0], foe = bm.fortresses[1];
        me.commander.RiseAs(HeroClass.DeathEmpress, me.commander.transform.position);
        me.commander.hp = me.commander.maxHP = 900f;
        GameSession.ForcedSlot = 0;       // the Soldier's plain throw
        void hit(Projectile p, Vector3 at) {
            if (p.owner != foe) return;
            Block wall = null;
            foreach (Collider c in Physics.OverlapSphere(at, 0.6f)) { Block b = c.GetComponentInParent<Block>(); if (b != null) { wall = b; break; } }
            notes.Add("  his " + p.name + " hits at x " + at.x.ToString("0.0") + ": " + (wall == null ? "no wall" : "a wall of player " + (wall.fortress.index + 1)));
        }
        Projectile.AnyImpact += hit;
        notes.Add("start: " + Sides(me, foe));
        yield return WaitFor(() => bm.State == BattleState.Aiming && bm.Human.Active != null, 60f);
        BattleSnapshot before = BattleSnapshot.Take(bm);
        int walls = me.blocks.Count; float health = foe.commander.hp;
        yield return EmpressTurn(bm, 3, "x0");
        notes.Add("Exile: " + (health - foe.commander.hp).ToString("0.0") + " damage, " + (walls - foe.blocks.Count) + " blocks broken");
        notes.Add("after Exile: " + Sides(me, foe));
        for (int i = 0; i < 2; i++) {
            float hp = 0f; int his = 0, hers = 0;
            yield return WaitFor(() => bm.State == BattleState.Aiming && bm.Human.Active != null, 60f);
            foe.commander.hp = foe.commander.maxHP; hp = foe.commander.hp; his = foe.blocks.Count; hers = me.blocks.Count;
            notes.Add("his turn is over: " + Sides(me, foe));
            yield return EmpressTurn(bm, 0, "x1" + i);
            notes.Add("Grasp took " + (his - foe.blocks.Count) + " of his blocks, " + (hers - me.blocks.Count) + " of hers, " + (hp - foe.commander.hp).ToString("0") + " health");
            if (!foe.CommanderAlive) yield break;
        }
        foe.commander.hp = health = foe.commander.maxHP; walls = me.blocks.Count;
        yield return EmpressTurn(bm, 3, "x2");
        notes.Add("Exile: " + (health - foe.commander.hp).ToString("0.0") + " damage, " + (walls - foe.blocks.Count) + " blocks broken");
        notes.Add("after the second Exile: " + Sides(me, foe));
        yield return WaitFor(() => bm.State == BattleState.Aiming && bm.Human.Active != null, 60f);
        yield return EmpressTurn(bm, 3, "x3");
        yield return WaitFor(() => bm.State == BattleState.Aiming && bm.Human.Active != null, 60f);
        notes.Add("after the third Exile: " + Sides(me, foe));
        before.Restore(null);
        yield return new WaitForSecondsRealtime(1.5f);
        notes.Add("rewound to the start: " + Sides(me, foe));
        yield return Shot("x4_rewound");
        Projectile.AnyImpact -= hit;
        GameSession.ForcedSlot = -1;
    }

    static string Sides(Fortress a, Fortress b) {
        string one(Fortress f) {
            float x = 0f;
            foreach (Block k in f.blocks) x += k.transform.position.x / f.blocks.Count;
            return f.HeroClass + " x " + f.commander.transform.position.x.ToString("0.0") + " facing " + f.Facing + ", her/his " + f.blocks.Count + " blocks round x " + x.ToString("0.0") + ", base x " + f.transform.position.x.ToString("0") + ", walls " + (f.Integrity * 100f).ToString("0") + " %";
        }
        return one(a) + " | " + one(b);
    }

    IEnumerator Direct() {
        for (int slot = 0; slot < 4; slot++) {
            WeaponDef def = WeaponDefs.ForClass(HeroClass.Musician, slot);
            string each = "";
            for (int i = 0; i < 3; i++) {
                int seed = 12 + i;
                yield return EmpressBattle(() => {
                    GameSession.Mode = GameMode.Duel;
                    GameSession.AutoPlay = false;
                    GameSession.Duel = new DuelOptions { p1Class = HeroClass.Musician, p2Class = HeroClass.Soldier, p2Controller = ControllerType.Bot, botDifficulty = 1, theme = ArenaTheme.Meadow, night = false, wind = false, seed = seed, firstTeam = 0 };
                });
                BattleManager bm = BattleManager.I;
                yield return WaitFor(() => bm.State == BattleState.Aiming && bm.Human.Active != null, 60f);
                Fortress me = bm.fortresses[0], foe = bm.fortresses[1];
                Commander c = foe.commander;
                foreach (Block b in foe.blocks) if (b != null && b.GetComponentInChildren<Collider>().bounds.min.y > c.transform.position.y - 0.1f) b.gameObject.SetActive(false);
                c.hp = c.maxHP = 1000f;
                yield return new WaitForSeconds(0.5f);
                float hp = c.hp;
                if (slot == 0) for (int n = 0; n < 3; n++) { WeaponFactory.Spawn<StaccatoNote>("Note", me, def, c.AimPoint + Vector3.left * 4f, Vector3.right * 25f); yield return new WaitForSeconds(0.17f); }
                else if (slot == 1) CrescendoWave.Fire(me, def, c.AimPoint + Vector3.left * 20f, Vector3.right * 25f);
                else if (slot == 2) MetronomeProjectile.Fire(me, def, c.AimPoint + Vector3.left * 4f, Vector3.right * 25f);
                else PianoCall.Fire(me, def, c.AimPoint + Vector3.left * 4f, Vector3.right * 25f);
                yield return new WaitForSeconds(1.2f);
                if (i == 0) yield return Shot("d" + slot);
                yield return new WaitForSeconds(4f);
                each += " " + (hp - c.hp).ToString("0");
            }
            notes.Add("DIRECT " + def.id + ":" + each);
        }
    }

    IEnumerator EmpressBattle(Action setup) {
        GameSession.AutoPlay = false;
        setup();
        yield return LoadBattle(() => SceneFader.Load(GameSession.BattleScene));
        yield return new WaitForSecondsRealtime(0.5f);
        foreach (Fortress f in BattleManager.I.fortresses) Debug.Log("[Siege] starts: player " + (f.index + 1) + " " + f.HeroClass + " hp " + f.commander.hp + "/" + f.commander.maxHP);
        for (int i = 1; i < BattleManager.I.fortresses.Count; i++) BattleManager.I.fortresses[i].commander.hp = BattleManager.I.fortresses[i].commander.maxHP = 900f;   // they have to live to the last picture
    }

    // One turn of hers with weapon `slot`, aimed at the nearest enemy commander, photographed as it goes.
    IEnumerator EmpressTurn(BattleManager bm, int slot, string tag) {
        yield return WaitFor(() => !Alive(bm) || bm.State == BattleState.Finished || (bm.State == BattleState.Aiming && bm.Human.Active != null), 60f);
        if (!Alive(bm) || bm.State == BattleState.Finished || bm.Human.Active == null) { notes.Add(tag + ": no turn (" + (Alive(bm) ? bm.State.ToString() : "gone") + ")"); yield break; }
        Fortress me = bm.Human.Active;
        me.cooldowns[slot] = 0;
        bm.Human.SelectSlot(slot);
        WeaponDef def = me.SelectedWeapon;
        Commander foe = EmpressKit.NearestEnemy(me);
        if (me.displaced && foe != null) me.Face(foe.transform.position.x >= me.commander.transform.position.x ? 1 : -1);
        Vector3 v = new Vector3(me.Facing, 1f, 0f);
        if (foe != null && !def.selfCast) Ballistics.Solve(me.LaunchOrigin, foe.AimPoint, def, 0f, false, out v);
        bm.Human.SimulateAim(def.selfCast ? 60f : Ballistics.AngleOf(v, me.Facing), Mathf.InverseLerp(def.minSpeed, def.maxSpeed, v.magnitude));
        yield return new WaitForSecondsRealtime(0.9f);
        yield return Shot(tag + "_" + def.name + "_0_aim");
        bm.Human.SimulateAim(def.selfCast ? 60f : Ballistics.AngleOf(v, me.Facing), Mathf.InverseLerp(def.minSpeed, def.maxSpeed, v.magnitude));
        bm.Human.SimulateFire();
        float start = Time.time;
        foreach (float at in new[] { 0.2f, 0.5f, 0.8f, 1.1f, 1.5f, 1.9f, 2.4f, 3f }) {
            while (Time.time < start + at) yield return null;
            yield return Shot(tag + "_" + def.name + "_" + Mathf.RoundToInt(at * 10f).ToString("00"));
        }
        yield return WaitFor(() => !Alive(bm) || bm.State != BattleState.Resolving, 30f);
        notes.Add(tag + " " + def.name + " done, errors so far " + errors);
    }

    IEnumerator EmpressKill(BattleManager bm, Fortress me, string tag) {
        yield return WaitFor(() => !Alive(bm) || (bm.State == BattleState.Aiming && bm.Human.Active != null), 60f);
        if (!Alive(bm)) yield break;
        bm.Human.SelectSlot(0);
        bm.Human.SimulateAim(20f, 0f);
        bm.Human.SimulateFire();
        yield return new WaitForSeconds(0.5f);
        me.commander.shield = null;
        me.commander.ApplyDamage(new DamageInfo(999f, DamageType.Explosion, me.commander.AimPoint, bm.fortresses[1], new Vector3(-8f, 6f, 0f)));
        notes.Add(tag + " killed: awaits " + EmpressRebirth.Awaits(me));
        yield return WaitFor(() => VoidRealm.I != null && VoidRealm.I.scene, 20f);
        float start = Time.unscaledTime;
        for (int i = 0; i < 60 && Alive(bm) && VoidRealm.I != null && VoidRealm.I.scene; i++) {
            yield return Shot(tag + "_rise_" + i.ToString("00") + "_" + Mathf.RoundToInt((Time.unscaledTime - start) * 10f).ToString("000"));
            yield return new WaitForSecondsRealtime(0.12f);
        }
        notes.Add(tag + " risen: alive " + me.CommanderAlive + ", class " + me.HeroClass + ", hp " + me.commander.hp + ", song at " + (VoidRealm.I != null ? VoidRealm.I.SongTime.ToString("0.00") : "-") + ", scene took " + (Time.unscaledTime - start).ToString("0.0") + " s");
        yield return new WaitForSecondsRealtime(1.2f);
        yield return Shot(tag + "_after");
    }

    // A whole bot-vs-bot duel to the end, for the result screen and balance (turn count).
    IEnumerator FullDuel() {
        GameSession.AutoPlay = true;
        GameSession.Duel = new DuelOptions {
            p1Class = HeroClass.God, p2Class = HeroClass.Soldier, p2Controller = ControllerType.Bot, botDifficulty = 2,
            theme = ArenaTheme.Asgard, night = false, wind = true, seed = 5,
        };
        yield return LoadBattle(GameSession.StartDuel);
        BattleManager bm = BattleManager.I;
        float start = Time.realtimeSinceStartup;
        int lastShotTurn = 0;
        while (Alive(bm) && bm.State != BattleState.Finished && Time.realtimeSinceStartup - start < 300f) {
            if (bm.Turn >= lastShotTurn + 4 && bm.State == BattleState.Resolving) {
                lastShotTurn = bm.Turn;
                yield return new WaitForSeconds(0.8f);
                yield return Shot("f_turn" + bm.Turn.ToString("00"));
            }
            yield return null;
        }
        if (Alive(bm)) {
            notes.Add("full duel: " + (bm.State == BattleState.Finished ? "finished" : "NOT finished") + " after " + bm.Turn + " turns, winner team " +
                      (bm.Winner != null ? bm.Winner.id.ToString() : "-") + ", " + (Time.realtimeSinceStartup - start).ToString("0") + " s");
            yield return new WaitForSecondsRealtime(2.5f);
            yield return Shot("f_result");
        }
    }

    IEnumerator CampaignLevel(int level) {
        GameSession.AutoPlay = true;
        GameSession.PlayerClass = (HeroClass)(level % Classes.Playable);
        yield return LoadBattle(() => GameSession.StartCampaignLevel(level));
        BattleManager bm = BattleManager.I;
        yield return new WaitForSecondsRealtime(0.9f);
        yield return Shot("c" + (level + 1).ToString("00") + "_0_intro");
        yield return WaitFor(() => !Alive(bm) || bm.State == BattleState.Aiming, 20f);
        yield return new WaitForSeconds(0.4f);
        yield return Shot("c" + (level + 1).ToString("00") + "_1_overview");
        for (int t = 0; t < 2 && Alive(bm); t++) yield return CaptureTurn(bm, "c" + (level + 1).ToString("00"));
    }

    // Weapon damage benchmark: every aimed weapon of the given classes (not self-casts or the clocks) is thrown once,
    // with a perfect throw and no wind, at a fresh Soldier keep, `trials` times on different layouts (the same layouts
    // for every weapon). Notes the enemy commander's damage, the keep's integrity loss and the blocks it lost, measured
    // when the target's turn starts, so the first flare of a painted sun counts (the anteater eats on Dalí's own turns,
    // so it shows nothing here, and the bone dragon's later passes are missed). A kill also counts the defeated keep's
    // collapse in its integrity and blocks. The Gambler's chance weapons are benched per outcome (BenchVariants).
    IEnumerator Bench(int trials, List<int> classes) {
        foreach (int c in classes) {
            for (int slot = 0; slot < 4; slot++) {
                WeaponDef def = WeaponDefs.ForClass((HeroClass)c, slot);
                if (def.selfCast || def.id == WeaponId.MeltingClocks) continue;
                foreach (var variant in BenchVariants(def)) {
                    GamblerHand.ForcedCard = variant.card;
                    GamblerHand.ForcedFlip = variant.flip;
                    CandidateVotes.ForcedTier = variant.tier;
                    yield return BenchWeapon(c, slot, def, variant.label, trials);
                }
            }
        }
        GamblerHand.ForcedCard = -1;
        GamblerHand.ForcedFlip = -1;
        CandidateVotes.ForcedTier = -1;
        benchSlot = -1;
        TimeFX.Speed = 1.4f;
    }

    IEnumerator BenchWeapon(int c, int slot, WeaponDef def, string label, int trials) {
        AIProfile perfect = new AIProfile { skill = 1f, aimError = 0f, powerError = 0f, windSense = 1f, thinkTime = 0.2f };
        float hpSum = 0f, integritySum = 0f;
        int lostSum = 0, kills = 0, runs = 0;
        List<string> each = new List<string>();
        for (int t = 0; t < trials; t++) {
            benchSlot = slot;
            GameSession.AutoPlay = true;
            GameSession.Mode = GameMode.Duel;
            GameSession.Duel = new DuelOptions {
                p1Class = (HeroClass)c, p2Class = HeroClass.Soldier, p2Controller = ControllerType.Bot, botDifficulty = 2,
                theme = ArenaTheme.Meadow, night = false, wind = false, seed = 200 + t, firstTeam = 0,
            };
            yield return LoadBattle(() => SceneFader.Load(GameSession.BattleScene));
            BattleManager bm = BattleManager.I;
            if (!Alive(bm) || bm.fortresses.Count < 2) { each.Add("no battle"); continue; }
            Fortress me = bm.fortresses[0], enemy = bm.fortresses[1];
            me.setup.ai = perfect;   // read when its first turn starts, after the intro
            TimeFX.Speed = 2.5f;
            yield return WaitFor(() => !Alive(bm) || (bm.State == BattleState.Aiming && bm.Current == me), 30f);
            if (!Alive(bm) || bm.Current != me) { each.Add("no turn"); continue; }
            float hp0 = enemy.commander.hp, integrity0 = enemy.Integrity;
            losses.Remove(enemy);
            yield return WaitFor(() => !Alive(bm) || bm.State == BattleState.Finished || (bm.State == BattleState.Aiming && bm.Current == enemy), 60f);
            if (!Alive(bm)) { each.Add("lost battle"); continue; }
            float hp = hp0 - (enemy.CommanderAlive ? enemy.commander.hp : 0f), integrity = (integrity0 - enemy.Integrity) * 100f;
            losses.TryGetValue(enemy, out int[] n);
            int lost = n != null ? n[0] + n[1] + n[2] : 0;
            runs++;
            hpSum += hp;
            integritySum += integrity;
            lostSum += lost;
            if (!enemy.CommanderAlive) kills++;
            each.Add(Mathf.RoundToInt(hp) + "/" + Mathf.RoundToInt(integrity) + "%/" + lost);
        }
        int k = Mathf.Max(1, runs);
        notes.Add("BENCH " + ((HeroClass)c).ToString().PadRight(8) + (def.id + (label.Length > 0 ? " " + label : "")).PadRight(18) + " cd" + def.cooldown +
                  "  commander -" + (hpSum / k).ToString("0").PadLeft(3) + "  integrity -" + (integritySum / k).ToString("0").PadLeft(2) +
                  "%  blocks " + ((float)lostSum / k).ToString("0.0").PadLeft(4) + "  kills " + kills + "/" + runs +
                  "   [" + string.Join("  ", each) + "]");
    }

    // What one weapon is benched as: the Gambler's Deck of Fate once per kind of card (deck index: 0 = Two, 16 = Six, 32 = Ten,
    // 36 Jack, 40 Queen, 44 King, 48 Ace, 52 Joker), his coin as a won call (a lost one does nothing), the Candidate's
    // weapons with no votes and with all of them; anything else once.
    static List<(string label, int card, int flip, int tier)> BenchVariants(WeaponDef def) {
        if (def.id == WeaponId.DeckOfFate)
            return new List<(string, int, int, int)> { ("2", 0, -1, -1), ("6", 16, -1, -1), ("10", 32, -1, -1), ("J", 36, -1, -1), ("Q", 40, -1, -1),
                                                       ("K", 44, -1, -1), ("A", 48, -1, -1), ("Joker", 52, -1, -1) };
        if (def.id == WeaponId.CoinToss) return new List<(string, int, int, int)> { ("won", -1, 1, -1) };
        if (def.heroClass == HeroClass.Candidate)
            return new List<(string, int, int, int)> { ("0%", -1, -1, 0), ("100%", -1, -1, CandidateVotes.MaxTier) };
        return new List<(string, int, int, int)> { ("", -1, -1, -1) };
    }

    // Full bot-vs-bot duels (both sides the same Hard bot, wind on, the arena changing) of each given class against
    // every other class, `games` per pairing with the sides and the first throw alternating. Notes the wins per pairing;
    // a duel still going after 40 turns counts as a draw.
    List<string> rivals;       // null = all
    IEnumerator DuelSeries(int games, List<int> classes) {
        foreach (int c in classes) {
            int won = 0, played = 0;
            List<string> pairs = new List<string>();
            for (int o = 0; o < Classes.Playable; o++) {
                if (o == c || rivals != null && !rivals.Contains(o.ToString())) continue;
                int w = 0, l = 0, d = 0;
                for (int g = 0; g < games; g++) {
                    bool left = g % 2 == 0;   // which side this class plays
                    GameSession.AutoPlay = true;
                    GameSession.Mode = GameMode.Duel;
                    GameSession.Duel = new DuelOptions {
                        p1Class = (HeroClass)(left ? c : o), p2Class = (HeroClass)(left ? o : c), p2Controller = ControllerType.Bot, botDifficulty = 2,
                        theme = (ArenaTheme)((c + o + g) % 5), night = false, wind = true, seed = 300 + 7 * g + o, firstTeam = (g / 2) % 2,
                    };
                    yield return LoadBattle(() => SceneFader.Load(GameSession.BattleScene));
                    BattleManager bm = BattleManager.I;
                    if (!Alive(bm)) continue;
                    foreach (Fortress f in bm.fortresses) f.setup.ai = AIProfile.FromSkill(0.65f);
                    TimeFX.Speed = 2.5f;
                    yield return WaitFor(() => !Alive(bm) || bm.State == BattleState.Finished || bm.Turn > 40, 600f);
                    if (!Alive(bm)) continue;
                    foreach (Fortress f in bm.fortresses) Debug.Log("[Siege] duel over, turn " + bm.Turn + ": " + f.HeroClass + " hp " + f.commander.hp.ToString("0") + " walls " + (f.Integrity * 100f).ToString("0") + "% " + f.defeatReason);
                    if (bm.State != BattleState.Finished || bm.Winner == null) d++;
                    else if (bm.Winner.id == (left ? 0 : 1)) w++;
                    else l++;
                }
                won += w;
                played += w + l + d;
                pairs.Add(((HeroClass)o) + " " + w + "-" + l + (d > 0 ? " (" + d + " draw)" : ""));
                notes.Add("  duels " + ((HeroClass)c) + " vs " + pairs[pairs.Count - 1]);   // kept if the watchdog stops the series
            }
            notes.Add("DUELS " + ((HeroClass)c).ToString().PadRight(8) + " won " + won + "/" + played + "   " + string.Join(", ", pairs));
        }
        TimeFX.Speed = 1.4f;
    }

    // ------------------------------------------------------------------ helpers
    IEnumerator CaptureTurn(BattleManager bm, string tag) {
        yield return WaitFor(() => !Alive(bm) || bm.State == BattleState.Finished || (bm.State == BattleState.Aiming && bm.Turn > lastCaptured), 30f);
        if (!Alive(bm) || bm.State == BattleState.Finished) yield break;
        lastCaptured = bm.Turn;
        NoteChanges(bm, tag);
        string name = tag + "_t" + bm.Turn.ToString("00") + "_" + (bm.Current != null ? bm.Current.HeroClass.ToString() : "?");
        yield return new WaitForSeconds(1.15f);
        yield return Shot(name + "_a_aim");
        impactSeen = false;
        yield return WaitFor(() => !Alive(bm) || bm.State != BattleState.Aiming, 20f);
        if (!Alive(bm)) yield break;
        string weapon = bm.LastShot != null && bm.Current != null ? bm.Current.Weapon(bm.LastShot.slot).id.ToString() : "unknown";
        lastLabel = "t" + bm.Turn.ToString("00") + " " + (bm.Current != null ? bm.Current.HeroClass.ToString() : "?") + " " + weapon;
        yield return new WaitForSeconds(0.4f);
        if (Alive(bm) && !impactSeen && bm.State == BattleState.Resolving) yield return Shot(name + "_b0_" + weapon + "_flight");
        yield return WaitFor(() => !Alive(bm) || impactSeen || bm.State != BattleState.Resolving, 12f);
        yield return new WaitForSeconds(0.3f);
        yield return Shot(name + "_b_" + weapon + "_impact");
        yield return new WaitForSeconds(1.0f);
        yield return Shot(name + "_c_" + weapon + "_after");
        yield return WaitFor(() => !Alive(bm) || bm.State != BattleState.Resolving, 30f);
    }

    // What changed since the last captured aim (that turn's shot, plus the effects at the start of this one):
    // fortress integrity, commander health, and how blocks were lost (b broken, s sunk, v vanished).
    void NoteChanges(BattleManager bm, string tag) {
        System.Text.StringBuilder sb = new System.Text.StringBuilder(tag + " after " + (lastLabel ?? "start") + ":");
        foreach (Fortress f in bm.fortresses) {
            float integrity = f.Integrity, hp = f.CommanderAlive ? f.commander.hp : 0f;
            if (!lastIntegrity.TryGetValue(f, out float i0)) i0 = integrity;
            if (!lastHP.TryGetValue(f, out float h0)) h0 = hp;
            losses.TryGetValue(f, out int[] n);
            n ??= new int[3];
            sb.Append("  " + f.HeroClass + " " + Mathf.RoundToInt(i0 * 100f) + ">" + Mathf.RoundToInt(integrity * 100f) + "% hp " +
                      Mathf.RoundToInt(h0) + ">" + Mathf.RoundToInt(hp) + " b" + n[0] + " s" + n[1] + " v" + n[2]);
            lastIntegrity[f] = integrity;
            lastHP[f] = hp;
            losses[f] = new int[3];
        }
        notes.Add(sb.ToString());
    }

    // Diagnostics: the first moments a block moves very fast or ends up below its fortress's ground, with what
    // it overlaps, then its path for a few physics steps.
    readonly HashSet<Block> traced = new HashSet<Block>();
    readonly List<(Block b, int steps)> following = new List<(Block, int)>();
    int traceCount;

    void FixedUpdate() {
        if (hooked == null) return;
        for (int i = following.Count - 1; i >= 0; i--) {
            var (b, steps) = following[i];
            if (b == null || steps <= 0) { following.RemoveAt(i); continue; }
            notes.Add("    step: pos " + b.transform.position.ToString("F2") + " vel " + b.rb.linearVelocity.ToString("F1") + " sleeping " + b.rb.IsSleeping());
            following[i] = (b, steps - 1);
        }
        if (traceCount >= 12) return;
        foreach (Fortress f in hooked.fortresses) {
            float ground = f.transform.position.y;
            foreach (Block b in f.blocks) {
                if (b == null || b.rb == null || traced.Contains(b)) continue;
                bool fast = b.rb.linearVelocity.sqrMagnitude > 25f * 25f, below = b.transform.position.y < ground - 1.5f;
                if (!fast && !below) continue;
                traced.Add(b);
                traceCount++;
                Trace(b, fast ? "FAST" : "BELOW GROUND " + ground.ToString("F1"));
                following.Add((b, 6));
                if (traceCount >= 12) return;
            }
        }
    }

    void Trace(Block b, string why) {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.Append("TRACE turn " + hooked.Turn + " " + hooked.State + " " + why + ": " + b.name + " of " + b.fortress.HeroClass + " size " + b.size.ToString("F2") +
                  " pos " + b.transform.position.ToString("F2") + " rot " + b.transform.eulerAngles.ToString("F0") + " vel " + b.rb.linearVelocity.ToString("F1") +
                  " ang " + b.rb.angularVelocity.ToString("F1") + " kin " + b.rb.isKinematic + " box " + b.box.enabled + " detect " + b.rb.detectCollisions +
                  " hp " + b.hp.ToString("F0") + "/" + b.maxHP.ToString("F0"));
        Collider[] near = Physics.OverlapBox(b.transform.position, b.size * 0.5f + Vector3.one * 0.05f, b.transform.rotation, ~0, QueryTriggerInteraction.Collide);
        foreach (Collider c in near) {
            if (c == b.box) continue;
            Rigidbody r = c.attachedRigidbody;
            sb.Append(" | " + c.name + " L" + c.gameObject.layer + (r == null ? " static" : r.isKinematic ? " kinematic" : " dynamic v" + r.linearVelocity.magnitude.ToString("F0")) +
                      (c.isTrigger ? " trigger" : "") + (c.enabled ? "" : " disabled"));
        }
        foreach (Projectile p in Projectile.Active) if (p != null) sb.Append(" || projectile " + p.name + " at " + p.transform.position.ToString("F1"));
        notes.Add(sb.ToString());
    }

    void WatchBlocks() {
        if (hooked == null) return;
        foreach (Fortress f in hooked.fortresses)
            foreach (Block b in f.blocks)
                if (b != null && watched.Add(b)) b.Broken += OnBlockGone;
    }

    void OnBlockGone(Block b) {
        if (b == null || b.fortress == null) return;
        if (!losses.TryGetValue(b.fortress, out int[] n)) losses[b.fortress] = n = new int[3];
        n[b.IsBroken ? 0 : b.transform.position.y < World.KillY ? 1 : 2]++;
    }

    IEnumerator LoadBattle(Action start) {
        if (hooked != null) hooked.TurnStarted -= OnTurnStarted;
        hooked = null;
        turnsTaken.Clear();
        BattleManager previous = BattleManager.I;
        start();
        // Wait for the NEW battle: the old scene stays active while the fader fades out.
        yield return WaitFor(() => SceneManager.GetActiveScene().name == GameSession.BattleScene && BattleManager.I != null &&
                                   BattleManager.I != previous && BattleManager.I.State != BattleState.Building, 30f);
        hooked = BattleManager.I;
        lastCaptured = 0;
        lastLabel = null;
        lastIntegrity.Clear();
        lastHP.Clear();
        losses.Clear();
        watched.Clear();
        traced.Clear();
        following.Clear();
        traceCount = 0;
        if (hooked != null) {
            hooked.TurnStarted += OnTurnStarted;
            WatchBlocks();
        } else notes.Add("battle did not load");
    }

    void OnTurnStarted(Fortress f) {
        turnsTaken.TryGetValue(f, out int n);
        turnsTaken[f] = n + 1;
        GameSession.ForcedSlot = forceSlots ? n % 4 : benchSlot;
        WatchBlocks();   // blocks rebuilt by a time rewind are new
    }

    static bool Alive(BattleManager bm) { return bm != null; }

    static IEnumerator WaitFor(Func<bool> cond, float timeoutRealtime) {
        float t = 0f;
        while (!cond() && t < timeoutRealtime) { t += Time.unscaledDeltaTime; yield return null; }
    }

    IEnumerator Shot(string name) {
        string path = Path.Combine(dir, name + ".png");
        if (File.Exists(path)) File.Delete(path);
        ScreenCapture.CaptureScreenshot(path);
        float t = 0f;
        while (!File.Exists(path) && t < 5f) { t += Time.unscaledDeltaTime; yield return null; }
        yield return new WaitForSecondsRealtime(0.1f);
    }

    IEnumerator Watchdog(float deadline) {
        while (Time.realtimeSinceStartup < deadline) yield return new WaitForSecondsRealtime(1f);
        Finish("TIMEOUT");
    }

    void Finish(string status) {
        List<string> lines = new List<string> {
            "status: " + status,
            "errors+exceptions: " + errors + ", warnings: " + warnings,
            "battle fps: avg " + (fpsSamples > 0 ? (fpsSum / fpsSamples).ToString("0") : "-") + ", worst 0.5 s window " + worstFps.ToString("0"),
            "", "notes:",
        };
        lines.AddRange(notes);
        lines.Add("");
        lines.Add("errors:");
        lines.AddRange(errorLines);
        File.WriteAllLines(Path.Combine(dir, "report.txt"), lines);
        Debug.Log("[AUTOTEST] " + status + " errors=" + errors);
        Application.Quit();
    }
}
