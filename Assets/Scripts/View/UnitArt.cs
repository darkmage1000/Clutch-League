using System.Collections.Generic;
using UnityEngine;

namespace ClutchLeague
{
    /// <summary>Four-legged and flying creatures (jungle camps, the Drake). Facing right; joints in creature units.</summary>
    public class BeastSpec
    {
        public float size = 1f;
        public Color body, belly, accent, eye = new Color(1f, 0.85f, 0.3f), horn = new Color(0.92f, 0.88f, 0.78f);
        public bool horns, spikes, wings, flyer, tusks, mane, longNeck, fireBreath;
        public float tail = 0.5f;      // tail length
        public float legLen = 0.32f, bodyLen = 0.62f, bodyH = 0.34f, headR = 0.2f;
    }

    public class BeastSprites
    {
        public Sprite body, head, legFar, legNear, tail, wingFar, wingNear;
        public BeastSpec spec;
        public Vector2 headAt, tailAt, wingAt, legFF, legFB, legNF, legNB;   // joints
        public float bodyY;
    }

    /// <summary>Art for everything that isn't a champion: minions, jungle monsters, towers, cores.</summary>
    public static class UnitArt
    {
        static Color C(string h) => ChampArt.C(h);
        static Color Dark(Color c, float k = 0.7f) => new Color(c.r * k, c.g * k, c.b * k, c.a);

        // ================================================================ MINIONS (bipeds on the champion rig)
        public static ChampSprites Minion(Color team, bool ranged)
        {
            string key = (ranged ? "minR_" : "minM_") + ColorUtility.ToHtmlStringRGB(team);
            var look = ranged
                ? new Look { size = 0.6f, head = 1.1f, skin = C("d8b090"), main = Color.Lerp(team, Color.white, 0.15f), accent = Dark(team, 0.6f), pants = Dark(team, 0.45f), hair = Dark(team, 0.5f), robe = true, gear = Gear.Hood, face = FaceKind.Shadow, weapon = Weapon.Orb, glow = Color.Lerp(team, Color.white, 0.4f) }
                : new Look { size = 0.62f, head = 1.1f, skin = C("d8b090"), main = Color.Lerp(team, Color.white, 0.1f), accent = Dark(team, 0.55f), pants = Dark(team, 0.4f), hair = C("3a2a20"), gear = Gear.Helmet, weapon = Weapon.Sword, offhand = Weapon.Shield, metal = C("b8bcc6") };
            return ChampArt.GetLook(key, look);
        }

        // ================================================================ MONSTERS
        public static bool IsBiped(CampKind k) => k == CampKind.BuffGrove || k == CampKind.BuffEmber || k == CampKind.Colossus;

        public static ChampSprites BipedMonster(CampKind k)
        {
            switch (k)
            {
                case CampKind.BuffGrove:
                    return ChampArt.GetLook("grove", new Look { size = 1.35f, width = 1.45f, bulky = true, skin = C("6a5034"), main = C("5a4028"), accent = C("4e8a3a"), pants = C("4a3420"), hair = C("4e8a3a"), face = FaceKind.Golem, gear = Gear.LeafCrown, weapon = Weapon.Fists, glow = C("a0ff70") });
                case CampKind.BuffEmber:
                    return ChampArt.GetLook("ember", new Look { size = 1.35f, width = 1.45f, bulky = true, skin = C("4a2a24"), main = C("3a1e1a"), accent = C("ff6a20"), pants = C("2a1614"), hair = C("ff6a20"), face = FaceKind.Golem, gear = Gear.Horns, weapon = Weapon.Club, glow = C("ffa030") });
                default:
                    return ChampArt.GetLook("colossus", new Look { size = 2.3f, width = 1.6f, bulky = true, head = 0.9f, skin = C("8a8e96"), main = C("6a6e78"), accent = C("50b8e0"), pants = C("54585f"), hair = C("50b8e0"), face = FaceKind.Golem, gear = Gear.Moss, weapon = Weapon.Fists, offhand = Weapon.Shield, glow = C("80e0ff"), cape = true, capeCol = C("3a5a6a") });
            }
        }

