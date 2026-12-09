# 1. Introduction and Framework

## 1.1 Purpose and scope

This report analyses two games through the Layered Tetrad. Section 2 covers Apple Picker from Part III of our textbook (Bond, 2023), which we built as a playable prototype in Unity, and Section 3 covers *Clash Royale*, Supercell's real-time strategy card game for phones. Section 4 brings the two analyses together. The textbook's author published the course slides and the first edition as Jeremy Gibson, so we cite the slides as Gibson and the third edition as Bond. We ran no playtests with outside players, so how either game feels to others is our reading, not a test result.

## 1.2 Framework: the Layered Tetrad

The course slides call the Layered Tetrad "the framework of this class" (Gibson, n.d., "The Layered Tetrad"). It takes the four elements of Schell's Elemental Tetrad from the Chapter 2 presentation, mechanics, aesthetics, narrative and technology (Gibson, n.d., "Game Analysis Frameworks"), and looks at each of them in three layers (Figure 1.1). The **inscribed** layer is the game as the developers encoded it, the **dynamic** layer is the game during play, and the **cultural** layer is the game's relationship with society. Control moves from the developers to the players and society as the layers move outward. In this framework *aesthetics* means what the senses perceive, so we describe feelings with the course's player-centric design goals instead.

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

# 3. Clash Royale

## 3.1 The game and its official website

