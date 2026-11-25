using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ClutchLeague
{
    /// <summary>
    /// COMPARE: a player you're looking at (free agent or another team's) side by side with one of yours - by default
    /// your starter in their position; flip through your roster with the arrows. The seven stats of their position
    /// with the gap between them, level, stars, age, top champions, and money (their ask vs your player's salary).
    /// Their numbers are research estimates; yours are exact.
    /// </summary>
    public partial class Game
    {
        PlayerData cmpThem;
        int cmpMine = -1;

        void OpenCompare(PlayerData them)
        {
            cmpThem = them;
            var me = League.Mine;
            // default: our starter in their position, else the best of ours who plays it, else our first player
            cmpMine = them.position < me.roster.Count ? them.position : 0;
            int same = me.roster.FindIndex(id => League.P(id).position == them.position);
            if (cmpMine >= me.roster.Count || League.P(me.roster[cmpMine]).position != them.position) cmpMine = same >= 0 ? same : 0;
            ShowCompare();
        }

        void ShowCompare()
        {
            U.Clear(popup);
            var me = League.Mine; int t = League.S.myTeam;
            var a = cmpThem; var b = League.P(me.roster[Mathf.Clamp(cmpMine, 0, me.roster.Count - 1)]);
            string dim = U.Hex(U.Dim);
            var veil = U.Box(popup, new Color(0, 0, 0, 0.75f), U.Square, "Dim"); veil.rectTransform.Fill(); veil.raycastTarget = true;
            var box = U.Box(popup, U.Panel2); box.rectTransform.At(0.5f, 0.5f, 0, 0, 1760, 960);
            var bt = box.transform;
            var title = U.Label(bt, "COMPARE", 30, U.Dim, TextAnchor.UpperCenter, FontStyle.Bold); title.rectTransform.At(0.5f, 1, 0, -20, 600, 40, 0.5f, 1);

            // ---- the two headers
            Header(a, 0.25f, false);
            Header(b, 0.75f, true);
            var prev = U.Button(bt, "<", () => { cmpMine = (cmpMine + me.roster.Count - 1) % me.roster.Count; ShowCompare(); }, U.Btn, 32);
            ((RectTransform)prev.transform).At(0.75f, 1, -300, -64, 70, 70, 0.5f, 1);
            var next = U.Button(bt, ">", () => { cmpMine = (cmpMine + 1) % me.roster.Count; ShowCompare(); }, U.Btn, 32);
            ((RectTransform)next.transform).At(0.75f, 1, 300, -64, 70, 70, 0.5f, 1);

            // ---- the stats of THEIR position, both players, with the gap
            var rs = PlayerData.RoleStats(a.position);
            float y = -250; int stripe = 0;
            var sh = U.Label(bt, $"{Champions.SlotName[a.position]} STATS", 22, U.Dim, TextAnchor.MiddleCenter, FontStyle.Bold); sh.rectTransform.At(0.5f, 1, 0, y + 40, 400, 36, 0.5f, 1);
            Row("Level", League.OverallSeen(a), Mathf.RoundToInt(b.RoleOverall(a.position)), true);
            foreach (var st in rs) Row(PlayerData.StatName[(int)st], League.StatSeen(a, (int)st), b[st], false);

            void Row(string label, int va, int vb, bool bold)
            {
                if (stripe++ % 2 == 0) { var bg = U.Box(bt, new Color(1, 1, 1, 0.03f), U.Square); bg.rectTransform.At(0.5f, 1, 0, y + 2, 1560, 48, 0.5f, 1); }
                var l = U.Label(bt, bold ? $"<b>{label}</b>" : label, 24, U.Text, TextAnchor.MiddleCenter); l.rectTransform.At(0.5f, 1, 0, y, 240, 44, 0.5f, 1);
                // their bar grows leftward from the middle, ours rightward
                var ba = U.Bar(bt, new Color(0, 0, 0, 0.45f), va >= vb ? U.Good : new Color(0.55f, 0.6f, 0.7f), va / 100f, out var fa);
                ba.rectTransform.At(0.5f, 1, -150, y - 14, 420, 16, 1, 1);
                fa.rectTransform.anchorMin = new Vector2(1f - va / 100f, 0); fa.rectTransform.anchorMax = new Vector2(1, 1);
                var bb = U.Bar(bt, new Color(0, 0, 0, 0.45f), vb >= va ? U.Good : new Color(0.55f, 0.6f, 0.7f), vb / 100f, out _);
                bb.rectTransform.At(0.5f, 1, 150, y - 14, 420, 16, 0, 1);
                var na = U.Label(bt, va.ToString(), 26, va > vb ? U.Good : U.Text, TextAnchor.MiddleRight, FontStyle.Bold); na.rectTransform.At(0.5f, 1, -580, y, 70, 44, 1, 1);
                var nb = U.Label(bt, vb.ToString(), 26, vb > va ? U.Good : U.Text, TextAnchor.MiddleLeft, FontStyle.Bold); nb.rectTransform.At(0.5f, 1, 580, y, 70, 44, 0, 1);
                int d = va - vb;
                var dc = U.Box(bt, d > 0 ? new Color(U.Good.r, U.Good.g, U.Good.b, 0.16f) : d < 0 ? new Color(U.Red.r, U.Red.g, U.Red.b, 0.16f) : new Color(1, 1, 1, 0.05f));
                dc.rectTransform.At(0.5f, 1, -660, y - 6, 74, 32, 1, 1);
                var dl = U.Label(dc.transform, d == 0 ? "=" : (d > 0 ? $"+{d}" : d.ToString()), 20, d > 0 ? U.Good : d < 0 ? U.Red : U.Dim, TextAnchor.MiddleCenter, FontStyle.Bold); dl.rectTransform.Fill();
                y -= 54;
            }

            void Header(PlayerData p, float x, bool mine)
            {
                int ovr = mine ? Mathf.RoundToInt(p.Overall) : League.OverallSeen(p);
                string org = p.teamIdx == t ? "your team" : p.teamIdx >= 0 ? League.T(p.teamIdx).name : "Free agent";
                string money = mine
                    ? $"{p.salary} G/wk · {(p.expiring ? "contract up" : $"{p.contractYears} season{(p.contractYears == 1 ? "" : "s")} left")}"
                    : p.teamIdx >= 0 ? $"asks {Transfers.Need(p, t, true)} G/wk + fee ~{Transfers.MinFee(p)} G" : $"asks {Transfers.Need(p, t, true)} G/wk · no fee";
                var h = U.Label(bt,
                    $"<size=40><b>{p.name}</b></size>  {StarStr(mine ? p.stars : League.StarsSeen(p))}\n" +
                    $"<color=#{dim}>{Champions.SlotName[p.position]} · age {p.age} · level {(mine ? "" : "~")}{ovr} · {org}</color>\n" +
                    $"{money}\n<color=#{dim}>shotcalling {p.shotcall} ({CallWord(p)})</color>",
                    24, U.Text, TextAnchor.UpperCenter);
                h.rectTransform.At(x, 1, 0, -60, 760, 170, 0.5f, 1);
            }

            // ---- each player's top three champions, mirrored like the bars
            y -= 6;
            var ch = U.Label(bt, "TOP CHAMPIONS", 22, U.Dim, TextAnchor.MiddleCenter, FontStyle.Bold); ch.rectTransform.At(0.5f, 1, 0, y - 30, 300, 36, 0.5f, 1);
            Champs(a, -1); Champs(b, 1);
            void Champs(PlayerData p, int dir)
            {
                var top = p.TopChamps(3);
                for (int i = 0; i < top.Count; i++)
                {
                    var c = Champions.Get(top[i]); int ms = p.mastery[top[i]];
                    float x = dir * (210 + i * 150);
                    var chip = U.Box(bt, new Color(1, 1, 1, 0.04f)); chip.rectTransform.At(0.5f, 1, x, y, 140, 96, 0.5f, 1);
                    U.Portrait(chip.transform, c, 54).rectTransform.At(0, 0.5f, 8, 0, 54, 54, 0, 0.5f);
                    var cl = U.Label(chip.transform, $"{c.name}\n{U.Col(ms.ToString(), ms >= 75 ? U.Good : ms >= 50 ? U.Accent : U.Dim)}", 18, U.Text, TextAnchor.MiddleLeft);
                    cl.rectTransform.Fill(68, 4, 4, 4); U.Fit(cl, 13);
                }
            }

            var note = U.Label(bt, $"<color=#{dim}>Left: the player you're looking at (research estimate). Right: yours - the arrows go through your roster. Your level is in their position.</color>", 20, U.Dim, TextAnchor.LowerLeft);
            note.rectTransform.At(0, 0, 36, 30, 620, 80, 0, 0);
            var close = U.Button(bt, "CLOSE", () => U.Clear(popup), U.Btn, 28);
            ((RectTransform)close.transform).At(1, 0, -36, 30, 240, 90, 1, 0);
            var prof = U.Button(bt, "PROFILE", () => OpenProfile(a), U.Btn, 26);
            ((RectTransform)prof.transform).At(1, 0, -290, 30, 220, 90, 1, 0);
            if (a.teamIdx != t && !a.retired && (a.teamIdx < 0 || League.S.phase == 3))
            {
                var talk = U.Button(bt, a.teamIdx >= 0 ? "MAKE AN OFFER" : "NEGOTIATE", () => OpenTalk(a), U.Accent, 26, U.Bg);
                ((RectTransform)talk.transform).At(1, 0, -524, 30, 300, 90, 1, 0);
            }
        }
    }
}
