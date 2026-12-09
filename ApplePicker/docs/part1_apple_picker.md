# Part 1 — Apple Picker (Unity)

## 1. Overview and Chosen Engine

### 1.1 Scope

Apple Picker is the first prototype tutorial in Jeremy Gibson Bond's *Introduction to Game Design, Prototyping, and Development* (Bond, 2023, Chapter 29 "Apple Picker"; Chapter 28 in the second edition). The author used the name Jeremy Gibson for the first edition and its lecture slides, so those slides are cited as Gibson; the third edition and its companion website are cited as Bond. This part describes the game, analyses it with the course framework and outlines its development in Unity. The project folder is a complete Unity 6.3 LTS project: it holds the six C# scripts (`Assets/__Scripts/`), the scene, a playable Windows build (`Builds/Windows/`) and a scene-setup guide (`README.md`); every code excerpt below is copied from those files. The prototype has been built and played in Unity, which confirmed the core checkpoints of Section 6 (catching, scoring, losing baskets, the reload and the saved high score); the statements about how play feels to other people in Sections 4 and 8 remain hypotheses for the playtests in Section 7.

### 1.2 Chosen engine: Unity 6.3 LTS

The chosen engine is **Unity 6.3 LTS** (version line 6000.3), with the **Universal 3D** project template and **C#**. It is Unity's current Long Term Support release, supported until December 2027 (Unity Technologies, n.d.-k). It suits Apple Picker for five reasons:

- **Reference workflow.** The textbook builds the game in Unity from an empty scene; the chapter has no starter package (Bond, n.d.-a).
- **C# with course vocabulary.** The third-edition code groups Inspector fields under `[Header("Inscribed")]` and `[Header("Dynamic")]`, the Layered Tetrad's own terms (Section 1.3).
- **Physics and prefabs.** Rigidbodies, colliders and collision layers handle falling and catching; prefabs let scripts create apples and baskets at runtime.
- **Cost.** Unity Personal is free for customers with up to US$200,000 in revenue and funding, and Unity cancelled its per-install Runtime Fee on 12 September 2024 (Unity Technologies, n.d.-a).
- **Builds.** One project builds for Windows and for the Web from the Build Profiles window (Unity Technologies, n.d.-d).

The book targets Unity 2020.3 LTS (Bond, 2023), and in 2026 its author recommends 2022.3 LTS as closest to the book's screenshots (Bond, n.d.-b). Choosing 6.3 LTS gains a supported release at the cost of a few interface differences from the book, all listed in the README: TextMeshPro text, the Input System as the default input path (Unity Technologies, n.d.-e), Build Profiles in place of Build Settings, and a template using the Universal Render Pipeline (URP), which Unity recommends for new projects; the Built-In pipeline is deprecated from Unity 6.5 (Unity Technologies, n.d.-j). Table 1.1 compares Unity with the three alternatives considered.

Table 1.1. Engine and framework options considered for Apple Picker

| Option | Language | Dimensions | Cost and licence | Fit for this assignment |
|---|---|---|---|---|
| **Unity 6.3 LTS** (chosen) | C# | 2D and 3D | Personal tier free up to US$200,000 revenue and funding | The textbook's reference engine; its steps and code carry over |
| Godot 4 (4.7 stable) | GDScript or C# | 2D and 3D | Free and open source (MIT) | Every book step needs translating; C# projects cannot currently be exported to the Web |
| GameMaker | GML | 2D | Free for non-commercial use; paid commercial licence | Suits a 2D catching game, but no book code or workflow transfers |
| Phaser | JavaScript or TypeScript | 2D | Free and open source (MIT) | Runs in the browser, but as a programming framework it shares none of the book's editor workflow |

Sources for the alternatives: Godot Engine (n.d.-a, n.d.-b), GameMaker (n.d.-a, n.d.-b) and Phaser (n.d.).

### 1.3 Analytical framework

The course slides state: "This Layered Tetrad is the framework of this class" (Gibson, n.d., "The Layered Tetrad"). It crosses four elements, **mechanics** (the systems that define how the game reacts to play), **aesthetics** (how it looks, sounds and feels to the touch), **narrative** (premise, characters and plot) and **technology** (what makes it work), with three layers (Figure 1.1): the **inscribed** layer, the game as the developers encoded it; the **dynamic** layer, the game during play; and the **cultural** layer, the game's relationship with society. Agency shifts from developers towards players and society as the layers move outward. Two terms need care: *aesthetics* means what the senses perceive, not emotion (emotions are described with the course's player-centric goals), and *procedures* and *outcome* belong to the dynamic layer.

![Figure 1.1. The Layered Tetrad: three layers (inscribed, dynamic, cultural) crossed with four elements (mechanics, aesthetics, narrative, technology), with agency shifting from the developers to the players and society. Adapted from Gibson (n.d., "The Layered Tetrad").](figures/fig1_layered_tetrad.png)

## 2. Game Concept

### 2.1 Origin: Kaboom!

Gibson's lecture slides for the book introduce Apple Picker as based on Activision's *Kaboom!* (Gibson, 2014). *Kaboom!* was designed by Larry Kaplan and released by Activision in 1981 for the Atari 2600: a "Mad Bomber" drops bombs while the player turns a paddle controller to move three stacked water buckets beneath them (Activision, 1981). A missed bomb sets off every bomb on screen and costs a bucket. The manual also describes eight bomb groups of rising speed and value, a drop back to a slower group after a miss, a replacement bucket every 1,000 points and a bomber whose face reacts to the player. Apple Picker keeps the core and leaves out nearly all of this (Table 1.2), a sensible scope for a first prototype.

Table 1.2. Kaboom! (1981) and Apple Picker compared

