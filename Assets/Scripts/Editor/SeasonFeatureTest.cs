using System.Linq;
using System.Text;

namespace ClutchLeague.EditorTools
{
    /// <summary>
    /// Season features check (2026-11-25): from the loaded save, NewSeason + the window, then regular-season weeks
    /// the way Game.FinishRound / AfterRound play them (your league in full, the rest quick), with season goals,
    /// the academy, the All-Star break and the record book. Changes League.S in memory only (don't save).
    /// </summary>
    public static class SeasonFeatureTest
    {
        public static string ToNewSeason()
        {
            if (!League.Load()) return "no save";
            var S = League.S;
            if (S.phase == 2) League.NewSeason();
            while (S.phase == 3) League.WindowWeek();
            return $"season {S.season} week {S.week} phase {S.phase}; goals: " + string.Join(" | ", Objectives.Current.Select(g => g.text));
        }

        public static string PlayWeek()
        {
            var S = League.S; var sb = new StringBuilder();
            int week = S.week;
            var all = S.fixtures.Where(x => !x.played && x.week == week).ToList();
            bool Mine(Fixture x) => (x.region == League.MyRegion && x.div == League.MyDiv) || x.a == S.myTeam || x.b == S.myTeam;
            foreach (var f in all.Where(x => !Mine(x))) LeagueSim.QuickSeries(f);
            foreach (var f in all.Where(Mine)) { foreach (var t in new[] { f.a, f.b }) if (t != S.myTeam) League.AiSetLineup(t); LeagueSim.PlaySeries(f, false, false); }
            League.EndWeek();
            S.week++;
            string goals = Objectives.Check(S.week > League.Weeks);
            var star = AllStars.Run(week);
            var mf = all.FirstOrDefault(x => x.a == S.myTeam || x.b == S.myTeam);
            sb.AppendLine($"week {week}: your series {(mf == null ? "-" : $"{League.T(mf.a).tag} {mf.sa}-{mf.sb} {League.T(mf.b).tag}")}; academy {League.Mine.academyW}-{League.Mine.academyL}; records {S.records.Count}");
            if (goals != "") sb.AppendLine("  goals: " + goals.Replace("\n", " | "));
            if (star != null) sb.AppendLine($"  ALL-STARS: {Regions.Code[star.regions[0]]} {star.sim.score[0]}-{star.sim.score[1]} {Regions.Code[star.regions[1]]}; {star.mine}; " +
                string.Join(", ", star.fives[0].Select(x => $"{x.p.name} {x.vote}%")));
            sb.AppendLine("  goal progress: " + string.Join(" | ", Objectives.Current.Select(g => g.text + " " + Objectives.ProgressText(g))));
            return sb.ToString();
        }

        public static string SignAcademy()
        {
            var S = League.S;
            var fa = S.players.Where(p => p.teamIdx < 0 && !p.retired && p.age <= Academy.MaxAge).OrderByDescending(p => p.stars).ThenByDescending(p => p.Overall).Take(3).ToList();
            var sb = new StringBuilder();
            int before = Business.Budget(S.myTeam).wages;
            foreach (var p in fa) { if (Academy.CanSign(p, out var why)) { Academy.Sign(p); sb.Append($"signed {p.name} ({p.age}, {p.stars}*, lvl {p.Overall:0}, {p.salary} G/wk); "); } else sb.Append($"{p.name}: {why}; "); }
            sb.Append($"wages {before} -> {Business.Budget(S.myTeam).wages}");
            return sb.ToString();
        }

        public static string Records()
        {
            var S = League.S;
            return string.Join("\n", ClutchLeague.Records.Books.Select(b => { var r = ClutchLeague.Records.Get(b.key); return r == null ? b.name + ": -" : $"{b.name}: {ClutchLeague.Records.Show(b.key, r.value)} {r.who} ({r.team})"; }))
                + "\nhall: " + string.Join(", ", S.hall.Select(h => $"{h.name} (legacy {h.legacy:0}, {h.titles} titles)"));
        }
    }
}
