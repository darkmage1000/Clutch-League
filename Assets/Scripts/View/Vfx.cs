using System.Collections.Generic;
using UnityEngine;

namespace ClutchLeague
{
    public enum Elem { Fire, Lightning, Nature, Poison, Shadow, Holy, Water, Wind, Earth, Steel, Blood, Arcane, Sound, Sun }

    /// <summary>The signature look of one ability.</summary>
    public enum Sig
    {
        None, Shout, Slam, Bubble, Dome, Charge, Rage, Whirl, Blink, Mark, Dive, Speed, Daggers, Smoke, Arrow, ArrowRain,
        Roll, Longshot, Fireball, Meteor, Bolt, Storm, Blob, Bog, Heal, Pillars, Hook, Wave, Wind, DeathRoll, Lunge,
        Nightfall, Quills, Flare, Firestorm, Note, Notes, Beam, Bloom, Curse, Petrify, Stones,
    }

    public enum Proj { Arrow, Bolt, Bullet, Fire, Spark, Blob, Light, Wind, Flare, Arcane, Water, Note }
    public enum Swing { Slash, BigSlash, Smash, Stab, Claw }

    public class AbFx { public Elem e; public Sig sig; public AbFx(Elem e, Sig s) { this.e = e; sig = s; } }
    public class BasicFx { public bool ranged; public Proj proj; public Swing swing; public Elem e; }

    /// <summary>
    /// Every attack, skill and ultimate gets its own look. Particles are pooled sprites (additive glow or normal),
    /// built from shapes painted at start-up. MatchView calls the On... methods from sim events.
    /// </summary>
    public partial class Vfx
    {
        // ================================================================ DESIGN TABLES
        static readonly Dictionary<string, AbFx> abilityFx = new Dictionary<string, AbFx>
        {
            ["Stone Bellow"] = new AbFx(Elem.Earth, Sig.Shout), ["Earthbreaker"] = new AbFx(Elem.Earth, Sig.Slam),
            ["Aegis Toss"] = new AbFx(Elem.Holy, Sig.Bubble), ["Bastion Call"] = new AbFx(Elem.Holy, Sig.Dome),
            ["Shoulder Charge"] = new AbFx(Elem.Steel, Sig.Charge), ["Hold the Line"] = new AbFx(Elem.Blood, Sig.Shout),
            ["Gap Hammer"] = new AbFx(Elem.Earth, Sig.Charge), ["Rampage"] = new AbFx(Elem.Blood, Sig.Rage),
            ["Cleave"] = new AbFx(Elem.Steel, Sig.Whirl), ["Whirlwind"] = new AbFx(Elem.Steel, Sig.Whirl),
            ["Skull Rush"] = new AbFx(Elem.Earth, Sig.Charge), ["Meteor Leap"] = new AbFx(Elem.Fire, Sig.Slam),
            ["Shadowstep"] = new AbFx(Elem.Shadow, Sig.Blink), ["Death Mark"] = new AbFx(Elem.Shadow, Sig.Mark),
            ["Talon Dive"] = new AbFx(Elem.Blood, Sig.Dive), ["Flurry"] = new AbFx(Elem.Wind, Sig.Speed),
            ["Venom Fan"] = new AbFx(Elem.Poison, Sig.Daggers), ["Smoke Cloud"] = new AbFx(Elem.Poison, Sig.Smoke),
            ["Piercing Arrow"] = new AbFx(Elem.Nature, Sig.Arrow), ["Arrow Rain"] = new AbFx(Elem.Nature, Sig.ArrowRain),
            ["Overclock"] = new AbFx(Elem.Lightning, Sig.Speed), ["Gatling"] = new AbFx(Elem.Lightning, Sig.Speed),
            ["Tumble"] = new AbFx(Elem.Earth, Sig.Roll), ["Longshot"] = new AbFx(Elem.Steel, Sig.Longshot),
            ["Fireball"] = new AbFx(Elem.Fire, Sig.Fireball), ["Meteor"] = new AbFx(Elem.Fire, Sig.Meteor),
            ["Storm Bolt"] = new AbFx(Elem.Lightning, Sig.Bolt), ["Thunderhead"] = new AbFx(Elem.Lightning, Sig.Storm),
            ["Bog Snare"] = new AbFx(Elem.Poison, Sig.Blob), ["Sinkhole"] = new AbFx(Elem.Poison, Sig.Bog),
            ["Mend"] = new AbFx(Elem.Holy, Sig.Heal), ["Radiance"] = new AbFx(Elem.Holy, Sig.Pillars),
            ["Chain Hook"] = new AbFx(Elem.Water, Sig.Hook), ["Undertow"] = new AbFx(Elem.Water, Sig.Wave),
            ["Tailwind"] = new AbFx(Elem.Wind, Sig.Wind), ["Windwall"] = new AbFx(Elem.Wind, Sig.Dome),
            ["Iron Lunge"] = new AbFx(Elem.Water, Sig.Charge), ["Death Roll"] = new AbFx(Elem.Water, Sig.DeathRoll),
            ["Rampart"] = new AbFx(Elem.Earth, Sig.Bubble), ["Tectonic Slam"] = new AbFx(Elem.Earth, Sig.Slam),
            ["Bloodspin"] = new AbFx(Elem.Blood, Sig.Whirl), ["Berserk"] = new AbFx(Elem.Blood, Sig.Rage),
            ["Spear Rush"] = new AbFx(Elem.Steel, Sig.Charge), ["Final Thrust"] = new AbFx(Elem.Steel, Sig.Lunge),
            ["Dusk Step"] = new AbFx(Elem.Shadow, Sig.Blink), ["Nightfall"] = new AbFx(Elem.Shadow, Sig.Nightfall),
            ["Quill Dash"] = new AbFx(Elem.Nature, Sig.Dive), ["Needle Storm"] = new AbFx(Elem.Nature, Sig.Quills),
            ["Flare"] = new AbFx(Elem.Fire, Sig.Flare), ["Firestorm"] = new AbFx(Elem.Fire, Sig.Firestorm),
            ["Long Note"] = new AbFx(Elem.Sound, Sig.Note), ["Crescendo"] = new AbFx(Elem.Sound, Sig.Notes),
            ["Sunlance"] = new AbFx(Elem.Sun, Sig.Beam), ["Solar Bloom"] = new AbFx(Elem.Sun, Sig.Bloom),
            ["Curse Pool"] = new AbFx(Elem.Arcane, Sig.Curse), ["Petrify"] = new AbFx(Elem.Arcane, Sig.Petrify),
            ["Shepherd Leap"] = new AbFx(Elem.Earth, Sig.Slam), ["Standing Stones"] = new AbFx(Elem.Earth, Sig.Stones),
            ["Marsh Mend"] = new AbFx(Elem.Water, Sig.Heal), ["Rushing Tide"] = new AbFx(Elem.Water, Sig.Wind),
            // second skills
            ["Rockslide"] = new AbFx(Elem.Earth, Sig.Meteor),
            ["Shield Bash"] = new AbFx(Elem.Holy, Sig.Charge),
            ["War Cry"] = new AbFx(Elem.Blood, Sig.Shout),
            ["Quake Stomp"] = new AbFx(Elem.Earth, Sig.Slam),
            ["Lunging Cut"] = new AbFx(Elem.Steel, Sig.Lunge),
            ["Ground Pound"] = new AbFx(Elem.Earth, Sig.Slam),
            ["Shadow Dagger"] = new AbFx(Elem.Shadow, Sig.Daggers),
            ["Rending Claws"] = new AbFx(Elem.Blood, Sig.Rage),
            ["Toxic Lunge"] = new AbFx(Elem.Poison, Sig.Dive),
            ["Pinning Shot"] = new AbFx(Elem.Nature, Sig.Arrow),
            ["Shock Mine"] = new AbFx(Elem.Lightning, Sig.Storm),
            ["Flash Bang"] = new AbFx(Elem.Steel, Sig.Flare),
            ["Flame Wave"] = new AbFx(Elem.Fire, Sig.Wave),
            ["Static Field"] = new AbFx(Elem.Lightning, Sig.Storm),
            ["Toxic Spit"] = new AbFx(Elem.Poison, Sig.Blob),
            ["Holy Ward"] = new AbFx(Elem.Holy, Sig.Bubble),
            ["Tidal Surge"] = new AbFx(Elem.Water, Sig.Wave),
            ["Gust"] = new AbFx(Elem.Wind, Sig.Wind),
            ["Jaw Snap"] = new AbFx(Elem.Water, Sig.DeathRoll),
            ["Boulder Hurl"] = new AbFx(Elem.Earth, Sig.Stones),
            ["Axe Throw"] = new AbFx(Elem.Blood, Sig.Daggers),
            ["Spear Sweep"] = new AbFx(Elem.Steel, Sig.Whirl),
            ["Umbral Knife"] = new AbFx(Elem.Shadow, Sig.Daggers),
            ["Spine Burst"] = new AbFx(Elem.Nature, Sig.Quills),
            ["Fire Arrow"] = new AbFx(Elem.Fire, Sig.Arrow),
            ["Lullaby"] = new AbFx(Elem.Sound, Sig.Notes),
            ["Dawn Shield"] = new AbFx(Elem.Sun, Sig.Bubble),
            ["Hex Bolt"] = new AbFx(Elem.Arcane, Sig.Bolt),
            ["Stonehide"] = new AbFx(Elem.Earth, Sig.Bubble),
            ["Bog Bind"] = new AbFx(Elem.Water, Sig.Blob),
        };

