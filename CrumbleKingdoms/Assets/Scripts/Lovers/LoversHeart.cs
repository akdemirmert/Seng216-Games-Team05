using UnityEngine;

// What waits in a fortress of the Lovers: once whoever stands there has no more than three tenths of her or his health left, or has fallen to a single blow, the other one comes (LoversRise). Once per battle.
public class LoversHeart : MonoBehaviour {
    public const float Brink = 0.3f, Saved = 0.6f;
    public bool called, risen;

    public static LoversHeart Of(Fortress f) { LoversHeart h = f.GetComponent<LoversHeart>(); return h != null ? h : f.gameObject.AddComponent<LoversHeart>(); }
}
