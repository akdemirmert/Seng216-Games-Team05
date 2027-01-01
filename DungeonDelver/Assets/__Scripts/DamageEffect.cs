using UnityEngine;

// How much damage a touch of this does, and whether it knocks back.
public class DamageEffect : MonoBehaviour {
    [Header( "Inscribed" )]
    public int damage = 1;
    public bool knockback = true;
}
