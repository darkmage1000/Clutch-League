using System;
using System.Collections.Generic;
using UnityEngine;

namespace ClutchLeague
{
    public enum Weapon { None, Fists, Sword, Greatsword, Hammer, Axe, Club, Spear, Dagger, Claws, Bow, Crossbow, Rifle, FlareGun, Staff, Orb, Lantern, Shield, Anchor, Fan }
    public enum Gear { None, Helmet, PlumeHelmet, HornHelmet, Horns, Hood, WideHat, WitchHat, Crown, Halo, Cap, Bandana, Crest, Spikes, Moss, Goggles, Ears, LeafCrown, Mohawk }
    public enum FaceKind { Human, Beak, Croc, Golem, Orc, Snout, Frog, Mask, Shadow }

    /// <summary>How one champion looks. Everything is drawn from this in code (no image files).</summary>
    public class Look
    {
        public float size = 1f, head = 1f, width = 1f;
        public Color skin, main, accent, hair, pants, metal = new Color(0.78f, 0.8f, 0.86f), glow = new Color(1f, 0.85f, 0.4f);
        public Weapon weapon = Weapon.Fists, offhand = Weapon.None;
        public Gear gear;
        public FaceKind face;
        public bool cape, tail, robe, longHair, beard, backSpikes, bulky;
        public Color capeCol;
    }

    /// <summary>The baked sprites for one champion, plus where each joint sits (character units, feet at 0, facing right).</summary>
    public class ChampSprites
    {
        public Sprite legBack, legFront, body, head, armBack, armFront, weapon, offhand, cape, tail, portrait;
        public Look look;
        public Vector2 hipB = new Vector2(-0.08f, 0.66f), hipF = new Vector2(0.07f, 0.66f), bodyAt = new Vector2(0, 0.66f), neck = new Vector2(0.02f, 1.27f);
        public Vector2 shoulderB, shoulderF, hand = new Vector2(0, -0.46f), tailAt = new Vector2(-0.2f, 0.7f);
        public Vector2 glowTip;            // in weapon space, where casters glow
        public bool upright;               // weapon keeps its world angle (bows, staffs, guns)
        public float hold;                 // weapon angle in the hand (swinging weapons) or world angle (upright)
    }

    /// <summary>
    /// Paints every champion as a set of outlined, shaded paper-doll parts (signed-distance shapes rendered into small
    /// textures). <see cref="ChampRig"/> animates them; <see cref="Portrait"/> is the same art for menus.
    /// </summary>
    public static class ChampArt
    {
        public const float Ppu = 64f;
        static readonly Color Ink = new Color(0.07f, 0.06f, 0.09f);
        static readonly Dictionary<int, ChampSprites> cache = new Dictionary<int, ChampSprites>();
        static readonly Dictionary<string, Look> looks = new Dictionary<string, Look>();

        public static Color C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }

