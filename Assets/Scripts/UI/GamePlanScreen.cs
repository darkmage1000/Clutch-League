using UnityEngine;
using UnityEngine.UI;

namespace ClutchLeague
{
    /// <summary>
    /// GAME PLAN (2026-11-24): between the draft and the match. Your coach fills in the plan from the draft and
    /// their style (GamePlans.CoachPick) and says why; every option can be changed, COACH'S PLAN puts theirs back,
    /// START GAME plays it. Each game of a series gets its own plan.
    /// </summary>
    public partial class Game
    {
        GamePlan coachPlan;

        void ShowGamePlan()
        {
            var d = series.draft;
            int my = series.MySide;
            if (series.myPlan == null)
            {
                coachPlan = GamePlans.CoachPick(League.S.myTeam, d.Lineup(my));
                series.myPlan = coachPlan.Copy();
            }
            BuildGamePlan();
        }

        void BuildGamePlan()
        {
            U.Clear(popup);
            var plan = series.myPlan;
            var coach = League.T(League.S.myTeam).coach;
            string dim = U.Hex(U.Dim);
            var veil = U.Box(popup, new Color(0.02f, 0.03f, 0.05f, 0.96f), U.Square, "Dim"); veil.rectTransform.Fill(); veil.raycastTarget = true;
            var box = U.Box(popup, U.Panel2); box.rectTransform.At(0.5f, 0.5f, 0, 0, 1820, 1020);
            var bt = box.transform;
            var title = U.Label(bt, $"GAME PLAN  <size=28><color=#{dim}>game {series.game} vs {League.T(series.Opponent).name}</color></size>", 48, U.Text, TextAnchor.UpperLeft, FontStyle.Bold);
            title.rectTransform.At(0, 1, 36, -22, 1300, 64, 0, 1);
            string why = string.Join("   ·   ", coachPlan.why);
            var cl = U.Label(bt, $"<color=#{U.Hex(U.Accent)}>Coach {coach.name}</color> <color=#{dim}>(game plan {coach.gamePlan})</color>   {why}", 21, U.Text, TextAnchor.UpperLeft);
            cl.rectTransform.At(0, 1, 36, -88, 1750, 60, 0, 1);

            float y0 = -150;
            var th = U.Label(bt, "THE TEAM", 24, U.Accent, TextAnchor.UpperLeft, FontStyle.Bold); th.rectTransform.At(0, 1, 36, y0, 400, 32, 0, 1);
            var rh = U.Label(bt, "ROLES", 24, U.Accent, TextAnchor.UpperLeft, FontStyle.Bold); rh.rectTransform.At(0, 1, 940, y0, 400, 32, 0, 1);
            float yl = y0 - 40, yr = y0 - 40;
            foreach (var o in GamePlans.Options)
            {
                bool role = o.role;
                float x = role ? 940 : 36;
                float y = role ? yr : yl;
                PlanRow(bt, o, plan, x, y);
                if (role) yr -= 82; else yl -= 82;
            }

            var reset = U.Button(bt, "COACH'S PLAN", () => { Sfx.Click(); series.myPlan = coachPlan.Copy(); BuildGamePlan(); }, U.Btn, 28);
            ((RectTransform)reset.transform).At(1, 0, -470, 28, 320, 96, 1, 0);
            var go = U.Button(bt, "START GAME", () => { Sfx.Pick(); U.Clear(popup); StartMatch(); }, U.Accent, 36, U.Bg);
            ((RectTransform)go.transform).At(1, 0, -32, 28, 420, 96, 1, 0);
            var note = U.Label(bt, $"<color=#{dim}>Gold = what's set.  A green outline = the coach's call where you've changed it.  How well the team sticks to the plan comes from your coach's Game plan rating.</color>", 20, U.Dim, TextAnchor.LowerLeft);
            note.rectTransform.At(0, 0, 36, 30, 960, 80, 0, 0);
        }

        void PlanRow(Transform parent, GamePlans.Opt o, GamePlan plan, float x, float y)
        {
            int cur = o.get(plan), coachVal = o.get(coachPlan);
            var name = U.Label(parent, $"<b>{o.name}</b>\n<size=17><color=#{U.Hex(U.Dim)}>{o.help}</color></size>", 23, U.Text, TextAnchor.UpperLeft);
            name.rectTransform.At(0, 1, x, y, 330, 72, 0, 1);
            name.lineSpacing = 0.95f;
            int n = o.choices.Length;
            float bw = n >= 4 ? 120 : n == 3 ? 160 : 180, bx = x + 340;
            for (int i = 0; i < n; i++)
            {
                int v = i; bool on = i == cur;
                var b = U.Button(parent, o.choices[i], () => { Sfx.Click(); o.set(series.myPlan, v); BuildGamePlan(); }, on ? U.Accent : U.Btn, n >= 4 ? 16 : 18, on ? U.Bg : U.Text);
                ((RectTransform)b.transform).At(0, 1, bx + i * (bw + 8), y - 4, bw, 60, 0, 1);
                U.Fit(b.GetComponentInChildren<Text>(), 12);
                if (!on && i == coachVal)
                {
                    var ring = U.Box(b.transform, new Color(U.Good.r, U.Good.g, U.Good.b, 0.9f), U.Square, "Coach");
                    ring.rectTransform.At(0.5f, 0, 0, 0, bw, 4, 0.5f, 0);
                    ring.raycastTarget = false;
                }
            }
        }
    }
}
