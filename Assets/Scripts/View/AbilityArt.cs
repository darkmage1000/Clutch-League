using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ClutchLeague
{
    /// <summary>
    /// Ability icons, painted in code like the item icons: a tile in the ability's element colour (Vfx.Of: fire, water,
    /// shadow...) with a glyph for what the ability does (dash arrow, burst, target, cross, shield, lightning chain...).
    /// Ultimates get a gold frame. Cached by ability name.
    /// </summary>
    public static class AbilityArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly Color Ultimate = new Color(1f, 0.78f, 0.25f);

        static Color Dk(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 1f);
        static Color Lt(Color c, float k) => Color.Lerp(c, Color.white, k);

        public static Sprite Icon(AbilityDef ab, bool ult = false)
        {
            if (ab == null) return ItemArt.Empty;
            string key = ab.name + (ult ? "#u" : "");
            if (cache.TryGetValue(key, out var sp)) return sp;
            // the ability's own look: its colour for the tile, its motif in the middle (the same picture its effects use)
            var L = AbilityLooks.Of(ab);
            Color e = L.a;
            var p = new ChampArt.Part();
            p.Box(Vector2.zero, new Vector2(0.4f, 0.4f), 0.09f, ult ? Ultimate : Lt(e, 0.15f), 0, 0f, true);
            p.Box(Vector2.zero, new Vector2(0.35f, 0.35f), 0.065f, Dk(e, 0.3f), 0, 0.5f, false);
            p.Circle(Vector2.zero, 0.25f, new Color(L.b.r, L.b.g, L.b.b, 0.18f), 0f, false);
            Motifs.Draw(p, L.m, Lt(L.b, 0.25f), Lt(e, 0.1f), Dk(e, 0.35f), 1.05f);
            sp = p.Bake(0.02f);
            cache[key] = sp;
            return sp;
        }

        /// <summary>An ability tile for menus (draft, champion card, Champions tab).</summary>
        public static Image Tile(Transform parent, AbilityDef ab, float size, bool ult = false)
        {
            // the painter pads its sprite to the tile's diagonal, so the art overfills the box to make the tile fill it
            var box = U.Box(parent, new Color(0, 0, 0, 0), null, "Ability");
            box.rectTransform.sizeDelta = new Vector2(size, size);
            var img = U.Box(box.transform, Color.white, Icon(ab, ult), "Art");
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.raycastTarget = false;
            const float over = 0.2f;
            img.rectTransform.anchorMin = new Vector2(-over, -over);
            img.rectTransform.anchorMax = new Vector2(1 + over, 1 + over);
            img.rectTransform.offsetMin = img.rectTransform.offsetMax = Vector2.zero;
            return box;
        }

        static Vector2 V(float x, float y) => new Vector2(x, y);

        static void Glyph(ChampArt.Part p, AbilityDef ab, Color c, Color d, Color l)
        {
            switch (ab.kind)
            {
                case AbKind.Dash:
                    p.Line(V(-0.28f, 0.1f), V(-0.12f, 0.1f), 0.018f, d);
                    p.Line(V(-0.3f, -0.1f), V(-0.14f, -0.1f), 0.018f, d);
                    p.Capsule(V(-0.18f, 0f), V(0.08f, 0f), 0.07f, c);
                    p.Tri(V(0.3f, 0f), V(0.04f, 0.17f), V(0.04f, -0.17f), c);
                    break;
                case AbKind.Leap:
                    for (int i = 0; i < 6; i++)
                    {
                        float t = i / 5f, x = -0.27f + t * 0.42f, y = -0.12f + 0.42f * t * (1 - t) * 2f;
                        p.Dot(V(x, y), 0.025f + 0.008f * i, l);
                    }
                    p.Tri(V(0.22f, -0.12f), V(0.08f, 0.08f), V(0.3f, 0.1f), c);
                    p.Box(V(0.05f, -0.24f), V(0.25f, 0.035f), 0.03f, d);
                    p.Line(V(-0.18f, -0.16f), V(-0.24f, -0.06f), 0.015f, l);
                    p.Line(V(0.27f, -0.18f), V(0.33f, -0.1f), 0.015f, l);
                    break;
                case AbKind.Nova:
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4f;
                        var dir = V(Mathf.Cos(a), Mathf.Sin(a));
                        p.Capsule(dir * 0.19f, dir * 0.29f, 0.03f, c);
                    }
                    p.Circle(Vector2.zero, 0.12f, c);
                    p.Dot(V(-0.03f, 0.04f), 0.045f, l);
                    break;
                case AbKind.Shot:
                    p.Tri(V(-0.3f, 0.02f), V(0.06f, 0.11f), V(0.06f, -0.09f), d);
                    p.Circle(V(0.12f, 0.01f), 0.13f, c);
                    p.Dot(V(0.08f, 0.05f), 0.045f, l);
                    if (ab.returns) p.Ring(V(0.0f, 0.01f), V(0.27f, 0.22f), 0.015f, l);
                    break;
                case AbKind.Hook:
                    for (int i = 0; i < 4; i++) p.Ring(V(-0.27f + i * 0.1f, 0.2f - i * 0.04f), V(0.045f, 0.03f), 0.012f, d);
                    p.Capsule(V(0.1f, 0.06f), V(0.1f, -0.16f), 0.04f, c);
                    p.Capsule(V(0.1f, -0.16f), V(-0.04f, -0.24f), 0.04f, c);
                    p.Capsule(V(-0.04f, -0.24f), V(-0.12f, -0.12f), 0.035f, c);
                    p.Tri(V(-0.16f, -0.02f), V(-0.2f, -0.14f), V(-0.07f, -0.11f), c);
                    break;
                case AbKind.Zone:
                    p.Ring(Vector2.zero, V(0.27f, 0.27f), 0.025f, c);
                    p.Ring(Vector2.zero, V(0.15f, 0.15f), 0.022f, ab.linger > 0 ? c : d);
                    p.Dot(Vector2.zero, 0.06f, l);
                    if (ab.trap > 0)
                        for (int i = 0; i < 6; i++)
                        {
                            float a = i * Mathf.PI / 3f + 0.26f;
                            var dir = V(Mathf.Cos(a), Mathf.Sin(a));
                            var side = V(-dir.y, dir.x) * 0.05f;
                            p.Tri(dir * 0.27f + side, dir * 0.27f - side, dir * 0.16f, l);
                        }
                    break;
                case AbKind.Heal:
                    p.Box(Vector2.zero, V(0.08f, 0.26f), 0.04f, c);
                    p.Box(Vector2.zero, V(0.26f, 0.08f), 0.04f, c);
                    p.Dot(V(-0.03f, 0.15f), 0.03f, l);
                    if (ab.global || ab.radius > 0) p.Ring(Vector2.zero, V(0.31f, 0.31f), 0.012f, l);
                    break;
                case AbKind.Shield:
                    p.Box(V(0, 0.1f), V(0.24f, 0.17f), 0.05f, c);
                    p.Tri(V(-0.24f, -0.03f), V(0.24f, -0.03f), V(0, -0.32f), c);
                    p.Box(V(0, 0.0f), V(0.035f, 0.2f), 0.02f, d, 0, 0f, false);
                    if (ab.revive > 0) p.Ring(V(0, 0.32f), V(0.14f, 0.04f), 0.015f, l);
                    break;
                case AbKind.Buff:
                    p.Tri(V(0, 0.32f), V(-0.2f, 0.08f), V(0.2f, 0.08f), c);
                    p.Box(V(0, -0.08f), V(0.08f, 0.18f), 0.03f, c);
                    p.Line(V(-0.26f, -0.26f), V(-0.26f, -0.04f), 0.02f, d);
                    p.Line(V(0.26f, -0.26f), V(0.26f, -0.04f), 0.02f, d);
                    break;
                case AbKind.Haste:
                    for (int i = 0; i < 2; i++)
                    {
                        float x = -0.14f + i * 0.2f;
                        p.Capsule(V(x - 0.1f, 0.2f), V(x + 0.08f, 0f), 0.045f, c);
                        p.Capsule(V(x + 0.08f, 0f), V(x - 0.1f, -0.2f), 0.045f, c);
                    }
                    break;
                case AbKind.Blink:
                    p.Quad(V(0.06f, 0.3f), V(0.13f, 0.06f), V(0.06f, -0.18f), V(-0.01f, 0.06f), c);
                    p.Quad(V(-0.18f, 0.06f), V(0.06f, 0.13f), V(0.3f, 0.06f), V(0.06f, -0.01f), c);
                    p.Dot(V(-0.2f, -0.22f), 0.04f, d);
                    p.Dot(V(-0.27f, -0.12f), 0.025f, d);
                    p.Dot(V(-0.1f, -0.28f), 0.025f, d);
                    break;
                case AbKind.Execute:
                    p.Tri(V(-0.22f, 0.12f), V(0.22f, 0.12f), V(0f, -0.3f), c);
                    p.Box(V(0, 0.2f), V(0.26f, 0.06f), 0.02f, d);
                    p.Line(V(-0.06f, 0.06f), V(0f, -0.16f), 0.015f, l);
                    p.Dot(V(0.15f, -0.22f), 0.035f, new Color(1f, 0.3f, 0.3f));
                    break;
                case AbKind.Tumble:
                    for (int i = 0; i < 6; i++)
                    {
                        float a = Mathf.PI * (0.15f + i * 0.14f);
                        p.Dot(V(Mathf.Cos(a) * 0.22f, Mathf.Sin(a) * 0.22f - 0.05f), 0.03f + i * 0.006f, c);
                    }
                    p.Tri(V(-0.3f, -0.12f), V(-0.12f, -0.06f), V(-0.24f, 0.08f), c);
                    p.Line(V(-0.05f, -0.28f), V(0.3f, -0.28f), 0.018f, d);
                    break;
                case AbKind.Cone:
                {
                    float half = Mathf.Clamp(ab.arc, 20f, 70f) * Mathf.Deg2Rad;
                    var o = V(-0.28f, 0f);
                    p.Tri(o, o + V(Mathf.Cos(half), Mathf.Sin(half)) * 0.58f, o + V(Mathf.Cos(half), -Mathf.Sin(half)) * 0.58f, c);
                    p.Tri(o, o + V(Mathf.Cos(half * 0.5f), Mathf.Sin(half * 0.5f)) * 0.42f, o + V(Mathf.Cos(half * 0.5f), -Mathf.Sin(half * 0.5f)) * 0.42f, l, 0f, false);
                    p.Dot(o, 0.05f, d);
                    break;
                }
                case AbKind.Beam:
                    p.Capsule(V(-0.2f, 0f), V(0.32f, 0f), 0.09f, c);
                    p.Line(V(-0.18f, 0f), V(0.3f, 0f), 0.03f, l);
                    p.Circle(V(-0.24f, 0f), 0.11f, d);
                    p.Dot(V(-0.24f, 0f), 0.05f, l);
                    break;
                case AbKind.Chain:
                {
                    Vector2 a = V(-0.26f, 0.2f), b = V(0.02f, -0.02f), e = V(0.26f, 0.16f), f = V(0.12f, -0.26f);
                    p.Capsule(a, V(-0.06f, 0.14f), 0.025f, c).Capsule(V(-0.06f, 0.14f), b, 0.025f, c);
                    p.Capsule(b, V(0.16f, 0.02f), 0.025f, c).Capsule(V(0.16f, 0.02f), e, 0.025f, c);
                    p.Capsule(b, V(0.0f, -0.14f), 0.022f, c).Capsule(V(0.0f, -0.14f), f, 0.022f, c);
                    foreach (var q in new[] { a, b, e, f }) p.Circle(q, 0.055f, d);
                    break;
                }
                case AbKind.Sweep:
                    p.Capsule(V(-0.24f, -0.24f), V(0.24f, 0.24f), 0.05f, c);
                    p.Line(V(-0.3f, -0.08f), V(0.06f, 0.28f), 0.018f, d);
                    p.Line(V(-0.08f, -0.3f), V(0.28f, 0.06f), 0.018f, d);
                    p.Tri(V(0.32f, 0.32f), V(0.14f, 0.26f), V(0.26f, 0.14f), l);
                    break;
                case AbKind.Global:
                    p.Circle(Vector2.zero, 0.27f, c);
                    p.Ring(Vector2.zero, V(0.12f, 0.27f), 0.015f, d);
                    p.Line(V(-0.26f, 0.08f), V(0.26f, 0.08f), 0.015f, d);
                    p.Line(V(-0.26f, -0.08f), V(0.26f, -0.08f), 0.015f, d);
                    p.Line(V(0f, -0.27f), V(0f, 0.27f), 0.015f, d);
                    p.Dot(V(-0.1f, 0.13f), 0.05f, l);
                    break;
                case AbKind.Stasis:
                    p.Box(V(0, 0.27f), V(0.2f, 0.035f), 0.02f, d);
                    p.Box(V(0, -0.27f), V(0.2f, 0.035f), 0.02f, d);
                    p.Tri(V(-0.16f, 0.23f), V(0.16f, 0.23f), V(0, 0.01f), c);
                    p.Tri(V(-0.16f, -0.23f), V(0.16f, -0.23f), V(0, -0.01f), c);
                    p.Tri(V(-0.08f, -0.22f), V(0.08f, -0.22f), V(0, -0.1f), l, 0f, false);
                    break;
                default:
                    p.Circle(Vector2.zero, 0.2f, c);
                    break;
            }
        }
    }
}