        public static BeastSpec BeastOf(CampKind k, bool redSide)
        {
            switch (k)
            {
                case CampKind.Drake:
                    return new BeastSpec { size = 1.9f, body = C("3a6aa8"), belly = C("a8d0f0"), accent = C("e8f4ff"), eye = C("ffe060"), horns = true, spikes = true, wings = true, longNeck = true, tail = 0.8f, fireBreath = true, legLen = 0.3f, bodyLen = 0.7f, headR = 0.18f };
                case CampKind.Small when redSide:
                    // Mirewings: moth-bats that flutter over the camp
                    return new BeastSpec { size = 0.9f, body = C("5a4a6a"), belly = C("b0a0c0"), accent = C("e0c060"), eye = C("ff6060"), wings = true, flyer = true, tail = 0.15f, bodyLen = 0.36f, bodyH = 0.26f, headR = 0.15f };
                default:
                    // Thornbacks: spiny boars
                    return new BeastSpec { size = 1.0f, body = C("6a4a34"), belly = C("b08a64"), accent = C("e0d8c0"), eye = C("ffcc40"), spikes = true, tusks = true, mane = true, tail = 0.2f };
            }
        }

        static readonly Dictionary<string, BeastSprites> beastCache = new Dictionary<string, BeastSprites>();

