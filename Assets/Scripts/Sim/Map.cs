using System.Collections.Generic;
using UnityEngine;

namespace ClutchLeague
{
    public enum CampKind { Small, BuffGrove, BuffEmber, Drake, Colossus }

    public class CampDef
    {
        public CampKind kind;
        public Vector2 pos;
        public int side;      // 0 blue jungle, 1 red jungle, 2 river
        public string name;
    }

    /// <summary>
    /// The arena: three lanes, a jungle on each side, a river with two big objectives.
    /// Each team's jungle is two halves, top side and bot side, with mid between them: a buff camp in the middle of
    /// each half and a small camp out by the side lane, so a jungler's route runs top side - through the base - bot
    /// side and mid is reached only by detours (the side entrance behind our mid tower, or the river).
    /// Blue base bottom-left, red base top-right. The map is mirrored across the river diagonal (x, y) -> (-y, -x),
    /// so both sides are exactly equal: every lane, tower, camp and pit has a twin.
    /// </summary>
    public static class Map
    {
        public const float Half = 33f;
        /// <summary>Layout coordinates are written for a 70 m arena (Design); P scales them to the real size, so the
        /// whole map can be resized with Half alone (ranges, sight and clearances stay in metres).</summary>
        public const float Design = 35f;
        public static Vector2 P(float x, float y) => new Vector2(x, y) * (Half / Design);
        public const float LaneWidth = 3.4f;
        public const float FountainR = 3.6f;
        public const float TowerRange = 5.8f;           // was 6.5 (2026-11-24: smaller reach, harder hits)
        public const int Lanes = 3;               // 0 top, 1 mid, 2 bot

        public static readonly Vector2[][] Lane =
        {
            new[] { Map.P(-28, -21), Map.P(-29.75f, 0), Map.P(-26.8f, 26.8f), Map.P(0, 29.75f), Map.P(21, 28) },
            new[] { Map.P(-23, -23), Map.P(23, 23) },
            new[] { Map.P(-21, -28), Map.P(0, -29.75f), Map.P(26.8f, -26.8f), Map.P(29.75f, 0), Map.P(28, 21) },
        };

        public static readonly float[] LaneLength = new float[Lanes];
        public static readonly List<CampDef> Camps = new List<CampDef>();

        // tower placement: fraction of the lane from the team's own end (mid is shorter, so its towers sit further
        // back to leave the two mid laners as much open lane as the side lanes have)
        static readonly float[] innerAt = { 0.07f, 0.06f, 0.07f }, outerAt = { 0.31f, 0.28f, 0.31f };   // 2026-11-24: inner towers pulled back, more space between
        public static float InnerAt(int lane) => innerAt[lane];
        public static float OuterAt(int lane) => outerAt[lane];

        static Map()
        {
            for (int l = 0; l < Lanes; l++)
            {
                float len = 0;
                for (int i = 1; i < Lane[l].Length; i++) len += (Lane[l][i] - Lane[l][i - 1]).magnitude;
                LaneLength[l] = len;
            }
            // blue jungle, then its mirror for red
            AddCampPair(CampKind.BuffGrove, Map.P(-15.9f, 4.25f), "Grove Golem");     // top side, toward the pit (13 m from any tower)
            AddCampPair(CampKind.Small, Map.P(-21.75f, -0.5f), "Thornbacks");         // top side, between the lane and the base (11 m from our outer tower)
            AddCampPair(CampKind.BuffEmber, Map.P(4.25f, -15.9f), "Ember Brute");     // bot side, toward the pit
            AddCampPair(CampKind.Small, Map.P(-0.5f, -21.75f), "Mirewings");          // bot side, between the lane and the base
            Camps.Add(new CampDef { kind = CampKind.Drake, pos = Map.P(10.5f, -10.5f), side = 2, name = "Tempest Drake" });
            Camps.Add(new CampDef { kind = CampKind.Colossus, pos = Map.P(-10.5f, 10.5f), side = 2, name = "Stone Colossus" });
        }

        static void AddCampPair(CampKind k, Vector2 blue, string name)
        {
            Camps.Add(new CampDef { kind = k, pos = blue, side = 0, name = name });
            Camps.Add(new CampDef { kind = k, pos = Mirror(blue), side = 1, name = name });
        }

        public static Vector2 Mirror(Vector2 p) => new Vector2(-p.y, -p.x);

        public static Vector2 Core(int team) => team == 0 ? Map.P(-27.4f, -27.4f) : Map.P(27.4f, 27.4f);
        public static Vector2 Fountain(int team) => team == 0 ? Map.P(-31.2f, -31.2f) : Map.P(31.2f, 31.2f);
        public static Vector2 Spawn(int team, int slot)
        {
            float a = slot * 0.9f;
            var blue = Fountain(0) + new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * 1.6f;
            return team == 0 ? blue : Mirror(blue);
        }

        public static bool InFountain(Vector2 p, int team) => (p - Fountain(team)).sqrMagnitude < FountainR * FountainR;

        /// <summary>Point at distance d along a lane, measured from the given team's end.</summary>
        public static Vector2 Along(int lane, int team, float d)
        {
            var pts = Lane[lane];
            if (team == 1) d = LaneLength[lane] - d;
            d = Mathf.Clamp(d, 0, LaneLength[lane]);
            for (int i = 1; i < pts.Length; i++)
            {
                float seg = (pts[i] - pts[i - 1]).magnitude;
                if (d <= seg) return Vector2.Lerp(pts[i - 1], pts[i], d / seg);
                d -= seg;
            }
            return pts[pts.Length - 1];
        }

        /// <summary>How far along a lane (from the team's end) a point is, and how far it is from the lane line.</summary>
        public static float Progress(int lane, int team, Vector2 p, out float off)
        {
            var pts = Lane[lane];
            float best = float.MaxValue, at = 0, run = 0;
            for (int i = 1; i < pts.Length; i++)
            {
                Vector2 a = pts[i - 1], b = pts[i];
                Vector2 ab = b - a;
                float len = ab.magnitude;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / (len * len));
                float dist = (a + ab * t - p).magnitude;
                if (dist < best) { best = dist; at = run + t * len; }
                run += len;
            }
            off = best;
            return team == 0 ? at : LaneLength[lane] - at;
        }

        public static Vector2 TowerPos(int lane, int team, int tier) =>
            Along(lane, team, LaneLength[lane] * (tier == 0 ? OuterAt(lane) : InnerAt(lane)));

        /// <summary>Lane a lineup slot plays: Top 0, Mid 1, Bot / Support 2, Jungle -1.</summary>
        public static int LaneOf(int slot) => slot == 0 ? 0 : slot == 2 ? 1 : slot == 3 || slot == 4 ? 2 : -1;

        public static Vector2 Clamp(Vector2 p) =>
            new Vector2(Mathf.Clamp(p.x, -Half + 0.5f, Half - 0.5f), Mathf.Clamp(p.y, -Half + 0.5f, Half - 0.5f));

        /// <summary>Is this point on a lane (for drawing and for "where is the fight")?</summary>
        public static int LaneAt(Vector2 p, float width = LaneWidth)
        {
            for (int l = 0; l < Lanes; l++) { Progress(l, 0, p, out float off); if (off < width) return l; }
            return -1;
        }

        /// <summary>Distance from the river line (x + y = 0).</summary>
        public static float RiverOff(Vector2 p) => Mathf.Abs(p.x + p.y) / 1.41421356f;
    }
}
