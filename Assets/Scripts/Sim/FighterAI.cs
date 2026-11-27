using System.Collections.Generic;
using UnityEngine;

namespace ClutchLeague
{
    public enum Plan { Lane, Objective, Siege, Defend }

    /// <summary>
    /// Shot-calling for one team, made by its best decision-maker: who to focus in a fight, and what the team does
    /// on the map - play lanes, take the Drake / Colossus, siege a tower, or defend. Good callers take objectives
    /// when the enemy is down bodies and never start one a player short; weak callers guess.
    /// </summary>
    public class TeamCall
    {
        public Unit caller, focus;
        /// <summary>Comebacks (2026-11-25): good callers chase objectives while their team has a bounty on them, and
        /// fight focus leans toward the enemy with the biggest shutdown (x up to 1 + BountyFocus at full bounty).</summary>
        public static bool BountyRush = true;
        public static float BountyFocus = 0.5f;
        public Plan plan = Plan.Lane;
        public Unit target;          // objective monster or structure
        public Vector2 rally;
        // ---- objective setup (2026-11-24): gather at a staging spot, ward / sweep, then start it together
        public enum Stage { Gather, Take }
        public Stage stage = Stage.Take;
        public Vector2 staging;      // where the team meets, on our side of the objective
        public float stageSince;
        public static bool ObjectiveSetup = true;   // (test switch) off = the old rush-in
        public static float GatherRadius = 8f, SetupMax = 6f, GatherTimeout = 35f;
        public int gathered, contest;               // (for the HUD / tests) how many of ours are at the staging spot, theirs near the pit
        float t, planT;
        int lastAlive = 5;
        public float planSince;     // when the current map plan was called (slow roamers join late)
        Plan lastPlan = Plan.Lane;

        // ---- shotcalling: who calls, who follows, and whether calls are paying off
        public Unit planCaller;                                   // who made the current call
        public readonly HashSet<Unit> followers = new HashSet<Unit>();
        public readonly Dictionary<Unit, float> trust = new Dictionary<Unit, float>();   // 0..1 per caller
        public int lastVotesFor, lastVotesAgainst;
        public int callsMade, callsWon, callsLost;
        Unit callTarget; int callMyDeaths, callTheirDeaths, callMyObj;

        public static bool TestClassic;   // tests: the old single caller, everyone follows

        /// <summary>
        /// Waves first (2026-11-27, user: "if their wave is in a bad state or needs pushing they delay grouping for an
        /// objective - only very far behind and desperate will waves be ignored; mid and bot should not leave massive
        /// waves to go stand and not take the drake; push it into the enemy tower, then roam; they vote no on calls
        /// when their lanes need pushing"). A laner whose lane needs pushing (Brain.LaneNeedsPush) votes no (as often
        /// as their game sense; Defend calls excepted), and one who follows anyway shoves the wave first (up to
        /// PushFirstMax s), then walks to the call. Desperate = PushFirst is off: DesperateGold behind, or a Defend call.
        /// </summary>
        public static bool WaveFirst = true;
        public static float DesperateGold = 3500f, PushFirstMax = 18f;
        public bool Desperate(MatchSim s, int team) => plan == Plan.Defend || s.TeamGold(1 - team) - s.TeamGold(team) >= DesperateGold
            || ((plan == Plan.Objective || plan == Plan.Siege) && RushesObjectives(s, team));
        /// <summary>The coach's plan is to rush objectives (game plan "Rush" for objectives, or the Objective Rush or
        /// Early Group style): waves don't hold the team back from drakes, the Colossus or early grouping (2026-11-27,
        /// user: "unless their coach's plan is to take early objectives or rush them").</summary>
        public static bool RushesObjectives(MatchSim s, int team) => s.plans[team].objectives == 2 || s.Strat(team, Strat.ObjectiveRush) > 0f
            || (s.Strat(team, Strat.EarlyGroup) > 0f && s.Minutes < 16f);
        /// <summary>How many of our laners have a wave that needs pushing right now (a good caller waits for them).</summary>
        static int LanesBusy(MatchSim s, int team) { int n = 0; foreach (var a in s.teams[team]) if (a.alive && a.brain.LaneNeedsPush()) n++; return n; }
        public static int LanesBusyMax = 2, CallsWaited;
        public static int VoteNoWave, PushFirsts;   // test counters
        /// <summary>(tests) why objective calls ended without the objective dying.</summary>
        public static Dictionary<string, int> DropWhy;
        static void Drop(string k) { if (DropWhy != null) DropWhy[k] = (DropWhy.TryGetValue(k, out var v) ? v : 0) + 1; }

        // ---- waves at our buildings (2026-11-24, user: "my team had over 30 kills to enemy less than 7 and lost
        // due to minions winning ... never really grouped, and just ignored waves"). A team off doing an objective
        // let stacked waves of 15-26 minions take six structures with no enemy champion anywhere near. Now the call
        // sends one player (two for a big wave or one at the core / an inner tower) back to clear a wave that's on an
        // undefended structure of ours; they leave the plan until it's gone.
        public static bool WaveDuty = true;
        public static int WaveDutyMin = 3, WaveDutyOuter = 7, WaveDutyBig = 10;
        public readonly List<Unit> waveGuards = new List<Unit>();
        public Unit waveAt;
        public bool IsGuard(Unit u) => waveGuards.Contains(u);
        float Trust(Unit c) => trust.TryGetValue(c, out var v) ? v : 0.5f;

        /// <summary>
        /// Whoever is calling this time: anyone can, weighted by their shotcall trait (a 90 calls far more often than
        /// a 20). The call's quality is still that player's game sense.
        /// </summary>
        Unit PickCaller(MatchSim s, int team)
        {
            float sum = 0;
            foreach (var u in s.teams[team]) if (u.alive) sum += Mathf.Pow(Mathf.Max(1, u.player.shotcall), 1.5f);
            float r = s.Rand * sum;
            foreach (var u in s.teams[team])
            {
                if (!u.alive) continue;
                r -= Mathf.Pow(Mathf.Max(1, u.player.shotcall), 1.5f);
                if (r <= 0) return u;
            }
            return null;
        }

        /// <summary>
        /// A new call: every other teammate votes. They follow with a chance that grows with the caller's track record
        /// (calls that went well) and their own teamwork; the rest carry on with their own decisions. A call almost
        /// nobody follows falls flat and the team goes back to its lanes.
        /// </summary>
        void Vote(MatchSim s, int team)
        {
            followers.Clear(); lastVotesFor = 0; lastVotesAgainst = 0;
            if (plan == Plan.Lane || planCaller == null) return;
            followers.Add(planCaller);
            float sense = CallSense(s, team);
            foreach (var u in s.teams[team])
            {
                if (u == planCaller || !u.alive) continue;
                // gut feel (the caller's track record, how much of a team player they are), and the smarter the
                // player, the more their vote is about whether the call actually makes sense
                float gut = 0.25f + 0.6f * Trust(planCaller) + 0.15f * u.brain.tw;
                float p = Mathf.Clamp(Mathf.Lerp(gut, sense, u.brain.dec), 0.08f, 0.97f);
                if (plan == Plan.Defend) p = Mathf.Max(p, 0.6f);                       // defending the base is an easy sell
                // my lane needs pushing: not leaving it for this (good players every time, weak ones now and then)
                bool waveNo = WaveFirst && !Desperate(s, team) && u.brain.LaneNeedsPush() && s.Rand < 0.3f + 0.7f * u.brain.dec;
                if (waveNo) { p = 0f; VoteNoWave++; }
                if (s.Rand < p) { followers.Add(u); lastVotesFor++; } else lastVotesAgainst++;
            }
            int quorum = WaveFirst && plan == Plan.Objective ? RegularNeed : 2;   // an objective nobody can come to isn't a call
            if (followers.Count < quorum) { if (plan == Plan.Objective) Drop("vote failed"); plan = Plan.Lane; target = null; followers.Clear(); return; }
            callsMade++;
            StartCall(s, team);
        }

        void StartCall(MatchSim s, int team) { callTarget = target; callMyDeaths = Deaths(s, team); callTheirDeaths = Deaths(s, 1 - team); callMyObj = s.drakes[team] + (s.colossusT[team] > 0 ? 1 : 0); }

        /// <summary>Does the call make sense on the map? (numbers for a siege, who's near the objective)</summary>
        float CallSense(MatchSim s, int team)
        {
            int mine = 0, theirs = 0;
            foreach (var a in s.teams[team]) if (a.alive) mine++;
            foreach (var e in s.teams[1 - team]) if (e.alive) theirs++;
            switch (plan)
            {
                case Plan.Defend: return 1f;
                case Plan.Siege:
                    if (s.colossusT[team] > 15f) return 1f;
                    return mine >= theirs + 1 ? 1f : mine == theirs ? 0.75f : 0.2f;
                case Plan.Objective:
                    int near = target != null && target.camp != null ? EnemiesNear(s, team, target.camp.def.pos, 12f) : theirs;
                    return mine >= near + 1 ? 1f : mine >= near ? 0.7f : 0.25f;
            }
            return 0.5f;
        }

        static int Deaths(MatchSim s, int team) { int d = 0; foreach (var u in s.teams[team]) d += u.deaths; return d; }

        /// <summary>
        /// How a call turned out, once that's clear: taken the objective / tower, or held the base, without losing
        /// the fight = good; lost the objective or the base, or got two or more down in the trade = bad. A call that
        /// just fades (the team drifts onto something else) changes nothing. Good calls make the next ones easier
        /// to follow, bad ones harder.
        /// </summary>
        void Judge(MatchSim s, int team)
        {
            if (planCaller == null || callTarget == null) return;
            int lost = Deaths(s, team) - callMyDeaths, won = Deaths(s, 1 - team) - callTheirDeaths;
            bool fightLost = lost >= won + 2;
            int res = 0;
            switch (lastPlan)
            {
                case Plan.Objective:
                    if (!callTarget.alive) res = s.drakes[team] + (s.colossusT[team] > 0 ? 1 : 0) > callMyObj ? 1 : -1;
                    else if (fightLost) res = -1;
                    break;
                case Plan.Siege:
                    if (!callTarget.alive) res = fightLost ? 0 : 1;
                    else if (fightLost) res = -1;
                    break;
                case Plan.Defend:
                    res = !callTarget.alive || fightLost ? -1 : 1;
                    break;
            }
            if (res != 0) trust[planCaller] = Mathf.Clamp(Trust(planCaller) + 0.12f * res, 0.05f, 1f);
            if (res > 0) callsWon++;
            if (res < 0) callsLost++;
            callTarget = null;
        }

        public static bool MidFarmsEarlyDrake = true;
        public bool InPlan(MatchSim s, Unit u)
        {
            if (plan == Plan.Lane || !u.alive) return false;
            if (waveGuards.Contains(u)) return false;            // clearing a wave at our base first
            // game plan role rules
            var gp = s.plans[u.team];
            bool drake = plan == Plan.Objective && target != null && target.camp != null && target.camp.def.kind == CampKind.Drake;
            bool colossus = plan == Plan.Objective && target != null && target.camp != null && target.camp.def.kind == CampKind.Colossus;
            if (u.slot == 0 && !gp.topDrake && drake) return false;
            if (u.slot == 0 && gp.topSplit && plan != Plan.Defend && !colossus && s.Minutes > 10f) return false;
            if (gp.oneThreeOne && s.Minutes > 14f && (u.slot == 0 || u.slot == 3) && plan == Plan.Siege) return false;
            if (!TestClassic && followers.Count > 0 && !followers.Contains(u)) return false;   // voted no: playing their own game
            if (plan == Plan.Objective && s.Minutes < 9f && target != null && target.camp != null && target.camp.def.kind == CampKind.Drake)
            {
                if (u.slot == 0) return false;                // top stays in lane for an early drake
                // mid stays and farms unless they come to contest it (2026-11-27: mid spent 14-16% of the first 10 min
                // on early drake calls and lost that much of its wave)
                // mid and the marksman go only when it's contested or their wave is pushed up (nothing to lose by leaving)
                if (MidFarmsEarlyDrake && (u.slot == 2 || u.slot == 3) && !(target.camp.elder || s.drakes[u.team] == 3) && !RushesObjectives(s, u.team)
                    && EnemiesNear(s, u.team, target.camp.def.pos, 22f) < 2 && !u.brain.WavePushed()) return false;
                return true;
            }
            // split push: the top laner keeps a side lane pushed while the team plays elsewhere
            if (u.slot == 0 && plan != Plan.Defend && s.Minutes > 10f && s.Rand < 0.9f && s.Strat(u.team, Strat.SplitPush) > s.Rand * 0.5f) return false;
            return true;
        }

        public void Tick(MatchSim s, int team)
        {
            t -= MatchSim.Dt; planT -= MatchSim.Dt;
            if (t > 0) return;
            t = 0.5f;
            caller = null;
            float best = -1;
            int mine = 0, theirs = 0;
            foreach (var u in s.teams[team]) if (u.alive) { mine++; float v = u.brain.dec * 0.6f + u.brain.roam * 0.4f; if (v > best) { best = v; caller = u; } }
            foreach (var e in s.teams[1 - team]) if (e.alive) theirs++;
            if (caller == null) { focus = null; plan = Plan.Lane; return; }
            float cd = caller.brain.dec;

            // ---- fight focus: the enemy the whole team can kill fastest for the most value
            focus = null; float bf = -1;
            foreach (var e in s.teams[1 - team])
            {
                if (!e.alive || !e.seen[team] || Map.InFountain(e.pos, e.team)) continue;
                float sc = 0;
                foreach (var a in s.teams[team])
                {
                    if (!a.alive) continue;
                    float d = (e.pos - a.pos).magnitude;
                    if (d > 14f) continue;
                    float kt = e.EffHp / Mathf.Max(1f, a.Dps * 100f / (100f + e.armor));
                    float reach = Mathf.Max(0, d - a.range) / a.move;
                    sc += Champions.Priority(e.champ.role) * (1f + 1.2f * (1f - e.HpPct)) / (1f + kt * 0.12f + reach * 0.8f);
                }
                if (BountyFocus > 0) sc *= 1f + BountyFocus * cd * s.Shutdown(e) / MatchSim.ShutdownCap;
                sc *= 1f + (s.Rand - 0.5f) * Mathf.Lerp(0.9f, 0.05f, cd);
                if (sc > bf) { bf = sc; focus = e; }
            }

            this.team = team;
            Setup(s, team, cd);
            if (WaveDuty) WaveWatch(s, team, cd);
            // ---- the map plan, re-made every second (sooner when someone dies)
            if (planT > 0 && mine == lastAlive && PlanStillValid(s, team)) return;
            planT = 1f; lastAlive = mine;
            if (cd < 0.4f && s.Rand < 0.4f) return;           // weak callers sit on stale calls
            // the call this time comes from whoever speaks up (shotcall trait); their game sense decides it
            var oldPlan = plan; var oldTarget = target;
            var speaker = TestClassic ? caller : PickCaller(s, team) ?? caller;
            MakePlan(s, team, mine, theirs, speaker.brain.dec);
            if (DropWhy != null && oldPlan == Plan.Objective && oldTarget != null && oldTarget.alive && (plan != oldPlan || target != oldTarget))
                Drop(plan == Plan.Lane ? (mine < theirs ? "remade: lane, down bodies" : "remade: lane") : "remade: " + plan);
            if (plan == oldPlan && plan != Plan.Lane && target != oldTarget && followers.Count > 0)
            {
                // the same call moving on (next tower, the drake after the fight): no new vote, same caller
                if (callTarget != null && !callTarget.alive) { Judge(s, team); StartCall(s, team); }
                else callTarget = target;
            }
            else if (plan != oldPlan || target != oldTarget)
            {
                Judge(s, team);
                planCaller = speaker;
                lastPlan = plan;
                Vote(s, team);
                planSince = s.time;
            }
        }

        /// <summary>Enemy minions within 9 m of a structure (and whether an enemy champion is there too).</summary>
        /// <summary>
        /// The wave on (or coming at) one of our structures: enemy minions within 9 m of it, plus the ones we can SEE
        /// in its lane up to WaveSight m in front of it (2026-11-24: react to a big wave seen on a ward or by a
        /// teammate before it reaches the tower), less our own minions there to meet them.
        /// </summary>
        public static float WaveSight = 16f;
        static int WaveOn(MatchSim s, int team, Unit st, out bool champs)
        {
            int n = 0, ours = 0; champs = false;
            bool lane = st.kind == Kind.Tower && st.lane >= 0;
            float sp = lane ? Map.Progress(st.lane, team, st.pos, out _) : 0f;
            foreach (var m in s.minions)
            {
                if (!m.alive) continue;
                bool close = (m.pos - st.pos).sqrMagnitude < 81f;
                bool coming = false;
                if (!close && lane && m.lane == st.lane && (m.team == team || m.seen[team]))
                {
                    float mp = Map.Progress(st.lane, team, m.pos, out float off);
                    coming = off < 4f && mp > sp - 3f && mp < sp + WaveSight;
                }
                if (!close && !coming) continue;
                if (m.team == team) { if (coming) ours++; }
                else n++;
            }
            foreach (var e in s.teams[1 - team]) if (e.alive && e.seen[team] && (e.pos - st.pos).sqrMagnitude < 144f) { champs = true; break; }
            return Mathf.Max(0, n - ours);
        }

        void WaveWatch(MatchSim s, int team, float cd)
        {
            // keep the guards on it until the wave is gone (or they're dead / nearly dead)
            if (waveAt != null)
            {
                int left = waveAt.alive ? WaveOn(s, team, waveAt, out _) : 0;
                waveGuards.RemoveAll(g => !g.alive || g.HpPct < 0.25f);
                if (left == 0 || waveGuards.Count == 0) { waveGuards.Clear(); waveAt = null; }
                else return;
            }
            if (s.Rand > 0.35f + 0.65f * cd) return;           // a weak caller notices late
            Unit worst = null; float ws = 0; int wn = 0;
            foreach (var st in s.structures)
            {
                if (!st.alive || st.team != team || s.Invulnerable(st)) continue;
                int n = WaveOn(s, team, st, out bool champs);
                // an outer tower can take a normal wave on its own; inner towers and the core can't be left
                var gpw = s.plans[team];
                int outer = Mathf.Max(3, WaveDutyOuter + (gpw.waves == 0 ? 3 : gpw.waves == 2 ? -2 : 0)), inner = Mathf.Max(2, WaveDutyMin + (gpw.waves == 0 ? 2 : gpw.waves == 2 ? -1 : 0));   // game plan
                if (n < (st.kind == Kind.Tower && st.tier == 0 ? outer : inner) || champs) continue;   // with their champions there it's a fight (Defend)
                float sc = n * (st.kind == Kind.Core ? 2f : st.tier == 1 ? 1.5f : 1f);
                if (sc > ws) { ws = sc; worst = st; wn = n; }
            }
            if (worst == null) return;
            int want = wn >= WaveDutyBig || worst.kind == Kind.Core ? 2 : 1;
            for (int k = 0; k < want; k++)
            {
                Unit pick = null; float best = float.MaxValue;
                foreach (var a in s.teams[team])
                {
                    if (!a.alive || waveGuards.Contains(a) || a.HpPct < 0.35f) continue;
                    if (a.brain.mode == Mode.Fight) continue;                         // not out of a fight
                    float secs = (a.pos - worst.pos).magnitude / Mathf.Max(1f, a.move);
                    if (worst.lane >= 0 && a.brain.Lane == worst.lane) secs -= 6f;     // it's their lane
                    if (followers.Contains(a) && plan != Plan.Lane) secs += 4f;     // rather someone not on the call
                    if (a.slot == 1 && plan == Plan.Objective) secs += 6f;          // the jungler has the smite
                    if (secs < best) { best = secs; pick = a; }
                }
                if (pick == null) break;
                waveGuards.Add(pick);
            }
            if (waveGuards.Count > 0) waveAt = worst;
        }

        bool PlanStillValid(MatchSim s, int team)
        {
            if (plan == Plan.Lane) return true;
            return target != null && target.alive && !(target.IsStructure && s.Invulnerable(target) && target.team != team);
        }

        /// <summary>
        /// A drake call sticks (2026-11-25: drake calls flipped on and off ~22 times a game and spent 209 s gathering
        /// for 42 s of hitting - every flip restarted the gathering): once called it stays unless we're two bodies
        /// down or the setup timed out (Setup drops it after GatherTimeout).
        /// </summary>
        public static bool StickyObjectives = true;

        void MakePlan(MatchSim s, int team, int mine, int theirs, float cd)
        {
            var keepPlan = plan; var keepTarget = target;
            plan = Plan.Lane; target = null;
            float m = s.Minutes;
            bool smart = cd >= 0.4f || s.Rand < 0.5f;

            // defend: two or more enemies hitting one of our structures
            foreach (var st in s.structures)
            {
                if (!st.alive || st.team != team) continue;
                if (st.recentDamage < 20f) continue;          // only towers actually being hit
                int near = 0;
                foreach (var e in s.teams[1 - team]) if (e.alive && (e.pos - st.pos).sqrMagnitude < 100f) near++;
                if (near >= 2 && (!smart || mine >= theirs - 1)) { Set(Plan.Defend, st, st.pos + (Map.Core(team) - st.pos).normalized * 2f); return; }
            }

            // the big ones before any tower: the Colossus, the Ancient Drake, the soul drake
            foreach (var c in s.camps)
            {
                if (!c.up || c.def.side != 2) continue;
                bool big = c.def.kind == CampKind.Colossus || c.elder || (c.def.kind == CampKind.Drake && s.drakes[team] == 3);
                if (!big || (c.def.kind == CampKind.Colossus && m < 8f)) continue;
                if (smart && mine < theirs - BigObjectiveDown) continue;
                // don't walk into a standoff: called when we'd have more there than they do
                if (smart && BigNeedsEdge && EnemiesNear(s, team, c.def.pos, 18f) >= Mathf.Max(1, mine - 1) && s.colossusT[1 - team] <= 0) continue;
                // waves first: a good caller waits while two of our lanes need pushing (unless desperate or already called)
                if (WaveFirst && smart && keepTarget != c.unit && s.TeamGold(1 - team) - s.TeamGold(team) < DesperateGold && !RushesObjectives(s, team) && LanesBusy(s, team) >= LanesBusyMax) { CallsWaited++; continue; }
                Set(Plan.Objective, c.unit, c.def.pos);
                return;
            }

            // a drake call already running keeps going (see StickyObjectives)
            if (StickyObjectives && keepPlan == Plan.Objective && keepTarget != null && keepTarget.alive && keepTarget.camp != null && keepTarget.camp.up
                && mine >= theirs - 1)
            { Set(Plan.Objective, keepTarget, keepTarget.camp.def.pos); return; }

            // siege: enemies down bodies, or the Colossus buff is running
            bool numbers = smart ? mine - theirs >= 2 || (mine - theirs >= 1 && m > 12f) : s.Rand < 0.2f;
            // strategy shifts the clock: early group sieges from 6 minutes, teamfight teams group sooner, scaling teams wait
            float eg = s.Strat(team, Strat.EarlyGroup), tf = s.Strat(team, Strat.Teamfight), sc = s.Strat(team, Strat.Scale);
            float groupAt = 12f - 3f * tf + 5f * sc;
            var gpg = s.plans[team];
            groupAt += gpg.grouping == 0 ? 5f : gpg.grouping == 2 ? -4f : 0f;               // game plan: stay in lanes / group as five
            if (gpg.grouping == 2) eg = Mathf.Max(eg, 0.5f);
            float lateSiege = 17f + 4f * sc + (gpg.closing == 0 ? 4f : gpg.closing == 2 ? -3f : 0f);
            bool early = m > 6f && m < 16f && mine >= theirs && s.Rand < eg;
            if (gpg.closing == 0) numbers = numbers && mine - theirs >= 2;                     // game plan: patient - only with a real edge
            else if (gpg.closing == 2) numbers = numbers || (mine - theirs >= 1 && m > 8f);     // close it fast
            bool bounty = BountyRush && smart && s.ObjBounty(team) > 0;
            if (numbers || early || s.colossusT[team] > 20f || (m > groupAt && mine >= theirs) || (m > lateSiege && smart) || (bounty && m > 8f && mine >= theirs))
            {
                var tgt = SiegeTarget(s, team, out bool wave);
                // a siege goes with a wave: without our minions there, only with the Colossus or three bodies up
                // (weak callers still call it bare now and then)
                if (tgt != null && (wave || s.colossusT[team] > 0 || mine - theirs >= 3)) { Set(Plan.Siege, tgt, tgt.pos); return; }
            }

            // objectives: only with even or better numbers (good callers)
            foreach (var c in s.camps)
            {
                if (!c.up || c.def.side != 2) continue;
                bool colossus = c.def.kind == CampKind.Colossus;
                bool big = colossus || c.elder || (c.def.kind == CampKind.Drake && s.drakes[team] == 3);   // Colossus, Ancient Drake, the soul drake
                float rush = s.Strat(team, Strat.ObjectiveRush);
                var gpo = s.plans[team];
                if (gpo.objectives == 2) rush = Mathf.Max(rush, 0.8f);                                       // game plan: rush them
                if (bounty) rush = Mathf.Max(rush, 0.7f);                                                      // behind: objectives pay a bounty
                if (gpo.objectives == 0 && !big && m < 14f && EnemiesNear(s, team, c.def.pos, 22f) > 0) continue;   // skip early ones they can contest
                if (colossus && m < 8f && smart && rush < 0.5f) continue;
                if (smart && mine < theirs - (rush > 0.6f ? 1 : 0)) continue;
                if (smart && !big && EnemiesNear(s, team, c.def.pos, 12f) > mine - 1) continue;
                // an early drake is taken when they can't contest it (nobody of theirs near the pit), not brawled over
                if (smart && !big && m < EarlyDrakeUntil && EnemiesNear(s, team, c.def.pos, 22f) > 0) continue;
                // waves first: a good caller waits while two of our lanes need pushing (unless desperate or already called)
                if (WaveFirst && smart && keepTarget != c.unit && s.TeamGold(1 - team) - s.TeamGold(team) < DesperateGold && !RushesObjectives(s, team) && LanesBusy(s, team) >= LanesBusyMax) { CallsWaited++; continue; }
                Set(Plan.Objective, c.unit, c.def.pos);
                return;
            }
        }

