# 1. Introduction and Frameworks

## 1.1 Purpose and scope

This report analyses Apple Picker from Part III of our textbook (Bond, 2023), which we built as a playable prototype in Unity, and *Clash Royale*, Supercell's real-time strategy card game for phones, each through one framework from the course's Chapter 2 presentation. Section 4 compares what the two frameworks showed.

The textbook's author published the course slides and the first edition as Jeremy Gibson, so we cite the slides as Gibson and the third edition as Bond. We ran no playtests with outside players, so how either game feels to others is our reading, not a test result.

## 1.2 One framework for each game

The task allows one framework or a hybrid per game. We chose one framework for each, because each fits its game particularly well (Table 1.1).

Table 1.1. The framework we apply to each game

| Game | Framework | Why it fits |
|---|---|---|
| Apple Picker | Fullerton's formal, dramatic and dynamic elements, from her *Game Design Workshop* (as cited in Gibson, n.d., "Game Analysis Frameworks") | It splits a game into parts that can be adjusted one at a time; our prototype's rules sit in six short scripts, and the formal elements match the assignment's items |
| Clash Royale | MDA: mechanics, dynamics and aesthetics (Hunicke et al., 2004) | Supercell retunes the mechanics monthly for particular dynamics and feelings, and MDA's two directions of reading expose the tension between spending and fair competition |

In Section 3, *aesthetics* means MDA's emotional responses (Hunicke et al., 2004), not what the senses perceive, as in Schell's Elemental Tetrad (Gibson, n.d., "Game Analysis Frameworks"). The textbook's Layered Tetrad combines these frameworks, but we keep to one per game.

# 2. Apple Picker (Textbook Part III)

## 2.1 Concept, origin and engine

Apple Picker is the first prototype tutorial in Part III of the textbook (Bond, 2023, Chapter 29). A tree moves along the top of the screen and drops apples, and the player moves a stack of three baskets with the mouse to catch them. Each catch scores 100 points, each miss costs a basket, and losing the last basket restarts the game (Figure 2.1).

The author's slides introduce the game as based on Activision's *Kaboom!* (Gibson, 2014). In that 1981 Atari 2600 game, a Mad Bomber drops bombs while the player turns a paddle controller to move three stacked water buckets beneath them, and a missed bomb sets off every bomb on screen and costs a bucket (Activision, 1981). Apple Picker keeps only this core, which we think is the right scope for a first prototype.

We built it in **Unity 6.3 LTS** (6000.3.26f1), a Long Term Support release, with C# and the Universal 3D template, which uses the Universal Render Pipeline (URP). Unity is the textbook's reference engine, so the book's steps and code carry over, with a few changes from the Unity 2020.3 LTS it targets (Section 2.4).

![Figure 2.1. Apple Picker play-field with the script defaults: the AppleTree patrols between its left and right edges and drops apples, three stacked baskets follow the mouse, the score and high score are shown at the top, and apples that pass the miss line (y = -20) count as missed.](figures/fig2_applepicker_scene.png)

## 2.2 Formal elements: objective, rules, player interaction and core mechanics

In a digital game the formal elements are written in code, so Table 2.1 gives our scripts' values, with our scene's tuned values in brackets. We took these from two third-edition student projects on GitHub because we could not confirm the textbook's own.

Table 2.1. Fullerton's seven formal elements in Apple Picker

| Formal element | Apple Picker | Values in the scripts |
|---|---|---|
| 1. Player interaction pattern | Single-player, one player against the game; the baskets are the avatar | No opponent |
| 2. Objective | Endless score attack with no winning state; short term, catch the next apple; mid term, keep the baskets; long term, beat the high score | High score starts at 1,000, saved in PlayerPrefs under "HighScore" |
| 3. Rules: tree | Moves sideways, turns at its edges and at random, drops apples | `speed` 1 (10) units per second; `leftAndRightEdge` 10 (24); `changeDirChance` 0.1 (0.02) per FixedUpdate; first drop after 2 s, then one every `appleDropDelay` 1 (0.5) s |
| 3. Rules: catch | Baskets follow the mouse's x every frame; a basket that touches an apple destroys it | 100 points per catch |
| 3. Rules: miss and game over | A miss destroys every apple on screen and the top basket; after the last basket, the scene reloads with the score at 0 and the high score kept | Miss line `Apple.bottomY` = -20; scene `__Scene_0` |
| 4. Procedures | Move the mouse left and right; no buttons | `Basket.Update()` copies mouse x to basket x |
| 5. Resources | Baskets (avatar and lives), score and high score, short-lived apples | `numBaskets` = 3, at y = -14, -12 and -10 |
| 6. Boundaries | One fixed screen and one run, no time limit; only the high score crosses the magic circle | Orthographic camera of size 16, view y = ±16 |
| 7. Outcome | Incremental: 100 points per catch, one basket per miss. Final: the third miss always ends the run, and the only success is a new high score | No winning state in the code |

