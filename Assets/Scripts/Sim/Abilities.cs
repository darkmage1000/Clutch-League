using UnityEngine;

namespace ClutchLeague
{
    /// <summary>Status pops for the view (Ev.Status, u1).</summary>
    public enum StatusFx { MarkPop, Revive, Cleanse, Reset, Root, Silence, Fear, Charm, Burn, Mark, Stasis }

    /// <summary>
    /// What each ability kind does when it goes off. Choosing WHEN and WHERE is the brain's job (FighterAI).
    /// Every way an ability can hit an enemy goes through Hit(), which applies the ability's extra effects (crowd
    /// control, knockback, burns, marks, drain...), so any kind can carry any effect.
    /// </summary>
    public static class Abilities
    {
        public const float DashSpeed = 12f;
        public const float ShotPace = 0.65f;     // skillshots fly at 65% of their listed speed
        public const float ZonePace = 1.25f;     // area spells warn 25% longer
        public const float LingerTick = 0.22f;   // a lingering field burns for this x power every 0.5 s
        public const float ChainFalloff = 0.8f;  // each jump of a chain hits for 80% of the last
        public const float ChainJump = 4.5f;
        public const float ChargeGap = 1.2f;     // seconds between recasts of a charged ability

        /// <summary>Test counters: how often each twist went off (AiTest.Twists). Thread-safe; the game never reads them.</summary>
        public static readonly string[] TwistNames = { "echo", "reap", "grapple", "chainGrow", "splash", "regen", "refund", "trail", "blockShots", "rewind", "empowerAllies", "puddle", "farBonus", "onHitSlow", "endBurst" };
        public static int[] Twists = new int[15];
        public static void Count(int k) => System.Threading.Interlocked.Increment(ref Twists[k]);