| Element | *Kaboom!* (Activision, 1981) | Apple Picker (this project) |
|---|---|---|
| Dropper | The Mad Bomber, moving along the top | The AppleTree, which patrols and turns at its edges and at random |
| Falling objects | Bombs | Apples: spheres with a Rigidbody, pulled down by gravity |
| Avatar and lives | Three stacked water buckets | Three stacked baskets (y = -14, -12, -10) |
| Control | Paddle (absolute position) | Mouse x mapped to basket x |
| Scoring | 1 to 8 points per bomb, rising by group | A flat 100 points per apple |
| After a miss | All bombs explode; the bottom bucket is lost; play resumes on a button press | All apples are destroyed; the top basket is lost; drops continue |
| Progression | Eight bomb groups; a bucket replaced every 1,000 points | None: the difficulty is constant |
| End | Losing the last bucket ends the game | Losing the last basket reloads the scene; only the high score is kept |

### 2.2 Pitch and target experience

*Catch the apples a restless tree drops. Three baskets follow your mouse; each catch scores 100 points and each miss costs a basket. How long can you last?*

The target experience is a short, tense test of hand–eye coordination that can be understood within seconds. In terms of the course's player-centric goals (Gibson, n.d., "Design Goals"), it aims for **attention**, the immediate half of attention and involvement (the goal is visible at once), **structured conflict** (one player against the system), **flow** (optimal challenge, the hardest goal here because the difficulty never changes) and **fun** through *fiero*, personal triumph over adversity, when the high score falls. Figure 1.2 shows the play-field.

![Figure 1.2. Apple Picker play-field schematic: the AppleTree patrols between its left and right edges and drops apples, three stacked baskets follow the mouse, the score and high score are shown at the top, and apples that pass the miss line (y = -20) count as missed.](figures/fig2_applepicker_scene.png)

## 3. Objective, Rules, Player Interactions and Core Mechanics

### 3.1 Objective

Apple Picker is an endless score attack with no winning state. Its objectives, by immediacy, are to catch the next apple (short-term), keep the remaining baskets (mid-term) and beat the high score, which starts at 1,000 and is saved between sessions (long-term). They rarely conflict, except when several apples are in flight and reaching one leaves the baskets out of position for the next.

### 3.2 Player interaction pattern and controls

The player interaction pattern is **Single Player vs. Game**, with the player as protagonist. The only input is the mouse's horizontal position: every frame, `Basket.cs` converts it to world coordinates and copies the x value to the basket. There are no buttons and no speed limit. Like the paddle in *Kaboom!*, this is an absolute-position control.

### 3.3 Rules

In digital games "the programming code can be seen as the inscription of the rules" (Gibson, n.d., "The Inscribed Layer"), and every rule must be explicit (Gibson, 2014). Table 1.3 lists them as the scripts encode them.

Table 1.3. Core rules of Apple Picker with the values in the scripts

| Rule | Value in the scripts | Coded in |
|---|---|---|
| Lives | `numBaskets` = 3, stacked from `basketBottomY` = -14 with `basketSpacingY` = 2 | `ApplePicker.Start()` |
| Basket movement | x follows the mouse every frame; y is fixed | `Basket.Update()` |
| Tree movement | `speed` = 1 unit per second; reverses beyond ±`leftAndRightEdge` (10) | `AppleTree.Update()` |
| Random turns | `changeDirChance` = 0.1 per FixedUpdate (about 5 turns per second at the default 50 calls per second) | `AppleTree.FixedUpdate()` |
| Drops | First apple after 2 s, then one every `appleDropDelay` = 1 s, at the tree's position | `AppleTree.Start()`, `DropApple()` |
| Catch | A basket collides with an object tagged "Apple": the apple is destroyed and 100 points are added | `Basket.OnCollisionEnter()` |
| High score | Starts at 1,000; replaced when beaten; saved in PlayerPrefs under "HighScore" | `HighScore` |
| Miss | An apple below `bottomY` = -20: all apples are destroyed and the top basket is removed | `Apple.Update()`, `ApplePicker.AppleMissed()` |
| Game over | No baskets left: the scene `__Scene_0` reloads; the score returns to 0 and the high score is kept | `ApplePicker.AppleMissed()` |

### 3.4 Core loop and core mechanics

The core loop lasts seconds: the tree drops an apple; the player predicts where it will land and moves the baskets; a catch adds 100 points, while a miss clears all apples and costs a basket; the loop repeats until the last basket is gone. Three core mechanics carry it: the tree's semi-random patrol (the challenge), horizontal mouse movement (the only verb) and physics-based catching (every immediate outcome).

### 3.5 Resources and boundaries

The resources are **assets** (the baskets, both avatar and lives, and the short-lived apples) and **attributes** (the score and high score). The space is one fixed screen: the tree turns at x = ±10 by default and the miss line lies at y = -20, just below the visible area. There is no time limit; a run's time boundary is the third miss, when the scene reloads at once without a game-over screen and a new run begins. Only the high score crosses that boundary, in a static field across reloads and in PlayerPrefs between sessions.

## 4. Design Analysis with the Layered Tetrad

### 4.1 Inscribed layer

**Mechanics.** Beyond Section 3, the **space** is one screen where only horizontal position matters, and the **tables** are the tuning values (Table 1.6), most of them shown in the Inspector under the `Inscribed` header. Two details shape play without being obvious. A catch is any contact with any face of a basket, even a graze on its side, which is generous. And because the three baskets move together in one column, the stack adds time rather than width: an apple that passes beside the top basket can still be caught if the player moves the stack under it in the fraction of a second (about 0.3 s) before it falls past the bottom basket. Each lost basket shortens that window.

**Aesthetics.** The visuals are placeholder primitives (brown trunk, green canopy, red apples, flat yellow baskets) on dark blue, with white score text; the colours are this project's choice. There is no sound, so nothing alerts the player to a catch or a miss, and touch is limited to the mouse. This minimalism follows the course's advice to "focus on the Mechanics" when making digital prototypes (Gibson, n.d., "Acting Like a Designer").

