using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ClutchLeague
{
    /// <summary>
    /// The org's money. Every week: sponsor deal + merch (fans x shop level) + a share of the league's revenue pool,
    /// minus player wages, staff wages and facility upkeep. Owners spend on facilities (training = faster growth,
    /// merch shop = income from fans) and sign bigger sponsors once the fanbase is big enough. The revenue share is
    /// re-set each season from results (a new org starts with none).
    /// </summary>
    public static class Business
    {
        // 2026-11-22 (user: "we need better sponsors and ways to gain fans ... i tend to be broke forever"): bigger
        // deals at lower fan counts, a signing bonus and a bonus for every series won, a cheaper merch shop that pays
        // from the first fans, a content team that grows fans every week, fan events, and prize money by final place.
        public static readonly int[] SponsorPay = { 0, 150, 300, 500, 750, 1100 };         // by sponsor tier 1-5
        public static readonly int[] SponsorFans = { 0, 0, 500, 1600, 4000, 8000 };        // fans needed for each tier
        public static readonly int[] TrainingCost = { 0, 0, 2000, 4000, 7000, 11000 };     // to reach level 2-5
        public static readonly int[] MerchCost = { 1000, 2500, 4500, 7000, 10000 };        // to reach level 1-5
        public static readonly int[] ContentCost = { 800, 1800, 3200, 5000, 7500 };        // content team level 1-5
        public const float MerchPerFan = 0.03f;
        public const int RevenuePool = 3000;                                               // per region per week
        public const int TrainingUpkeep = 60, MerchUpkeep = 25, ContentUpkeep = 30;
        public const int Stipend = 450;                                                    // the league pays every team this
        public const int SponsorSignBonusPerTier = 600;                                    // one-off when a new deal is signed
        public const int SponsorWinPerTier = 40;                                           // per series won, x sponsor tier
        public const int FanWin = 90, FanLoss = 25, FanWin2 = 60, FanLoss2 = 15;           // per series (Division 1 / Division 2)
        public const int FanEventCost = 400, FanEventWeeks = 4;                            // a meet-and-greet, every few weeks at most
        public const int PromotionGrant = 1500;                                            // the league helps a promoted org step up
        /// <summary>Prize money by final regular-season place (Division 1 / Division 2), paid at season end.</summary>
        public static readonly int[] PlacePrize = { 4000, 3000, 2200, 1600, 1200, 900, 700, 500 };
        public static readonly int[] PlacePrize2 = { 1500, 1100, 800, 600, 450, 350, 250, 200 };

        public static int SponsorWinBonus(TeamData team) => SponsorWinPerTier * Mathf.Clamp(team.org.sponsorTier, 1, 5);
        /// <summary>Fans a content team brings each week: 10 a level plus 0.4% of the fanbase a level.</summary>
        public static int ContentFans(TeamData team) => Mathf.RoundToInt(team.org.content * (10f + team.fans * 0.004f));
        public static int NextContentCost(TeamData team) => team.org.content >= 5 ? -1 : ContentCost[team.org.content];
        public static int Now => League.S.season * 100 + League.S.week;
        public static int FanEventWait(TeamData team) => Mathf.Max(0, team.org.lastFanEvent + FanEventWeeks - Now);
        public static int FanEventGain(TeamData team) => 120 + Mathf.RoundToInt(team.fans * 0.04f);

        public static bool UpgradeContent(int t)
        {
            var team = League.T(t); int c = NextContentCost(team);
            if (c < 0 || team.gold < c) return false;
            team.gold -= c; team.org.content++;
            return true;
        }

        /// <summary>A fan event: costs gold, brings fans at once (120 + 4% of the fanbase), every FanEventWeeks weeks at most.</summary>
        public static bool HostFanEvent(int t)
        {
            var team = League.T(t);
            if (team.gold < FanEventCost || FanEventWait(team) > 0) return false;
            team.gold -= FanEventCost; team.fans += FanEventGain(team); team.org.lastFanEvent = Now;
            return true;
        }

        public struct Week
        {
            public int sponsor, merch, revenue, streaming, wages, staff, upkeep;
            public int Income => sponsor + merch + revenue + streaming + Stipend;
            public int Costs => wages + staff + upkeep;
            public int Net => Income - Costs;
        }

        public static Week Budget(int t)
        {
            var team = League.T(t); var o = team.org;
            return new Week
            {
                sponsor = SponsorPay[Mathf.Clamp(o.sponsorTier, 1, 5)],
                merch = Mathf.RoundToInt(team.fans * MerchPerFan * o.merch),
                revenue = Mathf.RoundToInt(RevenuePool * o.revShare),
                streaming = Streaming.OrgIncome(t),
                wages = team.roster.Sum(id => League.P(id).salary) + (team.academy == null ? 0 : team.academy.Sum(id => League.P(id).salary)),
                staff = League.StaffSalaries(team),
                upkeep = o.training * TrainingUpkeep + o.merch * MerchUpkeep + o.content * ContentUpkeep,
            };
        }

        /// <summary>Weekly books plus a slow fan drift (fans leave a team that never wins).</summary>
        public static void Tick(int t)
        {
            var team = League.T(t);
            team.gold += Budget(t).Net;
            team.fans = Mathf.Max(50, Mathf.RoundToInt(team.fans * 0.995f) + ContentFans(team));
        }

        // ================================================================ AFFORDABILITY
        /// <summary>Weeks of books left before the next window (the rest of this season, or a whole season in the window).</summary>
        public static int WeeksLeft()
        {
            var S = League.S;
            int total = League.Weeks + 2;
            return S.phase == 3 || S.phase == 2 ? total : Mathf.Max(1, total - (S.phase == 1 ? League.Weeks : S.week - 1));
        }

        /// <summary>
        /// Can an org do a deal without going broke? The fee must come out of money it has, and if the new wages
        /// (minus any wages it gets rid of) would make its weekly books negative, it needs enough cash left to cover
        /// the loss until the next window. No org - yours or the AI's - signs a player or coach that would put it in
        /// the red.
        /// </summary>
        public static bool Affordable(int t, int fee, int addedWages, int savedWages, out string why)
        {
            var team = League.T(t);
            int left = team.gold - fee;
            if (left < 0) { why = $"Not enough gold: the fee is {fee} G and you have {team.gold} G."; return false; }
            int net = Budget(t).Net - addedWages + savedWages;
            int weeks = WeeksLeft();
            if (net < 0 && left + net * weeks < 0)
            {
                why = $"Can't afford the wages: you'd be {-net} G a week in the red and run out of money in {Mathf.Max(0, left / -net)} weeks.";
                return false;
            }
            why = "";
            return true;
        }

        public static bool Affordable(int t, int fee, int addedWages, int savedWages = 0) => Affordable(t, fee, addedWages, savedWages, out _);

        public static int NextTrainingCost(TeamData team) => team.org.training >= 5 ? -1 : TrainingCost[team.org.training + 1];
        public static int NextMerchCost(TeamData team) => team.org.merch >= 5 ? -1 : MerchCost[team.org.merch];
        public static bool CanSignSponsor(TeamData team) => team.org.sponsorTier < 5 && team.fans >= SponsorFans[team.org.sponsorTier + 1];

        public static bool UpgradeTraining(int t)
        {
            var team = League.T(t); int c = NextTrainingCost(team);
            if (c < 0 || team.gold < c) return false;
            team.gold -= c; team.org.training++;
            return true;
        }

        public static bool UpgradeMerch(int t)
        {
            var team = League.T(t); int c = NextMerchCost(team);
            if (c < 0 || team.gold < c) return false;
            team.gold -= c; team.org.merch++;
            return true;
        }

        public static bool SignSponsor(int t)
        {
            var team = League.T(t);
            if (!CanSignSponsor(team)) return false;
            team.org.sponsorTier++;
            team.gold += SponsorSignBonusPerTier * team.org.sponsorTier;   // signing bonus
            return true;
        }

        /// <summary>
        /// Season end, per region: the revenue share follows the final standing (champions most), sponsors walk away
        /// from an org whose fans no longer support the deal, and AI owners reinvest spare money.
        /// </summary>
        public static void SeasonEnd(int region, List<int> standing, int champion, int div = 0)
        {
            // Division 2 gets a far smaller slice of league revenue
            float[] byRank = div == 0 ? new[] { 0.16f, 0.12f, 0.1f, 0.09f, 0.07f, 0.06f, 0.05f, 0.04f } : new[] { 0.035f, 0.03f, 0.025f, 0.02f, 0.02f, 0.015f, 0.01f, 0.01f };
            for (int k = 0; k < standing.Count; k++)
            {
                var team = League.T(standing[k]);
                float share = byRank[Mathf.Min(k, byRank.Length - 1)] + (standing[k] == champion ? 0.03f : 0f);
                team.org.revShare = Mathf.Round((team.org.revShare * 0.4f + share * 0.6f) * 1000f) / 1000f;
                if (team.org.sponsorTier > 1 && team.fans < SponsorFans[team.org.sponsorTier] * 0.7f) team.org.sponsorTier--;
                team.gold += (div == 0 ? PlacePrize : PlacePrize2)[Mathf.Min(k, 7)];   // prize money by final place
                if (standing[k] == champion) team.fans += 1500;
                else if (k < 4 && div == 0) team.fans += 300;
                else if (k < 2 && div == 1) team.fans += 200;   // promotion
                int t = standing[k];
                if (t == League.S.myTeam) continue;
                // AI owners: sponsors first, then the training facility, then merch, keeping a cushion
                while (SignSponsor(t)) { }
                int cushion = 3000;
                if (NextTrainingCost(team) > 0 && team.gold - NextTrainingCost(team) > cushion) UpgradeTraining(t);
                if (NextMerchCost(team) > 0 && team.gold - NextMerchCost(team) > cushion) UpgradeMerch(t);
                if (NextContentCost(team) > 0 && team.gold - NextContentCost(team) > cushion) UpgradeContent(t);
            }
        }
    }
}
