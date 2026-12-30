using UnityEngine;

// All tuning numbers for weapons, classes and block materials live here.

public class WeaponDef {
    public WeaponId id;
    public HeroClass heroClass;
    public int slot;                 // 0..3 inside the class
    public string name;              // short name for the weapon bar
    public string title;             // e.g. "Thor — Mjolnir"
    public string description;       // one line for tooltips
    public string activateHint;      // shown while it flies; null = no mid-air click
    public bool selfCast;            // used on yourself (cloak, space warp): one click fires, no aiming
    public int cooldown;             // turns of the owner before it can be used again
    public float minSpeed, maxSpeed; // launch speed range in m/s
    public float gravityScale = 1f;  // multiplies World.Gravity
    public float windFactor = 1f;    // multiplies the wind acceleration
    public float damage;             // direct / per-block / per-blast damage
    public float radius;             // blast or effect radius
    public float force;              // blast velocity change (m/s) for a 1 kg body at the centre (see Explosion)
    public float pierce;             // pierce budget (0 = none, wood costs 1)
    public ArcPreference arc = ArcPreference.Any;
    public Color color = Color.white;

    public bool CanActivate => activateHint != null;
}

public static class WeaponDefs {
    static WeaponDef[] all;

    public static WeaponDef Get(WeaponId id) { Init(); return all[(int)id]; }

    public static WeaponDef ForClass(HeroClass c, int slot) { Init(); return all[(int)c * 4 + slot]; }

    public static WeaponDef[] All { get { Init(); return all; } }

