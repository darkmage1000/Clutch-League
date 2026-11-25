using UnityEngine;

namespace ClutchLeague
{
    /// <summary>ORG tab: the owner's view - weekly books, facilities, sponsors, revenue share, fans.</summary>
    public partial class Game
    {
        void OrgTab(RectTransform c)
        {
            var me = League.Mine; var o = me.org; int t = League.S.myTeam;
            var b = Business.Budget(t);
            string dim = U.Hex(U.Dim);

            // ---- the books
            var books = U.Box(c, U.Panel); books.rectTransform.Span(0, 0, 0.42f, 1); books.rectTransform.offsetMax = new Vector2(-12, 0);
            var bh = U.Label(books.transform, "WEEKLY BOOKS", 28, U.Dim, TextAnchor.UpperLeft, FontStyle.Bold); bh.rectTransform.Fill(30, 0, 30, 24);
            string Line(string what, int v, bool cost = false) => $"{what}<color=#{dim}> ............</color> {(cost ? U.Col("-" + v, U.Red) : U.Col("+" + v, U.Good))}";
            string body =
                Line($"Sponsor (tier {o.sponsorTier})", b.sponsor) + "\n" +
                Line($"Merch ({me.fans} fans x shop Lv{o.merch})", b.merch) + "\n" +
                Line($"Revenue share ({o.revShare * 100:0.#}% of {Business.RevenuePool})", b.revenue) + "\n" +
                Line($"Streaming ({(Streaming.OffSeason(t) ? "everyone" : "the bench")})", b.streaming) + "\n" +
                Line("League stipend", Business.Stipend) + "\n" +
                $"<color=#{dim}>+ {Business.SponsorWinBonus(me)} G from your sponsor for every series won, prize money by final place</color>\n\n" +
                Line("Player wages", b.wages, true) + "\n" +
                Line("Staff wages", b.staff, true) + "\n" +
                Line("Facility upkeep", b.upkeep, true) + "\n\n" +
                $"<b>Net per week  {(b.Net >= 0 ? U.Col("+" + b.Net, U.Good) : U.Col(b.Net.ToString(), U.Red))}</b>\n" +
                $"<color=#{dim}>Bank</color> {U.Col(me.gold + " G", U.Accent)}   <color=#{dim}>Prestige</color> {Stars(o.tier)}";
            var bl = U.Label(books.transform, body, 28, U.Text, TextAnchor.UpperLeft); bl.rectTransform.Fill(30, 30, 30, 80);
            var note = U.Label(books.transform, o.founded && o.revShare <= 0 ? "New orgs get no revenue share until they've played a season: results decide it." :
                "Revenue share is set each season from your final standing (champions get the most).", 22, U.Dim, TextAnchor.LowerLeft);
            note.rectTransform.Fill(30, 24, 30, 0);

            // ---- facilities and sponsors
            var right = U.Column(c, 14);
            var rr = (RectTransform)right.transform; rr.Span(0.42f, 0, 1, 1); rr.offsetMin = new Vector2(12, 0);
            Upgrade(right.transform, $"TRAINING FACILITY  Lv{o.training}/5",
                $"Players grow {6 * (o.training - 1)}% faster than with the basic room. Next level: +6%. Upkeep {Business.TrainingUpkeep} G/wk per level.",
                Business.NextTrainingCost(me), () => Business.UpgradeTraining(t));
            Upgrade(right.transform, $"CONTENT TEAM  Lv{o.content}/5",
                o.content == 0 ? "Streams, videos, highlights: each level brings 10 fans a week plus 0.4% of your fanbase. Upkeep " + Business.ContentUpkeep + " G/wk per level."
                               : $"Brings {Business.ContentFans(me)} fans a week. Next level: about {Mathf.RoundToInt(10f + me.fans * 0.004f)} more. Upkeep {Business.ContentUpkeep} G/wk per level.",
                Business.NextContentCost(me), () => Business.UpgradeContent(t));
            Upgrade(right.transform, $"MERCH SHOP  Lv{o.merch}/5",
                o.merch == 0 ? $"No shop yet. A shop earns {Business.MerchPerFan * me.fans:0} G a week per level from your {me.fans} fans."
                             : $"Earns {Business.MerchPerFan * me.fans:0} G a week per level from your fans. Upkeep {Business.MerchUpkeep} G/wk per level.",
                Business.NextMerchCost(me), () => Business.UpgradeMerch(t));
            int nextTier = o.sponsorTier + 1;
            string sp = o.sponsorTier >= 5 ? "Top-tier sponsor: as good as deals get."
                : $"Next deal pays {Business.SponsorPay[nextTier]} G/wk (+{Business.SponsorSignBonusPerTier * nextTier} G to sign) and needs {Business.SponsorFans[nextTier]} fans (you have {me.fans}). Sponsors leave if fans drop well below their deal.";
            var card = U.Box(right.transform, U.Panel); card.Size(160);
            var st = U.Label(card.transform, $"<b>SPONSOR  tier {o.sponsorTier}/5</b>  <color=#{dim}>{Business.SponsorPay[o.sponsorTier]} G/wk</color>", 28, U.Text, TextAnchor.UpperLeft); st.rectTransform.Fill(26, 0, 300, 20);
            var sd = U.Label(card.transform, sp, 23, U.Dim, TextAnchor.UpperLeft); sd.rectTransform.Fill(26, 0, 300, 66);
            if (o.sponsorTier < 5)
            {
                bool can = Business.CanSignSponsor(me);
                var btn = U.Button(card.transform, can ? "SIGN DEAL" : "NOT ENOUGH FANS", () => { if (Business.SignSponsor(t)) { Sfx.CoinIn(); League.Note($"New sponsor: tier {me.org.sponsorTier}."); League.Save(); ShowHub(); } }, can ? U.Accent : U.Btn, 24, can ? U.Bg : U.Dim);
                btn.interactable = can;
                ((RectTransform)btn.transform).At(1, 0.5f, -20, 0, 260, 90, 1, 0.5f);
            }
            var fans = U.Box(right.transform, U.Panel); fans.Size(160);
            int wait = Business.FanEventWait(me);
            var fl = U.Label(fans.transform, $"<b>FANBASE  {me.fans}</b>\n<color=#{dim}>Series wins (+{(me.div == 0 ? Business.FanWin : Business.FanWin2)}), titles, internationals and your content team bring fans; 0.5% drift away each week. A fan event brings {Business.FanEventGain(me)} now.</color>", 23, U.Text, TextAnchor.UpperLeft);
            fl.rectTransform.Fill(26, 14, 300, 14);
            bool canEv = wait == 0 && me.gold >= Business.FanEventCost;
            var ev = U.Button(fans.transform, wait > 0 ? $"FAN EVENT IN {wait} WK" : $"FAN EVENT  {Business.FanEventCost} G", () => { if (Business.HostFanEvent(t)) { Sfx.Cheer(); Sfx.CoinOut(); League.Note($"Fan event held: {me.fans} fans now."); League.Save(); ShowHub(); } }, canEv ? U.Accent : U.Btn, 22, canEv ? U.Bg : U.Dim);
            ev.interactable = canEv;
            ((RectTransform)ev.transform).At(1, 0.5f, -20, 0, 260, 90, 1, 0.5f);
        }

        void Upgrade(Transform parent, string title, string desc, int cost, System.Func<bool> buy)
        {
            var card = U.Box(parent, U.Panel); card.Size(160);
            var tl = U.Label(card.transform, $"<b>{title}</b>", 28, U.Text, TextAnchor.UpperLeft); tl.rectTransform.Fill(26, 0, 300, 20);
            var dl = U.Label(card.transform, desc, 23, U.Dim, TextAnchor.UpperLeft); dl.rectTransform.Fill(26, 0, 300, 66);
            if (cost < 0) return;
            bool can = League.Mine.gold >= cost;
            var btn = U.Button(card.transform, $"UPGRADE  {cost} G", () => { if (buy()) { Sfx.CoinOut(); League.Save(); ShowHub(); } else Sfx.Error(); }, can ? U.Accent : U.Btn, 24, can ? U.Bg : U.Dim);
            btn.interactable = can;
            ((RectTransform)btn.transform).At(1, 0.5f, -20, 0, 260, 90, 1, 0.5f);
        }
    }
}
