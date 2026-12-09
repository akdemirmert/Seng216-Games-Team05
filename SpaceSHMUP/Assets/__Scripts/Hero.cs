using UnityEngine;

// The player's ship: flies with the Horizontal/Vertical axes, tilts as it moves, fires every attached Weapon through
// fireEvent while Jump (space) is held, loses shield when an Enemy touches it and collects PowerUps.
public class Hero : MonoBehaviour {
    static public Hero S { get; private set; }   // singleton

    [Header("Inscribed")]
    public float      speed = 30;
    public float      rollMult = -45;
    public float      pitchMult = 30;
    public GameObject projectilePrefab;
    public float      projectileSpeed = 40;
    public Weapon[]   weapons;

    [Header("Dynamic")] [Range(0, 4)] [SerializeField]
    private float _shieldLevel = 1;
    [Tooltip("The root GameObject that last touched the shield (ignores a second hit from the same ship)")]
    private GameObject lastTriggerGo = null;

    public delegate void WeaponFireDelegate();
    public event WeaponFireDelegate fireEvent;   // every Weapon adds its Fire() here

    void Awake() {
        if (S == null) {
            S = this;
        } else {
            Debug.LogError("Hero.Awake() - a second Hero tried to become Hero.S");
        }
        // start every game with a single blaster
        ClearWeapons();
        weapons[0].SetType(eWeaponType.blaster);
    }

    void Update() {
        float hAxis = Input.GetAxis("Horizontal");
        float vAxis = Input.GetAxis("Vertical");

        Vector3 pos = transform.position;
        pos.x += hAxis * speed * Time.deltaTime;
        pos.y += vAxis * speed * Time.deltaTime;
        transform.position = pos;

        // lean into the movement
        transform.rotation = Quaternion.Euler(vAxis * pitchMult, hAxis * rollMult, 0);

        if (Input.GetAxis("Jump") == 1 && fireEvent != null) {
            fireEvent();
        }
    }

    void OnTriggerEnter(Collider other) {
        GameObject go = other.gameObject.transform.root.gameObject;
        if (go == lastTriggerGo) return;
        lastTriggerGo = go;

        Enemy enemy = go.GetComponent<Enemy>();
        PowerUp pUp = go.GetComponent<PowerUp>();
        if (enemy != null) {
            shieldLevel--;
            Destroy(go);
        } else if (pUp != null) {
            AbsorbPowerUp(pUp);
        } else {
            Debug.Log("Shield trigger hit by non-Enemy: " + go.name);
        }
    }

    public void AbsorbPowerUp(PowerUp pUp) {
        Debug.Log("Absorbed PowerUp: " + pUp.type);
        switch (pUp.type) {
        case eWeaponType.shield:
            shieldLevel++;
            break;

        default:
            if (pUp.type == weapons[0].type) {
                // same weapon: add one more gun if a slot is free
                Weapon weap = GetEmptyWeaponSlot();
                if (weap != null) weap.SetType(pUp.type);
            } else {
                // a different weapon: back to one gun of the new type
                ClearWeapons();
                weapons[0].SetType(pUp.type);
            }
            break;
        }
        pUp.AbsorbedBy(this.gameObject);
    }

    public float shieldLevel {
        get { return _shieldLevel; }
        private set {
            _shieldLevel = Mathf.Min(value, 4);
            if (value < 0) {
                Destroy(this.gameObject);
                Main.HERO_DIED();
            }
        }
    }

    Weapon GetEmptyWeaponSlot() {
        foreach (Weapon w in weapons) {
            if (w.type == eWeaponType.none) return w;
        }
        return null;
    }

    void ClearWeapons() {
        foreach (Weapon w in weapons) w.SetType(eWeaponType.none);
    }
}
