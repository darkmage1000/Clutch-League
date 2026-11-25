using System;
using System.Collections.Generic;
using UnityEngine;

namespace ClutchLeague
{
    public enum Role { Tank, Fighter, Assassin, Marksman, Mage, Support }

    public enum AbKind
    {
        Dash,     // run to a target, hit on arrival (radius > 0 = splash)
        Leap,     // jump to the best cluster point, land with an AoE
        Nova,     // burst around self (taunt / slow / stun / self heal)
        Shot,     // skillshot line projectile (can be dodged)
        Hook,     // skillshot that pulls the first enemy it hits
        Zone,     // delayed AoE at a point (telegraphed, can be dodged)
        Heal,     // heal one ally (radius > 0 = everyone round them)
        Shield,   // shield one ally (radius > 0 = everyone round the caster)
        Buff,     // self buff: attack speed / lifesteal / damage reduction
        Haste,    // allies round the caster move and attack faster
        Blink,    // teleport behind a target and strike, brief stealth
        Execute,  // single target, more damage the lower its health
        Tumble,   // hop away from the nearest threat, next attack empowered
        Cone,     // instant wedge in front (radius = length, arc = half angle in degrees)
        Beam,     // instant line through everything (range, width)
        Chain,    // lightning that jumps from the target to `chains` more enemies close by
        Sweep,    // dash through a line, hitting everyone passed
        Global,   // hits every enemy champion the team can see, anywhere
        Stasis,   // the caster turns untouchable (and can't act) for `duration`
    }

    [Flags]
    public enum Tag
    {
        None = 0, Engage = 1, Peel = 2, Dive = 4, Poke = 8, Sustain = 16, Burst = 32, AoE = 64,
        Frontline = 128, Backline = 256, Control = 512, Hypercarry = 1024, Mobile = 2048,
    }

    /// <summary>Lane positions; a lineup slot index 0-4 is the bit (Top, Jungle, Mid, Bot, Support).</summary>
    [Flags]
    public enum Pos { None = 0, Top = 1, Jungle = 2, Mid = 4, Bot = 8, Support = 16 }

    /// <summary>When a champion is at its strongest: early (hits hard from level 1, falls off), all game, or late
    /// (weak early, the strongest from about level 12). Every class has all three.</summary>
    public enum Curve { Early, Even, Late }

    public class AbilityDef
    {
        public string name, desc;
        public AbKind kind;
        public float cd, range, radius, power, stun, slow, slowDur = 2f, value, duration, delay, speed = 15f, width = 0.5f;
        public bool pierce, taunt;
        public float selfHeal, selfDR, stealth;
        public bool magic;               // magic damage (vs magic resist, scales with ability power); set from the champion

        // ---- extra effects (any kind that hits enemies)
        public float knock;              // pushed this far away (negative: pulled in) from the caster / the zone / the line
        public float root;               // can't move (can still attack and cast)
        public float silence;            // can't cast
        public float fear;               // runs away from the caster
        public float charm;              // walks helplessly to the caster
        public float burn;               // damage over time: this fraction of the hit again over burnTime
        public float burnTime = 3f;
        public float vuln;               // takes this much more damage (0.2 = +20%)
        public float shred;              // loses this fraction of armour and magic resist
        public float debuffTime = 4f;    // how long vuln / shred last
        public float drain;              // heals the caster for this fraction of the damage dealt
        public float mark;               // marks the target: the caster's next hit on it deals this x the ability base extra
        public int chains;               // Chain: extra jumps
        public float arc = 45f;          // Cone: half angle
        // ---- how it plays
        public bool returns;             // Shot: flies back to the caster, hitting again
        public float linger;             // Zone: after landing it stays this long, burning everyone inside every 0.5 s
        public float trap;               // Zone: armed this long; goes off when an enemy champion steps in (or fizzles)
        public int charges;              // can be cast this many more times in quick succession before the cooldown
        public bool resetOnKill;         // the cooldown comes back when it (or a hit right after) kills a champion
        public bool cleanse;             // removes crowd control from the caster / the allies it touches
        public float revive;             // the target cheats death for this long (survives at 25%)
        public float speedUp;            // the caster (Buff / Stasis) or the allies touched move this much faster
        public bool global;              // Heal / Shield: every ally anywhere on the map
        // ---- twists (mechanics pass, 2026-11-23): what makes look-alike abilities play differently
        public float echo;               // Zone / Nova / Cone / Beam / Leap: goes off again this many seconds later at half strength (no hard crowd control the second time)
        public float reap;               // +this x the target's missing health in damage (0.6 = +60% on an almost dead target)
        public bool grapple;             // Hook: the caster flies to whoever it hits instead of pulling them in
        public float chainGrow;          // Chain: each jump hits this much harder instead of 20% weaker
        public float splash;             // Heal / Shield: also hits enemies within 2.5 m of each ally touched, for this x power, with the ability's effects
        public float regen;              // Heal / Shield / Haste: allies touched also heal this x heal power over 3 s
        public float refund;             // this share of the cooldown comes back for every enemy champion hit
        public float trail;              // Dash / Sweep: leaves a field along the path for this long (half damage, the ability's slow / root)
        public float blockShots;         // Shield / Haste: a wall round the caster that destroys enemy projectiles for this long
        public float rewind;             // Blink / Tumble: snaps back to where it started this many seconds later
        public float empowerAllies;      // Haste: allies touched hit this much harder with their next attack
        public float puddle;             // Shot: leaves a field where it hits / Tumble: where it left from, for this long
        public float farBonus;           // Shot / Cone / Beam: damage x (1 + this x distance / range); negative = point blank does more
        public float onHitSlow;          // Buff: attacks slow their target by this while it lasts
        public float endBurst;           // Stasis: bursts on the way out, hitting enemies within 2.6 m for this x power
    }

