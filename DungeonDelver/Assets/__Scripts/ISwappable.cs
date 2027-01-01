using UnityEngine;

// Anything that TileSwapManager can put in the place of a tile.
public interface ISwappable {
    GameObject guaranteedDrop { get; set; }
    int tileNum { get; }
    void Init( int fromTileNum, int tileX, int tileY );
}
