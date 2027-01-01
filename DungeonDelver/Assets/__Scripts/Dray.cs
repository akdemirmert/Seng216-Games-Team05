using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The hero: walks with the arrow keys or WASD, strikes with Z and uses the gadget with X.
[RequireComponent( typeof(InRoom) )]
public class Dray : MonoBehaviour, IFacingMover, IKeyMaster {
    static private Dray S;
    static public IFacingMover IFM;
    public enum eMode { idle, move, attack, roomTrans, knockback, gadget }

    [Header( "Inscribed" )]
    public float speed = 5;
    public float attackDuration = 0.25f;        // seconds that an attack lasts
    public float attackDelay = 0.5f;            // seconds from one attack to the next
    public float roomTransDelay = 0.5f;         // seconds that Dray waits in the door of a new room
    public int maxHealth = 10;
    public float knockbackSpeed = 10;
    public float knockbackDuration = 0.25f;
    public float invincibleDuration = 0.5f;
    public int healthPickupAmount = 2;
    public KeyCode keyAttack = KeyCode.Z;
    public KeyCode keyGadget = KeyCode.X;
    [SerializeField]
    private bool startWithGrappler = true;

    [Header( "Dynamic" )]
    public int dirHeld = -1;                    // direction of the movement key that is held (-1: none)
    public int facing = 1;
    public eMode mode = eMode.idle;
    public bool invincible = false;
    [SerializeField] [Range( 0, 20 )]
    private int _numKeys = 0;
    [SerializeField] [Range( 0, 10 )]
    private int _health;
    public int health {
        get { return _health; }
        set { _health = value; }
    }

    private float timeAtkDone = 0;
    private float timeAtkNext = 0;
    private float roomTransDone = 0;
    private Vector2 roomTransPos;
    private float knockbackDone = 0;
    private float invincibleDone = 0;
    private Vector2 knockbackVel;
    private Vector3 lastSafeLoc;                // the door through which Dray came into the room
    private int lastSafeFacing;

    private Collider2D colld;
    private Grappler grappler;
    private SpriteRenderer sRend;
    private Rigidbody2D rigid;
    private Animator anim;
    private InRoom inRm;

    // 0 right, 1 up, 2 left, 3 down; so are the animations numbered
    private Vector2[] directions = new Vector2[] {
        Vector2.right, Vector2.up, Vector2.left, Vector2.down };

    private KeyCode[] keys = new KeyCode[] {
        KeyCode.RightArrow, KeyCode.UpArrow, KeyCode.LeftArrow, KeyCode.DownArrow,
        KeyCode.D,          KeyCode.W,       KeyCode.A,         KeyCode.S };

    void Awake() {
        S = this;
        IFM = this;
        sRend = GetComponent<SpriteRenderer>();
        rigid = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        inRm = GetComponent<InRoom>();
        health = maxHealth;
        grappler = GetComponentInChildren<Grappler>();      // before Grappler.Start() makes it inactive
        if ( startWithGrappler ) currentGadget = grappler;
        colld = GetComponent<Collider2D>();
    }

    void Start() {
        lastSafeLoc = transform.position;
        lastSafeFacing = facing;
    }

    void Update() {
        if ( isControlled ) return;

        // Knockback and invincibility
        if ( invincible && Time.time > invincibleDone ) invincible = false;
        sRend.color = invincible ? Color.red : Color.white;
        if ( mode == eMode.knockback ) {
            rigid.linearVelocity = knockbackVel;
            if ( Time.time < knockbackDone ) return;
            mode = eMode.idle;
        }

        // Waiting in the door of a new room
        if ( mode == eMode.roomTrans ) {
            rigid.linearVelocity = Vector3.zero;
            anim.speed = 0;
            posInRoom = roomTransPos;
            if ( Time.time < roomTransDone ) return;
            mode = eMode.idle;
        }

        // The end of an attack
        if ( mode == eMode.attack && Time.time >= timeAtkDone ) {
            mode = eMode.idle;
        }

        //---------- Keyboard input in idle or move mode ----------
        if ( mode == eMode.idle || mode == eMode.move ) {
            dirHeld = -1;
            for ( int i = 0; i < keys.Length; i++ ) {
                if ( Input.GetKey( keys[i] ) ) dirHeld = i % 4;
            }

            if ( dirHeld == -1 ) {
                mode = eMode.idle;
            } else {
                facing = dirHeld;
                mode = eMode.move;
            }

            // The gadget goes before moving, the attack before both
            if ( Input.GetKeyDown( keyGadget ) ) {
                if ( currentGadget != null ) {
                    if ( currentGadget.GadgetUse( this, GadgetIsDone ) ) {
                        mode = eMode.gadget;
                        rigid.linearVelocity = Vector2.zero;
                    }
                }
            }

            if ( Input.GetKeyDown( keyAttack ) && Time.time >= timeAtkNext ) {
                mode = eMode.attack;
                timeAtkDone = Time.time + attackDuration;
                timeAtkNext = Time.time + attackDelay;
            }
        }

        //---------- Act on the current mode ----------
        Vector2 vel = Vector2.zero;
        switch ( mode ) {
            case eMode.attack:
                anim.Play( "Dray_Attack_" + facing );
                anim.speed = 0;
                break;

            case eMode.idle:
                anim.Play( "Dray_Walk_" + facing );
                anim.speed = 0;
                break;

            case eMode.move:
                vel = directions[dirHeld];
                anim.Play( "Dray_Walk_" + facing );
                anim.speed = 1;
                break;

            case eMode.gadget:              // the attack pose, until the gadget is done
                anim.Play( "Dray_Attack_" + facing );
                anim.speed = 0;
                break;
        }

        rigid.linearVelocity = vel * speed;
    }