        public static void Cast(MatchSim s, Unit u, AbilityDef ab, bool ult, Unit target, Vector2 point)
        {
            int slot = ult ? 2 : ab == u.champ.skill2 ? 1 : 0;
            float cd = ab.cd * (1f - u.cdr);
            // charges: a few quick recasts, then the full cooldown
            if (ab.charges > 0 && u.charge[slot] < ab.charges) { u.charge[slot]++; cd = ChargeGap; }
            else u.charge[slot] = 0;
            if (ult) u.ultCd = cd; else if (slot == 1) u.skill2Cd = cd; else u.skillCd = cd;
            u.castFlash = 0.35f;
            u.lastAb = ab; u.lastAbT = s.time;
            if (u.bush >= 0) u.revealT = 1.5f;
            s.Emit(new SimEvent { type = Ev.Cast, a = u.pos, b = point, x = u, y = target, u1 = u.cid, v = ult ? 1 : 0, col = u.champ.color, ab = ab });
            // going in (dash, leap, blink, hook onto a champion) commits you to the fight for a few seconds
            if (u.brain != null && (ab.kind == AbKind.Dash || ab.kind == AbKind.Leap || ab.kind == AbKind.Blink || ab.kind == AbKind.Hook || ab.kind == AbKind.Sweep)
                && (target == null || target.IsChamp)) u.brain.Commit(3f);
            if (ab.rewind > 0) { u.rewindPos = u.pos; u.rewindT = ab.rewind; }
            if (ab.blockShots > 0)
                s.zones.Add(new ZoneFx { owner = u, team = u.team, pos = u.pos, radius = Mathf.Max(3f, ab.radius), ab = ab, born = s.time, blocker = true, lingerT = ab.blockShots, tickT = 0f });

            switch (ab.kind)
            {
                case AbKind.Dash:
                {
                    Vector2 d = target.pos - u.pos;
                    float dist = d.magnitude;
                    Vector2 to = dist > 0.01f ? target.pos - d / dist * (u.radius + target.radius) : u.pos;
                    s.StartDash(u, to, DashSpeed, ab, target);
                    break;
                }
                case AbKind.Leap:
                    s.StartDash(u, point, DashSpeed * 0.8f, ab, null);
                    break;
                case AbKind.Sweep:
                {
                    Vector2 dir = point - u.pos;
                    if (dir.sqrMagnitude < 1e-4f) dir = u.facing;
                    s.StartDash(u, Map.Clamp(u.pos + dir.normalized * ab.range), DashSpeed * 1.1f, ab, null);
                    break;
                }
                case AbKind.Tumble:
                {
                    Vector2 away = (u.pos - point);
                    if (away.sqrMagnitude < 0.01f) away = u.team == 0 ? Vector2.left : Vector2.right;
                    Vector2 to = Map.Clamp(u.pos + away.normalized * ab.range);
                    s.StartDash(u, to, DashSpeed, ab, null);
                    break;
                }
                case AbKind.Blink:
                {
                    Vector2 behind = target.pos + (target.pos - u.pos).normalized * 0.9f;
                    s.Emit(new SimEvent { type = Ev.Blink, a = u.pos, b = behind, x = u });
                    u.pos = Map.Clamp(behind);
                    u.facing = (target.pos - u.pos).normalized;
                    Hit(s, u, target, ab, s.SpellBase(u, ab) * ab.power, u.pos);
                    u.stealth = ab.stealth;
                    u.atkCd = 0;
                    break;
                }
                case AbKind.Execute:
                {
                    float missing = 1f - target.HpPct;
                    Hit(s, u, target, ab, s.SpellBase(u, ab) * ab.power * (1f + 1.5f * missing), u.pos);
                    s.Emit(new SimEvent { type = Ev.Attack, a = u.pos, b = target.pos, x = u, y = target, crit = true });
                    break;
                }
                case AbKind.Nova:
                    Nova(s, u, ab, u.pos);
                    break;
                case AbKind.Shot:
                case AbKind.Hook:
                {
                    Vector2 dir = point - u.pos;
                    if (dir.sqrMagnitude < 1e-4f) dir = u.facing;
                    s.shots.Add(new Projectile
                    {
                        owner = u, team = u.team, pos = u.pos, dir = dir.normalized, speed = ab.speed * ShotPace, left = ab.range,
                        width = ab.width, dmg = s.SpellBase(u, ab) * ab.power, ab = ab, hook = ab.kind == AbKind.Hook, born = s.time,
                    });
                    u.facing = dir.normalized;
                    break;
                }
                case AbKind.Zone:
                {
                    float delay = ab.trap > 0 ? ab.trap : ab.delay * ZonePace;
                    s.zones.Add(new ZoneFx { owner = u, team = u.team, pos = point, radius = ab.radius, timer = delay, delay = delay, ab = ab, born = s.time, trap = ab.trap > 0 });
                    s.Emit(new SimEvent { type = Ev.Zone, a = point, b = u.pos, r = ab.radius, v = delay, x = u, col = u.champ.color, ab = ab, crit = ab.trap > 0 });
                    break;
                }
                case AbKind.Cone:
                {
                    Vector2 dir = point - u.pos;
                    if (dir.sqrMagnitude < 1e-4f) dir = u.facing;
                    dir.Normalize();
                    u.facing = dir;
                    SelfAfter(s, u, ab, ConeHit(s, u, ab, u.pos, dir, 1f, false));
                    QueueEcho(s, u, ab, u.pos, dir);
                    break;
                }
                case AbKind.Beam:
                {
                    Vector2 dir = point - u.pos;
                    if (dir.sqrMagnitude < 1e-4f) dir = u.facing;
                    dir.Normalize();
                    u.facing = dir;
                    SelfAfter(s, u, ab, BeamHit(s, u, ab, u.pos, dir, 1f, false));
                    QueueEcho(s, u, ab, u.pos, dir);
                    break;
                }
                case AbKind.Chain:
                {
                    var hit = new System.Collections.Generic.HashSet<Unit>();
                    Unit cur = target; Vector2 from = u.pos;
                    float dmg = s.SpellBase(u, ab) * ab.power, dealt = 0;
                    for (int j = 0; j <= ab.chains && cur != null; j++)
                    {
                        s.Emit(new SimEvent { type = Ev.Chain, a = from, b = cur.pos, x = u, y = cur, ab = ab, v = j });
                        dealt += Hit(s, u, cur, ab, dmg, from);
                        hit.Add(cur);
                        from = cur.pos; dmg *= ab.chainGrow > 0 ? 1f + ab.chainGrow : ChainFalloff;
                        if (ab.chainGrow > 0 && j > 0) Count(3);
                        // jump to the nearest enemy close by (champions first)
                        Unit next = null; float bd = ChainJump * ChainJump;
                        foreach (var e in s.Hostiles(u))
                        {
                            if (!e.alive || hit.Contains(e) || e.IsStructure) continue;
                            float d2 = (e.pos - from).sqrMagnitude * (e.IsChamp ? 0.5f : 1f);
                            if (d2 < bd) { bd = d2; next = e; }
                        }
                        cur = next;
                    }
                    SelfAfter(s, u, ab, dealt);
                    break;
                }
                case AbKind.Global:
                {
                    float dealt = 0;
                    foreach (var e in s.teams[1 - u.team])
                        if (e.alive && e.seen[u.team] && e.stasisT <= 0)
                        {
                            s.Emit(new SimEvent { type = Ev.Beam, a = e.pos + Vector2.up * 6f, b = e.pos, r = 0.6f, x = u, ab = ab, crit = true });
                            dealt += Hit(s, u, e, ab, s.SpellBase(u, ab) * ab.power, e.pos + Vector2.up);
                        }
                    SelfAfter(s, u, ab, dealt);
                    break;
                }
                case AbKind.Stasis:
                    u.stasisAb = ab;
                    u.stasisT = ab.duration;
                    u.vel = Vector2.zero;
                    if (ab.selfHeal > 0) s.Heal(u, u, u.maxHp * ab.selfHeal, ab);
                    if (ab.cleanse) s.Cleanse(u);
                    if (ab.speedUp > 0) { u.hasteT = ab.duration + 2f; u.hasteMove = ab.speedUp; }
                    s.Emit(new SimEvent { type = Ev.Status, a = u.pos, x = u, y = u, u1 = (int)StatusFx.Stasis, v = ab.duration, ab = ab });
                    break;
                case AbKind.Heal:
                    if (ab.global)
                    {
                        foreach (var a in s.Allies(u)) if (a.alive) { s.Heal(u, a, s.HealBase(u) * ab.power, ab); Support(s, u, a, ab); }
                    }
                    else if (ab.radius > 0)
                    {
                        foreach (var a in s.Allies(u))
                            if (a.alive && (a.pos - target.pos).sqrMagnitude <= ab.radius * ab.radius) { s.Heal(u, a, s.HealBase(u) * ab.power, ab); Support(s, u, a, ab); }
                        s.Emit(new SimEvent { type = Ev.Nova, a = target.pos, r = ab.radius, x = u, col = new Color(0.6f, 1f, 0.6f), ab = ab });
                    }
                    else { s.Heal(u, target, s.HealBase(u) * ab.power, ab); Support(s, u, target, ab); }
                    break;
                case AbKind.Shield:
                    if (ab.global)
                    {
                        foreach (var a in s.Allies(u)) if (a.alive) { if (ab.power > 0) s.GiveShield(u, a, s.HealBase(u) * ab.power, ab.duration, ab); Support(s, u, a, ab); }
                    }
                    else if (ab.radius > 0)
                    {
                        foreach (var a in s.Allies(u))
                            if (a.alive && (a.pos - u.pos).sqrMagnitude <= ab.radius * ab.radius) { if (ab.power > 0) s.GiveShield(u, a, s.HealBase(u) * ab.power, ab.duration, ab); Support(s, u, a, ab); }
                        s.Emit(new SimEvent { type = Ev.Nova, a = u.pos, r = ab.radius, x = u, col = new Color(0.7f, 0.85f, 1f), ab = ab });
                    }
                    else { if (ab.power > 0) s.GiveShield(u, target, s.HealBase(u) * ab.power, ab.duration, ab); Support(s, u, target, ab); }
                    break;
                case AbKind.Buff:
                    u.buffSlow = ab.onHitSlow;
                    u.buffT = ab.duration;
                    u.buffAS = ab.value;
                    u.buffLS = ab.selfHeal;
                    u.buffDR = ab.selfDR;
                    Support(s, u, u, ab);
                    if (ab.revive > 0) s.Emit(new SimEvent { type = Ev.Status, a = u.pos, x = u, y = u, u1 = (int)StatusFx.Revive, v = 1 });
                    break;
                case AbKind.Haste:
                    foreach (var a in s.Allies(u))
                        if (a.alive && (a.pos - u.pos).sqrMagnitude <= ab.radius * ab.radius)
                        {
                            a.hasteT = ab.duration; a.hasteMove = ab.value; a.hasteAS = ab.power;
                            if (ab.cleanse) s.Cleanse(a);
                            if (ab.selfDR > 0) { a.buffT = Mathf.Max(a.buffT, ab.duration); a.buffDR = Mathf.Max(a.buffDR, ab.selfDR); }
                            if (ab.empowerAllies > 0) { a.empower = Mathf.Max(a.empower, ab.empowerAllies); Count(10); }
                            if (ab.regen > 0) Regen(s, u, a, ab);
                        }
                    s.Emit(new SimEvent { type = Ev.Nova, a = u.pos, r = ab.radius, x = u, col = new Color(0.6f, 1f, 1f), ab = ab });
                    break;
            }
        }

