using System.Collections.Generic;
using UnityEngine;

// A playing card of any card game: builds its own look and handles its depth sorting
public class Card : MonoBehaviour {
    [Header("Dynamic")]
    public char       suit;                 // C, D, H or S
    public int        rank;                 // 1 to 13
    public Color      color = Color.black;  // tint of rank and pips
    public string     colS = "Black";       // "Black" or "Red"
    public GameObject back;
    public JsonCard   def;                  // layout of this rank from JSON_Deck

    public List<GameObject> decoGOs = new List<GameObject>();
    public List<GameObject> pipGOs = new List<GameObject>();

    // Called by Deck, assumes that the card front is already on this GameObject
    public void Init(char eSuit, int eRank, bool startFaceUp = true) {
        gameObject.name = name = eSuit.ToString() + eRank;
        suit = eSuit;
        rank = eRank;
        if (suit == 'D' || suit == 'H') {
            colS = "Red";
            color = Color.red;
        }

        def = JsonParseDeck.GET_CARD_DEF(rank);

        AddDecorators();
        AddPips();
        AddFace();
        AddBack();
        faceUp = startFaceUp;
    }

    public virtual void SetLocalPos(Vector3 v) {
        transform.localPosition = v;
    }

    // Reused by the Add... methods
    private Sprite         _tSprite = null;
    private GameObject     _tGO = null;
    private SpriteRenderer _tSRend = null;
    private Quaternion     _flipRot = Quaternion.Euler(0, 0, 180);

    // Rank and suit in the top-left and bottom-right corners
    private void AddDecorators() {
        foreach (JsonPip pip in JsonParseDeck.DECORATORS) {
            _tGO = Instantiate<GameObject>(Deck.SPRITE_PREFAB, transform);
            _tSRend = _tGO.GetComponent<SpriteRenderer>();
            if (pip.type == "suit") {
                _tSRend.sprite = CardSpritesSO.SUITS[suit];
            } else {
                _tSRend.sprite = CardSpritesSO.RANKS[rank];
                _tSRend.color = color;      // the rank sprites are white
            }

            _tSRend.sortingOrder = 1;       // above the card front
            _tGO.transform.localPosition = pip.loc;
            if (pip.flip) _tGO.transform.rotation = _flipRot;
            if (pip.scale != 1) _tGO.transform.localScale = Vector3.one * pip.scale;

            _tGO.name = pip.type;
            decoGOs.Add(_tGO);
        }
    }

    // The suit symbols of ranks 1 to 10
    private void AddPips() {
        int pipNum = 0;
        foreach (JsonPip pip in def.pips) {
            _tGO = Instantiate<GameObject>(Deck.SPRITE_PREFAB, transform);
            _tGO.transform.localPosition = pip.loc;
            if (pip.flip) _tGO.transform.rotation = _flipRot;
            if (pip.scale != 1) _tGO.transform.localScale = Vector3.one * pip.scale;   // only the Ace

            _tGO.name = "pip_" + pipNum++;
            _tSRend = _tGO.GetComponent<SpriteRenderer>();
            _tSRend.sprite = CardSpritesSO.SUITS[suit];
            _tSRend.sortingOrder = 1;
            pipGOs.Add(_tGO);
        }
    }

    // The picture of Jack, Queen and King
    private void AddFace() {
        if (def.face == "") return;

        string faceName = def.face + suit;
        _tSprite = CardSpritesSO.GET_FACE(faceName);
        if (_tSprite == null) {
            Debug.LogError("Face sprite " + faceName + " not found.");
            return;
        }

        _tGO = Instantiate<GameObject>(Deck.SPRITE_PREFAB, transform);
        _tSRend = _tGO.GetComponent<SpriteRenderer>();
        _tSRend.sprite = _tSprite;
        _tSRend.sortingOrder = 1;
        _tGO.transform.localPosition = Vector3.zero;
        _tGO.name = faceName;
    }

    // The back lies on top of everything else and is simply switched off when the card is face up
    private void AddBack() {
        _tGO = Instantiate<GameObject>(Deck.SPRITE_PREFAB, transform);
        _tSRend = _tGO.GetComponent<SpriteRenderer>();
        _tSRend.sprite = CardSpritesSO.BACK;
        _tSRend.sortingOrder = 2;
        _tGO.transform.localPosition = Vector3.zero;
        _tGO.name = "back";
        back = _tGO;
    }

    public bool faceUp {
        get { return !back.activeSelf; }
        set { back.SetActive(!value); }
    }

    private SpriteRenderer[] spriteRenderers;

    // GetComponentsInChildren is slow, so it runs only once per card
    void PopulateSpriteRenderers() {
        if (spriteRenderers != null) return;
        spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);   // true: also a back that is switched off
    }

    public void SetSpriteSortingLayer(string layerName) {
        PopulateSpriteRenderers();
        foreach (SpriteRenderer srend in spriteRenderers) {
            srend.sortingLayerName = layerName;
        }
    }

    // Front at sOrd, everything printed on it at sOrd+1, back at sOrd+2: lets cards of one layer overlap properly
    public void SetSortingOrder(int sOrd) {
        PopulateSpriteRenderers();
        foreach (SpriteRenderer srend in spriteRenderers) {
            if (srend.gameObject == this.gameObject) {
                srend.sortingOrder = sOrd;
            } else if (srend.gameObject.name == "back") {
                srend.sortingOrder = sOrd + 2;
            } else {
                srend.sortingOrder = sOrd + 1;
            }
        }
    }

    // Overridden by the card class of each game
    virtual public void OnMouseUpAsButton() {
        print(name);
    }

    // True if the ranks are one apart. With wrap, Ace and King are neighbours too.
    public bool AdjacentTo(Card otherCard, bool wrap = true) {
        if (!faceUp || !otherCard.faceUp) return false;

        if (Mathf.Abs(rank - otherCard.rank) == 1) return true;

        if (wrap) {
            if (rank == 1 && otherCard.rank == 13) return true;
            if (rank == 13 && otherCard.rank == 1) return true;
        }
        return false;
    }
}
