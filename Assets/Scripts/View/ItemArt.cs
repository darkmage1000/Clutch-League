using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ClutchLeague
{
    /// <summary>
    /// Item icons, painted in code with the champion painter (ChampArt.Part): a dark tile edged in the tier colour
    /// (green / blue / purple) with the item's glyph (sword, bow, tome, orb, heart...) in its own colour.
    /// </summary>
    public static class ItemArt
    {
        static readonly Dictionary<int, Sprite> cache = new Dictionary<int, Sprite>();
        static Sprite empty;

        static Color Dk(Color c, float k = 0.62f) => new Color(c.r * k, c.g * k, c.b * k, 1f);
        static Color Lt(Color c, float k = 0.45f) => Color.Lerp(c, Color.white, k);

        public static Sprite Icon(ItemDef it)
        {
            if (it == null) return Empty;
            if (cache.TryGetValue(it.index, out var sp)) return sp;
            var p = new ChampArt.Part();
            Color tier = Items.TierColor[(int)it.tier];
            p.Box(Vector2.zero, new Vector2(0.4f, 0.4f), 0.08f, tier, 0, 0f, true);
            p.Box(Vector2.zero, new Vector2(0.35f, 0.35f), 0.06f, new Color(0.1f, 0.11f, 0.15f), 0, 0.25f, false);
            Glyph(p, it.glyph, it.color);
            sp = p.Bake(0.02f);
            cache[it.index] = sp;
            return sp;
        }

        public static Sprite Empty
        {
            get
            {
                if (empty != null) return empty;
                var p = new ChampArt.Part();
                p.Box(Vector2.zero, new Vector2(0.4f, 0.4f), 0.08f, new Color(0.25f, 0.27f, 0.33f), 0, 0f, true);
                p.Box(Vector2.zero, new Vector2(0.35f, 0.35f), 0.06f, new Color(0.08f, 0.09f, 0.12f), 0, 0f, false);
                return empty = p.Bake(0.02f);
            }
        }

        /// <summary>An item tile for menus and the match HUD (an empty slot when the item is null).</summary>
        public static Image Tile(Transform parent, ItemDef it, float size)
        {
            var img = U.Box(parent, Color.white, Icon(it), "Item");
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.rectTransform.sizeDelta = new Vector2(size, size);
            return img;
        }

        static void Glyph(ChampArt.Part p, Glyph g, Color c)
        {
            Color d = Dk(c), l = Lt(c), wood = new Color(0.55f, 0.38f, 0.22f), steel = new Color(0.8f, 0.82f, 0.88f);
            switch (g)
            {
                case ClutchLeague.Glyph.Sword:
                    p.Box(new Vector2(0.06f, 0.06f), new Vector2(0.06f, 0.27f), 0.03f, c, -45f);
                    p.Line(new Vector2(-0.05f, -0.05f), new Vector2(0.22f, 0.22f), 0.012f, l);
                    p.Box(new Vector2(-0.15f, -0.15f), new Vector2(0.15f, 0.035f), 0.02f, d, 45f);
                    p.Capsule(new Vector2(-0.18f, -0.18f), new Vector2(-0.29f, -0.29f), 0.04f, wood);
                    p.Circle(new Vector2(-0.31f, -0.31f), 0.05f, d);
                    break;
                case ClutchLeague.Glyph.Dagger:
                    p.Tri(new Vector2(0.28f, 0.28f), new Vector2(-0.02f, 0.1f), new Vector2(0.1f, -0.02f), c);
                    p.Box(new Vector2(-0.04f, -0.04f), new Vector2(0.13f, 0.03f), 0.02f, d, 45f);
                    p.Capsule(new Vector2(-0.07f, -0.07f), new Vector2(-0.22f, -0.22f), 0.04f, wood);
                    break;
                case ClutchLeague.Glyph.Bow:
                    p.Ring(new Vector2(0.06f, 0f), new Vector2(0.22f, 0.34f), 0.035f, c);
                    p.Box(new Vector2(-0.16f, 0f), new Vector2(0.07f, 0.4f), 0f, new Color(0.1f, 0.11f, 0.15f), 0, 0f, false);
                    p.Line(new Vector2(-0.1f, 0.33f), new Vector2(-0.1f, -0.33f), 0.012f, l);
                    p.Line(new Vector2(-0.25f, 0f), new Vector2(0.3f, 0f), 0.018f, wood);
                    p.Tri(new Vector2(0.36f, 0f), new Vector2(0.27f, 0.05f), new Vector2(0.27f, -0.05f), steel);
                    break;
                case ClutchLeague.Glyph.Axe:
                    p.Capsule(new Vector2(-0.25f, -0.28f), new Vector2(0.12f, 0.24f), 0.035f, wood);
                    p.Ellipse(new Vector2(0.12f, 0.17f), new Vector2(0.17f, 0.12f), c);
                    p.Ellipse(new Vector2(0.17f, 0.21f), new Vector2(0.08f, 0.06f), l, 0f, false);
                    break;
                case ClutchLeague.Glyph.Coin:
                    p.Circle(Vector2.zero, 0.3f, c);
                    p.Ring(Vector2.zero, new Vector2(0.22f, 0.22f), 0.02f, d);
                    p.Box(Vector2.zero, new Vector2(0.06f, 0.12f), 0.03f, d, 0, 0f, false);
                    p.Dot(new Vector2(-0.12f, 0.14f), 0.04f, l);
                    break;
                case ClutchLeague.Glyph.Tome:
                    p.Box(new Vector2(0f, 0f), new Vector2(0.24f, 0.3f), 0.04f, c);
                    p.Box(new Vector2(-0.2f, 0f), new Vector2(0.04f, 0.3f), 0.02f, d);
                    p.Box(new Vector2(0.05f, 0.08f), new Vector2(0.11f, 0.1f), 0.03f, l, 0, 0f, false);
                    p.Dot(new Vector2(0.05f, 0.08f), 0.05f, d);
                    break;
                case ClutchLeague.Glyph.Wand:
                    p.Capsule(new Vector2(-0.27f, -0.27f), new Vector2(0.1f, 0.1f), 0.035f, wood);
                    p.Circle(new Vector2(0.17f, 0.17f), 0.12f, c);
                    p.Dot(new Vector2(0.14f, 0.2f), 0.04f, l);
                    break;
                case ClutchLeague.Glyph.Orb:
                    p.Box(new Vector2(0, -0.26f), new Vector2(0.17f, 0.06f), 0.03f, wood);
                    p.Circle(new Vector2(0, 0.04f), 0.25f, c);
                    p.Dot(new Vector2(-0.08f, 0.13f), 0.07f, l);
                    break;
                case ClutchLeague.Glyph.Gem:
                    p.Quad(new Vector2(0, 0.32f), new Vector2(0.24f, 0.05f), new Vector2(0, -0.32f), new Vector2(-0.24f, 0.05f), c);
                    p.Tri(new Vector2(0, 0.32f), new Vector2(-0.24f, 0.05f), new Vector2(0, 0.05f), l, 0f, false);
                    break;
                case ClutchLeague.Glyph.Vest:
                    p.Box(new Vector2(0, -0.04f), new Vector2(0.2f, 0.26f), 0.06f, c);
                    p.Box(new Vector2(-0.2f, 0.16f), new Vector2(0.09f, 0.08f), 0.04f, d);
                    p.Box(new Vector2(0.2f, 0.16f), new Vector2(0.09f, 0.08f), 0.04f, d);
                    p.Circle(new Vector2(0, 0.22f), 0.08f, new Color(0.1f, 0.11f, 0.15f), 0f, false);
                    p.Line(new Vector2(0, 0.12f), new Vector2(0, -0.26f), 0.012f, d);
                    break;
                case ClutchLeague.Glyph.Cloak:
                    p.Tri(new Vector2(0, 0.22f), new Vector2(0.3f, -0.32f), new Vector2(-0.3f, -0.32f), c);
                    p.Circle(new Vector2(0, 0.2f), 0.13f, d);
                    p.Circle(new Vector2(0, 0.18f), 0.07f, new Color(0.1f, 0.11f, 0.15f), 0f, false);
                    break;
                case ClutchLeague.Glyph.Charm:
                    p.Ring(new Vector2(0, 0.18f), new Vector2(0.16f, 0.14f), 0.015f, steel);
                    p.Circle(new Vector2(0, -0.1f), 0.2f, c);
                    p.Dot(new Vector2(-0.06f, -0.04f), 0.06f, l);
                    break;
                case ClutchLeague.Glyph.Shield:
                    p.Box(new Vector2(0, 0.1f), new Vector2(0.25f, 0.18f), 0.05f, c);
                    p.Tri(new Vector2(-0.25f, -0.04f), new Vector2(0.25f, -0.04f), new Vector2(0, -0.34f), c);
                    p.Box(new Vector2(0, 0.0f), new Vector2(0.04f, 0.22f), 0.02f, l, 0, 0f, false);
                    p.Box(new Vector2(0, 0.08f), new Vector2(0.17f, 0.04f), 0.02f, l, 0, 0f, false);
                    break;
                case ClutchLeague.Glyph.Heart:
                    p.Circle(new Vector2(-0.12f, 0.08f), 0.15f, c);
                    p.Circle(new Vector2(0.12f, 0.08f), 0.15f, c);
                    p.Tri(new Vector2(-0.26f, 0.03f), new Vector2(0.26f, 0.03f), new Vector2(0, -0.3f), c);
                    p.Dot(new Vector2(-0.13f, 0.13f), 0.05f, l);
                    break;
                case ClutchLeague.Glyph.Crown:
                    p.Box(new Vector2(0, -0.16f), new Vector2(0.27f, 0.08f), 0.03f, c);
                    p.Tri(new Vector2(-0.27f, -0.1f), new Vector2(-0.09f, -0.1f), new Vector2(-0.22f, 0.22f), c);
                    p.Tri(new Vector2(-0.1f, -0.1f), new Vector2(0.1f, -0.1f), new Vector2(0, 0.3f), c);
                    p.Tri(new Vector2(0.09f, -0.1f), new Vector2(0.27f, -0.1f), new Vector2(0.22f, 0.22f), c);
                    p.Dot(new Vector2(0, -0.16f), 0.05f, new Color(1f, 0.3f, 0.35f));
                    break;
                case ClutchLeague.Glyph.Hourglass:
                    p.Box(new Vector2(0, 0.3f), new Vector2(0.22f, 0.04f), 0.02f, wood);
                    p.Box(new Vector2(0, -0.3f), new Vector2(0.22f, 0.04f), 0.02f, wood);
                    p.Tri(new Vector2(-0.17f, 0.25f), new Vector2(0.17f, 0.25f), new Vector2(0, 0f), l);
                    p.Tri(new Vector2(-0.17f, -0.25f), new Vector2(0.17f, -0.25f), new Vector2(0, 0f), l);
                    p.Tri(new Vector2(-0.12f, -0.25f), new Vector2(0.12f, -0.25f), new Vector2(0, -0.08f), c, 0f, false);
                    break;
                case ClutchLeague.Glyph.Fang:
                    p.Tri(new Vector2(-0.18f, 0.3f), new Vector2(0.18f, 0.3f), new Vector2(0.05f, -0.32f), l);
                    p.Line(new Vector2(-0.1f, 0.22f), new Vector2(0.03f, -0.2f), 0.02f, c);
                    p.Box(new Vector2(0, 0.3f), new Vector2(0.2f, 0.04f), 0.02f, c);
                    break;
                case ClutchLeague.Glyph.Lantern:
                    p.Ring(new Vector2(0, 0.28f), new Vector2(0.1f, 0.08f), 0.015f, steel);
                    p.Box(new Vector2(0, -0.04f), new Vector2(0.17f, 0.22f), 0.05f, d);
                    p.Circle(new Vector2(0, -0.04f), 0.12f, c);
                    p.Dot(new Vector2(0, -0.04f), 0.06f, l);
                    break;
                case ClutchLeague.Glyph.Plate:
                    p.Box(new Vector2(0, -0.02f), new Vector2(0.24f, 0.28f), 0.08f, c);
                    p.Line(new Vector2(-0.16f, 0.1f), new Vector2(0.16f, 0.1f), 0.015f, d);
                    p.Line(new Vector2(-0.16f, -0.06f), new Vector2(0.16f, -0.06f), 0.015f, d);
                    p.Line(new Vector2(0, 0.24f), new Vector2(0, -0.28f), 0.015f, d);
                    p.Dot(new Vector2(-0.1f, 0.18f), 0.04f, l);
                    break;
                case ClutchLeague.Glyph.Leaf:
                    p.Box(new Vector2(0.02f, 0.02f), new Vector2(0.15f, 0.3f), 0.14f, c, -35f);
                    p.Line(new Vector2(-0.18f, -0.24f), new Vector2(0.18f, 0.24f), 0.016f, d);
                    break;
            }
        }
    }
}
