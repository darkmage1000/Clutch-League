using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ClutchLeague
{
    /// <summary>
    /// The fans and the press (2026-11-25, user: "for every game show a fan vote by % for who they think will win,
    /// after we upset a team or get upset a news team asks some questions that can affect the team and fans, as well
    /// as every 3-4 weeks a news report on how the season is going").
    ///   Fan vote: what share of fans pick team a to win a series - quality (team rating, coach's draft), recent form
    ///     and popularity (fans lean toward the bigger club). Kept on the fixture when it's played (Fixture.vote), so
    ///     an upset is a win by the side fewer than UpsetLine percent of fans picked.
    ///   Press: after an upset in your series, Clutch Daily asks two questions; each answer moves fans, the
    ///     starters' mood for the next match (PlayerData.moodWeek), loyalty or money.
    ///   Report: every 3-4 weeks a season round-up (table, your form, the surprise and the letdown, player watch, the
    ///     biggest upset, other regions' leaders).
    /// </summary>
    public static class Media
    {
        public const string Outlet = "Clutch Daily";
        public const int UpsetLine = 40;   // a winner fewer than 40% of fans picked = an upset

        static LeagueSave S => League.S;
        static int Win(Fixture f) => f.sa > f.sb ? f.a : f.b;

        // ================================================================ FAN VOTE
        /// <summary>Percent of fans who pick team a (6-94). Played fixtures keep the vote from before the match.</summary>
        public static int Vote(Fixture f)
        {
            if (f.vote > 0) return f.vote;
            float ra = League.TeamRating(f.a) + (League.T(f.a).coach.draft - 70) * 0.08f;
            float rb = League.TeamRating(f.b) + (League.T(f.b).coach.draft - 70) * 0.08f;
            float p = 1f / (1f + Mathf.Exp(-(ra - rb) / 6.5f));          // the same read QuickSeries uses for one game
            p = 0.5f + (p - 0.5f) * 1.35f;                               // a series is less of a coin flip than a game
            p += 0.045f * (Form(f.a, f.week) - Form(f.b, f.week));        // fans ride form
            float fa = League.T(f.a).fans, fb = League.T(f.b).fans;
            p += 0.1f * (fa - fb) / Mathf.Max(1f, fa + fb);               // and the bigger club
            var r = new System.Random(S.seed + S.season * 977 + f.week * 131 + f.a * 17 + f.b * 3);
            p += (float)(r.NextDouble() - 0.5) * 0.08f;
            return Mathf.Clamp(Mathf.RoundToInt(p * 100f), 6, 94);
        }

        /// <summary>Last three series before a week: +1 a win, -1 a loss.</summary>
        static int Form(int t, int week)
        {
            int n = 0, k = 0;
            for (int i = S.fixtures.Count - 1; i >= 0 && k < 3; i--)
            {
                var x = S.fixtures[i];
                if (!x.played || x.week >= week || (x.a != t && x.b != t)) continue;
                n += Win(x) == t ? 1 : -1; k++;
            }
            return n;
        }

        /// <summary>Called as a series is recorded: keep the pre-match vote.</summary>
        public static void Lock(Fixture f) { if (f.vote <= 0) f.vote = Vote(f); }

        public static int WinnerVote(Fixture f) => f.sa > f.sb ? Vote(f) : 100 - Vote(f);
        public static bool Upset(Fixture f) => f.played && WinnerVote(f) < UpsetLine;

        // ================================================================ PRESS
        public class Answer
        {
            public string text, said;
            public int fans, mood, loyalty, gold, starLoyalty, starMood;
            public Answer(string text, string said, int fans = 0, int mood = 0, int loyalty = 0, int gold = 0, int starLoyalty = 0, int starMood = 0)
            { this.text = text; this.said = said; this.fans = fans; this.mood = mood; this.loyalty = loyalty; this.gold = gold; this.starLoyalty = starLoyalty; this.starMood = starMood; }
        }
        public class Question { public string q; public Answer[] answers; }

        static Question Q(string q, params Answer[] a) => new Question { q = q, answers = a };

        // {opp} = the other team, {star} = your best starter, {pct} = the fans who picked you
        static readonly Question[] WonUpset =
        {
            Q("Only {pct}% of fans picked you to beat {opp}. Did you see this coming?",
                new Answer("\"We knew. Nobody else did.\"", "Bold. The fans love it, and the team walks in tall next week.", fans: 70, mood: 1),
                new Answer("\"Honestly? We got some breaks.\"", "Humble. Fans shrug; the players wonder why you sold them short.", fans: 10, loyalty: -2),
                new Answer("\"All credit to the players.\"", "The locker room hears it. Loyalty up across the roster.", fans: 30, loyalty: 4)),
            Q("Who made the difference today?",
                new Answer("\"{star}. Simple as that.\"", "{star} is thrilled. A few teammates notice they weren't named.", fans: 30, loyalty: -1, starLoyalty: 10, starMood: 1),
                new Answer("\"The whole five. No one carries this team.\"", "Team-first answer. Everyone stays level-headed.", fans: 20, loyalty: 3),
                new Answer("\"Our coaching staff. They had them figured out.\"", "The staff gets the headline; players shrug it off.", fans: 15, mood: 0)),
            Q("Does this make you contenders now?",
                new Answer("\"We're coming for the title.\"", "Headline material. Ticket sales jump - and so does the pressure.", fans: 90, gold: 150, mood: -1),
                new Answer("\"One series at a time.\"", "Safe, sensible, forgettable.", fans: 15),
                new Answer("\"Ask {opp}.\"", "Spicy. Fans eat it up; the players are fired up for the next one.", fans: 60, mood: 1)),
        };

        static readonly Question[] LostUpset =
        {
            Q("{pct}% of fans backed you against {opp}. What went wrong?",
                new Answer("\"We underestimated them.\"", "Honest. Fans respect it, a little.", fans: 10),
                new Answer("\"They played better. Credit to them.\"", "Gracious in defeat. It plays well with neutral fans.", fans: 30, mood: 0),
                new Answer("\"We have problems to fix behind closed doors.\"", "Fans like the accountability; the players feel the heat.", fans: 25, mood: -1, loyalty: -2)),
            Q("Is anyone's place in the starting five at risk?",
                new Answer("\"No. We back every one of them.\"", "The starters breathe out and play loose next week.", fans: -15, mood: 1, loyalty: 3),
                new Answer("\"Everyone has to earn their spot.\"", "A warning shot. The starters play tight; the bench perks up.", fans: 20, mood: -1),
                new Answer("\"Changes are coming.\"", "Fans love a shake-up. The starters are rattled.", fans: 45, mood: -1, loyalty: -5)),
            Q("Anything to say to the fans tonight?",
                new Answer("\"We'll bounce back. Watch us.\"", "Fans rally behind the team.", fans: 40),
                new Answer("\"Sorry. That wasn't good enough.\"", "An apology lands well, but it stings in the locker room.", fans: 50, mood: -1),
                new Answer("\"We play for ourselves, not the noise.\"", "Fans bristle; the players like the shield.", fans: -40, mood: 1, loyalty: 3)),
        };

        /// <summary>Two questions for this upset (won = you were the underdog who won).</summary>
        public static List<Question> Questions(bool won, Fixture f)
        {
            var pool = (won ? WonUpset : LostUpset).ToList();
            var r = new System.Random(S.seed + S.season * 31 + f.week * 7 + f.a + f.b);
            var pick = pool.OrderBy(_ => r.Next()).Take(2).ToList();
            int me = S.myTeam, opp = f.a == me ? f.b : f.a;
            int myPct = f.a == me ? Vote(f) : 100 - Vote(f);
            string star = Star()?.name ?? "our star";
            string Fill(string s) => s.Replace("{opp}", League.T(opp).name).Replace("{star}", star).Replace("{pct}", myPct.ToString());
            return pick.Select(q => new Question { q = Fill(q.q), answers = q.answers.Select(a => new Answer(Fill(a.text), Fill(a.said), a.fans, a.mood, a.loyalty, a.gold, a.starLoyalty, a.starMood)).ToArray() }).ToList();
        }

        static PlayerData Star() => League.Starters(S.myTeam).OrderByDescending(p => p.Overall).FirstOrDefault();

        /// <summary>Applies an answer; returns what changed, in words.</summary>
        public static string Apply(Answer a)
        {
            var team = League.T(S.myTeam);
            var starters = League.Starters(S.myTeam);
            var star = Star();
            team.fans = Mathf.Max(0, team.fans + a.fans);
            team.gold += a.gold;
            foreach (var p in team.roster.Select(League.P))
            {
                p.loyalty = Mathf.Clamp(p.loyalty + a.loyalty + (p == star ? a.starLoyalty : 0), 0, 100);
                if (starters.Contains(p)) p.moodWeek = Mathf.Clamp(p.moodWeek + a.mood + (p == star ? a.starMood : 0), -1, 1);
            }
            var parts = new List<string>();
            if (a.fans != 0) parts.Add($"fans {(a.fans > 0 ? "+" : "")}{a.fans}");
            if (a.gold != 0) parts.Add($"+{a.gold} G");
            if (a.mood > 0) parts.Add("starters fired up for the next match");
            if (a.mood < 0) parts.Add("starters tense for the next match");
            if (a.loyalty != 0) parts.Add($"roster loyalty {(a.loyalty > 0 ? "+" : "")}{a.loyalty}");
            if (a.starLoyalty != 0 && star != null) parts.Add($"{star.name} loyalty +{a.starLoyalty}" + (a.starMood > 0 ? ", fired up" : ""));
            return string.Join(" · ", parts);
        }

        /// <summary>Your series this week, if it was an upset either way.</summary>
        public static Fixture MyUpset(int week)
        {
            var f = S.fixtures.LastOrDefault(x => x.played && x.week == week && (x.a == S.myTeam || x.b == S.myTeam));
            return f != null && Upset(f) ? f : null;
        }

        // ================================================================ SEASON REPORT
        /// <summary>A report is due every 3-4 weeks (the gap alternates by season).</summary>
        public static bool ReportDue() => S.phase != 2 && S.phase != 3 && S.week - S.reportWeek >= ((S.season + S.reportWeek) % 2 == 0 ? 3 : 4);

        public static (string title, string body) Report()
        {
            int me = S.myTeam, reg = League.MyRegion, div = League.MyDiv;
            var team = League.T(me);
            var table = League.Standings(reg, div);
            int place = table.IndexOf(me) + 1;
            string dim = U.Hex(U.Dim), acc = U.Hex(U.Accent);
            var lines = new List<string>();
            var since = S.fixtures.Where(f => f.played && f.week > S.reportWeek).ToList();
            var league = S.fixtures.Where(f => f.played && f.region == reg && f.div == div && f.stage == "").ToList();

            // headline
            string title;
            if (S.phase == 1) title = League.Champion(reg) >= 0 ? $"{League.T(League.Champion(reg)).name.ToUpper()} ARE CHAMPIONS" : "PLAYOFF FEVER";
            else if (S.phase == 4) title = "THE WORLD IS WATCHING";
            else if (place == 1) title = $"{team.name.ToUpper()} SET THE PACE";
            else if (place >= table.Count - 1) title = $"PRESSURE MOUNTS ON {team.name.ToUpper()}";
            else title = $"WEEK {S.week - 1}: THE RACE TIGHTENS";

            // the table
            lines.Add($"<color=#{acc}><b>THE TABLE</b></color>  <color=#{dim}>{Regions.Code[reg]} {Regions.DivName[div]}</color>");
            for (int i = 0; i < Mathf.Min(3, table.Count); i++)
            {
                var t = League.T(table[i]);
                lines.Add($"{i + 1}. {(table[i] == me ? "<b>" : "")}{t.name}{(table[i] == me ? "</b>" : "")}  {t.wins}-{t.losses}");
            }
            if (place > 3) lines.Add($"...  {place}. <b>{team.name}</b>  {team.wins}-{team.losses}");

            // your team
            var mine = S.fixtures.Where(f => f.played && (f.a == me || f.b == me)).ToList();
            var last = mine.Skip(Mathf.Max(0, mine.Count - 3)).Select(f => Win(f) == me ? "W" : "L").ToList();
            int fansGain = team.fans - (S.reportFans > 0 ? S.reportFans : team.fans);
            string form = last.Count == 0 ? "no games yet" : string.Join(" ", last);
            string mood = last.Count(x => x == "W") >= 2 ? "Momentum is building." : last.Count(x => x == "L") >= 2 ? "The doubters are getting louder." : "Hard to read so far.";
            lines.Add("");
            lines.Add($"<color=#{acc}><b>{team.name.ToUpper()}</b></color>  form {form}  ·  " + (S.reportFans > 0 ? $"fans {(fansGain >= 0 ? "+" : "")}{fansGain} since the last report" : $"{team.fans} fans") + $".  {mood}");

            // the surprise and the letdown: wins above / below what the fans expected
            var exp = new Dictionary<int, float>();
            foreach (var t in table) exp[t] = 0;
            foreach (var f in league) { if (exp.ContainsKey(f.a)) exp[f.a] += (Win(f) == f.a ? 1 : 0) - Vote(f) / 100f; if (exp.ContainsKey(f.b)) exp[f.b] += (Win(f) == f.b ? 1 : 0) - (100 - Vote(f)) / 100f; }
            if (league.Count >= 4)
            {
                var up = exp.OrderByDescending(x => x.Value).First(); var down = exp.OrderBy(x => x.Value).First();
                lines.Add("");
                if (up.Value > 0.6f) lines.Add($"<color=#{acc}><b>SURPRISE</b></color>  {League.T(up.Key).name} ({League.T(up.Key).wins}-{League.T(up.Key).losses}) keep beating the fans' picks.");
                if (down.Value < -0.6f) lines.Add($"<color=#{acc}><b>LETDOWN</b></color>  {League.T(down.Key).name} ({League.T(down.Key).wins}-{League.T(down.Key).losses}) were supposed to be better than this.");
            }

            // player watch
            var pool = S.players.Where(p => !p.retired && p.teamIdx >= 0 && League.T(p.teamIdx).region == reg && League.T(p.teamIdx).div == div && p.sGames > 0).ToList();
            if (pool.Count > 0)
            {
                int minG = Mathf.Max(1, pool.Max(p => p.sGames) / 2);
                var best = pool.Where(p => p.sGames >= minG).OrderByDescending(p => p.SeasonAvgScore).FirstOrDefault();
                if (best != null)
                    lines.Add($"<color=#{acc}><b>PLAYER WATCH</b></color>  {best.name} ({League.T(best.teamIdx).tag}, {Champions.SlotName[best.position]}): {best.SeasonAvgScore:0.0} game score, {best.sKills}/{best.sDeaths}/{best.sAssists}.");
            }

            // upset of the stretch
            var upset = since.Where(f => f.region == reg && f.div == div).Where(Upset).OrderBy(WinnerVote).FirstOrDefault();
            if (upset != null)
                lines.Add($"<color=#{acc}><b>UPSET</b></color>  {League.T(Win(upset)).name} beat {League.T(upset.sa > upset.sb ? upset.b : upset.a).name} {Mathf.Max(upset.sa, upset.sb)}-{Mathf.Min(upset.sa, upset.sb)} with only {WinnerVote(upset)}% of fans behind them.");

            // around the world
            var others = Enumerable.Range(0, Regions.Count).Where(r => r != reg).Select(r => { var st = League.Standings(r, 0); return st.Count > 0 ? $"{Regions.Code[r]} {League.T(st[0]).tag}" : null; }).Where(x => x != null);
            lines.Add("");
            lines.Add($"<color=#{dim}>Leading elsewhere: {string.Join(" · ", others)}</color>");
            return (title, string.Join("\n", lines));
        }

        /// <summary>Marks the report as read (the next one comes 3-4 weeks on).</summary>
        public static void ReportDone() { S.reportWeek = S.week; S.reportFans = League.T(S.myTeam).fans; }
    }
}