    static void Init() {
        if (all != null) return;
        all = new WeaponDef[Classes.Count * 4];
        // ---------------------------------------------------------------- Soldier
        Add(new WeaponDef { id = WeaponId.GrapplingHook, name = "Hook", title = "Grappling Hook",
            description = "A hook on a rope: it catches the first block or commander it hits and yanks it out towards you.",
            cooldown = 0, minSpeed = 16, maxSpeed = 40, gravityScale = 0.8f, windFactor = 0.3f,
            damage = 32, force = 18, arc = ArcPreference.Low, color = Hex("C9B07A") });
        Add(new WeaponDef { id = WeaponId.Bomb, name = "Bomb", title = "Fuse Bomb",
            description = "Bouncing fuse bomb with a big blast. Click to detonate it early.",
            activateHint = "Click to DETONATE",
            cooldown = 1, minSpeed = 12, maxSpeed = 33, gravityScale = 1f, windFactor = 0.8f,
            damage = 150, radius = 5f, force = 14, arc = ArcPreference.Low, color = Hex("FF8A3D") });   // a high lob outlasts the fuse
        Add(new WeaponDef { id = WeaponId.Drone, name = "Drone", title = "Kamikaze Drone",
            description = "An explosive drone that follows your mouse in flight. Click to blow it up; it also explodes on contact.",
            activateHint = "Steer with the MOUSE, click to BLOW UP",
            cooldown = 2, minSpeed = 10, maxSpeed = 26, gravityScale = 0.6f, windFactor = 0f,
            damage = 88, radius = 3.4f, force = 10, arc = ArcPreference.Low, color = Hex("5ED0FF") });
        Add(new WeaponDef { id = WeaponId.Airstrike, name = "Airstrike", title = "Airstrike",
            description = "Throw a red smoke flare: a bomber sweeps over and drops a row of five bombs across it.",
            cooldown = 3, minSpeed = 12, maxSpeed = 32, gravityScale = 1f, windFactor = 0.5f,
            damage = 64, radius = 3.4f, force = 9, arc = ArcPreference.Any, color = Hex("FF4B3E") });
        // ---------------------------------------------------------------- Wizard
        Add(new WeaponDef { id = WeaponId.Fireball, name = "Fireball", title = "Fireball",
            description = "Explodes on contact and sets wood ablaze. Fire spreads to touching wood.",
            cooldown = 0, minSpeed = 14, maxSpeed = 34, gravityScale = 0.85f, windFactor = 0.9f,
            damage = 60, radius = 2.8f, force = 9, arc = ArcPreference.Any, color = Hex("FF7A1A") });
        Add(new WeaponDef { id = WeaponId.Lightning, name = "Lightning", title = "Lightning Orb",
            description = "Click (or hit) to call a bolt down that column. It chains to metal and commanders.",
            activateHint = "Click to STRIKE",
            cooldown = 1, minSpeed = 14, maxSpeed = 34, gravityScale = 0.8f, windFactor = 0.9f,
            damage = 85, radius = 4.5f, force = 5, arc = ArcPreference.Any, color = Hex("7FD8FF") });
        Add(new WeaponDef { id = WeaponId.MeteorOrb, name = "Meteor", title = "Meteor Orb",
            description = "Opens a portal in the sky: seven burning meteors rain around the spot.",
            activateHint = "Click to OPEN the portal",
            cooldown = 2, minSpeed = 14, maxSpeed = 34, gravityScale = 0.9f, windFactor = 1f,
            damage = 42, radius = 2.2f, force = 8, arc = ArcPreference.High, color = Hex("FFB347") });
        Add(new WeaponDef { id = WeaponId.VoidOrb, name = "Void", title = "Void Orb",
            description = "A black hole pulls the fortress in, crushes it, then bursts.",
            activateHint = "Click to COLLAPSE space",
            cooldown = 3, minSpeed = 12, maxSpeed = 33, gravityScale = 0.8f, windFactor = 0.8f,
            damage = 45, radius = 7f, force = 12, arc = ArcPreference.Any, color = Hex("B07CFF") });
        // ---------------------------------------------------------------- God
        Add(new WeaponDef { id = WeaponId.LokiDaggers, name = "Loki", title = "Loki — Trickster Daggers",
            description = "Four daggers in a fan: one real, three illusions. Each pierces two blocks.",
            cooldown = 0, minSpeed = 16, maxSpeed = 40, gravityScale = 0.6f, windFactor = 0.3f,
            damage = 30, pierce = 2f, arc = ArcPreference.Low, color = Hex("5FD38A") });
        Add(new WeaponDef { id = WeaponId.Mjolnir, name = "Thor", title = "Thor — Mjolnir",
            description = "Smashes through blocks, calls lightning on impact, then flies back to Thor.",
            cooldown = 1, minSpeed = 14, maxSpeed = 36, gravityScale = 1f, windFactor = 0.2f,
            damage = 70, radius = 3.2f, force = 12, arc = ArcPreference.Any, color = Hex("9FC3FF") });
        Add(new WeaponDef { id = WeaponId.Gjallarhorn, name = "Heimdall", title = "Heimdall — Gjallarhorn",
            description = "On impact or click the horn sounds: a rainbow shockwave hurls blocks away.",
            activateHint = "Click to SOUND the horn",
            cooldown = 2, minSpeed = 14, maxSpeed = 34, gravityScale = 0.9f, windFactor = 0.7f,
            damage = 30, radius = 8f, force = 22, arc = ArcPreference.High, color = Hex("FFE066") });
        Add(new WeaponDef { id = WeaponId.Gungnir, name = "Odin", title = "Odin — Gungnir",
            description = "The spear that never misses: homes onto a commander and pierces everything.",
            cooldown = 3, minSpeed = 18, maxSpeed = 40, gravityScale = 0.75f, windFactor = 0f,
            damage = 30, pierce = 99f, arc = ArcPreference.High, color = Hex("FFD24A") });   // it never misses, so it hits gently (with the burst ~40)
        // ---------------------------------------------------------------- Vampire
        Add(new WeaponDef { id = WeaponId.BatSwarm, name = "Bats", title = "Bat Swarm",
            description = "A swarm of bats dives at the enemy's blocks; the bats that go for the commander bite their way through his walls.",
            activateHint = "Click to RELEASE the bats",
            cooldown = 0, minSpeed = 14, maxSpeed = 34, gravityScale = 0.5f, windFactor = 0.6f,
            damage = 12, arc = ArcPreference.Any, color = Hex("8C2F45") });
        Add(new WeaponDef { id = WeaponId.VampireFang, name = "Fang", title = "Vampire Fang",
            description = "A thrown fang that pierces up to five blocks (fewer stone or metal). If it bites a commander it drains 30% of his maximum health into yours.",
            cooldown = 1, minSpeed = 18, maxSpeed = 42, gravityScale = 0.6f, windFactor = 0.3f,
            damage = 25, pierce = 5f, arc = ArcPreference.Low, color = Hex("EDE6D6") });
        Add(new WeaponDef { id = WeaponId.Candelabra, name = "Candelabra", title = "Burning Candelabra",
            description = "A spinning candelabra smashes through two blocks, then its three flames burst in fiery blasts and set wood alight.",
            cooldown = 2, minSpeed = 14, maxSpeed = 34, gravityScale = 1f, windFactor = 0.7f,
            damage = 40, radius = 2.4f, force = 8, arc = ArcPreference.Any, color = Hex("FFB547") });
        Add(new WeaponDef { id = WeaponId.BloodCloak, name = "Cloak", title = "Blood Cloak",
            description = "Wraps your commander in a huge cloak: it blocks one enemy hit or lasts two turns.",
            selfCast = true, cooldown = 3, minSpeed = 10, maxSpeed = 20, gravityScale = 1f, windFactor = 0f,
            damage = 0, arc = ArcPreference.Any, color = Hex("A31631") });
        // ---------------------------------------------------------------- Alien
        Add(new WeaponDef { id = WeaponId.Ufo, name = "UFO", title = "Flying Saucer",
            description = "Hovers over the target and beams blocks — and anyone exposed — up into the saucer.",
            activateHint = "Click to HOVER here",
            cooldown = 0, minSpeed = 14, maxSpeed = 34, gravityScale = 0.5f, windFactor = 0.5f,
            damage = 10, radius = 3f, arc = ArcPreference.Any, color = Hex("7CFFB2") });
        Add(new WeaponDef { id = WeaponId.RayGun, name = "Ray Gun", title = "Ray Gun",
            description = "A straight laser bolt: no arc, no wind. Burns through up to five blocks.",
            cooldown = 1, minSpeed = 70, maxSpeed = 90, gravityScale = 0f, windFactor = 0f,
            damage = 34, pierce = 5f, arc = ArcPreference.Low, color = Hex("39FF88") });
        Add(new WeaponDef { id = WeaponId.Cow, name = "Cow", title = "Flying Cow",
            description = "Moo. A heavy cow that bounces through the fortress and flattens what it lands on.",
            cooldown = 1, minSpeed = 12, maxSpeed = 32, gravityScale = 1f, windFactor = 0.3f,
            damage = 55, arc = ArcPreference.Any, color = Hex("F4F1EA") });
        Add(new WeaponDef { id = WeaponId.SpaceWarp, name = "Space", title = "Space Warp",
            description = "Pulls the battle into space for two rounds: low gravity, and enemy throws lose a quarter of their power.",
            selfCast = true, cooldown = 4, minSpeed = 10, maxSpeed = 20, gravityScale = 1f, windFactor = 0f,
            damage = 0, arc = ArcPreference.Any, color = Hex("5B47D6") });
        // ---------------------------------------------------------------- Dali
        Add(new WeaponDef { id = WeaponId.MustacheBirds, name = "Mustache", title = "Mustache Birds",
            description = "His mustache flies off as two doodle birds that weave along the throw, peck through a block or two and burst. He is bare-lipped until it grows back.",
            cooldown = 0, minSpeed = 14, maxSpeed = 34, gravityScale = 0.55f, windFactor = 0.7f,
            damage = 30, radius = 2.1f, force = 8, pierce = 2f, arc = ArcPreference.Any, color = Hex("3A2E2A") });
        Add(new WeaponDef { id = WeaponId.Anteater, name = "Anteater", title = "Pet Anteater",
            description = "Burrows under the enemy fortress and eats one block from below at the start of each of your turns (4 turns).",
            cooldown = 3, minSpeed = 12, maxSpeed = 32, gravityScale = 1f, windFactor = 0.2f,
            damage = 0, arc = ArcPreference.Any, color = Hex("B7835A") });
        Add(new WeaponDef { id = WeaponId.MeltingClocks, name = "Clocks", title = "Melting Clocks",
            description = "Time melts: everything rewinds to before the enemy's last move, and you move again.",
            activateHint = "Click to MELT time",
            cooldown = 4, minSpeed = 12, maxSpeed = 30, gravityScale = 0.8f, windFactor = 0.5f,
            damage = 0, arc = ArcPreference.Any, color = Hex("E9C46A") });
        Add(new WeaponDef { id = WeaponId.PaintedSun, name = "Sun", title = "Painted Sun",
            description = "Bathes the battle in painted sunshine: a shaft of sunlight burns the enemy commander for 9-13 every turn (4 turns).",
            cooldown = 3, minSpeed = 12, maxSpeed = 32, gravityScale = 0.9f, windFactor = 0.6f,
            damage = 11, arc = ArcPreference.High, color = Hex("FFC93C") });
        // ---------------------------------------------------------------- Lich
        Add(new WeaponDef { id = WeaponId.GargoyleDive, name = "Gargoyle", title = "Gargoyle Dive",
            description = "A stone gargoyle. Click and it wakes, folds its wings and dives straight down, smashing through up to two roof blocks.",
            activateHint = "Click to DIVE",
            cooldown = 0, minSpeed = 14, maxSpeed = 36, gravityScale = 0.9f, windFactor = 0.6f,
            damage = 10, radius = 2.2f, force = 6, pierce = 3.2f, arc = ArcPreference.High, color = Hex("A9B8A2") });
        Add(new WeaponDef { id = WeaponId.SkeletonLegion, name = "Skeletons", title = "Skeleton Legion",
            description = "A tombstone on the enemy's island: three skeletons climb his wall and tear out a block each. Through an open wall they go for the commander.",
            cooldown = 1, minSpeed = 12, maxSpeed = 32, gravityScale = 1f, windFactor = 0.5f,
            damage = 200, arc = ArcPreference.Any, color = Hex("E3DCC2") });   // per skeleton, over its three swings
        Add(new WeaponDef { id = WeaponId.BoneDragon, name = "Dragon", title = "Bone Dragon",
            description = "A dragon skull: where it lands (or on a click) the bone dragon rises and breathes soulfire, then perches on your fortress and strikes again on your next two turns.",
            activateHint = "Click to RAISE the dragon",
            cooldown = 3, minSpeed = 12, maxSpeed = 32, gravityScale = 0.8f, windFactor = 0.6f,
            damage = 16, radius = 2.2f, force = 7, arc = ArcPreference.Any, color = Hex("7DFF6A") });
        Add(new WeaponDef { id = WeaponId.BoneHand, name = "Bone Hand", title = "Bone Hand",
            description = "A bone charm: where it lands (or on a click) a giant skeletal hand bursts from the ground, slams down on what stands there and drags everything down with it.",
            activateHint = "Click to RAISE the hand",
            cooldown = 3, minSpeed = 12, maxSpeed = 32, gravityScale = 1f, windFactor = 0.5f,
            damage = 70, radius = 3.2f, force = 11, arc = ArcPreference.Any, color = Hex("B8FF7A") });
        // ---------------------------------------------------------------- Gambler
        Add(new WeaponDef { id = WeaponId.LuckyDice, name = "Dice", title = "Loaded Dice",
            description = "Roll two dice. If both show 3 or more, your other three weapons hit harder and wider for your next three turns. If not, no luck.",
            selfCast = true, cooldown = 2, minSpeed = 10, maxSpeed = 20, gravityScale = 1f, windFactor = 0f,
            damage = 0, arc = ArcPreference.Any, color = Hex("F2EEE3") });
        Add(new WeaponDef { id = WeaponId.DeckOfFate, name = "Cards", title = "Deck of Fate",
            description = "Throw one of six face-down cards. 2-10: razor cards. Jack: a jack-in-the-box. Queen: a homing heart. King: a sword, and he heals. Ace: a giant blade. Joker: exploding pins.",
            cooldown = 0, minSpeed = 16, maxSpeed = 40, gravityScale = 0.6f, windFactor = 0.3f,
            damage = 12, pierce = 5f, arc = ArcPreference.Low, color = Hex("E2343F") });   // damage, pierce: one razor card (a fang's budget)
        Add(new WeaponDef { id = WeaponId.CoinToss, name = "Coin", title = "Heads or Tails",
            description = "Call heads or tails, then flip the coin at the enemy. If your call comes up, a giant coin crashes down where it landed. If not, nothing happens.",
            cooldown = 1, minSpeed = 12, maxSpeed = 34, gravityScale = 1f, windFactor = 0.5f,
            damage = 45, radius = 3.2f, force = 12, pierce = 6f, arc = ArcPreference.High, color = Hex("F2C14E") });   // the giant coin
        Add(new WeaponDef { id = WeaponId.Roulette, name = "Roulette", title = "Roulette Wheel",
            description = "A spinning roulette wheel saws through up to four blocks, then its ball drops into a pocket and bursts: red sets wood ablaze, black hits harder, green zero is the jackpot.",
            cooldown = 2, minSpeed = 14, maxSpeed = 36, gravityScale = 0.8f, windFactor = 0.4f,
            damage = 30, radius = 2.6f, force = 10, pierce = 4f, arc = ArcPreference.Low, color = Hex("1FA35C") });
        // ---------------------------------------------------------------- Candidate (every skill grows with his votes: CandidateVotes)
        Add(new WeaponDef { id = WeaponId.BallotStamp, name = "Stamp", title = "Ballot Stamp",
            description = "A voting stamp: where it lands a giant stamp comes down from the sky, cuts through the roof and leaves its mark in an ink blast.",
            cooldown = 0, minSpeed = 12, maxSpeed = 34, gravityScale = 1f, windFactor = 0.5f,
            damage = 30, radius = 2.6f, force = 10, pierce = 4f, arc = ArcPreference.High, color = Hex("8E5BE8") });   // the giant stamp; lobbed onto the roof
        Add(new WeaponDef { id = WeaponId.RallyShout, name = "Shout", title = "Rally Shout",
            description = "He shouts at the nearest enemy: the wave shoves his fortress about (no damage) and echoes back as a shield that blocks one enemy hit or lasts two turns.",
            selfCast = true, cooldown = 2, minSpeed = 10, maxSpeed = 20, gravityScale = 1f, windFactor = 0f,
            damage = 0, radius = 6f, force = 9, arc = ArcPreference.Any, color = Hex("FF9F43") });   // radius, force: the shove
        Add(new WeaponDef { id = WeaponId.CampaignBus, name = "Bus", title = "Campaign Bus",
            description = "The campaign bus, thrown dead straight (no arc, no wind): it blows up on what it hits.",
            cooldown = 1, minSpeed = 24, maxSpeed = 40, gravityScale = 0f, windFactor = 0f,
            damage = 40, radius = 3f, force = 13, arc = ArcPreference.Low, color = Hex("2E86DE") });   // +28 % a vote tier: 40 -> 96
        Add(new WeaponDef { id = WeaponId.Signature, name = "Signature", title = "Signature",
            description = "He signs a decree in the air with a giant pen: every enemy is silenced for a turn (he keeps only one weapon). With many votes the ink burns and the silence lasts longer.",
            selfCast = true, cooldown = 4, minSpeed = 10, maxSpeed = 20, gravityScale = 1f, windFactor = 0f,
            damage = 3.5f, arc = ArcPreference.Any, color = Hex("F5C04A") });   // damage: ink burn per vote tier (at most 17.5), to each enemy commander
        // ---------------------------------------------------------------- Empress (weak on purpose: see EmpressRebirth)
        Add(new WeaponDef { id = WeaponId.PoisonVial, name = "Poison", title = "Poison Vial",
            description = "A glass vial that shatters where it lands. The blocks it touches rot for two turns. A commander it touches takes 7-8 damage now and on each of the next two turns.",
            cooldown = 0, minSpeed = 13, maxSpeed = 34, gravityScale = 1f, windFactor = 0.6f,
            damage = 7.5f, radius = 1.7f, arc = ArcPreference.Any, color = Hex("7BD63C") });
        Add(new WeaponDef { id = WeaponId.LightBeam, name = "Beam", title = "Beam of Light",
            description = "A straight beam of light: no arc, no wind. It pushes what it touches and bursts on it, up to four times.",
            cooldown = 1, minSpeed = 70, maxSpeed = 90, gravityScale = 0f, windFactor = 0f,
            damage = 34, radius = 1.5f, force = 8, pierce = 4f, arc = ArcPreference.Low, color = Hex("FFF1C9") });
        Add(new WeaponDef { id = WeaponId.BloodPrice, name = "Blood", title = "Blood Price",
            description = "She cuts herself for 10-15 health. That is all it does. If this kills her, she stays dead.",
            selfCast = true, cooldown = 0, minSpeed = 10, maxSpeed = 20, gravityScale = 1f, windFactor = 0f,
            damage = 0, arc = ArcPreference.Any, color = Hex("B5121B") });
        Add(new WeaponDef { id = WeaponId.WatchingEye, name = "Eye", title = "Watching Eye",
            description = "A flying eye guards her for two enemy turns. Every enemy throw has a 50 % chance to be burned out of the air.",
            selfCast = true, cooldown = 3, minSpeed = 10, maxSpeed = 20, gravityScale = 1f, windFactor = 0f,
            damage = 0, arc = ArcPreference.Any, color = Hex("D94B6A") });
        // ---------------------------------------------------------------- Musician
        Add(new WeaponDef { id = WeaponId.Staccato, name = "Staccato", title = "Staccato",
            description = "Three short notes, one after the other, along the same line. Each one bursts where it lands.",
            cooldown = 0, minSpeed = 16, maxSpeed = 40, gravityScale = 0.8f, windFactor = 0.3f,
            damage = 34, radius = 1.9f, force = 7, arc = ArcPreference.Any, color = Hex("D8DCE8") });
        Add(new WeaponDef { id = WeaponId.Crescendo, name = "Crescendo", title = "Crescendo",
            description = "A wave of sound in a straight line. The farther it travels, the louder it gets: it shoves walls and hurts whoever is behind them.",
            cooldown = 1, minSpeed = 22, maxSpeed = 30, gravityScale = 0f, windFactor = 0f,
            damage = 70, radius = 3.4f, force = 15, arc = ArcPreference.Low, color = Hex("8FA8FF") });
        Add(new WeaponDef { id = WeaponId.Metronome, name = "Metronome", title = "Metronome",
            description = "It sticks where it lands and beats four times, every beat harder than the one before.",
            cooldown = 2, minSpeed = 12, maxSpeed = 34, gravityScale = 1f, windFactor = 0.6f,
            damage = 62, radius = 3.2f, force = 9, arc = ArcPreference.Any, color = Hex("C98A4B") });
        Add(new WeaponDef { id = WeaponId.GrandPiano, name = "Piano", title = "Grand Piano",
            description = "Throw a note. Where it lands, a concert grand comes down out of the sky.",
            cooldown = 3, minSpeed = 12, maxSpeed = 34, gravityScale = 1f, windFactor = 0.5f,
            damage = 135, radius = 4f, force = 14, arc = ArcPreference.Any, color = Hex("F2F2F2") });
        // ---------------------------------------------------------------- Devourer
        Add(new WeaponDef { id = WeaponId.Bite, name = "Bite", title = "Bite",
            description = "His hunger leaves without him: a pair of jaws that snaps shut on what it hits. Blocks in its mouth are simply gone.",
            cooldown = 0, minSpeed = 14, maxSpeed = 38, gravityScale = 0.9f, windFactor = 0.3f,
            damage = 48, radius = 1.6f, force = 5, arc = ArcPreference.Any, color = Hex("F2A33C") });
        Add(new WeaponDef { id = WeaponId.BrokenChain, name = "Chain", title = "Broken Chain",
            description = "He throws the chain he is tied with. It flies straight, goes through the first wall and tears everything it has wrapped itself round back towards him.",
            cooldown = 1, minSpeed = 26, maxSpeed = 44, gravityScale = 0f, windFactor = 0f,
            damage = 78, radius = 2.7f, force = 19, arc = ArcPreference.Low, color = Hex("B9B2A6") });
        Add(new WeaponDef { id = WeaponId.Howl, name = "Howl", title = "Hollow Howl",
            description = "An empty stomach, out loud. Rings of it roll over to the enemy and lean on his walls, three times.",
            cooldown = 2, minSpeed = 20, maxSpeed = 26, gravityScale = 0f, windFactor = 0f,
            damage = 56, radius = 3.8f, force = 14, arc = ArcPreference.Low, color = Hex("8A7BFF") });
        Add(new WeaponDef { id = WeaponId.Swallow, name = "Devour", title = "Devour",
            description = "He opens his mouth, and shuts it again, and is 20 health better. Nobody knows what he has eaten.",
            selfCast = true, cooldown = 1, minSpeed = 10, maxSpeed = 20, gravityScale = 1f, windFactor = 0f,
            damage = 0, arc = ArcPreference.Any, color = Hex("FF6A3C") });
        // ---------------------------------------------------------------- Professor
        Add(new WeaponDef { id = WeaponId.AttendanceSheet, name = "Sign here", title = "Signature Sheet",
            description = "The attendance sheet. It flutters like any sheet of paper until you click: then it shoots straight ahead and cuts through whatever is there.",
            activateHint = "Click and it CUTS straight ahead",
            cooldown = 0, minSpeed = 12, maxSpeed = 32, gravityScale = 0.75f, windFactor = 0.6f,
            damage = 40, pierce = 8f, arc = ArcPreference.Any, color = Hex("DDE8FF") });
        Add(new WeaponDef { id = WeaponId.Bug, name = "Bug", title = "Bug",
            description = "It worked on his machine. The bug hatches where it lands, and six small ones crawl to whatever is nearest and crash it.",
            cooldown = 1, minSpeed = 14, maxSpeed = 38, gravityScale = 0.9f, windFactor = 0.2f,
            damage = 74, radius = 4.6f, force = 7, arc = ArcPreference.Any, color = Hex("FF3B3B") });
        Add(new WeaponDef { id = WeaponId.ForkBomb, name = "Fork Bomb", title = "Fork Bomb",
            description = "A process that starts itself twice. Click, and one becomes two, two become four, four become eight. Without a click there is only the one.",
            activateHint = "Click to FORK it",
            cooldown = 2, minSpeed = 13, maxSpeed = 34, gravityScale = 0.9f, windFactor = 0.3f,
            damage = 38, radius = 2.55f, force = 8, arc = ArcPreference.High, color = Hex("4CF08A") });
        Add(new WeaponDef { id = WeaponId.BlueScreen, name = "Blue Screen", title = "Blue Screen",
            description = "A disk with an update on it. Where it lands a blue screen comes down on the enemy. Everything stops responding, and then it crashes.",
            cooldown = 3, minSpeed = 13, maxSpeed = 36, gravityScale = 1f, windFactor = 0.3f,
            damage = 64, radius = 5.3f, force = 12, arc = ArcPreference.Any, color = Hex("3C8CFF") });
        // ---------------------------------------------------------------- Deimos
        Add(new WeaponDef { id = WeaponId.Pillar, name = "Pillar", title = "Temple Pillar",
            description = "He throws a boulder up and bats it with a column out of a temple. It goes through three walls before it breaks.",
            cooldown = 0, minSpeed = 13, maxSpeed = 36, gravityScale = 1f, windFactor = 0.1f,
            damage = 40, radius = 2.2f, force = 6, arc = ArcPreference.Any, color = Hex("E6DCC0") });
        Add(new WeaponDef { id = WeaponId.BatteringRam, name = "Ram", title = "Battering Ram",
            description = "It takes twenty men to carry it. He takes it under his arm, jumps, and knocks three times, further in with every knock.",
            cooldown = 1, minSpeed = 15, maxSpeed = 38, gravityScale = 1f, windFactor = 0f,
            damage = 42, radius = 2.4f, force = 8, arc = ArcPreference.Any, color = Hex("E08A3C") });
        Add(new WeaponDef { id = WeaponId.BurningMirror, name = "Mirror", title = "Burning Mirror",
            description = "Polished bronze, as wide as he is. It catches the sun and burns the castle open from the bottom up. No arc, no wind.",
            cooldown = 2, minSpeed = 70, maxSpeed = 90, gravityScale = 0f, windFactor = 0f,
            damage = 26, radius = 3.2f, force = 8, arc = ArcPreference.Low, color = Hex("FFD25E") });
        Add(new WeaponDef { id = WeaponId.Lever, name = "Lever", title = "The Lever",
            description = "Give him a place to stand. He puts it under the enemy's castle, hangs himself on the other end, and turns the whole thing over.",
            selfCast = true, cooldown = 3, minSpeed = 10, maxSpeed = 20, gravityScale = 1f, windFactor = 0f,
            damage = 50, radius = 3f, force = 12, arc = ArcPreference.Any, color = Hex("9FB6BA") });
        // ---------------------------------------------------------------- Twins (1 and 2 are the sun's, 3 and 4 the moon's)
        Add(new WeaponDef { id = WeaponId.SunWheel, name = "Sun Wheel", title = "Sun Wheel",
            description = "The sun sister rolls a wheel of gold. It lands, saws its way through what stands in front of it and bursts into light.",
            cooldown = 0, minSpeed = 13, maxSpeed = 37, gravityScale = 1f, windFactor = 0.1f,
            damage = 46, radius = 3f, force = 6, arc = ArcPreference.Any, color = Hex("FFC04A") });
        Add(new WeaponDef { id = WeaponId.BurningGlass, name = "Glass", title = "Burning Glass",
            description = "She holds a lens as wide as a tower into the sun. Where the light meets, stone glows and bursts, and the light walks on.",
            cooldown = 2, minSpeed = 14, maxSpeed = 38, gravityScale = 0.9f, windFactor = 0f,
            damage = 62, radius = 2.4f, force = 5, arc = ArcPreference.Any, color = Hex("FF8E3C") });
        Add(new WeaponDef { id = WeaponId.Crescent, name = "Crescent", title = "Crescent",
            description = "The moon sister throws the new moon. It cuts through the castle, turns behind it and comes home the same way.",
            cooldown = 0, minSpeed = 15, maxSpeed = 38, gravityScale = 0.8f, windFactor = 0f,
            damage = 46, radius = 1.8f, force = 5, arc = ArcPreference.Any, color = Hex("BFD4FF") });
        Add(new WeaponDef { id = WeaponId.SpringTide, name = "Spring Tide", title = "Spring Tide",
            description = "She lifts her hand and the sea stands up behind the enemy. How high it comes is up to where you aim.",
            cooldown = 2, minSpeed = 14, maxSpeed = 38, gravityScale = 0.9f, windFactor = 0f,
            damage = 52, radius = 2.4f, force = 9, arc = ArcPreference.Any, color = Hex("5F8FE8") });
        // ---------------------------------------------------------------- Lovers: her
        Add(new WeaponDef { id = WeaponId.LoveLetter, name = "Letter", title = "Love Letter",
            description = "She lets go of a letter and it folds itself into a paper bird. Click, and the bird dives where you point and comes apart into butterflies with very sharp wings.",
            activateHint = "Click to DIVE", cooldown = 0, minSpeed = 13, maxSpeed = 36, gravityScale = 0.55f, windFactor = 0.15f,
            damage = 40, radius = 2.3f, force = 5, arc = ArcPreference.Any, color = Hex("FF9DB4") });
        Add(new WeaponDef { id = WeaponId.Parasol, name = "Parasol", title = "Moon Parasol",
            description = "It opens over the enemy and wanders with the wind, turning slowly. Under it, it rains silver.",
            cooldown = 2, minSpeed = 14, maxSpeed = 38, gravityScale = 0.9f, windFactor = 0.4f,
            damage = 10, radius = 1.3f, force = 3, arc = ArcPreference.Any, color = Hex("B9CCFF") });
        Add(new WeaponDef { id = WeaponId.MusicBox, name = "Music Box", title = "Music Box",
            description = "It lands, opens and plays. As long as the little couple on it turns, everything around it has to dance.",
            cooldown = 2, minSpeed = 13, maxSpeed = 36, gravityScale = 1f, windFactor = 0.05f,
            damage = 45, radius = 3.4f, force = 6, arc = ArcPreference.Any, color = Hex("D9C2FF") });
        Add(new WeaponDef { id = WeaponId.BriarRose, name = "Rose", title = "Briar Rose",
            description = "It takes root where it falls. The thorns climb whatever stands there, pull tight, and only then does it bloom.",
            cooldown = 1, minSpeed = 13, maxSpeed = 36, gravityScale = 1f, windFactor = 0.1f,
            damage = 49, radius = 2.6f, force = 4, arc = ArcPreference.Any, color = Hex("E8405E") });
        // ---------------------------------------------------------------- Death Empress (the Empress, risen)
        Add(new WeaponDef { id = WeaponId.ShadowGrasp, name = "Grasp", title = "Shadow Grasp",
            description = "She raises her hand and the five foremost things of the enemy turn to shadow. If his commander is among them: 30 % chance that he is gone, otherwise he is badly hurt.",
            selfCast = true, cooldown = 0, minSpeed = 10, maxSpeed = 20, gravityScale = 1f, windFactor = 0f,
            damage = 28, arc = ArcPreference.Any, color = Hex("C1121F") });
        Add(new WeaponDef { id = WeaponId.Descend, name = "Descend", title = "Descend",
            description = "She throws a shard. Where it lands she rises into the sky and comes down on it like a blade.",
            cooldown = 2, minSpeed = 14, maxSpeed = 38, gravityScale = 0.9f, windFactor = 0.2f,
            damage = 76, radius = 3.4f, force = 15, arc = ArcPreference.Any, color = Hex("FF2A3A") });
        Add(new WeaponDef { id = WeaponId.UmbralShell, name = "Shell", title = "Umbral Shell",
            description = "She draws in every shadow around her and closes them into a shell: it takes every hit of one enemy turn, or lasts two turns.",
            selfCast = true, cooldown = 3, minSpeed = 10, maxSpeed = 20, gravityScale = 1f, windFactor = 0f,
            damage = 0, arc = ArcPreference.Any, color = Hex("8A0F1E") });
        Add(new WeaponDef { id = WeaponId.Exile, name = "Exile", title = "Exile",
            description = "She flies at the nearest enemy commander, seizes him and hurls him into her own walls: about 20 damage, and whatever he hits breaks. She takes his place.",
            selfCast = true, cooldown = 4, minSpeed = 10, maxSpeed = 20, gravityScale = 1f, windFactor = 0f,
            damage = 20, arc = ArcPreference.Any, color = Hex("F0E6E8") });
        // ---------------------------------------------------------------- Professor, risen (his other self in the sea)
        Add(new WeaponDef { id = WeaponId.Bedrock, name = "Bedrock", title = "Bedrock",
            description = "He tears a piece out of the ground and throws it. It hits twice before it breaks.",
            cooldown = 0, minSpeed = 14, maxSpeed = 38, gravityScale = 1f, windFactor = 0f,
            damage = 46, radius = 2.9f, force = 14, arc = ArcPreference.Any, color = Hex("C9A27A") });
        Add(new WeaponDef { id = WeaponId.Thunderclap, name = "Clap", title = "Thunderclap",
            description = "He claps his hands once. The air in front of them goes through the enemy like a wall. Flies straight and widens on the way.",
            cooldown = 2, minSpeed = 50, maxSpeed = 50, gravityScale = 0f, windFactor = 0f,
            damage = 26, radius = 7f, force = 7, arc = ArcPreference.Low, color = Hex("BFE3FF") });
        Add(new WeaponDef { id = WeaponId.ForcePush, name = "Force Push", title = "Force Push",
            description = "git push --force. His arm goes into the sea here and comes up over there: a fist from below, right where you aimed.",
            cooldown = 1, minSpeed = 14, maxSpeed = 38, gravityScale = 1f, windFactor = 0f,
            damage = 31, radius = 3.4f, force = 10, arc = ArcPreference.Any, color = Hex("6FB6FF") });
        Add(new WeaponDef { id = WeaponId.MoonDrop, name = "The Moon", title = "Moon Drop",
            description = "He jumps, takes the moon and throws it down where you aimed.",
            cooldown = 4, minSpeed = 14, maxSpeed = 38, gravityScale = 1f, windFactor = 0f,
            damage = 119, radius = 6f, force = 18, arc = ArcPreference.Any, color = Hex("F2EFD8") });
        // ---------------------------------------------------------------- Eclipse (the Twins, joined)
        Add(new WeaponDef { id = WeaponId.DiamondRing, name = "Diamond Ring", title = "Diamond Ring",
            description = "The last light round the black sun. It flies to the enemy, closes round what you aimed at and draws tight.",
            cooldown = 0, minSpeed = 14, maxSpeed = 38, gravityScale = 0.9f, windFactor = 0f,
            damage = 62, radius = 2.7f, force = 9, arc = ArcPreference.Any, color = Hex("FFE2A0") });
        Add(new WeaponDef { id = WeaponId.BailysBeads, name = "Beads", title = "Baily's Beads",
            description = "Nine beads of light break off the rim of the black sun and fall, one after the other, where you aimed.",
            cooldown = 1, minSpeed = 14, maxSpeed = 38, gravityScale = 0.9f, windFactor = 0f,
            damage = 32, radius = 1.7f, force = 5, arc = ArcPreference.Any, color = Hex("FFB35C") });
        Add(new WeaponDef { id = WeaponId.Umbra, name = "Umbra", title = "Umbra",
            description = "Her shadow passes over the castle. Nothing happens, until the light comes back and everything it touched breaks.",
            cooldown = 2, minSpeed = 14, maxSpeed = 38, gravityScale = 0.9f, windFactor = 0f,
            damage = 54, radius = 4.6f, force = 4, arc = ArcPreference.Any, color = Hex("7A5AC8") });
        Add(new WeaponDef { id = WeaponId.Conjunction, name = "Conjunction", title = "Conjunction",
            description = "She takes the sun in one hand and the moon in the other and brings them together. The enemy's castle is in between.",
            selfCast = true, cooldown = 3, minSpeed = 10, maxSpeed = 20, gravityScale = 1f, windFactor = 0f,
            damage = 95, radius = 5f, force = 14, arc = ArcPreference.Any, color = Hex("FFF1D0") });
        // ---------------------------------------------------------------- Lovers: him
        Add(new WeaponDef { id = WeaponId.FiveCuts, name = "Five Cuts", title = "Five Cuts",
            description = "He draws a star with five cuts of his sword, through whatever is in the way. When the last line is drawn, the star lights up.",
            cooldown = 0, minSpeed = 14, maxSpeed = 38, gravityScale = 0.9f, windFactor = 0f,
            damage = 13.5f, radius = 2.6f, force = 5, arc = ArcPreference.Any, color = Hex("FFD98A") });
        Add(new WeaponDef { id = WeaponId.Charge, name = "Charge", title = "The Charge",
            description = "He lowers his lance and a horse made of stars gallops along your throw, over the sea, and through the wall behind it.",
            cooldown = 2, minSpeed = 15, maxSpeed = 38, gravityScale = 0.8f, windFactor = 0f,
            damage = 52, radius = 1.7f, force = 10, arc = ArcPreference.Any, color = Hex("8FB4FF") });
        Add(new WeaponDef { id = WeaponId.OathShield, name = "Oath", title = "Oath Shield",
            description = "I will stand before you. The shield hovers in front of the castle for the enemy's next turn, keeps what hits it, and then takes it back to him.",
            selfCast = true, cooldown = 3, minSpeed = 10, maxSpeed = 20, gravityScale = 1f, windFactor = 0f,
            damage = 47, radius = 2.6f, force = 8, arc = ArcPreference.Any, color = Hex("9FD0FF") });
        Add(new WeaponDef { id = WeaponId.WalkingStar, name = "Star", title = "Walking Star",
            description = "A star with silver shoes. It walks through the enemy castle on its five points and stamps with each of them.",
            cooldown = 1, minSpeed = 13, maxSpeed = 36, gravityScale = 1f, windFactor = 0.05f,
            damage = 21.5f, radius = 1.9f, force = 7, arc = ArcPreference.Any, color = Hex("FFC95C") });
        // ---------------------------------------------------------------- the Lovers, together
        Add(new WeaponDef { id = WeaponId.Waltz, name = "Waltz", title = "Waltz",
            description = "A couple of light comes down from the sky and dances through the castle, one, two, three. Nobody is asked to make room.",
            cooldown = 0, minSpeed = 14, maxSpeed = 38, gravityScale = 0.9f, windFactor = 0f,
            damage = 30, radius = 2.4f, force = 7, arc = ArcPreference.Any, color = Hex("C9C4FF") });
        Add(new WeaponDef { id = WeaponId.Cradle, name = "Cradle", title = "Cradle Moon",
            description = "The old man in the moon scoops up a piece of the castle, rocks it to sleep, and tips it out.",
            cooldown = 1, minSpeed = 14, maxSpeed = 38, gravityScale = 0.9f, windFactor = 0f,
            damage = 60, radius = 2.8f, force = 6, arc = ArcPreference.Any, color = Hex("E6ECFF") });
        Add(new WeaponDef { id = WeaponId.TwoHearts, name = "Two Hearts", title = "Two Hearts",
            description = "Two hearts hang over the enemy and beat, first against each other, then together. Nothing between them stays where it was.",
            cooldown = 2, minSpeed = 14, maxSpeed = 38, gravityScale = 0.9f, windFactor = 0f,
            damage = 24, radius = 4.2f, force = 11, arc = ArcPreference.Any, color = Hex("FF7E98") });
        Add(new WeaponDef { id = WeaponId.OneBow, name = "One Bow", title = "One Bow",
            description = "It takes both of them to draw it. The arrow does not stop.",
            cooldown = 3, minSpeed = 12, maxSpeed = 40, gravityScale = 0.45f, windFactor = 0f,
            damage = 85, radius = 1.9f, force = 14, arc = ArcPreference.Low, color = Hex("FFF0C8") });
    }

