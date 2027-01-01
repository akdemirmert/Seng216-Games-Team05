using UnityEngine;

// Anything that faces one of four directions (0 right, 1 up, 2 left, 3 down), moves that way and knows its room.
public interface IFacingMover {
    int GetFacing();
    float GetSpeed();
    bool moving { get; }
    float gridMult { get; }
    bool isInRoom { get; }
    Vector2 roomNum { get; set; }
    Vector2 posInRoom { get; set; }
    Vector2 GetGridPosInRoom( float mult = -1 );
}
