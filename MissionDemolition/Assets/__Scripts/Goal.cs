using UnityEngine;

// The green goal inside each castle. When a projectile touches it the level is won (MissionDemolition checks
// goalMet) and the goal turns solid green.
public class Goal : MonoBehaviour {
    static public bool goalMet = false;   // checked by MissionDemolition

    void OnTriggerEnter(Collider other) {
        if (other.gameObject.CompareTag("Projectile")) {
            Goal.goalMet = true;
            // Make the goal opaque
            Material mat = GetComponent<Renderer>().material;
            Color c = mat.color;
            c.a = 1;
            mat.color = c;
        }
    }
}