        void Set(Plan p, Unit tgt, Vector2 at)
        {
            bool same = plan == p && target == tgt;
            plan = p; target = tgt; rally = at;
            if (same) return;
            stage = Stage.Take;
            if (p == Plan.Objective && ObjectiveSetup && tgt != null)
            {
                stage = Stage.Gather; stageSince = -1f;
                // the staging spot: 7 m from the pit toward our base, not inside a wall
                Vector2 dir = team >= 0 ? Map.Core(team) - at : Vector2.zero;
                staging = at;
                if (dir.sqrMagnitude > 0.01f)
                {
                    dir.Normalize();
                    for (float k = 7f; k >= 2f; k -= 1f) { var p2 = Map.Clamp(at + dir * k); if (!Terrain.Wall(p2)) { staging = p2; break; } }
                }
            }
        }
        int team = -1;   // set in Tick

        /// <summary>
        /// The setup before an objective (good callers): the team meets at the staging spot, the support / jungler
        /// ward the pit and sweep, and nobody hits it until four of those on the call are there (or everyone who's
        /// alive), the pit has vision or ~6 s have passed, and we outnumber what's seen near it. If they collapse with
        /// more than we have at the pit, back off to the staging spot. A setup that drags past 35 s is dropped.
        /// Weak callers often skip it - the rush-in is how poorly drilled teams play.
        /// </summary>
        void Setup(MatchSim s, int team, float cd)
        {
            if (plan != Plan.Objective || target == null) return;
            if (stageSince < 0) { stageSince = s.time; if (s.Rand > 0.25f + 0.75f * cd) { stage = Stage.Take; return; } }   // a weak call: straight in
            Vector2 pit = target.pos;
            int onCall = 0; gathered = 0; int atPit = 0;
            foreach (var a in s.teams[team])
            {
                if (!a.alive || !InPlan(s, a)) continue;
                onCall++;
                if ((a.pos - staging).sqrMagnitude < GatherRadius * GatherRadius || (a.pos - pit).sqrMagnitude < 81f) gathered++;
                if ((a.pos - pit).sqrMagnitude < 14f * 14f) atPit++;
            }
            contest = 0;
            foreach (var e in s.teams[1 - team]) if (e.alive && e.seen[team] && (e.pos - pit).sqrMagnitude < 16f * 16f) contest++;
            // a ward pinged someone heading this way (not in sight now): count them too
            if (Brain.PingReact)
                foreach (var pg in s.pings[team])
                    if (s.time - pg.time < 8f && pg.who.alive && !pg.who.seen[team] && (pg.at - pit).sqrMagnitude < 26f * 26f) contest++;
            if (stage == Stage.Gather)
            {
                // how many it takes: four, fewer when they're down bodies (two can take it with three of theirs dead)
                int foes = 0; foreach (var e in s.teams[1 - team]) if (e.alive) foes++;
                // an ordinary drake takes three; the Colossus, the Ancient and the soul drake four (2026-11-25)
                bool bigOne = target.camp != null && (target.camp.def.kind == CampKind.Colossus || target.camp.elder || s.drakes[team] == 3);
                int need = Mathf.Clamp(foes, 2, bigOne ? 4 : RegularNeed);
                bool vision = Vision.Covered(s, team, pit, 8f) || s.time - stageSince > SetupMax;
                var gpc = s.plans[team];
                int edge = gpc.contest == 0 ? 2 : gpc.contest >= 2 ? 0 : 1;                 // back off wants a bigger edge, fight / force less
                if (gathered >= need && vision && gathered >= contest + edge) stage = Stage.Take;
                else if (s.time - stageSince > GatherTimeout) { Drop("gather timeout"); plan = Plan.Lane; target = null; followers.Clear(); }
            }
            else if (s.plans[team].contest == 0 ? contest >= 1 && contest >= atPit
                     : s.plans[team].contest == 3 ? false
                     : s.plans[team].contest == 2 ? contest > atPit + 1 && contest >= 2
                     : contest > atPit + (s.Rand < cd ? 0 : 1) && contest >= 2)
            {
                stage = Stage.Gather;   // they collapsed with more: back off to the staging spot (a fight there is a fight on our terms)
                stageSince = s.time - SetupMax;
            }
        }

        /// <summary>Before this minute a drake is only called when no enemy is near the pit (good callers).</summary>
        public static float EarlyDrakeUntil = 5f;   // 8 until 2026-11-25
        /// <summary>Players at the staging spot before an ordinary drake is started (4 until 2026-11-25).</summary>
        public static int RegularNeed = 3;
        /// <summary>How many bodies down a good caller still calls the Colossus / Ancient / soul drake.</summary>
        public static int BigObjectiveDown = 0;
        public static bool BigNeedsEdge = true;

        /// <summary>
        /// Enemies we can see near a spot, plus the ones we can't see but who were last seen close enough to show up
        /// (vision on the area - wards - removes that guesswork).
        /// </summary>
        static int EnemiesNear(MatchSim s, int team, Vector2 at, float r)
        {
            int n = 0;
            bool warded = Vision.Covered(s, team, at, 9f);
            foreach (var e in s.teams[1 - team])
            {
                if (!e.alive) continue;
                if (e.seen[team]) { if ((e.pos - at).sqrMagnitude < r * r) n++; continue; }
                if (warded) continue;
                float since = s.time - e.lastSeen[team];
                if (since < 25f && (e.lastSeenPos[team] - at).magnitude < r + since * 3.5f) n++;
            }
            return n;
        }

        /// <summary>The attackable enemy structure closest to our team's middle.</summary>
        static Unit SiegeTarget(MatchSim s, int team) => SiegeTarget(s, team, out _);

        /// <summary>
        /// The structure to siege (2026-11-24, user: winning teams "group at tower range and take turns tanking it"
        /// instead of pushing the wave in): the closest attackable one to the team, strongly preferring one our wave is
        /// reaching. `wave` says whether our minions are there (within WaveReach m of it, along its lane).
        /// </summary>
        public static float WaveReach = 14f;
        static Unit SiegeTarget(MatchSim s, int team, out bool wave)
        {
            wave = false;
            Vector2 c = Vector2.zero; int n = 0;
            foreach (var a in s.teams[team]) if (a.alive) { c += a.pos; n++; }
            if (n == 0) return null;
            c /= n;
            Unit best = null; float bd = float.MaxValue; bool bw = false;
            foreach (var st in s.structures)
            {
                if (!st.alive || st.team == team || s.Invulnerable(st)) continue;
                bool w = OurWaveAt(s, team, st);
                float d = (st.pos - c).magnitude + (w ? 0f : 40f);
                if (d < bd) { bd = d; best = st; bw = w; }
            }
            wave = bw;
            return best;
        }

        /// <summary>Our minions are at (or walking into) this structure: within WaveReach m of it along its lane (any lane for the core).</summary>
        public static bool OurWaveAt(MatchSim s, int team, Unit st)
        {
            bool lane = st.kind == Kind.Tower && st.lane >= 0;
            float sp = lane ? Map.Progress(st.lane, team, st.pos, out _) : 0f;
            foreach (var m in s.minions)
            {
                if (!m.alive || m.team != team) continue;
                if ((m.pos - st.pos).sqrMagnitude < WaveReach * WaveReach * 0.6f) return true;
                if (lane && m.lane == st.lane && sp - Map.Progress(st.lane, team, m.pos, out _) < WaveReach) return true;
            }
            return false;
        }
    }

    public enum Mode { Lane, Jungle, Gank, Plan, Fight, Retreat, Recall }

    /// <summary>
    /// One pro's hands and head. Skill is not a stat bonus: it is how well they play.
    ///   Mechanics -> last-hitting, skillshot lead and spread, dodging telegraphs, kiting.
    ///   Decisions -> reaction speed, when to trade or all-in, respecting towers, recalling at the right time,
    ///                ganking overextended lanes, target choice, holding AoE for more targets, heal / shield timing.
    ///   Teamwork  -> following the shot-call (objectives, sieges, focus target), peeling, grouping.
    /// Playing off their main position costs a pro some of both.
    /// </summary>
    public class Brain
    {
        public readonly Unit u;
        readonly MatchSim s;
        // effective stats 0..1, refreshed as focus fades and mood swings
        public float dec, tw, effMech, hit, dodge, cs, harass, roam, path, smite, gank, ward, focus, attitude;
        public float reaction, dodgeReact, dodgeChance, noise, fatigue = 1f, moodMul = 1f;
        public float aggr;            // playstyle: +1 aggressive, -1 passive
        public static int Trades, AllIns, Peels, Escapes;   // test counters
        public int TradesMine;                              // (tests) trades this pro started
        /// <summary>Seconds of life (at the rate we're being hit) at which a player gets out: weak .. sharp.</summary>
        public static float EscapeWarnLo = 2f, EscapeWarnHi = 5f;
        /// <summary>How favoured a fight must look (our strength / theirs round here) to take it: on a team call, on our own.</summary>
        public static float FightBarPlan = 1.25f, FightBarFree = 1.45f;
        /// <summary>
        /// Base calm (2026-11-24, user: "lower base aggression to get kills lower, cs higher"): above 1 every player
        /// needs a bigger edge to start a fight (x Calm), trades a little less (-(Calm-1) x 2), and the jungler / roamers
        /// go less often (gank bar x Calm, roam chance / Calm). 1 = before.
        /// </summary>
        public static float Calm = 2f;
        /// <summary>A "sure kill" only starts a fight on someone already below this health, unless we clearly outnumber him.</summary>
        public static float KillableStart = 0.4f;
        public static bool WaitForTeam = true;
        /// <summary>A lane all-in needs the opponent poked below this first (and the 1v1 clearly ours).</summary>
        public static float AllInBelow = 0.5f;
        /// <summary>A runner out of range is only worth chasing for a chaser this much faster (same speed never closes the gap).</summary>
        public static float ChaseSpeedEdge = 1.08f;
        bool inDanger;
        string why;
        public string StartWhy;   // (tests) why the current fight was started
        bool lastHitPick;   // the lane target is a last hit: time the swing
        public static Dictionary<string, int> FightWhy;   // tests: why each new fight started
        public static int DebugOff;   // tests: 1 harass, 2 roam, 4 ward, 8 lane caution, 16 chasing runners, 32 tower pushes behind the wave, 1024 off-role stats read as they are (no stand-ins)
        float refreshT, smiteWatch = -1, roamT, wardWalkT, roamCheck = 150f, harassAt, shoveUntil;
        Unit roamTarget;
        Unit chase; float chaseUntil;      // a low enemy we were fighting, followed as he runs
        float tradeUntil, tradeReady, edgeT, edgeVal = 1f; Unit tradeOpp, edgeOpp;   // lane trades
        int lurkLane = -1;                 // jungler with nothing to farm: waiting by this lane for a gank
        public bool Lurking => lurkLane >= 0 && mode == Mode.Jungle && target == null;
        bool Trading => mode == Mode.Lane && target != null && target.IsChamp && s.time < tradeUntil;
        Vector2 wardGoal; bool wardTrip;
        readonly float[] push = new float[3];
        public Unit target;
        public Mode mode = Mode.Lane;
        public Vector2 goal;
        float thinkT, dodgeT, skillWait, skill2Wait, ultWait, gankUntil;
        bool GankOn => gankTarget != null && gankTarget.alive && s.time < gankUntil;
        Vector2 dodgeGoal;
        bool kiteNow;
        Unit threat, gankTarget;
        public readonly List<Unit> near = new List<Unit>(5);

        public int Lane => Map.LaneOf(u.slot);

        static readonly string[] LaneWord = { "top", "mid", "bot" };
        static string LaneOfPos(Vector2 p) { int l = Map.LaneAt(p, 6f); return l >= 0 ? LaneWord[l] : Vision.SideLane(p) == 0 ? "top side" : Vision.SideLane(p) == 2 ? "bot side" : "mid"; }

        /// <summary>
        /// What this player is doing right now, in a couple of words, for the screen: farming, trading, shoving to
        /// roam, warding, clearing a camp, ganking / roaming to a lane, fighting someone, the team call, retreating,
        /// recalling. Colour: gold = making a play, red = fighting, blue = backing off, grey = routine.
        /// </summary>
        public string Intent(out Color col)
        {
            col = new Color(0.75f, 0.78f, 0.85f);
            if (!u.alive) return "";
            if (u.tpT > 0) { col = new Color(0.75f, 0.55f, 1f); return "teleporting"; }
            if (u.recallT > 0 || mode == Mode.Recall) { col = new Color(0.55f, 0.75f, 1f); return "recalling"; }
            if (mode == Mode.Retreat) { col = new Color(0.55f, 0.75f, 1f); return "retreating"; }
            if (mode == Mode.Fight) { col = new Color(1f, 0.45f, 0.4f); return target != null && target.IsChamp ? "fighting " + target.champ.name : "fighting"; }
            if (mode == Mode.Gank)
            {
                col = new Color(1f, 0.78f, 0.25f);
                var g = gankTarget ?? roamTarget;
                string where = g != null ? LaneOfPos(g.pos) : "";
                return (IsJungler ? "ganking " : "roaming to ") + where;
            }
            if (mode == Mode.Plan && Call.target != null)
            {
                col = new Color(1f, 0.78f, 0.25f);
                switch (Call.plan)
                {
                    case Plan.Objective: return Call.target.camp != null ? "taking " + Call.target.camp.Name.ToLower() : "taking colossus";
                    case Plan.Siege: return "sieging " + LaneOfPos(Call.target.pos) + (Call.target.kind == Kind.Core ? " core" : " tower");
                    case Plan.Defend: return "defending " + LaneOfPos(Call.target.pos);
                }
            }
            if (wardTrip) return "warding";
            if (mode == Mode.Jungle && Lurking) { col = new Color(1f, 0.78f, 0.25f); return "lurking " + LaneWord[Mathf.Clamp(lurkLane, 0, 2)]; }
            if (mode == Mode.Jungle && target != null && target.camp != null && target.camp.def.side != u.team && target.camp.def.side < 2) { col = new Color(1f, 0.78f, 0.25f); return "invading " + target.camp.Name.ToLower(); }
            if (mode == Mode.Jungle) return target != null && target.camp != null ? "clearing " + target.camp.Name.ToLower() : "moving to a camp";
            if (s.time < shoveUntil) { col = new Color(1f, 0.78f, 0.25f); return "shoving to roam"; }
            if (target != null && target.IsChamp) { col = new Color(1f, 0.6f, 0.45f); return "trading"; }
            if (target != null && target.IsStructure) return "hitting tower";
            return IsSupport ? "supporting" : "farming";
        }
        public Unit GankTarget => mode == Mode.Gank ? (gankTarget ?? roamTarget) : mode == Mode.Fight && s.time - gankStart < 14f ? lastGank : null;
        float gankStart = -99, gankReady; Unit lastGank;
        public float GankStarted => gankStart;   // (tests) when the last gank or roam began
        public Unit LastGank => lastGank;
        bool IsJungler => u.slot == 1;
        bool IsSupport => u.slot == 4;

        public Brain(Unit unit, MatchSim sim)
        {
            u = unit; s = sim;
            aggr = unit.player.style == Playstyle.Aggressive ? 1f : unit.player.style == Playstyle.Passive ? -1f : 0f;
            Refresh();
            thinkT = s.Range(0, reaction);
            goal = unit.pos;
        }

        static float Norm(float v) => Mathf.Clamp01((v - 15f) / 80f);   // stats are 0-100; 15 = hopeless, 95 = flawless

        // ================================================================ ITEMS
        /// <summary>The finished (purple) item each slot is being built toward.</summary>
        public readonly ItemDef[] build = new ItemDef[Items.Slots];
        readonly float[] rethinkAt = new float[Items.Slots];
        float shopCheck;

        /// <summary>
        /// Pick the finished item for a slot: the best value for this champion's build class against what the enemy
        /// team is made of (Items.Value), not doubling up on what the other slots already give. Reading the enemy team
        /// is game sense: weak players misjudge it (noise), so they buy the wrong counters more often.
        /// </summary>
        ItemDef Choose(int slot)
        {
            var b = Items.ClassOf(u.champ);
            var enemies = new List<ChampDef>();
            foreach (var e in s.teams[1 - u.team]) enemies.Add(e.champ);
            var read = Items.Read(enemies);
            float crit = 0; bool griev = false, thorns = false;
            for (int i = 0; i < Items.Slots; i++)
            {
                if (i == slot || build[i] == null) continue;
                crit += build[i].crit; griev |= build[i].grievous; thorns |= build[i].thorns > 0;
            }
            float noise = Mathf.Lerp(0.5f, 0.06f, dec);
            ItemDef best = null; float bs = float.MinValue;
            foreach (var it in Items.Purples())
            {
                bool taken = false;
                for (int i = 0; i < Items.Slots; i++) if (i != slot && build[i] == it) taken = true;
                if (taken) continue;
                float v = Items.Value(it, b, read);
                if (crit + it.crit > 1.05f) v *= 0.45f;                 // crit past 100% is wasted
                if (griev && it.grievous) v *= 0.5f;
                if (thorns && it.thorns > 0) v *= 0.5f;
                v *= 1f + (s.Rand - 0.5f) * 2f * noise;
                if (v > bs) { bs = v; best = it; }
            }
            return best;
        }

        /// <summary>
        /// The next thing to buy: slots are finished in order (green, then the blue it becomes, then the purple). A slot
        /// that hasn't been started yet is re-planned now and then (good players adapt to how the game is going).
        /// </summary>
        public ItemDef NextBuy(out int slot, out int price)
        {
            slot = -1; price = 0;
            for (int i = 0; i < Items.Slots; i++)
            {
                var cur = Items.Get(u.items[i]);
                if (cur == null && (build[i] == null || (s.time >= rethinkAt[i] && Smart)))
                {
                    build[i] = Choose(i);
                    rethinkAt[i] = s.time + 60f;
                }
                var target = build[i];
                if (target == null) return null;
                if (cur == target) continue;
                var path = Items.PathTo(target);
                int at = cur == null ? -1 : path.IndexOf(cur);
                if (cur != null && at < 0) continue;
                var next = path[at + 1];
                slot = i; price = cur == null ? next.total : next.cost;
                return next;
            }
            return null;
        }

        /// <summary>
        /// Effective stats right now. Focus: long games wear a player down unless their focus is high.
        /// Attitude: mood from good / bad plays scales every stat; high attitude = big lifts, small dips.
        /// </summary>
        void Refresh()
        {
            var p = u.player;
            float f01 = Norm(p[Stat.Focus]);
            float a01 = Norm(p[Stat.Attitude]);
            float startMin = 7f + 16f * f01;
            fatigue = 1f - Mathf.Clamp01((s.Minutes - startMin) / 12f) * (1f - f01) * 0.3f;
            moodMul = 1f + u.mood * (u.mood >= 0 ? Mathf.Lerp(0.05f, 0.15f, a01) : Mathf.Lerp(0.15f, 0.04f, a01));
            float k = fatigue * moodMul;
            // a stat outside the role's seven reads the role's stand-in (PlayerData.StandIn)
            float E(Stat st) => Norm(p[(DebugOff & 1024) != 0 ? st : PlayerData.StandIn(u.slot, st)] * k);
            cs = E(Stat.CS); harass = E(Stat.Harass); roam = E(Stat.Roam);
            path = E(Stat.Pathing); smite = E(Stat.Smiting); gank = E(Stat.Ganking); ward = E(Stat.Warding);
            hit = E(Stat.SkillHit); dodge = E(Stat.SkillDodge); focus = f01; attitude = a01;
            // general game sense = the role's own three stats; teamwork = roaming (junglers: ganking sense)
            var rs = PlayerData.RoleStats(u.slot);
            dec = (E(rs[0]) + E(rs[1]) + E(rs[2])) / 3f;
            tw = IsJungler ? (gank + path) * 0.5f : roam;
            float mastery = p.mastery[u.champ.index] / 100f;
            // comfort: a champion that suits the player's preference (carry / support / poke / melee) is played a bit sharper
            effMech = Mathf.Clamp01(hit * (1f - MasteryMech) + mastery * MasteryMech + (p.Prefers(u.champ) ? PrefComfort : 0f));
            reaction = Mathf.Lerp(0.6f, 0.12f, dec);
            dodgeReact = Mathf.Lerp(0.6f, 0.14f, dodge);
            dodgeChance = Mathf.Lerp(0.02f, 0.88f, dodge * 0.8f + dec * 0.2f);
            noise = Mathf.Lerp(0.75f, 0.03f, dec);
        }

        float commitUntil;

        /// <summary>We went in: no backing out for a few seconds unless it's going really badly.</summary>
        public void Commit(float seconds) => commitUntil = Mathf.Max(commitUntil, s.time + seconds);
        public float commitUntilPublic => commitUntil;

        /// <summary>A good or bad play landed: mood moves (attitude decides how much each way).</summary>
        public void Mood(float delta)
        {
            float a01 = Norm(u.player[Stat.Attitude]);
            delta *= delta >= 0 ? Mathf.Lerp(0.6f, 1.4f, a01) : Mathf.Lerp(1.4f, 0.35f, a01);
            u.mood = Mathf.Clamp(u.mood + delta, -1f, 1f);
        }

        /// <summary>Damage multiplier on jungle monsters (clear speed comes from Smiting).</summary>
        public float MonsterDamage => IsJungler ? (0.78f + 0.45f * smite) * ClearMul : 1f;

        /// <summary>
        /// Any class can jungle: a low-damage champion (support, mage, tank) clears camps faster, as if its jungle item
        /// made up the gap to a fighter's attack damage (85), so a support jungler isn't a level behind by minute 10.
        /// </summary>
        float ClearMul => 1f + JungleClearCatchUp * Mathf.Max(0f, 1f - u.champ.ad / 85f) / 0.45f;
        public static float JungleClearCatchUp = 0.35f;

        /// <summary>
        /// Does this pro make the smart call this time? Rolled per decision, so skill shades smoothly from
        /// "never" (decisions 0.1) to "always" (0.6+) instead of flipping at a threshold.
        /// </summary>
        bool Smart
        {
            get
            {
                if (!StickyRolls) return s.Rand < SmartChance;
                // one roll held for a moment: a player has a sharp or a sloppy stretch, instead of a fresh coin every
                // twentieth of a second (which averaged every pro out to the same play)
                if (s.time >= smartT) { smartRoll = s.Rand; smartT = s.time + SmartHold * s.Range(0.7f, 1.3f); }
                return smartRoll < SmartChance;
            }
        }
        float smartRoll, smartT = -1f;
        /// <summary>
        /// How often this pro makes the smart call. Spread over the range pros actually have: about 45% at 60,
        /// 70% at 75, 90% at 85, always from 92 (the old curve was already "always" at 63, so every pro played alike).
        /// </summary>
        float SmartChance => ProScale ? Mathf.Clamp01(0.15f + (dec - 0.35f) * 1.45f) : Mathf.Clamp01(0.25f + (dec - 0.1f) * 1.5f);
        public static bool StickyRolls = true, ProScale = true;
        public static float PrefComfort = 0.05f;
        public static float MasteryMech = 0.1f;   // share of mechanics (aim, spell damage edge) that comes from champion mastery (was 0.25)   // aim / mechanics bonus on a champion that suits the player's preference
        public static float SmartHold = 1.5f;

