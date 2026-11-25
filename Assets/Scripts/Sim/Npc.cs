using UnityEngine;

namespace ClutchLeague
{
    /// <summary>Minions, jungle monsters and structures: simple, predictable rules the pros can play around.</summary>
    public static class Npc
    {
        /// <summary>
        /// How far a monster walks from its camp (2026-11-25, user: monsters "chase too far past their camp"): the clearing
        /// round a jungle camp (Leash), a bit more in the river pits. It stops at that edge and hits whoever is in range
        /// from there. It only gives up when its target is further than GiveUp (the old 9.5 m / 11 m), then walks home
        /// healing. (Giving up at the walking edge reset camps ~60 times a game and stalled junglers - games ran 5 minutes
        /// longer. Ignoring hits for a while on the way home was tried too: it only cost junglers time, so ReturnTime is 0.)
        /// </summary>
        public const float Leash = 6f, PitLeash = 7.5f, GiveUp = 9.5f, PitGiveUp = 11f;
        public static float ReturnTime = 0f;

        /// <summary>
        /// No free hits on a monster that can't reach you (2026-11-25, user: "not aggro drake then hide while [we keep]
        /// hitting it till death"): standing at its leash edge with nobody in reach, it switches to any champion it can
        /// hit; with none for StuckGiveUp s it gives up, walks home ignoring hits for StuckReturn s and heals on the way.
        /// </summary>
        public const float StuckGiveUp = 2f, StuckReturn = 2.5f;

        /// <summary>A monster whose target is out of reach turns on anyone in reach who hit it within this many seconds.</summary>
        public const float SwitchWindow = 3f;

        /// <summary>
        /// How far off the middle of its lane a minion goes (2026-11-25, user: minions "shouldn't chase into river or
        /// jung"): the lane's own width plus a step. A target further out is only hit if it is in range from there.
        /// </summary>
        public const float MinionLeash = Map.LaneWidth * 0.5f + 1.3f;

        /// <summary>Tests only: 1 = old minion chasing, 2 = old monster leash (9.5 m, target only), 4 = monsters never switch, 8 = champions ignore monsters on them, 16 = no give-up at the leash edge.</summary>
        public static int TestOld, ResetTarget, Stuck;   // tests

        static void Status(Unit u, float dt)
        {
            u.recentDamage *= Mathf.Exp(-dt / 1.5f);
            if (u.stun > 0) u.stun -= dt;
            if (u.slowT > 0) u.slowT -= dt;
            if (u.aggroT > 0) u.aggroT -= dt;
            u.atkCd -= dt;
        }

        // ================================================================ MINIONS
        /// <summary>
        /// Walk the lane; fight the nearest enemy minion, then champions who come close, then structures.
        /// Hitting an enemy champion near minions makes them turn on you (MatchSim.CallForHelp).
        /// </summary>
        public static void TickMinion(MatchSim s, Unit m)
        {
            float dt = MatchSim.Dt;
            Status(m, dt);
            if (m.stun > 0) return;
            m.npcThink -= dt;
            var t = m.npcTarget;
            if (t != null && (!t.alive || s.Invulnerable(t) || (t.pos - m.pos).sqrMagnitude > 49f || (t.IsChamp && m.aggroT <= 0 && m.npcThink <= 0) || !Reachable(m, t))) t = m.npcTarget = null;
            if (m.npcThink <= 0)
            {
                m.npcThink = 0.35f;
                if (t == null || !t.IsChamp || m.aggroT <= 0) t = m.npcTarget = PickMinionTarget(s, m);
            }
            if (t != null)
            {
                if (s.InRange(m, t)) { if (m.atkCd <= 0) s.Attack(m, t); m.vel = Vector2.zero; return; }
                // chase only inside the lane: the closest point of the lane band to the target
                Vector2 goal = InLane(m, t.pos, out bool clamped);
                if (clamped && (goal - m.pos).sqrMagnitude < 0.25f) { m.npcTarget = null; m.npcThink = 0; }   // as close as it may go and still out of range
                else { s.MoveToward(m, goal, clamped ? 0.1f : m.range * 0.8f); return; }
            }
            // knocked or pulled off the lane: back to it first, then walk on
            Map.Progress(m.lane, m.team, m.pos, out float off);
            if (off > MinionLeash && (TestOld & 1) == 0) { s.MoveToward(m, InLane(m, m.pos, out _, MinionLeash * 0.5f), 0.1f); return; }
            // walk the lane toward the enemy core
            var pts = Map.Lane[m.lane];
            int n = pts.Length;
            Vector2 next = m.wp < n ? pts[m.team == 0 ? m.wp : n - 1 - m.wp] : Map.Core(1 - m.team);
            if ((next - m.pos).sqrMagnitude < 1.5f && m.wp < n) m.wp++;
            s.MoveToward(m, next);
        }

        /// <summary>The point of this minion's lane band (MinionLeash either side of the middle) closest to p.</summary>
        static Vector2 InLane(Unit m, Vector2 p, out bool clamped, float band = MinionLeash)
        {
            float d = Map.Progress(m.lane, m.team, p, out float off);
            clamped = off > band && (TestOld & 1) == 0;
            if (!clamped) return p;
            Vector2 mid = Map.Along(m.lane, m.team, d);
            return mid + (p - mid).normalized * band;
        }