The **core mechanics** are the tree's semi-random patrol (the challenge), horizontal mouse movement (the only verb) and physics-based catching (every immediate outcome), which together make a loop that lasts seconds. Two rules have effects that are easy to miss. A catch is any contact with any face of a basket, even a graze on its side. And because the three baskets move together in one column, the stack adds time rather than width, since an apple that passes beside the top basket can still be caught in the fraction of a second (about 0.3 s) before it falls past the bottom one.

## 2.3 Dramatic and dynamic elements

### 2.3.1 Dramatic elements: premise, character and story

Fullerton's dramatic elements make the rules easier to understand and give players an emotional stake in the outcome (Gibson, n.d., "Game Analysis Frameworks"). In Apple Picker they are thin, which we read as a finding.

- **Premise.** A tree drops apples and the player gathers them, which explains the rules without instructions.
- **Character.** The only protagonist is the player's avatar, three yellow boxes with no name or face. *Kaboom!* had a Mad Bomber whose face reacted to the player (Activision, 1981), and Apple Picker turns him into an expressionless tree.
- **Story.** There is no plot, only the arc each run produces (Section 2.3.2).

The placeholder visuals follow the course's advice to focus on the mechanics in digital prototypes (Gibson, n.d., "Acting Like a Designer"), but they leave emotional investment almost entirely to the high score.

### 2.3.2 Dynamic elements: strategy, emergence, emergent narrative and playtesting

The dynamic elements exist only in play (Gibson, n.d., "Game Analysis Frameworks").

**Strategy.** Apples fall straight down, so each landing point is fixed at the drop. One strategy, catching the lowest apple first, is close to optimal, which makes the game a dexterity test rather than what Sid Meier calls a series of interesting decisions (as cited in Gibson, n.d., "Design Goals").

**Emergence.** Simple rules give rise to unpredictable behaviour through the tree's random walk and the drop delay. The random turns run in `FixedUpdate()`, 50 times per second by default (Unity Technologies, n.d.-d), so with the defaults the tree turns about five times per second (0.1 × 50) while moving 1 unit per second, and hovers near the centre. With the tuned values it turns about once per second and sweeps the screen, and consecutive apples can land up to 5 units apart (10 units per second × 0.5 s), more than a basket's 4-unit width.

**Emergent narrative.** Each run tells the same short story, from three baskets to none. Only its length changes, and whether the high score falls on the way.

**Playtesting.** The slides insist that "playtesting is the only way to understand dynamics" (Gibson, n.d., "Game Analysis Frameworks"), so we treat the tuned values as hypotheses. The course defines single-player balance as difficulty that suits the player and changes gradually (Gibson, n.d., "Math and Game Balance"), but Apple Picker's difficulty stays fixed as the player improves, so we expect practised players to drift towards boredom, a prediction that needs other players to test.

## 2.4 Development process: from concept to playable prototype in Unity

Our process follows the course's iterative cycle of analysis, design, implementation, testing and iteration (Gibson, n.d., "Acting Like a Designer"), shown in Figure 2.2. Every press of Play is a first-circle playtest (Gibson, n.d., "Game Testing"), so each step in Table 2.2 ends with a checkpoint.

![Figure 2.2. Development pipeline from concept to playable prototype in Unity, with a tuning loop and a design-iteration loop. The step numbers in the boxes refer to Table 2.2. Phases and iteration loop adapted from Gibson (n.d., "Acting Like a Designer").](figures/fig4_unity_dev_pipeline.png)

