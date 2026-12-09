using UnityEngine;

// The rotating ring around the Hero. The Shields texture holds five rings side by side; the material shows one fifth
// of it (tiling 0.2) and the offset picks the ring that matches Hero.S.shieldLevel.
public class Shield : MonoBehaviour {
    [Header("Inscribed")]
    public float rotationsPerSecond = 0.1f;

    [Header("Dynamic")]
    public int levelShown = 0;

    Material mat;

    void Start() {
        mat = GetComponent<Renderer>().material;
    }

    void Update() {
        int currLevel = Mathf.FloorToInt(Hero.S.shieldLevel);
        if (levelShown != currLevel) {
            levelShown = currLevel;
            mat.mainTextureOffset = new Vector2(0.2f * levelShown, 0);
        }
        float rZ = -(rotationsPerSecond * Time.time * 360) % 360f;
        transform.rotation = Quaternion.Euler(0, 0, rZ);
    }
}
