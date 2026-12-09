using UnityEngine;

// Scrolls two foreground starfield panels downward forever, one always directly above or below the other, and shifts
// them a little against the player's x movement for a parallax effect.
public class Parallax : MonoBehaviour {
    [Header("Inscribed")]
    public Transform   playerTrans;
    public Transform[] panels;
    [Tooltip("Speed at which the panels move in Y")]
    public float       scrollSpeed = -30f;
    [Tooltip("How much the panels react to the player moving sideways (default 0.25)")]
    public float       motionMult = 0.25f;

    private float panelHt;
    private float depth;

    void Start() {
        panelHt = panels[0].localScale.y;
        depth = panels[0].position.z;
        panels[0].position = new Vector3(0, 0, depth);
        panels[1].position = new Vector3(0, panelHt, depth);
    }

    void Update() {
        float tY, tX = 0;
        // wraps between -panelHt/2 and +panelHt/2
        tY = Time.time * scrollSpeed % panelHt + (panelHt * 0.5f);

        if (playerTrans != null) {
            tX = -playerTrans.transform.position.x * motionMult;
        }

        panels[0].position = new Vector3(tX, tY, depth);
        if (tY >= 0) {
            panels[1].position = new Vector3(tX, tY - panelHt, depth);
        } else {
            panels[1].position = new Vector3(tX, tY + panelHt, depth);
        }
    }
}
