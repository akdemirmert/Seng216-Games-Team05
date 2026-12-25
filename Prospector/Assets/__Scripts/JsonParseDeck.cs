using System.Collections.Generic;
using UnityEngine;

// One decorator or pip on a card, as written in JSON_Deck
[System.Serializable]
public class JsonPip {
    public string  type = "pip";   // "pip", "letter" or "suit"
    public Vector3 loc;            // position on the card
    public bool    flip = false;   // true turns the sprite upside down
    public float   scale = 1;
}

// How the front of one rank is laid out
[System.Serializable]
public class JsonCard {
    public int           rank;     // 1 (Ace) to 13 (King)
    public string        face;     // base name of the face sprite, empty for ranks 1 to 10
    public List<JsonPip> pips = new List<JsonPip>();
}

// The whole JSON_Deck file
[System.Serializable]
public class JsonDeck {
    public List<JsonPip>  decorators = new List<JsonPip>();
    public List<JsonCard> cards = new List<JsonCard>();
}

// Reads JSON_Deck and hands its card definitions out to the other classes
public class JsonParseDeck : MonoBehaviour {
    private static JsonParseDeck S { get; set; }

    [Header("Inscribed")]
    public TextAsset jsonDeckFile;

    [Header("Dynamic")]
    public JsonDeck  deck;

    void Awake() {
        if (S != null) {
            Debug.LogError("JsonParseDeck.S can't be set a second time!");
            return;
        }
        S = this;
        deck = JsonUtility.FromJson<JsonDeck>(jsonDeckFile.text);
    }

    // The rank and suit shown in two corners of every card
    static public List<JsonPip> DECORATORS {
        get { return S.deck.decorators; }
    }

    // The definition for a rank from 1 to 13, or null for any other number
    static public JsonCard GET_CARD_DEF(int rank) {
        if (rank < 1 || rank > S.deck.cards.Count) {
            Debug.LogWarning("Illegal card rank: " + rank);
            return null;
        }
        return S.deck.cards[rank - 1];
    }
}