        // ================================================================ LOOKS
        static ChampArt()
        {
            Color skinA = C("f1c7a0"), skinB = C("c98e64"), skinC = C("8a5a3c"), skinD = C("e6b48a");
            L("grumhold", new Look { size = 1.25f, width = 1.35f, bulky = true, skin = C("8c8273"), main = C("6e6658"), accent = C("4f7a3c"), pants = C("5a5347"), hair = C("4f7a3c"), face = FaceKind.Golem, gear = Gear.Moss, weapon = Weapon.Fists, glow = C("9ef08a") });
            L("maribel", new Look { skin = skinA, main = C("b8bfcc"), accent = C("3a5fa8"), pants = C("6c7380"), hair = C("e0c070"), longHair = true, gear = Gear.PlumeHelmet, weapon = Weapon.Sword, offhand = Weapon.Shield, cape = true, capeCol = C("3a5fa8") });
            L("thane", new Look { size = 1.1f, width = 1.2f, bulky = true, skin = skinB, main = C("8e2f2a"), accent = C("d0a040"), pants = C("4a2a24"), hair = C("3a2a20"), beard = true, gear = Gear.HornHelmet, weapon = Weapon.Hammer, offhand = Weapon.Shield });
            L("kord", new Look { size = 1.1f, width = 1.25f, bulky = true, skin = skinB, main = C("c06a2a"), accent = C("4a3020"), pants = C("3c3028"), hair = C("2a2018"), beard = true, gear = Gear.Bandana, weapon = Weapon.Hammer });
            L("sable", new Look { skin = skinA, main = C("3c3c48"), accent = C("a0a8c0"), pants = C("26262e"), hair = C("1c1c22"), longHair = true, weapon = Weapon.Greatsword, cape = true, capeCol = C("5a2030") });
            L("brakka", new Look { size = 1.1f, width = 1.2f, bulky = true, skin = C("7a9a48"), main = C("6a4a2a"), accent = C("c0b090"), pants = C("4a3a28"), hair = C("2a2a1a"), face = FaceKind.Orc, gear = Gear.Horns, weapon = Weapon.Club });
            L("nyx", new Look { skin = C("cfc0e0"), main = C("3a2a58"), accent = C("a070e0"), pants = C("221a34"), hair = C("1a1428"), face = FaceKind.Mask, gear = Gear.Hood, weapon = Weapon.Dagger, offhand = Weapon.Dagger, cape = true, capeCol = C("2a1e40"), glow = C("c090ff") });
            L("kestrel", new Look { skin = C("c84a48"), main = C("8e2e3a"), accent = C("f0c040"), pants = C("5a1e26"), hair = C("f0c040"), face = FaceKind.Beak, gear = Gear.Crest, weapon = Weapon.Claws, offhand = Weapon.Claws, tail = true });
            L("shiv", new Look { skin = skinD, main = C("3c6a34"), accent = C("a0e060"), pants = C("27401f"), hair = C("1e2a18"), face = FaceKind.Mask, gear = Gear.Hood, weapon = Weapon.Dagger, offhand = Weapon.Dagger, glow = C("a0ff70") });
            L("orrin", new Look { skin = skinA, main = C("3e6a40"), accent = C("8a6a3a"), pants = C("4a3a28"), hair = C("6a4a2a"), gear = Gear.Hood, weapon = Weapon.Bow, cape = true, capeCol = C("2e4e30") });
            L("pip", new Look { size = 0.82f, head = 1.2f, skin = C("8ab060"), main = C("c08a30"), accent = C("6a4a2a"), pants = C("4a3a28"), hair = C("3a2a1a"), face = FaceKind.Snout, gear = Gear.Goggles, weapon = Weapon.Crossbow, glow = C("ffd060") });
            L("silas", new Look { skin = skinB, main = C("7a6448"), accent = C("3a2e22"), pants = C("3a3028"), hair = C("2a2018"), gear = Gear.WideHat, weapon = Weapon.Rifle, cape = true, capeCol = C("5a4a34") });
            L("isolde", new Look { skin = skinA, main = C("b83a24"), accent = C("f0a030"), pants = C("6a2014"), hair = C("e05a20"), longHair = true, robe = true, weapon = Weapon.Staff, glow = C("ff7a20") });
            L("corvin", new Look { skin = skinA, main = C("2e4ea8"), accent = C("a0c8ff"), pants = C("1e2e60"), hair = C("1a1a2a"), face = FaceKind.Shadow, gear = Gear.Hood, robe = true, weapon = Weapon.Staff, glow = C("80c0ff") });
            L("mire", new Look { skin = C("a8c090"), main = C("3e5a3a"), accent = C("8a6a9a"), pants = C("2a3a28"), hair = C("2a3a20"), longHair = true, gear = Gear.WitchHat, robe = true, weapon = Weapon.Staff, glow = C("90ff90") });
            L("lumen", new Look { skin = skinA, main = C("f0ead0"), accent = C("e0b040"), pants = C("c0b090"), hair = C("f0e0a0"), longHair = true, gear = Gear.Halo, robe = true, weapon = Weapon.Lantern, glow = C("fff0a0") });
            L("hollis", new Look { size = 1.1f, width = 1.25f, bulky = true, skin = skinB, main = C("2e6a74"), accent = C("e0d0a0"), pants = C("2a3a40"), hair = C("8a6a4a"), beard = true, gear = Gear.Cap, weapon = Weapon.Anchor });
            L("wren", new Look { size = 0.95f, skin = skinD, main = C("6ad0d0"), accent = C("f0f0f0"), pants = C("3a8a8a"), hair = C("f0f0f0"), gear = Gear.Crest, weapon = Weapon.Fan, cape = true, capeCol = C("a0f0f0"), glow = C("c0ffff") });
            L("ironjaw", new Look { size = 1.15f, width = 1.25f, bulky = true, skin = C("5a7a50"), main = C("6a6a72"), accent = C("a0a0a8"), pants = C("3a4038"), hair = C("3a4a30"), face = FaceKind.Croc, weapon = Weapon.Claws, offhand = Weapon.Claws, tail = true });
            L("basalt", new Look { size = 1.25f, width = 1.35f, bulky = true, skin = C("4a4648"), main = C("38343a"), accent = C("e06030"), pants = C("2a282c"), hair = C("2a282c"), face = FaceKind.Golem, gear = Gear.Spikes, weapon = Weapon.Fists, offhand = Weapon.Shield, glow = C("ff7040") });
            L("varga", new Look { skin = skinD, main = C("8a2a2a"), accent = C("c0c0c0"), pants = C("3a2220"), hair = C("d04020"), longHair = true, gear = Gear.Mohawk, weapon = Weapon.Axe, offhand = Weapon.Axe });
            L("rook", new Look { skin = skinC, main = C("7a5a34"), accent = C("e0d0b0"), pants = C("4a3820"), hair = C("1a1410"), gear = Gear.Bandana, weapon = Weapon.Spear });
            L("vesper", new Look { skin = C("e8c8d0"), main = C("6a2040"), accent = C("e080a0"), pants = C("3a1022"), hair = C("2a0a18"), longHair = true, gear = Gear.Crown, weapon = Weapon.Dagger, offhand = Weapon.Dagger, cape = true, capeCol = C("4a1028"), glow = C("ff80b0") });
            L("quill", new Look { size = 0.95f, skin = C("8a7a5a"), main = C("4a6a6a"), accent = C("e0d8c0"), pants = C("2e4040"), hair = C("3a3020"), face = FaceKind.Snout, gear = Gear.Spikes, backSpikes = true, weapon = Weapon.Claws, offhand = Weapon.Claws });
            L("cinder", new Look { skin = skinB, main = C("e07020"), accent = C("3a3a3a"), pants = C("4a2a18"), hair = C("2a1a10"), gear = Gear.Goggles, weapon = Weapon.FlareGun, glow = C("ff9030") });
            L("lark", new Look { skin = C("c8c080"), main = C("a0b050"), accent = C("f0e080"), pants = C("5a6030"), hair = C("f0e080"), face = FaceKind.Beak, gear = Gear.Crest, weapon = Weapon.Bow, tail = true });
            L("solenne", new Look { skin = skinA, main = C("f0d070"), accent = C("ffffff"), pants = C("b09040"), hair = C("f8f0c0"), longHair = true, gear = Gear.Crown, robe = true, weapon = Weapon.Orb, glow = C("fff080") });
            L("hex", new Look { skin = C("b0a0c0"), main = C("4a2a6a"), accent = C("70e0a0"), pants = C("2a1a3a"), hair = C("1a1028"), face = FaceKind.Shadow, gear = Gear.Hood, robe = true, weapon = Weapon.Orb, cape = true, capeCol = C("2a1040"), glow = C("80ffa0") });
            L("cairn", new Look { size = 1.15f, width = 1.2f, bulky = true, skin = C("9a948a"), main = C("6a6a5a"), accent = C("b0a080"), pants = C("4a4a40"), hair = C("dcdcd0"), beard = true, robe = true, gear = Gear.Hood, weapon = Weapon.Staff, glow = C("e0e0c0") });
            L("fen", new Look { size = 0.95f, head = 1.15f, skin = C("6ab070"), main = C("3a7a6a"), accent = C("e0f0a0"), pants = C("2a4a40"), hair = C("4a8a50"), face = FaceKind.Frog, gear = Gear.LeafCrown, weapon = Weapon.Staff, glow = C("a0ffc0") });
        }

        static void L(string id, Look l) => looks[id] = l;
        public static void SetLook(string id, Look l) => looks[id] = l;

