using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ClutchLeague
{
    /// <summary>
    /// A team's game plan for one game (2026-11-24, user: "after draft a game plan set by the coach showing all the
    /// little things ... coach based on draft and his preferred style will pick options I can manually change").
    /// Every team gets one from its coach after the draft (GamePlans.CoachPick); yours shows on the GAME PLAN
    /// screen first, where any option can be changed. 1 = normal for the three-way options, so a default plan
    /// plays exactly like before. The brains read it through MatchSim.plans (see each field's use in FighterAI).
    /// </summary>
    [System.Serializable]
    public class GamePlan
    {
        // ---- the team
        public int lanes = 1;        // lane play: Safe / Even / Aggressive (trades, how far up they stand)
        public int objectives = 1;   // drakes and the Colossus: Skip early / Normal / Rush
        public int contest = 1;      // when they come for our objective: Back off / Normal / Fight for it / Force it down
        public int grouping = 1;     // Stay in lanes / Normal / Group as five (when the team groups up mid game)
        public int closing = 1;      // ending the game: Patient / Normal / Close it fast
        public int fights = 1;       // Avoid fights / Normal / Look for fights
        public int vision = 1;       // wards: Light / Normal / Heavy
        public int waves = 1;        // waves at our towers: Leave them / Normal / Always clear
        public bool oneThreeOne;     // 1-3-1 from 14 min: top and bot hold the side lanes, three group mid
        // ---- roles
        public bool topDrake = true; // top comes to drake fights
        public bool topSplit;        // top split-pushes a side lane from 10 min
        public int jungle = 1;       // Power farm / Balanced / Gank often
        public bool invade;          // jungler takes their camps
        public bool steal;           // jungler sneaks in to smite-steal their drake / Colossus
        public int midRoam = 1;      // mid: Stay in lane / Normal / Roam often
        public bool supRoam;         // support roams to other lanes

        [System.NonSerialized] public List<string> why = new List<string>();   // the coach's reasons (screen only)

        public GamePlan Copy() { var c = (GamePlan)MemberwiseClone(); c.why = new List<string>(why); return c; }
    }

    public static class GamePlans
    {
        /// <summary>How each option is shown: name, choices (two-way options are OFF / ON), a short help line.</summary>
        public struct Opt { public string name, help; public string[] choices; public System.Func<GamePlan, int> get; public System.Action<GamePlan, int> set; public bool role; }

        public static readonly Opt[] Options =
        {
            new Opt { name = "Lane play", help = "How hard laners trade and how far up they stand", choices = new[] { "SAFE", "EVEN", "AGGRESSIVE" }, get = p => p.lanes, set = (p, v) => p.lanes = v },
            new Opt { name = "Objectives", help = "Drakes and the Colossus", choices = new[] { "SKIP EARLY", "NORMAL", "RUSH" }, get = p => p.objectives, set = (p, v) => p.objectives = v },
            new Opt { name = "If they contest", help = "When they come to our objective", choices = new[] { "BACK OFF", "NORMAL", "FIGHT", "FORCE IT" }, get = p => p.contest, set = (p, v) => p.contest = v },
            new Opt { name = "Grouping", help = "When the team groups up mid game", choices = new[] { "STAY IN LANES", "NORMAL", "GROUP AS 5" }, get = p => p.grouping, set = (p, v) => p.grouping = v },
            new Opt { name = "Ending the game", help = "How hard they push when ahead", choices = new[] { "PATIENT", "NORMAL", "CLOSE IT FAST" }, get = p => p.closing, set = (p, v) => p.closing = v },
            new Opt { name = "Fights", help = "How readily they take a fight", choices = new[] { "AVOID", "NORMAL", "LOOK FOR THEM" }, get = p => p.fights, set = (p, v) => p.fights = v },
            new Opt { name = "Vision", help = "How much they ward", choices = new[] { "LIGHT", "NORMAL", "HEAVY" }, get = p => p.vision, set = (p, v) => p.vision = v },
            new Opt { name = "Waves at our towers", help = "Who goes back to clear a big wave", choices = new[] { "LEAVE THEM", "NORMAL", "ALWAYS CLEAR" }, get = p => p.waves, set = (p, v) => p.waves = v },
            new Opt { name = "1-3-1 mid game", help = "From 14 min top and bot hold the side lanes, three play mid", choices = new[] { "OFF", "ON" }, get = p => p.oneThreeOne ? 1 : 0, set = (p, v) => p.oneThreeOne = v == 1 },
            new Opt { role = true, name = "Top at drakes", help = "Top comes to drake fights", choices = new[] { "STAYS TOP", "JOINS" }, get = p => p.topDrake ? 1 : 0, set = (p, v) => p.topDrake = v == 1 },
            new Opt { role = true, name = "Top split push", help = "Top keeps a side lane pushed from 10 min", choices = new[] { "OFF", "ON" }, get = p => p.topSplit ? 1 : 0, set = (p, v) => p.topSplit = v == 1 },
            new Opt { role = true, name = "Jungle", help = "Farm camps or look for ganks", choices = new[] { "POWER FARM", "BALANCED", "GANK OFTEN" }, get = p => p.jungle, set = (p, v) => p.jungle = v },
            new Opt { role = true, name = "Invade", help = "Jungler takes their camps", choices = new[] { "OFF", "ON" }, get = p => p.invade ? 1 : 0, set = (p, v) => p.invade = v == 1 },
            new Opt { role = true, name = "Steal objectives", help = "Jungler sneaks in to smite their drake / Colossus", choices = new[] { "OFF", "ON" }, get = p => p.steal ? 1 : 0, set = (p, v) => p.steal = v == 1 },
            new Opt { role = true, name = "Mid roams", help = "Mid leaves lane to help others", choices = new[] { "STAY", "NORMAL", "OFTEN" }, get = p => p.midRoam, set = (p, v) => p.midRoam = v },
            new Opt { role = true, name = "Support roams", help = "Support leaves bot to help mid and top", choices = new[] { "OFF", "ON" }, get = p => p.supRoam ? 1 : 0, set = (p, v) => p.supRoam = v == 1 },
        };

        /// <summary>
        /// The coach's plan for this draft: their style (the existing strategy pick, League.GamePlan, which already
        /// leans on the coach's favourite and reads the comp), then the comp's power curve, the jungler, top and
        /// support picks and the jungler's smiting. A weak game planner gets one or two options wrong.
        /// </summary>
        public static GamePlan CoachPick(int team, int[] lineup)
        {
            var p = new GamePlan();
            var coach = League.T(team).coach;
            int st = League.GamePlan(team, lineup);
            p.why.Add($"Style: {CoachData.StratName(st)}");
            switch ((Strat)st)
            {
                case Strat.SplitPush: p.topSplit = true; p.grouping = 0; p.oneThreeOne = true; p.waves = 2; break;
                case Strat.ObjectiveRush: p.objectives = 2; p.contest = 2; p.vision = 2; break;
                case Strat.Teamfight: p.grouping = 2; p.fights = 2; p.contest = 2; p.topDrake = true; break;
                case Strat.Scale: p.lanes = 0; p.closing = 0; p.jungle = 0; p.fights = 0; p.waves = 2; break;
                case Strat.EarlyGroup: p.grouping = 2; p.closing = 2; p.lanes = 2; p.jungle = 2; p.invade = true; break;
                default: p.jungle = 2; p.vision = 2; p.midRoam = 2; p.supRoam = true; p.fights = 2; break;   // picks
            }
            if (lineup != null && lineup.Length >= 5)
            {
                var ch = lineup.Select(c => c >= 0 ? Champions.Get(c) : null).ToArray();
                int curve = ch.Count(c => c != null && c.curve == Curve.Early) - ch.Count(c => c != null && c.curve == Curve.Late);
                if (curve >= 2) { p.lanes = Mathf.Max(p.lanes, 2); p.closing = Mathf.Max(p.closing, 2); p.why.Add("Early comp: win lanes and close fast"); }
                else if (curve <= -2) { p.lanes = Mathf.Min(p.lanes, 0); p.closing = Mathf.Min(p.closing, 0); p.objectives = Mathf.Min(p.objectives, 1); p.why.Add("Late comp: play safe and scale"); }
                var jg = ch[1];
                if (jg != null)
                {
                    if ((jg.role == Role.Assassin || jg.role == Role.Fighter) && st != (int)Strat.Scale) { p.jungle = 2; p.why.Add($"{jg.name} jungle: gank often"); }
                    else if (jg.role == Role.Mage || jg.role == Role.Marksman) { p.jungle = 0; p.why.Add($"{jg.name} jungle: farm up first"); }
                }
                var top = ch[0];
                if (top != null && top.role == Role.Tank) { p.topDrake = true; p.topSplit = false; p.why.Add($"{top.name} top: comes to every fight"); }
                else if (top != null && (top.role == Role.Fighter || top.role == Role.Assassin) && st == (int)Strat.SplitPush) { p.topDrake = false; p.why.Add($"{top.name} top: holds the side lane"); }
                var sup = ch[4];
                if (sup != null && (sup.role == Role.Tank || sup.role == Role.Support) && p.fights == 2) p.supRoam = true;
                if (curve >= 1 && p.jungle == 2) p.invade = true;
            }
            // the jungler's smiting: a sure hand goes for steals
            var players = League.Starters(team);
            if (players.Count > 1 && players[1][Stat.Smiting] >= 75) { p.steal = true; p.why.Add($"{players[1].name} smites well: look for steals"); }
            // a weak game planner gets something wrong
            float skill = Mathf.InverseLerp(30, 99, coach.gamePlan);
            var r = new System.Random(League.S.seed + team * 977 + League.S.week * 13 + (lineup != null ? lineup.Sum() : 0));
            int slips = skill < 0.35f ? 2 : skill < 0.6f ? 1 : 0;
            for (int k = 0; k < slips; k++)
            {
                var o = Options[r.Next(Options.Length)];
                o.set(p, r.Next(o.choices.Length));
            }
            if (slips > 0) p.why.Add("(a weaker game planner: not every call fits the comp)");
            return p;
        }
    }
}
