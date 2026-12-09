# 1. Introduction and Framework

## 1.1 Purpose and scope

This report analyses Apple Picker from Part III of our textbook (Bond, 2023), which we built as a playable prototype in Unity, through the Layered Tetrad. The textbook's author published the course slides and the first edition as Jeremy Gibson, so we cite the slides as Gibson and the third edition as Bond. We ran no playtests with outside players, so how the game feels to others is our reading, not a test result.

## 1.2 Framework: the Layered Tetrad

The course slides call the Layered Tetrad "the framework of this class" (Gibson, n.d., "The Layered Tetrad"). It takes the four elements of Schell's Elemental Tetrad from the Chapter 2 presentation, mechanics, aesthetics, narrative and technology (Gibson, n.d., "Game Analysis Frameworks"), and looks at each of them in three layers (Figure 1.1). The **inscribed** layer is the game as the developers encoded it, the **dynamic** layer is the game during play, and the **cultural** layer is the game's relationship with society. Control moves from the developers to the players and society as the layers move outward. In this framework *aesthetics* means what the senses perceive, not emotions.

![Figure 1.1. The Layered Tetrad: three layers (inscribed, dynamic, cultural) crossed with four elements (mechanics, aesthetics, narrative, technology), with agency shifting from the developers to the players and society. Adapted from Gibson (n.d., "The Layered Tetrad").](figures/fig1_layered_tetrad.png)

# 2. Apple Picker (Textbook Part III)

## 2.1 Concept, origin and engine

Apple Picker is the first prototype tutorial in Part III of the textbook (Bond, 2023, Chapter 29). A tree moves along the top of the screen and drops apples, and the player moves a stack of three baskets with the mouse to catch them. Each catch scores 100 points, each miss costs a basket, and losing the last basket restarts the game (Figure 2.1).

The author's slides introduce the game as based on Activision's *Kaboom!* (Gibson, 2014). In that 1981 Atari 2600 game, a Mad Bomber drops bombs while the player turns a paddle controller to move three stacked water buckets beneath them, and a missed bomb sets off every bomb on screen and costs a bucket (Activision, 1981). Apple Picker keeps only this core, which we think is the right scope for a first prototype.

We built it in **Unity 6.3 LTS** (6000.3.26f1), a Long Term Support release, with C# and the Universal 3D template, which uses the Universal Render Pipeline (URP). Unity is the textbook's reference engine, so the book's steps and code carry over, with a few changes from the Unity 2020.3 LTS it targets (Section 2.6).

![Figure 2.1. Apple Picker play-field with the script defaults: the AppleTree patrols between its left and right edges and drops apples, three stacked baskets follow the mouse, the score and high score are shown at the top, and apples that pass the miss line (y = -20) count as missed.](figures/fig2_applepicker_scene.png)

## 2.2 Inscribed layer

In a digital game the code can be seen as the inscription of the rules (Gibson, n.d., "The Inscribed Layer"), so Table 2.1 gives our scripts' values, with our scene's tuned values in brackets. We took these from two third-edition student projects on GitHub because we could not confirm the textbook's own.

Table 2.1. Inscribed mechanics of Apple Picker

| Inscribed mechanic | Apple Picker | Values in the scripts |
|---|---|---|
| Player interaction pattern | Single-player, one player against the game; the baskets are the avatar | No opponent |
| Objective | Endless score attack with no winning state; short term, catch the next apple; mid term, keep the baskets; long term, beat the high score | High score starts at 1,000, saved in PlayerPrefs under "HighScore" |
| Rules: tree | Moves sideways, turns at its edges and at random, drops apples | `speed` 1 (10) units per second; `leftAndRightEdge` 10 (24); `changeDirChance` 0.1 (0.02) per FixedUpdate; first drop after 2 s, then one every `appleDropDelay` 1 (0.5) s |
| Rules: catch | Baskets follow the mouse's x every frame; a basket that touches an apple destroys it | 100 points per catch |
| Rules: miss and game over | A miss destroys every apple on screen and the top basket; after the last basket, the scene reloads with the score at 0 and the high score kept | Miss line `Apple.bottomY` = -20; scene `__Scene_0` |
| Resources | Baskets (avatar and lives), score and high score, short-lived apples | `numBaskets` = 3, at y = -14, -12 and -10 |
| Boundaries | One fixed screen and one run, no time limit; only the high score crosses the magic circle | Orthographic camera of size 16, view y = ±16 |

