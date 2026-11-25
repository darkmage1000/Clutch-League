using UnityEngine;

namespace ClutchLeague
{
    /// <summary>
    /// Wave 3: 25 more champions (2026-11-20). Each is one C(...) line with its first skill and ultimate, an S2 second
    /// skill, lane positions, a look (ChampArt) and effects (Vfx). Damage type is set from the role like everyone else.
    /// </summary>
    public static partial class Champions
    {
        static void Wave3()
        {
            Color skinA = ChampArt.C("f1c7a0"), skinB = ChampArt.C("c98e64"), skinC = ChampArt.C("8a5a3c"), skinD = ChampArt.C("e6b48a");

            // ================================================================ TANKS
            C("gorehorn", "Gorehorn", Role.Tank, 1760, 66, 52, 1.3f, 0.8f, 3.55f, Tag.Frontline | Tag.Engage | Tag.Dive,
                ChampArt.C("8a8a80"), "Rhino warlord. Picks a target and runs through everything in the way.",
                new AbilityDef { name = "Horn Charge", kind = AbKind.Dash, cd = 10, range = 5.5f, power = 1.4f, stun = 1.0f, desc = "Charges a target with his horn; stuns." },
                new AbilityDef { name = "Stampede", kind = AbKind.Leap, cd = 26, range = 7f, radius = 3f, power = 1.8f, stun = 1.2f, desc = "Thunders into a group and stuns all of it." });
            S2x("gorehorn", new AbilityDef { name = "Thick Hide", kind = AbKind.Buff, cd = 14, value = 0.2f, selfDR = 0.35f, duration = 4f, desc = "Takes 35% less damage for 4 s." });
            Look("gorehorn", new Look { size = 1.25f, width = 1.35f, bulky = true, skin = ChampArt.C("8a8a80"), main = ChampArt.C("6a5040"), accent = ChampArt.C("d0c0a0"), pants = ChampArt.C("4a3a30"), hair = ChampArt.C("5a5a50"), face = FaceKind.Snout, gear = Gear.Horns, weapon = Weapon.Club });
            Fx("Horn Charge", Elem.Earth, Sig.Charge); Fx("Stampede", Elem.Earth, Sig.Slam); Fx("Thick Hide", Elem.Earth, Sig.Rage); Basic("gorehorn", Swing.Smash, Elem.Earth);

            C("frostmaw", "Frostmaw", Role.Tank, 1700, 62, 50, 1.3f, 0.8f, 3.5f, Tag.Frontline | Tag.Engage | Tag.Control | Tag.AoE,
                ChampArt.C("e0e8f0"), "Yeti of the high passes. Freezes the fight in place.",
                new AbilityDef { name = "Frost Breath", kind = AbKind.Shot, cd = 9, range = 6f, width = 0.9f, power = 1.2f, slow = 0.5f, pierce = true, speed = 12f, desc = "Freezing breath through a line; slows." },
                new AbilityDef { name = "Avalanche", kind = AbKind.Zone, cd = 25, range = 7f, radius = 3.2f, delay = 0.8f, power = 2.0f, stun = 1.6f, desc = "Brings the mountain down on an area; stuns." });
            S2x("frostmaw", new AbilityDef { name = "Ice Wall", kind = AbKind.Shield, cd = 10, range = 6f, power = 2.8f, duration = 3f, desc = "Ice armour on the ally under fire." });
            Look("frostmaw", new Look { size = 1.25f, width = 1.35f, bulky = true, skin = ChampArt.C("dfe8f2"), main = ChampArt.C("b8c8dc"), accent = ChampArt.C("6ab0e0"), pants = ChampArt.C("8090a8"), hair = ChampArt.C("f4f8ff"), face = FaceKind.Orc, gear = Gear.Moss, weapon = Weapon.Fists, glow = ChampArt.C("a0e0ff") });
            Fx("Frost Breath", Elem.Wind, Sig.Wave); Fx("Avalanche", Elem.Earth, Sig.Meteor); Fx("Ice Wall", Elem.Water, Sig.Bubble); Basic("frostmaw", Swing.Smash, Elem.Water);

            C("ironveil", "Ironveil", Role.Tank, 1680, 63, 55, 1.3f, 0.85f, 3.5f, Tag.Frontline | Tag.Peel | Tag.Control,
                ChampArt.C("3a3a48"), "An empty suit of armour that still keeps its oath.",
                new AbilityDef { name = "Veil Strike", kind = AbKind.Dash, cd = 9, range = 4f, power = 1.3f, stun = 0.6f, desc = "Steps in and strikes; short stun." },
                new AbilityDef { name = "Iron Oath", kind = AbKind.Shield, cd = 24, radius = 5f, power = 3.2f, duration = 4f, desc = "Shields every ally round him." });
            S2x("ironveil", new AbilityDef { name = "Phalanx", kind = AbKind.Nova, cd = 12, radius = 2.4f, power = 0.8f, slow = 0.5f, selfDR = 0.3f, duration = 3f, desc = "Locks his guard: slows everyone close and toughens up." });
            Look("ironveil", new Look { size = 1.1f, width = 1.15f, skin = ChampArt.C("3a3a48"), main = ChampArt.C("58607a"), accent = ChampArt.C("90b0ff"), pants = ChampArt.C("2e3240"), hair = ChampArt.C("2a2a34"), face = FaceKind.Shadow, gear = Gear.Helmet, weapon = Weapon.Sword, offhand = Weapon.Shield, cape = true, capeCol = ChampArt.C("2a3050"), glow = ChampArt.C("90b0ff") });
            Fx("Veil Strike", Elem.Steel, Sig.Charge); Fx("Iron Oath", Elem.Holy, Sig.Dome); Fx("Phalanx", Elem.Steel, Sig.Shout); Basic("ironveil", Swing.Slash, Elem.Steel);

            C("tidewall", "Tidewall", Role.Tank, 1720, 64, 52, 1.3f, 0.8f, 3.55f, Tag.Frontline | Tag.Engage | Tag.AoE,
                ChampArt.C("c05a3a"), "Giant reef crab. Grabs you and doesn't let go.",
                new AbilityDef { name = "Pincer Grab", kind = AbKind.Hook, cd = 11, range = 5.5f, width = 0.55f, power = 1.3f, stun = 0.7f, speed = 13f, desc = "Snaps the first enemy hit and drags it in." },
                new AbilityDef { name = "Tsunami Crash", kind = AbKind.Leap, cd = 26, range = 7f, radius = 3f, power = 2.0f, stun = 1.3f, desc = "Rides a wave into a group; stuns." });
            S2x("tidewall", new AbilityDef { name = "Shell Up", kind = AbKind.Nova, cd = 12, radius = 2f, power = 1.0f, selfDR = 0.4f, duration = 3f, desc = "Hides in his shell: hits all round, 40% tougher for 3 s." });
            Look("tidewall", new Look { size = 1.2f, width = 1.4f, bulky = true, skin = ChampArt.C("c85a3a"), main = ChampArt.C("a84030"), accent = ChampArt.C("f0d0a0"), pants = ChampArt.C("6a2a20"), hair = ChampArt.C("a84030"), face = FaceKind.Croc, gear = Gear.Spikes, backSpikes = true, weapon = Weapon.Claws, offhand = Weapon.Claws });
            Fx("Pincer Grab", Elem.Water, Sig.Hook); Fx("Tsunami Crash", Elem.Water, Sig.Wave); Fx("Shell Up", Elem.Water, Sig.Dome); Basic("tidewall", Swing.Claw, Elem.Water);

            // ================================================================ FIGHTERS
            C("ruskar", "Ruskar", Role.Fighter, 1300, 84, 36, 1.4f, 0.95f, 3.75f, Tag.Frontline | Tag.Dive | Tag.Sustain,
                ChampArt.C("6a5a4a"), "Wolf berserker. Stronger under the moon, and the moon is always up.",
                new AbilityDef { name = "Lunge Bite", kind = AbKind.Dash, cd = 7, range = 5f, power = 1.4f, slow = 0.3f, desc = "Leaps at a target and bites; slows." },
                new AbilityDef { name = "Blood Moon", kind = AbKind.Buff, cd = 24, value = 0.9f, selfHeal = 0.3f, selfDR = 0.15f, duration = 6f, desc = "+90% attack speed, lifesteal and toughness for 6 s." });
            S2x("ruskar", new AbilityDef { name = "Howl", kind = AbKind.Haste, cd = 14, radius = 5f, value = 0.3f, power = 0.3f, duration = 3f, desc = "Allies nearby +30% speed and attack speed." });
            Look("ruskar", new Look { size = 1.05f, skin = ChampArt.C("6a5a4a"), main = ChampArt.C("5a4030"), accent = ChampArt.C("c0b090"), pants = ChampArt.C("3a2a20"), hair = ChampArt.C("4a3e34"), face = FaceKind.Snout, gear = Gear.Ears, tail = true, weapon = Weapon.Claws, offhand = Weapon.Claws, glow = ChampArt.C("ff5050") });
            Fx("Lunge Bite", Elem.Blood, Sig.Dive); Fx("Blood Moon", Elem.Blood, Sig.Rage); Fx("Howl", Elem.Sound, Sig.Shout); Basic("ruskar", Swing.Claw, Elem.Blood);

            C("kaida", "Kaida", Role.Fighter, 1260, 82, 34, 1.5f, 0.95f, 3.75f, Tag.Frontline | Tag.AoE | Tag.Mobile,
                ChampArt.C("2a8a8a"), "Glaive dancer. The whole fight is inside her reach.",
                new AbilityDef { name = "Glaive Sweep", kind = AbKind.Nova, cd = 6, radius = 2.2f, power = 1.4f, slow = 0.3f, desc = "Sweeps the glaive round her; slows." },
                new AbilityDef { name = "Thousand Cuts", kind = AbKind.Nova, cd = 22, radius = 3f, power = 3.0f, slow = 0.4f, desc = "A storm of cuts on everyone near." });
            S2x("kaida", new AbilityDef { name = "Crescent Step", kind = AbKind.Dash, cd = 9, range = 5f, power = 1.2f, desc = "Dances onto a target and cuts." });
            Look("kaida", new Look { skin = skinA, main = ChampArt.C("2a8a8a"), accent = ChampArt.C("f0d080"), pants = ChampArt.C("1e4a4a"), hair = ChampArt.C("1a1a28"), longHair = true, gear = Gear.Bandana, weapon = Weapon.Spear, cape = true, capeCol = ChampArt.C("1e6060") });
            Fx("Glaive Sweep", Elem.Steel, Sig.Whirl); Fx("Thousand Cuts", Elem.Wind, Sig.Whirl); Fx("Crescent Step", Elem.Wind, Sig.Lunge); Basic("kaida", Swing.BigSlash, Elem.Wind);

            C("torvald", "Torvald", Role.Fighter, 1360, 80, 40, 1.4f, 0.9f, 3.65f, Tag.Frontline | Tag.Engage | Tag.Control,
                ChampArt.C("8a6a40"), "Shield-and-axe raider who calls the storm down with him.",
                new AbilityDef { name = "Shield Rush", kind = AbKind.Dash, cd = 10, range = 5f, power = 1.2f, stun = 0.9f, desc = "Rams a target with his shield; stuns." },
                new AbilityDef { name = "Ragnarok", kind = AbKind.Leap, cd = 24, range = 6.5f, radius = 2.8f, power = 2.4f, stun = 1.0f, desc = "Leaps in with lightning; stuns all he lands on." });
            S2x("torvald", new AbilityDef { name = "Cleaving Blow", kind = AbKind.Nova, cd = 8, radius = 2f, power = 1.5f, desc = "A wide axe blow round him." });
            Look("torvald", new Look { size = 1.1f, width = 1.2f, bulky = true, skin = skinA, main = ChampArt.C("6a4a2a"), accent = ChampArt.C("c0c8d0"), pants = ChampArt.C("4a3828"), hair = ChampArt.C("d0a050"), beard = true, longHair = true, gear = Gear.HornHelmet, weapon = Weapon.Axe, offhand = Weapon.Shield, glow = ChampArt.C("a0d0ff") });
            Fx("Shield Rush", Elem.Steel, Sig.Charge); Fx("Ragnarok", Elem.Lightning, Sig.Slam); Fx("Cleaving Blow", Elem.Steel, Sig.Slam); Basic("torvald", Swing.Smash, Elem.Steel);

            C("mako", "Mako", Role.Fighter, 1280, 86, 34, 1.4f, 0.95f, 3.8f, Tag.Dive | Tag.Burst | Tag.Sustain,
                ChampArt.C("5a7a9a"), "Shark brawler. Smells blood from across the river.",
                new AbilityDef { name = "Feeding Frenzy", kind = AbKind.Buff, cd = 12, value = 0.6f, selfHeal = 0.25f, duration = 4f, desc = "+60% attack speed and 25% lifesteal for 4 s." },
                new AbilityDef { name = "Jaws", kind = AbKind.Execute, cd = 22, range = 2.5f, power = 2.8f, desc = "A huge bite; up to 2.5x on a wounded target." });
            S2x("mako", new AbilityDef { name = "Riptide", kind = AbKind.Dash, cd = 9, range = 5.5f, power = 1.5f, slow = 0.4f, desc = "Surges onto a target; slows." });
            Look("mako", new Look { size = 1.1f, width = 1.15f, bulky = true, skin = ChampArt.C("5a7a9a"), main = ChampArt.C("2a3a50"), accent = ChampArt.C("e0e8f0"), pants = ChampArt.C("2a3040"), hair = ChampArt.C("4a6a8a"), face = FaceKind.Croc, backSpikes = true, tail = true, weapon = Weapon.Fists });
            Fx("Feeding Frenzy", Elem.Blood, Sig.Rage); Fx("Jaws", Elem.Water, Sig.DeathRoll); Fx("Riptide", Elem.Water, Sig.Charge); Basic("mako", Swing.Claw, Elem.Water);

            // ================================================================ ASSASSINS
            C("wisp", "Wisp", Role.Assassin, 900, 80, 22, 1.3f, 1.0f, 3.95f, Tag.Dive | Tag.Burst | Tag.Mobile,
                ChampArt.C("90c8e0"), "A ghost with a blade. Walks through walls, then through you.",
                new AbilityDef { name = "Phase Strike", kind = AbKind.Blink, cd = 9, range = 6f, power = 1.7f, stealth = 0.8f, desc = "Phases behind a target and strikes." },
                new AbilityDef { name = "Soul Rend", kind = AbKind.Execute, cd = 20, range = 3f, power = 3.0f, desc = "Tears at the soul; up to 2.5x on a wounded target." });
            S2x("wisp", new AbilityDef { name = "Spirit Bolt", kind = AbKind.Shot, cd = 7, range = 6.5f, width = 0.45f, power = 1.6f, speed = 18f, desc = "A bolt of spirit fire." });
            Look("wisp", new Look { size = 0.95f, skin = ChampArt.C("d0e0f0"), main = ChampArt.C("6a8aa0"), accent = ChampArt.C("a0f0ff"), pants = ChampArt.C("3a4a58"), hair = ChampArt.C("c0e0f0"), face = FaceKind.Shadow, gear = Gear.Hood, weapon = Weapon.Dagger, cape = true, capeCol = ChampArt.C("4a6a80"), glow = ChampArt.C("a0f0ff") });
            Fx("Phase Strike", Elem.Shadow, Sig.Blink); Fx("Soul Rend", Elem.Shadow, Sig.Mark); Fx("Spirit Bolt", Elem.Arcane, Sig.Bolt); Basic("wisp", Swing.Stab, Elem.Arcane);

            C("razi", "Razi", Role.Assassin, 1000, 86, 26, 1.3f, 1.0f, 3.95f, Tag.Dive | Tag.Burst | Tag.Mobile,
                ChampArt.C("d0a050"), "Desert thief with two scimitars and no patience.",
                new AbilityDef { name = "Sand Dash", kind = AbKind.Dash, cd = 7, range = 5.5f, power = 1.8f, desc = "Dashes through the sand onto a target." },
                new AbilityDef { name = "Mirage Cut", kind = AbKind.Blink, cd = 20, range = 7f, power = 2.8f, stealth = 1.0f, desc = "Vanishes into a mirage and reappears behind a target." });
            S2x("razi", new AbilityDef { name = "Blinding Sand", kind = AbKind.Nova, cd = 11, radius = 2.4f, power = 1.1f, slow = 0.5f, stealth = 1.2f, desc = "Throws sand: slows everyone close and slips away." });
            Look("razi", new Look { skin = skinB, main = ChampArt.C("d0a050"), accent = ChampArt.C("a03030"), pants = ChampArt.C("6a4a2a"), hair = ChampArt.C("1a1410"), gear = Gear.Bandana, weapon = Weapon.Sword, offhand = Weapon.Sword, cape = true, capeCol = ChampArt.C("8a2020") });
            Fx("Sand Dash", Elem.Earth, Sig.Dive); Fx("Mirage Cut", Elem.Earth, Sig.Blink); Fx("Blinding Sand", Elem.Earth, Sig.Smoke); Basic("razi", Swing.Slash, Elem.Steel);

            C("moth", "Moth", Role.Assassin, 920, 78, 22, 4.2f, 0.9f, 3.85f, Tag.Burst | Tag.Poke | Tag.Control,
                ChampArt.C("c0b080"), "Lamplight hunter. Dazzles you, then the swarm arrives.",
                new AbilityDef { name = "Dust Bolt", kind = AbKind.Shot, cd = 6, range = 6.5f, width = 0.5f, power = 1.6f, slow = 0.3f, speed = 16f, desc = "Glittering dust that slows." },
                new AbilityDef { name = "Lamplight Swarm", kind = AbKind.Nova, cd = 22, radius = 3f, power = 2.8f, stun = 0.8f, desc = "A burst of glowing moths round her; stuns." });
            S2x("moth", new AbilityDef { name = "Flutter", kind = AbKind.Tumble, cd = 8, range = 3f, value = 0.5f, desc = "Flutters away from danger; next hit +50%." });
            Look("moth", new Look { size = 0.95f, skin = ChampArt.C("c8b890"), main = ChampArt.C("8a7a5a"), accent = ChampArt.C("f0e080"), pants = ChampArt.C("4a4030"), hair = ChampArt.C("e0d8b0"), face = FaceKind.Beak, gear = Gear.Ears, weapon = Weapon.Fan, cape = true, capeCol = ChampArt.C("b0a070"), glow = ChampArt.C("fff080") });
            Fx("Dust Bolt", Elem.Sun, Sig.Bolt); Fx("Lamplight Swarm", Elem.Sun, Sig.Quills); Fx("Flutter", Elem.Wind, Sig.Roll); BasicR("moth", Proj.Light, Elem.Sun);

            C("kirra", "Kirra", Role.Assassin, 960, 86, 24, 1.3f, 1.05f, 4.0f, Tag.Dive | Tag.Burst | Tag.Mobile,
                ChampArt.C("e09040"), "Jungle cat. Nine lives, and she spends them freely.",
                new AbilityDef { name = "Pounce", kind = AbKind.Dash, cd = 6, range = 5.5f, power = 1.9f, desc = "Pounces onto a target." },
                new AbilityDef { name = "Nine Lives", kind = AbKind.Nova, cd = 20, radius = 2.5f, power = 2.6f, stealth = 2f, desc = "Claws everything round her, then vanishes for 2 s." });
            S2x("kirra", new AbilityDef { name = "Shred", kind = AbKind.Buff, cd = 12, value = 0.7f, selfHeal = 0.1f, duration = 4f, desc = "+70% attack speed and a little lifesteal for 4 s." });
            Look("kirra", new Look { size = 0.95f, skin = ChampArt.C("e09040"), main = ChampArt.C("3a2a20"), accent = ChampArt.C("f0e0c0"), pants = ChampArt.C("2a2018"), hair = ChampArt.C("c07020"), face = FaceKind.Snout, gear = Gear.Ears, tail = true, weapon = Weapon.Claws, offhand = Weapon.Claws });
            Fx("Pounce", Elem.Blood, Sig.Dive); Fx("Nine Lives", Elem.Shadow, Sig.Smoke); Fx("Shred", Elem.Blood, Sig.Speed); Basic("kirra", Swing.Claw, Elem.Blood);

            // ================================================================ MARKSMEN
            C("juniper", "Juniper", Role.Marksman, 800, 64, 20, 5f, 0.85f, 3.3f, Tag.Backline | Tag.Poke | Tag.Control,
                ChampArt.C("5a8a40"), "Forest trapper. Every bush is a snare.",
                new AbilityDef { name = "Pebble Volley", kind = AbKind.Shot, cd = 7, range = 8f, width = 0.5f, power = 1.5f, slow = 0.3f, pierce = true, speed = 17f, desc = "A spray of stones through a line; slows." },
                new AbilityDef { name = "Hailstorm", kind = AbKind.Zone, cd = 22, range = 9f, radius = 3.2f, delay = 0.9f, power = 3.0f, slow = 0.4f, desc = "Rains stones on an area." });
            S2x("juniper", new AbilityDef { name = "Snare Trap", kind = AbKind.Zone, cd = 11, range = 6f, radius = 1.5f, delay = 0.7f, power = 1.0f, stun = 1.0f, desc = "A hidden snare that holds whoever steps in." });
            Look("juniper", new Look { skin = skinD, main = ChampArt.C("5a8a40"), accent = ChampArt.C("c09060"), pants = ChampArt.C("3a5028"), hair = ChampArt.C("a04a20"), longHair = true, gear = Gear.LeafCrown, weapon = Weapon.Bow });
            Fx("Pebble Volley", Elem.Earth, Sig.Arrow); Fx("Hailstorm", Elem.Earth, Sig.ArrowRain); Fx("Snare Trap", Elem.Nature, Sig.Bog); BasicR("juniper", Proj.Arrow, Elem.Nature);

            C("gale", "Gale", Role.Marksman, 780, 70, 18, 5.4f, 0.9f, 3.35f, Tag.Backline | Tag.Hypercarry | Tag.Mobile,
                ChampArt.C("a0e0f0"), "Sky archer. Never where you swing.",
                new AbilityDef { name = "Wind Step", kind = AbKind.Tumble, cd = 7, range = 3f, value = 0.6f, desc = "Rides the wind away; next shot +60%." },
                new AbilityDef { name = "Cyclone", kind = AbKind.Buff, cd = 22, value = 1.2f, duration = 5f, desc = "+120% attack speed for 5 s." });
            S2x("gale", new AbilityDef { name = "Gust Arrow", kind = AbKind.Shot, cd = 9, range = 9f, width = 0.5f, power = 1.4f, slow = 0.4f, speed = 18f, desc = "An arrow on the wind; slows." });
            Look("gale", new Look { skin = skinA, main = ChampArt.C("e0f4f8"), accent = ChampArt.C("50b0d0"), pants = ChampArt.C("6a9ab0"), hair = ChampArt.C("f0f0f0"), longHair = true, gear = Gear.Crest, weapon = Weapon.Bow, cape = true, capeCol = ChampArt.C("90d0e8"), glow = ChampArt.C("c0ffff") });
            Fx("Wind Step", Elem.Wind, Sig.Roll); Fx("Cyclone", Elem.Wind, Sig.Speed); Fx("Gust Arrow", Elem.Wind, Sig.Arrow); BasicR("gale", Proj.Wind, Elem.Wind);

            C("rivet", "Rivet", Role.Marksman, 820, 70, 22, 5.2f, 0.75f, 3.25f, Tag.Backline | Tag.AoE | Tag.Poke,
                ChampArt.C("8a6a3a"), "Dwarf cannoneer. Brought the big one.",
                new AbilityDef { name = "Cannonball", kind = AbKind.Zone, cd = 8, range = 8f, radius = 1.7f, delay = 0.6f, power = 1.9f, desc = "A cannonball bursts on an area." },
                new AbilityDef { name = "Big Bertha", kind = AbKind.Zone, cd = 24, range = 11f, radius = 3f, delay = 1.2f, power = 3.8f, stun = 0.8f, desc = "The big gun: a huge shell after 1.2 s; stuns." });
            S2x("rivet", new AbilityDef { name = "Overpressure", kind = AbKind.Buff, cd = 14, value = 0.6f, duration = 4f, desc = "+60% attack speed for 4 s." });
            Look("rivet", new Look { size = 0.85f, head = 1.15f, width = 1.15f, skin = skinB, main = ChampArt.C("8a6a3a"), accent = ChampArt.C("c0a040"), pants = ChampArt.C("4a3a28"), hair = ChampArt.C("b04020"), beard = true, gear = Gear.Goggles, weapon = Weapon.Rifle, glow = ChampArt.C("ffa040") });
            Fx("Cannonball", Elem.Fire, Sig.Flare); Fx("Big Bertha", Elem.Fire, Sig.Meteor); Fx("Overpressure", Elem.Lightning, Sig.Speed); BasicR("rivet", Proj.Bullet, Elem.Fire);

            C("saffi", "Saffi", Role.Marksman, 790, 68, 20, 5.3f, 0.85f, 3.35f, Tag.Backline | Tag.Hypercarry | Tag.Burst,
                ChampArt.C("a04a30"), "Gunslinger. Draws faster than you can blink.",
                new AbilityDef { name = "Quickdraw", kind = AbKind.Buff, cd = 10, value = 0.8f, duration = 3f, desc = "+80% attack speed for 3 s." },
                new AbilityDef { name = "High Noon", kind = AbKind.Execute, cd = 24, range = 10f, power = 2.6f, desc = "One perfect shot; up to 2.5x on a wounded target." });
            S2x("saffi", new AbilityDef { name = "Ricochet", kind = AbKind.Shot, cd = 8, range = 8f, width = 0.45f, power = 1.6f, pierce = true, speed = 20f, desc = "A bullet that bounces through a line." });
            Look("saffi", new Look { skin = skinC, main = ChampArt.C("a04a30"), accent = ChampArt.C("e0c080"), pants = ChampArt.C("4a2a20"), hair = ChampArt.C("2a1a10"), longHair = true, gear = Gear.WideHat, weapon = Weapon.Rifle, cape = true, capeCol = ChampArt.C("6a3020") });
            Fx("Quickdraw", Elem.Steel, Sig.Speed); Fx("High Noon", Elem.Sun, Sig.Longshot); Fx("Ricochet", Elem.Steel, Sig.Arrow); BasicR("saffi", Proj.Bullet, Elem.Steel);

            // ================================================================ MAGES
            C("ashra", "Ashra", Role.Mage, 790, 66, 18, 5f, 0.75f, 3.3f, Tag.Backline | Tag.Burst | Tag.AoE,
                ChampArt.C("c04020"), "Ash witch. Burns the map, then calls the phoenix.",
                new AbilityDef { name = "Ember Lance", kind = AbKind.Shot, cd = 6, range = 7.5f, width = 0.5f, power = 2.0f, pierce = true, speed = 17f, desc = "A lance of fire through a line." },
                new AbilityDef { name = "Phoenix Fall", kind = AbKind.Zone, cd = 26, range = 8f, radius = 3.4f, delay = 1.0f, power = 4.4f, stun = 0.8f, desc = "A phoenix dives onto an area; stuns." });
            S2x("ashra", new AbilityDef { name = "Cinder Ring", kind = AbKind.Nova, cd = 10, radius = 2.4f, power = 1.3f, slow = 0.4f, desc = "A ring of fire round her; slows." });
            Look("ashra", new Look { skin = skinA, main = ChampArt.C("3a2a2a"), accent = ChampArt.C("ff7030"), pants = ChampArt.C("2a1a1a"), hair = ChampArt.C("1a1010"), longHair = true, gear = Gear.WitchHat, robe = true, weapon = Weapon.Staff, glow = ChampArt.C("ff8030") });
            Fx("Ember Lance", Elem.Fire, Sig.Beam); Fx("Phoenix Fall", Elem.Fire, Sig.Meteor); Fx("Cinder Ring", Elem.Fire, Sig.Firestorm); BasicR("ashra", Proj.Fire, Elem.Fire);

            C("glacia", "Glacia", Role.Mage, 810, 60, 20, 5f, 0.75f, 3.3f, Tag.Backline | Tag.Control | Tag.Peel,
                ChampArt.C("90d0f0"), "The ice queen. Divers freeze on the way in.",
                new AbilityDef { name = "Frost Shard", kind = AbKind.Shot, cd = 7, range = 7.5f, width = 0.5f, power = 1.8f, slow = 0.5f, speed = 16f, desc = "A shard of ice; slows hard." },
                new AbilityDef { name = "Blizzard", kind = AbKind.Zone, cd = 24, range = 8f, radius = 3.8f, delay = 0.6f, power = 3.2f, slow = 0.6f, slowDur = 3f, desc = "A blizzard over a wide area; slows for 3 s." });
            S2x("glacia", new AbilityDef { name = "Ice Prison", kind = AbKind.Zone, cd = 12, range = 6.5f, radius = 1.8f, delay = 0.6f, power = 1.2f, stun = 1.3f, desc = "Freezes an area solid; stuns." });
            Look("glacia", new Look { skin = ChampArt.C("e8f0f8"), main = ChampArt.C("6ab0e0"), accent = ChampArt.C("ffffff"), pants = ChampArt.C("4a80b0"), hair = ChampArt.C("f0f8ff"), longHair = true, gear = Gear.Crown, robe = true, weapon = Weapon.Orb, cape = true, capeCol = ChampArt.C("a0d8f0"), glow = ChampArt.C("c0f0ff") });
            Fx("Frost Shard", Elem.Water, Sig.Bolt); Fx("Blizzard", Elem.Wind, Sig.Storm); Fx("Ice Prison", Elem.Water, Sig.Petrify); BasicR("glacia", Proj.Water, Elem.Water);

            C("verdant", "Verdant", Role.Mage, 830, 58, 20, 5f, 0.75f, 3.3f, Tag.Backline | Tag.Control | Tag.Sustain,
                ChampArt.C("4a8a3a"), "Old grove druid. Roots the enemy, mends his own.",
                new AbilityDef { name = "Thorn Burst", kind = AbKind.Zone, cd = 7, range = 7f, radius = 1.8f, delay = 0.5f, power = 2.0f, desc = "Thorns erupt under an area." },
                new AbilityDef { name = "Strangling Roots", kind = AbKind.Zone, cd = 24, range = 7.5f, radius = 3f, delay = 0.8f, power = 2.4f, stun = 1.8f, desc = "Roots grab everything in an area; long stun." });
            S2x("verdant", new AbilityDef { name = "Rejuvenate", kind = AbKind.Heal, cd = 12, range = 6f, power = 2.4f, desc = "Heals the ally who needs it most." });
            Look("verdant", new Look { size = 1.05f, skin = ChampArt.C("9a8060"), main = ChampArt.C("4a6a30"), accent = ChampArt.C("c0e070"), pants = ChampArt.C("3a4a28"), hair = ChampArt.C("6a8a40"), beard = true, gear = Gear.LeafCrown, robe = true, weapon = Weapon.Staff, glow = ChampArt.C("a0ff80") });
            Fx("Thorn Burst", Elem.Nature, Sig.Quills); Fx("Strangling Roots", Elem.Nature, Sig.Bog); Fx("Rejuvenate", Elem.Nature, Sig.Heal); BasicR("verdant", Proj.Blob, Elem.Nature);

            C("zephra", "Zephra", Role.Mage, 780, 64, 18, 5.2f, 0.75f, 3.35f, Tag.Backline | Tag.Poke | Tag.Burst,
                ChampArt.C("7a60e0"), "Storm sorceress. Lightning from three screens away.",
                new AbilityDef { name = "Chain Spark", kind = AbKind.Shot, cd = 6, range = 8f, width = 0.45f, power = 1.9f, speed = 20f, desc = "A fast spark of lightning." },
                new AbilityDef { name = "Tempest", kind = AbKind.Zone, cd = 22, range = 9f, radius = 3.5f, delay = 0.7f, power = 3.8f, stun = 0.6f, desc = "A lightning storm on an area; brief stun." });
            S2x("zephra", new AbilityDef { name = "Static Step", kind = AbKind.Tumble, cd = 9, range = 3f, value = 0.4f, desc = "Zaps away from danger." });
            Look("zephra", new Look { skin = skinD, main = ChampArt.C("4a3aa0"), accent = ChampArt.C("c0b0ff"), pants = ChampArt.C("2a2060"), hair = ChampArt.C("e0e0ff"), longHair = true, gear = Gear.Goggles, robe = true, weapon = Weapon.Orb, cape = true, capeCol = ChampArt.C("3a2a80"), glow = ChampArt.C("b0a0ff") });
            Fx("Chain Spark", Elem.Lightning, Sig.Bolt); Fx("Tempest", Elem.Lightning, Sig.Storm); Fx("Static Step", Elem.Lightning, Sig.Roll); BasicR("zephra", Proj.Spark, Elem.Lightning);

            C("umbra", "Umbra", Role.Mage, 820, 60, 20, 4.8f, 0.75f, 3.3f, Tag.Backline | Tag.Control | Tag.AoE,
                ChampArt.C("5a4a7a"), "The shade between lanterns. Swallows the light, and you.",
                new AbilityDef { name = "Void Orb", kind = AbKind.Zone, cd = 7, range = 7f, radius = 1.8f, delay = 0.5f, power = 2.0f, slow = 0.3f, desc = "An orb of void bursts on an area; slows." },
                new AbilityDef { name = "Eclipse", kind = AbKind.Nova, cd = 24, radius = 3.5f, power = 3.0f, stun = 1.0f, desc = "Darkness round her: everyone close is stunned." });
            S2x("umbra", new AbilityDef { name = "Grasping Shade", kind = AbKind.Shot, cd = 10, range = 7f, width = 0.6f, power = 1.2f, stun = 1.2f, speed = 13f, desc = "A shade that holds the first enemy hit." });
            Look("umbra", new Look { skin = ChampArt.C("a098b0"), main = ChampArt.C("2a2240"), accent = ChampArt.C("9070ff"), pants = ChampArt.C("1a1428"), hair = ChampArt.C("0a0814"), face = FaceKind.Shadow, gear = Gear.Hood, robe = true, weapon = Weapon.Orb, cape = true, capeCol = ChampArt.C("1a1030"), glow = ChampArt.C("9070ff") });
            Fx("Void Orb", Elem.Shadow, Sig.Curse); Fx("Eclipse", Elem.Shadow, Sig.Nightfall); Fx("Grasping Shade", Elem.Shadow, Sig.Blob); BasicR("umbra", Proj.Arcane, Elem.Shadow);

            // ================================================================ SUPPORTS
            C("bellamy", "Bellamy", Role.Support, 880, 46, 22, 4.5f, 0.85f, 3.45f, Tag.Sustain | Tag.Peel | Tag.Backline,
                ChampArt.C("c04050"), "Travelling bard. His songs win fights.",
                new AbilityDef { name = "Chime", kind = AbKind.Heal, cd = 7, range = 6f, power = 3.0f, desc = "A healing chime on the ally who needs it most." },
                new AbilityDef { name = "Grand Finale", kind = AbKind.Haste, cd = 22, radius = 6f, value = 0.45f, power = 0.4f, duration = 4f, desc = "Allies nearby +45% speed and +40% attack speed." });
            S2x("bellamy", new AbilityDef { name = "Dissonance", kind = AbKind.Shot, cd = 9, range = 7f, width = 0.6f, power = 1.0f, stun = 0.9f, speed = 14f, desc = "A sour note that stuns the first enemy hit." });
            Look("bellamy", new Look { skin = skinB, main = ChampArt.C("c04050"), accent = ChampArt.C("f0c060"), pants = ChampArt.C("5a2030"), hair = ChampArt.C("3a2010"), gear = Gear.PlumeHelmet, weapon = Weapon.Lantern, cape = true, capeCol = ChampArt.C("8a2030"), glow = ChampArt.C("ffe080") });
            Fx("Chime", Elem.Sound, Sig.Heal); Fx("Grand Finale", Elem.Sound, Sig.Notes); Fx("Dissonance", Elem.Sound, Sig.Note); BasicR("bellamy", Proj.Note, Elem.Sound);

            C("posy", "Posy", Role.Support, 860, 45, 22, 4.5f, 0.85f, 3.45f, Tag.Sustain | Tag.Peel | Tag.Backline,
                ChampArt.C("f080b0"), "Flower sprite. Everything she touches grows back.",
                new AbilityDef { name = "Petal Mend", kind = AbKind.Heal, cd = 6, range = 6f, power = 3.2f, desc = "Heals the ally who needs it most." },
                new AbilityDef { name = "Full Bloom", kind = AbKind.Heal, cd = 24, range = 6f, radius = 6f, power = 4.6f, desc = "Heals every ally round the target." });
            S2x("posy", new AbilityDef { name = "Bramble Shield", kind = AbKind.Shield, cd = 10, range = 6f, power = 2.4f, duration = 3f, desc = "A shield of brambles on the ally under fire." });
            Look("posy", new Look { size = 0.88f, head = 1.15f, skin = skinA, main = ChampArt.C("f080b0"), accent = ChampArt.C("80e060"), pants = ChampArt.C("a04070"), hair = ChampArt.C("f0d040"), longHair = true, gear = Gear.LeafCrown, weapon = Weapon.Staff, glow = ChampArt.C("ffa0d0") });
            Fx("Petal Mend", Elem.Nature, Sig.Heal); Fx("Full Bloom", Elem.Nature, Sig.Bloom); Fx("Bramble Shield", Elem.Nature, Sig.Bubble); BasicR("posy", Proj.Light, Elem.Nature);

            C("kettle", "Kettle", Role.Support, 1340, 58, 44, 1.5f, 0.85f, 3.55f, Tag.Engage | Tag.Frontline | Tag.Control,
                ChampArt.C("b08a40"), "Brass boiler golem. Always about to blow.",
                new AbilityDef { name = "Steam Burst", kind = AbKind.Nova, cd = 9, radius = 2.4f, power = 1.1f, slow = 0.5f, desc = "Vents scalding steam round him; slows." },
                new AbilityDef { name = "Boiler Blast", kind = AbKind.Leap, cd = 24, range = 6.5f, radius = 3f, power = 1.6f, stun = 1.4f, desc = "Blasts himself into a group; stuns." });
            S2x("kettle", new AbilityDef { name = "Rivet Hook", kind = AbKind.Hook, cd = 11, range = 7f, width = 0.5f, power = 1.2f, stun = 0.6f, speed = 15f, desc = "Hooks the first enemy hit and reels it in." });
            Look("kettle", new Look { size = 1.15f, width = 1.3f, bulky = true, skin = ChampArt.C("b08a40"), main = ChampArt.C("8a6a30"), accent = ChampArt.C("e0e0e0"), pants = ChampArt.C("5a4420"), hair = ChampArt.C("8a6a30"), face = FaceKind.Golem, gear = Gear.Goggles, weapon = Weapon.Fists, glow = ChampArt.C("ffffff") });
            Fx("Steam Burst", Elem.Water, Sig.Smoke); Fx("Boiler Blast", Elem.Fire, Sig.Slam); Fx("Rivet Hook", Elem.Steel, Sig.Hook); Basic("kettle", Swing.Smash, Elem.Steel);

            C("seraphel", "Seraphel", Role.Support, 870, 48, 22, 4.6f, 0.85f, 3.45f, Tag.Sustain | Tag.Peel | Tag.Backline,
                ChampArt.C("f0e0a0"), "Fallen angel. Her wings are a wall.",
                new AbilityDef { name = "Holy Light", kind = AbKind.Shot, cd = 8, range = 7.5f, width = 0.5f, power = 1.6f, slow = 0.3f, speed = 18f, desc = "A beam of light; slows." },
                new AbilityDef { name = "Sanctuary", kind = AbKind.Shield, cd = 24, radius = 5.5f, power = 2.8f, duration = 4f, desc = "Shields every ally round her." });
            S2x("seraphel", new AbilityDef { name = "Guardian Wing", kind = AbKind.Shield, cd = 9, range = 6f, power = 2.6f, duration = 3f, desc = "Wraps a wing round the ally under fire." });
            Look("seraphel", new Look { skin = skinA, main = ChampArt.C("f8f4e8"), accent = ChampArt.C("e0b040"), pants = ChampArt.C("c8c0a8"), hair = ChampArt.C("f0d890"), longHair = true, gear = Gear.Halo, robe = true, weapon = Weapon.Orb, cape = true, capeCol = ChampArt.C("ffffff"), glow = ChampArt.C("fff0b0") });
            Fx("Holy Light", Elem.Holy, Sig.Beam); Fx("Sanctuary", Elem.Holy, Sig.Dome); Fx("Guardian Wing", Elem.Holy, Sig.Bubble); BasicR("seraphel", Proj.Light, Elem.Holy);

            // ---- lane positions
            P("gorehorn", Pos.Top | Pos.Jungle); P("frostmaw", Pos.Support | Pos.Top); P("ironveil", Pos.Top | Pos.Support); P("tidewall", Pos.Jungle | Pos.Top);
            P("ruskar", Pos.Top | Pos.Jungle); P("kaida", Pos.Top | Pos.Mid); P("torvald", Pos.Top | Pos.Jungle); P("mako", Pos.Jungle | Pos.Top);
            P("wisp", Pos.Mid | Pos.Jungle); P("razi", Pos.Jungle | Pos.Mid); P("moth", Pos.Mid); P("kirra", Pos.Jungle);
            P("juniper", Pos.Bot); P("gale", Pos.Bot | Pos.Mid); P("rivet", Pos.Bot); P("saffi", Pos.Bot);
            P("ashra", Pos.Mid); P("glacia", Pos.Mid | Pos.Support); P("verdant", Pos.Mid | Pos.Support); P("zephra", Pos.Mid); P("umbra", Pos.Mid | Pos.Support);
            P("bellamy", Pos.Support); P("posy", Pos.Support); P("kettle", Pos.Support | Pos.Top); P("seraphel", Pos.Support);
        }

        static void S2x(string id, AbilityDef ab) => S2(id, ab);
        static void Look(string id, Look l) => ChampArt.SetLook(id, l);
        static void Fx(string ability, Elem e, Sig s) => Vfx.Register(ability, e, s);
        static void Basic(string id, Swing s, Elem e) => Vfx.RegisterBasic(id, false, Proj.Light, s, e);
        static void BasicR(string id, Proj p, Elem e) => Vfx.RegisterBasic(id, true, p, Swing.Slash, e);
    }
}
