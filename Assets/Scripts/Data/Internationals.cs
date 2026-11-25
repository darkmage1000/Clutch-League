using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ClutchLeague
{
    /// <summary>
    /// The two international events after the regional playoffs, one round a week (phase 4).
    ///   World Championship (Division 1): each region's champion plus the runners-up of the two strongest regions -
    ///     8 teams, quarterfinals and semifinals best of 3, Grand Final best of 5. Big prize money and fans.
    ///   Challenger Cup (Division 2): each region's Division 2 winner - 6 teams, the top two seeds skip round one,
    ///     everything best of 3, smaller prizes.
    /// Fixtures use region `Worlds` (-1) or `Cup` (-2); seeds are kept in LeagueSave.worldsSeeds / cupSeeds.
    /// </summary>
    public static class Internationals
    {
        public const int Worlds = -1, Cup = -2;
        public static string Name(int ev) => ev == Worlds ? "World Championship" : "Challenger Cup";
        public static string Short(int ev) => ev == Worlds ? "Worlds" : "Challenger Cup";

        // by finish: champion, runner-up, semifinal, first round
        public static readonly int[] WorldsPrize = { 9000, 5500, 3200, 1600 };
        public static readonly int[] WorldsFans = { 3000, 1600, 900, 450 };
        public static readonly int[] CupPrize = { 2600, 1500, 800, 400 };
        public static readonly int[] CupFans = { 900, 500, 260, 120 };

        static LeagueSave S => League.S;
        static int Win(Fixture f) => f.sa > f.sb ? f.a : f.b;
        static int Lose(Fixture f) => f.sa > f.sb ? f.b : f.a;
        static List<Fixture> Of(int ev) => S.fixtures.Where(f => f.region == ev).ToList();

        /// <summary>The playoff runner-up of a region (loser of its final), or its second seed.</summary>
        static int RunnerUp(int region)
        {
            var f = S.fixtures.FirstOrDefault(x => x.region == region && x.div == 0 && x.stage == "Final" && x.played);
            if (f != null) return Lose(f);
            var st = League.Standings(region);
            return st.Count > 1 ? st[1] : -1;
        }

        public static IEnumerable<int> Teams(int ev)
        {
            var seeds = ev == Worlds ? S.worldsSeeds : S.cupSeeds;
            return string.IsNullOrEmpty(seeds) ? Enumerable.Empty<int>() : seeds.Split(',').Select(int.Parse);
        }

        public static bool InEvent(int t) => Teams(Worlds).Contains(t) || Teams(Cup).Contains(t);

        /// <summary>Both events: qualify, seed by team strength (stronger regions' teams first), draw round one in `week`.</summary>
        public static void Start(int week)
        {
            // World Championship: champions, then the runners-up of the two strongest regions
            var worlds = new List<int>();
            for (int reg = 0; reg < Regions.Count; reg++) { int c = League.Champion(reg); if (c >= 0) worlds.Add(c); }
            foreach (var reg in Enumerable.Range(0, Regions.Count).OrderByDescending(r => Regions.Base[r]).Take(2)) { int r2 = RunnerUp(reg); if (r2 >= 0 && !worlds.Contains(r2)) worlds.Add(r2); }
            worlds = worlds.OrderByDescending(League.TeamRating).ToList();
            S.worldsSeeds = string.Join(",", worlds);
            if (worlds.Count == 8)
            {
                // 1v8, 2v7, 3v6, 4v5 - a pairing from the same region swaps its low seed with the next pair's
                var low = new List<int> { worlds[7], worlds[6], worlds[5], worlds[4] };
                for (int i = 0; i < 4; i++)
                    if (League.T(worlds[i]).region == League.T(low[i]).region) { int j = i < 3 ? i + 1 : i - 1; (low[i], low[j]) = (low[j], low[i]); }
                for (int i = 0; i < 4; i++) Add(Worlds, week, "Quarterfinal", worlds[i], low[i]);
            }

            // Challenger Cup: each region's Division 2 regular-season winner
            var cup = new List<int>();
            for (int reg = 0; reg < Regions.Count; reg++) { var st = League.Standings(reg, 1); if (st.Count > 0 && League.T(st[0]).wins + League.T(st[0]).losses > 0) cup.Add(st[0]); }
            cup = cup.OrderByDescending(League.TeamRating).ToList();
            S.cupSeeds = string.Join(",", cup);
            if (cup.Count == 6) { Add(Cup, week, "Round 1", cup[2], cup[5]); Add(Cup, week, "Round 1", cup[3], cup[4]); }

            if (worlds.Count == 8) League.Note($"The {Name(Worlds)} begins: " + string.Join(", ", worlds.Select(t => $"{League.T(t).tag} ({Regions.Code[League.T(t).region]})")) + ".");
            if (cup.Count == 6) League.Note($"The {Name(Cup)} begins: " + string.Join(", ", cup.Select(t => $"{League.T(t).tag} ({Regions.Code[League.T(t).region]})")) + ".");
        }

        static void Add(int ev, int week, string stage, int a, int b) =>
            S.fixtures.Add(new Fixture { week = week, a = a, b = b, stage = stage, region = ev, div = ev == Worlds ? 0 : 1 });

        public static int Size(int ev) => ev == Worlds ? 8 : 6;
        /// <summary>Finished - or never held (not enough qualified teams, e.g. a save that just gained Division 2).</summary>
        public static bool Done(int ev) => Teams(ev).Count() != Size(ev) || Of(ev).Any(f => (f.stage == "Grand Final" || f.stage == "Cup Final") && f.played);
        public static bool AllDone => Done(Worlds) && Done(Cup);

        /// <summary>Draws the next round of each event whose current round is played, in `week`. True if anything was added.</summary>
        public static bool Advance(int week)
        {
            bool any = false;
            var w = Of(Worlds); var seedsW = Teams(Worlds).ToList();
            if (!Done(Worlds) && w.Count > 0 && w.All(f => f.played))
            {
                var qf = w.Where(f => f.stage == "Quarterfinal").ToList();
                var sf = w.Where(f => f.stage == "Semifinal").ToList();
                if (sf.Count == 0) { Add(Worlds, week, "Semifinal", Win(qf[0]), Win(qf[3])); Add(Worlds, week, "Semifinal", Win(qf[1]), Win(qf[2])); any = true; }
                else { Add(Worlds, week, "Grand Final", Win(sf[0]), Win(sf[1])); any = true; League.Note($"Worlds Grand Final: {League.T(Win(sf[0])).name} v {League.T(Win(sf[1])).name}, best of 5."); }
            }
            var c = Of(Cup); var seedsC = Teams(Cup).ToList();
            if (!Done(Cup) && c.Count > 0 && c.All(f => f.played))
            {
                var r1 = c.Where(f => f.stage == "Round 1").ToList();
                var sf = c.Where(f => f.stage == "Semifinal").ToList();
                if (sf.Count == 0) { Add(Cup, week, "Semifinal", seedsC[0], Win(r1[1])); Add(Cup, week, "Semifinal", seedsC[1], Win(r1[0])); any = true; }
                else { Add(Cup, week, "Cup Final", Win(sf[0]), Win(sf[1])); any = true; }
            }
            return any;
        }

        public static int Champion(int ev)
        {
            var f = Of(ev).FirstOrDefault(x => (x.stage == "Grand Final" || x.stage == "Cup Final") && x.played);
            return f == null ? -1 : Win(f);
        }

        /// <summary>Where a team finished: 0 champion, 1 runner-up, 2 semifinal, 3 first round, -1 not in it.</summary>
        public static int Finish(int ev, int t)
        {
            if (!Teams(ev).Contains(t)) return -1;
            var fx = Of(ev);
            var fin = fx.FirstOrDefault(x => x.stage == "Grand Final" || x.stage == "Cup Final");
            if (fin != null && fin.played) { if (Win(fin) == t) return 0; if (Lose(fin) == t) return 1; }
            if (fx.Any(x => x.stage == "Semifinal" && (x.a == t || x.b == t))) return 2;
            return 3;
        }

        /// <summary>Prize money and fans for everyone who took part, plus the titles. Returns a line about your team.</summary>
        public static string Payout()
        {
            string mine = "";
            foreach (var ev in new[] { Worlds, Cup })
            {
                var prize = ev == Worlds ? WorldsPrize : CupPrize; var fans = ev == Worlds ? WorldsFans : CupFans;
                if (Teams(ev).Count() != Size(ev)) continue;
                foreach (var t in Teams(ev))
                {
                    int k = Finish(ev, t); if (k < 0) continue;
                    var team = League.T(t);
                    team.gold += prize[k]; team.fans += fans[k];
                    if (k == 0) { team.intlTitles++; League.AwardTitle(t); }
                    if (t == S.myTeam)
                    {
                        string[] place = { "won the", "were runners-up at the", "reached the semifinals of the", "went out in the first round of the" };
                        mine = $"You {place[k]} {Name(ev)}: +{prize[k]} G, +{fans[k]} fans.";
                    }
                }
                int champ = Champion(ev);
                if (champ >= 0) League.Note($"{League.T(champ).name} ({Regions.Code[League.T(champ).region]}) win the {Name(ev)}!");
            }
            return mine;
        }
    }
}
