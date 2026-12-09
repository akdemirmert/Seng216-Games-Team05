using UnityEngine;

// Art & feedback pass (not in the textbook): slow ambient motion for the
// backdrop. Clouds drift and wrap around; the tree canopy sways a little.
// Uses unscaled time so the scene stays alive on the start and game-over screens.
public class Ambient : MonoBehaviour {
    public enum Mode { Drift, Sway }

    [Header("Inscribed")]
    public Mode mode = Mode.Drift;
    public float speed = 0.6f;            // Drift: units per second. Sway: cycles per second
    public float amount = 2f;             // Sway: degrees
    public float wrapX = 42f;             // Drift: wraps from +wrapX to -wrapX

    float phase;
    Quaternion baseRotation;

    void Start() {
        phase = transform.position.x * 0.37f;
        baseRotation = transform.localRotation;
    }

    void Update() {
        float t = Time.unscaledTime;
        if (mode == Mode.Drift) {
            Vector3 p = transform.position;
            p.x += speed * Time.unscaledDeltaTime;
            if (p.x > wrapX) p.x = -wrapX;
            transform.position = p;
        } else {
            float a = amount * Mathf.Sin(2f * Mathf.PI * speed * t + phase);
            transform.localRotation = baseRotation * Quaternion.Euler(0f, 0f, a);
        }
    }
}
