using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ClutchLeague
{
    public partial class Game
    {
        /// <summary>
        /// After a round: a panel instead of one long line of text. The season news (playoffs, promotion...) at the
        /// top, then a scrolling list - your series as a big card, your own league, the internationals, then every
        /// other league under its own header - and CONTINUE pinned at the bottom.
        /// </summary>
        void ShowRoundResults(string title, string extra)
        {
            var S = League.S;
            Sfx.Toast();
            U.Clear(popup);
            var dim = U.Box(popup, new Color(0, 0, 0, 0.75f), U.Square, "Dim");
            dim.rectTransform.Fill();
            dim.raycastTarget = true;
            var box = U.Box(popup, U.Panel2);
            box.rectTransform.At(0.5f, 0.5f, 0, 0, 1500, 960);

            var t = U.Label(box.transform, title, title.Length > 34 ? 40 : 50, U.Accent, TextAnchor.UpperCenter, FontStyle.Bold);
            t.rectTransform.At(0.5f, 1, 0, -30, 1420, 80, 0.5f, 1);
            float top = 110;
            string news = extra.Trim('\n', ' ');
            if (news != "")
            {
                var nb = U.Box(box.transform, new Color(1f, 0.74f, 0.2f, 0.12f));
                int lines = news.Split('\n').Length;
                float h = 24 + lines * 40;
                nb.rectTransform.At(0.5f, 1, 0, -top, 1400, h, 0.5f, 1);
                var nl = U.Label(nb.transform, news, 30, U.Text, TextAnchor.MiddleCenter);
                nl.rectTransform.Fill(20, 6, 20, 6);
                top += h + 14;
            }

            var listHolder = U.Rect(box.transform, "List");
            listHolder.Fill(40, 150, 40, top);
            var list = U.Scroll(listHolder, out var sr, 10);
            ((RectTransform)sr.transform).Fill();

            var played = S.fixtures.Where(x => x.played).ToList();
            if (played.Count == 0) { list.gameObject.SetActive(false); }
            else
            {
                int week = played.Max(x => x.week);
                var thisWeek = played.Where(x => x.week == week).ToList();
                int me = S.myTeam;
                var mine = thisWeek.FirstOrDefault(x => x.a == me || x.b == me);
                if (mine != null) MyResultCard(list, mine);

                // groups: your league first, the internationals, then the rest of your region, then the other regions
                var groups = thisWeek.GroupBy(x => (x.region, x.div)).ToList();
                int Order((int region, int div) k)
                {
                    if (k.region == League.MyRegion && k.div == League.MyDiv) return 0;
                    if (k.region < 0) return 1;
                    if (k.region == League.MyRegion) return 2;
                    return 3 + k.region * 2 + k.div;
                }
                foreach (var g in groups.OrderBy(g => Order(g.Key)))
                {
                    var k = g.Key;
                    string head = k.region < 0 ? Internationals.Name(k.region).ToUpper()
                                : $"{Regions.Code[k.region]}  {Regions.DivName[k.div].ToUpper()}" + (k.region == League.MyRegion && k.div == League.MyDiv ? "  (YOUR LEAGUE)" : "");
                    var hl = U.Label(list, head, 26, k.region == League.MyRegion && k.div == League.MyDiv ? U.Accent : U.Dim, TextAnchor.LowerLeft, FontStyle.Bold);
                    hl.Size(48);
                    // two results per row to keep the list short
                    var rows = g.OrderBy(x => x.stage).ToList();
                    for (int i = 0; i < rows.Count; i += 2)
                    {
                        var row = U.Row(list, 10);
                        row.childForceExpandWidth = true; row.childControlWidth = true;
                        row.Size(62);
                        ResultRow(row.transform, rows[i]);
                        if (i + 1 < rows.Count) ResultRow(row.transform, rows[i + 1]);
                        else { var pad = U.Rect(row.transform, "Pad"); pad.Size(62, -1, 1); }
                    }
                }
            }

            var btn = U.Button(box.transform, "CONTINUE", () => { U.Clear(popup); ShowMediaQueue(); }, U.Accent, 34, U.Bg);
            ((RectTransform)btn.transform).At(0.5f, 0, 0, 36, 380, 96, 0.5f, 0);
        }

        /// <summary>Your series: both teams' colours, names and the score, a big WIN / LOSS.</summary>
        void MyResultCard(RectTransform list, Fixture f)
        {
            int me = League.S.myTeam;
            bool home = f.a == me;
            int mySc = home ? f.sa : f.sb, thSc = home ? f.sb : f.sa;
            bool won = mySc > thSc;
            var myT = League.T(me); var th = League.T(home ? f.b : f.a);
            var card = U.Box(list, won ? new Color(0.2f, 0.42f, 0.26f, 0.9f) : new Color(0.42f, 0.18f, 0.2f, 0.9f));
            card.Size(150);
            var l = U.Box(card.transform, myT.Color, U.Square); l.rectTransform.At(0, 0.5f, 0, 0, 14, 150, 0, 0.5f);
            var r = U.Box(card.transform, th.Color, U.Square); r.rectTransform.At(1, 0.5f, 0, 0, 14, 150, 1, 0.5f);
            var res = U.Label(card.transform, won ? "WIN" : "LOSS", 30, won ? U.Good : U.Red, TextAnchor.UpperCenter, FontStyle.Bold);
            res.rectTransform.Fill(0, 0, 0, 10);
            var a = U.Label(card.transform, myT.name, 40, U.Text, TextAnchor.MiddleRight, FontStyle.Bold); a.rectTransform.Span(0, 0, 0.5f, 1); a.rectTransform.offsetMin = new Vector2(40, 0); a.rectTransform.offsetMax = new Vector2(-110, -20);
            var b = U.Label(card.transform, th.name, 40, U.Text, TextAnchor.MiddleLeft, FontStyle.Bold); b.rectTransform.Span(0.5f, 0, 1, 1); b.rectTransform.offsetMin = new Vector2(110, 0); b.rectTransform.offsetMax = new Vector2(-40, -20);
            var sc = U.Label(card.transform, $"{mySc} - {thSc}", 60, U.Text, TextAnchor.MiddleCenter, FontStyle.Bold); sc.rectTransform.At(0.5f, 0.5f, 0, -10, 200, 80);
            if (!string.IsNullOrEmpty(f.stage)) { var st = U.Label(card.transform, f.stage.ToUpper(), 22, U.Dim, TextAnchor.LowerCenter); st.rectTransform.Fill(0, 8, 0, 0); }
            // what the fans thought beforehand
            int myVote = home ? Media.Vote(f) : 100 - Media.Vote(f);
            var fv = U.Label(card.transform, (Media.Upset(f) ? U.Col("UPSET  ", won ? U.Good : U.Red) : "") + $"{myVote}% of fans picked you", 22, U.Dim, TextAnchor.LowerRight);
            fv.rectTransform.Fill(0, 8, 30, 0);
        }

        /// <summary>One result: colour strips, tags (winner bright, loser dim), the score, the stage in a playoff.</summary>
        void ResultRow(Transform row, Fixture x)
        {
            int me = League.S.myTeam;
            bool mine = x.a == me || x.b == me;
            var cell = U.Box(row, mine ? new Color(1f, 0.74f, 0.2f, 0.18f) : U.Panel);
            cell.Size(62, -1, 1);
            var ta = League.T(x.a); var tb = League.T(x.b);
            bool aWon = x.sa > x.sb;
            var ca = U.Box(cell.transform, ta.Color, U.Square); ca.rectTransform.At(0, 0.5f, 0, 0, 8, 62, 0, 0.5f);
            var cb = U.Box(cell.transform, tb.Color, U.Square); cb.rectTransform.At(1, 0.5f, 0, 0, 8, 62, 1, 0.5f);
            var la = U.Label(cell.transform, ta.tag, 30, aWon ? U.Text : U.Dim, TextAnchor.MiddleRight, aWon ? FontStyle.Bold : FontStyle.Normal);
            la.rectTransform.Span(0, 0, 0.5f, 1); la.rectTransform.offsetMin = new Vector2(20, 0); la.rectTransform.offsetMax = new Vector2(-60, 0);
            var lb = U.Label(cell.transform, tb.tag, 30, !aWon ? U.Text : U.Dim, TextAnchor.MiddleLeft, !aWon ? FontStyle.Bold : FontStyle.Normal);
            lb.rectTransform.Span(0.5f, 0, 1, 1); lb.rectTransform.offsetMin = new Vector2(60, 0); lb.rectTransform.offsetMax = new Vector2(-20, 0);
            var sc = U.Label(cell.transform, $"{x.sa} - {x.sb}", 30, U.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            sc.rectTransform.At(0.5f, 0.5f, 0, 0, 110, 62);
            if (!string.IsNullOrEmpty(x.stage)) { var st = U.Label(cell.transform, x.stage, 18, U.Dim, TextAnchor.UpperCenter); st.rectTransform.At(0.5f, 1, 0, -2, 260, 22, 0.5f, 1); }
            if (Media.Upset(x)) { var up = U.Label(cell.transform, "UPSET", 16, U.Red, TextAnchor.LowerCenter, FontStyle.Bold); up.rectTransform.At(0.5f, 0, 0, 1, 120, 20, 0.5f, 0); }
        }
    }
}
