using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ClutchLeague
{
    /// <summary>
    /// COACHES tab: up to three coaches; for each skill the best of them counts (Ban &amp; pick, Game plan, Sweet talker,
    /// Research). The coach market hires at each coach's minimum salary - coaches don't haggle.
    /// Also the research-based opponent report shown before a match.
    /// </summary>
    public partial class Game
    {
        int coachSort;

        static string Rating(string label, int v) => $"<color=#{U.Hex(U.Dim)}>{label}</color> <b>{U.Col(v.ToString(), Color.Lerp(U.Red, U.Good, (v - 40) / 55f))}</b>";

        static string CoachLine(CoachData c) =>
            $"{Rating("Ban & pick", c.banPick)}   {Rating("Game plan", c.gamePlan)}   {Rating("Sweet talker", c.sweetTalk)}" + "\n" +
            $"{Rating("Research", c.research)}   {Rating("Training", c.training)} <color=#{U.Hex(U.Dim)}>(+{c.TrainingPct:0.#}% growth)</color>";

        void StaffTab(RectTransform c)
        {
            var me = League.Mine; int t = League.S.myTeam;
            var best = me.coach;
            var left = U.Rect(c, "Left"); left.Span(0, 0, 0.52f, 1); left.offsetMax = new Vector2(-12, 0);
            var col = U.Column(left, 12);
            ((RectTransform)col.transform).Fill();
            var sum = U.Box(col.transform, U.Panel2); sum.Size(230);
            float coachPct = League.CoachTrainingPct(t), facPct = 6f * (me.org.training - 1);
            var sl = U.Label(sum.transform,
                $"<b>YOUR COACHING</b>  <color=#{U.Hex(U.Dim)}>(best of your {me.coaches.Count}/{CoachData.Max} coaches; training adds up)</color>" + "\n" +
                $"{Rating("Ban & pick", best.banPick)}   {Rating("Game plan", best.gamePlan)}   {Rating("Sweet talker", best.sweetTalk)}   {Rating("Research", best.research)}" + "\n" +
                $"Player growth {U.Col($"+{(League.TrainingMul(t) - 1f) * 100f:0}%", U.Good)} <color=#{U.Hex(U.Dim)}>= coaches +{coachPct:0.#}% (stacked) x facility +{facPct:0}%</color>" + "\n" +
                $"<color=#{U.Hex(U.Dim)}>Ban & pick drafts and reads the meta · Game plan reads your comp and runs the plan · Sweet talker talks overpriced players down · Research shows recruits and opponents · Training speeds up growth. The head coach's favourite plan is the team's lean.</color>",
                23, U.Text, TextAnchor.UpperLeft);
            sl.rectTransform.Fill(24, 14, 20, 14);
            for (int i = 0; i < me.coaches.Count; i++)
            {
                var co = me.coaches[i];
                var card = U.Box(col.transform, U.Panel); card.Size(150);
                var tl = U.Label(card.transform, $"<b>{(i == 0 ? "HEAD COACH" : "COACH")}</b>   {co.name}   <color=#{U.Hex(U.Dim)}>age {co.age} · {co.salary} G/wk · likes {CoachData.StratName(co.strat).ToLower()}</color>", 21, U.Text, TextAnchor.UpperLeft);
                tl.rectTransform.Fill(22, 0, 200, 16);
                var rl = U.Label(card.transform, CoachLine(co), 21, U.Text, TextAnchor.UpperLeft); rl.rectTransform.Fill(22, 0, 200, 56);
                var b = U.Button(card.transform, "RELEASE", () => { League.FireCoach(t, co); League.Note($"You release {co.name}."); League.Save(); ShowHub(); }, new Color(0.45f, 0.18f, 0.2f), 20);
                ((RectTransform)b.transform).At(1, 0, -16, 14, 170, 56, 1, 0);
                if (i > 0)
                {
                    var hc = U.Button(card.transform, "MAKE HEAD", () => { League.MakeHeadCoach(t, co); League.Note($"{co.name} is your new head coach."); League.Save(); ShowHub(); }, U.Btn, 20);
                    ((RectTransform)hc.transform).At(1, 1, -16, -14, 170, 56, 1, 1);
                }
            }

            // ---- coach market
            var right = U.Box(c, U.Panel); right.rectTransform.Span(0.52f, 0, 1, 1); right.rectTransform.offsetMin = new Vector2(12, 0);
            var rh = U.Label(right.transform, "COACH MARKET", 28, U.Dim, TextAnchor.UpperLeft, FontStyle.Bold); rh.rectTransform.Fill(24, 0, 20, 18);
            string[] sorts = { "BEST", "BAN&PICK", "GAME PLAN", "SWEET TALK", "RESEARCH", "TRAINING" };
            for (int i = 0; i < sorts.Length; i++)
            {
                int ii = i; bool on = i == coachSort;
                var b = U.Button(right.transform, sorts[i], () => { coachSort = ii; ShowHub(); }, on ? U.Accent : U.Btn, 15, on ? U.Bg : U.Text);
                ((RectTransform)b.transform).At(0, 1, 16 + i * 140, -66, 134, 56, 0, 1);
            }
            var list = U.Scroll(right.transform, out var sr, 10);
            ((RectTransform)sr.transform).Fill(16, 16, 16, 136);
            System.Func<CoachData, int> key = coachSort == 1 ? (x => x.banPick) : coachSort == 2 ? (x => x.gamePlan) : coachSort == 3 ? (x => x.sweetTalk) : coachSort == 4 ? (System.Func<CoachData, int>)(x => x.research) : coachSort == 5 ? (System.Func<CoachData, int>)(x => x.training) : (x => x.Best);
            bool full = me.coaches.Count >= CoachData.Max;
            foreach (var s in League.S.staffPool.OrderByDescending(key).Take(40))
            {
                var ss = s;
                var row = U.Box(list, U.Panel2); row.Size(140);
                var n = U.Label(row.transform, $"<b>{s.name}</b>{(s.newSeason == League.S.season ? "  " + U.Col("NEW", U.Good) : "")}  <color=#{U.Hex(U.Dim)}>age {s.age} · likes {CoachData.StratName(s.strat).ToLower()}</color>", 23, U.Text, TextAnchor.UpperLeft); n.rectTransform.Fill(18, 0, 220, 12);
                var r = U.Label(row.transform, CoachLine(s), 19, U.Text, TextAnchor.UpperLeft); r.rectTransform.Fill(18, 0, 220, 46);
                bool afford = Business.Affordable(t, 0, s.MinSalary);
                var h = U.Button(row.transform, full ? "3 COACHES MAX" : afford ? $"HIRE  {s.MinSalary} G/wk" : $"CAN'T AFFORD {s.MinSalary}", () =>
                {
                    if (League.HireCoach(League.S.myTeam, ss)) { Sfx.Sign(); League.Note($"You hire {ss.name} for {ss.salary} G a week."); League.Save(); ShowHub(); }
                }, full || !afford ? U.Btn : U.Accent, 20, full || !afford ? U.Dim : U.Bg);
                h.interactable = !full && afford;
                ((RectTransform)h.transform).At(1, 0.5f, -14, 0, 200, 80, 1, 0.5f);
            }
        }

        // ---------------------------------------------------------------- OPPONENT REPORT
        /// <summary>
        /// What research turned up on the next opponent. More research = more lines: their picks this season, their
        /// best performer, early objective habits, how they play objectives, their coaches' likely game plan.
        /// </summary>
        string ScoutReport(int opp)
        {
            var me = League.Mine; var o = League.T(opp);
            float intel = League.Research(League.S.myTeam);
            string dim = U.Hex(U.Dim);
            var lines = new System.Collections.Generic.List<string> { $"RESEARCH REPORT  <color=#{dim}>(research {me.coach.research})</color>" };
            foreach (var (p, k) in League.Starters(opp).Select((p, k) => (p, k)))
            {
                var top = p.TopChamps(2).Select(ci => Champions.Get(ci).name);
                string tier = PlayerData.TierOf(League.OverallSeen(p));
                lines.Add($"<color=#{dim}>{SlotShort[k],-4}</color>{U.Col(tier, U.TierColor(tier))} <b>{p.name}</b>  <color=#{dim}>{string.Join(", ", top)}</color>");
            }
            string Locked(string what) => $"<color=#{dim}>  ? {what}: needs more research</color>";
            if (intel >= 0.15f && (o.champPicks == null || o.seasonGames == 0)) lines.Add($"<color=#{dim}>Most picked: no games on record yet this season</color>");
            else if (intel >= 0.15f)
            {
                var picks = Enumerable.Range(0, Champions.Count).Where(c => o.champPicks[c] > 0).OrderByDescending(c => o.champPicks[c]).Take(4);
                lines.Add("Most picked: " + string.Join(", ", picks.Select(c => $"{Champions.Get(c).name} x{o.champPicks[c]}")));
            }
            else lines.Add(Locked("their picks this season"));
            if (intel >= 0.35f)
            {
                var star = League.Starters(opp).OrderByDescending(p => p.games > 0 ? (p.kills + p.assists) / (float)Mathf.Max(1, p.deaths) + p.mvps : p.Overall / 30f).First();
                lines.Add($"Danger: {U.Col(star.name, U.Red)} ({Champions.SlotName[star.position]}) - plays {Champions.Get(star.BestChamp()).name} most");
            }
            else lines.Add(Locked("their best performer"));
            int s = o.coach.strat;
            if (intel >= 0.5f)
            {
                string early = o.seasonGames >= 2 ? $"{100 * o.earlyObjs / o.seasonGames}% of games take a big monster before 9:00"
                    : s == (int)Strat.ObjectiveRush || s == (int)Strat.EarlyGroup ? "They go for early objectives" : "They don't rush early objectives";
                lines.Add("Early game: " + early);
            }
            else lines.Add(Locked("early objective habits"));
            if (intel >= 0.65f)
                lines.Add("At objectives: " + (s == (int)Strat.Teamfight || s == (int)Strat.ObjectiveRush ? "they turn and fight" : s == (int)Strat.Scale ? "they give them up to stay safe" : "they try to secure and leave"));
            else lines.Add(Locked("how they play objectives"));
            if (intel >= 0.8f)
                lines.Add("Their coaches like: " + U.Col(CoachData.StratName(s), U.Accent) + $" <color=#{dim}>(game plan {o.coach.gamePlan})</color>");
            else lines.Add(Locked("their game plan"));
            return string.Join("\n", lines);
        }
    }
}