**Narrative.** The narrative is a premise only: a tree drops apples and the player gathers them. Even so, the premise reinforces the mechanics, since falling apples and catching baskets explain the rules without instructions. Compared with *Kaboom!*, the game loses a character: the reactive Mad Bomber becomes an expressionless tree.

**Technology.** The inscribed technology is a Unity scene, six C# scripts, Rigidbodies, colliders, layers, prefabs, TextMeshPro, PlayerPrefs and the Input System. Two decisions matter. Random turns run in `FixedUpdate()`, which Unity calls at a fixed rate (by default every 0.02 s, 50 times per second), not in `Update()`, which runs once per rendered frame, so turns are equally frequent on any computer (Unity Technologies, n.d.-g). And `DropApple()` re-reads `appleDropDelay` before every drop, so the delay can change during play, which makes it the natural hook for a difficulty ramp (an inference from the code).

### 4.2 Dynamic layer

**Procedures and meaningful play.** The only procedure is moving the mouse: watching the tree, predicting landing points and placing the stack. Play is meaningful when actions are discernible and integrated (Gibson, n.d., "The Dynamic Layer"). Catches are both: the apple vanishes, the score rises by 100, and the score feeds the high-score chase. Misses are integrated, because they shorten the run, but they are discernible only as absences, without sound or animation, and they register at y = −20, a moment after the apple has left the screen at y = −16.

**Strategy and emergence.** Apples fall straight down from where they were released, so each landing point is fixed at the drop. One strategy is close to optimal: stay under the tree and intercept the lowest apple first. With such a strategy available, the game is a dexterity test rather than Sid Meier's "series of interesting decisions" (as cited in Gibson, n.d., "Design Goals"). *Kaboom!* shows what interacting rules can add: its designer's printed tips suggest deliberately missing a bomb just before a 1,000-point threshold, dropping to a slower group and then regaining the bucket (Activision, 1981). Apple Picker's emergence lies instead in the tree's random walk, where changing a number visibly changes the game. With the defaults, the tree turns about five times per second (0.1 × 50) while moving 1 unit per second, so it hovers near the centre. With the tuned values in Table 1.6, it turns about once per second and sweeps the screen, and consecutive apples can land up to 5 units apart (10 units per second × 0.5 s), more than a basket's 4-unit width.

**Player intent and outcome.** The high score serves Bartle's Achievers, who seek "the highest score in the game"; Explorers, Socializers and Killers find little to do. House rules, which "most often happen in board and paper games", are unlikely here because the code enforces every rule (Gibson, n.d., "The Dynamic Layer"). Outcomes are immediate (catch or miss), cumulative (the run's score) and final, and the final outcome is always a loss, measured against the high score.

**Dynamic aesthetics, narrative and technology.** There are no procedural aesthetics, but environmental ones matter. The orthographic camera fixes the visible height, not the width: about ±28.4 units are visible at 16:9 but only about ±21.3 at 4:3. On a 4:3 screen a tuned edge of 24 therefore takes the tree almost entirely off-screen at each turn; apples dropped beyond about x = 21.8 fall unseen, and on a full-screen monitor, where the cursor stops at the screen edge, those beyond about x = 23.8 cannot be caught at all. A trackpad may give less reach and precision than a mouse, and red apples leaving a green canopy may be harder to see for players with red–green colour-blindness. The only dynamic narrative is the emergent arc of a run, from three baskets to none. At runtime, collision events fire only because each apple has a non-kinematic Rigidbody (Unity Technologies, n.d.-b), and `ToString("#,0")` follows the computer's regional format, so a PC set to Turkish formats should show 1.000 where an English one shows 1,000.

**Flow, balance and feedback.** Single-player balance means an appropriate difficulty that changes gradually (Gibson, n.d., "Math and Game Balance"). Apple Picker's difficulty never changes, so once the pattern is learned, play is likely to drift out of flow towards boredom (or, if over-tuned, frustration). The slides recommend breaks in flow (Gibson, n.d., "Design Goals"); Apple Picker's only break is the brief screen clear after a miss, while *Kaboom!* waits for a button press. Each lost basket removes recovery margin, a mild positive feedback loop, and Apple Picker lacks *Kaboom!*'s negative feedback (the slower group and the replacement bucket).

### 4.3 Cultural layer

Apple Picker's cultural layer is thin, and lies in two places.

- **Lineage.** The cultural layer also covers society's effect on a game (Gibson, n.d., "The Cultural Layer"), and Apple Picker exists because of *Kaboom!*: it is a deliberate simplification rather than an innovation. *Kaboom!*'s developers even reached into their own cultural layer: the game's manual invited players scoring 3,000 or more to send a photograph of their screen and join the "Activision Bucket Brigade" (Activision, 1981).
- **Teaching prototype.** Apple Picker opens the tutorial part of all three editions of the textbook, and student versions are common in public code repositories (more than a dozen were examined for this draft). Courses extend it, for example with gold and poison apples based on the chapter's Next Steps (Franklin, 2025). Changes that alter the inscribed rules act like mods, in which "players repurpose a game with their own mechanics" (Gibson, n.d., "The Cultural Layer").

The culture the game could create is mainly score comparison, for example a class leaderboard. On designer responsibility, it respects players' time: short runs, no monetisation and no data beyond a local high score.

### 4.4 Summary of the analysis

Table 1.4 condenses Sections 4.1 to 4.3 into the twelve cells of the Layered Tetrad.

Table 1.4. Apple Picker in the Layered Tetrad (summary)

| Element | Inscribed | Dynamic | Cultural |
|---|---|---|---|
| Mechanics | Single Player vs. Game; catch apples; three baskets as lives; tuning tables | One procedure; one near-optimal strategy; random-walk emergence; final outcome always a loss | Student mods; score comparison |
| Aesthetics | Coloured primitives; white text; no sound | No procedural aesthetics; screen shape, pointing device and colour vision matter | Minimal |
| Narrative | Premise only | Emergent arc of a run | Stories told about it: a *Kaboom!* homage and a first tutorial |
| Technology | Unity 6.3 LTS, C#, physics, prefabs, TextMeshPro, PlayerPrefs, Input System | Fixed-rate turns, collision events, locale-dependent formatting | Game code reused for teaching (a non-game purpose) |