        public static BeastSprites Beast(string key, BeastSpec b)
        {
            if (beastCache.TryGetValue(key, out var cached)) return cached;
            var s = new BeastSprites { spec = b };
            float L = b.bodyLen, H = b.bodyH;
            s.bodyY = b.flyer ? 0.9f : b.legLen + H * 0.55f;
            s.headAt = new Vector2(L * 0.85f, H * (b.longNeck ? 0.75f : 0.35f));
            s.tailAt = new Vector2(-L * 0.9f, H * 0.2f);
            s.wingAt = new Vector2(-L * 0.05f, H * 0.6f);
            s.legNF = new Vector2(L * 0.5f, -H * 0.35f); s.legNB = new Vector2(-L * 0.55f, -H * 0.35f);
            s.legFF = new Vector2(L * 0.62f, -H * 0.25f); s.legFB = new Vector2(-L * 0.42f, -H * 0.25f);

            // body (pivot = middle)
            {
                var p = new ChampArt.Part();
                p.Ellipse(Vector2.zero, new Vector2(L, H), b.body);
                p.Ellipse(new Vector2(0.05f, -H * 0.45f), new Vector2(L * 0.75f, H * 0.45f), b.belly, 0.2f, false);
                if (b.mane) p.Ellipse(new Vector2(L * 0.55f, H * 0.35f), new Vector2(L * 0.35f, H * 0.7f), Dark(b.body, 0.65f));
                if (b.spikes)
                    for (int i = 0; i < 5; i++)
                    {
                        float x = -L * 0.6f + i * L * 0.3f;
                        p.Tri(new Vector2(x - 0.07f, H * 0.75f), new Vector2(x + 0.07f, H * 0.8f), new Vector2(x - 0.05f, H * 0.75f + 0.22f + (i % 2) * 0.06f), b.accent);
                    }
                if (b.longNeck) p.Capsule(new Vector2(L * 0.5f, H * 0.2f), new Vector2(L * 0.85f, H * 0.75f), H * 0.38f, b.body);
                s.body = p.Bake();
            }
            // head (pivot = neck joint), looking right
            {
                var p = new ChampArt.Part();
                float r = b.headR;
                if (b.horns)
                {
                    p.Tri(new Vector2(-r * 0.2f, r * 0.6f), new Vector2(r * 0.3f, r * 0.8f), new Vector2(-r * 1.4f, r * 2.0f), b.horn);
                    p.Tri(new Vector2(r * 0.2f, r * 0.7f), new Vector2(r * 0.7f, r * 0.6f), new Vector2(-r * 0.4f, r * 2.2f), b.horn);
                }
                p.Ellipse(new Vector2(r * 0.4f, 0), new Vector2(r * 1.25f, r), b.body);
                p.Ellipse(new Vector2(r * 1.3f, -r * 0.2f), new Vector2(r * 0.75f, r * 0.55f), Color.Lerp(b.body, b.belly, 0.4f));
                if (b.tusks) { p.Tri(new Vector2(r * 1.4f, -r * 0.5f), new Vector2(r * 1.6f, -r * 0.45f), new Vector2(r * 1.9f, r * 0.2f), b.horn); }
                p.Dot(new Vector2(r * 1.85f, -r * 0.15f), r * 0.12f, Dark(b.body, 0.3f));
                p.Dot(new Vector2(r * 0.65f, r * 0.3f), r * 0.2f, b.eye);
                p.Dot(new Vector2(r * 0.7f, r * 0.33f), r * 0.07f, new Color(0.1f, 0.05f, 0.05f));
                if (b.flyer)
                {
                    p.Tri(new Vector2(0, r * 0.6f), new Vector2(r * 0.4f, r * 0.7f), new Vector2(-r * 0.2f, r * 1.6f), b.body);
                    p.Line(new Vector2(r * 0.6f, r * 0.8f), new Vector2(r * 1.2f, r * 1.8f), 0.012f, b.accent);
                    p.Line(new Vector2(r * 0.4f, r * 0.8f), new Vector2(r * 0.6f, r * 1.9f), 0.012f, b.accent);
                }
                s.head = p.Bake();
            }
            // legs (pivot = hip)
            Sprite Leg(bool near)
            {
                if (b.flyer) return null;
                var p = new ChampArt.Part();
                Color c = near ? b.body : Dark(b.body, 0.75f);
                p.Capsule(Vector2.zero, new Vector2(0, -b.legLen), b.bodyH * 0.22f, c);
                p.Ellipse(new Vector2(0.04f, -b.legLen), new Vector2(b.bodyH * 0.28f, b.bodyH * 0.13f), Dark(c, 0.6f));
                return p.Bake();
            }
            s.legNear = Leg(true); s.legFar = Leg(false);
            // tail (pivot = base)
            if (b.tail > 0.05f)
            {
                var p = new ChampArt.Part();
                p.Capsule(Vector2.zero, new Vector2(-b.tail * 0.6f, -b.tail * 0.2f), b.bodyH * 0.22f, b.body);
                p.Capsule(new Vector2(-b.tail * 0.6f, -b.tail * 0.2f), new Vector2(-b.tail, b.tail * 0.15f), b.bodyH * 0.12f, b.body);
                if (b.spikes) p.Tri(new Vector2(-b.tail, b.tail * 0.05f), new Vector2(-b.tail, b.tail * 0.3f), new Vector2(-b.tail - 0.18f, b.tail * 0.2f), b.accent);
                s.tail = p.Bake();
            }
            // wings (pivot = shoulder), drawn spread up and back
            Sprite Wing(bool near)
            {
                if (!b.wings) return null;
                var p = new ChampArt.Part();
                Color m = near ? b.accent : Dark(b.accent, 0.7f);
                Color skin = near ? Color.Lerp(b.body, b.belly, 0.3f) : Dark(b.body, 0.8f);
                float sz = b.flyer ? 0.7f : 0.95f;
                // a bat-like wing: an arm bone up to a wrist, three finger bones, membrane scalloped between them
                var wrist = new Vector2(-0.12f * sz, 0.85f * sz);
                var f1 = new Vector2(-0.45f * sz, 1.0f * sz); var f2 = new Vector2(-0.8f * sz, 0.7f * sz); var f3 = new Vector2(-0.85f * sz, 0.3f * sz);
                var root = new Vector2(-0.45f * sz, 0.02f * sz);
                p.Tri(Vector2.zero, wrist, f1, skin, 0.2f);
                p.Tri(wrist, f1, f2 * 0.92f + f1 * 0.08f, skin, 0.2f);
                p.Tri(wrist, f2, f3, skin, 0.2f);
                p.Tri(wrist, f3, root, skin, 0.2f);
                p.Tri(Vector2.zero, wrist, root, skin, 0.2f);
                p.Line(Vector2.zero, wrist, 0.03f * sz + 0.01f, m);
                p.Line(wrist, f1, 0.018f, m); p.Line(wrist, f2, 0.018f, m); p.Line(wrist, f3, 0.018f, m);
                if (b.flyer) p.Dot(new Vector2(-0.35f * sz, 0.5f * sz), 0.07f * sz, b.eye);
                return p.Bake();
            }
            s.wingNear = Wing(true); s.wingFar = Wing(false);
            beastCache[key] = s;
            return s;
        }

        // ================================================================ STRUCTURES
        public class StructureSprites { public Sprite baseS, top, glow, rubble; }
        static readonly Dictionary<string, StructureSprites> structCache = new Dictionary<string, StructureSprites>();

