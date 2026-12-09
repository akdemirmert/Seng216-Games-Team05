using UnityEngine;

public class Apple : MonoBehaviour {
    // static: one shared value for every Apple (not shown in the Inspector)
    public static float bottomY = -20f;

    void Update() {
        if (transform.position.y < bottomY) {
            Destroy(this.gameObject);

            // The ApplePicker script is on the Main Camera
            ApplePicker apScript = Camera.main.GetComponent<ApplePicker>();
            // Tell it that this Apple was missed
            apScript.AppleMissed();
        }
    }
}