    static void Add(WeaponDef d) {
        d.heroClass = (HeroClass)((int)d.id / 4);
        d.slot = (int)d.id % 4;
        all[(int)d.id] = d;
    }

    public static Color Hex(string hex) {
        Color c;
        ColorUtility.TryParseHtmlString("#" + hex, out c);
        return c;
    }
}

public class ClassDef {
    public HeroClass id;
    public string name, tagline, description;
    public Color color;
    public float health;   // > 0: this class always starts with this much, whatever the level gives the others
}

public static class ClassDefs {
    static readonly ClassDef[] all = {
        new ClassDef { id = HeroClass.Soldier, name = "Soldier", tagline = "Steel, powder and nerve.",
            description = "Human know-how: a grappling hook, a fuse bomb, a mouse-steered kamikaze drone and an airstrike.",
            color = WeaponDefs.Hex("E0603F") },
        new ClassDef { id = HeroClass.Wizard, name = "Wizard", tagline = "Fire, storm, stars and void.",
            description = "Area spells: burning fireballs, lightning from the sky, a meteor shower and a black hole.",
            color = WeaponDefs.Hex("9466FF") },
        new ClassDef { id = HeroClass.God, name = "God", tagline = "The Norse pantheon goes to war.",
            description = "Loki's illusions, Thor's returning hammer, Heimdall's shockwave and Odin's homing spear.",
            color = WeaponDefs.Hex("F2B630") },
        new ClassDef { id = HeroClass.Vampire, name = "Vampire", tagline = "Night falls, and so do your walls.",
            description = "Dark gifts: a bat swarm, a life-draining fang, a burning candelabra and a blood cloak that shields you.",
            color = WeaponDefs.Hex("B3203D") },
        new ClassDef { id = HeroClass.Alien, name = "Alien", tagline = "We come in pieces.",
            description = "Strange tech: a beam-up UFO, a straight ray gun, a flying cow and a warp that drags the battle into space.",
            color = WeaponDefs.Hex("39D98A") },
        new ClassDef { id = HeroClass.Dali, name = "Dalí", tagline = "The persistence of destruction.",
            description = "Surreal art: mustache birds, a block-eating anteater, melting clocks that rewind time and a painted burning sun.",
            color = WeaponDefs.Hex("E9A23B") },
        new ClassDef { id = HeroClass.Lich, name = "Lich", tagline = "Death is only the beginning.",
            description = "An undying sorcerer-king and his summons: a diving gargoyle, a skeleton legion, a bone dragon and a giant bone hand that drags walls into the ground.",
            color = WeaponDefs.Hex("8FD45A") },
        new ClassDef { id = HeroClass.Gambler, name = "Lucky Guy", tagline = "Feeling lucky?",   // the Gambler in the code
            description = "Games of chance: loaded dice that raise the stakes, a deck of fate, a heads-or-tails coin and a roulette wheel.",
            color = WeaponDefs.Hex("F0509A") },
        new ClassDef { id = HeroClass.Candidate, name = "Candidate", tagline = "Every vote counts.",
            description = "A campaigner whose skills grow with his votes (won by every hit): a ballot stamp that calls down a giant stamp, a rally shout that shoves walls and echoes back as a shield, a campaign bus and a signature that silences the enemy.",
            color = WeaponDefs.Hex("27B5C4") },
        new ClassDef { id = HeroClass.Empress, name = "Empress", tagline = "Kill her. Go on.",
            description = "A frail young queen with 50 health and simple tricks: a vial of poison, a beam of light, her own blood and a watching eye. Whatever you do, do not let a rival be the one who kills her.",
            color = WeaponDefs.Hex("C2415E"), health = 50f },
        new ClassDef { id = HeroClass.Musician, name = "Musician", tagline = "The last note is mine.",
            description = "A pale pianist under a wide black hat, with three sheets of his own music floating round him. Every turn that hurts him burns one. Burn all three while he lives, and you will have to run through his last concert.",
            color = WeaponDefs.Hex("A9B4D6") },
        new ClassDef { id = HeroClass.Devourer, name = "Devourer", tagline = "Still hungry.",
            description = "A starving child on a chain, with an empty bowl. He does not say what he wants. He grows with every meal.",
            color = WeaponDefs.Hex("F2A33C") },
        new ClassDef { id = HeroClass.Professor, name = "Professor", tagline = "I saw that.",
            description = "Everybody's favourite software teacher: a signature sheet, a bug, a fork bomb and a blue screen. One thing he will not have is copying. Use the same weapon twice in a row against him and a hand comes out of the sea, and then the rest of him.",
            color = WeaponDefs.Hex("4E86F0") },
        new ClassDef { id = HeroClass.Deimos, name = "Deimos", tagline = "Hold still.",
            description = "Dread itself, and the hangman of the gods. He never hangs anybody: he comes with a temple column, a battering ram, a burning mirror and a very long lever. Do not bring him below half of his health.",
            color = WeaponDefs.Hex("3FB8AE") },
        new ClassDef { id = HeroClass.Twins, name = "Twins", tagline = "She goes first. No, she does.",
            description = "Two sisters who share a face and a turn: the first two skills are the sun's, the other two the moon's. Once each of them has thrown two, in any order, they bring the sun and the moon together over the battlefield, and somebody opens her eyes behind them.",
            color = WeaponDefs.Hex("F0B75A") },
        new ClassDef { id = HeroClass.Lovers, name = "Lovers", tagline = "I will come for you.",
            description = "A lady with the moon on her dress and a knight with a star on his chest. You play one of them, the other is very far away. Bring yours close to death and a hand comes down from the sky.",
            color = WeaponDefs.Hex("8E9CF5") },
        new ClassDef { id = HeroClass.DeathEmpress, name = "Death Empress", tagline = "You should not have done that.",
            description = "What gets up when a rival has killed the Empress.",
            color = WeaponDefs.Hex("E01228"), health = 120f },
        new ClassDef { id = HeroClass.ProfessorGiant, name = "Giant Professor", tagline = "Eyes on your own paper.",
            description = "What stands up behind him when somebody has copied. The big one does the throwing, the small one still takes the blows.",
            color = WeaponDefs.Hex("8DB4FF") },
        new ClassDef { id = HeroClass.Eclipse, name = "Eclipse", tagline = "Look at me.",
            description = "The dream the Twins dream together. She does the fighting; they sleep in the fortress, and that is where she can be hurt.",
            color = WeaponDefs.Hex("FFB648") },
        new ClassDef { id = HeroClass.LoversHim, name = "Lovers", tagline = "I will come for you.",
            description = "A knight with a star on his chest. The lady with the moon on her dress is very far away. Bring him close to death and her hand comes down from the sky.",
            color = WeaponDefs.Hex("F2C063") },
        new ClassDef { id = HeroClass.LoversOne, name = "The Lovers", tagline = "Now there are two of us.",
            description = "Both of them, as tall as the night. They dance behind the castle and fight from there; the one who was saved still takes the blows.",
            color = WeaponDefs.Hex("B9A6FF") },
    };

