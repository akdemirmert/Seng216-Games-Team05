# Space SHMUP (Textbook Chapters 31 & 32)

Group 5 · SENG 216 · Unity 6000.6.9f1 (Built-in render pipeline, old Input Manager)

The Space SHMUP prototype from Part III of *Introduction to Game Design, Prototyping, and Development* (3rd ed.),
Chapters 31 and 32, built with the chapters' starter UnityPackage (ship models by Peter Burroughs).

## Play
- Windows build: `Builds/Windows/Space SHMUP.exe` (3:4 portrait window, 768 x 1024).
- Unity: open this folder in Unity Hub, open `Assets/__Scene_0.unity`, press Play.

Controls: arrow keys / WASD to fly, hold Space to fire.

## What is in it
- **Chapter 31:** the Hero ship with its rotating Shield, the reusable BoundsCheck component, Enemy_0 spawning at
  random, layers and the layer collision matrix, shield damage, game restart, and shooting.
- **Chapter 32:** Enemy_0–Enemy_4 (sine wave, sine-eased lerp with an AnimationCurve loop, Bézier swoop, and the
  shielded Enemy_4 built from EnemyShields), WeaponDefinitions with blaster and spread guns on five hardpoints fired
  through a delegate event, damage with red blinking, PowerUps (B, S, O) dropped by destroyed enemies, the tuned
  spawn and drop chances, script execution order (Main -75, Hero -50), and the scrolling parallax starfield.
- **Polish (not in the chapters):** a small HUD with score, high score, shield pips, the current weapon and a
  "GAME OVER" line while the scene restarts (`Assets/__Scripts/Polish/HUD.cs`; the only hook is one line in
  `Main.SHIP_DESTROYED`).

## Project layout
- `Assets/__Scripts` – the game scripts; `Assets/__Scripts/Polish` – HUD and an automatic play-test
  (`AutoTest.cs`, only active when the build is started with `-autotest <folder>`).
- `Assets/_Prefabs`, `Assets/_Materials`, `Assets/__Scene_0.unity`.
- `Assets/Editor/SHMUPBuilder.cs` – rebuilds the scene, prefabs and project settings (menu *Space SHMUP*).
