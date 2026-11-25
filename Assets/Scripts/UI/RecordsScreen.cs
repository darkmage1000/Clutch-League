using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ClutchLeague
{
    /// <summary>Standings > RECORDS: the record book, career leaders and the Hall of Fame (Data/Records.cs).</summary>
    public partial class Game
    {
        static bool standingsRecords;

        void RecordsView(RectTransform c)
        {
            var S = League.S;
            string dim = U.Hex(U.Dim), acc = U.Hex(U.Accent);

            // ---- left: the record book and career leaders
            var left = U.Box(c, U.Panel); left.rectTransform.Span(0, 0, 0.55f, 1); left.rectTransform.offsetMax = new Vector2(-12, -82);
            var list = U.Scroll(left.transform, out var sr, 4); ((RectTransform)sr.transform).Fill(24, 20, 24, 20);
            var h = U.Label(list, "RECORD BOOK", 30, U.Accent, TextAnchor.MiddleLeft, FontStyle.Bold); h.Size(46);
            var note = U.Label(list, $"<color=#{dim}>Single games played in full: your league and your own matches.</color>", 20, U.Dim, TextAnchor.UpperLeft); note.Size(30);
            foreach (var b in Records.Books)
            {
                var r = Records.Get(b.key);
                string val = r == null ? "-" : Records.Show(b.key, r.value) + (b.key == "comeback" ? " gold" : "");
                string who = r == null ? $"<color=#{dim}>no game yet</color>" : $"{r.who} <color=#{dim}>({r.team}{(r.champ != "" ? ", " + r.champ : "")} v {r.vs}, S{r.season})</color>";
                var l = U.Label(list, $"<b>{b.name}</b>\n<color=#{acc}><b>{val}</b></color>   {who}", 23, U.Text, TextAnchor.UpperLeft);
                l.Size(64);
            }
            var ch = U.Label(list, "CAREER LEADERS", 30, U.Accent, TextAnchor.MiddleLeft, FontStyle.Bold); ch.Size(58);
            var boards = new (string name, System.Func<PlayerData, int> val)[]
            {
                ("Titles", p => p.titles), ("Kills", p => p.kills), ("Assists", p => p.assists), ("MVPs", p => p.mvps), ("Games", p => p.games),
            };
            foreach (var bd in boards)
            {
                var top = S.players.Where(p => bd.val(p) > 0).OrderByDescending(bd.val).Take(3).ToList();
                string row = top.Count == 0 ? $"<color=#{dim}>-</color>" : string.Join("   ", top.Select((p, i) =>
                    $"{i + 1}. {(p.teamIdx == S.myTeam ? $"<color=#{U.Hex(U.Good)}>{p.name}</color>" : p.name)} <b>{bd.val(p)}</b>{(p.retired ? $" <color=#{dim}>(ret.)</color>" : "")}"));
                var l = U.Label(list, $"<b>{bd.name}</b>   {row}", 23, U.Text, TextAnchor.MiddleLeft); l.Size(40);
            }

            // ---- right: the Hall of Fame
            var right = U.Box(c, U.Panel); right.rectTransform.Span(0.55f, 0, 1, 1); right.rectTransform.offsetMin = new Vector2(12, 0); right.rectTransform.offsetMax = new Vector2(0, -82);
            var list2 = U.Scroll(right.transform, out var sr2, 4); ((RectTransform)sr2.transform).Fill(24, 20, 24, 20);
            var hh = U.Label(list2, "HALL OF FAME", 30, U.Accent, TextAnchor.MiddleLeft, FontStyle.Bold); hh.Size(46);
            var hn = U.Label(list2, $"<color=#{dim}>Inducted when they retire with a legacy of {Records.HallBar:0}+: games, kills, assists, MVPs, titles (x12) and a peak of 85+ / 90+.</color>", 20, U.Dim, TextAnchor.UpperLeft); hn.Size(56);
            if (S.hall.Count == 0)
            {
                var e = U.Label(list2, "Nobody yet.", 24, U.Dim, TextAnchor.MiddleLeft); e.Size(40);
            }
            foreach (var x in S.hall.OrderByDescending(x => x.legacy))
            {
                string nm = x.myClub == 1 ? U.Col(x.name, U.Good) : x.name;
                var l = U.Label(list2, $"<b>{nm}</b>  <color=#{dim}>{Champions.SlotName[x.position]} · {x.team} · inducted S{x.inducted}</color>\n" +
                    $"{x.titles} titles · peak {x.peak:0} · {x.games} games · {x.kills}/{x.deaths}/{x.assists} · {x.mvps} MVP", 22, U.Text, TextAnchor.UpperLeft);
                l.Size(66);
            }
            var cl = U.Label(list2, "ON THE WAY", 26, U.Accent, TextAnchor.MiddleLeft, FontStyle.Bold); cl.Size(56);
            foreach (var p in S.players.Where(p => !p.retired && p.teamIdx >= 0).OrderByDescending(Records.Legacy).Take(5))
            {
                var l = U.Label(list2, $"{(p.teamIdx == S.myTeam ? U.Col(p.name, U.Good) : p.name)}  <color=#{dim}>{League.T(p.teamIdx).tag}, {p.age}</color>   legacy <b>{Records.Legacy(p):0}</b> / {Records.HallBar:0}", 22, U.Text, TextAnchor.MiddleLeft);
                l.Size(38);
            }
        }
    }
}
