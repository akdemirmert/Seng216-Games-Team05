using UnityEngine;
using UnityEngine.UI;

public enum GameMode {
    idle,
    playing,
    levelEnd
}

// The game manager (game state). It builds the castle of the current level, counts the shots, shows the level and
// the shot count, goes on to the next level 2 s after the goal is hit (back to the first after the last), and switches
// the camera view (slingshot / castle / both) with the button in the top right corner.
public class MissionDemolition : MonoBehaviour {
    static private MissionDemolition S;   // a private singleton

    [Header("Set in Inspector")]
    public Text uitLevel;     // the Level text
    public Text uitShots;     // the Shots Taken text
    public Text uitButton;    // the text on the view button
    public Vector3 castlePos; // where castles are placed
    public GameObject[] castles;   // one castle per level

    [Header("Set Dynamically")]
    public int level;         // the current level
    public int levelMax;      // the number of levels
    public int shotsTaken;
    public GameObject castle; // the current castle
    public GameMode mode = GameMode.idle;
    public string showing = "Show Slingshot";   // the FollowCam mode

    void Start() {
        S = this;
        level = 0;
        levelMax = castles.Length;
        StartLevel();
    }

    void StartLevel() {
        // Get rid of the old castle and all the projectiles
        if (castle != null) Destroy(castle);
        GameObject[] gos = GameObject.FindGameObjectsWithTag("Projectile");
        foreach (GameObject pTemp in gos) Destroy(pTemp);

        // Build the new castle
        castle = Instantiate(castles[level], castlePos, Quaternion.identity);
        shotsTaken = 0;

        // Reset the camera, the line and the goal
        SwitchView("Show Both");
        ProjectileLine.S.Clear();
        Goal.goalMet = false;

        UpdateGUI();
        mode = GameMode.playing;
    }

    void UpdateGUI() {
        uitLevel.text = "Level: " + (level + 1) + " of " + levelMax;
        uitShots.text = "Shots Taken: " + shotsTaken;
    }

    void Update() {
        UpdateGUI();
        // Check for the level end
        if (mode == GameMode.playing && Goal.goalMet) {
            mode = GameMode.levelEnd;
            SwitchView("Show Both");
            Invoke("NextLevel", 2f);
        }
    }

    void NextLevel() {
        level++;
        if (level == levelMax) level = 0;
        StartLevel();
    }

    // Called by the view button (with no argument) and by the code
    public void SwitchView(string eView = "") {
        if (eView == "") eView = uitButton.text;
        showing = eView;
        switch (showing) {
            case "Show Slingshot":
                FollowCam.POI = null;
                uitButton.text = "Show Castle";
                break;
            case "Show Castle":
                FollowCam.POI = S.castle;
                uitButton.text = "Show Both";
                break;
            case "Show Both":
                FollowCam.POI = GameObject.Find("ViewBoth");
                uitButton.text = "Show Slingshot";
                break;
        }
    }

    // A static method that lets code anywhere increment shotsTaken
    public static void ShotFired() {
        S.shotsTaken++;
    }
}