The **core mechanics** are the tree's semi-random patrol (the challenge), horizontal mouse movement (the only verb) and physics-based catching (every immediate outcome), which together make a loop that lasts seconds. Two rules have effects that are easy to miss. A catch is any contact with any face of a basket, even a graze on its side. And because the three baskets move together in one column, the stack adds time rather than width, since an apple that passes beside the top basket can still be caught in the fraction of a second (about 0.3 s) before it falls past the bottom one.

**Aesthetics.** The prototype uses placeholder primitives (a brown trunk, a green canopy, red apples and flat yellow baskets) on dark blue, in colours we chose, with white score text and no sound, so nothing alerts the player to a catch or a miss. This follows the course's advice to focus on the mechanics in digital prototypes (Gibson, n.d., "Acting Like a Designer").

**Narrative.** The narrative is a premise only. A tree drops apples and the player gathers them, which explains the rules without instructions. *Kaboom!* had a Mad Bomber whose face reacted to the player (Activision, 1981), and Apple Picker turns him into an expressionless tree, so the only character is the player's avatar, three yellow boxes with no name or face.

**Technology.** The game is a Unity scene with six C# scripts, Rigidbodies, colliders, layers, prefabs, TextMeshPro, PlayerPrefs and the Input System. The random turns run in `FixedUpdate()`, which Unity calls 50 times per second by default, so they are equally frequent on any computer (Unity Technologies, n.d.-d). `DropApple()` reads `appleDropDelay` again before every drop, so the delay can change during play, which makes it the natural hook for a difficulty ramp.

## 2.3 Dynamic layer

**Mechanics.** The only procedure is moving the mouse, which means watching the tree, predicting where apples will land and placing the stack. Apples fall straight down, so each landing point is fixed at the drop, and one strategy, catching the lowest apple first, is close to optimal. That makes the game a dexterity test rather than what Sid Meier calls a series of interesting decisions (as cited in Gibson, n.d., "Design Goals"). Emergent behaviour comes from the tree's random walk and the drop delay. With the defaults the tree turns about five times per second (0.1 × 50) while moving 1 unit per second, and hovers near the centre. With the tuned values it turns about once per second and sweeps the screen, and consecutive apples can land up to 5 units apart (10 units per second × 0.5 s), more than a basket's 4-unit width. The outcome is incremental (100 points per catch, one basket per miss) and final, since the third miss always ends the run and the only success is a new high score.

**Meaningful play.** Play is meaningful when actions are discernible and integrated (Gibson, n.d., "The Dynamic Layer"). Catches are both, since the apple vanishes and the score rises by 100. Misses shorten the run, but without sound or animation they show only as absences, and they register at y = -20, a moment after the apple has left the screen at y = -16.

**Aesthetics, narrative and technology in play.** There are no procedural aesthetics, but the play environment matters. The camera fixes the visible height, not the width, so about ±28.4 units are visible at 16:9 but only about ±21.3 at 4:3, where the tuned tree almost disappears at each turn. The only narrative in play is the arc of a run, from three baskets to none, and only its length changes. In technology terms, the fixed-rate random turns keep the dynamics the same on fast and slow computers.

**Flow and balance.** The course defines single-player balance as difficulty that suits the player and changes gradually (Gibson, n.d., "Math and Game Balance"), but Apple Picker's difficulty stays fixed as the player improves, so we expect practised players to drift towards boredom. Dynamics like this can only be confirmed by playtesting (Gibson, n.d., "Game Analysis Frameworks"), so the prediction needs other players.

## 2.4 Cultural layer

