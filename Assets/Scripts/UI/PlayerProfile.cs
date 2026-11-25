using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ClutchLeague
{
    /// <summary>
    /// Player profile: tap any player on your roster or the transfer board. Their org (or free agent), stars, age,
    /// level, every stat, top three champions with portraits, what they're asking for, then contract, loyalty,
    /// traits, career numbers and the rest of their champion pool. Players outside your org are shown as your
    /// coaches see them (Research): a little off with poor research.
    /// </summary>
    public partial class Game
    {
        void OpenProfile(PlayerData p)
        {
            U.Clear(popup);
            var S = League.S; int t = S.myTeam; bool mine = p.teamIdx == t;
            string dim = U.Hex(U.Dim);
            var veil = U.Box(popup, new Color(0, 0, 0, 0.75f), U.Square, "Dim"); veil.rectTransform.Fill(); veil.raycastTarget = true;
            var box = U.Box(popup, U.Panel2); box.rectTransform.At(0.5f, 0.5f, 0, 0, 1760, 960);
            var bt = box.transform;

            // ---- header: who, where, level, stars
            int ovr = League.OverallSeen(p); string tier = PlayerData.TierOf(ovr);
            var tl = U.Label(bt, tier, 96, U.TierColor(tier), TextAnchor.MiddleCenter, FontStyle.Bold); tl.rectTransform.At(0, 1, 30, -30, 130, 130, 0, 1);
            string org = p.retired ? "Retired" : p.teamIdx >= 0 ? $"{League.T(p.teamIdx).name} ({Regions.Code[League.T(p.teamIdx).region]})" : $"Free agent ({Regions.Code[p.region]})";
            var head = U.Label(bt,
                $"<size=54><b>{p.name}</b></size>   {StarStr(League.StarsSeen(p))}\n" +
                $"<color=#{dim}>{Champions.SlotName[p.position]} · age {p.age} · level {(mine ? "" : "~")}{ovr} · </color>{U.Col(org, mine ? U.Good : p.teamIdx >= 0 ? U.Text : U.Accent)}",
                30, U.Text, TextAnchor.UpperLeft);
            head.rectTransform.At(0, 1, 175, -28, 1200, 130, 0, 1);

            // ---- left: every stat (the slot's seven first)
            var left = U.Rect(bt, "Stats"); left.At(0, 1, 40, -180, 560, 700, 0, 1);
            var sh = U.Label(left, $"STATS{(mine ? "" : "  <size=20><color=#" + dim + ">(research estimate)</color></size>")}", 26, U.Dim, TextAnchor.UpperLeft, FontStyle.Bold); sh.rectTransform.At(0, 1, 0, 0, 560, 36, 0, 1);
            // only the seven stats their role uses (laners don't need smiting, junglers don't need CS...)
            var role = PlayerData.RoleStats(p.position);
            var order = role.Select(x => (int)x).ToList();
            for (int k = 0; k < order.Count; k++)
            {
                int st = order[k]; int v = League.StatSeen(p, st);
                bool own = k < 7;
                float y = -48 - k * 56;
                var l = U.Label(left, PlayerData.StatName[st], 24, own ? U.Text : U.Dim, TextAnchor.MiddleLeft); l.rectTransform.At(0, 1, 0, y, 190, 44, 0, 1);
                var bar = U.Bar(left, new Color(0, 0, 0, 0.45f), Color.Lerp(U.Red, U.Good, (v - 30) / 60f), v / 100f, out _);
                bar.rectTransform.At(0, 1, 195, y - 14, 290, 16, 0, 1);
                var n = U.Label(left, v.ToString(), 26, U.Text, TextAnchor.MiddleRight, FontStyle.Bold); n.rectTransform.At(0, 1, 490, y, 70, 44, 0, 1);
                if (k == 2) { var sep = U.Box(left, U.Line, U.Square); sep.rectTransform.At(0, 1, 0, y - 46, 560, 2, 0, 1); }
            }

            // ---- middle: top champions, asking price, the rest
            var mid = U.Rect(bt, "Mid"); mid.At(0, 1, 650, -180, 1070, 700, 0, 1);
            var ch = U.Label(mid, "TOP CHAMPIONS", 26, U.Dim, TextAnchor.UpperLeft, FontStyle.Bold); ch.rectTransform.At(0, 1, 0, 0, 600, 36, 0, 1);
            var top = p.TopChamps(3);
            for (int i = 0; i < top.Count; i++)
            {
                var c = Champions.Get(top[i]);
                float x = i * 350;
                var card = U.Box(mid, U.Panel); card.rectTransform.At(0, 1, x, -44, 336, 130, 0, 1);
                U.Portrait(card.transform, c, 100).rectTransform.At(0, 0.5f, 12, 0, 100, 100, 0, 0.5f);
                var cl = U.Label(card.transform, $"<b>{c.name}</b>\n<color=#{U.Hex(Champions.RoleColor[(int)c.role])}>{Champions.RoleName(c.role)}</color>\nmastery {U.Col(p.mastery[top[i]].ToString(), U.Accent)}" + (p.Prefers(c) ? U.Col("  suits", U.Good) : ""), 22, U.Text, TextAnchor.MiddleLeft);
                cl.rectTransform.Fill(122, 6, 8, 6);
            }

            // ---- two cards side by side: the money (contract, or what they ask) and who they are
            var deal = new List<(string, string)>();
            if (mine)
            {
                deal.Add(("Wage", $"{p.salary} G a week"));
                deal.Add(("Contract", p.expiring ? U.Col("up: re-sign in the window", U.Red) : $"{p.contractYears} season{(p.contractYears == 1 ? "" : "s")} left"));
                deal.Add(("Loyalty", U.Col(p.loyalty.ToString(), p.loyalty < 25 ? U.Red : p.loyalty >= 60 ? U.Good : U.Text)
                    + (p.wantsOut ? "  " + U.Col("has asked to leave", U.Red) : "") + (p.blocked ? $"  <color=#{dim}>not for sale</color>" : "")));
                if (S.phase == 3 && p.expiring) deal.Add(("To stay", $"about {Transfers.ReSignAsk(p, t)} G a week"));
                deal.Add(("Fans", $"{p.fans:N0}"));
                string mode = Streaming.OffSeason(t) ? "off-season" : t >= 0 && League.T(t).roster.IndexOf(p.id) < League.TeamSize ? "starter: practice first" : "bench: streams a lot";
                deal.Add(("Streaming", $"{Streaming.Hours(p)} h this week <color=#{dim}>({mode})</color>"));
                deal.Add(("Earns", $"{Streaming.Earned(p)} G <color=#{dim}>· the org keeps half</color>"));
            }
            else if (p.teamIdx >= 0)
            {
                deal.Add(("Wants", $"at least {Transfers.Need(p, t, true)} G a week{(p.wantsStarter ? ", to start" : "")}{(Transfers.StarterOnly(p) ? $" <color=#{dim}>(won't sit on a bench)</color>" : "")}"));
                deal.Add(("Fee", p.blocked ? U.Col("NOT FOR SALE", U.Red) : $"from ~{Transfers.MinFee(p)} G to {League.T(p.teamIdx).name}"));
                deal.Add(("Contract", $"{Mathf.Max(0, p.contractYears)} more season{(p.contractYears == 1 ? "" : "s")} · {p.salary} G a week now"));
                deal.Add(("Fans", $"{p.fans:N0}"));
                if (p.wantsOut) deal.Add(("Mood", U.Col("wants to leave their club", U.Accent)));
            }
            else
            {
                deal.Add(("Wants", $"at least {Transfers.Need(p, t, true)} G a week to start"));
                deal.Add(("Bench", p.wantsStarter ? $"{Transfers.Need(p, t, false)} G a week{(Transfers.StarterOnly(p) ? $" <color=#{dim}>(won't take it)</color>" : "")}" : "happy to start or sit"));
                deal.Add(("Fee", "none: free agent"));
                if (p.walkedFrom == t) deal.Add(("Mood", U.Col("won't talk to you this window", U.Red)));
            }
            string career = p.games > 0 ? $"{p.games} games · KDA {p.kills}/{p.deaths}/{p.assists} ({(p.kills + p.assists) / (float)Mathf.Max(1, p.deaths):0.0}) · {p.mvps} MVP{(p.mvps == 1 ? "" : "s")}" : "no pro games yet";
            var who = new List<(string, string)>
            {
                ("Style", $"{p.StyleName} playstyle · {p.PrefName}" + (p.lateBloomer && (mine || League.Research(t) > 0.5f) ? " · " + U.Col("late bloomer", U.Good) : "")),
                ("Calls", $"{U.Col(p.shotcall.ToString(), p.shotcall >= 70 ? U.Accent : U.Text)} {CallWord(p)} <color=#{dim}>· can't be trained</color>"),
                ("Potential", $"{StarStr(League.StarsSeen(p))} <color=#{dim}>{PotentialText(p)}{(mine ? "" : ", estimate")}</color>"),
                ("Career", career),
            };
            if (mine) who.Add(("Training", p.focus >= 0 && p.focus < PlayerData.StatCount ? PlayerData.StatName[p.focus] : Champions.Get(p.focusChamp).name));
            float h1 = InfoCard(mid, mine ? "CONTRACT" : "ASKING", 0, -194, 525, deal);
            float h2 = InfoCard(mid, "PLAYER", 545, -194, 525, who);

            // ---- their position's pool as pictures, best first
            float py = -194 - Mathf.Max(h1, h2) - 18;
            var ph = U.Label(mid, $"MORE {Champions.SlotName[p.position]} PICKS", 22, U.Dim, TextAnchor.UpperLeft, FontStyle.Bold); ph.rectTransform.At(0, 1, 0, py, 400, 30, 0, 1);
            var pool = Enumerable.Range(0, Champions.Count).Where(c => Champions.Get(c).Plays(p.position) && !top.Contains(c)).OrderByDescending(c => p.mastery[c]).Take(8).ToList();
            for (int i = 0; i < pool.Count; i++)
            {
                var c = Champions.Get(pool[i]); int ms = p.mastery[pool[i]];
                var chip = U.Box(mid, new Color(1, 1, 1, 0.04f)); chip.rectTransform.At(0, 1, i * 134, py - 34, 126, 106, 0, 1);
                U.Portrait(chip.transform, c, 56).rectTransform.At(0.5f, 1, 0, -6, 56, 56, 0.5f, 1);
                var cn = U.Label(chip.transform, $"{c.name}\n{U.Col(ms.ToString(), ms >= 75 ? U.Good : ms >= 50 ? U.Accent : U.Dim)}", 18, U.Text, TextAnchor.UpperCenter);
                cn.rectTransform.At(0.5f, 1, 0, -62, 124, 44, 0.5f, 1); cn.lineSpacing = 0.85f; U.Fit(cn, 14);
            }

            // ---- under the stats: how they've been growing, week by week
            GrowthChart(left, p, -440);

            // ---- buttons
            var close = U.Button(bt, "CLOSE", () => U.Clear(popup), U.Btn, 28);
            ((RectTransform)close.transform).At(1, 0, -36, 30, 260, 90, 1, 0);
            if (!mine && !p.retired && (p.teamIdx < 0 || S.phase == 3))
            {
                var talk = U.Button(bt, p.teamIdx >= 0 ? "MAKE AN OFFER" : "NEGOTIATE", () => OpenTalk(p), U.Accent, 28, U.Bg);
                ((RectTransform)talk.transform).At(1, 0, -316, 30, 340, 90, 1, 0);
            }
            if (!mine && !p.retired && p.teamIdx < 0 && p.age <= Academy.MaxAge)
            {
                var ac = U.Button(bt, $"SIGN TO ACADEMY  <size=18>{Academy.Wage(p)} G/wk</size>", () =>
                {
                    if (!Academy.CanSign(p, out var why)) { Toast("CAN'T SIGN", why); return; }
                    Academy.Sign(p); Sfx.CoinIn(); League.Save(); U.Clear(popup); ShowHub();
                }, U.Good, 24, U.Bg);
                ((RectTransform)ac.transform).At(0, 0, 36, 30, 380, 90, 0, 0);
            }
            if (!mine && !p.retired)
            {
                var cmp = U.Button(bt, "COMPARE", () => OpenCompare(p), U.Btn, 28);
                ((RectTransform)cmp.transform).At(1, 0, -676, 30, 240, 90, 1, 0);
            }
            if (mine && ((p.expiring && S.phase == 3) || (!p.expiring && p.contractYears < Transfers.MaxContract)))
            {
                var rs = U.Button(bt, p.expiring ? "RE-SIGN" : "EXTEND CONTRACT", () => OpenReSign(p), U.Good, 26, U.Bg);
                ((RectTransform)rs.transform).At(1, 0, -316, 30, 340, 90, 1, 0);
            }
        }

        /// <summary>
        /// A boxed list of label / value rows (labels dim, values wrapping); returns its height. Used by the profile.
        /// </summary>
        static float InfoCard(Transform parent, string title, float x, float y, float w, List<(string label, string value)> rows)
        {
            var card = U.Box(parent, new Color(1, 1, 1, 0.045f)); card.rectTransform.At(0, 1, x, y, w, 100, 0, 1);
            var ct = card.transform;
            var hl = U.Label(ct, title, 20, U.Accent, TextAnchor.UpperLeft, FontStyle.Bold); hl.rectTransform.At(0, 1, 18, -12, w - 36, 28, 0, 1);
            float ry = -46;
            foreach (var r in rows)
            {
                var l = U.Label(ct, r.label, 21, U.Dim, TextAnchor.UpperLeft); l.rectTransform.At(0, 1, 18, ry, 120, 30, 0, 1);
                var v = U.Label(ct, r.value, 22, U.Text, TextAnchor.UpperLeft); v.rectTransform.At(0, 1, 140, ry, w - 158, 30, 0, 1);
                float vh = Mathf.Max(28f, v.preferredHeight);
                v.rectTransform.sizeDelta = new Vector2(w - 158, vh);
                ry -= vh + 8;
            }
            float h = -ry + 6;
            card.rectTransform.sizeDelta = new Vector2(w, h);
            return h;
        }

        /// <summary>Stat points gained in each of the last (up to) 8 training weeks as bars, then last week's biggest moves.</summary>
        static void GrowthChart(Transform left, PlayerData p, float y)
        {
            string dim = U.Hex(U.Dim);
            var log = p.gainLog ?? new List<int>();
            int n = log.Count;
            bool stalled = n >= 3 && log.Skip(n - 3).All(g => g <= 0) && p.masteryGainLast <= 0;
            string state = Growth.Peaked(p) ? "  " + U.Col("PEAKED", U.Accent) : stalled ? "  " + U.Col("NOT GROWING", U.Red) : "";
            var hl = U.Label(left, $"GROWTH{state}  <size=19><color=#{dim}>stat points per training week</color></size>", 24, U.Dim, TextAnchor.UpperLeft, FontStyle.Bold);
            hl.rectTransform.At(0, 1, 0, y, 560, 32, 0, 1);
            if (n == 0)
            {
                var none = U.Label(left, "No training week yet: check back after the first one.", 21, U.Dim, TextAnchor.UpperLeft);
                none.rectTransform.At(0, 1, 0, y - 40, 560, 30, 0, 1);
                return;
            }
            float baseY = y - 150, maxH = 90;
            int top = Mathf.Max(3, log.Max(g => Mathf.Abs(g)));
            var axis = U.Box(left, U.Line, U.Square); axis.rectTransform.At(0, 1, 0, baseY, 560, 2, 0, 1);
            for (int i = 0; i < 8; i++)
            {
                float x = i * 70;
                int k = n - 8 + i;
                var wl = U.Label(left, i == 7 ? "last" : $"-{7 - i}", 17, U.Dim, TextAnchor.UpperCenter); wl.rectTransform.At(0, 1, x, baseY - 4, 60, 22, 0, 1);
                if (k < 0) continue;
                int g = log[k];
                // a week that lost points is a red line on the axis with its number above (no bar hanging into the labels)
                float h = g > 0 ? Mathf.Max(3f, maxH * g / top) : 4f;
                var bar = U.Box(left, g > 0 ? (i == 7 ? U.Good : new Color(U.Good.r, U.Good.g, U.Good.b, 0.55f)) : g < 0 ? U.Red : U.Line, U.Square);
                bar.rectTransform.At(0, 1, x + 12, baseY + h, 36, h, 0, 1);
                var v = U.Label(left, g > 0 ? $"+{g}" : g.ToString(), 18, g > 0 ? U.Text : g < 0 ? U.Red : U.Dim, TextAnchor.LowerCenter, FontStyle.Bold);
                v.rectTransform.At(0, 1, x, baseY + h + 24, 60, 24, 0, 1);
            }
            var moved = Enumerable.Range(0, PlayerData.StatCount).Where(i => p.gainLast != null && i < p.gainLast.Length && p.gainLast[i] != 0).OrderByDescending(i => Mathf.Abs(p.gainLast[i])).Take(4)
                .Select(i => $"{PlayerData.StatShort[i]} {(p.gainLast[i] > 0 ? "+" : "")}{p.gainLast[i]}").ToList();
            if (p.masteryGainLast > 0) moved.Add($"{Champions.Get(p.focusChamp).name} +{p.masteryGainLast}");
            float ovr = p.ovrLog != null && p.ovrLog.Count >= 2 ? p.ovrLog[p.ovrLog.Count - 1] - p.ovrLog[0] : 0f;
            var lw = U.Label(left, $"<color=#{dim}>Last week:</color> {(moved.Count > 0 ? string.Join(", ", moved) : "nothing")}   <color=#{dim}>· OVR {(ovr >= 0 ? "+" : "")}{ovr:0.0} over {n} wk</color>", 20, U.Text, TextAnchor.UpperLeft);
            lw.rectTransform.At(0, 1, 0, baseY - 30, 560, 56, 0, 1);
        }

        /// <summary>What the potential means for this player (from the stars your coaches see, and their age).</summary>
        static string PotentialText(PlayerData p)
        {
            int s = League.StarsSeen(p);
            if (p.age >= 27 && !p.lateBloomer) return "done growing, past the peak years";
            if (p.age >= 25) return "close to their ceiling";
            return s >= 5 ? "can become one of the best" : s == 4 ? "can become a star" : s <= 2 ? "limited ceiling" : "solid pro ceiling";
        }

        /// <summary>Makes a row open the player's profile when tapped (buttons inside the row still work on their own).</summary>
        void ProfileTap(Image row, PlayerData p)
        {
            row.raycastTarget = true;
            var b = row.gameObject.GetComponent<Button>();
            if (b == null) b = row.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { Sfx.Click(); OpenProfile(p); });
        }
    }
}
