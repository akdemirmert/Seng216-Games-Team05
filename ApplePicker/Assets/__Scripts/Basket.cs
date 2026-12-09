using UnityEngine;

public class Basket : MonoBehaviour {
    public ScoreCounter scoreCounter;

    void Start() {
        // Find the GameObject named "ScoreCounter" in the Hierarchy
        GameObject scoreGO = GameObject.Find("ScoreCounter");
        // Keep a reference to its ScoreCounter script
        scoreCounter = scoreGO.GetComponent<ScoreCounter>();
    }

    void Update() {
        // Mouse position on the screen, in pixels (z = 0).
        // Unity 6 projects use the Input System package by default, and there
        // the book's Input.mousePosition throws an error. The #if picks the
        // line that matches the project's Active Input Handling setting.
#if ENABLE_INPUT_SYSTEM
        Vector3 mousePos2D = UnityEngine.InputSystem.Mouse.current.position.ReadValue();
#else
        Vector3 mousePos2D = Input.mousePosition;
#endif

        // How far in front of the camera the point should be
        // (the camera is at z = -10, so this is 10)
        mousePos2D.z = -Camera.main.transform.position.z;

        // Convert the point from 2D screen space into 3D world space
        Vector3 mousePos3D = Camera.main.ScreenToWorldPoint(mousePos2D);

        // Move only the x position of this Basket to the mouse
        Vector3 pos = this.transform.position;
        pos.x = mousePos3D.x;
        this.transform.position = pos;
    }

    void OnCollisionEnter(Collision coll) {
        // Find out what hit this Basket
        GameObject collidedWith = coll.gameObject;
        if (collidedWith.CompareTag("Apple")) {
            Destroy(collidedWith);
            // Catching an Apple is worth 100 points
            scoreCounter.score += 100;
            HighScore.TRY_SET_HIGH_SCORE(scoreCounter.score);
        }
    }
}