        /// <summary>A fixed 0..1 number for this player and that unit: a misread that sticks (a weak farmer keeps
        /// misjudging the same minion instead of rolling again every think).</summary>
        /// <summary>How this farmer reads a minion's last-hit moment: 1.02 = right, more = swings early.</summary>
        float Judge(Unit m) => 1.02f + (Fixed(m, 1) * 2f - 1f) * Mathf.Lerp(0.5f, 0.02f, cs);

        float Fixed(Unit other, int salt)
        {
            uint h = (uint)(u.id * 73856093) ^ (uint)(other.id * 19349663) ^ (uint)(salt * 83492791) ^ (uint)s.seed;
            h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }
        public const int UltLevel = 6;

        public void OnRespawn() { target = null; mode = IsJungler ? Mode.Jungle : Mode.Lane; dodgeT = 0; gankTarget = null; }

        bool Squishy => u.champ.role == Role.Assassin || u.champ.role == Role.Marksman || u.champ.role == Role.Mage || (u.champ.role == Role.Support && u.champ.Ranged);
        TeamCall Call => s.calls[u.team];
        GamePlan GP => s.plans[u.team];
        /// <summary>What one basic attack does to t. (2026-11-27 fix: mages' attacks deal MageAutoMul to everything, minions
        /// included, but this used to read full damage - mid mages swung for last hits that left the minion alive, and their
        /// own minions took 15-17% of mid's wave.)</summary>
        float MyHit(Unit t) => u.ad * 100f / (100f + t.armor) * (MageHitFix && u.IsChamp && u.champ.role == Role.Mage ? MatchSim.MageAutoMul : 1f);
        public static bool MageHitFix = true;

        /// <summary>Junglers leave a near-dead champion to the laner who is hitting it (pro teams feed kills to carries).</summary>
        public static bool LeaveKills = true;
        public static float LeaveChance = 0.4f;   // junglers: the same for every jungler, a habit, not a skill - and only sometimes
        public static float SupportHold = 0.85f;  // supports: how often they keep a big skill back for their marksman's kill
        public static bool SupportAutoKills = true;   // (test switch) a support's own auto attack may take the kill
        Unit leaveTarget; float leaveUntil;
        public static int LeaveCount, LeaveChecks;   // test counters

        /// <summary>
        /// True while this jungler should hold its damage on `t`: it is under 30% health, a laner (not the support) is
        /// on it within reach and can finish it in about three hits. A support only holds its damaging skills (40%
        /// health, its marksman in reach); its autos always swing. Decided once per target for 0.8 s either way,
        /// `LeaveChance` / `SupportHold` of the time (tying it to decision skill handed the weaker team kills).
        /// </summary>
        bool LeaveKill(Unit t, bool skill)
        {
            if (!LeaveKills || !(IsJungler || (IsSupport && DuoLanes)) || t == null || !t.IsChamp || !t.alive) return false;
            // a support never holds its auto attacks: a last hit it lands with them is its kill. It only keeps its
            // damaging skills and ult back so it doesn't blow one to steal the marksman's kill
            if (IsSupport && SupportAutoKills && !skill) return false;
            if (leaveTarget == t && s.time < Mathf.Abs(leaveUntil)) return leaveUntil > 0;   // decided for this target a moment ago (negative = take it)
            float left = t.hp + t.shield;
            if (left > t.maxHp * (IsSupport ? 0.4f : 0.3f)) return false;
            LeaveChecks++;
            foreach (var a in s.Allies(u))
            {
                if (a == u || !a.alive || a.slot == 1 || a.slot == 4 || a.Busy || (IsSupport && a.slot != 3)) continue;   // a support leaves it to its marksman
                // the laner is on it (or fighting right beside it), close enough to hit it within a second, and three of its hits finish it
                bool onIt = a.brain.target == t || (a.brain.mode == Mode.Fight && (a.pos - t.pos).magnitude < a.range + 2f);
                // a support is more generous: its marksman only has to be in reach, and four hits will do
                if (IsSupport) { if ((a.pos - t.pos).magnitude > a.range + 2.5f + t.radius || a.brain.MyHit(t) * 4f < left) continue; }
                else if (!onIt || (a.pos - t.pos).magnitude > a.range + 0.6f + t.radius || a.brain.MyHit(t) * 3f < left) continue;
                if (s.Rand > (IsSupport ? SupportHold : LeaveChance)) { leaveTarget = t; leaveUntil = -s.time - 0.8f; return false; }
                leaveTarget = t; leaveUntil = s.time + 0.8f; LeaveCount++;
                return true;
            }
            return false;
        }

        // ================================================================ PER STEP
        public void Tick(float dt)
        {
            refreshT -= dt;
            if (refreshT <= 0) { refreshT = 3f; Refresh(); }
            u.mood *= Mathf.Exp(-dt / 45f);
            if (u.hasSmite) CheckSmite();
            CheckDodges();
            if (dodgeT > 0)
            {
                dodgeT -= dt;
                s.MoveToward(u, dodgeGoal);
                if (u.Ranged && effMech > 0.6f && s.CanAttack(u, target)) s.Attack(u, target);
                return;
            }
            thinkT -= dt;
            if (thinkT <= 0)
            {
                Think();
                thinkT = reaction * s.Range(0.8f, 1.2f);
            }
            if (mode == Mode.Recall && !recallWalk) return;
            Act();
        }

        /// <summary>Two or more of our minions inside an enemy structure's reach (it shoots them, not us).</summary>
        bool MinionsTanking(Unit st) => Npc.MinionCount(s, u.team, st.pos, st.range + 0.5f) >= 2;

        void Act()
        {
            if (u.tauntBy != null && u.tauntBy.alive)
            {
                if (s.CanAttack(u, u.tauntBy)) s.Attack(u, u.tauntBy);
                else s.MoveToward(u, u.tauntBy.pos, u.range * 0.8f);
                return;
            }
            if (target != null && (!target.alive || (target.IsChamp && !target.Targetable(u)) || s.Invulnerable(target))) target = null;
            // the hard rule (2026-11-24, user: "0 hit tower no minion calls ever"): nobody hits an enemy tower or core
            // unless at least two of our minions are inside its reach - whatever the call, the numbers or the buffs.
            // Their wave is gone mid-swing: drop it and step back out of its reach.
            if (target != null && target.IsStructure && target.team != u.team && !MinionsTanking(target))
            {
                goal = target.pos + (Map.Core(u.team) - target.pos).normalized * (target.range + 1.5f);
                target = null;
            }
            // a monster on us that we aren't fighting (2026-11-25, user: pulled the drake, "hid" a few metres away and it
            // kept hitting them till death): walk right out of its reach - past where it gives up - not to a waiting spot
            if ((Npc.TestOld & 8) == 0 && monsterOn != null && monsterOn.alive && monsterOn.npcTarget == u && target != monsterOn
                && mode != Mode.Fight && mode != Mode.Retreat)
            {
                float clear = (monsterOn.camp.def.side == 2 ? Npc.PitGiveUp : Npc.GiveUp) + 1.5f;
                Vector2 dir = u.pos - monsterOn.home;
                if (dir.sqrMagnitude < 0.01f) dir = Map.Core(u.team) - monsterOn.home;
                if (dir.sqrMagnitude < clear * clear) { goal = Map.Clamp(monsterOn.home + dir.normalized * clear); target = null; }
            }

            if (mode == Mode.Retreat)
            {
                // melee can swing at someone glued to them; nobody stops to aim while running
                if (!u.Ranged && target != null && target.IsChamp && s.CanAttack(u, target)) s.Attack(u, target);
                s.MoveToward(u, goal);
                return;
            }
            if (target != null && s.InRange(u, target))
            {
                if (kiteNow && threat != null && threat.alive && u.atkCd > 0.12f) { s.MoveToward(u, goal); return; }
                // a last hit: swing when the hit will finish it as it lands, not before (a swing that leaves it on
                // a sliver is a lost minion - the next one isn't back in time)
                if (lastHitPick && mode == Mode.Lane && target.kind == Kind.Minion && (DebugOff & 512) == 0 && u.atkCd <= 0)
                {
                    float land = u.Ranged ? (target.pos - u.pos).magnitude / 10f : 0f;
                    float at = target.hp - target.recentDamage / 1.5f * land * cs;
                    if (at > MyHit(target) * (StickyRolls ? Judge(target) : 1.02f)) { u.vel = Vector2.zero; return; }
                }
                if (LeaveKill(target, false)) { u.vel = Vector2.zero; return; }
                if (u.atkCd <= 0 && mode == Mode.Lane && target.kind == Kind.Minion && HoldSwing(target)) { u.vel = Vector2.zero; return; }
                if (u.atkCd <= 0) s.Attack(u, target);
                // hold position between hits unless last-hitting needs a better spot
                u.vel = Vector2.zero;
                return;
            }
            if (target != null && !kiteNow && (mode == Mode.Fight || mode == Mode.Jungle || mode == Mode.Plan || ChasingFarm() || Trading))
            {
                Vector2 to = target.pos;
                if (Smart && mode != Mode.Fight && Npc.TowerThreat(s, u.team, to)) { s.MoveToward(u, goal, 0.1f); return; }
                s.MoveToward(u, to, u.range * 0.85f);
                return;
            }
            s.MoveToward(u, goal, 0.15f);
        }

        bool ChasingFarm() => mode == Mode.Lane && target != null && !target.IsChamp;

        /// <summary>(test switch) good farmers don't spoil their own last hits (2026-11-23).</summary>
        public static bool CsDiscipline = true;

        /// <summary>
        /// Don't spoil a last hit: a swing at a minion it won't kill is held back when (a) it would leave that minion
        /// low enough for the wave to finish before our next swing is ready, or (b) another minion in reach drops into
        /// our last-hit window before then (we'd be mid-cooldown when it does). Good farmers almost always hold; weak
        /// ones just hit what's in front of them. Before this, ~40% of the minions a laner stood next to died to the
        /// wave or a tower - mostly while our swing was on cooldown from hitting something else.
        /// </summary>
        bool HoldSwing(Unit target)
        {
            if (!CsDiscipline || (DebugOff & 512) != 0) return false;
            float hit = MyHit(target);
            float land = u.Ranged ? (target.pos - u.pos).magnitude / 10f : 0f;
            float dpsT = target.recentDamage / 1.5f;
            if (target.hp - dpsT * land <= hit * 1.02f) return false;          // it's a last hit: take it
            if ((StickyRolls ? Fixed(target, 4) : s.Rand) > 0.25f + 0.75f * cs) return false;   // sloppy farmers just swing
            float ready = u.AttackInterval + land;
            // (a) after our hit, will the wave take it before we can swing again?
            float after = target.hp - hit - dpsT * ready;
            if (dpsT > 1f && after < hit * 0.3f) return true;
            // (b) another minion becomes a last hit before we're ready again
            foreach (var m in s.minions)
            {
                if (!m.alive || m == target || m.team == u.team || m.lane != target.lane) continue;
                float d = (m.pos - u.pos).magnitude;
                if (d > u.range + u.radius + m.radius + 1.5f) continue;
                float soon = m.hp - m.recentDamage / 1.5f * ready;
                if (soon <= MyHit(m) * 1.05f && soon > -MyHit(m) * 0.3f) return true;
            }
            return false;
        }

        // ================================================================ DODGING
        void CheckDodges()
        {
            if (u.Busy) return;
            int me = u.cid;
            foreach (var z in s.zones)
            {
                if (z.team == u.team || z.judged[me] || s.time - z.born < dodgeReact) continue;
                z.judged[me] = true;
                Vector2 d = u.pos - z.pos;
                float dist = d.magnitude;
                if (dist > z.radius + u.radius * 0.5f + 0.1f || z.timer < 0.08f) continue;
                if (s.Rand > dodgeChance) continue;
                Vector2 dir = dist > 0.05f ? d / dist : new Vector2(s.Range(-1, 1), s.Range(-1, 1)).normalized;
                float need = z.radius - dist + u.radius + 0.35f;
                if (need / u.MoveSpeed(s) > z.timer + 0.05f) continue;
                dodgeGoal = Map.Clamp(u.pos + dir * need);
                dodgeT = Mathf.Max(dodgeT, need / u.MoveSpeed(s) + 0.05f);
                s.Emit(new SimEvent { type = Ev.Dodge, a = u.pos, x = u });
                Mood(0.04f);
            }
            foreach (var p in s.shots)
            {
                if (p.ab == null || p.team == u.team || p.judged[me] || s.time - p.born < dodgeReact) continue;
                p.judged[me] = true;
                Vector2 rel = u.pos - p.pos;
                float along = Vector2.Dot(rel, p.dir);
                if (along < 0 || along > p.left) continue;
                Vector2 perp = rel - p.dir * along;
                float pm = perp.magnitude;
                float hitR = p.width + u.radius;
                if (pm > hitR + 0.05f) continue;
                if (s.Rand > dodgeChance) continue;
                Vector2 side = pm > 0.05f ? perp / pm : new Vector2(-p.dir.y, p.dir.x) * (s.Rand < 0.5f ? 1 : -1);
                float need = hitR - pm + 0.25f;
                if (need / u.MoveSpeed(s) > along / p.speed) continue;
                dodgeGoal = Map.Clamp(u.pos + side * need);
                dodgeT = Mathf.Max(dodgeT, need / u.MoveSpeed(s) + 0.05f);
                s.Emit(new SimEvent { type = Ev.Dodge, a = u.pos, x = u });
                Mood(0.04f);
            }
        }

        // ================================================================ SMITE
        /// <summary>
        /// Securing big monsters: once one near us drops into Smite range we fire after our own reaction time.
        /// Good smiters read the threshold exactly and react fast (and steal from the other jungler); poor ones
        /// misjudge it - early (wasted) or late (lost).
        /// </summary>
        void CheckSmite()
        {
            if (u.smiteCharges <= 0 || u.smiteCd > 0 || u.Busy) { smiteWatch = -1; return; }
            Unit best = null;
            foreach (var c in s.camps)
            {
                if (!c.up || c.def.side != 2) continue;
                var m = c.unit;
                if ((m.pos - u.pos).sqrMagnitude > 25f || m.hp >= m.maxHp) continue;
                best = m;
            }
            if (best == null) { smiteWatch = -1; return; }
            float dmg = s.SmiteDamage(u);
            float misjudge = Mathf.Lerp(0.55f, 0.03f, smite);
            if (smiteWatch < 0) smiteWatch = 1f + s.Range(-misjudge, misjudge);   // how this player reads "smite range"
            if (best.hp > dmg * smiteWatch) return;
            float delay = Mathf.Lerp(0.55f, 0.04f, smite);
            if (best.recentDamage > 0 && s.Rand < MatchSim.Dt / Mathf.Max(0.05f, delay)) { s.Smite(u, best); smiteWatch = -1; }
        }

        // ================================================================ THINK
        void Think()
        {
            kiteNow = false; threat = null;
            near.Clear();
            foreach (var e in s.EnemyChamps(u)) if (e.Targetable(u) && (e.pos - u.pos).sqrMagnitude < 10f * 10f) near.Add(e);
            // a low enemy we're fighting stays on our mind as he runs: followed further than we'd notice a stranger
            if (mode == Mode.Fight && target != null && target.IsChamp && target.alive && target.team != u.team && target.HpPct < 0.4f)
            { chase = target; chaseUntil = s.time + Mathf.Lerp(0.6f, 2.2f, dec); }
            if (chase != null && (!chase.alive || s.time > chaseUntil || Map.InFountain(chase.pos, chase.team))) chase = null;
            if (chase != null && !near.Contains(chase) && chase.Targetable(u) && (chase.pos - u.pos).sqrMagnitude < 16f * 16f) near.Add(chase);

            if (s.duel) { DuelThink(); return; }       // 1v1 lab: fight to the death (MatchSim.Duel.cs)
            if (u.tpT > 0) { target = null; return; }   // channelling Teleport
            // ---- never stand under an enemy tower unless it's a dive worth making
            if (mode != Mode.Recall && EscapeTower()) return;

            // ---- going home: channel only where nothing can reach us in the 3.5 s; stop the channel as soon as
            // anything comes at us and walk home instead of standing there to be hit
            if (mode == Mode.Recall)
            {
                if (u.recallT > 0)
                {
                    if (!SafeRecalls || !RecallThreat()) return;
                    u.recallT = 0; recallWalk = true; RecallStops++;
                }
                if (recallWalk && !Map.InFountain(u.pos, u.team))
                {
                    if (near.Count > 0) { recallWalk = false; NoteRetreat(3); mode = Mode.Retreat; }
                    else
                    {
                        target = null;
                        if (RecallSafe()) { BeginChannel(); return; }
                        goal = Map.Fountain(u.team);
                        return;
                    }
                }
                else { recallWalk = false; mode = IsJungler ? Mode.Jungle : Mode.Lane; }   // home, or the channel was cut
            }
            monsterOn = MonsterOnMe();
            if (mode == Mode.Retreat && (u.HpPct > 0.75f || Map.InFountain(u.pos, u.team))) mode = IsJungler ? Mode.Jungle : Mode.Lane;
            // safe again: go home if hurt, otherwise back to work (never park at a tower) - not while a monster is still on us
            if (mode == Mode.Retreat && near.Count == 0 && monsterOn == null)
            {
                if (u.HpPct < 0.55f && Smart) { StartRecall(); return; }
                mode = IsJungler ? Mode.Jungle : Mode.Lane;
            }

            // a gank counts the teammates converging on it, not just who's already here
            float bal = LocalBalance(GankTarget != null ? 15f : 10f);
            float lowLine = Mathf.Lerp(0.06f, 0.3f, dec) - 0.05f * aggr;
            if (mode != Mode.Retreat && u.HpPct < lowLine && (bal < 1.3f || !Smart) && near.Count > 0) { NoteRetreat(0); mode = Mode.Retreat; }
            // reading the fight: at the rate we're being hit, how long have we got? A good player leaves with a few
            // seconds in hand unless he's about to finish someone; a weak one stays until it's too late
            inDanger = false;
            if ((near.Count > 0 || monsterOn != null) && (DebugOff & 256) == 0)
            {
                float left = (u.hp + u.shield) / Mathf.Max(1f, u.recentDamage / 1.5f);
                float warn = Mathf.Lerp(EscapeWarnLo, EscapeWarnHi, dec) * (1f - 0.15f * aggr) * (1f + (s.Rand - 0.5f) * Mathf.Lerp(0.8f, 0.2f, dec));
                warn *= u.slot == 3 ? AdcCaution : u.slot == 2 ? MidCaution : 1f;   // role targets: the carries leave with more in hand (ADCs and mids died the most, nearly all while already running)
                bool finishing = target != null && target.IsChamp && target.alive && target.HpPct < 0.3f && Killable(target);
                // a monster on us (2026-11-25): the same read; stay only to finish it off
                if (near.Count == 0) finishing = monsterOn.HpPct < 0.12f;
                // having just turned on a lone chaser: see it through unless it's going badly (health under TurnMinHp)
                bool turned = s.time < turnUntil && turnedOn != null && turnedOn.alive && u.HpPct > TurnMinHp;
                inDanger = left < warn && u.HpPct < (u.slot == 3 ? 0.8f : 0.7f) && !finishing && !turned && (bal < 2f || near.Count == 0);
                if (inDanger && mode != Mode.Retreat && mode != Mode.Recall) { NoteRetreat(1); mode = Mode.Retreat; Escapes++; }
                // trading out (2026-11-27, user: "every touch shouldn't lead to death"): in the lane phase a laner losing
                // the exchange - under TradeOutHp and TradeOutGap below the healthiest enemy here - leaves before it becomes
                // a chase (78% of lane deaths were players who started running at ~33% health)
                if (CalmLanes && !inDanger && !finishing && mode == Mode.Fight && near.Count > 0 && !IsJungler && Call.plan == Plan.Lane
                    && s.Minutes < TradeOutMins && u.HpPct < TradeOutHp && (Smart || s.Rand < 0.5f))
                {
                    float top = 0f; foreach (var e in near) top = Mathf.Max(top, e.HpPct);
                    if (top - u.HpPct > TradeOutGap) { inDanger = true; NoteRetreat(1); mode = Mode.Retreat; Escapes++; TradeOuts++; }
                }
            }
            // backed off to our own tower with health to spare: turn round - whoever followed us in is the one in trouble
            if (mode == Mode.Retreat && near.Count > 0 && (DebugOff & 128) == 0 && !inDanger && u.HpPct > Mathf.Max(lowLine + 0.12f, 0.3f)
                && Npc.TowerAt(s, u.team, u.pos, 0f) != null && s.Rand < 0.4f + 0.6f * dec)
                mode = IsJungler ? Mode.Jungle : Mode.Lane;
            if (mode == Mode.Retreat && near.Count == 0 && monsterOn == null && Smart && u.HpPct < 0.6f && !Map.InFountain(u.pos, u.team)) { StartRecall(); return; }
            // turning on the chaser (2026-11-27, user: "ADCs turn and kill the enemy support who is over-chasing"): 68 of 79
            // marksman deaths came while running, mostly run down by one enemy. Running from a lone chaser we (with any
            // teammates close by) can beat - or finish - is a mistake: turn and fight it. Good players read it.
            if (TurnOnChaser && Squishy && u.Ranged && !IsSupport && mode == Mode.Retreat && near.Count > 0 && u.HpPct > TurnMinHp && (DebugOff & 128) == 0 && s.Rand < 0.25f + 0.75f * dec)
            {
                Unit chaser = null; int chasers = 0;
                foreach (var e in near) if (e.brain.target == u && (e.pos - u.pos).sqrMagnitude < 64f) { chasers++; chaser = e; }
                if (chasers == 1 && near.Count <= 2 && !Npc.TowerThreat(s, u.team, chaser.pos))
                {
                    float mine = Power(u), theirs = 0f;
                    foreach (var a in s.Allies(u)) if (a != u && a.alive && (a.pos - u.pos).sqrMagnitude < 64f) mine += Power(a);
                    foreach (var e in near) theirs += Power(e);
                    if (Killable(chaser) || mine >= theirs * TurnBal)
                    { mode = Mode.Fight; target = chaser; inDanger = false; Commit(2.5f); turnUntil = s.time + 2.5f; turnedOn = chaser; TurnArounds++; }
                }
            }
            // the support turns back for its marksman: someone is on our marksman close by - help (peel), even from a
            // retreat, while the support has health to spare (good supports every time)
            if (SupportPeel && IsSupport && (mode == Mode.Retreat || mode == Mode.Lane || mode == Mode.Plan) && u.HpPct > PeelMinHp && s.Rand < 0.3f + 0.7f * dec)
            {
                var adc = BotCarry();
                if (adc != null && (adc.pos - u.pos).sqrMagnitude < 10f * 10f)
                {
                    Unit diver = null; float dd = PeelReach;
                    foreach (var e in near)
                    {
                        if (e.brain.target != adc || Npc.TowerThreat(s, u.team, e.pos)) continue;
                        float d2 = (e.pos - adc.pos).magnitude;
                        if (d2 < dd) { dd = d2; diver = e; }
                    }
                    if (diver != null && (mode != Mode.Fight || target != diver))
                    { mode = Mode.Fight; target = diver; inDanger = false; Commit(2f); turnUntil = s.time + 2f; turnedOn = diver; Peels++; SupportPeels++; }
                }
            }

            // gold to spend: good players go home to finish an item (or with a big pile) when nothing's going on;
            // weak players carry gold around for far too long
            if (mode != Mode.Retreat && near.Count == 0 && !Map.InFountain(u.pos, u.team) && s.time > shopCheck)
            {
                shopCheck = s.time + 2f;
                var nb = NextBuy(out _, out int price);
                if (nb != null && u.purse >= price && !Call.InPlan(s, u) && mode != Mode.Gank)
                {
                    bool worth = Smart ? nb.tier == ItemTier.Purple || u.purse >= 1300 || (u.HpPct < 0.65f && u.purse >= 700) : u.purse >= 2000;
                    if (worth && s.Rand < 0.6f) { StartRecall(); return; }
                }
            }

            // recall when low and safe
            float homeLine = Mathf.Lerp(0.12f, 0.38f, dec);
            if (mode != Mode.Retreat && near.Count == 0 && u.HpPct < homeLine && !Map.InFountain(u.pos, u.team) && (Smart || s.Rand < 0.3f))
            { StartRecall(); return; }

            if (mode == Mode.Retreat)
            {
                gankTarget = null;
                goal = SafePoint();
                target = near.Count > 0 ? Nearest(near) : null;
                if (!u.Busy) TryAbility(u.champ.skill, false, true);
                if (!u.Busy) TryAbility(u.champ.skill2, false, true);
                return;
            }

            // ---- the top laner's Teleport: into a far fight or a team call
            if (TryTeleport()) return;

            // ---- he slipped into fog or a bush: good players follow to where he was last seen for a moment
            if (chase != null && !chase.Targetable(u) && u.HpPct > 0.35f && mode == Mode.Fight)
            {
                var at = chase.lastSeenPos[u.team];
                if (!Npc.TowerThreat(s, u.team, at) && (at - u.pos).sqrMagnitude > 1f) { goal = at; target = null; return; }
            }

            // ---- fight?
            if (near.Count > 0 && WantFight(bal))
            {
                if (mode != Mode.Fight && FightWhy != null) { string k = (s.Minutes < 5 ? "0-5 " : s.Minutes < 10 ? "5-10 " : s.Minutes < 15 ? "10-15 " : "15+ ") + why; FightWhy[k] = (FightWhy.TryGetValue(k, out var c) ? c : 0) + 1; }
                if (mode != Mode.Fight) StartWhy = why;
                mode = Mode.Fight;
                PickTarget();
                if (!u.Busy) TryAbility(u.champ.ult, true, false);
                // combo: the skill that locks the target down goes first (good players), then the damage
                var first = Opener(); var second = first == u.champ.skill ? u.champ.skill2 : u.champ.skill;
                if (!u.Busy) TryAbility(first, false, false);
                if (!u.Busy) TryAbility(second, false, false);
                PlanFightMovement();
                return;
            }
            if (near.Count > 0 && Smart)
            {
                // outnumbered: back off toward our tower, keep farming only where it's safe.
                // (2026-11-27, user: "retreat, farm, retreat, farm - why are they so scared of farming") This used to be any
                // power read under 0.75 - a 1v1 laner at 70% health against a full one counted as outnumbered and ran to
                // the tower and back 50-80 times every 10 minutes (1.2 s each, mostly untouched). Now (CalmLanes):
                //  - more of them than us here and weaker (BackOffBal): a real retreat, held BackOffHold s;
                //  - even numbers but far weaker (OutpoweredBal, e.g. low on health): no retreat - LaneTask farms from
                //    GiveGroundBack m further back for GiveGroundHold s, still taking last hits;
                //  - and for GiveGroundHold s after either, the laner keeps that distance (no walking straight back in).
                var ownTower = NearestOwnTower();
                int ours = 0; foreach (var a in s.Allies(u)) if (a.alive && (a.pos - u.pos).sqrMagnitude < 100f) ours++;
                bool far = ownTower != null && (ownTower.pos - u.pos).sqrMagnitude > 25f;
                if (!CalmLanes)
                {
                    if (far && bal < 0.75f) { NoteRetreat(2); mode = Mode.Retreat; goal = ownTower.pos + (Map.Core(u.team) - ownTower.pos).normalized * 2.5f; target = null; return; }
                }
                else if (far && ((Threats() > ours && bal < BackOffBal) || (bal < LowBackOffBal && u.HpPct < LowBackOff) || s.time < backOffUntil))
                {
                    if (s.time >= backOffUntil) backOffUntil = s.time + BackOffHold;
                    giveGroundUntil = s.time + BackOffHold + GiveGroundHold;
                    NoteRetreat(Threats() > ours ? 2 : 4); mode = Mode.Retreat; goal = ownTower.pos + (Map.Core(u.team) - ownTower.pos).normalized * 2.5f; target = null;
                    return;
                }
                else if (bal < OutpoweredBal)
                {
                    if (s.time >= giveGroundUntil) NoteRetreat(4);
                    giveGroundUntil = s.time + GiveGroundHold;
                }
            }

            // ---- game plan: our jungler sneaks into their objective to smite-steal it
            if (IsJungler && GP.steal && StealPlay()) return;

            // ---- the call sent us back to clear a wave at one of our buildings
            if (Call.IsGuard(u) && Call.waveAt != null) { mode = Mode.Lane; ClearWave(Call.waveAt); return; }

            // ---- the map
            bool joined = Call.InPlan(s, u) && s.time - Call.planSince >= Mathf.Lerp(7f, 0f, tw);
            // walking back in alone to a call that's already outnumbered there just feeds: a good player waits for
            // the team (farms nearby) instead of running straight at five of them
            if (joined && WaitForTeam && Smart && (Call.rally - u.pos).sqrMagnitude > 18f * 18f && s.Rand < dec)
            {
                int ours = 0, theirs = 0;
                foreach (var a in s.Allies(u)) if (a != u && a.alive && (a.pos - Call.rally).sqrMagnitude < 15f * 15f) ours++;
                foreach (var e in s.EnemyChamps(u)) if (e.alive && e.seen[u.team] && (e.pos - Call.rally).sqrMagnitude < 15f * 15f) theirs++;
                if (theirs > ours + 1 && Call.plan != Plan.Defend) joined = false;
            }
            // waves first: on the call, but my lane needs pushing - shove it (skills on the wave), then go
            if (joined && TeamCall.WaveFirst && !Call.Desperate(s, u.team) && LaneNeedsPush())
            {
                if (s.time - pushFirstSince > TeamCall.PushFirstMax + 10f) { pushFirstSince = s.time; TeamCall.PushFirsts++; }
                if (s.time - pushFirstSince < TeamCall.PushFirstMax) { joined = false; shoveUntil = s.time + 1f; }
            }
            if (!u.Busy) UseSweeper();
            if (joined) { mode = Mode.Plan; PlanTask(); }
            else if (!(IsJungler && KeepGanks && GankOn) && WardTrip()) { }
            else if (IsJungler) JungleTask();
            else if (Roaming()) { }
            else { mode = Mode.Lane; LaneTask(); }
        }