        static BasicFx M(Swing s, Elem e) => new BasicFx { ranged = false, swing = s, e = e };
        static BasicFx R(Proj p, Elem e) => new BasicFx { ranged = true, proj = p, e = e };

        static readonly Dictionary<string, BasicFx> basicFx = new Dictionary<string, BasicFx>
        {
            ["grumhold"] = M(Swing.Smash, Elem.Earth), ["maribel"] = M(Swing.Slash, Elem.Holy), ["thane"] = M(Swing.Smash, Elem.Steel),
            ["kord"] = M(Swing.Smash, Elem.Earth), ["sable"] = M(Swing.BigSlash, Elem.Steel), ["brakka"] = M(Swing.Smash, Elem.Earth),
            ["nyx"] = M(Swing.Stab, Elem.Shadow), ["kestrel"] = M(Swing.Claw, Elem.Blood), ["shiv"] = M(Swing.Stab, Elem.Poison),
            ["orrin"] = R(Proj.Arrow, Elem.Nature), ["pip"] = R(Proj.Bolt, Elem.Lightning), ["silas"] = R(Proj.Bullet, Elem.Steel),
            ["isolde"] = R(Proj.Fire, Elem.Fire), ["corvin"] = R(Proj.Spark, Elem.Lightning), ["mire"] = R(Proj.Blob, Elem.Poison),
            ["lumen"] = R(Proj.Light, Elem.Holy), ["hollis"] = M(Swing.Smash, Elem.Water), ["wren"] = R(Proj.Wind, Elem.Wind),
            ["ironjaw"] = M(Swing.Claw, Elem.Water), ["basalt"] = M(Swing.Smash, Elem.Earth), ["varga"] = M(Swing.Slash, Elem.Blood),
            ["rook"] = M(Swing.Stab, Elem.Steel), ["vesper"] = M(Swing.Slash, Elem.Shadow), ["quill"] = M(Swing.Claw, Elem.Nature),
            ["cinder"] = R(Proj.Flare, Elem.Fire), ["lark"] = R(Proj.Arrow, Elem.Sound), ["solenne"] = R(Proj.Light, Elem.Sun),
            ["hex"] = R(Proj.Arcane, Elem.Arcane), ["cairn"] = M(Swing.Smash, Elem.Earth), ["fen"] = R(Proj.Water, Elem.Water),
        };

