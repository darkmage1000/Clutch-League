using System.Collections.Generic;
using UnityEngine;

namespace ClutchLeague
{
    public enum SpotKind { Lane, River, OwnJungle, EnemyJungle, Objective }

    public class Ward
    {
        public int team;
        public Vector2 pos;
        public float expire;
        public Unit owner;
        public bool dead;
    }

    /// <summary>
    /// Fog of war. Each team sees only what its champions, minions, towers and wards see. Bushes hide whoever is
    /// inside from anyone outside that bush, unless a ward covers it or the viewer is right next to them.
    /// Attacking or casting from a bush reveals you for a moment. Towers are always visible.
    /// </summary>
    public static class Vision
    {
        public const float ChampSight = 8.5f, MinionSight = 5f, TowerSight = 9f, WardSight = 7.5f, FountainSight = 10f;
        public const float BushR = 1.7f, Touch = 1.3f;
        public const float WardLife = 100f, SweepRadius = 7f;

        public static readonly List<Vector2> Bushes = new List<Vector2>();
        /// <summary>Each bush's radius (same index as Bushes): small 1.15, medium 1.6-1.7, large 2.1-2.4.</summary>
        public static readonly List<float> BushSize = new List<float>();
        public const float BushSmall = 1.15f, BushMed = 1.65f, BushLarge = 2.25f;
        /// <summary>Places worth warding (blue-side coordinates); a team's view of each kind depends on which side it's on.</summary>
        public static readonly List<Vector2> Spots = new List<Vector2>();

        static Vision()
        {
            // blue side's bushes (each also gets its red mirror); `both` = also the bot-side twin (x <-> y)
            var blue = new List<(Vector2 p, float r)>();
            void Add(Vector2 p, float r, bool both) { blue.Add((p, r)); if (both) blue.Add((new Vector2(p.y, p.x), r)); }
            // lanes: side lanes get a bush on the jungle side near the middle, a small alcove on the outer edge
            // before it, and a big one in the corner pocket where the river crosses; mid gets one each side plus a
            // small one further back (2026-11-24: more bushes, varied sizes)
            foreach (int l in new[] { 0, 2 })
            {
                var p = Map.Along(l, 0, Map.LaneLength[l] * 0.42f); Add(p + (-p).normalized * 3.4f, BushMed, false);
                var q = Map.Along(l, 0, Map.LaneLength[l] * 0.37f); Add(q + q.normalized * 2.3f, BushSmall, false);
                var c = Map.Along(l, 0, Map.LaneLength[l] * 0.5f); Add(c + c.normalized * 2.7f, BushLarge, false);
            }
            {
                var p = Map.Along(1, 0, Map.LaneLength[1] * 0.42f);
                Add(p + new Vector2(-1, 1).normalized * 3.3f, BushMed, true);
                var q = Map.Along(1, 0, Map.LaneLength[1] * 0.36f);
                Add(q + new Vector2(-1, 1).normalized * 2.4f, BushSmall, true);
            }
            // jungle: on the paths between camps and at the entrances
            Add(Map.P(-14f, 7.3f), BushMed, true);                // buff -> river (pit) path
            Add(Map.P(-17.4f, -10.6f), BushMed, true);            // side entrance to mid
            Add(Map.P(-24.6f, 2.3f), BushSmall, true);            // lane entrance -> small camp
            Add(Map.P(-18.8f, 1.9f), 1.4f, true);                 // small camp -> buff
            Add(Map.P(-20.9f, -4.8f), BushSmall, true);           // small camp -> base
            // river: one big thicket in front of each pit (the old pair there overlapped), small ones by mid, a big
            // one in each side-lane mouth and a bank bush either side between the mouth and the pit
            Add(Map.P(6.3f, -6.3f), BushLarge, true);
            Add(Map.P(4f, -1.9f), BushSmall, true);
            Add(Map.P(-19.5f, 19.5f), 2.2f, true);
            Add(Map.P(-17.5f, 14.5f), 1.4f, true);
            foreach (var b in blue)
            {
                AddBush(b.p, b.r);
                AddBush(Map.Mirror(b.p), b.r);
            }
            foreach (var b in Bushes) AddUnique(Spots, b);
            // open-ground spots: along each lane on the jungle side, and down the river
            var open = new List<Vector2>();
            for (int l = 0; l < Map.Lanes; l++)
                foreach (float f in new[] { 0.38f, 0.5f, 0.62f })
                {
                    var p = Map.Along(l, 0, Map.LaneLength[l] * f);
                    var inward = l == 1 ? new Vector2(-1, 1).normalized : (-p).normalized;
                    open.Add(p + inward * 2.6f);
                }
            open.Add(Map.P(-17.5f, 17.5f)); open.Add(Map.P(-5.3f, 5.3f)); open.Add(Map.P(-22.7f, 22.7f));
            foreach (var p in open) { AddUnique(Spots, p); AddUnique(Spots, Map.Mirror(p)); }
            foreach (var c in Map.Camps) if (c.side == 2) { AddUnique(Spots, c.pos + (-c.pos).normalized * 3f); }
            AddUnique(Spots, Vector2.zero);
        }