        /// <summary>The supportive extras of a heal / shield / buff on one ally: cleanse, cheat death, speed.</summary>
        static void Support(MatchSim s, Unit u, Unit a, AbilityDef ab)
        {
            if (a == null || !a.alive) return;
            if (ab.cleanse) s.Cleanse(a);
            if (ab.revive > 0) { a.reviveT = Mathf.Max(a.reviveT, ab.revive); s.Emit(new SimEvent { type = Ev.Status, a = a.pos, x = u, y = a, u1 = (int)StatusFx.Revive, v = 1 }); }
            if (ab.speedUp > 0) { a.hasteT = Mathf.Max(a.hasteT, ab.duration); a.hasteMove = Mathf.Max(a.hasteMove, ab.speedUp); }
            if (ab.regen > 0) Regen(s, u, a, ab);
            if (ab.splash > 0) { Area(s, u, ab, a.pos, 2.5f, ab.splash, false); Count(4); }
        }

        /// <summary>Healing over 3 s (AbilityDef.regen); a new one replaces a weaker one.</summary>
        static void Regen(MatchSim s, Unit u, Unit a, AbilityDef ab)
        {
            Count(5);
            float rate = s.HealBase(u) * ab.regen / 3f;
            if (a.regenT <= 0 || rate >= a.regenRate) { a.regenRate = rate; a.regenBy = u; }
            a.regenT = 3f; if (a.regenTick <= 0) a.regenTick = 0.5f;
        }