    public class ChampDef
    {
        public int index;
        public string id, name, blurb;
        public Role role;
        public float hp, ad, armor, range, atkSpeed, move;
        public AbilityDef skill, skill2, ult;
        public Tag tags;
        public Pos positions;
        public float patch = 1f;              // current patch power (buffs / nerfs), 1 = untouched
        public Curve curve = Curve.Even;      // when it peaks (Champions.CurveMul)
        public bool magic;                    // abilities deal magic damage and scale with ability power (mages, enchanters, magic assassins)
        public Color color;

        public bool Ranged => range > 2.5f;
        public bool Plays(int slot) => (positions & (Pos)(1 << slot)) != 0;
        public bool Has(Tag t) => (tags & t) != 0;
    }

    /// <summary>The champion roster. All original. Tuning lives here: one line per number.</summary>
    public static partial class Champions
    {
        public static readonly List<ChampDef> All = new List<ChampDef>();
        public static int Count => All.Count;
        /// <summary>The original roster; champions released during a career come after these.</summary>
        public static int BaseCount { get; private set; }

        public static ChampDef AddNew(ChampDef c) { c.index = All.Count; All.Add(c); return c; }

        public static void ResetToBase()
        {
            if (All.Count > BaseCount) { All.RemoveRange(BaseCount, All.Count - BaseCount); ChampArt.ForgetFrom(BaseCount); }
            foreach (var c in All) c.patch = 1f;
        }
        public static ChampDef Get(int i) => All[i];

        public static readonly Color[] RoleColor =
        {
            new Color(0.45f, 0.62f, 0.85f), // Tank
            new Color(0.9f, 0.55f, 0.3f),   // Fighter
            new Color(0.7f, 0.4f, 0.85f),   // Assassin
            new Color(0.95f, 0.8f, 0.3f),   // Marksman
            new Color(0.4f, 0.8f, 0.95f),   // Mage
            new Color(0.5f, 0.9f, 0.55f),   // Support
        };

        public static string RoleName(Role r) => r.ToString().ToUpper();

        public static readonly string[] CurveName = { "EARLY GAME", "ALL GAME", "LATE GAME" };
        public static readonly Color[] CurveColor = { new Color(1f, 0.55f, 0.35f), new Color(0.75f, 0.8f, 0.85f), new Color(0.6f, 0.75f, 1f) };

        /// <summary>
        /// Damage (attack damage, ability power, so every spell) by level for a curve. Early: +12% at level 1, still
        /// +7% at level 7, then down to -24% by level 14 - a window they must use to close games out (2026-11-22, user:
        /// "early game champs shouldn't scale as well"). Late: -10% at level 1 up to +18% by 14. They cross around
        /// level 8-9 (minute 9-11). Health moves half as much. Even = 1.
        /// </summary>
        public static float CurveMul(Curve c, int level)
        {
            float t = Mathf.Clamp01((level - 1) / 13f);
            switch (c)
            {
                case Curve.Early:
                    // a window, then the fall: near full strength to level 7, then down hard (they must close games out)
                    if (level <= 7) return Mathf.Lerp(1f + CurveEarlyTop, 1f + CurveEarlyTop * 0.6f, (level - 1) / 6f);
                    return Mathf.Lerp(1f + CurveEarlyTop * 0.6f, 1f - CurveEarlyLow, Mathf.Clamp01((level - 7) / 7f));
                case Curve.Late: return Mathf.Lerp(1f - CurveLateLow, 1f + CurveLateTop, t);
                default: return 1f;
            }
        }
        public static float CurveEarlyTop = 0.12f, CurveEarlyLow = 0.24f, CurveLateLow = 0.10f, CurveLateTop = 0.18f;
        public static bool CurvesOn = true;   // (test switch)

        /// <summary>
        /// Launch balance (2026-11-22, user: "highest win rate on the base game should be 55% and lowest 45%"): each
        /// champion's health and attack damage (so every spell, heal and shield it has) x this. Tuned with the threaded
        /// bench (`AiTest.BenchStart` / `BenchReport`: thousands of games, equal players at 78, random lane-legal comps)
        /// until every base champion wins 45-55%. Re-run the bench after changing any champion and fix this table.
        /// </summary>
        public static readonly Dictionary<string, float> LaunchTune = new Dictionary<string, float>
        {
            { "ashra", 0.936f },
            { "basalt", 1.087f },
            { "bellamy", 1.147f },
            { "brakka", 0.897f },
            { "cairn", 1.173f },
            { "cinder", 0.907f },
            { "corvin", 1.096f },
            { "fen", 0.866f },
            { "frostmaw", 0.792f },
            { "glacia", 0.977f },
            { "gorehorn", 0.924f },
            { "grumhold", 0.970f },
            { "hex", 0.930f },
            { "hollis", 1.095f },
            { "ironjaw", 0.940f },
            { "isolde", 0.917f },
            { "juniper", 0.927f },
            { "kaida", 1.028f },
            { "kestrel", 0.878f },
            { "kirra", 1.025f },
            { "kord", 0.893f },
            { "lark", 1.061f },
            { "lumen", 0.797f },
            { "mako", 1.051f },
            { "maribel", 1.035f },
            { "mire", 1.066f },
            { "moth", 0.961f },
            { "nyx", 1.053f },
            { "orrin", 0.978f },
            { "posy", 0.793f },
            { "quill", 0.989f },
            { "razi", 1.077f },
            { "rook", 0.909f },
            { "ruskar", 0.974f },
            { "sable", 1.058f },
            { "saffi", 1.037f },
            { "seraphel", 0.866f },
            { "shiv", 0.947f },
            { "silas", 1.089f },
            { "thane", 0.972f },
            { "tidewall", 1.112f },
            { "torvald", 0.928f },
            { "umbra", 1.100f },
            { "varga", 0.971f },
            { "verdant", 0.977f },
            { "vesper", 1.015f },
            { "wisp", 1.049f },
            { "wren", 1.255f },
            { "zephra", 1.070f },
            { "solenne", 0.983f },   // mechanics pass retune (2026-11-23)
            { "pip", 0.978f },   // mechanics pass retune (2026-11-23)
        };

