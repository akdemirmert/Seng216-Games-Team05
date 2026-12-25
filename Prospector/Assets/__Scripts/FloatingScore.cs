using System.Collections.Generic;
using TMPro;
using UnityEngine;

// A number that flies across the screen and hands its score to whoever listens when it arrives
[RequireComponent(typeof(BezierMover))]
[RequireComponent(typeof(TMP_Text))]
public class FloatingScore : MonoBehaviour {
    static List<FloatingScore> FS_ALL = new List<FloatingScore>();

    [Header("Inscribed")]
    public float[] fontSizes = { 10, 56, 48 };    // interpolated along the way like the points of a Bezier curve

    [Header("Dynamic")]
    [SerializeField]
    private int _score = 0;
    public int score {
        get { return _score; }
        set {
            _score = value;
            textField.text = _score.ToString("#,##0");
        }
    }

    public delegate void FloatingScoreDelegate(FloatingScore fs);
    public event FloatingScoreDelegate FSCallbackEvent;

    private TMP_Text    textField;
    private BezierMover mover;

    void Awake() {
        textField = GetComponent<TMP_Text>();
        mover = GetComponent<BezierMover>();
    }

    // Passes the movement on to the BezierMover
    public void Init(List<Vector2> ePts, float eTimeD = 1, float eTimeS = 0) {
        mover.completionEvent.AddListener(MoverCompleteCallback);
        mover.Init(ePts, eTimeD, eTimeS);
    }

    void Update() {
        if (mover.state == BezierMover.eState.active) {
            if (fontSizes != null && fontSizes.Length > 0) {
                textField.fontSize = Utils.Bezier(mover.uCurved, fontSizes);
            }
        }
    }

    // Without a listener the number just stays where it is
    void MoverCompleteCallback() {
        if (FSCallbackEvent != null) {
            FSCallbackEvent(this);
            FSCallbackEvent = null;
            Destroy(gameObject);
        }
    }

    // Registered with the FSCallbackEvent of the later FloatingScores of a run
    public void FSCallback(FloatingScore fs) { score += fs.score; }

    void OnEnable() { FS_ALL.Add(this); }
    void OnDisable() { FS_ALL.Remove(this); }

    // At the end of a round every FloatingScore still in the air goes straight to the ScoreBoard
    static public void REROUTE_TO_SCOREBOARD() {
        Vector2 fsPosEnd = new Vector2(0.5f, 0.95f);
        foreach (FloatingScore fs in FS_ALL) {
            fs.mover.bezierPts[fs.mover.bezierPts.Count - 1] = fsPosEnd;
            fs.FSCallbackEvent = null;
            fs.FSCallbackEvent += ScoreBoard.FS_CALLBACK;
        }
        FS_ALL.Clear();
    }
}
