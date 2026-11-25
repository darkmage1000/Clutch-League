using System.Collections.Generic;
using System.Linq;

namespace ClutchLeague
{
    /// <summary>
    /// Regional playoffs in the career's tournament style. Each round is a week; the next round is drawn once the
    /// current one is played. The last match is always "Final" (best of five).
    ///   Single elimination: top 4, semis, final.
    ///   Double elimination: top 4; upper semis, upper final + lower round, lower final, grand final.
    ///   Swiss: all 8; three rounds paired by record (2-0 go through, 0-2 go out), the best 4 play semis and a final.
    ///   Groups: top 6 in two groups of three (round robin), top two of each into crossed semis, final.
    /// </summary>
    public static class Playoffs
    {
        public static int Qualifiers(int format) => format == 2 ? 8 : format == 3 ? 6 : 4;

        public static string Describe(int format) => format switch
        {
            1 => "Top 4 go to a double-elimination bracket (lose twice and you're out). Final best of 5.",
            2 => "Everyone plays a 3-round Swiss stage; the best 4 go to semifinals. Final best of 5.",
            3 => "Top 6 split into two groups of three; the top two of each go to semifinals. Final best of 5.",
            _ => "Top 4 go to the playoffs: semifinals best of 3, final best of 5.",
        };

        static LeagueSave S => League.S;
        static int Format => S.settings.tourney;
        static List<Fixture> Played(int region) => S.fixtures.Where(f => f.region == region && f.div == 0 && f.stage != "").ToList();   // Division 2's cup is div 1
        static int Win(Fixture f) => f.sa > f.sb ? f.a : f.b;
        static int Lose(Fixture f) => f.sa > f.sb ? f.b : f.a;

        static void Add(int region, int round, string stage, int a, int b) =>
            S.fixtures.Add(new Fixture { week = League.Weeks + round, a = a, b = b, stage = stage, region = region });

        public static void Start(int region)
        {
            var seeds = League.Standings(region);
            while (S.seedOrder.Count < Regions.Count) S.seedOrder.Add("");
            S.seedOrder[region] = string.Join(",", seeds);       // playoff seeding, kept for later rounds
            switch (Format)
            {
                case 1:
                    Add(region, 1, "Upper semi", seeds[0], seeds[3]); Add(region, 1, "Upper semi", seeds[1], seeds[2]); break;
                case 2:
                    for (int k = 0; k < 4; k++) Add(region, 1, "Swiss 1", seeds[k], seeds[7 - k]);
                    break;
                case 3:
                    // group A: 1, 4, 5 - group B: 2, 3, 6; round 1 is the two lower seeds of each
                    Add(region, 1, "Group A", seeds[3], seeds[4]); Add(region, 1, "Group B", seeds[2], seeds[5]); break;
                default:
                    Add(region, 1, "Semifinal", seeds[0], seeds[3]); Add(region, 1, "Semifinal", seeds[1], seeds[2]); break;
            }
        }

        static List<int> Seeds(int region) => S.seedOrder[region].Split(',').Select(int.Parse).ToList();
        static int SeedOf(int region, int t) => Seeds(region).IndexOf(t);

        public static bool Done(int region) => S.fixtures.Any(f => f.region == region && f.div == 0 && f.stage == "Final" && f.played);

        /// <summary>When the current round is finished, draws the next one. Returns false when nothing changed.</summary>
        public static bool Advance(int region)
        {
            if (Done(region)) return false;
            var po = Played(region);
            int round = po.Count == 0 ? 0 : po.Max(f => f.week) - League.Weeks;
            if (po.Where(f => f.week == League.Weeks + round).Any(f => !f.played)) return false;
            var cur = po.Where(f => f.week == League.Weeks + round).ToList();
            var seeds = Seeds(region);
            int next = round + 1;
            switch (Format)
            {
                case 1:
                    if (round == 1)
                    {
                        Add(region, next, "Upper final", Win(cur[0]), Win(cur[1]));
                        Add(region, next, "Lower round", Lose(cur[0]), Lose(cur[1]));
                    }
                    else if (round == 2)
                    {
                        var uf = cur.First(f => f.stage == "Upper final"); var lr = cur.First(f => f.stage == "Lower round");
                        Add(region, next, "Lower final", Lose(uf), Win(lr));
                    }
                    else if (round == 3)
                    {
                        var uf = po.First(f => f.stage == "Upper final");
                        Add(region, next, "Final", Win(uf), Win(cur[0]));
                    }
                    break;
                case 2:
                {
                    var swiss = po.Where(f => f.stage.StartsWith("Swiss")).ToList();
                    int W(int t) => swiss.Count(f => Win(f) == t);
                    int L(int t) => swiss.Count(f => Lose(f) == t);
                    if (round <= 2)
                    {
                        // pair teams on the same record, best seed against worst seed within it; 2-0 and 0-2 sit out
                        var alive = seeds.Where(t => W(t) < 2 && L(t) < 2).ToList();
                        foreach (var grp in alive.GroupBy(t => W(t)).OrderByDescending(g => g.Key))
                        {
                            var list = grp.OrderBy(t => SeedOf(region, t)).ToList();
                            for (int i = 0; i < list.Count / 2; i++) Add(region, next, "Swiss " + next, list[i], list[list.Count - 1 - i]);
                        }
                    }
                    else if (round == 3)
                    {
                        var top4 = seeds.Where(t => W(t) >= 2).OrderBy(t => L(t)).ThenBy(t => SeedOf(region, t)).Take(4).ToList();
                        Add(region, next, "Semifinal", top4[0], top4[3]); Add(region, next, "Semifinal", top4[1], top4[2]);
                    }
                    else if (round == 4) Add(region, next, "Final", Win(cur[0]), Win(cur[1]));
                    break;
                }
                case 3:
                {
                    int[] A = { seeds[0], seeds[3], seeds[4] }, B = { seeds[1], seeds[2], seeds[5] };
                    if (round == 1) { Add(region, next, "Group A", A[0], A[2]); Add(region, next, "Group B", B[0], B[2]); }
                    else if (round == 2) { Add(region, next, "Group A", A[0], A[1]); Add(region, next, "Group B", B[0], B[1]); }
                    else if (round == 3)
                    {
                        var ra = GroupRank(region, "Group A", A); var rb = GroupRank(region, "Group B", B);
                        Add(region, next, "Semifinal", ra[0], rb[1]); Add(region, next, "Semifinal", rb[0], ra[1]);
                    }
                    else if (round == 4) Add(region, next, "Final", Win(cur[0]), Win(cur[1]));
                    break;
                }
                default:
                    if (round == 1) Add(region, next, "Final", Win(cur[0]), Win(cur[1]));
                    break;
            }
            return true;
        }

        static List<int> GroupRank(int region, string stage, int[] teams)
        {
            var fx = S.fixtures.Where(f => f.region == region && f.div == 0 && f.stage == stage && f.played).ToList();
            int Wins(int t) => fx.Count(f => Win(f) == t);
            int Diff(int t) => fx.Where(f => f.a == t).Sum(f => f.sa - f.sb) + fx.Where(f => f.b == t).Sum(f => f.sb - f.sa);
            return teams.OrderByDescending(Wins).ThenByDescending(Diff).ThenBy(t => SeedOf(region, t)).ToList();
        }
    }
}
