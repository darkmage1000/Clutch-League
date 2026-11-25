using System.Collections.Generic;
using UnityEngine;

namespace ClutchLeague
{
    /// <summary>The picture an ability throws around: what its particles, projectile and icon are made of.</summary>
    public enum Motif
    {
        Spark, Rock, Shard, Flame, Drop, Bubble, Leaf, Petal, Thorn, Quill, Feather, Dagger, Blade, Axe, Spear, Arrow,
        Bullet, Note, Bell, Star, Moon, Sun, Rune, Skull, Fang, Claw, Horn, Shell, Gear, Bolt, Snow, Smoke, Sand, Chain,
        Shield, Wing, Eye, Cross, Heart, Hex, Orb, Plus, Fist, Hoof, Chevron, Hammer, Swirl, Vine, Paw, Bomb, Sword,
        Pincer, Fin, Wisp, Blob, Stone, Hook,
    }

    /// <summary>
    /// Motif drawings in part space (about 0.25 units round the origin). Drawn in white / grey for the effect sprites
    /// (tinted by the ability's colours at spawn) and in the ability's own colours for its icon (AbilityArt).
    /// `W` = main fill, `G` = second tone, `D` = dark details.
    /// </summary>
    public static class Motifs
    {
        static readonly Dictionary<Motif, Sprite> sprites = new Dictionary<Motif, Sprite>();

        /// <summary>Glowing motifs are drawn additive (light); the rest are solid shapes with an outline.</summary>
        public static bool Glows(Motif m) =>
            m == Motif.Spark || m == Motif.Flame || m == Motif.Star || m == Motif.Bolt || m == Motif.Orb || m == Motif.Wisp ||
            m == Motif.Swirl || m == Motif.Chevron || m == Motif.Rune || m == Motif.Sun || m == Motif.Plus || m == Motif.Hex;

        public static Sprite Get(Motif m)
        {
            if (sprites.TryGetValue(m, out var s)) return s;
            var p = new ChampArt.Part();
            bool glow = Glows(m);
            Draw(p, m, Color.white, new Color(0.72f, 0.72f, 0.72f), new Color(0.25f, 0.25f, 0.28f), 1f);
            s = p.Bake(glow ? 0f : 0.025f);
            sprites[m] = s;
            return s;
        }

