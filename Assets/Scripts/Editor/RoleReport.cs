using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace ClutchLeague.EditorTools
{
    /// <summary>
    /// What each position gets out of a game (2026-11-25, user: "mid is always feast or famine in lane, ADCs most of
    /// the time just suck, supports do most of the team's damage sometimes"): even teams (every stat equal) with
    /// random comps, per slot: damage to champions and its share of the team's, gold, CS at 10 and per minute (with
    /// the spread between the two players of a slot), kills and deaths; and damage by champion class per slot.
    /// </summary>
    public static class RoleReport
    {
        /// <summary>
        /// Who fights (2026-11-25, user: "bot and mid fight non stop, top rarely fights, junglers are flippy, ADC and
        /// support split a lot on targeting, supports are outdueling the ADCs"): kills before 14:00 by where they
        /// happened, kill participation per slot (and how much the jungler's swings game to game), how often the
        /// bot duo hit the same champion while both are hitting champions, and who did how much damage to whom in
        /// the bot pairing. Real teams of the loaded save when region >= 0, else even Lv-78 teams.
        /// </summary>
        public static string Fights(int n = 10, int seed = 3100, int region = 0)
        {
            var t = typeof(AiTest); var fl = BindingFlags.NonPublic | BindingFlags.Static;
            var team = t.GetMethod("Team", fl); var rc = t.GetMethod("RandomComp", fl);
            var rng = new System.Random(seed);
            List<int> real = null;
            if (region >= 0) { if (!League.Load()) return "no save"; real = Enumerable.Range(0, League.S.teams.Count).Where(i => League.S.teams[i].region == region && League.S.teams[i].div == 0).ToList(); }
            string[] pos = { "TOP", "JG", "MID", "BOT", "SUP" };
            var where = new Dictionary<string, int>();
            var kp = new float[5]; var jgKp = new List<float>();
            long both = 0, same = 0;
            var dmg = new float[5, 5];   // [attacker slot, victim slot], summed over both teams
            MatchSim cur = null;
            MatchSim.TestKill = (src, dst) =>
            {
                if (dst.kind != Kind.Champion) return;
                for (int c = 0; c < 10; c++) if (dst.dmgTot[c] > 0) dmg[c % 5, dst.slot] += dst.dmgTot[c];
                if (cur.time < 840f)
                {
                    int l = Map.LaneAt(dst.pos, 6f);
                    string k = l == 0 ? "top lane" : l == 1 ? "mid lane" : l == 2 ? "bot lane" : Map.RiverOff(dst.pos) < 4f ? "river" : "jungle";
                    where[k] = (where.TryGetValue(k, out var v) ? v : 0) + 1;
                }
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
                    else sim = new MatchSim(new[] { (List<PlayerData>)team.Invoke(null, new object[] { 78 }), (List<PlayerData>)team.Invoke(null, new object[] { 78 }) },
                        new[] { (int[])rc.Invoke(null, new object[] { rng }), (int[])rc.Invoke(null, new object[] { rng }) }, seed + g);
                    sim.recordEvents = false; cur = sim;
                    while (!sim.over && sim.time < MatchSim.TimeCap + 1)
                    {
                        sim.Step();
                        foreach (var tm in sim.teams)
                        {
                            var ad = tm[3]; var sp = tm[4];
                            if (!ad.alive || !sp.alive) continue;
                            var ta = ad.brain.target; var ts = sp.brain.target;
                            if (ta == null || ts == null || !ta.IsChamp || !ts.IsChamp) continue;
                            both++; if (ta == ts) same++;
                        }
                    }
                    foreach (var tm in sim.teams)
                        foreach (var u in tm) for (int c = 0; c < 10; c++) if (u.dmgTot[c] > 0) dmg[c % 5, u.slot] += u.dmgTot[c];
                    for (int side = 0; side < 2; side++)
                    {
                        float tk = Mathf.Max(1, sim.score[side]);
                        foreach (var u in sim.teams[side]) kp[u.slot] += (u.kills + u.assists) / tk;
                        jgKp.Add((sim.teams[side][1].kills + sim.teams[side][1].assists) / tk);
                    }
                }
            }
            finally { MatchSim.TestKill = null; }
            int games = n * 2;
            var sb = new StringBuilder($"{n} games ({(real != null ? "real teams" : "even teams")})\n");
            int tot = where.Values.Sum();
            sb.AppendLine("kills before 14:00 by place: " + string.Join(", ", where.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value * 100 / Mathf.Max(1, tot)}%")) + $"  ({tot / (float)n:0.0} a game)");
            sb.AppendLine("kill participation: " + string.Join(", ", Enumerable.Range(0, 5).Select(s => $"{pos[s]} {kp[s] / games * 100f:0}%")));
            float m = jgKp.Average(), sd = Mathf.Sqrt(jgKp.Average(x => (x - m) * (x - m)));
            sb.AppendLine($"jungler participation game to game: avg {m * 100:0}%, spread +-{sd * 100:0}%, under 40% in {jgKp.Count(x => x < 0.4f) * 100 / jgKp.Count}% of games, over 75% in {jgKp.Count(x => x > 0.75f) * 100 / jgKp.Count}%");
            sb.AppendLine($"bot duo: while both are hitting champions, same target {same * 100f / Mathf.Max(1, both):0}% of the time");
            sb.AppendLine("champion damage by attacker -> victim (per player per game):");
            for (int a = 0; a < 5; a++)
                sb.AppendLine($"  {pos[a]} -> " + string.Join("  ", Enumerable.Range(0, 5).Select(v => $"{pos[v]} {dmg[a, v] / games / 1000f:0.0}k")));
            return sb.ToString();
        }

        /// <summary>The same report from real teams of the loaded save (region's Division 1), drafted like league games.</summary>
        public static string Real(int n = 10, int seed = 3100, int region = 0) => Run(n, seed, 0, region);

        public static string Run(int n = 10, int seed = 2500, int level = 78, int realRegion = -1)
        {
            var t = typeof(AiTest); var fl = BindingFlags.NonPublic | BindingFlags.Static;
            var team = t.GetMethod("Team", fl); var rc = t.GetMethod("RandomComp", fl);
            var rng = new System.Random(seed);
            List<int> real = null;
            if (realRegion >= 0)
            {
                if (!League.Load()) return "no save";
                real = Enumerable.Range(0, League.S.teams.Count).Where(i => League.S.teams[i].region == realRegion && League.S.teams[i].div == 0).ToList();
            }
            string[] pos = { "TOP", "JG", "MID", "BOT", "SUP" };
            var dmg = new float[5]; var share = new float[5]; var gold = new float[5]; var csm = new float[5]; var k = new float[5]; var d = new float[5];
            var cs10 = new List<float>[5]; var gap10 = new List<float>[5];
            for (int i = 0; i < 5; i++) { cs10[i] = new List<float>(); gap10[i] = new List<float>(); }
            var byClass = new Dictionary<string, List<float>>();
            float mins = 0;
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
                sim.recordEvents = false;
                bool at10 = false;
                while (!sim.over && sim.time < MatchSim.TimeCap + 1)
                {
                    sim.Step();
                    if (!at10 && sim.time >= 600f)
                    {
                        at10 = true;
                        for (int s = 0; s < 5; s++)
                        {
                            float a = sim.teams[0][s].cs, b = sim.teams[1][s].cs;
                            cs10[s].Add(a); cs10[s].Add(b); gap10[s].Add(Mathf.Abs(a - b));
                        }
                    }
                }
                float m = sim.time / 60f; mins += m;
                foreach (var tm in sim.teams)
                {
                    float tot = Mathf.Max(1f, tm.Sum(u => u.dmgDealt));
                    foreach (var u in tm)
                    {
                        int s = u.slot;
                        dmg[s] += u.dmgDealt; share[s] += u.dmgDealt / tot; gold[s] += u.gold; csm[s] += u.cs / m; k[s] += u.kills; d[s] += u.deaths;
                        string key = pos[s] + " " + u.champ.role;
                        if (!byClass.ContainsKey(key)) byClass[key] = new List<float>();
                        byClass[key].Add(u.dmgDealt / tot);
                    }
                }
            }
            int c = n * 2;
            var sb = new StringBuilder($"{n} even games (Lv {level}, random comps), {mins / n:0.0} min avg\n");
            sb.AppendLine("pos  | dmg to champs (share) | gold  | cs@10 (avg, lane gap avg, % under 30 / over 60) | cs/min | K / D");
            for (int s = 0; s < 5; s++)
            {
                var l = cs10[s];
                float under = l.Count(x => x < 30) * 100f / Mathf.Max(1, l.Count), over = l.Count(x => x > 60) * 100f / Mathf.Max(1, l.Count);
                sb.AppendLine($"{pos[s],-4} | {dmg[s] / c / 1000f:0.0}k ({share[s] / c * 100f:0}%) | {gold[s] / c / 1000f:0.0}k | {(l.Count > 0 ? l.Average() : 0):0} (gap {(gap10[s].Count > 0 ? gap10[s].Average() : 0):0}, {under:0}% / {over:0}%) | {csm[s] / c:0.0} | {k[s] / c:0.0} / {d[s] / c:0.0}");
            }
            sb.AppendLine("damage share by champion class in a slot (games):");
            foreach (var kv in byClass.OrderBy(x => x.Key)) sb.AppendLine($"  {kv.Key}: {kv.Value.Average() * 100f:0}% ({kv.Value.Count})");
            return sb.ToString();
        }
    }
}
