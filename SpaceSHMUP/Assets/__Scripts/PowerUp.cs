using UnityEngine;

// A PowerUp: a letter (3D TextMesh) in front of a spinning cube. It drifts slowly, stays on screen, fades out after
// lifeTime seconds and is collected by the Hero (Hero.AbsorbPowerUp).
[RequireComponent(typeof(BoundsCheck))]
public class PowerUp : MonoBehaviour {
    [Header("Inscribed")]
    [Tooltip("x = min, y = max of a Random.Range() for the cube's spin in degrees/second")]
    public Vector2 rotMinMax = new Vector2(15, 90);
    [Tooltip("x = min, y = max of a Random.Range() for the drift speed")]
    public Vector2 driftMinMax = new Vector2(.25f, 2);
    public float   lifeTime = 10;   // seconds at full strength
    public float   fadeTime = 4;    // then seconds to fade out

    [Header("Dynamic")]
    [SerializeField]
    private eWeaponType _type;       // shown in the Inspector as "Type"
    public GameObject   cube;
    public TextMesh     letter;
    public Vector3      rotPerSecond;
    public float        birthTime;

    private Rigidbody   rigid;
    private BoundsCheck bndCheck;
    private Material    cubeMat;

    void Awake() {
        cube = transform.GetChild(0).gameObject;   // PowerCube is the only child
        letter = GetComponent<TextMesh>();
        rigid = GetComponent<Rigidbody>();
        bndCheck = GetComponent<BoundsCheck>();
        cubeMat = cube.GetComponent<Renderer>().material;

        // drift in a random direction on the XY plane
        Vector3 vel = Random.onUnitSphere;
        vel.z = 0;
        vel.Normalize();
        vel *= Random.Range(driftMinMax.x, driftMinMax.y);
        rigid.linearVelocity = vel;

        transform.rotation = Quaternion.identity;

        rotPerSecond = new Vector3(Random.Range(rotMinMax[0], rotMinMax[1]),
                                   Random.Range(rotMinMax[0], rotMinMax[1]),
                                   Random.Range(rotMinMax[0], rotMinMax[1]));
        birthTime = Time.time;
    }

    void Update() {
        // spin only the cube, not the letter
        cube.transform.rotation = Quaternion.Euler(rotPerSecond * Time.time);

        // u < 0 while the PowerUp is fresh, then grows 0 -> 1 during the fade
        float u = (Time.time - (birthTime + lifeTime)) / fadeTime;
        if (u >= 1) {
            Destroy(this.gameObject);
            return;
        }
        if (u > 0) {
            Color c = cubeMat.color;
            c.a = 1f - u;
            cubeMat.color = c;
            c = letter.color;
            c.a = 1f - (u * 0.5f);   // the letter fades half as fast
            letter.color = c;
        }

        if (!bndCheck.isOnScreen) {
            Destroy(gameObject);
        }
    }

    public eWeaponType type { get { return _type; } set { SetType(value); } }

    public void SetType(eWeaponType wt) {
        WeaponDefinition def = Main.GET_WEAPON_DEFINITION(wt);
        cubeMat.color = def.powerUpColor;
        letter.text = def.letter;
        _type = wt;
    }

    /// <summary>Called by the Hero when it collects this PowerUp.</summary>
    /// <param name="target">The GameObject collecting it (room for a collect animation later)</param>
    public void AbsorbedBy(GameObject target) {
        Destroy(this.gameObject);
    }
}
