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
        public static string Lanes(int n = 12, int seed = 4100)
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
                    var sim = new MatchSim(new[] { (List<PlayerData>)team.Invoke(null, new object[] { 78 }), (List<PlayerData>)team.Invoke(null, new object[] { 78 }) },
                        new[] { (int[])rc.Invoke(null, new object[] { rng }), (int[])rc.Invoke(null, new object[] { rng }) }, seed + g);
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