Apple Picker's cultural layer is thin. The cultural layer also covers society's effect on a game (Gibson, n.d., "The Cultural Layer"), and Apple Picker exists because of *Kaboom!*, as a deliberate simplification of a 1981 game. It is also a teaching prototype that opens the tutorial part of the textbook, and student versions are common in public code repositories. Changes that alter its inscribed rules act like mods, in which players repurpose a game with their own mechanics (Gibson, n.d., "The Cultural Layer"). On the designer's responsibility, it respects players' time, with short runs, no monetisation and no data beyond a local high score.

## 2.5 Summary of the analysis

Table 2.2 condenses Sections 2.2 to 2.4 into the twelve cells of the Layered Tetrad.

Table 2.2. Apple Picker in the Layered Tetrad

| Element | Inscribed | Dynamic | Cultural |
|---|---|---|---|
| Mechanics | Single player against the game; catch apples; three baskets as lives; tuning values | One procedure; one near-optimal strategy; random-walk emergence; every run ends, and success is a new high score | Student versions and mods; score comparison |
| Aesthetics | Coloured primitives, white text, no sound | No procedural aesthetics; screen shape decides how much of the patrol is visible | Minimal |
| Narrative | Premise only; no character | The arc of a run, from three baskets to none | A *Kaboom!* homage and a first tutorial |
| Technology | Unity 6.3 LTS, C#, physics, prefabs, TextMeshPro, PlayerPrefs, Input System | Fixed-rate random turns; collision events | Game code reused for teaching |

## 2.6 Development process: from concept to playable prototype in Unity

Our process follows the course's iterative cycle of analysis, design, implementation, testing and iteration (Gibson, n.d., "Acting Like a Designer"), shown in Figure 2.2. Every press of Play is a first-circle playtest (Gibson, n.d., "Game Testing"), so each step in Table 2.3 ends with a checkpoint.

![Figure 2.2. Development pipeline from concept to playable prototype in Unity, with a tuning loop and a design-iteration loop. The step numbers in the boxes refer to Table 2.3. Phases and iteration loop adapted from Gibson (n.d., "Acting Like a Designer").](figures/fig4_unity_dev_pipeline.png)

Table 2.3. Fourteen steps from concept to playable prototype

| Step | Work in Unity | Playtest checkpoint |
|---|---|---|
| 1. Analyse and design | Prior art (*Kaboom!*), action lists, flowcharts and a screen sketch on paper | Someone else can explain the game from the action lists |
| 2. Create the project | Unity 6.3 LTS, Universal 3D template (Unity Technologies, n.d.-a) | The sample scene opens without errors |
| 3. Folders and scene | `__Scripts`, `_Materials`, `_Prefabs`; scene `__Scene_0` | The scene name matches `ApplePicker.cs` |
| 4. Camera | Orthographic, Size 16, dark blue background | The view spans y = ±16 |
| 5. Placeholder art and prefabs | Tree, Apple and Basket from primitives with Rigidbodies; URP materials | An Apple falls; the tree and basket stay still |
| 6. AppleTree movement | `AppleTree.cs`: movement, edge turns, random turns | The tree turns at x = ±10 |
| 7. Dropping apples | `DropApple()` through `Invoke`, first after 2 s | Apples appear but hit the tree and each other |
| 8. Tag, layers and collision matrix | Tag Apple; three layers; AppleTree × Apple and Apple × Apple unticked | Apples fall through the canopy and past each other |
| 9. Game manager | `ApplePicker.cs` creates `numBaskets` baskets | Three baskets at y = -14, -12 and -10 |
| 10. Score and high-score UI | TextMeshPro texts ScoreCounter and HighScore | "0" and "High Score: 1,000" appear |
| 11. Basket | `Basket.cs` follows the mouse; `OnCollisionEnter` scores a catch | A catch adds 100 points |
| 12. Misses and restart | `Apple.cs` reports misses; `AppleMissed()` removes a basket and reloads the scene | The third miss reloads; the high score is kept |
| 13. Playtest and tune | Table 2.1's bracketed values, tested in the first circle so far | The tree sweeps the screen; runs end through misses, not boredom |
| 14. Build | Windows build through File > Build Profiles, zipped (Unity Technologies, n.d.-b) | Runs without the Unity editor |