        /// <summary>A new champion's look: a template of the same role, recoloured and re-dressed.</summary>
        public static void Recolor(ChampDef c, ChampDef template, System.Random r)
        {
            var src = LookOf(template);
            var l = (Look)typeof(Look).GetMethod("MemberwiseClone", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(src, null);
            float h = (float)r.NextDouble();
            l.main = Color.HSVToRGB(h, 0.55f, 0.75f);
            l.accent = Color.HSVToRGB((h + 0.45f) % 1f, 0.5f, 0.95f);
            l.pants = Color.HSVToRGB(h, 0.4f, 0.35f);
            l.hair = Color.HSVToRGB((float)r.NextDouble(), 0.5f, 0.4f + (float)r.NextDouble() * 0.5f);
            l.glow = Color.HSVToRGB((h + 0.5f) % 1f, 0.6f, 1f);
            if (l.cape) l.capeCol = l.main * 0.7f;
            var gears = (Gear[])System.Enum.GetValues(typeof(Gear));
            if (r.NextDouble() < 0.6) l.gear = gears[r.Next(gears.Length)];
            l.longHair = r.NextDouble() < 0.4;
            l.size *= 0.95f + (float)r.NextDouble() * 0.1f;
            looks[c.id] = l;
        }

        /// <summary>Drop cached sprites for champion indexes at or above n (a new career resets the roster).</summary>
        public static void ForgetFrom(int n)
        {
            var dead = new List<int>();
            foreach (var k in cache.Keys) if (k >= n) dead.Add(k);
            foreach (var k in dead) cache.Remove(k);
        }

        public static Look LookOf(ChampDef c)
        {
            if (looks.TryGetValue(c.id, out var l)) return l;
            var g = new Look { skin = C("e0b890"), main = c.color, accent = Color.white, pants = c.color * 0.5f, hair = C("3a2a20") };
            looks[c.id] = g;
            return g;
        }

        // ================================================================ PAINTER
        public struct Shape
        {
            public Func<Vector2, float> sdf;
            public Rect bounds;
            public Color col;
            public float shade;
            public bool outline, glow;
        }

        /// <summary>Collects shapes in part space (joint at the origin) and bakes them into a sprite.</summary>
        public class Part
        {
            readonly List<Shape> shapes = new List<Shape>();

            Part Add(Func<Vector2, float> sdf, Rect b, Color col, float shade, bool outline, bool glow = false)
            {
                shapes.Add(new Shape { sdf = sdf, bounds = b, col = col, shade = shade, outline = outline, glow = glow });
                return this;
            }

            public Part Circle(Vector2 c, float r, Color col, float shade = 0.3f, bool outline = true) =>
                Add(p => (p - c).magnitude - r, new Rect(c.x - r, c.y - r, 2 * r, 2 * r), col, shade, outline);

            public Part Ellipse(Vector2 c, Vector2 rad, Color col, float shade = 0.3f, bool outline = true) =>
                Add(p => { var q = new Vector2((p.x - c.x) / rad.x, (p.y - c.y) / rad.y); return (q.magnitude - 1f) * Mathf.Min(rad.x, rad.y); },
                    new Rect(c.x - rad.x, c.y - rad.y, 2 * rad.x, 2 * rad.y), col, shade, outline);

            public Part Ring(Vector2 c, Vector2 rad, float t, Color col, bool glow = false) =>
                Add(p => { var q = new Vector2((p.x - c.x) / rad.x, (p.y - c.y) / rad.y); return Mathf.Abs((q.magnitude - 1f) * Mathf.Min(rad.x, rad.y)) - t; },
                    new Rect(c.x - rad.x - t, c.y - rad.y - t, 2 * (rad.x + t), 2 * (rad.y + t)), col, 0f, false, glow);

            public Part Box(Vector2 c, Vector2 half, float round, Color col, float angle = 0f, float shade = 0.3f, bool outline = true)
            {
                float a = -angle * Mathf.Deg2Rad, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                float ext = half.magnitude;
                return Add(p =>
                {
                    var d0 = p - c;
                    var q = new Vector2(Mathf.Abs(d0.x * cs - d0.y * sn), Mathf.Abs(d0.x * sn + d0.y * cs));
                    var d = q - half + new Vector2(round, round);
                    return new Vector2(Mathf.Max(d.x, 0), Mathf.Max(d.y, 0)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0) - round;
                }, new Rect(c.x - ext, c.y - ext, 2 * ext, 2 * ext), col, shade, outline);
            }

            public Part Capsule(Vector2 a, Vector2 b, float r, Color col, float shade = 0.3f, bool outline = true) =>
                Add(p =>
                {
                    var pa = p - a; var ba = b - a;
                    float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-6f, Vector2.Dot(ba, ba)));
                    return (pa - ba * h).magnitude - r;
                }, Rect.MinMaxRect(Mathf.Min(a.x, b.x) - r, Mathf.Min(a.y, b.y) - r, Mathf.Max(a.x, b.x) + r, Mathf.Max(a.y, b.y) + r), col, shade, outline);

            public Part Tri(Vector2 a, Vector2 b, Vector2 c, Color col, float shade = 0.2f, bool outline = true) =>
                Add(p => SdTri(p, a, b, c), Rect.MinMaxRect(Mathf.Min(a.x, Mathf.Min(b.x, c.x)), Mathf.Min(a.y, Mathf.Min(b.y, c.y)), Mathf.Max(a.x, Mathf.Max(b.x, c.x)), Mathf.Max(a.y, Mathf.Max(b.y, c.y))), col, shade, outline);

