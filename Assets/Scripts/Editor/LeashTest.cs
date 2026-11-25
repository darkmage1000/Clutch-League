using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace ClutchLeague.EditorTools
{
    /// <summary>
    /// Minion lane leash / monster camp leash (2026-11-25): runs n even games with the new rules (mode 0) or the old
    /// ones (Npc.TestOld bits: 1 minions, 2 monsters) and reports how far minions and monsters roam and how games go.
    /// </summary>
    public static class LeashTest
    {
        public static string Run(int mode, int seed, int n = 4, int level = 78)
        {
            var t = typeof(AiTest);
            var fl = BindingFlags.NonPublic | BindingFlags.Static;
            var team = t.GetMethod("Team", fl); var rc = t.GetMethod("RandomComp", fl);
            var rng = new System.Random(seed);
            Npc.TestOld = mode;
            long mt = 0, off3 = 0; float maxOff = 0, maxFar = 0;
            float mins = 0, kills = 0, towers = 0, drakes = 0, jg = 0, lane = 0;
            var per = new List<string>();
            try
            {
                for (int g = 0; g < n; g++)
                {
                    var sim = new MatchSim(new[] { (List<PlayerData>)team.Invoke(null, new object[] { level }), (List<PlayerData>)team.Invoke(null, new object[] { level }) },
                        new[] { (int[])rc.Invoke(null, new object[] { rng }), (int[])rc.Invoke(null, new object[] { rng }) }, seed + g);
                    sim.recordEvents = false;
                    while (!sim.over && sim.time < MatchSim.TimeCap + 1)
                    {
                        sim.Step();
                        foreach (var m in sim.minions)
                        {
                            if (!m.alive) continue;
                            Map.Progress(m.lane, m.team, m.pos, out float off);
                            mt++; if (off > 3f) off3++; if (off > maxOff) maxOff = off;
                        }
                        foreach (var u in sim.units)
                            if (u.alive && u.kind == Kind.Monster && u.npcTarget != null) maxFar = Mathf.Max(maxFar, (u.pos - u.home).magnitude);
                    }
                    mins += sim.time / 60f; kills += sim.score[0] + sim.score[1]; towers += sim.towersTaken[0] + sim.towersTaken[1];
                    drakes += sim.drakesTaken[0] + sim.drakesTaken[1];
                    jg += sim.teams[0][1].cs + sim.teams[1][1].cs;
                    foreach (var k in new[] { 0, 2, 3 }) lane += sim.teams[0][k].cs + sim.teams[1][k].cs;
                    per.Add((int)(sim.time / 60f) + "m");
                }
            }
            finally { Npc.TestOld = 0; }
            return $"mode {mode} seed {seed}: {string.Join(" ", per)} | {mins / n:0.0} min, kills {kills / n:0.0}, towers {towers / n:0.0}, drakes {drakes / n:0.0}, jg cs/min {jg / 2f / mins:0.0}, laner cs/min {lane / 6f / mins:0.0} | minions >3 m off lane {100.0 * off3 / Mathf.Max(1, mt):0.00}%, max {maxOff:0.0} m | monster chase max {maxFar:0.0} m";
        }

        /// <summary>
        /// Champions dying while a monster is on them (2026-11-25: "aggro drake then hide while it's still hitting till
        /// death"): per game, how many deaths happen as a monster's target, and how many the monster itself finishes.
        /// Mode adds Npc.TestOld bits 4 (monsters never switch) and 8 (champions ignore monsters on them).
        /// </summary>
        public static string MonsterDeaths(int mode, int seed, int n = 4, int level = 78)
        {
            var t = typeof(AiTest);
            var fl = BindingFlags.NonPublic | BindingFlags.Static;
            var team = t.GetMethod("Team", fl); var rc = t.GetMethod("RandomComp", fl);
            var rng = new System.Random(seed);
            int asTarget = 0, byMonster = 0, deaths = 0;
            float mins = 0, jg = 0, drakes = 0, colossi = 0;
            MatchSim cur = null;
            Npc.TestOld = mode;
            MatchSim.TestKill = (src, dst) =>
            {
                if (dst.kind != Kind.Champion) return;
                deaths++;
                if (src != null && src.kind == Kind.Monster) byMonster++;
                foreach (var c in cur.camps) if (c.up && c.unit != null && c.unit.alive && c.unit.npcTarget == dst) { asTarget++; break; }
            };
            try
            {
                for (int g = 0; g < n; g++)
                {
                    var sim = new MatchSim(new[] { (List<PlayerData>)team.Invoke(null, new object[] { level }), (List<PlayerData>)team.Invoke(null, new object[] { level }) },
                        new[] { (int[])rc.Invoke(null, new object[] { rng }), (int[])rc.Invoke(null, new object[] { rng }) }, seed + g);
                    sim.recordEvents = false; cur = sim;
                    while (!sim.over && sim.time < MatchSim.TimeCap + 1) sim.Step();
                    mins += sim.time / 60f; jg += sim.teams[0][1].cs + sim.teams[1][1].cs;
                    drakes += sim.drakesTaken[0] + sim.drakesTaken[1];
                }
            }
            finally { Npc.TestOld = 0; MatchSim.TestKill = null; }
            return $"mode {mode} seed {seed}: {mins / n:0.0} min, deaths {deaths / (float)n:0.0}, as a monster's target {asTarget / (float)n:0.00}, finished by the monster {byMonster / (float)n:0.00} | drakes {drakes / n:0.0}, jg cs/min {jg / 2f / mins:0.0}";
        }
    }
}