        /// <summary>Taken off every champion's base health after the launch tune (user, 2026-11-24: "lessen all champ hp by 300").</summary>
        public const float HpCut = 200f;   // 300 on 2026-11-24, then +100 back the same day (user)

        static void Tune()
        {
            foreach (var kv in LaunchTune)
            {
                var c = All.Find(x => x.id == kv.Key);
                if (c == null) { Debug.LogError("LaunchTune: no " + kv.Key); continue; }
                c.hp *= kv.Value; c.ad *= kv.Value;
            }
        }

        /// <summary>
        /// Mages fight with their spells: every mage spell's cooldown x`MageCd` and every damaging one's power
        /// x`MagePower` (heals and shields unchanged), with their basic attacks cut to match (MatchSim.MageAutoMul /
        /// MageAutoAp). Before: 41% of a mage's champion damage was basic attacks; after: ~20%, ~740 damage a minute
        /// (was ~580, spells hit several targets), ~51% wins (2026-11-21, 24 games). Shorter cooldowns alone did
        /// nothing - mages wait for targets more than for cooldowns - it's the power that carries it.
        /// </summary>
        public static float MageCd = 0.8f, MagePower = 1.45f;
        static void MageSpells()
        {
            foreach (var c in All)
                if (c.role == Role.Mage)
                    foreach (var ab in new[] { c.skill, c.skill2, c.ult })
                    {
                        if (ab == null) continue;
                        ab.cd = Mathf.Round(ab.cd * MageCd * 2f) / 2f;
                        if (ab.kind != AbKind.Heal && ab.kind != AbKind.Shield && ab.kind != AbKind.Buff && ab.kind != AbKind.Haste) ab.power *= MagePower;
                    }
        }

        /// <summary>Who peaks when, and the jungle opened to every class (2026-11-21, user: "jung should be any type").</summary>
        static void Curves()
        {
            void K(Curve cv, params string[] ids) { foreach (var id in ids) { var c = All.Find(x => x.id == id); if (c == null) Debug.LogError("Curves: no " + id); else c.curve = cv; } }
            // tanks
            K(Curve.Early, "thane", "ironjaw", "gorehorn"); K(Curve.Late, "grumhold", "tidewall", "frostmaw");
            // fighters
            K(Curve.Early, "rook", "brakka", "mako"); K(Curve.Late, "sable", "kaida", "varga");
            // assassins
            K(Curve.Early, "kestrel", "quill", "kirra"); K(Curve.Late, "nyx", "vesper", "moth");
            // marksmen: lane bullies, ones that come online quickly, hypercarries
            K(Curve.Early, "juniper", "cinder", "rivet"); K(Curve.Late, "pip", "silas", "lark");
            // mages: early burst that falls off, scaling artillery
            K(Curve.Early, "isolde", "ashra", "hex"); K(Curve.Late, "zephra", "solenne", "verdant");
            // supports: early engage, late enchanters
            K(Curve.Early, "hollis", "kettle", "cairn"); K(Curve.Late, "lumen", "posy", "bellamy");
            // the jungle is any class now: a hook support, an engage support, two mages and a marksman
            void J(params string[] ids) { foreach (var id in ids) { var c = All.Find(x => x.id == id); if (c != null) c.positions |= Pos.Jungle; } }
            J("hollis", "cairn", "hex", "umbra", "gale");
        }

