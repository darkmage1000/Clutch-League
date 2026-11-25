using System.Linq;
using UnityEngine;

namespace ClutchLeague.EditorTools
{
    /// <summary>
    /// Games between real teams of the loaded save (2026-11-25): the AI reads players' real stats, which the
    /// AiTest teams (every stat equal) can't show. Plays n games between pairs of Division 1 teams of a region,
    /// drafted and staffed like league games, and reports the game shape and vision.
    /// </summary>
    public static class RealLeagueTest
    {
        public static string Run(int n = 6, int region = 0, int seed = 500)
        {
            if (!League.Load()) return "no save";
            var S = League.S;
            var teams = Enumerable.Range(0, S.teams.Count).Where(i => S.teams[i].region == region && S.teams[i].div == 0).ToList();
            float mins = 0, kills = 0, towers = 0, drakes = 0, cs = 0;
            var wards = new float[5]; var sweeps = 0f;
            for (int g = 0; g < n; g++)
            {
                int a = teams[g % teams.Count], b = teams[(g * 3 + 1) % teams.Count];
                if (a == b) b = teams[(g + 1) % teams.Count];
                var pa = League.Starters(a); var pb = League.Starters(b);
                var d = DraftAI.AutoDraft(pa, pb, League.T(a).coach, League.T(b).coach, League.MetaRead(a), League.MetaRead(b), x => { });
                var sim = new MatchSim(new[] { pa, pb }, new[] { d.Lineup(0), d.Lineup(1) }, seed + g);
                League.ApplyStaff(sim, a, b, d.Lineup(0), d.Lineup(1));
                sim.recordEvents = false;
                var placed = new int[10]; var seen = new System.Collections.Generic.HashSet<Ward>();
                while (!sim.over && sim.time < MatchSim.TimeCap + 1)
                {
                    sim.Step();
                    foreach (var w in sim.wards) if (w.owner != null && seen.Add(w)) placed[w.owner.cid]++;
                }
                for (int c = 0; c < 10; c++) wards[c % 5] += placed[c];
                mins += sim.time / 60f; kills += sim.score[0] + sim.score[1]; towers += sim.towersTaken[0] + sim.towersTaken[1];
                drakes += sim.drakesTaken[0] + sim.drakesTaken[1]; sweeps += sim.wardsSwept[0] + sim.wardsSwept[1];
                foreach (var t in sim.teams) foreach (var u in t) if (u.slot != 1 && u.slot != 4) cs += u.cs;
            }
            string[] pos = { "top", "jg", "mid", "bot", "sup" };
            return $"{n} games: {mins / n:0.0} min, kills {kills / n:0.0}, towers {towers / n:0.0}, drakes {drakes / n:0.0}, laner cs/min {cs / 6f / mins:0.0} | wards per player per game: "
                + string.Join(", ", Enumerable.Range(0, 5).Select(k => $"{pos[k]} {wards[k] / (2f * n):0.0}")) + $" | swept {sweeps / n:0.0}";
        }
    }
}