        /// <summary>Safer recalls for every role (switch off to compare): never channel next to enemies, minions,
        /// a monster that's on us or an enemy tower - walk toward home until it's quiet - and stop the channel when
        /// something comes.</summary>
        public static bool SafeRecalls = true;
        /// <summary>(test switch) laners and objective calls react to ward pings (MatchSim.AddPing).</summary>
        public static bool PingReact = true;
        public static int PingBackoffs;
        public static float GankTime = 14f;      // how long a jungler keeps at one gank before giving up
        public static bool KeepGanks = true;
        public static int GankFromLevel = 3;      // no level-1 ganks: clear first (a squishy jungler that ganked at 0:48 never got a camp)     // (test switch) a gank survives a fight or ward stop on the way
        public static int RecallStops;
        public const float RecallClear = 12f;      // a seen enemy champion this close (plus his range) = not here
        bool recallWalk;

        void StartRecall()
        {
            mode = Mode.Recall;
            gankTarget = null;
            target = null;
            // only a poor decision-maker channels where he stands now and then
            if (!SafeRecalls || RecallSafe() || (!Smart && s.Rand < 0.2f)) BeginChannel();
            else { recallWalk = true; goal = Map.Fountain(u.team); }
        }

        void BeginChannel()
        {
            recallWalk = false;
            u.recallT = s.colossusT[u.team] > 0 ? MatchSim.ColossusRecall : 3.5f;
            target = null;
            u.vel = Vector2.zero;
        }

        /// <summary>Could anything reach us during a channel here?</summary>
        bool RecallSafe()
        {
            if (u.recentDamage > u.maxHp * 0.02f) return false;
            foreach (var e in s.EnemyChamps(u))
            {
                if (!e.alive) continue;
                float d = (e.pos - u.pos).magnitude;
                if (e.seen[u.team] && d < RecallClear + e.range) return false;
                // gone into fog or a bush close by a moment ago: he may be right there
                if (!e.seen[u.team] && s.time - e.lastSeen[u.team] < 6f && (e.lastSeenPos[u.team] - u.pos).magnitude < RecallClear + 2f) return false;
            }
            return QuietAround(7.5f);
        }

        /// <summary>During the channel: is something about to hit us?</summary>
        bool RecallThreat()
        {
            if (u.recentDamage > 1f) return true;
            foreach (var e in s.EnemyChamps(u))
                if (e.alive && e.seen[u.team] && (e.pos - u.pos).magnitude < e.range + 6f) return true;
            return !QuietAround(5.5f);
        }

        /// <summary>No enemy minion within r, no monster after us, no enemy tower in range.</summary>
        bool QuietAround(float r)
        {
            foreach (var m in s.minions) if (m.alive && m.team != u.team && (m.pos - u.pos).sqrMagnitude < r * r) return false;
            foreach (var x in s.units) if (x.alive && x.kind == Kind.Monster && x.npcTarget == u) return false;
            return !Npc.TowerThreat(s, u.team, u.pos);
        }

        Unit Nearest(List<Unit> list)
        {
            Unit b = null; float bd = float.MaxValue;
            foreach (var e in list) { float d = (e.pos - u.pos).sqrMagnitude; if (d < bd) { bd = d; b = e; } }
            return b;
        }

        /// <summary>(tests) why players start retreating, by slot: 0 low health, 1 the danger read, 2 outnumbered, 3 a walk
        /// home met someone. RetreatNoHit = the same, when no enemy champion had hit them in the last 3 s.</summary>
        public static int[,] RetreatWhy = new int[5, 5], RetreatNoHit = new int[5, 5];   // reason 4 = outpowered (even numbers)
        /// <summary>Calm lanes (2026-11-27, see the outnumbered back-off in Act): off = the old any-power-under-0.75 rule.</summary>
        public static bool CalmLanes = true;
        public static float BackOffBal = 0.75f, OutpoweredBal = 0.75f, BackOffHold = 2.5f, GiveGroundHold = 4f, GiveGroundBack = 4f, LowBackOff = 0.5f, LowBackOffBal = 0.45f;
        float backOffUntil, giveGroundUntil;

        /// <summary>Enemy champions here that are actually coming at us: within ThreatClose m, targeting us, or hit us in
        /// the last 3 s (not one walking past at the edge of sight).</summary>
        int Threats()
        {
            int n = 0;
            foreach (var e in near)
            {
                Vector2 to = u.pos - e.pos;
                bool coming = Vector2.Dot(e.vel, to.normalized) > ThreatApproach;   // running at us (a gank on its way)
                if (to.sqrMagnitude < ThreatClose * ThreatClose || coming || e.brain.target == u || s.time - u.hitBy[e.cid] < 3f) n++;
            }
            return n;
        }
        public static float ThreatClose = 7f, ThreatApproach = 2f, GiveGroundReach = 0.7f;
        public static float TradeOutHp = 0.5f, TradeOutGap = 0.15f, TradeOutMins = 14f, LaneStayBar = 1.15f, LaneFightMins = 12f;
        public static int TradeOuts;
        /// <summary>The furthest this champion can hit from: its attack or its basic skills.</summary>
        static float Reach(Unit e)
        {
            float r = e.range;
            if (e.champ != null) { if (e.champ.skill != null) r = Mathf.Max(r, e.champ.skill.range); if (e.champ.skill2 != null) r = Mathf.Max(r, e.champ.skill2.range); }
            return r;
        }
        void NoteRetreat(int why)
        {
            if (mode == Mode.Retreat) return;
            RetreatWhy[u.slot, why]++;
            bool hit = false;
            foreach (var e in s.EnemyChamps(u)) if (e.cid >= 0 && s.time - u.hitBy[e.cid] < 3f) hit = true;
            if (!hit) RetreatNoHit[u.slot, why]++;
        }

        Vector2 SafePoint()
        {
            var t = NearestOwnTower();
            Vector2 home = t != null && (t.pos - u.pos).sqrMagnitude > 9f ? t.pos + (Map.Core(u.team) - t.pos).normalized * 2f : Map.Fountain(u.team);
            if ((near.Count == 0 && monsterOn == null) || !Smart) return home;
            // run away from the enemies (and a monster that's on us), bending toward home - never through them
            Vector2 away = Vector2.zero;
            foreach (var e in near) away += (u.pos - e.pos).normalized / Mathf.Max(1f, (u.pos - e.pos).magnitude);
            if (monsterOn != null) away += (u.pos - monsterOn.pos).normalized * 2f / Mathf.Max(1f, (u.pos - monsterOn.pos).magnitude);
            Vector2 toHome = (home - u.pos).normalized;
            Vector2 dir = (away.normalized * 0.6f + toHome).normalized;
            if (Vector2.Dot(dir, toHome) < -0.2f) dir = (dir + toHome * 1.2f).normalized;
            return Map.Clamp(u.pos + dir * 6f);
        }

        /// <summary>
        /// A jungle or river monster attacking me and close enough to keep doing it (2026-11-25, user: champions pulled the
        /// drake, "hid" a few metres away and died to it). It counts as danger like an enemy champion does: retreat reads
        /// it, the escape route runs away from it, and nobody calls themselves safe or recalls while it's on them.
        /// </summary>
        Unit monsterOn;
        Unit MonsterOnMe()
        {
            if ((Npc.TestOld & 8) != 0) return null;
            foreach (var c in s.camps)
            {
                var m = c.unit;
                if (m == null || !c.up || !m.alive || m.npcTarget != u) continue;
                float r = m.range + m.radius + u.radius + 3f;
                if ((m.pos - u.pos).sqrMagnitude < r * r) return m;
            }
            return null;
        }

        /// <summary>How far a fight or call must be before a top laner Teleports to it (closer = walk).</summary>
        public static float TeleportMin = 30f;
        float tpCheck;

        /// <summary>
        /// The top laner's Teleport (MatchSim.Teleport*): with nothing on us, Teleport to a team call we're part of
        /// (objective, siege, defence) or to a fight our side is in (an ally with an enemy beside them and another
        /// of ours close), when it's further than TeleportMin. A weak decision-maker often misses the window. We land
        /// beside the ally - champion, minion or tower - nearest the spot, a step toward our base.
        /// </summary>
        bool TryTeleport()
        {
            if (!u.hasTeleport || u.tpCd > 0 || u.tpT > 0 || s.time < tpCheck || near.Count > 0 || monsterOn != null || u.HpPct < 0.5f || mode == Mode.Recall) return false;
            tpCheck = s.time + 1f;
            Vector2 spot = Vector2.zero; bool found = false;
            var c = Call;
            if (c.plan != Plan.Lane && c.target != null && c.InPlan(s, u) && (c.target.pos - u.pos).magnitude > TeleportMin) { spot = c.target.pos; found = true; }
            if (!found)
            {
                int best = 0;
                foreach (var a in s.Allies(u))
                {
                    if (a == u || !a.alive || (a.pos - u.pos).magnitude < TeleportMin) continue;
                    int ne = 0, na = 0;
                    foreach (var e in s.EnemyChamps(u)) if (e.alive && e.seen[u.team] && (e.pos - a.pos).sqrMagnitude < 64f) ne++;
                    foreach (var b in s.Allies(u)) if (b != u && b.alive && (b.pos - a.pos).sqrMagnitude < 100f) na++;
                    if (ne >= 1 && na >= 2 && ne + na > best) { best = ne + na; spot = a.pos; found = true; }
                }
            }
            if (!found) return false;
            if (s.Rand > 0.35f + 0.65f * dec) { tpCheck = s.time + 4f; return false; }   // a weak decision-maker misses the window
            Unit land = null; float ld = 14f * 14f;
            foreach (var a in s.units)
            {
                if (!a.alive || a.team != u.team || a == u || !(a.IsChamp || a.kind == Kind.Minion || a.kind == Kind.Tower)) continue;
                float d = (a.pos - spot).sqrMagnitude;
                if (d < ld) { ld = d; land = a; }
            }
            if (land == null) return false;
            u.tpTo = land.pos + (Map.Core(u.team) - land.pos).normalized * 1.5f;
            u.tpT = MatchSim.TeleportChannel; u.tpCd = MatchSim.TeleportCd; u.vel = Vector2.zero; target = null;
            return true;
        }

        Unit NearestOwnTower()
        {
            Unit b = null; float bd = float.MaxValue;
            foreach (var st in s.structures)
            {
                if (!st.alive || st.team != u.team) continue;
                float d = (st.pos - u.pos).sqrMagnitude;
                if (d < bd) { bd = d; b = st; }
            }
            return b;
        }

        float Power(Unit x) => (x.hp + x.shield + (PowerCountsSkills ? SkillSustain(s, x) : 0f)) * (x.ad * x.atkSpeed * (x.IsChamp && x.champ.role == Role.Mage ? MatchSim.MageAutoMul : 1f) + (PowerCountsSkills ? SkillDps(s, x) : 0f) + 25f);

        /// <summary>Health a champion's heals and shields add to a fight of about six seconds (an enchanter's real
        /// contribution: it keeps its side standing).</summary>
        public static float SkillSustain(MatchSim s, Unit x)
        {
            if (!x.IsChamp) return 0f;
            float sum = 0f;
            foreach (var ab in new[] { x.champ.skill, x.champ.skill2, x.champ.ult })
            {
                if (ab == null || (ab.kind != AbKind.Heal && ab.kind != AbKind.Shield)) continue;
                if (ab == x.champ.ult && x.level < UltLevel) continue;
                float cd = Mathf.Max(1.5f, ab.cd * (1f - x.cdr));
                float uses = x.CdOf(ab) > 4f ? 0.5f : Mathf.Min(2f, 1f + 6f / cd);
                sum += s.HealBase(x) * ab.power * uses * (ab.radius > 0 ? 1.5f : 1f);
            }
            return sum;
        }

        /// <summary>(test switch) fight reads count abilities. Off = health x basic attacks only, which read every
        /// mage and enchanter as weak (their damage is nearly all spells).</summary>
        public static bool PowerCountsSkills = true;

        /// <summary>
        /// Damage a second from a champion's damaging abilities (cooldowns after ability haste; the ult only from
        /// level 6), the way its basic attacks count as ad x attack speed. A skill on a long cooldown right now counts
        /// for less: what matters to a fight is what he can throw in the next few seconds.
        /// </summary>
        public static float SkillDps(MatchSim s, Unit x)
        {
            if (!x.IsChamp) return 0f;
            float sum = 0f;
            foreach (var ab in new[] { x.champ.skill, x.champ.skill2, x.champ.ult })
            {
                if (ab == null || !Damaging(ab.kind)) continue;
                if (ab == x.champ.ult && x.level < UltLevel) continue;
                float cd = Mathf.Max(1.5f, ab.cd * (1f - x.cdr));
                float now = x.CdOf(ab) > 4f ? 0.5f : 1f;
                // crowd control is worth damage: a stunned or rooted target takes the rest of the team's hits
                float cc = 1f + 0.35f * (ab.stun + ab.root * 0.6f + ab.charm + ab.fear + ab.slow * 0.3f);
                sum += s.SpellBase(x, ab) * ab.power * cc / cd * now;
            }
            return sum;
        }

        static bool Damaging(AbKind k) => k != AbKind.Heal && k != AbKind.Shield && k != AbKind.Buff && k != AbKind.Haste && k != AbKind.Tumble && k != AbKind.Stasis;

        /// <summary>Our strength against theirs round here, counting towers that would join in.</summary>
        float LocalBalance(float r)
        {
            float mine = 0, theirs = 0;
            foreach (var a in s.Allies(u)) if (a.alive && (a.pos - u.pos).sqrMagnitude < r * r) mine += Power(a);
            foreach (var e in near) theirs += Power(e);
            if (theirs <= 0) return 9f;
            if (Npc.TowerAt(s, u.team, u.pos, 1f) != null) mine *= 1.5f;
            if (Npc.TowerAt(s, 1 - u.team, u.pos, 1f) != null) mine *= 0.6f;     // their tower hits hard and ramps
            return mine / theirs;
        }

        /// <summary>
        /// The no-dive rule. Inside an enemy tower's range (one that is, or would be, shooting us - not one busy with
        /// our minions during a siege) a player gets out at once, unless there's a dive worth making: an enemy very
        /// low that we're finishing, or we're so far ahead we can all but one-shot them. Poor players hesitate a moment.
        /// </summary>
        bool EscapeTower()
        {
            Unit tower = null;
            foreach (var st in s.structures)
            {
                if (!st.alive || st.team == u.team) continue;
                float r = st.range + 0.6f;
                if ((st.pos - u.pos).sqrMagnitude > r * r) continue;
                bool busy = st.npcTarget != null && st.npcTarget.kind == Kind.Minion && Npc.MinionCount(s, u.team, st.pos, st.range) >= 2 && st.npcTarget != u;
                bool wave = Npc.MinionCount(s, u.team, st.pos, st.range) >= 2;
                if (Call.InPlan(s, u) && Call.plan == Plan.Siege && wave && (st.npcTarget != u || u.HpPct > 0.5f)) continue;   // a proper siege behind our wave
                // last-hitting / hitting it while it shoots our wave: alone, or with their laner around if we're winning
                if (busy && st.npcTarget != u && (near.Count == 0 || (u.HpPct > 0.45f && LocalBalanceNoTowers(10f) >= 1.25f))) continue;
                tower = st; break;
            }
            if (tower == null) return false;
            if (DiveWorth()) return false;
            if (!Smart && s.Rand < 0.3f) return false;                                     // a weak player lingers
            var away = u.pos - tower.pos;
            if (away.sqrMagnitude < 0.01f) away = Map.Core(u.team) - tower.pos;
            goal = tower.pos + away.normalized * (tower.range + 1.4f);
            target = null;
            mode = IsJungler ? Mode.Jungle : Mode.Lane;
            return true;
        }

        bool DiveWorth()
        {
            if (u.HpPct < 0.4f) return false;
            foreach (var e in near)
            {
                float burst = Burst(u, e);
                foreach (var a in s.Allies(u)) if (a != u && a.alive && (a.pos - e.pos).sqrMagnitude < 36f) burst += Burst(a, e) * 0.75f;
                bool finishing = e.HpPct < 0.2f && burst >= e.hp + e.shield;
                bool fed = Burst(u, e) >= (e.hp + e.shield) * 1.8f;                       // so far ahead it's a one-shot
                if (finishing || fed) return true;
            }
            return false;
        }

        bool WorthChasing(Unit e)
        {
            if (e.HpPct > 0.35f || u.HpPct < 0.35f || Map.InFountain(e.pos, e.team)) return false;
            if (Npc.TowerThreat(s, u.team, e.pos, 1.5f) && !DiveWorth()) return false;   // running home to his tower
            float d = (e.pos - u.pos).magnitude;
            if (d <= u.range + 1.5f || u.MoveSpeed(s) >= e.MoveSpeed(s) * ChaseSpeedEdge) return true;
            if (u.skillCd <= 0 && u.champ.skill.range >= d - 0.5f) return true;
            if (u.skill2Cd <= 0 && u.champ.skill2.range >= d - 0.5f) return true;
            foreach (var a in s.Allies(u)) if (a != u && a.alive && (a.pos - e.pos).magnitude <= a.range + 1.5f) return true;
            return false;
        }

        bool Killable(Unit e)
        {
            // our burst plus most of what teammates already on them can add (2v1s get finished, not let go)
            float burst = Burst(u, e);
            foreach (var a in s.Allies(u))
                if (a != u && a.alive && (a.pos - e.pos).sqrMagnitude < 36f) burst += Burst(a, e) * 0.75f;
            return burst * s.ChampDamageMul >= e.hp + e.shield || e.HpPct < 0.2f;
        }

        static float Burst(Unit a, Unit e)
        {
            float k = 100f / (100f + e.armor * (1f - a.armorPen));
            float km = 100f / (100f + e.mr * (1f - a.magicPen));
            float spell = a.champ.magic ? (a.adBase + a.ap) * km : a.ad * k;
            float b = a.ad * k * 3f * (1f + a.critChance * (a.critDmg - 1f));
            if (a.skillCd <= 0) b += spell * a.champ.skill.power;
            if (a.skill2Cd <= 0) b += spell * a.champ.skill2.power;
            if (a.ultCd <= 0 && a.level >= UltLevel) b += spell * a.champ.ult.power;
            return b;
        }

