using System.Collections.Generic;
using UnityEngine;

// Draws the path of the projectile the camera is following with a LineRenderer. The line stays on screen until the
// next shot, so the player can correct the aim.
public class ProjectileLine : MonoBehaviour {
    static public ProjectileLine S;   // singleton

    [Header("Set in Inspector")]
    public float minDist = 0.1f;

    private LineRenderer line;
    private GameObject _poi;
    private List<Vector3> points;

    void Awake() {
        S = this;
        line = GetComponent<LineRenderer>();
        line.enabled = false;
        points = new List<Vector3>();
    }

    // A property: setting it starts a new line for a new projectile
    public GameObject poi {
        get { return _poi; }
        set {
            _poi = value;
            if (_poi != null) {
                line.enabled = false;
                points = new List<Vector3>();
                AddPoint();
            }
        }
    }

    // Clears the line (a new level starts)
    public void Clear() {
        _poi = null;
        line.enabled = false;
        points = new List<Vector3>();
    }

    public void AddPoint() {
        Vector3 pt = _poi.transform.position;
        if (points.Count > 0 && (pt - lastPoint).magnitude < minDist) return;   // not far enough from the last point

        if (points.Count == 0) {
            // The launch point: draw a little of the pull-back too, to help the player aim
            Vector3 launchPosDiff = pt - Slingshot.LAUNCH_POS;
            points.Add(pt + launchPosDiff);
            points.Add(pt);
            line.positionCount = 2;
            line.SetPosition(0, points[0]);
            line.SetPosition(1, points[1]);
            line.enabled = true;
        } else {
            points.Add(pt);
            line.positionCount = points.Count;
            line.SetPosition(points.Count - 1, lastPoint);
            line.enabled = true;
        }
    }

    // The most recently added point
    public Vector3 lastPoint {
        get {
            if (points == null) return Vector3.zero;
            return points[points.Count - 1];
        }
    }

    void FixedUpdate() {
        if (poi == null) {
            // No poi yet: look for the projectile the camera follows
            if (FollowCam.POI != null) {
                if (FollowCam.POI.CompareTag("Projectile")) {
                    poi = FollowCam.POI;
                } else {
                    return;
                }
            } else {
                return;
            }
        }
        AddPoint();
        if (FollowCam.POI == null) {
            // The camera has let it go: stop adding points
            poi = null;
        }
    }
}
