using System.Collections.Generic;
using UnityEngine;

namespace ClutchLeague
{
    /// <summary>
    /// 1v1 lab duels (2026-11-27, user: "a 1v1 mode where I can test every character and pick my player stats on each
    /// for a true test"). A normal MatchSim with the two duelists in the mid slot and the other four of each side
    /// taken out of the game (dead for good and out of `units`, so nothing ticks or draws them); no minion waves, no
    /// jungle camps, no towers or cores. Each duelist starts at the chosen level with the items picked by hand, or (none picked) the chosen gold
    /// already spent on its usual build (Shop), every ability ready, in the middle of mid lane DuelGap apart. Brains fight to the death (Brain.DuelThink:
    /// no retreat, no recall). First death ends it; at DuelCap the healthier one (share of health) wins.
    /// </summary>
    public partial class MatchSim
    {
        public bool duel;
        public static float DuelCap = 90f, DuelGap = 7f;
        public Unit[] duelists = new Unit[2];

        public static MatchSim Duel(PlayerData a, int champA, int levelA, int goldA, int[] itemsA, PlayerData b, int champB, int levelB, int goldB, int[] itemsB, int seed)
        {
            var ps = new List<PlayerData>[2];
            var cs = new int[2][];
            var mine = new[] { a, b };
            var champ = new[] { champA, champB };
            for (int t = 0; t < 2; t++)
            {
                ps[t] = new List<PlayerData>();
                cs[t] = new int[5];
                int filler = 0;
                for (int i = 0; i < 5; i++)
                {
                    if (i == 2) { ps[t].Add(mine[t]); cs[t][i] = champ[t]; continue; }
                    while (filler == champA || filler == champB) filler++;
                    ps[t].Add(mine[t]);                  // any player: they never play
                    cs[t][i] = filler++ % Champions.Count;
                }
            }
            var sim = new MatchSim(ps, cs, seed);
            sim.SetupDuel(new[] { levelA, levelB }, new[] { goldA, goldB }, new[] { itemsA, itemsB });
            return sim;
        }

        void SetupDuel(int[] levels, int[] gold, int[][] items)
        {
            duel = true;
            nextWave = float.MaxValue;
            foreach (var c in camps) c.respawnAt = float.MaxValue;
            // no towers or cores (2026-11-27, user: "some champs win because they retreat into turrets, remove turrets
            // for the 1v1"): out of `units` and `structures`, so nothing shoots, blocks, draws or counts them
            foreach (var st in structures) { st.alive = false; units.Remove(st); }
            structures.Clear();
            for (int t = 0; t < 2; t++)
                foreach (var u in teams[t])
                {
                    if (u.slot != 2) { u.alive = false; u.respawn = float.MaxValue; u.hp = 0; units.Remove(u); continue; }
                    duelists[t] = u;
                    u.level = Mathf.Clamp(levels[t], 1, MaxLevel);
                    u.purse = Mathf.Max(0, gold[t]); u.shopT = 0f;
                    RefreshStats(u);
                    u.pos = Map.Along(1, t, Map.LaneLength[1] * 0.5f - DuelGap * 0.5f);
                    u.skillCd = 0; u.skill2Cd = 0; u.ultCd = 0;
                    u.wardCharges = 0; u.wardMax = 0; u.hasSweeper = false;
                }
            // items: the ones picked by hand, or (none picked) the usual build for the gold with the enemy known (NextBuy reads them)
            for (int t = 0; t < 2; t++)
            {
                var u = duelists[t];
                bool hand = items[t] != null && System.Array.Exists(items[t], x => x >= 0);
                if (hand) { for (int k = 0; k < u.items.Length && k < items[t].Length; k++) u.items[k] = items[t][k]; u.purse = 0; }
                else Shop(u);
                RefreshStats(u); u.hp = u.maxHp;
            }
        }

        /// <summary>Called every step in a duel: the time limit.</summary>
        void DuelStep()
        {
            if (!duel || over || time < DuelCap) return;
            var a = duelists[0]; var b = duelists[1];
            float pa = a.alive ? a.HpPct : 0f, pb = b.alive ? b.HpPct : 0f;
            EndMatch(Mathf.Abs(pa - pb) < 0.001f ? (Rand < 0.5f ? 0 : 1) : pa > pb ? 0 : 1);
            timedOut = true;
        }
        public bool timedOut;
    }
}
