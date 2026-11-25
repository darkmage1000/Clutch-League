using UnityEngine;

namespace ClutchLeague
{
    /// <summary>A scrim's result (Data/Scrims.cs): the score, your starters' mastery gains, what the other club picked.</summary>
    public partial class Game
    {
        void ShowScrim(Scrims.Result r)
        {
            U.Clear(popup);
            var sim = r.sim; bool won = sim.winner == r.side;
            Sfx.Toast();
            var veil = U.Box(popup, new Color(0, 0, 0, 0.8f), U.Square, "Dim"); veil.rectTransform.Fill(); veil.raycastTarget = true;
            var box = U.Box(popup, U.Panel2); box.rectTransform.At(0.5f, 0.5f, 0, 0, 1400, 800);
            var h = U.Label(box.transform, $"SCRIM vs {League.T(r.opp).name.ToUpper()}", 44, U.Accent, TextAnchor.UpperCenter, FontStyle.Bold); h.rectTransform.Fill(0, 0, 0, 24);
            var s = U.Label(box.transform, $"{(won ? U.Col("WIN", U.Good) : U.Col("LOSS", U.Red))}   {sim.score[r.side]} - {sim.score[1 - r.side]} kills · {(int)sim.time / 60}:{(int)sim.time % 60:00}   <color=#{U.Hex(U.Dim)}>(practice - no effect on the table)</color>", 30, U.Text, TextAnchor.UpperCenter);
            s.rectTransform.Fill(0, 0, 0, 90);
            var g = U.Label(box.transform, "<b>MASTERY</b>\n" + string.Join("\n", r.gains) + $"\n\n<b>SCOUTING</b>\n{r.scout}", 26, U.Text, TextAnchor.UpperLeft);
            g.rectTransform.Fill(60, 140, 60, 160);
            var b = U.Button(box.transform, "CONTINUE", () => U.Clear(popup), U.Accent, 32, U.Bg);
            ((RectTransform)b.transform).At(0.5f, 0, 0, 30, 360, 90, 0.5f, 0);
        }
    }
}
