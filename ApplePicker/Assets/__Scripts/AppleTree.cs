using UnityEngine;

public class AppleTree : MonoBehaviour {
    [Header("Inscribed")]
    // Prefab for instantiating apples
    public GameObject applePrefab;

    // Speed at which the AppleTree moves (units per second)
    public float speed = 1f;

    // Distance from x = 0 where the AppleTree turns around
    public float leftAndRightEdge = 10f;

    // Chance that the AppleTree changes direction on each FixedUpdate
    public float changeDirChance = 0.1f;

    // Seconds between Apple drops
    public float appleDropDelay = 1f;

    void Start() {
        // Drop the first Apple after 2 seconds
        Invoke("DropApple", 2f);
    }

    void DropApple() {
        GameObject apple = Instantiate<GameObject>(applePrefab);
        apple.transform.position = transform.position;
        // Schedule the next drop (appleDropDelay is read again every time)
        Invoke("DropApple", appleDropDelay);
    }

    void Update() {
        // Basic movement
        Vector3 pos = transform.position;
        pos.x += speed * Time.deltaTime;
        transform.position = pos;

        // Changing direction at the edges
        if (pos.x < -leftAndRightEdge) {
            speed = Mathf.Abs(speed);    // Move right
        } else if (pos.x > leftAndRightEdge) {
            speed = -Mathf.Abs(speed);   // Move left
        }
    }

    // The random direction change is in FixedUpdate, not Update.
    // Update runs once per rendered frame, so a fast computer would roll the
    // dice more often than a slow one. FixedUpdate runs at a fixed rate
    // (50 times per second by default), so the tree turns equally often on
    // every computer: the behaviour is frame-rate independent.
    void FixedUpdate() {
        if (Random.value < changeDirChance) {
            speed *= -1;   // Change direction
        }
    }
}