        public static AbFx Of(AbilityDef ab) => ab != null && abilityFx.TryGetValue(ab.name, out var f) ? f : new AbFx(Elem.Arcane, Sig.None);
        public static void Register(string ability, Elem e, Sig s) => abilityFx[ability] = new AbFx(e, s);
        public static void RegisterBasic(string id, bool ranged, Proj p, Swing s, Elem e) => basicFx[id] = ranged ? R(p, e) : M(s, e);
        public static void CopyFx(string newName, string from) { if (abilityFx.TryGetValue(from, out var f)) abilityFx[newName] = f; }
        public static void CopyBasic(string newId, string fromId) { if (basicFx.TryGetValue(fromId, out var f)) basicFx[newId] = f; }

        public static BasicFx Basic(ChampDef c) => basicFx.TryGetValue(c.id, out var f) ? f : (c.Ranged ? R(Proj.Light, Elem.Arcane) : M(Swing.Slash, Elem.Steel));

        static Color Hc(string h) => ChampArt.C(h);

        public static Color Main(Elem e)
        {
            switch (e)
            {
                case Elem.Fire: return Hc("ff7a24");
                case Elem.Lightning: return Hc("7ad4ff");
                case Elem.Nature: return Hc("7ce05a");
                case Elem.Poison: return Hc("9be33a");
                case Elem.Shadow: return Hc("a050f0");
                case Elem.Holy: return Hc("ffe27a");
                case Elem.Water: return Hc("4ab0ff");
                case Elem.Wind: return Hc("c8fff8");
                case Elem.Earth: return Hc("c09a64");
                case Elem.Steel: return Hc("e6ecff");
                case Elem.Blood: return Hc("ff4050");
                case Elem.Arcane: return Hc("c070ff");
                case Elem.Sound: return Hc("ffe060");
                default: return Hc("fff0a0");   // Sun
            }
        }

        public static Color Light(Elem e) => Color.Lerp(Main(e), Color.white, 0.55f);

        // ================================================================ SPRITE LIBRARY
        public static Sprite Glow, Spark, SlashS, Claw, Stab, RingS, Disc, Bullet, FireS, Orb, Blob, Dagger, Quill, NoteS, Leaf,
            Feather, Hook, Rope, Rock, Smoke, Flame, Plus, XMark, Rune, Cloud, MeteorS, Beam, Drop, Star, Crack, Pillar, Spike, Stone, Crescent;
        static readonly Dictionary<string, Sprite> arrows = new Dictionary<string, Sprite>();
        static bool built;

        static Sprite Bake(System.Action<ChampArt.Part> draw, float outline = 0.03f)
        {
            var p = new ChampArt.Part();
            draw(p);
            return p.Bake(outline);
        }

