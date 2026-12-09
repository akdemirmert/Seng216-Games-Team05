using UnityEngine;
using UnityEngine.UI;

// Small HUD on top of the chapter's game (polish, not part of the book): score and high score at the top, the
// shield as four pips and the current weapon at the bottom, and a "GAME OVER" line while the scene restarts.
// It only reads the game's state; the one hook into the game is Main.SHIP_DESTROYED() calling ADD_SCORE().
public class HUD : MonoBehaviour {
    const string HighScoreKey = "SpaceSHMUP_HighScore";
    static int score;

    public Text    scoreText, highText, weaponText, gameOverText;
    public Image[] shieldPips;
    public Color   pipOn  = new Color(0.25f, 1f, 0.45f, 0.95f);
    public Color   pipOff = new Color(1f, 1f, 1f, 0.15f);

    int highScore, shownScore = -1;

    static public void ADD_SCORE(int points) {
        score += points;
    }

    void Awake() {
        score = 0;   // every (re)loaded scene is a new game
        highScore = PlayerPrefs.GetInt(HighScoreKey, 0);
        gameOverText.enabled = false;
    }

    void Update() {
        if (score != shownScore) {
            shownScore = score;
            scoreText.text = "SCORE  " + score.ToString("D6");
            if (score > highScore) {
                highScore = score;
                PlayerPrefs.SetInt(HighScoreKey, highScore);
            }
            highText.text = "HIGH  " + highScore.ToString("D6");
        }

        Hero hero = Hero.S;
        if (hero == null) {   // destroyed: Main restarts the scene in a moment
            if (!gameOverText.enabled) {
                gameOverText.enabled = true;
                PlayerPrefs.Save();
            }
            for (int i = 0; i < shieldPips.Length; i++) shieldPips[i].color = pipOff;
            return;
        }

        int level = Mathf.FloorToInt(hero.shieldLevel);
        for (int i = 0; i < shieldPips.Length; i++) {
            shieldPips[i].color = i < level ? pipOn : pipOff;
        }

        int guns = 0;
        foreach (Weapon w in hero.weapons) if (w.type != eWeaponType.none) guns++;
        weaponText.text = hero.weapons[0].type.ToString().ToUpperInvariant() + "  x" + guns;
    }
}
