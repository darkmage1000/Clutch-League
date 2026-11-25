using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ClutchLeague
{
    /// <summary>Roster > ACADEMY (Data/Academy.cs): the academy squad, its league record, call-ups, send-downs.</summary>
    public partial class Game
    {
        void ShowAcademy()
        {
            var S = League.S; var me = League.Mine; string dim = U.Hex(U.Dim);
            U.Clear(popup);
            var veil = U.Box(popup, new Color(0, 0, 0, 0.82f), U.Square, "Dim"); veil.rectTransform.Fill(); veil.raycastTarget = true;
            var box = U.Box(popup, U.Panel2); box.rectTransform.At(0.5f, 0.5f, 0, 0, 1700, 980);
            var h = U.Label(box.transform, $"ACADEMY  <size=26><color=#{dim}>{me.academy.Count} / {Academy.Size} · academy league {me.academyW}-{me.academyL} this season</color></size>", 46, U.Accent, TextAnchor.UpperLeft, FontStyle.Bold);
            h.rectTransform.At(0, 1, 40, -24, 1600, 64, 0, 1);
            var info = U.Label(box.transform, $"Players {Academy.MaxAge} or younger, paid {Academy.WageMul * 100:0}% of a normal wage. They train every week with your coaches and facilities and play an academy league game each regular-season week (a win = a little extra growth). Sign free agents {Academy.MaxAge} or younger from their profile (SIGN TO ACADEMY).", 22, U.Dim, TextAnchor.UpperLeft);
            info.rectTransform.At(0, 1, 40, -92, 1620, 70, 0, 1);
            var list = U.Scroll(box.transform, out var sr, 8); ((RectTransform)sr.transform).Fill(40, 140, 40, 180);
            if (me.academy.Count == 0) { var e = U.Label(list, "Nobody in the academy yet.", 26, U.Dim, TextAnchor.MiddleLeft); e.Size(50); }
            foreach (var id in me.academy.ToList())
            {
                var p = League.P(id);
                var row = U.Box(list, U.Panel); row.Size(100);
                ProfileTap(row, p);
                int gain = p.gainLog != null && p.gainLog.Count > 0 ? p.gainLog.Last() : 0;
                var l = U.Label(row.transform, $"<b>{p.name}</b>  <color=#{dim}>{Champions.SlotName[p.position]} · age {p.age} · {new string('*', p.stars)} · {p.salary} G/wk</color>\nlevel <b>{p.Overall:0}</b>  <color=#{dim}>last week +{gain} stat points{(p.age > Academy.MaxAge ? " · too old for the academy: call up or release" : "")}</color>", 26, U.Text, TextAnchor.MiddleLeft);
                l.rectTransform.Fill(24, 0, 460, 0);
                var cu = U.Button(row.transform, "CALL UP", () => { if (!Academy.CallUp(p, out var why)) Toast("CAN'T CALL UP", why); League.Save(); ShowHub(); ShowAcademy(); }, U.Good, 22, U.Bg);
                ((RectTransform)cu.transform).At(1, 0.5f, -230, 0, 200, 64, 1, 0.5f);
                var rel = U.Button(row.transform, "RELEASE", () => { Academy.Release(p); League.Save(); ShowHub(); ShowAcademy(); }, U.Btn, 22);
                ((RectTransform)rel.transform).At(1, 0.5f, -20, 0, 200, 64, 1, 0.5f);
            }
            // bench players young enough to send down
            var down = me.roster.Skip(League.TeamSize).Select(League.P).Where(p => p.age <= Academy.MaxAge).ToList();
            if (down.Count > 0)
            {
                var dh = U.Label(list, "SEND DOWN FROM THE BENCH", 26, U.Accent, TextAnchor.MiddleLeft, FontStyle.Bold); dh.Size(56);
                foreach (var p in down)
                {
                    var row = U.Box(list, U.Panel); row.Size(80);
                    var l = U.Label(row.transform, $"<b>{p.name}</b>  <color=#{dim}>{Champions.SlotName[p.position]} · age {p.age} · level {p.Overall:0} · {p.salary} G/wk now, {Academy.Wage(p)} G/wk in the academy</color>", 24, U.Text, TextAnchor.MiddleLeft);
                    l.rectTransform.Fill(24, 0, 260, 0);
                    var sd = U.Button(row.transform, "SEND DOWN", () => { if (!Academy.SendDown(p, out var why)) Toast("CAN'T SEND DOWN", why); League.Save(); ShowHub(); ShowAcademy(); }, U.Btn, 22);
                    ((RectTransform)sd.transform).At(1, 0.5f, -20, 0, 220, 60, 1, 0.5f);
                }
            }
            var close = U.Button(box.transform, "CLOSE", () => U.Clear(popup), U.Accent, 32, U.Bg);
            ((RectTransform)close.transform).At(0.5f, 0, 0, 40, 360, 96, 0.5f, 0);
        }
    }
}