        /// <summary>
        /// Everyone hostile within `r` of `at` takes `power` x the caster's spell base with the ability's effects
        /// (`weak`: without hard crowd control). Novas, leap landings, heal / shield splashes, stasis bursts, echoes.
        /// </summary>
        public static float Area(MatchSim s, Unit u, AbilityDef ab, Vector2 at, float r, float power, bool weak)
        {
            float dealt = 0;
            foreach (var e in s.Hostiles(u))
            {
                if (!e.alive || (e.pos - at).sqrMagnitude > (r + e.radius) * (r + e.radius)) continue;
                dealt += Hit(s, u, e, ab, s.SpellBase(u, ab) * power, at, weak);
            }
            s.Emit(new SimEvent { type = Ev.Nova, a = at, r = r, x = u, col = u.champ.color, ab = ab });
            return dealt;
        }

        static float ConeHit(MatchSim s, Unit u, AbilityDef ab, Vector2 from, Vector2 dir, float mul, bool weak)
        {
            float cos = Mathf.Cos(ab.arc * Mathf.Deg2Rad), dealt = 0;
            foreach (var e in s.Hostiles(u))
            {
                if (!e.alive) continue;
                Vector2 rel = e.pos - from; float d = rel.magnitude;
                if (d > ab.radius + e.radius || (d > 0.3f && Vector2.Dot(rel / d, dir) < cos)) continue;
                dealt += Hit(s, u, e, ab, s.SpellBase(u, ab) * ab.power * mul * Far(ab, d, ab.radius), from, weak);
            }
            s.Emit(new SimEvent { type = Ev.Cone, a = from, b = from + dir * ab.radius, r = ab.radius, v = ab.arc, x = u, ab = ab });
            return dealt;
        }