### 4.5 Cross-check with MDA and Fullerton

Under MDA (Hunicke et al., 2004, as cited in Gibson, n.d., "Game Analysis Frameworks"), the mechanics are the rules in Table 1.3, the dynamics are the random walk, the interceptions and the loss of baskets, and the aesthetics, MDA's "desirable emotional responses", are challenge and tension. Reasoning from the designer's side helps: tension needs near-miss dynamics, which depend on tree speed, drop delay and turn chance. Because the Layered Tetrad keeps "aesthetics" for the senses, Section 2.2 describes the intended emotions with the player-centric goals instead. The seven formal elements the course adapts from Fullerton, presented in the same slides, map onto Section 3, except that the Layered Tetrad moves procedures and outcome into the dynamic layer (Section 4.2).

## 5. Systems Breakdown

### 5.1 Actors and behaviours

The textbook's chapter "Thinking in Digital Systems" (Bond, 2023, Chapter 16) analyses the game with action lists and flowcharts; the author's first-edition slides for the same chapter (Gibson, 2014) reduce it to three actors whose flowcharts run every frame. In paraphrase: the **Basket** follows the mouse and catches apples it touches; the **Apple** falls and, on reaching the ground, disappears with the other apples; the **AppleTree** moves randomly and drops an apple every half second. The code differs instructively: the ground is a y threshold (-20); the flowchart's "Disappear & End Round" is `AppleMissed()`, which destroys every apple and one basket; the half-second drop matches a tuned value, not the 1 s default; and the 10% turn chance matches the 0.1 default per FixedUpdate. The code also adds a fourth actor, the **ApplePicker** manager on the Main Camera (Figure 1.3), plus two UI scripts.

### 5.2 Objects, components and communication

Table 1.5. Apple Picker's GameObjects, components and scripts

| GameObject | Main components | Script responsibility | Origin |
|---|---|---|---|
| AppleTree (Trunk and Leaves children) | Kinematic Rigidbody; capsule and sphere colliders | `AppleTree`: patrol, turn, drop apples | In the scene |
| Apple | Sphere collider; Rigidbody with gravity; tag and layer Apple | `Apple`: report a miss below y = -20 | Prefab, created by AppleTree |
| Basket | Box collider; kinematic Rigidbody; layer Basket | `Basket`: follow the mouse, catch, score | Prefab, created three times by ApplePicker |
| Main Camera | Orthographic camera (size 16); tag MainCamera | `ApplePicker`: create baskets, handle misses, restart | In the scene |
| ScoreCounter and HighScore | TextMeshPro texts on a Canvas | Hold and show the score; hold, show and save the high score | In the scene |

As Table 1.5 shows, each script adds one behaviour to one GameObject. AppleTree instantiates apples; each Apple calls `AppleMissed()` on the manager found through `Camera.main`; each Basket finds the score text by name in `Start()` and reports catches to `HighScore.TRY_SET_HIGH_SCORE()`. The high score sits in a static field, so it survives reloads. Three links rely on exact strings (`"ScoreCounter"`, `"Apple"`, `"__Scene_0"`), the prototype's most fragile points; the README's troubleshooting table covers each.

### 5.3 Game-state flow

There is no state variable: the basket count is the state. When the scene loads, three baskets appear, any saved high score loads and the first apple drops after 2 s. Play then loops through drops, catches and misses until the third miss reloads the scene. There is no title, pause or game-over state.

![Figure 1.3. Actor flowcharts for the AppleTree, Apple, Basket and the ApplePicker game manager.](figures/fig3_applepicker_flowcharts.png)

## 6. Development Process: From Concept to Playable Prototype in Unity

The process follows the course's iterative cycle (Figure 1.4): Step 1 is analysis and design, Steps 2–12 set up the project and implement the game one part at a time, Step 13 tests and tunes it, and Step 14 builds the playable prototype. Steps 2–13 cover the textbook chapter's topics in a slightly different order (Steps 10 and 12 explain the main changes, and tuning comes last); Unity 6 differences are noted where they arise. Every press of Play is a first-circle playtest (Gibson, n.d., "Game Testing"), so each step ends with a checkpoint, and each step should be small enough to be one Scrum task, which the course says should not be estimated at more than eight hours (Gibson, n.d., "The Agile Mentality"). Full scripts are in `Assets/__Scripts/`; exact settings are in `README.md`. The README is organised by Unity task rather than by these steps, so its section numbers differ: Steps 2–4 correspond to its sections 1–4, Step 5 to sections 5–6, Step 8 to section 7, the script and prefab work of Steps 5–7, 9, 11 and 12 to sections 8–9, Step 10 to section 10, Step 12's Scene List to section 11, Step 13 to sections 13–14 and Step 14 to section 15.

![Figure 1.4. Development pipeline from concept to playable prototype in Unity, with a tuning loop and a design-iteration loop. Phases and iteration loop adapted from Gibson (n.d., "Acting Like a Designer").](figures/fig4_unity_dev_pipeline.png)

### Step 1. Analyse and design on paper

**Goal.** Define the game and the shortest path to something playable.

**Work.** Answer the course's analysis questions (Gibson, n.d., "Acting Like a Designer"): audience (fellow students), resources (one student, a free licence, limited time), prior art (*Kaboom!*) and shortest path (one screen, primitives, three actors). Write the action lists, draw the flowcharts (Figure 1.3) and sketch the screen (Figure 1.2). Paper prototypes test rhythm and physical interfaces poorly (Gibson, n.d., "Paper Prototyping"), and Apple Picker depends on both, so paper work stops there.

**Playtest checkpoint.** Someone else can explain the game from the action lists.