        static bool jungleSpots;
        /// <summary>
        /// The jungle paths themselves (2026-11-24): open ground off the lanes and the river, every 3 m. Called by
        /// Terrain once its walls exist (Terrain's forest test reads the hand-placed spots above, so these can't be
        /// made in this constructor without a static-init loop).
        /// </summary>
        public static void AddJungleSpots()
        {
            if (jungleSpots) return;
            jungleSpots = true;
            // the jungle paths themselves (2026-11-24): open ground off the lanes and the river, every 3 m, so a ward can
            // go where the enemy walks on the way to us instead of only on the river line by our towers
            for (float gy = -30f; gy <= 30f; gy += 3f)
                for (float gx = -30f; gx <= 30f; gx += 3f)
                {
                    var p = new Vector2(gx, gy);
                    if (Terrain.Wall(p) || Map.LaneAt(p, Map.LaneWidth + 1f) >= 0 || Map.RiverOff(p) < 4.5f) continue;
                    if ((p - Map.Fountain(0)).sqrMagnitude < 144f || (p - Map.Fountain(1)).sqrMagnitude < 144f) continue;
                    if (Terrain.Wall(p + new Vector2(1.2f, 0)) && Terrain.Wall(p - new Vector2(1.2f, 0))) continue;
                    if (Terrain.Wall(p + new Vector2(0, 1.2f)) && Terrain.Wall(p - new Vector2(0, 1.2f))) continue;
                    AddUnique(Spots, p);
                }
        }

        static void AddBush(Vector2 p, float r)
        {
            foreach (var q in Bushes) if ((q - p).sqrMagnitude < 1.5f) return;
            Bushes.Add(p); BushSize.Add(r);
        }

        static void AddUnique(List<Vector2> list, Vector2 p)
        {
            foreach (var q in list) if ((q - p).sqrMagnitude < 1.5f) return;
            list.Add(p);
        }

        /// <summary>Which lane's side of the map a spot is on (0 top, 1 mid, 2 bot).</summary>
        public static int SideLane(Vector2 p) => Mathf.Abs(p.x - p.y) < 11.5f ? 1 : p.y > p.x ? 0 : 2;

        public static int BushAt(Vector2 p)
        {
            for (int i = 0; i < Bushes.Count; i++) if ((Bushes[i] - p).sqrMagnitude < BushSize[i] * BushSize[i]) return i;
            return -1;
        }

        /// <summary>What a spot means for a team (its own side vs the enemy's).</summary>
        public static SpotKind KindOf(Vector2 p, int team)
        {
            foreach (var c in Map.Camps) if (c.side == 2 && (c.pos - p).sqrMagnitude < 36f) return SpotKind.Objective;
            if (Map.LaneAt(p, Map.LaneWidth + 4f) >= 0 && Map.RiverOff(p) > 4f) return SpotKind.Lane;
            if (Map.RiverOff(p) < 4.5f) return SpotKind.River;
            bool blueSide = p.x + p.y < 0;
            return blueSide == (team == 0) ? SpotKind.OwnJungle : SpotKind.EnemyJungle;
        }

        // ================================================================ PER-TICK UPDATE
        // scratch lists, one set per thread (matches can be simulated in parallel)
        [System.ThreadStatic] static List<(Vector2 p, float r, int bush, bool ward)>[] eyesT;
        static List<(Vector2 p, float r, int bush, bool ward)>[] eyes => eyesT ?? (eyesT = new[] { new List<(Vector2, float, int, bool)>(), new List<(Vector2, float, int, bool)>() });