        static Vector2 V(float x, float y) => new Vector2(x, y);
        static Vector2 Pol(float deg, float r) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)) * r;

        /// <summary>An arc of capsules: thick in the middle (a crescent / blade) when `bulge` > 0.</summary>
        static void Arc(ChampArt.Part p, Vector2 c, float r, float a0, float a1, float th, float bulge, Color col, bool outline = true, int n = 10)
        {
            for (int i = 0; i < n; i++)
            {
                float t0 = i / (float)n, t1 = (i + 1f) / n;
                float w = th + bulge * Mathf.Sin((t0 + t1) * 0.5f * Mathf.PI);
                p.Capsule(c + Pol(Mathf.Lerp(a0, a1, t0), r), c + Pol(Mathf.Lerp(a0, a1, t1), r), w, col, 0.2f, outline);
            }
        }

        public static void Draw(ChampArt.Part p, Motif m, Color W, Color G, Color D, float k)
        {
            switch (m)
            {
                case Motif.Spark:
                    p.Tri(V(-0.05f, 0) * k, V(0.05f, 0) * k, V(0, 0.3f) * k, W, 0, false); p.Tri(V(-0.05f, 0) * k, V(0.05f, 0) * k, V(0, -0.3f) * k, W, 0, false);
                    p.Tri(V(0, -0.05f) * k, V(0, 0.05f) * k, V(0.3f, 0) * k, W, 0, false); p.Tri(V(0, -0.05f) * k, V(0, 0.05f) * k, V(-0.3f, 0) * k, W, 0, false);
                    p.Dot(Vector2.zero, 0.07f * k, W); break;
                case Motif.Rock:
                    p.Quad(V(-0.2f, -0.13f) * k, V(0.17f, -0.16f) * k, V(0.21f, 0.09f) * k, V(-0.09f, 0.18f) * k, W, 0.5f);
                    p.Line(V(-0.05f, 0.05f) * k, V(0.08f, -0.06f) * k, 0.015f * k, D); break;
                case Motif.Shard:
                    p.Quad(V(0, -0.28f) * k, V(0.09f, 0) * k, V(0, 0.28f) * k, V(-0.09f, 0) * k, W, 0.3f);
                    p.Line(V(0, -0.2f) * k, V(0, 0.2f) * k, 0.012f * k, G); break;
                case Motif.Flame:
                    p.Circle(V(0, -0.07f) * k, 0.12f * k, W, 0, false); p.Tri(V(-0.12f, -0.04f) * k, V(0.12f, -0.04f) * k, V(0.02f, 0.3f) * k, W, 0, false);
                    p.Dot(V(0, -0.08f) * k, 0.06f * k, G); break;
                case Motif.Drop:
                    p.Circle(V(0, -0.06f) * k, 0.11f * k, W); p.Tri(V(-0.1f, -0.03f) * k, V(0.1f, -0.03f) * k, V(0, 0.22f) * k, W);
                    p.Dot(V(-0.04f, -0.03f) * k, 0.025f * k, Color.white); break;
                case Motif.Bubble:
                    p.Ring(Vector2.zero, V(0.2f, 0.2f) * k, 0.025f * k, W); p.Circle(Vector2.zero, 0.18f * k, new Color(W.r, W.g, W.b, 0.25f), 0, false);
                    p.Dot(V(-0.07f, 0.08f) * k, 0.04f * k, Color.white); break;
                case Motif.Leaf:
                    p.Ellipse(Vector2.zero, V(0.22f, 0.09f) * k, W); p.Line(V(-0.2f, 0) * k, V(0.18f, 0) * k, 0.012f * k, D);
                    p.Line(V(-0.02f, 0) * k, V(0.06f, 0.06f) * k, 0.008f * k, D); p.Line(V(-0.02f, 0) * k, V(0.06f, -0.06f) * k, 0.008f * k, D); break;
                case Motif.Petal:
                    p.Circle(V(0, -0.05f) * k, 0.12f * k, W); p.Tri(V(-0.115f, -0.02f) * k, V(0.115f, -0.02f) * k, V(0, 0.22f) * k, W);
                    p.Line(V(0, -0.1f) * k, V(0, 0.1f) * k, 0.01f * k, G); break;
                case Motif.Thorn:
                    p.Tri(V(-0.09f, -0.22f) * k, V(0.09f, -0.22f) * k, V(0.05f, 0.26f) * k, W, 0.4f);
                    p.Tri(V(0.02f, -0.04f) * k, V(0.06f, 0.02f) * k, V(0.17f, -0.04f) * k, W, 0.4f); break;
                case Motif.Quill:
                    p.Tri(V(-0.25f, 0.03f) * k, V(-0.25f, -0.03f) * k, V(0.25f, 0) * k, W); p.Line(V(-0.25f, 0) * k, V(-0.1f, 0) * k, 0.022f * k, D); break;
                case Motif.Feather:
                    p.Ellipse(V(0.02f, 0) * k, V(0.2f, 0.065f) * k, W); p.Line(V(-0.24f, 0) * k, V(0.2f, 0) * k, 0.012f * k, G);
                    for (int i = 0; i < 4; i++) p.Line(V(-0.1f + i * 0.08f, 0) * k, V(-0.06f + i * 0.08f, 0.05f) * k, 0.006f * k, G); break;
                case Motif.Dagger:
                    p.Box(V(-0.15f, 0) * k, V(0.07f, 0.03f) * k, 0.02f * k, D); p.Box(V(-0.07f, 0) * k, V(0.018f, 0.075f) * k, 0.01f * k, G);
                    p.Tri(V(-0.05f, 0.04f) * k, V(-0.05f, -0.04f) * k, V(0.27f, 0) * k, W); break;
                case Motif.Blade:
                    Arc(p, V(-0.12f, 0) * k, 0.3f * k, -62, 62, 0.008f * k, 0.05f * k, W); break;
                case Motif.Axe:
                    p.Capsule(V(-0.25f, -0.05f) * k, V(0.18f, 0.05f) * k, 0.022f * k, D);
                    Arc(p, V(0.06f, 0.03f) * k, 0.14f * k, -20, 160, 0.03f * k, 0.05f * k, W, true, 8); break;
                case Motif.Spear:
                    p.Capsule(V(-0.3f, 0) * k, V(0.14f, 0) * k, 0.016f * k, G);
                    p.Quad(V(0.12f, 0) * k, V(0.2f, 0.055f) * k, V(0.32f, 0) * k, V(0.2f, -0.055f) * k, W); p.Dot(V(0.1f, 0) * k, 0.025f * k, D); break;
                case Motif.Arrow:
                    p.Capsule(V(-0.3f, 0) * k, V(0.2f, 0) * k, 0.016f * k, G); p.Tri(V(0.18f, 0.05f) * k, V(0.18f, -0.05f) * k, V(0.32f, 0) * k, W);
                    p.Tri(V(-0.3f, 0) * k, V(-0.2f, 0) * k, V(-0.34f, 0.07f) * k, W); p.Tri(V(-0.3f, 0) * k, V(-0.2f, 0) * k, V(-0.34f, -0.07f) * k, W); break;
                case Motif.Bullet:
                    p.Capsule(V(-0.12f, 0) * k, V(0.1f, 0) * k, 0.055f * k, W); p.Box(V(-0.14f, 0) * k, V(0.05f, 0.058f) * k, 0.01f * k, G); break;
                case Motif.Note:
                    p.Ellipse(V(-0.06f, -0.12f) * k, V(0.085f, 0.065f) * k, W); p.Capsule(V(0.02f, -0.11f) * k, V(0.02f, 0.18f) * k, 0.02f * k, W);
                    p.Tri(V(0.02f, 0.2f) * k, V(0.02f, 0.11f) * k, V(0.14f, 0.08f) * k, W); break;
                case Motif.Bell:
                    p.Quad(V(-0.17f, -0.12f) * k, V(0.17f, -0.12f) * k, V(0.1f, 0.12f) * k, V(-0.1f, 0.12f) * k, W);
                    p.Circle(V(0, 0.12f) * k, 0.1f * k, W); p.Box(V(0, -0.13f) * k, V(0.2f, 0.025f) * k, 0.02f * k, G); p.Dot(V(0, -0.19f) * k, 0.04f * k, D); break;
                case Motif.Star:
                    for (int i = 0; i < 5; i++) { float a = 90 + i * 72; p.Tri(Pol(a + 72, 0.09f * k), Pol(a - 72, 0.09f * k), Pol(a, 0.27f * k), W, 0, false); }
                    p.Circle(Vector2.zero, 0.11f * k, W, 0, false); break;
                case Motif.Moon:
                    Arc(p, V(0.04f, 0) * k, 0.17f * k, 100, 260, 0.02f * k, 0.075f * k, W); break;
                case Motif.Sun:
                    for (int i = 0; i < 8; i++) { float a = i * 45; p.Tri(Pol(a + 12, 0.13f * k), Pol(a - 12, 0.13f * k), Pol(a, 0.28f * k), W, 0, false); }
                    p.Circle(Vector2.zero, 0.14f * k, W, 0, false); p.Dot(Vector2.zero, 0.08f * k, G); break;
                case Motif.Rune:
                    p.Ring(Vector2.zero, V(0.24f, 0.24f) * k, 0.02f * k, W);
                    for (int i = 0; i < 3; i++) p.Capsule(Pol(90 + i * 120, 0.2f * k), Pol(210 + i * 120, 0.2f * k), 0.018f * k, W, 0, false);
                    p.Dot(Vector2.zero, 0.04f * k, W); break;
                case Motif.Skull:
                    p.Circle(V(0, 0.04f) * k, 0.17f * k, W); p.Box(V(0, -0.12f) * k, V(0.1f, 0.06f) * k, 0.03f * k, W);
                    p.Dot(V(-0.065f, 0.03f) * k, 0.05f * k, D); p.Dot(V(0.065f, 0.03f) * k, 0.05f * k, D); p.Tri(V(-0.02f, -0.06f) * k, V(0.02f, -0.06f) * k, V(0, -0.02f) * k, D, 0, false);
                    for (int i = -1; i <= 1; i++) p.Line(V(i * 0.04f, -0.09f) * k, V(i * 0.04f, -0.16f) * k, 0.008f * k, D); break;
                case Motif.Fang:
                    p.Tri(V(-0.18f, 0.12f) * k, V(-0.04f, 0.12f) * k, V(-0.09f, -0.2f) * k, W); p.Tri(V(0.04f, 0.12f) * k, V(0.18f, 0.12f) * k, V(0.09f, -0.2f) * k, W);
                    p.Box(V(0, 0.14f) * k, V(0.22f, 0.035f) * k, 0.03f * k, G); break;
                case Motif.Claw:
                    for (int j = -1; j <= 1; j++) Arc(p, V(-0.3f, j * 0.11f - 0.25f) * k, 0.38f * k, 50, 80, 0.006f * k, 0.03f * k, W, false, 6); break;
                case Motif.Horn:
                    for (int i = 0; i < 7; i++) { float t0 = i / 7f, t1 = (i + 1) / 7f; p.Capsule(Pol(200 - t0 * 120, 0.22f * k) + V(0.05f, -0.05f) * k, Pol(200 - t1 * 120, 0.22f * k) + V(0.05f, -0.05f) * k, (0.07f - t0 * 0.06f) * k, W, 0.3f); }
                    break;
                case Motif.Shell:
                    for (int i = 0; i < 5; i++) p.Tri(V(0, -0.14f) * k, Pol(10 + i * 32, 0.24f * k) + V(0, -0.14f) * k, Pol(10 + (i + 1) * 32, 0.24f * k) + V(0, -0.14f) * k, i % 2 == 0 ? W : G, 0.2f);
                    p.Box(V(0, -0.15f) * k, V(0.06f, 0.03f) * k, 0.02f * k, G); break;
                case Motif.Gear:
                    for (int i = 0; i < 8; i++) p.Box(Pol(i * 45, 0.18f * k), V(0.05f, 0.04f) * k, 0.01f * k, W, i * 45);
                    p.Circle(Vector2.zero, 0.17f * k, W); p.Dot(Vector2.zero, 0.06f * k, D); break;
                case Motif.Bolt:
                    p.Quad(V(0.06f, 0.3f) * k, V(-0.1f, 0.02f) * k, V(-0.02f, 0.02f) * k, V(0.12f, 0.3f) * k, W, 0, false);
                    p.Quad(V(-0.02f, 0.06f) * k, V(0.1f, 0.06f) * k, V(-0.08f, -0.3f) * k, V(-0.1f, -0.3f) * k, W, 0, false); break;
                case Motif.Snow:
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 60; p.Capsule(Vector2.zero, Pol(a, 0.25f * k), 0.018f * k, W, 0, false);
                        p.Capsule(Pol(a, 0.14f * k), Pol(a, 0.14f * k) + Pol(a + 45, 0.07f * k), 0.012f * k, W, 0, false);
                        p.Capsule(Pol(a, 0.14f * k), Pol(a, 0.14f * k) + Pol(a - 45, 0.07f * k), 0.012f * k, W, 0, false);
                    }
                    break;
                case Motif.Smoke:
                    p.Circle(V(-0.08f, -0.02f) * k, 0.12f * k, W, 0.2f, false); p.Circle(V(0.07f, 0.03f) * k, 0.14f * k, W, 0.2f, false); p.Circle(V(0, -0.07f) * k, 0.11f * k, G, 0.2f, false); break;
                case Motif.Sand:
                    p.Dot(V(0, 0) * k, 0.05f * k, W); p.Dot(V(0.12f, 0.06f) * k, 0.035f * k, W); p.Dot(V(-0.1f, 0.09f) * k, 0.03f * k, G);
                    p.Dot(V(-0.08f, -0.1f) * k, 0.04f * k, W); p.Dot(V(0.1f, -0.09f) * k, 0.025f * k, G); break;
                case Motif.Chain:
                    p.Ring(V(-0.09f, 0) * k, V(0.12f, 0.07f) * k, 0.025f * k, W); p.Ring(V(0.09f, 0) * k, V(0.12f, 0.07f) * k, 0.025f * k, G); break;
                case Motif.Shield:
                    p.Quad(V(-0.18f, 0.2f) * k, V(0.18f, 0.2f) * k, V(0.16f, -0.04f) * k, V(-0.16f, -0.04f) * k, W);
                    p.Tri(V(-0.16f, -0.04f) * k, V(0.16f, -0.04f) * k, V(0, -0.26f) * k, W);
                    p.Line(V(0, 0.16f) * k, V(0, -0.18f) * k, 0.02f * k, G); p.Line(V(-0.13f, 0.08f) * k, V(0.13f, 0.08f) * k, 0.02f * k, G); break;
                case Motif.Wing:
                    for (int i = 0; i < 4; i++) p.Ellipse(Pol(100 - i * 22, 0.1f * k) + V(-0.08f, -0.06f) * k, V(0.2f - i * 0.025f, 0.05f) * k, i % 2 == 0 ? W : G);
                    break;
                case Motif.Eye:
                    p.Ellipse(Vector2.zero, V(0.24f, 0.12f) * k, W); p.Circle(Vector2.zero, 0.09f * k, G, 0, false); p.Dot(Vector2.zero, 0.045f * k, D); p.Dot(V(0.03f, 0.03f) * k, 0.02f * k, Color.white); break;
                case Motif.Cross:
                    p.Box(V(0, 0.02f) * k, V(0.05f, 0.25f) * k, 0.02f * k, W); p.Box(V(0, 0.08f) * k, V(0.18f, 0.05f) * k, 0.02f * k, W); p.Dot(V(0, 0.08f) * k, 0.03f * k, G); break;
                case Motif.Heart:
                    p.Circle(V(-0.08f, 0.05f) * k, 0.1f * k, W); p.Circle(V(0.08f, 0.05f) * k, 0.1f * k, W); p.Tri(V(-0.17f, 0.02f) * k, V(0.17f, 0.02f) * k, V(0, -0.2f) * k, W);
                    p.Dot(V(-0.09f, 0.08f) * k, 0.025f * k, Color.white); break;
                case Motif.Hex:
                    for (int i = 0; i < 6; i++) p.Capsule(Pol(i * 60 + 30, 0.22f * k), Pol(i * 60 + 90, 0.22f * k), 0.025f * k, W, 0, false);
                    p.Circle(Vector2.zero, 0.16f * k, new Color(W.r, W.g, W.b, 0.3f), 0, false); break;
                case Motif.Orb:
                    p.Circle(Vector2.zero, 0.16f * k, W, 0, false); p.Dot(V(-0.05f, 0.05f) * k, 0.05f * k, Color.white); break;
                case Motif.Plus:
                    p.Box(Vector2.zero, V(0.16f, 0.05f) * k, 0.025f * k, W, 0, 0, false); p.Box(Vector2.zero, V(0.05f, 0.16f) * k, 0.025f * k, W, 0, 0, false); break;
                case Motif.Fist:
                    p.Box(V(0, -0.02f) * k, V(0.16f, 0.13f) * k, 0.06f * k, W);
                    for (int i = 0; i < 3; i++) p.Line(V(-0.08f + i * 0.08f, 0.1f) * k, V(-0.08f + i * 0.08f, 0.02f) * k, 0.012f * k, D);
                    p.Box(V(-0.17f, -0.03f) * k, V(0.04f, 0.08f) * k, 0.03f * k, G); break;
                case Motif.Hoof:
                    Arc(p, V(0, 0.04f) * k, 0.17f * k, 160, 380, 0.045f * k, 0f, W, true, 11);
                    for (int i = 0; i < 4; i++) p.Dot(Pol(195 + i * 50, 0.17f * k) + V(0, 0.04f) * k, 0.016f * k, D); break;
                case Motif.Chevron:
                    for (int j = 0; j < 2; j++) { float x = -0.08f + j * 0.14f; p.Capsule(V(x - 0.08f, 0.15f) * k, V(x + 0.06f, 0) * k, 0.03f * k, W, 0, false); p.Capsule(V(x + 0.06f, 0) * k, V(x - 0.08f, -0.15f) * k, 0.03f * k, W, 0, false); }
                    break;
                case Motif.Hammer:
                    p.Capsule(V(0, -0.27f) * k, V(0, 0.1f) * k, 0.022f * k, D); p.Box(V(0, 0.14f) * k, V(0.17f, 0.08f) * k, 0.02f * k, W); p.Box(V(0, 0.14f) * k, V(0.03f, 0.085f) * k, 0.01f * k, G); break;
                case Motif.Swirl:
                    for (int i = 0; i < 16; i++) { float t0 = i / 16f, t1 = (i + 1) / 16f; p.Capsule(Pol(t0 * 540, 0.03f + 0.21f * t0) * k, Pol(t1 * 540, 0.03f + 0.21f * t1) * k, (0.01f + 0.022f * t0) * k, W, 0, false); }
                    break;
                case Motif.Vine:
                    for (int i = 0; i < 8; i++) { float t0 = i / 8f, t1 = (i + 1) / 8f; p.Capsule(V(-0.28f + t0 * 0.56f, Mathf.Sin(t0 * 7f) * 0.07f) * k, V(-0.28f + t1 * 0.56f, Mathf.Sin(t1 * 7f) * 0.07f) * k, 0.022f * k, W, 0.2f); }
                    p.Ellipse(V(-0.08f, 0.1f) * k, V(0.06f, 0.03f) * k, G); p.Ellipse(V(0.14f, -0.08f) * k, V(0.06f, 0.03f) * k, G); break;
                case Motif.Paw:
                    p.Ellipse(V(0, -0.07f) * k, V(0.11f, 0.09f) * k, W);
                    for (int i = 0; i < 4; i++) p.Circle(V(-0.12f + i * 0.08f, 0.07f + (i == 1 || i == 2 ? 0.04f : 0)) * k, 0.045f * k, W); break;
                case Motif.Bomb:
                    p.Circle(V(0, -0.03f) * k, 0.18f * k, W, 0.5f); p.Box(V(0.1f, 0.13f) * k, V(0.04f, 0.03f) * k, 0.01f * k, G, -40);
                    p.Line(V(0.13f, 0.16f) * k, V(0.2f, 0.24f) * k, 0.012f * k, D); p.Dot(V(-0.06f, 0.03f) * k, 0.035f * k, Color.white); break;
                case Motif.Sword:
                    p.Quad(V(-0.04f, -0.02f) * k, V(0.04f, -0.02f) * k, V(0.03f, 0.27f) * k, V(-0.03f, 0.27f) * k, W);
                    p.Tri(V(-0.03f, 0.27f) * k, V(0.03f, 0.27f) * k, V(0, 0.32f) * k, W);
                    p.Box(V(0, -0.03f) * k, V(0.12f, 0.022f) * k, 0.01f * k, G); p.Capsule(V(0, -0.05f) * k, V(0, -0.17f) * k, 0.02f * k, D); break;
                case Motif.Pincer:
                    Arc(p, V(0, -0.02f) * k, 0.17f * k, 10, 170, 0.02f * k, 0.05f * k, W, true, 8);
                    Arc(p, V(0.03f, -0.05f) * k, 0.12f * k, 200, 330, 0.02f * k, 0.035f * k, G, true, 6); break;
                case Motif.Fin:
                    p.Tri(V(-0.2f, -0.12f) * k, V(0.18f, -0.12f) * k, V(-0.04f, 0.24f) * k, W, 0.4f); p.Line(V(-0.18f, -0.12f) * k, V(0.18f, -0.12f) * k, 0.015f * k, G); break;
                case Motif.Wisp:
                    p.Circle(V(0, -0.05f) * k, 0.12f * k, W, 0, false); p.Tri(V(-0.11f, -0.02f) * k, V(0.11f, -0.02f) * k, V(-0.08f, 0.28f) * k, W, 0, false);
                    p.Dot(V(-0.04f, -0.04f) * k, 0.025f * k, D); p.Dot(V(0.04f, -0.04f) * k, 0.025f * k, D); break;
                case Motif.Blob:
                    p.Ellipse(Vector2.zero, V(0.18f, 0.14f) * k, W); p.Circle(V(-0.14f, -0.07f) * k, 0.07f * k, W); p.Circle(V(0.13f, 0.08f) * k, 0.05f * k, W);
                    p.Dot(V(0.05f, 0.05f) * k, 0.035f * k, Color.white); break;
                case Motif.Stone:
                    p.Box(V(0, 0) * k, V(0.11f, 0.25f) * k, 0.06f * k, W, 0, 0.4f); p.Line(V(-0.05f, 0.08f) * k, V(0.05f, 0.15f) * k, 0.014f * k, G); p.Line(V(-0.05f, -0.08f) * k, V(0.05f, -0.01f) * k, 0.014f * k, G); break;
                case Motif.Hook:
                    p.Capsule(V(-0.22f, 0) * k, V(0.06f, 0) * k, 0.03f * k, W);
                    Arc(p, V(0.06f, -0.08f) * k, 0.08f * k, 90, -150, 0.026f * k, 0f, W, true, 7);
                    p.Tri(Pol(-150, 0.08f * k) + V(0.06f, -0.08f) * k, Pol(-150, 0.08f * k) + V(0.06f, -0.08f) * k + V(0.02f, 0.08f) * k, Pol(-150, 0.08f * k) + V(0.06f, -0.08f) * k + V(0.07f, 0.02f) * k, W); break;
            }
        }
    }
}
