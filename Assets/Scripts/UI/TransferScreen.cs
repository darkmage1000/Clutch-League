using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ClutchLeague
{
    /// <summary>
    /// TRANSFERS tab: the board of free agents (rookies to veterans) and, during the transfer window, every player
    /// on other teams. Filters by region / role / age and sorting. TALK opens a negotiation: with a player directly
    /// (free agent), or with their club first (fee, optional swap) and then the player. Levels and stars shown for
    /// other teams' players are your coaches' estimates (Research).
    /// </summary>
    public partial class Game
    {
        int boardMode, boardRegion = -2, boardRole = -1, boardAge, boardSort;

        static string StarStr(int n) => U.Col(new string('★', n), U.Accent) + U.Col(new string('★', 5 - n), new Color(0.3f, 0.32f, 0.4f));

        void TransfersTab(RectTransform c)
        {
            var S = League.S; var me = League.Mine;
            bool window = S.phase == 3;
            if (boardRegion == -2) boardRegion = me.region;
            string head = window ? $"TRANSFER WINDOW · week {S.windowWeek} of {Transfers.WindowWeeks}" : "Season in progress: free agents only (club transfers reopen in the off-season)";
            var h = U.Label(c, $"<b>{head}</b>   <color=#{U.Hex(U.Dim)}>Roster {me.roster.Count}/{League.RosterMax} · Gold</color> {U.Col(me.gold.ToString(), U.Accent)}", 26, U.Text, TextAnchor.UpperLeft);
            h.rectTransform.Span(0, 1, 1, 1); h.rectTransform.offsetMin = new Vector2(6, -40);

            float y = -48;
            Chip(c, ref y, "BOARD", new[] { "FREE AGENTS", window ? "OTHER TEAMS" : "OTHER TEAMS (closed)" }, boardMode, v => { if (v == 0 || window) boardMode = v; }, 250);
            Chip(c, ref y, "REGION", new[] { "ALL" }.Concat(Regions.Code).ToArray(), boardRegion + 1, v => boardRegion = v - 1, 108);
            Chip(c, ref y, "ROLE", new[] { "ANY", "TOP", "JG", "MID", "BOT", "SUP" }, boardRole + 1, v => boardRole = v - 1, 108);
            Chip(c, ref y, "AGE", new[] { "ALL", "16-19", "20-24", "25-29", "30+" }, boardAge, v => boardAge = v, 108);
            Chip(c, ref y, "SORT", new[] { "LEVEL", "STARS", "YOUNGEST", "CHEAPEST" }, boardSort, v => boardSort = v, 150);

            IEnumerable<PlayerData> pool = boardMode == 0
                ? S.players.Where(p => p.teamIdx < 0 && !p.retired)
                : S.players.Where(p => p.teamIdx >= 0 && p.teamIdx != S.myTeam && !p.retired);
            if (boardRegion >= 0) pool = pool.Where(p => (p.teamIdx >= 0 ? League.T(p.teamIdx).region : p.region) == boardRegion);
            if (boardRole >= 0) pool = pool.Where(p => p.position == boardRole);
            if (boardAge > 0) pool = pool.Where(p => boardAge == 1 ? p.age <= 19 : boardAge == 2 ? p.age >= 20 && p.age <= 24 : boardAge == 3 ? p.age >= 25 && p.age <= 29 : p.age >= 30);
            int t = S.myTeam;
            System.Func<PlayerData, int> price = p => p.teamIdx >= 0 ? Transfers.MinFee(p) : Transfers.Ask(p, t);
            pool = boardSort == 1 ? pool.OrderByDescending(League.StarsSeen).ThenByDescending(League.OverallSeen)
                 : boardSort == 2 ? pool.OrderBy(p => p.age).ThenByDescending(League.OverallSeen)
                 : boardSort == 3 ? pool.OrderBy(price)
                 : pool.OrderByDescending(League.OverallSeen);
            var shown = pool.ToList();
            var list = U.Scroll(c, out var sr, 8);
            ((RectTransform)sr.transform).Fill(0, 0, 0, -y + 6);
            var count = U.Label(list, $"<color=#{U.Hex(U.Dim)}>{shown.Count} players{(shown.Count > 60 ? " - showing the first 60, narrow the filters for more" : "")}</color>", 22, U.Dim, TextAnchor.MiddleLeft);
            count.Size(34);
            foreach (var p in shown.Take(60)) BoardRow(list, p);
        }

        void Chip(RectTransform parent, ref float y, string label, string[] opts, int cur, System.Action<int> set, float w)
        {
            var l = U.Label(parent, label, 20, U.Dim, TextAnchor.MiddleLeft, FontStyle.Bold);
            l.rectTransform.At(0, 1, 6, y - 26, 110, 52, 0, 0.5f);
            for (int i = 0; i < opts.Length; i++)
            {
                int ii = i; bool on = i == cur;
                var b = U.Button(parent, opts[i], () => { set(ii); ShowHub(); }, on ? U.Accent : U.Btn, 18, on ? U.Bg : U.Text);
                ((RectTransform)b.transform).At(0, 1, 120 + i * (w + 8), y - 4, w, 46, 0, 1);
            }
            y -= 54;
        }

        void BoardRow(Transform list, PlayerData p)
        {
            var pp = p; int t = League.S.myTeam;
            var row = U.Box(list, U.Panel); row.Size(104);
            ProfileTap(row, p);
            int ovr = League.OverallSeen(p); string tier = PlayerData.TierOf(ovr);
            var tl = U.Label(row.transform, tier, 48, U.TierColor(tier), TextAnchor.MiddleCenter, FontStyle.Bold); tl.rectTransform.At(0, 0.5f, 10, 0, 70, 90, 0, 0.5f);
            string dim = U.Hex(U.Dim);
            string where = p.teamIdx >= 0 ? $"{League.T(p.teamIdx).tag} {(Transfers.IsStarter(p) ? "starter" : "bench")}" : "free agent";
            if (p.teamIdx < 0 && p.newSeason == League.S.season) where += "</color>  " + U.Col("NEW", U.Good) + $"<color=#{dim}>";
            var nm = U.Label(row.transform, $"<b>{p.name}</b>  <size=22><color=#{dim}>{Champions.SlotName[p.position]} · {Regions.Code[p.teamIdx >= 0 ? League.T(p.teamIdx).region : p.region]} · age {p.age} · {where}</color></size>", 30, U.Text, TextAnchor.UpperLeft);
            nm.rectTransform.Fill(90, 0, 420, 10);
            string traits = $"{p.StyleName} · {p.PrefName} · call {p.shotcall}" + (p.lateBloomer && League.Research(t) > 0.5f ? " · Late bloomer" : "");
            var info = U.Label(row.transform, $"<color=#{dim}>level ~</color>{ovr}   {StarStr(League.StarsSeen(p))}   <color=#{dim}>{traits}</color>", 23, U.Text, TextAnchor.UpperLeft);
            info.rectTransform.Fill(90, 0, 420, 54);
            string deal = p.teamIdx >= 0 ? $"fee from ~{Transfers.MinFee(p)} G" : $"asks ~{Transfers.Ask(p, t)} G/wk" + (p.wantsStarter ? " · wants to start" : "");
            if (p.walkedFrom == t) deal = U.Col("won't talk to you", U.Red);
            var dl = U.Label(row.transform, deal, 22, U.Text, TextAnchor.MiddleRight); dl.rectTransform.Fill(0, 0, 400, 0);
            var cmp = U.Button(row.transform, "COMPARE", () => OpenCompare(pp), U.Btn, 22);
            ((RectTransform)cmp.transform).At(1, 0.5f, -214, 0, 170, 76, 1, 0.5f);
            var b = U.Button(row.transform, p.teamIdx >= 0 ? "BUY" : "TALK", () => OpenTalk(pp), U.Accent, 26, U.Bg);
            ((RectTransform)b.transform).At(1, 0.5f, -14, 0, 190, 76, 1, 0.5f);
        }

        // ================================================================ NEGOTIATION
        PlayerData talkP;
        int talkStage, offerFee, offerSalary, swapIdx = -1, agreedFee, offerYears = 2;
        bool offerStarter = true;
        string talkMsg = "";
        System.Random talkRng = new System.Random();

        void OpenTalk(PlayerData p)
        {
            talkP = p; talkMsg = ""; swapIdx = -1; agreedFee = 0;
            talkStage = p.teamIdx >= 0 ? 0 : 1;
            int t = League.S.myTeam;
            offerFee = p.teamIdx >= 0 ? Mathf.RoundToInt(Transfers.MinFee(p) * 0.8f / 10f) * 10 : 0;
            offerStarter = p.wantsStarter;
            offerSalary = Mathf.RoundToInt(Transfers.Ask(p, t) * 0.85f);
            ShowTalk();
        }

        /// <summary>Re-signing your own player whose contract is up (loyalty decides the price and patience).</summary>
        void OpenReSign(PlayerData p)
        {
            talkP = p; talkMsg = ""; swapIdx = -1; agreedFee = 0; talkStage = 2; offerYears = 2;
            offerSalary = Mathf.RoundToInt(Transfers.ExtendAsk(p, League.S.myTeam) * 0.9f);
            ShowTalk();
        }

        void YearsRow(RectTransform right, float y)
        {
            var l = U.Label(right, $"<color=#{U.Hex(U.Dim)}>CONTRACT</color>", 24, U.Text, TextAnchor.MiddleLeft); l.rectTransform.At(0, 1, 0, y, 140, 56, 0, 1);
            for (int yrs = 1; yrs <= 3; yrs++)
            {
                int yy = yrs; bool on = yrs == offerYears;
                var b = U.Button(right, yrs + (yrs == 1 ? " SEASON" : " SEASONS"), () => { offerYears = yy; ShowTalk(); }, on ? U.Accent : U.Btn, 20, on ? U.Bg : U.Text);
                ((RectTransform)b.transform).At(0, 1, 150 + (yrs - 1) * 180, y, 170, 56, 0, 1);
            }
        }

        void ShowTalk()
        {
            U.Clear(popup);
            var p = talkP; int t = League.S.myTeam; var me = League.Mine;
            var dim = U.Box(popup, new Color(0, 0, 0, 0.75f), U.Square, "Dim"); dim.rectTransform.Fill(); dim.raycastTarget = true;
            var box = U.Box(popup, U.Panel2); box.rectTransform.At(0.5f, 0.5f, 0, 0, 1600, 900);
            var bt = box.transform;
            string dh = U.Hex(U.Dim);

            // ---- the player
            int ovr = League.OverallSeen(p);
            var rs = PlayerData.RoleStats(p.position);
            string stats = string.Join("   ", rs.Take(3).Select(st => $"<color=#{dh}>{PlayerData.StatShort[(int)st]}</color> {(p.teamIdx == t ? p[st] : Mathf.RoundToInt(p[st] + (ovr - p.Overall)))}"));
            string champs = string.Join(", ", p.TopChamps(3).Select(ci => $"{Champions.Get(ci).name} {p.mastery[ci]}"));
            var card = U.Label(bt,
                $"<size=46><b>{p.name}</b></size>\n{Champions.SlotName[p.position]} · {Regions.Code[p.teamIdx >= 0 ? League.T(p.teamIdx).region : p.region]} · age {p.age}\n" +
                $"Level ~{ovr} ({PlayerData.TierOf(ovr)})   {StarStr(League.StarsSeen(p))}\n{stats}\n<color=#{dh}>{p.StyleName} · {p.PrefName}</color>\n<color=#{dh}>Best:</color> {champs}\n\n" +
                $"<color=#{dh}>Your sweet talker: {me.coach.sweetTalk} · research: {me.coach.research}</color>",
                28, U.Text, TextAnchor.UpperLeft);
            card.rectTransform.Span(0, 0, 0.42f, 1); card.rectTransform.offsetMin = new Vector2(40, 140); card.rectTransform.offsetMax = new Vector2(0, -36);

            var right = U.Rect(bt, "Deal"); right.Span(0.42f, 0, 1, 1); right.offsetMin = new Vector2(20, 140); right.offsetMax = new Vector2(-40, -36);
            bool rosterFull = me.roster.Count >= League.RosterMax && swapIdx < 0;
            if (talkStage == 2)
            {
                int need = Transfers.ExtendAsk(p, t);
                string mood = p.wantsOut ? U.Col("wants to leave", U.Red) : p.loyalty >= 60 ? U.Col("loyal to the club", U.Good) : "open to staying";
                string headTxt = p.expiring
                    ? $"<b>RE-SIGN</b>  <color=#{dh}>patience {new string('●', Mathf.Max(0, p.patience))}</color>" + "\n" + $"Wants <b>{need} G a week</b> to stay · loyalty {p.loyalty} ({mood})" + "\n" + $"<color=#{dh}>If you don't re-sign, they leave as a free agent when the window closes.</color>"
                    : $"<b>EXTEND CONTRACT</b>  <color=#{dh}>patience {new string('●', Mathf.Max(0, p.patience))}</color>" + "\n" + $"Wants <b>{need} G a week</b> to add seasons (now {p.salary} G, {p.contractYears} season{(p.contractYears == 1 ? "" : "s")} left) · loyalty {p.loyalty} ({mood})" + "\n" + $"<color=#{dh}>The new salary starts now; up to {Transfers.MaxContract} seasons in total.</color>";
                var l = U.Label(right, headTxt, 27, U.Text, TextAnchor.UpperLeft);
                l.rectTransform.Fill(0, 0, 0, 0);
                Stepper(right, -170, "SALARY", offerSalary + " G/wk", new[] { -25, -5, 5, 25 }, d => offerSalary = Mathf.Max(5, offerSalary + d));
                YearsRow(right, -270);
                // a re-sign changes the wage from the old salary to the new one
                bool money = Business.Affordable(t, 0, offerSalary, p.salary, out string whyR);
                bool can = p.walkedFrom != t && money;
                if (!money) { var wl = U.Label(right, whyR, 22, U.Red, TextAnchor.UpperLeft); wl.rectTransform.At(0, 1, 0, -436, 760, 70, 0, 1); }
                var go = U.Button(right, can ? "OFFER CONTRACT" : !money ? "CAN'T AFFORD" : "THEY'RE DONE TALKING", () =>
                {
                    var r = Transfers.ReSignOffer(p, t, offerSalary, offerYears, talkRng, out talkMsg);
                    if (r == Reply.Accept)
                    {
                        League.Note(talkMsg); League.Save(); Sfx.Sign(); Sfx.Cheer();
                        U.Clear(popup); ShowHub(); Toast(talkMsg.Contains("extends") ? "EXTENDED" : "RE-SIGNED", talkMsg, "GREAT");
                        return;
                    }
                    ShowTalk();
                }, can ? U.Accent : U.Btn, 30, can ? U.Bg : U.Dim);
                go.interactable = can;
                ((RectTransform)go.transform).At(0, 1, 0, -350, 420, 96, 0, 1);
            }
            else if (talkStage == 0)
            {
                var club = League.T(p.teamIdx);
                string ask = p.feeAsk > 0 ? $"{club.name} want <b>{p.feeAsk} G</b>" : $"{club.name} set a fee (their minimum is hidden until you offer)";
                var l = U.Label(right, $"<b>1. THE CLUB</b>  <color=#{dh}>patience {new string('●', Mathf.Max(0, p.clubPatience))}</color>\n{ask}\n<color=#{dh}>The fee is paid when the player signs.</color>", 27, U.Text, TextAnchor.UpperLeft);
                l.rectTransform.Fill(0, 0, 0, 0);
                Stepper(right, -150, "FEE", offerFee + " G", new[] { -1000, -100, 100, 1000 }, d => offerFee = Mathf.Max(0, offerFee + d));
                var swap = swapIdx >= 0 && swapIdx < me.roster.Count ? League.P(me.roster[swapIdx]) : null;
                string swapTxt = swap == null ? "nobody" : $"{swap.name} ({Champions.SlotName[swap.position]}, worth ~{Mathf.RoundToInt(swap.Value * 0.8f)} to them)";
                var sl = U.Label(right, $"<color=#{dh}>PLUS PLAYER</color>  {swapTxt}", 24, U.Text, TextAnchor.UpperLeft); sl.rectTransform.At(0, 1, 0, -250, 640, 40, 0, 1);
                var cyc = U.Button(right, "CHANGE", () => { swapIdx++; if (swapIdx >= me.roster.Count) swapIdx = -1; ShowTalk(); }, U.Btn, 22);
                ((RectTransform)cyc.transform).At(1, 1, 0, -244, 170, 56, 1, 1);
                // the fee must be payable AND the player's asking wage affordable after it (never into the red)
                bool roomOk = !(me.roster.Count >= League.RosterMax && swap == null);
                bool money = Business.Affordable(t, offerFee, Transfers.Ask(p, t), swap != null ? swap.salary : 0, out string why);
                bool can = roomOk && money;
                if (!can)
                {
                    var wl = U.Label(right, roomOk ? why : "Your roster is full (7). Release someone or add a player to the deal.", 22, U.Red, TextAnchor.UpperLeft);
                    wl.rectTransform.At(0, 1, 0, -436, 760, 70, 0, 1);
                }
                var go = U.Button(right, can ? "OFFER" : !roomOk ? "ROSTER FULL" : "CAN'T AFFORD", () =>
                {
                    var r = Transfers.ClubOffer(p, offerFee, swap, talkRng, out talkMsg);
                    if (r == Reply.Accept) { agreedFee = offerFee; talkStage = 1; offerSalary = Mathf.RoundToInt(Transfers.Ask(p, t) * 0.85f); }
                    if (r == Reply.Raise) Sfx.Ban();
                    ShowTalk();
                }, can ? U.Accent : U.Btn, 30, can ? U.Bg : U.Dim);
                go.interactable = can;
                ((RectTransform)go.transform).At(0, 1, 0, -330, 380, 96, 0, 1);
            }
            else
            {
                int need = Transfers.Need(p, t, offerStarter);
                string wants = p.wantsStarter ? (Transfers.StarterOnly(p) ? "a starting spot (won't sit on the bench)" : "a starting spot (bench costs more)") : "happy to start or sit on the bench";
                string feeLine = agreedFee > 0 || talkP.teamIdx >= 0 ? $"\n<color=#{dh}>Agreed fee with {League.T(p.teamIdx).name}:</color> {agreedFee} G" + (swapIdx >= 0 ? " + a player" : "") : "";
                var l = U.Label(right, $"<b>{(p.teamIdx >= 0 ? "2. " : "")}THE PLAYER</b>  <color=#{dh}>patience {new string('●', Mathf.Max(0, p.patience))}</color>\nWants <b>{need} G a week</b> {(offerStarter ? "as a starter" : "on the bench")} · {wants}{feeLine}", 27, U.Text, TextAnchor.UpperLeft);
                l.rectTransform.Fill(0, 0, 0, 0);
                Stepper(right, -170, "SALARY", offerSalary + " G/wk", new[] { -25, -5, 5, 25 }, d => offerSalary = Mathf.Max(5, offerSalary + d));
                var role = U.Label(right, $"<color=#{dh}>ROLE</color>", 24, U.Text, TextAnchor.MiddleLeft); role.rectTransform.At(0, 1, 0, -270, 120, 56, 0, 1);
                var bs = U.Button(right, "STARTER", () => { offerStarter = true; ShowTalk(); }, offerStarter ? U.Accent : U.Btn, 22, offerStarter ? U.Bg : U.Text);
                ((RectTransform)bs.transform).At(0, 1, 130, -270, 200, 56, 0, 1);
                var bb = U.Button(right, "BENCH", () => { offerStarter = false; ShowTalk(); }, !offerStarter ? U.Accent : U.Btn, 22, !offerStarter ? U.Bg : U.Text);
                ((RectTransform)bb.transform).At(0, 1, 340, -270, 200, 56, 0, 1);
                YearsRow(right, -334);
                var swap = swapIdx >= 0 && swapIdx < me.roster.Count ? League.P(me.roster[swapIdx]) : null;
                bool roomOk = !(me.roster.Count >= League.RosterMax && swap == null);
                bool money = Business.Affordable(t, agreedFee, offerSalary, swap != null ? swap.salary : 0, out string why);
                bool can = roomOk && money && p.walkedFrom != t;
                if (!can)
                {
                    var wl = U.Label(right, !roomOk ? "Your roster is full (7). Release someone first." : !money ? why : $"{p.name} won't talk to you this window.", 22, U.Red, TextAnchor.UpperLeft);
                    wl.rectTransform.At(0, 1, 0, -514, 760, 70, 0, 1);
                }
                var go = U.Button(right, can ? "OFFER CONTRACT" : "CAN'T SIGN NOW", () =>
                {
                    var r = Transfers.PlayerOffer(p, t, offerSalary, offerStarter, talkRng, out talkMsg);
                    if (r == Reply.Accept && !Business.Affordable(t, agreedFee, offerSalary, swap != null ? swap.salary : 0))
                    { talkMsg = "You can't afford this deal any more."; ShowTalk(); return; }
                    if (r == Reply.Accept)
                    {
                        Transfers.Complete(p, t, offerSalary, offerStarter, agreedFee, swap, offerYears);
                        League.Note($"You sign {p.name} for {offerSalary} G a week" + (agreedFee > 0 ? $" ({agreedFee} G fee)." : "."));
                        League.Save(); Sfx.Sign(); Sfx.Cheer();
                        U.Clear(popup); ShowHub();
                        Toast("SIGNED", talkMsg, "GREAT");
                        return;
                    }
                    if (r == Reply.Raise) Sfx.Ban();
                    ShowTalk();
                }, can ? U.Accent : U.Btn, 30, can ? U.Bg : U.Dim);
                go.interactable = can;
                ((RectTransform)go.transform).At(0, 1, 0, -410, 420, 96, 0, 1);
            }
            if (talkMsg != "")
            {
                var m = U.Label(bt, talkMsg, 28, U.Accent, TextAnchor.UpperLeft, FontStyle.Bold);
                m.rectTransform.Span(0.42f, 0, 1, 0); m.rectTransform.offsetMin = new Vector2(20, 130); m.rectTransform.offsetMax = new Vector2(-40, 300);
            }
            var close = U.Button(bt, "WALK AWAY", () => { U.Clear(popup); ShowHub(); }, U.Btn, 28);
            ((RectTransform)close.transform).At(1, 0, -40, 36, 300, 90, 1, 0);
        }

        void Stepper(RectTransform parent, float y, string label, string value, int[] steps, System.Action<int> change)
        {
            var l = U.Label(parent, $"<color=#{U.Hex(U.Dim)}>{label}</color>  <b>{value}</b>", 30, U.Text, TextAnchor.MiddleLeft);
            l.rectTransform.At(0, 1, 0, y, 330, 60, 0, 1);
            for (int i = 0; i < steps.Length; i++)
            {
                int d = steps[i];
                var b = U.Button(parent, (d > 0 ? "+" : "") + d, () => { change(d); ShowTalk(); }, U.Btn, 22);
                ((RectTransform)b.transform).At(0, 1, 340 + i * 124, y, 114, 60, 0, 1);
            }
        }
    }
}