        static Champions()
        {
            // ---- TANKS
            C("grumhold", "Grumhold", Role.Tank, 1750, 66, 55, 1.3f, 0.8f, 3.5f, Tag.Frontline | Tag.Engage | Tag.AoE | Tag.Control,
                new Color(0.55f, 0.5f, 0.42f), "Mountain-born wall. Pulls the fight onto himself.",
                new AbilityDef { name = "Stone Bellow", kind = AbKind.Nova, cd = 9, radius = 2.4f, power = 1.4f, stun = 1.4f, taunt = true, selfDR = 0.3f, duration = 2f, desc = "Taunts everyone nearby and hardens his skin." },
                new AbilityDef { name = "Earthbreaker", kind = AbKind.Leap, cd = 26, range = 6.5f, radius = 2.8f, power = 1.6f, stun = 1.3f, desc = "Leaps into the biggest crowd and stuns all of it." });
            C("maribel", "Maribel", Role.Tank, 1650, 65, 50, 1.3f, 0.85f, 3.55f, Tag.Frontline | Tag.Peel | Tag.Sustain,
                new Color(0.75f, 0.75f, 0.82f), "Shield knight. Nobody touches her carry.",
                new AbilityDef { name = "Aegis Toss", kind = AbKind.Shield, cd = 8, range = 6f, power = 3.2f, duration = 3f, desc = "Throws a shield onto the ally taking the most damage." },
                new AbilityDef { name = "Bastion Call", kind = AbKind.Shield, cd = 24, range = 0f, radius = 5f, power = 3.0f, duration = 4f, desc = "Shields every ally round her." });
            C("thane", "Thane", Role.Tank, 1700, 67, 45, 1.3f, 0.8f, 3.65f, Tag.Frontline | Tag.Engage | Tag.Dive,
                new Color(0.62f, 0.32f, 0.3f), "Charges first, asks never.",
                new AbilityDef { name = "Shoulder Charge", kind = AbKind.Dash, cd = 10, range = 5f, power = 1.6f, stun = 0.9f, desc = "Charges a target and stuns it." },
                new AbilityDef { name = "Hold the Line", kind = AbKind.Nova, cd = 25, radius = 3f, power = 0.6f, stun = 1.2f, taunt = true, selfDR = 0.5f, duration = 5f, desc = "Taunts all round him and halves damage taken for 5 s." });

            // ---- FIGHTERS
            C("kord", "Kord", Role.Fighter, 1300, 84, 38, 1.4f, 0.95f, 3.7f, Tag.Frontline | Tag.Dive | Tag.Sustain,
                new Color(0.8f, 0.45f, 0.25f), "Hammer brawler who heals by hitting things.",
                new AbilityDef { name = "Gap Hammer", kind = AbKind.Dash, cd = 8, range = 4.5f, power = 1.4f, stun = 0.5f, desc = "Closes the gap with a hammer blow." },
                new AbilityDef { name = "Rampage", kind = AbKind.Buff, cd = 24, value = 0.6f, selfHeal = 0.35f, duration = 6f, desc = "+60% attack speed and 35% lifesteal for 6 s." });
            C("sable", "Sable", Role.Fighter, 1300, 80, 36, 1.4f, 0.95f, 3.65f, Tag.Frontline | Tag.AoE | Tag.Sustain,
                new Color(0.35f, 0.35f, 0.42f), "Greatsword duelist. Spins through crowds.",
                new AbilityDef { name = "Cleave", kind = AbKind.Nova, cd = 6, radius = 2.0f, power = 1.5f, slow = 0.3f, desc = "Cleaves everything round her and slows it." },
                new AbilityDef { name = "Whirlwind", kind = AbKind.Nova, cd = 22, radius = 3f, power = 3.2f, selfHeal = 0.3f, desc = "Huge spin; heals for 30% of the damage." });
            C("brakka", "Brakka", Role.Fighter, 1350, 80, 40, 1.4f, 0.9f, 3.65f, Tag.Frontline | Tag.Engage | Tag.Control,
                new Color(0.55f, 0.65f, 0.3f), "Horned bruiser. Lands on heads.",
                new AbilityDef { name = "Skull Rush", kind = AbKind.Dash, cd = 11, range = 5f, power = 1.1f, stun = 1.0f, desc = "Headbutt that stuns for 1 s." },
                new AbilityDef { name = "Meteor Leap", kind = AbKind.Leap, cd = 24, range = 7f, radius = 2.5f, power = 2.4f, stun = 0.8f, desc = "Leaps into a group and slams down." });

            // ---- ASSASSINS
            C("nyx", "Nyx", Role.Assassin, 920, 78, 22, 1.3f, 1.0f, 3.9f, Tag.Dive | Tag.Burst | Tag.Mobile,
                new Color(0.3f, 0.22f, 0.45f), "Steps out of shadows behind the weakest link.",
                new AbilityDef { name = "Shadowstep", kind = AbKind.Blink, cd = 9, range = 6f, power = 1.8f, stealth = 1f, desc = "Blinks behind a target, strikes, vanishes for 1 s." },
                new AbilityDef { name = "Death Mark", kind = AbKind.Execute, cd = 20, range = 2.5f, power = 3.0f, desc = "Huge hit; up to 2.5x on a wounded target." });
            C("kestrel", "Kestrel", Role.Assassin, 1080, 88, 28, 1.3f, 1.0f, 3.95f, Tag.Dive | Tag.Burst | Tag.Mobile,
                new Color(0.85f, 0.3f, 0.35f), "Raptor duelist. Dives and shreds.",
                new AbilityDef { name = "Talon Dive", kind = AbKind.Dash, cd = 6, range = 5.5f, power = 2.0f, desc = "Dives onto a target." },
                new AbilityDef { name = "Flurry", kind = AbKind.Buff, cd = 20, value = 1.2f, duration = 4f, desc = "+120% attack speed for 4 s." });
            C("shiv", "Shiv", Role.Assassin, 1030, 84, 26, 1.3f, 1.0f, 3.9f, Tag.Dive | Tag.Poke | Tag.Control,
                new Color(0.4f, 0.7f, 0.35f), "Poisoner. Slows you, then finishes you.",
                new AbilityDef { name = "Venom Fan", kind = AbKind.Shot, cd = 6, range = 5f, width = 0.6f, power = 1.4f, slow = 0.4f, pierce = true, speed = 14f, desc = "Piercing daggers that slow." },
                new AbilityDef { name = "Smoke Cloud", kind = AbKind.Nova, cd = 22, radius = 3f, power = 1.2f, slow = 0.5f, slowDur = 3f, stealth = 2f, desc = "Smoke that slows enemies; she vanishes for 2 s." });

            // ---- MARKSMEN
            C("orrin", "Orrin", Role.Marksman, 800, 68, 20, 5.3f, 0.9f, 3.3f, Tag.Backline | Tag.Poke | Tag.AoE,
                new Color(0.3f, 0.55f, 0.35f), "Longbow ranger. Lines up arrows through the pack.",
                new AbilityDef { name = "Piercing Arrow", kind = AbKind.Shot, cd = 7, range = 9f, width = 0.45f, power = 1.6f, pierce = true, speed = 17f, desc = "Arrow that passes through everyone in a line." },
                new AbilityDef { name = "Arrow Rain", kind = AbKind.Zone, cd = 22, range = 9f, radius = 3f, delay = 0.8f, power = 3.0f, slow = 0.4f, desc = "Volley on an area after 0.8 s." });
            C("pip", "Pip", Role.Marksman, 790, 56, 20, 4.6f, 1.35f, 3.35f, Tag.Backline | Tag.Hypercarry,
                new Color(0.95f, 0.65f, 0.2f), "Twin-crossbow gremlin. Needs protecting, then melts everything.",
                new AbilityDef { name = "Overclock", kind = AbKind.Buff, cd = 10, value = 0.7f, duration = 4f, desc = "+70% attack speed for 4 s." },
                new AbilityDef { name = "Gatling", kind = AbKind.Buff, cd = 24, value = 1.6f, duration = 5f, desc = "+160% attack speed for 5 s." });
            C("silas", "Silas", Role.Marksman, 780, 64, 20, 5.6f, 0.75f, 3.3f, Tag.Backline | Tag.Hypercarry | Tag.Mobile,
                new Color(0.5f, 0.45f, 0.35f), "Sniper. Tumbles out of reach, picks you off.",
                new AbilityDef { name = "Tumble", kind = AbKind.Tumble, cd = 7, range = 3f, value = 0.6f, desc = "Rolls away from danger; next shot +60%." },
                new AbilityDef { name = "Longshot", kind = AbKind.Execute, cd = 24, range = 12f, power = 2.5f, desc = "Cross-map shot; up to 2.5x on a wounded target." });

            // ---- MAGES
            C("isolde", "Isolde", Role.Mage, 780, 66, 18, 5f, 0.75f, 3.3f, Tag.Backline | Tag.Burst | Tag.AoE,
                new Color(0.9f, 0.35f, 0.2f), "Pyromancer. Wants you standing together.",
                new AbilityDef { name = "Fireball", kind = AbKind.Zone, cd = 6, range = 7f, radius = 1.6f, delay = 0.5f, power = 2.2f, desc = "Fireball bursts on an area." },
                new AbilityDef { name = "Meteor", kind = AbKind.Zone, cd = 26, range = 8f, radius = 3.2f, delay = 1.2f, power = 4.5f, stun = 1.0f, desc = "Huge meteor after 1.2 s; stuns." });
            C("corvin", "Corvin", Role.Mage, 790, 60, 18, 5f, 0.75f, 3.3f, Tag.Backline | Tag.Poke | Tag.Control,
                new Color(0.35f, 0.5f, 0.95f), "Storm caller. Long-range bolts.",
                new AbilityDef { name = "Storm Bolt", kind = AbKind.Shot, cd = 8, range = 8f, width = 0.5f, power = 2.4f, stun = 0.8f, speed = 16f, desc = "Bolt that stuns the first enemy hit." },
                new AbilityDef { name = "Thunderhead", kind = AbKind.Zone, cd = 24, range = 8f, radius = 3.5f, delay = 0.6f, power = 3.5f, slow = 0.5f, desc = "Lightning storm over an area." });
            C("mire", "Mire", Role.Mage, 800, 55, 20, 5f, 0.75f, 3.3f, Tag.Backline | Tag.Control | Tag.Peel,
                new Color(0.4f, 0.55f, 0.4f), "Swamp witch. Roots divers in place.",
                new AbilityDef { name = "Bog Snare", kind = AbKind.Shot, cd = 9, range = 7f, width = 0.6f, power = 1.2f, stun = 1.4f, speed = 13f, desc = "Snare that holds the first enemy hit." },
                new AbilityDef { name = "Sinkhole", kind = AbKind.Zone, cd = 24, range = 7f, radius = 3f, delay = 0.9f, power = 2.0f, stun = 2.0f, desc = "Swallows an area; 2 s stun." });

            // ---- SUPPORTS
            C("lumen", "Lumen", Role.Support, 900, 45, 25, 4.5f, 0.8f, 3.35f, Tag.Sustain | Tag.Peel | Tag.Backline,
                new Color(0.98f, 0.92f, 0.6f), "Lantern priest. Keeps everyone standing.",
                new AbilityDef { name = "Mend", kind = AbKind.Heal, cd = 6, range = 6f, power = 3.4f, desc = "Heals the ally who needs it most." },
                new AbilityDef { name = "Radiance", kind = AbKind.Heal, cd = 24, range = 6f, radius = 6f, power = 5.0f, desc = "Heals every ally round the target." });
            C("hollis", "Hollis", Role.Support, 1250, 64, 42, 1.5f, 0.85f, 3.6f, Tag.Engage | Tag.Control | Tag.Frontline,
                new Color(0.3f, 0.55f, 0.6f), "Harbor brute with an anchor on a chain.",
                new AbilityDef { name = "Chain Hook", kind = AbKind.Hook, cd = 10, range = 7f, width = 0.5f, power = 1.6f, stun = 0.6f, speed = 15f, desc = "Hooks the first enemy hit and drags it in." },
                new AbilityDef { name = "Undertow", kind = AbKind.Nova, cd = 22, radius = 3.2f, power = 2.0f, stun = 1.4f, desc = "Knocks everyone round him off their feet." });
            C("wren", "Wren", Role.Support, 880, 48, 22, 4.5f, 0.85f, 3.45f, Tag.Peel | Tag.Sustain | Tag.Backline,
                new Color(0.55f, 0.85f, 0.85f), "Wind dancer. Speeds the team in and out.",
                new AbilityDef { name = "Tailwind", kind = AbKind.Haste, cd = 10, radius = 5f, value = 0.4f, power = 0.3f, duration = 3f, desc = "Allies nearby +40% speed, +30% attack speed." },
                new AbilityDef { name = "Windwall", kind = AbKind.Shield, cd = 24, radius = 5f, power = 2.5f, duration = 4f, desc = "Shields every ally round her." });

            // ---- WAVE 2 (5v5 roster)
            C("ironjaw", "Ironjaw", Role.Tank, 1700, 64, 50, 1.3f, 0.8f, 3.6f, Tag.Frontline | Tag.Engage | Tag.Dive,
                new Color(0.45f, 0.45f, 0.5f), "Armoured croc. Lunges out of the jungle and holds you down.",
                new AbilityDef { name = "Iron Lunge", kind = AbKind.Dash, cd = 10, range = 6f, power = 1.3f, stun = 1.1f, desc = "Lunges onto a target and pins it." },
                new AbilityDef { name = "Death Roll", kind = AbKind.Nova, cd = 24, radius = 2.6f, power = 2.2f, stun = 1.4f, selfDR = 0.35f, duration = 3f, desc = "Rolls in place: stuns all around and toughens up." });
            C("basalt", "Basalt", Role.Tank, 1650, 58, 55, 1.3f, 0.8f, 3.5f, Tag.Frontline | Tag.Peel | Tag.Control,
                new Color(0.32f, 0.3f, 0.32f), "Living rock. Stands between you and your carry.",
                new AbilityDef { name = "Rampart", kind = AbKind.Shield, cd = 9, range = 6f, power = 3.0f, duration = 3f, desc = "Stone shield on the ally under fire." },
                new AbilityDef { name = "Tectonic Slam", kind = AbKind.Nova, cd = 24, radius = 3.2f, power = 1.6f, stun = 1.5f, desc = "Slams the ground: everyone round him is stunned." });
            C("varga", "Varga", Role.Fighter, 1320, 82, 36, 1.4f, 0.95f, 3.7f, Tag.Frontline | Tag.Sustain | Tag.AoE,
                new Color(0.7f, 0.25f, 0.25f), "Axe raider. The longer the fight, the stronger she gets.",
                new AbilityDef { name = "Bloodspin", kind = AbKind.Nova, cd = 7, radius = 2.2f, power = 1.4f, selfHeal = 0.5f, desc = "Spins her axes; heals for half the damage." },
                new AbilityDef { name = "Berserk", kind = AbKind.Buff, cd = 24, value = 0.8f, selfHeal = 0.25f, selfDR = 0.2f, duration = 6f, desc = "+80% attack speed, lifesteal, toughness for 6 s." });
            C("rook", "Rook", Role.Fighter, 1250, 86, 34, 1.4f, 0.95f, 3.75f, Tag.Dive | Tag.Burst | Tag.Frontline,
                new Color(0.55f, 0.4f, 0.25f), "Spear hunter. Finishes what others start.",
                new AbilityDef { name = "Spear Rush", kind = AbKind.Dash, cd = 8, range = 5.5f, power = 1.5f, slow = 0.4f, desc = "Charges with his spear; slows." },
                new AbilityDef { name = "Final Thrust", kind = AbKind.Execute, cd = 22, range = 3f, power = 2.8f, desc = "Huge thrust; up to 2.5x on a wounded target." });
            C("vesper", "Vesper", Role.Assassin, 900, 82, 22, 1.3f, 1.0f, 3.9f, Tag.Dive | Tag.Burst | Tag.AoE,
                new Color(0.5f, 0.2f, 0.35f), "Dusk dancer. Blinks in and detonates the backline.",
                new AbilityDef { name = "Dusk Step", kind = AbKind.Blink, cd = 10, range = 6.5f, power = 1.6f, stealth = 0.6f, desc = "Blinks behind a target and strikes." },
                new AbilityDef { name = "Nightfall", kind = AbKind.Nova, cd = 22, radius = 3f, power = 3.0f, slow = 0.4f, desc = "Bursts shadow round her." });
            C("quill", "Quill", Role.Assassin, 980, 84, 26, 1.3f, 1.0f, 4.0f, Tag.Dive | Tag.Mobile | Tag.Burst,
                new Color(0.25f, 0.45f, 0.45f), "Porcupine skirmisher. Shows up where you aren't looking.",
                new AbilityDef { name = "Quill Dash", kind = AbKind.Dash, cd = 7, range = 6f, power = 1.7f, desc = "Rolls into a target." },
                new AbilityDef { name = "Needle Storm", kind = AbKind.Nova, cd = 20, radius = 2.8f, power = 2.6f, stealth = 1.5f, desc = "Fires quills everywhere, then vanishes." });
            C("cinder", "Cinder", Role.Marksman, 800, 70, 20, 5.0f, 0.9f, 3.3f, Tag.Backline | Tag.AoE | Tag.Poke,
                new Color(0.95f, 0.45f, 0.15f), "Flare-gun ranger. Sets the ground on fire.",
                new AbilityDef { name = "Flare", kind = AbKind.Zone, cd = 7, range = 8f, radius = 1.8f, delay = 0.6f, power = 1.8f, slow = 0.3f, desc = "Flare lands and burns an area." },
                new AbilityDef { name = "Firestorm", kind = AbKind.Zone, cd = 22, range = 9f, radius = 3.4f, delay = 0.9f, power = 3.2f, desc = "Rains fire over a wide area." });
            C("lark", "Lark", Role.Marksman, 780, 70, 18, 6.0f, 0.75f, 3.3f, Tag.Backline | Tag.Poke | Tag.Hypercarry,
                new Color(0.75f, 0.8f, 0.45f), "Songbird sharpshooter. Outranges everyone.",
                new AbilityDef { name = "Long Note", kind = AbKind.Shot, cd = 8, range = 11f, width = 0.4f, power = 1.9f, speed = 20f, desc = "Very long range shot." },
                new AbilityDef { name = "Crescendo", kind = AbKind.Buff, cd = 22, value = 1.0f, duration = 5f, desc = "+100% attack speed for 5 s." });
            C("solenne", "Solenne", Role.Mage, 800, 62, 18, 5f, 0.75f, 3.3f, Tag.Backline | Tag.Burst | Tag.Sustain,
                new Color(1f, 0.85f, 0.45f), "Sun mage. Burns enemies, warms allies.",
                new AbilityDef { name = "Sunlance", kind = AbKind.Shot, cd = 7, range = 8f, width = 0.5f, power = 2.2f, pierce = true, speed = 18f, desc = "Piercing beam of light." },
                new AbilityDef { name = "Solar Bloom", kind = AbKind.Heal, cd = 24, range = 6f, radius = 5f, power = 4.0f, desc = "Heals every ally round the target." });
            C("hex", "Hex", Role.Mage, 820, 58, 20, 5f, 0.75f, 3.3f, Tag.Backline | Tag.Control | Tag.AoE,
                new Color(0.55f, 0.3f, 0.7f), "Curse weaver. Slows the whole fight down.",
                new AbilityDef { name = "Curse Pool", kind = AbKind.Zone, cd = 8, range = 7f, radius = 2.2f, delay = 0.4f, power = 1.6f, slow = 0.5f, slowDur = 2.5f, desc = "Cursed pool that slows hard." },
                new AbilityDef { name = "Petrify", kind = AbKind.Zone, cd = 24, range = 7f, radius = 2.8f, delay = 0.8f, power = 2.2f, stun = 1.6f, desc = "Turns an area to stone." });
            C("cairn", "Cairn", Role.Support, 1250, 56, 45, 1.5f, 0.85f, 3.55f, Tag.Engage | Tag.Frontline | Tag.Control,
                new Color(0.55f, 0.55f, 0.45f), "Stone shepherd. Starts fights for his carry.",
                new AbilityDef { name = "Shepherd Leap", kind = AbKind.Leap, cd = 11, range = 6f, radius = 2.2f, power = 1.0f, stun = 0.9f, desc = "Leaps into a group and stuns it." },
                new AbilityDef { name = "Standing Stones", kind = AbKind.Shield, cd = 24, radius = 5f, power = 2.8f, duration = 4f, desc = "Shields every ally round him." });
            C("fen", "Fen", Role.Support, 860, 46, 22, 4.5f, 0.85f, 3.45f, Tag.Sustain | Tag.Peel | Tag.Backline,
                new Color(0.4f, 0.75f, 0.6f), "Marsh healer. Speeds allies home or into the fight.",
                new AbilityDef { name = "Marsh Mend", kind = AbKind.Heal, cd = 7, range = 6f, power = 3.2f, desc = "Heals the ally who needs it most." },
                new AbilityDef { name = "Rushing Tide", kind = AbKind.Haste, cd = 22, radius = 6f, value = 0.5f, power = 0.4f, duration = 4f, desc = "Allies nearby +50% speed and +40% attack speed." });

            Wave3();

            // ---- lane positions each champion can play
            P("grumhold", Pos.Top | Pos.Support); P("maribel", Pos.Support | Pos.Top); P("thane", Pos.Top | Pos.Jungle);
            P("ironjaw", Pos.Jungle | Pos.Top); P("basalt", Pos.Support | Pos.Top);
            P("kord", Pos.Top | Pos.Jungle); P("sable", Pos.Top); P("brakka", Pos.Jungle | Pos.Top); P("varga", Pos.Top); P("rook", Pos.Jungle | Pos.Top);
            P("nyx", Pos.Jungle | Pos.Mid); P("kestrel", Pos.Jungle); P("shiv", Pos.Mid | Pos.Jungle); P("vesper", Pos.Mid); P("quill", Pos.Jungle);
            P("orrin", Pos.Bot); P("pip", Pos.Bot); P("silas", Pos.Bot); P("cinder", Pos.Bot); P("lark", Pos.Bot | Pos.Mid);
            P("isolde", Pos.Mid); P("corvin", Pos.Mid); P("mire", Pos.Mid | Pos.Support); P("solenne", Pos.Mid | Pos.Support); P("hex", Pos.Mid | Pos.Support);
            P("lumen", Pos.Support); P("hollis", Pos.Support); P("wren", Pos.Support); P("cairn", Pos.Support); P("fen", Pos.Support);
            Seconds();
            Kits();
            Mechanics();   // look-alike abilities get their own twist (KitsMechanics.cs)
            Curves();
            MageSpells();
            Tune();
            foreach (var c in All) c.hp -= HpCut;   // 2026-11-24 (user): every champion less base health (300, then 200), nothing else
            foreach (var c in All) SetDamageType(c);
            BaseCount = All.Count;
        }

