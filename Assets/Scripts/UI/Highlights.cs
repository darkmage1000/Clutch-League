using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ClutchLeague
{
    /// <summary>
    /// Highlights mode and the post-game extras (2026-11-25, user: "highlights mode"). HIGHLIGHTS next to the speed
    /// buttons: the match runs at HighlightFast while nothing is happening and drops to HighlightSlow for a fight,
    /// an objective being hit or a tower under attack (and HighlightHold s after). After the game: the play of the
    /// game under the result, and GOLD GRAPH (team gold lead over time, MatchSim.goldDiff).
    /// </summary>
    public partial class Game
    {
        static bool highlights;
        public static float HighlightFast = 10f, HighlightSlow = 1.5f, HighlightHold = 3f;
        float hlSlowUntil;
        Button hlButton;

        void HighlightSetup(Transform screen)
        {
            hlButton = U.Button(screen, "HIGHLIGHTS", () => { highlights = !highlights; hlSlowUntil = 0; if (!highlights) view.speed = watchSpeed; }, U.Btn, 22);
            ((RectTransform)hlButton.transform).At(1, 0, -390, 168, 190, 64, 1, 0);   // beside ZOOM / FULL SCREEN
        }

        /// <summary>Called every frame from the match HUD: highlight speed, and the button's colour.</summary>
        void HighlightTick()
        {
            if (hlButton == null) return;
            ((RectTransform)hlButton.transform).anchoredPosition = new Vector2(-390, 168);
            hlButton.GetComponent<Image>().color = highlights ? U.Accent : U.Btn;
            hlButton.GetComponentInChildren<Text>().color = highlights ? U.Bg : U.Text;
            var sim = series.sim;
            if (!highlights || sim.over) return;
            if (ActionNow(sim)) hlSlowUntil = sim.time + HighlightHold;
            view.speed = sim.time < hlSlowUntil ? HighlightSlow : HighlightFast;
        }

        /// <summary>Something worth watching: champions of both sides close with damage flying, a river monster being
        /// hit with champions round it, or a tower taking damage from champions.</summary>
        static bool ActionNow(MatchSim sim)
        {
            foreach (var a in sim.teams[0])
            {
                if (!a.alive) continue;
                foreach (var b in sim.teams[1])
                    if (b.alive && (a.pos - b.pos).sqrMagnitude < 64f && (a.recentDamage > 1f || b.recentDamage > 1f)) return true;
            }
            foreach (var c in sim.camps)
                if (c.up && c.unit != null && c.def.side == 2 && c.unit.recentDamage > 1f) return true;
            foreach (var st in sim.structures)
                if (st.alive && st.recentDamage > 1f)
                    foreach (var t in sim.teams[1 - st.team]) if (t.alive && (t.pos - st.pos).sqrMagnitude < (st.range + 2f) * (st.range + 2f)) return true;
            return false;
        }

        /// <summary>The play of the game: the most kills one player got inside 10 seconds (an ace if a side was wiped
        /// in it), else the MVP's line.</summary>
        static string PlayOfTheGame(MatchSim sim)
        {
            var log = sim.killLog;
            int bestN = 0; float bestT = 0; int bestK = -1;
            for (int i = 0; i < log.Count; i++)
            {
                if (log[i].y < 0) continue;
                int n = 0;
                for (int j = i; j < log.Count && log[j].x - log[i].x <= 100; j++) if (log[j].y == log[i].y) n++;
                if (n > bestN) { bestN = n; bestT = log[i].x / 10f; bestK = log[i].y; }
            }
            Unit Of(int cid) => sim.teams[cid / 5][cid % 5];
            string When(float t) => $"{(int)t / 60}:{(int)t % 60:00}";
            if (bestN >= 2)
            {
                var k = Of(bestK);
                string what = bestN >= 5 ? "PENTAKILL" : bestN == 4 ? "quadra kill" : bestN == 3 ? "triple kill" : "double kill";
                return $"{k.player.name} ({k.champ.name}) - {what} at {When(bestT)}";
            }
            var mvp = sim.Mvp();
            return mvp != null ? $"{mvp.player.name} ({mvp.champ.name}) - {mvp.kills}/{mvp.deaths}/{mvp.assists}, the MVP" : "";
        }

        /// <summary>GOLD GRAPH: your gold lead over the game, a bar every 20 s (above = you ahead, in your colour).</summary>
        void ShowGoldGraph()
        {
            var sim = series.sim; int my = series.MySide;
            var layer = U.Rect(popup, "Graph"); layer.Fill();
            var dim = U.Box(layer, new Color(0, 0, 0, 0.85f), U.Square); dim.rectTransform.Fill(); dim.raycastTarget = true;
            var box = U.Box(layer, U.Panel2); box.rectTransform.At(0.5f, 0.5f, 0, 0, 1700, 820);
            var h = U.Label(box.transform, "GOLD LEAD", 44, U.Accent, TextAnchor.UpperCenter, FontStyle.Bold); h.rectTransform.Fill(0, 0, 0, 20);
            var d = sim.goldDiff.Select(x => my == 0 ? x : -x).ToList();
            d.Add(sim.TeamGold(my) - sim.TeamGold(1 - my));
            float max = Mathf.Max(1000f, d.Max(x => Mathf.Abs(x)));
            var area = U.Rect(box.transform, "Area"); area.Fill(80, 140, 80, 110);
            var mid = U.Box(area, U.Line, U.Square); mid.rectTransform.Span(0, 0.5f, 1, 0.5f); mid.rectTransform.offsetMin = new Vector2(0, -1); mid.rectTransform.offsetMax = new Vector2(0, 1);
            Color mine = League.Mine.Color, theirs = League.T(series.Opponent).Color;
            int n = d.Count;
            for (int i = 0; i < n; i++)
            {
                float v = d[i] / max;
                var bar = U.Box(area, v >= 0 ? mine : theirs, U.Square);
                float x0 = (float)i / n, x1 = (i + 0.8f) / n;
                bar.rectTransform.Span(x0, v >= 0 ? 0.5f : 0.5f + v * 0.5f, x1, v >= 0 ? 0.5f + v * 0.5f : 0.5f);
                bar.raycastTarget = false;
            }
            var top = U.Label(box.transform, $"+{max / 1000f:0.0}k {League.Mine.tag}", 22, U.Dim, TextAnchor.UpperLeft); top.rectTransform.At(0, 1, 24, -110, 300, 30, 0, 1);
            var bot = U.Label(box.transform, $"+{max / 1000f:0.0}k {League.T(series.Opponent).tag}", 22, U.Dim, TextAnchor.LowerLeft); bot.rectTransform.At(0, 0, 24, 110, 300, 30, 0, 0);
            var end = U.Label(box.transform, $"{(int)sim.time / 60}:{(int)sim.time % 60:00}", 22, U.Dim, TextAnchor.LowerRight); end.rectTransform.At(1, 0, -80, 80, 200, 30, 1, 0);
            var back = U.Button(box.transform, "BACK", () => Destroy(layer.gameObject), U.Accent, 30, U.Bg);
            ((RectTransform)back.transform).At(0.5f, 0, 0, 20, 300, 80, 0.5f, 0);
        }
    }
}
