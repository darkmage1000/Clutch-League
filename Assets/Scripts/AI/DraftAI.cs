using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ClutchLeague
{
    /// <summary>One step of a draft: who acts and whether it is a ban or a pick.</summary>
    public struct DraftStep { public int side; public bool ban; }

    public class DraftState
    {
        // bans B R B R B R, then picks B R R B B R R B B R
        public static readonly DraftStep[] Order =
        {
            new DraftStep { side = 0, ban = true }, new DraftStep { side = 1, ban = true },
            new DraftStep { side = 0, ban = true }, new DraftStep { side = 1, ban = true },
            new DraftStep { side = 0, ban = true }, new DraftStep { side = 1, ban = true },
            new DraftStep { side = 0 }, new DraftStep { side = 1 }, new DraftStep { side = 1 },
            new DraftStep { side = 0 }, new DraftStep { side = 0 }, new DraftStep { side = 1 },
            new DraftStep { side = 1 }, new DraftStep { side = 0 }, new DraftStep { side = 0 },
            new DraftStep { side = 1 },
        };

        public List<int>[] picks = { new List<int>(), new List<int>() };
        // pickSlot = the role each pick was MEANT for (the coach's plan); holder = the player who has it. Picks land
        // on players top to bottom in pick order (first pick to top, second to jungle...), like a lobby, so after
        // the draft each team swaps its champions to the right players - a team can take a contested champion
        // early for a role lower down and swap it across
        public List<int>[] pickSlot = { new List<int>(), new List<int>() };
        public List<int>[] holder = { new List<int>(), new List<int>() };
        public static bool InOrder = true;     // tests: false = picks go straight to their role (no swaps needed)
        public List<int>[] bans = { new List<int>(), new List<int>() };
        public List<PlayerData>[] players;     // starters in slot order: top, jungle, mid, bot, support
        public CoachData[] coaches;
        public float[] metaRead = { 0.6f, 0.6f };      // how well each side's staff reads the meta (0..1)
        public HashSet<int>[] locked = { new HashSet<int>(), new HashSet<int>() };   // fearless: champions this side can't pick
        public int step;

        /// <summary>
        /// How strong each side's staff thinks each champion is (2026-11-27, user: "coaches should draft based on ban &
        /// pick, accounting for their research and game plan knowledge, to build a good meta comp"): 1 + the coach's
        /// tier read (ChampTiers.ReadFor: as right as their research) x DraftAI.MetaZW x how much their ban & pick
        /// acts on it (MetaActLo..MetaActHi).
        /// </summary>
        public float Meta(int side, int c)
        {
            if (metaTab[side] == null || metaTab[side].Length != Champions.Count)
            {
                var z = ChampTiers.ReadFor(coaches[side]);
                float act = Mathf.Lerp(DraftAI.MetaActLo, DraftAI.MetaActHi, Mathf.InverseLerp(30, 99, coaches[side] != null ? coaches[side].banPick : 30));
                metaTab[side] = new float[Champions.Count];
                for (int i = 0; i < metaTab[side].Length; i++) metaTab[side][i] = Mathf.Max(0.7f, 1f + z[i] * DraftAI.MetaZW * act);
            }
            return metaTab[side][c];
        }
        readonly float[][] metaTab = new float[2][];

        public bool Done => step >= Order.Length;
        public DraftStep Current => Order[step];

        public DraftState(List<PlayerData> blue, List<PlayerData> red, CoachData cb, CoachData cr)
        {
            players = new[] { blue, red };
            coaches = new[] { cb, cr };
        }

        public bool Taken(int c) => picks[0].Contains(c) || picks[1].Contains(c) || bans[0].Contains(c) || bans[1].Contains(c);

        /// <summary>Can this side pick (or, for the other side, would banning it matter)?</summary>
        public bool Usable(int c, int side) => !Taken(c) && !locked[side].Contains(c);

        /// <summary>Fearless with a thin pool: skip a ban so both teams can still field five.</summary>
        public bool ShouldPassBan()
        {
            int need = 10 - picks[0].Count - picks[1].Count;
            int u0 = 0, u1 = 0;
            for (int c = 0; c < Champions.Count; c++) { if (Usable(c, 0)) u0++; if (Usable(c, 1)) u1++; }
            return u0 <= need || u1 <= need;
        }

        /// <summary>
        /// Fearless rules for game N of a series, from the champions each team played in the earlier games
        /// (oldest first). Fearless: a team can't replay its own champions. Hardcore: nobody can pick anything
        /// either team played. If the pool would get too small to draft (long series, few champions), the oldest
        /// game's locks are lifted first.
        /// </summary>
        public void ApplyFearless(int mode, List<int[]> gamesSide0, List<int[]> gamesSide1)
        {
            if (mode == 0) return;
            for (int from = 0; from <= gamesSide0.Count; from++)
            {
                locked[0].Clear(); locked[1].Clear();
                for (int g = from; g < gamesSide0.Count; g++)
                {
                    foreach (var c in gamesSide0[g]) { locked[0].Add(c); if (mode == 2) locked[1].Add(c); }
                    foreach (var c in gamesSide1[g]) { locked[1].Add(c); if (mode == 2) locked[0].Add(c); }
                }
                // each side needs its five picks plus room for both teams' bans and the other side's picks
                if (Champions.Count - locked[0].Count >= 10 && Champions.Count - locked[1].Count >= 10) return;
            }
        }

        public List<int> OpenSlots(int side) => Enumerable.Range(0, League.TeamSize).Where(sl => !pickSlot[side].Contains(sl)).ToList();

        public void Apply(int c, int slot = -1)
        {
            var st = Current;
            if (st.ban) { if (c >= 0) bans[st.side].Add(c); }
            else
            {
                var open = OpenSlots(st.side);
                if (slot < 0 || !open.Contains(slot)) slot = BestSlot(st.side, c);
                picks[st.side].Add(c);
                pickSlot[st.side].Add(slot);
                holder[st.side].Add(InOrder ? holder[st.side].Count : slot);
            }
            step++;
        }

        /// <summary>The open position this champion fits best (the player there plays it best).</summary>
        public int BestSlot(int side, int c)
        {
            var open = OpenSlots(side);
            var def = Champions.Get(c);
            var fits = open.Where(def.Plays).ToList();
            if (fits.Count == 0) fits = open;
            return fits.OrderByDescending(sl => DraftAI.Strength(players[side][sl], c, sl)).First();
        }

        public int[] AllBans() => bans[0].Concat(bans[1]).ToArray();

        public bool[] swapped = new bool[2];   // the side's post-draft swaps have been made (AI) or offered (you)

        /// <summary>After the draft: two players on a side trade champions (role swaps).</summary>
        public void Swap(int side, int slotA, int slotB)
        {
            if (slotA == slotB) return;
            int ia = holder[side].IndexOf(slotA), ib = holder[side].IndexOf(slotB);
            if (ia < 0 || ib < 0) return;
            holder[side][ia] = slotB; holder[side][ib] = slotA;
        }

        /// <summary>Champion for each lineup slot, in slot order.</summary>
        public int[] Lineup(int side)
        {
            var r = new int[League.TeamSize];
            for (int i = 0; i < r.Length; i++) r[i] = -1;
            for (int i = 0; i < picks[side].Count; i++) r[holder[side][i]] = picks[side][i];
            return r;
        }
    }

    public struct Suggestion { public int champ, slot; public float score; public string why; }

    /// <summary>
    /// Coach brains. Every coach drafts properly: each pick fills a lane position for the player in it, using that
    /// player's champion pool; plus comp structure, synergy, counters to what the enemy shows, the league meta,
    /// scarce positions (take a bot laner before the marksmen run out) and denying the enemy's comfort picks.
    /// Better coaches weigh denial and counters more and make fewer small misreads; no coach makes nonsense picks.
    /// </summary>
    public static class DraftAI
    {
        /// <summary>The player's level in a slot, from that role's stats.</summary>
        public static float Skill(PlayerData p, int slot) => p.RoleOverall(slot) / 100f;

        public static float Strength(PlayerData p, int c, int slot, float metaRead = 1f) =>
            MetaSeen(c, metaRead) * (0.55f + 0.45f * p.mastery[c] / 100f) * (0.5f + 0.5f * Skill(p, slot));

        /// <summary>The same, with the draft side's own read of the meta (DraftState.Meta).</summary>
        public static float Strength(DraftState d, int side, PlayerData p, int c, int slot) =>
            (CoachMeta ? d.Meta(side, c) : MetaSeen(c, d.metaRead[side])) * (0.55f + 0.45f * p.mastery[c] / 100f) * (0.5f + 0.5f * Skill(p, slot));
        public static bool CoachMeta = true;
        public static float MetaZW = 0.025f, MetaActLo = 0.4f, MetaActHi = 1.2f, CompLo = 0.7f, CompHi = 1.3f;

        /// <summary>Champion strength as the staff read it: good analysts see the real meta, poor ones barely notice it.</summary>
        public static float MetaSeen(int c, float read) => 1f + (League.MetaPower(c) - 1f) * Mathf.Lerp(0.15f, 1.1f, read);

        /// <summary>How well a champion suits a strategy (the head coach's draft lean).</summary>
        public static float StratFit(ChampDef d, int strat, int slot)
        {
            switch ((Strat)strat)
            {
                case ClutchLeague.Strat.SplitPush: return slot == 0 && (d.role == Role.Fighter || d.Has(Tag.Mobile)) ? 1f : d.Has(Tag.Mobile) ? 0.3f : 0f;
                case ClutchLeague.Strat.ObjectiveRush: return (d.Has(Tag.Burst) ? 0.5f : 0f) + (slot == 1 && d.Has(Tag.Engage) ? 0.5f : 0f) + (d.role == Role.Marksman ? 0.3f : 0f);
                case ClutchLeague.Strat.Teamfight: return (d.Has(Tag.AoE) ? 0.6f : 0f) + (d.Has(Tag.Engage) ? 0.4f : 0f);
                case ClutchLeague.Strat.Scale: return (d.Has(Tag.Hypercarry) ? 1f : 0f) + (d.Has(Tag.Sustain) ? 0.3f : 0f) + (d.Has(Tag.Peel) ? 0.3f : 0f) + (d.curve == Curve.Late ? 0.6f : d.curve == Curve.Early ? -0.3f : 0f);
                case ClutchLeague.Strat.EarlyGroup: return (d.Has(Tag.Dive) ? 0.5f : 0f) + (d.Has(Tag.Engage) ? 0.3f : 0f) + (d.Has(Tag.Poke) ? 0.3f : 0f) + (d.curve == Curve.Early ? 0.6f : d.curve == Curve.Late ? -0.3f : 0f);
                case ClutchLeague.Strat.Picks: return (d.Has(Tag.Burst) ? 0.5f : 0f) + (d.Has(Tag.Control) ? 0.4f : 0f) + (d.Has(Tag.Mobile) ? 0.3f : 0f) + (d.role == Role.Assassin ? 0.3f : 0f);
            }
            return 0f;
        }

        // ---------------------------------------------------------------- composition
        static float Structure(List<int> picks, int slotsLeft)
        {
            var defs = picks.Select(Champions.Get).ToList();
            float sc = 0;
            bool front = defs.Any(d => d.Has(Tag.Frontline));
            int carries = defs.Count(d => d.role == Role.Marksman || d.role == Role.Mage || d.role == Role.Assassin);
            int engage = defs.Count(d => d.Has(Tag.Engage));
            int squish = defs.Count(d => !d.Has(Tag.Frontline));
            if (!front) sc -= slotsLeft == 0 ? 0.25f : 0.04f;
            if (carries == 0) sc -= slotsLeft == 0 ? 0.4f : 0.05f;
            if (engage == 0 && slotsLeft == 0) sc -= 0.08f;
            if (squish >= 5) sc -= 0.15f;
            if (defs.Count(d => d.Has(Tag.Frontline)) >= 4) sc -= 0.2f;
            return sc;
        }

        static float Synergy(List<int> picks)
        {
            var d = picks.Select(Champions.Get).ToList();
            float sc = 0;
            bool H(Tag t) => d.Any(x => x.Has(t));
            int C(Tag t) => d.Count(x => x.Has(t));
            if (H(Tag.Engage) && C(Tag.AoE) > (d.Any(x => x.Has(Tag.Engage) && x.Has(Tag.AoE)) ? 1 : 0)) sc += 0.08f;
            if (H(Tag.Peel) && H(Tag.Hypercarry)) sc += 0.12f;
            if (C(Tag.Dive) >= 2) sc += 0.05f;
            if (H(Tag.Control) && H(Tag.Burst)) sc += 0.06f;
            if (H(Tag.Sustain) && H(Tag.Frontline)) sc += 0.04f;
            if (C(Tag.Poke) >= 2) sc += 0.04f;
            return sc;
        }

        static float Counter(List<int> a, List<int> b)
        {
            if (a.Count == 0 || b.Count == 0) return 0;
            var A = a.Select(Champions.Get).ToList();
            var B = b.Select(Champions.Get).ToList();
            float sc = 0;
            int bBack = B.Count(x => x.Has(Tag.Backline));
            int bPeel = B.Count(x => x.Has(Tag.Peel));
            int bDive = B.Count(x => x.Has(Tag.Dive));
            int bMobile = B.Count(x => x.Has(Tag.Mobile));
            bool bEngage = B.Any(x => x.Has(Tag.Engage));
            bool bSustain = B.Any(x => x.Has(Tag.Sustain));
            int bPoke = B.Count(x => x.Has(Tag.Poke));
            foreach (var x in A)
            {
                if (x.Has(Tag.Dive)) sc += 0.05f * bBack - 0.05f * bPeel;
                if (x.Has(Tag.Peel)) sc += 0.06f * bDive;
                if (x.Has(Tag.Poke)) sc += (bEngage ? -0.03f : 0.05f) - (bSustain ? 0.03f : 0f);
                if (x.Has(Tag.Engage)) sc += 0.03f * bPoke + 0.02f * bBack;
                if (x.Has(Tag.Control)) sc += 0.04f * bMobile;
                if (x.Has(Tag.Sustain)) sc += 0.04f * bPoke;
            }
            return sc;
        }

        /// <summary>How much champion `c` beats `e` one on one (their tags against each other, both ways).</summary>
        static float Edge(int c, int e) => Counter(new List<int> { c }, new List<int> { e }) - Counter(new List<int> { e }, new List<int> { c });

        /// <summary>
        /// Their champions in the lane this position plays against (2026-11-24, user: the counter suggestion should be
        /// for "their direct opponent or any they counter, not just their first pick"): the same position, and bot
        /// and support face both of theirs. From the positions their picks were drafted for.
        /// </summary>
        static List<int> LaneFoes(DraftState d, int side, int slot)
        {
            var r = new List<int>();
            var ps = d.picks[1 - side]; var sl = d.pickSlot[1 - side];
            for (int i = 0; i < ps.Count && i < sl.Count; i++)
                if (sl[i] == slot || ((slot == 3 || slot == 4) && (sl[i] == 3 || sl[i] == 4))) r.Add(ps[i]);
            return r;
        }

        /// <summary>Where this position meets its opponent, for suggestion text.</summary>
        static string Matchup(int slot) => slot == 1 ? "in the jungle" : slot == 3 || slot == 4 ? "in bot lane" : slot == 0 ? "in top lane" : "in mid lane";

        /// <summary>How much more a lane counter weighs than beating someone elsewhere on their team.</summary>
        public const float LaneCounterW = 1.5f;

        /// <summary>How many champions are still free for a position (scarce positions get filled earlier).</summary>
        static int PoolLeft(DraftState d, int slot, int side) => Champions.All.Count(c => c.Plays(slot) && d.Usable(c.index, side));

        // ---------------------------------------------------------------- the decision
        public static List<Suggestion> Rank(DraftState d, int side, int limit = 3, bool explain = true)
        {
            var st = d.Current;
            var me = d.players[side]; var them = d.players[1 - side];
            var myPicks = d.picks[side]; var theirPicks = d.picks[1 - side];
            var myOpen = d.OpenSlots(side); var theirOpen = d.OpenSlots(1 - side);
            int mySlots = myOpen.Count - (st.ban ? 0 : 1);
            float iq = Mathf.Clamp01((d.coaches[side].draft - 40f) / 59f);
            float mr = d.metaRead[side];
            int strat = d.coaches[side].strat;
            float stratW = Mathf.Lerp(0.02f, 0.08f, Mathf.Clamp01((d.coaches[side].strategy - 40f) / 59f));
            float denyW = Mathf.Lerp(0.3f, 0.65f, iq);
            float counterW = Mathf.Lerp(0.6f, 1.2f, iq);
            float compW = Mathf.Lerp(CompLo, CompHi, Mathf.Clamp01((d.coaches[side].strategy - 40f) / 59f));

            var list = new List<Suggestion>();
            for (int c = 0; c < Champions.Count; c++)
            {
                if (d.Taken(c)) continue;
                if (st.ban ? d.locked[1 - side].Contains(c) : d.locked[side].Contains(c)) continue;   // fearless
                var def = Champions.Get(c);
                if (st.ban)
                {
                    // ban what THEY would be best on in a position they still need; spare what we want ourselves
                    var theirSlots = theirOpen.Where(def.Plays).ToList();
                    if (theirSlots.Count == 0) continue;
                    // their strength as WE read the meta (our staff's view, not theirs)
                    int bestSl = theirSlots.OrderByDescending(sl => Strength(d, side, them[sl], c, sl)).First();
                    float theirs = Strength(d, side, them[bestSl], c, bestSl);
                    float ours = myOpen.Where(def.Plays).Select(sl => Strength(d, side, me[sl], c, sl)).DefaultIfEmpty(0).Max();
                    float counter = Counter(new List<int> { c }, myPicks) * counterW;
                    float sc = theirs + counter - ours * 0.55f + ((CoachMeta ? d.Meta(side, c) : MetaSeen(c, mr)) - 1f);
                    string why = "";
                    if (explain)
                    {
                        var star = them[bestSl];
                        why = star.mastery[c] >= 75 ? $"{star.name}'s comfort pick ({Champions.SlotName[bestSl]}, {star.mastery[c]})"
                            : League.MetaPower(c) > 1.04f ? "Strong in the current meta" : ours > theirs ? "Low risk ban" : "Takes a tool away from them";
                    }
                    sc += Gauss(c, d.step, side) * Mathf.Lerp(0.05f, 0.008f, iq);
                    list.Add(new Suggestion { champ = c, slot = -1, score = sc, why = why });
                    continue;
                }

                var slots = myOpen.Where(def.Plays).ToList();
                bool offRole = slots.Count == 0;
                if (offRole) slots = myOpen;
                var with = new List<int>(myPicks) { c };
                float structure = Structure(with, mySlots) - Structure(myPicks, mySlots + 1);
                float syn = Synergy(with) - Synergy(myPicks);
                float counter2 = (Counter(with, theirPicks) - Counter(myPicks, theirPicks)) * counterW;
                float exposed = (Counter(theirPicks, with) - Counter(theirPicks, myPicks)) * counterW;
                var theirFits = theirOpen.Where(def.Plays).ToList();
                float deny = theirFits.Count > 0 ? Mathf.Max(0, theirFits.Max(sl => Strength(d, side, them[sl], c, sl)) - 0.62f) * denyW : 0;
                foreach (var sl in slots)
                {
                    float fit = Strength(d, side, me[sl], c, sl) - (offRole ? 0.35f : 0f) + StratFit(def, strat, sl) * stratW;
                    // scarce positions: grab a champion for them while there are still good ones
                    int left = PoolLeft(d, sl, side);
                    float scarce = left <= 3 ? 0.12f : left <= 5 ? 0.05f : 0f;
                    // the lane matchup: beating (or losing to) the champion this player will face in lane counts extra
                    float lane = 0;
                    foreach (var e in LaneFoes(d, side, sl)) lane += Edge(c, e) * counterW * LaneCounterW;
                    // game plan knowledge: how much the comp's shape and synergy count
                    float sc = fit + (structure + syn) * compW + counter2 - exposed + deny + scarce + lane;
                    sc += Gauss(c * 7 + sl, d.step, side) * Mathf.Lerp(0.05f, 0.008f, iq);
                    string why = explain ? Explain(d, side, c, sl, fit, structure, syn, counter2 + Mathf.Max(0, lane), exposed + Mathf.Max(0, -lane), deny, scarce) : "";
                    list.Add(new Suggestion { champ = c, slot = sl, score = sc, why = why });
                }
            }
            // one entry per champion (its best position), best first
            return list.GroupBy(x => x.champ).Select(g => g.OrderByDescending(x => x.score).First())
                       .OrderByDescending(x => x.score).Take(limit).ToList();
        }

        static float Gauss(int c, int step, int side)
        {
            var r = new System.Random(c * 7919 + step * 104729 + side * 31 + (League.S != null ? League.S.week * 13 + League.S.season * 1009 : 0));
            double u1 = 1.0 - r.NextDouble(), u2 = r.NextDouble();
            return (float)(System.Math.Sqrt(-2 * System.Math.Log(u1)) * System.Math.Cos(2 * System.Math.PI * u2));
        }

        static string Explain(DraftState d, int side, int c, int slot, float fit, float structure, float syn, float counter, float exposed, float deny, float scarce)
        {
            var p = d.players[side][slot];
            string pos = Champions.SlotName[slot];
            var parts = new List<(float, string)>();
            int m = p.mastery[c];
            parts.Add((fit * 1.4f, m >= 70 ? $"{pos}: {p.name} plays it well ({m})" : m >= 50 ? $"{pos}: {p.name} can play it ({m})" : $"{pos}: off-pool for {p.name} ({m})"));
            if (structure > 0.03f) parts.Add((structure, Champions.Get(c).Has(Tag.Frontline) ? "Gives you a frontline" : "Rounds out the comp"));
            if (syn > 0.03f) parts.Add((syn, "Synergy with your picks"));
            // name a champion only if this player will actually face it (2026-11-27, user: "if the suggestion is for my top
            // laner why is it telling me it counters the jungler"): top / mid their laner, jungle their jungler, bot and
            // support their bot duo. Beating someone elsewhere on their team is "Good into their team", unnamed.
            var foes = LaneFoes(d, side, slot);
            int best = -1; float bv = 0.02f;
            foreach (var e in foes) { float v = Edge(c, e) * LaneCounterW; if (v > bv) { bv = v; best = e; } }
            if (best >= 0) parts.Add((bv + 0.03f, $"Beats {Champions.Get(best).name} {Matchup(slot)}"));
            else if (counter > 0.03f) parts.Add((counter, "Good into their team"));
            if (deny > 0.06f)
            {
                var them = d.players[1 - side].OrderByDescending(x => x.mastery[c]).First();
                parts.Add((deny, $"Denies {them.name} ({them.mastery[c]})"));
            }
            if (scarce > 0) parts.Add((scarce + 0.02f, $"Few {pos} picks left"));
            if (exposed > 0.05f)
            {
                int worst = -1; float wv = 0.02f;
                foreach (var e in foes) { float v = Edge(e, c) * LaneCounterW; if (v > wv) { wv = v; worst = e; } }
                parts.Add((-exposed, worst >= 0 ? $"Loses to {Champions.Get(worst).name} {Matchup(slot)}" : "Risky into their team"));
            }
            if (League.MetaPower(c) > 1.04f) parts.Add((0.05f, "Meta pick"));
            return string.Join(" · ", parts.OrderByDescending(x => x.Item1).Take(2).Select(x => x.Item2));
        }

        /// <summary>How good a champion is in a slot for that side's player there (off-position costs a lot).</summary>
        public static float SlotValue(DraftState d, int side, int c, int slot) =>
            Strength(d, side, d.players[side][slot], c, slot) - (Champions.Get(c).Plays(slot) ? 0f : 0.35f);

        /// <summary>The best single swap of two players' champions and what it gains (0 = none worth making).</summary>
        public static float BestSwap(DraftState d, int side, out int a, out int b)
        {
            a = b = -1; float best = 0.015f;
            var l = d.Lineup(side);
            for (int i = 0; i < l.Length; i++)
                for (int j = i + 1; j < l.Length; j++)
                {
                    if (l[i] < 0 || l[j] < 0) continue;
                    float gain = SlotValue(d, side, l[j], i) + SlotValue(d, side, l[i], j) - SlotValue(d, side, l[i], i) - SlotValue(d, side, l[j], j);
                    if (gain > best) { best = gain; a = i; b = j; }
                }
            return a < 0 ? 0f : best;
        }

        /// <summary>
        /// The best way to hand the five champions to the five players (all 120 ways tried), as player slot for each
        /// pick in pick order.
        /// </summary>
        public static int[] BestAssignment(DraftState d, int side)
        {
            var pk = d.picks[side];
            int n = pk.Count;
            var perm = Enumerable.Range(0, n).ToArray();
            int[] best = (int[])perm.Clone(); float bv = float.MinValue;
            void Go(int k)
            {
                if (k == n)
                {
                    float v = 0;
                    for (int i = 0; i < n; i++) v += SlotValue(d, side, pk[i], perm[i]);
                    if (v > bv + 1e-5f) { bv = v; best = (int[])perm.Clone(); }
                    return;
                }
                for (int i = k; i < n; i++)
                {
                    (perm[k], perm[i]) = (perm[i], perm[k]);
                    Go(k + 1);
                    (perm[k], perm[i]) = (perm[i], perm[k]);
                }
            }
            Go(0);
            return best;
        }

        /// <summary>Hands each champion to the player it suits best (the swap phase done for you).</summary>
        public static void SortLineup(DraftState d, int side)
        {
            var a = BestAssignment(d, side);
            for (int i = 0; i < a.Length; i++) d.holder[side][i] = a[i];
        }

        /// <summary>A coach's swaps once the draft is done: every champion to the player it was picked for (or better).</summary>
        public static void FinalSwaps(DraftState d, int side)
        {
            if (d.swapped[side]) return;
            d.swapped[side] = true;
            SortLineup(d, side);
        }

        public static Suggestion Choose(DraftState d)
        {
            if (d.Current.ban && d.ShouldPassBan()) return new Suggestion { champ = -1, slot = -1 };
            var r = Rank(d, d.Current.side, 1, false);
            if (r.Count > 0) return r[0];
            int c = Enumerable.Range(0, Champions.Count).Where(x => d.Usable(x, d.Current.side)).DefaultIfEmpty(Enumerable.Range(0, Champions.Count).First(x => !d.Taken(x))).First();
            return new Suggestion { champ = c, slot = -1 };
        }

        public static void Step(DraftState d)
        {
            var sg = Choose(d);
            d.Apply(sg.champ, sg.slot);
        }

        /// <summary>Plays a whole draft between two coaches (league games, tests).</summary>
        public static DraftState AutoDraft(List<PlayerData> blue, List<PlayerData> red, CoachData cb, CoachData cr, float readB = 0.6f, float readR = 0.6f, System.Action<DraftState> setup = null)
        {
            var d = new DraftState(blue, red, cb, cr);
            d.metaRead[0] = readB; d.metaRead[1] = readR;
            setup?.Invoke(d);
            while (!d.Done) Step(d);
            FinalSwaps(d, 0); FinalSwaps(d, 1);
            return d;
        }
    }
}