    public static ClassDef Get(HeroClass c) { return all[(int)c]; }
}

public class BlockMatDef {
    public BlockMaterial id;
    public string name;
    public float density;        // mass per m³
    public float hpPerVolume;    // max HP = hpPerVolume * volume (at least minHP)
    public float minHP;
    public float fragility;      // fraction of max HP lost per m/s of impact speed above ImpactThreshold
    public float pierceCost;     // how much of a piercing weapon's budget one block eats
    public float friction, bounce;
    public bool flammable, conductive, brittle;
    public Color color;          // tint used for debris particles and fallbacks
}

public static class BlockMats {
    public const float ImpactThreshold = 5.5f; // m/s of velocity change before a hit hurts (sturdy: small knocks are free)

    static readonly BlockMatDef[] all = {
        new BlockMatDef { id = BlockMaterial.Wood, name = "Wood", density = 1.3f, hpPerVolume = 48f, minHP = 22f,
            fragility = 0.035f, pierceCost = 1f, friction = 0.85f, bounce = 0.05f, flammable = true,
            color = WeaponDefs.Hex("A8743F") },
        new BlockMatDef { id = BlockMaterial.Stone, name = "Stone", density = 2.4f, hpPerVolume = 100f, minHP = 40f,
            fragility = 0.03f, pierceCost = 1.6f, friction = 0.9f, bounce = 0.02f,
            color = WeaponDefs.Hex("9A9A94") },
        new BlockMatDef { id = BlockMaterial.Metal, name = "Metal", density = 4.0f, hpPerVolume = 170f, minHP = 65f,
            fragility = 0.016f, pierceCost = 3f, friction = 0.6f, bounce = 0.05f, conductive = true,
            color = WeaponDefs.Hex("6F7C88") },
        new BlockMatDef { id = BlockMaterial.Glass, name = "Glass", density = 1.2f, hpPerVolume = 10f, minHP = 6f,
            fragility = 0.2f, pierceCost = 0.35f, friction = 0.25f, bounce = 0.1f, brittle = true,
            color = WeaponDefs.Hex("A9E4F5") },
        new BlockMatDef { id = BlockMaterial.Ice, name = "Ice", density = 0.9f, hpPerVolume = 30f, minHP = 14f,
            fragility = 0.1f, pierceCost = 0.8f, friction = 0.04f, bounce = 0.05f, brittle = true,
            color = WeaponDefs.Hex("BFEAFF") },
        new BlockMatDef { id = BlockMaterial.Explosive, name = "Powder keg", density = 0.8f, hpPerVolume = 10f, minHP = 12f,
            fragility = 0.08f, pierceCost = 0.6f, friction = 0.6f, bounce = 0.05f, flammable = true,
            color = WeaponDefs.Hex("C0392B") },
    };

    public static BlockMatDef Get(BlockMaterial m) { return all[(int)m]; }
}

// How well a bot aims. Each level gives one 0..1 skill value; everything else follows from it.
public class AIProfile {
    public float skill;          // 0 = clumsy, 1 = deadly
    public float aimError;       // degrees of random angle error (1 sigma) on its first shot
    public float powerError;     // fraction of random speed error (1 sigma) on its first shot
    public float windSense;      // 0..1: how much of the wind it allows for
    public float thinkTime;      // seconds before it starts aiming

    public static AIProfile FromSkill(float s) {
        s = Mathf.Clamp01(s);
        return new AIProfile {
            skill = s,
            aimError = Mathf.Lerp(8f, 1.5f, s),
            powerError = Mathf.Lerp(0.10f, 0.025f, s),
            windSense = Mathf.Lerp(0.2f, 0.9f, s),
            thinkTime = Mathf.Lerp(1.1f, 0.6f, s),
        };
    }
}
