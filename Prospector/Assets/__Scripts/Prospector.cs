using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Runs a round of Prospector Solitaire: lays the cards out, handles clicks and notices the end of the round
[RequireComponent(typeof(Deck))]
[RequireComponent(typeof(JsonParseLayout))]
public class Prospector : MonoBehaviour {
    private static Prospector S;

    [Header("Inscribed")]
    public float                roundDelay = 2f;   // seconds between the end of a round and the next one

    [Header("Dynamic")]
    public List<CardProspector> drawPile;
    public List<CardProspector> discardPile;
    public List<CardProspector> mine;
    public CardProspector       target;

    private Transform  layoutAnchor;
    private Deck       deck;
    private JsonLayout jsonLayout;
    private bool       roundOver = false;          // clicks no longer count while the next round is on its way

    // Finds the card of a slot id
    private Dictionary<int, CardProspector> mineIdToCardDict;

    void Start() {
        if (S != null) Debug.LogError("Attempted to set S more than once!");
        S = this;

        jsonLayout = GetComponent<JsonParseLayout>().layout;

        deck = GetComponent<Deck>();
        deck.InitDeck();
        Deck.Shuffle(ref deck.cards);

        drawPile = ConvertCardsToCardProspectors(deck.cards);

        LayoutMine();
        MoveToTarget(Draw());
        UpdateDrawPile();
    }

    // Works because PrefabCard carries a CardProspector and not a plain Card
    List<CardProspector> ConvertCardsToCardProspectors(List<Card> listCard) {
        List<CardProspector> listCP = new List<CardProspector>();
        foreach (Card card in listCard) {
            listCP.Add(card as CardProspector);
        }
        return listCP;
    }

    // Takes the top card off the drawPile, which must not be empty
    CardProspector Draw() {
        CardProspector cp = drawPile[0];
        drawPile.RemoveAt(0);
        return cp;
    }

    // Deals the 28 cards of the mine
    void LayoutMine() {
        if (layoutAnchor == null) {
            GameObject tGO = new GameObject("_LayoutAnchor");
            layoutAnchor = tGO.transform;
        }

        mineIdToCardDict = new Dictionary<int, CardProspector>();

        foreach (JsonLayoutSlot slot in jsonLayout.slots) {
            CardProspector cp = Draw();
            cp.faceUp = slot.faceUp;
            cp.transform.SetParent(layoutAnchor);

            // The row number at the end of the layer name brings the upper rows closer to the camera
            int z = int.Parse(slot.layer[slot.layer.Length - 1].ToString());
            cp.SetLocalPos(new Vector3(
                jsonLayout.multiplier.x * slot.x,
                jsonLayout.multiplier.y * slot.y,
                -z));

            cp.layoutID = slot.id;
            cp.layoutSlot = slot;
            cp.state = eCardState.mine;
            cp.SetSpriteSortingLayer(slot.layer);

            mine.Add(cp);
            mineIdToCardDict.Add(slot.id, cp);
        }
    }

    // Puts a card face up on the discardPile
    void MoveToDiscard(CardProspector cp) {
        cp.state = eCardState.discard;
        discardPile.Add(cp);
        cp.transform.SetParent(layoutAnchor);

        cp.SetLocalPos(new Vector3(
            jsonLayout.multiplier.x * jsonLayout.discardPile.x,
            jsonLayout.multiplier.y * jsonLayout.discardPile.y,
            0));
        cp.faceUp = true;

        // Each card uses three sorting orders, a newer card lies above the older ones
        cp.SetSpriteSortingLayer(jsonLayout.discardPile.layer);
        cp.SetSortingOrder(-200 + (discardPile.Count * 3));
    }

    // Makes cp the new target card. It lies at the place of the discardPile but in a sorting layer above it.
    void MoveToTarget(CardProspector cp) {
        if (target != null) MoveToDiscard(target);

        MoveToDiscard(cp);

        target = cp;
        cp.state = eCardState.target;
        cp.SetSpriteSortingLayer("Target");
        cp.SetSortingOrder(0);
    }

    // Fans the drawPile out so that the player sees how many cards are left
    void UpdateDrawPile() {
        for (int i = 0; i < drawPile.Count; i++) {
            CardProspector cp = drawPile[i];
            cp.transform.SetParent(layoutAnchor);

            Vector3 cpPos = new Vector3();
            cpPos.x = jsonLayout.multiplier.x * jsonLayout.drawPile.x;
            cpPos.x += jsonLayout.drawPile.xStagger * i;
            cpPos.y = jsonLayout.multiplier.y * jsonLayout.drawPile.y;
            cpPos.z = 0.1f * i;
            cp.SetLocalPos(cpPos);

            cp.faceUp = false;
            cp.state = eCardState.drawpile;
            cp.SetSpriteSortingLayer(jsonLayout.drawPile.layer);
            cp.SetSortingOrder(-10 * i);
        }
    }

    // A mine card is face up as soon as none of the cards that lay on it is in the mine any more
    public void SetMineFaceUps() {
        foreach (CardProspector cp in mine) {
            bool faceUp = true;
            foreach (int coverID in cp.layoutSlot.hiddenBy) {
                CardProspector coverCP = mineIdToCardDict[coverID];
                if (coverCP == null || coverCP.state == eCardState.mine) {
                    faceUp = false;
                }
            }
            cp.faceUp = faceUp;
        }
    }

    // Won: the mine is empty. Lost: nothing left to draw and no card of the mine fits.
    void CheckForGameOver() {
        if (mine.Count == 0) {
            GameOver(true);
            return;
        }

        if (drawPile.Count > 0) return;

        foreach (CardProspector cp in mine) {
            if (target.AdjacentTo(cp)) return;
        }

        GameOver(false);
    }

    void GameOver(bool won) {
        roundOver = true;
        if (won) {
            ScoreManager.TALLY(eScoreEvent.gameWin);
        } else {
            ScoreManager.TALLY(eScoreEvent.gameLoss);
        }

        // Has to be null again before the scene is reloaded
        CardSpritesSO.RESET();

        // Leaves the last score time to fly to the ScoreBoard
        Invoke("ReloadLevel", roundDelay);

        UITextManager.GAME_OVER_UI(won);
    }

    void ReloadLevel() {
        SceneManager.LoadScene("__Prospector_Scene_0");
    }

    // Called by every card that is clicked
    static public void CARD_CLICKED(CardProspector cp) {
        if (S.roundOver) return;

        switch (cp.state) {
            case eCardState.target:
                break;   // nothing happens

            case eCardState.drawpile:
                // Any card of the pile draws the top one
                S.MoveToTarget(S.Draw());
                S.UpdateDrawPile();
                ScoreManager.TALLY(eScoreEvent.draw);
                break;

            case eCardState.mine:
                bool validMatch = true;
                if (!cp.faceUp) validMatch = false;
                if (!cp.AdjacentTo(S.target)) validMatch = false;

                if (validMatch) {
                    S.mine.Remove(cp);
                    S.MoveToTarget(cp);
                    S.SetMineFaceUps();
                    ScoreManager.TALLY(eScoreEvent.mine);
                }
                break;
        }

        S.CheckForGameOver();
    }
}
