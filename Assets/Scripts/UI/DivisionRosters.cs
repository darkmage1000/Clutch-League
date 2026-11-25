using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ClutchLeague
{
    /// <summary>
    /// Standings > ROSTERS (2026-11-24): every team of the division shown in table order, starters by position then
    /// the bench, with each player's level (your scouts' estimate for other teams), age, potential and best champion.
    /// Tap a player for the profile.
    /// </summary>
    public partial class Game
    {
        static bool standingsRosters;

        void DivisionRosters(Transform right, int reg, int div)
        {
            var S = League.S;
            string dim = U.Hex(U.Dim);
            var list = U.Scroll(right, out var sr, 4);
            ((RectTransform)sr.transform).Fill(16, 16, 16, 80);
            var teams = League.Standings(reg, div);
            int rank = 1;
            foreach (int ti in teams)
            {
                var T = League.T(ti);
                bool mine = ti == S.myTeam;
                // team header: place, colour, name, record, average level of the starting five
                var starters = T.roster.Take(League.TeamSize).Select(League.P).ToList();
                float avg = starters.Count > 0 ? (float)starters.Average(p => mine ? p.RoleOverall(p.position) : League.OverallSeen(p)) : 0;
                var head = U.Box(list, new Color(T.r, T.g, T.b, mine ? 0.32f : 0.2f), U.Square, "Team");
                head.Size(52);
                var dot = U.Box(head.transform, T.Color, U.Circle); dot.rectTransform.At(0, 0.5f, 14, 0, 18, 18, 0, 0.5f);
                Cell(head.transform, $"<b>{rank}. {T.name}</b>{(mine ? $"  <size=18><color=#{dim}>YOU</color></size>" : "")}", 30, 420, 26, U.Text, false);
                var rec = U.Label(head.transform, $"{T.wins}-{T.losses}   <size=19><color=#{dim}>avg lvl</color></size> <b>{avg:0}</b>", 22, U.Text, TextAnchor.MiddleRight);
                rec.rectTransform.Fill(0, 0, 14, 0);
                for (int i = 0; i < T.roster.Count; i++)
                {
                    var p = League.P(T.roster[i]);
                    bool bench = i >= League.TeamSize;
                    var row = U.Box(list, new Color(1, 1, 1, i % 2 == 0 ? 0.035f : 0f), U.Square, "Player");
                    row.Size(42);
                    int lvl = mine ? Mathf.RoundToInt(p.RoleOverall(p.position)) : League.OverallSeen(p);
                    int best = p.BestChamp();
                    Cell(row.transform, bench ? "SUB" : SlotShort[i], 0, 60, 18, bench ? U.Dim : U.Accent, true);
                    Cell(row.transform, $"<b>{p.name}</b>{(bench ? $" <size=16><color=#{dim}>{SlotShort[p.position]}</color></size>" : "")}", 62, 210, 22, bench ? U.Dim : U.Text, false);
                    Cell(row.transform, $"{(mine ? "" : "~")}{lvl}", 278, 70, 22, U.TierColor(PlayerData.TierOf(lvl)), true);
                    Cell(row.transform, $"<color=#{dim}>age</color> {p.age}", 350, 90, 19, U.Text, false);
                    Cell(row.transform, StarStr(mine ? p.stars : League.StarsSeen(p)), 440, 110, 17, U.Text, false);
                    Cell(row.transform, best >= 0 ? $"{Champions.Get(best).name} <color=#{dim}>{p.mastery[best]}</color>" : "", 556, 170, 19, U.Text, false);
                    ProfileTap(row, p);
                }
                var gap = U.Rect(list, "Gap"); gap.Size(12);
                rank++;
            }
        }
    }
}
