using System.Collections.Generic;
using UnityEngine;

// The whole JSON_Layout file
[System.Serializable]
public class JsonLayout {
    public Vector2              multiplier;      // spacing of the grid that x and y count in
    public List<JsonLayoutSlot> slots;
    public JsonLayoutPile       drawPile, discardPile;
}

// One place for a card in the mine
[System.Serializable]
public class JsonLayoutSlot : ISerializationCallbackReceiver {
    public int    id;
    public int    x;
    public int    y;
    public bool   faceUp;
    public string layer;                         // sorting layer, "Row0" to "Row3"
    public string hiddenByString;                // e.g. "3,4"

    [System.NonSerialized]
    public List<int> hiddenBy;                   // the same as numbers: ids of the slots that lie on this one

    // Called by JsonUtility as soon as the slot has been read
    public void OnAfterDeserialize() {
        hiddenBy = new List<int>();
        if (hiddenByString.Length == 0) return;

        foreach (string bit in hiddenByString.Split(',')) {
            hiddenBy.Add(int.Parse(bit));
        }
    }

    // Required by the interface, nothing to do here
    public void OnBeforeSerialize() { }
}

// Place of the draw pile or the discard pile
[System.Serializable]
public class JsonLayoutPile {
    public int    x, y;
    public string layer;
    public float  xStagger;                      // fans the draw pile out to the side
}

// Reads JSON_Layout
public class JsonParseLayout : MonoBehaviour {
    public static JsonParseLayout S { get; private set; }

    [Header("Inscribed")]
    public TextAsset jsonLayoutFile;

    [Header("Dynamic")]
    public JsonLayout layout;

    void Awake() {
        layout = JsonUtility.FromJson<JsonLayout>(jsonLayoutFile.text);
        S = this;
    }
}