*Clash Royale* is Supercell's free-to-play real-time strategy card game for phones (Table 3.1). Its official website is [clashroyale.com](https://clashroyale.com), which on 26 October 2026 redirected to Supercell's page for the game, [https://supercell.com/en/games/clashroyale/](https://supercell.com/en/games/clashroyale/), with the official blog and patch notes (Supercell, n.d.-a). The game has run monthly seasons since July 2019 ("Clash Royale," n.d.), so we describe it as it stood on 26 October 2026.

We chose it because its design is under visible pressure, with Supercell reversing parts of its Level 16 and Heroes update after a backlash (Supercell, 2026c).

Table 3.1. Clash Royale at a glance (as of 26 October 2026)

| Item | Details |
|---|---|
| Title | *Clash Royale* |
| Official website | [clashroyale.com](https://clashroyale.com), which redirects to [https://supercell.com/en/games/clashroyale/](https://supercell.com/en/games/clashroyale/) |
| Developer and publisher | Supercell (Helsinki, Finland), self-published |
| Release | Global release on iOS and Android on 2 March 2016 |
| Genre | Real-time strategy with collectible card, tower defence and MOBA elements |
| Business model | Free-to-play with in-app purchases, including Pass Royale at US$11.99 per season |

Sources: Supercell (n.d.-a, n.d.-b); "Clash Royale" (n.d.).

## 3.2 Gameplay, objectives and controls

**The match.** Two players each bring a deck of eight cards and a Tower Troop to a small arena split by a river (Figure 3.1). They spend Elixir, which refills over time, to drop troops, buildings and spells, and each tries to destroy the other's towers within three minutes ("Clash Royale," n.d.; Supercell, n.d.-c, "Cards & Decks", "Elixir"). Each player holds four cards and sees the next one, and a played card returns only after four others, the *card cycle* (Supercell, n.d.-c, "1v1 Battle"). According to the community wiki, both players start with 5 of a maximum 10 Elixir and regain about one point every 2.8 seconds (Clash Royale Wiki, n.d., "Elixir"). Elixir doubles in the third minute (Supercell, n.d.-c, "Elixir"), and if the Crowns are then level, up to two minutes of sudden death follow at double and then triple Elixir, so a match lasts at most about five minutes. A Princess Tower is worth one Crown and the King Tower three, which ends the match at once. Taking a Princess Tower opens a pocket of enemy ground for deployment, and the King starts firing only once his tower is hit or a Princess Tower falls (Clash Royale Wiki, n.d., "Basics of Battle", "King's Tower").

![Figure 3.1. The Clash Royale arena and match rules as the player sees them.](figures/fig6_clash_arena.png)

**Progression.** Since March 2026 three of a deck's eight slots are special slots, Evolution, Hero and Wild, for card forms with extra abilities (Supercell, n.d.-c, "Cards & Decks"; Supercell, 2026c). Cards level up with Gold plus card copies or Wild Cards, up to Level 16 (added in November 2025), and Gems can buy whatever is missing (Supercell, 2025c). On Trophy Road, the main ladder, matchmaking uses Trophies only, and card levels are neither capped nor taken into account (Supercell, n.d.-c, "1v1 Battle").

**Objectives and controls.** Inside a match the objective is Crowns. Around it sit daily wins, Pass Royale tiers, events, Trophies and Ranked, almost all of them explicit and counted (Supercell, n.d.-c, "Daily Battle Rewards"). The course warns that a player given too many goals at once ends up ignoring many of them (Gibson, n.d., "Guiding the Player"), so such calls to action should be scarce, yet the Album Event, at least two C.H.A.O.S variants and the 20-Win Challenge all ran on 26 October 2026 (Supercell, 2026d). The controls are drag and drop. Dragging a card from the hand onto the player's own half (or the pocket) deploys a troop or building, most spells can go anywhere, and a Hero or Champion ability is a tap on its icon (Clash Royale Wiki, n.d., "Basics of Battle"; Supercell, n.d.-c, "Heroes"). It is about the smallest set of inputs a real-time strategy game can have, yet placement works tile by tile, and on a phone the dragging finger covers the very spot it is aiming at.

## 3.3 Inscribed layer

**Mechanics.** Section 3.2 describes the rules. In the course's terms (Gibson, n.d., "The Inscribed Layer"), the player interaction pattern is Player vs. Player in a 1v1 battle and Team Competition in 2v2 and Clan Wars. The objective is Crowns, and the boundaries are the edges of the arena and the clock. Inside them, the space is split by a river whose two bridges make two lanes, and taking a tower opens the pocket. The resources split into assets (cards and towers) and attributes (Elixir, hit points, levels, Trophies and Gold).

**Aesthetics.** The Clash series' cartoon style of chunky characters, bright colours and simple props serves readability first. A unit on a phone screen is tiny, yet a Giant, a swarm of Skeletons and a Balloon are recognisable by shape alone. According to the wiki, the player's side is blue and the opponent's red, and red also shades ground where a card cannot go (Clash Royale Wiki, n.d., "King's Tower", "Basics of Battle"). Card forms keep adding visual states, such as gold Heroes and purple-glowing Evolutions (Supercell, n.d.-c, "Heroes", "Card Evolution"), and we found no cue besides colour for forbidden ground.

**Narrative.** The narrative is a frame rather than a story. Two Kings face each other from their towers, the cast comes from *Clash of Clans*, and there is no story inside a match ("Clash Royale," n.d.). The characters still help the rules, since the Giant looks as heavy and slow as he plays, and they show personality mainly through emotes such as the King's laugh (Clash Royale Wiki, n.d., "Emotes").

**Technology.** The inscribed technology is the phone client and the servers behind real-time matches. Supercell also publishes much of the game's data, such as upgrade costs and every balance change (Supercell, 2025c, 2026a), which makes the inscribed layer unusually visible to players.

## 3.4 Dynamic layer

**Mechanics.** The procedures are drags, taps and timing. Table 3.2 lists the main dynamics they produce.

Table 3.2. Main dynamics of Clash Royale and the rules behind them

| Dynamic | Rules behind it | Evidence |
|---|---|---|
| Positive Elixir trades and counter-pushes | Equal Elixir refill; card costs | The Log (2 Elixir) stops a Goblin Barrel (3 Elixir), and surviving defenders join a counter-attack (Supercell, n.d.-c, "1v1 Battle") |
| Rising tempo with a brake on runaway leads | Double and triple Elixir; the pocket helps the player ahead, the awakened King the player behind | Every match ends in its most intense part (Clash Royale Wiki, n.d., "Basics of Battle") |
| A shifting meta | Monthly balance changes | In 2026 the four Spirit cards reached a combined 53% use rate among the top 200 players (Supercell, 2026a) |
| Level gaps | Uncapped levels; Trophy-only matchmaking; upgrades bought with Gems | Supercell admitted fairness concerns in 2024 about a second Evolution slot for Level 15 players only, noting that 22% of battles were between Level 14 and Level 15 players (Supercell, 2024) |
| Chained sessions | "Play Again" button (Supercell, 2025a); daily win rewards | Game Informer warned that a five-minute session could swallow an hour (Tack, 2016, as cited in "Clash Royale," n.d.) |

The first two make the battle work. There are no turns, but every placement is a move, and because both players earn Elixir at the same rate, an Elixir lead can only come from spending it better. Play is meaningful in the course's sense (Gibson, n.d., "The Dynamic Layer"), since actions are discernible, as health bars drop and Crowns appear, and integrated, as an Elixir lead from one trade carries into the next push. The meta is the game's emergent behaviour, and Supercell steers it with monthly balance changes. In June 2026, for example, it cut almost every spell's damage to Crown Towers because passive play and spell cycling were deciding too many games, especially in Ranked (Supercell, 2026b). Outcomes are immediate (a trade won or lost) and cumulative (Trophies), and each battle ends in a final outcome while the game as a whole never does.

**Level gaps and spending.** Around the battle, the dynamics are less healthy. By our sum of Supercell's Gem price table (Supercell, 2025c), taking a deck of two Commons, two Rares, two Epics, a Legendary and a Champion from nothing to Level 16 with Gems alone would cost about 95,000 Gems, roughly US$680 even at the cheapest rate per Gem listed on the wiki (Clash Royale Wiki, n.d., "Gems"). The estimate is rough, since free resources and card copies would lower it, but it shows why the pay-to-win label, used by reviewers since 2016, still fits ("Clash Royale," n.d.).

**Aesthetics, narrative and technology in play.** Spell effects are generated during play, and the music switches to a separate overtime track when sudden death starts (Clash Royale Wiki, n.d., "Basics of Battle"). The play environment is a small screen, often in public and often muted. The narrative of play is emergent, such as a comeback in sudden death or a rivalry in a clan war. At runtime the game depends on real-time networking and matchmaking, and it runs computer-controlled opponents in the Training Camp and Practice Mode (Supercell, n.d.-c, "Training Camp & Practice Mode").

**Player experience.** The core feeling is challenge. A close win gives what the course calls *fiero*, triumph over a hard obstacle (Gibson, n.d., "Design Goals"), and the cost is tilt, the frustration of a losing streak, for which Supercell's help page itself recommends a break (Supercell, n.d.-c, "1v1 Battle"). Deck building lets players express a style, which the course calls performative empowerment, since a deck is played like an instrument (Gibson, n.d., "Design Goals"). Short matches and the daily loop make an easy pastime that is also easy to overdo.

## 3.5 Cultural layer

**Mechanics and technology.** We found no player mods in the course's sense, because player creativity goes into decks and tools. Fan-run sites such as [RoyaleAPI](https://royaleapi.com) and [Deck Shop](https://www.deckshop.pro) track statistics and rate decks, which makes them player-made game tools in the course's terms (Gibson, n.d., "The Cultural Layer"), and Supercell runs an official developer API ([developer.clashroyale.com](https://developer.clashroyale.com)) for outside developers.

**Aesthetics and narrative.** Competitive play is the main cultural aesthetic, gameplay watched as a performance. The first world championship, in London in 2017, drew 27 million players to its in-game qualifier, and the 2025 Clash Royale League World Finals peaked at over 698,000 viewers ("Clash Royale," n.d.). The laughing King became a meme well beyond the game (Know Your Meme, n.d.). Creators and the press tell the game's stories. Supercell's CEO credited the streamer Jynxzi with bringing the game back to cultural relevance in 2025 (Paananen, 2026), and the trade press covered the later backlash in detail (Chapple, 2026).

**Cultural impact and responsibility.** The course cites *Meguerian v. Apple*, in which children were tricked into in-game spending, as a warning against preying on players' weaknesses (Gibson, n.d., "The Cultural Layer"). *Clash Royale* labels its random-item purchases and publishes its odds, but its rewards still rest on chance and paid shortcuts.

**Authorised transmedia** belongs, in the course's view, to the inscribed layer of new products, so we keep it out of this layer. For *Clash Royale* the clearest case is the official Clash Royale League broadcasts ("Clash Royale," n.d.). The trailers on the official site (Supercell, n.d.-a) are advertising, which the course counts as part of the game's own inscribed aesthetics (Gibson, n.d., "The Inscribed Layer").

## 3.6 Summary of the analysis

Table 3.3 condenses Sections 3.3 to 3.5 into the twelve cells of the Layered Tetrad.

Table 3.3. Clash Royale in the Layered Tetrad

| Element | Inscribed | Dynamic | Cultural |
|---|---|---|---|
| Mechanics | Elixir schedule, 8-card decks, towers and Crowns, card forms, levels to 16, 1v1 and 2v2 | Positive trades, card cycle, a meta shaped by monthly balance changes, level gaps | No player mods found; player backlash that led Supercell to change rules (Section 3.7) |
| Aesthetics | Clash cartoon style, red and blue sides, gold Heroes, purple Evolutions | Spell effects; the switch to overtime music; small, often muted screens in public places | Top players' matches watched as performance; the laughing King meme |
| Narrative | Two Kings in their towers; Clash characters; personality through emotes | Comebacks, rivalries and clan wars as emergent stories | Creator and press stories, such as the 2025 revival and the 2026 backlash |
| Technology | Phone client and match servers; published balance data | Real-time networking, matchmaking, practice bots | Player-made stats and deck tools; an official API for outside developers |

## 3.7 Critical evaluation

**Strengths.** Through the Layered Tetrad, the game's strengths sit in the inscribed rules of the battle and the dynamics they produce. One resource, eight cards and three minutes produce a long series of interesting decisions, the Elixir schedule paces every match, and the art serves readability. Supercell also watches the dynamic and cultural layers and removes mechanics that fail, as when it deleted chest timers and made Heroes a choice (Supercell, 2025a, 2026c).

**Weaknesses.** Most weaknesses are inscribed rules around the battle whose dynamics undercut the battle itself. Level gaps make some losses feel unwinnable (Section 3.4). The economy keeps moving, and the cultural layer shows the cost in trust. The level cap rose to 16 in 2025, and in July 2026 the Ranked requirement fell only after complaints (Supercell, 2025b, 2026e). At Gamescom 2026 the team admitted that removing the Season Shop without warning had taught it never to surprise the community (Chapple, 2026). Complexity grows with every card form and ability button, and time-limited rewards add pressure. No accessibility features are declared on the App Store (Supercell, n.d.-b). The thin narrative also gives up a hook, since narrative grabs attention more easily than mechanics (Gibson, n.d., "Design Goals"). Table 3.4 pairs each weakness with an improvement.

Table 3.4. Weaknesses, proposed improvements, expected effects and trade-offs

| Weakness | Proposed improvement | Expected effect | Trade-off |
|---|---|---|---|
| 1. Level gaps | Match within one King Tower Level, or raise every card below Level 15 to Level 15 in the upper arenas too, as Seasonal Arena 2 does (Supercell, n.d.-c, "Seasonal Trophy Road") | Losses feel fair and the competitive challenge returns | Longer queues; less reason to buy upgrades |
| 2. Lost trust | Economy changes announced a season ahead | Players can plan | Less freedom to react; limits on monetisation |
| 3. Complexity creep | A Training Camp bot lesson for each card form where it unlocks, following the course's sequencing (Gibson, n.d., "Guiding the Player"); a Classic ladder without special slots | Easier onboarding; a clean test of skill | A split player pool; lower demand for card forms |
| 4. Fear of missing out | Event rewards obtainable later for Gold; a weekly chest goal | The game stays a pastime, not a chore | Lower daily activity; less urgent events |
| 5. Accessibility gaps | Colour-blind palettes with shape markers; an optional drag offset | More players play comfortably; fewer misplaced cards | Development cost; an offset may change the competitive feel |
| 6. Thin narrative | A few lines of lore per card; a gallery of past Album Events | Earlier attachment to the characters | Writing and art cost; little effect on competitive players |

If we could make only one change, it would be the first, because level gaps damage the dynamic layer where the game is strongest, and Seasonal Arena 2 shows that Supercell already accepts level equalisation on part of the ladder. All six would need testing first, and the onboarding ideas need tissue playtesters, who play a game only once and so judge a tutorial as a new player would (Gibson, n.d., "Game Testing").

# 4. Conclusion

The Layered Tetrad showed where each game's design lives. Apple Picker's design sits almost entirely in its inscribed layer, which, read straight from the scripts, is clear and complete. Its dynamic layer showed how little the rules interact, and its cultural layer showed a game that matters mainly as a lineage and a lesson. In Clash Royale the inscribed rules are only the starting point, and both its strength and its problems show up in the outer layers. The inscribed rules of the battle produce rich, readable dynamics, while the inscribed economy around the battle produces level gaps in play and a loss of trust in the cultural layer. Without outside playtests our claims about how the games feel to others stay predictions. Apple Picker is a clear first prototype whose next step is a difficulty ramp, and Clash Royale is a strong competitive core surrounded by an economy that has cost it trust.

## References

Activision. (1981). *Kaboom!* [Video game instruction manual]. https://api.regvault.org/api/v1/game/atari2600/5428cdfada281c569c74c7308c7f2c26/manual

Bond, J. G. (2023). *Introduction to game design, prototyping, and development: From concept to playable game with Unity and C#* (3rd ed.). Addison-Wesley.

Chapple, C. (2026, August 24). *"We killed Clash Royale!": What Supercell learned from failed updates*. PocketGamer.biz. https://pocketgamer.biz/we-killed-clash-royale-what-supercell-learned-from-failed-updates/

Clash Royale. (n.d.). In *Wikipedia*. Retrieved October 26, 2026, from https://en.wikipedia.org/wiki/Clash_Royale

Clash Royale Wiki. (n.d.). *Clash Royale Wiki* [Community wiki; pages are cited by title in the text]. Fandom. Retrieved October 26, 2026, from https://clashroyale.fandom.com/

Gibson, J. (n.d.). *Introduction to game design, prototyping, and development* [Lecture slides, chapters "Thinking Like a Designer" to "The Agile Mentality"]. Course materials.

Gibson, J. (2014). *IGDPD C15: Thinking in digital systems* [Lecture slides]. https://book.prototools.net/wp-content/uploads/2014/06/IGDPD%20C15-Thinking%20in%20Digital%20Systems.pdf

Know Your Meme. (n.d.). *Clash Royale King laughing / He he he haw*. Retrieved October 26, 2026, from https://knowyourmeme.com/memes/clash-royale-king-laughing-he-he-he-haw

Paananen, I. (2026, February 10). *The best games haven't been made yet* [Annual CEO letter, with an addendum of February 12, 2026]. Supercell. https://supercell.com/en/news/the-best-games-havent-been-made-yet/

Supercell. (n.d.-a). *Clash Royale* [Official game website]. Retrieved October 26, 2026, from https://supercell.com/en/games/clashroyale/

Supercell. (n.d.-b). *Clash Royale* [Mobile app listing]. App Store. Retrieved October 26, 2026, from https://apps.apple.com/us/app/clash-royale/id1053012308

Supercell. (n.d.-c). *Clash Royale help and support* [Support articles; cited by title in the text]. Retrieved October 26, 2026, from https://support.supercell.com/clash-royale/en/

Supercell. (2024, February 3). *Second Evolution slot for King Tower Level 15 players*. Clash Royale Blog. https://supercell.com/en/games/clashroyale/blog/news/second-evolution-slot-for-king-tower-level-15-players/

Supercell. (2025a, March 31). *April update!* Clash Royale Blog. https://supercell.com/en/games/clashroyale/blog/release-notes/april-update/

Supercell. (2025b, November 10). *Coming in the next update…* Clash Royale Blog. https://supercell.com/en/games/clashroyale/blog/news/coming-in-the-next-update/

Supercell. (2025c, November 21). *December update 2025*. Clash Royale Blog. https://supercell.com/en/games/clashroyale/blog/release-notes/december-update-2025/

Supercell. (2026a, August 4). *August balance changes*. Clash Royale Blog. https://supercell.com/en/games/clashroyale/blog/news/final-august-balance-changes-826/

Supercell. (2026b, June 1). *June balance changes*. Clash Royale Blog. https://supercell.com/en/games/clashroyale/blog/release-notes/june-balance-changes-2026/

Supercell. (2026c, March 16). *Mid-March update*. Clash Royale Blog. https://supercell.com/en/games/clashroyale/blog/news/mid-march-update/

Supercell. (2026d, October 5). *New season: Shocktober!* Clash Royale Blog. https://supercell.com/en/games/clashroyale/blog/release-notes/new-season-shocktober/

Supercell. (2026e, July 14). *Update to Ranked Trophy requirements*. Clash Royale Blog. https://supercell.com/en/games/clashroyale/blog/news/update-to-ranked-trophy-requirements/

Unity Technologies. (n.d.-a). *Create a new project* [Unity Hub documentation]. Retrieved October 18, 2026, from https://docs.unity.com/hub/project-create

Unity Technologies. (n.d.-b). *Introduction to build profiles* [Manual, 6000.3]. Retrieved October 18, 2026, from https://docs.unity3d.com/6000.3/Documentation/Manual/build-profiles.html

Unity Technologies. (n.d.-c). *Migrating from the old Input Manager* [Input System 1.18 manual]. Retrieved October 18, 2026, from https://docs.unity3d.com/Packages/com.unity.inputsystem@1.18/manual/Migration.html

Unity Technologies. (n.d.-d). *MonoBehaviour.FixedUpdate()* [Scripting API, 6000.3]. Retrieved October 18, 2026, from https://docs.unity3d.com/6000.3/Documentation/ScriptReference/MonoBehaviour.FixedUpdate.html
