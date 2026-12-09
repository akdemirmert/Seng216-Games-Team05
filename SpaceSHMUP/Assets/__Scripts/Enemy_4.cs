using UnityEngine;

// Enemy_4, the "boss": protected by a tree of EnemyShields (left and right shields guard the front shield, which
// guards the ship), it keeps flying from one random spot on screen to another until it is destroyed.
[RequireComponent(typeof(EnemyShield))]
public class Enemy_4 : Enemy {
    [Header("Enemy_4 Inscribed Fields")]
    public float duration = 4;   // seconds per move

    private EnemyShield[] allShields;
    private EnemyShield   thisShield;
    private Vector3       p0, p1;
    private float         timeStart;

    void Start() {
        allShields = GetComponentsInChildren<EnemyShield>();
        thisShield = GetComponent<EnemyShield>();

        p0 = p1 = pos;   // the spawn point from Main.SpawnEnemy()
        InitMovement();
    }

    void InitMovement() {
        p0 = p1;
        float widMinRad = bndCheck.camWidth - bndCheck.radius;
        float hgtMinRad = bndCheck.camHeight - bndCheck.radius;
        p1.x = Random.Range(-widMinRad, widMinRad);
        p1.y = Random.Range(-hgtMinRad, hgtMinRad);

        // if the new point is in the same quarter of the screen, mirror it so the ship really travels
        if (p0.x * p1.x > 0 && p0.y * p1.y > 0) {
            if (Mathf.Abs(p0.x) > Mathf.Abs(p0.y)) {
                p1.x *= -1;
            } else {
                p1.y *= -1;
            }
        }
        timeStart = Time.time;
    }

    public override void Move() {
        float u = (Time.time - timeStart) / duration;
        if (u >= 1) {
            InitMovement();
            u = 0;
        }
        u = u - 0.15f * Mathf.Sin(u * 2 * Mathf.PI);   // ease in and out
        pos = (1 - u) * p0 + u * p1;
    }

    // Replaces Enemy's collision handling so the damage goes through the shields first.
    void OnCollisionEnter(Collision coll) {
        GameObject otherGO = coll.gameObject;
        ProjectileHero p = otherGO.GetComponent<ProjectileHero>();
        if (p != null) {
            Destroy(otherGO);   // Destroy() takes effect at the end of the frame, so otherGO can still be compared below

            if (bndCheck.isOnScreen) {
                // which part of this compound collider was hit?
                GameObject hitGO = coll.contacts[0].thisCollider.gameObject;
                if (hitGO == otherGO) {
                    hitGO = coll.contacts[0].otherCollider.gameObject;
                }

                float dmg = Main.GET_WEAPON_DEFINITION(p.type).damageOnHit;

                bool shieldFound = false;
                foreach (EnemyShield es in allShields) {
                    if (es.gameObject == hitGO) {
                        es.TakeDamage(dmg);
                        shieldFound = true;
                    }
                }
                if (!shieldFound) thisShield.TakeDamage(dmg);

                if (thisShield.isActive) return;   // still alive

                if (!calledShipDestroyed) {
                    Main.SHIP_DESTROYED(this);
                    calledShipDestroyed = true;
                }
                Destroy(gameObject);
            }
        } else {
            Debug.Log("Enemy_4 hit by non-ProjectileHero: " + otherGO.name);
        }
    }
}