        static float BeamHit(MatchSim s, Unit u, AbilityDef ab, Vector2 from, Vector2 dir, float mul, bool weak)
        {
            float dealt = 0;
            foreach (var e in s.Hostiles(u))
            {
                if (!e.alive) continue;
                Vector2 rel = e.pos - from; float along = Vector2.Dot(rel, dir);
                if (along < 0 || along > ab.range || (rel - dir * along).magnitude > ab.width + e.radius) continue;
                dealt += Hit(s, u, e, ab, s.SpellBase(u, ab) * ab.power * mul * Far(ab, along, ab.range), from, weak);
            }
            s.Emit(new SimEvent { type = Ev.Beam, a = from, b = from + dir * ab.range, r = ab.width, x = u, ab = ab });
            return dealt;
        }

        /// <summary>Damage x for distance (AbilityDef.farBonus): more at the far end, or up close when negative.</summary>
        public static float Far(AbilityDef ab, float dist, float range)
        {
            if (ab.farBonus == 0) return 1f;
            Count(12);
            float k = Mathf.Clamp01(dist / Mathf.Max(0.5f, range));
            return 1f + (ab.farBonus > 0 ? ab.farBonus * k : -ab.farBonus * (1f - k));
        }

        static void QueueEcho(MatchSim s, Unit u, AbilityDef ab, Vector2 at, Vector2 dir)
        {
            if (ab.echo > 0) s.echoes.Add(new Echo { owner = u, ab = ab, at = at, dir = dir, due = s.time + ab.echo });
        }

        /// <summary>The second go of an echoing area: half strength, no hard crowd control.</summary>
        public static void RunEcho(MatchSim s, Echo ec)
        {
            var u = ec.owner; var ab = ec.ab;
            if (u == null || !u.alive) return;
            Count(0);
            switch (ab.kind)
            {
                case AbKind.Zone: Detonate(s, new ZoneFx { owner = u, team = u.team, pos = ec.at, radius = ab.radius, ab = ab, born = s.time, mul = 0.5f, weak = true }); break;
                case AbKind.Cone: ConeHit(s, u, ab, ec.at, ec.dir, 0.5f, true); break;
                case AbKind.Beam: BeamHit(s, u, ab, ec.at, ec.dir, 0.5f, true); break;
                default: Area(s, u, ab, ec.at, ab.radius, ab.power * 0.5f, true); break;
            }
        }

        /// <summary>A field left on the ground (trails, puddles): ticks like a lingering zone at half strength.</summary>
        static void Field(MatchSim s, Unit u, AbilityDef ab, Vector2 at, float r, float time)
        {
            s.zones.Add(new ZoneFx { owner = u, team = u.team, pos = at, radius = r, ab = ab, born = s.time, lingerT = time, tickT = 0.5f, mul = 0.5f, weak = true });
        }

        /// <summary>After a damaging ability: drain, self toughness, stealth.</summary>
        static void SelfAfter(MatchSim s, Unit u, AbilityDef ab, float dealt)
        {
            if (ab.selfHeal > 0 && dealt > 0) s.Heal(u, u, dealt * ab.selfHeal);
            if (ab.selfDR > 0) { u.buffT = Mathf.Max(u.buffT, ab.duration); u.buffDR = ab.selfDR; }
            if (ab.stealth > 0) u.stealth = ab.stealth;
            if (ab.speedUp > 0) { u.hasteT = Mathf.Max(u.hasteT, Mathf.Max(2f, ab.duration)); u.hasteMove = Mathf.Max(u.hasteMove, ab.speedUp); }
        }