    // Through the doors into the next room
    void LateUpdate() {
        if ( isControlled ) return;

        // The quarter grid: Dray has to walk well into the door
        Vector2 gridPosIR = GetGridPosInRoom( 0.25f );

        int doorNum;
        for ( doorNum = 0; doorNum < 4; doorNum++ ) {
            if ( gridPosIR == InRoom.DOORS[doorNum] ) {
                break;
            }
        }

        if ( doorNum > 3 || doorNum != facing ) return;

        Vector2 rm = roomNum;
        switch ( doorNum ) {
            case 0:
                rm.x += 1;
                break;
            case 1:
                rm.y += 1;
                break;
            case 2:
                rm.x -= 1;
                break;
            case 3:
                rm.y -= 1;
                break;
        }

        // Only if there is such a room
        if ( 0 <= rm.x && rm.x <= InRoom.MAX_RM_X ) {
            if ( 0 <= rm.y && rm.y <= InRoom.MAX_RM_Y ) {
                roomNum = rm;
                roomTransPos = InRoom.DOORS[( doorNum + 2 ) % 4];       // the opposite door
                posInRoom = roomTransPos;
                mode = eMode.roomTrans;
                roomTransDone = Time.time + roomTransDelay;
                lastSafeLoc = transform.position;
                lastSafeFacing = facing;
            }
        }
    }

    // Touching an enemy
    void OnCollisionEnter2D( Collision2D coll ) {
        if ( isControlled ) return;

        if ( invincible ) return;
        DamageEffect dEf = coll.gameObject.GetComponent<DamageEffect>();
        if ( dEf == null ) return;

        health -= dEf.damage;
        invincible = true;
        invincibleDone = Time.time + invincibleDuration;

        if ( dEf.knockback ) {
            // Straight away from the enemy
            Vector2 delta = transform.position - coll.transform.position;
            if ( Mathf.Abs( delta.x ) >= Mathf.Abs( delta.y ) ) {
                delta.x = ( delta.x > 0 ) ? 1 : -1;
                delta.y = 0;
            } else {
                delta.x = 0;
                delta.y = ( delta.y > 0 ) ? 1 : -1;
            }

            knockbackVel = delta * knockbackSpeed;
            rigid.linearVelocity = knockbackVel;

            // A gadget in use has to let itself be interrupted first
            if ( mode != eMode.gadget || currentGadget.GadgetCancel() ) {
                mode = eMode.knockback;
                knockbackDone = Time.time + knockbackDuration;
            }
        }
    }

    // Items
    void OnTriggerEnter2D( Collider2D colld ) {
        if ( isControlled ) return;

        PickUp pup = colld.GetComponent<PickUp>();
        if ( pup == null ) return;

        switch ( pup.itemType ) {
            case PickUp.eType.health:
                health = Mathf.Min( health + healthPickupAmount, maxHealth );
                break;

            case PickUp.eType.key:
                _numKeys++;
                break;

            case PickUp.eType.grappler:
                currentGadget = grappler;
                break;

            default:
                Debug.LogError( "No case for PickUp type " + pup.itemType );
                break;
        }

        Destroy( pup.gameObject );
    }

    /// <summary>Puts Dray back into the door through which they came in, after landing on an unsafe tile.</summary>
    public void ResetInRoom( int healthLoss = 0 ) {
        transform.position = lastSafeLoc;
        facing = lastSafeFacing;
        health -= healthLoss;

        invincible = true;
        invincibleDone = Time.time + invincibleDuration;
    }

    static public int HEALTH { get { return S._health; } }
    static public int NUM_KEYS { get { return S._numKeys; } }

    //-------------------- Implementation of IFacingMover --------------------
    public int GetFacing() { return facing; }

    public float GetSpeed() { return speed; }

    public bool moving { get { return ( mode == eMode.move ); } }

    public float gridMult { get { return inRm.gridMult; } }

    public bool isInRoom { get { return inRm.isInRoom; } }

    public Vector2 roomNum {
        get { return inRm.roomNum; }
        set { inRm.roomNum = value; }
    }

    public Vector2 posInRoom {
        get { return inRm.posInRoom; }
        set { inRm.posInRoom = value; }
    }

    public Vector2 GetGridPosInRoom( float mult = -1 ) {
        return inRm.GetGridPosInRoom( mult );
    }

    //-------------------- Implementation of IKeyMaster --------------------
    public int keyCount {
        get { return _numKeys; }
        set { _numKeys = value; }
    }

    public Vector2 pos {
        get { return (Vector2) transform.position; }
    }

    #region IGadget_Affordances
    //-------------------- IGadget Affordances --------------------
    public IGadget currentGadget { get; private set; }

    /// <summary>
    /// Called by an IGadget when it is done: Dray may move again. Passed to IGadget.GadgetUse() as tDoneCallback.
    /// </summary>
    public bool GadgetIsDone( IGadget gadget ) {
        if ( gadget != currentGadget ) {
            Debug.LogError( "A non-current Gadget called GadgetDone"
                            + "\ncurrentGadget: " + currentGadget.name
                            + "\tcalled by: " + gadget.name );
        }

        controlledBy = null;
        physicsEnabled = true;
        mode = eMode.idle;
        return true;
    }

    // While a gadget controls Dray, their own Update() and collisions do nothing
    public IGadget controlledBy { get; set; }
    public bool isControlled {
        get { return ( controlledBy != null ); }
    }

    [SerializeField]
    private bool _physicsEnabled = true;
    public bool physicsEnabled {
        get { return _physicsEnabled; }
        set {
            if ( _physicsEnabled != value ) {
                _physicsEnabled = value;
                colld.enabled = _physicsEnabled;
                rigid.simulated = _physicsEnabled;
            }
        }
    }
    #endregion
}