        /// <summary>Can this minion hit `t` without leaving its lane band?</summary>
        static bool Reachable(Unit m, Unit t)
        {
            if ((TestOld & 1) != 0) return true;
            Map.Progress(m.lane, m.team, t.pos, out float off);
            return off <= MinionLeash + m.range + t.radius;
        }

        static Unit PickMinionTarget(MatchSim s, Unit m)
        {
            Unit best = null; float bd = 5.5f * 5.5f;
            foreach (var o in s.minions)
            {
                if (!o.alive || o.team == m.team || !Reachable(m, o)) continue;
                float d = (o.pos - m.pos).sqrMagnitude;
                if (d < bd) { bd = d; best = o; }
            }
            if (best != null) return best;
            bd = 3.2f * 3.2f;
            foreach (var c in s.teams[1 - m.team])
            {
                if (!c.alive || c.stealth > 0 || !c.seen[m.team] || !Reachable(m, c)) continue;
                float d = (c.pos - m.pos).sqrMagnitude;
                if (d < bd) { bd = d; best = c; }
            }
            if (best != null) return best;
            bd = 7.5f * 7.5f;
            foreach (var st in s.structures)
            {
                if (!st.alive || st.team == m.team || s.Invulnerable(st)) continue;
                float d = (st.pos - m.pos).sqrMagnitude;
                if (d < bd) { bd = d; best = st; }
            }
            return best;
        }

        // ================================================================ MONSTERS
        /// <summary>Sit at home; fight whoever attacks; give up and walk home (healing) if pulled too far.</summary>
        public static void TickMonster(MatchSim s, Unit u)
        {
            float dt = MatchSim.Dt;
            Status(u, dt);
            if (u.stun > 0) return;
            var t = u.npcTarget;
            float leash = u.camp.def.side == 2 ? PitLeash : Leash;
            if ((TestOld & 2) != 0)
            {
                leash = u.camp.def.side == 2 ? 11f : 9.5f;
                if (t != null && (!t.alive || (t.pos - u.home).magnitude > leash || t.team > 1)) { if (t.alive && t.team <= 1) ResetTarget++; t = u.npcTarget = null; }
                if (t == null) { u.hp = Mathf.Min(u.maxHp, u.hp + u.maxHp * ((u.pos - u.home).sqrMagnitude > 0.2f ? 0.2f : 0.08f) * dt); s.MoveToward(u, u.home, 0.1f); return; }
                if (s.InRange(u, t)) { if (u.atkCd <= 0) s.Attack(u, t); u.vel = Vector2.zero; } else s.MoveToward(u, t.pos, u.range * 0.8f);
                return;
            }
            if (u.npcThink > 0) { u.npcThink -= dt; t = u.npcTarget = null; }   // walking home after a leash: hits don't pull it back out
            else if (t != null && (!t.alive || t.team > 1 || (t.pos - u.home).magnitude > (u.camp.def.side == 2 ? PitGiveUp : GiveUp)))
            {
                if (t.alive && t.team <= 1) ResetTarget++;
                t = u.npcTarget = null;
                u.npcThink = ReturnTime;
            }
            if (t == null)
            {
                float heal = (u.pos - u.home).sqrMagnitude > 0.2f ? 0.2f : 0.08f;
                u.hp = Mathf.Min(u.maxHp, u.hp + u.maxHp * heal * dt);
                s.MoveToward(u, u.home, 0.1f);
                return;
            }
            if (s.InRange(u, t)) { u.stuckT = 0; if (u.atkCd <= 0) s.Attack(u, t); u.vel = Vector2.zero; return; }
            // its target backed off: turn on whoever is hitting it from in reach instead of chasing the one who ran
            // (2026-11-25, user: champions pulled the drake, "hid" a few metres away and it kept hitting them till death)
            if ((TestOld & 4) == 0)
            {
                Unit hitter = null; float hd = float.MaxValue;
                foreach (var team in s.teams)
                    foreach (var c in team)
                    {
                        if (!c.alive || c == t || s.time - u.hitBy[c.cid] > SwitchWindow || !s.InRange(u, c)) continue;
                        float d = (c.pos - u.pos).sqrMagnitude;
                        if (d < hd) { hd = d; hitter = c; }
                    }
                if (hitter != null) { u.npcTarget = hitter; u.stuckT = 0; if (u.atkCd <= 0) s.Attack(u, hitter); u.vel = Vector2.zero; return; }
            }
            // follow, but never past the leash
            Vector2 goal = t.pos;
            if ((goal - u.home).sqrMagnitude > leash * leash && (TestOld & 16) != 0) goal = u.home + (goal - u.home).normalized * leash;
            else if ((goal - u.home).sqrMagnitude > leash * leash)
            {
                goal = u.home + (goal - u.home).normalized * leash;
                // out of its reach: anyone it can reach instead, else it gives up before it's whittled down for free
                Unit alt = null; float ad = float.MaxValue;
                foreach (var team in s.teams)
                    foreach (var c in team)
                    {
                        if (!c.alive || c.stealth > 0) continue;
                        float r = leash + u.range + c.radius;
                        if ((c.pos - u.home).sqrMagnitude > r * r) continue;
                        float d = (c.pos - u.pos).sqrMagnitude;
                        if (d < ad) { ad = d; alt = c; }
                    }
                if (alt != null) { u.npcTarget = alt; u.stuckT = 0; s.MoveToward(u, alt.pos, u.range * 0.8f); return; }
                if ((u.pos - goal).sqrMagnitude < 1f)
                {
                    u.stuckT += dt;
                    if (u.stuckT >= StuckGiveUp)
                    {
                        Stuck++;
                        u.npcTarget = null; u.stuckT = 0; u.npcThink = StuckReturn;
                        s.MoveToward(u, u.home, 0.1f);
                        return;
                    }
                }
            }
            else u.stuckT = 0;
            s.MoveToward(u, goal, u.range * 0.8f);
        }

