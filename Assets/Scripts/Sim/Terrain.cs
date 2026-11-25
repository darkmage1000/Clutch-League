using System.Collections.Generic;
using UnityEngine;

namespace ClutchLeague
{
    /// <summary>
    /// Jungle walls. The ground between the lanes and the river is thick forest; you get through it only along the
    /// jungle paths: lane entrances right beside each team's outer tower, paths between the camps, and openings onto
    /// the river. Early on an entrance near the enemy's tower is under its guns, so flanking that way is costly; once
    /// the tower falls the path is free (champions path round alive enemy tower range).
    /// Walls block movement and sight (not skillshots). Pure data, thread-safe after the static constructor.
    /// </summary>
    public static class Terrain
    {
        public const float Cell = 0.5f;
        public const int N = (int)(Map.Half * 2f / Cell);    // 120 x 120
        static readonly bool[] wall = new bool[N * N];

        /// <summary>Jungle paths (blue side, top half); the bot half is the same reflected across x = y, red is mirrored.</summary>
        static readonly (Vector2 a, Vector2 b)[] Paths =
        {
            (Map.P(-27.2f, 5f), Map.P(-21.75f, -0.5f)),    // top lane entrance (by our outer tower) -> Thornbacks
            (Map.P(-21.75f, -0.5f), Map.P(-15.9f, 4.25f)), // Thornbacks -> Grove
            // (2026-11-24: the Thornbacks -> river path is gone; each half reaches the river by the pit path only)
            (Map.P(-15.9f, 4.25f), Map.P(-13f, 9f)),       // Grove -> river (Colossus)
            (Map.P(-21.75f, -0.5f), Map.P(-20f, -9f)),     // Thornbacks -> back toward base
            (Map.P(-20f, -9f), Map.P(-20.6f, -18.6f)),     //   ... into mid behind our inner tower: the crossing to the bot side
            (Map.P(-20f, -9f), Map.P(-14.6f, -12.4f)),     // side entrance to mid, behind our outer mid tower
        };
        public const float PathHalf = 1.3f;

        public static readonly List<(Vector2 a, Vector2 b)> AllPaths = new List<(Vector2, Vector2)>();
        static readonly List<Vector2> nodes = new List<Vector2>();
        static float[,] edge;                                     // straight-line distance if visible, else -1
        static readonly List<int>[] coverBy = new List<int>[2];   // per team: towers (index into tower list) covering each node

        static Vector2 Swap(Vector2 p) => new Vector2(p.y, p.x);

        static Terrain()
        {
            foreach (var p in Paths)
            {
                AllPaths.Add(p);
                AllPaths.Add((Swap(p.a), Swap(p.b)));
            }
            int n0 = AllPaths.Count;
            for (int i = 0; i < n0; i++) AllPaths.Add((Map.Mirror(AllPaths[i].a), Map.Mirror(AllPaths[i].b)));

            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                    wall[j * N + i] = IsForest(CellCenter(i, j));
            BuildNodes();
            Vision.AddJungleSpots();   // ward spots on the jungle paths need the walls, so they come after them
        }

        static Vector2 CellCenter(int i, int j) => new Vector2(-Map.Half + (i + 0.5f) * Cell, -Map.Half + (j + 0.5f) * Cell);

        /// <summary>The forest test the grid is built from (also used by the map painter).</summary>
        public static bool IsForest(Vector2 p)
        {
            for (int l = 0; l < Map.Lanes; l++) { Map.Progress(l, 0, p, out float off); if (off < Map.LaneWidth * 0.5f + 1.1f) return false; }
            if (Map.RiverOff(p) < 3.9f) return false;
            foreach (var c in Map.Camps) if ((c.pos - p).sqrMagnitude < Sq(c.side == 2 ? 4.8f : 3.3f)) return false;
            for (int t = 0; t < 2; t++) if ((Map.Core(t) - p).sqrMagnitude < 81f || (Map.Fountain(t) - p).sqrMagnitude < 36f) return false;
            for (int k = 0; k < Vision.Bushes.Count; k++) if ((Vision.Bushes[k] - p).sqrMagnitude < Sq(Vision.BushSize[k] + 0.6f)) return false;
            foreach (var s in Vision.Spots) if ((s - p).sqrMagnitude < 1.2f) return false;
            foreach (var path in AllPaths) if (SegDist(p, path.a, path.b) < PathHalf) return false;
            return true;
        }

        static float Sq(float v) => v * v;