### Step 2. Create the Unity project

**Goal.** A project in a supported editor.

**In Unity.** In Unity Hub, sign in with a Personal licence and install Unity 6.3 LTS (6000.3.x), plus Web Build Support if needed. Choose New project, the **Universal 3D** template and the name "Apple Picker", then Create project (Unity Technologies, n.d.-c). Leave Active Input Handling at its default.

**Playtest checkpoint.** The template's sample scene opens and the Console shows no errors.

### Step 3. Organise folders, scene and Game view

**Goal.** A tidy project whose scene name matches the code.

**In Unity.** Create the folders `__Scripts`, `_Materials` and `_Prefabs` (a project convention). Rename SampleScene to `__Scene_0`, with two underscores as in the book's Appendix A, and set the Game view to Full HD (1920x1080).

**Playtest checkpoint.** The scene name equals the string in `ApplePicker.cs`.

### Step 4. Set up the camera

**Goal.** A flat, readable view of the play-field.

**In Unity.** On the Main Camera, keep the tag MainCamera (which `Camera.main` needs) and set Position (0, 0, -10), Projection Orthographic and Size 16; under Environment, set Background Type to Solid Color, dark blue. Orthographic projection makes the 3D primitives read as 2D.

**Playtest checkpoint.** The view spans y = ±16 and, at 16:9, x = ±28.4 approximately.

### Step 5. Build placeholder art and prefabs

**Goal.** Stand-ins for the three actors.

**In Unity.** Make the AppleTree an empty object at (0, 10, 0), Scale (2, 2, 2), with a Cylinder child (Trunk) and a Sphere child (Leaves, local y 0.75, Scale (3, 2, 3)), plus a Rigidbody with Use Gravity off and Is Kinematic on, because a script moves it. Make the Apple a Sphere with a default Rigidbody (gravity on, not kinematic) and the Basket a Cube, Scale (4, 1, 4), with a kinematic Rigidbody. Colour four materials through the URP Base Map swatch, then drag Apple and Basket into `_Prefabs`.

**Playtest checkpoint.** An Apple placed clear of other objects falls under gravity; the tree and basket stay still. Then delete the Apple and Basket from the scene.

### Step 6. AppleTree: movement, edges and random turns

**Goal.** A tree that patrols the top of the screen unpredictably.

**In Unity.** Attach `AppleTree.cs` to the AppleTree. Its `Inscribed` fields default to speed 1, edge 10, turn chance 0.1 and drop delay 1.

**Code.** `AppleTree.cs`, movement and direction changes:

```csharp
    void Update() {
        // Basic movement
        Vector3 pos = transform.position;
        pos.x += speed * Time.deltaTime;
        transform.position = pos;

        // Changing direction at the edges
        if (pos.x < -leftAndRightEdge) {
            speed = Mathf.Abs(speed);    // Move right
        } else if (pos.x > leftAndRightEdge) {
            speed = -Mathf.Abs(speed);   // Move left
        }
    }

    // The random direction change is in FixedUpdate, not Update.
    // Update runs once per rendered frame, so a fast computer would roll the
    // dice more often than a slow one. FixedUpdate runs at a fixed rate
    // (50 times per second by default), so the tree turns equally often on
    // every computer: the behaviour is frame-rate independent.
    void FixedUpdate() {
        if (Random.value < changeDirChance) {
            speed *= -1;   // Change direction
        }
    }
```

`Time.deltaTime` makes `speed` units per second; setting the sign with `Mathf.Abs`, rather than flipping it, stops the tree jittering beyond an edge.

**Playtest checkpoint.** The tree turns at x = ±10 and, at the default chance, about five times a second, so it looks jittery until Step 13.

### Step 7. AppleTree: dropping apples

**Goal.** A steady stream of apples from the tree's position.

**In Unity.** Assign the Apple prefab to the AppleTree's Apple Prefab field.

**Code.** `AppleTree.cs`, scheduling the drops:

```csharp
    void Start() {
        // Drop the first Apple after 2 seconds
        Invoke("DropApple", 2f);
    }

    void DropApple() {
        GameObject apple = Instantiate<GameObject>(applePrefab);
        apple.transform.position = transform.position;
        // Schedule the next drop (appleDropDelay is read again every time)
        Invoke("DropApple", appleDropDelay);
    }
```

**Playtest checkpoint.** The first apple appears after 2 s, then one per second. Apples spawn inside the tree's colliders, so expect them to collide with the tree and each other: the problem the textbook solves next.

### Step 8. Physics: tag, layers and collision matrix

**Goal.** Apples collide with baskets and nothing else.

**In Unity.** In Edit > Project Settings > Tags and Layers, add the tag Apple and the layers AppleTree, Apple and Basket, and assign them. In Physics > Settings > Shared > Layer Collision Matrix, untick AppleTree × Apple and Apple × Apple; keep Apple × Basket. Without the tag, `FindGameObjectsWithTag` throws an exception.

**Playtest checkpoint.** Apples fall through the canopy and past each other.

### Step 9. ApplePicker manager: spawning the baskets

**Goal.** Baskets created in code, so that the number of lives is tunable.

**In Unity.** Attach `ApplePicker.cs` to the Main Camera and assign the Basket prefab.

**Code.** `ApplePicker.cs`, fields and `Start()`:

```csharp
    [Header("Inscribed")]
    public GameObject basketPrefab;
    public int numBaskets = 3;
    public float basketBottomY = -14f;
    public float basketSpacingY = 2f;
    public List<GameObject> basketList;

    void Start() {
        basketList = new List<GameObject>();
        for (int i = 0; i < numBaskets; i++) {
            GameObject tBasketGO = Instantiate<GameObject>(basketPrefab);
            Vector3 pos = Vector3.zero;
            pos.y = basketBottomY + (basketSpacingY * i);
            tBasketGO.transform.position = pos;
            basketList.Add(tBasketGO);
        }
    }
```