**Unity 6 changes.** Besides TextMeshPro, URP materials and Build Profiles (Table 2.3), the main change is input. A new Unity 6.3 project uses the Input System package, where the book's `Input.mousePosition` throws an `InvalidOperationException` every frame, so our `Basket.cs` reads `Mouse.current.position.ReadValue()` (Unity Technologies, n.d.-c) inside an `#if ENABLE_INPUT_SYSTEM` switch, the only code we added to the textbook's six scripts. In Unity on Windows the full loop works, from the first catch to the saved high score, and a playable build is in `Builds/Windows`.

**First iteration: an art and feedback pass.** Once the grey-box version worked, we added a polish layer in separate scripts (`Assets/__Scripts/Polish/`) that leaves the textbook's six scripts and their values unchanged. It adds start and game-over screens, a particle burst, a "+100" popup and a pop sound for each catch, and a screen shake, a red flash and a thud for each miss. An editor script (`Assets/Editor/ApplePickerBuilder.cs`) can rebuild the scene from code, including an orchard at golden hour. In tetrad terms, the pass adds inscribed aesthetics (sound, particles and an orchard setting) and makes every dynamic outcome easy to notice, but adds no character or story.

## 2.7 Strengths, weaknesses and next iteration

Through the Layered Tetrad, the prototype has clear inscribed mechanics, thin inscribed aesthetics and narrative, narrow dynamics and a small cultural layer. Its strength is clarity, with one verb, one goal, rules that can be read off six short scripts, and single numbers that visibly change the game. Its weaknesses come from the same smallness, since the difficulty never changes, one strategy is close to optimal and nothing trades risk against reward. The next iteration should turn the eight bomb groups of rising speed and value from *Kaboom!* (Activision, 1981) into difficulty waves, raising `speed` and shortening `appleDropDelay` every few catches, which `DropApple()` allows because it reads the delay again before each drop. Overscoping is the leading killer of game projects (Gibson, n.d., "Acting Like a Designer"), so we would test the waves on their own first.

# 3. Conclusion

The Layered Tetrad showed where Apple Picker's design lives. Its inscribed layer, read straight from the scripts, is clear and complete. Its dynamic layer showed how little the rules interact, and its cultural layer showed a game that matters mainly as a lineage and a lesson. Without outside playtests our claims about boredom stay predictions. Apple Picker is a clear first prototype whose next step is a difficulty ramp.

## References

Activision. (1981). *Kaboom!* [Video game instruction manual]. https://api.regvault.org/api/v1/game/atari2600/5428cdfada281c569c74c7308c7f2c26/manual

Bond, J. G. (2023). *Introduction to game design, prototyping, and development: From concept to playable game with Unity and C#* (3rd ed.). Addison-Wesley.

Gibson, J. (n.d.). *Introduction to game design, prototyping, and development* [Lecture slides, chapters "Thinking Like a Designer" to "The Agile Mentality"]. Course materials.

Gibson, J. (2014). *IGDPD C15: Thinking in digital systems* [Lecture slides]. https://book.prototools.net/wp-content/uploads/2014/06/IGDPD%20C15-Thinking%20in%20Digital%20Systems.pdf

Unity Technologies. (n.d.-a). *Create a new project* [Unity Hub documentation]. Retrieved October 18, 2026, from https://docs.unity.com/hub/project-create

Unity Technologies. (n.d.-b). *Introduction to build profiles* [Manual, 6000.3]. Retrieved October 18, 2026, from https://docs.unity3d.com/6000.3/Documentation/Manual/build-profiles.html

Unity Technologies. (n.d.-c). *Migrating from the old Input Manager* [Input System 1.18 manual]. Retrieved October 18, 2026, from https://docs.unity3d.com/Packages/com.unity.inputsystem@1.18/manual/Migration.html

Unity Technologies. (n.d.-d). *MonoBehaviour.FixedUpdate()* [Scripting API, 6000.3]. Retrieved October 18, 2026, from https://docs.unity3d.com/6000.3/Documentation/ScriptReference/MonoBehaviour.FixedUpdate.html
