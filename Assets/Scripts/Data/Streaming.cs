using System.Linq;
using UnityEngine;

namespace ClutchLeague
{
    /// <summary>
    /// Players stream. Each player has their own fanbase (`PlayerData.fans`): it starts from how good they are and
    /// grows from streaming and from how they play (kills, wins, MVPs in RecordGame); 0.5% drift away each week.
    /// Hours a week: in season the starters stream a little (they're practising) and the bench a lot; in the
    /// off-season (transfer window, or a team out of the internationals) everyone streams. A stream earns
    /// hours x viewers x GoldPerViewerHour, viewers = 5 + 3% of the player's fans; the org keeps `OrgCut` of it
    /// (Business.Budget "streaming") and a little of the audience becomes team fans.
    /// </summary>
    public static class Streaming
    {
        public const int StarterHours = 4, BenchHours = 14, OffSeasonHours = 18;
        public const float GoldPerViewerHour = 0.35f;
        public const float OrgCut = 0.5f;
        public const float FanDrift = 0.995f;

        /// <summary>A new player's fanbase: nobody knows a 45-overall rookie, everybody knows an 85.</summary>
        public static int StartFans(PlayerData p, System.Random r) => Mathf.Max(20, Mathf.RoundToInt(Mathf.Pow(Mathf.Max(0f, p.Overall - 45f), 2f) * 1.5f * (0.7f + 0.6f * (float)r.NextDouble())));

        static bool Starter(PlayerData p) => p.teamIdx >= 0 && League.T(p.teamIdx).roster.IndexOf(p.id) < League.TeamSize;

        /// <summary>Is it the off-season for this team (window, season over, or its season is over during the internationals)?</summary>
        public static bool OffSeason(int t)
        {
            var S = League.S;
            return S.phase == 2 || S.phase == 3 || (S.phase == 4 && !Internationals.InEvent(t));
        }

        public static int Hours(PlayerData p)
        {
            if (p.teamIdx < 0 || p.retired) return 0;
            if (OffSeason(p.teamIdx)) return OffSeasonHours;
            return Starter(p) ? StarterHours : BenchHours;
        }

        public static float Viewers(PlayerData p) => 5f + p.fans * 0.03f;

        /// <summary>What this player's streams make in a week (all of it; the org keeps OrgCut).</summary>
        public static int Earned(PlayerData p) => Mathf.RoundToInt(Hours(p) * Viewers(p) * GoldPerViewerHour);

        /// <summary>The org's cut of its players' streams this week.</summary>
        public static int OrgIncome(int t) => Mathf.RoundToInt(League.T(t).roster.Sum(id => Earned(League.P(id))) * OrgCut);

        /// <summary>
        /// One week of streaming for everyone on a team: player fans grow with hours and audience, drift a little,
        /// and some viewers become team fans. `pay` = also pay the org's cut (window weeks, when the books don't tick).
        /// </summary>
        public static void Week(bool pay)
        {
            var S = League.S;
            for (int t = 0; t < S.teams.Count; t++)
            {
                var team = S.teams[t];
                float toTeam = 0f;
                foreach (var id in team.roster)
                {
                    var p = League.P(id);
                    int h = Hours(p);
                    float v = Viewers(p);
                    p.fans = Mathf.Max(20, Mathf.RoundToInt(p.fans * FanDrift + h * (0.6f + v * 0.02f)));
                    toTeam += h * v * 0.005f;
                }
                team.fans += Mathf.RoundToInt(toTeam);
                if (pay) team.gold += OrgIncome(t);
            }
        }

        /// <summary>Fans a player wins in a game: kills, the result, MVP.</summary>
        public static int GameFans(int kills, bool won, bool mvp) => kills * 3 + (won ? 12 : 4) + (mvp ? 40 : 0);
    }
}
