using UnityEngine;

// Castle walls and slabs start asleep, so the castle stands still until something hits it.
public class RigidbodySleep : MonoBehaviour {
    void Start() {
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) rb.Sleep();
    }
}