        /// <summary>
        /// One ability hitting one enemy: the damage, then every effect it carries. `from` = where it came from
        /// (knockbacks push away from it, pulls drag toward it). Returns the damage dealt.
        /// </summary>
        public static float Hit(MatchSim s, Unit u, Unit e, AbilityDef ab, float raw, Vector2 from, bool weak = false)
        {
            if (!e.alive) return 0;
            if (ab.reap > 0 && raw > 0) { raw *= 1f + ab.reap * (1f - e.HpPct); if (e.HpPct < 0.9f) Count(1); }
            if (ab.refund > 0 && raw > 0 && e.IsChamp && u.IsChamp && !weak) { u.Refund(ab, ab.refund * ab.cd); Count(6); }
            float before = e.hp + e.shield;
            if (raw > 0) s.Damage(u, e, raw, ab);
            float dealt = Mathf.Max(0, before - Mathf.Max(0, e.hp) - e.shield);
            if (ab.drain > 0 && dealt > 0) s.Heal(u, u, dealt * ab.drain);
            if (!e.alive || e.IsStructure) return dealt;
            bool champ = e.IsChamp;
            bool epic = e.kind == Kind.Monster && e.camp != null && e.camp.def.side == 2;
            if (weak)
            {
                // echoes, trails, puddles: the slow and the burn, not the stun again
                s.Slow(e, ab.slow, Mathf.Min(ab.slowDur, 1.2f));
                if (ab.root > 0 && !epic && e.rootT < 0.3f) e.rootT = 0.5f;
                return dealt;
            }
            if (ab.taunt) { e.tauntBy = u; e.tauntT = ab.stun; u.ccTime += ab.stun; }
            else s.Stun(u, e, ab.stun);
            s.Slow(e, ab.slow, ab.slowDur);
            if (ab.knock != 0 && !epic) Knock(s, u, e, from, ab.knock);
            if (ab.root > 0 && !epic) { e.rootT = Mathf.Max(e.rootT, ab.root); if (champ) { u.ccTime += ab.root * 0.6f; Pop(s, u, e, StatusFx.Root, ab.root); } }
            if (ab.silence > 0 && champ) { e.silenceT = Mathf.Max(e.silenceT, ab.silence); u.ccTime += ab.silence * 0.5f; Pop(s, u, e, StatusFx.Silence, ab.silence); }
            if (ab.fear > 0 && champ) { e.fearT = Mathf.Max(e.fearT, ab.fear); e.charmT = 0; e.forceBy = u; e.dashT = 0; e.recallT = 0; u.ccTime += ab.fear; Pop(s, u, e, StatusFx.Fear, ab.fear); }
            if (ab.charm > 0 && champ) { e.charmT = Mathf.Max(e.charmT, ab.charm); e.fearT = 0; e.forceBy = u; e.dashT = 0; e.recallT = 0; u.ccTime += ab.charm; Pop(s, u, e, StatusFx.Charm, ab.charm); }
            if (ab.burn > 0 && raw > 0 && champ)
            {
                float dps = raw * ab.burn / Mathf.Max(0.5f, ab.burnTime);
                if (e.burnT <= 0 || dps >= e.burnDps) { e.burnDps = dps; e.burnBy = u; }
                e.burnT = Mathf.Max(e.burnT, ab.burnTime);
                if (e.burnTick <= 0) e.burnTick = 0.5f;
                Pop(s, u, e, StatusFx.Burn, ab.burnTime);
            }
            if (ab.vuln > 0) { e.vulnT = ab.debuffTime; e.vulnAmt = Mathf.Max(e.vulnAmt, ab.vuln); }
            if (ab.shred > 0) { e.shredT = ab.debuffTime; e.shredAmt = Mathf.Max(e.shredAmt, ab.shred); }
            if (ab.mark > 0 && champ) { e.markT = ab.debuffTime; e.markBy = u; e.markAmt = s.SpellBase(u, ab) * ab.mark; Pop(s, u, e, StatusFx.Mark, ab.debuffTime); }
            return dealt;
        }

