using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ClutchLeague
{
    /// <summary>
    /// Brackets (2026-11-25, user: "a way for me to see the worlds and any tourney's bracket"): Standings > BRACKET
    /// shows the chosen region and division's tournament (Division 1 playoffs in the career's format, Division 2's
    /// Contenders Cup), Standings > WORLD shows the World Championship or the Challenger Cup. Every tournament is drawn
    /// the same way: a column per round (a round is a week), its matches as cards - both teams, the score, the winner
    /// lit, your team marked, the Swiss record a match was played on - and rounds not drawn yet as TBD cards.
    /// </summary>
    public partial class Game
    {
        static bool standingsBracket;
        static int worldEvent;   // 0 Worlds, 1 Challenger Cup

        struct BRound { public string title, note; public int expect; public List<Fixture> fx; }

        static BRound R(string title, int expect, string note) => new BRound { title = title, expect = expect, note = note, fx = new List<Fixture>() };

        /// <summary>The rounds of a tournament (templates) with its played and drawn fixtures put in place by week.</summary>
        static List<BRound> Rounds(List<BRound> template, List<Fixture> fx, int firstWeek)
        {
            foreach (var f in fx)
            {
                int k = f.week - firstWeek;
                if (k < 0) continue;
                while (template.Count <= k) template.Add(R("ROUND " + (template.Count + 1), 0, ""));
                template[k].fx.Add(f);
            }
            return template;
        }

        static List<BRound> PlayoffTemplate(int format) => format switch
        {
            1 => new List<BRound> { R("UPPER SEMIS", 2, "best of 3"), R("UPPER FINAL · LOWER ROUND", 2, "best of 3"), R("LOWER FINAL", 1, "best of 3"), R("FINAL", 1, "best of 5") },
            2 => new List<BRound> { R("SWISS 1", 4, "best of 3"), R("SWISS 2", 4, "same records meet"), R("SWISS 3", 2, "2 wins in, 2 losses out"), R("SEMIFINALS", 2, "best of 3"), R("FINAL", 1, "best of 5") },
            3 => new List<BRound> { R("GROUPS 1", 2, "best of 3"), R("GROUPS 2", 2, "best of 3"), R("GROUPS 3", 2, "best of 3"), R("SEMIFINALS", 2, "best of 3"), R("FINAL", 1, "best of 5") },
            _ => new List<BRound> { R("SEMIFINALS", 2, "best of 3"), R("FINAL", 1, "best of 5") },
        };

        static List<BRound> CupTemplate() => new List<BRound>
        {
            R("SWISS 1", 4, "best of 1"), R("SWISS 2", 4, "1-0 v 1-0 best of 3 · 0-1 v 0-1 best of 1"), R("SWISS 3", 2, "best of 3 · win = knockouts"),
            R("SEMIFINALS", 2, "best of 5"), R("FINAL", 1, "best of 5"),
        };

        /// <summary>Standings > BRACKET: the region and division's tournament, full width.</summary>
        void RegionBracket(RectTransform c, int reg, int div)
        {
            var S = League.S;
            var box = U.Box(c, U.Panel); box.rectTransform.Fill(0, 0, 0, 82);
            string title, info; List<BRound> rounds; string champ = null;
            if (div == 0)
            {
                var fx = S.fixtures.Where(f => f.region == reg && f.div == 0 && f.stage != "").ToList();
                rounds = Rounds(PlayoffTemplate(S.settings.tourney), fx, League.Weeks + 1);
                title = $"{Regions.Code[reg]} PLAYOFFS";
                info = Playoffs.Describe(S.settings.tourney) + $" Champion +1500 G.";
                int ch = League.Champion(reg);
                if (ch >= 0) champ = League.T(ch).name;
                if (fx.Count == 0) info += S.phase == 0 ? $"  Starts after week {League.Weeks}." : "";
            }
            else
            {
                var fx = Cups.Of(reg);
                rounds = Rounds(CupTemplate(), fx, League.Weeks + 1);
                title = $"{Regions.Code[reg]} {Cups.Name.ToUpper()}";
                info = $"All eight Division 2 teams, played alongside the Division 1 playoffs. Prizes: winner {Cups.Prize[0]} G, runner-up {Cups.Prize[1]}, semifinal {Cups.Prize[2]}, out 1-2 {Cups.Prize[3]}, out 0-2 {Cups.Prize[4]}.";
                var fin = fx.FirstOrDefault(f => f.stage == "Cup Final" && f.played);
                if (fin != null) champ = League.T(fin.sa > fin.sb ? fin.a : fin.b).name;
                if (fx.Count == 0) info += S.phase == 0 ? $"  Starts after week {League.Weeks}." : "  Not held this season (it starts with the next playoffs).";
            }
            BracketHeader(box.rectTransform, title, info, champ);
            DrawBracket(box.rectTransform, rounds, false);
        }

        /// <summary>Standings > WORLD: the World Championship or the Challenger Cup as a bracket.</summary>
        void WorldView(RectTransform c)
        {
            var S = League.S;
            var box = U.Box(c, U.Panel); box.rectTransform.Fill(0, 0, 0, 82);
            int ev = worldEvent == 0 ? Internationals.Worlds : Internationals.Cup;
            string[] names = { "WORLDS", "CHALLENGER CUP" };
            for (int i = 0; i < 2; i++)
            {
                int ii = i; bool on = worldEvent == i;
                var b = U.Button(box.transform, names[i], () => { worldEvent = ii; ShowHub(); }, on ? U.Accent : U.Btn, 22, on ? U.Bg : U.Text);
                ((RectTransform)b.transform).At(1, 1, -24 - (1 - i) * 250, -18, 240, 52, 1, 1);
            }
            var prize = ev == Internationals.Worlds ? Internationals.WorldsPrize : Internationals.CupPrize;
            string who = ev == Internationals.Worlds ? "Division 1: every region's champion + the runners-up of the two strongest regions (8 teams). Grand Final best of 5."
                                                     : "Division 2: every region's Division 2 winner (6 teams, the top two seeds skip round one). All best of 3.";
            string info = who + $"  Prizes: winner {prize[0]} G, runner-up {prize[1]}, semifinal {prize[2]}, first round {prize[3]}.";
            var fx = S.fixtures.Where(x => x.region == ev).ToList();
            if (fx.Count == 0)
            {
                var teams = Internationals.Teams(ev).ToList();
                info += teams.Count > 0 ? "  Qualified: " + string.Join(", ", teams.Select(t => League.T(t).tag)) : "  Played after the regional playoffs.";
            }
            int first = fx.Count > 0 ? fx.Min(f => f.week) : 0;
            var tmpl = ev == Internationals.Worlds
                ? new List<BRound> { R("QUARTERFINALS", 4, "best of 3"), R("SEMIFINALS", 2, "best of 3"), R("GRAND FINAL", 1, "best of 5") }
                : new List<BRound> { R("ROUND 1", 2, "best of 3 · seeds 1-2 wait"), R("SEMIFINALS", 2, "best of 3"), R("FINAL", 1, "best of 3") };
            int ch = Internationals.Champion(ev);
            BracketHeader(box.rectTransform, Internationals.Name(ev).ToUpper(), info, ch >= 0 ? League.T(ch).name : null, 1080);
            DrawBracket(box.rectTransform, Rounds(tmpl, fx, first), true);
        }

        void BracketHeader(RectTransform box, string title, string info, string champ, float infoW = 1700)
        {
            var h = U.Label(box, $"<b>{title}</b>" + (champ != null ? "   " + U.Col("CHAMPION: " + champ.ToUpper(), U.Accent) : ""), 34, U.Text, TextAnchor.UpperLeft);
            h.rectTransform.At(0, 1, 28, -16, 1300, 48, 0, 1);
            var i = U.Label(box, info, 21, U.Dim, TextAnchor.UpperLeft);
            i.rectTransform.At(0, 1, 28, -66, infoW, 60, 0, 1);
        }

        void DrawBracket(RectTransform box, List<BRound> rounds, bool regions)
        {
            var S = League.S;
            var area = U.Rect(box, "Bracket"); area.Fill(16, 16, 16, 140);
            int n = rounds.Count;
            for (int k = 0; k < n; k++)
            {
                var r = rounds[k];
                var col = U.Rect(area, "Round"); col.Span((float)k / n, 0, (float)(k + 1) / n, 1);
                col.offsetMin = new Vector2(6, 0); col.offsetMax = new Vector2(-6, 0);
                var bg = U.Box(col, new Color(0, 0, 0, 0.18f)); bg.rectTransform.Fill(); bg.raycastTarget = false;
                var t = U.Label(col, $"<b>{r.title}</b>\n<size=17>{r.note}</size>", 22, U.Accent, TextAnchor.UpperCenter);
                t.rectTransform.Fill(4, 0, 4, 6); t.lineSpacing = 0.9f;
                // swiss rounds read best top to bottom: higher records first
                var fx = r.fx.OrderByDescending(f => RecordOf(f).wins).ThenBy(f => f.stage).ToList();
                int cards = Mathf.Max(r.expect, fx.Count);
                var cardsArea = U.Rect(col, "Cards"); cardsArea.Fill(0, 0, 0, 64);
                for (int j = 0; j < cards; j++)
                {
                    float y0 = 1f - (j + 1f) / cards, y1 = 1f - (float)j / cards;
                    var slot = U.Rect(cardsArea, "Slot"); slot.Span(0, y0, 1, y1);
                    var card = U.Box(slot, U.Panel2); card.rectTransform.At(0.5f, 0.5f, 0, 0, 0, 112); card.rectTransform.anchorMin = new Vector2(0, 0.5f); card.rectTransform.anchorMax = new Vector2(1, 0.5f);
                    card.rectTransform.offsetMin = new Vector2(8, -56); card.rectTransform.offsetMax = new Vector2(-8, 56);
                    if (j < fx.Count) MatchCard(card.rectTransform, fx[j], regions);
                    else { var tbd = U.Label(card.transform, "TBD", 24, U.Dim, TextAnchor.MiddleCenter); tbd.rectTransform.Fill(); }
                }
            }
        }

        /// <summary>The Swiss record both teams brought into this match (wins, losses of `a`; ties for b look the same by pairing).</summary>
        static (int wins, int losses) RecordOf(Fixture f)
        {
            if (f.stage == null || !f.stage.Contains("Swiss")) return (-1, -1);
            var S = League.S;
            int w = 0, l = 0;
            foreach (var x in S.fixtures)
            {
                if (x == f || !x.played || x.region != f.region || x.div != f.div || x.week >= f.week || x.stage == null || !x.stage.Contains("Swiss")) continue;
                if (x.a != f.a && x.b != f.a) continue;
                bool won = (x.sa > x.sb ? x.a : x.b) == f.a;
                if (won) w++; else l++;
            }
            return (w, l);
        }

        void MatchCard(RectTransform card, Fixture f, bool regions)
        {
            var S = League.S;
            int me = S.myTeam;
            bool mine = f.a == me || f.b == me;
            if (mine) { var o = U.Box(card, new Color(U.Good.r, U.Good.g, U.Good.b, 0.16f)); o.rectTransform.Fill(); o.raycastTarget = false; }
            var rec = RecordOf(f);
            int va = Media.Vote(f);
            string cap = (rec.wins >= 0 ? $"{rec.wins}-{rec.losses} · " : "") + "Bo" + League.BestOf(f) + $" · fans {va}-{100 - va}" + (Media.Upset(f) ? " · UPSET" : "");
            var c = U.Label(card, cap, 15, U.Dim, TextAnchor.UpperRight); c.rectTransform.Fill(0, 0, 8, 2);
            for (int side = 0; side < 2; side++)
            {
                int t = side == 0 ? f.a : f.b; var team = League.T(t);
                bool won = f.played && (side == 0 ? f.sa > f.sb : f.sb > f.sa);
                bool lost = f.played && !won;
                float y = side == 0 ? -20 : -64;
                var strip = U.Box(card, new Color(team.r, team.g, team.b)); strip.rectTransform.At(0, 1, 8, y, 6, 32, 0, 1);
                string nm = team.tag + (regions ? $" <size=16>({Regions.Code[team.region]})</size>" : "") + $"  <size=17>{team.name}</size>";
                var l = U.Label(card, nm, 22, lost ? U.Dim : t == me ? U.Good : U.Text, TextAnchor.MiddleLeft, won ? FontStyle.Bold : FontStyle.Normal);
                l.rectTransform.At(0, 1, 20, y, 0, 32, 0, 1); l.rectTransform.anchorMax = new Vector2(1, 1); l.rectTransform.offsetMax = new Vector2(-44, l.rectTransform.offsetMax.y);
                l.horizontalOverflow = HorizontalWrapMode.Wrap; l.resizeTextForBestFit = true; l.resizeTextMinSize = 14; l.resizeTextMaxSize = 22;
                var sc = U.Label(card, f.played ? (side == 0 ? f.sa : f.sb).ToString() : "", 26, won ? U.Accent : U.Dim, TextAnchor.MiddleRight, FontStyle.Bold);
                sc.rectTransform.At(1, 1, -12, y, 36, 32, 1, 1);
            }
        }
    }
}
