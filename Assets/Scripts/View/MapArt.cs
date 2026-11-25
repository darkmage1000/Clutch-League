using UnityEngine;

namespace ClutchLeague
{
    /// <summary>Paints the arena into one texture at start-up: jungle, lanes, river, base plates, camp clearings.</summary>
    public static class MapArt
    {
        const int Size = 1024;   // ~17 px per map unit: trees and lanes stay crisp up close
        static Texture2D tex;
        static Sprite sprite;

        static readonly Color Jungle = new Color(0.13f, 0.2f, 0.15f);
        static readonly Color Jungle2 = new Color(0.1f, 0.16f, 0.12f);
        static readonly Color LaneCol = new Color(0.36f, 0.33f, 0.27f);
        static readonly Color LaneEdge = new Color(0.24f, 0.23f, 0.19f);
        static readonly Color River = new Color(0.16f, 0.32f, 0.42f);
        static readonly Color Base = new Color(0.2f, 0.21f, 0.25f);
        static readonly Color Clearing = new Color(0.19f, 0.25f, 0.17f);

        public static Texture2D Texture { get { Build(); return tex; } }
        public static Sprite Sprite { get { Build(); return sprite; } }

        static void Build()
        {
            if (tex != null) return;
            tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[Size * Size];
            float w = Map.Half * 2f;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    var p = new Vector2((x + 0.5f) / Size * w - Map.Half, (y + 0.5f) / Size * w - Map.Half);
                    // mottled jungle, mirrored so both sides look the same
                    var q = p.x + p.y > 0 ? Map.Mirror(p) : p;
                    float n = Mathf.PerlinNoise(q.x * 0.18f + 31f, q.y * 0.18f + 7f) * 0.7f + Mathf.PerlinNoise(q.x * 0.6f, q.y * 0.6f) * 0.3f;
                    Color c = Color.Lerp(Jungle2, Jungle, n);

                    // forest walls: dark undergrowth (trees are painted over it in Scenery)
                    float wall = Mathf.SmoothStep(0, 1, Mathf.Clamp01((Terrain.WallSoft(p) - 0.35f) / 0.3f));
                    if (wall > 0)
                    {
                        // canopy: clumps of leaves (two noise scales) with darker gaps, a dark rim at the edge
                        float leaf = Mathf.PerlinNoise(q.x * 1.3f + 5f, q.y * 1.3f + 11f) * 0.65f + Mathf.PerlinNoise(q.x * 3.1f, q.y * 3.1f + 3f) * 0.35f;
                        Color canopy = Color.Lerp(new Color(0.07f, 0.15f, 0.08f), new Color(0.2f, 0.38f, 0.19f), Mathf.SmoothStep(0.3f, 0.75f, leaf));
                        float rim = 1f - Mathf.Clamp01(Mathf.Abs(wall - 0.5f) * 4f);
                        canopy = Color.Lerp(canopy, new Color(0.03f, 0.06f, 0.04f), rim * 0.6f);
                        c = Color.Lerp(c, canopy, wall);
                    }
                    else if (InPath(p)) c = Color.Lerp(c, new Color(0.24f, 0.24f, 0.17f), 0.35f);

                    float river = Map.RiverOff(p);
                    if (river < 3.2f) c = Color.Lerp(River, c, Mathf.SmoothStep(0, 1, (river - 2.2f) / 1f));

                    foreach (var camp in Map.Camps)
                    {
                        float d = (p - camp.pos).magnitude;
                        float r = camp.side == 2 ? 3.6f : 2.4f;
                        if (d < r) c = Color.Lerp(camp.side == 2 ? new Color(0.22f, 0.3f, 0.36f) : Clearing, c, Mathf.SmoothStep(0, 1, (d - r + 0.8f) / 0.8f));
                    }

                    float lane = 99;
                    for (int l = 0; l < Map.Lanes; l++) { Map.Progress(l, 0, p, out float off); lane = Mathf.Min(lane, off); }
                    float half = Map.LaneWidth * 0.5f;
                    if (lane < half + 0.5f) c = Color.Lerp(LaneEdge, c, Mathf.Clamp01((lane - half) / 0.5f));
                    if (lane < half) c = Color.Lerp(LaneCol, LaneEdge, Mathf.Clamp01((lane - half + 0.6f) / 0.6f)) * (0.95f + 0.05f * n);

                    for (int t = 0; t < 2; t++)
                    {
                        float d = (p - Map.Core(t)).magnitude;
                        if (d < 7.5f) c = Color.Lerp(Base, c, Mathf.SmoothStep(0, 1, (d - 6.5f) / 1f));
                    }
                    // vignette at the edge
                    float edge = Mathf.Min(Map.Half - Mathf.Abs(p.x), Map.Half - Mathf.Abs(p.y));
                    if (edge < 1.5f) c *= 0.6f + 0.4f * edge / 1.5f;
                    c.a = 1;
                    px[y * Size + x] = c;
                }
            Scenery(px, w);
            tex.SetPixels32(px);
            tex.Apply(false, true);
            sprite = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size / w);
        }

        // ---------------------------------------------------------------- jungle scenery (trees, bushes, rocks)
        static void Scenery(Color32[] px, float w)
        {
            var rng = new System.Random(7);
            var items = new System.Collections.Generic.List<(Vector2 p, float r, int kind)>();
            float step = 1.45f;
            for (float y = -Map.Half + 1; y < Map.Half - 1; y += step)
                for (float x = -Map.Half + 1; x < Map.Half - 1; x += step)
                {
                    var p = new Vector2(x + (float)(rng.NextDouble() - 0.5) * 1.6f, y + (float)(rng.NextDouble() - 0.5) * 1.6f);
                    if (p.x + p.y >= 0) continue;                       // blue half; mirrored below
                    int kind = rng.NextDouble() < 0.72 ? 0 : rng.NextDouble() < 0.6 ? 1 : 2;   // tree, bush, rock
                    float r = kind == 0 ? 0.9f + (float)rng.NextDouble() * 0.7f : kind == 1 ? 0.55f + (float)rng.NextDouble() * 0.3f : 0.4f + (float)rng.NextDouble() * 0.3f;
                    if (!Clear(p, r)) continue;
                    items.Add((p, r, kind));
                    items.Add((Map.Mirror(p), r, kind));
                }
            // paint farther-up items first so lower ones overlap them (top-down with a little height)
            items.Sort((a, b) => b.p.y.CompareTo(a.p.y));
            foreach (var it in items)
            {
                switch (it.kind)
                {
                    case 0:
                        Blob(px, w, it.p + new Vector2(0.25f, -0.3f), it.r * 1.05f, new Color(0.02f, 0.04f, 0.03f, 0.55f), 0f);          // shadow
                        Blob(px, w, it.p, it.r, new Color(0.11f, 0.24f, 0.13f), 0.12f, true);
                        Blob(px, w, it.p + new Vector2(-0.25f, 0.25f) * it.r, it.r * 0.6f, new Color(0.17f, 0.34f, 0.18f), 0.1f);
                        Blob(px, w, it.p + new Vector2(-0.35f, 0.38f) * it.r, it.r * 0.28f, new Color(0.25f, 0.45f, 0.24f), 0f);
                        break;
                    case 1:
                        Blob(px, w, it.p + new Vector2(0.15f, -0.18f), it.r, new Color(0.02f, 0.04f, 0.03f, 0.5f), 0f);
                        Blob(px, w, it.p, it.r, new Color(0.16f, 0.3f, 0.14f), 0.1f, true);
                        Blob(px, w, it.p + new Vector2(-0.2f, 0.2f) * it.r, it.r * 0.4f, new Color(0.3f, 0.48f, 0.22f), 0f);
                        break;
                    default:
                        Blob(px, w, it.p + new Vector2(0.1f, -0.12f), it.r, new Color(0.02f, 0.03f, 0.03f, 0.5f), 0f);
                        Blob(px, w, it.p, it.r, new Color(0.42f, 0.42f, 0.45f), 0.15f, true);
                        Blob(px, w, it.p + new Vector2(-0.2f, 0.22f) * it.r, it.r * 0.45f, new Color(0.56f, 0.56f, 0.6f), 0f);
                        break;
                }
            }
        }

        static bool InPath(Vector2 p)
        {
            foreach (var path in Terrain.AllPaths) if (Terrain.SegDist(p, path.a, path.b) < Terrain.PathHalf * 0.75f) return true;
            return false;
        }

        static bool Clear(Vector2 p, float r)
        {
            // trees stand only in the forest walls (their trunk well inside), so the paths stay readable
            if (!Terrain.Wall(p) || !Terrain.Wall(p + new Vector2(r * 0.6f, 0)) || !Terrain.Wall(p - new Vector2(r * 0.6f, 0))
                || !Terrain.Wall(p + new Vector2(0, r * 0.6f)) || !Terrain.Wall(p - new Vector2(0, r * 0.6f))) return false;
            for (int l = 0; l < Map.Lanes; l++) { Map.Progress(l, 0, p, out float off); if (off < Map.LaneWidth * 0.5f + r + 0.9f) return false; }
            if (Map.RiverOff(p) < 3.3f + r) return false;
            foreach (var c in Map.Camps) if ((c.pos - p).magnitude < (c.side == 2 ? 4.4f : 3.2f) + r) return false;
            for (int t = 0; t < 2; t++) if ((Map.Core(t) - p).magnitude < 9f + r) return false;
            return Mathf.Abs(p.x) < Map.Half - 0.6f && Mathf.Abs(p.y) < Map.Half - 0.6f;
        }

        /// <summary>Soft round blob with an ink rim (outline) and a little top-left light.</summary>
        static void Blob(Color32[] px, float w, Vector2 c, float r, Color col, float shade, bool rim = false)
        {
            float ppu = Size / w;
            int cx = Mathf.RoundToInt((c.x + Map.Half) * ppu), cy = Mathf.RoundToInt((c.y + Map.Half) * ppu);
            int rp = Mathf.CeilToInt((r + 0.2f) * ppu);
            for (int y = cy - rp; y <= cy + rp; y++)
                for (int x = cx - rp; x <= cx + rp; x++)
                {
                    if (x < 0 || y < 0 || x >= Size || y >= Size) continue;
                    var p = new Vector2((x + 0.5f) / ppu - Map.Half, (y + 0.5f) / ppu - Map.Half);
                    float d = (p - c).magnitude;
                    // a bumpy edge so canopies don't look like perfect circles
                    float ang = Mathf.Atan2(p.y - c.y, p.x - c.x);
                    float edge = r * (1f + 0.07f * Mathf.Sin(ang * 7f + c.x) + 0.04f * Mathf.Sin(ang * 13f + c.y));
                    Color src;
                    float a;
                    if (rim && d > edge && d < edge + 0.09f) { src = new Color(0.03f, 0.05f, 0.04f); a = 0.9f; }
                    else if (d <= edge)
                    {
                        float lit = Mathf.Clamp01(0.5f + Vector2.Dot((p - c) / Mathf.Max(0.01f, r), new Vector2(-0.6f, 0.6f)) * 0.5f);
                        src = col * (1f - shade + shade * 2f * lit);
                        a = col.a * Mathf.Clamp01((edge - d) * ppu);
                    }
                    else continue;
                    var dst = px[y * Size + x];
                    px[y * Size + x] = Color.Lerp(dst, new Color(src.r, src.g, src.b, 1), a);
                }
        }
    }
}
