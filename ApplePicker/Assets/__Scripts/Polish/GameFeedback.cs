using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Art & feedback pass (not in the textbook): makes catches and misses
// discernible (course: "meaningful play") with particles, a "+100" popup,
// sounds, a screen shake and a red flash. It watches the book's scripts
// instead of changing them: a miss is detected when ApplePicker's basketList
// gets shorter, and BasketFX reports catches.
public class GameFeedback : MonoBehaviour {
    public static GameFeedback S;

    [Header("Inscribed")]
    public ParticleSystem catchBurst;
    public TextMeshPro popupTemplate;     // inactive world-space text, copied into a pool
    public Image missFlash;               // full-screen red image, alpha 0 at rest
    public TMP_Text toastText;            // "New best!" line
    public float shakeDuration = 0.28f;
    public float shakeMagnitude = 0.45f;

    ApplePicker applePicker;
    ScoreCounter scoreCounter;
    AudioSource sfx;
    AudioClip pop, thud, chime, blip;
    Vector3 cameraHome;
    float shakeLeft, flashAlpha, toastLeft;
    int lastBasketCount = -1;
    int bestAtStart;
    bool bestAnnounced;

    class Popup { public TextMeshPro text; public float age; public Vector3 start; }
    readonly List<Popup> popups = new List<Popup>();
    int nextPopup;

    void Awake() {
        S = this;
    }

    void Start() {
        applePicker = Camera.main.GetComponent<ApplePicker>();
        scoreCounter = FindAnyObjectByType<ScoreCounter>();
        cameraHome = Camera.main.transform.position;
        bestAtStart = HighScore.SCORE;

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        pop = ProceduralAudio.Pop();
        thud = ProceduralAudio.Thud();
        chime = ProceduralAudio.Chime();
        blip = ProceduralAudio.Blip();

        for (int i = 0; i < 6; i++) {
            TextMeshPro t = Instantiate(popupTemplate, popupTemplate.transform.parent);
            t.gameObject.SetActive(false);
            popups.Add(new Popup { text = t });
        }
        SetFlash(0f);
        if (toastText != null) toastText.alpha = 0f;
    }

    public void RunStarted() {
        sfx.PlayOneShot(blip, 0.6f);
    }

    // Called by BasketFX when a basket touches an apple
    public void Catch(Vector3 at) {
        catchBurst.transform.position = at;
        catchBurst.Emit(26);
        sfx.pitch = Random.Range(0.94f, 1.08f);
        sfx.PlayOneShot(pop, 0.8f);

        Popup p = popups[nextPopup];
        nextPopup = (nextPopup + 1) % popups.Count;
        p.age = 0f;
        p.start = at + new Vector3(Random.Range(-0.8f, 0.8f), 1.2f, -1f);
        p.text.transform.position = p.start;
        p.text.alpha = 1f;
        p.text.gameObject.SetActive(true);
    }

    void Miss() {
        sfx.pitch = 1f;
        sfx.PlayOneShot(thud, 1f);
        shakeLeft = shakeDuration;
        flashAlpha = 0.38f;
    }

    void Update() {
        // A miss removes a basket from the book's basketList
        if (applePicker.basketList != null) {
            int n = applePicker.basketList.Count;
            if (lastBasketCount >= 0 && n < lastBasketCount) Miss();
            lastBasketCount = n;
        }

        // New best score this run
        if (!bestAnnounced && scoreCounter.score > bestAtStart && toastText != null) {
            bestAnnounced = true;
            toastLeft = 1.6f;
            sfx.pitch = 1f;
            sfx.PlayOneShot(chime, 0.7f);
        }

        float dt = Time.unscaledDeltaTime;

        // Screen shake (x and y only, so Basket's ScreenToWorldPoint depth is unchanged)
        Transform cam = Camera.main.transform;
        if (shakeLeft > 0f) {
            shakeLeft -= dt;
            float k = shakeMagnitude * Mathf.Clamp01(shakeLeft / shakeDuration);
            cam.position = cameraHome + new Vector3(Random.Range(-k, k), Random.Range(-k, k), 0f);
        } else {
            cam.position = cameraHome;
        }

        if (flashAlpha > 0f) {
            flashAlpha = Mathf.Max(0f, flashAlpha - dt * 1.1f);
            SetFlash(flashAlpha);
        }

        if (toastText != null) {
            toastLeft = Mathf.Max(0f, toastLeft - dt);
            toastText.alpha = Mathf.Clamp01(toastLeft * 2f);
        }

        for (int i = 0; i < popups.Count; i++) {
            Popup p = popups[i];
            if (!p.text.gameObject.activeSelf) continue;
            p.age += dt;
            float u = p.age / 0.8f;
            p.text.transform.position = p.start + Vector3.up * (2.2f * (1f - (1f - u) * (1f - u)));
            p.text.alpha = 1f - u * u;
            if (u >= 1f) p.text.gameObject.SetActive(false);
        }
    }

    void SetFlash(float a) {
        Color c = missFlash.color;
        c.a = a;
        missFlash.color = c;
    }
}
