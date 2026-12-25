using System.Collections.Generic;
using UnityEngine;

// Holds every sprite the cards are built from
[CreateAssetMenu(fileName = "CardSprites", menuName = "ScriptableObjects/CardSpritesSO")]
public class CardSpritesSO : ScriptableObject {
    [Header("Card Stock")]
    public Sprite cardBack;
    public Sprite cardBackGold;
    public Sprite cardFront;
    public Sprite cardFrontGold;

    [Header("Suits")]
    public Sprite suitClub;
    public Sprite suitDiamond;
    public Sprite suitHeart;
    public Sprite suitSpade;

    [Header("Pip Sprites")]
    public Sprite[] faceSprites;
    public Sprite[] rankSprites;

    private static CardSpritesSO S;
    public static Dictionary<char, Sprite> SUITS { get; private set; }

    public void Init() {
        INIT_STATICS(this);
    }

    static void INIT_STATICS(CardSpritesSO cSSO) {
        if (S != null) {
            Debug.LogError("CardSpritesSO.S can't be set a second time!");
            return;
        }
        S = cSSO;

        SUITS = new Dictionary<char, Sprite>() {
            { 'C', S.suitClub },
            { 'D', S.suitDiamond },
            { 'H', S.suitHeart },
            { 'S', S.suitSpade }
        };
    }

    // Indexed by rank: RANKS[1] is the A, RANKS[13] is the K
    public static Sprite[] RANKS {
        get { return S.rankSprites; }
    }

    // Finds a face by sprite name (e.g. "FaceCard_12H"), null if there is none
    public static Sprite GET_FACE(string name) {
        foreach (Sprite spr in S.faceSprites) {
            if (spr.name == name) return spr;
        }
        return null;
    }

    public static Sprite BACK {
        get { return S.cardBack; }
    }

    // Statics survive a scene reload, so this has to be called before one
    public static void RESET() {
        S = null;
    }
}
