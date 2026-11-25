using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ClutchLeague
{
    public partial class Game
    {
        static int soloRegion = -1, soloView, soloSort;

        /// <summary>
        /// SOLO Q tab: a server's ranked ladder (top 250, your players marked and listed wherever they are) and the
        /// server's champion win / pick / ban rates this season (SoloQueue).
        /// </summary>
        void SoloQTab(RectTransform c)
        {
            var S = League.S;
            SoloQueue.Ensure();
            if (soloRegion < 0) soloRegion = League.MyRegion;
            int reg = soloRegion;

            var bar = U.Row(c, 10, TextAnchor.MiddleLeft);
            ((RectTransform)bar.transform).Span(0, 1, 1, 1); ((RectTransform)bar.transform).offsetMin = new Vector2(0, -70);
            for (int r = 0; r < Regions.Count; r++)
            {
                int rr = r; bool on = r == reg;
                var b = U.Button(bar.transform, Regions.Code[r] + (r == League.MyRegion ? " *" : ""), () => { soloRegion = rr; ShowHub(); }, on ? U.Accent : U.Btn, 26, on ? U.Bg : U.Text);
                b.Size(64, 130);
            }
            var gap = U.Rect(bar.transform, "Gap"); gap.Size(64, 30);
            string[] views = { "LADDER", "CHAMPIONS" };
            for (int v = 0; v < 2; v++)
            {
                int vv = v; bool on = soloView == v;
                var b = U.Button(bar.transform, views[v], () => { soloView = vv; ShowHub(); }, on ? U.Accent : U.Btn, 26, on ? U.Bg : U.Text);
                b.Size(64, 210);
            }

            if (soloView == 0) LadderView(c, reg); else ChampStatsView(c, reg);
        }

        void LadderView(RectTransform c, int reg)
        {
            var S = League.S;
            var ladder = SoloQueue.Ladder(reg);
            var mine = new HashSet<int>(League.Mine.roster);
            // where your players stand, wherever that is
            var mineLine = new List<string>();
            foreach (var id in League.Mine.roster)
            {
                var p = League.P(id);
                var acc = S.soloq.FirstOrDefault(a => a.player == id);
                if (acc == null) continue;
                var own = SoloQueue.Ladder(acc.region);
                int place = own.IndexOf(acc) + 1;
                SoloQueue.Tier(acc, place, SoloQueue.Cutoff(own), out string tt);
                mineLine.Add($"{p.name} <color=#{U.Hex(U.Dim)}>#{place}{(acc.region != reg ? " " + Regions.Code[acc.region] : "")} {tt}</color>");
            }
            var info = U.Label(c, $"<b>{Regions.Name[reg]} server</b>  <color=#{U.Hex(U.Dim)}>· {ladder.Count} ranked players · top 250 shown · your players:</color> " + string.Join("   ", mineLine), 22, U.Text, TextAnchor.UpperLeft);
            info.rectTransform.Span(0, 1, 1, 1); info.rectTransform.offsetMin = new Vector2(6, -136); info.rectTransform.offsetMax = new Vector2(0, -82);

            var head = U.Label(c, "", 20, U.Dim, TextAnchor.MiddleLeft, FontStyle.Bold);
            head.rectTransform.Span(0, 1, 1, 1); head.rectTransform.offsetMin = new Vector2(0, -176); head.rectTransform.offsetMax = new Vector2(0, -142);
            HeaderCells(head.transform);

            var list = U.Scroll(c, out var sr, 4);
            ((RectTransform)sr.transform).Fill(0, 0, 0, 180);
            float cut = SoloQueue.Cutoff(ladder);
            for (int i = 0; i < ladder.Count && i < 250; i++)
            {
                var a = ladder[i];
                bool ours = a.player >= 0 && mine.Contains(a.player);
                var row = U.Box(list, ours ? new Color(1f, 0.74f, 0.2f, 0.16f) : i % 2 == 0 ? new Color(1, 1, 1, 0.035f) : new Color(0, 0, 0, 0), U.Square, "Row");
                row.Size(44);
                int tier = SoloQueue.Tier(a, i + 1, cut, out string tierText);
                string who;
                if (a.player >= 0)
                {
                    var p = League.P(a.player);
                    who = p.teamIdx >= 0 ? $"{U.Col(League.T(p.teamIdx).tag, League.T(p.teamIdx).Color)} {a.name}" : $"{a.name} <size=16><color=#{U.Hex(U.Dim)}>free agent</color></size>";
                }
                else who = $"<color=#{U.Hex(new Color(0.82f, 0.85f, 0.9f))}>{a.name}</color>";
                int main = SoloQueue.Main(a);
                int games = a.wins + a.losses;
                Cell(row.transform, $"{i + 1}", 0, 70, 24, i < 3 ? U.Accent : U.Text, true);
                Cell(row.transform, who, 80, 380, 24, U.Text, false);
                Cell(row.transform, Champions.SlotName[Mathf.Clamp(a.role, 0, 4)], 470, 90, 19, U.Dim, false);
                Cell(row.transform, tierText, 570, 300, 23, SoloQueue.TierCol[tier], true);
                Cell(row.transform, $"{a.wins}-{a.losses}", 880, 130, 22, U.Text, false);
                Cell(row.transform, games > 0 ? $"{100f * a.wins / games:0}%" : "-", 1020, 90, 22, games > 0 && a.wins * 2 >= games ? U.Good : U.Dim, false);
                Cell(row.transform, main >= 0 ? Champions.Get(main).name : "-", 1120, 250, 22, U.Dim, false);
            }
        }

        static void HeaderCells(Transform t)
        {
            Cell(t, "#", 0, 70, 20, U.Dim, true); Cell(t, "PLAYER", 80, 380, 20, U.Dim, true); Cell(t, "ROLE", 470, 90, 20, U.Dim, true);
            Cell(t, "RANK", 570, 300, 20, U.Dim, true); Cell(t, "W-L", 880, 130, 20, U.Dim, true); Cell(t, "WIN", 1020, 90, 20, U.Dim, true); Cell(t, "MOST PLAYED", 1120, 250, 20, U.Dim, true);
        }

        static Text Cell(Transform parent, string s, float x, float w, int size, Color col, bool bold)
        {
            var l = U.Label(parent, s, size, col, TextAnchor.MiddleLeft, bold ? FontStyle.Bold : FontStyle.Normal);
            l.rectTransform.anchorMin = new Vector2(0, 0); l.rectTransform.anchorMax = new Vector2(0, 1);
            l.rectTransform.pivot = new Vector2(0, 0.5f);
            l.rectTransform.offsetMin = new Vector2(x + 10, 0); l.rectTransform.offsetMax = new Vector2(x + 10 + w, 0);
            l.horizontalOverflow = HorizontalWrapMode.Overflow;
            return l;
        }

        void ChampStatsView(RectTransform c, int reg)
        {
            var S = League.S;
            var sr0 = S.soloRegions[reg];
            float games = Mathf.Max(1, sr0.games);
            var info = U.Label(c, $"<b>{Regions.Name[reg]} server</b>  <color=#{U.Hex(U.Dim)}>· {sr0.games:N0} ranked games this season · patch strength shows up here first</color>", 22, U.Text, TextAnchor.UpperLeft);
            info.rectTransform.Span(0, 1, 1, 1); info.rectTransform.offsetMin = new Vector2(6, -126); info.rectTransform.offsetMax = new Vector2(0, -82);
            // sort buttons
            var sortRow = U.Row(c, 10, TextAnchor.MiddleRight);
            ((RectTransform)sortRow.transform).Span(0.55f, 1, 1, 1); ((RectTransform)sortRow.transform).offsetMin = new Vector2(0, -136); ((RectTransform)sortRow.transform).offsetMax = new Vector2(0, -84);
            string[] sorts = { "WIN RATE", "PICK RATE", "BAN RATE" };
            for (int k = 0; k < 3; k++)
            {
                int kk = k; bool on = soloSort == k;
                var b = U.Button(sortRow.transform, sorts[k], () => { soloSort = kk; ShowHub(); }, on ? U.Accent : U.Btn, 22, on ? U.Bg : U.Text);
                b.Size(52, 190);
            }
            var head = U.Label(c, "", 20, U.Dim, TextAnchor.MiddleLeft, FontStyle.Bold);
            head.rectTransform.Span(0, 1, 1, 1); head.rectTransform.offsetMin = new Vector2(0, -180); head.rectTransform.offsetMax = new Vector2(0, -146);
            Cell(head.transform, "CHAMPION", 70, 300, 20, U.Dim, true); Cell(head.transform, "ROLE", 380, 160, 20, U.Dim, true); Cell(head.transform, "TIER", 550, 90, 20, U.Dim, true);
            Cell(head.transform, "WIN", 650, 150, 20, U.Dim, true); Cell(head.transform, "PICK", 820, 150, 20, U.Dim, true); Cell(head.transform, "BAN", 990, 150, 20, U.Dim, true); Cell(head.transform, "GAMES", 1160, 150, 20, U.Dim, true);

            var rows = new List<(int c, float win, float pick, float ban, int n)>();
            for (int ci = 0; ci < Champions.Count && ci < sr0.champs.Count; ci++)
            {
                var sc = sr0.champs[ci];
                float win = sc.picks > 0 ? (float)sc.wins / sc.picks : 0.5f;
                rows.Add((ci, win, sc.picks / games, sc.bans / games, sc.picks));
            }
            if (soloSort == 0) rows = rows.OrderByDescending(x => x.n >= 20 ? x.win : 0.5f).ToList();
            else if (soloSort == 1) rows = rows.OrderByDescending(x => x.pick).ToList();
            else rows = rows.OrderByDescending(x => x.ban).ToList();

            var list = U.Scroll(c, out var sr, 4);
            ((RectTransform)sr.transform).Fill(0, 0, 0, 184);
            for (int i = 0; i < rows.Count; i++)
            {
                var x = rows[i]; var ch = Champions.Get(x.c);
                var row = U.Box(list, i % 2 == 0 ? new Color(1, 1, 1, 0.035f) : new Color(0, 0, 0, 0), U.Square, "Row");
                row.Size(52);
                var por = U.Portrait(row.transform, ch, 44, false); por.rectTransform.At(0, 0.5f, 14, 0, 44, 44, 0, 0.5f);
                // tier from win rate and presence (picked + banned)
                float score = (x.win - 0.5f) * 100f + (x.pick + x.ban) * 5f;
                string tier = x.n < 20 ? "-" : score > 5.5f ? "S" : score > 3f ? "A" : score > 0.5f ? "B" : score > -2f ? "C" : "D";
                Cell(row.transform, ch.name, 70, 300, 24, U.Text, true);
                Cell(row.transform, Champions.RoleName(ch.role), 380, 160, 19, Champions.RoleColor[(int)ch.role], false);
                Cell(row.transform, tier, 550, 90, 26, U.TierColor(tier), true);
                Cell(row.transform, x.n >= 20 ? $"{100f * x.win:0.0}%" : "-", 650, 150, 23, x.n < 20 ? U.Dim : x.win >= 0.52f ? U.Good : x.win <= 0.48f ? U.Red : U.Text, false);
                Cell(row.transform, $"{100f * x.pick:0.0}%", 820, 150, 23, U.Text, false);
                Cell(row.transform, $"{100f * x.ban:0.0}%", 990, 150, 23, x.ban >= 0.25f ? U.Red : U.Text, false);
                Cell(row.transform, $"{x.n:N0}", 1160, 150, 22, U.Dim, false);
            }
        }
    }
}
