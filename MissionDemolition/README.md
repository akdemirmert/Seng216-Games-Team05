# Mission Demolition

**SENG 216 – Introduction to Game Design and Development · Group 5**

Mert AKDEMİR · Mehmet BELEN · Cem ÇİFTÇİ · Ahmet Buğra KARA · Derviş Can TAM

The physics-game chapter's prototype, *Mission Demolition* (*Introduction to Game Design, Prototyping, and
Development*, J. G. Bond), made in Unity 6.6: a slingshot game inspired by Angry Birds and the catapult games before
it. It covers the chapter's topics: physics, collisions, mouse interaction, levels and game state management.

## Running the game

* **Windows build:** run `Windows Build/MissionDemolition.exe`, or double-click `Play Mission Demolition.bat`.
* **Unity project:** in Unity Hub choose **Add ▸ Add project from disk**, select the unzipped
  `GROUP05_MissionDemolition` folder and open it with **Unity 6000.6.9f1**. Open `Assets/__Scenes/_Scene_0.unity`
  and press **Play**.

## How to play

* Move the mouse over the slingshot: its launch point lights up.
* **Press on the slingshot, drag back and release.** The projectile flies the opposite way, faster the further you
  pulled. The camera follows it, and a line shows its path until the next shot.
* Knock the castle down and get a projectile into the **green goal** inside it. The goal turns solid green and two
  seconds later the next level starts. There are 4 levels (castles); after the last one the game starts again at
  level 1.
* The top left shows the level and the shots taken in it. The button in the top right switches the camera between
  the slingshot, the castle and both.

## How it covers the chapter

| Topic | Where |
|---|---|
| Physics | Rigidbodies for the projectile and every wall and slab; castle parts start asleep (`RigidbodySleep`) and fall apart when hit. |
| Collisions | Projectiles knock walls and slabs over; the goal is a trigger collider (`Goal.OnTriggerEnter`). |
| Mouse interaction | `Slingshot`: `OnMouseEnter` / `OnMouseExit` / `OnMouseDown`, then dragging (limited to the slingshot's SphereCollider radius) and release. |
| Levels | `MissionDemolition.castles`: one castle prefab per level, built at `castlePos`. |
| Game state management | `MissionDemolition`: the `GameMode` (idle / playing / levelEnd), the level and shot counts, the UI, the next level after the goal, and the camera views. |

## Project layout

* `Assets/__Scenes/_Scene_0.unity` – the scene.
* `Assets/__Scripts` – `Slingshot`, `FollowCam`, `ProjectileLine`, `Goal`, `MissionDemolition`, `RigidbodySleep`,
  `Cloud`, `CloudCrafter`. `AutoTest` is only for testing: it does nothing unless the game is started with
  `-autotest <folder>`.
* `Assets/_Prefabs` – `Projectile`, `Wall`, `Slab`, `Goal`, `Cloud`, `CloudSphere`, `Castle_0` … `Castle_3`.
* `Assets/_Materials` – the materials.
* `Assets/Editor/MDBuilder.cs` – the menu **Mission Demolition ▸ Build Everything / Build Windows Player** sets up the
  prefabs and the scene from code and builds the player (`Builds/Windows`). It is not needed to play.