**Playtest checkpoint.** Three baskets appear at y = -14, -12 and -10.

### Step 10. Score and high-score UI

**Goal.** The score and high score on screen.

**In Unity.** Use GameObject > UI > Text - TextMeshPro (depending on the 6.x version, the submenu may read UI (Canvas) and the item TextMesh Pro - Text), which adds a Canvas, and import the TMP Essentials when asked. Name the text ScoreCounter, anchor it top right and add its script; add a HighScore text, top centre, with the placeholder "High Score: 1,000" and its script. The book adds the GUI after catching; here it comes first because `Basket.cs` looks up the score text when it starts.

**Code.** `HighScore.cs`, saving and showing the high score:

```csharp
    static public int SCORE {
        get { return _SCORE; }
        private set {
            _SCORE = value;
            PlayerPrefs.SetInt("HighScore", value);
            if (_UI_TEXT != null) {
                _UI_TEXT.text = "High Score: " + value.ToString("#,0");
            }
        }
    }

    // Basket calls this after every catch
    static public void TRY_SET_HIGH_SCORE(int scoreToTry) {
        if (scoreToTry <= SCORE) return;   // Not a new high score
        SCORE = scoreToTry;
    }
```

`ScoreCounter.cs` simply writes `score.ToString("#,0")` to its text every frame.

**Playtest checkpoint.** "0" and "High Score: 1,000" appear, and the Console shows no errors.

### Step 11. Basket: following the mouse and catching apples

**Goal.** The player's verb (move) and the core interaction (catch).

**In Unity.** Add `Basket.cs` to the Basket prefab.

**Code.** `Basket.cs`, following the mouse:

```csharp
    void Update() {
        // Mouse position on the screen, in pixels (z = 0).
        // Unity 6 projects use the Input System package by default, and there
        // the book's Input.mousePosition throws an error. The #if picks the
        // line that matches the project's Active Input Handling setting.
#if ENABLE_INPUT_SYSTEM
        Vector3 mousePos2D = UnityEngine.InputSystem.Mouse.current.position.ReadValue();
#else
        Vector3 mousePos2D = Input.mousePosition;
#endif

        // How far in front of the camera the point should be
        // (the camera is at z = -10, so this is 10)
        mousePos2D.z = -Camera.main.transform.position.z;

        // Convert the point from 2D screen space into 3D world space
        Vector3 mousePos3D = Camera.main.ScreenToWorldPoint(mousePos2D);

        // Move only the x position of this Basket to the mouse
        Vector3 pos = this.transform.position;
        pos.x = mousePos3D.x;
        this.transform.position = pos;
    }
```

**Unity 6 input note.** The book reads `Input.mousePosition` from the legacy Input Manager. A new 6.3 project uses the Input System package, where that call throws an `InvalidOperationException` every frame; the migration guide's replacement is `Mouse.current.position.ReadValue()` (Unity Technologies, n.d.-f). The `#if ENABLE_INPUT_SYSTEM` switch is the only code beyond the book and works under any Active Input Handling setting.

**Code.** `Basket.cs`, catching:

```csharp
    void OnCollisionEnter(Collision coll) {
        // Find out what hit this Basket
        GameObject collidedWith = coll.gameObject;
        if (collidedWith.CompareTag("Apple")) {
            Destroy(collidedWith);
            // Catching an Apple is worth 100 points
            scoreCounter.score += 100;
            HighScore.TRY_SET_HIGH_SCORE(scoreCounter.score);
        }
    }
```

**Playtest checkpoint.** The baskets follow the mouse horizontally only. A catch adds 100 points and, once the score passes 1,000, raises the high score.

### Step 12. Misses, game over and restart

**Goal.** Misses cost baskets, and losing the last one restarts the game.

**In Unity.** Add `Apple.cs` to the Apple prefab, and check that `__Scene_0` is ticked in File > Build Profiles > Scene List, because `LoadScene` can only load listed scenes. The book first makes a fallen apple only destroy itself and later has it report the miss to the ApplePicker; this step adds both at once.

**Code.** `Apple.cs`, detecting a miss:

```csharp
    void Update() {
        if (transform.position.y < bottomY) {
            Destroy(this.gameObject);

            // The ApplePicker script is on the Main Camera
            ApplePicker apScript = Camera.main.GetComponent<ApplePicker>();
            // Tell it that this Apple was missed
            apScript.AppleMissed();
        }
    }
```

**Code.** `ApplePicker.cs`, handling a miss:

```csharp
    public void AppleMissed() {
        // Destroy all of the falling Apples
        GameObject[] appleArray = GameObject.FindGameObjectsWithTag("Apple");
        foreach (GameObject tempGO in appleArray) {
            Destroy(tempGO);
        }

        // Destroy one Basket: the last one in basketList, which is the top one
        int basketIndex = basketList.Count - 1;
        GameObject basketGO = basketList[basketIndex];
        basketList.RemoveAt(basketIndex);
        Destroy(basketGO);

        // No Baskets left: restart the game by reloading the scene.
        // The name must match the scene file and be in the build Scene List.
        if (basketList.Count == 0) {
            SceneManager.LoadScene("__Scene_0");
        }
    }
```

**Playtest checkpoint.** A miss clears the apples and removes the top basket; the third reloads the scene with the score at 0 and the high score kept, even after restarting Play.

### Step 13. Playtest and tune

**Goal.** Turn a working system into an engaging one.

**In Unity.** Change the AppleTree's values outside Play mode, one at a time, retesting after each. The book tunes these values straight after catching works, before the GUI; here tuning waits until misses work, so whole runs can be playtested. Two third-edition student projects use speed 10, edge 24, chance 0.02 and delay 0.5 (Table 1.6): hypotheses to test. Then widen the circles of playtesters (Section 7).

**Playtest checkpoint.** The tree sweeps the screen, turning about once per second, and runs end through misses rather than boredom.

### Step 14. Build a playable version

