using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace ClutchLeague.EditorTools
{
    /// <summary>
    /// The role targets agreed on 2026-11-25 and one run that checks all of them. Per slot: damage share, gold,
    /// kill participation, deaths; kills before 14:00 by place; the jungler's participation spread game to game.
    /// Real teams of the loaded save when region >= 0 (drafted like league games), else even teams at `level`.
    /// Targets: damage TOP 18-20 / JG 16-18 / MID 23-25 / BOT 26-28 / SUP 10-13 %; gold BOT highest, MID high,
    /// SUP lowest; KP TOP 40-45 / JG 55-65 (+-10) / MID 50-55 / BOT 55-60 / SUP 60-65 %; early kills top lane
    /// 18-20, river + jungle 25-30, mid 22-25, bot 22-25 %.
    /// </summary>
    public static class RoleTargets
    {
        /// <summary>Comebacks (2026-11-25): how often the team behind on gold at 10:00 (by 1000+ / 2500+) still won,
        /// game length, kills, towers, and the gold teams got from towers in the first 14 minutes.</summary>
        /// <summary>
        /// Scared laners (2026-11-27, user: "retreat, farm, retreat, farm, fast swaps for a long time in lane when they
        /// aren't even getting ganked or harassed"). Plays the first 12 minutes of n games. For top, mid, bot (and support)
        /// from 1:30 to 12:00: share of laning time spent in Retreat, how much of that at 60%+ health with no enemy champion
        /// hit in the last 3 s, retreats started per 10 minutes by reason (low / danger / outnumbered / walk-home) and how
        /// many of those had no champion hit, the average retreat length, and cs at 10:00.
        /// </summary>
        public static string Retreats(int n = 8, int seed = 5200)
        {
            var t = typeof(AiTest); var fl = BindingFlags.NonPublic | BindingFlags.Static;
            var team = t.GetMethod("Team", fl); var rc = t.GetMethod("RandomComp", fl);
            var rng = new System.Random(seed);
            System.Array.Clear(Brain.RetreatWhy, 0, Brain.RetreatWhy.Length); System.Array.Clear(Brain.RetreatNoHit, 0, Brain.RetreatNoHit.Length);
            var laneT = new float[5]; var retT = new float[5]; var calmT = new float[5]; var stints = new int[5]; var cs10 = new float[5];
            for (int g = 0; g < n; g++)
            {
                var sim = new MatchSim(new[] { (List<PlayerData>)team.Invoke(null, new object[] { 78 }), (List<PlayerData>)team.Invoke(null, new object[] { 78 }) },
                    new[] { (int[])rc.Invoke(null, new object[] { rng }), (int[])rc.Invoke(null, new object[] { rng }) }, seed + g);
                sim.recordEvents = false;
                var was = new Mode[10];
                bool snap = false;
                while (!sim.over && sim.time < 720f)
                {
                    sim.Step();
                    if (!snap && sim.time >= 600f) { snap = true; foreach (var tm in sim.teams) foreach (var u in tm) cs10[u.slot] += u.cs; }
                    if (sim.time < 90f) continue;
                    foreach (var tm in sim.teams)
                        foreach (var u in tm)
                        {
                            if (!u.alive) continue;
                            var m = u.brain.mode;
                            if (m == Mode.Lane || m == Mode.Retreat) laneT[u.slot] += MatchSim.Dt;
                            if (m == Mode.Retreat)
                            {
                                retT[u.slot] += MatchSim.Dt;
                                bool hit = false;
                                foreach (var e in sim.teams[1 - u.team]) if (sim.time - u.hitBy[e.cid] < 3f) hit = true;
                                if (!hit && u.HpPct >= 0.6f) calmT[u.slot] += MatchSim.Dt;
                                if (was[u.cid] != Mode.Retreat) stints[u.slot]++;
                            }
                            was[u.cid] = m;
                        }
                }
            }
            string[] pos = { "TOP", "JG", "MID", "BOT", "SUP" };
            var sb = new System.Text.StringBuilder();
            float tenMins = n * 2f * (720f - 90f) / 600f;
            sb.AppendLine($"{n} games to 12:00 - per player, 1:30-12:00");
            sb.AppendLine("       retreat%  calm%   per10: low  danger  outnum  walk  (no champ hit)   stint   cs@10");
            for (int k = 0; k < 5; k++)
            {
                if (k == 1) continue;
                int a = Brain.RetreatWhy[k, 0], b = Brain.RetreatWhy[k, 1], c = Brain.RetreatWhy[k, 2] + Brain.RetreatWhy[k, 4], d = Brain.RetreatWhy[k, 3];
                int na = Brain.RetreatNoHit[k, 0], nb = Brain.RetreatNoHit[k, 1], nc = Brain.RetreatNoHit[k, 2], nd = Brain.RetreatNoHit[k, 3];
                sb.AppendLine($"  {pos[k],-4} {100f * retT[k] / Mathf.Max(1f, laneT[k]),6:0}%  {100f * calmT[k] / Mathf.Max(1f, laneT[k]),5:0}%   {a / tenMins,5:0.0} {b / tenMins,6:0.0} {c / tenMins,7:0.0} {d / tenMins,5:0.0}   ({na / tenMins:0.0} / {nb / tenMins:0.0} / {nc / tenMins:0.0} / {nd / tenMins:0.0})   {retT[k] / Mathf.Max(1, stints[k]),4:0.0}s  {cs10[k] / (2f * n),5:0}   outnum by count {Brain.RetreatWhy[k, 2] / tenMins:0.0} / outpowered {Brain.RetreatWhy[k, 4] / tenMins:0.0}");
            }
            return sb.ToString();
        }

        /// <summary>
        /// Where a laner's CS goes (2026-11-27, user: "why are they scared to farm - how did cs stay the same"). Every enemy
        /// minion that dies in a laner's lane in the first 10 minutes: taken by the laner, missed while there (by whom), or
        /// missed while away (dead, going home / in fountain, retreating, fighting, on a call or roaming). Plus how the
        /// laners spend 1:30-10:00 (share of time by mode, dead included).
        /// </summary>
        public static string CsWhere(int n = 8, int seed = 7300, bool mine = false)
        {
            var t = typeof(AiTest); var fl = BindingFlags.NonPublic | BindingFlags.Static;
            var team = t.GetMethod("Team", fl); var rc = t.GetMethod("RandomComp", fl);
            var rng = new System.Random(seed);
            string[] pos = { "TOP", "JG", "MID", "BOT", "SUP" };
            var by = new Dictionary<string, int>[5]; var tot = new int[5];
            var modeT = new Dictionary<string, float>[5]; var allT = new float[5];
            for (int k = 0; k < 5; k++) { by[k] = new Dictionary<string, int>(); modeT[k] = new Dictionary<string, float>(); }
            MatchSim cur = null;
            System.Func<int, int, Unit> lanerOf = (tm, lane) => cur.teams[tm][lane == 0 ? 0 : lane == 1 ? 2 : 3];
            MatchSim.TestKill = (src, dst) =>
            {
                if (dst.kind != Kind.Minion || cur.time > 600f || dst.lane < 0) return;
                var l = lanerOf(1 - dst.team, dst.lane);
                int k = l.slot; tot[k]++;
                string key;
                bool there = l.alive && (l.pos - dst.pos).sqrMagnitude < 12f * 12f;
                if (src == l) key = "TOOK IT";
                else if (there)
                    key = "there, missed: " + (src == null ? "?" : src.kind == Kind.Minion ? "our minion" : src.IsStructure ? "tower" : src.IsChamp ? (src.team == l.team ? (src.slot == 4 ? "our support" : "teammate") : "enemy") : "other")
                        + (l.brain.mode == Mode.Retreat ? " (retreating)" : l.brain.mode == Mode.Fight ? " (fighting)" : "");
                else if (!l.alive) key = "away: dead";
                else if (l.brain.mode == Mode.Recall || Map.InFountain(l.pos, l.team)) key = "away: home / recall";
                else if (l.brain.mode == Mode.Retreat) key = "away: retreating";
                else if (l.brain.mode == Mode.Fight) key = "away: fighting";
                else if (l.brain.mode == Mode.Plan) key = "away: team call";
                else key = "away: " + l.brain.mode.ToString().ToLower();
                by[k][key] = (by[k].TryGetValue(key, out var c) ? c : 0) + 1;
            };
            try
            {
                for (int g = 0; g < n; g++)
                {
                    var sim = ProbeSim(g, seed, rng, mine);
                    sim.recordEvents = false; cur = sim;
                    while (!sim.over && sim.time < 600f)
                    {
                        sim.Step();
                        if (sim.time < 90f) continue;
                        foreach (var tm in sim.teams)
                            foreach (var u in tm)
                            {
                                string m = !u.alive ? "dead" : Map.InFountain(u.pos, u.team) ? "fountain" : u.brain.mode.ToString().ToLower();
                                modeT[u.slot][m] = (modeT[u.slot].TryGetValue(m, out var v) ? v : 0) + MatchSim.Dt;
                                allT[u.slot] += MatchSim.Dt;
                            }
                    }
                }
            }
            finally { MatchSim.TestKill = null; }
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"{n} games, enemy lane minions dying in the first 10:00, per laner");
            foreach (int k in new[] { 0, 2, 3 })
            {
                sb.AppendLine($"{pos[k]} ({tot[k] / (2f * n):0} a player): " + string.Join("  ", by[k].OrderByDescending(x => x.Value).Select(x => $"{x.Key} {100f * x.Value / Mathf.Max(1, tot[k]):0}%")));
                sb.AppendLine("     time: " + string.Join("  ", modeT[k].OrderByDescending(x => x.Value).Select(x => $"{x.Key} {100f * x.Value / Mathf.Max(1f, allT[k]):0}%")));
            }
            return sb.ToString();
        }

        /// <summary>
        /// How laners die before 10:00 (2026-11-27, user: "every touch shouldn't lead to death"). For each death of a top,
        /// mid or bot laner: solo or with help, how long the engagement lasted (from the first enemy champion hit after 6 s
        /// of none), whether they were running at the end, their health when they started running, how far they ran,
        /// and the killer's health.
        /// </summary>
        /// <summary>Game g of a lane probe: even Lv 78 teams with random comps, or (mine = true) your team against the
        /// other first-division teams of your region in turn, drafted by their coaches - what you actually watch.</summary>
        static MatchSim ProbeSim(int g, int seed, System.Random rng, bool mine)
        {
            var t = typeof(AiTest); var fl = BindingFlags.NonPublic | BindingFlags.Static;
            if (mine)
            {
                if (League.S == null) League.Load();
                int a = League.S.myTeam;
                var opp = Enumerable.Range(0, League.S.teams.Count).Where(i => i != a && League.S.teams[i].region == League.S.teams[a].region && League.S.teams[i].div == League.S.teams[a].div).ToList();
                int b = opp[g % opp.Count];
                var pa = League.Starters(a); var pb = League.Starters(b);
                var dr = DraftAI.AutoDraft(pa, pb, League.T(a).coach, League.T(b).coach, League.MetaRead(a), League.MetaRead(b), x => { });
                return new MatchSim(new[] { pa, pb }, new[] { dr.Lineup(0), dr.Lineup(1) }, seed + g);
            }
            var team = t.GetMethod("Team", fl); var rc = t.GetMethod("RandomComp", fl);
            return new MatchSim(new[] { (List<PlayerData>)team.Invoke(null, new object[] { 78 }), (List<PlayerData>)team.Invoke(null, new object[] { 78 }) },
                new[] { (int[])rc.Invoke(null, new object[] { rng }), (int[])rc.Invoke(null, new object[] { rng }) }, seed + g);
        }

        public static string LaneDeaths(int n = 8, int seed = 7300, bool mine = false)
        {
            var t = typeof(AiTest); var fl = BindingFlags.NonPublic | BindingFlags.Static;
            var team = t.GetMethod("Team", fl); var rc = t.GetMethod("RandomComp", fl);
            var rng = new System.Random(seed);
            MatchSim cur = null;
            var engageT = new float[10]; var lastHitT = new float[10]; var runT = new float[10]; var runHp = new float[10]; var runPos = new Vector2[10]; var runEngage = new bool[10];
            int deaths = 0, solo = 0, running = 0, chasedFar = 0; float sumLen = 0, sumRunHp = 0, sumKillerHp = 0, sumRun = 0;
            var lenB = new int[4]; var runHpB = new int[4];
            MatchSim.TestKill = (src, dst) =>
            {
                if (dst.kind != Kind.Champion || cur.time > 600f || !(dst.slot == 0 || dst.slot == 2 || dst.slot == 3)) return;
                int helpers = 0; Unit killer = null; float best = -99;
                foreach (var e in cur.teams[1 - dst.team]) if (cur.time - dst.hitBy[e.cid] < 8f) { helpers++; if (dst.hitBy[e.cid] > best) { best = dst.hitBy[e.cid]; killer = e; } }
                if (killer == null) return;
                deaths++; if (helpers == 1) solo++;
                float len = cur.time - engageT[dst.cid]; sumLen += len;
                lenB[len < 3f ? 0 : len < 6f ? 1 : len < 10f ? 2 : 3]++;
                sumKillerHp += killer.HpPct;
                bool ran = runT[dst.cid] > engageT[dst.cid] - 0.01f && runT[dst.cid] > 0;
                if (ran)
                {
                    running++; sumRunHp += runHp[dst.cid];
                    runHpB[runHp[dst.cid] < 0.25f ? 0 : runHp[dst.cid] < 0.4f ? 1 : runHp[dst.cid] < 0.6f ? 2 : 3]++;
                    float dist = (dst.pos - runPos[dst.cid]).magnitude; sumRun += dist; if (dist > 6f) chasedFar++;
                }
            };
            try
            {
                for (int g = 0; g < n; g++)
                {
                    var sim = ProbeSim(g, seed, rng, mine);
                    sim.recordEvents = false; cur = sim;
                    for (int k = 0; k < 10; k++) { engageT[k] = 0; lastHitT[k] = -99; runT[k] = 0; }
                    var was = new Mode[10];
                    while (!sim.over && sim.time < 600f)
                    {
                        sim.Step();
                        foreach (var tm in sim.teams)
                            foreach (var u in tm)
                            {
                                float last = -99; foreach (var e in sim.teams[1 - u.team]) last = Mathf.Max(last, u.hitBy[e.cid]);
                                if (last > lastHitT[u.cid] + 0.01f) { if (last - lastHitT[u.cid] > 6f) engageT[u.cid] = last; lastHitT[u.cid] = last; }
                                var m = u.brain.mode;
                                if (m == Mode.Retreat && was[u.cid] != Mode.Retreat) { runT[u.cid] = sim.time; runHp[u.cid] = u.HpPct; runPos[u.cid] = u.pos; }
                                was[u.cid] = m;
                            }
                    }
                }
            }
            finally { MatchSim.TestKill = null; }
            float d = Mathf.Max(1, deaths);
            return $"{n} games, laner deaths before 10:00: {deaths / (6f * n):0.00} a laner | solo {100f * solo / d:0}% | engagement {sumLen / d:0.0} s (under 3 s {100f * lenB[0] / d:0}%, 3-6 {100f * lenB[1] / d:0}%, 6-10 {100f * lenB[2] / d:0}%, 10+ {100f * lenB[3] / d:0}%)"
                + $" | died running {100f * running / d:0}% (started running at {100f * sumRunHp / Mathf.Max(1, running):0}% health: <25% {runHpB[0]}, 25-40 {runHpB[1]}, 40-60 {runHpB[2]}, 60+ {runHpB[3]}; ran {sumRun / Mathf.Max(1, running):0.0} m, 6 m+ {100f * chasedFar / Mathf.Max(1, running):0}%) | killer at {100f * sumKillerHp / d:0}%";
        }

        /// <summary>
        /// Objective calls and waves (2026-11-27, user: "mid and bot should not leave massive waves in their lane to go
        /// stand and end up not taking the drake"). Per game to 20:00: drake / Colossus calls, how they ended (we took it /
        /// they took it / dropped), how many enemy minions were on our half of a laner's lane when it walked off to a call
        /// (top, mid, bot), how often that was 4+, and minions that died to our structures' cost (tower health lost to
        /// minions), plus cs at 15:00 per laner.
        /// </summary>
        public static string Calls(int n = 8, int seed = 8100, bool mine = false)
        {
            var rng = new System.Random(seed);
            int calls = 0, took = 0, lost = 0, dropped = 0, leaves = 0, bigLeaves = 0; float leftSum = 0, towerHpLost = 0;
            var cs15 = new float[5];
            MatchSim cur = null;
            var killer = new Dictionary<Unit, int>();
            MatchSim.TestKill = (src, dst) => { if (dst.kind == Kind.Monster) killer[dst] = src != null && src.team < 2 ? src.team : -1; };
            try
            {
                for (int g = 0; g < n; g++)
                {
                    var sim = ProbeSim(g, seed, rng, mine);
                    sim.recordEvents = false; cur = sim; killer.Clear();
                    var callOn = new Unit[2]; var was = new Mode[10]; bool snap = false;
                    var towerHp = new Dictionary<Unit, float>();
                    foreach (var st in sim.structures) towerHp[st] = st.hp;
                    while (!sim.over && sim.time < 1200f)
                    {
                        // tower health lost while no enemy champion is within 10 m (minions)
                        foreach (var st in sim.structures)
                        {
                            if (!st.alive) continue;
                            float before = towerHp[st]; towerHp[st] = st.hp;
                            if (st.hp >= before) continue;
                            bool champ = false; foreach (var e in sim.teams[1 - st.team]) if (e.alive && (e.pos - st.pos).sqrMagnitude < 100f) champ = true;
                            if (!champ) towerHpLost += before - st.hp;
                        }
                        sim.Step();
                        if (!snap && sim.time >= 900f) { snap = true; foreach (var tm in sim.teams) foreach (var u in tm) cs15[u.slot] += u.cs; }
                        for (int tm = 0; tm < 2; tm++)
                        {
                            var c = sim.calls[tm];
                            var tgt = c.plan == Plan.Objective && c.target != null && c.target.camp != null && c.target.camp.def.side == 2 ? c.target : null;
                            if (tgt != callOn[tm])
                            {
                                if (callOn[tm] != null)
                                {
                                    if (killer.TryGetValue(callOn[tm], out int k) && !callOn[tm].alive) { if (k == tm) took++; else if (k == 1 - tm) lost++; else dropped++; }
                                    else dropped++;
                                }
                                if (tgt != null) calls++;
                                callOn[tm] = tgt;
                            }
                        }
                        foreach (var tm in sim.teams)
                            foreach (var u in tm)
                            {
                                var m = u.brain.mode;
                                if (m == Mode.Plan && was[u.cid] == Mode.Lane && (u.slot == 0 || u.slot == 2 || u.slot == 3) && sim.calls[u.team].plan != Plan.Defend)
                                {
                                    int lane = u.slot == 0 ? 0 : u.slot == 2 ? 1 : 2, left = 0;
                                    foreach (var mn in sim.minions)
                                        if (mn.alive && mn.team != u.team && mn.lane == lane && Map.Progress(lane, u.team, mn.pos, out _) < Map.LaneLength[lane] * 0.5f) left++;
                                    leaves++; leftSum += left; if (left >= 4) bigLeaves++;
                                }
                                was[u.cid] = m;
                            }
                    }
                }
            }
            finally { MatchSim.TestKill = null; }
            return $"{n} games to 20:00: drake/Colossus calls {calls / (float)n:0.0} a game - took {100f * took / Mathf.Max(1, calls):0}%, they took {100f * lost / Mathf.Max(1, calls):0}%, dropped {100f * dropped / Mathf.Max(1, calls):0}%"
                + $" | laners walking off to a call {leaves / (float)n:0.0} a game, leaving {leftSum / Mathf.Max(1, leaves):0.0} enemy minions on our half ({100f * bigLeaves / Mathf.Max(1, leaves):0}% left 4+)"
                + $" | tower health lost to minions alone {towerHpLost / n:0} a game | cs@15 top {cs15[0] / (2f * n):0} mid {cs15[2] / (2f * n):0} bot {cs15[3] / (2f * n):0}";
        }

        /// <summary>
        /// Marksman deaths (2026-11-27, user: "ADCs stop chasing the low-health ADC and turn and kill the enemy support who
        /// is over-chasing"). Whole games: how often a marksman dies while hitting someone other than its killer
        /// ("tunnel" deaths), how often its target at death was running away, and the marksman's damage share,
        /// deaths and kills a game.
        /// </summary>
        public static string AdcDeaths(int n = 10, int seed = 9300, bool mine = false)
        {
            var rng = new System.Random(seed);
            int deaths = 0, tunnel = 0, chasing = 0, kills = 0, bySup = 0, supKills = 0, supDeaths = 0; float share = 0;
            MatchSim cur = null;
            MatchSim.TestKill = (src, dst) =>
            {
                if (dst.kind != Kind.Champion || dst.slot != 3) return;
                deaths++;
                Unit killer = null; float best = -99;
                foreach (var e in cur.teams[1 - dst.team]) if (cur.time - dst.hitBy[e.cid] < 8f && dst.hitBy[e.cid] > best) { best = dst.hitBy[e.cid]; killer = e; }
                var tg = dst.brain.target;
                if (tg != null && tg.IsChamp && killer != null && tg != killer && cur.time - dst.hitBy[killer.cid] < 3f) tunnel++;
                if (tg != null && tg.IsChamp && (tg.brain.mode == Mode.Retreat || tg.brain.mode == Mode.Recall)) chasing++;
                if (src != null && src.IsChamp && src.slot == 4) bySup++;
            };
            try
            {
                for (int g = 0; g < n; g++)
                {
                    var sim = ProbeSim(g, seed, rng, mine);
                    sim.recordEvents = false; cur = sim;
                    sim.RunToEnd();
                    float all = 0, adc = 0;
                    foreach (var tm in sim.teams) foreach (var u in tm) { all += u.dmgDealt; if (u.slot == 3) { adc += u.dmgDealt; kills += u.kills; } if (u.slot == 4) { supKills += u.kills; supDeaths += u.deaths; } }
                    share += adc / Mathf.Max(1f, all);
                }
            }
            finally { MatchSim.TestKill = null; }
            return $"{n} games: marksman deaths {deaths / (2f * n):0.0} a game, kills {kills / (2f * n):0.0}, damage share {100f * share / n:0}% | died hitting someone other than the killer {100f * tunnel / Mathf.Max(1, deaths):0}% | died chasing a runner {100f * chasing / Mathf.Max(1, deaths):0}% | last hit by the enemy support {100f * bySup / Mathf.Max(1, deaths):0}% | supports {supKills / (2f * n):0.0} kills / {supDeaths / (2f * n):0.0} deaths a game";
        }

        /// <summary>
        /// Does a better drafting staff win more (2026-11-27, user: "coaches should draft based on ban & pick, accounting
        /// for their research and game plan knowledge, to build a good meta comp")? Equal Lv 78 players on both sides;
        /// one side drafts with a strong staff (ban & pick, research, game plan = hi), the other weak (lo); sides
        /// alternate. Returns the strong staff's win rate. Needs a loaded league (meta win rates).
        /// </summary>
        public static string CoachDraft(int n = 16, int seed = 5600, int hi = 95, int lo = 35)
        {
            if (League.S == null) League.Load();
            var t = typeof(AiTest); var fl = BindingFlags.NonPublic | BindingFlags.Static;
            var team = t.GetMethod("Team", fl);
            int wins = 0;
            for (int g = 0; g < n; g++)
            {
                var strong = new CoachData { name = "Strong" + g % 3, banPick = hi, research = hi, gamePlan = hi, sweetTalk = 50, training = 50, strat = g % 6 };
                var weak = new CoachData { name = "Weak" + g % 3, banPick = lo, research = lo, gamePlan = lo, sweetTalk = 50, training = 50, strat = (g + 3) % 6 };
                var pa = (List<PlayerData>)team.Invoke(null, new object[] { 78 }); var pb = (List<PlayerData>)team.Invoke(null, new object[] { 78 });
                bool sBlue = g % 2 == 0;
                float rs = Mathf.InverseLerp(30, 99, hi), rw = Mathf.InverseLerp(30, 99, lo);
                var d = sBlue ? DraftAI.AutoDraft(pa, pb, strong, weak, rs, rw) : DraftAI.AutoDraft(pa, pb, weak, strong, rw, rs);
                var sim = new MatchSim(new[] { pa, pb }, new[] { d.Lineup(0), d.Lineup(1) }, seed + g);
                sim.recordEvents = false;
                sim.RunToEnd();
                if (sim.winner == (sBlue ? 0 : 1)) wins++;
            }
            return $"strong staff ({hi}) vs weak ({lo}), equal players: {100f * wins / n:0}% ({wins}/{n})";
        }

        public static string Comebacks(int n = 12, int seed = 6600)
        {
            var t = typeof(AiTest); var fl = BindingFlags.NonPublic | BindingFlags.Static;
            var team = t.GetMethod("Team", fl); var rc = t.GetMethod("RandomComp", fl);
            var rng = new System.Random(seed);
            int behind1 = 0, won1 = 0, behind2 = 0, won2 = 0; float mins = 0, kills = 0, towers = 0, towers14 = 0; float plates = 0, bounty = 0, shut = 0;
            for (int g = 0; g < n; g++)
            {
                var sim = new MatchSim(new[] { (List<PlayerData>)team.Invoke(null, new object[] { 78 }), (List<PlayerData>)team.Invoke(null, new object[] { 78 }) },
                    new[] { (int[])rc.Invoke(null, new object[] { rng }), (int[])rc.Invoke(null, new object[] { rng }) }, seed + g);
                sim.recordEvents = false;
                float d10 = 0; bool snap = false, snap14 = false;
                while (!sim.over && sim.time < MatchSim.TimeCap + 1)
                {
                    sim.Step();
                    if (!snap && sim.time >= 600f) { snap = true; d10 = sim.TeamGold(0) - sim.TeamGold(1); }
                    if (!snap14 && sim.time >= 840f) { snap14 = true; towers14 += sim.towersTaken[0] + sim.towersTaken[1]; }
                }
                mins += sim.time / 60f; kills += sim.score[0] + sim.score[1]; towers += sim.towersTaken[0] + sim.towersTaken[1];
                plates += sim.platesTaken[0] + sim.platesTaken[1]; bounty += sim.bountyGold[0] + sim.bountyGold[1]; shut += sim.shutdowns[0] + sim.shutdowns[1];
                if (!snap) continue;
                int behind = d10 < 0 ? 0 : 1;
                if (Mathf.Abs(d10) >= 1000f) { behind1++; if (sim.winner == behind) won1++; }
                if (Mathf.Abs(d10) >= 2500f) { behind2++; if (sim.winner == behind) won2++; }
            }
            return $"{n} games, {mins / n:0.0} min, kills {kills / n:0.0}, towers {towers / n:0.0} ({towers14 / n:0.0} by 14:00) | behind 1000+ at 10:00 came back {(behind1 > 0 ? won1 * 100 / behind1 : 0)}% ({won1}/{behind1}), behind 2500+ {(behind2 > 0 ? won2 * 100 / behind2 : 0)}% ({won2}/{behind2}) | plates {plates / n:0.0}, bounty gold {bounty / n:0}, shutdowns {shut / n:0.0}";
        }

        /// <summary>
        /// How much each lane decides games (2026-11-25, user: "mid still feels like it decides the game, feast and
        /// famine"): for each position, how often the team whose player was ahead at 10:00 (gold) won, how big that
        /// gap was, and before 10:00 who killed that position's players (by the killer's slot) and with how many helpers.
        /// </summary>
        public static string Lanes(int n = 12, int seed = 4100, bool mine = false)
        {
            var t = typeof(AiTest); var fl = BindingFlags.NonPublic | BindingFlags.Static;
            var team = t.GetMethod("Team", fl); var rc = t.GetMethod("RandomComp", fl);
            var rng = new System.Random(seed);
            string[] pos = { "TOP", "JG", "MID", "BOT", "SUP" };
            var aheadWon = new int[5]; var decided = new int[5]; var gap = new float[5];
            var killedBy = new int[5, 6]; var helpers = new float[5]; var earlyDeaths = new int[5];
            MatchSim cur = null;
            MatchSim.TestKill = (src, dst) =>
            {
                if (dst.kind != Kind.Champion || cur.time >= 600f) return;
                earlyDeaths[dst.slot]++;
                int ks = src != null && src.IsChamp ? src.slot : 5;
                killedBy[dst.slot, ks]++;
                int h = 0; foreach (var e in cur.teams[1 - dst.team]) if (e != src && cur.time - dst.hitBy[e.cid] < 8f) h++;
                helpers[dst.slot] += h;
            };
            try
            {
                for (int g = 0; g < n; g++)
                {
                    var sim = ProbeSim(g, seed, rng, mine);
                    sim.recordEvents = false; cur = sim;
                    var at10 = new float[5]; bool snap = false;
                    while (!sim.over && sim.time < MatchSim.TimeCap + 1)
                    {
                        sim.Step();
                        if (!snap && sim.time >= 600f) { snap = true; for (int s = 0; s < 5; s++) at10[s] = sim.teams[0][s].gold - sim.teams[1][s].gold; }
                    }
                    if (!snap) continue;
                    for (int s = 0; s < 5; s++)
                    {
                        if (Mathf.Abs(at10[s]) < 150f) continue;
                        decided[s]++; gap[s] += Mathf.Abs(at10[s]);
                        if ((at10[s] > 0) == (sim.winner == 0)) aheadWon[s]++;
                    }
                }
            }
            finally { MatchSim.TestKill = null; }
            var sb = new StringBuilder($"{n} even games\n");
            for (int s = 0; s < 5; s++)
            {
                string by = string.Join(" ", Enumerable.Range(0, 6).Where(k => killedBy[s, k] > 0).Select(k => $"{(k < 5 ? pos[k] : "other")} {killedBy[s, k]}"));
                sb.AppendLine($"{pos[s]}: ahead at 10 won {(decided[s] > 0 ? aheadWon[s] * 100 / decided[s] : 0)}% (avg gap {(decided[s] > 0 ? gap[s] / decided[s] : 0):0} gold) | deaths before 10: {earlyDeaths[s] / (2f * n):0.0} a player, killed by {by}, helpers per death {(earlyDeaths[s] > 0 ? helpers[s] / earlyDeaths[s] : 0):0.0}");
            }
            return sb.ToString();
        }

        /// <summary>Drakes per game (2026-11-25, user: "rarely more than 2 drakes before the Ancient, then 2-3 Ancients"):
        /// drakes and Ancients taken, games with a soul, when the first soul and first Ancient fell.</summary>
        public static string Drakes(int n = 10, int seed = 4100)
        {
            var t = typeof(AiTest); var fl = BindingFlags.NonPublic | BindingFlags.Static;
            var team = t.GetMethod("Team", fl); var rc = t.GetMethod("RandomComp", fl);
            var rng = new System.Random(seed);
            float drakes = 0, anc = 0, mins = 0, soulT = 0, ancT = 0; int souls = 0, ancGames = 0;
            for (int g = 0; g < n; g++)
            {
                var sim = new MatchSim(new[] { (List<PlayerData>)team.Invoke(null, new object[] { 78 }), (List<PlayerData>)team.Invoke(null, new object[] { 78 }) },
                    new[] { (int[])rc.Invoke(null, new object[] { rng }), (int[])rc.Invoke(null, new object[] { rng }) }, seed + g);
                sim.recordEvents = false;
                float soulAt = -1, ancAt = -1; int a0 = 0;
                while (!sim.over && sim.time < MatchSim.TimeCap + 1)
                {
                    sim.Step();
                    if (soulAt < 0 && (sim.drakes[0] >= 4 || sim.drakes[1] >= 4)) soulAt = sim.time;
                    int a = (sim.ancientT[0] > MatchSim.AncientTime - 0.1f ? 1 : 0) + (sim.ancientT[1] > MatchSim.AncientTime - 0.1f ? 1 : 0);
                    if (a > 0 && ancAt < 0) ancAt = sim.time;
                }
                int at = sim.drakesTaken[0] + sim.drakesTaken[1], st = Mathf.Min(4, sim.drakes[0]) + Mathf.Min(4, sim.drakes[1]);
                drakes += st; anc += at - st; mins += sim.time / 60f;
                if (soulAt >= 0) { souls++; soulT += soulAt; }
                if (ancAt >= 0) { ancGames++; ancT += ancAt; }
            }
            return $"{n} games, {mins / n:0.0} min: drakes {drakes / n:0.0}, Ancients {anc / n:0.0} a game; soul in {souls * 100 / n}% of games" + (souls > 0 ? $" (avg {soulT / souls / 60f:0.0} min)" : "") + $"; first Ancient in {ancGames * 100 / n}%" + (ancGames > 0 ? $" (avg {ancT / ancGames / 60f:0.0} min)" : "");
        }

        public static string Run(int n = 10, int seed = 3100, int region = -1, int level = 78)
        {
            var t = typeof(AiTest); var fl = BindingFlags.NonPublic | BindingFlags.Static;
            var team = t.GetMethod("Team", fl); var rc = t.GetMethod("RandomComp", fl);
            var rng = new System.Random(seed);
            List<int> real = null;
            if (region >= 0) { if (!League.Load()) return "no save"; real = Enumerable.Range(0, League.S.teams.Count).Where(i => League.S.teams[i].region == region && League.S.teams[i].div == 0).ToList(); }
            var share = new float[5]; var gold = new float[5]; var kp = new float[5]; var deaths = new float[5]; var cs10 = new float[5];
            var jgKp = new List<float>();
            var where = new Dictionary<string, int>();
            float mins = 0, kills = 0, towers = 0;
            MatchSim cur = null;
            MatchSim.TestKill = (src, dst) =>
            {
                if (dst.kind != Kind.Champion || cur.time >= 840f) return;
                int l = Map.LaneAt(dst.pos, 6f);
                string k = l == 0 ? "top" : l == 1 ? "mid" : l == 2 ? "bot" : "river/jg";
                where[k] = (where.TryGetValue(k, out var v) ? v : 0) + 1;
            };
            try
            {
                for (int g = 0; g < n; g++)
                {
                    MatchSim sim;
                    if (real != null)
                    {
                        int a = real[g % real.Count], b = real[(g * 3 + 1) % real.Count];
                        if (a == b) b = real[(g + 1) % real.Count];
                        var pa = League.Starters(a); var pb = League.Starters(b);
                        var dr = DraftAI.AutoDraft(pa, pb, League.T(a).coach, League.T(b).coach, League.MetaRead(a), League.MetaRead(b), x => { });
                        sim = new MatchSim(new[] { pa, pb }, new[] { dr.Lineup(0), dr.Lineup(1) }, seed + g);
                        League.ApplyStaff(sim, a, b, dr.Lineup(0), dr.Lineup(1));
                    }
                    else sim = new MatchSim(new[] { (List<PlayerData>)team.Invoke(null, new object[] { level }), (List<PlayerData>)team.Invoke(null, new object[] { level }) },
                        new[] { (int[])rc.Invoke(null, new object[] { rng }), (int[])rc.Invoke(null, new object[] { rng }) }, seed + g);
                    sim.recordEvents = false; cur = sim;
                    bool at10 = false;
                    while (!sim.over && sim.time < MatchSim.TimeCap + 1)
                    {
                        sim.Step();
                        if (!at10 && sim.time >= 600f) { at10 = true; foreach (var tm in sim.teams) foreach (var u in tm) cs10[u.slot] += u.cs; }
                    }
                    mins += sim.time / 60f; towers += sim.towersTaken[0] + sim.towersTaken[1]; kills += sim.score[0] + sim.score[1];
                    for (int side = 0; side < 2; side++)
                    {
                        var tm = sim.teams[side];
                        float tot = Mathf.Max(1f, tm.Sum(u => u.dmgDealt)), tk = Mathf.Max(1, sim.score[side]);
                        foreach (var u in tm) { share[u.slot] += u.dmgDealt / tot; gold[u.slot] += u.gold; kp[u.slot] += (u.kills + u.assists) / tk; deaths[u.slot] += u.deaths; }
                        jgKp.Add((tm[1].kills + tm[1].assists) / tk);
                    }
                }
            }
            finally { MatchSim.TestKill = null; }
            int c = n * 2;
            string[] pos = { "TOP", "JG", "MID", "BOT", "SUP" };
            var sb = new StringBuilder($"{n} {(real != null ? "real" : "even")} games: {mins / n:0.0} min, kills {kills / n:0.0}, towers {towers / n:0.0}\n");
            sb.AppendLine("        dmg%  gold  KP%  deaths  cs@10");
            for (int s = 0; s < 5; s++) sb.AppendLine($"  {pos[s],-4} {share[s] / c * 100f,4:0}  {gold[s] / c / 1000f,4:0.0}k {kp[s] / c * 100f,4:0}  {deaths[s] / c,5:0.0}  {cs10[s] / c,4:0}");
            float m = jgKp.Average(), sd = Mathf.Sqrt(jgKp.Average(x => (x - m) * (x - m)));
            sb.AppendLine($"  jungler KP spread +-{sd * 100:0}%");
            int tot2 = Mathf.Max(1, where.Values.Sum());
            sb.AppendLine("  early kills: " + string.Join(", ", new[] { "top", "mid", "bot", "river/jg" }.Select(k => $"{k} {(where.TryGetValue(k, out var v) ? v : 0) * 100 / tot2}%")) + $" ({tot2 / (float)n:0.0}/game)");
            return sb.ToString();
        }
    }
}
