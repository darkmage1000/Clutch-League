using System.Collections.Generic;
using UnityEngine;

namespace ClutchLeague
{
    /// <summary>How an ability's effect is laid out on the ground / in the air (Vfx.Flair).</summary>
    public enum Flair
    {
        Burst,      // motifs fly out from the middle
        Spiral,     // motifs spun out along spiral arms
        Rain,       // motifs fall from the sky over the area
        Fountain,   // motifs thrown up, falling back
        Implode,    // motifs rush in from the rim (pulls, charms, snares)
        Orbit,      // motifs circle the caster / target for a while
        Pillars,    // columns of light come down
        Shockwave,  // rings rolling out over cracked ground, debris low
        Spikes,     // motifs erupt out of the ground
        Scatter,    // motifs spray out and settle on the ground
        Twin,       // two runes turning against each other
        Bloom,      // motifs open in layers like a flower
        Clouds,     // dark clouds gather, motifs drop out of them
        Meteor,     // one huge motif falls, crater
        Vortex,     // motifs swirl inward
        Crown,      // motifs stand up in a ring round the spot
        Wave,       // curling crescents roll outward
        Streak,     // a line: dashes, beams
        Storm,      // bolts strike random points
    }

    /// <summary>One ability's look: two colours, a main motif and a second one, and a layout.</summary>
    public class AbLook
    {
        public Color a, b;
        public Motif m, m2;
        public Flair f;
        public Elem e;          // material, for trails and sounds (from the old element table)
        public bool eSet;
        public float scale = 1f;
    }

    /// <summary>
    /// Every ability's look, by name. All 165 abilities of the original roster have their own entry and no two
    /// share motif + layout + colours; abilities of champions released during a career get a derived look
    /// (`Derive`: the template's layout with a motif swapped and the colours turned toward the new champion).
    /// </summary>
    public static class AbilityLooks
    {
        static readonly Dictionary<string, AbLook> looks = new Dictionary<string, AbLook>();

        static void L(string name, string a, string b, Motif m, Motif m2, Flair f, float scale = 1f) =>
            looks[name] = new AbLook { a = ChampArt.C(a), b = ChampArt.C(b), m = m, m2 = m2, f = f, scale = scale };

