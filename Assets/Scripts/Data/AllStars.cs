using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ClutchLeague
{
    /// <summary>
    /// The mid-season All-Star break (2026-11-25, user: "mid season event"). After week AtWeek of the regular season
    /// the fans vote an All-Star five per region from Division 1 (each position: the three best candidates by overall,
    /// season game score and their own fanbase, shares by vote), and your region's five play another region's in a
    /// showmatch (played in full, AutoDraft, all-star coaches). Every All-Star: +PlayerFans fans, fired up for the next
    /// match (moodWeek +1), and their club gets ClubPay G; the showmatch MVP gets MvpFans more; the winning side's
    /// clubs get WinPay G each. No calendar week is used. Result shown after the round (Game.pendingAllStar).
    /// </summary>
    public static class AllStars
    {
        public static int AtWeek => Mathf.Max(2, League.Weeks / 2);
        public const int ClubPay = 400, WinPay = 300, PlayerFans = 250, MvpFans = 400;
        static LeagueSave S => League.S;

        public class Result
        {
            public List<(PlayerData p, int vote, List<(PlayerData p, int vote)> others)>[] fives = new List<(PlayerData, int, List<(PlayerData, int)>)>[2];
            public int[] regions = new int[2];
            public MatchSim sim;
            public string mine = "";
        }

        static float Appeal(PlayerData p) => p.Overall + 2.5f * p.SeasonAvgScore + 4f * Mathf.Log10(p.fans + 10f);

        /// <summary>The region's All-Star five by fan vote: for each position the winner, their share and the runners-up.</summary>
        public static List<(PlayerData p, int vote, List<(PlayerData p, int vote)> others)> Vote(int region)
        {
            var five = new List<(PlayerData, int, List<(PlayerData, int)>)>();
            for (int slot = 0; slot < League.TeamSize; slot++)
            {
                var cands = S.players.Where(p => !p.retired && p.teamIdx >= 0 && p.position == slot && League.T(p.teamIdx).region == region && League.T(p.teamIdx).div == 0)
                                     .OrderByDescending(Appeal).Take(3).ToList();
                if (cands.Count == 0) continue;
                var w = cands.Select(p => Mathf.Exp((Appeal(p) - Appeal(cands[0])) / 6f)).ToList();
                float sum = w.Sum();
                var votes = cands.Select((p, i) => (p, Mathf.RoundToInt(w[i] / sum * 100f))).ToList();
                five.Add((votes[0].p, votes[0].Item2, votes.Skip(1).ToList()));
            }
            return five;
        }

        /// <summary>Holds the break if this week is the one; returns the result to show (null if not this week).</summary>
        public static Result Run(int playedWeek)
        {
            if (S.phase != 0 || playedWeek != AtWeek || S.allStarSeason == S.season) return null;
            S.allStarSeason = S.season;
            int mine = League.MyRegion;
            int other = (mine + 1 + S.season) % Regions.Count; if (other == mine) other = (other + 1) % Regions.Count;
            var res = new Result();
            res.regions[0] = mine; res.regions[1] = other;
            res.fives[0] = Vote(mine); res.fives[1] = Vote(other);
            if (res.fives[0].Count < League.TeamSize || res.fives[1].Count < League.TeamSize) return null;
            var pa = res.fives[0].Select(x => x.p).ToList(); var pb = res.fives[1].Select(x => x.p).ToList();
            var coach = new CoachData { name = "All-Star", banPick = 75, gamePlan = 75, sweetTalk = 60, research = 70, training = 60, strat = 2 };
            var d = DraftAI.AutoDraft(pa, pb, coach, coach, 0.7f, 0.7f);
            var sim = new MatchSim(new[] { pa, pb }, new[] { d.Lineup(0), d.Lineup(1) }, S.seed + S.season * 313 + 77);
            sim.recordEvents = false;
            sim.RunToEnd();
            res.sim = sim;
            var mvp = sim.Mvp();
            for (int side = 0; side < 2; side++)
                foreach (var x in res.fives[side])
                {
                    x.p.fans += PlayerFans; x.p.moodWeek = 1;
                    League.T(x.p.teamIdx).gold += ClubPay + (sim.winner == side ? WinPay : 0);
                }
            if (mvp != null) mvp.player.fans += MvpFans;
            var myStars = res.fives.SelectMany(f => f).Where(x => x.p.teamIdx == S.myTeam).Select(x => x.p.name).ToList();
            res.mine = myStars.Count > 0 ? $"Your All-Stars: {string.Join(", ", myStars)} (+{ClubPay * myStars.Count} G to the club)." : "None of your players made the All-Star team this year.";
            League.Note($"All-Star showdown: {Regions.Code[mine]} {sim.score[0]} - {sim.score[1]} {Regions.Code[other]}, {(sim.winner == 0 ? Regions.Code[mine] : Regions.Code[other])} win. MVP {mvp?.player.name}.");
            return res;
        }
    }
}
