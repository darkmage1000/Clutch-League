using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ClutchLeague
{
    [Serializable]
    public class Goal
    {
        public string kind, text;
        public bool board;            // the board's (owner's investors) or the sponsor's
        public int target, progress, reward, fans, season, player = -1;
        public float start;           // e.g. the player's overall when the goal was set
        public bool done, failed;
    }

    /// <summary>
    /// Season goals (2026-11-25, user: "sponsor goals and board objectives"). When a season starts the board sets two
    /// (a finish that fits the squad - top N, playoffs, promotion or staying up - and one of: develop a young player /
    /// grow the fanbase) and the sponsor sets two (win series, win games, drakes, MVPs, quick wins, fans), paid the
    /// moment they're met; the sponsor's pay more with a bigger sponsor. Placement goals are judged when the regular
    /// season ends, the rest when the season ends. Kept in LeagueSave.goals (this season's only).
    /// </summary>
    public static class Objectives
    {
        static LeagueSave S => League.S;
        public static IEnumerable<Goal> Current => S.goals.Where(g => g.season == S.season);

        /// <summary>Sets this season's goals if they aren't set yet.</summary>
        public static void EnsureSeason()
        {
            if (S == null || S.myTeam < 0 || S.phase != 0 || Current.Any()) return;
            S.goals.RemoveAll(g => g.season < S.season);
            var r = new System.Random(S.seed + S.season * 4271);
            var me = League.Mine; int tier = Mathf.Clamp(me.org.sponsorTier, 1, 5);
            // where the squad should finish: its rank by team rating in its division
            var div = League.Standings(League.MyRegion, League.MyDiv);
            int expect = div.OrderByDescending(League.TeamRating).ToList().IndexOf(S.myTeam) + 1;
            int n = div.Count;
            Goal B(string kind, string text, int target, int reward, int fans = 0) => new Goal { board = true, kind = kind, text = text, target = target, reward = reward, fans = fans, season = S.season };
            Goal P(string kind, string text, int target, int reward, int fans = 0) => new Goal { board = false, kind = kind, text = text, target = target, reward = reward, fans = fans, season = S.season };
            if (League.MyDiv == 1)
                S.goals.Add(expect <= Regions.Swap + 1 ? B("place", $"Win promotion: finish top {Regions.Swap}", Regions.Swap, 2500, 300) : B("place", $"Finish in the top {Mathf.Min(n, expect)}", Mathf.Min(n, expect), 1500, 150));
            else
            {
                int q = Playoffs.Qualifiers(S.settings.tourney);
                bool everyone = q >= n;   // Swiss playoffs: all eight go - the board wants a high seed instead
                if (expect <= 2) S.goals.Add(B("place", "Finish top 2 in the regular season", 2, 3000, 400));
                else if (everyone && expect <= 5) S.goals.Add(B("place", "Finish top 4: a high playoff seed", 4, 2000, 250));
                else if (everyone) S.goals.Add(B("place", $"Finish in the top {Mathf.Min(n - 1, expect)}", Mathf.Min(n - 1, expect), 1500, 150));
                else if (expect <= q + 1) S.goals.Add(B("place", $"Make the playoffs: finish top {q}", q, 2000, 250));
                else S.goals.Add(B("place", $"Stay up: finish above the bottom {Regions.Swap}", n - Regions.Swap, 1500, 100));
            }
            var young = League.Starters(S.myTeam).Concat(me.roster.Skip(League.TeamSize).Select(League.P)).Where(p => p.age <= 21 && Growth.Grows(p)).OrderByDescending(p => p.stars).FirstOrDefault();
            if (young != null && r.NextDouble() < 0.6)
                S.goals.Add(new Goal { board = true, kind = "develop", text = $"Develop {young.name}: +6 overall this season", target = 6, reward = 1200, season = S.season, player = young.id, start = young.Overall });
            else
            {
                int goalFans = Mathf.RoundToInt(me.fans * 1.25f / 100f) * 100;
                S.goals.Add(B("fans", $"Grow the fanbase to {goalFans}", goalFans, 1200));
            }
            // the sponsor: two of these, paid by sponsor tier
            var opts = new List<Goal>
            {
                P("series", $"Win {League.Weeks / 2 + 1} series", League.Weeks / 2 + 1, 350 * tier, 100),
                P("games", $"Win {League.Weeks + 2} games", League.Weeks + 2, 300 * tier, 100),
                P("drakes", "Take 8 drakes", 8, 300 * tier, 80),
                P("mvp", "Have the MVP in 6 games", 6, 300 * tier, 120),
                P("fastwin", "Win 2 games in under 18 minutes", 2, 350 * tier, 150),
                P("kills", "Get 150 kills across your games", 150, 300 * tier, 150),
            };
            foreach (var g in opts.OrderBy(_ => r.Next()).Take(2)) S.goals.Add(g);
            League.Note("New season goals from the board and your sponsor - see the GOALS box.");
        }

        /// <summary>A series of yours finished.</summary>
        public static void OnSeries(Fixture f)
        {
            int me = S.myTeam; if (f.a != me && f.b != me) return;
            int myW = f.a == me ? f.sa : f.sb, thW = f.a == me ? f.sb : f.sa;
            foreach (var g in Current.Where(g => !g.done && !g.failed))
            {
                if (g.kind == "series" && myW > thW) g.progress++;
                if (g.kind == "games") g.progress += myW;
            }
        }

        /// <summary>A game of yours finished (played in full).</summary>
        public static void OnGame(MatchSim sim, int blue, int red)
        {
            int me = S.myTeam; if (sim == null || (blue != me && red != me)) return;
            int side = blue == me ? 0 : 1;
            var mvp = sim.Mvp();
            foreach (var g in Current.Where(g => !g.done && !g.failed))
            {
                if (g.kind == "drakes") g.progress += sim.drakesTaken[side];
                if (g.kind == "mvp" && mvp != null && mvp.team == side) g.progress++;
                if (g.kind == "fastwin" && sim.winner == side && sim.time < 18f * 60f) g.progress++;
                if (g.kind == "kills") g.progress += sim.score[side];
            }
        }

        /// <summary>How far along a goal is right now (live for fans, development and the table).</summary>
        public static int Progress(Goal g)
        {
            switch (g.kind)
            {
                case "fans": return League.Mine.fans;
                case "develop": { var p = S.players.FirstOrDefault(x => x.id == g.player); return p == null || p.teamIdx != S.myTeam ? 0 : Mathf.Max(0, Mathf.FloorToInt(p.Overall - g.start)); }
                case "place": return League.Standings().IndexOf(S.myTeam) + 1;   // lower is better
                default: return g.progress;
            }
        }

        public static bool Met(Goal g) => g.kind == "place" ? false : Progress(g) >= g.target;

        /// <summary>Pays goals that are met; judges placement when the regular season is over, the rest at season end.
        /// Returns lines for the round results.</summary>
        public static string Check(bool regularOver = false, bool seasonOver = false)
        {
            var lines = new List<string>();
            var me = League.Mine;
            foreach (var g in Current.Where(g => !g.done && !g.failed))
            {
                bool met = Met(g) || (g.kind == "place" && regularOver && Progress(g) <= g.target);
                if (met)
                {
                    g.done = true; me.gold += g.reward; me.fans += g.fans;
                    string who = g.board ? "Board goal met" : "Sponsor goal met";
                    lines.Add($"{who}: {g.text}  +{g.reward} G" + (g.fans > 0 ? $", +{g.fans} fans" : ""));
                    League.Note($"{who}: {g.text} (+{g.reward} G).");
                }
                else if ((g.kind == "place" && regularOver) || seasonOver)
                {
                    g.failed = true;
                    lines.Add($"{(g.board ? "Board" : "Sponsor")} goal missed: {g.text}");
                    League.Note($"{(g.board ? "Board" : "Sponsor")} goal missed: {g.text}.");
                }
            }
            return string.Join("\n", lines);
        }

        public static string ProgressText(Goal g)
        {
            if (g.done) return "DONE";
            if (g.failed) return "missed";
            int p = Progress(g);
            return g.kind == "place" ? $"now #{p}" : $"{Mathf.Min(p, g.target)} / {g.target}";
        }
    }
}
