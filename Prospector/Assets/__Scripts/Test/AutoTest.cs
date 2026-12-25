using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Automatic play-test, used only when the player is started with  -autotest <folder>  (never in normal play).
// Plays two rounds to a win and one to a loss, clicking cards through their colliders, and compares every step with the
// rules: which cards lie face up, which clicks count, the points of the runs, the ScoreBoard, the messages at the end of a
// round and the score carried over. Screenshots and report.txt go to the folder.
public class AutoTest : MonoBehaviour {
    string dir;
    int errors, checks, failed;
    readonly List<string> lines = new List<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() {
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) {
            if (args[i] == "-autotest") {
                Application.runInBackground = true;
                GameObject go = new GameObject("_AutoTest");
                DontDestroyOnLoad(go);
                go.AddComponent<AutoTest>().dir = args[i + 1];
            }
        }
    }

    void Awake() {
        Application.logMessageReceived += (msg, stack, type) => {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) {
                errors++;
                if (errors < 15) lines.Add(type + ": " + msg + " " + stack.Split('\n')[0]);
            }
        };
    }

    Prospector P { get { return FindAnyObjectByType<Prospector>(); } }

    void Check(bool ok, string what) {
        checks++;
        if (ok) return;
        failed++;
        lines.Add("FAILED: " + what);
    }

    IEnumerator Shot(string name) {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
        yield return null;
    }

    IEnumerator Start() {
        Directory.CreateDirectory(dir);
        bool had = PlayerPrefs.HasKey("ProspectorHighScore");
        int saved = PlayerPrefs.GetInt("ProspectorHighScore");
        PlayerPrefs.SetInt("ProspectorHighScore", 100);
        ScoreManager.HIGH_SCORE = 100;
        yield return new WaitForSeconds(0.5f);
        CheckDeck();
        yield return Shot("0_start");

        int total = 0, high = 100;
        bool[] plan = { true, true, false };
        for (int round = 0; round < plan.Length; round++) {
            // A deal that can't be won is dealt again
            List<CardProspector> moves = plan[round] ? Solve(P) : null;
            for (int tries = 0; plan[round] && moves == null && tries < 30; tries++) {
                CardSpritesSO.RESET();
                SceneManager.LoadScene("__Prospector_Scene_0");
                yield return new WaitForSeconds(0.3f);
                moves = Solve(P);
            }
            Check(ScoreBoard.SCORE == total && ScoreManager.SCORE == total, "round " + round + " starts with " + total + ", board " + ScoreBoard.SCORE);

            Prospector p = P;
            int run = 0, start = total, draws = 0, clicks = 0;
            while (p.mine.Count > 0) {
                CardProspector next;
                if (moves != null) {
                    next = moves[0];                               // null stands for a draw
                    moves.RemoveAt(0);
                } else {
                    next = p.drawPile.Count > 0 ? null : p.mine.FirstOrDefault(c => p.target.AdjacentTo(c));
                    if (next == null && p.drawPile.Count == 0) break;
                }

                if (next == null) {
                    CardProspector top = p.drawPile[0];
                    ClickAt(p.drawPile[p.drawPile.Count - 1]);     // any card of the pile draws the top one
                    Check(p.target == top, "draw takes the top card");
                    run = 0;
                    draws++;
                } else {
                    // a covered card and a card that doesn't fit must not react
                    CardProspector covered = p.mine.FirstOrDefault(c => !c.faceUp);
                    CardProspector wrong = p.mine.FirstOrDefault(c => c.faceUp && !Fits(c.rank, p.target.rank));
                    int count = p.mine.Count;
                    CardProspector before = p.target;
                    if (covered != null) covered.OnMouseUpAsButton();
                    if (wrong != null) ClickAt(wrong);
                    p.target.OnMouseUpAsButton();
                    Check(p.mine.Count == count && p.target == before, "wrong clicks are ignored");

                    ClickAt(next);
                    Check(p.target == next && next.state == eCardState.target, "card " + next.name + " becomes the target");
                    run++;
                    total += run;
                }
                clicks++;
                foreach (CardProspector c in p.mine) {
                    bool free = c.layoutSlot.hiddenBy.All(id => p.mine.All(m => m.layoutID != id));
                    Check(c.faceUp == free, "card " + c.name + " face up = " + free);
                }
                bool over = p.mine.Count == 0 || (p.drawPile.Count == 0 && !p.mine.Any(c => p.target.AdjacentTo(c)));
                Check(ScoreManager.CHAIN == (over ? 0 : run), "chain " + ScoreManager.CHAIN + " run " + run);
                if (round == 0 && clicks == 14) yield return Shot("1_playing");
                if (run == 4 && round == 0) { yield return new WaitForSeconds(0.35f); yield return Shot("2_run"); }
                yield return new WaitForSeconds(0.15f);
            }

            bool won = p.mine.Count == 0;
            Check(won == plan[round], "round " + round + " won = " + won);
            high = Mathf.Max(high, total);
            Check(ScoreManager.SCORE == total, "score " + ScoreManager.SCORE + " instead of " + total);
            Check(ScoreManager.HIGH_SCORE == high, "high score " + ScoreManager.HIGH_SCORE + " instead of " + high);
            foreach (CardProspector c in p.mine.Take(1)) c.OnMouseUpAsButton();   // clicks after the end change nothing
            if (p.drawPile.Count > 0) p.drawPile[0].OnMouseUpAsButton();
            yield return new WaitForSeconds(1.2f);
            Check(ScoreBoard.SCORE == total, "ScoreBoard shows " + ScoreBoard.SCORE + " instead of " + total);
            UITextManager ui = FindAnyObjectByType<UITextManager>();
            Check(ui.resultsUIFieldsVisible, "messages visible");
            lines.Add("round " + (round + 1) + ": " + (won ? "won" : "lost") + ", " + draws + " draws, " + (total - start) + " points, total " + total
                    + " | " + ui.gameOverText.text + " | " + ui.roundResultText.text.Replace("\n", " / ") + " | " + ui.highScoreText.text);
            yield return Shot("3_end_of_round_" + (round + 1));
            yield return new WaitForSeconds(1.2f);
            Check(P != null && P != p && P.mine.Count == 28 && P.drawPile.Count == 23, "a new round is dealt");
            Check(!FindAnyObjectByType<UITextManager>().resultsUIFieldsVisible, "messages hidden again");
            if (!won) total = 0;
        }
        Check(ScoreBoard.SCORE == 0, "after a loss the score starts at 0");
        yield return new WaitForSeconds(2.5f);
        Check(P.mine.Count == 28, "no second reload");
        yield return Shot("4_new_game");

        if (had) PlayerPrefs.SetInt("ProspectorHighScore", saved); else PlayerPrefs.DeleteKey("ProspectorHighScore");
        PlayerPrefs.Save();
        lines.Add("checks " + checks + ", failed " + failed + ", errors " + errors);
        File.WriteAllLines(Path.Combine(dir, "report.txt"), lines);
        yield return new WaitForSeconds(0.3f);
        Application.Quit(failed + errors == 0 ? 0 : 1);
    }

    // 52 different cards, each with its decorators, pips or face and the right colour
    void CheckDeck() {
        Card[] cards = FindObjectsByType<Card>(FindObjectsInactive.Include);
        Check(cards.Length == 52 && cards.Select(c => c.name).Distinct().Count() == 52, "52 different cards");
        foreach (Card c in cards) {
            Check(c.decoGOs.Count == 4, c.name + " has 4 decorators");
            Check(c.pipGOs.Count == (c.rank <= 10 ? c.rank : 0), c.name + " has " + c.pipGOs.Count + " pips");
            Check((c.colS == "Red") == (c.suit == 'D' || c.suit == 'H'), c.name + " is " + c.colS);
            Check(c.GetComponentsInChildren<SpriteRenderer>(true).All(s => s.sprite != null), c.name + " has all sprites");
        }
    }

    // Clicks where the player would see the card: the collider nearest to the camera at that place gets the click
    void ClickAt(CardProspector card) {
        Vector3 pos = card.transform.position + new Vector3(card.state == eCardState.drawpile ? 1.2f : 0f, 1f, 0f);
        Ray ray = Camera.main.ScreenPointToRay(Camera.main.WorldToScreenPoint(pos));
        Physics2D.SyncTransforms();
        RaycastHit2D hit = Physics2D.GetRayIntersection(ray);
        CardProspector got = hit.collider != null ? hit.collider.GetComponent<CardProspector>() : null;
        Check(got != null && (got == card || (got.state == eCardState.drawpile && card.state == eCardState.drawpile)),
              "click on " + card.name + " reaches " + (got != null ? got.name : "nothing"));
        if (got != null) got.OnMouseUpAsButton();
    }

    static bool Fits(int a, int b) { int d = Mathf.Abs(a - b); return d == 1 || d == 12; }

    // Depth-first search for a way to clear the mine; the result lists the cards to click, null for a draw
    static List<CardProspector> Solve(Prospector p) {
        CardProspector[] slot = p.mine.OrderBy(c => c.layoutID).ToArray();
        int[] pile = p.drawPile.Select(c => c.rank).ToArray();
        int[] cover = slot.Select(c => c.layoutSlot.hiddenBy.Aggregate(0, (m, id) => m | (1 << id))).ToArray();
        var seen = new HashSet<(int, int, int)>();
        var path = new List<CardProspector>();
        bool Go(int mask, int drawn, int rank) {
            if (mask == 0) return true;
            if (seen.Count > 400000 || !seen.Add((mask, drawn, rank))) return false;
            for (int i = 0; i < slot.Length; i++) {
                if ((mask & (1 << i)) == 0 || (mask & cover[i]) != 0 || !Fits(slot[i].rank, rank)) continue;
                path.Add(slot[i]);
                if (Go(mask & ~(1 << i), drawn, slot[i].rank)) return true;
                path.RemoveAt(path.Count - 1);
            }
            if (drawn < pile.Length) {
                path.Add(null);
                if (Go(mask, drawn + 1, pile[drawn])) return true;
                path.RemoveAt(path.Count - 1);
            }
            return false;
        }
        return Go((1 << slot.Length) - 1, 0, p.target.rank) ? path : null;
    }
}