        static void Build()
        {
            if (built) return;
            built = true;
            Color W = Color.white;
            Glow = U.Soft; RingS = U.Ring; Disc = U.Circle;
            Spark = Bake(p => { p.Tri(new Vector2(-0.05f, 0), new Vector2(0.05f, 0), new Vector2(0, 0.3f), W, 0, false); p.Tri(new Vector2(-0.05f, 0), new Vector2(0.05f, 0), new Vector2(0, -0.3f), W, 0, false); p.Tri(new Vector2(0, -0.05f), new Vector2(0, 0.05f), new Vector2(0.3f, 0), W, 0, false); p.Tri(new Vector2(0, -0.05f), new Vector2(0, 0.05f), new Vector2(-0.3f, 0), W, 0, false); p.Dot(Vector2.zero, 0.06f, W); });
            SlashS = Bake(p => { for (int i = 0; i < 14; i++) { float a0 = Mathf.Lerp(-75, 75, i / 14f) * Mathf.Deg2Rad, a1 = Mathf.Lerp(-75, 75, (i + 1) / 14f) * Mathf.Deg2Rad; float th = 0.012f + 0.06f * Mathf.Sin((i + 0.5f) / 14f * Mathf.PI); p.Capsule(new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * 0.6f, new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * 0.6f, th, W, 0, false); } });
            Crescent = Bake(p => { for (int i = 0; i < 10; i++) { float a0 = Mathf.Lerp(-60, 60, i / 10f) * Mathf.Deg2Rad, a1 = Mathf.Lerp(-60, 60, (i + 1) / 10f) * Mathf.Deg2Rad; float th = 0.01f + 0.035f * Mathf.Sin((i + 0.5f) / 10f * Mathf.PI); p.Capsule(new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * 0.3f, new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * 0.3f, th, W, 0, false); } });
            Claw = Bake(p => { for (int k = -1; k <= 1; k++) for (int i = 0; i < 6; i++) { float t0 = i / 6f, t1 = (i + 1) / 6f; float th = 0.008f + 0.025f * Mathf.Sin((i + 0.5f) / 6f * Mathf.PI); p.Capsule(new Vector2(-0.35f + t0 * 0.7f, k * 0.14f + Mathf.Sin(t0 * 3f) * 0.05f), new Vector2(-0.35f + t1 * 0.7f, k * 0.14f + Mathf.Sin(t1 * 3f) * 0.05f), th, W, 0, false); } });
            Stab = Bake(p => p.Quad(new Vector2(-0.5f, 0), new Vector2(0.1f, 0.06f), new Vector2(0.5f, 0), new Vector2(0.1f, -0.06f), W, 0, false));
            Bullet = Bake(p => p.Capsule(new Vector2(-0.4f, 0), new Vector2(0.15f, 0), 0.04f, W, 0, false));
            FireS = Bake(p => { p.Tri(new Vector2(0, 0.12f), new Vector2(0, -0.12f), new Vector2(-0.45f, 0), new Color(1, 1, 1, 0.6f), 0, false); p.Circle(new Vector2(0.02f, 0), 0.14f, W, 0, false); });
            Orb = Bake(p => { p.Circle(Vector2.zero, 0.14f, W, 0, false); });
            Blob = Bake(p => { p.Ellipse(Vector2.zero, new Vector2(0.18f, 0.15f), Hc("4a6a2a")); p.Circle(new Vector2(-0.14f, -0.06f), 0.07f, Hc("4a6a2a")); p.Dot(new Vector2(0.05f, 0.05f), 0.04f, Hc("b0e070")); });
            Dagger = Bake(p => { p.Box(new Vector2(-0.12f, 0), new Vector2(0.06f, 0.025f), 0.02f, Hc("3a2a20")); p.Box(new Vector2(-0.05f, 0), new Vector2(0.015f, 0.06f), 0.01f, Hc("c0a040")); p.Tri(new Vector2(-0.03f, 0.03f), new Vector2(-0.03f, -0.03f), new Vector2(0.22f, 0), Hc("d8e0e8")); });
            Quill = Bake(p => { p.Tri(new Vector2(-0.2f, 0.025f), new Vector2(-0.2f, -0.025f), new Vector2(0.2f, 0), Hc("e8dcc0")); p.Line(new Vector2(-0.2f, 0), new Vector2(-0.08f, 0), 0.02f, Hc("5a4a3a")); });
            NoteS = Bake(p => { p.Ellipse(new Vector2(0, 0), new Vector2(0.08f, 0.06f), Hc("ffe060")); p.Capsule(new Vector2(0.07f, 0), new Vector2(0.07f, 0.26f), 0.02f, Hc("ffe060")); p.Tri(new Vector2(0.07f, 0.26f), new Vector2(0.07f, 0.18f), new Vector2(0.18f, 0.16f), Hc("ffe060")); });
            Leaf = Bake(p => { p.Ellipse(Vector2.zero, new Vector2(0.14f, 0.06f), Hc("7ad050")); p.Line(new Vector2(-0.12f, 0), new Vector2(0.12f, 0), 0.008f, Hc("3a7a2a")); });
            Feather = Bake(p => { p.Ellipse(Vector2.zero, new Vector2(0.16f, 0.05f), W); p.Line(new Vector2(-0.18f, 0), new Vector2(0.14f, 0), 0.01f, Hc("c0c0c0")); });
            Hook = Bake(p => { p.Capsule(new Vector2(-0.15f, 0), new Vector2(0.1f, 0), 0.035f, Hc("4a4a52")); for (int i = 0; i < 5; i++) { float a0 = Mathf.Lerp(-100, 100, i / 5f) * Mathf.Deg2Rad, a1 = Mathf.Lerp(-100, 100, (i + 1) / 5f) * Mathf.Deg2Rad; p.Capsule(new Vector2(0.1f + Mathf.Cos(a0) * -0.0f + Mathf.Sin(a0) * 0.0f, 0) + new Vector2(Mathf.Cos(a0 + Mathf.PI) * -0.12f, Mathf.Sin(a0) * 0.16f), new Vector2(0.1f, 0) + new Vector2(Mathf.Cos(a1 + Mathf.PI) * -0.12f, Mathf.Sin(a1) * 0.16f), 0.03f, Hc("4a4a52")); } });
            Rope = Bake(p => p.Capsule(new Vector2(-0.5f, 0), new Vector2(0.5f, 0), 0.025f, Hc("5a5a62")), 0.015f);
            Rock = Bake(p => { p.Quad(new Vector2(-0.12f, -0.08f), new Vector2(0.1f, -0.1f), new Vector2(0.13f, 0.06f), new Vector2(-0.06f, 0.11f), Hc("8a7a64"), 0.4f); });
            Smoke = Bake(p => p.Circle(Vector2.zero, 0.3f, new Color(1, 1, 1, 0.9f), 0.3f, false));
            Flame = Bake(p => { p.Circle(new Vector2(0, -0.05f), 0.1f, W, 0, false); p.Tri(new Vector2(-0.1f, -0.03f), new Vector2(0.1f, -0.03f), new Vector2(0, 0.25f), W, 0, false); });
            Plus = Bake(p => { p.Box(Vector2.zero, new Vector2(0.11f, 0.035f), 0.02f, W, 0, 0, false); p.Box(Vector2.zero, new Vector2(0.035f, 0.11f), 0.02f, W, 0, 0, false); });
            XMark = Bake(p => { p.Capsule(new Vector2(-0.4f, -0.4f), new Vector2(0.4f, 0.4f), 0.07f, W, 0, false); p.Capsule(new Vector2(-0.4f, 0.4f), new Vector2(0.4f, -0.4f), 0.07f, W, 0, false); });
            Rune = Bake(p => { p.Ring(Vector2.zero, new Vector2(0.9f, 0.9f), 0.03f, W); p.Ring(Vector2.zero, new Vector2(0.72f, 0.72f), 0.02f, W); for (int i = 0; i < 6; i++) { float a = i * 60 * Mathf.Deg2Rad, b = (i * 60 + 120) * Mathf.Deg2Rad; p.Capsule(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.72f, new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * 0.72f, 0.018f, W, 0, false); p.Dot(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.81f, 0.05f, W); } });
            Cloud = Bake(p => { p.Circle(new Vector2(-0.3f, 0), 0.3f, Hc("4a4e5e"), 0.4f); p.Circle(new Vector2(0.05f, 0.12f), 0.38f, Hc("4a4e5e"), 0.4f); p.Circle(new Vector2(0.38f, 0), 0.28f, Hc("4a4e5e"), 0.4f); p.Box(new Vector2(0.04f, -0.12f), new Vector2(0.6f, 0.14f), 0.1f, Hc("3a3e4e"), 0, 0.2f); });
            MeteorS = Bake(p => { p.Circle(Vector2.zero, 0.35f, Hc("5a3a2a"), 0.4f); p.Line(new Vector2(-0.2f, 0.05f), new Vector2(0.1f, -0.1f), 0.03f, Hc("ff8020")); p.Line(new Vector2(0.0f, 0.2f), new Vector2(0.15f, 0.0f), 0.025f, Hc("ffa040")); p.Dot(new Vector2(-0.1f, -0.15f), 0.05f, Hc("ff6010")); });
            Beam = Bake(p => { p.Capsule(new Vector2(-0.5f, 0), new Vector2(0.5f, 0), 0.08f, new Color(1, 1, 1, 0.45f), 0, false); p.Capsule(new Vector2(-0.5f, 0), new Vector2(0.5f, 0), 0.035f, W, 0, false); }, 0f);
            Drop = Bake(p => { p.Circle(new Vector2(0, -0.04f), 0.07f, Hc("80c8ff")); p.Tri(new Vector2(-0.065f, -0.02f), new Vector2(0.065f, -0.02f), new Vector2(0, 0.14f), Hc("80c8ff")); });
            Star = Bake(p => { for (int i = 0; i < 5; i++) { float a = (90 + i * 72) * Mathf.Deg2Rad; p.Tri(new Vector2(Mathf.Cos(a + 1.25f), Mathf.Sin(a + 1.25f)) * 0.08f, new Vector2(Mathf.Cos(a - 1.25f), Mathf.Sin(a - 1.25f)) * 0.08f, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.24f, W, 0, false); } p.Circle(Vector2.zero, 0.1f, W, 0, false); });
            Crack = Bake(p => { var rng = new System.Random(3); for (int k = 0; k < 7; k++) { float a = k / 7f * Mathf.PI * 2 + (float)rng.NextDouble() * 0.5f; Vector2 cur = Vector2.zero; for (int s = 0; s < 4; s++) { var nxt = cur + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.22f + new Vector2((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f) * 0.12f; p.Capsule(cur, nxt, 0.035f - s * 0.007f, new Color(0.12f, 0.08f, 0.06f, 0.9f), 0, false); cur = nxt; } } });
            Pillar = Bake(p => { p.Box(new Vector2(0, 0.5f), new Vector2(0.18f, 0.5f), 0.08f, new Color(1, 1, 1, 0.55f), 0, 0, false); p.Box(new Vector2(0, 0.5f), new Vector2(0.07f, 0.5f), 0.04f, W, 0, 0, false); }, 0f);
            Spike = Bake(p => { p.Tri(new Vector2(-0.15f, 0), new Vector2(0.15f, 0), new Vector2(0.02f, 0.55f), Hc("8a8a94"), 0.4f); p.Tri(new Vector2(0.02f, 0), new Vector2(0.15f, 0), new Vector2(0.02f, 0.55f), Hc("6a6a74"), 0.1f, false); });
            Stone = Bake(p => { p.Box(new Vector2(0, 0.38f), new Vector2(0.17f, 0.38f), 0.08f, Hc("7a7a6a"), 0, 0.4f); p.Line(new Vector2(-0.06f, 0.5f), new Vector2(0.06f, 0.6f), 0.015f, Hc("e0d090")); p.Line(new Vector2(-0.06f, 0.3f), new Vector2(0.06f, 0.4f), 0.015f, Hc("e0d090")); });
        }

        static Sprite ArrowSprite(Color fletch)
        {
            string k = ColorUtility.ToHtmlStringRGB(fletch);
            if (arrows.TryGetValue(k, out var s)) return s;
            s = Bake(p =>
            {
                p.Capsule(new Vector2(-0.32f, 0), new Vector2(0.22f, 0), 0.018f, Hc("7a5230"));
                p.Tri(new Vector2(0.2f, 0.05f), new Vector2(0.2f, -0.05f), new Vector2(0.36f, 0), Hc("d8e0e8"));
                p.Tri(new Vector2(-0.32f, 0), new Vector2(-0.2f, 0), new Vector2(-0.36f, 0.07f), fletch);
                p.Tri(new Vector2(-0.32f, 0), new Vector2(-0.2f, 0), new Vector2(-0.36f, -0.07f), fletch);
            }, 0.02f);
            arrows[k] = s;
            return s;
        }

        // ================================================================ PARTICLES
        class P
        {
            public SpriteRenderer sr;
            public bool add;
            public Vector3 pos, vel, from, to;
            public float g, drag, rot, spin, life, max, delay, arc;
            public Vector2 s0, s1;
            public Color c0, c1;
            public int mode;                // 0 physics, 1 travel from->to (with an arc), 2 stretched between from and to
            public bool faceVel;
            public Transform follow;
            public Unit fu;                 // orbit round this unit (mode 3)
            public float ang, angVel, rad0, rad1, lift;
            public bool hold;               // stay solid, fade over the last third
        }

        readonly Transform root;
        readonly Material addMat;
        readonly List<P> live = new List<P>(512);
        readonly Stack<SpriteRenderer> poolAdd = new Stack<SpriteRenderer>(), poolNorm = new Stack<SpriteRenderer>();
        readonly System.Func<Vector2, Vector3> W;     // sim -> world (handles the map mirror)
        public float shake;
        const int Max = 850;

        public Vfx(Transform parent, System.Func<Vector2, Vector3> toWorld)
        {
            Build();
            W = toWorld;
            root = new GameObject("Vfx").transform;
            root.SetParent(parent, false);
            addMat = Resources.Load<Material>("FxAdditive");
        }

        public void Clear()
        {
            foreach (var p in live) { p.sr.gameObject.SetActive(false); Object.Destroy(p.sr.gameObject); }
            live.Clear();
        }

        P Spawn(Sprite sp, Vector3 pos, float life, Color c0, Color c1, Vector2 s0, Vector2 s1, bool add = true, int order = 3000)
        {
            if (live.Count >= Max) return null;
            var pool = add && addMat != null ? poolAdd : poolNorm;
            SpriteRenderer sr;
            if (pool.Count > 0) sr = pool.Pop();
            else
            {
                var go = new GameObject("fx");
                go.transform.SetParent(root, false);
                sr = go.AddComponent<SpriteRenderer>();
                if (add && addMat != null) sr.sharedMaterial = addMat;
            }
            sr.gameObject.SetActive(true);
            sr.sprite = sp;
            sr.sortingOrder = order;
            sr.color = c0;
            sr.transform.position = pos;
            sr.transform.localScale = new Vector3(s0.x, s0.y, 1);
            sr.transform.rotation = Quaternion.identity;
            var p = new P { sr = sr, add = add && addMat != null, pos = pos, life = life, max = life, c0 = c0, c1 = c1, s0 = s0, s1 = s1 };
            live.Add(p);
            return p;
        }

        public void Tick(float dt)
        {
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var p = live[i];
                if (p.delay > 0) { p.delay -= dt; p.sr.enabled = false; continue; }
                p.sr.enabled = true;
                p.life -= dt;
                if (p.life <= 0)
                {
                    p.sr.gameObject.SetActive(false);
                    (p.add ? poolAdd : poolNorm).Push(p.sr);
                    live.RemoveAt(i);
                    continue;
                }
                float k = 1f - p.life / p.max;   // 0 -> 1
                switch (p.mode)
                {
                    case 0:
                        p.vel.y -= p.g * dt;
                        p.vel *= 1f - Mathf.Min(1f, p.drag * dt);
                        p.pos += p.vel * dt;
                        break;
                    case 1:
                    {
                        var prev = p.pos;
                        p.pos = Vector3.Lerp(p.from, p.to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * p.arc;
                        p.vel = (p.pos - prev) / Mathf.Max(dt, 1e-4f);
                        break;
                    }
                    case 3:
                    {
                        var c3 = p.fu != null ? W(p.fu.pos) : p.from;
                        p.ang += p.angVel * dt;
                        float rr = Mathf.Lerp(p.rad0, p.rad1, k);
                        p.pos = c3 + new Vector3(Mathf.Cos(p.ang) * rr, Mathf.Sin(p.ang) * rr * 0.55f + p.lift, 0);
                        break;
                    }
                    case 2:
                    {
                        var a = p.follow != null ? p.follow.position : p.from;
                        var d = p.to - a;
                        p.pos = (a + p.to) * 0.5f;
                        p.rot = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                        p.s0.x = p.s1.x = d.magnitude;
                        break;
                    }
                }
                if (p.follow != null && p.mode == 0) p.sr.transform.position = p.follow.position + p.pos;
                else p.sr.transform.position = p.pos;
                p.rot += p.spin * dt;
                float ang = p.faceVel && p.vel.sqrMagnitude > 1e-4f ? Mathf.Atan2(p.vel.y, p.vel.x) * Mathf.Rad2Deg : p.rot;
                p.sr.transform.rotation = Quaternion.Euler(0, 0, ang);
                var s = Vector2.Lerp(p.s0, p.s1, k);
                p.sr.transform.localScale = new Vector3(s.x, s.y, 1);
                p.sr.color = p.hold ? new Color(p.c0.r, p.c0.g, p.c0.b, p.c0.a * Mathf.Clamp01((1f - k) / 0.35f)) : Color.Lerp(p.c0, p.c1, k);
            }
        }

        static Color A(Color c, float a) => new Color(c.r, c.g, c.b, a);
        static Vector2 RandIn(float r) => Random.insideUnitCircle * r;

        // ---------------------------------------------------------------- building blocks
        void Burst(Vector3 at, Sprite sp, Color c, int n, float speed, float size, float life, float gravity = 0, bool add = true, float spin = 0, bool faceVel = false, int order = 3060)
        {
            for (int i = 0; i < n; i++)
            {
                var v = Random.insideUnitCircle.normalized * speed * Random.Range(0.4f, 1f);
                var p = Spawn(sp, at, life * Random.Range(0.7f, 1.2f), c, A(c, 0), Vector2.one * size, Vector2.one * size * 0.4f, add, order);
                if (p == null) return;
                p.vel = v; p.g = gravity; p.drag = 2.5f; p.spin = spin * Random.Range(-1f, 1f); p.rot = Random.Range(0, 360f); p.faceVel = faceVel;
            }
        }

        void Ring(Vector3 at, float r0, float r1, Color c, float life, float thick = 1f, int order = 3055)
        {
            var p = Spawn(RingS, at, life, c, A(c, 0), Vector2.one * r0 * 2f, Vector2.one * r1 * 2f, true, order);
        }

        void Flash(Vector3 at, float size, Color c, float life = 0.25f)
        {
            Spawn(Glow, at, life, c, A(c, 0), Vector2.one * size, Vector2.one * size * 1.5f, true, 3070);
        }

        void Ground(Vector3 at, Sprite sp, float size, Color c, float life, float spin = 0, int order = 8)
        {
            var p = Spawn(sp, at, life, c, A(c, 0), Vector2.one * size, Vector2.one * size, sp == Crack || sp == Cloud ? false : true, order);
            if (p != null) { p.spin = spin; }
        }

        void Streak(Vector3 a, Vector3 b, Sprite sp, Color c, float width, float life, bool add = true)
        {
            var d = b - a;
            var p = Spawn(sp, (a + b) * 0.5f, life, c, A(c, 0), new Vector2(d.magnitude, width), new Vector2(d.magnitude, width * 0.3f), add, 3050);
            if (p != null) p.rot = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        }

        void Lightning(Vector3 from, Vector3 to, Color c, float life = 0.22f, float width = 0.25f)
        {
            Vector3 prev = from;
            int n = 6;
            for (int i = 1; i <= n; i++)
            {
                var pt = Vector3.Lerp(from, to, i / (float)n);
                if (i < n) pt += (Vector3)RandIn(0.35f);
                Streak(prev, pt, Beam, c, width, life);
                prev = pt;
            }
            Flash(to, 1.6f, c, 0.2f);
        }

        void Fall(Vector3 at, Sprite sp, float height, float time, Color c, float size, bool add, float angle = -90f, float delay = 0)
        {
            var dir = Quaternion.Euler(0, 0, angle) * Vector3.right;
            var p = Spawn(sp, at - dir * height, time, c, c, Vector2.one * size, Vector2.one * size, add, 3080);
            if (p == null) return;
            p.mode = 1; p.from = at - dir * height; p.to = at; p.faceVel = true; p.delay = delay;
        }

        void Lob(Vector3 from, Vector3 to, Sprite sp, float time, float arc, Color c, float size, bool add)
        {
            var p = Spawn(sp, from, time, c, c, Vector2.one * size, Vector2.one * size, add, 3080);
            if (p == null) return;
            p.mode = 1; p.from = from; p.to = to; p.arc = arc; p.faceVel = true;
        }

        void Rise(Vector3 at, Sprite sp, Color c, int n, float spread, float speed, float size, float life, bool add = true)
        {
            for (int i = 0; i < n; i++)
            {
                var p = Spawn(sp, at + (Vector3)RandIn(spread), life * Random.Range(0.7f, 1.2f), c, A(c, 0), Vector2.one * size, Vector2.one * size * 0.6f, add, 3065);
                if (p == null) return;
                p.vel = new Vector3(Random.Range(-0.3f, 0.3f), speed * Random.Range(0.6f, 1.2f), 0);
                p.delay = Random.Range(0, 0.25f);
            }
        }

        /// <summary>Knocked back / pulled in: a dust streak along the way.</summary>
        public void OnKnock(SimEvent e)
        {
            Vector3 a = W(e.a), b = W(e.b);
            Streak(a + Vector3.up * 0.5f, b + Vector3.up * 0.5f, Beam, new Color(1f, 1f, 1f, 0.55f), 0.7f, 0.25f);
            Burst(b, Smoke, new Color(0.6f, 0.55f, 0.5f, 0.6f), 6, 1.5f, 0.7f, 0.5f, -0.5f, false);
            shake = Mathf.Max(shake, 0.15f);
        }

        /// <summary>Status pops (root, silence, fear, charm, burn, mark, cheat death, reset, cleanse, stasis).</summary>
        public void OnStatus(SimEvent e)
        {
            var at = W(e.a);
            var head = at + Vector3.up * 1.9f;
            switch ((StatusFx)e.u1)
            {
                case StatusFx.Root:
                    for (int i = 0; i < 6; i++) { var p = Spawn(Spike, at + (Vector3)(Random.insideUnitCircle.normalized * 0.45f), Mathf.Max(0.5f, e.v), new Color(0.45f, 0.75f, 0.35f, 1f), new Color(0.45f, 0.75f, 0.35f, 0f), new Vector2(0.8f, 0.2f), new Vector2(0.8f, 0.9f), false, 3010); if (p != null) p.delay = i * 0.03f; }
                    break;
                case StatusFx.Burn: Burst(at + Vector3.up * 0.8f, Flame, Hc("ffa040"), 5, 1.5f, 0.5f, 0.5f, -3f); break;
                case StatusFx.Mark: Spawn(XMark, head, 0.6f, Hc("ff5060"), A(Hc("ff5060"), 0), Vector2.one * 0.3f, Vector2.one * 0.8f); break;
                case StatusFx.MarkPop: Spawn(XMark, at + Vector3.up * 0.9f, 0.35f, Color.white, A(Hc("ff5060"), 0), Vector2.one * 0.9f, Vector2.one * 2.2f); Burst(at + Vector3.up * 0.9f, Spark, Hc("ffd0d0"), 12, 5f, 0.5f, 0.35f); shake = Mathf.Max(shake, 0.25f); break;
                case StatusFx.Revive: Ring(at + Vector3.up * 0.9f, 0.3f, 2.2f, Hc("ffe27a"), 0.6f); Rise(at, Star, Hc("fff0a0"), 10, 0.6f, 2.5f, 0.5f, 0.9f); break;
                case StatusFx.Reset: Ring(at + Vector3.up * 0.9f, 0.2f, 1.6f, Hc("a0f0ff"), 0.4f); Burst(at + Vector3.up * 1.2f, Star, Hc("c0f8ff"), 8, 3f, 0.4f, 0.4f); break;
                case StatusFx.Cleanse: Ring(at + Vector3.up * 0.6f, 0.2f, 1.4f, Color.white, 0.35f); Rise(at, Plus, Hc("e0fff0"), 6, 0.5f, 2f, 0.4f, 0.6f); break;
                case StatusFx.Stasis: Ground(at, Rune, 2.4f, A(Hc("ffe27a"), 0.7f), Mathf.Max(0.5f, e.v), 80f); break;
            }
        }

        /// <summary>A burning champion sheds a few embers.</summary>
        public void Embers(Vector2 at)
        {
            if (Random.value > 0.25f) return;
            Rise(W(at) + Vector3.up * 0.6f, Flame, Hc("ff9030"), 1, 0.35f, 1.6f, 0.35f, 0.5f);
        }

        /// <summary>Melee basic attack: a slash / smash / stab / claw in the champion's style.</summary>
        public void OnMelee(SimEvent e)
        {
            if (e.x == null || e.x.champ == null) return;
            var bf = Basic(e.x.champ);
            Color c = Main(bf.e), l = Light(bf.e);
            var a = W(e.a); var b = W(e.b);
            var dir = (b - a).normalized;
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            var hit = a + dir * 0.9f + Vector3.up * 0.75f;
            switch (bf.swing)
            {
                case Swing.Slash:
                case Swing.BigSlash:
                {
                    float s = bf.swing == Swing.BigSlash ? 2.2f : 1.5f;
                    var p = Spawn(SlashS, hit, 0.18f, A(l, 1f), A(c, 0), Vector2.one * s, Vector2.one * s * 1.2f);
                    if (p != null) { p.rot = ang; p.spin = -400 * Mathf.Sign(dir.x == 0 ? 1 : dir.x); }
                    break;
                }
                case Swing.Smash:
                    Spawn(RingS, hit - Vector3.up * 0.6f, 0.25f, A(l, 0.9f), A(c, 0), Vector2.one * 0.4f, Vector2.one * 1.6f);
                    Burst(hit - Vector3.up * 0.5f, Smoke, new Color(0.6f, 0.55f, 0.5f, 0.5f), 3, 1.5f, 0.6f, 0.4f, 0, false);
                    Burst(hit, Spark, l, 4, 3f, 0.4f, 0.25f);
                    break;
                case Swing.Stab:
                {
                    var p = Spawn(Stab, hit, 0.15f, A(l, 1f), A(c, 0), new Vector2(1.6f, 0.6f), new Vector2(2.2f, 0.3f));
                    if (p != null) p.rot = ang;
                    break;
                }
                case Swing.Claw:
                {
                    var p = Spawn(Claw, hit, 0.2f, A(l, 1f), A(c, 0), Vector2.one * 1.3f, Vector2.one * 1.5f);
                    if (p != null) p.rot = ang - 50;
                    break;
                }
            }
        }

        /// <summary>A ranged basic attack or a skillshot lands.</summary>
        public void OnBasicHit(Unit src, Vector2 at)
        {
            if (src == null || src.champ == null) return;
            var bf = Basic(src.champ);
            if (!bf.ranged) return;
            Color c = Main(bf.e), l = Light(bf.e);
            var p = W(at) + Vector3.up * 0.8f;
            Flash(p, 0.9f, A(c, 0.8f), 0.18f);
            Burst(p, bf.proj == Proj.Blob ? Blob : bf.proj == Proj.Water ? Drop : Spark, bf.proj == Proj.Blob || bf.proj == Proj.Water ? Color.white : l, 4, 2.5f, bf.proj == Proj.Blob ? 0.5f : 0.35f, 0.25f, bf.proj == Proj.Blob ? 3f : 0, !(bf.proj == Proj.Blob || bf.proj == Proj.Water));
        }

        // ================================================================ UTILITY (smite, wards, sweeper)
        /// <summary>Smite: a bolt from the sky onto the monster, gold sparks, a ground ring.</summary>
        public void OnSmite(Vector2 at, bool killed)
        {
            var p = W(at);
            var gold = new Color(1f, 0.85f, 0.35f);
            Lightning(p + new Vector3(Random.Range(-0.6f, 0.6f), 7f, 0), p + Vector3.up * 0.6f, gold, 0.3f, 0.4f);
            Lightning(p + new Vector3(Random.Range(-1f, 1f), 6f, 0), p + Vector3.up * 0.8f, Color.white, 0.22f, 0.18f);
            Flash(p + Vector3.up * 0.6f, killed ? 4.5f : 3f, gold, 0.35f);
            Ring(p, 0.3f, killed ? 3.2f : 2.2f, gold, 0.45f);
            Burst(p + Vector3.up * 0.6f, Spark, gold, killed ? 22 : 12, 6f, 0.35f, 0.45f, 0, true, 0, true);
            if (killed) shake = Mathf.Max(shake, 0.5f);
        }

        /// <summary>A ward is planted: a small pulse in the team colour.</summary>
        public void OnWard(Vector2 at, Color c)
        {
            var p = W(at);
            Ring(p, 0.2f, 1.6f, A(c, 0.8f), 0.5f);
            Rise(p + Vector3.up * 0.3f, Glow, A(c, 0.7f), 4, 0.3f, 1.2f, 0.35f, 0.6f);
        }

        /// <summary>Sweeper: a wide scanning ring; a swept ward pops in sparks.</summary>
        public void OnSweep(Vector2 at, float r, bool wardKilled)
        {
            var p = W(at);
            var c = new Color(1f, 0.45f, 0.35f);
            if (wardKilled) { Flash(p + Vector3.up * 0.4f, 1.6f, c, 0.25f); Burst(p + Vector3.up * 0.4f, Spark, c, 10, 4f, 0.3f, 0.4f); return; }
            Ring(p, 0.5f, r, A(c, 0.55f), 0.7f);
            Ring(p, 0.2f, r * 0.6f, A(c, 0.35f), 0.5f);
        }

        public void OnKill(Vector2 at, Color team)
        {
            var p = W(at);
            Rise(p + Vector3.up * 0.5f, Glow, A(team, 0.8f), 6, 0.5f, 2.2f, 0.8f, 1f);
            Rise(p + Vector3.up * 0.5f, Star, Color.white, 6, 0.6f, 2f, 0.4f, 0.8f);
        }

        // ================================================================ PROJECTILE LOOKS
        /// <summary>How a projectile in flight looks, plus a per-frame trail.</summary>
        public Sprite ProjLook(Projectile s, out Color col, out float size, out bool add)
        {
            add = true; size = 0.5f; col = Color.white;
            if (s.ab != null) return AbilityProj(s.ab, out col, out size, out add);
            var o = s.owner;
            if (o.IsStructure) { col = o.team < 2 ? Color.Lerp(Color.white, Color.cyan, 0.2f) : Color.white; size = 1.4f; return Orb; }
            if (o.kind == Kind.Minion) { col = new Color(1f, 0.9f, 0.6f); size = 0.6f; return Orb; }
            if (o.kind == Kind.Monster) { col = Hc("ffa040"); size = 1.3f; return FireS; }
            var bf = Basic(o.champ);
            col = Light(bf.e);
            switch (bf.proj)
            {
                case Proj.Arrow: add = false; col = Color.white; size = 1.7f; return ArrowSprite(bf.e == Elem.Sound ? Hc("f0e060") : Hc("6ad04a"));
                case Proj.Bolt: add = false; col = Color.white; size = 1.3f; return ArrowSprite(Hc("c08030"));
                case Proj.Bullet: size = 1.2f; col = Hc("fff0c0"); return Bullet;
                case Proj.Fire: size = 1.1f; col = Hc("ffb050"); return FireS;
                case Proj.Spark: size = 0.9f; return Spark;
                case Proj.Blob: add = false; col = Color.white; size = 1.1f; return Blob;
                case Proj.Wind: size = 1.4f; return Crescent;
                case Proj.Flare: size = 1f; col = Hc("ffc060"); return Flame;
                case Proj.Water: add = false; col = Color.white; size = 1.3f; return Drop;
                default: size = 0.9f; return Orb;
            }
        }

        public void Trail(Projectile s, Vector3 pos, Color col)
        {
            if (Random.value > 0.55f) return;
            if (s.ab != null) { AbilityTrail(s.ab, pos); return; }
            Elem e = s.owner.champ != null ? Basic(s.owner.champ).e : Elem.Holy;
            var sp = e == Elem.Fire ? Flame : e == Elem.Nature ? Leaf : e == Elem.Poison ? Drop : Glow;
            bool add = sp == Glow || sp == Flame;
            var p = Spawn(sp, pos + (Vector3)RandIn(0.08f), 0.3f, add ? A(Main(e), 0.7f) : new Color(1, 1, 1, 0.8f), A(Main(e), 0), Vector2.one * 0.45f, Vector2.one * 0.15f, add, 3040);
            if (p != null) p.spin = 200;
        }

        public void HookChain(Vector3 from, Vector3 to)
        {
            Streak(from, to, Rope, Color.white, 0.8f, 0.05f, false);
        }

        public void Muzzle(Vector3 at, Color c, float size = 0.9f)
        {
            Flash(at, size, A(c, 0.9f), 0.12f);
        }
    }
}