Table 2.2. Fourteen steps from concept to playable prototype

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

**Unity 6 changes.** Besides TextMeshPro, URP materials and Build Profiles (Table 2.2), the main change is input. A new Unity 6.3 project uses the Input System package, where the book's `Input.mousePosition` throws an `InvalidOperationException` every frame, so our `Basket.cs` reads `Mouse.current.position.ReadValue()` (Unity Technologies, n.d.-c) inside an `#if ENABLE_INPUT_SYSTEM` switch, the only code we added to the textbook's six scripts. In Unity on Windows the full loop works, from the first catch to the saved high score, and a playable build is in `Builds/Windows`.

**First iteration: an art and feedback pass.** Once the grey-box version worked, we added a polish layer in separate scripts (`Assets/__Scripts/Polish/`) that leaves the textbook's six scripts and their values unchanged. It adds start and game-over screens, a particle burst, a "+100" popup and a pop sound for each catch, and a screen shake, a red flash and a thud for each miss. An editor script (`Assets/Editor/ApplePickerBuilder.cs`) can rebuild the scene from code, including an orchard at golden hour. In Fullerton's terms, the pass gives the premise a setting and makes every outcome easy to notice, but adds no character or story.

## 2.5 Strengths, weaknesses and next iteration

Through Fullerton's framework, the prototype has clean formal elements, thin dramatic elements and narrow dynamics. Its strength is clarity, with one verb, one goal, rules that can be read off six short scripts, and single numbers that visibly change the game. Its weaknesses come from the same smallness, since the difficulty never changes, one strategy is close to optimal and nothing trades risk against reward. The next iteration should turn the eight bomb groups of rising speed and value from *Kaboom!* (Activision, 1981) into difficulty waves, raising `speed` and shortening `appleDropDelay` every few catches, which `DropApple()` allows because it reads the delay again before each drop. Overscoping is the leading killer of game projects (Gibson, n.d., "Acting Like a Designer"), so we would test the waves on their own first.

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

## 3.2 Mechanics: rules, controls and objectives

In MDA, mechanics are a game's rules and data, together with the actions and controls it offers the player (Hunicke et al., 2004).

**The match.** Two players each bring a deck of eight cards and a Tower Troop to a small arena split by a river (Figure 3.1). They spend Elixir, which refills over time, to drop troops, buildings and spells, and each tries to destroy the other's towers within three minutes ("Clash Royale," n.d.; Supercell, n.d.-c, "Cards & Decks", "Elixir"). Each player holds four cards and sees the next one, and a played card returns only after four others, the *card cycle* (Supercell, n.d.-c, "1v1 Battle"). According to the community wiki, both players start with 5 of a maximum 10 Elixir and regain about one point every 2.8 seconds (Clash Royale Wiki, n.d., "Elixir"). Elixir doubles in the third minute (Supercell, n.d.-c, "Elixir"), and if the Crowns are then level, up to two minutes of sudden death follow at double and then triple Elixir, so a match lasts at most about five minutes. A Princess Tower is worth one Crown and the King Tower three, which ends the match at once. Taking a Princess Tower opens a pocket of enemy ground for deployment, and the King starts firing only once his tower is hit or a Princess Tower falls (Clash Royale Wiki, n.d., "Basics of Battle", "King's Tower").

![Figure 3.1. The Clash Royale arena and match rules as the player sees them.](figures/fig6_clash_arena.png)

**Progression.** Since March 2026 three of a deck's eight slots are special slots, Evolution, Hero and Wild, for card forms with extra abilities (Supercell, n.d.-c, "Cards & Decks"; Supercell, 2026c). Cards level up with Gold plus card copies or Wild Cards, up to Level 16 (added in November 2025), and Gems can buy whatever is missing (Supercell, 2025c). On Trophy Road, the main ladder, matchmaking uses Trophies only, and card levels are neither capped nor taken into account (Supercell, n.d.-c, "1v1 Battle").

