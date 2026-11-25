using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ClutchLeague
{
    /// <summary>
    /// The press conference after an upset and the season report every 3-4 weeks (Data/Media.cs). Both queue up in
    /// AfterRound and open one after another once the round results are closed (ShowMediaQueue).
    /// </summary>
    public partial class Game
    {
        Fixture pendingPress;
        bool pendingReport;
        AllStars.Result pendingAllStar;

        /// <summary>Opens whatever media is waiting: the press conference, the All-Star break, then the report.</summary>
        void ShowMediaQueue()
        {
            if (pendingPress != null) { var f = pendingPress; ShowPress(f, Media.Questions(MyWon(f), f), 0); return; }
            if (pendingAllStar != null) { ShowAllStar(pendingAllStar); return; }
            if (pendingReport) { ShowReport(); return; }
        }

        /// <summary>The All-Star break: both regions' fives by fan vote, the showmatch, what your club got.</summary>
        void ShowAllStar(AllStars.Result r)
        {
            U.Clear(popup);
            Sfx.Fanfare();
            var sim = r.sim; string dim = U.Hex(U.Dim);
            var veil = U.Box(popup, new Color(0, 0, 0, 0.82f), U.Square, "Dim"); veil.rectTransform.Fill(); veil.raycastTarget = true;
            var box = U.Box(popup, U.Panel2); box.rectTransform.At(0.5f, 0.5f, 0, 0, 1700, 960);
            var h = U.Label(box.transform, "ALL-STAR WEEKEND", 54, U.Accent, TextAnchor.UpperCenter, FontStyle.Bold); h.rectTransform.Fill(0, 0, 0, 24);
            var mvp = sim.Mvp();
            string res = $"{Regions.Code[r.regions[0]]} <b>{sim.score[0]}</b> - <b>{sim.score[1]}</b> {Regions.Code[r.regions[1]]}   ·   {(int)sim.time / 60}:{(int)sim.time % 60:00}   ·   " +
                         $"{U.Col(Regions.Code[r.regions[sim.winner]] + " WIN", U.Good)}" + (mvp != null ? $"   ·   MVP {mvp.player.name} ({mvp.champ.name})" : "");
            var rl = U.Label(box.transform, res, 30, U.Text, TextAnchor.UpperCenter); rl.rectTransform.Fill(0, 0, 0, 100);
            for (int side = 0; side < 2; side++)
            {
                var col = U.Rect(box.transform, "Five"); col.Span(side * 0.5f, 0, side * 0.5f + 0.5f, 1); col.offsetMin = new Vector2(40, 170); col.offsetMax = new Vector2(-40, -160);
                var ch = U.Label(col, $"<b>{Regions.Name[r.regions[side]].ToUpper()} ALL-STARS</b>  <size=20><color=#{dim}>fan vote</color></size>", 30, side == sim.winner ? U.Good : U.Text, TextAnchor.UpperLeft);
                ch.rectTransform.At(0, 1, 0, 0, 760, 44, 0, 1);
                for (int k = 0; k < r.fives[side].Count; k++)
                {
                    var x = r.fives[side][k]; var u = sim.teams[side][k];
                    bool mine = x.p.teamIdx == League.S.myTeam;
                    string others = string.Join(", ", x.others.Select(o => $"{o.p.name} {o.vote}%"));
                    var l = U.Label(col, $"<color=#{dim}>{Champions.SlotName[k]}</color>  <b>{(mine ? U.Col(x.p.name, U.Good) : x.p.name)}</b> <color=#{dim}>({League.T(x.p.teamIdx).tag})</color>  {x.vote}%   {u.kills}/{u.deaths}/{u.assists} {u.champ.name}\n<size=18><color=#{dim}>{others}</color></size>", 24, U.Text, TextAnchor.UpperLeft);
                    l.rectTransform.At(0, 1, 0, -56 - k * 96, 760, 92, 0, 1);
                }
            }
            var m = U.Label(box.transform, r.mine + $"  <color=#{dim}>Every All-Star: +{AllStars.PlayerFans} fans, fired up next match; their club +{AllStars.ClubPay} G (+{AllStars.WinPay} for the winners).</color>", 23, U.Text, TextAnchor.LowerCenter);
            m.rectTransform.Fill(40, 140, 40, 0);
            var b = U.Button(box.transform, "CONTINUE", () => { pendingAllStar = null; League.Save(); U.Clear(popup); ShowMediaQueue(); }, U.Accent, 32, U.Bg);
            ((RectTransform)b.transform).At(0.5f, 0, 0, 30, 380, 90, 0.5f, 0);
        }

        bool MyWon(Fixture f) => (f.sa > f.sb ? f.a : f.b) == League.S.myTeam;

        void ShowPress(Fixture f, System.Collections.Generic.List<Media.Question> qs, int i)
        {
            U.Clear(popup);
            Sfx.Toast();
            int me = League.S.myTeam, opp = f.a == me ? f.b : f.a;
            bool won = MyWon(f);
            var dim = U.Box(popup, new Color(0, 0, 0, 0.8f), U.Square, "Dim"); dim.rectTransform.Fill(); dim.raycastTarget = true;
            var box = U.Box(popup, U.Panel2); box.rectTransform.At(0.5f, 0.5f, 0, 0, 1400, 860);
            var outlet = U.Label(box.transform, $"<b>{Media.Outlet.ToUpper()}</b>  <color=#{U.Hex(U.Dim)}>· POST-MATCH PRESS · question {i + 1} of {qs.Count}</color>", 26, U.Accent, TextAnchor.UpperLeft);
            outlet.rectTransform.At(0, 1, 40, -28, 1320, 40, 0, 1);
            string head = won ? $"UPSET! {League.T(me).name} stun {League.T(opp).name}" : $"UPSET: {League.T(opp).name} shock {League.T(me).name}";
            var h = U.Label(box.transform, head, 44, won ? U.Good : U.Red, TextAnchor.UpperLeft, FontStyle.Bold);
            h.rectTransform.At(0, 1, 40, -76, 1320, 60, 0, 1);
            var q = U.Label(box.transform, "\"" + qs[i].q + "\"", 34, U.Text, TextAnchor.UpperLeft);
            q.rectTransform.At(0, 1, 40, -170, 1320, 110, 0, 1);
            for (int k = 0; k < qs[i].answers.Length; k++)
            {
                var a = qs[i].answers[k];
                var b = U.Button(box.transform, a.text, () =>
                {
                    string fx = Media.Apply(a);
                    League.Save();
                    PressResult(f, qs, i, a.said, fx);
                }, U.Btn, 28);
                ((RectTransform)b.transform).At(0.5f, 1, 0, -320 - k * 130, 1240, 110, 0.5f, 1);
                U.Fit(b.GetComponentInChildren<Text>(), 18);
            }
        }

        void PressResult(Fixture f, System.Collections.Generic.List<Media.Question> qs, int i, string said, string fx)
        {
            U.Clear(popup);
            var dim = U.Box(popup, new Color(0, 0, 0, 0.8f), U.Square, "Dim"); dim.rectTransform.Fill(); dim.raycastTarget = true;
            var box = U.Box(popup, U.Panel2); box.rectTransform.At(0.5f, 0.5f, 0, 0, 1300, 520);
            var outlet = U.Label(box.transform, $"<b>{Media.Outlet.ToUpper()}</b>", 26, U.Accent, TextAnchor.UpperLeft); outlet.rectTransform.At(0, 1, 40, -28, 1220, 40, 0, 1);
            var s = U.Label(box.transform, said, 34, U.Text, TextAnchor.UpperLeft); s.rectTransform.At(0, 1, 40, -90, 1220, 150, 0, 1);
            var e = U.Label(box.transform, fx == "" ? "No real effect." : fx, 28, U.Good, TextAnchor.UpperLeft); e.rectTransform.At(0, 1, 40, -250, 1220, 90, 0, 1);
            bool more = i + 1 < qs.Count;
            var b = U.Button(box.transform, more ? "NEXT QUESTION" : "DONE", () =>
            {
                if (more) ShowPress(f, qs, i + 1);
                else { pendingPress = null; U.Clear(popup); ShowMediaQueue(); }
            }, U.Accent, 30, U.Bg);
            ((RectTransform)b.transform).At(0.5f, 0, 0, 36, 380, 90, 0.5f, 0);
        }

        void ShowReport()
        {
            U.Clear(popup);
            Sfx.Toast();
            var (title, body) = Media.Report();
            var dim = U.Box(popup, new Color(0, 0, 0, 0.8f), U.Square, "Dim"); dim.rectTransform.Fill(); dim.raycastTarget = true;
            var box = U.Box(popup, U.Panel2); box.rectTransform.At(0.5f, 0.5f, 0, 0, 1500, 940);
            var outlet = U.Label(box.transform, $"<b>{Media.Outlet.ToUpper()}</b>  <color=#{U.Hex(U.Dim)}>· SEASON {League.S.season} REPORT</color>", 26, U.Accent, TextAnchor.UpperLeft);
            outlet.rectTransform.At(0, 1, 40, -28, 1420, 40, 0, 1);
            var h = U.Label(box.transform, title, 52, U.Text, TextAnchor.UpperLeft, FontStyle.Bold); h.rectTransform.At(0, 1, 40, -76, 1420, 70, 0, 1);
            var line = U.Box(box.transform, U.Line, U.Square); line.rectTransform.At(0, 1, 40, -156, 1420, 2, 0, 1);
            var holder = U.Rect(box.transform, "Body"); holder.Fill(40, 150, 40, 176);
            var list = U.Scroll(holder, out var sr, 4); ((RectTransform)sr.transform).Fill();
            var t = U.Label(list, body, 28, U.Text, TextAnchor.UpperLeft);
            t.Size(Mathf.Max(600, 40 * body.Split('\n').Length + 40));
            var b = U.Button(box.transform, "CLOSE", () =>
            {
                Media.ReportDone();
                League.Note($"{Media.Outlet}: {title}");
                League.Save();
                pendingReport = false;
                U.Clear(popup);
                ShowMediaQueue();
            }, U.Accent, 32, U.Bg);
            ((RectTransform)b.transform).At(0.5f, 0, 0, 36, 380, 96, 0.5f, 0);
        }

        /// <summary>The fan vote as a small bar: team a's share on the left in its colour, b's on the right.</summary>
        void FanVoteBar(Transform parent, Fixture f, float x, float y, float w)
        {
            int va = Media.Vote(f);
            var ta = League.T(f.a); var tb = League.T(f.b);
            var lab = U.Label(parent, $"FAN VOTE   <b>{ta.tag} {va}%</b>  ·  <b>{100 - va}% {tb.tag}</b>", 24, U.Dim, TextAnchor.LowerRight);
            lab.rectTransform.At(1, 1, x, y, w, 34, 1, 1);
            var bg = U.Box(parent, ta.Color, U.Square); bg.rectTransform.At(1, 1, x, y - 40, w, 14, 1, 1); bg.raycastTarget = false;
            var right = U.Box(bg.transform, tb.Color, U.Square); right.rectTransform.Span(va / 100f, 0, 1, 1); right.raycastTarget = false;
        }
    }
}
