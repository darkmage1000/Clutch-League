using System.Linq;
using System.Text;

namespace ClutchLeague.EditorTools
{
    /// <summary>
    /// Contenders Cup check (2026-11-25): rewinds the loaded save to the end of its regular season (drops the playoff /
    /// cup / international fixtures), starts the playoffs and plays phase 1 week by week with quick series, the way
    /// Game.AfterRound does, then lists a region's cup and what it paid. Changes League.S in memory only (don't save).
    /// </summary>
    public static class CupTest
    {
        public static string Run(int region = 0)
        {
            if (!League.Load()) return "no save";
            var S = League.S;
            S.fixtures.RemoveAll(f => f.stage != "");
            S.phase = 0; S.week = League.Weeks + 1; S.worldsSeeds = S.cupSeeds = ""; S.d2Paid = ""; S.d2Seeds.Clear();
            var gold = S.teams.Select(t => t.gold).ToArray();
            League.StartPlayoffs();
            var sb = new StringBuilder();
            string mineLine = "";
            for (int guard = 0; guard < 12; guard++)
            {
                foreach (var f in S.fixtures.Where(x => !x.played && x.week == S.week).ToList()) LeagueSim.QuickSeries(f);
                string m = League.MakeFinals();
                if (m != "") mineLine = m;
                if (League.AllFinalsPlayed) { sb.AppendLine($"phase 1 over after week {S.week} (playoffs + cups)"); break; }
                S.week++;
            }
            foreach (var f in Cups.Of(region).OrderBy(f => f.week))
                sb.AppendLine($"W{f.week} {f.stage} Bo{League.BestOf(f)}: {League.T(f.a).tag} {f.sa}-{f.sb} {League.T(f.b).tag}" + (f.stage.Contains("Swiss") ? $"  (records {Cups.RecordBefore(region, f.a, f.week)} / {Cups.RecordBefore(region, f.b, f.week)})" : ""));
            sb.AppendLine("payouts (gold change, finish):");
            foreach (var t in League.Standings(region, 1))
                sb.AppendLine($"  {League.T(t).tag}: +{League.T(t).gold - gold[t]} G, finish {Cups.Finish(region, t)}");
            sb.AppendLine("cups held: " + string.Join(", ", Enumerable.Range(0, Regions.Count).Select(r => $"{Regions.Code[r]} {Cups.Of(r).Count} matches, done {Cups.Done(r)}")));
            sb.AppendLine("div 1 final region 0: " + (League.Champion(region) >= 0 ? League.T(League.Champion(region)).tag : "-") + "; my line: " + mineLine);
            return sb.ToString();
        }
    }
}
