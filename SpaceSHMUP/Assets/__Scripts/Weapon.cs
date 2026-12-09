using UnityEngine;

/// <summary>
/// Every weapon type, plus shield so a PowerUp can raise the shield. [NI] = not implemented in this prototype.
/// </summary>
public enum eWeaponType {
    none,       // no weapon
    blaster,    // one straight shot
    spread,     // three shots in a fan
    phaser,     // [NI] shots that move in waves
    missile,    // [NI] homing missiles
    laser,      // [NI] damage over time
    shield      // raises shieldLevel
}

/// <summary>
/// The settings of one weapon type, edited in the Inspector through the weaponDefinitions array on Main.
/// </summary>
[System.Serializable]
public class WeaponDefinition {
    public eWeaponType type = eWeaponType.none;
    [Tooltip("Letter shown on the PowerUp cube")]
    public string      letter;
    [Tooltip("Colour of the PowerUp cube")]
    public Color       powerUpColor = Color.white;
    [Tooltip("Model of the gun attached to the ship")]
    public GameObject  weaponModelPrefab;
    [Tooltip("Prefab of the projectile that is fired")]
    public GameObject  projectilePrefab;
    [Tooltip("Colour of the fired projectile")]
    public Color       projectileColor = Color.white;
    [Tooltip("Damage done when one projectile hits an Enemy")]
    public float       damageOnHit = 0;
    [Tooltip("Damage per second for the laser [NI]")]
    public float       damagePerSec = 0;
    [Tooltip("Seconds between shots")]
    public float       delayBetweenShots = 0;
    [Tooltip("Speed of each projectile")]
    public float       velocity = 50;
}

// A gun on one of the Hero's hardpoints. It shows the model of its type, joins the Hero's fireEvent and fires
// projectiles from its ShotPoint child no faster than delayBetweenShots allows.
public class Weapon : MonoBehaviour {
    static public Transform PROJECTILE_ANCHOR;   // parent of all fired projectiles, keeps the Hierarchy tidy

    [Header("Dynamic")]
    [SerializeField]
    [Tooltip("Changing this by hand while playing does not call SetType(), so it does not work properly.")]
    private eWeaponType      _type = eWeaponType.none;
    public WeaponDefinition  def;
    public float             nextShotTime;   // when this Weapon may fire again

    private GameObject weaponModel;
    private Transform  shotPointTrans;

    void Start() {
        if (PROJECTILE_ANCHOR == null) {
            GameObject go = new GameObject("_ProjectileAnchor");
            PROJECTILE_ANCHOR = go.transform;
        }

        shotPointTrans = transform.GetChild(0);   // ShotPoint is the only child in the prefab

        SetType(_type);

        Hero hero = GetComponentInParent<Hero>();
        if (hero != null) hero.fireEvent += Fire;
    }

    public eWeaponType type {
        get { return _type; }
        set { SetType(value); }
    }

    public void SetType(eWeaponType wt) {
        _type = wt;
        if (type == eWeaponType.none) {
            this.gameObject.SetActive(false);
            return;
        } else {
            this.gameObject.SetActive(true);
        }

        def = Main.GET_WEAPON_DEFINITION(_type);
        if (weaponModel != null) Destroy(weaponModel);
        weaponModel = Instantiate<GameObject>(def.weaponModelPrefab, transform);
        weaponModel.transform.localPosition = Vector3.zero;
        weaponModel.transform.localScale = Vector3.one;

        nextShotTime = 0;   // a new weapon may fire straight away
    }

    private void Fire() {
        if (!gameObject.activeInHierarchy) return;
        if (Time.time < nextShotTime) return;

        ProjectileHero p;
        Vector3 vel = Vector3.up * def.velocity;

        switch (type) {
        case eWeaponType.blaster:
            p = MakeProjectile();
            p.vel = vel;
            break;

        case eWeaponType.spread:
            // one straight up and one 10 degrees to each side
            p = MakeProjectile();
            p.vel = vel;
            p = MakeProjectile();
            p.transform.rotation = Quaternion.AngleAxis(10, Vector3.back);
            p.vel = p.transform.rotation * vel;
            p = MakeProjectile();
            p.transform.rotation = Quaternion.AngleAxis(-10, Vector3.back);
            p.vel = p.transform.rotation * vel;
            break;
        }
    }

    private ProjectileHero MakeProjectile() {
        GameObject go = Instantiate<GameObject>(def.projectilePrefab, PROJECTILE_ANCHOR);
        ProjectileHero p = go.GetComponent<ProjectileHero>();

        Vector3 pos = shotPointTrans.position;
        pos.z = 0;   // stay on the play plane even when the ship is tilted
        p.transform.position = pos;

        p.type = type;
        nextShotTime = Time.time + def.delayBetweenShots;
        return p;
    }
}
