using UnityEngine;

// The great other self that stands behind a commander and does the throwing (the Professor's, the Twins'). Commander.titan; the small ones go on taking the blows.
public abstract class Titan : MonoBehaviour {
    [System.NonSerialized] public bool busy;         // an act of theirs (or a scene) moves them
    public abstract Vector3 LaunchPoint { get; }
    public abstract Bounds Seen { get; }             // what the camera should not cut off
    public abstract void Aim(float angle);
    public abstract void Rest();
    public abstract void Begin();                    // an act takes over...
    public abstract void Free();                     // ...and is done
}
