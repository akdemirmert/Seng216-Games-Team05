using UnityEngine;

// Art & feedback pass (not in the textbook): sits next to the book's Basket
// script on the Basket prefab. Unity sends OnCollisionEnter to every script on
// the object, so this one can react to a catch without changing Basket.cs.
public class BasketFX : MonoBehaviour {
    [Header("Inscribed")]
    public Transform visual;              // the basket's model, squashed on a catch
    public float squashTime = 0.18f;

    Vector3 baseScale;
    float squashLeft;

    void Start() {
        baseScale = visual.localScale;
    }

    void OnCollisionEnter(Collision coll) {
        if (!coll.gameObject.CompareTag("Apple")) return;
        squashLeft = squashTime;
        if (GameFeedback.S != null) GameFeedback.S.Catch(coll.transform.position);
    }

    void Update() {
        if (squashLeft <= 0f) return;
        squashLeft -= Time.unscaledDeltaTime;
        float u = 1f - Mathf.Clamp01(squashLeft / squashTime);
        float k = Mathf.Sin(u * Mathf.PI) * 0.16f;
        visual.localScale = new Vector3(baseScale.x * (1f + k), baseScale.y * (1f - k), baseScale.z);
        if (squashLeft <= 0f) visual.localScale = baseScale;
    }
}
