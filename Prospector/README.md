# Prospector Solitaire (Textbook Chapters 33 & 34)

Group 5 · SENG 216 · Unity 6000.6.9f1 (Built-in render pipeline, old Input Manager)

The Prospector Solitaire prototype from Part III of *Introduction to Game Design, Prototyping, and Development*
(3rd ed.), Chapters 33 and 34, built with the chapters' starter UnityPackage.

## Play
- Windows build: `Builds/Windows/Prospector Solitaire.exe` (4:3 window, 1024 x 768).
- Unity: open this folder in Unity Hub, open `Assets/__Prospector_Scene_0.unity`, press Play with a 4:3 Game pane.

Click a face-up card of the mine that is one rank above or below the target card (Ace and King are neighbours too), or
click the draw pile for a new target card. Clear the mine to win the round. Every card in a row without drawing is worth
one point more than the one before; the score carries over to the next round until a round is lost.

## What is in it
- **Chapter 33:** the deck built from sprites with JSON_Deck and the CardSprites ScriptableObject (decorators, pips,
  faces, backs), shuffling, the mine laid out from JSON_Layout, sorting layers, draw pile, target card and discard pile,
  matching with Ace-King wrap, cards turning face up when they are uncovered.
- **Chapter 34:** win and loss of a round with a pause before the next one, run scoring and high score (ScoreManager),
  the background, FloatingScores moved along Bézier curves by the reusable BezierMover and chained with a UnityEvent and
  a delegate event, the ScoreBoard, and the round result and high score texts in TextMeshPro.

## Project layout
- `Assets/__Scripts` – the game scripts; `Assets/__Scripts/Test/AutoTest.cs` – an automatic play-test, only active when
  the build is started with `-autotest <folder>`.
- `Assets/_Sprites`, `Assets/_Prefabs`, `Assets/Resources` (JSON files), `Assets/CardSprites.asset`,
  `Assets/__Prospector_Scene_0.unity`.
- `Assets/Editor/ProspectorBuilder.cs` – rebuilds the import settings, prefabs, scene and project settings (menu
  *Prospector*).

## Credits
Starter package and `Utils.cs`: the textbook (book.prototools.net). Card faces: Vector Playing Cards 3.2,
© Chris Aguilar, LGPL 3.0. Background, prospector and card backs: Jimmy Tovar.