**Goal.** A prototype others can play without Unity.

**In Unity.** In File > Build Profiles (Unity Technologies, n.d.-d), select **Windows**, switch platform if needed, build into an empty folder and share it zipped. For the **Web** (Web Build Support module), switch platform and use Build and Run, or serve the output from a local web server; the book's Appendix A settings (1280×720 canvas, compression disabled) suit simple hosting. Caveat: the Web platform never calls `OnApplicationQuit` (Unity Technologies, n.d.-h), when PlayerPrefs are normally saved (Unity Technologies, n.d.-i), so a Web build may lose the high score without `PlayerPrefs.Save()`.

**Playtest checkpoint.** The build runs on a computer without Unity, and a tissue playtester can start without help.

## 7. Playtesting, Balancing and Iteration Plan

### 7.1 Tuning parameters

Because changing a number changes the experience, the course recommends balancing with numbers in spreadsheets rather than by instinct (Gibson, n.d., "Math and Game Balance"). Table 1.6 is the starting sheet; its suggested values come from student projects, as the textbook's own could not be confirmed.

Table 1.6. Tuning parameters, defaults and effects

| Parameter | Default | Suggested | Effect on play | Watch for |
|---|---|---|---|---|
| `speed` | 1 | 10 | Drop-point movement between apples | Keeping up with a full sweep |
| `leftAndRightEdge` | 10 | 24 | Patrol width | Tree visible at the target aspect ratio |
| `changeDirChance` | 0.1 | 0.02 | Predictability (about 5 vs. 1 turn per second) | Misses right after a turn |
| `appleDropDelay` | 1 | 0.5 | Apples in flight at once | Forced choices between apples |
| `numBaskets` | 3 | 3 | Tolerance for error | Run length, new vs. practised players |
| `basketSpacingY` | 2 | 2 | Vertical recovery margin | Catches by the lower baskets |
| `Apple.bottomY` | -20 | -20 | Delay before a miss registers | Players linking penalty to miss |
| Points per catch | 100 | 100 | Score pace against the 1,000 default | How soon the default high score falls |

### 7.2 Playtest plan

Testing moves outward through the circles of playtesters (Gibson, n.d., "Game Testing"): the designer at every press of Play, then two or three trusted friends in informal individual tests, then acquaintances and *tissue playtesters*, who play only once and are critical for testing a game's opening. The student is the **investigator** and the other person the **playtester**. The investigator does not lead the player or argue (Gibson, n.d., "Game Testing") and notes where each comment arose, what was said, what it meant, its severity and a proposed fix (Gibson, n.d., "Acting Like a Designer"). Table 1.7 lists the questions for the first sessions and how each will be measured.

Table 1.7. Playtest questions and measures

| Question | What to observe | Measure |
|---|---|---|
| Is the goal clear without instructions? | The first actions | Time to the first deliberate catch |
| Is the difficulty appropriate? | Boredom, frustration, where misses occur | Run length; score per run |
| Are catches and misses discernible? | Reactions to each event | Think-aloud comments |
| Does the tree feel fair? | Misses after random turns | Share of misses that follow a turn |
| Does it suit the hardware? | Mouse vs. trackpad; window shape | Notes per device |

For the numeric measures, automated data logging (Gibson, n.d., "Game Testing"), here a few `Debug.Log` lines recording run length and apples dropped, caught and missed, could be added to a test build.

### 7.3 Iteration and process

The course's Agile values apply: iterate on a simple prototype rather than wait for the perfect idea, and react to playtesters' feedback rather than follow the original design vision (Gibson, n.d., "The Agile Mentality"). The fourteen steps form the backlog of a first sprint ending in a playable, bug-free build; tuning then runs in short cycles of change, test and record. A burndown chart could compare the estimated hours with daily progress; none is included because the hours have not yet been estimated or recorded.

## 8. Critical Reflection and Next Iterations

### 8.1 Weaknesses of the tutorial prototype

1. **No difficulty ramp.** Single-player balance asks for a difficulty appropriate to the player; here it never changes, so practised players are likely to drift out of flow.
2. **Little feedback.** No sound, particles or animation: the game lacks the instant, "juicy" feedback the course asks of puzzles (Gibson, n.d., "Puzzles"), and misses show only as disappearances.
3. **No start or game-over state.** Apples fall two seconds after loading, with no direct guidance (Gibson, n.d., "Guiding the Player").
4. **Abrupt reset.** The third miss reloads the scene at once; the run's score is lost unless it became the high score.
5. **Few interesting decisions.** One strategy is close to optimal, and nothing trades risk against reward.
6. **Technical fragility.** String look-ups, aspect-dependent edges, mouse-only input and a Web high score that may not be saved.

### 8.2 Prioritised improvements

Table 1.8. Prioritised improvements for the next iterations

| Priority | Improvement | Fixes | Course concept | Implementation sketch |
|---|---|---|---|---|
| 1 | Difficulty waves modelled on *Kaboom!*'s bomb groups | 1 | Balance; flow; sequencing | Every N catches, raise `speed` and shorten `appleDropDelay` |
| 2 | Catch and miss sounds, particles, a basket flash | 2 | Discernible play; juicy feedback | AudioSource and ParticleSystem in `OnCollisionEnter` and `AppleMissed()` |
| 3 | Start prompt; final-score panel with a "Play Again" button | 3, 4 | Direct guidance; perpetual motion ("Play Again" rather than a stop) | UI panel showing the final score |
| 4 | Bonus basket every 1,000 points; one wave back after a miss | 1, 4 | Negative feedback | Two checks, as in *Kaboom!* |
| 5 | Gold and poison apples | 5 | Double-edged decisions | A point value and a flag on Apple prefab variants |
| 6 | Touch input; `PlayerPrefs.Save()`; camera-based edges | 6 | Physical interface; dynamic technology | Input System pointer (to be tested); one line in `HighScore`; `leftAndRightEdge` from the camera's visible width |

