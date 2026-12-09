using UnityEngine;

// The camera follows its point of interest (POI): a flying projectile, the castle or the ViewBoth point. It eases
// towards it, never goes below or left of minXY, and zooms out as it rises so that the ground stays in view. When the
// projectile it follows comes to rest (or falls off the end of the ground) it lets go and eases back to the slingshot.
public class FollowCam : MonoBehaviour {
    static public GameObject POI;   // the static point of interest

    [Header("Set in Inspector")]
    public float easing = 0.05f;
    public Vector2 minXY = Vector2.zero;

    [Header("Set Dynamically")]
    public float camZ;   // the desired Z position of the camera

    void Awake() {
        camZ = transform.position.z;
    }

    void FixedUpdate() {
        Vector3 destination;
        if (POI == null) {
            // No point of interest: back to the slingshot
            destination = Vector3.zero;
        } else {
            destination = POI.transform.position;
            if (POI.CompareTag("Projectile")) {
                // A projectile at rest (or lost below the ground) is no longer interesting
                if (POI.GetComponent<Rigidbody>().IsSleeping() || destination.y < -50f) {
                    POI = null;
                    return;
                }
            }
        }
        // Limit the X and Y to minimum values
        destination.x = Mathf.Max(minXY.x, destination.x);
        destination.y = Mathf.Max(minXY.y, destination.y);
        // Ease from the current camera position towards the destination
        destination = Vector3.Lerp(transform.position, destination, easing);
        destination.z = camZ;
        transform.position = destination;
        // Set the orthographic size of the camera to keep the ground in view
        Camera.main.orthographicSize = destination.y + 10;
    }
}