        public static void Update(MatchSim s)
        {
            float now = s.time;
            for (int t = 0; t < 2; t++)
            {
                var list = eyes[t];
                list.Clear();
                list.Add((Map.Fountain(t), FountainSight, -1, false));
                foreach (var c in s.teams[t]) if (c.alive) list.Add((c.pos, ChampSight, c.bush, false));
                foreach (var m in s.minions) if (m.alive && m.team == t) list.Add((m.pos, MinionSight, m.bush, false));
                foreach (var st in s.structures) if (st.alive && st.team == t) list.Add((st.pos, TowerSight, -1, false));
                foreach (var w in s.wards) if (!w.dead && w.team == t) list.Add((w.pos, WardSight, -1, true));
            }
            foreach (var u in s.units)
            {
                if (!u.alive) continue;
                if (u.kind != Kind.Monster) u.bush = BushAt(u.pos);
                for (int t = 0; t < 2; t++)
                {
                    bool see, was = u.seen[t];
                    if (u.team == t || u.IsStructure) see = true;
                    else see = Sees(eyes[t], u) || u.revealT > 0;
                    u.seen[t] = see;
                    // a ward just picked up an enemy champion: the team gets a ping
                    if (see && !was && u.IsChamp && u.team != t && WardSees(s, t, u)) s.AddPing(t, u);
                    if (see) { u.lastSeen[t] = now; u.lastSeenPos[t] = u.pos; }
                }
            }
            // wards: visible to their own team; to the enemy only when swept
            foreach (var w in s.wards) if (!w.dead && now >= w.expire) w.dead = true;
            s.wards.RemoveAll(w => w.dead);
        }

        static bool WardSees(MatchSim s, int team, Unit u)
        {
            foreach (var w in s.wards)
            {
                if (w.dead || w.team != team) continue;
                float d2 = (w.pos - u.pos).sqrMagnitude;
                if (d2 <= WardSight * WardSight && (d2 < 4f || Terrain.LineClear(w.pos, u.pos))) return true;
            }
            return false;
        }

        static bool Sees(List<(Vector2 p, float r, int bush, bool ward)> list, Unit u)
        {
            foreach (var e in list)
            {
                float d2 = (e.p - u.pos).sqrMagnitude;
                if (d2 > e.r * e.r) continue;
                if (u.IsChamp && d2 > 4f && !Terrain.LineClear(e.p, u.pos)) continue;   // the forest blocks sight
                if (u.bush < 0) return true;
                // inside a bush: only seen from the same bush, from point blank, or by a ward
                if (e.ward || e.bush == u.bush || d2 < Touch * Touch) return true;
            }
            return false;
        }

        /// <summary>
        /// How much useful new sight a ward at `at` would give a team (2026-11-24): about 25 points within ward range
        /// that the ward can see (no wall in between) and that no tower or ward of ours already sees, weighted by where
        /// enemies come from - the river (gank paths) most, then their jungle, our jungle, the lanes. A ward beside our
        /// own tower scores ~0: the tower sees all of it already. 0 .. ~1.2.
        /// </summary>
        public static float NewVision(MatchSim s, int team, Vector2 at)
        {
            float sum = 0; int n = 0;
            for (int ring = 0; ring < 3; ring++)
            {
                float r = 2.5f + ring * 2.4f;
                int k = 6 + ring * 2;
                for (int i = 0; i < k; i++)
                {
                    float ang = (i + ring * 0.5f) * Mathf.PI * 2f / k;
                    var pt = at + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
                    n++;
                    if (Mathf.Abs(pt.x) > Map.Half || Mathf.Abs(pt.y) > Map.Half || Terrain.Wall(pt) || !Terrain.LineClear(at, pt)) continue;
                    bool seen = false;
                    foreach (var st in s.structures) if (st.alive && st.team == team && (st.pos - pt).sqrMagnitude < TowerSight * TowerSight) { seen = true; break; }
                    if (!seen) foreach (var w in s.wards) if (!w.dead && w.team == team && (w.pos - pt).sqrMagnitude < WardSight * WardSight) { seen = true; break; }
                    if (seen) continue;
                    switch (KindOf(pt, team))
                    {
                        case SpotKind.River: case SpotKind.Objective: sum += 1.2f; break;
                        case SpotKind.EnemyJungle: sum += 1f; break;
                        case SpotKind.OwnJungle: sum += 0.5f; break;
                        default: sum += 0.35f; break;
                    }
                }
            }
            return n > 0 ? sum / n : 0f;
        }

        public static bool Covered(MatchSim s, int team, Vector2 p, float r = 5f)
        {
            foreach (var w in s.wards) if (!w.dead && w.team == team && (w.pos - p).sqrMagnitude < r * r) return true;
            return false;
        }
    }
}