        /// <summary>
        /// Take this fight? Every pro uses the same break-even point; what decision skill changes is how well they
        /// READ the fight. A great player sees the real odds; a weak one misjudges them both ways (too brave, too
        /// timid) and forgets the towers.
        /// </summary>
        /// <summary>
        /// A jungler walking past a healthy laner in his lane doesn't just jump him alone: that is a gank, with the
        /// laner of ours there (or the gank on him). Before this a bruiser jungler bursting any mage or marksman it met
        /// was half its kills, whatever the skill on either side.
        /// </summary>
        bool LoneLanerPick(Unit e)
        {
            if (!SoloPickRule || !IsJungler || e.brain.mode != Mode.Lane || e.HpPct < KillableStart) return false;
            if (gankTarget == e && GankOn) return false;
            foreach (var a in s.Allies(u)) if (a != u && a.alive && (a.pos - e.pos).sqrMagnitude < 100f) return false;
            return true;
        }
        public static bool SoloPickRule = true;

        bool WantFight(float bal)
        {
            if (s.time < commitUntil && u.HpPct > 0.25f && near.Count > 0 && !inDanger) { why = "commit"; return true; }
            float misread = Mathf.Lerp(0.4f, 0.04f, dec);
            float style = 1f - 0.1f * aggr;          // aggressive players take more fights, passive ones fewer
            // coach strategy: teamfight teams take grouped fights, scaling teams dodge early ones
            int allies = 0; foreach (var a in s.Allies(u)) if (a != u && a.alive && (a.pos - u.pos).sqrMagnitude < 100f) allies++;
            if (allies >= 2) style *= 1f - 0.08f * s.Strat(u.team, Strat.Teamfight);
            // a picks game plan jumps on anyone caught out alone
            if (bal >= 1.5f) style *= 1f - 0.12f * s.Strat(u.team, Strat.Picks);
            if (s.Minutes < 14f) style *= 1f + 0.12f * s.Strat(u.team, Strat.Scale);
            if (!Smart) bal = LocalBalanceNoTowers(10f);           // weak players don't count towers
            float seen = bal * (1f + (s.Rand - 0.5f) * 2f * misread);

            bool any = false;
            // a kill under their tower is only worth it at high health with a sure kill (good players); weak ones still dive
            foreach (var e in near)
                if (Killable(e) && (e.HpPct < KillableStart / Calm || (bal >= 1.4f * Calm && !LoneLanerPick(e)) || mode == Mode.Fight)
                    && (!Smart || !Npc.TowerThreat(s, u.team, e.pos) || (u.HpPct > 0.6f && (e.HpPct < 0.35f || Call.plan == Plan.Siege)))) any = true;
            if (any) { why = "killable"; return true; }
            bool standing = false;
            foreach (var e in near) if (e.brain.mode != Mode.Retreat && e.brain.mode != Mode.Recall) standing = true;
            if (!standing && (DebugOff & 16) != 0) { if (Smart) return false; }
            else if (!standing)
            {
                // a low runner we can catch (faster, in range, a skill that reaches, or a teammate cutting him off)
                // gets chased down - a free kill beats a full-health drake
                // reading a chase is game sense: weak players often give up on catchable ones and run after the rest
                foreach (var e in near)
                {
                    if (IsSupport && SupportPeel && !(Killable(e) && (e.pos - u.pos).magnitude <= u.range + 1f)) continue;   // supports leave chases to the carries
                    bool go = (s.Rand < dec ? WorthChasing(e) : e.HpPct < 0.35f && s.Rand < 0.3f) && s.Rand < 1f / Calm;   // base calm: let more go
                    if (go) { target = e; Commit(1.2f); why = "chase"; return true; }
                }
                if (Smart) return false;               // they're all running and we can't finish anyone: let them go
                why = "weak chase";
            }

            bool laning = (mode == Mode.Lane || mode == Mode.Jungle) && Call.plan == Plan.Lane;
            // a teammate ganking or roaming onto someone right here: jump in (good players never miss it)
            if (laning && s.Rand < 0.35f + 0.65f * dec)
                foreach (var a in s.Allies(u))
                {
                    var gt = a != u && a.alive ? a.brain.GankTarget : null;
                    if (gt != null && near.Contains(gt) && (a.pos - gt.pos).sqrMagnitude < 64f) { laning = false; target = gt; why = "join gank"; return seen >= 0.7f * style; }
                }
            bool attacked = false;
            foreach (var e in near) if (e.brain.target == u && e.brain.mode == Mode.Fight && (e.pos - u.pos).sqrMagnitude < 49f) attacked = true;
            // a teammate jumped right beside us - above all a dive under our own tower, or a diver stunned there - is
            // a fight we're in: help, don't farm. Good players never miss it; weak ones sometimes keep last-hitting.
            if (!attacked && (DebugOff & 128) == 0 && s.Rand < 0.4f + 0.6f * dec)
            {
                Unit diver = null; float best = 0f;
                foreach (var e in near)
                {
                    var v = e.brain.target;
                    bool onAlly = e.brain.mode == Mode.Fight && v != null && v != u && v.IsChamp && v.alive && v.team == u.team
                                  && (v.pos - u.pos).sqrMagnitude < 81f && (e.pos - v.pos).sqrMagnitude < 25f;
                    bool ourTower = Npc.TowerAt(s, u.team, e.pos, 0f) != null;
                    if (!onAlly && !(ourTower && e.stun > 0f)) continue;
                    float w = 1f + (ourTower ? 1f : 0f) + (e.stun > 0f ? 1f : 0f) + (1f - e.HpPct);
                    if (w > best) { best = w; diver = e; }
                }
                if (diver != null)
                {
                    bool ourTower = Npc.TowerAt(s, u.team, diver.pos, 0f) != null;
                    float bar = ourTower ? (diver.stun > 0f ? 0.45f : 0.6f) : 0.85f;
                    if (seen >= bar * style) { target = diver; Commit(1.5f); Peels++; why = "help teammate"; return true; }
                }
            }
            if (laning && (DebugOff & 64) == 0)
            {
                // all in: the laner winning the 1v1 goes for the kill once the opponent is low enough to finish
                foreach (var e in near)
                    if (e.brain.Lane == Lane && e.HpPct < AllInBelow && u.HpPct > 0.35f && Edge(e) >= (DuoLanes && IsBotLaner ? DuoAllIn : 1.6f) && !Npc.TowerThreat(s, u.team, e.pos))
                    { target = e; Commit(2.5f); AllIns++; why = "all-in"; return true; }
            }
            if (laning)
            {
                // laning is farm first: fight back when someone commits to us (weak players also pick fights)
                // already committed: see it through. (2026-11-27, user: "no farming, just waiting for kills") In the lane phase
                // a lane fight only goes on while we're clearly ahead (LaneStayBar) - otherwise an answer to a trade is a
                // short exchange and both go back to farming, instead of both staying in at even odds until one dies.
                float stay = CalmLanes && s.Minutes < LaneFightMins ? LaneStayBar : 0.85f;
                if (mode == Mode.Fight && seen >= stay * style) { why = "lane, see it through"; return true; }
                if (!attacked && Smart) return false;
                why = attacked ? "lane, hit back" : "lane, weak pick";
                return seen >= (attacked ? 0.95f : 1.3f * Calm) * style;
            }
            // mid game: contest the team's call, otherwise only take fights we're favoured in
            float need = Call.InPlan(s, u) ? (Call.plan == Plan.Defend ? Mathf.Min(0.85f, FightBarPlan) : FightBarPlan) : FightBarFree;
            need *= Calm;                               // base calm
            if (mode == Mode.Fight) need *= 0.85f;      // committed fighters don't flip-flop out of a fight
            // game plan: avoid / look for fights; "force it down" keeps burning the objective instead of turning on them
            need *= GP.fights == 0 ? 1.15f : GP.fights == 2 ? 0.88f : 1f;
            if (GP.contest == 3 && Call.InPlan(s, u) && Call.plan == Plan.Objective && Call.stage == TeamCall.Stage.Take && Call.target != null
                && Call.target.alive && (Call.target.pos - u.pos).sqrMagnitude < 100f && !attacked) need *= 1.6f;
            if (attacked) need *= 0.85f;
            // on the way to the group (nobody of ours within 10 m): don't start something alone, get there first (good players)
            if (Call.InPlan(s, u) && Call.plan != Plan.Defend && allies == 0 && !attacked && Smart && TeamCall.ObjectiveSetup) need *= 1.3f;
            // an enemy standing under our tower is a gift
            foreach (var e in near) if (Npc.TowerAt(s, u.team, e.pos, 0f) != null) need *= 0.75f;
            why = Call.InPlan(s, u) ? "team call" : attacked ? "hit back" : "favoured";
            return seen >= need * style;
        }

        float LocalBalanceNoTowers(float r)
        {
            float mine = 0, theirs = 0;
            foreach (var a in s.Allies(u)) if (a.alive && (a.pos - u.pos).sqrMagnitude < r * r) mine += Power(a);
            foreach (var e in near) theirs += Power(e);
            return theirs <= 0 ? 9f : mine / theirs;
        }

        // ================================================================ TARGETING (fights)
        public static bool SelfPeel = true, TurnOnChaser = true, SupportPeel = true;
        public static float PeelReach = 6f, PeelMinHp = 0.4f;
        public static int SupportPeels;
        /// <summary>Our marksman (the bot carry), alive.</summary>
        Unit BotCarry() { var a = s.teams[u.team][3]; return a != u && a.alive ? a : null; }
        public static float TurnBal = 1.2f, TurnMinHp = 0.2f;
        public static int TurnArounds;
        float turnUntil; Unit turnedOn;
        public static float SelfPeelW = 1.8f;
        /// <summary>This enemy is attacking us from close by (its target, within its reach + 2.5 m).</summary>
        bool OnMe(Unit e) => e.brain.target == u && (e.pos - u.pos).magnitude < e.range + e.radius + u.radius + 2.5f;

        /// <summary>A lab duel: always fighting the other duelist, skills as in any fight, the usual fight movement
        /// (kiting, spacing, dodging) - no retreat, no recall, no shopping.</summary>
        void DuelThink()
        {
            Unit e = null;
            foreach (var x in s.EnemyChamps(u)) if (x.alive) { e = x; break; }
            if (e == null) { target = null; goal = u.pos; return; }
            if (!near.Contains(e)) near.Add(e);
            mode = Mode.Fight; target = e;
            if (!u.Busy) TryAbility(u.champ.ult, true, false);
            var first = Opener(); var second = first == u.champ.skill ? u.champ.skill2 : u.champ.skill;
            if (!u.Busy) TryAbility(first, false, false);
            if (!u.Busy) TryAbility(second, false, false);
            PlanFightMovement();
        }

        void PickTarget()
        {
            Unit best = null; float bs = float.MinValue;
            Unit myCarry = null;
            foreach (var a in s.Allies(u)) if (a.alive && a != u && Champions.IsCarry(a.champ.role) && (a.pos - u.pos).sqrMagnitude < 100f) { myCarry = a; break; }
            // self-peel (2026-11-27, user: "ADCs stop chasing the low-health ADC and turn and kill the enemy support who is
            // over-chasing"): a ranged carry with someone on it fights that one, and doesn't walk off after a target out of
            // reach while it's being hit. 31% of marksman deaths came while it was shooting someone other than its killer.
            bool peelSelf = SelfPeel && Squishy && u.Ranged && !IsSupport;
            int onMe = 0;
            if (peelSelf) foreach (var e in near) if (OnMe(e)) onMe++;
            foreach (var e in near)
            {
                float dist = (e.pos - u.pos).magnitude;
                float dps = u.Dps * 100f / (100f + e.armor);
                float killTime = e.EffHp / Mathf.Max(1f, dps);
                float reach = Mathf.Max(0, dist - u.range) / u.move;
                float val = Champions.Priority(e.champ.role) * (1f + 1.2f * (1f - e.HpPct));
                float sc = val / (1f + killTime * 0.15f + reach * 0.8f);
                if (TeamCall.BountyFocus > 0) sc *= 1f + TeamCall.BountyFocus * dec * s.Shutdown(e) / MatchSim.ShutdownCap;
                if (e == Call.focus) sc *= 1f + 0.7f * tw;
                if (e == target) sc *= 1f + 0.35f * dec;
                if (Squishy && !u.Ranged)
                {
                    int guards = 0;
                    foreach (var o in near) if (o != e && (o.pos - e.pos).sqrMagnitude < 9f) guards++;
                    sc *= 1f - Mathf.Min(0.6f, guards * 0.15f * dec);
                }
                if (!Squishy || IsSupport)
                {
                    // supports (2026-11-27, user: "make the support turn and help their ADC and not worry about securing every
                    // kill"): whoever is on our marksman - or any carry - within PeelReach is the support's target first
                    var guard = IsSupport && SupportPeel ? BotCarry() ?? myCarry : myCarry;
                    float peelR = IsSupport && SupportPeel ? PeelReach : 3.5f;
                    if (guard != null && e.brain.target == guard && (e.pos - guard.pos).magnitude < peelR)
                        sc *= 1f + (IsSupport && SupportPeel ? 2.5f : 1.5f) * dec * tw;
                }
                // a support doesn't run after kills: a runner it can't finish right here is left to the others
                if (IsSupport && SupportPeel && (e.brain.mode == Mode.Retreat || e.brain.mode == Mode.Recall) && !(dist <= u.range + 0.5f && Killable(e)))
                    sc *= Mathf.Lerp(1f, 0.2f, dec);
                // whoever dove a teammate under our tower (or sits stunned there) is the one to kill
                if (Npc.TowerAt(s, u.team, e.pos, 0f) != null)
                {
                    var v = e.brain.target;
                    if (e.stun > 0f || (v != null && v.IsChamp && v.team == u.team)) sc *= 1f + 1.2f * dec;
                }
                if (peelSelf && onMe > 0)
                {
                    if (OnMe(e)) sc *= 1f + SelfPeelW * dec;
                    else if (dist > u.range + 0.5f) sc *= Mathf.Lerp(1f, 0.3f, dec);
                }
                // a runner we can't catch or finish isn't worth chasing
                if ((e.brain.mode == Mode.Retreat || e.brain.mode == Mode.Recall) && dist > u.range + 1.5f && !Killable(e) && !WorthChasing(e))
                    sc *= Mathf.Lerp(1f, 0.1f, dec);
                // chasing under their tower or into their fountain is how bad players die
                if (Map.InFountain(e.pos, e.team)) sc *= Mathf.Lerp(1f, 0.02f, dec);
                else if (Npc.TowerThreat(s, u.team, e.pos) && !Killable(e)) sc *= Mathf.Lerp(1f, 0.15f, dec);
                float closest = 1f / (1f + dist * 0.5f);
                sc = Mathf.Lerp(sc, closest * 0.6f, noise * 0.8f) * (1f + (s.Rand - 0.5f) * noise);
                if (sc > bs) { bs = sc; best = e; }
            }
            target = best;
        }

        float Depth()
        {
            switch (u.champ.role)
            {
                case Role.Tank: return 1.6f;
                case Role.Fighter: return 1.0f;
                case Role.Assassin: return 0.4f;
                case Role.Support: return u.champ.Ranged ? -1.2f : 1.2f;
                default: return -1.8f;
            }
        }

        void PlanFightMovement()
        {
            if (target == null) { goal = u.pos; return; }
            if (u.Ranged)
            {
                foreach (var e in near)
                {
                    if (e.Ranged) continue;
                    float d = (e.pos - u.pos).magnitude;
                    if (d < e.range + 2.2f && (e.brain.target == u || d < 2.5f)) { if (threat == null || d < (threat.pos - u.pos).magnitude) threat = e; }
                }
                if (threat != null && s.Rand < dodge * 1.15f)
                {
                    kiteNow = true;
                    Vector2 away = (u.pos - threat.pos).normalized;
                    Vector2 home = (Map.Core(u.team) - u.pos).normalized;
                    goal = Map.Clamp(u.pos + (away + home * 0.5f).normalized * 2.2f);
                    // a marksman kites round its target, keeping it in range (2026-11-25: ADCs spent 61% of a fight out of
                    // range - backing straight off the threat dropped their own target)
                    if (KiteInRange && u.champ.role == Role.Marksman && target != null && target.alive && target != threat)
                    {
                        Vector2 off = goal - target.pos;
                        if (off.sqrMagnitude > 0.01f && off.magnitude > u.range * 0.9f) goal = Map.Clamp(target.pos + off.normalized * u.range * 0.85f);
                    }
                    return;
                }
                float dd = (target.pos - u.pos).magnitude;
                Vector2 toT = (target.pos - u.pos).normalized;
                goal = dd > u.range * 0.9f ? target.pos - toT * u.range * 0.85f : u.pos;
                return;
            }
            goal = target.pos;
        }

        // ================================================================ LANING
        /// <summary>The front of our wave in this lane (or our outermost tower when there is no wave).</summary>
        /// <summary>
        /// A laner's wave is in a bad state to leave (TeamCall.WaveFirst): WaveNeedMin+ enemy minions on our half of the
        /// lane (a big wave coming at our tower), or 3+ of theirs there outnumbering ours there by WaveNeedEdge+.
        /// Not for the jungler or the support. (4 on our half fired nearly all the time - every normal wave meeting.)
        /// </summary>
        public bool LaneNeedsPush()
        {
            if (IsJungler || IsSupport || !u.alive) return false;
            int lane = Lane; if (lane < 0 || lane > 2) return false;
            int theirsHere = 0, oursHere = 0;
            float half = Map.LaneLength[lane] * 0.5f;
            foreach (var m in s.minions)
            {
                if (!m.alive || m.lane != lane || Map.Progress(lane, u.team, m.pos, out _) >= half) continue;
                if (m.team == u.team) oursHere++; else theirsHere++;
            }
            return theirsHere >= WaveNeedMin || (theirsHere >= 3 && theirsHere >= oursHere + WaveNeedEdge);
        }
        public static int WaveNeedMin = 6, WaveNeedEdge = 3;
        float pushFirstSince = -99;

        /// <summary>Our wave in this player's lane is past the middle, toward their side: leaving the lane costs no farm.</summary>
        public bool WavePushed()
        {
            int lane = Lane; if (lane < 0 || lane > 2) return true;
            WaveFront(lane, out float prog);
            return prog > Map.LaneLength[lane] * 0.55f;
        }

        Vector2 WaveFront(int lane, out float prog)
        {
            prog = -1; Vector2 front = Vector2.zero;
            foreach (var m in s.minions)
            {
                if (!m.alive || m.team != u.team || m.lane != lane) continue;
                float p = Map.Progress(lane, u.team, m.pos, out _);
                if (p > prog) { prog = p; front = m.pos; }
            }
            if (prog < 0)
            {
                var outer = s.towers[u.team, lane, 0];
                var tw = outer.alive ? outer : s.towers[u.team, lane, 1];
                float tp = Map.LaneLength[lane] * (tw == outer ? Map.OuterAt(lane) : Map.InnerAt(lane));
                prog = tp + 2f;
                front = Map.Along(lane, u.team, prog);
            }
            return front;
        }

        /// <summary>Tower plates make an outer tower worth hitting sooner (see LaneTask).</summary>
        public static bool PlateChase = true;

