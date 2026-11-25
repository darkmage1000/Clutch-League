using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ClutchLeague
{
    /// <summary>
    /// Scrims (2026-11-25, user: "scrim offers during off season moments, extend the off season"). In any week you
    /// have no official match - the transfer window (now Transfers.WindowWeeks = 5), the season-over break, or once
    /// you're out of the playoffs / internationals - two clubs of about your strength offer a practice game
    /// (LeagueSave.scrimOffers, one scrim a week). A scrim is a full game, drafted by both coaches, that counts for
    /// nothing: your starters gain Mastery on the champion they played (more for a win), and you see what the other
    /// club picked. Not recorded in stats, standings or the record book.
    /// </summary>
    public static class Scrims
    {
        public const int Mastery = 5, MasteryWin = 3;
        static LeagueSave S => League.S;

        public class Result { public int opp; public MatchSim sim; public int side; public List<string> gains = new List<string>(); public string scout; }

        public static List<int> Offers => string.IsNullOrEmpty(S.scrimOffers) ? new List<int>() : S.scrimOffers.Split(',').Select(int.Parse).ToList();

        /// <summary>Two offers for this week, if you have no match and haven't been offered this week yet.</summary>
        public static void Offer()
        {
            string key = S.season + ":" + S.phase + ":" + (S.phase == 3 ? S.windowWeek : S.week);
            if (S.scrimKey == key) return;
            S.scrimKey = key;
            S.scrimOffers = "";
            if (S.myTeam < 0 || League.Mine.roster.Count < League.TeamSize) return;
            if (S.phase != 3 && S.phase != 2 && League.MyFixture() != null) return;
            var r = new System.Random(S.seed + key.GetHashCode());
            float mine = League.TeamRating(S.myTeam);
            var near = Enumerable.Range(0, S.teams.Count).Where(t => t != S.myTeam && League.T(t).roster.Count >= League.TeamSize && Mathf.Abs(League.TeamRating(t) - mine) < 9f)
                                 .OrderBy(_ => r.Next()).Take(2).ToList();
            S.scrimOffers = string.Join(",", near);
            if (near.Count > 0) League.Note($"Scrim offers: {string.Join(", ", near.Select(t => League.T(t).name))}.");
        }

        public static Result Play(int opp)
        {
            S.scrimOffers = "";
            int me = S.myTeam;
            League.AiSetLineup(opp);
            var pa = League.Starters(me); var pb = League.Starters(opp);
            var d = DraftAI.AutoDraft(pa, pb, League.T(me).coach, League.T(opp).coach, League.MetaRead(me), League.MetaRead(opp));
            var sim = new MatchSim(new[] { pa, pb }, new[] { d.Lineup(0), d.Lineup(1) }, S.seed + S.season * 911 + opp * 13 + S.week + S.windowWeek * 7);
            League.ApplyStaff(sim, me, opp, d.Lineup(0), d.Lineup(1));
            sim.recordEvents = false;
            sim.RunToEnd();
            var res = new Result { opp = opp, sim = sim, side = 0 };
            bool won = sim.winner == 0;
            foreach (var u in sim.teams[0])
            {
                var p = u.player; int c = u.champ.index;
                int before = p.mastery[c];
                p.mastery[c] = Mathf.Min(100, p.mastery[c] + Mastery + (won ? MasteryWin : 0));
                p.KeepMasteryCap(c);
                res.gains.Add($"{p.name}: {u.champ.name} mastery {before} -> {p.mastery[c]}");
            }
            res.scout = $"{League.T(opp).tag} picked " + string.Join(", ", sim.teams[1].Select(u => $"{u.champ.name} ({Champions.SlotName[u.slot]})"));
            League.Note($"Scrim vs {League.T(opp).name}: {(won ? "won" : "lost")} {sim.score[0]}-{sim.score[1]}. {res.scout}.");
            return res;
        }
    }
}
