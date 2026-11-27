using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ClutchLeague
{
    public partial class Game
    {
        enum Tab { Home, Roster, Coaches, Org, Transfers, Standings, SoloQ, Champions, Settings }
        Tab tab = Tab.Home;

        // ================================================================ TITLE
        void ShowTitle()
        {
            Sfx.PlayMusic(Sfx.Track.Menu);
            Clear();
            // the arena: night background, two stage lights, a warm floor glow, faint court lines
            var bg = U.Box(screen, U.Bg, U.Square); bg.rectTransform.Fill();
            var shade = U.Box(screen, new Color(0.16f, 0.09f, 0.3f, 0.55f), U.Grad); shade.rectTransform.Fill();
            shade.rectTransform.localScale = new Vector3(1, -1, 1);   // violet from the top
            for (int k = 0; k < 2; k++)
            {
                var beam = U.Box(screen, k == 0 ? new Color(0.45f, 0.6f, 1f, 0.16f) : new Color(1f, 0.7f, 0.3f, 0.14f), U.Soft, "Beam");
                beam.rectTransform.At(k == 0 ? 0.22f : 0.78f, 0.75f, 0, 0, 420, 1700);
                beam.rectTransform.localEulerAngles = new Vector3(0, 0, k == 0 ? -28 : 28);
                var p = beam.gameObject.AddComponent<UiPulse>(); p.speed = 0.35f; p.lo = 0.55f; p.hi = 1f; p.sway = 4f; p.phase = k * 2f;
            }
            var floor = U.Box(screen, new Color(1f, 0.62f, 0.2f, 0.22f), U.Soft, "Floor"); floor.rectTransform.At(0.5f, 0.02f, 0, 0, 2600, 520);
            floor.gameObject.AddComponent<UiPulse>().speed = 0.5f;
            for (int k = -6; k <= 6; k++)
            {
                var ln = U.Box(screen, new Color(1, 1, 1, 0.025f), U.Square, "Line"); ln.rectTransform.At(0.5f + k * 0.08f, 0.22f, 0, 0, 3, 700);
                ln.rectTransform.localEulerAngles = new Vector3(0, 0, k * 6f);
            }

            // champions line up either side of the menu
            var lineup = new[] { "kestrel", "isolde", "maribel", "orrin", "nyx", "kord" };
            for (int k = 0; k < lineup.Length; k++)
            {
                var c = Champions.All.Find(x => x.id == lineup[k]); if (c == null) continue;
                bool left = k < 3; int depth = k % 3;            // 0 = nearest the middle
                float x = left ? 0.245f - depth * 0.095f : 0.755f + depth * 0.095f;
                float size = 300 - depth * 50;
                var glow = U.Box(screen, Color.Lerp(Champions.RoleColor[(int)c.role], Color.white, 0.2f) * new Color(1, 1, 1, 0.35f), U.Soft, "Glow");
                glow.rectTransform.At(x, 0.31f, 0, 0, size * 1.7f, size * 1.7f);
                var pg = glow.gameObject.AddComponent<UiPulse>(); pg.speed = 0.8f; pg.phase = k; pg.lo = 0.5f;
                var p = U.Portrait(screen, c, size, false);
                p.rectTransform.At(x, 0.31f, 0, 0, size, size);
                p.color = new Color(p.color.r, p.color.g, p.color.b, 1f - depth * 0.15f);
                var nm = U.Label(screen, c.name.ToUpper(), 20 - depth * 2, new Color(1, 1, 1, 0.55f - depth * 0.12f), TextAnchor.UpperCenter, FontStyle.Bold);
                nm.rectTransform.At(x, 0.31f, 0, -size * 0.5f - 8, 260, 30, 0.5f, 1);
            }

            // the crest and the name
            if (U.Crest != null)
            {
                var halo = U.Box(screen, new Color(1f, 0.75f, 0.3f, 0.25f), U.Soft, "Halo"); halo.rectTransform.At(0.5f, 0.84f, 0, 0, 420, 420);
                halo.gameObject.AddComponent<UiPulse>().speed = 0.9f;
                var crest = U.Box(screen, Color.white, U.Crest, "Crest"); crest.type = Image.Type.Simple; crest.preserveAspect = true;
                crest.rectTransform.At(0.5f, 0.84f, 0, 0, 230, 230);
            }
            var title = U.Label(screen, "CLUTCH LEAGUE", 132, U.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.At(0.5f, 0.655f, 0, 0, 1700, 170);
            var sh = title.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.6f); sh.effectDistance = new Vector2(4, -5);
            var bar = U.Box(screen, U.Accent, U.Square, "Bar"); bar.rectTransform.At(0.5f, 0.585f, 0, 0, 620, 6);
            var sub = U.Label(screen, "E S P O R T S   O R G   M A N A G E R", 30, U.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            sub.rectTransform.At(0.5f, 0.548f, 0, 0, 1400, 50);

            // menu
            string summary = League.SaveSummary();
            if (summary != null)
            {
                var c = U.Button(screen, "CONTINUE", () => { if (League.Load()) ShowHub(); else ShowNewCareer(); }, U.Accent, 46, U.Bg);
                ((RectTransform)c.transform).At(0.5f, 0.40f, 0, 0, 600, 116);
                var info = U.Label(screen, summary, 24, U.Dim, TextAnchor.MiddleCenter);
                info.rectTransform.At(0.5f, 0.335f, 0, 0, 900, 40);
            }
            var n = U.Button(screen, summary != null ? "NEW CAREER" : "START CAREER", ShowNewCareer, summary != null ? U.Btn : U.Accent, 40, summary != null ? U.Text : U.Bg);
            ((RectTransform)n.transform).At(0.5f, summary != null ? 0.245f : 0.36f, 0, 0, 600, 104);
            var q = U.Button(screen, "QUIT", () => QuitGame(false), U.Btn, 32);
            ((RectTransform)q.transform).At(0.5f, summary != null ? 0.135f : 0.255f, 0, 0, 360, 84);
            var foot = U.Label(screen, "Draft  ·  Coach  ·  Win the trophy          6 regions  ·  2 divisions  ·  World Championship", 24, new Color(1, 1, 1, 0.45f), TextAnchor.MiddleCenter);
            foot.rectTransform.At(0.5f, 0.05f, 0, 0, 1700, 44);
        }

        // ================================================================ HUB
        Tab lastHubTab = (Tab)(-1);

        public void ShowHub()
        {
            // every button rebuilds the hub: remember where each list was scrolled so staying on the same tab doesn't
            // jump back to the top (e.g. picking training for a player at the bottom of the roster)
            var kept = new List<Vector2>();
            if (tab == lastHubTab) foreach (var sr0 in screen.GetComponentsInChildren<ScrollRect>()) kept.Add(sr0.content.anchoredPosition);
            Clear();
            view.Teardown();
            Sfx.PlayMusic(Sfx.Track.Menu);
            var S = League.S;
            var me = League.Mine;
            U.Arena(screen);

            // top bar
            // top bar: team badge and name on the left, the numbers that matter as chips on the right
            var top = U.Box(screen, new Color(0.07f, 0.075f, 0.11f, 0.92f), U.Square); top.rectTransform.Span(0, 1, 1, 1); top.rectTransform.offsetMin = new Vector2(0, -110);
            var glowT = U.Box(top.transform, new Color(me.r, me.g, me.b, 0.22f), U.Grad); glowT.rectTransform.Fill();
            var rule = U.Box(top.transform, new Color(me.r, me.g, me.b, 0.85f), U.Square, "Rule"); rule.rectTransform.Span(0, 0, 1, 0); rule.rectTransform.offsetMax = new Vector2(0, 3);
            var stripe = U.Box(top.transform, me.Color, U.Square); stripe.rectTransform.At(0, 0.5f, 0, 0, 10, 110, 0, 0.5f);
            var badge = U.Box(top.transform, me.Color, U.Circle, "Badge"); badge.rectTransform.At(0, 0.5f, 34, 0, 78, 78, 0, 0.5f);
            var btag = U.Label(badge.transform, me.tag, 26, U.Bg, TextAnchor.MiddleCenter, FontStyle.Bold); btag.rectTransform.Fill();
            var nm = U.Label(top.transform, me.name.ToUpper(), 44, U.Text, TextAnchor.UpperLeft, FontStyle.Bold); nm.rectTransform.Fill(132, 0, 900, 12);
            var sub2 = U.Label(top.transform, $"{Regions.Name[me.region]}  ·  {Regions.DivName[me.div]}  ·  owner {S.owner.name}" + (me.titles + me.intlTitles > 0 ? $"  ·  {U.Col(new string('*', me.titles + me.intlTitles) + " titles", U.Accent)}" : ""), 22, U.Dim, TextAnchor.LowerLeft);
            sub2.rectTransform.Fill(134, 14, 900, 0);
            string phase = S.phase == 0 ? $"Week {S.week} / {League.Weeks}" : S.phase == 1 ? "Playoffs" : S.phase == 4 ? "Internationals" : S.phase == 3 ? $"Window {S.windowWeek} / {Transfers.WindowWeeks}" : "Season over";
            int place = League.Standings().IndexOf(S.myTeam) + 1;
            var chips = new (string cap, string val, Color col)[]
            {
                ($"Season {S.season}", phase, U.Text),
                ("Record", $"{me.wins}-{me.losses}  <size=22><color=#{U.Hex(U.Dim)}>#{place}</color></size>", U.Text),
                ("Bank", $"{me.gold:N0} G", U.Accent),
                ("Fans", $"{me.fans:N0}", U.Text),
            };
            for (int k = 0; k < chips.Length; k++)
            {
                var ch = U.Chip(top.transform, chips[k].cap, chips[k].val, chips[k].col, 28);
                ch.rectTransform.At(1, 0.5f, -24 - (chips.Length - 1 - k) * 232, 0, 220, 82, 1, 0.5f);
            }

            // nav
            var nav = U.Column(screen, 10);
            var navRt = (RectTransform)nav.transform; navRt.Span(0, 0, 0, 1); navRt.offsetMin = new Vector2(24, 24); navRt.offsetMax = new Vector2(330, -134);
            foreach (Tab t in System.Enum.GetValues(typeof(Tab)))
            {
                var tt = t;
                bool on = t == tab;
                var b = U.NavTab(nav.transform, t == Tab.SoloQ ? "SOLO Q" : t.ToString().ToUpper(), t.ToString().ToLower(), on, () => { Sfx.Tab(); tab = tt; ShowHub(); });
                b.Size(84);
            }

            var content = U.Rect(screen, "Content");
            content.Fill(360, 24, 24, 134);
            if (tab != lastHubTab) content.gameObject.AddComponent<UiFadeIn>();   // a new page slides in; rebuilds on the same page don't
            switch (tab)
            {
                case Tab.Home: HomeTab(content); break;
                case Tab.Roster: RosterTab(content); break;
                case Tab.Coaches: StaffTab(content); break;
                case Tab.Org: OrgTab(content); break;
                case Tab.Transfers: TransfersTab(content); break;
                case Tab.Standings: StandingsTab(content); break;
                case Tab.SoloQ: SoloQTab(content); break;
                case Tab.Champions: ChampionsTab(content); break;
                case Tab.Settings: SettingsTab(content); break;
            }
            if (tab == lastHubTab)
            {
                var now = content.GetComponentsInChildren<ScrollRect>();
                for (int i = 0; i < now.Length && i < kept.Count; i++) now[i].content.anchoredPosition = kept[i];
            }
            lastHubTab = tab;
        }

        // ---------------------------------------------------------------- HOME
        void HomeTab(RectTransform c)
        {
            var S = League.S;
            var card = U.Box(c, U.Panel); card.rectTransform.Span(0, 0, 0.6f, 1); card.rectTransform.offsetMax = new Vector2(-12, 0);
            var f = League.MyFixture();
            if (S.phase == 3)
            {
                var h = U.Label(card.transform, $"TRANSFER WINDOW · WEEK {S.windowWeek} OF {Transfers.WindowWeeks}", 34, U.Accent, TextAnchor.UpperLeft, FontStyle.Bold); h.rectTransform.Fill(40, 0, 40, 36);
                int starters = League.Mine.roster.Count;
                var body = U.Label(card.transform,
                    "The off-season. Sign free agents (rookies to veterans), buy players from other teams, hire coaches. " +
                    "Every player names a salary and whether they want to start; clubs want a fee for their players.\n\n" +
                    $"Other clubs make their moves each week. When the window closes, season {S.season} starts.\n\n" +
                    (starters < League.TeamSize ? U.Col($"You need at least {League.TeamSize} players (you have {starters}).", U.Red) : $"Roster {starters}/{League.RosterMax}."),
                    30, U.Text, TextAnchor.UpperLeft);
                body.rectTransform.Fill(40, 220 + 64 * Mathf.Min(3, S.bids.Count), 40, 100);
                var go = U.Button(card.transform, "TRANSFERS", () => { tab = Tab.Transfers; ShowHub(); }, U.Accent, 36, U.Bg);
                ((RectTransform)go.transform).At(0, 0, 40, 40, 360, 120, 0, 0);
                // other clubs' bids for your players
                float by = 210;
                foreach (var bid in S.bids.ToList().Take(3))
                {
                    var bb = bid; var bp = League.P(bid.player);
                    var bl = U.Label(card.transform, $"{U.Col(League.T(bid.team).name, U.Accent)} bid <b>{bid.fee} G</b> for {bp.name} ({Champions.SlotName[bp.position]})", 26, U.Text, TextAnchor.MiddleLeft);
                    bl.rectTransform.At(0, 0, 40, by, 760, 60, 0, 0);
                    var acc = U.Button(card.transform, "SELL", () => { Sfx.CoinIn(); Transfers.AcceptBid(bb); League.Save(); ShowHub(); }, U.Good, 22, U.Bg);
                    ((RectTransform)acc.transform).At(0, 0, 810, by, 150, 56, 0, 0);
                    var dec = U.Button(card.transform, "DECLINE", () => { S.bids.Remove(bb); League.Save(); ShowHub(); }, U.Btn, 22);
                    ((RectTransform)dec.transform).At(0, 0, 970, by, 150, 56, 0, 0);
                    by += 64;
                }
                bool last = S.windowWeek >= Transfers.WindowWeeks;
                var next = U.Button(card.transform, last ? "START SEASON" : "NEXT WEEK", () =>
                {
                    if (League.Mine.roster.Count < League.TeamSize) { Toast("NOT ENOUGH PLAYERS", $"Sign at least {League.TeamSize} players before the season starts.", "OK"); return; }
                    Sfx.Week(); League.WindowWeek(); League.Save(); ShowHub();
                }, U.Btn, 32);
                ((RectTransform)next.transform).At(0, 0, 420, 40, 300, 120, 0, 0);
                if (!last)
                {
                    var skip = U.Button(card.transform, "CLOSE WINDOW", () =>
                    {
                        if (League.Mine.roster.Count < League.TeamSize) { Toast("NOT ENOUGH PLAYERS", $"Sign at least {League.TeamSize} players before the season starts.", "OK"); return; }
                        Sfx.Week(); League.CloseWindow(); League.Save(); ShowHub();
                    }, U.Btn, 26);
                    ((RectTransform)skip.transform).At(0, 0, 740, 40, 280, 120, 0, 0);
                }
            }
            else if (S.phase == 2)
            {
                int champ = League.Champion();
                var h = U.Label(card.transform, "SEASON " + S.season + " CHAMPIONS", 34, U.Dim, TextAnchor.UpperLeft, FontStyle.Bold); h.rectTransform.Fill(40, 0, 40, 36);
                var n = U.Label(card.transform, champ >= 0 ? League.T(champ).name : "-", 76, U.Accent, TextAnchor.UpperLeft, FontStyle.Bold); n.rectTransform.Fill(40, 0, 40, 90);
                var body = U.Label(card.transform, champ == S.myTeam ? "Your team lifted the trophy. Run it back?" : "Next season: sign better players, train smarter, draft sharper.", 32, U.Text, TextAnchor.UpperLeft);
                body.rectTransform.Fill(40, 0, 40, 210);
                var b = U.Button(card.transform, "OFF-SEASON: OPEN THE WINDOW", () => { Sfx.Week(); League.NewSeason(); League.Save(); ShowHub(); }, U.Accent, 34, U.Bg);
                ((RectTransform)b.transform).At(0, 0, 40, 40, 560, 120, 0, 0);
            }
            else if (f == null)
            {
                var h = U.Label(card.transform, S.phase == 1 ? "PLAYOFFS" : S.phase == 4 ? "INTERNATIONALS" : "NO MATCH THIS WEEK", 34, U.Dim, TextAnchor.UpperLeft, FontStyle.Bold); h.rectTransform.Fill(40, 0, 40, 36);
                var body = U.Label(card.transform, S.phase == 1 ? "You're watching from the stands this round." : S.phase == 4 ? "The World Championship and the Challenger Cup are on. See them under Standings > WORLD." : "Rest week.", 34, U.Text, TextAnchor.UpperLeft);
                body.rectTransform.Fill(40, 0, 40, 110);
                var b = U.Button(card.transform, "SIMULATE ROUND", () => { Sfx.Week(); FinishRound("Round complete"); }, U.Accent, 40, U.Bg);
                ((RectTransform)b.transform).At(0, 0, 40, 40, 560, 120, 0, 0);
            }
            else
            {
                int opp = f.a == S.myTeam ? f.b : f.a;
                var o = League.T(opp);
                string stage = (f.region < 0 ? Internationals.Short(f.region).ToUpper() + " · " : Cups.Is(f) ? Cups.Name.ToUpper() + " · " : "")
                             + (f.stage != "" ? (Cups.Is(f) ? f.stage.Substring(4) : f.stage).ToUpper() + " · BEST OF " + League.BestOf(f) : "NEXT MATCH · BEST OF 3");
                var h = U.Label(card.transform, stage, 30, U.Accent, TextAnchor.UpperLeft, FontStyle.Bold); h.rectTransform.Fill(40, 0, 40, 34);
                FanVoteBar(card.transform, f, -40, -30, 460);
                var n = U.Label(card.transform, "vs " + o.name, 70, U.Text, TextAnchor.UpperLeft, FontStyle.Bold); n.rectTransform.Fill(40, 0, 40, 80);
                var rec = U.Label(card.transform, $"{o.wins}-{o.losses}  ·  team rating {League.TeamRating(opp):0} (yours {League.TeamRating(S.myTeam):0})  ·  coach {o.coach.name} ({o.coach.draft} draft)", 28, U.Dim, TextAnchor.UpperLeft);
                rec.rectTransform.Fill(40, 0, 40, 170);
                var scout = U.Label(card.transform, ScoutReport(opp), 25, U.Text, TextAnchor.UpperLeft);
                scout.rectTransform.Fill(40, 170, 40, 230);
                var play = U.Button(card.transform, "PLAY  (DRAFT + WATCH)", PlayMyMatch, U.Accent, 38, U.Bg);
                ((RectTransform)play.transform).At(0, 0, 40, 40, 620, 120, 0, 0);
                var quick = U.Button(card.transform, "QUICK SIM", QuickSimMyMatch, U.Btn, 34);
                ((RectTransform)quick.transform).At(0, 0, 690, 40, 330, 120, 0, 0);
            }

            // player requests sit above the news: answer them this week or they count as a no
            float reqH = S.requests.Count > 0 ? 70 + 190 * S.requests.Count : 0;
            if (reqH > 0)
            {
                var rq = U.Box(c, U.Panel2); rq.rectTransform.Span(0.6f, 1, 1, 1); rq.rectTransform.offsetMin = new Vector2(12, -reqH);
                var rh = U.Label(rq.transform, "PLAYER REQUESTS", 28, U.Accent, TextAnchor.UpperLeft, FontStyle.Bold); rh.rectTransform.Fill(30, 0, 30, 18);
                float y = -64;
                foreach (var q in S.requests.ToList())
                {
                    var qq = q; var qp = League.P(q.player);
                    var t = U.Label(rq.transform, $"{Requests.Text(q)}  <color=#{U.Hex(U.Dim)}>(loyalty {qp.loyalty})</color>", 24, U.Text, TextAnchor.UpperLeft);
                    t.rectTransform.At(0, 1, 30, y, 680, 110, 0, 1);
                    var g = U.Button(rq.transform, "GRANT", () => { Requests.Answer(qq, true); League.Save(); ShowHub(); }, U.Good, 22, U.Bg);
                    ((RectTransform)g.transform).At(0, 1, 30, y - 116, 200, 60, 0, 1);
                    var d = U.Button(rq.transform, "DENY", () => { Requests.Answer(qq, false); League.Save(); ShowHub(); }, U.Btn, 22);
                    ((RectTransform)d.transform).At(0, 1, 245, y - 116, 200, 60, 0, 1);
                    y -= 190;
                }
            }
            if (S.phase != 3) SeasonStrip(card.transform);
            // this season's board and sponsor goals (Objectives), under the requests
            var goals = Objectives.Current.ToList();
            float top = reqH > 0 ? reqH + 12 : 0;
            // scrim offers in a week without a match (Scrims)
            Scrims.Offer();
            var offers = Scrims.Offers;
            if (offers.Count > 0)
            {
                float sh = 62 + 64 * offers.Count;
                var sb = U.Box(c, U.Panel2); sb.rectTransform.Span(0.6f, 1, 1, 1); sb.rectTransform.offsetMin = new Vector2(12, -top - sh); sb.rectTransform.offsetMax = new Vector2(0, -top);
                var st = U.Label(sb.transform, "SCRIM OFFERS  <size=19><color=#" + U.Hex(U.Dim) + ">practice: mastery on the champions you play, a look at their picks</color></size>", 26, U.Accent, TextAnchor.UpperLeft, FontStyle.Bold); st.rectTransform.Fill(28, 0, 28, 14);
                float sy = -56;
                foreach (var o in offers)
                {
                    int oo = o; var ot = League.T(o);
                    var l = U.Label(sb.transform, $"<b>{ot.name}</b>  <color=#{U.Hex(U.Dim)}>{Regions.Code[ot.region]} {Regions.DivName[ot.div]} · rating {League.TeamRating(o):0} (yours {League.TeamRating(S.myTeam):0})</color>", 22, U.Text, TextAnchor.MiddleLeft);
                    l.rectTransform.At(0, 1, 28, sy, 560, 56, 0, 1);
                    var ab = U.Button(sb.transform, "SCRIM", () => { Sfx.Click(); var res = Scrims.Play(oo); League.Save(); ShowHub(); ShowScrim(res); }, U.Good, 22, U.Bg);
                    ((RectTransform)ab.transform).At(1, 1, -24, sy, 160, 54, 1, 1);
                    sy -= 64;
                }
                top += sh + 12;
            }
            if (goals.Count > 0)
            {
                float gh = 62 + 40 * goals.Count;
                var gb = U.Box(c, U.Panel2); gb.rectTransform.Span(0.6f, 1, 1, 1); gb.rectTransform.offsetMin = new Vector2(12, -top - gh); gb.rectTransform.offsetMax = new Vector2(0, -top);
                var gt = U.Label(gb.transform, "GOALS", 26, U.Accent, TextAnchor.UpperLeft, FontStyle.Bold); gt.rectTransform.Fill(28, 0, 28, 14);
                float gy = -54;
                foreach (var g in goals)
                {
                    string st = Objectives.ProgressText(g);
                    Color col = g.done ? U.Good : g.failed ? U.Red : U.Text;
                    var l = U.Label(gb.transform, $"<color=#{U.Hex(U.Dim)}>{(g.board ? "BOARD" : "SPONSOR")}</color>  {g.text}  <color=#{U.Hex(U.Dim)}>+{g.reward} G</color>", 21, col, TextAnchor.MiddleLeft);
                    l.rectTransform.At(0, 1, 28, gy, 560, 38, 0, 1);
                    var pr = U.Label(gb.transform, st, 21, col, TextAnchor.MiddleRight, FontStyle.Bold); pr.rectTransform.At(1, 1, -24, gy, 150, 38, 1, 1);
                    gy -= 40;
                }
                top += gh + 12;
            }
            var news = U.Box(c, U.Panel); news.rectTransform.Span(0.6f, 0, 1, 1); news.rectTransform.offsetMin = new Vector2(12, 0); news.rectTransform.offsetMax = new Vector2(0, -top);
            var nh = U.Label(news.transform, "NEWS", 28, U.Accent, TextAnchor.UpperLeft, FontStyle.Bold); nh.rectTransform.Fill(30, 0, 30, 24);
            var list = U.Scroll(news.transform, out var sr, 6);
            ((RectTransform)sr.transform).Fill(20, 20, 20, 74);
            foreach (var line in S.news.Take(30))
            {
                // "S1 W3  text": the date dim, the story bright
                int cut = line.IndexOf("  ");
                string txt = cut > 0 ? $"<color=#{U.Hex(U.Dim)}><size=19>{line.Substring(0, cut)}</size></color>\n{line.Substring(cut + 2)}" : line;
                var l = U.Label(list, txt, 24, U.Text, TextAnchor.UpperLeft);
                l.gameObject.AddComponent<LayoutElement>().minHeight = 64;   // grows for stories that wrap
            }
        }

        /// <summary>
        /// Home card, bottom: where you stand (place, record, the playoff / relegation / promotion line), your last
        /// results and the next opponents.
        /// </summary>
        void SeasonStrip(Transform card)
        {
            var S = League.S; int me = S.myTeam;
            var st = League.Standings(); int place = st.IndexOf(me) + 1;
            bool d1 = League.MyDiv == 0;
            string line = d1 ? (place <= Playoffs.Qualifiers(S.settings.tourney) ? U.Col("playoff spot", U.Good) : place > st.Count - Regions.Swap ? U.Col("relegation zone", U.Red) : "mid-table")
                             : (place <= Regions.Swap ? U.Col("promotion spot", U.Good) : "chasing promotion");
            var mine = S.fixtures.Where(f => f.a == me || f.b == me).OrderBy(f => f.week).ToList();
            var form = mine.Where(f => f.played).Reverse().Take(5).Reverse()
                .Select(f => ((f.a == me ? f.sa : f.sb) > (f.a == me ? f.sb : f.sa)) ? U.Col("W", U.Good) : U.Col("L", U.Red));
            var next = mine.Where(f => !f.played).Take(3).Select(f => { int o = f.a == me ? f.b : f.a; return $"{(f.stage != "" ? f.stage : "W" + f.week)} {League.T(o).tag}"; });
            var box = U.Box(card, U.Panel2, null, "Season"); box.rectTransform.Span(0, 0, 1, 0); box.rectTransform.offsetMin = new Vector2(30, 182); box.rectTransform.offsetMax = new Vector2(-30, 302);
            var a = U.Label(box.transform, $"<color=#{U.Hex(U.Dim)}><size=18>YOUR SEASON</size></color>\n<b>#{place}</b> in {Regions.Code[League.MyRegion]} {Regions.DivName[League.MyDiv]}  ·  {League.Mine.wins}-{League.Mine.losses}  ·  {line}", 26, U.Text, TextAnchor.MiddleLeft);
            a.rectTransform.Fill(20, 0, 490, 0);
            var b = U.Label(box.transform, $"<color=#{U.Hex(U.Dim)}><size=18>FORM</size></color>\n{(form.Any() ? string.Join(" ", form) : "-")}", 26, U.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            b.rectTransform.At(1, 0.5f, -330, 0, 150, 100, 1, 0.5f);
            var c2 = U.Label(box.transform, $"<color=#{U.Hex(U.Dim)}><size=18>NEXT</size></color>\n{(next.Any() ? string.Join("  ", next) : "-")}", 22, U.Text, TextAnchor.MiddleLeft);
            c2.rectTransform.At(1, 0.5f, -16, 0, 310, 100, 1, 0.5f);
        }

        string Scouting(int team)
        {
            var lines = League.Starters(team).Select((p, k) =>
            {
                var top = p.TopChamps(2).Select(ci => $"{Champions.Get(ci).name} {p.mastery[ci]}");
                return $"<color=#{U.Hex(U.Dim)}>{SlotShort[k],-4}</color>{U.Col(p.Tier, U.TierColor(p.Tier))} <b>{p.name}</b>  <color=#{U.Hex(U.Dim)}>likes {string.Join(", ", top)}</color>";
            });
            return "SCOUTING\n" + string.Join("\n", lines);
        }

        // ---------------------------------------------------------------- ROSTER
        /// <summary>The shotcalling trait in words (1-100, never trained).</summary>
        public static string CallWord(PlayerData p) => p.shotcall >= 80 ? "vocal leader" : p.shotcall >= 55 ? "makes calls" : p.shotcall >= 30 ? "calls now and then" : "quiet";
        public static string CallStr(PlayerData p) => $"Shotcalling {U.Col(p.shotcall.ToString(), p.shotcall >= 70 ? U.Accent : U.Text)} ({CallWord(p)})";

        static string Traits(PlayerData p) =>
            $"{U.Col(p.StyleName, p.style == Playstyle.Aggressive ? U.Red : p.style == Playstyle.Passive ? new Color(0.5f, 0.75f, 1f) : U.Dim)} · {U.Col(p.PrefName, U.Accent)}"
            + (p.lateBloomer ? " · " + U.Col("Late bloomer", U.Good) : "") + " · call " + U.Col(p.shotcall.ToString(), p.shotcall >= 70 ? U.Accent : U.Dim) + "  " + StarStr(League.StarsSeen(p));

        /// <summary>
        /// What training has done for a player: last week's gains (stats that moved, champion mastery) and the last
        /// 8 weeks (points and lane overall). Red when 3 weeks in a row gave nothing, amber when every role stat is at
        /// its ceiling (peaked: only champion practice still helps).
        /// </summary>
        static string GrowthLine(PlayerData p)
        {
            string dim = U.Hex(U.Dim);
            if (p.gainLog == null || p.gainLog.Count == 0) return $"<color=#{dim}>GROWTH  no training week yet</color>";
            var parts = new List<string>();
            // the three biggest changes last week
            var moved = Enumerable.Range(0, PlayerData.StatCount).Where(i => p.gainLast != null && i < p.gainLast.Length && p.gainLast[i] != 0).OrderByDescending(i => Mathf.Abs(p.gainLast[i])).Take(3);
            foreach (int i in moved) parts.Add($"{PlayerData.StatShort[i]} {(p.gainLast[i] > 0 ? "+" : "")}{p.gainLast[i]}");
            if (p.masteryGainLast > 0) parts.Add($"{Champions.Get(p.focusChamp).name} +{p.masteryGainLast}");
            int last = p.gainLog[p.gainLog.Count - 1];
            int total = 0; foreach (var g in p.gainLog) total += g;
            float ovr = p.ovrLog != null && p.ovrLog.Count >= 2 ? p.ovrLog[p.ovrLog.Count - 1] - p.ovrLog[0] : 0f;
            int n = p.gainLog.Count;
            bool stalled = n >= 3 && p.gainLog.Skip(n - 3).All(g => g <= 0) && p.masteryGainLast <= 0;
            string head = Growth.Peaked(p) ? U.Col("PEAKED", U.Accent) : stalled ? U.Col("NOT GROWING", U.Red) : $"<color=#{dim}>GROWTH</color>";
            string lw = parts.Count > 0 ? string.Join(", ", parts) : "nothing";
            return $"{head}  last wk {U.Col(lw, last > 0 || p.masteryGainLast > 0 ? U.Good : U.Dim)}  <color=#{dim}>· {n} wk {(total >= 0 ? "+" : "")}{total} pts · OVR {(ovr >= 0 ? "+" : "")}{ovr:0.0}</color>";
        }

        void RosterTab(RectTransform c)
        {
            var me = League.Mine;
            var head = U.Label(c, "The first five play Top, Jungle, Mid, Bot and Support. Laners use CS / Harass / Roam, junglers Pathing / Smiting / Ganking, supports Warding / Harass / Roam. Training happens every week.", 24, U.Dim, TextAnchor.UpperLeft);
            head.rectTransform.Span(0, 1, 1, 1); head.rectTransform.offsetMin = new Vector2(10, -50); head.rectTransform.offsetMax = new Vector2(-320, 0);
            var acad = U.Button(c, $"ACADEMY  {me.academy.Count}/{Academy.Size}", ShowAcademy, U.Accent, 24, U.Bg);
            ((RectTransform)acad.transform).At(1, 1, 0, 0, 300, 54, 1, 1);
            var list = U.Scroll(c, out var sr, 12);
            ((RectTransform)sr.transform).Fill(0, 0, 0, 60);
            for (int i = 0; i < me.roster.Count; i++)
            {
                int idx = i;
                var p = League.P(me.roster[i]);
                var row = U.Box(list, i < League.TeamSize ? U.Panel2 : U.Panel);
                row.Size(214);
                ProfileTap(row, p);
                var tier = U.Label(row.transform, p.Tier, 64, U.TierColor(p.Tier), TextAnchor.MiddleCenter, FontStyle.Bold);
                tier.rectTransform.At(0, 0.5f, 20, 0, 90, 120, 0, 0.5f);
                var nm = U.Label(row.transform, $"<b>{p.name}</b>  <size=20>{(i < League.TeamSize ? U.Col(League.SlotName(i), p.position == i ? U.Good : U.Red) : U.Col("BENCH", U.Dim))}<color=#{U.Hex(U.Dim)}> · plays {Champions.SlotName[p.position]} · age {p.age} · {p.salary} G/wk · {(p.expiring ? U.Col("CONTRACT UP", U.Red) : U.Col($"{p.contractYears} season{(p.contractYears == 1 ? "" : "s")} left", p.contractYears == 1 ? U.Accent : U.Text))} · loyalty {U.Col(p.loyalty.ToString(), p.loyalty < 25 ? U.Red : p.loyalty >= 60 ? U.Good : U.Text)}</color>{(p.wantsOut ? "  " + U.Col("WANTS OUT", U.Red) : "")}</size>", 38, U.Text, TextAnchor.UpperLeft);
                nm.rectTransform.At(0, 1, 120, -18, 830, 60, 0, 1);
                // not for sale / re-sign
                var blk = U.Button(row.transform, p.blocked ? "NOT FOR SALE" : "FOR SALE", () => { p.blocked = !p.blocked; League.Save(); ShowHub(); }, p.blocked ? U.Accent : U.Btn, 18, p.blocked ? U.Bg : U.Dim);
                ((RectTransform)blk.transform).At(1, 1, -20, -14, 160, 50, 1, 1);
                if (p.expiring && League.S.phase == 3)
                {
                    var rs = U.Button(row.transform, "RE-SIGN", () => OpenReSign(p), U.Good, 22, U.Bg);
                    ((RectTransform)rs.transform).At(1, 0, -20, 14, 160, 56, 1, 0);
                }
                StatBars(row.transform, p, 120, -76, i < League.TeamSize ? i : p.position);
                var champs = U.Label(row.transform, Traits(p) + "     " + string.Join("   ", p.TopChamps(3).Select(ci => $"{Champions.Get(ci).name} {U.Col(p.mastery[ci].ToString(), U.Accent)}"))
                    , 24, U.Text, TextAnchor.UpperLeft);
                var strm = U.Label(row.transform, $"<color=#{U.Hex(U.Dim)}>{p.fans:N0} fans  ·  streams {Streaming.Hours(p)} h a week  ·  {Streaming.Earned(p)} G (half to the org)</color>", 22, U.Text, TextAnchor.UpperLeft);
                strm.rectTransform.At(0, 1, 120, -178, 820, 30, 0, 1);
                champs.rectTransform.At(0, 1, 120, -146, 820, 40, 0, 1);
                U.Fit(champs, 16);   // shrinks instead of wrapping onto the line below

                // training focus: one button that opens the picker (TrainingPicker.cs); nothing to pick once they've stopped growing
                var fl = U.Label(row.transform, "TRAINING", 22, U.Dim, TextAnchor.UpperLeft, FontStyle.Bold);
                fl.rectTransform.At(0, 1, 950, -20, 300, 30, 0, 1);
                bool champFocus = p.focus < 0 || p.focus >= PlayerData.StatCount;
                if (Growth.Grows(p))
                {
                    if (!(champFocus ? Growth.ChampHelps(p, p.focusChamp) : Growth.StatHelps(p, p.focus))) Growth.FixFocus(p);
                    champFocus = p.focus < 0 || p.focus >= PlayerData.StatCount;
                    string fname = champFocus ? $"{Champions.Get(p.focusChamp).name} <size=20>{p.mastery[p.focusChamp]}</size>" : $"{PlayerData.StatName[p.focus]} <size=20>{p.stats[p.focus]}</size>";
                    var fb = U.Button(row.transform, fname + "  <size=20>CHANGE</size>", () => OpenTraining(p), U.Btn, 28);
                    ((RectTransform)fb.transform).At(0, 1, 950, -56, 400, 80, 0, 1);
                    U.Fit(fb.GetComponentInChildren<Text>(), 18);
                }
                else
                {
                    var done = U.Label(row.transform, $"Done growing (stops at {Growth.StopAge(p)})\n<size=19><color=#{U.Hex(U.Dim)}>training no longer adds anything</color></size>", 24, U.Text, TextAnchor.MiddleLeft);
                    done.rectTransform.At(0, 1, 950, -56, 520, 80, 0, 1);
                    champFocus = false;
                }
                var gl = U.Label(row.transform, GrowthLine(p), 19, U.Text, TextAnchor.UpperLeft);
                gl.rectTransform.At(0, 1, 950, -146, 640, 30, 0, 1);
                gl.horizontalOverflow = HorizontalWrapMode.Overflow;

                // order + release
                if (i > 0)
                {
                    var up = U.Button(row.transform, "UP", () => { League.SwapRoster(League.S.myTeam, idx, idx - 1); League.Save(); ShowHub(); }, U.Btn, 26);
                    ((RectTransform)up.transform).At(1, 1, -190, -18, 120, 72, 1, 1);
                }
                if (i < me.roster.Count - 1)
                {
                    var dn = U.Button(row.transform, "DOWN", () => { League.SwapRoster(League.S.myTeam, idx, idx + 1); League.Save(); ShowHub(); }, U.Btn, 26);
                    ((RectTransform)dn.transform).At(1, 0, -190, 18, 120, 72, 1, 0);
                }
                if (me.roster.Count > League.TeamSize)
                {
                    var rel = U.Button(row.transform, "RELEASE", () => ConfirmRelease(p), new Color(0.45f, 0.18f, 0.2f), 22);
                    ((RectTransform)rel.transform).At(1, 0.5f, -20, 0, 160, 48, 1, 0.5f);
                }
            }
        }

        /// <summary>The seven stats a slot uses: its three role stats (brighter), hit, dodge, focus, attitude.</summary>
        void StatBars(Transform parent, PlayerData p, float x, float y, int slot)
        {
            var rs = PlayerData.RoleStats(slot);
            for (int k = 0; k < rs.Length; k++)
            {
                int v = p[rs[k]];
                float cx = x + k * 116 + (k >= 3 ? 14 : 0);
                var l = U.Label(parent, $"<size=17>{PlayerData.StatShort[(int)rs[k]]}</size> <b>{v}</b>", 24, k < 3 ? U.Text : U.Dim, TextAnchor.MiddleLeft);
                l.rectTransform.At(0, 1, cx, y, 112, 34, 0, 1);
                var bar = U.Bar(parent, new Color(0, 0, 0, 0.4f), Color.Lerp(U.Red, U.Good, (v - 30) / 60f), v / 100f, out _);
                bar.rectTransform.At(0, 1, cx, y - 38, 100, 8, 0, 1);
            }
        }

        void ConfirmRelease(PlayerData p)
        {
            Toast("Release " + p.name + "?", $"They leave for free and join the market. Saves {p.salary} G a week.", "RELEASE", () =>
            {
                League.Release(League.S.myTeam, p);
                League.Note($"You release {p.name}.");
                League.Save();
                ShowHub();
            });
        }

        // ---------------------------------------------------------------- STANDINGS
        int standingsRegion = -1, standingsDiv = -1;

        void StandingsTab(RectTransform c)
        {
            var S = League.S;
            if (standingsRegion < 0) standingsRegion = League.MyRegion;
            if (standingsDiv < 0) standingsDiv = League.MyDiv;
            int reg = standingsRegion, div = standingsDiv;
            var tabs = U.Row(c, 10, TextAnchor.MiddleLeft);
            ((RectTransform)tabs.transform).Span(0, 1, 1, 1); ((RectTransform)tabs.transform).offsetMin = new Vector2(0, -70);   // full width: regions, then DIV 1 / DIV 2
            for (int r = 0; r < Regions.Count; r++)
            {
                int rr = r;
                var b = U.Button(tabs.transform, Regions.Code[r] + (r == League.MyRegion ? " *" : ""), () => { standingsRegion = rr; standingsRecords = false; ShowHub(); }, r == reg ? U.Accent : U.Btn, 26, r == reg ? U.Bg : U.Text);
                b.Size(64, 150);
            }
            for (int d = 0; d < 2; d++)
            {
                int dd = d;
                var b = U.Button(tabs.transform, "DIV " + (d + 1) + (d == League.MyDiv && reg == League.MyRegion ? " *" : ""), () => { standingsDiv = dd; standingsRecords = false; ShowHub(); }, d == div && reg < Regions.Count ? U.Accent : U.Btn, 26, d == div && reg < Regions.Count ? U.Bg : U.Text);
                b.Size(64, 130);
            }
            {
                var wb = U.Button(tabs.transform, "WORLD", () => { standingsRegion = Regions.Count; standingsRecords = false; ShowHub(); }, reg == Regions.Count ? U.Good : U.Btn, 26, reg == Regions.Count ? U.Bg : U.Text);
                wb.Size(64, 150);
                // BRACKET: the division's tournament (playoffs / Contenders Cup) instead of the table (UI/Brackets.cs)
                if (reg < Regions.Count)
                {
                    var bb = U.Button(tabs.transform, "BRACKET", () => { standingsBracket = !standingsBracket; standingsRecords = false; ShowHub(); }, standingsBracket ? U.Good : U.Btn, 26, standingsBracket ? U.Bg : U.Text);
                    bb.Size(64, 170);
                }
                // RECORDS: the record book and the Hall of Fame (UI/RecordsScreen.cs)
                var rb = U.Button(tabs.transform, "RECORDS", () => { standingsRecords = !standingsRecords; ShowHub(); }, standingsRecords ? U.Good : U.Btn, 26, standingsRecords ? U.Bg : U.Text);
                rb.Size(64, 170);
            }
            if (standingsRecords) { RecordsView(c); return; }
            if (reg == Regions.Count) { WorldView(c); return; }
            if (standingsBracket) { RegionBracket(c, reg, div); return; }
            var table = U.Box(c, U.Panel); table.rectTransform.Span(0, 0, 0.55f, 1); table.rectTransform.offsetMax = new Vector2(-12, -82);
            var col = U.Column(table.transform, 4);
            ((RectTransform)col.transform).Fill(24, 24, 24, 24);
            var hdr = U.Label(col.transform, "#   TEAM                               W - L     GAMES", 26, U.Dim, TextAnchor.MiddleLeft, FontStyle.Bold); hdr.Size(50);
            int rank = 1;
            var table1 = League.Standings(reg, div);
            foreach (var t in table1)
            {
                var team = League.T(t);
                var row = U.Box(col.transform, t == S.myTeam ? new Color(team.r, team.g, team.b, 0.18f) : new Color(1, 1, 1, rank % 2 == 0 ? 0.03f : 0), U.Square);
                row.Size(76);
                var dot = U.Box(row.transform, team.Color, U.Circle); dot.rectTransform.At(0, 0.5f, 60, 0, 22, 22, 0, 0.5f);
                // Division 1: playoff places gold, relegation places red; Division 2: promotion places green
                var rankCol = div == 0 ? (rank <= Playoffs.Qualifiers(S.settings.tourney) ? U.Accent : rank > table1.Count - Regions.Swap ? U.Red : U.Dim) : (rank <= Regions.Swap ? U.Good : U.Dim);
                var l1 = U.Label(row.transform, rank.ToString(), 32, rankCol, TextAnchor.MiddleLeft, FontStyle.Bold); l1.rectTransform.Fill(10, 0, 0, 0);
                var l2 = U.Label(row.transform, $"<b>{team.name}</b>" + (team.titles > 0 ? $"  {U.Col(new string('*', team.titles), U.Accent)}" : ""), 32, U.Text, TextAnchor.MiddleLeft); l2.rectTransform.Fill(100, 0, 0, 0);
                var l3 = U.Label(row.transform, $"{team.wins} - {team.losses}", 34, U.Text, TextAnchor.MiddleRight, FontStyle.Bold); l3.rectTransform.Fill(0, 0, 260, 0);
                var l4 = U.Label(row.transform, $"{team.gameWins} - {team.gameLosses}", 28, U.Dim, TextAnchor.MiddleRight); l4.rectTransform.Fill(0, 0, 40, 0);
                rank++;
            }
            string footText = div == 0 ? Playoffs.Describe(S.settings.tourney) + $" Bottom {Regions.Swap} are relegated to Division 2."
                                         : $"Division 2: no playoffs. The top {Regions.Swap} are promoted to Division 1 for next season.";
            var foot = U.Label(col.transform, footText, 22, U.Dim, TextAnchor.MiddleLeft); foot.Size(50);

            var right = U.Box(c, U.Panel); right.rectTransform.Span(0.55f, 0, 1, 1); right.rectTransform.offsetMin = new Vector2(12, 0); right.rectTransform.offsetMax = new Vector2(0, -82);
            // SCHEDULE / SEASON LEADERS / ROSTERS switch
            string[] views = { "SCHEDULE", "LEADERS", "ROSTERS" };
            int view = standingsRosters ? 2 : standingsLeaders ? 1 : 0;
            for (int i = 0; i < 3; i++)
            {
                int vi = i; bool on = view == i;
                var vb = U.Button(right.transform, views[i], () => { standingsLeaders = vi == 1; standingsRosters = vi == 2; ShowHub(); }, on ? U.Accent : U.Btn, 24, on ? U.Bg : U.Text);
                ((RectTransform)vb.transform).At(0, 1, 20 + i * 210, -16, 200, 56, 0, 1);
            }
            if (standingsRosters) { DivisionRosters(right.transform, reg, div); return; }
            if (standingsLeaders) { SeasonLeaders(right.transform, reg, div); return; }
            var list = U.Scroll(right.transform, out var sr, 4);
            ((RectTransform)sr.transform).Fill(20, 20, 20, 80);
            foreach (var f in S.fixtures.Where(x => x.region == reg && x.div == div).OrderBy(x => x.week))
            {
                bool mine = f.a == S.myTeam || f.b == S.myTeam;
                string a = League.T(f.a).tag, b = League.T(f.b).tag;
                string res = f.played ? $"{f.sa} - {f.sb}" : "vs";
                string wk = f.stage != "" ? f.stage : "Week " + f.week;
                int va = Media.Vote(f);
                string fans = $"   <size=20><color=#{U.Hex(U.Dim)}>fans {va}-{100 - va}</color></size>" + (Media.Upset(f) ? "  " + U.Col("<size=20>UPSET</size>", U.Red) : "");
                var l = U.Label(list, $"<color=#{U.Hex(U.Dim)}>{wk}</color>   " + (mine ? $"<b>{a}  {res}  {b}</b>" : $"{a}  {res}  {b}") + fans, 28, mine ? U.Accent : U.Text, TextAnchor.MiddleLeft);
                l.Size(46);
            }
        }

        static bool standingsLeaders;   // Standings right panel: false = schedule, true = season leaders

        /// <summary>
        /// The region's season leaders, updated as games are recorded (`League.RecordGame`): most kills, most assists,
        /// most solo kills and the best average game score (1-10, needs half the games of the busiest player).
        /// </summary>
        void SeasonLeaders(Transform parent, int reg, int div)
        {
            var S = League.S;
            var pool = S.players.Where(p => !p.retired && p.teamIdx >= 0 && League.T(p.teamIdx).region == reg && League.T(p.teamIdx).div == div && p.sGames > 0).ToList();
            if (pool.Count == 0)
            {
                string why = reg != League.MyRegion || div != League.MyDiv
                    ? "Games outside your own league are decided by team strength, so player stats are only kept in your region and division."
                    : "No games played yet this season. The leaders fill in as each week's games are played.";
                var empty = U.Label(parent, why, 26, U.Dim, TextAnchor.UpperLeft);
                empty.rectTransform.Fill(30, 0, 30, 100);
                return;
            }
            int maxGames = pool.Max(p => p.sGames);
            int minGames = Mathf.Max(1, Mathf.CeilToInt(maxGames * 0.5f));
            int week = S.fixtures.Where(x => x.played && x.region == reg && x.div == div && x.stage == "").Select(x => x.week).DefaultIfEmpty(0).Max();
            var info = U.Label(parent, $"After week {week}  ·  {pool.Count} players", 20, U.Dim, TextAnchor.UpperRight);
            info.rectTransform.Fill(0, 0, 24, 30);

            var boards = new (string title, System.Func<PlayerData, float> val, System.Func<PlayerData, string> txt, System.Func<PlayerData, string> sub, bool minG)[]
            {
                ("MOST KILLS", p => p.sKills, p => p.sKills.ToString(), p => $"{(float)p.sKills / p.sGames:0.0} a game", false),
                ("MOST ASSISTS", p => p.sAssists, p => p.sAssists.ToString(), p => $"{(float)p.sAssists / p.sGames:0.0} a game", false),
                ("MOST SOLO KILLS", p => p.sSolo, p => p.sSolo.ToString(), p => $"{p.sKills} kills in all", false),
                ("BEST GAME SCORE", p => p.SeasonAvgScore, p => $"{p.SeasonAvgScore:0.00}", p => $"{p.sGames} games · {p.sMvps} MVP", true),
            };
            const float gap = 14;
            var area = U.Rect(parent, "Boards"); area.Fill(20, 20, 20, 90);
            for (int b = 0; b < boards.Length; b++)
            {
                var bd = boards[b];
                var box = U.Box(area, U.Panel2);
                var rt = box.rectTransform;
                int cx = b % 2, cy = b / 2;
                rt.anchorMin = new Vector2(cx * 0.5f, cy == 0 ? 0.5f : 0f);
                rt.anchorMax = new Vector2(cx * 0.5f + 0.5f, cy == 0 ? 1f : 0.5f);
                rt.offsetMin = new Vector2(cx == 0 ? 0 : gap / 2, cy == 0 ? gap / 2 : 0);
                rt.offsetMax = new Vector2(cx == 0 ? -gap / 2 : 0, cy == 0 ? 0 : -gap / 2);
                var bt = box.transform;
                var title = U.Label(bt, bd.title + (bd.minG ? $"  <size=16><color=#{U.Hex(U.Dim)}>min {minGames} games</color></size>" : ""), 22, U.Accent, TextAnchor.UpperLeft, FontStyle.Bold);
                title.rectTransform.Fill(18, 0, 12, 12);
                var rowsArea = U.Rect(bt, "Rows"); rowsArea.Fill(10, 8, 10, 46);
                var top5 = pool.Where(p => !bd.minG || p.sGames >= minGames).OrderByDescending(bd.val).ThenBy(p => p.sGames).Take(5).ToList();
                for (int i = 0; i < top5.Count; i++)
                {
                    var p = top5[i];
                    bool mine = p.teamIdx == S.myTeam;
                    var team = League.T(p.teamIdx);
                    var row = U.Box(rowsArea, mine ? new Color(team.r, team.g, team.b, 0.2f) : new Color(1, 1, 1, i % 2 == 0 ? 0.03f : 0f), U.Square);
                    // five rows share the space under the title, whatever the screen height
                    row.rectTransform.anchorMin = new Vector2(0, 1f - (i + 1) / 5f); row.rectTransform.anchorMax = new Vector2(1, 1f - i / 5f);
                    row.rectTransform.offsetMin = new Vector2(0, 2); row.rectTransform.offsetMax = new Vector2(0, -2);
                    var r = row.transform;
                    var rk = U.Label(r, (i + 1).ToString(), 26, i == 0 ? U.Accent : U.Dim, TextAnchor.MiddleLeft, FontStyle.Bold); rk.rectTransform.Fill(10, 0, 0, 0);
                    var dot = U.Box(r, team.Color, U.Circle); dot.rectTransform.At(0, 0.5f, 40, 0, 14, 14, 0, 0.5f);
                    var nm = U.Label(r, $"<b>{p.name}</b>\n<size=17><color=#{U.Hex(U.Dim)}>{team.tag} · {SlotShort[p.position]}</color></size>", 22, mine ? U.Accent : U.Text, TextAnchor.MiddleLeft);
                    nm.rectTransform.Fill(62, 0, 120, 0);
                    var v = U.Label(r, $"<b>{bd.txt(p)}</b>\n<size=16><color=#{U.Hex(U.Dim)}>{bd.sub(p)}</color></size>", 26, U.Text, TextAnchor.MiddleRight);
                    v.rectTransform.Fill(0, 0, 10, 0);
                }
            }
        }

        // ---------------------------------------------------------------- CHAMPIONS
        static bool showItems, showPatch, champByTier;

        /// <summary>CHAMPIONS / ITEMS / PATCH NOTES switch at the top right of the Champions tab.</summary>
        void ChampItemSwitch(RectTransform c)
        {
            bool champs = !showItems && !showPatch;
            var a = U.Button(c, "CHAMPIONS", () => { showItems = false; showPatch = false; ShowHub(); }, champs ? U.Accent : U.Btn, 24, champs ? U.Bg : U.Text);
            ((RectTransform)a.transform).At(1, 1, -404, 0, 196, 66, 1, 1);
            var b = U.Button(c, "ITEMS", () => { showItems = true; showPatch = false; ShowHub(); }, showItems ? U.Accent : U.Btn, 24, showItems ? U.Bg : U.Text);
            ((RectTransform)b.transform).At(1, 1, -204, 0, 156, 66, 1, 1);
            var d = U.Button(c, "PATCH NOTES", () => { showPatch = true; showItems = false; ShowHub(); }, showPatch ? U.Accent : U.Btn, 24, showPatch ? U.Bg : U.Text);
            ((RectTransform)d.transform).At(1, 1, -4, 0, 196, 66, 1, 1);
            var lab = U.Button(c, "1V1 LAB", () => { Sfx.Click(); ShowLab(); }, U.Btn, 24);
            ((RectTransform)lab.transform).At(1, 1, -604, 0, 186, 66, 1, 1);
        }

        /// <summary>
        /// Every patch this career, newest first: each champion it touched with BUFF / NERF and the exact numbers that
        /// changed (Patches: base stats, an ability's damage, cooldown or crowd control).
        /// </summary>
        void PatchNotesView(RectTransform c)
        {
            ChampItemSwitch(c);
            var log = League.S.patchLog ?? new List<PatchChange>();
            var head = U.Label(c, log.Count == 0 ? "No patch yet: the first one lands mid-season." : $"{U.Col(League.S.patchNotes, U.Accent)}", 24, U.Dim, TextAnchor.UpperLeft);
            head.rectTransform.Span(0, 1, 1, 1); head.rectTransform.offsetMin = new Vector2(10, -96); head.rectTransform.offsetMax = new Vector2(-810, 0);
            var list = U.Scroll(c, out var sr, 8);
            ((RectTransform)sr.transform).Fill(0, 0, 0, 106);
            foreach (var patch in log.GroupBy(x => (x.season, x.patch)).OrderByDescending(g => g.Key.season * 100 + g.Key.patch))
            {
                int nb = patch.Select(x => x.champ).Distinct().Count();
                var ph = U.Label(list, $"PATCH {patch.Key.season}.{patch.Key.patch}  <size=20><color=#{U.Hex(U.Dim)}>{nb} champions</color></size>", 30, U.Accent, TextAnchor.LowerLeft, FontStyle.Bold);
                ph.Size(54);
                foreach (var byChamp in patch.GroupBy(x => x.champ))
                {
                    var ch = Champions.All.Find(x => x.id == byChamp.Key);
                    if (ch == null) continue;
                    var lines = byChamp.ToList();
                    bool buff = lines.Sum(x => x.buff ? 1 : -1) >= 0;
                    float h = 64 + 30 * (lines.Count - 1);
                    var row = U.Box(list, U.Panel2);
                    row.Size(h);
                    var por = U.Portrait(row.transform, ch, 50, false); por.rectTransform.At(0, 1, 14, -7, 50, 50, 0, 1);
                    var nm = U.Label(row.transform, ch.name, 28, U.Text, TextAnchor.UpperLeft, FontStyle.Bold); nm.rectTransform.At(0, 1, 78, -6, 260, 40, 0, 1);
                    var rl = U.Label(row.transform, Champions.RoleName(ch.role), 18, Champions.RoleColor[(int)ch.role], TextAnchor.UpperLeft); rl.rectTransform.At(0, 1, 80, -40, 200, 24, 0, 1);
                    var chip = U.Box(row.transform, buff ? new Color(0.25f, 0.6f, 0.35f) : new Color(0.65f, 0.25f, 0.28f), U.Chamfer, "Chip"); chip.rectTransform.At(0, 1, 300, -14, 110, 36, 0, 1);
                    var ct = U.Label(chip.transform, buff ? "BUFF" : "NERF", 22, U.Text, TextAnchor.MiddleCenter, FontStyle.Bold); ct.rectTransform.Fill();
                    for (int i = 0; i < lines.Count; i++)
                    {
                        var x = lines[i];
                        var l = U.Label(row.transform, $"{(x.buff ? U.Col("▲", U.Good) : U.Col("▼", U.Red))}  {x.text}", 24, U.Text, TextAnchor.UpperLeft);
                        l.rectTransform.At(0, 1, 440, -16 - 30 * i, 1100, 30, 0, 1);
                        l.horizontalOverflow = HorizontalWrapMode.Overflow;
                    }
                }
            }
        }

        /// <summary>
        /// Every build path: each green, the blues it becomes, the purples each blue becomes - with price, stats and
        /// which kinds of champion usually buy it.
        /// </summary>
        void ItemsTab(RectTransform c)
        {
            ChampItemSwitch(c);
            var head = U.Label(c, $"Gold is spent at your own fountain. Three slots each: a {U.Col("green", Items.TierColor[0])} part becomes a {U.Col("blue", Items.TierColor[1])} becomes a {U.Col("purple", Items.TierColor[2])} finished item. Players buy for their champion and the enemy team (smarter players read it better).", 24, U.Dim, TextAnchor.UpperLeft);
            head.rectTransform.Span(0, 1, 1, 1); head.rectTransform.offsetMin = new Vector2(10, -96); head.rectTransform.offsetMax = new Vector2(-810, 0);
            var list = U.Scroll(c, out var sr, 8);
            ((RectTransform)sr.transform).Fill(0, 0, 0, 104);
            // who buys what: a purple in a build's top five against an average enemy team
            var even = new Items.EnemyRead { physical = 0.5f, tanks = 1, crits = 1, sustain = 1, divers = 1 };
            var buyers = new Dictionary<ItemDef, List<string>>();
            foreach (Items.Build b in System.Enum.GetValues(typeof(Items.Build)))
                foreach (var it in Items.Purples().OrderByDescending(x => Items.Value(x, b, even)).Take(5))
                {
                    if (!buyers.TryGetValue(it, out var l)) buyers[it] = l = new List<string>();
                    l.Add(b == Items.Build.Lethality ? "physical assassins" : b == Items.Build.Mage ? "mages" : b == Items.Build.Bruiser ? "fighters" : b == Items.Build.Tank ? "tanks" : b == Items.Build.Enchanter ? "enchanters" : "marksmen");
                }
            foreach (var g in Items.All.Where(x => x.tier == ItemTier.Green))
            {
                ItemRow(list, g, 0, null);
                foreach (var bl in Items.UpgradesOf(g))
                {
                    ItemRow(list, bl, 1, null);
                    foreach (var p in Items.UpgradesOf(bl)) ItemRow(list, p, 2, buyers.TryGetValue(p, out var who) ? who : null);
                }
            }
        }

        void ItemRow(Transform list, ItemDef it, int depth, List<string> who)
        {
            var row = U.Box(list, depth == 0 ? U.Panel : new Color(1, 1, 1, depth == 1 ? 0.04f : 0.02f));
            row.Size(depth == 2 ? 104 : 92);
            float x = 14 + depth * 70;
            if (depth > 0) { var ln = U.Box(row.transform, Items.TierColor[depth - 1] * new Color(1, 1, 1, 0.5f), U.Square); ln.rectTransform.At(0, 0.5f, x - 40, 0, 26, 4, 0, 0.5f); }
            ItemArt.Tile(row.transform, it, 76).rectTransform.At(0, 0.5f, x, 0, 76, 76, 0, 0.5f);
            string price = it.From == null ? $"{it.total} G" : $"+{it.cost} G  <color=#{U.Hex(U.Dim)}>({it.total} G in all)</color>";
            var nm = U.Label(row.transform, $"<b>{U.Col(it.name, Items.TierColor[(int)it.tier])}</b>   <size=22>{price}</size>", 30, U.Text, TextAnchor.UpperLeft);
            nm.rectTransform.At(0, 1, x + 92, -8, 1100, 40, 0, 1);
            string sub = Items.StatLine(it) + (who != null ? $"   <color=#{U.Hex(U.Dim)}>· bought by {string.Join(", ", who)}</color>" : "");
            var st = U.Label(row.transform, sub, 22, U.Text, TextAnchor.UpperLeft);
            st.rectTransform.At(0, 1, x + 92, -48, 1500, 50, 0, 1);
        }

        void ChampionsTab(RectTransform c)
        {
            if (showItems) { ItemsTab(c); return; }
            if (showPatch) { PatchNotesView(c); return; }
            ChampItemSwitch(c);
            string notes = string.IsNullOrEmpty(League.S.patchNotes) ? "No patch yet: the first one lands mid-season." : League.S.patchNotes;
            int research = ChampTiers.ResearchLevel;
            var head = U.Label(c, $"Tiers as your staff reads them: Research {U.Col(research.ToString(), U.Accent)} - {U.Col(ChampTiers.ReadWord(research), research >= 72 ? U.Good : research >= 50 ? U.Accent : U.Red)} (from win rates, stats and the patch).\n{U.Col(notes, U.Accent)}", 24, U.Dim, TextAnchor.UpperLeft);
            head.rectTransform.Span(0, 1, 1, 1); head.rectTransform.offsetMin = new Vector2(10, -96); head.rectTransform.offsetMax = new Vector2(-810, 0);
            // role filter (ALL + the six roles)
            string[] roleTabs = { "ALL", "TANK", "FIGHTER", "ASSASSIN", "MARKSMAN", "MAGE", "SUPPORT" };
            for (int i = 0; i < roleTabs.Length; i++)
            {
                int r = i - 1;
                bool on = champRole == r;
                Color rc = r < 0 ? U.Accent : Champions.RoleColor[r];
                var chip = U.Button(c, roleTabs[i], () => { champRole = r; ShowHub(); }, on ? rc : U.Btn, 22, on ? U.Bg : U.Text);
                ((RectTransform)chip.transform).At(0, 1, 10 + i * 178, -104, 168, 56, 0, 1);
            }
            var sortB = U.Button(c, champByTier ? "SORT: TIER" : "SORT: ROLE", () => { champByTier = !champByTier; ShowHub(); }, champByTier ? U.Accent : U.Btn, 22, champByTier ? U.Bg : U.Text);
            ((RectTransform)sortB.transform).At(1, 1, -10, -104, 220, 56, 1, 1);
            var tip = U.Label(c, "Tap a champion for its full card.", 22, U.Dim, TextAnchor.MiddleRight);
            tip.rectTransform.At(1, 1, -240, -104, 400, 56, 1, 1);
            var list = U.Scroll(c, out var sr, 10);
            ((RectTransform)sr.transform).Fill(0, 0, 0, 172);
            var mine = League.Starters(League.S.myTeam);
            string dim = U.Hex(U.Dim);
            var shown = Champions.All.Where(x => champRole < 0 || (int)x.role == champRole);
            shown = champByTier ? shown.OrderBy(x => ChampTiers.Seen(x.index)).ThenBy(x => x.role).ThenBy(x => x.name) : shown.OrderBy(x => x.role).ThenBy(x => x.name);
            foreach (var ch in shown)
            {
                var cc = ch;
                var m = League.S.meta[ch.index];
                var row = U.Box(list, U.Panel);
                row.Size(206);
                row.raycastTarget = true;
                row.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx.Click(); ShowChampInfo(cc, mine); });
                var stripe = U.Box(row.transform, Champions.RoleColor[(int)ch.role], U.Square); stripe.rectTransform.At(0, 0.5f, 0, 0, 6, 206, 0, 0.5f);
                U.Portrait(row.transform, ch, 124).rectTransform.At(0, 0.5f, 20, 0, 124, 124, 0, 0.5f);
                // the tier your staff gives it (ChampTiers: as right as your research)
                string tierName = ChampTiers.Names[ChampTiers.Seen(ch.index)];
                var tb = U.Box(row.transform, new Color(0.05f, 0.06f, 0.09f, 0.95f), U.Chamfer, "Tier"); tb.rectTransform.At(0, 1, 12, -10, 52, 52, 0, 1);
                var tl = U.Label(tb.transform, tierName, 34, U.TierColor(tierName), TextAnchor.MiddleCenter, FontStyle.Bold); tl.rectTransform.Fill();
                string pos = string.Join("/", Enumerable.Range(0, 5).Where(ch.Plays).Select(i => SlotShort[i]));
                var nm = U.Label(row.transform, $"<b>{ch.name}</b>  <size=22>{U.Col(Champions.RoleName(ch.role), Champions.RoleColor[(int)ch.role])}  {U.Col(Champions.CurveName[(int)ch.curve].ToLower(), Champions.CurveColor[(int)ch.curve])}  <color=#{dim}>{(ch.magic ? "magic" : "physical")} · {(ch.Ranged ? "ranged" : "melee")} · {pos}</color></size>", 34, U.Text, TextAnchor.UpperLeft);
                nm.rectTransform.At(0, 1, 160, -12, 640, 48, 0, 1);
                nm.horizontalOverflow = HorizontalWrapMode.Overflow;   // one line; there is room before the ability column
                string wr = m.picks > 0 ? $"{100f * m.wins / m.picks:0}%" : "-";
                string pp = Mathf.Abs(ch.patch - 1f) < 0.005f ? "" : "   Patch " + U.Col($"{(ch.patch > 1 ? "+" : "")}{(ch.patch - 1f) * 100:0}%", ch.patch > 1 ? U.Good : U.Red);
                string isNew = ch.index >= Champions.BaseCount ? "  " + U.Col("NEW", U.Accent) : "";
                var st = U.Label(row.transform, $"Win {wr}   Picks {m.picks}   Bans {m.bans}   {Items.ShortClass(Items.ClassOf(ch))}{pp}{isNew}", 23, U.Dim, TextAnchor.UpperLeft);
                st.rectTransform.At(0, 1, 160, -60, 640, 34, 0, 1);
                var stats = U.Label(row.transform, $"HP <b>{ch.hp:0}</b>   ATK <b>{ch.ad:0}</b>   ARM <b>{ch.armor:0}</b>   AS <b>{ch.atkSpeed:0.00}</b>   RNG <b>{ch.range:0.0}</b>   MS <b>{ch.move:0.00}</b>", 23, U.Text, TextAnchor.UpperLeft);
                stats.rectTransform.At(0, 1, 160, -96, 640, 34, 0, 1);
                var bl = U.Label(row.transform, $"<i>{ch.blurb}</i>", 22, U.Dim, TextAnchor.UpperLeft);
                bl.rectTransform.At(0, 1, 160, -134, 620, 60, 0, 1);
                var abs = new[] { ch.skill, ch.skill2, ch.ult };
                for (int i = 0; i < 3; i++)
                {
                    var ab = abs[i]; bool ult = i == 2;
                    float y = -10 - i * 64;
                    AbilityArt.Tile(row.transform, ab, 56, ult).rectTransform.At(0, 1, 820, y, 56, 56, 0, 1);
                    var al = U.Label(row.transform, $"<b>{(ult ? U.Col(ab.name, U.Accent) : ab.name)}</b>  <size=19><color=#{dim}>{AbKey[i]} · {KindName(ab)} · {ab.cd:0}s</color></size>\n<size=20><color=#{dim}>{ab.desc}</color></size>", 23, U.Text, TextAnchor.UpperLeft);
                    al.rectTransform.At(0, 1, 888, y + 2, 720, 64, 0, 1);
                    al.lineSpacing = 0.9f;
                }
            }
        }

        static int champRole = -1;     // Champions tab role filter (-1 = all)

        // ---------------------------------------------------------------- SETTINGS
        void SettingsTab(RectTransform c)
        {
            var col = U.Column(c, 18);
            ((RectTransform)col.transform).Span(0, 1, 0.6f, 1); ((RectTransform)col.transform).offsetMin = new Vector2(10, -600);
            Volume(col.transform, "SOUND EFFECTS", Sfx.SfxVol, v => Sfx.SetVolumes(v, Sfx.MusicVol));
            Volume(col.transform, "MUSIC", Sfx.MusicVol, v => Sfx.SetVolumes(Sfx.SfxVol, v));
            {
                var row = U.Row(col.transform, 14);
                row.Size(90);
                var l = U.Label(row.transform, "ABILITY NAMES", 30, U.Text, TextAnchor.MiddleLeft, FontStyle.Bold); l.Size(90, 330);
                string[] opts = { "OFF", "ULTIMATES", "ALL" };
                for (int i = 0; i < 3; i++)
                {
                    int v = i; bool on = MatchView.AbilityNames == i;
                    var b = U.Button(row.transform, opts[i], () => { MatchView.AbilityNames = v; ShowHub(); }, on ? U.Accent : U.Btn, 28, on ? U.Bg : U.Text);
                    b.Size(90, i == 1 ? 230 : 150);
                }
            }
            var save = U.Button(col.transform, "SAVE NOW", () => { League.Save(); Toast("Saved", "Your career is saved on this device."); }, U.Btn, 32);
            save.Size(100);
            var menu = U.Button(col.transform, "TITLE SCREEN", () => { League.Save(); ShowTitle(); }, U.Btn, 32);
            menu.Size(100);
            var del = U.Button(col.transform, "DELETE CAREER", () => Toast("Delete this career?", "This cannot be undone.", "DELETE", () => { League.DeleteSave(); ShowTitle(); }), new Color(0.45f, 0.18f, 0.2f), 32);
            del.Size(100);
            var quit = U.Button(col.transform, "SAVE AND QUIT", () => QuitGame(true), U.Btn, 32);
            quit.Size(100);
        }

        /// <summary>Close the app (Settings saves first; the title screen does not, so a deleted career stays deleted). In the editor it stops Play mode.</summary>
        void QuitGame(bool save)
        {
            if (save && League.S != null) League.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Volume(Transform parent, string name, float cur, System.Action<float> set)
        {
            var row = U.Row(parent, 14);
            row.Size(90);
            var l = U.Label(row.transform, name, 30, U.Text, TextAnchor.MiddleLeft, FontStyle.Bold); l.Size(90, 330);
            float[] levels = { 0f, 0.3f, 0.6f, 1f };
            string[] names = { "OFF", "LOW", "MED", "HIGH" };
            for (int i = 0; i < 4; i++)
            {
                float v = levels[i];
                int near = 0; for (int k = 1; k < 4; k++) if (Mathf.Abs(cur - levels[k]) < Mathf.Abs(cur - levels[near])) near = k;
                bool on = i == near;   // only the nearest level lights up (0.45 used to light LOW and MED)
                var b = U.Button(row.transform, names[i], () => { set(v); ShowHub(); }, on ? U.Accent : U.Btn, 28, on ? U.Bg : U.Text);
                b.Size(90, 150);
            }
        }
    }
}
