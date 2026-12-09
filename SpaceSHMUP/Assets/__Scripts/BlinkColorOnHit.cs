using UnityEngine;

// Flashes every material of this GameObject and its children red for a moment when a Hero projectile hits it
// (only while its BoundsCheck says it is on screen, like the damage in Enemy).
[DisallowMultipleComponent]
public class BlinkColorOnHit : MonoBehaviour {
    private static float blinkDuration = 0.1f;   // shared by every enemy
    private static Color blinkColor    = Color.red;

    [Header("Dynamic")]
    public bool  showingColor = false;
    public float blinkCompleteTime;
    public bool  ignoreOnCollisionEnter = false;   // EnemyShield sets this and calls SetColors() itself

    private Material[]  materials;
    private Color[]     originalColors;
    private BoundsCheck bndCheck;

    void Awake() {
        bndCheck = GetComponentInParent<BoundsCheck>();   // may be null on parts of Enemy_4; that is fine
        materials = Utils.GetAllMaterials(gameObject);     // cached once, GetComponentsInChildren is slow
        originalColors = new Color[materials.Length];
        for (int i = 0; i < materials.Length; i++) {
            originalColors[i] = materials[i].color;
        }
    }

    void Update() {
        if (showingColor && Time.time > blinkCompleteTime) RevertColors();
    }

    void OnCollisionEnter(Collision coll) {
        if (ignoreOnCollisionEnter) return;

        ProjectileHero p = coll.gameObject.GetComponent<ProjectileHero>();
        if (p != null) {
            if (bndCheck != null && !bndCheck.isOnScreen) return;
            SetColors();
        }
    }

    /// <summary>Turns every material blinkColor and starts the timer to turn them back.</summary>
    public void SetColors() {
        foreach (Material m in materials) {
            m.color = blinkColor;
        }
        showingColor = true;
        blinkCompleteTime = Time.time + blinkDuration;
    }

    /// <summary>Gives every material its original colour back.</summary>
    void RevertColors() {
        for (int i = 0; i < materials.Length; i++) {
            materials[i].color = originalColors[i];
        }
        showingColor = false;
    }
}