        // ================================================================ STRUCTURES
        /// <summary>Shoot minions first. A champion who hits an allied champion in range (or is alone) gets shot instead.</summary>
        public static void TickStructure(MatchSim s, Unit st)
        {
            float dt = MatchSim.Dt;
            if (st.aggroT > 0) st.aggroT -= dt;
            st.atkCd -= dt;
            st.recentDamage *= Mathf.Exp(-dt / 1.5f);
            var t = st.npcTarget;
            float r = st.range + 0.4f;
            bool valid = t != null && t.alive && t.team != st.team && t.team < 2 && (t.pos - st.pos).sqrMagnitude <= r * r && t.stealth <= 0;
            if (!valid) t = null;
            // provoked: keep shooting that champion; otherwise prefer minions
            if (t != null && t.IsChamp && st.aggroT <= 0 && AnyMinionInRange(s, st)) t = null;
            // a fight under the tower with no wave to shoot: it defends its own champions (with a wave, champions who
            // hit its side are picked up by CallForHelp)
            if ((t == null || !t.IsChamp) && !AnyMinionInRange(s, st))
            {
                bool friendIn = false;
                foreach (var a in s.teams[st.team]) if (a.alive && (a.pos - st.pos).sqrMagnitude <= r * r) { friendIn = true; break; }
                if (friendIn)
                {
                    float bc = r * r; Unit champ = null;
                    foreach (var c in s.teams[1 - st.team])
                    {
                        if (!c.alive || c.stealth > 0 || !c.seen[st.team]) continue;
                        float d = (c.pos - st.pos).sqrMagnitude;
                        if (d < bc) { bc = d; champ = c; }
                    }
                    if (champ != null) t = champ;
                }
            }
            if (t == null)
            {
                float bd = r * r;
                foreach (var m in s.minions)
                {
                    if (!m.alive || m.team == st.team) continue;
                    float d = (m.pos - st.pos).sqrMagnitude;
                    if (d < bd) { bd = d; t = m; }
                }
                if (t == null)
                    foreach (var c in s.teams[1 - st.team])
                    {
                        if (!c.alive || c.stealth > 0 || !c.seen[st.team]) continue;
                        float d = (c.pos - st.pos).sqrMagnitude;
                        if (d < bd) { bd = d; t = c; }
                    }
            }
            st.npcTarget = t;
            if (t != null && st.atkCd <= 0) s.Attack(st, t);
        }

        static bool AnyMinionInRange(MatchSim s, Unit st)
        {
            float r = st.range + 0.4f;
            foreach (var m in s.minions) if (m.alive && m.team != st.team && (m.pos - st.pos).sqrMagnitude <= r * r) return true;
            return false;
        }

        /// <summary>Would standing here get me shot by an enemy structure (one that isn't busy with my minions)?</summary>
        public static bool TowerThreat(MatchSim s, int team, Vector2 p, float margin = 0.6f)
        {
            foreach (var st in s.structures)
            {
                if (!st.alive || st.team == team) continue;
                float r = st.range + margin;
                if ((st.pos - p).sqrMagnitude > r * r) continue;
                // safe while it is shooting our minions and there are enough of them to soak shots
                if (st.npcTarget != null && st.npcTarget.kind == Kind.Minion && st.npcTarget.team == team && MinionCount(s, team, st.pos, st.range) >= 2) continue;
                return true;
            }
            return false;
        }

        public static int MinionCount(MatchSim s, int team, Vector2 at, float r)
        {
            int n = 0;
            foreach (var m in s.minions) if (m.alive && m.team == team && (m.pos - at).sqrMagnitude < r * r) n++;
            return n;
        }

        public static Unit TowerAt(MatchSim s, int team, Vector2 p, float margin = 0.5f)
        {
            foreach (var st in s.structures)
            {
                if (!st.alive || st.team != team) continue;
                float r = st.range + margin;
                if ((st.pos - p).sqrMagnitude <= r * r) return st;
            }
            return null;
        }
    }
}
