using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Reads the text files that describe the dungeon: which tile lies where, and how each kind of tile collides.
// Its Start() runs before TilemapManager.Start() (Script Execution Order -50).
public class MapInfo : MonoBehaviour {
    static public int W { get; private set; }
    static public int H { get; private set; }
    static public int[,] MAP { get; private set; }
    static public Vector3 OFFSET = new Vector3( 0.5f, 0.5f, 0 );   // from the corner of a tile to its center
    static public string COLLISIONS { get; private set; }
    static public string GRAP_TILES { get; private set; }

    [Header( "Inscribed" )]
    public TextAsset delverLevel;
    public TextAsset delverCollisions;
    public TextAsset delverGrapTiles;

    void Start() {
        LoadMap();

        // One character for each of the 256 tiles in DelverTiles
        COLLISIONS = Utils.RemoveLineEndings( delverCollisions.text );
        Debug.Log( "COLLISIONS contains " + COLLISIONS.Length + " chars" );
        GRAP_TILES = Utils.RemoveLineEndings( delverGrapTiles.text );
        Debug.Log( "GRAP_TILES contains " + GRAP_TILES.Length + " chars" );
    }

    /// <summary>
    /// Fills MAP from the delverLevel TextAsset: rows of two-digit hex numbers, ".." stands for 00.
    /// </summary>
    void LoadMap() {
        string[] lines = delverLevel.text.Split( '\n' );
        H = lines.Length;
        string[] tileNums = lines[0].Trim().Split( ' ' );
        W = tileNums.Length;

        MAP = new int[W, H];
        for ( int j = 0; j < H; j++ ) {
            tileNums = lines[j].Trim().Split( ' ' );
            for ( int i = 0; i < W; i++ ) {
                if ( tileNums[i] == ".." ) {
                    MAP[i, j] = 0;
                } else {
                    MAP[i, j] = int.Parse( tileNums[i], NumberStyles.HexNumber );
                }
            }
        }

        TileSwapManager.SWAP_TILES( MAP );

        Debug.Log( "Map size: " + W + " wide by " + H + " high" );
    }

    /// <summary>The area of the Tilemaps that the map covers.</summary>
    public static BoundsInt GET_MAP_BOUNDS() {
        return new BoundsInt( 0, 0, 0, W, H, 1 );
    }

    /// <summary>The number of the tile at a world position.</summary>
    public static int GET_MAP_AT_VECTOR2( Vector2 pos ) {
        Vector2Int posInt = Vector2Int.FloorToInt( pos );
        return MAP[posInt.x, posInt.y];
    }

    /// <summary>True if Dray can't stay on the tile at pos (lava, marked U in DelverGrapTiles).</summary>
    public static bool UNSAFE_TILE_AT_VECTOR2( Vector2 pos ) {
        int tileNum = GET_MAP_AT_VECTOR2( pos );
        return ( GRAP_TILES[tileNum] == 'U' );
    }
}
