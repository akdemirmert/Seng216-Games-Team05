using UnityEngine;

// A shot fired by the Hero's Weapons. Its type decides its colour (and, in Enemy, its damage); it destroys itself
// once it has flown off the top of the screen.
[RequireComponent(typeof(BoundsCheck))]
public class ProjectileHero : MonoBehaviour {
    private BoundsCheck bndCheck;
    private Renderer    rend;

    [Header("Dynamic")]
    public Rigidbody rigid;
    [SerializeField]
    private eWeaponType _type;

    public eWeaponType type {
        get { return _type; }
        set { SetType(value); }
    }

    void Awake() {
        bndCheck = GetComponent<BoundsCheck>();
        rend = GetComponent<Renderer>();
        rigid = GetComponent<Rigidbody>();
    }

    void Update() {
        if (bndCheck.LocIs(BoundsCheck.eScreenLocs.offUp)) {
            Destroy(gameObject);
        }
    }

    /// <summary>Sets the type and colours the shot from its WeaponDefinition.</summary>
    public void SetType(eWeaponType eType) {
        _type = eType;
        WeaponDefinition def = Main.GET_WEAPON_DEFINITION(_type);
        rend.material.color = def.projectileColor;
    }

    public Vector3 vel {
        get { return rigid.linearVelocity; }
        set { rigid.linearVelocity = value; }
    }
}
