using UnityEngine;
using TMPro;

// Art & feedback pass (not in the textbook): a start screen and a game-over
// screen around the book's game loop. The book's ApplePicker reloads the scene
// when the last basket is lost; this script notices that reload and shows the
// final score instead of dropping the player straight into a new run.
public class GameFlow : MonoBehaviour {
    [Header("Inscribed")]
    public GameObject startPanel;
    public GameObject gameOverPanel;
    public TMP_Text finalScoreText;
    public TMP_Text bestText;
    public TMP_Text promptText;           // "Click to play" line that pulses
    public float gameOverInputDelay = 0.8f;

    // static: survives the scene reload that ends a run
    static bool hasPlayed = false;
    static int lastScore = 0;

    ScoreCounter scoreCounter;
    bool waiting = true;
    float shownAt;

    void Awake() {
        Time.timeScale = 0f;              // freeze drops and physics until the player clicks
    }

    void Start() {
        scoreCounter = FindAnyObjectByType<ScoreCounter>();
        bool gameOver = hasPlayed;
        startPanel.SetActive(!gameOver);
        gameOverPanel.SetActive(gameOver);
        if (gameOver) {
            finalScoreText.text = lastScore.ToString("#,0");
            bestText.text = "Best  " + HighScore.SCORE.ToString("#,0");
        }
        shownAt = Time.unscaledTime;
    }

    void Update() {
        if (EscapePressed()) {
            Debug.Log("[GameFlow] Esc pressed: quitting");
            Application.Quit();
        }

        if (waiting) {
            if (promptText != null) {
                float a = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 4f);
                promptText.alpha = a;
            }
            bool ready = !gameOverPanel.activeSelf || Time.unscaledTime - shownAt > gameOverInputDelay;
            if (ready && PointerPressed()) Begin();
            return;
        }
        lastScore = scoreCounter.score;
    }

    // Hide the panel and let the book's game loop run
    public void Begin() {
        waiting = false;
        startPanel.SetActive(false);
        gameOverPanel.SetActive(false);
        Time.timeScale = 1f;
        hasPlayed = true;
        if (GameFeedback.S != null) GameFeedback.S.RunStarted();
    }

    static bool PointerPressed() {
#if ENABLE_INPUT_SYSTEM
        var m = UnityEngine.InputSystem.Mouse.current;
        if (m != null && m.leftButton.wasPressedThisFrame) return true;
        var k = UnityEngine.InputSystem.Keyboard.current;
        if (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) return true;
        var t = UnityEngine.InputSystem.Touchscreen.current;
        return t != null && t.primaryTouch.press.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
#endif
    }

    static bool EscapePressed() {
#if ENABLE_INPUT_SYSTEM
        var k = UnityEngine.InputSystem.Keyboard.current;
        return k != null && k.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }
}
