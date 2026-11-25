using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace ClutchLeague.EditorTools
{
    /// <summary>
    /// Headless checks of the AI (no Play mode needed). Run from execute_code:
    ///   Skill(n)   - same champions, pros of different tiers: better players must win far more often
    ///   Mirror(n)  - identical teams: about 50/50, no side advantage
    ///   Champs(n)  - champion win rates with random lane-legal comps and equal players (balance)
    ///   Drafts(n)  - what coaches pick
    ///   Game()     - one match, minute by minute: kills, towers, gold, objectives, what each pro is doing
    ///   Season()   - a full headless regular season and how long it takes
    /// </summary>
    public static class AiTest
    {
        static PlayerData Pro(int level, int pos)
        {
            var p = new PlayerData { name = "P" + pos, position = pos, mastery = new int[Champions.Count] };
            for (int i = 0; i < PlayerData.StatCount; i++) p.stats[i] = level;
            for (int i = 0; i < p.mastery.Length; i++) p.mastery[i] = 60;
            return p;
        }

        static List<PlayerData> Team(int level) => Enumerable.Range(0, 5).Select(i => Pro(level, i)).ToList();

        static List<PlayerData> TeamWith(int level, Stat st, int v, Playstyle style = Playstyle.Even)
        {
            var t = Team(level);
            foreach (var p in t) { p.stats[(int)st] = v; p.style = style; }
            return t;
        }

        /// <summary>
        /// One stat high on one side and low on the other (everything else 75, same champions, sides swapped):
        /// win rate plus what that stat is meant to change. Use a few calls of n ~ 12 (time limit).
        /// </summary>
        public static string StatImpact(string stat, int hi = 92, int lo = 55, int n = 12, int seed = 0)
        {
            var st = (Stat)System.Enum.Parse(typeof(Stat), stat);
            return Compare(stat, () => TeamWith(75, st, hi), () => TeamWith(75, st, lo), n, seed);
        }

        public static string StyleImpact(string a, string b, int n = 12, int seed = 0)
        {
            var sa = (Playstyle)System.Enum.Parse(typeof(Playstyle), a);
            var sb2 = (Playstyle)System.Enum.Parse(typeof(Playstyle), b);
            return Compare(a + " v " + b, () => TeamWith(75, Stat.Focus, 75, sa), () => TeamWith(75, Stat.Focus, 75, sb2), n, seed);
        }

        static string Compare(string label, System.Func<List<PlayerData>> A, System.Func<List<PlayerData>> B, int n, int seed)
        {
            int wins = 0; float len = 0; var m = new float[2, 11];
            float[,] csSlot = new float[2, 5];
            for (int i = 0; i < n; i++)
            {
                var comp = Comps[(i / 2 + seed) % Comps.Length].Select(Id).ToArray();
                bool aBlue = i % 2 == 0;
                var sim = new MatchSim(aBlue ? new[] { A(), B() } : new[] { B(), A() }, new[] { comp, comp }, 500 + seed * 100 + i);
                sim.recordEvents = false;
                sim.RunToEnd();
                int a = aBlue ? 0 : 1;
                if (sim.winner == a) wins++;
                float mins = sim.time / 60f; len += mins;
                for (int k = 0; k < 2; k++)
                {
                    int t = k == 0 ? a : 1 - a;
                    m[k, 0] += sim.score[t]; m[k, 1] += sim.towersTaken[t]; m[k, 2] += sim.drakes[t];
                    m[k, 3] += sim.wardsPlaced[t]; m[k, 4] += sim.wardsSwept[t]; m[k, 5] += sim.bigSmites[t];
                    m[k, 6] += sim.ganks[t]; m[k, 7] += sim.roams[t]; m[k, 8] += sim.TeamGold(t) / 1000f; m[k, 9] += sim.gankKills[t]; m[k, 10] += sim.gankDeaths[t];
                    for (int sl = 0; sl < 5; sl++) csSlot[k, sl] += sim.teams[t][sl].cs / mins;
                }
            }
            string Side(int k) => $"kills {m[k, 0] / n:0.0} towers {m[k, 1] / n:0.0} drakes {m[k, 2] / n:0.0} wards {m[k, 3] / n:0} swept {m[k, 4] / n:0.0} bigSmites {m[k, 5] / n:0.0} ganks {m[k, 6] / n:0.0} (kills {m[k, 9] / n:0.0} lost {m[k, 10] / n:0.0}) roams {m[k, 7] / n:0.0} gold {m[k, 8] / n:0.0}k cs/min " + string.Join("/", Enumerable.Range(0, 5).Select(sl => (csSlot[k, sl] / n).ToString("0.0")));
            string r = $"{label}: A wins {100f * wins / n:0}% ({len / n:0.0} min)" + "\n  A " + Side(0) + "\n  B " + Side(1);
            Debug.Log(r);
            return r;
        }

        static int Id(string id) => Champions.All.First(c => c.id == id).index;

        // top, jungle, mid, bot, support
        static readonly string[][] Comps =
        {
            new[] { "grumhold", "kestrel", "isolde", "orrin", "lumen" },
            new[] { "kord", "nyx", "corvin", "pip", "hollis" },
            new[] { "sable", "brakka", "vesper", "silas", "wren" },
            new[] { "varga", "ironjaw", "hex", "cinder", "maribel" },
            new[] { "thane", "quill", "solenne", "lark", "cairn" },
            new[] { "rook", "shiv", "mire", "orrin", "fen" },
        };

        static string Summary(MatchSim s) =>
            $"{(int)s.time / 60}:{(int)s.time % 60:00} kills {s.score[0]}-{s.score[1]} towers {s.towersTaken[0]}-{s.towersTaken[1]} gold {s.TeamGold(0) / 1000f:0.0}k-{s.TeamGold(1) / 1000f:0.0}k drakes {s.drakes[0]}-{s.drakes[1]}";

        public static string Game(int level0 = 80, int level1 = 80, int seed = 1)
        {
            var c0 = Comps[0].Select(Id).ToArray(); var c1 = Comps[1].Select(Id).ToArray();
            var s = new MatchSim(new[] { Team(level0), Team(level1) }, new[] { c0, c1 }, seed);
            s.recordEvents = false;
            var sb = new StringBuilder();
            var sw = System.Diagnostics.Stopwatch.StartNew();
            float next = 60;
            while (!s.over && s.time < MatchSim.TimeCap + 1)
            {
                s.Step();
                if (s.time >= next)
                {
                    next += 60;
                    sb.AppendLine(Summary(s) + $" minions {s.minions.Count} | plan {s.calls[0].plan}/{s.calls[1].plan}");
                    sb.AppendLine("   " + string.Join("  ", s.teams[0].Concat(s.teams[1]).Select(u => $"{u.champ.name.Substring(0, 3)} L{u.level} {u.cs}cs {u.brain.mode}")));
                }
            }
            float mins = s.time / 60f;
            string cs = string.Join(" ", s.teams[0].Concat(s.teams[1]).Select(u => $"{u.champ.name.Substring(0, 3)}:{u.cs / mins:0.0}"));
            sb.Insert(0, $"winner {s.winner}  {Summary(s)}  ({sw.ElapsedMilliseconds} ms)\ncs/min {cs}\n");
            Debug.Log(sb.ToString());
            return sb.ToString();
        }

        public static string Skill(int n = 20)
        {
            var sb = new StringBuilder();
            int[][] pairs = { new[] { 90, 60 }, new[] { 85, 70 }, new[] { 78, 72 } };
            var sw = System.Diagnostics.Stopwatch.StartNew();
            foreach (var pr in pairs)
            {
                int wins = 0; float len = 0, kHi = 0, kLo = 0, tHi = 0, tLo = 0;
                for (int i = 0; i < n; i++)
                {
                    var comp = Comps[i % Comps.Length].Select(Id).ToArray();
                    bool hiBlue = i % 2 == 0;
                    var sim = new MatchSim(hiBlue ? new[] { Team(pr[0]), Team(pr[1]) } : new[] { Team(pr[1]), Team(pr[0]) }, new[] { comp, comp }, 1000 + i);
                    sim.RunToEnd();
                    int hs = hiBlue ? 0 : 1;
                    if (sim.winner == hs) wins++;
                    len += sim.time; kHi += sim.score[hs]; kLo += sim.score[1 - hs]; tHi += sim.towersTaken[hs]; tLo += sim.towersTaken[1 - hs];
                }
                sb.AppendLine($"Lv{pr[0]} vs Lv{pr[1]} same champs: {100f * wins / n:0}% wins, kills {kHi / n:0.0}-{kLo / n:0.0}, towers {tHi / n:0.0}-{tLo / n:0.0}, {len / n / 60f:0.0} min");
            }
            sb.AppendLine($"({sw.ElapsedMilliseconds / (3f * n):0} ms per game)");
            Debug.Log(sb.ToString());
            return sb.ToString();
        }

        /// <summary>One pairing, `n` games from seed `seed` (sides alternate): the stronger team's win rate.</summary>
        public static string Pair(int hi = 85, int lo = 70, int n = 24, int seed = 2000)
        {
            int wins = 0;
            for (int i = 0; i < n; i++)
            {
                var comp = Comps[i % Comps.Length].Select(Id).ToArray();
                bool hiBlue = i % 2 == 0;
                var sim = new MatchSim(hiBlue ? new[] { Team(hi), Team(lo) } : new[] { Team(lo), Team(hi) }, new[] { comp, comp }, seed + i);
                sim.recordEvents = false;
                sim.RunToEnd();
                if (sim.winner == (hiBlue ? 0 : 1)) wins++;
            }
            string r = $"Lv{hi} v Lv{lo}: {100f * wins / n:0}% ({wins}/{n}, seeds {seed}+)";
            Debug.Log(r);
            return r;
        }

        /// <summary>
        /// Combat pace: how long a champion lasts once champions start hitting them (time to kill), and how many
        /// skirmishes end with nobody dead and how much health they cost (the "dash in, walk away" problem).
        /// </summary>
        public static string Pace(int n = 6)
        {
            var ttk = new List<float>(); var walkAway = new List<float>(); float len = 0, kills = 0;
            for (int g = 0; g < n; g++)
            {
                var comp = Comps[g % Comps.Length].Select(Id).ToArray(); var comp2 = Comps[(g + 1) % Comps.Length].Select(Id).ToArray();
                var sim = new MatchSim(new[] { Team(80), Team(80) }, new[] { comp, comp2 }, 900 + g);
                var start = new Dictionary<Unit, float>(); var last = new Dictionary<Unit, float>(); var dmg = new Dictionary<Unit, float>();
                while (!sim.over && sim.time < MatchSim.TimeCap)
                {
                    sim.Step();
                    foreach (var e in sim.events)
                    {
                        if (e.type == Ev.Hit && e.x != null && e.x.IsChamp && e.y != null && e.y.IsChamp)
                        {
                            var v = e.y;
                            if (!last.ContainsKey(v) || sim.time - last[v] > 4f)
                            {
                                if (dmg.ContainsKey(v) && dmg[v] > 0.12f) walkAway.Add(dmg[v]);
                                start[v] = sim.time; dmg[v] = 0;
                            }
                            last[v] = sim.time; dmg[v] += e.v / v.maxHp;
                        }
                        else if (e.type == Ev.Kill && e.y != null && e.y.IsChamp)
                        {
                            if (start.ContainsKey(e.y) && last.ContainsKey(e.y) && sim.time - last[e.y] < 4f) ttk.Add(sim.time - start[e.y]);
                            dmg[e.y] = 0; last.Remove(e.y);
                        }
                    }
                    sim.events.Clear();
                }
                len += sim.time / 60f; kills += sim.score[0] + sim.score[1];
            }
            ttk.Sort();
            string r = $"Pace: {len / n:0.0} min, {kills / n:0.0} kills/game, time to kill median {ttk[ttk.Count / 2]:0.0}s (p25 {ttk[ttk.Count / 4]:0.0}, p75 {ttk[ttk.Count * 3 / 4]:0.0}), " +
                       $"skirmishes nobody died in: {walkAway.Count / (float)n:0.0}/game, avg {walkAway.DefaultIfEmpty(0).Average() * 100:0}% hp lost";
            Debug.Log(r);
            return r;
        }

        /// <summary>
        /// Chases and tower pushes. Chase: an enemy champion under 30% health, seen, within 8 m of two of our healthy
        /// (40%+) champions - does he die in the next 8 s, and how many of those champions were on him vs off on the
        /// team call? Tower: time a laner is within 12 m of an enemy lane tower that is shooting our wave (2+ minions),
        /// with no last hit to take - what share of it they spend hitting the tower.
        /// </summary>
        public static string Chases(int n = 8, int level = 78)
        {
            int spots = 0, killed = 0, onHim = 0, onCall = 0; float towerT = 0, hitT = 0, len = 0, towers = 0;
            for (int g = 0; g < n; g++)
            {
                var comp = Comps[g % Comps.Length].Select(Id).ToArray(); var comp2 = Comps[(g + 1) % Comps.Length].Select(Id).ToArray();
                var sim = new MatchSim(new[] { Team(level), Team(level) }, new[] { comp, comp2 }, 4000 + g);
                sim.recordEvents = false;
                var watch = new Dictionary<Unit, float>();
                float tick = 0;
                while (!sim.over && sim.time < MatchSim.TimeCap)
                {
                    sim.Step();
                    tick += MatchSim.Dt; if (tick < 0.25f) continue; tick = 0;
                    for (int t = 0; t < 2; t++)
                        foreach (var e in sim.teams[1 - t])
                        {
                            if (watch.TryGetValue(e, out float until))
                            {
                                if (!e.alive) { killed++; watch.Remove(e); }
                                else if (sim.time > until) watch.Remove(e);
                                continue;
                            }
                            if (!e.alive || !e.seen[t] || e.HpPct > 0.3f || Map.InFountain(e.pos, e.team)) continue;
                            int close = 0, on = 0, call = 0;
                            foreach (var a in sim.teams[t])
                                if (a.alive && a.HpPct > 0.4f && (a.pos - e.pos).sqrMagnitude < 64f)
                                { close++; if (a.brain.target == e) on++; else if (a.brain.mode == Mode.Plan) call++; }
                            if (close < 2) continue;
                            spots++; onHim += on; onCall += call;
                            watch[e] = sim.time + 8f;
                        }
                    foreach (var tm in sim.teams)
                        foreach (var u in tm)
                        {
                            if (!u.alive || u.slot == 1 || u.slot == 4 || u.brain.mode != Mode.Lane) continue;
                            for (int tier = 0; tier < 2; tier++)
                            {
                                var tw = sim.towers[1 - u.team, u.brain.Lane, tier];
                                if (!tw.alive || sim.Invulnerable(tw) || (tw.pos - u.pos).sqrMagnitude > 144f) continue;
                                if (tw.npcTarget == null || tw.npcTarget.kind != Kind.Minion || Npc.MinionCount(sim, u.team, tw.pos, tw.range) < 2) continue;
                                towerT += 0.25f;
                                if (u.brain.target == tw) hitT += 0.25f;
                            }
                        }
                }
                len += sim.time / 60f; towers += sim.towersTaken[0] + sim.towersTaken[1];
            }
            string r = $"Chases: {spots / (float)n:0.0} low enemies near 2+ of ours a game, {100f * killed / Mathf.Max(1, spots):0}% die within 8 s, " +
                       $"pursuers on him {100f * onHim / Mathf.Max(1, spots * 2):0}% (on the call instead {onCall / (float)Mathf.Max(1, spots):0.00} per spot). " +
                       $"Tower: laners next to a tower shooting our wave {towerT / n:0} s a game, hitting it {100f * hitT / Mathf.Max(1, towerT):0}% of that. {towers / n:0.0} towers, {len / n:0.0} min";
            Debug.Log(r);
            return r;
        }

        /// <summary>
        /// Items: what each champion ends up with, when finished (purple) items land, unspent gold, and how often each
        /// purple is bought. Random lane-legal comps.
        /// </summary>
        public static string ItemReport(int n = 6, int level = 78)
        {
            var sb = new StringBuilder();
            var firstPurple = new List<float>(); var counts = new Dictionary<string, int>();
            float purse = 0, purples = 0, len = 0; int players = 0;
            var rng = new System.Random(7);
            for (int g = 0; g < n; g++)
            {
                var c0 = RandomComp(rng); var c1 = RandomComp(rng);
                var sim = new MatchSim(new[] { Team(level), Team(level) }, new[] { c0, c1 }, 6000 + g);
                sim.recordEvents = true;
                var firstAt = new Dictionary<Unit, float>();
                while (!sim.over && sim.time < MatchSim.TimeCap)
                {
                    sim.Step();
                    foreach (var e in sim.events)
                        if (e.type == Ev.Buy && Items.Get(e.u1).tier == ItemTier.Purple && !firstAt.ContainsKey(e.x)) firstAt[e.x] = sim.time / 60f;
                    sim.events.Clear();
                }
                len += sim.time / 60f;
                foreach (var t in sim.teams)
                    foreach (var u in t)
                    {
                        players++; purse += u.purse;
                        if (firstAt.TryGetValue(u, out float fa)) firstPurple.Add(fa);
                        foreach (int i in u.items) { var it = Items.Get(i); if (it != null && it.tier == ItemTier.Purple) { purples++; counts[it.name] = counts.TryGetValue(it.name, out int k) ? k + 1 : 1; } }
                        if (g == 0) sb.AppendLine($"  {u.champ.name,-9} {Items.ClassOf(u.champ),-9} {u.gold:0}g earned, {u.purse:0} unspent: " + string.Join(" | ", u.items.Select(i => Items.Get(i)?.name ?? "-")));
                    }
            }
            firstPurple.Sort();
            string head = $"Items over {n} games ({len / n:0.0} min): first purple median {(firstPurple.Count > 0 ? firstPurple[firstPurple.Count / 2] : 0):0.0} min ({firstPurple.Count}/{players} got one), {purples / players:0.00} purples each at the end, {purse / players:0} gold unspent\n";
            string pop = "  bought: " + string.Join(", ", counts.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Key} {kv.Value}"));
            string r = head + "Game 1:\n" + sb + pop;
            Debug.Log(r);
            return r;
        }

        /// <summary>
        /// How the early game plays out (first 14 min). Jungler: share of time farming, idle (no camp, no plan - the
        /// "runs to mid for nothing" problem), ganking, fighting; ganks and what came of them. Laners: damage dealt
        /// to champions by 12 min, lane kills, CS and gold gaps between lane opponents at 10 / 12 min. hi / lo = the
        /// two teams' levels (lo = hi for even teams).
        /// </summary>
        public static string Flow(int n = 6, int hi = 78, int lo = 78)
        {
            float farm = 0, invade = 0, idle = 0, lurk = 0, gank = 0, fight = 0, other = 0, samples = 0, roams = 0;
            float ganks = 0, gankKills = 0, gankDeaths = 0, kills12 = 0, len = 0;
            float[] laneDmg = new float[5], csGap = new float[5], goldGap = new float[5], hiGold = new float[5];
            var rng = new System.Random(11);
            Brain.Trades = Brain.AllIns = 0;
            for (int g = 0; g < n; g++)
            {
                var c0 = RandomComp(rng); var c1 = RandomComp(rng);
                bool hiBlue = g % 2 == 0;
                var sim = new MatchSim(hiBlue ? new[] { Team(hi), Team(lo) } : new[] { Team(lo), Team(hi) }, new[] { c0, c1 }, 7000 + g);
                sim.recordEvents = false;
                int ht = hiBlue ? 0 : 1;
                float tick = 0; bool at10 = false;
                while (!sim.over && sim.time < 14f * 60f)
                {
                    sim.Step();
                    tick += MatchSim.Dt; if (tick < 0.25f) continue; tick = 0;
                    foreach (var tm in sim.teams)
                    {
                        var j = tm[1]; if (!j.alive) continue;
                        samples++;
                        var m = j.brain.mode;
                        if (m == Mode.Jungle && j.brain.target != null && j.brain.target.kind == Kind.Monster) { if (j.brain.target.camp.def.side == j.team) farm++; else invade++; }
                        else if (m == Mode.Jungle && j.brain.target == null) { if (j.brain.Lurking) lurk++; else idle++; }
                        else if (m == Mode.Gank) gank++;
                        else if (m == Mode.Fight) fight++;
                        else other++;
                    }
                    if (!at10 && sim.time >= 600f)
                    {
                        at10 = true;
                        for (int s = 0; s < 5; s++) csGap[s] += Mathf.Abs(sim.teams[0][s].cs - sim.teams[1][s].cs);
                    }
                }
                for (int s = 0; s < 5; s++)
                {
                    laneDmg[s] += (sim.teams[0][s].dmgDealt + sim.teams[1][s].dmgDealt) / 2f;
                    goldGap[s] += Mathf.Abs(sim.teams[0][s].gold - sim.teams[1][s].gold);
                    hiGold[s] += sim.teams[ht][s].gold - sim.teams[1 - ht][s].gold;
                }
                roams += sim.roams[0] + sim.roams[1];
                ganks += sim.ganks[0] + sim.ganks[1]; gankKills += sim.gankKills[0] + sim.gankKills[1]; gankDeaths += sim.gankDeaths[0] + sim.gankDeaths[1];
                kills12 += sim.score[0] + sim.score[1];
                len += sim.time;
            }
            string[] nm = { "top", "jg", "mid", "bot", "sup" };
            var sb = new StringBuilder($"Early game (0-14 min, {n} games, Lv{hi} v Lv{lo}):\n");
            sb.AppendLine($"  jungler time: farming {100 * farm / samples:0}%, invading {100 * invade / samples:0}%, lurking by a lane {100 * lurk / samples:0}%, walking to a camp {100 * idle / samples:0}%, ganking {100 * gank / samples:0}%, fighting {100 * fight / samples:0}%, other {100 * other / samples:0}%");
            sb.AppendLine($"  ganks {ganks / n:0.0} a game (kills {gankKills / n:0.0}, ganker deaths {gankDeaths / n:0.0}), laner roams {roams / n:0.0}, lane trades {Brain.Trades / (float)n:0}, all-ins {Brain.AllIns / (float)n:0.0}; kills by 14 min {kills12 / n:0.0}");
            sb.AppendLine("  damage to champions by 14 min: " + string.Join("  ", Enumerable.Range(0, 5).Select(s => $"{nm[s]} {laneDmg[s] / n:0}")));
            sb.AppendLine("  CS gap at 10 min: " + string.Join("  ", Enumerable.Range(0, 5).Select(s => $"{nm[s]} {csGap[s] / n:0}")));
            sb.AppendLine("  gold gap at 14 min: " + string.Join("  ", Enumerable.Range(0, 5).Select(s => $"{nm[s]} {goldGap[s] / n:0}")));
            if (hi != lo) sb.AppendLine("  better side's gold lead at 14: " + string.Join("  ", Enumerable.Range(0, 5).Select(s => $"{nm[s]} {hiGold[s] / n:+0;-0}")));
            Debug.Log(sb.ToString());
            return sb.ToString();
        }

        /// <summary>
        /// Dives on a teammate under our own tower: every 0.25 s, each enemy in a fight hitting one of our champions
        /// while standing in our tower's range, and each of our other champions within 9 m of the victim - are they
        /// fighting (helping) or still farming? off = Brain.DebugOff flags to compare with (128 = the help-the-dived rule off).
        /// </summary>
        public static string Dives(int n = 6, int off = 0, int level = 78, float until = 16f)
        {
            int keep = Brain.DebugOff; Brain.DebugOff = off;
            float help = 0, idle = 0, dives = 0, diverDeaths = 0, victimDeaths = 0, mateDives = 0, mateDiverDeaths = 0, mateVictimDeaths = 0, fairDives = 0, fairDiver = 0, fairVictim = 0;
            var idleBy = new Dictionary<string, int>();
            var log = new StringBuilder();
            Brain.Peels = 0;
            var rng = new System.Random(5);
            for (int g = 0; g < n; g++)
            {
                var sim = new MatchSim(new[] { Team(level), Team(level) }, new[] { RandomComp(rng), RandomComp(rng) }, 9100 + g);
                sim.recordEvents = false;
                float tick = 0;
                var diving = new Dictionary<Unit, (Unit v, float last, bool mate, bool fair)>();
                var info = new Dictionary<Unit, string>(); var peak = new Dictionary<Unit, int>();
                var byTower = new Dictionary<Unit, float>(); var byChamps = new Dictionary<Unit, float>();
                sim.recordEvents = true;
                while (!sim.over && sim.time < until * 60f)
                {
                    sim.Step();
                    foreach (var ev in sim.events)
                        if (ev.type == Ev.Hit && ev.y != null && ev.x != null && diving.ContainsKey(ev.y))
                        {
                            if (ev.x.kind == Kind.Tower) byTower[ev.y] = (byTower.TryGetValue(ev.y, out var bt) ? bt : 0) + ev.v / ev.y.maxHp;
                            else if (ev.x.IsChamp) byChamps[ev.y] = (byChamps.TryGetValue(ev.y, out var bc) ? bc : 0) + ev.v / ev.y.maxHp;
                        }
                    sim.events.Clear();
                    // deaths of divers / victims while a dive was on
                    // (the diver counts as dying to it for 6 s after leaving our tower)
                    foreach (var kv in diving.ToList())
                    {
                        if (kv.Value.fair && log.Length < 3000 && (!kv.Key.alive || (!kv.Value.v.alive && sim.time - kv.Value.last < 1f) || sim.time - kv.Value.last > 6f))
                            log.AppendLine($"  {info[kv.Key]} -> diver {(kv.Key.alive ? $"{kv.Key.HpPct:P0}" : "DEAD")}, victim {(kv.Value.v.alive ? $"{kv.Value.v.HpPct:P0}" : "DEAD")}, helpers up to {peak[kv.Key]}, took {(byTower.TryGetValue(kv.Key, out var tt) ? tt : 0):P0} from the tower, {(byChamps.TryGetValue(kv.Key, out var cc) ? cc : 0):P0} from champions");
                        if (!kv.Key.alive) { diverDeaths++; if (kv.Value.mate) mateDiverDeaths++; if (kv.Value.fair) fairDiver++; diving.Remove(kv.Key); }
                        else if (!kv.Value.v.alive && sim.time - kv.Value.last < 1f) { victimDeaths++; if (kv.Value.mate) mateVictimDeaths++; if (kv.Value.fair) fairVictim++; diving.Remove(kv.Key); }
                        else if (sim.time - kv.Value.last > 6f) diving.Remove(kv.Key);
                    }
                    tick += MatchSim.Dt; if (tick < 0.25f) continue; tick = 0;
                    foreach (var tm in sim.teams)
                        foreach (var e in tm)
                        {
                            if (!e.alive || e.brain.mode != Mode.Fight) continue;
                            var v = e.brain.target;
                            if (v == null || !v.IsChamp || !v.alive || v.team == e.team) continue;
                            if (Npc.TowerAt(sim, v.team, e.pos, 0f) == null || (e.pos - v.pos).sqrMagnitude > 25f) continue;
                            bool mate = false;
                            foreach (var a in sim.teams[v.team]) if (a != v && a.alive && (a.pos - v.pos).sqrMagnitude <= 81f) mate = true;
                            if (!diving.TryGetValue(e, out var d) || d.v != v)
                            {
                                bool fair = v.HpPct > 0.45f && mate;
                                dives++; if (mate) mateDives++; if (fair) fairDives++;
                                d = (v, sim.time, mate, fair);
                                info[e] = $"{sim.time / 60f:0.0}m {e.champ.name} L{e.level} {e.HpPct:P0} (items {e.items.Count(x => x >= 0)}) dives {v.champ.name} L{v.level} {v.HpPct:P0}";
                                peak[e] = 0; byTower[e] = 0; byChamps[e] = 0;
                            }
                            diving[e] = (v, sim.time, d.mate || mate, d.fair);
                            int helping = 0;
                            foreach (var a in sim.teams[v.team]) if (a != v && a.alive && a.brain.mode == Mode.Fight && a.brain.target == e) helping++;
                            peak[e] = Mathf.Max(peak.TryGetValue(e, out var pk) ? pk : 0, helping);
                            foreach (var a in sim.teams[v.team])
                            {
                                if (a == v || !a.alive || (a.pos - v.pos).sqrMagnitude > 81f) continue;
                                if (a.brain.mode == Mode.Fight || a.brain.mode == Mode.Plan && a.brain.target == e) help++;
                                else { idle++; var k = a.brain.mode + (a.HpPct < 0.35f ? " low" : "") + (a.brain.mode == Mode.Retreat ? "" : a.brain.near.Contains(e) ? "" : " unseen"); idleBy[k] = (idleBy.TryGetValue(k, out var c) ? c : 0) + 1; }
                            }
                        }
                }
            }
            Brain.DebugOff = keep;
            var r = $"Dives under own tower ({n} games, off={off}): {dives / n:0.0} a game; teammates within 9 m fighting {100 * help / Mathf.Max(1, help + idle):0}% of the time " +
                    $"(samples {help + idle:0}); diver died {diverDeaths / n:0.0} / victim died {victimDeaths / n:0.0} a game; with a teammate of the victim within 9 m ({mateDives / n:0.0} a game): diver died {100 * mateDiverDeaths / Mathf.Max(1, mateDives):0}%, victim died {100 * mateVictimDeaths / Mathf.Max(1, mateDives):0}%; of those, victim above 45% at the start ({fairDives / n:0.0} a game): diver died {100 * fairDiver / Mathf.Max(1, fairDives):0}%, victim died {100 * fairVictim / Mathf.Max(1, fairDives):0}%; help calls {Brain.Peels / (float)n:0.0} a game; not helping: " + string.Join(", ", idleBy.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Key} {kv.Value}"));
            r += "\n" + log;
            Debug.Log(r);
            return r;
        }

        /// <summary>
        /// The set scene: 4 min in, our support (55%) under our bot outer tower, their jungler (70%) on top of it and
        /// stunned for `stun` s, our ADC 5 m away; everyone else sent home. Does the ADC turn on the diver, and who dies
        /// in the next 6 s? off = Brain.DebugOff (128 = the help rule off).
        /// </summary>
        public static string DiveScene(int n = 30, int off = 0, float stun = 1.2f, int level = 78)
        {
            int keep = Brain.DebugOff; Brain.DebugOff = off;
            int turned = 0, diverDead = 0, supDead = 0; float adcDmg = 0, react = 0;
            var rng = new System.Random(21);
            for (int g = 0; g < n; g++)
            {
                var sim = new MatchSim(new[] { Team(level), Team(level) }, new[] { RandomComp(rng), RandomComp(rng) }, 9900 + g);
                sim.recordEvents = false;
                while (sim.time < 240f) sim.Step();
                var sup = sim.teams[0][4]; var adc = sim.teams[0][3]; var jg = sim.teams[1][1];
                var tw = sim.towers[0, 2, 0];
                var toward = (Map.TowerPos(2, 1, 0) - tw.pos).normalized;
                var side = new Vector2(-toward.y, toward.x);
                foreach (var tm in sim.teams) foreach (var x in tm) { x.alive = true; x.respawn = 0; x.recallT = 0; x.hp = x.maxHp; x.pos = Map.Fountain(x.team); x.stun = 0; }
                sup.pos = tw.pos + toward * 2.2f; sup.hp = sup.maxHp * 0.55f;
                jg.pos = sup.pos + toward * 1.0f; jg.hp = jg.maxHp * 0.7f; jg.stun = stun;
                adc.pos = tw.pos + toward * 4f + side * 3f;
                jg.brain.mode = Mode.Fight; jg.brain.target = sup; jg.brain.Commit(6f);
                adc.brain.mode = Mode.Lane;
                sim.recordEvents = true; sim.events.Clear();
                float firstHit = -1, t0 = sim.time; bool fought = false;
                while (sim.time < t0 + 6f)
                {
                    sim.Step();
                    foreach (var ev in sim.events)
                        if (ev.type == Ev.Hit && ev.x == adc && ev.y == jg) { adcDmg += ev.v / jg.maxHp; if (firstHit < 0) firstHit = sim.time - t0; }
                    sim.events.Clear();
                    if (adc.brain.mode == Mode.Fight && adc.brain.target == jg) fought = true;
                    if (!jg.alive || !sup.alive) break;
                }
                if (fought) turned++;
                if (firstHit >= 0) react += firstHit;
                if (!jg.alive) diverDead++;
                if (!sup.alive) supDead++;
            }
            Brain.DebugOff = keep;
            var r = $"Dive scene ({n}, off={off}, stun {stun}s): ADC turned on the diver {100f * turned / n:0}%, first hit after {react / Mathf.Max(1, turned):0.0}s, " +
                    $"dealt {100 * adcDmg / n:0}% of his health on average; diver died {100f * diverDead / n:0}%, support died {100f * supDead / n:0}%";
            Debug.Log(r);
            return r;
        }

        /// <summary>
        /// The shape of a game: length, kills and when they happen, what kind of fight each kill came from (champions
        /// of each side within 10 m of the victim), what the victim was doing when he died, deaths soon after a
        /// respawn, CS per role, towers, and how laners spend the first 14 minutes.
        /// </summary>
        public static string Shape(int n = 8, int level = 78, int seed = 4400)
        {
            float len = 0, kills = 0, towers = 0, early = 0;
            float[] phase = new float[4];
            var kind = new Dictionary<string, int>(); var doing = new Dictionary<string, int>();
            float fresh = 0, deathsTotal = 0;
            float minPresent = 0, minDied = 0, lastHits = 0;
            var freshBy = new Dictionary<string, int>(); var planT = new Dictionary<string, float>(); var retreatT = new List<float>(); var retreatHp = new List<float>();
            float[] cs10 = new float[5], csEnd = new float[5];
            var modes = new Dictionary<Mode, float>(); float modeSamples = 0;
            var rng = new System.Random(seed);
            Brain.FightWhy = new Dictionary<string, int>();
            for (int g = 0; g < n; g++)
            {
                var sim = new MatchSim(new[] { Team(level), Team(level) }, new[] { RandomComp(rng), RandomComp(rng) }, seed + g);
                var lastSpawn = new Dictionary<Unit, float>(); var wasAlive = new Dictionary<Unit, bool>();
                var modeSince = new Dictionary<Unit, float>(); var lastMode = new Dictionary<Unit, Mode>(); var hpAtMode = new Dictionary<Unit, float>();
                bool at10 = false; float tick = 0;
                var alive = new List<Unit>(); var csBefore = new int[2, 5];
                while (!sim.over && sim.time < MatchSim.TimeCap)
                {
                    bool first10 = sim.time < 600f;
                    if (first10)
                    {
                        alive.Clear(); alive.AddRange(sim.minions);
                        for (int t = 0; t < 2; t++) for (int s2 = 0; s2 < 5; s2++) csBefore[t, s2] = sim.teams[t][s2].cs;
                    }
                    sim.Step();
                    if (first10)
                    {
                        // enemy minions dying in lane with that lane's laner there (alive, within 10 m), and the laners' last hits
                        foreach (var m in alive)
                        {
                            if (m.alive) continue;
                            int lt = 1 - m.team; bool here = false;
                            foreach (var l in sim.teams[lt]) if (l.alive && l.slot != 1 && l.slot != 4 && l.brain.Lane == m.lane && (l.pos - m.pos).sqrMagnitude < 100f) here = true;
                            if (here) minPresent++;
                            minDied++;
                        }
                        for (int t = 0; t < 2; t++) foreach (int s2 in new[] { 0, 2, 3 }) lastHits += sim.teams[t][s2].cs - csBefore[t, s2];
                    }
                    foreach (var e in sim.events)
                    {
                        if (e.type != Ev.Kill || e.y == null || !e.y.IsChamp) continue;
                        var v = e.y;
                        int ph = sim.time < 300 ? 0 : sim.time < 600 ? 1 : sim.time < 900 ? 2 : 3; phase[ph]++;
                        int mine = 0, theirs = 0;
                        foreach (var a in sim.teams[v.team]) if (a.alive && a != v && (a.pos - v.pos).sqrMagnitude < 100f) mine++;
                        foreach (var a in sim.teams[1 - v.team]) if (a.alive && (a.pos - v.pos).sqrMagnitude < 100f) theirs++;
                        mine++;   // the victim
                        string k = mine >= 4 || theirs >= 4 ? "teamfight" : mine == 1 && theirs <= 1 ? "1v1" : mine == 1 ? $"{theirs}v1 pick" : "skirmish";
                        kind[k] = (kind.TryGetValue(k, out var c1) ? c1 : 0) + 1;
                        string d = v.brain.mode.ToString() + (v.brain.mode == Mode.Fight && (v.brain.commitUntilPublic > sim.time) ? " (committed)" : "");
                        doing[d] = (doing.TryGetValue(d, out var c2) ? c2 : 0) + 1;
                        deathsTotal++;
                        if (lastSpawn.TryGetValue(v, out var sp) && sim.time - sp < 45f)
                        {
                            fresh++;
                            string fk = "fresh: " + k + " / " + v.brain.mode + (Call0(sim, v) ? " in plan" : "");
                            freshBy[fk] = (freshBy.TryGetValue(fk, out var c3) ? c3 : 0) + 1;
                        }
                        if (v.brain.mode == Mode.Retreat && modeSince.TryGetValue(v, out var ms)) { retreatT.Add(sim.time - ms); retreatHp.Add(hpAtMode[v]); }
                    }
                    sim.events.Clear();
                    foreach (var tm in sim.teams) foreach (var u in tm)
                    {
                        if (u.alive && wasAlive.TryGetValue(u, out var wa) && !wa) lastSpawn[u] = sim.time;
                        wasAlive[u] = u.alive;
                        if (!lastMode.TryGetValue(u, out var lm) || lm != u.brain.mode) { lastMode[u] = u.brain.mode; modeSince[u] = sim.time; hpAtMode[u] = u.HpPct; }
                    }
                    if (!at10 && sim.time >= 600f) { at10 = true; for (int s = 0; s < 5; s++) cs10[s] += (sim.teams[0][s].cs + sim.teams[1][s].cs) / 2f; }
                    tick += MatchSim.Dt;
                    if (tick >= 0.5f)
                    {
                        tick = 0;
                        for (int t = 0; t < 2; t++)
                        {
                            var c = sim.calls[t];
                            if (c.plan == Plan.Lane) continue;
                            string pk = (sim.time < 300 ? "0-5 " : sim.time < 600 ? "5-10 " : sim.time < 900 ? "10-15 " : "15+ ") + c.plan + (c.plan == Plan.Defend && c.target != null ? (c.target.kind == Kind.Tower ? " t" + c.target.tier : " core") : c.plan == Plan.Objective && c.target?.camp != null ? " " + c.target.camp.def.kind : "");
                            planT[pk] = (planT.TryGetValue(pk, out var pv) ? pv : 0) + 0.5f;
                        }
                    }
                    if (tick == 0 && sim.time < 840f)
                    {
                        foreach (var tm in sim.teams) foreach (var u in tm)
                        {
                            if (u.slot == 1 || !u.alive) continue;
                            modes[u.brain.mode] = (modes.TryGetValue(u.brain.mode, out var m) ? m : 0) + 1; modeSamples++;
                        }
                    }
                }
                for (int s = 0; s < 5; s++) csEnd[s] += (sim.teams[0][s].cs + sim.teams[1][s].cs) / 2f / Mathf.Max(1f, sim.time / 60f);
                len += sim.time / 60f; kills += sim.score[0] + sim.score[1]; towers += sim.towersTaken[0] + sim.towersTaken[1];
            }
            string[] nm = { "top", "jg", "mid", "bot", "sup" };
            var sb = new StringBuilder($"Shape ({n} games, Lv{level}): {len / n:0.0} min, {kills / n:0.0} kills, {towers / n:0.0} towers\n");
            sb.AppendLine($"  kills by phase: 0-5m {phase[0] / n:0.0}  5-10m {phase[1] / n:0.0}  10-15m {phase[2] / n:0.0}  15m+ {phase[3] / n:0.0}");
            sb.AppendLine("  kind of fight: " + string.Join("  ", kind.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {100f * x.Value / deathsTotal:0}%")));
            sb.AppendLine("  victim was: " + string.Join("  ", doing.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {100f * x.Value / deathsTotal:0}%")));
            sb.AppendLine($"  died within 45 s of respawning: {100f * fresh / deathsTotal:0}% of deaths: " + string.Join("  ", freshBy.OrderByDescending(x => x.Value).Take(8).Select(x => $"{x.Key} {x.Value}")));
            retreatT.Sort(); retreatHp.Sort();
            if (retreatT.Count > 0) sb.AppendLine($"  died retreating: had been running median {retreatT[retreatT.Count / 2]:0.0}s, started at median {retreatHp[retreatHp.Count / 2]:P0} health (p75 {retreatHp[retreatHp.Count * 3 / 4]:P0})");
            sb.AppendLine("  CS at 10 min: " + string.Join("  ", Enumerable.Range(0, 5).Select(s => $"{nm[s]} {cs10[s] / n:0}")) + "   CS/min whole game: " + string.Join("  ", Enumerable.Range(0, 5).Select(s => $"{nm[s]} {csEnd[s] / n:0.0}")));
            sb.AppendLine($"  first 10 min, top / mid / bot carry: enemy minions dying with their laner there {100 * minPresent / Mathf.Max(1, minDied):0}%, of those the laner last-hit {100 * lastHits / Mathf.Max(1, minPresent):0}%");
            sb.AppendLine("  laners' time 0-14 min: " + string.Join("  ", modes.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {100 * x.Value / modeSamples:0}%")));
            sb.AppendLine("  team plans, seconds a game per team: " + string.Join("  ", planT.OrderBy(x => x.Key.StartsWith("0") ? 0 : x.Key.StartsWith("5") ? 1 : x.Key.StartsWith("10") ? 2 : 3).ThenByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value / (2f * n):0}")));
            sb.AppendLine("  new fights a game, by why: " + string.Join("  ", Brain.FightWhy.OrderBy(x => x.Key.StartsWith("0") ? 0 : x.Key.StartsWith("5") ? 1 : x.Key.StartsWith("10") ? 2 : 3).ThenByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value / (float)n:0}")));
            Brain.FightWhy = null;
            Debug.Log(sb.ToString());
            return sb.ToString();
        }

        /// <summary>Who kills the enemy minions in a lane while that lane's laner is there (first 10 min).</summary>
        public static string MinionKills(int n = 4, int level = 78, int seed = 7300)
        {
            var by = new Dictionary<string, int>(); int total = 0;
            var rng = new System.Random(seed);
            for (int g = 0; g < n; g++)
            {
                var sim = new MatchSim(new[] { Team(level), Team(level) }, new[] { RandomComp(rng), RandomComp(rng) }, seed + g);
                sim.recordEvents = false;
                MatchSim.TestKill = (src, dst) =>
                {
                    if (dst.kind != Kind.Minion || sim.time > 600f) return;
                    Unit laner = null;
                    foreach (var l in sim.teams[1 - dst.team]) if (l.alive && (l.slot == 0 || l.slot == 2 || l.slot == 3) && l.brain.Lane == dst.lane && (l.pos - dst.pos).sqrMagnitude < 100f) laner = l;
                    if (laner == null) return;
                    total++;
                    string k = src == null ? "none" : src == laner ? "the laner" : src.kind == Kind.Minion ? (src.team == laner.team ? "our minion" : "their minion?") :
                               src.IsStructure ? "a tower" : src.IsChamp ? (src.team == laner.team ? (src.slot == 4 ? "our support" : "another of ours") : "enemy champ") : src.kind.ToString();
                    if (k == "a tower") k += $" [{laner.brain.mode}{(laner.brain.target == dst ? ", his target" : laner.brain.target == null ? ", no target" : laner.brain.target.IsChamp ? ", on a champ" : ", other minion")}, hp/hit {dst.hp / (laner.ad * 100f / (100f + dst.armor)):0.0}]";
                    if (k == "our minion")
                    {
                        // was the laner ready? swing up, in range
                        bool inRange = (laner.pos - dst.pos).magnitude <= laner.range + dst.radius + 0.3f;
                        k += laner.atkCd > 0 ? (inRange ? " (in range, swing not back)" : " (out of range, swing not back)") : (inRange ? " (in range, ready - didn't take it)" : " (out of range, ready)");
                        k += laner.brain.target == dst ? " [was his target]" : laner.brain.target != null && laner.brain.target.IsChamp ? " [targeting a champ]" : "";
                    }
                    by[k] = (by.TryGetValue(k, out var c) ? c : 0) + 1;
                };
                while (!sim.over && sim.time < 600f) sim.Step();
                MatchSim.TestKill = null;
            }
            var r = $"Enemy minions dying with their laner there ({n} games, first 10 min): " + string.Join("  ", by.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {100f * x.Value / total:0}%"));
            Debug.Log(r);
            return r;
        }

        static bool Call0(MatchSim sim, Unit u) => sim.calls[u.team].plan != Plan.Lane && u.brain.mode == Mode.Plan;

        /// <summary>
        /// Per lineup slot over n games (equal players, random lane-legal comps): kills, deaths, assists, solo kills,
        /// gold, CS, damage, game score, how many kills were last hits on a fight someone else started, kills by phase,
        /// and how the killer's own mode looked at the kill (gank / fight / lane / jungle).
        /// </summary>
        public static string Roles(int n = 20, int level = 78, int seed = 9100)
        {
            var rng = new System.Random(seed);
            float[] k = new float[5], d = new float[5], a = new float[5], solo = new float[5], gold = new float[5], cs = new float[5], dmg = new float[5], score = new float[5];
            float[] ksEarly = new float[5], lvl10 = new float[5], gold10 = new float[5];
            var how = new Dictionary<string, int>[5]; for (int i = 0; i < 5; i++) how[i] = new Dictionary<string, int>();
            // recalls: started, finished, cut off by damage, deaths within 8 s of a cut-off recall
            float[] rStart = new float[5], rDone = new float[5], rCut = new float[5], rDied = new float[5];
            float[] gankLane = new float[3], gankWon = new float[3], gankLost = new float[3]; var gankOn = new Dictionary<Unit, (Unit t, float at)>(); float[] jgSide = new float[3]; float minutes = 0;
            int games = 0;
            for (int g = 0; g < n; g++)
            {
                var sim = new MatchSim(new[] { Team(level), Team(level) }, new[] { RandomComp(rng), RandomComp(rng) }, seed + g);
                bool at10 = false;
                var prevR = new Dictionary<Unit, float>(); var cutAt = new Dictionary<Unit, float>(); var prevG = new Dictionary<Unit, Unit>(); var gStart = new Dictionary<Unit, float>();
                while (!sim.over && sim.time < MatchSim.TimeCap)
                {
                    sim.Step();
                    foreach (var t in sim.teams) foreach (var u in t)
                    {
                        float pr = prevR.TryGetValue(u, out var q) ? q : 0f;
                        if (pr <= 0 && u.recallT > 0) rStart[u.slot]++;
                        if (pr > MatchSim.Dt * 1.5f && u.recallT <= 0 && u.alive && !Map.InFountain(u.pos, u.team)) { rCut[u.slot]++; cutAt[u] = sim.time; }
                        prevR[u] = u.recallT;
                        if (u.slot == 1)
                        {
                            var gt = u.brain.LastGank;
                            if (gt != null && gt.brain.Lane >= 0 && (!gStart.TryGetValue(u, out var gs0) || gs0 != u.brain.GankStarted)) { gankLane[gt.brain.Lane]++; gankOn[u] = (gt, sim.time); }
                            gStart[u] = u.brain.GankStarted;
                            if (u.alive && sim.time < 900f && (u.pos - Map.Fountain(u.team)).magnitude > 12f) jgSide[Vision.SideLane(u.pos)] += MatchSim.Dt;
                        }
                    }
                    if (!at10 && sim.time >= 600f)
                    {
                        at10 = true;
                        foreach (var t in sim.teams) foreach (var u in t) { lvl10[u.slot] += u.level; gold10[u.slot] += u.gold; }
                    }
                    foreach (var e in sim.events)
                    {
                        if (e.type == Ev.Recall && e.x != null && e.x.IsChamp) rDone[e.x.slot]++;
                        if (e.type == Ev.Kill && e.y != null && e.y.IsChamp)
                            foreach (var kv in gankOn.ToList())
                            {
                                if (sim.time - kv.Value.at > 22f) { gankOn.Remove(kv.Key); continue; }
                                int gl = kv.Value.t.brain.Lane; if (gl < 0) continue;
                                if (e.y == kv.Value.t) { gankWon[gl]++; gankOn.Remove(kv.Key); }
                                else if (e.y == kv.Key) { gankLost[gl]++; gankOn.Remove(kv.Key); }
                            }
                        if (e.type == Ev.Kill && e.y != null && e.y.IsChamp && cutAt.TryGetValue(e.y, out var ct) && sim.time - ct < 8f) { rDied[e.y.slot]++; cutAt.Remove(e.y); }
                        if (e.type != Ev.Kill || e.y == null || !e.y.IsChamp || e.x == null || !e.x.IsChamp) continue;
                        var src = e.x; var v = e.y;
                        if (sim.time < 600) ksEarly[src.slot]++;
                        string m = src.brain.mode.ToString();
                        if (src.brain.GankTarget != null) m = "gank";
                        int helpers = 0; bool jgHelp = false;
                        foreach (var al in sim.teams[src.team]) if (al != src && sim.time - v.hitBy[al.cid] < 8f) { helpers++; if (al.slot == 1) jgHelp = true; }
                        string key = $"{m}/{(helpers == 0 ? "solo" : helpers + "h")}" + (src.slot != 1 && jgHelp ? "+jg" : "") + $" v{v.slot}";
                        if (src.slot == 1) key = $"{m}/{(helpers == 0 ? "solo" : helpers + "h")} v{v.slot}";
                        how[src.slot][key] = how[src.slot].TryGetValue(key, out var c) ? c + 1 : 1;
                    }
                    sim.events.Clear();
                }
                games++; minutes += sim.time / 60f;
                foreach (var t in sim.teams) foreach (var u in t)
                {
                    k[u.slot] += u.kills; d[u.slot] += u.deaths; a[u.slot] += u.assists; solo[u.slot] += u.soloKills;
                    gold[u.slot] += u.gold; cs[u.slot] += u.cs; dmg[u.slot] += u.dmgDealt; score[u.slot] += sim.GameScore(u);
                }
            }
            float per = games * 2f;
            var sb = new StringBuilder($"{games} games, per player per game\nslot   K     D     A    solo  K<10m  gold   cs   dmg    score  kill modes\n");
            string[] nm = { "TOP", "JG ", "MID", "BOT", "SUP" };
            for (int i = 0; i < 5; i++)
                sb.Append($"{nm[i]}  {k[i] / per,4:0.0}  {d[i] / per,4:0.0}  {a[i] / per,4:0.0}  {solo[i] / per,4:0.0}  {ksEarly[i] / per,4:0.0}  {gold[i] / per,5:0}  {cs[i] / per,4:0}  {dmg[i] / per,6:0}  {score[i] / per,4:0.00}  @10m Lv{lvl10[i] / per:0.0} {gold10[i] / per:0}g  "
                          + string.Join(" ", how[i].OrderByDescending(x => x.Value).Take(i == 1 ? 14 : 6).Select(x => $"{x.Key}:{x.Value}")) + "\n");
            sb.Append($"game {minutes / games:0.0} min, kills {k.Sum() * 2f / per:0.0}\nrecalls per player: started / done / cut by damage / died after a cut\n");
            for (int i = 0; i < 5; i++) sb.Append($"{nm[i]}  {rStart[i] / per:0.0} / {rDone[i] / per:0.0} / {rCut[i] / per:0.0} / {rDied[i] / per:0.00}\n");
            float gt2 = Mathf.Max(1f, gankLane.Sum()), js = Mathf.Max(1f, jgSide.Sum());
            sb.Append($"jungler ganks per game (target killed / jungler killed): top {gankLane[0] / per:0.0} ({gankWon[0] / per:0.0}/{gankLost[0] / per:0.0})  mid {gankLane[1] / per:0.0} ({gankWon[1] / per:0.0}/{gankLost[1] / per:0.0})  bot {gankLane[2] / per:0.0} ({gankWon[2] / per:0.0}/{gankLost[2] / per:0.0})   time (0-15 min, out of base): top side {jgSide[0] / js:P0}  mid {jgSide[1] / js:P0}  bot side {jgSide[2] / js:P0}\n");
            Debug.Log("ROLES " + sb);
            return sb.ToString();
        }

        /// <summary>Laning phase (0-10 min) by lane: champion damage dealt, lane kills (killer and victim both of
        /// that lane), deaths, cs and gold at 10, per player.</summary>
        public static string Laning(int n = 8, int level = 78, int seed = 9100)
        {
            var rng = new System.Random(seed);
            float[] dmg = new float[5], laneK = new float[5], dth = new float[5], cs = new float[5], gold = new float[5], lvl = new float[5]; float[] behind = new float[5], behindN = new float[5], trades = new float[5];
            for (int g = 0; g < n; g++)
            {
                var sim = new MatchSim(new[] { Team(level), Team(level) }, new[] { RandomComp(rng), RandomComp(rng) }, seed + g);
                sim.recordEvents = true;
                while (!sim.over && sim.time < 600f)
                {
                    sim.Step();
                    foreach (var e in sim.events)
                    {
                        if (e.type != Ev.Kill || e.y == null || !e.y.IsChamp) continue;
                        dth[e.y.slot]++;
                        if (e.x != null && e.x.IsChamp && Map.LaneOf(e.x.slot) == Map.LaneOf(e.y.slot) && e.x.slot != 1) laneK[e.x.slot]++;
                    }
                    sim.events.Clear();
                    // how far behind our wave front a laner stands while laning (metres along the lane)
                    foreach (var t in sim.teams) foreach (var u in t)
                    {
                        int l = Map.LaneOf(u.slot);
                        if (l < 0 || !u.alive || u.brain.mode != Mode.Lane) continue;
                        float front = -1;
                        foreach (var m in sim.minions) if (m.alive && m.team == u.team && m.lane == l) front = Mathf.Max(front, Map.Progress(l, u.team, m.pos, out _));
                        if (front < 0) continue;
                        float me = Map.Progress(l, u.team, u.pos, out float off);
                        if (off > 6f) continue;
                        behind[u.slot] += front - me; behindN[u.slot]++;
                    }
                }
                foreach (var t in sim.teams) foreach (var u in t) trades[u.slot] += u.brain.TradesMine;
                foreach (var t in sim.teams) foreach (var u in t) { dmg[u.slot] += u.dmgDealt; cs[u.slot] += u.cs; gold[u.slot] += u.gold; lvl[u.slot] += u.level; }
            }
            float per = n * 2f;
            var sb = new StringBuilder($"Laning 0-10 min, {n} games, per player\nslot  champ dmg  lane kills  deaths  cs   gold  level\n");
            string[] nm = { "TOP", "JG ", "MID", "BOT", "SUP" };
            for (int i = 0; i < 5; i++) sb.Append($"{nm[i]}   behind wave {behind[i] / Mathf.Max(1, behindN[i]),4:0.0} m  trades {trades[i] / per,4:0.0}   {dmg[i] / per,6:0}     {laneK[i] / per,4:0.00}     {dth[i] / per,4:0.00}  {cs[i] / per,4:0}  {gold[i] / per,5:0}  {lvl[i] / per:0.0}\n");
            return sb.ToString();
        }

        // ---------------------------------------------------------------- what decides who gets the kills
        struct KillRow { public int role; public float kills, deaths, skill, opp, rank, patch, dmg, gold; public int cls; public bool topKiller; }
        static readonly List<KillRow> killRows = new List<KillRow>();
        static readonly float[,] sit = new float[5, 4], sitV = new float[5, 4], duelV = new float[5, 5], duelMode = new float[5, 8];
        static readonly List<float[]> gs = new List<float[]>();
        static int ReadySkills(Unit x) { int n = 0; foreach (var ab in new[] { x.champ.skill, x.champ.skill2, x.champ.ult }) if (ab != null && x.CdOf(ab) <= 0 && (ab != x.champ.ult || x.level >= Brain.UltLevel)) n++; return n; }
        static readonly Dictionary<string, int> gkLane = new Dictionary<string, int>();
        static readonly float[] gk = new float[3], gkJg = new float[3], gkLn = new float[3];
        static float gkLnHp, gkLnDist;
        static readonly Dictionary<string, int> jgWhy = new Dictionary<string, int>();
        static readonly List<float> jgFight = new List<float>(), jgTower = new List<float>(), jgChase = new List<float>(), jgGank = new List<float>(), jgWhere = new List<float>();
        static readonly float[] duelHp = new float[5], duelN = new float[5], duelFull = new float[5];
        static readonly float[] killShare = new float[5], killN = new float[5], mostDmg = new float[5], ownKills = new float[5], stolen = new float[5];

        /// <summary>
        /// What decides kills: every player gets a random level 60-92 (all stats near it), every picked champion a
        /// random patch power 0.88-1.12, random comps. Per player: kills against role, skill gap to the lane opponent
        /// (same slot), rank of skill inside the team, and patch. Results add up across calls (reset = start over);
        /// keep n <= 6 a call.
        /// </summary>
        public static string Drivers(int n = 6, int seed = 7000, bool reset = false)
        {
            if (reset) { killRows.Clear(); foreach (var a in new[] { killShare, killN, mostDmg, ownKills, stolen }) System.Array.Clear(a, 0, 5); System.Array.Clear(sit, 0, 20); System.Array.Clear(sitV, 0, 20); System.Array.Clear(duelV, 0, 25); System.Array.Clear(duelMode, 0, 40); System.Array.Clear(duelHp, 0, 5); System.Array.Clear(duelN, 0, 5); System.Array.Clear(duelFull, 0, 5); jgTower.Clear(); jgChase.Clear(); jgFight.Clear(); jgWhy.Clear(); gkLane.Clear(); gs.Clear(); System.Array.Clear(gk, 0, 3); System.Array.Clear(gkJg, 0, 3); System.Array.Clear(gkLn, 0, 3); gkLnHp = gkLnDist = 0; jgGank.Clear(); jgWhere.Clear(); }
            var rng = new System.Random(seed);
            for (int g = 0; g < n; g++)
            {
                var lv = new float[2, 5];
                var teams = new List<PlayerData>[2];
                for (int t = 0; t < 2; t++)
                {
                    teams[t] = new List<PlayerData>();
                    for (int sl = 0; sl < 5; sl++)
                    {
                        int b = 60 + rng.Next(33); lv[t, sl] = b;
                        var pd = Pro(b, sl);
                        for (int i = 0; i < PlayerData.StatCount; i++) pd.stats[i] = Mathf.Clamp(b + rng.Next(7) - 3, 1, 99);
                        teams[t].Add(pd);
                    }
                }
                var comps = new[] { RandomComp(rng), RandomComp(rng) };
                var patch = new float[2, 5];
                for (int t = 0; t < 2; t++) for (int sl = 0; sl < 5; sl++) { patch[t, sl] = 0.88f + 0.24f * (float)rng.NextDouble(); Champions.All[comps[t][sl]].patch = patch[t, sl]; }
                var sim = new MatchSim(teams, comps, seed * 31 + g);
                var hist = new float[10, 12]; int hTick = 0; var retreatAt = new float[10]; for (int i = 0; i < 10; i++) retreatAt[i] = -1;
                var snap = new float[10, 10, 10]; var readyAt = new int[10, 10]; var readyMate = new int[10, 10, 5];
                var prevHit = new float[10, 10]; var engage = new float[10, 10]; for (int i = 0; i < 10; i++) for (int j = 0; j < 10; j++) { prevHit[i, j] = -99; engage[i, j] = -99; }
                while (!sim.over && sim.time < MatchSim.TimeCap)
                {
                    sim.Step();
                    if (++hTick % 20 == 0) foreach (var tm in sim.teams) foreach (var q in tm) hist[q.cid, (hTick / 20) % 12] = q.alive ? q.HpPct : 0f;
                    foreach (var tm in sim.teams) foreach (var q in tm)
                    {
                        if (q.alive) { bool rt = q.brain.mode == Mode.Retreat; if (rt && retreatAt[q.cid] < 0) retreatAt[q.cid] = sim.time; if (!rt) retreatAt[q.cid] = -1; }
                        for (int k = 0; k < 10; k++)
                        {
                            if (q.hitBy[k] > prevHit[q.cid, k] && q.hitBy[k] - prevHit[q.cid, k] > 6f)
                            {
                                engage[q.cid, k] = q.hitBy[k];
                                for (int k2 = 0; k2 < 10; k2++) snap[q.cid, k, k2] = q.dmgTot[k2];
                                var at = sim.teams[k / 5][k % 5];
                                readyAt[q.cid, k] = ReadySkills(at);
                                foreach (var mate in sim.teams[k / 5]) readyMate[q.cid, k, mate.slot] = ReadySkills(mate);
                            }
                            prevHit[q.cid, k] = q.hitBy[k];
                        }
                    }
                    foreach (var e in sim.events)
                    {
                        if (e.type != Ev.Kill || e.y == null || !e.y.IsChamp || e.x == null || !e.x.IsChamp) continue;
                        float tot = 0, top = 0; int topK = -1;
                        for (int k = 0; k < 10; k++) { tot += e.y.dmgBy[k]; if (e.y.dmgBy[k] > top) { top = e.y.dmgBy[k]; topK = k; } }
                        if (tot <= 0) continue;
                        int r = e.x.slot;
                        killShare[r] += e.y.dmgBy[e.x.cid] / tot; killN[r]++;
                        if (topK >= 0) mostDmg[topK % 5]++;
                        if (topK == e.x.cid) ownKills[r]++;
                        if (e.y.dmgBy[e.x.cid] / tot < 0.25f) stolen[r]++;
                        // a fight our jungler is in, next to the laner whose lane it is: who finished it, and what was the laner doing?
                        {
                            var kt = sim.teams[e.x.team]; var jg = kt[1];
                            Unit ln = null; float lnd = 99f;
                            foreach (var q in kt) if (q.slot != 1 && q.alive && q.brain.Lane >= 0 && q.brain.Lane == e.y.brain.Lane && q.slot != 4) { float dd = (q.pos - e.y.pos).magnitude; if (dd < lnd) { lnd = dd; ln = q; } }
                            if (jg.alive && e.y.dmgBy[jg.cid] > tot * 0.1f && ln != null && lnd < 14f && e.y.brain.Lane >= 0)
                            {
                                int who = e.x == jg ? 0 : e.x == ln ? 1 : 2;
                                {
                                    int v = e.y.cid;
                                    float win = sim.time - engage[v, jg.cid];
                                    if (win > 0.05f && win < 30f)
                                    {
                                        float jgIn = e.y.dmgTot[jg.cid] - snap[v, jg.cid, jg.cid], lnIn = e.y.dmgTot[ln.cid] - snap[v, jg.cid, ln.cid], lnBefore = snap[v, jg.cid, ln.cid];
                                        gs.Add(new[] { win, jgIn, lnIn, lnBefore, readyMate[v, jg.cid, 1], readyMate[v, jg.cid, ln.slot],
                                            jg.ad * jg.atkSpeed + Brain.SkillDps(sim, jg), ln.ad * ln.atkSpeed + Brain.SkillDps(sim, ln), jg.level - ln.level, jg.gold - ln.gold, e.y.HpPct, who,
                                            jg.ad * jg.atkSpeed, ln.ad * ln.atkSpeed });
                                    }
                                }
                                gk[who]++;
                                gkJg[who] += e.y.dmgBy[jg.cid] / tot; gkLn[who] += e.y.dmgBy[ln.cid] / tot;
                                if (who == 0)
                                {
                                    string st = ln.brain.target == e.y ? "on him" : ln.brain.target != null && ln.brain.target.kind == Kind.Minion ? "farming" : ln.brain.target != null ? "other target" : "no target";
                                    st += "/" + ln.brain.mode + (lnd > ln.range + e.y.radius + 0.5f ? " out of range" : " in range");
                                    gkLane[st] = gkLane.TryGetValue(st, out var gc) ? gc + 1 : 1;
                                    gkLnHp += ln.HpPct; gkLnDist += lnd;
                                }
                            }
                        }
                        int near = 0; foreach (var tm in sim.teams) foreach (var q in tm) if (q.alive && q != e.y && (q.pos - e.y.pos).sqrMagnitude < 14f * 14f) near++;
                        int hitters = 0; for (int k = 0; k < 10; k++) if (e.y.dmgBy[k] > tot * 0.1f) hitters++;
                        int sc = near >= 5 ? 3 : hitters >= 2 ? (near >= 3 ? 2 : 1) : 0;   // 0 one on one, 1 two on one, 2 skirmish, 3 teamfight
                        sit[r, sc]++; sitV[e.y.slot, sc]++;
                        if (sc == 0)
                        {
                            float was = hist[e.y.cid, ((hTick / 20) + 2) % 12];   // ~10 s ago
                            duelV[r, e.y.slot]++; duelHp[r] += was; duelN[r]++; if (was > 0.7f) duelFull[r]++;
                            duelMode[r, (int)e.y.brain.mode]++;
                            if (r == 1)
                            {
                                Unit tw = null; float td = 999f;
                                foreach (var st in sim.structures) if (st.alive && st.team == e.y.team && st.kind == Kind.Tower) { float dd = (st.pos - e.y.pos).magnitude; if (dd < td) { td = dd; tw = st; } }
                                jgTower.Add(td);
                                jgChase.Add(retreatAt[e.y.cid] >= 0 ? sim.time - retreatAt[e.y.cid] : -1f);
                                jgFight.Add(sim.time - engage[e.y.cid, e.x.cid]);
                                string wk = e.x.brain.mode == Mode.Fight ? e.x.brain.StartWhy ?? "?" : e.x.brain.mode.ToString();
                                jgWhy[wk] = jgWhy.TryGetValue(wk, out var wc) ? wc + 1 : 1;
                                jgGank.Add(e.x.brain.GankTarget == e.y ? 1 : 0);
                                jgWhere.Add(Vision.SideLane(e.y.pos) * 10 + (Terrain.IsForest(e.y.pos) ? 1 : 0));
                            }
                        }
                    }
                    sim.events.Clear();
                }
                foreach (var c in Champions.All) c.patch = 1f;
                for (int t = 0; t < 2; t++)
                {
                    int most = -1; float mk = -1;
                    foreach (var u in sim.teams[t]) if (u.kills > mk) { mk = u.kills; most = u.slot; }
                    foreach (var u in sim.teams[t])
                    {
                        int rank = 0; for (int o = 0; o < 5; o++) if (lv[t, o] > lv[t, u.slot]) rank++;
                        killRows.Add(new KillRow { role = u.slot, kills = u.kills, deaths = u.deaths, skill = lv[t, u.slot], opp = lv[1 - t, u.slot], rank = rank, patch = patch[t, u.slot], topKiller = u.slot == most, cls = (int)u.champ.role, dmg = u.dmgDealt, gold = u.gold });
                    }
                }
            }
            return DriversReport();
        }

        public static string DriversReport()
        {
            var R = killRows; if (R.Count == 0) return "no games";
            string[] nm = { "TOP", "JG ", "MID", "BOT", "SUP" };
            string Avg(IEnumerable<KillRow> x) { var l = x.ToList(); return l.Count == 0 ? "  -  " : $"{l.Average(r => r.kills),4:0.0} ({l.Count,3})"; }
            var sb = new StringBuilder($"Drivers: {R.Count / 10} games, kills per player (samples)\n");
            sb.AppendLine("role  all         gap<=-12    gap~0       gap>=+12    best on team  worst on team  patch<0.95  patch>1.05");
            for (int r = 0; r < 5; r++)
            {
                var x = R.Where(q => q.role == r);
                sb.AppendLine($"{nm[r]}  {Avg(x)}  {Avg(x.Where(q => q.skill - q.opp <= -12))}  {Avg(x.Where(q => Mathf.Abs(q.skill - q.opp) < 6))}  {Avg(x.Where(q => q.skill - q.opp >= 12))}  {Avg(x.Where(q => q.rank == 0))}    {Avg(x.Where(q => q.rank == 4))}     {Avg(x.Where(q => q.patch < 0.95f))}  {Avg(x.Where(q => q.patch > 1.05f))}");
            }
            // least squares: kills ~ role + gap + own-rank + patch
            int F = 8; var A = new double[F, F + 1];
            foreach (var q in R)
            {
                var f = new double[F];
                f[q.role] = 1; f[5] = (q.skill - q.opp) / 10.0; f[6] = q.rank == 0 ? 1 : 0; f[7] = (q.patch - 1) * 10.0;
                for (int i = 0; i < F; i++) { for (int j = 0; j < F; j++) A[i, j] += f[i] * f[j]; A[i, F] += f[i] * q.kills; }
            }
            for (int c = 0; c < F; c++)
            {
                int pv = c; for (int r = c + 1; r < F; r++) if (System.Math.Abs(A[r, c]) > System.Math.Abs(A[pv, c])) pv = r;
                for (int j = 0; j <= F; j++) { var t = A[c, j]; A[c, j] = A[pv, j]; A[pv, j] = t; }
                for (int r = 0; r < F; r++) if (r != c) { var m = A[r, c] / A[c, c]; for (int j = 0; j <= F; j++) A[r, j] -= m * A[c, j]; }
            }
            var w = new double[F]; for (int i = 0; i < F; i++) w[i] = A[i, F] / A[i, i];
            sb.AppendLine($"fit: base kills TOP {w[0]:0.0} JG {w[1]:0.0} MID {w[2]:0.0} BOT {w[3]:0.0} SUP {w[4]:0.0}; per +10 levels over the lane opponent {w[5]:+0.00;-0.00}; best on team {w[6]:+0.00;-0.00}; per +0.10 patch {w[7]:+0.00;-0.00}");
            sb.AppendLine("who did the damage: role  kills  did most of the damage  share of the victim's damage  kills with < 25% of it");
            for (int r = 0; r < 5; r++)
                sb.AppendLine($"  {nm[r]}  {killN[r] / (R.Count / 2f):0.0}  {mostDmg[r] / (R.Count / 2f):0.0}  {killShare[r] / Mathf.Max(1, killN[r]):P0}  {stolen[r] / Mathf.Max(1, killN[r]):P0}");
            float games = R.Count / 10f;
            sb.AppendLine("kills (champion damage k) by champion class x role:");
            for (int c = 0; c < 6; c++)
                sb.AppendLine($"  {((Role)c),-9}" + string.Join("", Enumerable.Range(0, 5).Select(r => { var l = R.Where(q => q.cls == c && q.role == r).ToList(); return l.Count == 0 ? "        -        " : $"  {nm[r]} {l.Average(q => q.kills),4:0.0} ({l.Average(q => q.dmg) / 1000f:0}k, {l.Count})"; })));
            sb.AppendLine("kills per team per game by situation (killer role / victim role): 1v1, 2v1, skirmish (3-4 near), teamfight (5+ near)");
            for (int r = 0; r < 5; r++)
                sb.AppendLine($"  {nm[r]}  " + string.Join("  ", Enumerable.Range(0, 4).Select(c => $"{sit[r, c] / games / 2:0.00}/{sitV[r, c] / games / 2:0.00}")));
            sb.AppendLine("1v1 kills: victims by role, victim's health 10 s before, share that were > 70% then, victim's mode at death");
            for (int r = 0; r < 5; r++)
                sb.AppendLine($"  {nm[r]}  " + string.Join(" ", Enumerable.Range(0, 5).Select(v => $"{nm[v].Trim()}:{duelV[r, v]:0}")) + $"  hp {duelHp[r] / Mathf.Max(1, duelN[r]):P0}  full {duelFull[r] / Mathf.Max(1, duelN[r]):P0}  "
                    + string.Join(" ", Enumerable.Range(0, 8).Where(m => duelMode[r, m] > 0).Select(m => $"{(Mode)m}:{duelMode[r, m]:0}")));
            if (jgTower.Count > 0)
            {
                var ch = jgChase.Where(x => x >= 0).OrderBy(x => x).ToList();
                sb.AppendLine($"jungler solo kills ({jgTower.Count}): victim's own tower within 10 m {100f * jgTower.Count(x => x < 10f) / jgTower.Count:0}%, 10-25 m {100f * jgTower.Count(x => x >= 10f && x < 25f) / jgTower.Count:0}%, further {100f * jgTower.Count(x => x >= 25f) / jgTower.Count:0}%;"
                    + $" in a gank {100f * jgGank.Average():0}%; in forest {100f * jgWhere.Count(x => x % 10 == 1) / jgWhere.Count:0}%; ran for (median) {(ch.Count > 0 ? ch[ch.Count / 2] : 0):0.0}s, p75 {(ch.Count > 0 ? ch[ch.Count * 3 / 4] : 0):0.0}s ({ch.Count} ran); why: " + string.Join(", ", jgWhy.OrderByDescending(x => x.Value).Select(x => x.Key + " " + x.Value)) + $"; first hit to death median {jgFight.OrderBy(x => x).ElementAt(jgFight.Count / 2):0.0}s, p25 {jgFight.OrderBy(x => x).ElementAt(jgFight.Count / 4):0.0}s, p75 {jgFight.OrderBy(x => x).ElementAt(jgFight.Count * 3 / 4):0.0}s");
            }
            if (gk.Sum() > 0)
            {
                string[] wn = { "jungler", "laner", "someone else" };
                sb.AppendLine("kills with our jungler in it and our laner of that lane within 14 m: " + string.Join(", ", Enumerable.Range(0, 3).Select(w => $"{wn[w]} {gk[w]:0} (jg dmg {gkJg[w] / Mathf.Max(1, gk[w]):P0}, laner dmg {gkLn[w] / Mathf.Max(1, gk[w]):P0})")));
                sb.AppendLine($"  when the jungler took it, the laner was: " + string.Join(", ", gkLane.OrderByDescending(x => x.Value).Select(x => x.Key + " " + x.Value)) + $"; laner health {gkLnHp / Mathf.Max(1, gk[0]):P0}, {gkLnDist / Mathf.Max(1, gk[0]):0.0} m away");
            }
            if (gs.Count > 0)
            {
                float GA(int i) => gs.Average(x => x[i]);
                sb.AppendLine($"jungle-helped kills, from the jungler's first hit ({gs.Count}): lasts {GA(0):0.0}s; damage in it jungler {GA(1):0} / laner {GA(2):0} (dps {gs.Average(x => x[1] / x[0]):0} / {gs.Average(x => x[2] / x[0]):0}); laner's damage on him before the jungler came {GA(3):0}");
                sb.AppendLine($"  spells ready when the jungler came: jungler {GA(4):0.0} / laner {GA(5):0.0}; kit damage a second (autos + spells) jungler {GA(6):0} / laner {GA(7):0} (autos alone {GA(12):0} / {GA(13):0}); jungler level {GA(8):+0.0;-0.0} vs laner, gold {GA(9):+0;-0}");
            }
            var tops = R.Where(q => q.topKiller).ToList();
            sb.AppendLine("team's top killer by role: " + string.Join("  ", Enumerable.Range(0, 5).Select(r => $"{nm[r].Trim()} {100f * tops.Count(q => q.role == r) / tops.Count:0}%"))
                + $";  was the team's best player {100f * tops.Count(q => q.rank == 0) / tops.Count:0}% (chance 20%)");
            return sb.ToString();
        }

        /// <summary>
        /// One star against one weak player in the same role (everyone else `mid`, same champions both sides, sides
        /// swapped every game): the star's and the weak player's kills / deaths / CS and gold at 10 min, their
        /// share of their team's kills, and the star team's win rate. Keep n <= 8 a call.
        /// </summary>
        public static string Star(int slot, int hi = 92, int lo = 60, int mid = 75, int n = 8, int seed = 500)
        {
            var rng = new System.Random(seed + slot * 97);
            float[] k = new float[2], d = new float[2], cs10 = new float[2], g10 = new float[2], share = new float[2], kOther = new float[2];
            int wins = 0;
            for (int g = 0; g < n; g++)
            {
                var comp = RandomComp(rng);
                bool starBlue = g % 2 == 0;
                var star = Team(mid); var weak = Team(mid);
                star[slot] = Pro(hi, slot); weak[slot] = Pro(lo, slot);
                var sim = new MatchSim(starBlue ? new[] { star, weak } : new[] { weak, star }, new[] { comp, comp }, seed + g);
                int st = starBlue ? 0 : 1;
                bool at10 = false;
                while (!sim.over && sim.time < MatchSim.TimeCap)
                {
                    sim.Step(); sim.events.Clear();
                    if (!at10 && sim.time >= 600f) { at10 = true; for (int t = 0; t < 2; t++) { var u = sim.teams[t == 0 ? st : 1 - st][slot]; cs10[t] += u.cs; g10[t] += u.gold; } }
                }
                if (sim.winner == st) wins++;
                for (int t = 0; t < 2; t++)
                {
                    var team = sim.teams[t == 0 ? st : 1 - st]; var u = team[slot];
                    k[t] += u.kills; d[t] += u.deaths;
                    float tk = team.Sum(x => (float)x.kills); share[t] += tk > 0 ? u.kills / tk : 0.2f;
                    kOther[t] += team.Where(x => x.slot != slot).Average(x => (float)x.kills);
                }
            }
            string[] nm = { "TOP", "JG", "MID", "BOT", "SUP" };
            string Row(int t) => $"K {k[t] / n:0.0} D {d[t] / n:0.0}  CS@10 {cs10[t] / n:0}  gold@10 {g10[t] / n:0}  share of team kills {share[t] / n:P0}  (teammates avg {kOther[t] / n:0.0} K)";
            return $"{nm[slot]} {hi} vs {lo} (rest {mid}), {n} games, star team wins {100f * wins / n:0}%\n  star: {Row(0)}\n  weak: {Row(1)}";
        }

        // ---------------------------------------------------------------- power curves and jungle classes
        static readonly float[,] curveK = new float[3, 3], curveTime = new float[3, 3];
        static readonly Dictionary<Role, float[]> jgClass = new Dictionary<Role, float[]>();   // games, wins, kills, deaths, cs10, level10, gold10, clear time of first 3 camps
        static int curveGames;
        static readonly float[] lateWin = new float[6];   // games / later-comp wins: under 14 min, 14-18, 18+

        /// <summary>
        /// Power curves: kills per champion-minute by curve in three phases (0-8, 8-14, 14+ min), and junglers by
        /// class (wins, K/D, CS / level / gold at 10). Equal players (78), random comps; adds up across calls.
        /// </summary>
        public static string CurveTest(int n = 6, int seed = 4400, bool reset = false)
        {
            if (reset) { System.Array.Clear(lateWin, 0, 6); System.Array.Clear(curveK, 0, 9); System.Array.Clear(curveTime, 0, 9); jgClass.Clear(); curveGames = 0; }
            var rng = new System.Random(seed);
            for (int g = 0; g < n; g++)
            {
                var sim = new MatchSim(new[] { Team(78), Team(78) }, new[] { RandomComp(rng), RandomComp(rng) }, seed * 7 + g);
                bool at10 = false;
                var at10v = new float[2, 3];
                while (!sim.over && sim.time < MatchSim.TimeCap)
                {
                    sim.Step();
                    int ph = sim.time < 480f ? 0 : sim.time < 840f ? 1 : 2;
                    foreach (var t in sim.teams) foreach (var u in t) curveTime[(int)u.champ.curve, ph] += MatchSim.Dt / 60f;
                    foreach (var e in sim.events) if (e.type == Ev.Kill && e.x != null && e.x.IsChamp && e.y != null && e.y.IsChamp) curveK[(int)e.x.champ.curve, ph]++;
                    sim.events.Clear();
                    if (!at10 && sim.time >= 600f) { at10 = true; for (int t = 0; t < 2; t++) { var j = sim.teams[t][1]; at10v[t, 0] = j.cs; at10v[t, 1] = j.level; at10v[t, 2] = j.gold; } }
                }
                curveGames++;
                {
                    int Sc(int t) => sim.teams[t].Sum(x => x.champ.curve == Curve.Late ? 1 : x.champ.curve == Curve.Early ? -1 : 0);
                    int d = Sc(0) - Sc(1);
                    if (d != 0)
                    {
                        int b = sim.time < 840f ? 0 : sim.time < 1080f ? 1 : 2;
                        lateWin[b * 2]++; if ((d > 0 ? 0 : 1) == sim.winner) lateWin[b * 2 + 1]++;
                    }
                }
                for (int t = 0; t < 2; t++)
                {
                    var j = sim.teams[t][1];
                    if (!jgClass.TryGetValue(j.champ.role, out var a)) jgClass[j.champ.role] = a = new float[8];
                    a[0]++; if (sim.winner == t) a[1]++; a[2] += j.kills; a[3] += j.deaths; a[4] += at10v[t, 0]; a[5] += at10v[t, 1]; a[6] += at10v[t, 2];
                }
            }
            var sb = new StringBuilder($"Curves ({curveGames} games): kills per champion-minute (x100)   0-8 min   8-14   14+\n");
            string[] cn = { "EARLY", "EVEN ", "LATE " };
            for (int c = 0; c < 3; c++) sb.AppendLine($"  {cn[c]}  " + string.Join("   ", Enumerable.Range(0, 3).Select(ph => $"{100f * curveK[c, ph] / Mathf.Max(1f, curveTime[c, ph]):0.0}")));
            sb.AppendLine("the later-scaling comp wins: " + string.Join(", ", new[] { "under 14 min", "14-18 min", "18+ min" }.Select((nm, b) => $"{nm} {100f * lateWin[b * 2 + 1] / Mathf.Max(1f, lateWin[b * 2]):0}% ({lateWin[b * 2]:0})")));
            sb.AppendLine("junglers by class: games  win%  K  D  CS@10  Lv@10  gold@10");
            foreach (var kv in jgClass.OrderBy(x => x.Key))
            {
                var a = kv.Value; float g = a[0];
                sb.AppendLine($"  {kv.Key,-9} {g,3:0}  {100f * a[1] / g,3:0}%  {a[2] / g:0.0}  {a[3] / g:0.0}  {a[4] / g:0}  {a[5] / g:0.0}  {a[6] / g:0}");
            }
            return sb.ToString();
        }

        /// <summary>Per champion class over n games (equal players 78, random comps): champion damage a minute,
        /// share of it from basic attacks, kills, deaths, win rate.</summary>
        public static string ClassTest(int n = 10, int seed = 6100)
        {
            var rng = new System.Random(seed);
            var d = new float[6, 6];   // count, dmg/min, autoDmg, kills, deaths, wins
            for (int g = 0; g < n; g++)
            {
                System.Array.Clear(MatchSim.AutoDmg, 0, 6); System.Array.Clear(MatchSim.SpellDmg, 0, 6);
                var sim = new MatchSim(new[] { Team(78), Team(78) }, new[] { RandomComp(rng), RandomComp(rng) }, seed + g);
                sim.RunToEnd();
                float min = sim.time / 60f;
                var cnt = new int[6];
                foreach (var t in sim.teams) foreach (var u in t) cnt[(int)u.champ.role]++;
                foreach (var t in sim.teams) foreach (var u in t)
                {
                    int r = (int)u.champ.role;
                    d[r, 0]++; d[r, 1] += u.dmgDealt / min; d[r, 3] += u.kills; d[r, 4] += u.deaths; if (sim.winner == u.team) d[r, 5]++;
                }
                for (int r = 0; r < 6; r++) { float tot = MatchSim.AutoDmg[r] + MatchSim.SpellDmg[r]; if (tot > 0) d[r, 2] += MatchSim.AutoDmg[r] / tot * cnt[r]; }
            }
            var sb = new StringBuilder($"ClassTest ({n} games): class  n  dmg/min  autos%  K  D  win%" + "\n");
            for (int r = 0; r < 6; r++) { float c = Mathf.Max(1, d[r, 0]); sb.AppendLine($"  {(Role)r,-9} {d[r, 0],3:0}  {d[r, 1] / c,5:0}  {100f * d[r, 2] / c,3:0}%  {d[r, 3] / c:0.0}  {d[r, 4] / c:0.0}  {100f * d[r, 5] / c:0}%"); }
            return sb.ToString();
        }

        // ---------------------------------------------------------------- per champion
        static float[,] champAcc;   // games, wins, kills, deaths, assists, dmg/min, gold/min, cs/min, dmg taken/min
        static int champGames;

        /// <summary>
        /// Every champion's record over n games (equal players at `level`, random lane-legal comps, both sides):
        /// win rate, K/D/A, damage, gold. Adds up across calls (reset = start over); keep n <= 12 a call.
        /// ChampReport() prints it, ChampJson() gives it for a page.
        /// </summary>
        public static string ChampTest(int n = 12, int seed = 8000, bool reset = false, int level = 78)
        {
            if (reset || champAcc == null || champAcc.GetLength(0) != Champions.Count) { champAcc = new float[Champions.Count, 9]; champGames = 0; }
            var rng = new System.Random(seed);
            for (int g = 0; g < n; g++)
            {
                var sim = new MatchSim(new[] { Team(level), Team(level) }, new[] { RandomComp(rng), RandomComp(rng) }, seed * 13 + g);
                sim.RunToEnd();
                float min = Mathf.Max(1f, sim.time / 60f);
                foreach (var t in sim.teams) foreach (var u in t)
                {
                    int c = u.champ.index;
                    champAcc[c, 0]++; if (sim.winner == u.team) champAcc[c, 1]++;
                    champAcc[c, 2] += u.kills; champAcc[c, 3] += u.deaths; champAcc[c, 4] += u.assists;
                    champAcc[c, 5] += u.dmgDealt / min; champAcc[c, 6] += u.gold / min; champAcc[c, 7] += u.cs / min; champAcc[c, 8] += u.dmgTaken / min;
                }
                champGames++;
            }
            return $"{champGames} games so far";
        }

        public static string ChampReport()
        {
            var sb = new StringBuilder($"ChampTest: {champGames} games" + "\n" + "champ  class  curve  games  win%  K  D  A  dmg/min  gold/min  taken/min" + "\n");
            foreach (int c in Enumerable.Range(0, Champions.Count).Where(i => champAcc[i, 0] > 0).OrderByDescending(i => champAcc[i, 1] / champAcc[i, 0]))
            {
                var d = Champions.Get(c); float g = champAcc[c, 0];
                sb.AppendLine($"{d.id} {d.role} {d.curve} {g:0} {100f * champAcc[c, 1] / g:0} {champAcc[c, 2] / g:0.0} {champAcc[c, 3] / g:0.0} {champAcc[c, 4] / g:0.0} {champAcc[c, 5] / g:0} {champAcc[c, 6] / g:0} {champAcc[c, 8] / g:0}");
            }
            return sb.ToString();
        }

        // ---------------------------------------------------------------- champion bench (threaded)
        static float[,] benchAcc;          // per champion: games, wins, dmg/min
        static int benchNext, benchDone, benchTotal, benchSeed, benchLevel;
        static volatile bool benchRunning;
        static readonly object benchLock = new object();
        static System.Diagnostics.Stopwatch benchClock;

        /// <summary>
        /// Every champion's win rate from `games` games run on background threads (equal players at `level`, random
        /// lane-legal comps). Returns at once; BenchStatus() shows progress, BenchReport() the table. Do not recompile
        /// while it runs (a domain reload kills the threads).
        /// </summary>
        public static string BenchStart(int games = 1000, int seed = 20000, int level = 78, int threads = 0)
        {
            if (benchRunning) return "already running: " + BenchStatus();
            if (threads <= 0) threads = Mathf.Max(1, System.Environment.ProcessorCount - 2);
            benchAcc = new float[Champions.Count, 3]; benchNext = 0; benchDone = 0; benchTotal = games; benchSeed = seed; benchLevel = level;
            // warm the shared tables on this thread first
            var warm = new MatchSim(new[] { Team(level), Team(level) }, new[] { RandomComp(new System.Random(1)), RandomComp(new System.Random(2)) }, 1);
            for (int i = 0; i < 40; i++) warm.Step();
            benchRunning = true; benchClock = System.Diagnostics.Stopwatch.StartNew();
            int alive = threads;
            for (int t = 0; t < threads; t++)
            {
                var th = new System.Threading.Thread(() =>
                {
                    try
                    {
                        while (true)
                        {
                            int g = System.Threading.Interlocked.Increment(ref benchNext) - 1;
                            if (g >= benchTotal || !benchRunning) break;
                            var rng = new System.Random(benchSeed + g * 7919);
                            var sim = new MatchSim(new[] { Team(benchLevel), Team(benchLevel) }, new[] { RandomComp(rng), RandomComp(rng) }, benchSeed + g);
                            sim.RunToEnd();
                            float min = Mathf.Max(1f, sim.time / 60f);
                            lock (benchLock)
                            {
                                foreach (var tm in sim.teams) foreach (var u in tm)
                                {
                                    int c = u.champ.index;
                                    benchAcc[c, 0]++; if (sim.winner == u.team) benchAcc[c, 1]++; benchAcc[c, 2] += u.dmgDealt / min;
                                }
                                benchDone++;
                            }
                        }
                    }
                    catch (System.Exception e) { Debug.LogError("Bench thread: " + e); }
                    finally { if (System.Threading.Interlocked.Decrement(ref alive) == 0) benchRunning = false; }
                }) { IsBackground = true };
                th.Start();
            }
            return $"started {games} games on {threads} threads";
        }

        public static void BenchStop() => benchRunning = false;

        public static string BenchStatus() => $"{benchDone}/{benchTotal} games, {(benchClock != null ? benchClock.Elapsed.TotalSeconds : 0):0}s{(benchRunning ? " (running)" : " (done)")}";

        /// <summary>Win rate table, worst to best; `out of band` lists champions outside lo..hi.</summary>
        public static string BenchReport(float lo = 45f, float hi = 55f)
        {
            var sb = new StringBuilder(BenchStatus() + "\n" + "id class curve games win% +-95% dmg/min" + "\n");
            var idx = Enumerable.Range(0, Champions.Count).Where(i => benchAcc[i, 0] > 0).OrderBy(i => benchAcc[i, 1] / benchAcc[i, 0]).ToList();
            foreach (int c in idx)
            {
                var d = Champions.Get(c); float g = benchAcc[c, 0], w = 100f * benchAcc[c, 1] / g;
                float ci = 196f * Mathf.Sqrt(0.25f / g);
                sb.AppendLine($"{d.id} {d.role} {d.curve} {g:0} {w:0.0} {ci:0.0} {benchAcc[c, 2] / g:0}");
            }
            var outLo = idx.Where(i => 100f * benchAcc[i, 1] / benchAcc[i, 0] < lo).Select(i => Champions.Get(i).id);
            var outHi = idx.Where(i => 100f * benchAcc[i, 1] / benchAcc[i, 0] > hi).Select(i => Champions.Get(i).id);
            sb.AppendLine($"below {lo}: {string.Join(", ", outLo)}" + "\n" + $"above {hi}: {string.Join(", ", outHi)}");
            return sb.ToString();
        }

        /// <summary>id:winrate:games for every champion (for tuning scripts).</summary>
        public static string BenchRaw() => string.Join(";", Enumerable.Range(0, Champions.Count).Where(i => benchAcc[i, 0] > 0)
            .Select(i => $"{Champions.Get(i).id}:{100f * benchAcc[i, 1] / benchAcc[i, 0]:0.0}:{benchAcc[i, 0]:0}"));

        /// <summary>
        /// A career run headless through the real season flow (window, regular season, playoffs, internationals,
        /// season end) with every series quick-simmed: your org's money, fans and results season by season.
        /// found = -1 inherit team `inherit`, else found an org in Division `found` (0 / 1) of NA. smart = the owner
        /// signs sponsors, hosts fan events and buys content / merch / training when there is money to spare.
        /// </summary>
        public static string CareerSim(int seasons = 3, int found = 1, bool smart = true, int seed = 555, int inherit = 0)
        {
            League.NewCareer(seed);
            var S = League.S;
            if (found >= 0) League.Found("Sim Org", "SIM", Color.white, 0, found); else League.Inherit(inherit);
            var sb = new StringBuilder($"CareerSim {(found >= 0 ? "founded in Div " + (found + 1) : "inherited " + League.Mine.name)}, {(smart ? "active" : "passive")} owner" + "\n");
            sb.AppendLine($"start: gold {League.Mine.gold} fans {League.Mine.fans} rating {League.TeamRating(S.myTeam):0}");
            for (int season = 0; season < seasons; season++)
            {
                if (S.phase == 3) League.CloseWindow();
                int me = S.myTeam;
                System.Action Owner = () =>
                {
                    if (!smart) return;
                    var m = League.Mine;
                    while (Business.SignSponsor(me)) { }
                    if (m.gold > 1500) Business.HostFanEvent(me);
                    int cc = Business.NextContentCost(m); if (cc > 0 && m.gold > cc + 2000) Business.UpgradeContent(me);
                    int mc = Business.NextMerchCost(m); if (mc > 0 && m.gold > mc + 2500 && m.fans > 800) Business.UpgradeMerch(me);
                    int tc = Business.NextTrainingCost(m); if (tc > 0 && m.gold > tc + 4000) Business.UpgradeTraining(me);
                };
                int startDiv = League.MyDiv;
                for (int w = 1; w <= League.Weeks; w++)
                {
                    S.week = w;
                    foreach (var f in S.fixtures.Where(x => !x.played && x.week == w).ToList()) LeagueSim.QuickSeries(f);
                    League.EndWeek(); Owner();
                }
                int place = League.Standings().IndexOf(me) + 1;
                S.week = League.Weeks + 1;
                League.StartPlayoffs();
                int guard = 0;
                while (!League.AllFinalsPlayed && guard++ < 20)
                {
                    foreach (var f in S.fixtures.Where(x => !x.played && x.region >= 0).ToList()) LeagueSim.QuickSeries(f);
                    League.EndWeek(); Owner(); League.MakeFinals(); S.week++;
                }
                for (int reg = 0; reg < Regions.Count; reg++) { int c = League.Champion(reg); League.T(c).titles++; League.T(c).gold += 1500; }
                Internationals.Start(S.week);
                S.phase = 4; guard = 0;
                while (!Internationals.AllDone && guard++ < 10)
                {
                    foreach (var f in S.fixtures.Where(x => !x.played && x.region < 0).ToList()) LeagueSim.QuickSeries(f);
                    League.EndWeek(); Owner();
                    if (!Internationals.AllDone) { Internationals.Advance(S.week + 1); S.week++; }
                }
                string intl = Internationals.Payout();
                string wc = Internationals.Champion(Internationals.Worlds) >= 0 ? League.T(Internationals.Champion(Internationals.Worlds)).tag : "-";
                string cup = Internationals.Champion(Internationals.Cup) >= 0 ? League.T(Internationals.Champion(Internationals.Cup)).tag : "-";
                S.phase = 2;
                var mm = League.Mine; var bk = Business.Budget(me);
                int goldBefore = mm.gold;
                League.NewSeason();
                sb.AppendLine($"S{season + 1}: Div {startDiv + 1} #{place} -> Div {League.MyDiv + 1}; gold {goldBefore} (after season-end prizes {League.Mine.gold}), fans {mm.fans}, sponsor {mm.org.sponsorTier}, content {mm.org.content}, merch {mm.org.merch}, training {mm.org.training}, net/wk {bk.Net} (sponsor {bk.sponsor} merch {bk.merch} rev {bk.revenue} wages {bk.wages}); worlds {wc}, cup {cup}{(intl != "" ? "; " + intl : "")}");
            }
            // how the AI orgs are doing
            var d1 = League.TeamsIn(0, 0).Select(t => League.T(t)).ToList(); var d2 = League.TeamsIn(0, 1).Select(t => League.T(t)).ToList();
            sb.AppendLine($"NA AI orgs now: Div 1 gold {d1.Min(t => t.gold)}-{d1.Max(t => t.gold)}, fans {d1.Min(t => t.fans)}-{d1.Max(t => t.fans)}; Div 2 gold {d2.Min(t => t.gold)}-{d2.Max(t => t.gold)}, fans {d2.Min(t => t.fans)}-{d2.Max(t => t.fans)}");
            return sb.ToString();
        }

        static int[] RandomComp(System.Random rng)
        {
            var used = new HashSet<int>(); var comp = new int[5];
            for (int slot = 0; slot < 5; slot++)
            {
                var pool = Champions.All.Where(c => c.Plays(slot) && !used.Contains(c.index)).ToList();
                var pick = pool[rng.Next(pool.Count)];
                used.Add(pick.index); comp[slot] = pick.index;
            }
            return comp;
        }

        public static string Mirror(int n = 24) => Mirror(n, 77, 0);

        /// <summary>Same as Mirror, from another seed and starting pair (to check a side lean isn't just these games).</summary>
        public static string Mirror(int n, int seed, int pairFrom)
        {
            int blue = 0; float kills = 0, len = 0, cap = 0;
            for (int i = 0; i < n; i++)
            {
                int pair = i / 2 + pairFrom;
                var a = Comps[pair % Comps.Length].Select(Id).ToArray();
                var b = Comps[(pair + 1 + (pair / Comps.Length) % (Comps.Length - 1)) % Comps.Length].Select(Id).ToArray();
                var c0 = i % 2 == 0 ? a : b; var c1 = i % 2 == 0 ? b : a;
                var sim = new MatchSim(new[] { Team(80), Team(80) }, new[] { c0, c1 }, seed + i);
                sim.RunToEnd();
                if (sim.winner == 0) blue++;
                kills += sim.score[0] + sim.score[1];
                len += sim.time;
                if (sim.time >= MatchSim.TimeCap) cap++;
            }
            string s = $"Mirror (Lv80): blue wins {100f * blue / n:0}%, kills/game {kills / n:0.0}, length {len / n / 60f:0.0} min, hit time cap {100f * cap / n:0}%";
            Debug.Log(s);
            return s;
        }

        public static string Champs(int n = 120)
        {
            var rng = new System.Random(5);
            int[] picks = new int[Champions.Count], wins = new int[Champions.Count];
            for (int i = 0; i < n; i++)
            {
                var used = new HashSet<int>();
                int[] Comp()
                {
                    var c = new int[5];
                    for (int sl = 0; sl < 5; sl++)
                    {
                        var pool = Enumerable.Range(0, Champions.Count).Where(x => Champions.Get(x).Plays(sl) && !used.Contains(x)).ToList();
                        c[sl] = pool[rng.Next(pool.Count)];
                        used.Add(c[sl]);
                    }
                    return c;
                }
                var c0 = Comp(); var c1 = Comp();
                var sim = new MatchSim(new[] { Team(78), Team(78) }, new[] { c0, c1 }, 9000 + i);
                sim.RunToEnd();
                foreach (var c in c0) { picks[c]++; if (sim.winner == 0) wins[c]++; }
                foreach (var c in c1) { picks[c]++; if (sim.winner == 1) wins[c]++; }
            }
            var sb = new StringBuilder("Champion win rates (random lane-legal comps, equal players):\n");
            foreach (var c in Champions.All.OrderByDescending(c => wins[c.index] / (float)Mathf.Max(1, picks[c.index])))
                sb.AppendLine($"  {c.name,-10} {c.role,-9} {100f * wins[c.index] / Mathf.Max(1, picks[c.index]):0}%  ({picks[c.index]})");
            Debug.Log(sb.ToString());
            return sb.ToString();
        }

        // ---- champion balance in chunks (one execute_code call can't run 200 games): ChampsAdd(35, k) a few times, then ChampsReport()
        static int[] cw, cp; static int chunkGames;

        public static string ChampsAdd(int n = 35, int seed = 0)
        {
            if (cw == null || cw.Length != Champions.Count) { cw = new int[Champions.Count]; cp = new int[Champions.Count]; chunkGames = 0; }
            var rng = new System.Random(9000 + seed);
            for (int g = 0; g < n; g++)
            {
                var c0 = RandomComp(rng); var c1 = RandomComp(rng);
                var sim = new MatchSim(new[] { Team(78), Team(78) }, new[] { c0, c1 }, 9000 + seed * 1000 + g);
                sim.recordEvents = false;
                sim.RunToEnd();
                for (int t = 0; t < 2; t++) foreach (int c in t == 0 ? c0 : c1) { cp[c]++; if (sim.winner == t) cw[c]++; }
                chunkGames++;
            }
            return $"{chunkGames} games so far";
        }

        public static string ChampsReport()
        {
            var sb = new StringBuilder($"Champion win rates over {chunkGames} games (random lane-legal comps, equal players):\n");
            foreach (Role r in System.Enum.GetValues(typeof(Role)))
            {
                int w = 0, p = 0;
                foreach (var c in Champions.All) if (c.role == r) { w += cw[c.index]; p += cp[c.index]; }
                sb.AppendLine($"  {r,-9} {100f * w / Mathf.Max(1, p):0}% ({p} picks)");
            }
            foreach (var c in Champions.All.OrderByDescending(c => cw[c.index] / (float)Mathf.Max(1, cp[c.index])))
                sb.AppendLine($"  {c.name,-10} {c.role,-9} {100f * cw[c.index] / Mathf.Max(1, cp[c.index]):0}%  ({cp[c.index]})");
            Debug.Log(sb.ToString());
            return sb.ToString();
        }

        public static string Drafts(int n = 4)
        {
            if (League.S == null) League.NewCareer(42);
            var sb = new StringBuilder();
            for (int i = 0; i < n; i++)
            {
                int a = i % 8, b = (i + 3) % 8;
                League.AiSetLineup(a); League.AiSetLineup(b);
                var d = DraftAI.AutoDraft(League.Starters(a), League.Starters(b), League.T(a).coach, League.T(b).coach);
                string P(int side) => string.Join(", ", d.Lineup(side).Select((c, k) => $"{Champions.SlotName[k]} {d.players[side][k].name}:{Champions.Get(c).name}({d.players[side][k].mastery[c]})"));
                sb.AppendLine($"{League.T(a).tag} bans {string.Join("/", d.bans[0].Select(c => Champions.Get(c).name))}: {P(0)}");
                sb.AppendLine($"{League.T(b).tag} bans {string.Join("/", d.bans[1].Select(c => Champions.Get(c).name))}: {P(1)}");
                sb.AppendLine();
            }
            Debug.Log(sb.ToString());
            return sb.ToString();
        }

        public static string Season()
        {
            League.NewCareer(1234);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            League.S.myTeam = 7;
            for (int w = 1; w <= League.Weeks; w++)
            {
                foreach (var f in League.S.fixtures.Where(x => x.week == w && !x.played).ToList()) LeagueSim.PlaySeries(f, true);
                League.EndWeek();
                League.S.week++;
            }
            var sb = new StringBuilder($"Season sim {sw.ElapsedMilliseconds} ms\n");
            foreach (var t in League.Standings())
                sb.AppendLine($"  {League.T(t).name,-14} {League.T(t).wins}-{League.T(t).losses}  rating {League.TeamRating(t):0}  coach {League.T(t).coach.draft}");
            Debug.Log(sb.ToString());
            return sb.ToString();
        }
    }
}
