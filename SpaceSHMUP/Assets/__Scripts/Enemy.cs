using UnityEngine;

// Base class of every enemy ship: moves straight down, is destroyed once it leaves the bottom of the screen, takes
// damage from the Hero's projectiles while on screen and tells Main when it is shot down.
[RequireComponent(typeof(BoundsCheck))]
public class Enemy : MonoBehaviour {
    [Header("Inscribed")]
    public float speed    = 10f;     // m/s
    public float fireRate = 0.3f;    // seconds per shot (not used)
    public float health   = 10;      // damage needed to destroy it
    public int   score    = 100;     // points for destroying it
    public float powerUpDropChance = 1f;   // 0 = never drops a PowerUp, 1 = always

    protected bool        calledShipDestroyed = false;
    protected BoundsCheck bndCheck;

    void Awake() {
        bndCheck = GetComponent<BoundsCheck>();
    }

    // shortcut for transform.position
    public Vector3 pos {
        get { return this.transform.position; }
        set { this.transform.position = value; }
    }

    void Update() {
        Move();
        if (bndCheck.LocIs(BoundsCheck.eScreenLocs.offDown)) {
            Destroy(gameObject);
        }
    }

    public virtual void Move() {
        Vector3 tempPos = pos;
        tempPos.y -= speed * Time.deltaTime;
        pos = tempPos;
    }

    void OnCollisionEnter(Collision coll) {
        GameObject otherGO = coll.gameObject;
        ProjectileHero p = otherGO.GetComponent<ProjectileHero>();
        if (p != null) {
            // shots only count once the ship is on screen
            if (bndCheck.isOnScreen) {
                health -= Main.GET_WEAPON_DEFINITION(p.type).damageOnHit;
                if (health <= 0) {
                    if (!calledShipDestroyed) {
                        calledShipDestroyed = true;
                        Main.SHIP_DESTROYED(this);
                    }
                    Destroy(this.gameObject);
                }
            }
            Destroy(otherGO);   // the projectile is used up either way
        } else {
            print("Enemy hit by non-ProjectileHero: " + otherGO.name);
        }
    }
}
