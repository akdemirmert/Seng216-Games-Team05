# Dungeon Delver (Textbook Chapters 35 & 36)

Group 5 · SENG 216 · Unity 6000.6.9f1 (Built-in render pipeline, old Input Manager)

The Dungeon Delver prototype from Part III of *Introduction to Game Design, Prototyping, and Development* (3rd ed.),
Chapters 35 and 36, built with the chapters' starter UnityPackage.

## Play

Run `Builds/Windows/Dungeon Delver.exe` (a 16:9 window of 1280 x 720 that can be resized), or open this folder in Unity Hub,
open `Assets/__Scene_Dungeon.unity` and press Play with a 16:9 Game pane.

| Key | |
|---|---|
| Arrow keys or WASD | walk |
| Z | strike with the sword |
| X | use the Grappler, once it is found |

Dray explores the Hat dungeon. Doors with a lock cost a key; keys lie in the rooms or are dropped by a Skeletos.
The Grappler lies in a room on the right side. It pulls Dray over the red lava to a wall, pulls items to Dray and hurts
enemies a little. Ending a pull on lava costs two points of health and puts Dray back into the door they came from.

## What is in it

Chapter 35 reads the dungeon from text files of hexadecimal tile numbers and shows it with Unity Tilemaps; a second Tilemap holds
the collisions. It adds Dray with walking and attack animations and a sword, the Skeletos enemy, InRoom and GridMove shared
through the IFacingMover interface, and walking from room to room with a camera that follows.

Chapter 36 places doors, enemies and items with TileSwaps and adds locked doors and keys (IKeyMaster), the health and key panel,
damage, knockback and invincibility, item drops, the Hat dungeon, and the Grappler behind the IGadget interface with its own
Tilemap of GrapTiles.

As in the book, the game goes on when Dray's health reaches zero. To play the Eagle dungeon, put `DelverLevel_Eagle` into the
Map Info component of Grid and set Dray to (24, 5.5) and Main Camera to (24, 5.5, -10).

## Project layout

The game scripts are in `Assets/__Scripts`; `ProtoTools` and `Spiker.cs` there come with the starter package. `Assets/Resources`
holds the dungeon texts, the tile pictures and the Tiles made from them. The scene is `Assets/__Scene_Dungeon.unity`, next to the
folders for the art, animations, palettes and prefabs. `Assets/Editor/DelverBuilder.cs` rebuilds the layers, tiles, animations,
prefabs, scene and project settings (menu *Dungeon Delver*).

## Credits
Starter package and `ProtoTools`: the textbook (book.prototools.net). Art: Andrew Dennis, image cleanup by Michael Jeffries.
Font: Octavius by Jack Oatley, free to use.
