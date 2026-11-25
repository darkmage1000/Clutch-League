using System.Collections.Generic;
using System.Linq;

namespace ClutchLeague
{
    /// <summary>
    /// The Contenders Cup (2026-11-25, user: "a small tourney in div 2 for the region teams, to get some bonus money.
    /// Swiss games best of 1, then bo3 for getting to knockouts, and then best of 5 till champ"): each region's eight
    /// Division 2 teams, played during the Division 1 playoffs (phase 1), one round a week.
    ///   Swiss 1: seeds 1v8, 2v7, 3v6, 4v5 by the Division 2 table, best of 1.
    ///   Swiss 2: 1-0 against 1-0 is best of 3 (the winner reaches the knockouts at 2-0); 0-1 against 0-1 best of 1.
    ///   Swiss 3: the four 1-1 teams, best of 3 (win = knockouts, lose = out).
    ///   Semifinals (the 2-0 teams are the top seeds) and the final, best of 5.
    /// Fixtures: region = the region, div = 1, stage "Cup ..." with `bo` set. Seeds in LeagueSave.d2Seeds.
    /// </summary>
    public static class Cups
    {
        public const string Name = "Contenders Cup";
        // by finish: champion, runner-up, semifinal, out in Swiss 3 (1-2), out in Swiss 2 (0-2)
        public static readonly int[] Prize = { 1200, 700, 400, 200, 100 };
        public static readonly int[] Fans = { 400, 250, 120, 50, 25 };

        static LeagueSave S => League.S;
        static int Win(Fixture f) => f.sa > f.sb ? f.a : f.b;
        static int Lose(Fixture f) => f.sa > f.sb ? f.b : f.a;

        public static bool Is(Fixture f) => f.region >= 0 && f.div == 1 && f.stage != null && f.stage.StartsWith("Cup ");
        public static List<Fixture> Of(int reg) => S.fixtures.Where(f => f.region == reg && Is(f)).ToList();
        public static bool Held(int reg) => S.fixtures.Any(f => f.region == reg && Is(f));
        /// <summary>Over - or never held this season (no Division 2, or a save from mid-playoffs before the cup existed).</summary>
        public static bool Done(int reg) => !Held(reg) || S.fixtures.Any(f => f.region == reg && f.stage == "Cup Final" && f.played);

        static List<int> Seeds(int reg)
        {
            while (S.d2Seeds.Count < Regions.Count) S.d2Seeds.Add("");
            return string.IsNullOrEmpty(S.d2Seeds[reg]) ? new List<int>() : S.d2Seeds[reg].Split(',').Select(int.Parse).ToList();
        }

        static void Add(int reg, int round, string stage, int bo, int a, int b) =>
            S.fixtures.Add(new Fixture { week = League.Weeks + round, a = a, b = b, stage = stage, region = reg, div = 1, bo = bo });

        /// <summary>Draws round one for a region (when its Division 2 has a full, played table).</summary>
        public static void Start(int reg)
        {
            var seeds = League.Standings(reg, 1);
            if (seeds.Count != 8 || seeds.All(t => League.T(t).wins + League.T(t).losses == 0)) return;
            while (S.d2Seeds.Count < Regions.Count) S.d2Seeds.Add("");
            S.d2Seeds[reg] = string.Join(",", seeds);
            for (int k = 0; k < 4; k++) Add(reg, 1, "Cup Swiss 1", 1, seeds[k], seeds[7 - k]);
            if (reg == League.MyRegion) League.Note($"The {Name} begins: Division 2's eight teams, Swiss stage then best-of-5 knockouts.");
        }

        public static int Wins(List<Fixture> swiss, int t) => swiss.Count(f => f.played && Win(f) == t);
        public static int Losses(List<Fixture> swiss, int t) => swiss.Count(f => f.played && Lose(f) == t);