        void LaneTask()
        {
            int lane = Lane;
            Vector2 front = WaveFront(lane, out float prog);
            float back = (u.Ranged ? 3f : 1.2f) - 0.9f * aggr;
            // no vision on the enemy jungler: careful players give the lane up a little rather than get ganked
            var ej = s.teams[1 - u.team][1];
            bool jungleUnknown = ej.alive && s.time - ej.lastSeen[u.team] > 12f;
            if (jungleUnknown && prog / Map.LaneLength[lane] > 0.55f && !Vision.Covered(s, u.team, u.pos, 11f) && Smart && (DebugOff & 8) == 0) back += 1.2f;
            // the 1v1: who wins a straight trade here (stats, level, items, the patch, read with game sense)
            Unit opp = null;
            foreach (var e in near) if (e.brain.Lane == lane && (opp == null || (e.pos - u.pos).sqrMagnitude < (opp.pos - u.pos).sqrMagnitude)) opp = e;
            float laneEdge = opp != null ? Edge(opp) : 1f;
            if (opp != null && laneEdge < 0.85f && Smart) back += 1.5f;      // losing the lane: give ground, farm safe
            // a teammate's ward just spotted someone coming this way (not our lane opponent): a pushed-up laner gives
            // ground until it's clear - good players every time, weak ones now and then
            if (PingReact && prog / Map.LaneLength[lane] > 0.42f && (Smart || s.Rand < 0.25f))
                foreach (var pg in s.pings[u.team])
                    if (s.time - pg.time < 7f && pg.who.alive && pg.who != opp && (pg.at - u.pos).sqrMagnitude < 24f * 24f) { back += 2.6f; PingBackoffs++; break; }
            // a bot duo that's winning the 2v2 stands up in the lane and zones; one that isn't keeps its distance
            if (DuoLanes && IsBotLaner && opp != null && laneEdge >= 1.1f) back -= 1.2f;
            back += GP.lanes == 0 ? 1.4f : GP.lanes == 2 ? -1.2f : 0f;      // game plan: safe / aggressive lanes
            // just backed off / weaker here: farm from further back - past the reach of their longest skill
            if (CalmLanes && s.time < giveGroundUntil) back += GiveGroundBack + (opp != null ? Mathf.Max(0f, Reach(opp) - u.range) * GiveGroundReach : 0f);
            goal = Map.Along(lane, u.team, Mathf.Max(0, prog - back));
            // our bot partner just went in on one of theirs: go with them (a 2v2 trade, not a 1v1 while we watch) -
            // after taking a last hit that's right there
            var partnerOn = PartnerTrade(lane);
            TryWard(false);
            // a teammate is coming to gank our lane opponent: step up so they're not alone when they arrive
            if (s.Rand < 0.3f + 0.7f * dec)
                foreach (var a in s.Allies(u))
                {
                    var gt = a != u && a.alive ? a.brain.GankTarget : null;
                    if (gt == null || gt.brain.Lane != lane || (a.pos - gt.pos).sqrMagnitude > 18f * 18f) continue;
                    goal = gt.pos + (u.pos - gt.pos).normalized * Mathf.Min(u.range * 0.9f, 4f);
                    if ((a.pos - gt.pos).sqrMagnitude < 81f) target = gt;
                    return;
                }

            if (IsSupport)
            {
                // stay with the bot laner and hit whatever they hit
                Unit carry = s.teams[u.team][3];
                if (carry.alive && (carry.pos - u.pos).sqrMagnitude < 20f * 20f)
                {
                    goal = carry.pos + (Map.Core(u.team) - carry.pos).normalized * (1.5f - 0.8f * aggr);
                    target = carry.brain.target != null && carry.brain.target.IsChamp ? carry.brain.target : null;
                    TryWard(false);
                    // supports start trades too - on their marksman when he's in reach - whenever our duo wins the 2v2
                    if (target == null && DuoLanes && SupportStarts && opp != null)
                    {
                        Unit mark = opp;
                        foreach (var e in near) if (e.slot == 3 && (e.pos - u.pos).magnitude < u.range + 5f) { mark = e; break; }
                        if (Trade(mark, Edge(mark))) return;
                    }
                    if (target == null) Harass(2, -9f);
                    return;
                }
            }

            // farm: good players time last hits; weak players misjudge the moment (swing early and leave the
            // minion on a sliver for the wave to take, or late) and often just hit the nearest minion
            Unit pick = null, prep = null; float bs = float.MinValue;
            var ownTower = Npc.TowerAt(s, u.team, front, 1f);
            float judge0 = 1.02f + (s.Rand * 2f - 1f) * Mathf.Lerp(0.5f, 0.02f, cs);
            int theirMinions = 0, ourMinions = 0;
            foreach (var m in s.minions)
            {
                if (!m.alive || m.lane != lane) continue;
                if ((m.pos - front).sqrMagnitude > 64f) continue;
                if (m.team == u.team) { ourMinions++; continue; }
                theirMinions++;
                float d = (m.pos - u.pos).magnitude;
                if (d > u.range + 6f) continue;
                float hit = MyHit(m);
                float judge = StickyRolls ? Judge(m) : judge0;
                float sc;
                if ((StickyRolls ? Fixed(m, 2) : s.Rand) < 0.35f + cs * 0.75f)
                {
                    // last hit window: the health it will have when our hit LANDS (walking into range, the shot in
                    // flight, our swing coming back) after the wave keeps hitting it - good farmers read that, weak
                    // ones look at the health bar now
                    float when = Mathf.Max(0f, d - u.range) / Mathf.Max(1f, u.MoveSpeed(s)) + Mathf.Max(0f, u.atkCd) + (u.Ranged ? Mathf.Min(d, u.range) / 10f : 0f);
                    float at = (DebugOff & 512) != 0 ? m.hp : m.hp - m.recentDamage / 1.5f * when * cs;
                    sc = at <= hit * judge && at > -hit * 0.25f ? 10f - Mathf.Max(0f, at) / hit : -m.hp / hit * 0.5f;
                    if (IsSupport && m.hp <= hit) sc = -5f;   // supports leave the gold to their carry
                    // the next one coming: be in range for it
                    float soonHp = m.hp - m.recentDamage / 1.5f * (CsDiscipline ? 2.5f : 1.5f);
                    if (sc < 5f && soonHp <= hit * (CsDiscipline ? 1.5f : 1.2f) && m.hp > hit && (prep == null || m.hp < prep.hp)) prep = m;
                    // under our own tower: its shots are big, so set the minion up - one hit now leaves it in our
                    // last-hit window after the next shot (good farmers)
                    if (sc < 5f && ownTower != null && ownTower.npcTarget == m && (DebugOff & 512) == 0 && s.Rand < cs)
                    {
                        float shot = ownTower.ad * 100f / (100f + m.armor);
                        float left = m.hp - hit - shot;
                        if (left > 0f && left <= hit * judge) sc = 6f;                 // hit now, then finish it
                        else if (m.hp - shot > 0f && m.hp - shot <= hit * judge) { sc = -1f; if (prep == null) prep = m; }   // wait for the shot
                    }
                }
                else sc = -d;
                // where would I have to stand to hit it? (ranged champions can farm from outside tower range)
                Vector2 stand = m.pos + (u.pos - m.pos).normalized * Mathf.Min(d, u.range * 0.9f);
                if (Smart && Npc.TowerThreat(s, u.team, stand)) sc -= 20f;
                if (sc > bs) { bs = sc; pick = m; }
            }
            bool laneOpp = opp != null;
            // trade: no last hit waiting (or a sloppy farmer), and the trade is worth it
            bool farmFirst = (DebugOff & 512) == 0 && (bs >= 5f || prep != null) && s.Rand < 0.3f + 0.7f * cs;
            if (partnerOn != null && !(farmFirst && bs >= 5f))
            {
                target = partnerOn; goal = partnerOn.pos;
                if (tradeOpp != partnerOn || s.time >= tradeUntil) { tradeOpp = partnerOn; tradeUntil = s.time + 1.6f; }
                ComboOn(partnerOn);
                return;
            }
            if (opp != null && !IsSupport && (DebugOff & 64) == 0 && !farmFirst && (bs < 5f || s.Rand > cs + 0.3f) && Trade(opp, laneEdge)) return;
            // good players only hit minions they can last-hit (or shove when the lane is free, or they're winning it);
            // weak players hit everything
            bool shove = !laneOpp || theirMinions > ourMinions + 2 || s.time < shoveUntil || (laneEdge >= 1.25f && (DebugOff & 64) == 0);
            if (s.time < shoveUntil && pick != null && !u.Busy && (pick.pos - u.pos).sqrMagnitude < 30f) TryFarmSkill(pick);
            if (pick != null && (bs >= 5f || shove || !Smart)) target = pick;
            else target = null;
            lastHitPick = target != null && bs >= 5f && (StickyRolls ? Fixed(target, 3) : s.Rand) < cs;
            if (target != null && bs < 5f && prep != null && (DebugOff & 512) == 0 && s.Rand < cs) target = null;   // hold the swing for the last hit
            // nothing to last-hit this moment but one coming: stand in range of it, ready (good farmers)
            if (target == null && prep != null && (DebugOff & 512) == 0 && s.Rand < cs)
            {
                Vector2 spot = prep.pos + (u.pos - prep.pos).normalized * Mathf.Min((prep.pos - u.pos).magnitude, u.range * 0.85f);
                if (!Smart || !Npc.TowerThreat(s, u.team, spot)) goal = spot;
            }
            if (bs < 5f && !farmFirst) Harass(lane, bs);

            // our wave is tanking their tower and there's no last hit to take: hit the tower. A free lane always;
            // with their laner around only when we're winning the lane (healthy and stronger there)
            // (2026-11-24: only once their wave there is gone, or ours outnumbers it by 3+ and there's no last hit)
            // plates on it (2026-11-25): a smart laner goes for the tower once our wave outnumbers theirs by one, and
            // with their laner there at a smaller edge
            Unit ptw = s.towers[1 - u.team, lane, 0];
            bool plated = PlateChase && Smart && ptw.alive && s.PlatesOn(ptw) > 0;
            if ((DebugOff & 32) != 0 ? theirMinions == 0 : (theirMinions == 0 || (bs < 5f && ourMinions >= theirMinions + (plated ? 1 : 3))))
            {
                Unit tw = null;
                for (int tier = 0; tier < 2; tier++) { var t = s.towers[1 - u.team, lane, tier]; if (t.alive && !s.Invulnerable(t)) { tw = t; break; } }
                if (tw == null && !s.Invulnerable(s.cores[1 - u.team])) tw = s.cores[1 - u.team];
                if (tw != null && (tw.pos - u.pos).sqrMagnitude < 12f * 12f && Npc.MinionCount(s, u.team, tw.pos, tw.range) >= 2
                    && (tw.npcTarget == null || tw.npcTarget.kind == Kind.Minion))
                {
                    bool winning = !laneOpp || ((DebugOff & 32) == 0 && u.HpPct > 0.45f && LocalBalanceNoTowers(10f) >= (plated && tw == ptw ? 1.1f : 1.25f));
                    if (winning || (!Smart && theirMinions == 0))
                    {
                        target = tw;
                        // stand at our range from it, on our side
                        goal = tw.pos + (u.pos - tw.pos).normalized * Mathf.Max(0.8f, u.range * 0.85f);
                        return;
                    }
                }
            }
            // never park inside an enemy tower's reach (good players)
            if (Smart && Npc.TowerThreat(s, u.team, goal)) goal = Map.Along(lane, u.team, Mathf.Max(0, prog - back - 3f));
        }

        // ================================================================ JUNGLE
        void JungleTask()
        {
            // gank an overextended or hurt laner when our skills are up
            // a gank stays on through a brush with someone else, a fight on the way or a ward stop; it ends when its
            // time runs out, the target dies, or we had to run / go home
            if (GankOn && (mode == Mode.Gank || (KeepGanks && (mode == Mode.Jungle || mode == Mode.Fight))))
            {
                mode = Mode.Gank;
                // good gankers come in through a bush near the target so the lane can't see them coming, and
                // close in from the side of the target's tower to cut off the escape
                goal = gankTarget.pos;
                if (gank > 0.35f && (gankTarget.pos - u.pos).magnitude < 9f && gankTarget.brain.Lane >= 0)
                {
                    float tp = Map.Progress(gankTarget.brain.Lane, gankTarget.team, gankTarget.pos, out _);
                    goal = Map.Along(gankTarget.brain.Lane, gankTarget.team, Mathf.Max(0, tp - 2.5f * gank));
                }
                if (gank > 0.5f && (gankTarget.pos - u.pos).magnitude > 6f)
                {
                    int b = -1; float bd2 = 49f;
                    for (int i = 0; i < Vision.Bushes.Count; i++)
                    {
                        float d2 = (Vision.Bushes[i] - gankTarget.pos).sqrMagnitude;
                        if (d2 < bd2 && (Vision.Bushes[i] - u.pos).sqrMagnitude < (gankTarget.pos - u.pos).sqrMagnitude) { bd2 = d2; b = i; }
                    }
                    if (b >= 0 && (Vision.Bushes[b] - u.pos).sqrMagnitude > 2f) goal = Vision.Bushes[b];
                }
                target = null;
                return;
            }
            gankTarget = null;
            // ganking: good gankers read overextension, health, towers, their laner's help, where the enemy jungler is
            // and whether the target can see us coming; poor ones go whenever, wherever
            bool campUp = false;
            foreach (var c in s.camps) if (c.up && c.def.side == u.team) { campUp = true; break; }
            if (u.HpPct > 0.55f && u.skillCd <= 0 && s.time > gankReady && u.level >= GankFromLevel && (s.Rand < 0.5f || !campUp))
            {
                Unit best = null; float bs = 0;
                var ej = s.teams[1 - u.team][1];
                foreach (var e in s.EnemyChamps(u))
                {
                    if (!e.alive || e.brain.Lane < 0 || !e.seen[u.team]) continue;
                    float prog = Map.Progress(e.brain.Lane, e.team, e.pos, out float off);
                    if (off > 6f) continue;
                    float over = prog / Map.LaneLength[e.brain.Lane];
                    // an even lane is still worth a look; an overextended or hurt laner is a target
                    float read = 0.25f + (1f - e.HpPct) * 1.5f + Mathf.Max(0, over - 0.45f) * 3.5f;
                    if (Npc.TowerThreat(s, u.team, e.pos)) read *= 0.15f;
                    var mate = LanerOf(e.brain.Lane);
                    if (mate != null && mate.alive && (mate.pos - e.pos).sqrMagnitude < 100f) read *= 1.5f;
                    // the enemy jungler seen far away on the other side = safe to commit
                    if (ej.alive && ej.seen[u.team] && (ej.pos - e.pos).magnitude > 18f) read *= 1.3f;
                    // they have a ward on our way in (we've seen it, or a ward of theirs is near): less likely to land
                    if (Vision.Covered(s, e.team, Vector2.Lerp(u.pos, e.pos, 0.6f), 8f)) read *= 0.6f;
                    float sc = Mathf.Lerp(s.Rand * 1.2f, read, gank);      // bad gankers barely read the lane
                    sc *= 1f + 0.25f * aggr;
                    sc *= GankLaneW[Mathf.Clamp(e.brain.Lane, 0, 2)];      // role targets: top gets its share of ganks
                    sc /= 1f + (e.pos - u.pos).magnitude / 20f;
                    if (sc > bs) { bs = sc; best = e; }
                }
                float bar = Mathf.Lerp(0.5f, 0.55f, gank) * (campUp ? 1f : 0.7f);   // weak gankers go just as often - at the wrong times; nothing to farm = go
                bar *= GP.jungle == 0 ? 1.6f : GP.jungle == 2 ? 0.7f : 1f;            // game plan: power farm / gank often
                bar *= Calm;                                                          // base calm
                if (best != null && bs > bar) { gankTarget = best; gankUntil = s.time + GankTime; mode = Mode.Gank; goal = best.pos; target = null; s.ganks[u.team]++; gankStart = s.time; lastGank = best; gankReady = s.time + Mathf.Lerp(15f, 30f, gank) * (GP.jungle == 2 ? 0.7f : GP.jungle == 0 ? 1.5f : 1f); return; }
            }

            mode = Mode.Jungle;
            lurkLane = -1;
            TryWard(false);
            // pathing: play the strong side (where our laners are winning), stay away from where the enemy jungler
            // was last seen, invade only when it's safe; a weak pather just walks to the nearest camp
            CampState pickCamp = null; float bd = float.MaxValue;
            var ejg = s.teams[1 - u.team][1];
            bool ejKnown = ejg.alive && s.time - ejg.lastSeen[u.team] < 10f;
            foreach (var c in s.camps)
            {
                if (!c.up || c.def.side == 2) continue;
                bool enemyCamp = c.def.side != u.team;
                // invading: with our own camps up only a good pather takes theirs now and then; with nothing of ours up
                // (bored), anyone takes their camps when it's safe - their jungler isn't there and nobody's around
                if (enemyCamp && (s.Minutes < 3f || (GP.invade ? !SafeInvade(c) : campUp ? s.Rand > path : !SafeInvade(c)))) continue;   // game plan: invade = whenever it's safe
                float d = (c.def.pos - u.pos).magnitude;
                float sc = d;
                if (path > 0.15f)
                {
                    int lane = c.def.pos.y > c.def.pos.x ? 0 : 2;             // top-side or bot-side camp
                    sc -= LaneEdge(lane) * 12f * path;                         // strong side first
                    if (ejKnown && (ejg.lastSeenPos[u.team] - c.def.pos).magnitude < 10f) sc += 25f * path;   // he's there
                    if (enemyCamp) sc += (ejKnown && (ejg.lastSeenPos[u.team] - c.def.pos).magnitude > 18f ? 4f : 30f) * path * (GP.invade ? 0.35f : 1f);
                }
                else if (enemyCamp) sc += 8f;
                if (sc < bd) { bd = sc; pickCamp = c; }
            }
            if (pickCamp != null)
            {
                target = pickCamp.unit;
                goal = pickCamp.def.pos;
                if (!u.Busy && (target.pos - u.pos).sqrMagnitude < 25f) TryFarmSkill(target);
                // smite on camps for clear speed - but a good smiter keeps charges back for the next big monster
                // (two when one is about to spawn); a poor one burns them and has none when it matters
                if (u.smiteCharges > 0 && u.smiteCd <= 0 && target.HpPct < 0.5f && (target.pos - u.pos).sqrMagnitude < 25f)
                {
                    float soon = 999;
                    foreach (var oc in s.camps) if (oc.def.side == 2) soon = Mathf.Min(soon, oc.up ? 0 : oc.respawnAt - s.time);
                    int keep = Mathf.RoundToInt((soon < 60f ? 2f : 1f) * smite + (s.Rand - 0.5f) * 0.6f);
                    if (u.smiteCharges > keep) s.Smite(u, target);
                }
                return;
            }
            // nothing to farm: set up the next play instead of wandering - wait out of sight by the lane with the most
            // gankable enemy (a bush on our side of them), or at the camp that's about to come back
            target = null;
            Unit prey = null; float pb = 0f;
            foreach (var e in s.EnemyChamps(u))
            {
                if (!e.alive || e.brain.Lane < 0 || e.slot == 1 || !e.seen[u.team]) continue;
                float prog2 = Map.Progress(e.brain.Lane, e.team, e.pos, out float off2);
                if (off2 > 7f || Npc.TowerThreat(s, u.team, e.pos)) continue;
                float sc = 0.3f + (1f - e.HpPct) + Mathf.Max(0, prog2 / Map.LaneLength[e.brain.Lane] - 0.4f) * 3f;
                sc = Mathf.Lerp(s.Rand, sc, gank) / (1f + (e.pos - u.pos).magnitude / 25f);
                if (sc > pb) { pb = sc; prey = e; }
            }
            if (prey != null)
            {
                lurkLane = prey.brain.Lane;
                Vector2 spot = prey.pos + (Map.Core(u.team) - prey.pos).normalized * 6f;
                float bd2 = float.MaxValue;
                foreach (var b in Vision.Bushes)
                {
                    float dp = (b - prey.pos).magnitude;
                    if (dp < 3.5f || dp > 9f || (b - Map.Core(u.team)).sqrMagnitude > (prey.pos - Map.Core(u.team)).sqrMagnitude) continue;
                    float dd = (b - u.pos).sqrMagnitude;
                    if (dd < bd2) { bd2 = dd; spot = b; }
                }
                goal = spot;
                return;
            }
            CampState next = null; float soonest = float.MaxValue;
            foreach (var c in s.camps)
                if (!c.up && c.def.side == u.team && c.respawnAt < soonest) { soonest = c.respawnAt; next = c; }
            goal = next != null ? next.def.pos : u.pos;
        }

        /// <summary>
        /// Is their camp safe to take? Healthy, their jungler not seen near it lately, nobody of theirs in sight
        /// round it. A weak pather doesn't check (and gets caught).
        /// </summary>
        bool SafeInvade(CampState c)
        {
            if (u.HpPct < 0.5f) return false;
            if (s.Rand > path) return true;
            var ej = s.teams[1 - u.team][1];
            if (ej.alive && s.time - ej.lastSeen[u.team] < 12f && (ej.lastSeenPos[u.team] - c.def.pos).magnitude < 16f) return false;
            if (ej.alive && s.time - ej.lastSeen[u.team] > 25f && s.Rand < path * 0.5f) return false;   // nobody knows where he is: careful
            foreach (var e in s.EnemyChamps(u)) if (e.alive && e.seen[u.team] && (e.pos - c.def.pos).sqrMagnitude < 144f) return false;
            return true;
        }

        /// <summary>How well our side is doing in a lane: + we're ahead, - behind.</summary>
        float LaneEdge(int lane)
        {
            float mine = 0, theirs = 0;
            foreach (var a in s.Allies(u)) if (a.brain.Lane == lane) mine += a.level + a.gold / 400f + (a.alive ? 2 : 0);
            foreach (var e in s.EnemyChamps(u)) if (e.brain.Lane == lane) theirs += e.level + e.gold / 400f + (e.alive ? 2 : 0);
            return Mathf.Clamp((mine - theirs) / 6f, -1f, 1f);
        }

        /// <summary>
        /// Who wins a straight 1v1 against this opponent right now: their time to kill us over ours to kill them
        /// (current health, damage, attack speed, crits, armor, skills ready). Above 1 we're favoured. Read with game
        /// sense: a weak player's read is noisy, so they trade at the wrong times and miss the right ones.
        /// </summary>
        float Edge(Unit opp)
        {
            if (s.time < edgeT && edgeOpp == opp) return edgeVal;
            edgeT = s.time + 1f; edgeOpp = opp;
            float e = DuoLanes && IsBotLaner && (opp.slot == 3 || opp.slot == 4) ? DuoEdge(opp) : TimeToKill(opp, u) / Mathf.Max(0.1f, TimeToKill(u, opp));
            edgeVal = e * (1f + (s.Rand - 0.5f) * 2f * Mathf.Lerp(0.35f, 0.04f, dec));
            return edgeVal;
        }

        static float TimeToKill(Unit a, Unit b) => (b.hp + b.shield) / Mathf.Max(1f, Rate(a, b));

        static float Rate(Unit a, Unit b)
        {
            float k = 100f / (100f + b.armor * (1f - a.armorPen));
            float rate = a.ad * a.atkSpeed * k * (1f + a.critChance * (a.critDmg - 1f)) + Burst(a, b) / 6f;
            if (!a.Ranged && b.Ranged) rate *= 0.8f;          // melee has to walk into a ranged laner
            return rate;
        }

        /// <summary>Bot lane is played as a 2v2 (switch off to compare with the old 1v1 read).</summary>
        public static bool DuoLanes = true;
        public static bool SupportStarts = true;   // supports open trades on their marksman (not only follow ours)
        public static float DuoAllIn = 1.35f;     // the 2v2 edge a bot duo needs to all-in (a solo laner needs 1.6 in the 1v1)
        public static float BotTradeBonus = 0f;   // bot is a kill lane: added to a bot laner's wish to trade (0.2 until 2026-11-25: ADCs died the most)
        /// <summary>
        /// Role targets (2026-11-25, user: "bot and mid fight non stop, top rarely fights"): each lane's wish to trade
        /// (top, mid, bot), the jungler's taste for ganking each lane (mid used to win every time by being central),
        /// and how far / how often a top laner looks for a roam.
        /// </summary>
        public static float[] LaneTrade = { 0.25f, -0.3f, -0.15f };
        public static float[] RoamLaneW = { 1.1f, 0.75f, 1f };   // how tempting a roam into each lane is (mid was everyone's target)
        public static float[] GankLaneW = { 1.1f, 0.9f, 1f };
        public static float TopRoamReach = 45f, TopRoamMul = 1.4f;
        public static float AdcCaution = 1.5f, MidCaution = 1.25f;
        public static bool KiteInRange = true;
        /// <summary>How often each lane pokes (top, mid, bot) - mid lane fights were decided by poke (2026-11-25).</summary>
        public static float[] LaneHarass = { 1f, 0.55f, 1f };   // marksmen kite round their target (PlanFightMovement)   // the ADC's / mid's escape read: time left in a fight it wants in hand, x this
        bool IsBotLaner => u.slot == 3 || u.slot == 4;
        static bool BotSlot(Unit x) => x.slot == 3 || x.slot == 4;

        /// <summary>
        /// Who wins the bot 2v2 right now: how long our duo takes to kill this opponent against how long theirs takes
        /// to kill me. Supports count (their damage, and their crowd control through Burst); a duo partner that's dead,
        /// home or far away doesn't, and an enemy we've lost sight of in the last few seconds still does.
        /// </summary>
        float DuoEdge(Unit opp)
        {
            float us = 0f, them = 0f;
            foreach (var a in s.Allies(u))
                if (a.alive && BotSlot(a) && (a == u || (a.pos - opp.pos).sqrMagnitude < 13f * 13f)) us += Rate(a, opp);
            foreach (var e in s.EnemyChamps(u))
                if (e.alive && BotSlot(e) && (e == opp || ((e.seen[u.team] || s.time - e.lastSeen[u.team] < 4f) && (e.lastSeenPos[u.team] - u.pos).sqrMagnitude < 13f * 13f)))
                    them += Rate(e, u);
            float ttkUs = (opp.hp + opp.shield) / Mathf.Max(1f, us), ttkThem = (u.hp + u.shield) / Mathf.Max(1f, them);
            return ttkThem / Mathf.Max(0.1f, ttkUs);
        }

        /// <summary>Our bot partner is trading or fighting an enemy bot laner close by: go in with them.</summary>
        Unit PartnerTrade(int lane)
        {
            if (!DuoLanes || lane != 2) return null;
            var mate = s.teams[u.team][u.slot == 3 ? 4 : 3];
            if (!mate.alive || mate.brain.target == null || !mate.brain.target.IsChamp || !mate.brain.target.alive) return null;
            var t = mate.brain.target;
            if (t.team == u.team || !BotSlot(t) || !t.Targetable(u)) return null;
            if ((mate.pos - u.pos).sqrMagnitude > 10f * 10f || (t.pos - u.pos).magnitude > u.range + 4f) return null;
            if (mate.brain.mode != Mode.Fight && !mate.brain.Trading) return null;
            if (Npc.TowerThreat(s, u.team, t.pos) || u.HpPct < 0.3f) return null;
            return t;
        }

        /// <summary>
        /// A lane trade: step in, lead with the crowd control, hit them, step back out. The laner who wins the 1v1
        /// takes them often; anyone takes a free one when the opponent walks up for a last hit. Good harassers time
        /// them; poor ones trade at random.
        /// </summary>
        bool Trade(Unit opp, float edge)
        {
            if (s.time < tradeUntil && tradeOpp == opp && opp.alive)
            {
                if (Npc.TowerThreat(s, u.team, opp.pos) && !DiveWorth()) { tradeUntil = 0; return false; }
                target = opp; goal = opp.pos;
                ComboOn(opp);
                return true;
            }
            if (s.time < tradeReady || u.HpPct < 0.35f || Npc.TowerThreat(s, u.team, opp.pos)) return false;
            if ((opp.pos - u.pos).magnitude > u.range + 5f) return false;
            bool window = opp.brain.target != null && !opp.brain.target.IsChamp;     // they're going for a last hit
            float want = (edge - 1f) * 2.5f + (window ? 0.4f : 0f) + 0.15f * aggr;
            want += GP.lanes == 0 ? -0.5f : GP.lanes == 2 ? 0.5f : 0f;      // game plan: safe / aggressive lanes
            want -= Mathf.Min(0.6f, (Calm - 1f) * 1.2f);                       // base calm (capped: lanes still trade)
            if (DuoLanes && IsBotLaner) want += BotTradeBonus;          // bot is a kill lane: the duo looks for trades
            if (Lane >= 0 && Lane < 3) want += LaneTrade[Lane];          // role targets: top trades more, mid and bot less
            if (s.Rand > harass) want += s.Rand - 0.5f;
            if (want < 0.25f) return false;
            Trades++; TradesMine++;
            tradeOpp = opp;
            tradeUntil = s.time + Mathf.Lerp(1.2f, 2.4f, harass) * Mathf.Clamp(edge, 0.8f, 1.6f);
            tradeReady = s.time + Mathf.Lerp(7f, 3.5f, harass) * (1f - 0.2f * aggr);
            target = opp; goal = opp.pos;
            ComboOn(opp);
            return true;
        }

        void ComboOn(Unit opp)
        {
            if (u.Busy) return;
            var first = Opener(); var second = first == u.champ.skill ? u.champ.skill2 : u.champ.skill;
            if (u.CdOf(first) <= 0) TryAbility(first, false, false);
            if (!u.Busy && u.CdOf(second) <= 0 && (opp.stun > 0 || opp.slowT > 0 || s.Rand > harass)) TryAbility(second, false, false);
        }