        public static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-5f, ab.sqrMagnitude));
            return (a + ab * t - p).magnitude;
        }

        public static bool Wall(Vector2 p)
        {
            int i = Mathf.FloorToInt((p.x + Map.Half) / Cell), j = Mathf.FloorToInt((p.y + Map.Half) / Cell);
            if (i < 0 || j < 0 || i >= N || j >= N) return true;
            return wall[j * N + i];
        }

        /// <summary>0..1 forest amount, bilinear between cells (smooth edges for painting).</summary>
        public static float WallSoft(Vector2 p)
        {
            float fx = (p.x + Map.Half) / Cell - 0.5f, fy = (p.y + Map.Half) / Cell - 0.5f;
            int i = Mathf.FloorToInt(fx), j = Mathf.FloorToInt(fy);
            float tx = fx - i, ty = fy - j;
            float V(int a, int b) => a < 0 || b < 0 || a >= N || b >= N ? 1f : wall[b * N + a] ? 1f : 0f;
            return Mathf.Lerp(Mathf.Lerp(V(i, j), V(i + 1, j), tx), Mathf.Lerp(V(i, j + 1), V(i + 1, j + 1), tx), ty);
        }

        /// <summary>Can you walk (or see) straight from a to b? Samples every 0.35 m.</summary>
        public static bool LineClear(Vector2 a, Vector2 b)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            int steps = Mathf.CeilToInt(len / 0.35f);
            for (int k = 1; k < steps; k++) if (Wall(a + d * (k / (float)steps))) return false;
            return true;
        }

        /// <summary>A body of radius r at p: pushed out of any forest it overlaps.</summary>
        public static Vector2 PushOut(Vector2 p, float r)
        {
            if (!Wall(p))
            {
                // only the rim can overlap: nudge away from wall samples round the body
                Vector2 push = Vector2.zero;
                for (int k = 0; k < 8; k++)
                {
                    var dir = new Vector2(Mathf.Cos(k * 0.785f), Mathf.Sin(k * 0.785f));
                    if (Wall(p + dir * r)) push -= dir;
                }
                return push == Vector2.zero ? p : p + push.normalized * 0.06f;
            }
            return Nearest(p);
        }

        /// <summary>Nearest open ground to a point (spiral search on the grid).</summary>
        public static Vector2 Nearest(Vector2 p)
        {
            if (!Wall(p)) return p;
            int ci = Mathf.FloorToInt((p.x + Map.Half) / Cell), cj = Mathf.FloorToInt((p.y + Map.Half) / Cell);
            for (int r = 1; r < 30; r++)
            {
                Vector2 best = p; float bd = float.MaxValue;
                for (int dj = -r; dj <= r; dj++)
                    for (int di = -r; di <= r; di++)
                    {
                        if (Mathf.Max(Mathf.Abs(di), Mathf.Abs(dj)) != r) continue;
                        int i = ci + di, j = cj + dj;
                        if (i < 0 || j < 0 || i >= N || j >= N || wall[j * N + i]) continue;
                        var c = CellCenter(i, j);
                        float d = (c - p).sqrMagnitude;
                        if (d < bd) { bd = d; best = c; }
                    }
                if (bd < float.MaxValue) return best;
            }
            return p;
        }

        // ================================================================ PATHFINDING (waypoint graph)
        static void BuildNodes()
        {
            foreach (var path in AllPaths) { AddNode(path.a); AddNode(path.b); AddNode((path.a + path.b) * 0.5f); }
            for (int l = 0; l < Map.Lanes; l++)
                for (float d = 0; d <= Map.LaneLength[l]; d += 4.5f) AddNode(Map.Along(l, 0, d));
            for (float t = -(Map.Half - 6f); t <= Map.Half - 6f; t += 4f) AddNode(new Vector2(-t, t));   // the river
            foreach (var c in Map.Camps) AddNode(c.pos);
            for (int t = 0; t < 2; t++) { AddNode(Map.Core(t)); AddNode(Map.Fountain(t)); }
            int n = nodes.Count;
            edge = new float[n, n];
            for (int i = 0; i < n; i++)
                for (int j = i + 1; j < n; j++)
                {
                    float d = (nodes[i] - nodes[j]).magnitude;
                    float v = d < 16f && LineClear(nodes[i], nodes[j]) ? d : -1f;
                    edge[i, j] = edge[j, i] = v;
                }
            for (int t = 0; t < 2; t++) coverBy[t] = new List<int>();
        }

        static void AddNode(Vector2 p)
        {
            p = Nearest(p);
            foreach (var q in nodes) if ((q - p).sqrMagnitude < 1.5f) return;
            nodes.Add(p);
        }

        public static int NodeCount => nodes.Count;
        public static Vector2 NodePos(int i) => nodes[i];

        /// <summary>
        /// Where a champion should head right now to reach goal: the goal itself when the way is clear, otherwise
        /// the next waypoint of the cheapest route through the jungle paths (cells under an enemy tower that's still
        /// standing cost extra, so routes past the enemy's outer tower open up once it falls).
        /// Result is cached on the unit for a moment.
        /// </summary>
        public static Vector2 Steer(MatchSim s, Unit u, Vector2 goal, out bool waypoint)
        {
            waypoint = false;
            goal = Nearest(goal);
            // walking straight: re-check the line only a few times a second
            if (u.pathNext == -2 && s.time < u.pathAt + 0.3f && (u.pathGoal - goal).sqrMagnitude < 1f) return goal;
            if (LineClear(u.pos, goal)) { u.pathNext = -2; u.pathAt = s.time; u.pathGoal = goal; return goal; }
            waypoint = true;
            // re-plan when the goal has really moved (chasing someone moves it every frame), or now and then
            bool fresh = u.pathNext < 0 || s.time > u.pathAt + 2f || ((u.pathGoal - goal).sqrMagnitude > 16f && s.time > u.pathAt + 0.4f);
            if (!fresh)
            {
                var wp = nodes[u.pathNext];
                if ((wp - u.pos).sqrMagnitude > 0.5f && LineClear(u.pos, wp)) return wp;
            }
            u.pathGoal = goal; u.pathAt = s.time;
            u.pathNext = Route(s, u.team, u.pos, goal);
            if (u.pathNext < 0) { waypoint = false; return goal; }
            return nodes[u.pathNext];
        }

        [System.ThreadStatic] static float[] dist;
        [System.ThreadStatic] static int[] prev;
        [System.ThreadStatic] static bool[] done;
        [System.ThreadStatic] static float[] goalLeg;
        [System.ThreadStatic] static float[] danger;
        [System.ThreadStatic] static List<Vector2> towersT;
        [System.ThreadStatic] static List<int> chainT;
        static List<int> chain => chainT ?? (chainT = new List<int>());

        // waypoints visible from each 1.5 m patch of ground (filled lazily; a race just computes it twice)
        const float VisCell = 1.5f;
        const int VisN = (int)(Map.Half * 2f / VisCell);
        static readonly int[][] visFrom = new int[VisN * VisN][];

        static int[] VisibleNodes(Vector2 p)
        {
            int i = Mathf.Clamp(Mathf.FloorToInt((p.x + Map.Half) / VisCell), 0, VisN - 1), j = Mathf.Clamp(Mathf.FloorToInt((p.y + Map.Half) / VisCell), 0, VisN - 1);
            var list = visFrom[j * VisN + i];
            if (list != null) return list;
            var c = Nearest(new Vector2(-Map.Half + (i + 0.5f) * VisCell, -Map.Half + (j + 0.5f) * VisCell));
            var tmp = new List<int>();
            for (int k = 0; k < nodes.Count; k++) if ((nodes[k] - c).sqrMagnitude < 256f && LineClear(c, nodes[k])) tmp.Add(k);
            list = tmp.ToArray();
            visFrom[j * VisN + i] = list;
            return list;
        }

        /// <summary>Dijkstra over the node graph; returns the first node to walk to (-1 = none).</summary>
        static int Route(MatchSim s, int team, Vector2 from, Vector2 to)
        {
            int n = nodes.Count;
            if (dist == null || dist.Length != n) { dist = new float[n]; prev = new int[n]; done = new bool[n]; goalLeg = new float[n]; danger = new float[n]; }
            // waypoints under an enemy tower that's still standing cost extra
            var towers = towersT ?? (towersT = new List<Vector2>());
            towers.Clear();
            foreach (var st in s.structures) if (st.alive && st.team != team && st.kind == Kind.Tower) towers.Add(st.pos);
            const float R2 = Map.TowerRange * Map.TowerRange;
            for (int i = 0; i < n; i++)
            {
                dist[i] = float.MaxValue; prev[i] = -1; done[i] = false; goalLeg[i] = -1; danger[i] = 0;
                foreach (var tp in towers) if ((tp - nodes[i]).sqrMagnitude < R2) { danger[i] = 14f; break; }
            }
            foreach (int i in VisibleNodes(to)) goalLeg[i] = (nodes[i] - to).magnitude;
            foreach (int i in VisibleNodes(from)) { dist[i] = (nodes[i] - from).magnitude + danger[i]; prev[i] = i; }
            int bestEnd = -1; float bestTotal = float.MaxValue;
            for (int it = 0; it < n; it++)
            {
                int k = -1; float kd = float.MaxValue;
                for (int i = 0; i < n; i++) if (!done[i] && dist[i] < kd) { kd = dist[i]; k = i; }
                if (k < 0 || kd >= bestTotal) break;
                done[k] = true;
                if (goalLeg[k] >= 0 && kd + goalLeg[k] < bestTotal) { bestTotal = kd + goalLeg[k]; bestEnd = k; }
                for (int j = 0; j < n; j++)
                {
                    float e = edge[k, j];
                    if (e < 0 || done[j]) continue;
                    float nd = kd + e + danger[j];
                    if (nd < dist[j]) { dist[j] = nd; prev[j] = k; }
                }
            }
            if (bestEnd < 0) return -1;
            // walk the route from the start and take the first waypoint we're not already standing on
            chain.Clear();
            for (int c = bestEnd; ; c = prev[c]) { chain.Add(c); if (prev[c] == c || prev[c] < 0) break; }
            for (int k = chain.Count - 1; k >= 0; k--)
                if ((nodes[chain[k]] - from).sqrMagnitude > 0.8f)
                {
                    // the patch table is approximate: make sure we can really walk to it, else the one before
                    if (LineClear(from, nodes[chain[k]]) || k == chain.Count - 1) return chain[k];
                    return chain[k + 1];
                }
            return -1;
        }

    }
}