        static AbilityLooks()
        {
            // grumhold
            L("Rockslide", "b08858", "6a5038", Motif.Rock, Motif.Sand, Flair.Rain);
            L("Granite Skin", "a8a8b0", "6e6a64", Motif.Hex, Motif.Rock, Flair.Crown);
            L("Mountain's Call", "d0a060", "7a5a30", Motif.Horn, Motif.Rock, Flair.Implode, 1.2f);
            // maribel
            L("Aegis Toss", "ffe27a", "fff6c8", Motif.Shield, Motif.Star, Flair.Burst);
            L("Shield Bash", "ffd24a", "c08a20", Motif.Shield, Motif.Spark, Flair.Shockwave);
            L("Last Stand", "fff0a0", "ffb84a", Motif.Cross, Motif.Wing, Flair.Pillars, 1.2f);
            // thane
            L("Shoulder Charge", "c8d2e6", "7a8aa8", Motif.Fist, Motif.Smoke, Flair.Streak);
            L("War Cry", "ff5a3a", "ffc040", Motif.Chevron, Motif.Fist, Flair.Shockwave);
            L("Hold the Line", "e04040", "f0c0a0", Motif.Spear, Motif.Shield, Flair.Crown, 1.2f);
            // kord
            L("Gap Hammer", "c8a070", "604020", Motif.Hammer, Motif.Rock, Flair.Shockwave);
            L("Quake Stomp", "9a7a50", "e0c090", Motif.Rock, Motif.Sand, Flair.Spikes);
            L("Rampage", "ff3040", "ff9a50", Motif.Flame, Motif.Drop, Flair.Fountain, 1.2f);
            // sable
            L("Cleave", "e6ecff", "9aa8c8", Motif.Blade, Motif.Spark, Flair.Burst);
            L("Lunging Cut", "b8c8ff", "5a6ac0", Motif.Sword, Motif.Blade, Flair.Streak);
            L("Whirlwind", "dfe8ff", "7a8cff", Motif.Sword, Motif.Blade, Flair.Spiral, 1.2f);
            // brakka
            L("Skull Rush", "e8dcc0", "8a6a40", Motif.Skull, Motif.Rock, Flair.Shockwave);
            L("Ground Pound", "b07040", "ffd090", Motif.Fist, Motif.Rock, Flair.Implode);
            L("Meteor Leap", "ff7a24", "ffd040", Motif.Flame, Motif.Rock, Flair.Meteor, 1.2f);
            // nyx
            L("Shadowstep", "a050f0", "3a1060", Motif.Smoke, Motif.Moon, Flair.Burst);
            L("Shadow Dagger", "c070ff", "301050", Motif.Dagger, Motif.Smoke, Flair.Burst);
            L("Death Mark", "ff3080", "5a0a40", Motif.Eye, Motif.Blade, Flair.Twin, 1.2f);
            // kestrel
            L("Talon Dive", "ff4050", "ffd0a0", Motif.Feather, Motif.Claw, Flair.Streak);
            L("Rending Claws", "ff6070", "801020", Motif.Claw, Motif.Drop, Flair.Burst);
            L("Flurry", "ffe0f0", "ff8090", Motif.Feather, Motif.Chevron, Flair.Orbit, 1.2f);
            // shiv
            L("Venom Fan", "9be33a", "3a6010", Motif.Dagger, Motif.Drop, Flair.Scatter);
            L("Toxic Lunge", "c0ff40", "4a8a20", Motif.Fang, Motif.Drop, Flair.Streak);
            L("Smoke Cloud", "6a8a40", "2a3a20", Motif.Smoke, Motif.Skull, Flair.Vortex, 1.2f);
            // orrin
            L("Piercing Arrow", "7ce05a", "e0ffd0", Motif.Arrow, Motif.Leaf, Flair.Streak);
            L("Pinning Shot", "50b040", "a07040", Motif.Arrow, Motif.Thorn, Flair.Spikes);
            L("Arrow Rain", "6ad04a", "f0e8a0", Motif.Arrow, Motif.Leaf, Flair.Rain, 1.2f);
            // pip
            L("Overclock", "7ad4ff", "ffffff", Motif.Gear, Motif.Spark, Flair.Orbit);
            L("Shock Mine", "60c8ff", "2050a0", Motif.Bolt, Motif.Gear, Flair.Burst);
            L("Gatling", "ffd060", "7ad4ff", Motif.Bullet, Motif.Gear, Flair.Fountain, 1.2f);
            // silas
            L("Tumble", "d0b080", "6a5a40", Motif.Smoke, Motif.Sand, Flair.Streak);
            L("Flash Bang", "ffffff", "ffe080", Motif.Star, Motif.Spark, Flair.Burst);
            L("Longshot", "ffd080", "ffffff", Motif.Bullet, Motif.Spark, Flair.Streak, 1.2f);
            // isolde
            L("Fireball", "ff7a24", "ffd060", Motif.Flame, Motif.Spark, Flair.Burst);
            L("Flame Wave", "ff5020", "ffb040", Motif.Flame, Motif.Smoke, Flair.Wave);
            L("Meteor", "ff6010", "ffe080", Motif.Rock, Motif.Flame, Flair.Meteor, 1.3f);
            // corvin
            L("Storm Bolt", "7ad4ff", "e0f8ff", Motif.Bolt, Motif.Spark, Flair.Burst);
            L("Static Field", "a0e0ff", "4060ff", Motif.Spark, Motif.Bolt, Flair.Twin);
            L("Thunderhead", "9ab0ff", "ffffff", Motif.Bolt, Motif.Spark, Flair.Clouds, 1.2f);
            // mire
            L("Bog Snare", "6a8a2a", "b0e070", Motif.Blob, Motif.Bubble, Flair.Spikes);
            L("Toxic Spit", "b0ff30", "406010", Motif.Drop, Motif.Bubble, Flair.Scatter);
            L("Sinkhole", "4a6a2a", "9be33a", Motif.Bubble, Motif.Skull, Flair.Vortex, 1.2f);
            // lumen
            L("Mend", "ffe27a", "fffbe0", Motif.Plus, Motif.Star, Flair.Fountain);
            L("Purify", "ffffff", "a0e0ff", Motif.Cross, Motif.Bubble, Flair.Burst);
            L("Radiance", "fff0a0", "ffffff", Motif.Sun, Motif.Star, Flair.Pillars, 1.2f);
            // hollis
            L("Chain Hook", "4ab0ff", "c0c8d0", Motif.Chain, Motif.Drop, Flair.Burst);
            L("Tidal Surge", "3aa0ff", "c0f0ff", Motif.Drop, Motif.Bubble, Flair.Wave);
            L("Maelstrom", "2a80e0", "80e0ff", Motif.Drop, Motif.Shell, Flair.Vortex, 1.2f);
            // wren
            L("Tailwind", "c8fff8", "80e0d0", Motif.Feather, Motif.Chevron, Flair.Spiral);
            L("Gust", "e0fffa", "90d8ff", Motif.Swirl, Motif.Feather, Flair.Burst);
            L("Windwall", "b0fff0", "60c0d0", Motif.Swirl, Motif.Feather, Flair.Orbit, 1.2f);
            // ironjaw
            L("Iron Lunge", "6ab0a0", "c0c8d0", Motif.Fang, Motif.Chain, Flair.Streak);
            L("Jaw Snap", "f0f0e0", "3a7a6a", Motif.Fang, Motif.Spark, Flair.Burst);
            L("Death Roll", "2a7a9a", "c0f0ff", Motif.Fang, Motif.Drop, Flair.Spiral, 1.2f);
            // basalt
            L("Boulder Hurl", "8a8070", "d0a060", Motif.Rock, Motif.Sand, Flair.Burst);
            L("Stone Ward", "a09888", "ffd090", Motif.Rune, Motif.Rock, Flair.Spikes);
            L("Tectonic Slam", "c07030", "ffb050", Motif.Stone, Motif.Rock, Flair.Shockwave, 1.3f);
            // varga
            L("Bloodspin", "ff4050", "ffa0a0", Motif.Axe, Motif.Drop, Flair.Spiral);
            L("Axe Throw", "e04050", "c0c0c8", Motif.Axe, Motif.Drop, Flair.Burst);
            L("Undying Rage", "ff2030", "ffd040", Motif.Skull, Motif.Flame, Flair.Fountain, 1.2f);
            // rook
            L("Spear Rush", "c0d0e8", "ffb040", Motif.Spear, Motif.Spark, Flair.Streak);
            L("Spear Sweep", "a0b8e0", "ffffff", Motif.Spear, Motif.Blade, Flair.Burst);
            L("Final Thrust", "ffffff", "ffc040", Motif.Spear, Motif.Star, Flair.Implode, 1.3f);
            // vesper
            L("Umbral Knife", "8040e0", "ff60c0", Motif.Dagger, Motif.Moon, Flair.Twin);
            L("Dusk Step", "6030a0", "ff9050", Motif.Moon, Motif.Smoke, Flair.Burst);
            L("Nightfall", "5020a0", "c0a0ff", Motif.Moon, Motif.Blade, Flair.Scatter, 1.2f);
            // quill
            L("Quill Dash", "e8dcc0", "7ce05a", Motif.Quill, Motif.Leaf, Flair.Streak);
            L("Spine Burst", "d0c090", "90e060", Motif.Quill, Motif.Thorn, Flair.Burst);
            L("Needle Storm", "f0e8c0", "50c040", Motif.Quill, Motif.Leaf, Flair.Rain, 1.2f);
            // cinder
            L("Flare", "ffc040", "ff5020", Motif.Star, Motif.Flame, Flair.Burst);
            L("Scatter Shot", "ff9030", "ffe0a0", Motif.Bullet, Motif.Spark, Flair.Scatter);
            L("Firestorm", "ff7020", "ffd060", Motif.Flame, Motif.Star, Flair.Rain, 1.2f);
            // lark
            L("Long Note", "ffe060", "fff8c0", Motif.Note, Motif.Star, Flair.Burst);
            L("Lullaby", "c0a0ff", "ffe060", Motif.Note, Motif.Moon, Flair.Orbit);
            L("Crescendo", "ffd040", "ff80c0", Motif.Note, Motif.Bell, Flair.Pillars, 1.2f);
            // solenne
            L("Sunlance", "fff0a0", "ffb040", Motif.Sun, Motif.Spark, Flair.Streak);
            L("Dawn Shield", "ffd890", "ff9050", Motif.Sun, Motif.Feather, Flair.Burst);
            L("Solar Bloom", "ffe060", "ff8040", Motif.Petal, Motif.Sun, Flair.Bloom, 1.2f);
            // hex
            L("Hex Bolt", "c070ff", "40ff90", Motif.Eye, Motif.Rune, Flair.Burst);
            L("Curse Pool", "9040e0", "40e090", Motif.Skull, Motif.Rune, Flair.Twin);
            L("Petrify", "b0b0c0", "c070ff", Motif.Eye, Motif.Rock, Flair.Spikes, 1.2f);
            // cairn
            L("Shepherd Leap", "b0d080", "8a6a40", Motif.Hoof, Motif.Rock, Flair.Shockwave);
            L("Stone Guard", "a0a090", "e0e0b0", Motif.Stone, Motif.Shield, Flair.Crown);
            L("Standing Stones", "c0b890", "80c0ff", Motif.Stone, Motif.Rune, Flair.Crown, 1.2f);
            // fen
            L("Marsh Mend", "60d0b0", "c0ffe0", Motif.Drop, Motif.Leaf, Flair.Fountain);
            L("Leech", "60a080", "ff5060", Motif.Drop, Motif.Heart, Flair.Burst);
            L("Rushing Tide", "40b0e0", "e0ffff", Motif.Drop, Motif.Chevron, Flair.Wave, 1.2f);
            // gorehorn
            L("Gore", "c09060", "fff0d0", Motif.Horn, Motif.Rock, Flair.Streak);
            L("Thick Hide", "8a7a60", "d0c0a0", Motif.Shell, Motif.Hex, Flair.Orbit);
            L("Stampede", "a06a40", "e0c090", Motif.Hoof, Motif.Smoke, Flair.Streak, 1.2f);
            // frostmaw
            L("Frost Breath", "a0e8ff", "ffffff", Motif.Snow, Motif.Shard, Flair.Wave);
            L("Frozen Ground", "80d0ff", "e0f8ff", Motif.Shard, Motif.Snow, Flair.Spikes);
            L("Avalanche", "e0f0ff", "8ab0d0", Motif.Snow, Motif.Rock, Flair.Rain, 1.2f);
            // ironveil
            L("Veil Strike", "c0c8e0", "8060c0", Motif.Shield, Motif.Spark, Flair.Streak);
            L("Phalanx", "a8b4d0", "ffffff", Motif.Shield, Motif.Hex, Flair.Twin);
            L("Iron Oath", "ffe890", "c0c8e0", Motif.Shield, Motif.Cross, Flair.Pillars, 1.2f);
            // tidewall
            L("Pincer Grab", "ff7a50", "4ab0ff", Motif.Pincer, Motif.Drop, Flair.Burst);
            L("Shell Up", "f08a60", "ffe0c0", Motif.Shell, Motif.Bubble, Flair.Crown);
            L("Tsunami Crash", "2a90ff", "e0ffff", Motif.Drop, Motif.Shell, Flair.Wave, 1.3f);
            // ruskar
            L("Lunge Bite", "ff5050", "ffc0a0", Motif.Fang, Motif.Claw, Flair.Streak);
            L("Howl", "c0c8ff", "ff4050", Motif.Skull, Motif.Moon, Flair.Shockwave);
            L("Blood Moon", "ff2030", "ffd0c0", Motif.Moon, Motif.Drop, Flair.Orbit, 1.2f);
            // kaida
            L("Glaive Thrust", "c8fff8", "60d0c0", Motif.Spear, Motif.Feather, Flair.Streak);
            L("Crescent Step", "e0fff8", "90a0ff", Motif.Blade, Motif.Feather, Flair.Streak);
            L("Thousand Cuts", "b0fff0", "ffffff", Motif.Blade, Motif.Spark, Flair.Vortex, 1.2f);
            // torvald
            L("Thunder Axe", "ffe060", "7ad4ff", Motif.Axe, Motif.Bolt, Flair.Burst);
            L("Storm Guard", "7ad4ff", "ffffff", Motif.Bolt, Motif.Shield, Flair.Shockwave);
            L("Ragnarok", "a0d8ff", "ffe060", Motif.Hammer, Motif.Bolt, Flair.Storm, 1.3f);
            // mako
            L("Riptide", "2a80c0", "c0f0ff", Motif.Fin, Motif.Drop, Flair.Streak);
            L("Feeding Frenzy", "ff4060", "2a80c0", Motif.Fang, Motif.Drop, Flair.Orbit);
            L("Jaws", "e0f0ff", "ff3040", Motif.Fang, Motif.Drop, Flair.Implode, 1.3f);
            // wisp
            L("Phase Strike", "a0ffe0", "6040c0", Motif.Wisp, Motif.Smoke, Flair.Burst);
            L("Spirit Bolt", "80ffd0", "c0a0ff", Motif.Wisp, Motif.Star, Flair.Burst);
            L("Soul Rend", "60ffc0", "402080", Motif.Skull, Motif.Wisp, Flair.Implode, 1.2f);
            // razi
            L("Sand Dash", "e0c080", "fff0c0", Motif.Sand, Motif.Smoke, Flair.Streak);
            L("Blinding Sand", "e8d090", "b08040", Motif.Sand, Motif.Eye, Flair.Scatter);
            L("Mirage Cut", "f0d890", "ff9050", Motif.Blade, Motif.Sand, Flair.Twin, 1.2f);
            // moth
            L("Dust Bolt", "fff0a0", "c0a060", Motif.Star, Motif.Sand, Flair.Burst);
            L("Flutter", "ffe8c0", "a0a0ff", Motif.Wing, Motif.Sand, Flair.Streak);
            L("Lamplight Lure", "ffd060", "ff80c0", Motif.Heart, Motif.Wing, Flair.Implode, 1.2f);
            // kirra
            L("Pounce", "ff6080", "ffe0e8", Motif.Paw, Motif.Claw, Flair.Streak);
            L("Scratch", "ff4070", "ffd0d0", Motif.Claw, Motif.Paw, Flair.Scatter);
            L("Nine Lives", "c070ff", "ffd0ff", Motif.Paw, Motif.Heart, Flair.Orbit, 1.2f);
            // juniper
            L("Pebble Volley", "c0a070", "7ce05a", Motif.Rock, Motif.Leaf, Flair.Scatter);
            L("Snare Trap", "8a6a40", "7ce05a", Motif.Vine, Motif.Leaf, Flair.Implode);
            L("Bramble Field", "60b040", "c060a0", Motif.Thorn, Motif.Vine, Flair.Spikes, 1.2f);
            // gale
            L("Wind Step", "c8fff8", "ffffff", Motif.Swirl, Motif.Feather, Flair.Streak);
            L("Gale Volley", "a0f0ff", "e0ffff", Motif.Arrow, Motif.Swirl, Flair.Scatter);
            L("Skybreaker", "e0ffff", "80c0ff", Motif.Arrow, Motif.Swirl, Flair.Streak, 1.3f);
            // rivet
            L("Cannonball", "505058", "ff8030", Motif.Bomb, Motif.Smoke, Flair.Burst);
            L("Recoil", "a0a0a8", "ff9030", Motif.Smoke, Motif.Gear, Flair.Streak);
            L("Big Bertha", "404048", "ffb040", Motif.Bomb, Motif.Flame, Flair.Meteor, 1.3f);
            // saffi
            L("Fan the Hammer", "fff0c0", "ffb040", Motif.Bullet, Motif.Star, Flair.Burst);
            L("Ricochet", "e0e0e8", "ffd060", Motif.Bullet, Motif.Star, Flair.Streak);
            L("High Noon", "ffe080", "ff7030", Motif.Sun, Motif.Bullet, Flair.Streak, 1.3f);
            // ashra
            L("Ember Lance", "ff5020", "ffd080", Motif.Flame, Motif.Spark, Flair.Streak);
            L("Cinder Ring", "ff8030", "ffd040", Motif.Flame, Motif.Smoke, Flair.Crown);
            L("Phoenix Fall", "ff6020", "ffe060", Motif.Wing, Motif.Feather, Flair.Meteor, 1.3f);
            // glacia
            L("Frost Shard", "a0e8ff", "ffffff", Motif.Shard, Motif.Snow, Flair.Burst);
            L("Frozen Tomb", "c0f0ff", "80c0ff", Motif.Shard, Motif.Snow, Flair.Crown);
            L("Blizzard", "e0f8ff", "80b0ff", Motif.Snow, Motif.Shard, Flair.Clouds, 1.2f);
            // verdant
            L("Thorn Burst", "70d050", "c08040", Motif.Thorn, Motif.Leaf, Flair.Burst);
            L("Rejuvenate", "a0ff80", "ffffff", Motif.Leaf, Motif.Plus, Flair.Spiral);
            L("Strangling Roots", "6a8a30", "a0ff60", Motif.Vine, Motif.Thorn, Flair.Implode, 1.2f);
            // zephra
            L("Arc Bolt", "c0a0ff", "7ad4ff", Motif.Bolt, Motif.Star, Flair.Burst);
            L("Static Step", "a0c0ff", "ffffff", Motif.Bolt, Motif.Spark, Flair.Streak);
            L("Tempest", "8090ff", "ffffff", Motif.Bolt, Motif.Swirl, Flair.Storm, 1.3f);
            // umbra
            L("Void Orb", "6020c0", "c080ff", Motif.Orb, Motif.Smoke, Flair.Vortex);
            L("Grasping Shade", "502090", "ff60a0", Motif.Claw, Motif.Smoke, Flair.Implode);
            L("Eclipse", "301060", "ffe060", Motif.Moon, Motif.Sun, Flair.Twin, 1.3f);
            // bellamy
            L("Chime", "ffe060", "a0ffe0", Motif.Bell, Motif.Note, Flair.Shockwave);
            L("Serenade", "ff80c0", "ffe060", Motif.Heart, Motif.Note, Flair.Burst);
            L("Grand Finale", "ffd040", "ff60a0", Motif.Note, Motif.Star, Flair.Fountain, 1.2f);
            // posy
            L("Petal Mend", "ff90c0", "ffe0f0", Motif.Petal, Motif.Plus, Flair.Fountain);
            L("Bramble Shield", "70c050", "ff90c0", Motif.Thorn, Motif.Petal, Flair.Orbit);
            L("Full Bloom", "ff80b0", "a0ff80", Motif.Petal, Motif.Leaf, Flair.Bloom, 1.2f);
            // kettle
            L("Steam Burst", "e0e8f0", "ff9050", Motif.Smoke, Motif.Gear, Flair.Fountain);
            L("Rivet Hook", "a0a0a8", "ff9030", Motif.Hook, Motif.Gear, Flair.Burst);
            L("Boiler Blast", "ff8030", "e0e8f0", Motif.Gear, Motif.Smoke, Flair.Shockwave, 1.2f);
            // seraphel
            L("Holy Light", "fff6c0", "ffe27a", Motif.Wing, Motif.Star, Flair.Pillars);
            L("Judgement", "ffe060", "ffffff", Motif.Sword, Motif.Cross, Flair.Pillars);
            L("Sanctuary", "fff0a0", "ffffff", Motif.Wing, Motif.Feather, Flair.Crown, 1.2f);
        }

