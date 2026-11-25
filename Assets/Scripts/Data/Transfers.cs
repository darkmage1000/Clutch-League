using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ClutchLeague
{
    public enum Reply { Accept, Counter, Raise, Refuse, WalkAway }

    /// <summary>
    /// The transfer window and every negotiation in it.
    ///
    /// Players: each wants a minimum salary and either a starting spot or is happy on the bench. Offer less and they
    /// counter (a lowball costs patience; run out and they won't talk to you again this window). Meet their price
    /// and a greedy one may raise it once ("I've had other offers"). A Sweet Talker coach talks an overpriced player
    /// down toward what they're worth and makes the late raise less likely.
    ///
    /// Players on other teams: first the club. It sets a minimum fee (more for a starter, a young high-star talent or
    /// a big org) and can raise it once after you meet it. You can put one of your players into the deal; the club
    /// values them a little below their worth. Once the clubs agree you negotiate the player's contract; the fee is
    /// paid when the player signs.
    ///
    /// Coaches don't haggle: they work for a minimum salary set by their skills.
    /// </summary>
    public static class Transfers
    {
        public const int WindowWeeks = 5;   // 3 until 2026-11-25 (user: "extend the off season"; scrim offers every week)
        static LeagueSave S => League.S;

        public static int Fair(PlayerData p) => Mathf.Max(15, Mathf.RoundToInt(p.Value * League.SalaryRate));

        /// <summary>Fresh demands for the window (each player's mood, price and patience).</summary>
        public static void Prepare(PlayerData p, System.Random r)
        {
            p.wantsStarter = p.Overall >= 64 || (p.stars >= 4 && p.age <= 21 && r.NextDouble() < 0.6) || r.NextDouble() < 0.15;
            p.askSalary = Mathf.RoundToInt(Fair(p) * (0.95f + (float)r.NextDouble() * 0.4f));
            p.greed = (float)r.NextDouble() * 0.5f;
            p.patience = 4; p.raised = false; p.walkedFrom = -1;
            p.feeAsk = 0; p.feeRaised = false; p.clubPatience = 3;
        }

        /// <summary>What the player asks of a team (a Sweet Talker brings an overpriced ask toward fair).</summary>
        public static int Ask(PlayerData p, int team)
        {
            int fair = Fair(p);
            if (p.askSalary <= 0) return fair;               // no demands set yet (signed outside a window)
            if (p.askSalary <= fair) return p.askSalary;
            return Mathf.RoundToInt(Mathf.Lerp(p.askSalary, fair, 0.6f * League.SweetTalk(team)));
        }

        /// <summary>A bench spot costs extra for a player who wants to start; a star won't take it at all.</summary>
        public static int Need(PlayerData p, int team, bool starter) => Mathf.RoundToInt(Ask(p, team) * (starter || !p.wantsStarter ? 1f : 1.4f));
        public static bool StarterOnly(PlayerData p) => p.wantsStarter && p.Overall >= 78;

        public static Reply PlayerOffer(PlayerData p, int team, int salary, bool starter, System.Random r, out string msg)
        {
            if (p.walkedFrom == team) { msg = $"{p.name} won't talk to you again this window."; return Reply.WalkAway; }
            if (!starter && StarterOnly(p))
            {
                p.patience--;
                msg = $"{p.name}: \"I'm a starter. I'm not sitting on anyone's bench.\"";
                return Patience(p, team, Reply.Refuse, ref msg);
            }
            int need = Need(p, team, starter);
            if (salary >= need)
            {
                float sweet = League.SweetTalk(team);
                if (!p.raised && r.NextDouble() < p.greed * (1f - 0.7f * sweet))
                {
                    p.raised = true;
                    p.askSalary = Mathf.RoundToInt(p.askSalary * (1.08f + (float)r.NextDouble() * 0.1f));
                    msg = $"{p.name}: \"Actually, I've had other offers. I want {Need(p, team, starter)} G a week now.\"";
                    return Reply.Raise;
                }
                msg = $"{p.name} signs for {salary} G a week{(starter ? " as a starter" : "")}!";
                return Reply.Accept;
            }
            if (salary >= need * 0.85f)
            {
                p.patience--;
                msg = $"{p.name}: \"Close. {need} G a week{(p.wantsStarter && !starter ? " if I'm on the bench" : "")} and we have a deal.\"";
                return Patience(p, team, Reply.Counter, ref msg);
            }
            p.patience -= 2;
            msg = $"{p.name}: \"That's an insult. I want {need} G a week.\"";
            return Patience(p, team, Reply.Refuse, ref msg);
        }

        static Reply Patience(PlayerData p, int team, Reply r, ref string msg)
        {
            if (p.patience > 0) return r;
            p.walkedFrom = team;
            msg += $"\n{p.name} walks away from the table.";
            return Reply.WalkAway;
        }

        // ---------------------------------------------------------------- club fees
        public static bool IsStarter(PlayerData p) => p.teamIdx >= 0 && League.T(p.teamIdx).roster.IndexOf(p.id) < League.TeamSize;

        public static int MinFee(PlayerData p)
        {
            var team = League.T(p.teamIdx);
            float f = p.Value * (IsStarter(p) ? 1.4f : 0.8f) * (0.9f + 0.1f * team.org.tier);
            if (p.age <= 21 && p.stars >= 4) f *= 1.25f;
            if (p.wantsOut) f *= 0.7f;                  // a player begging to leave goes cheap
            if (p.expiring) f *= 0.5f;                  // and one whose contract is up nearly for free
            return Mathf.RoundToInt(f / 10f) * 10;
        }

        /// <summary>The club asks: a counter, a one-time raise after you meet it, or a deal. A swapped player counts at 80%.</summary>
        public static Reply ClubOffer(PlayerData p, int fee, PlayerData swap, System.Random r, out string msg)
        {
            var club = League.T(p.teamIdx);
            if (p.feeAsk <= 0) p.feeAsk = MinFee(p);
            if (p.clubPatience <= 0) { msg = $"{club.name} have stopped answering about {p.name}."; return Reply.WalkAway; }
            if (p.blocked) { msg = $"{club.name}: \"{p.name} is not for sale.\""; return Reply.WalkAway; }
            int value = fee + (swap != null ? Mathf.RoundToInt(swap.Value * 0.8f) : 0);
            if (value >= p.feeAsk)
            {
                if (!p.feeRaised && r.NextDouble() < 0.35)
                {
                    p.feeRaised = true;
                    p.feeAsk = Mathf.RoundToInt(p.feeAsk * (1.1f + (float)r.NextDouble() * 0.15f) / 10f) * 10;
                    msg = $"{club.name}: \"Another club has called. It's {p.feeAsk} G now.\"";
                    return Reply.Raise;
                }
                msg = $"{club.name} accept. Now agree terms with {p.name}.";
                return Reply.Accept;
            }
            p.clubPatience -= value >= p.feeAsk * 0.8f ? 1 : 2;
            msg = value >= p.feeAsk * 0.8f ? $"{club.name}: \"We'd need {p.feeAsk} G.\"" : $"{club.name}: \"Not even close. {p.feeAsk} G.\"";
            if (p.clubPatience <= 0) { msg += $"\n{club.name} end the talks."; return Reply.WalkAway; }
            return value >= p.feeAsk * 0.8f ? Reply.Counter : Reply.Refuse;
        }

        // ---------------------------------------------------------------- completing a deal
        public static bool CanAfford(int team, int fee, int wages, PlayerData swap = null) => Business.Affordable(team, fee, wages, swap != null ? swap.salary : 0);

        /// <summary>
        /// The player joins: the fee goes to the selling club (with the swapped player), the salary is set, and a
        /// player signed as a starter takes the starting spot of their position.
        /// </summary>
        public static void Complete(PlayerData p, int buyer, int salary, bool starter, int fee, PlayerData swap, int years = 2)
        {
            p.contractYears = years; p.expiring = false; p.wantsOut = false; p.blocked = false;
            if (p.teamIdx != buyer) p.loyalty = 45;      // a new club starts from scratch
            S.bids.RemoveAll(x => x.player == p.id);
            var b = League.T(buyer);
            int seller = p.teamIdx;
            if (seller >= 0)
            {
                var s = League.T(seller);
                b.gold -= fee; s.gold += fee;
                s.roster.Remove(p.id);
                if (swap != null)
                {
                    b.roster.Remove(swap.id);
                    s.roster.Add(swap.id); swap.teamIdx = seller;
                }
                if (seller != S.myTeam) League.AiSetLineup(seller);
            }
            p.teamIdx = buyer;
            p.salary = salary;
            b.roster.Add(p.id);
            if (starter)
            {
                int at = b.roster.IndexOf(p.id);
                int slot = p.position;
                if (at > slot) { b.roster.RemoveAt(at); b.roster.Insert(slot, p.id); }
            }
            p.walkedFrom = -1;
        }

        // ================================================================ LOYALTY / CONTRACTS
        /// <summary>
        /// Loyalty drifts each week. Starting builds it (pay is never an issue: everyone signed for what they asked). The bench only
        /// hurts a player who thinks they should be starting (as good as or better than the starter in their
        /// position); a sub sitting behind a clearly better player accepts it, and a young one (20 or under) learning
        /// behind them actually grows to like the club.
        /// </summary>
        public static void LoyaltyWeek(int t)
        {
            var team = League.T(t);
            for (int i = 0; i < team.roster.Count; i++)
            {
                var p = League.P(team.roster[i]);
                int d;
                if (i < League.TeamSize) d = 1;
                else
                {
                    var starter = team.roster.Count > p.position ? League.P(team.roster[p.position]) : null;
                    bool deserves = starter == null || p.Overall >= starter.Overall - 2f;
                    d = deserves ? -2 : p.age <= 20 ? 1 : 0;
                }
                p.loyalty = Mathf.Clamp(p.loyalty + d, 0, 100);
            }
        }

        /// <summary>
        /// Season end: titles and playoffs build loyalty; contracts tick down (up = must re-sign in the window); players
        /// under 25 loyalty ask to leave. AI clubs re-sign who they want, let the rest go, and protect a star or two.
        /// </summary>
        public static void SeasonEnd()
        {
            var rr = new System.Random(S.seed + S.season * 53);
            for (int reg = 0; reg < Regions.Count; reg++)
            {
                int champ = League.Champion(reg);
                var st = League.Standings(reg);
                for (int k = 0; k < st.Count; k++)
                    foreach (var id in League.T(st[k]).roster)
                        League.P(id).loyalty = Mathf.Clamp(League.P(id).loyalty + (st[k] == champ ? 15 : k < 4 ? 5 : 0), 0, 100);
            }
            S.bids.Clear();
            for (int t = 0; t < S.teams.Count; t++)
            {
                var team = League.T(t);
                foreach (var id in team.roster.ToList())
                {
                    var p = League.P(id);
                    p.contractYears--;
                    p.expiring = p.contractYears <= 0;
                    p.wantsOut = p.loyalty < 25;
                    p.blocked = false;
                    if (t == S.myTeam)
                    {
                        if (p.expiring) League.Note($"{p.name}'s contract is up: re-sign them in the window or they leave.");
                        if (p.wantsOut) League.Note($"{p.name} has asked to leave (loyalty {p.loyalty}).");
                        continue;
                    }
                    if (!p.expiring) continue;
                    // AI clubs keep useful players under 31 who still like it there
                    bool keep = team.roster.IndexOf(id) < League.TeamSize + 1 && p.age < 31 && p.loyalty >= 25;
                    if (keep) { p.contractYears = rr.Next(1, 4); p.expiring = false; p.salary = Mathf.RoundToInt(Fair(p) * Mathf.Lerp(1.15f, 0.85f, p.loyalty / 100f)); }
                    else { League.Release(t, p); p.expiring = false; }
                }
                if (t != S.myTeam && team.org.tier >= 3 && team.roster.Count > 0 && rr.NextDouble() < 0.5)
                    League.P(team.roster.OrderByDescending(id => League.P(id).Overall).First()).blocked = true;
            }
        }

        /// <summary>Re-signing your own player: loyal players ask less and have more patience; one who wants out asks a lot.</summary>
        public static int ReSignAsk(PlayerData p, int team) =>
            Mathf.RoundToInt(Ask(p, team) * Mathf.Lerp(1.25f, 0.8f, p.loyalty / 100f) * (p.wantsOut ? 1.5f : 1f));

        public const int MaxContract = 5;

        /// <summary>
        /// What a player wants to sign on: a re-sign when the contract is up, or an extension any time. Extending a
        /// player who's still under contract means a raise - at least 5% (very loyal) to 20% (not loyal) over what
        /// they earn now.
        /// </summary>
        public static int ExtendAsk(PlayerData p, int team) => p.expiring ? ReSignAsk(p, team)
            : Mathf.Max(ReSignAsk(p, team), Mathf.RoundToInt(p.salary * Mathf.Lerp(1.2f, 1.05f, p.loyalty / 100f)));

        public static Reply ReSignOffer(PlayerData p, int team, int salary, int years, System.Random r, out string msg)
        {
            int need = ExtendAsk(p, team);
            if (salary >= need)
            {
                bool extension = !p.expiring;
                p.salary = salary;
                p.contractYears = extension ? Mathf.Min(MaxContract, p.contractYears + years) : years;
                p.expiring = false;
                if (p.wantsOut) { p.wantsOut = false; p.loyalty = Mathf.Max(p.loyalty, 30); }
                if (extension) p.loyalty = Mathf.Min(100, p.loyalty + 4);       // a new deal shows faith in them
                msg = extension ? $"{p.name} extends: {p.contractYears} season{(p.contractYears > 1 ? "s" : "")} left, {salary} G a week."
                                : $"{p.name} re-signs for {years} season{(years > 1 ? "s" : "")} at {salary} G a week.";
                return Reply.Accept;
            }
            p.patience -= p.loyalty >= 60 ? 0 : 1;      // a loyal player keeps talking
            msg = $"{p.name}: \"{need} G a week and I'll stay.\"";
            return Patience(p, team, Reply.Counter, ref msg);
        }

        /// <summary>You accept a club's bid: the player goes, the fee comes in.</summary>
        public static void AcceptBid(Bid b)
        {
            var p = League.P(b.player);
            if (p.teamIdx != S.myTeam) { S.bids.Remove(b); return; }
            if (!Business.Affordable(b.team, b.fee, Ask(p, b.team)))
            {
                S.bids.Remove(b);
                League.Note($"{League.T(b.team).name} can no longer afford {p.name}: the bid is off.");
                return;
            }
            var me = League.Mine;
            me.gold += b.fee; League.T(b.team).gold -= b.fee;
            me.roster.Remove(p.id);
            p.teamIdx = -1;
            Complete(p, b.team, Ask(p, b.team), true, 0, null);
            League.AiSetLineup(b.team);
            S.bids.Remove(b);
            League.Note($"You sell {p.name} to {League.T(b.team).name} for {b.fee} G.");
        }

        /// <summary>Window close: your expiring players who weren't re-signed walk out as free agents.</summary>
        static void ExpireMine()
        {
            var me = League.Mine;
            foreach (var id in me.roster.ToList())
            {
                var p = League.P(id);
                if (!p.expiring) continue;
                p.expiring = false;
                League.Release(S.myTeam, p);
                League.Note($"{p.name} leaves as a free agent.");
            }
        }

        // ================================================================ THE WINDOW
        /// <summary>Opens the window: fresh demands for everyone, the board topped up.</summary>
        public static void Open(System.Random r)
        {
            S.phase = 3; S.windowWeek = 1;
            foreach (var p in S.players) if (!p.retired) Prepare(p, r);
            League.Note($"The transfer window is open ({WindowWeeks} weeks).");
        }

        /// <summary>One window week of AI business: clubs sign free agents and buy players from each other.</summary>
        public static void AiWeek(System.Random r)
        {
            var fas = S.players.Where(p => p.teamIdx < 0 && !p.retired).ToList();
            for (int t = 0; t < S.teams.Count; t++)
            {
                if (t == S.myTeam) continue;
                var team = League.T(t);
                // free agents: fill a hole or upgrade a starter
                PlayerData pick = null; float best = 4f;
                foreach (var fa in fas)
                {
                    if (fa.teamIdx >= 0 || !Business.Affordable(t, 0, Ask(fa, t))) continue;
                    var cur = team.roster.Count > fa.position ? League.P(team.roster[fa.position]) : null;
                    float gain = cur == null ? 99f : League.SlotValue(fa, fa.position) - League.SlotValue(cur, fa.position);
                    if (team.roster.Count < League.TeamSize + 1 && cur == null) gain += 10f;
                    if (gain > best) { best = gain; pick = fa; }
                }
                if (pick != null && team.roster.Count < League.RosterMax && r.NextDouble() < 0.6)
                {
                    Complete(pick, t, Ask(pick, t), true, 0, null);
                    League.AiSetLineup(t);
                    if (team.region == League.MyRegion) League.Note($"{team.tag} sign free agent {pick.name}.");
                }
            }
            // bids for your players (not the ones you've blocked): clubs that need the position, more for players who want out
            var me = League.Mine;
            foreach (var id in me.roster)
            {
                var p = League.P(id);
                if (p.blocked || S.bids.Any(x => x.player == p.id)) continue;
                if (r.NextDouble() > (p.wantsOut ? 0.6 : 0.12)) continue;
                var buyer = Enumerable.Range(0, S.teams.Count).Where(t => t != S.myTeam && League.T(t).roster.Count < League.RosterMax
                        && League.T(t).roster.Count > p.position && League.SlotValue(p, p.position) - League.SlotValue(League.P(League.T(t).roster[p.position]), p.position) > 2f
                        && Business.Affordable(t, MinFee(p), Ask(p, t)))
                    .OrderBy(_ => r.Next()).DefaultIfEmpty(-1).First();
                if (buyer < 0) continue;
                int fee = Mathf.RoundToInt(MinFee(p) * (0.85f + (float)r.NextDouble() * 0.35f) / 10f) * 10;
                S.bids.Add(new Bid { player = p.id, team = buyer, fee = fee });
                League.Note($"{League.T(buyer).name} bid {fee} G for {p.name}.");
            }

            // club-to-club: a bigger org buys a clearly better player from a smaller one
            for (int k = 0; k < 8; k++)
            {
                int buyer = r.Next(S.teams.Count);
                if (buyer == S.myTeam) continue;
                var bt = League.T(buyer);
                if (bt.roster.Count >= League.RosterMax) continue;
                var target = S.players.Where(p => p.teamIdx >= 0 && p.teamIdx != buyer && p.teamIdx != S.myTeam && !p.blocked
                        && League.T(p.teamIdx).org.tier < bt.org.tier && (p.teamIdx == buyer || League.T(p.teamIdx).region == bt.region || r.NextDouble() < 0.15))
                    .Select(p => new { p, gain = League.SlotValue(p, p.position) - League.SlotValue(League.P(bt.roster[p.position]), p.position) })
                    .Where(x => x.gain > 5f && Business.Affordable(buyer, MinFee(x.p), Ask(x.p, buyer)))
                    .OrderByDescending(x => x.gain).FirstOrDefault();
                if (target == null) continue;
                var tp = target.p; int from = tp.teamIdx; int fee = MinFee(tp);
                Complete(tp, buyer, Ask(tp, buyer), true, fee, null);
                League.AiSetLineup(buyer);
                if (bt.region == League.MyRegion || League.T(from).region == League.MyRegion)
                    League.Note($"{bt.tag} buy {tp.name} from {League.T(from).tag} for {fee} G.");
            }
        }

        /// <summary>Next window week (AI moves), or the season starts once the window is over.</summary>
        public static void NextWeek(System.Random r)
        {
            AiWeek(r);
            Streaming.Week(true);   // off-season: everyone streams, the org gets its cut
            SoloQueue.Week();       // and grinds ranked
            S.windowWeek++;
            if (S.windowWeek > WindowWeeks) Close(r);
        }

        public static void Close(System.Random r)
        {
            while (S.windowWeek <= WindowWeeks) { AiWeek(r); Streaming.Week(true); S.windowWeek++; }
            ExpireMine();
            S.bids.Clear();
            League.FillAllRosters();
            S.phase = 0;
            League.Note($"The window closes. Season {S.season} begins.");
            Objectives.EnsureSeason();
        }
    }
}
