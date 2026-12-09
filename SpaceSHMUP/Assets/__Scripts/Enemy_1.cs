using UnityEngine;

// Enemy_1 drifts down while swinging left and right on a sine wave and banks with the swing.
public class Enemy_1 : Enemy {
    [Header("Enemy_1 Inscribed Fields")]
    [Tooltip("Seconds for one full side-to-side wave")]
    public float waveFrequency = 2;
    [Tooltip("How far the wave reaches to each side, in meters")]
    public float waveWidth = 4;
    [Tooltip("How far the ship banks about Y at the ends of the wave")]
    public float waveRotY = 45;

    private float x0;          // x where the wave is centred
    private float birthTime;

    // Start (not Awake) so that x0 is read after Main.SpawnEnemy() has placed the ship
    void Start() {
        x0 = pos.x;
        birthTime = Time.time;
    }

    public override void Move() {
        Vector3 tempPos = pos;
        float age = Time.time - birthTime;
        float theta = Mathf.PI * 2 * age / waveFrequency;
        float sin = Mathf.Sin(theta);
        tempPos.x = x0 + waveWidth * sin;
        pos = tempPos;

        transform.rotation = Quaternion.Euler(0, sin * waveRotY, 0);

        base.Move();   // Enemy.Move() still handles the fall in y
    }
}