        public static readonly string[] SlotName = { "TOP", "JUNGLE", "MID", "BOT", "SUPPORT" };

        static void P(string id, Pos p) => All.Find(c => c.id == id).positions = p;

        /// <summary>Every champion's second skill (Q = skill, W = skill2, R = ult).</summary>
        static void Seconds()
        {
            S2("grumhold", new AbilityDef { name = "Rockslide", kind = AbKind.Zone, cd = 11, range = 6f, radius = 2f, delay = 0.6f, power = 1.6f, slow = 0.5f, desc = "Brings down rocks on an area; slows." });
            S2("maribel", new AbilityDef { name = "Shield Bash", kind = AbKind.Dash, cd = 10, range = 3.5f, power = 1.2f, stun = 0.7f, desc = "Bashes a target with her shield; short stun." });
            S2("thane", new AbilityDef { name = "War Cry", kind = AbKind.Haste, cd = 14, radius = 5f, value = 0.3f, power = 0.25f, duration = 3f, desc = "Allies nearby +30% speed, +25% attack speed." });
            S2("kord", new AbilityDef { name = "Quake Stomp", kind = AbKind.Nova, cd = 9, radius = 2.2f, power = 1.3f, slow = 0.4f, desc = "Stomps the ground round him; slows." });
            S2("sable", new AbilityDef { name = "Lunging Cut", kind = AbKind.Dash, cd = 9, range = 4f, power = 1.3f, slow = 0.3f, desc = "Lunges onto a target; slows." });
            S2("brakka", new AbilityDef { name = "Ground Pound", kind = AbKind.Nova, cd = 10, radius = 2.4f, power = 1.2f, stun = 0.6f, desc = "Pounds the ground; stuns everyone close." });
            S2("nyx", new AbilityDef { name = "Shadow Dagger", kind = AbKind.Shot, cd = 7, range = 6f, width = 0.4f, power = 1.5f, slow = 0.3f, speed = 18f, desc = "Throws a shadow blade; slows." });
            S2("kestrel", new AbilityDef { name = "Rending Claws", kind = AbKind.Buff, cd = 12, value = 0.5f, selfHeal = 0.15f, duration = 4f, desc = "+50% attack speed and 15% lifesteal for 4 s." });
            S2("shiv", new AbilityDef { name = "Toxic Lunge", kind = AbKind.Dash, cd = 9, range = 4.5f, power = 1.5f, slow = 0.4f, desc = "Lunges with poisoned blades; slows." });
            S2("orrin", new AbilityDef { name = "Pinning Shot", kind = AbKind.Shot, cd = 10, range = 8f, width = 0.45f, power = 1.2f, stun = 0.7f, speed = 18f, desc = "Arrow that pins the first enemy hit." });
            S2("pip", new AbilityDef { name = "Shock Mine", kind = AbKind.Zone, cd = 11, range = 6f, radius = 1.6f, delay = 0.7f, power = 1.6f, stun = 0.6f, desc = "Mine that shocks and stuns an area." });
            S2("silas", new AbilityDef { name = "Flash Bang", kind = AbKind.Zone, cd = 10, range = 7f, radius = 1.8f, delay = 0.5f, power = 1.2f, slow = 0.5f, desc = "Grenade that bursts and slows." });
            S2("isolde", new AbilityDef { name = "Flame Wave", kind = AbKind.Shot, cd = 9, range = 6f, width = 0.9f, power = 1.6f, pierce = true, speed = 13f, desc = "Wide wave of fire through a line." });
            S2("corvin", new AbilityDef { name = "Static Field", kind = AbKind.Nova, cd = 10, radius = 2.4f, power = 1.3f, slow = 0.4f, desc = "Shocks everyone round him; slows." });
            S2("mire", new AbilityDef { name = "Toxic Spit", kind = AbKind.Shot, cd = 7, range = 7f, width = 0.5f, power = 1.8f, slow = 0.3f, speed = 15f, desc = "Acid glob; slows." });
            S2("lumen", new AbilityDef { name = "Holy Ward", kind = AbKind.Shield, cd = 10, range = 6f, power = 2.4f, duration = 3f, desc = "Shields the ally under fire." });
            S2("hollis", new AbilityDef { name = "Tidal Surge", kind = AbKind.Nova, cd = 10, radius = 2.5f, power = 1.0f, slow = 0.5f, desc = "A surge of water round him; slows hard." });
            S2("wren", new AbilityDef { name = "Gust", kind = AbKind.Shot, cd = 9, range = 6f, width = 0.8f, power = 1.0f, slow = 0.5f, pierce = true, speed = 16f, desc = "A gust through a line; slows." });
            S2("ironjaw", new AbilityDef { name = "Jaw Snap", kind = AbKind.Nova, cd = 9, radius = 1.8f, power = 1.5f, stun = 0.5f, desc = "Snaps at everything close; brief stun." });
            S2("basalt", new AbilityDef { name = "Boulder Hurl", kind = AbKind.Shot, cd = 10, range = 7f, width = 0.7f, power = 1.4f, stun = 0.8f, speed = 12f, desc = "Hurls a boulder; stuns the first enemy hit." });
            S2("varga", new AbilityDef { name = "Axe Throw", kind = AbKind.Shot, cd = 8, range = 6f, width = 0.5f, power = 1.5f, slow = 0.3f, speed = 15f, desc = "Throws an axe; slows." });
            S2("rook", new AbilityDef { name = "Spear Sweep", kind = AbKind.Nova, cd = 8, radius = 2.3f, power = 1.3f, slow = 0.35f, desc = "Sweeps his spear round him; slows." });
            S2("vesper", new AbilityDef { name = "Umbral Knife", kind = AbKind.Shot, cd = 8, range = 7f, width = 0.45f, power = 1.4f, slow = 0.3f, speed = 17f, desc = "Throws a dusk knife; slows." });
            S2("quill", new AbilityDef { name = "Spine Burst", kind = AbKind.Nova, cd = 9, radius = 2.2f, power = 1.4f, slow = 0.4f, desc = "Bursts spines all round; slows." });
            S2("cinder", new AbilityDef { name = "Fire Arrow", kind = AbKind.Shot, cd = 8, range = 9f, width = 0.45f, power = 1.7f, speed = 18f, desc = "Long-range burning arrow." });
            S2("lark", new AbilityDef { name = "Lullaby", kind = AbKind.Zone, cd = 12, range = 7f, radius = 2f, delay = 0.6f, power = 0.9f, stun = 1.0f, desc = "A song that puts an area to sleep for 1 s." });
            S2("solenne", new AbilityDef { name = "Dawn Shield", kind = AbKind.Shield, cd = 11, range = 6f, power = 2.6f, duration = 3f, desc = "Shields the ally under fire." });
            S2("hex", new AbilityDef { name = "Hex Bolt", kind = AbKind.Shot, cd = 7, range = 7f, width = 0.5f, power = 2.0f, slow = 0.3f, speed = 16f, desc = "Cursed bolt; slows." });
            S2("cairn", new AbilityDef { name = "Stonehide", kind = AbKind.Shield, cd = 11, range = 6f, power = 2.5f, duration = 3f, desc = "Stone skin on the ally under fire." });
            S2("fen", new AbilityDef { name = "Bog Bind", kind = AbKind.Shot, cd = 10, range = 7f, width = 0.55f, power = 1.0f, stun = 1.0f, speed = 13f, desc = "Mud that holds the first enemy hit." });
            foreach (var c in All) if (c.skill2 == null) Debug.LogError("No second skill: " + c.id);
        }

