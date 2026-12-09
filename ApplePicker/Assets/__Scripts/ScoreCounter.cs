using UnityEngine;
using TMPro;

public class ScoreCounter : MonoBehaviour {
    [Header("Dynamic")]
    public int score = 0;

    // The TextMeshPro text on this same GameObject
    private TMP_Text uiText;

    void Start() {
        uiText = GetComponent<TMP_Text>();
    }

    void Update() {
        // "#,0" adds thousands separators, e.g. 1,000
        uiText.text = score.ToString("#,0");
    }
}