**Controls and objectives.** The controls are drag and drop. Dragging a card from the hand onto the player's own half (or the pocket) deploys a troop or building, most spells can go anywhere, and a Hero or Champion ability is a tap on its icon (Clash Royale Wiki, n.d., "Basics of Battle"; Supercell, n.d.-c, "Heroes"). It is about the smallest set of inputs a real-time strategy game can have, yet placement works tile by tile, and on a phone the dragging finger covers the very spot it is aiming at. Inside a match the objective is Crowns. Around it sit daily wins, Pass Royale tiers, events, Trophies and Ranked, almost all of them explicit and counted (Supercell, n.d.-c, "Daily Battle Rewards"). The course warns that a player given too many goals at once ends up ignoring many of them (Gibson, n.d., "Guiding the Player"), so such calls to action should be scarce, yet the Album Event, at least two C.H.A.O.S variants and the 20-Win Challenge all ran on 26 October 2026 (Supercell, 2026d).

## 3.3 Dynamics: gameplay, or what the rules do in play

In MDA, dynamics are what the mechanics do when they run, responding to the players and to each other over time (Hunicke et al., 2004). Table 3.2 lists the main ones.

Table 3.2. Main dynamics of Clash Royale and the mechanics behind them

| Dynamic | Mechanics behind it | Evidence |
|---|---|---|
| Positive Elixir trades and counter-pushes | Equal Elixir refill; card costs | The Log (2 Elixir) stops a Goblin Barrel (3 Elixir), and surviving defenders join a counter-attack (Supercell, n.d.-c, "1v1 Battle") |
| Rising tempo with a brake on runaway leads | Double and triple Elixir; the pocket helps the player ahead, the awakened King the player behind | Partly the reverse of MDA's Monopoly example, where leaders pull further ahead (Hunicke et al., 2004) |
| A shifting meta | Monthly balance changes | In 2026 the four Spirit cards reached a combined 53% use rate among the top 200 players (Supercell, 2026a) |
| Level gaps | Uncapped levels; Trophy-only matchmaking; upgrades bought with Gems | Supercell admitted fairness concerns in 2024 about a second Evolution slot for Level 15 players only, noting that 22% of battles were between Level 14 and Level 15 players (Supercell, 2024) |
| Chained sessions | "Play Again" button (Supercell, 2025a); daily win rewards | Game Informer warned that a five-minute session could swallow an hour (Tack, 2016, as cited in "Clash Royale," n.d.) |

The first two make the battle work. There are no turns, but every placement is a move, and because both players earn Elixir at the same rate, an Elixir lead can only come from spending it better. That is the heart of the game. We think the rising tempo is its best pacing decision, since every match ends in its most intense part, even between two cautious players.

**Level gaps and spending.** Around the battle, the dynamics are less healthy. By our sum of Supercell's Gem price table (Supercell, 2025c), taking a deck of two Commons, two Rares, two Epics, a Legendary and a Champion from nothing to Level 16 with Gems alone would cost about 95,000 Gems, roughly US$680 even at the cheapest rate per Gem listed on the wiki (Clash Royale Wiki, n.d., "Gems"). The estimate is rough, since free resources and card copies would lower it, but it shows why the pay-to-win label, used by reviewers since 2016, still fits ("Clash Royale," n.d.).

## 3.4 Aesthetics: MDA's eight kinds of fun

MDA describes the player's experience through aesthetics, of which its paper names eight (Hunicke et al., 2004). Our ratings in Table 3.3 are a judgement based on the mechanics and dynamics above.

Table 3.3. MDA's eight aesthetics in Clash Royale