        /// <summary>The look of an ability (a made-up one from its element and kind when it has none).</summary>
        public static AbLook Of(AbilityDef ab)
        {
            if (ab == null) return Fallback(Elem.Arcane, AbKind.Nova);
            if (looks.TryGetValue(ab.name, out var l)) { if (!l.eSet) { l.e = Vfx.Of(ab).e; l.eSet = true; } return l; }
            var f = Fallback(Vfx.Of(ab).e, ab.kind);
            looks[ab.name] = f;
            return f;
        }

        static AbLook Fallback(Elem e, AbKind k)
        {
            Motif m;
            switch (e)
            {
                case Elem.Fire: m = Motif.Flame; break;
                case Elem.Lightning: m = Motif.Bolt; break;
                case Elem.Nature: m = Motif.Leaf; break;
                case Elem.Poison: m = Motif.Drop; break;
                case Elem.Shadow: m = Motif.Moon; break;
                case Elem.Holy: m = Motif.Cross; break;
                case Elem.Water: m = Motif.Drop; break;
                case Elem.Wind: m = Motif.Swirl; break;
                case Elem.Earth: m = Motif.Rock; break;
                case Elem.Steel: m = Motif.Blade; break;
                case Elem.Blood: m = Motif.Fang; break;
                case Elem.Sound: m = Motif.Note; break;
                case Elem.Sun: m = Motif.Sun; break;
                default: m = Motif.Rune; break;
            }
            return new AbLook { a = Vfx.Main(e), b = Vfx.Light(e), m = m, m2 = Motif.Spark, f = Flair.Burst, e = e, eSet = true };
        }