        /// <summary>
        /// Harass: poke the lane opponent when it's worth it - they're going for a last hit, we won't pull their
        /// minions, they're not under their tower - and lead with crowd control before damage (combos).
        /// Weak harassers poke at bad times (minion aggro, tower shots) or not at all.
        /// </summary>
        void Harass(int lane, float farm)
        {
            if ((DebugOff & 1) != 0 || s.time < harassAt) return;
            // good harassers don't trade a last hit for a poke
            if (farm > -1.2f && s.Rand < harass) return;
            Unit opp = null;
            foreach (var e in near) if (e.brain.Lane == lane && (opp == null || (e.pos - u.pos).sqrMagnitude < (opp.pos - u.pos).sqrMagnitude)) opp = e;
            if (opp == null) return;
            if (s.Rand > (0.25f + 0.5f * harass) * (1f + 0.4f * aggr) * LaneHarass[Mathf.Clamp(lane, 0, 2)]) return;   // role targets: mid pokes less
            float d = (opp.pos - u.pos).magnitude;
            bool good = true;
            if (s.Rand < harass)
            {
                // the smart checks
                foreach (var m in s.minions) if (m.alive && m.team != u.team && (m.pos - u.pos).sqrMagnitude < 20f) { good = false; break; }
                if (Npc.TowerThreat(s, u.team, opp.pos)) good = false;
                if (u.HpPct < opp.HpPct - 0.15f) good = false;
                if (opp.brain.target != null && !opp.brain.target.IsChamp) good = true;   // they're last-hitting: free hit
            }
            if (!good) return;
            harassAt = s.time + Mathf.Lerp(4.5f, 2f, harass) * (1f - 0.25f * aggr);
            if (d <= u.range + opp.radius + 0.4f) target = opp;
            // combo: crowd control first, then the damage
            // poke combos: lead with the crowd control, follow with the damage while they're held;
            // a weak harasser throws whatever is up in whatever order
            var sk = s.Rand < harass ? Opener() : (s.Rand < 0.5f ? u.champ.skill : u.champ.skill2);
            bool lockedDown = opp.stun > 0 || opp.slowT > 0;
            if (!u.Busy && u.CdOf(sk) <= 0 && (IsCC(sk) || lockedDown || s.Rand > harass)) TryAbility(sk, false, false);
            var other = sk == u.champ.skill ? u.champ.skill2 : u.champ.skill;
            if (!u.Busy && lockedDown && u.CdOf(other) <= 0) TryAbility(other, false, false);
        }

        /// <summary>Roaming: a laner whose wave is pushed leaves to help a fight or a fragile enemy in another lane.</summary>
        bool Roaming()
        {
            if (IsJungler || (DebugOff & 2) != 0) return false;
            roamT -= reaction;
            if (mode == Mode.Gank && roamTarget != null && roamTarget.alive && roamT > 0 && roamTarget.seen[u.team] && !Npc.TowerThreat(s, u.team, roamTarget.pos))
            {
                goal = roamTarget.pos; target = null; return true;
            }
            roamTarget = null;
            if ((DebugOff & 64) == 0) return RoamPlay();
            // a look round the map every ~8 s (not before 2:30). A good roamer who spots a play shoves the wave
            // first, so the minions crash into the enemy tower while they're away; a poor one just leaves and the
            // wave dies under their own tower (lost farm), and often reads the play wrong anyway
            if (s.time < roamCheck || u.HpPct < 0.6f) return false;
            roamCheck = s.time + 8f;
            if (s.Rand > 0.45f + 0.55f * roam) return false;
            int lane = Lane;
            WaveFront(lane, out float prog);
            bool pushed = prog / Map.LaneLength[lane] > 0.55f;
            bool oppGone = true;
            foreach (var e in s.EnemyChamps(u)) if (e.alive && e.brain.Lane == lane && !Map.InFountain(e.pos, e.team) && e.brain.mode != Mode.Recall) oppGone = false;
            Unit best = null; float bs = 0;
            foreach (var e in s.EnemyChamps(u))
            {
                if (!e.alive || !e.seen[u.team] || e.brain.Lane == lane) continue;
                float d = (e.pos - u.pos).magnitude;
                if (d > 28f) continue;
                int allies = 0;
                foreach (var a in s.Allies(u)) if (a != u && a.alive && (a.pos - e.pos).sqrMagnitude < 81f) allies++;
                float sc = (1f - e.HpPct) + allies * 0.6f - d / 30f;
                if (Npc.TowerThreat(s, u.team, e.pos)) sc -= 1f;
                sc = Mathf.Lerp(s.Rand * 1.5f - 0.3f, sc, roam);          // poor roamers can't read the map
                if (sc > bs) { bs = sc; best = e; }
            }
            if (best == null || bs < Mathf.Lerp(0.6f, 0.3f, roam)) return false;
            if (!pushed && !oppGone && s.Rand < roam)
            {
                // push first, then go
                shoveUntil = s.time + 7f; roamCheck = s.time + 2.5f;
                return false;
            }
            shoveUntil = 0;
            roamTarget = best; roamT = 12f; mode = Mode.Gank; goal = best.pos; target = null; s.roams[u.team]++; gankStart = s.time; lastGank = best;
            return true;
        }

        /// <summary>
        /// Roaming (the Roam stat): once our wave is shoved in (or their laner has left), look for a play in another
        /// lane - an overextended or hurt laner, a fight starting, our jungler's gank - and go make it happen. Good
        /// roamers shove first so the wave keeps pressure while they're gone; poor ones leave at random and read the
        /// map badly.
        /// </summary>
        bool RoamPlay()
        {
            if (s.time < roamCheck || u.HpPct < 0.5f || s.Minutes < 2.5f) return false;
            roamCheck = s.time + 8f;
            int lane = Lane;
            WaveFront(lane, out float prog);
            bool pushed = prog / Map.LaneLength[lane] > 0.58f;
            bool oppGone = true;
            foreach (var e in s.EnemyChamps(u)) if (e.alive && e.brain.Lane == lane && !Map.InFountain(e.pos, e.team) && e.brain.mode != Mode.Recall) oppGone = false;
            // game plan: mid stays / roams often, support roams or stays bot
            var gpr = GP;
            if (u.slot == 2 && gpr.midRoam == 0) return false;
            float roamMul = u.slot == 2 ? (gpr.midRoam == 2 ? 1.7f : 1f) : u.slot == 4 ? (gpr.supRoam ? 1.7f : 0.5f) : u.slot == 0 ? TopRoamMul : 1f;
            float reach = u.slot == 0 ? TopRoamReach : 32f;   // top is far from everything: it looks further
            if (s.Rand > (pushed || oppGone ? 0.35f + 0.65f * roam : 0.1f + 0.35f * roam) * roamMul / Calm) return false;
            Unit best = null; float bs = 0;
            foreach (var e in s.EnemyChamps(u))
            {
                if (!e.alive || !e.seen[u.team] || e.brain.Lane == lane) continue;
                float d = (e.pos - u.pos).magnitude;
                if (d > reach) continue;
                float over = e.brain.Lane >= 0 ? Map.Progress(e.brain.Lane, e.team, e.pos, out _) / Map.LaneLength[e.brain.Lane] : 0.5f;
                int allies = 0;
                foreach (var a in s.Allies(u)) if (a != u && a.alive && (a.pos - e.pos).sqrMagnitude < 81f) allies++;
                float sc = 0.3f + (1f - e.HpPct) + Mathf.Max(0, over - 0.45f) * 2f + allies * 0.5f - d / reach;
                foreach (var a in s.Allies(u)) if (a.alive && a.brain.gankTarget == e) sc += 0.8f;     // join our jungler's gank
                if (e.brain.Lane >= 0 && e.brain.Lane < 3) sc *= RoamLaneW[e.brain.Lane];
                if (Npc.TowerThreat(s, u.team, e.pos)) sc -= 1f;
                sc = Mathf.Lerp(s.Rand * 1.4f - 0.3f, sc, roam);
                if (sc > bs) { bs = sc; best = e; }
            }
            float bar = pushed || oppGone ? Mathf.Lerp(0.6f, 0.35f, roam) : Mathf.Lerp(0.95f, 0.65f, roam);
            if (best == null || bs < bar) return false;
            if (!pushed && !oppGone && s.Rand < roam)
            {
                shoveUntil = s.time + 6f; roamCheck = s.time + 2.5f;     // push first, then go
                return false;
            }
            shoveUntil = 0;
            roamTarget = best; roamT = 13f; mode = Mode.Gank; goal = best.pos; target = null; s.roams[u.team]++; gankStart = s.time; lastGank = best;
            return true;
        }

        /// <summary>
        /// Warding: score every ward spot for what it's worth right now (objectives about to spawn, the river by our
        /// lane when we're pushed, the enemy jungle when we're ahead, our own jungle when behind) and walk to the best
        /// one we don't already cover. Poor warders put wards in low-value or random spots.
        /// </summary>
        /// <summary>(test switch) wards for early warning, not beside our own towers (2026-11-24).</summary>
        public static bool SmartWards = true;

        void TryWard(bool force)
        {
            if (u.wardCharges <= 0 || wardTrip || (DebugOff & 4) != 0) return;
            // good warders spend every charge before it's wasted; poor ones forget they have them
            bool capped = u.wardCharges >= u.wardMax;
            if (!force && s.Rand > (IsSupport ? 0.3f : 0.12f) * (capped ? 0.3f + 0.9f * ward : 0.15f + 0.85f * ward) * (GP.vision == 0 ? 0.6f : GP.vision == 2 ? 1.5f : 1f)) return;
            // a laner's one ward waits until the lane has settled (walking out they'd drop it by their own tower)
            bool laner = !IsSupport && !IsJungler;
            if (SmartWards && laner && !force && s.time < 75f) return;
            Vector2 best = Vector2.zero; float bs = float.MinValue;
            float ahead = Mathf.Clamp((s.TeamGold(u.team) - s.TeamGold(1 - u.team)) / 3000f, -1f, 1f);
            // lane pressure: + our wave is up their side (our laner is exposed to ganks), - they're pushing us
            for (int l = 0; l < Map.Lanes; l++) { WaveFront(l, out float pr); push[l] = pr / Map.LaneLength[l] - 0.5f; }
            float reach = IsSupport || IsJungler ? 22f : 9f;
            // a laner whose wave is up the lane walks a little further to ward the way they'd be ganked from
            if (!IsSupport && !IsJungler && SmartWards && Lane >= 0 && push[Mathf.Clamp(Lane, 0, 2)] > 0f) reach += 7f * ward;
            foreach (var sp in Vision.Spots)
            {
                float d = (sp - u.pos).magnitude;
                if (d > reach) continue;
                if (Vision.Covered(s, u.team, sp, 6f)) continue;
                int side = Vision.SideLane(sp);
                float pz = push[side];
                float sc;
                switch (Vision.KindOf(sp, u.team))
                {
                    case SpotKind.Objective:
                    {
                        // the next big monster: vision on its pit from about a minute before it spawns
                        float t = 999;
                        foreach (var c in s.camps) if (c.def.side == 2 && (c.def.pos - sp).sqrMagnitude < 49f) t = c.up ? 0 : c.respawnAt - s.time;
                        sc = t < 70f ? 3.4f - t / 30f : 0.3f;
                        break;
                    }
                    case SpotKind.River: sc = 0.9f + Mathf.Max(0, pz) * 4f + (side == Lane ? 0.4f : 0f); break;
                    // the enemy jungle: worth it when we're ahead or that side is shoved in, risky when behind
                    case SpotKind.EnemyJungle: sc = 0.5f + ahead * 2f + Mathf.Max(0, pz) * 2.5f - (ahead < -0.1f ? 1.5f : 0f); break;
                    // our own jungle: when behind, or when they're pushing that side (they'll invade from it)
                    case SpotKind.OwnJungle: sc = 0.5f - ahead * 1.5f + Mathf.Max(0, -pz) * 2.5f; break;
                    default: sc = 0.4f + (side == Lane ? 0.5f + Mathf.Max(0, pz) * 2f : 0f); break;
                }
                if (Npc.TowerThreat(s, u.team, sp)) sc -= 2f;
                if (SmartWards)
                {
                    // a ward by our own tower sees what the tower already sees: never inside its sight, wasted just
                    // past it, and a little less so out to 17 m; a laner's lone ward goes further out still
                    float dTw = 999f;
                    foreach (var tw in s.structures)
                        if (tw.alive && tw.team == u.team && tw.kind == Kind.Tower) dTw = Mathf.Min(dTw, (tw.pos - sp).magnitude);
                    if (dTw < Vision.TowerSight + 1f || (laner && dTw < 14f)) continue;
                    if (dTw < Vision.TowerSight + 2.5f) sc -= 1.6f;
                    else if (dTw < 17f) sc -= 0.9f * (17f - dTw) / (17f - Vision.TowerSight - 2.5f);
                    float early = sc - d * 0.05f;
                    // what it would actually show us that we can't already see (river and jungle paths count most);
                    // skipped when even a perfect view couldn't beat the best spot so far
                    if (Mathf.Lerp(2f, early + 2.4f + 0.7f, ward) < bs) continue;
                    sc += Vision.NewVision(s, u.team, sp) * 2.5f - 0.6f;
                    // early warning: the ward should sit between us and where they'll come from - ahead of where we
                    // stand, toward their side - so we see them coming before they're on us
                    float myP = Map.Progress(side, u.team, u.pos, out _), spP = Map.Progress(side, u.team, sp, out _);
                    float lead = spP - myP;
                    if (lead > 2f && lead < 16f) sc += 0.7f;
                    else if (lead < -4f) sc -= 0.6f;
                }
                sc -= d * 0.05f;
                sc = Mathf.Lerp(s.Rand * 2f, sc, ward);           // a poor warder barely knows where
                if (sc > bs) { bs = sc; best = sp; }
            }
            if (bs <= 0.5f && ward > 0.4f) return;
            if (bs == float.MinValue) return;
            wardGoal = best; wardTrip = true; wardWalkT = 9f;
        }

        /// <summary>A ward for an objective pit: on the far side, where the other team walks in, unless that's rock.</summary>
        Vector2 PitWard(Vector2 pit)
        {
            var far = pit + (Map.Fountain(1 - u.team) - pit).normalized * 3f;
            if (!Terrain.Wall(far)) return far;
            var side = pit + (Map.Fountain(1 - u.team) - pit).normalized * 1.5f;
            return Terrain.Wall(side) ? pit + (u.pos - pit).normalized * 3f : side;
        }

        bool WardTrip()
        {
            if (!wardTrip) return false;
            wardWalkT -= reaction;
            if (u.wardCharges <= 0 || wardWalkT <= 0) { wardTrip = false; return false; }
            if ((wardGoal - u.pos).sqrMagnitude < 2.2f) { s.PlaceWard(u, wardGoal); wardTrip = false; return false; }
            mode = IsJungler ? Mode.Jungle : Mode.Lane;
            goal = wardGoal; target = null;
            return true;
        }

        /// <summary>Sweeper: clear enemy wards before objectives and where an enemy ward is likely; poor warders forget it.</summary>
        void UseSweeper()
        {
            if (!u.hasSweeper || u.sweepCd > 0 || s.Rand > 0.15f + ward * 0.5f) return;
            bool worth = false;
            // a good warder knows where the other team likes to ward and sweeps right on top of it
            foreach (var w in s.wards)
                if (!w.dead && w.team != u.team && (w.pos - u.pos).sqrMagnitude < (Vision.SweepRadius - 1f) * (Vision.SweepRadius - 1f) && s.Rand < ward * 0.6f) { worth = true; break; }
            if (!worth && Call.plan == Plan.Objective && Call.target != null && (Call.target.pos - u.pos).sqrMagnitude < 100f) worth = true;
            if (!worth && Map.RiverOff(u.pos) < 5f && s.Rand < ward * 0.5f) worth = true;
            if (!worth && Vision.KindOf(u.pos, u.team) == SpotKind.EnemyJungle && s.Rand < ward * 0.4f) worth = true;
            if (!worth && s.Rand < (1f - ward) * 0.15f) worth = true;     // weak warders sweep at random
            if (worth) s.Sweep(u);
        }

        Unit LanerOf(int lane)
        {
            foreach (var a in s.Allies(u)) if (a != u && a.brain.Lane == lane && !(a.slot == 4)) return a;
            return null;
        }

        // ================================================================ TEAM PLANS
        void PlanTask()
        {
            var c = Call;
            var t = c.target;
            goal = c.rally;
            target = null;
            if (t == null) return;
            float d = (t.pos - u.pos).magnitude;
            switch (c.plan)
            {
                case Plan.Objective:
                    if (c.stage == TeamCall.Stage.Gather)
                    {
                        // setting up: wait at the staging spot, ward the pit, clear what's near (not the objective)
                        goal = c.staging;
                        if ((IsSupport || IsJungler) && d < 16f && !Vision.Covered(s, u.team, t.pos, 8f) && u.wardCharges > 0 && s.Rand < ward)
                            s.PlaceWard(u, PitWard(t.pos));
                        break;
                    }
                    if (d < 8f) { target = t; if (!u.Busy) TryFarmSkill(t); }
                    if ((IsSupport || IsJungler) && d < 14f && !Vision.Covered(s, u.team, t.pos, 8f) && u.wardCharges > 0 && s.Rand < ward)
                        s.PlaceWard(u, PitWard(t.pos));
                    break;
                case Plan.Siege:
                {
                    // hit it only while two or more of our minions are tanking it - never otherwise, whatever the
                    // numbers, the Colossus buff or the game plan (2026-11-24, user; Act enforces it for every mode)
                    bool go = Npc.MinionCount(s, u.team, t.pos, t.range + 0.5f) >= 2;
                    if (go)
                    {
                        // their minions first (they kill the ones tanking for us), then the tower
                        Unit em = null; float ed = 49f;
                        foreach (var m in s.minions)
                        {
                            if (!m.alive || m.team == u.team) continue;
                            float d2 = (m.pos - u.pos).sqrMagnitude;
                            if (d2 < ed && (m.pos - t.pos).sqrMagnitude < (t.range + 6f) * (t.range + 6f)) { ed = d2; em = m; }
                        }
                        target = em ?? t; goal = target.pos;
                        if (em != null && !u.Busy) TryFarmSkill(em);
                        break;
                    }
                    // otherwise walk with the wave: just behind our front minion, never inside the tower's reach
                    if (t.kind == Kind.Tower && t.lane >= 0)
                    {
                        float tp = Map.Progress(t.lane, u.team, t.pos, out _);
                        WaveFront(t.lane, out float fp);
                        // our wave far behind: wait part way up the lane for it rather than walking all the way back
                        goal = Map.Along(t.lane, u.team, Mathf.Max(0, Mathf.Max(tp - 20f, Mathf.Min(fp - 1.2f, tp - t.range - 1.5f))));
                    }
                    else goal = t.pos + (Map.Core(u.team) - t.pos).normalized * (t.range + 1.5f);
                    // and help the wave: kill their minions near us (outside the tower's reach)
                    Unit mk = null; float md = 49f;
                    foreach (var m in s.minions)
                    {
                        if (!m.alive || m.team == u.team || Npc.TowerThreat(s, u.team, m.pos)) continue;
                        float d2 = (m.pos - u.pos).sqrMagnitude;
                        if (d2 < md) { md = d2; mk = m; }
                    }
                    if (mk != null) target = mk;
                    break;
                }
                case Plan.Defend:
                    foreach (var m in s.minions)
                        if (m.alive && m.team != u.team && (m.pos - t.pos).sqrMagnitude < 81f) { target = m; break; }
                    break;
            }
        }

        // ================================================================ ABILITIES
        static bool IsCC(AbilityDef ab) => ab.stun > 0 || ab.slow > 0 || ab.kind == AbKind.Hook || ab.taunt || ab.root > 0 || ab.charm > 0 || ab.fear > 0 || ab.silence > 0 || ab.knock < 0;

        /// <summary>Which skill starts a combo: the one with crowd control (if it's ready), else the other.</summary>
        AbilityDef Opener()
        {
            AbilityDef a = u.champ.skill, b = u.champ.skill2;
            bool ra = u.skillCd <= 0, rb = u.skill2Cd <= 0;
            if (ra && rb) return IsCC(b) && !IsCC(a) ? b : a;
            return rb ? b : a;
        }

        /// <summary>
        /// Game plan "Steal objectives": their team is burning a river monster (under 60%) with none of ours on it -
        /// the jungler walks to the pit's edge and CheckSmite takes it at the last second (their smite may beat us).
        /// </summary>
        bool StealPlay()
        {
            if (u.smiteCharges <= 0 || u.smiteCd > 0 || u.HpPct < 0.35f) return false;
            foreach (var c in s.camps)
            {
                if (!c.up || c.def.side != 2) continue;
                var m = c.unit;
                if (m.hp > m.maxHp * 0.6f || m.recentDamage <= 0 || (m.pos - u.pos).sqrMagnitude > 24f * 24f) continue;
                bool theirs = false, ours = false;
                foreach (var e in s.EnemyChamps(u)) if (e.alive && (e.pos - m.pos).sqrMagnitude < 81f) { theirs = true; break; }
                foreach (var a in s.Allies(u)) if (a != u && a.alive && (a.pos - m.pos).sqrMagnitude < 64f) { ours = true; break; }
                if (!theirs || ours) continue;
                mode = Mode.Jungle; target = null;
                goal = m.pos + (u.pos - m.pos).normalized * 2.6f;
                Steals++;
                return true;
            }
            return false;
        }
        public static int Steals;

        /// <summary>Wave duty: walk back and kill the enemy minions on our structure, spells first when there are several.</summary>
        void ClearWave(Unit st)
        {
            Unit pick = null; float bd = float.MaxValue; int n = 0;
            bool lane = st.kind == Kind.Tower && st.lane >= 0;
            float sp = lane ? Map.Progress(st.lane, u.team, st.pos, out _) : 0f;
            foreach (var m in s.minions)
            {
                if (!m.alive || m.team == u.team) continue;
                bool ok = (m.pos - st.pos).sqrMagnitude < 121f;
                if (!ok && lane && m.lane == st.lane && m.seen[u.team])
                {
                    float mp = Map.Progress(st.lane, u.team, m.pos, out float off);
                    ok = off < 4f && mp > sp - 3f && mp < sp + TeamCall.WaveSight + 2f;
                }
                if (!ok) continue;
                n++;
                float d = (m.pos - u.pos).sqrMagnitude + m.hp * 0.002f;
                if (d < bd) { bd = d; pick = m; }
            }
            if (pick == null) { goal = st.pos + (Map.Core(u.team) - st.pos).normalized * 2f; target = null; return; }
            target = pick; goal = pick.pos;
            if (!u.Busy && n >= 3 && (pick.pos - u.pos).sqrMagnitude < 49f) TryFarmSkill(pick);
        }

        void TryFarmSkill(Unit monster)
        {
            var ab = u.champ.skill;
            if (u.skillCd > 0 || (u.skill2Cd <= 0 && s.Rand < 0.5f)) ab = u.champ.skill2;
            if (u.CdOf(ab) > 0) return;
            switch (ab.kind)
            {
                case AbKind.Dash: case AbKind.Execute: case AbKind.Blink:
                    if ((monster.pos - u.pos).magnitude <= ab.range + monster.radius) Abilities.Cast(s, u, ab, false, monster, monster.pos);
                    break;
                case AbKind.Nova:
                    if ((monster.pos - u.pos).magnitude <= ab.radius + monster.radius) Abilities.Cast(s, u, ab, false, null, u.pos);
                    break;
                case AbKind.Zone: case AbKind.Shot: case AbKind.Hook:
                    if ((monster.pos - u.pos).magnitude <= ab.range * 0.9f) Abilities.Cast(s, u, ab, false, monster, monster.pos);
                    break;
                case AbKind.Buff:
                    if (s.InRange(u, monster)) Abilities.Cast(s, u, ab, false, null, u.pos);
                    break;
            }
        }

        int MinHits(bool ult, ref float wait, bool ready)
        {
            int n = near.Count;
            if (n <= 1 || !Smart) return 1;
            int want = ult ? Mathf.Min(3, n) : 2;
            if (ready) wait += reaction;
            float patience = ult ? Mathf.Lerp(1.5f, 4f, dec) : Mathf.Lerp(0.5f, 2f, dec);
            if (wait > patience) want--;
            if (wait > patience * 2f) want--;
            return Mathf.Max(1, want);
        }