        static void Pop(MatchSim s, Unit u, Unit e, StatusFx fx, float t) =>
            s.Emit(new SimEvent { type = Ev.Status, a = e.pos, x = u, y = e, u1 = (int)fx, v = t });

        /// <summary>Pushes a unit away from `from` (or pulls it in for a negative distance), stopping at walls.</summary>
        public static void Knock(MatchSim s, Unit u, Unit e, Vector2 from, float dist)
        {
            Vector2 d = e.pos - from;
            if (d.sqrMagnitude < 1e-4f) d = u.facing;
            Vector2 n = d.normalized;
            float go = dist;
            if (dist < 0) go = -Mathf.Min(-dist, Mathf.Max(0, d.magnitude - (u.radius + e.radius + 0.2f)));   // a pull stops in front of the puller
            Vector2 start = e.pos, to = e.pos;
            int steps = Mathf.CeilToInt(Mathf.Abs(go) / 0.25f);
            for (int i = 1; i <= steps; i++)
            {
                var p = Map.Clamp(start + n * go * i / steps);
                if (Terrain.Wall(p)) break;
                to = p;
            }
            if ((to - start).sqrMagnitude < 0.01f) return;
            e.pos = to;
            e.dashT = 0; e.recallT = 0;
            s.Emit(new SimEvent { type = Ev.Knock, a = start, b = to, x = u, y = e });
        }

        static void Nova(MatchSim s, Unit u, AbilityDef ab, Vector2 at)
        {
            SelfAfter(s, u, ab, Area(s, u, ab, at, ab.radius, ab.power, false));
            QueueEcho(s, u, ab, at, u.facing);
        }

        public static void OnDashLand(MatchSim s, Unit u, AbilityDef ab, Unit target)
        {
            if (ab.trail > 0)
            {
                // a trail along the run: small fields every 2.4 m
                Vector2 a = u.dashFrom, b = u.pos; float len = (b - a).magnitude;
                for (float d = 0.6f; d <= len; d += 2.4f) Field(s, u, ab, Vector2.Lerp(a, b, d / Mathf.Max(0.01f, len)), 1.2f, ab.trail);
                Count(7);
            }
            switch (ab.kind)
            {
                case AbKind.Dash:
                    if (target != null && target.alive && (target.pos - u.pos).magnitude < u.radius + target.radius + 1.2f)
                    {
                        float dealt = Hit(s, u, target, ab, s.SpellBase(u, ab) * ab.power, u.pos - (target.pos - u.pos));
                        SelfAfter(s, u, ab, dealt);
                    }
                    u.atkCd = Mathf.Min(u.atkCd, 0.1f);
                    break;
                case AbKind.Leap:
                    Nova(s, u, ab, u.pos);
                    break;
                case AbKind.Sweep:
                {
                    // everyone along the line just run through
                    Vector2 a = u.dashFrom, b = u.pos, ab2 = b - a;
                    float len = ab2.magnitude; Vector2 n = len > 0.01f ? ab2 / len : u.facing;
                    float dealt = 0;
                    foreach (var e in s.Hostiles(u))
                    {
                        if (!e.alive) continue;
                        Vector2 rel = e.pos - a; float along = Mathf.Clamp(Vector2.Dot(rel, n), 0, len);
                        if ((rel - n * along).magnitude > ab.width + e.radius) continue;
                        dealt += Hit(s, u, e, ab, s.SpellBase(u, ab) * ab.power, a + n * along - n * 0.5f);
                    }
                    SelfAfter(s, u, ab, dealt);
                    s.Emit(new SimEvent { type = Ev.Nova, a = u.pos, r = ab.width + 0.6f, x = u, col = u.champ.color, ab = ab });
                    u.atkCd = Mathf.Min(u.atkCd, 0.1f);
                    break;
                }
                case AbKind.Tumble:
                    if (ab.puddle > 0) { Field(s, u, ab, u.dashFrom, 1.7f, ab.puddle); Count(11); }
                    u.empower = ab.value;
                    u.atkCd = Mathf.Min(u.atkCd, 0.15f);
                    if (ab.stealth > 0) u.stealth = ab.stealth;
                    break;
            }
        }

