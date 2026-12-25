using System.Collections.Generic;
using UnityEngine;

// Builds and shuffles a 52-card deck. Knows nothing about the rules of a particular game.
[RequireComponent(typeof(JsonParseDeck))]
public class Deck : MonoBehaviour {
    [Header("Inscribed")]
    public CardSpritesSO cardSprites;
    public GameObject    prefabCard;
    public GameObject    prefabSprite;
    public bool          startFaceUp = true;

    [Header("Dynamic")]
    public Transform     deckAnchor;
    public List<Card>    cards;

    private JsonParseDeck jsonDeck;

    // The Card class builds itself from copies of this
    static public GameObject SPRITE_PREFAB { get; private set; }

    // Called by Prospector.Start()
    public void InitDeck() {
        SPRITE_PREFAB = prefabSprite;
        cardSprites.Init();
        jsonDeck = GetComponent<JsonParseDeck>();

        // Parent for all cards in the Hierarchy
        if (GameObject.Find("_Deck") == null) {
            GameObject anchorGO = new GameObject("_Deck");
            deckAnchor = anchorGO.transform;
        }

        MakeCards();
    }

    // All 52 cards, in a grid of one row per suit
    void MakeCards() {
        cards = new List<Card>();

        string suits = "CDHS";
        for (int i = 0; i < 4; i++) {
            for (int j = 1; j <= 13; j++) {
                Card c = MakeCard(suits[i], j);
                cards.Add(c);
                c.transform.position = new Vector3((j - 7) * 3, (i - 1.5f) * 4, 0);
            }
        }
    }

    Card MakeCard(char suit, int rank) {
        GameObject go = Instantiate<GameObject>(prefabCard, deckAnchor);
        Card card = go.GetComponent<Card>();
        card.Init(suit, rank, startFaceUp);
        return card;
    }

    // Moves random cards one by one to a new List, then swaps the Lists
    static public void Shuffle(ref List<Card> refCards) {
        List<Card> tCards = new List<Card>();

        while (refCards.Count > 0) {
            int ndx = Random.Range(0, refCards.Count);
            tCards.Add(refCards[ndx]);
            refCards.RemoveAt(ndx);
        }

        refCards = tCards;
    }
}