        /// <summary>Laners hold a damage spell to finish a kill their jungler is helping with (test switch).</summary>
        public static bool SecureKills = true;
        public static int Holds, HoldFires, WaitGank;   // test counters
        /// <summary>(off) laners saving damage spells while their jungler walks in: tried 2026-11-21, it made ganks land
        /// more often and handed the jungler even more of the kills (94 vs 39 laner, from 77 vs 46).</summary>
        public static bool WaitForGank = false;
        float holdUntil; Unit holdOn;

        /// <summary>What this ability alone does to t right now (armor / magic resist counted; executes hit harder low).</summary>
        float SpellOn(AbilityDef ab, Unit t)
        {
            float k = 100f / (100f + t.armor * (1f - u.armorPen));
            float km = 100f / (100f + t.mr * (1f - u.magicPen));
            float d = s.SpellBase(u, ab) * ab.power * (ab.magic ? km : k);
            if (ab.kind == AbKind.Execute) d *= 1f + (1f - t.HpPct);
            return d;
        }

        /// <summary>
        /// A laner in a fight on his lane opponent that a teammate (the jungler, mostly) is also hitting: a pure-damage
        /// spell is kept back while the target is a little too healthy for it to finish him, then thrown the moment
        /// it will - instead of being spent at the start and leaving the last hit to whoever hits hardest. Good
        /// players do it more often; it never lasts more than 2.5 s per target and never holds crowd control.
        /// </summary>
        bool HoldForKill(AbilityDef ab)
        {
            if (!SecureKills || IsJungler || IsSupport) return false;
            var t = target;
            if (t == null || !t.IsChamp || !t.alive || !Damaging(ab.kind)) return false;
            if (ab.stun > 0 || ab.root > 0 || ab.charm > 0 || ab.fear > 0 || ab.kind == AbKind.Hook) return false;   // lockdown goes first
            // our jungler is on his way to gank this one: keep the damage for when he arrives (no poke that sends the
            // target back to his tower, full cooldowns for the fight)
            var jg = s.teams[u.team][1];
            if (WaitForGank && jg.alive && jg.brain.GankTarget == t && (jg.pos - t.pos).sqrMagnitude > 7f * 7f && (jg.pos - t.pos).sqrMagnitude < 26f * 26f
                && t.HpPct > 0.3f && Smart) { WaitGank++; return true; }
            if (mode != Mode.Fight) return false;
            bool helped = false;
            foreach (var a in s.Allies(u)) if (a != u && a.alive && s.time - t.hitBy[a.cid] < 2f && (a.pos - t.pos).sqrMagnitude < 64f) { helped = true; break; }
            if (!helped) return false;
            float left = t.hp + t.shield, dmg = SpellOn(ab, t);
            if (left <= dmg * 1.05f) { if (holdOn == t) HoldFires++; holdOn = null; return false; }   // the window: throw it
            if (left > dmg * 2.6f) return false;                                                       // far off: use it as normal damage
            if (holdOn != t) { if (!(s.Rand < 0.25f + 0.75f * dec)) return false; holdOn = t; holdUntil = s.time + 2.5f; Holds++; }
            return s.time < holdUntil;
        }

        void TryAbility(AbilityDef ab, bool ult, bool escaping)
        {
            if (ab == null || u.CdOf(ab) > 0 || u.Silenced) return;
            if (ult && u.level < UltLevel) return;
            if (!escaping && LeaveKill(target, true) && ab.kind != AbKind.Heal && ab.kind != AbKind.Shield && ab.kind != AbKind.Buff
                && ab.kind != AbKind.Haste && ab.kind != AbKind.Stasis && ab.kind != AbKind.Tumble) return;
            if (!escaping && HoldForKill(ab)) return;
            ref float wait = ref (ult ? ref ultWait : ref (ab == u.champ.skill2 ? ref skill2Wait : ref skillWait));
            Unit tgt = null; Vector2 pt = u.pos;
            bool go = false;

            if (escaping)
            {
                // only defensive uses while running away
                if (ab.kind == AbKind.Tumble && near.Count > 0) { go = true; pt = Nearest(near).pos; }
                else if (ab.kind == AbKind.Haste || (ab.kind == AbKind.Nova && ab.stealth > 0 && near.Count > 0)) go = true;
                else if (ab.kind == AbKind.Shield && ab.radius <= 0) { tgt = u; go = Smart; }
                else if (ab.kind == AbKind.Heal && ab.radius <= 0 && u.HpPct < 0.5f) { tgt = u; go = true; }
                // untouchable for a moment when a burst is about to finish us
                else if (ab.kind == AbKind.Stasis && u.HpPct < 0.35f && u.recentDamage > u.maxHp * 0.08f && (Smart || s.Rand < 0.5f)) go = true;
                // run faster, cleanse the slow, or drop a trap / push them back as they chase
                else if (ab.kind == AbKind.Buff && (ab.speedUp > 0 || ab.cleanse || ab.revive > 0) && near.Count > 0) go = true;
                else if (ab.kind == AbKind.Zone && ab.trap > 0 && near.Count > 0) { go = true; pt = u.pos + (Nearest(near).pos - u.pos).normalized * 1.2f; }
                else if ((ab.kind == AbKind.Nova || ab.kind == AbKind.Cone) && (ab.knock > 0 || ab.fear > 0 || ab.root > 0) && near.Count > 0)
                {
                    var n = Nearest(near);
                    if ((n.pos - u.pos).magnitude < (ab.kind == AbKind.Cone ? ab.radius : ab.radius + 0.3f)) { go = true; pt = n.pos; }
                }
                else if ((ab.kind == AbKind.Shield || ab.kind == AbKind.Heal) && ab.global && u.HpPct < 0.45f) { tgt = u; go = true; }
                if (!go) return;
            }
            else switch (ab.kind)
            {
                case AbKind.Dash:
                {
                    if (target == null || !target.IsChamp) break;
                    float d = (target.pos - u.pos).magnitude;
                    if (d > ab.range + target.radius || d < 0.8f) break;
                    if (Smart && Npc.TowerThreat(s, u.team, target.pos) && !Killable(target)) break;
                    bool gap = d > u.range + 0.6f;
                    if (!Smart) { go = true; tgt = target; break; }
                    bool followed = AlliesNear(6.5f) > 0 || target.HpPct < 0.4f || Killable(target);
                    bool stopsCast = ab.stun > 0 && !gap && target.brain.target != null && target.brain.target != u && Champions.IsCarry(target.champ.role);
                    if ((gap && followed) || stopsCast) { go = true; tgt = target; }
                    break;
                }
                case AbKind.Leap:
                {
                    int hits = BestCluster(ab.range, ab.radius, 0.3f, out pt);
                    if (hits >= MinHits(ult, ref wait, hits > 0) && hits > 0 && (!Smart || AlliesNear(7f) > 0 || hits >= 2))
                        go = !(Smart && Npc.TowerThreat(s, u.team, pt));
                    break;
                }
                case AbKind.Nova:
                {
                    int hits = CountEnemies(u.pos, ab.radius + 0.2f);
                    if (hits > 0 && hits >= MinHits(ult, ref wait, true)) go = true;
                    break;
                }
                case AbKind.Shot:
                case AbKind.Hook:
                    go = AimShot(ab, ult, ref wait, out tgt, out pt);
                    break;
                case AbKind.Zone when ab.trap > 0:
                {
                    // a trap: on an enemy champion's path (or right under someone who'll walk on it), not on an empty map
                    Unit pick = null; float bd = ab.range * ab.range;
                    foreach (var e in near) { float d2 = (e.pos - u.pos).sqrMagnitude; if (d2 < bd) { bd = d2; pick = e; } }
                    if (pick == null) break;
                    pt = Predict(pick, 0.8f);
                    if ((pt - u.pos).magnitude > ab.range) pt = u.pos + (pt - u.pos).normalized * ab.range;
                    go = !Smart || target == pick || pick.brain.target == u || pick.HpPct < 0.6f || s.Rand < 0.3f;
                    break;
                }
                case AbKind.Zone:
                {
                    int hits = BestCluster(ab.range, ab.radius, ab.delay * Abilities.ZonePace, out pt);
                    if (hits > 0 && hits >= MinHits(ult, ref wait, true)) { go = true; pt = Spread(pt, 0.9f); }
                    break;
                }
                case AbKind.Heal: go = PickHeal(ab, out tgt); break;
                case AbKind.Shield: go = PickShield(ab, out tgt); break;
                case AbKind.Buff:
                {
                    bool fighting = target != null && (target.pos - u.pos).magnitude <= u.range + 0.8f;
                    go = !Smart ? near.Count > 0 : fighting && (ab.selfHeal <= 0 || u.HpPct < 0.75f || target.HpPct > 0.3f);
                    break;
                }
                case AbKind.Haste:
                {
                    if (!Smart) { go = near.Count > 0; break; }
                    int engaging = 0, fleeing = 0;
                    foreach (var a in s.Allies(u))
                    {
                        if (!a.alive || (a.pos - u.pos).sqrMagnitude > ab.radius * ab.radius) continue;
                        if (a.brain.mode == Mode.Retreat && a.recentDamage > 0) fleeing++;
                        else if (a.brain.target != null && a.brain.target.IsChamp && (a.brain.target.pos - a.pos).magnitude > a.range + 0.5f) engaging++;
                    }
                    go = fleeing > 0 || engaging >= 2;
                    break;
                }
                case AbKind.Blink:
                {
                    Unit pick = null; float bs = -1;
                    foreach (var e in near)
                    {
                        float d = (e.pos - u.pos).magnitude;
                        if (d > ab.range) continue;
                        float burst = s.SpellBase(u, ab) * ab.power * 100f / (100f + e.armor) + u.Dps * 2f;
                        float sc = Champions.Priority(e.champ.role) * (burst >= e.hp + e.shield ? 3f : 1f) * (1.5f - e.HpPct);
                        if (Smart && Npc.TowerThreat(s, u.team, e.pos) && burst < e.hp) sc *= 0.1f;
                        if (sc > bs) { bs = sc; pick = e; }
                    }
                    if (pick != null && (!Smart || bs > 0.45f)) { go = true; tgt = pick; target = pick; }
                    break;
                }
                case AbKind.Execute:
                {
                    Unit pick = null; float bs = -1;
                    foreach (var e in near)
                    {
                        if ((e.pos - u.pos).magnitude > ab.range + e.radius) continue;
                        float dmg = s.SpellBase(u, ab) * ab.power * (1f + 1.5f * (1f - e.HpPct)) * 100f / (100f + e.armor);
                        float sc = (dmg >= e.hp + e.shield ? 5f : 1f) * Champions.Priority(e.champ.role) * (1.3f - e.HpPct);
                        if (sc > bs) { bs = sc; pick = e; }
                    }
                    if (pick == null) break;
                    if (!Smart) { go = true; tgt = pick; break; }
                    float dd = s.SpellBase(u, ab) * ab.power * (1f + 1.5f * (1f - pick.HpPct)) * 100f / (100f + pick.armor);
                    if (dd >= (pick.hp + pick.shield) * 0.95f || pick.HpPct < 0.3f) { go = true; tgt = pick; }
                    break;
                }
                case AbKind.Cone:
                {
                    // aim at the fight's target (or the nearest), counting everyone the wedge would catch
                    Unit aim = target != null && target.IsChamp && near.Contains(target) ? target : near.Count > 0 ? Nearest(near) : null;
                    if (aim == null || (aim.pos - u.pos).magnitude > ab.radius + aim.radius) break;
                    Vector2 dir = (aim.pos - u.pos).normalized; float cos = Mathf.Cos(ab.arc * Mathf.Deg2Rad);
                    int hits = 0;
                    foreach (var e in near) { Vector2 rel = e.pos - u.pos; float d = rel.magnitude; if (d <= ab.radius + e.radius && (d < 0.3f || Vector2.Dot(rel / d, dir) >= cos)) hits++; }
                    // a pull or a knock only makes sense pointed the right way: knocks peel divers off, pulls drag carries in
                    if (ab.knock < 0 && Smart && AlliesNear(6f) == 0 && !Killable(aim)) break;
                    if (hits > 0 && hits >= MinHits(ult, ref wait, true)) { go = true; pt = Spread(aim.pos, 0.3f); tgt = aim; }
                    break;
                }
                case AbKind.Beam:
                    go = AimShot(ab, ult, ref wait, out tgt, out pt);
                    break;
                case AbKind.Chain:
                {
                    Unit pick = null; float bs = -1;
                    foreach (var e in near)
                    {
                        float d = (e.pos - u.pos).magnitude;
                        if (d > ab.range + e.radius) continue;
                        int around = 0; foreach (var o in near) if (o != e && (o.pos - e.pos).sqrMagnitude < Abilities.ChainJump * Abilities.ChainJump) around++;
                        float sc = Champions.Priority(e.champ.role) * (1.4f - e.HpPct) * (1f + 0.6f * Mathf.Min(around, ab.chains));
                        if (sc > bs) { bs = sc; pick = e; }
                    }
                    if (pick == null) break;
                    int reach = 1; foreach (var o in near) if (o != pick && (o.pos - pick.pos).sqrMagnitude < Abilities.ChainJump * Abilities.ChainJump) reach++;
                    if (reach >= MinHits(ult, ref wait, true) || (!Smart && s.Rand < 0.5f)) { go = true; tgt = pick; }
                    break;
                }
                case AbKind.Sweep:
                {
                    // run through the line that crosses the most of them (toward the fight's target)
                    Unit aim = target != null && target.IsChamp && near.Contains(target) ? target : near.Count > 0 ? Nearest(near) : null;
                    if (aim == null || (aim.pos - u.pos).magnitude > ab.range + 0.5f) break;
                    if (Smart && Npc.TowerThreat(s, u.team, u.pos + (aim.pos - u.pos).normalized * ab.range) && !Killable(aim)) break;
                    Vector2 dir = (aim.pos - u.pos).normalized;
                    int hits = 0;
                    foreach (var e in near) { Vector2 rel = e.pos - u.pos; float along = Vector2.Dot(rel, dir); if (along > -0.3f && along < ab.range && (rel - dir * along).magnitude < ab.width + e.radius) hits++; }
                    bool followed = AlliesNear(6.5f) > 0 || aim.HpPct < 0.4f || Killable(aim);
                    if (hits > 0 && hits >= MinHits(ult, ref wait, true) && (!Smart || followed)) { go = true; pt = u.pos + dir * ab.range; tgt = aim; }
                    break;
                }
                case AbKind.Global:
                {
                    // anywhere on the map: finish someone low, or hit a whole team mid-fight
                    int seen = 0, fight = 0; bool finish = false;
                    foreach (var e in s.teams[1 - u.team])
                    {
                        if (!e.alive || !e.seen[u.team]) continue;
                        seen++;
                        float dmg = s.SpellBase(u, ab) * ab.power * 100f / (100f + (ab.magic ? e.mr : e.armor));
                        if (dmg >= (e.hp + e.shield) * 0.95f) finish = true;
                        foreach (var a in s.Allies(u)) if (a.alive && a.brain.mode == Mode.Fight && (a.pos - e.pos).sqrMagnitude < 64f) { fight++; break; }
                    }
                    go = finish || (fight >= 3 && seen >= 3) || (!Smart && seen >= 2 && s.Rand < 0.3f);
                    break;
                }
                case AbKind.Stasis:
                    go = u.HpPct < 0.4f && u.recentDamage > u.maxHp * 0.08f && (Smart || s.Rand < 0.5f);
                    break;
                case AbKind.Tumble:
                {
                    Unit close = null; float cd = 99;
                    foreach (var e in near) if (!e.Ranged) { float d = (e.pos - u.pos).magnitude; if (d < cd) { cd = d; close = e; } }
                    if (close == null) break;
                    if (!Smart ? s.Rand < 0.3f : cd < 2.4f) { go = true; pt = close.pos; }
                    break;
                }
            }

            if (!go) return;
            if (tgt == null && (ab.kind == AbKind.Dash || ab.kind == AbKind.Blink || ab.kind == AbKind.Execute || ab.kind == AbKind.Chain
                || (ab.kind == AbKind.Heal && !ab.global) || (ab.kind == AbKind.Shield && ab.radius <= 0 && !ab.global))) return;
            if (tgt != null && ab.kind != AbKind.Shot && ab.kind != AbKind.Hook && ab.kind != AbKind.Beam && ab.kind != AbKind.Sweep && ab.kind != AbKind.Cone) pt = tgt.pos;
            wait = 0;
            Abilities.Cast(s, u, ab, ult, tgt, pt);
        }

        int AlliesNear(float r)
        {
            int n = 0;
            foreach (var a in s.Allies(u)) if (a.alive && a != u && (a.pos - u.pos).sqrMagnitude < r * r) n++;
            return n;
        }

        int CountEnemies(Vector2 at, float r)
        {
            int n = 0;
            foreach (var e in near) if ((e.pos - at).sqrMagnitude <= r * r) n++;
            return n;
        }

        Vector2 Predict(Unit e, float t)
        {
            if (e.stun > t) return e.pos;
            return e.pos + e.vel * t * effMech;
        }

        Vector2 Spread(Vector2 p, float scale)
        {
            float err = Mathf.Lerp(1.3f, 0.08f, effMech) * scale;
            return p + new Vector2(s.Range(-err, err), s.Range(-err, err));
        }

        int BestCluster(float range, float radius, float delay, out Vector2 best)
        {
            best = u.pos;
            int bh = 0; float bscore = 0;
            var pts = new List<Vector2>(5);
            foreach (var e in near) if (e.stealth <= 0) pts.Add(Predict(e, delay));
            int n = pts.Count;
            for (int i = 0; i < n; i++)
                for (int j = i; j < n; j++)
                {
                    Vector2 c = (pts[i] + pts[j]) * 0.5f;
                    if ((c - u.pos).magnitude > range) continue;
                    int hits = 0;
                    foreach (var q in pts) if ((q - c).sqrMagnitude <= radius * radius * 0.85f) hits++;
                    float sc = hits - (c - u.pos).magnitude * 0.01f;
                    if (hits > bh || hits == bh && sc > bscore) { bh = hits; bscore = sc; best = c; }
                }
            return bh;
        }

        bool AimShot(AbilityDef ab, bool ult, ref float wait, out Unit tgt, out Vector2 pt)
        {
            tgt = null; pt = u.pos;
            Unit pick = null; float bs = -1;
            foreach (var e in near)
            {
                float d = (e.pos - u.pos).magnitude;
                if (d > ab.range * 0.95f) continue;
                float sc = Champions.Priority(e.champ.role) * (1.4f - e.HpPct) / (1f + d * 0.1f);
                if (e == target) sc *= 1.3f;
                if (ab.kind == AbKind.Hook)
                {
                    if (e.champ.role == Role.Tank) sc *= 0.2f;
                    if (Smart && AlliesNear(6.5f) == 0) sc *= 0.1f;
                    if (Smart && Npc.TowerThreat(s, 1 - u.team, u.pos)) sc *= 2f;   // hook them under our tower
                }
                if (ab.stun > 0 && e.stun > 0.4f && Smart) sc *= 0.2f;
                // minions in the way block a single-target shot
                if (!ab.pierce && Smart && MinionInLine(u.pos, e.pos, ab.width)) sc *= 0.1f;
                if (sc > bs) { bs = sc; pick = e; }
            }
            if (pick == null) return false;
            if (Smart && bs < 0.15f) return false;
            float t = (pick.pos - u.pos).magnitude / (ab.speed * Abilities.ShotPace);
            Vector2 aim = Predict(pick, t);
            Vector2 dir = aim - u.pos;
            Vector2 perp = new Vector2(-dir.y, dir.x).normalized;
            float err = Mathf.Lerp(1.1f, 0.05f, effMech);
            aim += perp * s.Range(-err, err);
            if (ab.pierce && dec > 0.5f)
            {
                int line = 0;
                Vector2 nd = (aim - u.pos).normalized;
                foreach (var e in near)
                {
                    Vector2 rel = e.pos - u.pos; float along = Vector2.Dot(rel, nd);
                    if (along > 0 && along < ab.range && (rel - nd * along).magnitude < ab.width + e.radius) line++;
                }
                if (line < MinHits(ult, ref wait, true)) return false;
            }
            tgt = pick; pt = u.pos + (aim - u.pos).normalized * ab.range;
            return true;
        }

        bool MinionInLine(Vector2 a, Vector2 b, float w)
        {
            Vector2 ab = b - a; float len = ab.magnitude;
            if (len < 0.1f) return false;
            Vector2 n = ab / len;
            foreach (var m in s.minions)
            {
                if (!m.alive || m.team == u.team) continue;
                Vector2 rel = m.pos - a; float along = Vector2.Dot(rel, n);
                if (along > 0.3f && along < len - 0.3f && (rel - n * along).magnitude < w + m.radius) return true;
            }
            return false;
        }

        bool PickHeal(AbilityDef ab, out Unit tgt)
        {
            tgt = null;
            float bs = -1;
            if (ab.global)
            {
                float need = 0; Unit worst = null;
                foreach (var a in s.Allies(u)) if (a.alive) { need += 1f - a.HpPct; if (worst == null || a.HpPct < worst.HpPct) worst = a; }
                tgt = worst;
                return worst != null && (!Smart ? need > 0.6f : need > 1.4f || (worst.HpPct < 0.25f && worst.recentDamage > 0));
            }
            foreach (var a in s.Allies(u))
            {
                if (!a.alive || (a.pos - u.pos).magnitude > ab.range + 0.5f) continue;
                float sc = 1f - a.HpPct + Mathf.Min(0.5f, a.recentDamage / a.maxHp) * dec;
                if (ab.radius > 0)
                {
                    sc = 0;
                    foreach (var b in s.Allies(u)) if (b.alive && (b.pos - a.pos).sqrMagnitude <= ab.radius * ab.radius) sc += 1f - b.HpPct;
                }
                if (sc > bs) { bs = sc; tgt = a; }
            }
            if (tgt == null) return false;
            if (!Smart) return bs > 0.08f;
            if (ab.radius > 0) return bs > 0.9f || tgt.HpPct < 0.3f;
            return tgt.HpPct < 0.55f || (tgt.HpPct < 0.75f && tgt.recentDamage > tgt.maxHp * 0.12f);
        }

        bool PickShield(AbilityDef ab, out Unit tgt)
        {
            tgt = null;
            if (ab.global)
            {
                int hurt = 0; bool danger = false;
                foreach (var a in s.Allies(u))
                {
                    if (!a.alive) continue;
                    if (a.recentDamage > a.maxHp * 0.06f) hurt++;
                    if (a.HpPct < 0.4f && a.recentDamage > 0) danger = true;
                }
                tgt = u;
                return !Smart ? hurt > 0 : hurt >= 3 || (danger && hurt >= 2);
            }
            if (ab.revive > 0 && ab.radius <= 0)
            {
                // cheating death is saved for the ally about to die
                foreach (var a in s.Allies(u))
                {
                    if (!a.alive || (a.pos - u.pos).magnitude > ab.range + 0.5f) continue;
                    if (a.HpPct < (Smart ? 0.3f : 0.5f) && a.recentDamage > a.maxHp * 0.06f && (tgt == null || a.HpPct < tgt.HpPct)) tgt = a;
                }
                return tgt != null;
            }
            if (ab.radius > 0)
            {
                int hurt = 0; bool danger = false;
                foreach (var a in s.Allies(u))
                {
                    if (!a.alive || (a.pos - u.pos).sqrMagnitude > ab.radius * ab.radius) continue;
                    if (a.recentDamage > a.maxHp * 0.06f) hurt++;
                    if (a.HpPct < 0.4f && a.recentDamage > 0) danger = true;
                }
                tgt = u;
                return !Smart ? near.Count > 0 : hurt >= 2 || danger;
            }
            float bs = -1;
            foreach (var a in s.Allies(u))
            {
                if (!a.alive || (a.pos - u.pos).magnitude > ab.range + 0.5f) continue;
                float sc = a.recentDamage / a.maxHp + (1f - a.HpPct) * 0.3f + (Champions.IsCarry(a.champ.role) ? 0.05f : 0);
                if (sc > bs) { bs = sc; tgt = a; }
            }
            if (tgt == null) return false;
            if (!Smart) return near.Count > 0;
            return tgt.recentDamage > tgt.maxHp * 0.08f || (tgt.HpPct < 0.5f && near.Count > 0);
        }
    }
}