            public Part Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color col, float shade = 0.2f, bool outline = true) =>
                Tri(a, b, c, col, shade, outline).Tri(a, c, d, col, shade, outline);

            /// <summary>Small details drawn on top without an outline (eyes, stripes, glints).</summary>
            public Part Dot(Vector2 c, float r, Color col) => Circle(c, r, col, 0f, false);
            public Part Line(Vector2 a, Vector2 b, float r, Color col) => Capsule(a, b, r, col, 0f, false);

            static float SdTri(Vector2 p, Vector2 p0, Vector2 p1, Vector2 p2)
            {
                Vector2 e0 = p1 - p0, e1 = p2 - p1, e2 = p0 - p2;
                Vector2 v0 = p - p0, v1 = p - p1, v2 = p - p2;
                Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
                Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
                Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
                float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
                Vector2 d = Vector2.Min(Vector2.Min(new Vector2(pq0.sqrMagnitude, s * (v0.x * e0.y - v0.y * e0.x)),
                                                    new Vector2(pq1.sqrMagnitude, s * (v1.x * e1.y - v1.y * e1.x))),
                                                    new Vector2(pq2.sqrMagnitude, s * (v2.x * e2.y - v2.y * e2.x)));
                return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
            }

            public Sprite Bake(float outlineW = 0.03f)
            {
                if (shapes.Count == 0) return null;
                Rect b = shapes[0].bounds;
                foreach (var s in shapes) b = Rect.MinMaxRect(Mathf.Min(b.xMin, s.bounds.xMin), Mathf.Min(b.yMin, s.bounds.yMin), Mathf.Max(b.xMax, s.bounds.xMax), Mathf.Max(b.yMax, s.bounds.yMax));
                float pad = outlineW + 2f / Ppu;
                b = Rect.MinMaxRect(b.xMin - pad, b.yMin - pad, b.xMax + pad, b.yMax + pad);
                int w = Mathf.Max(2, Mathf.CeilToInt(b.width * Ppu)), h = Mathf.Max(2, Mathf.CeilToInt(b.height * Ppu));
                var px = new Color[w * h];
                // pass 1: one outline round the whole part; pass 2: fills and details in order
                for (int pass = 0; pass < 2; pass++)
                    foreach (var s in shapes)
                    {
                        if (pass == 0 && !s.outline) continue;
                        float grow = pass == 0 ? outlineW : 0f;
                        int x0 = Mathf.Max(0, Mathf.FloorToInt((s.bounds.xMin - b.xMin - grow) * Ppu) - 1), x1 = Mathf.Min(w - 1, Mathf.CeilToInt((s.bounds.xMax - b.xMin + grow) * Ppu) + 1);
                        int y0 = Mathf.Max(0, Mathf.FloorToInt((s.bounds.yMin - b.yMin - grow) * Ppu) - 1), y1 = Mathf.Min(h - 1, Mathf.CeilToInt((s.bounds.yMax - b.yMin + grow) * Ppu) + 1);
                        for (int y = y0; y <= y1; y++)
                            for (int x = x0; x <= x1; x++)
                            {
                                var p = new Vector2(b.xMin + (x + 0.5f) / Ppu, b.yMin + (y + 0.5f) / Ppu);
                                float d = s.sdf(p) - grow;
                                float a = Mathf.Clamp01(0.5f - d * Ppu);
                                if (a <= 0) continue;
                                Color c;
                                if (pass == 0) c = Ink;
                                else
                                {
                                    float t = Mathf.InverseLerp(s.bounds.yMin, s.bounds.yMax, p.y);
                                    float lr = Mathf.InverseLerp(s.bounds.xMax, s.bounds.xMin, p.x);
                                    float k = 1f + s.shade * (t - 0.55f) * 0.9f + s.shade * (lr - 0.5f) * 0.25f;
                                    c = new Color(s.col.r * k, s.col.g * k, s.col.b * k, s.col.a);
                                    // a thin rim light on the top edge
                                    if (s.outline && s.shade > 0 && d > -1.6f / Ppu && t > 0.55f) c = Color.Lerp(c, Color.white, 0.18f);
                                }
                                a *= c.a;
                                ref Color dst = ref px[y * w + x];
                                float oa = a + dst.a * (1 - a);
                                if (oa > 0)
                                {
                                    dst.r = (c.r * a + dst.r * dst.a * (1 - a)) / oa;
                                    dst.g = (c.g * a + dst.g * dst.a * (1 - a)) / oa;
                                    dst.b = (c.b * a + dst.b * dst.a * (1 - a)) / oa;
                                }
                                dst.a = oa;
                            }
                    }
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                tex.SetPixels(px);
                tex.Apply(false, false);   // stays readable: portraits are composed from these
                return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(-b.xMin / b.width, -b.yMin / b.height), Ppu);
            }
        }

        // ================================================================ PARTS
        public static ChampSprites Get(ChampDef c)
        {
            if (cache.TryGetValue(c.index, out var cs)) return cs;
            cs = Build(c);
            cache[c.index] = cs;
            return cs;
        }

        public static Sprite Portrait(ChampDef c) => Get(c).portrait;

        /// <summary>Paint everything up front (call once at boot; ~a second on a phone).</summary>
        public static void WarmAll()
        {
            foreach (var c in Champions.All) Get(c);
        }

        static Color Dark(Color c, float k = 0.7f) => new Color(c.r * k, c.g * k, c.b * k, c.a);

        static readonly Dictionary<string, ChampSprites> keyed = new Dictionary<string, ChampSprites>();

        /// <summary>Sprites for any biped look (minions, golem-type monsters), cached by name.</summary>
        public static ChampSprites GetLook(string key, Look look)
        {
            if (keyed.TryGetValue(key, out var cs)) return cs;
            cs = BuildLook(look);
            keyed[key] = cs;
            return cs;
        }

        static ChampSprites Build(ChampDef c) => BuildLook(LookOf(c));

        static ChampSprites BuildLook(Look L)
        {
            var s = new ChampSprites { look = L };
            float w = L.width;
            float armR = L.bulky ? 0.105f : 0.085f;
            s.shoulderB = new Vector2(-0.19f * w, 1.17f);
            s.shoulderF = new Vector2(0.16f * w, 1.17f);
            s.hand = new Vector2(0, -0.46f);

            // ---- legs (pivot = hip)
            Sprite Leg(bool front)
            {
                var p = new Part();
                Color pc = front ? L.pants : Dark(L.pants, 0.82f);
                p.Capsule(Vector2.zero, new Vector2(0, -0.5f), L.bulky ? 0.13f : 0.11f, pc);
                p.Box(new Vector2(0.05f, -0.58f), new Vector2(0.14f, 0.07f), 0.05f, Dark(L.accent, front ? 0.55f : 0.45f));
                return p.Bake();
            }
            s.legBack = Leg(false);
            s.legFront = Leg(true);

            // ---- body (pivot = hips)
            {
                var p = new Part();
                if (L.robe)
                    p.Quad(new Vector2(-0.24f * w, 0.18f), new Vector2(0.24f * w, 0.18f), new Vector2(0.34f * w, -0.5f), new Vector2(-0.34f * w, -0.5f), L.main);
                p.Box(new Vector2(0, 0.3f), new Vector2(0.31f * w, 0.33f), 0.15f, L.main);
                p.Box(new Vector2(0.06f * w, 0.33f), new Vector2(0.09f * w, 0.24f), 0.06f, L.accent, 0, 0.15f, false);   // chest panel
                p.Box(new Vector2(0, 0.03f), new Vector2(0.31f * w, 0.05f), 0.03f, Dark(L.accent, 0.6f), 0, 0.1f, true);  // belt
                p.Dot(new Vector2(0.05f, 0.03f), 0.035f, L.metal);
                if (L.robe) p.Line(new Vector2(0.02f, 0.0f), new Vector2(0.05f, -0.48f), 0.03f, L.accent);
                if (L.backSpikes)
                    for (int i = 0; i < 4; i++)
                    {
                        float y = 0.15f + i * 0.14f;
                        p.Tri(new Vector2(-0.22f * w, y), new Vector2(-0.22f * w, y + 0.12f), new Vector2(-0.5f * w, y + 0.18f), L.accent);
                    }
                s.body = p.Bake();
            }

            // ---- arms (pivot = shoulder)
            Sprite Arm(bool front)
            {
                var p = new Part();
                Color sl = front ? L.main : Dark(L.main, 0.8f);
                p.Capsule(Vector2.zero, new Vector2(0, -0.38f), armR, sl);
                p.Circle(new Vector2(0, -0.46f), armR * 0.95f, front ? L.skin : Dark(L.skin, 0.85f));
                if (L.bulky) p.Box(new Vector2(0, -0.02f), new Vector2(armR * 1.25f, 0.09f), 0.05f, L.accent, 0, 0.3f);   // pauldron
                return p.Bake();
            }
            s.armBack = Arm(false);
            s.armFront = Arm(true);

            // ---- head (pivot = neck)
            s.head = Head(L);

            // ---- cape (pivot = neck), tail (pivot = lower back)
            if (L.cape)
            {
                var p = new Part();
                p.Quad(new Vector2(-0.08f, 0.02f), new Vector2(0.12f, 0.02f), new Vector2(0.04f, -0.82f), new Vector2(-0.4f, -0.78f), L.capeCol);
                s.cape = p.Bake();
            }
            if (L.tail)
            {
                var p = new Part();
                bool croc = L.face == FaceKind.Croc;
                if (croc) { p.Capsule(Vector2.zero, new Vector2(-0.35f, -0.35f), 0.13f, L.skin); p.Capsule(new Vector2(-0.35f, -0.35f), new Vector2(-0.72f, -0.5f), 0.08f, L.skin); }
                else { p.Tri(new Vector2(0, 0.05f), new Vector2(0, -0.08f), new Vector2(-0.55f, -0.2f), L.accent); p.Tri(new Vector2(0, 0), new Vector2(0, -0.12f), new Vector2(-0.48f, -0.38f), L.main); }
                s.tail = p.Bake();
            }

            // ---- weapons
            s.weapon = WeaponSprite(L.weapon, L, out s.glowTip, out s.upright, out s.hold);
            if (L.offhand != Weapon.None) s.offhand = WeaponSprite(L.offhand, L, out _, out _, out _);

            s.portrait = BuildPortrait(s);
            return s;
        }

        static Sprite Head(Look L)
        {
            var p = new Part();
            float hs = L.head * (L.bulky ? 0.95f : 1f);
            float r = 0.25f * hs;
            var c = new Vector2(0.03f, 0.27f * hs);
            Color eye = new Color(0.08f, 0.07f, 0.1f);

            // things behind the head
            if (L.longHair) p.Ellipse(c + new Vector2(-0.1f, -0.1f), new Vector2(r * 0.9f, r * 1.25f), L.hair);
            if (L.gear == Gear.Hood) p.Circle(c + new Vector2(-0.02f, 0.02f), r * 1.3f, L.main);
            if (L.gear == Gear.Spikes)
                for (int i = 0; i < 5; i++)
                {
                    float a = (100 + i * 28) * Mathf.Deg2Rad;
                    var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    p.Tri(c + d * r * 0.6f + new Vector2(-d.y, d.x) * 0.06f, c + d * r * 0.6f - new Vector2(-d.y, d.x) * 0.06f, c + d * r * 1.75f, L.accent);
                }
            if (L.gear == Gear.Horns || L.gear == Gear.HornHelmet)
            {
                p.Tri(c + new Vector2(-0.08f, r * 0.7f), c + new Vector2(0.06f, r * 0.75f), c + new Vector2(-0.22f, r * 1.75f), C("e8dcc0"));
                p.Tri(c + new Vector2(0.06f, r * 0.75f), c + new Vector2(0.18f, r * 0.6f), c + new Vector2(0.32f, r * 1.6f), C("e8dcc0"));
            }
            if (L.gear == Gear.Ears)
                p.Tri(c + new Vector2(-0.1f, 0.1f), c + new Vector2(-0.02f, 0.18f), c + new Vector2(-0.38f, 0.3f), L.skin);

            // the head itself
            switch (L.face)
            {
                case FaceKind.Croc:
                    p.Ellipse(c + new Vector2(0.06f, 0), new Vector2(r * 1.25f, r * 0.85f), L.skin);
                    p.Ellipse(c + new Vector2(0.24f, -0.06f), new Vector2(r * 0.95f, r * 0.42f), L.skin);
                    for (int i = 0; i < 4; i++) p.Tri(c + new Vector2(0.12f + i * 0.06f, -0.08f), c + new Vector2(0.15f + i * 0.06f, -0.08f), c + new Vector2(0.135f + i * 0.06f, -0.14f), Color.white, 0f, false);
                    p.Circle(c + new Vector2(0.06f, r * 0.55f), 0.07f, L.skin);
                    p.Dot(c + new Vector2(0.08f, r * 0.58f), 0.03f, C("f0d040"));
                    break;
                case FaceKind.Golem:
                    p.Box(c, new Vector2(r * 1.05f, r * 0.95f), 0.08f, L.skin);
                    p.Line(c + new Vector2(0.03f, 0.04f), c + new Vector2(0.18f, 0.04f), 0.025f, L.glow);
                    p.Dot(c + new Vector2(0.17f, 0.04f), 0.045f, L.glow);
                    p.Dot(c + new Vector2(0.05f, 0.04f), 0.045f, L.glow);
                    break;
                case FaceKind.Frog:
                    p.Ellipse(c + new Vector2(0.03f, -0.03f), new Vector2(r * 1.25f, r * 0.85f), L.skin);
                    p.Circle(c + new Vector2(0.14f, r * 0.55f), 0.09f, L.skin);
                    p.Circle(c + new Vector2(-0.04f, r * 0.55f), 0.09f, L.skin);
                    p.Dot(c + new Vector2(0.16f, r * 0.58f), 0.045f, eye);
                    p.Dot(c + new Vector2(-0.02f, r * 0.58f), 0.045f, eye);
                    p.Line(c + new Vector2(0.02f, -0.1f), c + new Vector2(0.26f, -0.06f), 0.015f, Dark(L.skin, 0.5f));
                    break;
                default:
                    p.Circle(c, r, L.skin);
                    break;
            }
            if (L.gear == Gear.Hood) p.Circle(c + new Vector2(0.07f, -0.02f), r * 0.82f, L.face == FaceKind.Shadow ? C("120e18") : L.skin, 0.2f, false);

            // face
            switch (L.face)
            {
                case FaceKind.Human:
                case FaceKind.Orc:
                    p.Dot(c + new Vector2(0.15f, 0.03f), 0.033f, eye);
                    p.Dot(c + new Vector2(0.04f, 0.03f), 0.033f, eye);
                    p.Line(c + new Vector2(0.03f, 0.09f), c + new Vector2(0.18f, 0.1f), 0.012f, Dark(L.hair, 0.8f));
                    p.Line(c + new Vector2(0.08f, -0.1f), c + new Vector2(0.17f, -0.09f), 0.012f, Dark(L.skin, 0.55f));
                    if (L.face == FaceKind.Orc)
                    {
                        p.Tri(c + new Vector2(0.09f, -0.12f), c + new Vector2(0.13f, -0.12f), c + new Vector2(0.1f, -0.01f), Color.white, 0f, false);
                        p.Tri(c + new Vector2(0.18f, -0.12f), c + new Vector2(0.22f, -0.12f), c + new Vector2(0.2f, -0.02f), Color.white, 0f, false);
                    }
                    break;
                case FaceKind.Beak:
                    p.Tri(c + new Vector2(0.17f, 0.06f), c + new Vector2(0.17f, -0.08f), c + new Vector2(0.42f, -0.04f), L.accent);
                    p.Dot(c + new Vector2(0.1f, 0.06f), 0.04f, eye);
                    p.Dot(c + new Vector2(0.115f, 0.075f), 0.012f, Color.white);
                    break;
                case FaceKind.Snout:
                    p.Ellipse(c + new Vector2(0.2f, -0.06f), new Vector2(0.11f, 0.08f), Color.Lerp(L.skin, Color.white, 0.25f));
                    p.Dot(c + new Vector2(0.29f, -0.04f), 0.03f, eye);
                    p.Dot(c + new Vector2(0.1f, 0.06f), 0.04f, eye);
                    p.Dot(c + new Vector2(0.115f, 0.075f), 0.013f, Color.white);
                    break;
                case FaceKind.Mask:
                    p.Box(c + new Vector2(0.08f, -0.05f), new Vector2(r * 0.85f, r * 0.42f), 0.05f, L.accent == Color.white ? C("303030") : Dark(L.main, 0.6f), 0, 0.1f, false);
                    p.Line(c + new Vector2(0.02f, 0.04f), c + new Vector2(0.2f, 0.05f), 0.022f, L.glow);
                    break;
                case FaceKind.Shadow:
                    p.Dot(c + new Vector2(0.17f, 0.0f), 0.032f, L.glow);
                    p.Dot(c + new Vector2(0.06f, 0.0f), 0.032f, L.glow);
                    break;
            }
            if (L.beard) p.Ellipse(c + new Vector2(0.09f, -r * 0.75f), new Vector2(r * 0.7f, r * 0.45f), L.hair, 0.2f);

            // headgear on top
            switch (L.gear)
            {
                case Gear.Helmet:
                case Gear.PlumeHelmet:
                case Gear.HornHelmet:
                    if (L.gear == Gear.PlumeHelmet) p.Ellipse(c + new Vector2(-0.12f, r * 1.1f), new Vector2(0.18f, 0.08f), L.accent);
                    p.Ellipse(c + new Vector2(0, r * 0.35f), new Vector2(r * 1.08f, r * 0.75f), L.metal);
                    p.Box(c + new Vector2(0.12f, -0.02f), new Vector2(0.03f, r * 0.6f), 0.02f, L.metal);
                    break;
                case Gear.WideHat:
                    p.Box(c + new Vector2(0, r * 0.62f), new Vector2(r * 1.7f, 0.04f), 0.03f, L.accent);
                    p.Box(c + new Vector2(-0.01f, r * 0.95f), new Vector2(r * 0.85f, r * 0.42f), 0.08f, L.accent);
                    break;
                case Gear.WitchHat:
                    p.Ellipse(c + new Vector2(0, r * 0.62f), new Vector2(r * 1.6f, 0.06f), L.main);
                    p.Tri(c + new Vector2(-r * 0.8f, r * 0.62f), c + new Vector2(r * 0.8f, r * 0.62f), c + new Vector2(-r * 0.9f, r * 2.6f), L.main);
                    p.Line(c + new Vector2(-r * 0.7f, r * 0.8f), c + new Vector2(r * 0.7f, r * 0.8f), 0.025f, L.accent);
                    break;
                case Gear.Crown:
                    p.Quad(c + new Vector2(-r * 0.6f, r * 0.75f), c + new Vector2(r * 0.6f, r * 0.75f), c + new Vector2(r * 0.65f, r * 1.05f), c + new Vector2(-r * 0.65f, r * 1.05f), C("f0c040"));
                    for (int i = 0; i < 3; i++) p.Tri(c + new Vector2(-r * 0.6f + i * r * 0.6f, r * 1.0f), c + new Vector2(-r * 0.2f + i * r * 0.6f, r * 1.0f), c + new Vector2(-r * 0.4f + i * r * 0.6f, r * 1.35f), C("f0c040"));
                    p.Dot(c + new Vector2(0, r * 0.9f), 0.03f, L.glow);
                    break;
                case Gear.Halo:
                    p.Ring(c + new Vector2(0, r * 1.35f), new Vector2(r * 0.85f, r * 0.25f), 0.025f, L.glow, true);
                    break;
                case Gear.Cap:
                    p.Ellipse(c + new Vector2(-0.02f, r * 0.55f), new Vector2(r * 1.02f, r * 0.55f), L.accent);
                    p.Box(c + new Vector2(r * 0.85f, r * 0.42f), new Vector2(r * 0.45f, 0.03f), 0.02f, Dark(L.accent, 0.6f));
                    break;
                case Gear.Bandana:
                    p.Box(c + new Vector2(0, r * 0.45f), new Vector2(r * 1.02f, 0.05f), 0.03f, C("c03030"));
                    p.Tri(c + new Vector2(-r, r * 0.45f), c + new Vector2(-r, r * 0.3f), c + new Vector2(-r * 1.6f, r * 0.1f), C("c03030"));
                    break;
                case Gear.Crest:
                    for (int i = 0; i < 3; i++) p.Tri(c + new Vector2(-0.04f - i * 0.06f, r * 0.85f), c + new Vector2(0.04f - i * 0.06f, r * 0.9f), c + new Vector2(-0.18f - i * 0.1f, r * 1.7f - i * 0.05f), L.hair);
                    break;
                case Gear.Moss:
                    p.Ellipse(c + new Vector2(-0.04f, r * 0.85f), new Vector2(r * 0.8f, r * 0.3f), L.accent);
                    p.Dot(c + new Vector2(0.1f, r * 0.95f), 0.04f, Color.Lerp(L.accent, Color.white, 0.3f));
                    break;
                case Gear.Goggles:
                    p.Line(c + new Vector2(-r, r * 0.42f), c + new Vector2(r, r * 0.42f), 0.03f, C("3a2a1a"));
                    p.Circle(c + new Vector2(0.06f, r * 0.45f), 0.07f, C("a0d8f0"));
                    p.Circle(c + new Vector2(0.19f, r * 0.42f), 0.065f, C("a0d8f0"));
                    break;
                case Gear.LeafCrown:
                    for (int i = 0; i < 4; i++) p.Ellipse(c + new Vector2(-0.12f + i * 0.08f, r * 0.95f + (i % 2) * 0.03f), new Vector2(0.07f, 0.035f), C("70c050"));
                    break;
                case Gear.Mohawk:
                    for (int i = 0; i < 4; i++) p.Tri(c + new Vector2(-0.12f + i * 0.07f, r * 0.8f), c + new Vector2(-0.04f + i * 0.07f, r * 0.85f), c + new Vector2(-0.14f + i * 0.07f, r * 1.55f), L.hair);
                    break;
                case Gear.None:
                case Gear.Ears:
                    if (L.face == FaceKind.Human || L.face == FaceKind.Orc)
                        p.Ellipse(c + new Vector2(-0.03f, r * 0.55f), new Vector2(r * 1.02f, r * 0.55f), L.hair);   // short hair cap
                    break;
            }
            return p.Bake();
        }

        static Sprite WeaponSprite(Weapon wpn, Look L, out Vector2 tip, out bool upright, out float hold)
        {
            var p = new Part();
            tip = Vector2.zero; upright = false; hold = -35f;
            Color wood = C("7a5230"), steel = L.metal, dark = C("2a2a30");
            switch (wpn)
            {
                case Weapon.None:
                case Weapon.Fists:
                    return null;
                case Weapon.Sword:
                    p.Capsule(new Vector2(0, -0.08f), new Vector2(0, 0.06f), 0.035f, wood);
                    p.Box(new Vector2(0, 0.09f), new Vector2(0.11f, 0.025f), 0.01f, L.accent);
                    p.Box(new Vector2(0, 0.37f), new Vector2(0.045f, 0.27f), 0.01f, steel, 0, 0.5f);
                    p.Tri(new Vector2(-0.045f, 0.63f), new Vector2(0.045f, 0.63f), new Vector2(0, 0.74f), steel);
                    break;
                case Weapon.Greatsword:
                    p.Capsule(new Vector2(0, -0.14f), new Vector2(0, 0.08f), 0.04f, wood);
                    p.Box(new Vector2(0, 0.11f), new Vector2(0.15f, 0.03f), 0.01f, L.accent);
                    p.Box(new Vector2(0, 0.55f), new Vector2(0.075f, 0.42f), 0.02f, steel, 0, 0.5f);
                    p.Tri(new Vector2(-0.075f, 0.96f), new Vector2(0.075f, 0.96f), new Vector2(0, 1.1f), steel);
                    p.Line(new Vector2(0, 0.18f), new Vector2(0, 0.9f), 0.012f, Dark(steel, 0.75f));
                    break;
                case Weapon.Hammer:
                    p.Capsule(new Vector2(0, -0.1f), new Vector2(0, 0.6f), 0.035f, wood);
                    p.Box(new Vector2(0, 0.66f), new Vector2(0.17f, 0.11f), 0.03f, steel, 0, 0.4f);
                    p.Box(new Vector2(0, 0.66f), new Vector2(0.18f, 0.03f), 0.01f, L.accent, 0, 0.1f, false);
                    break;
                case Weapon.Axe:
                    p.Capsule(new Vector2(0, -0.08f), new Vector2(0, 0.55f), 0.03f, wood);
                    p.Quad(new Vector2(0.02f, 0.4f), new Vector2(0.02f, 0.6f), new Vector2(0.24f, 0.7f), new Vector2(0.24f, 0.3f), steel, 0.4f);
                    break;
                case Weapon.Club:
                    p.Capsule(new Vector2(0, -0.06f), new Vector2(0, 0.5f), 0.06f, wood);
                    p.Circle(new Vector2(0, 0.58f), 0.12f, Dark(wood, 0.9f));
                    for (int i = 0; i < 3; i++) p.Tri(new Vector2(0.08f, 0.5f + i * 0.08f), new Vector2(0.08f, 0.56f + i * 0.08f), new Vector2(0.18f, 0.53f + i * 0.08f), C("d8d0c0"));
                    break;
                case Weapon.Spear:
                    p.Capsule(new Vector2(0, -0.35f), new Vector2(0, 0.8f), 0.025f, wood);
                    p.Tri(new Vector2(-0.06f, 0.78f), new Vector2(0.06f, 0.78f), new Vector2(0, 1.02f), steel);
                    p.Ellipse(new Vector2(0, 0.74f), new Vector2(0.04f, 0.03f), C("c03030"));
                    hold = -90f;
                    break;
                case Weapon.Dagger:
                    p.Capsule(new Vector2(0, -0.05f), new Vector2(0, 0.04f), 0.03f, dark);
                    p.Box(new Vector2(0, 0.06f), new Vector2(0.06f, 0.018f), 0.01f, L.accent);
                    p.Tri(new Vector2(-0.035f, 0.07f), new Vector2(0.035f, 0.07f), new Vector2(0, 0.32f), steel);
                    tip = new Vector2(0, 0.25f);
                    break;
                case Weapon.Claws:
                    for (int i = -1; i <= 1; i++) p.Tri(new Vector2(i * 0.045f - 0.02f, 0), new Vector2(i * 0.045f + 0.02f, 0), new Vector2(i * 0.06f, 0.22f), C("e8e4d8"));
                    hold = -60f;
                    break;
                case Weapon.Bow:
                    for (int i = 0; i < 8; i++)
                    {
                        float a0 = Mathf.Lerp(-80, 80, i / 8f) * Mathf.Deg2Rad, a1 = Mathf.Lerp(-80, 80, (i + 1) / 8f) * Mathf.Deg2Rad;
                        p.Capsule(new Vector2(Mathf.Cos(a0) * 0.18f - 0.1f, Mathf.Sin(a0) * 0.5f), new Vector2(Mathf.Cos(a1) * 0.18f - 0.1f, Mathf.Sin(a1) * 0.5f), 0.03f, wood);
                    }
                    p.Line(new Vector2(-0.07f, -0.49f), new Vector2(-0.07f, 0.49f), 0.008f, C("f0f0e0"));
                    upright = true; hold = 0;
                    break;
                case Weapon.Crossbow:
                    p.Box(new Vector2(0.18f, 0), new Vector2(0.24f, 0.04f), 0.02f, wood);
                    p.Capsule(new Vector2(0.34f, -0.18f), new Vector2(0.34f, 0.18f), 0.025f, steel);
                    p.Line(new Vector2(0.3f, -0.17f), new Vector2(0.3f, 0.17f), 0.008f, C("f0f0e0"));
                    p.Box(new Vector2(-0.02f, -0.06f), new Vector2(0.03f, 0.07f), 0.01f, dark);
                    upright = true; hold = 0; tip = new Vector2(0.42f, 0);
                    break;
                case Weapon.Rifle:
                    p.Box(new Vector2(0.28f, 0.02f), new Vector2(0.38f, 0.025f), 0.01f, dark);
                    p.Box(new Vector2(-0.02f, -0.01f), new Vector2(0.12f, 0.05f), 0.03f, wood);
                    p.Box(new Vector2(0.1f, 0.07f), new Vector2(0.06f, 0.025f), 0.01f, steel);
                    upright = true; hold = 0; tip = new Vector2(0.66f, 0.02f);
                    break;
                case Weapon.FlareGun:
                    p.Box(new Vector2(0.14f, 0.02f), new Vector2(0.16f, 0.06f), 0.03f, C("e05020"));
                    p.Box(new Vector2(-0.01f, -0.08f), new Vector2(0.035f, 0.08f), 0.02f, dark);
                    p.Circle(new Vector2(0.3f, 0.02f), 0.05f, dark);
                    upright = true; hold = 0; tip = new Vector2(0.34f, 0.02f);
                    break;
                case Weapon.Staff:
                    p.Capsule(new Vector2(0, -0.55f), new Vector2(0, 0.62f), 0.03f, wood);
                    p.Circle(new Vector2(0, 0.7f), 0.09f, L.glow, 0.2f);
                    p.Tri(new Vector2(-0.08f, 0.6f), new Vector2(-0.02f, 0.62f), new Vector2(-0.1f, 0.78f), wood);
                    p.Tri(new Vector2(0.08f, 0.6f), new Vector2(0.02f, 0.62f), new Vector2(0.1f, 0.78f), wood);
                    upright = true; hold = 0; tip = new Vector2(0, 0.7f);
                    break;
                case Weapon.Orb:
                    p.Circle(new Vector2(0.02f, 0.13f), 0.12f, L.glow, 0.3f);
                    p.Dot(new Vector2(0.06f, 0.18f), 0.03f, Color.white);
                    upright = true; hold = 0; tip = new Vector2(0.02f, 0.13f);
                    break;
                case Weapon.Lantern:
                    p.Line(new Vector2(0, 0), new Vector2(0, -0.12f), 0.012f, dark);
                    p.Box(new Vector2(0, -0.24f), new Vector2(0.09f, 0.12f), 0.04f, L.glow, 0, 0.2f);
                    p.Box(new Vector2(0, -0.12f), new Vector2(0.1f, 0.025f), 0.01f, C("c09030"));
                    p.Box(new Vector2(0, -0.37f), new Vector2(0.1f, 0.025f), 0.01f, C("c09030"));
                    upright = true; hold = 0; tip = new Vector2(0, -0.24f);
                    break;
                case Weapon.Shield:
                    p.Ellipse(new Vector2(0.05f, 0.02f), new Vector2(0.2f, 0.3f), L.accent == Color.white ? L.main : L.accent, 0.4f);
                    p.Ellipse(new Vector2(0.05f, 0.02f), new Vector2(0.13f, 0.21f), L.metal, 0.3f, false);
                    p.Dot(new Vector2(0.05f, 0.02f), 0.05f, L.accent);
                    upright = true; hold = 0;
                    break;
                case Weapon.Anchor:
                    p.Capsule(new Vector2(0, -0.08f), new Vector2(0, 0.6f), 0.04f, dark);
                    p.Ring(new Vector2(0, -0.12f), new Vector2(0.06f, 0.06f), 0.02f, dark);
                    for (int i = 0; i < 6; i++)
                    {
                        float a0 = Mathf.Lerp(200, 340, i / 6f) * Mathf.Deg2Rad, a1 = Mathf.Lerp(200, 340, (i + 1) / 6f) * Mathf.Deg2Rad;
                        p.Capsule(new Vector2(Mathf.Cos(a0) * 0.2f, 0.7f + Mathf.Sin(a0) * -0.12f), new Vector2(Mathf.Cos(a1) * 0.2f, 0.7f + Mathf.Sin(a1) * -0.12f), 0.035f, dark);
                    }
                    p.Box(new Vector2(0, 0.42f), new Vector2(0.14f, 0.025f), 0.01f, dark);
                    break;
                case Weapon.Fan:
                    for (int i = 0; i < 6; i++)
                    {
                        float a = Mathf.Lerp(20, 160, i / 5f) * Mathf.Deg2Rad;
                        p.Tri(new Vector2(-0.02f, 0), new Vector2(0.02f, 0), new Vector2(Mathf.Cos(a) * 0.32f, Mathf.Sin(a) * 0.32f), i % 2 == 0 ? L.accent : L.main, 0.1f);
                    }
                    upright = true; hold = 0; tip = new Vector2(0, 0.2f);
                    break;
            }
            return p.Bake();
        }

        // ================================================================ PORTRAIT
        /// <summary>Head and shoulders, composed on the CPU from the baked parts at rest.</summary>
        static Sprite BuildPortrait(ChampSprites s)
        {
            const int N = 112;
            float x0 = -0.62f, x1 = 0.72f, y0 = 0.7f, y1 = 2.04f;
            var outPx = new Color[N * N];
            void Blit(Sprite sp, Vector2 pivotAt, float angle)
            {
                if (sp == null) return;
                var tex = sp.texture;
                var src = tex.GetPixels();
                int tw = tex.width, th = tex.height;
                Vector2 pv = sp.pivot;          // pixels
                float a = -angle * Mathf.Deg2Rad, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        var p = new Vector2(Mathf.Lerp(x0, x1, (x + 0.5f) / N), Mathf.Lerp(y0, y1, (y + 0.5f) / N)) - pivotAt;
                        var q = new Vector2(p.x * cs - p.y * sn, p.x * sn + p.y * cs);
                        int sx = Mathf.FloorToInt(q.x * Ppu + pv.x), sy = Mathf.FloorToInt(q.y * Ppu + pv.y);
                        if (sx < 0 || sy < 0 || sx >= tw || sy >= th) continue;
                        var c = src[sy * tw + sx];
                        if (c.a <= 0) continue;
                        ref Color d = ref outPx[y * N + x];
                        float oa = c.a + d.a * (1 - c.a);
                        d.r = (c.r * c.a + d.r * d.a * (1 - c.a)) / oa;
                        d.g = (c.g * c.a + d.g * d.a * (1 - c.a)) / oa;
                        d.b = (c.b * c.a + d.b * d.a * (1 - c.a)) / oa;
                        d.a = oa;
                    }
            }
            Vector2 neck = s.bodyAt + (s.neck - s.bodyAt);
            Blit(s.tail, s.tailAt, 0);
            Blit(s.cape, s.neck, 0);
            Blit(s.armBack, s.shoulderB, -8);
            Blit(s.body, s.bodyAt, 0);
            Blit(s.head, neck, 0);
            Blit(s.armFront, s.shoulderF, 12);
            var tex2 = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex2.SetPixels(outPx);
            tex2.Apply(false, true);
            return Sprite.Create(tex2, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
        }
    }
}