| Aesthetic (MDA's gloss) | Strength | Main sources in the game |
|---|---|---|
| Challenge (obstacle course) | Primary | A symmetric duel with equal Elixir, a clock that speeds up, Trophy matchmaking and Ranked |
| Fellowship (social framework) | Strong | Clans, card donations, 2v2 and weekly Clan Wars |
| Submission (pastime) | Strong | Matches of at most about five minutes, "Play Again" and the daily chest loop |
| Expression (self-discovery) | Moderate | Deck building and play style, narrowed by a dominant meta |
| Sensation (sense-pleasure) | Moderate | Readable cartoon art, colour coding, spell effects and battle music |
| Discovery (uncharted territory) | Moderate | New cards each season, card forms and rotating modes |
| Fantasy (make-believe) | Weak | Familiar Clash characters, but no role beyond commanding cards |
| Narrative (drama) | Weak | No authored story; drama comes from comebacks and sudden death |

**Challenge** is the centre of the experience. The paper says competitive games need clear feedback about who is winning and players who believe they can win (Hunicke et al., 2004), and tower health bars and Crowns give that feedback at a glance. The payoff is what the course calls *fiero*, triumph over a hard obstacle (Gibson, n.d., "Design Goals"), and the cost is tilt, the frustration of a losing streak, for which Supercell's help page itself recommends a break (Supercell, n.d.-c, "1v1 Battle"). **Submission** is the riskiest of the eight, since short matches and the daily loop make an easy pastime that is also easy to overdo. **Expression** draws on what the course calls performative empowerment, since a deck is played like an instrument (Gibson, n.d., "Design Goals").

**Sensation and visual design.** The Clash series' cartoon style of chunky characters, bright colours and simple props serves readability first. A unit on a phone screen is tiny, yet a Giant, a swarm of Skeletons and a Balloon are recognisable by shape alone. According to the wiki, the player's side is blue and the opponent's red, and red also shades ground where a card cannot go (Clash Royale Wiki, n.d., "King's Tower", "Basics of Battle"). Sensation therefore mostly serves Challenge. Against this, card forms keep adding visual states, such as gold Heroes and purple-glowing Evolutions (Supercell, n.d.-c, "Heroes", "Card Evolution"), and we found no cue besides colour for forbidden ground.

## 3.5 Reading MDA in both directions

The course slides describe two readings of MDA (Gibson, n.d., "Game Analysis Frameworks"). Designers work back from the aesthetics they want, while players meet the mechanics first and reach feelings through the dynamics.

**Designer's reading: aesthetics → dynamics → mechanics.** In June 2026 Supercell cut almost every spell's damage to Crown Towers because passive play and spell cycling were deciding too many games, especially in Ranked (Supercell, 2026b). That is a Challenge aim, an unwanted dynamic and a changed mechanic.

**Player's reading: mechanics → dynamics → aesthetics.** Followed from the rules outward, three chains explain most of the game's problems.

1. **Levels against Challenge.** Uncapped levels, Trophy-only matchmaking and upgrades bought with Gems produce matches between unequal decks, so some losses feel unwinnable and Challenge turns into frustration.
2. **Deadlines against Submission.** Daily win rewards and time-limited events produce a daily log-in habit, so a pastime starts to feel like an obligation.
3. **Card forms against Sensation and Expression.** Each new form adds abilities, buttons and visual states, a few dominant combinations follow, and the screen gets busier while decks grow more alike.

## 3.6 Critical evaluation

**Strengths.** Seen through MDA, the game's strengths sit in the battle. One resource, eight cards and three minutes produce a long series of interesting decisions. The Elixir schedule paces every match, and Sensation serves readability. Supercell also reads its own dynamics and removes mechanics, as when it deleted chest timers and made Heroes a choice (Supercell, 2025a, 2026c).

**Weaknesses.** Most weaknesses are mechanics around the battle whose dynamics undercut the battle's own aesthetics. Level gaps damage Challenge (Section 3.5). The economy keeps moving, and that has cost the game trust. The level cap rose to 16 in 2025, and in July 2026 the Ranked requirement fell only after complaints (Supercell, 2025b, 2026e). At Gamescom 2026 the team admitted that removing the Season Shop without warning had taught it never to surprise the community (Chapple, 2026). Complexity grows with every card form and ability button, and time-limited rewards add pressure. No accessibility features are declared on the App Store (Supercell, n.d.-b). Weak Fantasy and Narrative also give up a hook, since narrative grabs attention more easily than mechanics (Gibson, n.d., "Design Goals"). Table 3.4 pairs each weakness with an improvement.

Table 3.4. Weaknesses, proposed improvements, expected effects and trade-offs

| Weakness | Proposed improvement | Expected effect | Trade-off |
|---|---|---|---|
| 1. Level gaps | Match within one King Tower Level, or raise every card below Level 15 to Level 15 in the upper arenas too, as Seasonal Arena 2 does (Supercell, n.d.-c, "Seasonal Trophy Road") | Losses feel fair; Challenge returns | Longer queues; less reason to buy upgrades |
| 2. Lost trust | Economy changes announced a season ahead | Players can plan | Less freedom to react; limits on monetisation |
| 3. Complexity creep | A Training Camp bot lesson for each card form where it unlocks, following the course's sequencing (Gibson, n.d., "Guiding the Player"); a Classic ladder without special slots | Easier onboarding; a clean test of skill | A split player pool; lower demand for card forms |
| 4. Fear of missing out | Event rewards obtainable later for Gold; a weekly chest goal | Submission stays a pastime | Lower daily activity; less urgent events |
| 5. Accessibility gaps | Colour-blind palettes with shape markers; an optional drag offset | More players play comfortably; fewer misplaced cards | Development cost; an offset may change the competitive feel |
| 6. Weak Fantasy and Narrative | A few lines of lore per card; a gallery of past Album Events | Earlier attachment to the characters | Writing and art cost; little effect on competitive players |

If we could make only one change, it would be the first, because it repairs the chain that damages the game's primary aesthetic, and Seasonal Arena 2 shows that Supercell already accepts level equalisation on part of the ladder. All six would need testing first, and the onboarding ideas need tissue playtesters, who play a game only once and so judge a tutorial as a new player would (Gibson, n.d., "Game Testing").

# 4. Comparison and Conclusion

## 4.1 What the two frameworks revealed

The two frameworks asked different questions, and each suited its game. Fullerton's elements work like an inventory. For a prototype whose rules are code, the formal elements made sure nothing was missed, and the dramatic elements turned an absence into a finding. The framework has few words for feelings, and without outside playtests our claims about boredom stay predictions. MDA works like a causal chain. It was less useful for listing Clash Royale's many rules, but it explained why players who enjoy the battle can end up frustrated, since the progression mechanics that drive spending also produce the level gaps that damage Challenge. In both games the problems come from what tuned numbers do over time, which Fullerton treats as dynamics that only playtesting reveals and MDA as mechanics whose dynamics produce the wrong aesthetics.

## 4.2 Conclusion

Apple Picker is a clear first prototype whose next step is a difficulty ramp, and Clash Royale is a strong competitive core surrounded by an economy that has cost it trust. Fullerton's elements gave a complete picture of a small rule set and its thin drama, while MDA's aesthetics and two directions showed where a large live game works against the feelings it was built for.

## References

Activision. (1981). *Kaboom!* [Video game instruction manual]. https://api.regvault.org/api/v1/game/atari2600/5428cdfada281c569c74c7308c7f2c26/manual

Bond, J. G. (2023). *Introduction to game design, prototyping, and development: From concept to playable game with Unity and C#* (3rd ed.). Addison-Wesley.

Chapple, C. (2026, August 24). *"We killed Clash Royale!": What Supercell learned from failed updates*. PocketGamer.biz. https://pocketgamer.biz/we-killed-clash-royale-what-supercell-learned-from-failed-updates/

Clash Royale. (n.d.). In *Wikipedia*. Retrieved October 26, 2026, from https://en.wikipedia.org/wiki/Clash_Royale

Clash Royale Wiki. (n.d.). *Clash Royale Wiki* [Community wiki; pages are cited by title in the text]. Fandom. Retrieved October 26, 2026, from https://clashroyale.fandom.com/

Gibson, J. (n.d.). *Introduction to game design, prototyping, and development* [Lecture slides, chapters "Thinking Like a Designer" to "The Agile Mentality"]. Course materials.

Gibson, J. (2014). *IGDPD C15: Thinking in digital systems* [Lecture slides]. https://book.prototools.net/wp-content/uploads/2014/06/IGDPD%20C15-Thinking%20in%20Digital%20Systems.pdf

Hunicke, R., LeBlanc, M., & Zubek, R. (2004). MDA: A formal approach to game design and game research. In *Proceedings of the AAAI Workshop on Challenges in Game AI* (Technical Report WS-04-04). AAAI. https://aaai.org/papers/ws04-04-001-mda-a-formal-approach-to-game-design-and-game-research/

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