        public static StructureSprites Structure(bool core, Color team)
        {
            string key = (core ? "core_" : "tower_") + ColorUtility.ToHtmlStringRGB(team);
            if (structCache.TryGetValue(key, out var ss)) return ss;
            ss = new StructureSprites();
            Color stone = C("8a8a94"), stoneD = C("5e5e68"), trim = Color.Lerp(team, Color.white, 0.2f);
            if (!core)
            {
                // tower: stone plinth, tapered shaft, a cradle that holds the team's crystal (pivot at the foot)
                var p = new ChampArt.Part();
                p.Ellipse(new Vector2(0, 0.05f), new Vector2(0.75f, 0.25f), stoneD, 0.2f);
                p.Quad(new Vector2(-0.55f, 0.05f), new Vector2(0.55f, 0.05f), new Vector2(0.4f, 1.6f), new Vector2(-0.4f, 1.6f), stone, 0.35f);
                for (int i = 0; i < 4; i++) p.Line(new Vector2(-0.5f + i * 0.02f, 0.4f + i * 0.35f), new Vector2(0.5f - i * 0.02f, 0.4f + i * 0.35f), 0.015f, stoneD);
                p.Box(new Vector2(0, 1.7f), new Vector2(0.55f, 0.12f), 0.04f, stoneD, 0, 0.3f);
                p.Box(new Vector2(0, 1.7f), new Vector2(0.56f, 0.04f), 0.02f, trim, 0, 0.1f, false);
                p.Tri(new Vector2(-0.55f, 1.8f), new Vector2(-0.35f, 1.8f), new Vector2(-0.5f, 2.15f), stone);
                p.Tri(new Vector2(0.35f, 1.8f), new Vector2(0.55f, 1.8f), new Vector2(0.5f, 2.15f), stone);
                p.Box(new Vector2(0, 0.9f), new Vector2(0.12f, 0.2f), 0.06f, Dark(trim, 0.6f), 0, 0.2f, false);
                ss.baseS = p.Bake();
                var t = new ChampArt.Part();
                t.Quad(new Vector2(0, -0.3f), new Vector2(0.24f, 0), new Vector2(0, 0.42f), new Vector2(-0.24f, 0), trim, 0.5f);
                t.Tri(new Vector2(0, -0.3f), new Vector2(0.24f, 0), new Vector2(0, 0.42f), Color.Lerp(trim, Color.white, 0.35f), 0.2f, false);
                ss.top = t.Bake();
                var r = new ChampArt.Part();
                r.Ellipse(new Vector2(0, 0.08f), new Vector2(0.8f, 0.28f), stoneD);
                r.Box(new Vector2(-0.25f, 0.3f), new Vector2(0.22f, 0.18f), 0.05f, stone, 20);
                r.Box(new Vector2(0.28f, 0.25f), new Vector2(0.2f, 0.14f), 0.05f, stone, -30);
                r.Quad(new Vector2(-0.35f, 0.15f), new Vector2(0.3f, 0.15f), new Vector2(0.18f, 0.75f), new Vector2(-0.25f, 0.62f), Dark(stone, 0.85f));
                ss.rubble = r.Bake();
            }
            else
            {
                // core: a stepped dais with a huge floating crystal (crystal is "top", animated separately)
                var p = new ChampArt.Part();
                p.Ellipse(new Vector2(0, 0.1f), new Vector2(1.6f, 0.55f), stoneD);
                p.Ellipse(new Vector2(0, 0.35f), new Vector2(1.25f, 0.42f), stone);
                p.Ellipse(new Vector2(0, 0.55f), new Vector2(0.85f, 0.3f), Color.Lerp(stone, trim, 0.25f));
                for (int i = 0; i < 4; i++)
                {
                    float x = -1.1f + i * 0.73f;
                    p.Box(new Vector2(x, 0.75f), new Vector2(0.09f, 0.42f), 0.04f, stone, 0, 0.3f);
                    p.Dot(new Vector2(x, 1.18f), 0.07f, trim);
                }
                ss.baseS = p.Bake();
                var t = new ChampArt.Part();
                t.Quad(new Vector2(0, -0.75f), new Vector2(0.48f, 0), new Vector2(0, 1.0f), new Vector2(-0.48f, 0), trim, 0.55f);
                t.Quad(new Vector2(0, -0.75f), new Vector2(0.48f, 0), new Vector2(0, 1.0f), new Vector2(0.1f, 0), Color.Lerp(trim, Color.white, 0.35f), 0.2f, false);
                ss.top = t.Bake();
                var r = new ChampArt.Part();
                r.Ellipse(new Vector2(0, 0.1f), new Vector2(1.6f, 0.55f), stoneD);
                r.Tri(new Vector2(-0.5f, 0.2f), new Vector2(0.1f, 0.2f), new Vector2(-0.3f, 0.9f), Dark(trim, 0.4f));
                r.Tri(new Vector2(0.1f, 0.2f), new Vector2(0.6f, 0.2f), new Vector2(0.45f, 0.65f), Dark(trim, 0.35f));
                ss.rubble = r.Bake();
            }
            structCache[key] = ss;
            return ss;
        }
    }
}
