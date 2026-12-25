using System.Collections.Generic;
using UnityEngine;

// The places a card can be in
public enum eCardState { drawpile, mine, target, discard }

// A Card with the extra information that Prospector needs
public class CardProspector : Card {
    [Header("Dynamic: CardProspector")]
    public eCardState           state = eCardState.drawpile;
    public List<CardProspector> hiddenBy = new List<CardProspector>();   // cards that keep this one face down
    public int                  layoutID;                                // id of its slot, only for mine cards
    public JsonLayoutSlot       layoutSlot;

    // Prospector decides what a click does
    override public void OnMouseUpAsButton() {
        Prospector.CARD_CLICKED(this);
    }
}