        static readonly Motif[] Swaps =
        {
            Motif.Shard, Motif.Leaf, Motif.Petal, Motif.Thorn, Motif.Feather, Motif.Blade, Motif.Star, Motif.Moon, Motif.Rune,
            Motif.Skull, Motif.Fang, Motif.Gear, Motif.Snow, Motif.Sand, Motif.Wing, Motif.Eye, Motif.Heart, Motif.Hex,
            Motif.Orb, Motif.Swirl, Motif.Vine, Motif.Bubble, Motif.Wisp, Motif.Note,
        };

        /// <summary>
        /// A look for an ability of a champion released during a career: the template's layout and second motif,
        /// a different main motif, and colours turned toward the new champion's colour. Same seed, same look.
        /// </summary>
        public static void Derive(string newName, AbilityDef template, int seed, Color champ)
        {
            var src = Of(template);
            var r = new System.Random(seed);
            var m = Swaps[r.Next(Swaps.Length)];
            if (m == src.m) m = Swaps[(System.Array.IndexOf(Swaps, m) + 1) % Swaps.Length];
            looks[newName] = new AbLook
            {
                a = Color.Lerp(src.a, champ, 0.65f), b = Color.Lerp(src.b, Color.Lerp(champ, Color.white, 0.5f), 0.5f),
                m = m, m2 = src.m2, f = src.f, e = src.e, eSet = src.eSet, scale = src.scale,
            };
        }
    }
}
