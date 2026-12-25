using System.Collections.Generic;
using UnityEngine;

// Everything that can change the score
public enum eScoreEvent {
    draw,
    mine,
    gameWin,
    gameLoss
}

// Counts the score and sends the FloatingScores on their way
public class ScoreManager : MonoBehaviour {
    static private ScoreManager S;

    // Static, so these outlive the scene reload between two rounds
    static public int SCORE_FROM_PREV_ROUND = 0;
    static public int SCORE_THIS_ROUND = 0;
    static public int HIGH_SCORE = 0;

    [Header("Inscribed")]
    public GameObject floatingScorePrefab;
    public float      floatDuration = 0.75f;
    public Vector2    fsPosMid  = new Vector2(0.5f, 0.90f);
    public Vector2    fsPosRun  = new Vector2(0.5f, 0.75f);
    public Vector2    fsPosMid2 = new Vector2(0.4f, 1.0f);
    public Vector2    fsPosEnd  = new Vector2(0.5f, 0.95f);
    [Tooltip("If true, then score events are logged to the Console.")]
    public bool       logScoreEvents = true;

    [Header("Dynamic")]
    public int        chain = 0;       // cards in the current run
    public int        scoreRun = 0;    // points of the current run
    public int        score = 0;       // points of all finished runs

    [Header("Check this box to reset the ProspectorHighScore to 100")]
    public bool       checkToResetHighScore = false;

    private Transform     canvasTrans;
    private FloatingScore fsFirstInRun;   // collects the points of the current run

    void Awake() {
        if (S != null) Debug.LogError("ScoreManager.S is already set!");
        S = this;

        if (PlayerPrefs.HasKey("ProspectorHighScore")) {
            HIGH_SCORE = PlayerPrefs.GetInt("ProspectorHighScore");
        }
        score += SCORE_FROM_PREV_ROUND;   // 0 unless the last round was won
        SCORE_THIS_ROUND = 0;
    }

    void Start() {
        ScoreBoard.SCORE = SCORE;
        canvasTrans = GameObject.Find("Canvas").transform;
    }

    // Lets any class report an eScoreEvent
    static public void TALLY(eScoreEvent evt) {
        S.Tally(evt);
    }

    void Tally(eScoreEvent evt) {
        switch (evt) {
            case eScoreEvent.mine:
                chain++;
                scoreRun += chain;        // 1, 2, 3... points
                break;

            // A draw, a win and a loss all end the run
            case eScoreEvent.draw:
            case eScoreEvent.gameWin:
            case eScoreEvent.gameLoss:
                chain = 0;
                score += scoreRun;
                scoreRun = 0;
                break;
        }

        string scoreStr = score.ToString("#,##0");
        switch (evt) {
            case eScoreEvent.gameWin:
                SCORE_THIS_ROUND = score - SCORE_FROM_PREV_ROUND;
                Log($"You won this round! Round score: {SCORE_THIS_ROUND}");

                SCORE_FROM_PREV_ROUND = score;   // carried over to the next round

                if (HIGH_SCORE <= score) {
                    Log($"Game Win. Your new high score was: {scoreStr}");
                    HIGH_SCORE = score;
                    PlayerPrefs.SetInt("ProspectorHighScore", score);
                }
                break;

            case eScoreEvent.gameLoss:
                if (HIGH_SCORE <= score) {
                    Log($"Game Over. Your new high score was: {scoreStr}");
                    HIGH_SCORE = score;
                    PlayerPrefs.SetInt("ProspectorHighScore", score);
                } else {
                    Log($"Game Over. Your final score was: {scoreStr}");
                }
                SCORE_FROM_PREV_ROUND = 0;       // the next round starts a new game
                break;

            default:
                Log($"score:{scoreStr} scoreRun:{scoreRun} chain:{chain}");
                break;
        }

        FloatingScoreHandler(evt);

        if (evt == eScoreEvent.gameWin || evt == eScoreEvent.gameLoss) {
            FloatingScore.REROUTE_TO_SCOREBOARD();
        }
    }

    void Log(string str) {
        if (logScoreEvents) Debug.Log(str);
    }

    // Also called in the Editor while the game is not running, which makes the checkbox work like a button
    void OnDrawGizmos() {
        if (checkToResetHighScore) {
            checkToResetHighScore = false;
            PlayerPrefs.SetInt("ProspectorHighScore", 100);
            Debug.LogWarning("PlayerPrefs.ProspectorHighScore reset to 100!");
        }
    }

    static public int CHAIN     { get { return S.chain; } }
    static public int SCORE     { get { return S.score; } }
    static public int SCORE_RUN { get { return S.scoreRun; } }

    // Shows an eScoreEvent as moving numbers
    void FloatingScoreHandler(eScoreEvent evt) {
        List<Vector2> fsPts;
        switch (evt) {
            case eScoreEvent.mine:
                GameObject go = Instantiate<GameObject>(floatingScorePrefab);
                go.transform.SetParent(canvasTrans);
                go.transform.localScale = Vector3.one;      // the CanvasScaler changes it while parenting
                go.transform.localPosition = Vector3.zero;
                FloatingScore fs = go.GetComponent<FloatingScore>();
                fs.score = chain;

                // From the mouse to the middle of the screen, in anchor coordinates
                Vector2 mousePos = Input.mousePosition;
                mousePos.x /= Screen.width;
                mousePos.y /= Screen.height;
                fsPts = new List<Vector2>();
                fsPts.Add(mousePos);
                fsPts.Add(fsPosMid);
                fsPts.Add(fsPosRun);

                fs.fontSizes = new float[] { 10, 56, 10 };

                if (fsFirstInRun == null) {
                    fsFirstInRun = fs;                      // stays there for the rest of the run
                    fs.fontSizes[2] = 48;
                } else {
                    fs.FSCallbackEvent += fsFirstInRun.FSCallback;
                }

                fs.Init(fsPts, floatDuration);
                break;

            case eScoreEvent.draw:
            case eScoreEvent.gameWin:
            case eScoreEvent.gameLoss:
                // The collected points of the run go up to the ScoreBoard
                if (fsFirstInRun != null) {
                    fsPts = new List<Vector2>();
                    fsPts.Add(fsPosRun);
                    fsPts.Add(fsPosMid2);
                    fsPts.Add(fsPosEnd);
                    fsFirstInRun.fontSizes = new float[] { 48, 56, 10 };

                    fsFirstInRun.FSCallbackEvent += ScoreBoard.FS_CALLBACK;
                    fsFirstInRun.Init(fsPts, floatDuration, 0);

                    fsFirstInRun = null;
                }
                break;
        }
    }
}