Since overscoping is the leading killer of game projects (Gibson, n.d., "Acting Like a Designer"), the next iteration should take only priorities 1 to 3 of Table 1.8.

### 8.3 First iteration: art and feedback pass

Priorities 2 and 3 have been implemented in the accompanying project as a separate polish layer (`Assets/__Scripts/Polish/`), so the textbook's six scripts and their values stay unchanged. Catches now produce a particle burst, a "+100" popup and a sound; misses produce a screen shake, a red flash and a thud; a start screen and a game-over screen with the final and best score frame each run; and the grey-box primitives have been replaced by an orchard scene (sky, hills, clouds, a leafy tree, glossy apples and wicker baskets) with URP post-processing. In the course's terms this makes catches and misses more discernible and adds direct guidance at the start of play. Priority 1, the difficulty waves, remains for the next iteration.

## 9. Conclusion

Apple Picker is deliberately small: a tree, falling apples, three baskets and a score. Planned here for Unity 6.3 LTS, it follows the textbook's workflow with a few modernisations. Through the Layered Tetrad, its inscribed layer is clear and compact; its dynamic layer gives immediate play with discernible catches but barely discernible misses, a near-optimal strategy and constant difficulty; and its cultural layer rests on its *Kaboom!* lineage and teaching role. The fourteen-step outline runs from paper action lists to a Windows or Web build, with a checkpoint at every step, and the first iterations restore the difficulty waves and feedback that *Kaboom!* had and the tutorial left out.

## References

Activision. (1981). *Kaboom!* [Video game instruction manual]. https://api.regvault.org/api/v1/game/atari2600/5428cdfada281c569c74c7308c7f2c26/manual

Bond, J. G. (n.d.-a). *Chapter 29: Apple Picker* [Companion website page]. Retrieved October 18, 2026, from https://book.prototools.net/chapter-29-apple-picker-3e/

Bond, J. G. (n.d.-b). *Introduction to game design, prototyping, and development* [Companion website]. Retrieved October 18, 2026, from https://book.prototools.net/

Bond, J. G. (2023). *Introduction to game design, prototyping, and development: From concept to playable game with Unity and C#* (3rd ed.). Addison-Wesley.

Franklin, D. (2025). *CMSC 20900 homework 2* [Course assignment]. University of Chicago. https://classes.cs.uchicago.edu/archive/2025/fall/20900-1/assigns/week2/hw2.html

GameMaker. (n.d.-a). *GameMaker* [Product website]. Retrieved October 18, 2026, from https://gamemaker.io/en

GameMaker. (n.d.-b). *Get GameMaker*. Retrieved October 18, 2026, from https://gamemaker.io/en/get

Gibson, J. (n.d.). *Introduction to game design, prototyping, and development* [Lecture slides, chapters "Thinking Like a Designer" to "The Agile Mentality"]. Course materials.

Gibson, J. (2014). *IGDPD C15: Thinking in digital systems* [Lecture slides]. https://book.prototools.net/wp-content/uploads/2014/06/IGDPD%20C15-Thinking%20in%20Digital%20Systems.pdf

Godot Engine. (n.d.-a). *C#/.NET* [Documentation, version 4.7 stable]. Retrieved October 18, 2026, from https://docs.godotengine.org/en/stable/tutorials/scripting/c_sharp/index.html

Godot Engine. (n.d.-b). *License*. Retrieved October 18, 2026, from https://godotengine.org/license/

Phaser. (n.d.). *phaserjs/phaser* [Source code repository]. GitHub. Retrieved October 18, 2026, from https://github.com/phaserjs/phaser

Unity Technologies. (n.d.-a). *Changes to Unity subscription plans and pricing*. Retrieved October 18, 2026, from https://unity.com/products/pricing-updates

Unity Technologies. (n.d.-b). *Collider.OnCollisionEnter(Collision)* [Scripting API, 6000.3]. Retrieved October 18, 2026, from https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Collider.OnCollisionEnter.html

Unity Technologies. (n.d.-c). *Create a new project* [Unity Hub documentation]. Retrieved October 18, 2026, from https://docs.unity.com/hub/project-create

Unity Technologies. (n.d.-d). *Introduction to build profiles* [Manual, 6000.3]. Retrieved October 18, 2026, from https://docs.unity3d.com/6000.3/Documentation/Manual/build-profiles.html

Unity Technologies. (n.d.-e). *Introduction to input* [Manual, 6000.3]. Retrieved October 20, 2026, from https://docs.unity.com/en-us/engine/6000.3/manual/input/introduction

Unity Technologies. (n.d.-f). *Migrating from the old Input Manager* [Input System 1.18 manual]. Retrieved October 18, 2026, from https://docs.unity3d.com/Packages/com.unity.inputsystem@1.18/manual/Migration.html

Unity Technologies. (n.d.-g). *MonoBehaviour.FixedUpdate()* [Scripting API, 6000.3]. Retrieved October 18, 2026, from https://docs.unity3d.com/6000.3/Documentation/ScriptReference/MonoBehaviour.FixedUpdate.html

Unity Technologies. (n.d.-h). *MonoBehaviour.OnApplicationQuit()* [Scripting API, 6000.3]. Retrieved October 18, 2026, from https://docs.unity3d.com/6000.3/Documentation/ScriptReference/MonoBehaviour.OnApplicationQuit.html

Unity Technologies. (n.d.-i). *PlayerPrefs.Save()* [Scripting API, 6000.3]. Retrieved October 20, 2026, from https://docs.unity3d.com/6000.3/Documentation/ScriptReference/PlayerPrefs.Save.html

Unity Technologies. (n.d.-j). *Render pipelines strategy for 2026*. Retrieved October 18, 2026, from https://unity.com/topics/render-pipelines-strategy-for-2026

Unity Technologies. (n.d.-k). *Unity 6 release support*. Retrieved October 18, 2026, from https://unity.com/releases/unity-6/support
