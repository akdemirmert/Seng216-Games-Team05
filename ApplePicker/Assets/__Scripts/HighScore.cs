using UnityEngine;
using TMPro;

public class HighScore : MonoBehaviour {
    // static: shared by the whole game and kept when the scene reloads
    static private TMP_Text _UI_TEXT;
    static private int _SCORE = 1000;

    void Awake() {
        _UI_TEXT = GetComponent<TMP_Text>();
        // If a high score was saved before, load it
        if (PlayerPrefs.HasKey("HighScore")) {
            SCORE = PlayerPrefs.GetInt("HighScore");
        }
        // Save the current high score under the key "HighScore"
        PlayerPrefs.SetInt("HighScore", SCORE);
    }

    static public int SCORE {
        get { return _SCORE; }
        private set {
            _SCORE = value;
            PlayerPrefs.SetInt("HighScore", value);
            if (_UI_TEXT != null) {
                _UI_TEXT.text = "High Score: " + value.ToString("#,0");
            }
        }
    }

    // Basket calls this after every catch
    static public void TRY_SET_HIGH_SCORE(int scoreToTry) {
        if (scoreToTry <= SCORE) return;   // Not a new high score
        SCORE = scoreToTry;
    }
}