        /// <summary>Once the current round is played, draws the next one (or pays out after the final). A line for your team, if any.</summary>
        public static string Advance(int reg)
        {
            var fx = Of(reg);
            if (fx.Count == 0) return "";
            if (Done(reg)) return Payout(reg);
            int round = fx.Max(f => f.week) - League.Weeks;
            var cur = fx.Where(f => f.week == League.Weeks + round).ToList();
            if (cur.Any(f => !f.played)) return "";
            var seeds = Seeds(reg);
            int Seed(int t) => seeds.IndexOf(t);
            var swiss = fx.Where(f => f.stage.StartsWith("Cup Swiss")).ToList();
            int next = round + 1;
            if (round == 1 || round == 2)
            {
                // pairs on the same record, best seed against worst; 2-0 and 0-2 sit out
                var alive = seeds.Where(t => Wins(swiss, t) < 2 && Losses(swiss, t) < 2).ToList();
                foreach (var grp in alive.GroupBy(t => Wins(swiss, t)).OrderByDescending(g => g.Key))
                {
                    var list = grp.OrderBy(Seed).ToList();
                    // a match that can send its winner to the knockouts (1-0 v 1-0, 1-1 v 1-1) is best of 3
                    int bo = grp.Key >= 1 ? 3 : 1;
                    for (int i = 0; i < list.Count / 2; i++) Add(reg, next, "Cup Swiss " + next, bo, list[i], list[list.Count - 1 - i]);
                }
            }
            else if (round == 3)
            {
                var top4 = seeds.Where(t => Wins(swiss, t) >= 2).OrderBy(t => Losses(swiss, t)).ThenBy(Seed).Take(4).ToList();
                if (top4.Count == 4) { Add(reg, next, "Cup Semifinal", 5, top4[0], top4[3]); Add(reg, next, "Cup Semifinal", 5, top4[1], top4[2]); }
            }
            else if (round == 4)
            {
                Add(reg, next, "Cup Final", 5, Win(cur[0]), Win(cur[1]));
                if (reg == League.MyRegion) League.Note($"{Name} final: {League.T(Win(cur[0])).tag} v {League.T(Win(cur[1])).tag}, best of 5.");
            }
            return "";
        }

        /// <summary>Where a team finished: 0 champion, 1 runner-up, 2 semifinal, 3 out at 1-2, 4 out at 0-2, -1 not in it.</summary>
        public static int Finish(int reg, int t)
        {
            var fx = Of(reg);
            if (!fx.Any(f => f.a == t || f.b == t)) return -1;
            var fin = fx.FirstOrDefault(f => f.stage == "Cup Final" && f.played);
            if (fin != null) { if (Win(fin) == t) return 0; if (Lose(fin) == t) return 1; }
            if (fx.Any(f => f.stage == "Cup Semifinal" && (f.a == t || f.b == t))) return 2;
            var swiss = fx.Where(f => f.stage.StartsWith("Cup Swiss")).ToList();
            return Wins(swiss, t) == 1 ? 3 : 4;
        }

        static string Payout(int reg)
        {
            string key = "," + reg + ",";
            if (("," + S.d2Paid + ",").Contains(key)) return "";
            S.d2Paid = string.IsNullOrEmpty(S.d2Paid) ? reg.ToString() : S.d2Paid + "," + reg;
            string mine = "";
            foreach (var t in Seeds(reg))
            {
                int k = Finish(reg, t); if (k < 0) continue;
                var team = League.T(t);
                team.gold += Prize[k]; team.fans += Fans[k];
                if (k == 0) League.AwardTitle(t);
                if (t == S.myTeam)
                {
                    string[] place = { "won the", "were runners-up in the", "reached the semifinals of the", "went out 1-2 in the Swiss stage of the", "went out 0-2 in the Swiss stage of the" };
                    mine = $"You {place[k]} {Name}: +{Prize[k]} G, +{Fans[k]} fans.";
                }
            }
            var fin = Of(reg).First(f => f.stage == "Cup Final");
            if (reg == League.MyRegion) League.Note($"{League.T(Win(fin)).name} win the {Name}!");
            return mine;
        }

        /// <summary>The record a team took into a Swiss round (for the bracket: "1-0").</summary>
        public static string RecordBefore(int reg, int t, int week)
        {
            var swiss = Of(reg).Where(f => f.stage.StartsWith("Cup Swiss") && f.week < week).ToList();
            return $"{Wins(swiss, t)}-{Losses(swiss, t)}";
        }
    }
}
