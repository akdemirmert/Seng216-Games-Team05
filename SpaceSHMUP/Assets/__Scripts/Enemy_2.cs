using UnityEngine;

// Enemy_2 crosses the screen from one side to the other on a two-point lerp whose u is bent by a sine wave, so it
// rushes in, stops, backs up, then leaves; an AnimationCurve makes it loop about its own X axis on the way.
public class Enemy_2 : Enemy {
    [Header("Enemy_2 Inscribed Fields")]
    public float lifeTime = 10;
    [Tooltip("How strongly the sine wave bends the interpolation")]
    public float sinEccentricity = 0.6f;
    public AnimationCurve rotCurve;

    [Header("Enemy_2 Private Fields")]
    [SerializeField] private float   birthTime;
    [SerializeField] private Vector3 p0, p1;

    private Quaternion baseRotation;

    void Start() {
        // a point just off the left edge and one just off the right edge, each at a random height
        p0 = Vector3.zero;
        p0.x = -bndCheck.camWidth - bndCheck.radius;
        p0.y = Random.Range(-bndCheck.camHeight, bndCheck.camHeight);

        p1 = Vector3.zero;
        p1.x = bndCheck.camWidth + bndCheck.radius;
        p1.y = Random.Range(-bndCheck.camHeight, bndCheck.camHeight);

        // half of the time, fly right to left instead
        if (Random.value > 0.5f) {
            p0.x *= -1;
            p1.x *= -1;
        }

        birthTime = Time.time;

        // face the direction of travel, with the ship's top towards the camera
        transform.position = p0;
        transform.LookAt(p1, Vector3.back);
        baseRotation = transform.rotation;
    }

    public override void Move() {
        float u = (Time.time - birthTime) / lifeTime;
        if (u > 1) {
            Destroy(this.gameObject);   // the run is over
            return;
        }

        // the loop: a local rotation about X driven by the curve (last rotation in the product = local)
        float shipRot = rotCurve.Evaluate(u) * 360;
        transform.rotation = baseRotation * Quaternion.Euler(-shipRot, 0, 0);

        u = u + sinEccentricity * (Mathf.Sin(u * Mathf.PI * 2));
        pos = (1 - u) * p0 + u * p1;
        // no base.Move(): the lerp sets the whole position
    }
}