        /// <summary>Mages, enchanter supports and the shadow assassins hit with magic; everyone else is physical.</summary>
        public static void SetDamageType(ChampDef c)
        {
            c.magic = c.role == Role.Mage || (c.role == Role.Support && !c.Has(Tag.Frontline)) || MagicAssassins.Contains(c.id);
            foreach (var ab in new[] { c.skill, c.skill2, c.ult }) if (ab != null) ab.magic = c.magic;
        }

        static readonly HashSet<string> MagicAssassins = new HashSet<string> { "nyx", "vesper", "wisp", "moth" };

        static void S2(string id, AbilityDef ab) { foreach (var c in All) if (c.id == id) c.skill2 = ab; }

        static void C(string id, string name, Role role, float hp, float ad, float armor, float range, float aspd, float move, Tag tags,
            Color col, string blurb, AbilityDef skill, AbilityDef ult)
        {
            All.Add(new ChampDef
            {
                index = All.Count, id = id, name = name, role = role, hp = hp, ad = ad, armor = armor, range = range,
                atkSpeed = aspd, move = move, tags = tags, color = col, blurb = blurb, skill = skill, ult = ult,
            });
        }

        /// <summary>How much a team wants to kill this role first (carries before tanks).</summary>
        public static float Priority(Role r)
        {
            switch (r)
            {
                case Role.Marksman: return 1.35f;
                case Role.Mage: return 1.3f;
                case Role.Assassin: return 1.15f;
                case Role.Support: return 1.1f;
                case Role.Fighter: return 0.95f;
                default: return 0.6f;
            }
        }

        public static bool IsCarry(Role r) => r == Role.Marksman || r == Role.Mage;
    }
}
