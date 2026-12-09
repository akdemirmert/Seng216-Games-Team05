# Part 2 — Clash Royale (Commercial Game Analysis)

## 1. The Game

### 1.1 Title and official website

The game we selected is ***Clash Royale***, a free-to-play real-time strategy card game for phones, developed and self-published by Supercell of Helsinki, Finland. Its official website is **[clashroyale.com](https://clashroyale.com)**. When we checked it on 26 October 2026, that address redirected to Supercell's page for the game, **[https://supercell.com/en/games/clashroyale/](https://supercell.com/en/games/clashroyale/)**, home of the trailers and the official blog with its patch notes (Supercell, n.d.-a). Supercell's support centre, which documents almost every mode and currency, is our main source for the rules (Supercell, n.d.-d).

The game was released worldwide on 2 March 2016 and has run monthly seasons with regular updates since July 2019, so we describe it as it stood on 26 October 2026, during its Shocktober season ("Clash Royale," n.d.; Supercell, 2026h). Table 2.1 collects the main facts.

Table 2.1. Identification of Clash Royale (as of 26 October 2026)

| Item | Details |
|---|---|
| Title | *Clash Royale* |
| Official website | [clashroyale.com](https://clashroyale.com), which redirects to [https://supercell.com/en/games/clashroyale/](https://supercell.com/en/games/clashroyale/) |
| Developer and publisher | Supercell (Helsinki, Finland), self-published |
| Release | Soft launch on iOS in January 2016 in a few countries; global release on iOS and Android on 2 March 2016 |
| Platforms | iOS, Android, and Windows PC through Google Play Games (since October 2023); no console version |
| Genre | Real-time strategy with collectible card, tower defence and MOBA elements; 1v1 duels on a two-lane portrait arena |
| Player modes | 1v1 as standard; 2v2; four-player Merge Tactics; wars between clans |
| Business model | Free-to-play with in-app purchases (Gems, offers, Pass Royale at US$11.99 per season); Google Play's rating and both store descriptions mention purchases that include random items; regional pricing in more than 100 countries since November 2025 |
| Technology | Titan, Supercell's in-house engine, used by all of its games |
| Age ratings | App Store 9+; ESRB Everyone 10+ (Google Play, United States) |
| Reception | Metacritic 85 from 13 critics (iOS) and a user score of 5.6; App Store 4.6/5 from 3.9 million ratings; Google Play 4.4/5 from 41.8 million reviews; Apple's iPhone Game of the Year 2016 |
| Commercial scale | Over 500 million installs on Google Play alone; more than US$4.9 billion lifetime player spending by March 2026, with 2025 its third-best year at US$646.8 million (AppMagic estimates) |

Sources: Supercell (n.d.-a, n.d.-b, n.d.-c, 2023c, 2025b, 2026b); Paananen (2026); "Clash Royale" (n.d.); Metacritic (n.d.); Astle (2026). Store figures are a snapshot from 26 October 2026. Revenue figures are third-party estimates, because Supercell does not publish revenue per game.

### 1.2 Why we chose it and how we analysed it

We wanted a game whose design is under visible pressure. Nearly ten years after release, *Clash Royale* had what Supercell's CEO called a historic 2025, with new players up by almost 500% (Paananen, 2026), and a few months later the team was reversing parts of its Level 16 and Heroes update after a backlash (Supercell, 2026f). Because Supercell publishes detailed patch notes and has discussed these mistakes openly, we can follow design decisions and their consequences instead of guessing.

We use the course's Layered Tetrad (Gibson, n.d., "The Layered Tetrad"), in which *aesthetics* means what the senses perceive and emotions are described through the player-centric design goals. Our evidence is documented rules, Supercell's posts and press coverage, not new playtests. Numbers from the community wiki or our own arithmetic are marked as such.

## 2. Concept and Premise

Two players each bring a deck of eight cards to a small arena split by a river. They spend Elixir, a resource that refills over time, to drop troops, buildings and spells, and each tries to destroy the other's towers within three minutes ("Clash Royale," n.d.; Supercell, n.d.-d, "Elixir"). Reviewers at launch called it a blend of real-time strategy, collectible card game, tower defence and MOBA, simplified for phones ("Clash Royale," n.d.). We think of it as a two-lane MOBA in which the heroes have been swapped for a hand of cards, or as a strategy game without a base or workers; the only economy in a match is the Elixir bar, which both players fill at the same speed.

It was Supercell's first spin-off from *Clash of Clans* (2012), reusing its troops, spells and defences alongside a royal cast of Princes, Knights and Baby Dragons ("Clash Royale," n.d.; Supercell, n.d.-a). Unlike *Clash of Clans*, which was designed for horizontal tablet screens, it was built for phones held vertically, and the older characters were redrawn for that format ("Clash Royale," n.d.).

There is no campaign and no plot. Two Kings face each other from their King Towers, each guarded by two Princess Towers, and a King joins the fight only when his own tower is hit or one of his Princess Towers falls (Clash Royale Wiki, n.d., "King's Tower"). In the course's terms, the inscribed narrative supplies a premise, settings and characters but no sequence of events (Gibson, n.d., "The Inscribed Layer"). What it does well is *mechanics reinforcement*. The Giant looks as heavy and slow as he plays, so a new player can guess a card's role from its character.

What story there is lives mostly outside the matches. The King's default emotes show him laughing, crying, angry or giving a thumbs-up (Clash Royale Wiki, n.d., "Emotes"), and each season's new card comes with a line of backstory, such as the Hero Ice Wizard, once frozen by an evolved Princess (Supercell, n.d.-d, "What's New? - September 2026"). Most of the characterisation, though, happens in marketing. Supercell's CEO wrote that the Barboltian campaign of February 2025, in which the Barbarian sang a love song with Michael Bolton, together with a free Barbarian Evolution, marked the start of the 2025 revival (Paananen, 2026).

## 3. Gameplay

### 3.1 A match, minute by minute

Figure 2.1 shows the arena. Each player holds four cards, can see the next one, and has an Elixir bar below the hand. According to the community wiki, both players start with 5 of a maximum 10 Elixir and regain about one point every 2.8 seconds (Clash Royale Wiki, n.d., "Elixir"). A full bar stops filling, so a player who waits too long wastes Elixir.

![Figure 2.1. The Clash Royale arena as the player sees it: each side has a King Tower and two Princess Towers, a river with two bridges splits the lanes, and the hand of four cards and the Elixir bar sit below the arena.](figures/fig6_clash_arena.png)

The rules split a match into phases (Supercell, n.d.-d, "Elixir"):

1. **Minutes 1 and 2, single Elixir.** Play is measured, since every card shown reveals part of a deck.
2. **Minute 3, double Elixir.** Pushes grow and decisions speed up. Pocket Gamer's launch review praised this "frantic final scramble" (Slater, 2016).
3. **Overtime.** If the Crowns are level, up to two minutes of sudden death follow, at double and then triple Elixir. If no tower falls, all towers lose health until the weakest one goes (Clash Royale Wiki, n.d., "Basics of Battle").

A match therefore lasts at most about five minutes, or less if a King Tower falls, and its tempo rises by rule whatever the players do. We think this is the game's best pacing decision, because the end of every match becomes its most intense part, even between two cautious players.

### 3.2 What a good turn looks like

There are no turns, but every placement is a move, and Supercell's own tips describe what makes one good. The central idea is the *positive Elixir trade*, stopping an attack with less Elixir than the attacker spent, as when The Log (2 Elixir) stops a Goblin Barrel (3 Elixir) (Supercell, n.d.-d, "1v1 Battle"). Surviving defenders then join a counter-attack that the opponent has to pay for. The same page explains the *card cycle* (a played card returns only after four others), building pushes from behind the King Tower, and letting a tower fall in exchange for one on the other side.

This is why we see Elixir as the heart of the game. It is money, time and tempo at once, and since both players earn it at the same rate, an Elixir lead can only come from spending it better.

### 3.3 The wider loops

Matches sit inside longer cycles, shown in Figure 2.2.

![Figure 2.2. Clash Royale's nested loops: the three-minute match, the daily session around Lucky Chests and events, and the long-term progression of cards, trophies and Ranked play.](figures/fig7_clash_loops.png)

**The daily session.** A "Play Again" button and a mode switcher keep the next match one tap away (Supercell, 2025a, 2025e). The first four wins each day bring a Magic Lucky Chest each, Gold comes only from a limited number of wins, and the first three battles add bonus Crowns to Pass Royale (Supercell, n.d.-d, "Daily Battle Rewards"). Events such as the 20-Win Challenge, which began on 26 October 2026, add side goals (Supercell, 2026h).

**The long term.** Over months, players upgrade cards towards Level 16, raise their Collection Level and climb Trophy Road through 32 arenas towards 14,000 Trophies, unlocking Ranked near the top (Supercell, 2026e, 2026g). Clan wars add a weekly rhythm.

Until March 2025, chest timers, which players could skip with Gems or Chest Keys, set the length of a session (Supercell, 2025a). In our reading, the daily cap now does that job in a friendlier way. A short session collects most rewards, and anything beyond it is played for Trophies, the clan or fun, although the cap still asks players to come back every day (Section 10.2).

## 4. Mechanics

The rules below are those of October 2026, summarised in Table 2.2 at the end of the section.

### 4.1 Elixir and timing

Elixir is the only resource in a match. It refills on a fixed schedule, and every card and every Hero ability has a price in it; the newest Hero abilities, for Ice Wizard and Electro Wizard, cost 2 Elixir on top of the card (Supercell, n.d.-d, "What's New? - September 2026", "Watt's New? - October 2026"). Since both sides follow the same schedule, a player who tracks the opponent's spending can estimate how much they have left. Supercell treats this as real information and has hidden both players' Elixir from spectators of Ranked and tournaments since June 2025 (Supercell, 2025e).

### 4.2 Cards, decks and the hand cycle

A deck holds eight cards plus a Tower Troop (Supercell, n.d.-d, "Cards & Decks", "Tower Troops"). Cards are troops, spells or buildings. Troops that attack only buildings, such as the Hog Rider, Royal Giant and Golem, are what players call *win conditions*, a deck's main way of hitting towers; the Goblin Barrel and Miner count too, since they can be placed anywhere (Supercell, n.d.-d, "1v1 Battle"). Cards come in five rarities, and Supercell counted 125 of them in May 2026 (Supercell, 2026g); by our count, two more have been released since. Players describe decks by average Elixir cost, from cheap *cycle* decks that return quickly to their win condition to heavy *beatdown* decks that build one big push behind a tank.

### 4.3 Towers, Crowns and victory

Each Princess Tower destroyed earns one Crown. Destroying the King Tower ends the match at once with three Crowns, and at full time the player with more Crowns wins (Clash Royale Wiki, n.d., "Basics of Battle"). According to the wiki, the King starts firing only when his tower is hit or a Princess Tower falls, and taking a Princess Tower opens a pocket of enemy ground where the attacker can now deploy (Clash Royale Wiki, n.d., "King's Tower", "Basics of Battle").

These two rules pull in opposite directions, which we find a neat piece of balance. The pocket is *positive feedback* that helps the player who is ahead, and the awakened King is *negative feedback* that helps the player who is behind. The course notes that positive feedback is usually frowned upon in multiplayer games, though it keeps them short (Gibson, n.d., "Math and Game Balance"); here it comes with a brake. Supercell also tunes the towers' role directly, and in June 2026 it cut almost every spell's damage to Crown Towers because passive play and spell cycling were deciding too many games, especially in Ranked (Supercell, 2026c). Since December 2023 even the Princess on each tower is a card, one of four Tower Troops that the opponent sees only when the battle starts (Clash Royale Wiki, n.d., "Cards"; Supercell, 2023a).

### 4.4 Card forms and special slots

A card normally plays in its plain form. Since March 2026, a deck has three special slots: an Evolution slot (unlocked at Arena 3), a Hero slot that also takes Champions (Arena 5) and a Wild slot for any form (Arena 10). There used to be four, and Supercell removed one to limit complexity (Supercell, n.d.-d, "Cards & Decks"; Supercell, 2026f).

- **Evolutions** (since June 2023) unlock with six Evolution Shards. In battle, the card has to be cycled a set number of times, shown by diamonds that turn purple, before its next play arrives in evolved form with an automatic extra ability (Supercell, n.d.-d, "Card Evolution").
- **Champions** (since October 2021) have an ability the player activates by paying Elixir. Since October 2025 they cycle like any other card (Supercell, 2025g).
- **Heroes** (since December 2025) are golden versions of existing cards with an ability the player taps and pays Elixir for (Supercell, n.d.-d, "Heroes"). Since March 2026, players have chosen their Hero with 200 Hero Coins instead of receiving a random one (Supercell, 2026f). In August 2026, almost all Hero and Champion abilities became single-use per deployment, because Supercell felt cooldowns added complexity without enough meaningful play (Supercell, 2026a).

Card forms add some of the best new decisions, such as whether two Elixir buys more as an ability or as another card. They also create the clearest power gap between accounts (Section 10).

### 4.5 Progression and economy

Cards level up to **Level 16**, added in November 2025, and each level raises damage and health (Supercell, n.d.-d, "Cards & Decks"). An upgrade costs Gold plus copies of the card or matching Wild Cards, and Gems can buy whatever is missing (Supercell, 2025d). Gold is the bottleneck. The step from Level 15 to 16 alone costs 120,000 Gold, and by our sum of Supercell's published tables, one Common card needs about 365,000 Gold to go from unlock to Level 16 (Supercell, 2025c).

Rewards come mainly from **Lucky Chests**, whose three or four taps can each upgrade the chest towards five stars, with published odds (Supercell, n.d.-d, "Lucky Chests & Boxes"). **Pass Royale** has a free track, with up to 75 Hero Coins a season, and a US$11.99 paid track that includes a choice of the season's new Hero, an Evolution or six Wild Evolution Shards (Supercell, n.d.-b; Supercell, n.d.-d, "Pass Royale", "Watt's New? - October 2026"; Supercell, 2026f). Since May 2026, long-term progress has been measured by a **Collection Level**, the sum of all card levels plus five per Evolution or Hero form. The King Tower Level, which sets tower strength, now rises by itself as cards are upgraded (Supercell, 2026g).

Much of the economy is defined by what has gone: chest timers, keys and the Season Shop in March 2025, Elite Wild Cards, Books and Magic Coins in November 2025, and the King's Journey in May 2026 (Supercell, 2025a, 2025c, 2026g). In July 2026 the official account promised there would never be a Level 17 (Ibnu, 2026).

### 4.6 Modes

- **Trophy Road**, the main 1v1 ladder, runs to 14,000 Trophies across 32 arenas. Matchmaking uses Trophies only, and card levels are neither capped nor taken into account (Supercell, n.d.-d, "1v1 Battle").
- **Ranked** has seven leagues and resets monthly. It opens at 13,000 Trophies according to the support page, while the blog schedule from July 2026 sets 13,500 for September and October (Supercell, n.d.-d, "Ranked"; Supercell, 2026i).
- **Challenges** and **Global Tournaments** cap cards and towers at Level 11 (Supercell, n.d.-d, "Classic Challenges", "Global Tournaments"), as do QR-code Quickplay and, according to the wiki, **2v2** (Clash Royale Wiki, n.d., "2v2"; Supercell, 2026e).
- **Merge Tactics** (June 2025) is a four-player, turn-based auto-battler built from the cancelled spin-off *Clash Mini* (Paananen, 2026; Supercell, 2025f).
- **Time-limited modes** rotate monthly, such as C.H.A.O.S, where players pick card modifiers mid-match, and Princess Gambit, played without a deck or a King (Supercell, 2026d, 2026e).
- **Clans** share cards through requests and donations, and Clan Wars 2 runs weekly, with up to four war decks per member that share no cards (Supercell, n.d.-d, "Requesting & Donating Cards", "About Clan Wars", "War Decks").

Table 2.2. Summary of Clash Royale's main systems (October 2026)

| System | Main resources | Constraints | Rewards |
|---|---|---|---|
| Elixir | Elixir bar (capped at 10) | Fixed refill rate; x2 in minute 3, x3 late in overtime | Tempo; positive Elixir trades |
| Deck and hand | 8 cards, 1 Tower Troop, 4 cards in hand | Card cycle; troops and buildings on the player's own half or in the pocket | Counters, combinations, out-cycling the opponent |
| Towers and Crowns | 2 Princess Towers, 1 King Tower | 3 minutes plus up to 2 of sudden death | Crowns; the King Tower ends the match with 3 |
| Card forms | Evolution Shards, Hero Coins, Champions | 3 special slots, unlocked at Arenas 3, 5 and 10 | Extra abilities in battle |
| Card levels | Gold, card copies, Wild Cards, Gems | Upgrade costs to Level 16; Gold from a limited number of wins a day | Stronger cards and towers; Collection Level milestones |
| Lucky Chests and Pass Royale | Daily wins, Crowns, US$11.99 paid track | First 4 wins a day; one pass per season | Cards, Gold, Wild Cards, a Hero or Evolution, cosmetics |
| Ladders | Trophies, Ranked steps | Trophy gates; monthly Ranked reset; entry at 13,000 to 13,500 Trophies | Arenas, badges, the Ranked Hall of Fame |
| Clans and Clan Wars | Card donations, war decks | Request limits; 4 war decks with no shared cards | Gold, clan rewards |

## 5. Objectives

Following the course, we sort the game's objectives by time scale in Table 2.3 (Gibson, n.d., "The Inscribed Layer").

Table 2.3. Objectives by time scale and how the game communicates them

| Time scale | Examples | How the game shows them |
|---|---|---|
| Short-term (seconds to one match) | Stop a push with a positive trade; take a Princess Tower; win the match | Tower health bars, the Elixir bar, the timer and its x2 and x3 markers, the Crown count |
| Mid-term (a day to a season) | Four daily wins for Magic Lucky Chests; Pass Royale tiers; an event such as the 20-Win Challenge; Clan War battle days; the next arena | The Pass Royale banner and track, event screens, the Trophy Road track |
| Long-term (months to years) | A Level 16 deck; Collection Level milestones; 14,000 Trophies; the Ranked Hall of Fame; Mastery badges and cosmetics | Collection Level and King Tower Level menus, Ranked leagues, badges |

The course points out that conflicting objectives create interesting decisions, and the short-term ones here conflict all the time, since defending one tower and attacking the other lane draw on the same Elixir. Mid-term goals mostly point the same way, as one win feeds the chests, the Pass and the Trophy count at once. The tension returns in the long term, because Gold spent on a new favourite card is not spent on the deck that already wins.

Almost every objective is explicit, with a counter and a reward attached. Self-set goals, such as mastering one deck, a personal Trophy target or climbing without paying, appear mainly among experienced players. The game offers little *autotelic* empowerment, where players invent their own goals, but strong *performative* empowerment, which the course links to real-time strategy games with large vocabularies of moves (Gibson, n.d., "Design Goals"). A deck is learned like an instrument.

Judged by the course's criteria for direct guidance (immediacy, scarcity, brevity and clarity; Gibson, n.d., "Guiding the Player"), the game does well on immediacy, because features now unlock by arena, so the Evolution slot, Heroes and the Wild slot arrive one at a time (Supercell, 2026f, 2026g). It does badly on scarcity, which the course explains as not flooding the player with messages and missions at the same time. On 26 October 2026, for example, the Album Event, at least two C.H.A.O.S variants and the 20-Win Challenge were all running, each with its own call to action, on top of the Pass, Ranked and Merge Tactics (Supercell, 2026h).

## 6. Controls

Table 2.4. Main controls (touch; on PC the mouse acts as the finger)

| Action | Input | What the player sees |
|---|---|---|
| Deploy a troop or building | Drag a card from the hand onto the player's own half and release | Ground where the card cannot go is shaded red while dragging |
| Cast a spell | Drag the spell card onto the arena; most spells can go anywhere | The spell's radius before release |
| Use a Hero or Champion ability | Tap the ability icon at the bottom of the screen | The icon shows the Elixir cost; it can sit bottom-left, bottom-right or both |
| Send an emote | Tap the emote button, then an emote | An emote deck of 8, with more behind an arrow |
| Mute the opponent | Tap the emote button, then Mute | The opponent's emotes are hidden |
| Start another battle | Tap "Play Again" after a battle | Matchmaking starts at once in the same mode |

Sources: Clash Royale Wiki (n.d., "Basics of Battle"); Supercell (n.d.-d, "Heroes", "Emotes"); Supercell (2023c, 2025a).

The control scheme is drag and drop, about the smallest set of inputs a real-time strategy game can have. Troops and buildings go on the player's own half, or into the pocket after a tower falls, while most spells can go anywhere, and so can the Miner and the Goblin Drill (Clash Royale Wiki, n.d., "Cards"; Supercell, n.d.-d, "1v1 Battle"). Players can choose where the ability buttons sit, the closest thing the game has to a left- or right-handed option (Supercell, n.d.-d, "Heroes"), and can talk to opponents only through emotes and a few fixed phrases (Clash Royale Wiki, n.d., "Emotes").

The simplicity hides a lot of precision. Placement works tile by tile; the wiki, for instance, advises putting a building in the middle so that a tank heading for a tower walks into range of both Princess Towers (Clash Royale Wiki, n.d., "Tower Princess"). Timing matters as much, and a defence placed a moment late lets the attacker through. In our analysis, the hardest physical part on a phone is that the dragging finger covers the very spot it is aiming at. The red shading shows where a card may go, but not the exact tile.

We see two usability problems. The App Store listing says the developer has not indicated any accessibility features (Supercell, n.d.-b), and we found no official mention of a colour-blind mode, text scaling or control remapping, although we cannot prove they are absent. Each Hero or Champion on the field also adds another button to the small area that already holds the hand.

## 7. Visual and Audio Design

**Art style.** The game uses the Clash series' cartoon style of chunky characters, bright colours and simple props, which PCMag's launch review praised for its cheerful character (Minor, 2016, as cited in "Clash Royale," n.d.). In our view the style serves readability first. A unit on a phone screen is tiny, yet a Giant, a swarm of Skeletons and a Balloon are recognisable by shape alone. The website and trailers use the same style, the consistency the course asks for across everything a player sees (Gibson, n.d., "The Inscribed Layer").

**Layout and colour.** The player's side is at the bottom of the portrait screen, so forward always means up. According to the wiki, the player's side is blue and the opponent's red, and red also shades ground where a card cannot go (Clash Royale Wiki, n.d., "King's Tower", "Basics of Battle"). Heroes are gold, and Evolutions glow purple, with diamonds on the card counting down to the next evolved play (Supercell, n.d.-d, "Heroes", "Card Evolution").

**Sound.** In the course's terms, sound effects alert the player and music sets the mood (Gibson, n.d., "The Inscribed Layer"). Battles have short looping music with a separate overtime track, Evolutions have their own deploy sound (Clash Royale Wiki, n.d., "Basics of Battle", "Card Evolution"), and the King's emotes are voiced. Supercell even held a hog-calling competition among players, whose winning call was to become the Royal Hogs Evolution's deploy sound (Supercell, 2025d). There is no spoken dialogue.

**What works and what does not.** Because information is carried by shape and colour, the game should stay playable with the sound off, which suits phones used in public. Against this, Evolutions, Heroes, Champions and Tower Troops keep adding visual states to the same small screen. Sides and forbidden ground are also marked mainly by colour. Red and blue are a fairly safe pair for most colour-blind players, and the sides also differ by position, but we found no second cue for the red shading on forbidden ground, a case the course asks designers to plan for (Gibson, n.d., "The Dynamic Layer").

## 8. Player Experience

**Structured conflict and flow.** The core experience is *agon*, competitive play, inside what the course calls structured conflict: two players, equal Elixir, fixed rules and a clock (Gibson, n.d., "Design Goals"). Trophy-based matchmaking should keep most matches inside the flow channel between boredom and frustration, although a large gap in card levels can push a match out of it (see "The money question" below). Each match also ends long before the twenty minutes after which, the course says, optimal challenge becomes exhausting. The risk lies in chaining matches. Game Informer's launch review warned that a five-minute session could swallow an hour (Tack, 2016, as cited in "Clash Royale," n.d.), and a *Washington Post* columnist later planned to quit because the game had filled every idle moment (Bai, 2022, as cited in "Clash Royale," n.d.).

**Fiero and tilt.** *Fiero*, personal triumph over adversity, is one of the desires that the course says can make a game fulfilling (Gibson, n.d., "Design Goals"), and it has many sources here, such as a three-Crown win, a big push stopped with a cheap card or the last tower taken in sudden death. Its opposite is what players call tilt, the frustration that builds up over a losing streak. In a symmetric duel there is little to blame a loss on except one's own play or the opponent's card levels, and Supercell's help page itself recommends a break during a losing streak (Supercell, n.d.-d, "1v1 Battle").

**Luck and skill.** Inside the arena, chance plays a small part, because both players get the same Elixir and see the same board. The one random element we found in a normal battle is the opening hand, since the first four cards are drawn from the deck at random (Clash Royale Wiki, n.d., "Basics of Battle"). Most of the chance sits around the battle instead, in the opponent and deck that matchmaking produces and in what a Lucky Chest drops. Tapping a chest to see whether it climbs to five stars is a small, designed dose of *alea*.

**Social pressure.** Soon after launch, players were using the laughing King emote to mock beaten opponents (Know Your Meme, n.d.). Supercell's main answer has been a mute button. Clans, 2v2 and weekly wars give the social side a friendlier shape, and Supercell's CEO wrote that in 2025 the game once again became something people played with friends (Paananen, 2026). Among Bartle's player types (Gibson, n.d., "The Dynamic Layer"), the game serves **Killers** and **Achievers** best. Killers, who in the course's terms want to provoke and dominate other players, get a duel every match and the laughing King to taunt with, and Achievers get Trophies, Ranked leagues and the Collection Level to chase. **Socializers** are served through clans, and **Explorers** least, mainly through rotating modes and deck experiments.

**The money question.** On Trophy Road, card levels are uncapped and ignored by matchmaking, so a Level 16 deck can meet a Level 13 deck, and Gems can now buy upgrades outright. We summed Supercell's Gem price table (Supercell, 2025d) for a deck of two Commons, two Rares, two Epics, a Legendary and a Champion. Taking it from nothing to Level 16 with Gems alone would cost about 95,000 Gems, roughly US$680 even at the cheapest rate per Gem listed on the wiki (Clash Royale Wiki, n.d., "Gems"). This rough estimate is our own; free resources and card copies would lower it, and smaller Gem packs would raise it. It does show why the pay-to-win charge, which reviewers have made since 2016, has not gone away ("Clash Royale," n.d.). In fairness, many modes cap cards at Level 11, and in March 2026 every player at Arena 5 or above got a free Hero (Supercell, 2026f).

## 9. Layered Tetrad Analysis

### 9.1 Inscribed layer

**Mechanics.** The player interaction patterns are Player vs. Player in 1v1, Team Competition in 2v2 and Clan Wars, Multilateral Competition in Merge Tactics, and Single Player vs. Game against Training Camp bots (Gibson, n.d., "The Inscribed Layer"). The *boundaries* are the edges of the arena and the clock. Inside them, the *space* is split by a river whose two bridges make two lanes, and taking a tower opens the pocket. The *resources* split into assets (cards, towers) and attributes (Elixir, hit points, levels, Trophies, Gold). The *tables* are unusually public, since Supercell publishes upgrade costs, chest odds and every balance change.

**Aesthetics, narrative and technology.** Sections 7 and 2 cover the aesthetics and the narrative frame. The game runs on Titan, the engine shared by every Supercell game, which was built to run on a wide range of phones down to old, cheap Android devices (Supercell, 2026b).

### 9.2 Dynamic layer

**Mechanics.** The *procedures* are drags, taps and timing; the *strategies* include positive trades, cycling and tower trading. Their *emergent behaviour* is what players call the meta, the decks that dominate after each balance change. In 2026, the four Spirit cards, cheap 1-Elixir troops, had a combined use rate of 53% among the top 200 players, and several Evolutions had been dominant for over a year (Supercell, 2026a). Monthly balance changes are how Supercell steers this layer, a live case of the course's point that changing a number changes the game. Play is *meaningful* (Gibson, n.d., "The Dynamic Layer"): actions are *discernible*, since health bars drop and Crowns appear, and *integrated*, since an Elixir lead from one trade carries into the next push and can decide who takes a tower. *Outcomes* are immediate (a trade won or lost), quest-like (daily chests) and cumulative (Trophies). Each battle ends in a final outcome, but the game as a whole never does.

**Aesthetics, narrative and technology.** Spell effects are generated during play, and the music switches to its overtime track when sudden death starts, a simple form of the procedural music the course describes. The play environment is a small screen, often in public and often muted. The *emergent narrative* is each player's own story of a match, such as a comeback in sudden death or a rivalry in a clan war. At runtime the game depends on real-time networking and matchmaking. It also runs computer-controlled opponents, which the course counts as dynamic technology, in the Training Camp and Practice Mode (Supercell, n.d.-d, "Training Camp & Practice Mode").

### 9.3 Cultural layer

**Mechanics and technology.** We found no player mods in the course's sense; player creativity goes into decks and tools. Fan-run sites such as [RoyaleAPI](https://royaleapi.com) and [Deck Shop](https://www.deckshop.pro) track statistics and rate decks, which makes them player-made game tools in the course's terms (Gibson, n.d., "The Cultural Layer"), and Supercell runs an official developer API ([developer.clashroyale.com](https://developer.clashroyale.com)) for outside developers.

**Aesthetics and narrative.** Competitive play is the main cultural aesthetic, gameplay watched as a performance. The broadcasts themselves are Supercell's own product (see below); the play and its audience belong to this layer. The first world championship, in London in 2017, drew 27 million players to its in-game qualifier, and the 2025 Clash Royale League World Finals peaked at over 698,000 viewers ("Clash Royale," n.d.). The laughing King became a meme well beyond the game (Know Your Meme, n.d.). Creators and the press tell the game's stories: Supercell's CEO credited the streamer Jynxzi with bringing the game back to cultural relevance in 2025 (Paananen, 2026), and the trade press covered the later backlash in detail (Chapple, 2026; Long, 2026).

**Cultural impact.** *The Guardian* recommended the game in 2020 as a way to stay connected with friends during lockdown (Dredge, 2020, as cited in "Clash Royale," n.d.). Against that stand compulsive play (Section 8) and monetisation. The course cites *Meguerian v. Apple*, in which children were tricked into in-game spending, as a warning against preying on players' weaknesses (Gibson, n.d., "The Cultural Layer"). *Clash Royale* labels its random-item purchases and publishes its odds, but its rewards still rest on chance and paid shortcuts.

**Authorised transmedia** belongs, in the course's view, to the inscribed layer of new products, so we list it separately. For *Clash Royale* the clearest case is the official Clash Royale League broadcasts ("Clash Royale," n.d.). The videos and trailers on the official site (Supercell, n.d.-a) and campaigns such as Barboltian (Paananen, 2026) are advertising, which the course counts as part of the game's own inscribed aesthetics (Gibson, n.d., "The Inscribed Layer").

### 9.4 Summary

Table 2.5. Clash Royale in the Layered Tetrad (summary)

| Element | Inscribed | Dynamic | Cultural |
|---|---|---|---|
| Mechanics | Elixir schedule, 8-card decks, towers and Crowns, card forms, levels to 16, modes from 1v1 to four players | Positive trades, card cycle, tower trading; a meta shaped by monthly balance changes; a final outcome only for each battle | No player mods found; player backlash that led Supercell to change rules (Section 10.2) |
| Aesthetics | Clash cartoon style, portrait arena, red and blue sides, gold Heroes, purple Evolutions, short battle music | Spell effects; the switch to overtime music; small, often muted screens in public places | Top players' matches watched as performance; the laughing King meme |
| Narrative | Two Kings in their towers; Clash characters; seasonal blurbs and Album pictures | Comebacks, rivalries and clan wars as emergent stories | Creator and press stories, such as the 2025 revival and the 2026 backlash |
| Technology | Titan engine; iOS, Android and PC clients | Real-time networking, matchmaking, practice bots | Player-made stats and deck tools; an official API for outside developers |

## 10. Critical Evaluation

### 10.1 Strengths

1. **A deep game in a small box.** One resource, eight cards and three minutes produce a long series of interesting decisions, many of them double-edged, such as whether to defend a tower or trade it. Reviewers praised the mix of easy access and depth from the start ("Clash Royale," n.d.), and Eurogamer named it a game of the decade for its focused eight-card decks and a simple strategy that can be refined for years (Donlan, 2019, as cited in "Clash Royale," n.d.).
2. **Pacing written into the rules.** The Elixir schedule and sudden-death overtime give every match a rising curve and a natural break after a few minutes, as the course's advice on breaks in flow suggests.
3. **A visual language built for a small screen.** Distinct silhouettes, a portrait layout and consistent colour coding make a crowded fight readable at a glance (Section 7).
4. **Social and competitive structure at every scale.** Clans, 2v2, weekly Clan Wars and a world championship scene since 2017 give players reasons to stay beyond the ladder, and the course notes that community can hold players longer than narrative or mechanics (Gibson, n.d., "Design Goals").
5. **A team willing to remove systems.** Supercell deleted chest timers, made Heroes a choice, cut a special slot, made abilities single-use, lowered the Ranked requirement and promised no Level 17 (Ibnu, 2026; Supercell, 2025a, 2026a, 2026f, 2026i). Already in February 2026, the CEO traced the 2025 revival partly to earlier simplification that removed extraneous systems (Paananen, 2026), and AppMagic estimates that player spending in 2025 rose by 149% (Astle, 2026). This is the other side of weakness 2, since some of what was removed had only just been added.

### 10.2 Weaknesses

1. **Pay-to-progress pressure and level gaps.** As Section 8 showed, levels are power on an uncapped ladder that ignores them in matchmaking, and Gems can buy upgrades. Supercell itself acknowledged "concerns about the fairness" of a second Evolution slot in 2024 (Supercell, 2024). It gave the slot only to King Tower Level 15 players and noted that 22% of battles were between Level 14 and Level 15 players, so a player with one Evolution could meet one with two.
2. **Moving goalposts and lost trust.** The level cap rose to 15 in 2023 and to 16 in 2025, Elite Wild Cards came and went within two and a half years, and Hero unlocks went from random to chosen within four months of launch (Supercell, 2023b, 2025c, 2026f). The 2023 cuts to 2v2 rewards and higher Pass prices had already caused a backlash (Rees, 2023), and in July 2026 Supercell lowered the Ranked requirement only after complaints that it had been rising by 500 Trophies a month (Supercell, 2026i). At Gamescom 2026, Supercell's team said Heroes "quickly turned into villains" with players, and that removing the Season Shop without warning taught it never to surprise the community (Chapple, 2026). Trust, they added, is easy to break and slow to rebuild (Long, 2026).
3. **Complexity creep.** Champions, Evolutions, Heroes, Tower Troops, the Wild slot and ability buttons have all arrived since 2021. Supercell's own fixes, fewer slots and simpler abilities, confirm the problem, and the dominance of a few Evolutions for over a year suggests that more parts did not bring a wider meta (Supercell, 2026a, 2026f).
4. **Reliance on events and the fear of missing out.** Many rewards are tied to a time window. In October 2026, for example, the new Electro Giant Evolution is free only through an Album Event that ends on 2 November (Supercell, 2026h), and the daily chests need four wins every day. Catch-up rewards for missed days are still in testing and worth less than the daily ones (Supercell, n.d.-d, "Daily Battle Rewards"). In our reading, this rewards daily presence more than skill, which sits poorly with the course's call to respect players' time (Gibson, n.d., "The Layered Tetrad").
5. **Accessibility gaps.** No accessibility features are declared on the App Store (Supercell, n.d.-b), forbidden ground seems to be shown by colour alone, and placement demands fine, fast finger control.
6. **Almost no narrative.** The characters have more personality in advertising than in the game. This is partly a deliberate choice, but the course notes that narrative grabs attention more easily than mechanics (Gibson, n.d., "Design Goals"), so the game gives up a hook for players who are not already drawn to competition.

### 10.3 Possible improvements

Each proposal targets one weakness and builds on something the game already has. Table 2.6 gives the expected effect and the trade-off of each.

Table 2.6. Weaknesses, proposed improvements, expected effects and trade-offs

| Weakness | Proposed improvement | Expected effect | Risk or trade-off |
|---|---|---|---|
| 1. Level gaps | On Trophy Road, prefer opponents within one King Tower Level and widen the search only after a set waiting time; or extend to the upper arenas the level boost of Seasonal Arena 2, the second stage of the ladder beyond 14,000 Trophies, where every card below Level 15 is raised to Level 15 (Supercell, n.d.-d, "Seasonal Trophy Road") | Fewer matches decided by levels; losses feel fair | Longer queues; less reason to buy upgrades; some players may hold back upgrades to get easier opponents |
| 2. Lost trust | A published progression charter: announce economy changes a full season ahead with conversion previews, and extend the July 2026 promise of no new levels to currencies | Players can plan, and changes stop arriving as surprises | Less freedom to react quickly; the charter limits future monetisation |
| 3. Complexity creep | Teach each form at the arena where it unlocks with a short bot lesson in the Training Camp, following the course's sequencing from isolated introduction to expansion (Gibson, n.d., "Guiding the Player"); add a permanent Classic ladder without special slots | Easier onboarding; a clean skill test for players who want one | A Classic ladder splits the player pool and lowers demand for card forms |
| 4. Events and fear of missing out | Make every event reward obtainable later for Gold, with no new currency, and measure the chest goal over a week instead of a day | Less pressure to log in daily; returning players are not punished | Lower daily activity; events feel less urgent; Gold spent on old rewards is not spent on upgrades |
| 5. Accessibility gaps | Colour-blind palettes with shape markers for each side, adjustable interface size, and an optional drag offset that shows the unit above the finger; list the features on the store pages | More players can play comfortably; fewer misplaced cards | Development and testing cost; an offset may change the competitive feel, so it must be optional |
| 6. Little narrative | Keep past Album Events in a permanent gallery, add a few lines of character lore to each card in the collection, and introduce characters in the Training Camp | Earlier attachment to the characters; more for players who come for story | Writing and art cost; little effect on competitive players |

All six would need testing first. Supercell already trials large changes in limited form, as with regional pricing (Supercell, 2025b), and the onboarding proposals should be tested with tissue playtesters, who play a game only once and so can judge a tutorial as a new player would (Gibson, n.d., "Game Testing").

## 11. Conclusion

In our judgement, *Clash Royale* has one of the best competitive cores on mobile. Its strength is the battle itself, where equal Elixir and a clock that speeds up force a real decision every few seconds, and the visual design keeps those decisions readable on a phone. Most of its problems sit around the battle, in levels that turn spending into power on the main ladder and in an economy that has changed so often that players stopped trusting it. Inside the arena, card forms have added depth but also clutter and imbalance. The changes of 2025 and 2026 show a team that can simplify and listen, and a fairer ladder would be the most useful next step. If the arena were the whole game, there would be much less to criticise.

## References

Astle, A. (2026, March 10). *Clash Royale celebrates 10 years and $4.9bn in player spending after resurgence*. PocketGamer.biz. https://www.pocketgamer.biz/clash-royale-celebrates-10-years-and-49bn-in-player-spending-after-resurgence/

Chapple, C. (2026, August 24). *"We killed Clash Royale!": What Supercell learned from failed updates*. PocketGamer.biz. https://pocketgamer.biz/we-killed-clash-royale-what-supercell-learned-from-failed-updates/

Clash Royale. (n.d.). In *Wikipedia*. Retrieved October 26, 2026, from https://en.wikipedia.org/wiki/Clash_Royale

Clash Royale Wiki. (n.d.). *Clash Royale Wiki* [Community wiki; pages are cited by title in the text]. Fandom. Retrieved October 26, 2026, from https://clashroyale.fandom.com/

Gibson, J. (n.d.). *Introduction to game design, prototyping, and development* [Lecture slides, chapters "Thinking Like a Designer" to "The Agile Mentality"]. Course materials.

Ibnu, D. (2026, July 5). *Clash Royale promises no Level 17 and no new levels ever, hands out King's final gift*. ShaneTheGamer. https://www.shanethegamer.com/news/clash-royale-no-level-17-no-new-levels-kings-final-gift/

Know Your Meme. (n.d.). *Clash Royale King laughing / He he he haw*. Retrieved October 26, 2026, from https://knowyourmeme.com/memes/clash-royale-king-laughing-he-he-he-haw

Long, N. (2026, August 24). *"How did we misjudge this so badly…?" What Supercell learned from upsetting Clash Royale players*. mobilegamer.biz. https://mobilegamer.biz/how-did-we-misjudge-this-so-badly-what-supercell-learned-from-its-fierce-clash-royale-community/

Metacritic. (n.d.). *Clash Royale* [Critic and user scores]. Retrieved October 26, 2026, from https://www.metacritic.com/game/clash-royale/

Paananen, I. (2026, February 10). *The best games haven't been made yet* [Annual CEO letter, with an addendum of February 12, 2026]. Supercell. https://supercell.com/en/news/the-best-games-havent-been-made-yet/

Rees, L. (2023, March 31). *Clash Royale faces backlash following latest update*. PocketGamer.biz. https://www.pocketgamer.biz/clash-royale-faces-backlash-following-latest-update/

Slater, H. (2016, March 2). *Clash Royale - Get ready to rumble, and then rumble* [Review]. Pocket Gamer. https://www.pocketgamer.com/clash-royale/review/

Supercell. (n.d.-a). *Clash Royale* [Official game website]. Retrieved October 26, 2026, from https://supercell.com/en/games/clashroyale/

Supercell. (n.d.-b). *Clash Royale* [Mobile app listing]. App Store. Retrieved October 26, 2026, from https://apps.apple.com/us/app/clash-royale/id1053012308

Supercell. (n.d.-c). *Clash Royale* [Mobile app listing]. Google Play. Retrieved October 26, 2026, from https://play.google.com/store/apps/details?id=com.supercell.clashroyale

Supercell. (n.d.-d). *Clash Royale help and support* [Support articles; cited by title in the text]. Retrieved October 26, 2026, from https://support.supercell.com/clash-royale/en/

Supercell. (2023a, December 12). *Game update - December 13*. Clash Royale Blog. https://supercell.com/en/games/clashroyale/blog/release-notes/game-update-december-13/

Supercell. (2023b, June 12). *How to get Elite Levels (Level 15)*. Clash Royale Blog. https://supercell.com/en/games/clashroyale/blog/news/how-to-get-elite-levels-level-15-2/

Supercell. (2023c, October 23). *Play Clash Royale on PC!* Clash Royale Blog. https://supercell.com/en/games/clashroyale/blog/news/play-clash-royale-pc/

Supercell. (2024, February 3). *Second Evolution slot for King Tower Level 15 players*. Clash Royale Blog. https://supercell.com/en/games/clashroyale/blog/news/second-evolution-slot-for-king-tower-level-15-players/

Supercell. (2025a, March 31). *April update!* Clash Royale Blog. https://supercell.com/en/games/clashroyale/blog/release-notes/april-update/

Supercell. (2025b, November 12). *Clash Royale is rolling out regional pricing – globally*. https://supercell.com/en/news/clash-royale-regional-pricing-global/

Supercell. (2025c, November 10). *Coming in the next update…* Clash Royale Blog. https://supercell.com/en/games/clashroyale/blog/news/coming-in-the-next-update/

Supercell. (2025d, November 21). *December update 2025*. Clash Royale Blog. https://supercell.com/en/games/clashroyale/blog/release-notes/december-update-2025/

Supercell. (2025e, June 28). *June update 2025*. Clash Royale Blog. https://supercell.com/en/games/clashroyale/blog/release-notes/june-update-2025/

Supercell. (2025f, June 29). *New game mode: Merge Tactics!* Clash Royale Blog. https://supercell.com/en/games/clashroyale/blog/release-notes/new-game-mode-merge-tactics/

Supercell. (2025g, September 26). *October update 2025*. Clash Royale Blog. https://supercell.com/en/games/clashroyale/blog/release-notes/october-update-2025/

Supercell. (2026a, August 4). *August balance changes*. Clash Royale Blog. https://supercell.com/en/games/clashroyale/blog/news/final-august-balance-changes-826/

Supercell. (2026b, April 7). *The engine behind every Supercell game (and why you've never heard of it)*. https://supercell.com/en/news/game-engine-called-titan/

Supercell. (2026c, June 1). *June balance changes*. Clash Royale Blog. https://supercell.com/en/games/clashroyale/blog/release-notes/june-balance-changes-2026/

Supercell. (2026d, May 21). *June update 2026*. Clash Royale Blog. https://supercell.com/en/games/clashroyale/blog/release-notes/june-update-2026/

Supercell. (2026e, February 23). *March update 2026*. Clash Royale Blog. https://supercell.com/en/games/clashroyale/blog/release-notes/march-update-2026/

Supercell. (2026f, March 16). *Mid-March update*. Clash Royale Blog. https://supercell.com/en/games/clashroyale/blog/news/mid-march-update/

Supercell. (2026g, May 13). *New Collection Levels & Mastery changes*. Clash Royale Blog. https://supercell.com/en/games/clashroyale/blog/news/new-collection-levels-and-mastery-changes/

Supercell. (2026h, October 5). *New season: Shocktober!* Clash Royale Blog. https://supercell.com/en/games/clashroyale/blog/release-notes/new-season-shocktober/

Supercell. (2026i, July 14). *Update to Ranked Trophy requirements*. Clash Royale Blog. https://supercell.com/en/games/clashroyale/blog/news/update-to-ranked-trophy-requirements/
