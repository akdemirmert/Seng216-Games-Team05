using System.Collections.Generic;
using UnityEngine;

// One piece of Enemy_4's armour. A shield whose parent also has an EnemyShield registers itself as that parent's
// protector; damage is passed down to active protectors first, and a shield that runs out of health switches its
// GameObject off and hands the leftover damage back up.
[DisallowMultipleComponent]
[RequireComponent(typeof(BlinkColorOnHit))]
public class EnemyShield : MonoBehaviour {
    [Header("Inscribed")]
    public float health = 10;

    private List<EnemyShield> protectors = new List<EnemyShield>();
    private BlinkColorOnHit   blinker;

    void Start() {
        blinker = GetComponent<BlinkColorOnHit>();
        blinker.ignoreOnCollisionEnter = true;   // this shield blinks only when it takes the damage itself

        if (transform.parent == null) return;
        EnemyShield shieldParent = transform.parent.GetComponent<EnemyShield>();
        if (shieldParent != null) {
            shieldParent.AddProtector(this);
        }
    }

    public void AddProtector(EnemyShield shieldChild) {
        protectors.Add(shieldChild);
    }

    public bool isActive {
        get { return gameObject.activeInHierarchy; }
        private set { gameObject.SetActive(value); }
    }

    /// <summary>Takes dmg, letting active protectors absorb it first.</summary>
    /// <returns>The part of dmg this shield could not absorb.</returns>
    public float TakeDamage(float dmg) {
        foreach (EnemyShield es in protectors) {
            if (es.isActive) {
                dmg = es.TakeDamage(dmg);
                if (dmg == 0) return 0;
            }
        }

        blinker.SetColors();

        health -= dmg;
        if (health <= 0) {
            isActive = false;
            return -health;   // the damage that went past this shield
        }
        return 0;
    }
}