        public static void OnShotHit(MatchSim s, Projectile p, Unit e)
        {
            var ab = p.ab;
            s.Emit(new SimEvent { type = Ev.ShotHit, a = e.pos, b = p.dir, x = p.owner, y = e, ab = ab });
            float travelled = p.returned ? ab.range : Mathf.Max(0, ab.range - p.left);
            float dealt = Hit(s, p.owner, e, ab, p.dmg * Far(ab, travelled, ab.range), p.pos - p.dir);
            if (ab.selfHeal > 0 && dealt > 0) s.Heal(p.owner, p.owner, dealt * ab.selfHeal);
            if (ab.puddle > 0) { Field(s, p.owner, ab, e.pos, 1.7f, ab.puddle); Count(11); }
            if (!e.alive) return;
            if (p.hook && ab.grapple && p.owner.alive && e.IsChamp)   // flies onto champions; a minion in the way is just hit
            {
                // the caster flies in instead
                Count(2);
                Vector2 to = e.pos + (p.owner.pos - e.pos).normalized * (p.owner.radius + e.radius + 0.1f);
                s.Emit(new SimEvent { type = Ev.Dash, a = p.owner.pos, b = to, x = p.owner, ab = ab });
                p.owner.pos = Map.Clamp(to);
                p.owner.dashT = 0;
                return;
            }
            if (p.hook && p.owner.alive && e.kind != Kind.Monster)
            {
                Vector2 to = p.owner.pos + (e.pos - p.owner.pos).normalized * (p.owner.radius + e.radius + 0.1f);
                s.Emit(new SimEvent { type = Ev.Dash, a = e.pos, b = to, x = e });
                e.pos = Map.Clamp(to);
            }
        }

        public static void Detonate(MatchSim s, ZoneFx z)
        {
            var ab = z.ab;
            float dealt = 0;
            foreach (var e in s.Hostiles(z.owner))
            {
                if (!e.alive || (e.pos - z.pos).sqrMagnitude > (z.radius + e.radius * 0.5f) * (z.radius + e.radius * 0.5f)) continue;
                dealt += Hit(s, z.owner, e, ab, s.SpellBase(z.owner, ab) * ab.power * z.mul, z.pos, z.weak);
            }
            if (ab.selfHeal > 0 && dealt > 0 && z.owner.alive) s.Heal(z.owner, z.owner, dealt * ab.selfHeal);
            s.Emit(new SimEvent { type = Ev.Detonate, a = z.pos, r = z.radius, x = z.owner, col = z.owner.champ.color, ab = ab });
            if (!z.weak) QueueEcho(s, z.owner, ab, z.pos, Vector2.zero);
        }

        /// <summary>A lingering field: a light hit and its slow on everyone still inside (no stuns, knocks or marks again).</summary>
        public static void Tick(MatchSim s, ZoneFx z)
        {
            var ab = z.ab;
            foreach (var e in s.Hostiles(z.owner))
            {
                if (!e.alive || (e.pos - z.pos).sqrMagnitude > (z.radius + e.radius * 0.5f) * (z.radius + e.radius * 0.5f)) continue;
                s.Damage(z.owner, e, s.SpellBase(z.owner, ab) * ab.power * LingerTick * z.mul, ab);
                if (!e.alive) continue;
                s.Slow(e, ab.slow, 0.7f);
                if (ab.root > 0 && z.mul >= 1f && e.rootT < 0.3f && !e.IsStructure) e.rootT = 0.5f;   // trails and puddles only slow
                if (ab.drain > 0 && z.owner.alive) s.Heal(z.owner, z.owner, s.SpellBase(z.owner, ab) * ab.power * LingerTick * ab.drain * 0.5f);
            }
            s.Emit(new SimEvent { type = Ev.Pulse, a = z.pos, r = z.radius, x = z.owner, ab = ab });
        }
    }
}
