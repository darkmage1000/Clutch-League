using System.Collections.Generic;
using UnityEngine;

namespace ClutchLeague
{
    /// <summary>
    /// The 1v1 lab's settings and batch runs (2026-11-27, user: "a 1v1 mode where I can test every character and pick
    /// my player stats on each for a true test"). Two sides, each: champion, level, gold to spend, mastery on the
    /// champion, playstyle, and the seven laner stats (the duelists play the mid slot, so CS / Harass / Roam are their
    /// game sense - "dec" - and Skill hit / Skill dodge / Focus / Attitude as named). Session only, never saved.
    /// The lab player's preference always suits its champion, so neither side gets a comfort edge the other lacks.
    /// </summary>
    public static class Lab
    {
        public class Side
        {
            public int champ, level = 9, gold = 3000, mastery = 80;
            public Playstyle style = Playstyle.Even;
            public int[] stats = { 75, 75, 75, 75, 75, 75, 75 };   // PlayerData.Laner order
            public int[] items = { -1, -1, -1 };                   // picked by hand (any picked = no auto build)
            public bool HandItems => System.Array.Exists(items, x => x >= 0);
        }

        public static readonly Side[] Sides = { new Side { champ = 0 }, new Side { champ = 1 } };
        public static readonly int[] GoldSteps = { 0, 1000, 2000, 3000, 5000, 8000, 12000, 18000 };
        public static int Runs = 20;

        public static PlayerData Player(Side s, string name)
        {
            var p = new PlayerData { id = -1, name = name, position = 2, age = 22, style = s.style, mastery = new int[Champions.Count], teamIdx = -1, shotcall = 50 };
            for (int i = 0; i < PlayerData.Laner.Length; i++) p[PlayerData.Laner[i]] = s.stats[i];
            for (int i = 0; i < PlayerData.StatCount; i++) p.cap[i] = 100;
            p.mastery[s.champ] = Mathf.Clamp(s.mastery, 0, 100);
            var c = Champions.Get(s.champ);
            p.pref = c.role == Role.Marksman || c.role == Role.Mage || c.role == Role.Assassin ? Pref.Carry : c.role == Role.Support ? Pref.Support : c.Ranged ? Pref.Poke : Pref.Melee;
            return p;
        }

        public static MatchSim NewDuel(int seed)
        {
            var a = Sides[0]; var b = Sides[1];
            return MatchSim.Duel(Player(a, "Blue"), a.champ, a.level, a.gold, a.items, Player(b, "Red"), b.champ, b.level, b.gold, b.items, seed);
        }

        public struct Result
        {
            public int games, blueWins, timeouts;
            public float time, hpLeftWinner, dmgBlue, dmgRed;
        }

        /// <summary>Plays `n` duels headless (seeds seed..seed+n-1).</summary>
        public static Result Run(int n, int seed)
        {
            var r = new Result();
            for (int g = 0; g < n; g++)
            {
                var sim = NewDuel(seed + g);
                sim.recordEvents = false;
                int guard = 0;
                while (!sim.over && guard++ < 20 * 200) sim.Step();
                r.games++;
                if (sim.winner == 0) r.blueWins++;
                if (sim.timedOut) r.timeouts++;
                r.time += sim.time;
                var w = sim.duelists[sim.winner < 0 ? 0 : sim.winner];
                r.hpLeftWinner += w.alive ? w.HpPct : 0f;
                r.dmgBlue += sim.duelists[0].dmgDealt; r.dmgRed += sim.duelists[1].dmgDealt;
            }
            return r;
        }
    }
}
