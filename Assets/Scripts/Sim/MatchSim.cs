using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ClutchLeague
{
    public enum Kind { Champion, Minion, Monster, Tower, Core }

    public class Unit
    {
        public int id;                 // unique in the match (view key)
        public int cid = -1;           // champion slot 0-9 (team * 5 + slot), -1 for everything else
        public Kind kind;
        public int team;               // 0 blue, 1 red, 2 neutral (jungle)
        public ChampDef champ;
        public PlayerData player;
        public Brain brain;
        public int slot;               // lineup slot: 0 top, 1 jungle, 2 mid, 3 bot, 4 support

        // npc state
        public int lane, wp, tier;
        public CampState camp;
        public bool rangedNpc;
        public Unit npcTarget;
        public float aggroT, npcThink, stuckT;   // stuckT: a monster at its leash edge that can't reach anyone
        public Vector2 home;

        public Vector2 pos, vel, facing = Vector2.right;
        public float hp, maxHp, ad, armor, range, atkSpeed, move, radius = 0.45f;
        public float atkCd, skillCd, skill2Cd, ultCd;
        public float CdOf(AbilityDef ab) => ab == champ.ult ? ultCd : ab == champ.skill2 ? skill2Cd : skillCd;
        public bool alive = true;
        public float respawn;
        public bool dying;
        public Unit killer;

        // status
        public float stun, slowT, slowAmt, stealth, tauntT, recover;
        public Unit tauntBy;
        public float shield, shieldT;
        public float buffT, buffAS, buffLS, buffDR;
        public float hasteT, hasteMove, hasteAS;
        public float empower;
        public float recallT;
        public bool hasTeleport; public float tpCd, tpT; public Vector2 tpTo;   // the top laner's Teleport (Brain.TryTeleport)
        public bool colossusBuffed;    // a minion spawned while its team had the Colossus buff (its 1.5x stays for life; MatchView glows it)
        // ability effects
        public float rootT, silenceT, fearT, charmT, stasisT, reviveT;
        public Unit forceBy;                              // who feared / charmed us
        public float burnT, burnDps, burnTick; public Unit burnBy;
        public float vulnT, vulnAmt, shredT, shredAmt;
        public float markT, markAmt; public Unit markBy;
        public AbilityDef lastAb; public float lastAbT;    // reset-on-kill
        public float regenT, regenRate, regenTick; public Unit regenBy;   // healing over time (AbilityDef.regen)
        public float rewindT; public Vector2 rewindPos;                  // snaps back here (AbilityDef.rewind)
        public float buffSlow;                                           // attacks slow while buffed (AbilityDef.onHitSlow)
        public AbilityDef stasisAb;                                      // what put us in stasis (AbilityDef.endBurst)
        /// <summary>Gives back part of an ability's cooldown (AbilityDef.refund).</summary>
        public void Refund(AbilityDef ab, float sec) { if (ab == champ.ult) ultCd -= sec; else if (ab == champ.skill2) skill2Cd -= sec; else skillCd -= sec; }
        public int[] charge = new int[3];                 // recasts used (skill, skill2, ult)

        // dashes
        public float dashT, dashTotal;
        public Vector2 dashTo, dashFrom;
        public AbilityDef dashAb;
        public Unit dashTarget;

        // growth (champions)
        public int level = 1;
        public float xp, gold, baseHp, baseAd, baseArmor, statMul = 1;
        // items: three slots (Items index, -1 empty), unspent gold, and the stats they add
        public int[] items = { -1, -1, -1 };
        public float purse, shopT;
        public float adBase, ap, mr, critChance, critDmg = 1.75f, critReduce, cdr, armorPen, magicPen, lifesteal, healPower, moveBonus, thorns, bonusHp;
        public bool grievous;
        public float grievousT;           // healing on this unit cut while > 0
        public int cs;
        public float groveT, emberT;   // jungle buffs

        // vision
        public bool[] seen = { true, true };            // visible to team 0 / team 1 right now
        public float[] lastSeen = { -99f, -99f };
        public float[] pingAt = { -99f, -99f };          // when each team last pinged this champion (Vision: a ward spotted them)
        public Vector2[] lastSeenPos = new Vector2[2];
        public int bush = -1;
        public float revealT;                           // attacked or cast from a bush: shown for a moment

        // utility (champions)
        public int wardCharges, wardMax;
        public float wardCd, wardRecharge, sweepCd, smiteCd, smiteRecharge;
        public int smiteCharges;
        public const int SmiteMax = 3; public const float SmiteRechargeTime = 75f;
        public bool hasSweeper, hasSmite;
        public float mood;                              // -1 tilted .. +1 on fire (Brain applies it to the player's stats)

        // pathing through the jungle walls (Terrain.Steer)
        public int pathNext = -1;
        public Vector2 pathGoal;
        public float pathAt;

        // memory
        public float recentDamage;
        public Unit rampTarget; public float ramp;       // towers: consecutive shots on the same champion hit harder
        public float[] hitBy = new float[10];
        public float[] dmgBy = new float[10];   // champion damage taken from each enemy, fading over ~8 s (who really did the kill)
        public float dmgByT;
        public float[] dmgTot = new float[10];  // (tests) champion damage taken from each enemy since this life began
        public float lastAttackTime = -99;
        public float castFlash;

        // stats
        public int kills, deaths, assists, soloKills;   // solo kill = no teammate helped
        public int streak;                               // kills since this champion last died (shutdown bounty)
        public int dstreak;                              // deaths since this champion last took part in a kill (cheaper to kill)
        public int plates;                               // outer towers: plates still on (each pays gold as it breaks)
        public float dmgDealt, dmgTaken, healing, shielding, ccTime, structDmg;

        public bool IsChamp => kind == Kind.Champion;
        public bool IsStructure => kind == Kind.Tower || kind == Kind.Core;
        public bool Ranged => champ != null ? champ.Ranged : rangedNpc;
        public float HpPct => hp / maxHp;
        public bool Busy => stun > 0 || dashT > 0 || recallT > 0 || tpT > 0 || stasisT > 0 || fearT > 0 || charmT > 0;
        public bool Silenced => silenceT > 0;
        public float AttackInterval => 1f / (atkSpeed * (1f + buffAS + hasteAS));
        public float Dps => ad * atkSpeed * (1f + buffAS + hasteAS);
        public float EffHp => (hp + shield) * (100f + armor) / 100f / Mathf.Max(0.2f, 1f - (buffT > 0 ? buffDR : 0));
        public bool Targetable(Unit by) => alive && (stealth <= 0 || (pos - by.pos).sqrMagnitude < 4f) && (by.team > 1 || by.team == team || seen[by.team]);
        public string Name => champ != null ? champ.name : kind.ToString();

        /// <summary>Everything moves at 88% of the listed speeds so fights are readable (was 80% on the smaller map).</summary>
        public static float MovePace = 0.88f;
        /// <summary>Champion mastery 0-100 adds up to this much health and damage (a small edge; was 0.08).</summary>
        public static float MasteryStat = 0.04f;
        public float MoveSpeed(MatchSim s) =>
            rootT > 0 ? 0f : move * MovePace * (1f + moveBonus) * (slowT > 0 ? 1f - slowAmt : 1f) * (1f + (hasteT > 0 ? hasteMove : 0));
    }

    public class CampState
    {
        public CampDef def;
        public Unit unit;
        public float respawnAt;
        public bool up;
        public bool elder;             // the Ancient Drake: a drake once a team has the soul (or from MatchSim.AncientLate)
        public string Name => elder ? "Ancient Drake" : def.name;
    }

    public class Projectile
    {
        public Unit owner, homing;
        public int team;
        public Vector2 pos, dir;
        public float speed, left, width, dmg, born;
        public AbilityDef ab;          // null = basic attack
        public bool crit;
        public bool hook;
        public bool returned;          // a returning shot on its way back
        public float slow;             // a basic attack from a champion whose buff slows (AbilityDef.onHitSlow)
        public HashSet<Unit> hit = new HashSet<Unit>();
        public bool[] judged = new bool[10];
        public bool dead;
    }

    public class ZoneFx
    {
        public Unit owner;
        public int team;
        public Vector2 pos;
        public float radius, timer, delay, born;
        public AbilityDef ab;
        public bool[] judged = new bool[10];
        public bool dead;
        public bool trap;              // waiting for someone to step in
        public float lingerT, tickT;   // a field still burning after it landed
        public float mul = 1f;         // echoes, trails and puddles hit softer
        public bool weak;              // no hard crowd control (echoes)
        public bool blocker;           // a wall that destroys enemy projectiles (AbilityDef.blockShots)
    }

    /// <summary>An area going off a second time (AbilityDef.echo).</summary>
    public class Echo
    {
        public Unit owner; public AbilityDef ab; public Vector2 at, dir; public float due;
    }

    public enum Ev { Hit, Heal, Shield, Kill, Cast, Nova, Zone, Dash, Blink, Attack, Respawn, Start, End, Dodge, TowerDown, CampDown, Objective, Recall, LevelUp, ShotHit, Detonate, Ward, Sweep, Smite, Buy, Cone, Beam, Chain, Pulse, Status, Knock, Ping, Plate }

    public struct SimEvent
    {
        public Ev type;
        public Vector2 a, b;
        public float v, r;
        public int u1, u2;
        public Unit x, y;
        public AbilityDef ab;          // which ability (for its look), when there is one
        public bool crit;
        public Color col;
    }

    /// <summary>
    /// The match: pure logic, fixed 20 Hz, no rendering. 5v5 on a three-lane map: minion waves push each lane,
    /// two towers per lane and a core per base, a jungle on each side, two river objectives. Destroy the core to win.
    /// The same code plays the match you watch and every match round the league.
    /// </summary>
    public partial class MatchSim
    {
        public const float Dt = 0.05f;
        /// <summary>A safety limit only: late death timers, the Colossus and the Ancient Drake are what end games.</summary>
        public const float TimeCap = 45 * 60f;
        public const float WaveFirst = 20f, WaveEvery = 30f;
        // a wave: 3 melee + 3 ranged (was 3 + 1). Gold, XP and minion strength are scaled so a whole wave is worth
        // and pushes about what the old 4 did - more last hits to take, not a richer wave
        public const int WaveMelee = 3, WaveRanged = 3;
        public const float MeleeGold = 15f, RangedGold = 11f, MeleeXp = 23f, RangedXp = 18f;
        /// <summary>Jungle camp rewards (not drake / colossus); kill XP and gold. Tunable for AiTest.Roles.</summary>
        // ---- comebacks and tower plates (2026-11-25, user: "a comeback mechanic, like objective bounties and bounties
        // on very fed members" / "tower plates so hitting towers is rewarding")
        /// <summary>Shutdown: a champion on a kill streak (kills since they last died) or far richer than the game's
        /// average is worth extra to whoever kills them: ShutdownPerKill per kill past the first, plus ShutdownGoldShare
        /// of their gold above ShutdownFedOver x the average champion, capped at ShutdownCap.</summary>
        public static float ShutdownPerKill = 100f, ShutdownGoldShare = 0.15f, ShutdownFedOver = 1.2f, ShutdownCap = 700f;
        /// <summary>Objective bounty: a team ObjBountyFrom gold or more behind gets ObjBountyShare of the gap (at most
        /// ObjBountyCap) shared out on top of the usual reward for each tower, drake or Colossus it takes.</summary>
        public static float ObjBountyFrom = 1500f, ObjBountyShare = 0.3f, ObjBountyCap = 1500f;
        /// <summary>Death streaks: a champion's kill (and assist) gold drops DeathStreakCut for each death in a row past
        /// the first, to at least DeathStreakFloor. Catch-up XP: a kill or assist on a higher-level champion gives
        /// CatchUpXp more per level of difference, at most CatchUpXpMax.</summary>
        public static float KillBountyShare = 0.06f, KillBountyCap = 300f;
        public static float DeathStreakCut = 0.15f, DeathStreakFloor = 0.45f, CatchUpXp = 0.15f, CatchUpXpMax = 1.6f;
        /// <summary>Plates: outer towers carry PlateCount plates until PlatesUntil; each breaks at another 1 / (PlateCount + 1)
        /// of the tower's health and pays PlateGold, shared by the enemy champions within PlateShare m.</summary>
        public static int PlateCount = 4;
        public static float PlateGold = 160f, PlatesUntil = 14 * 60f, PlateShare = 14f;
        public static float CampXpMul = 0.55f, CampGoldMul = 0.6f, KillXpMul = 1f, KillGoldMul = 1f;   // camps 0.7 / 0.75 since 2026-11-20 (junglers were out-levelling every laner), 0.55 / 0.6 since 2026-11-21 (a level-even jungler was the strongest duelist on the map)
        public const float MinionHpMul = 0.71f, MinionAdMul = 0.6f;   // total wave health and damage = the old 3 + 1
        /// <summary>Minion-on-minion damage x this (2026-11-24): at 1 a clashing minion was killable in one hit for ~1.2 s
        /// and lived ~10 s - shorter than a champion's swing, so laners last-hit ~43% of their wave.</summary>
        public static float MinionClash = 0.55f;
        public const float JungleFirst = 30f, DrakeFirst = 120f, ColossusFirst = 600f;   // drakes from 2:00 (2:30 until 2026-11-25)
        // drakes stack (each +5% damage, +4% health; the 4th = soul: +10% / +10% more); from 15:00 the drake is
        // replaced by the Ancient Drake: its buff executes champions you hit at 25% health or less
        public const float DrakeDamage = 0.05f, DrakeHealth = 0.04f, SoulDamage = 0.1f, SoulHealth = 0.1f;
        public const float AncientAt = 15f * 60f, AncientTime = 150f, AncientExecute = 0.25f;
        /// <summary>
        /// Drakes (2026-11-25, user: "I rarely see more than 2 drakes before the Ancient arrives, then 2-3 Ancients"):
        /// a drake is back DrakeRespawn s after it falls (180 before), and the Ancient Drake only comes once a team
        /// has the drake soul (four drakes), or from AncientLate if nobody has by then. It used to replace the
        /// drakes at 15:00 whatever had happened, so games (15-17 min) never saw a soul.
        /// </summary>
        public static float DrakeRespawn = 150f, AncientLate = 25f * 60f;
        public bool AncientNext => drakes[0] >= 4 || drakes[1] >= 4 || time >= AncientLate;
        // the Colossus buff: minions x1.5, structure damage x1.4, champions +15% damage, recall in 1.5 s
        public const float ColossusTime = 120f, ColossusDamage = 0.15f, ColossusRecall = 1.5f;
        public float[] ancientT = new float[2];
        public int[] executes = new int[2];

        public float DrakeDamageMul(int team) => team < 0 || team > 1 ? 1f : 1f + DrakeDamage * drakes[team] + (drakes[team] >= 4 ? SoulDamage : 0f);
        public float DrakeHealthMul(int team) => team < 0 || team > 1 ? 1f : 1f + DrakeHealth * drakes[team] + (drakes[team] >= 4 ? SoulHealth : 0f);

        /// <summary>Damage edge from mechanics (aim, combos, spacing): a sharp pro hits noticeably harder than a sloppy one.</summary>
        public const float SkillDamage = 0.5f;
        /// <summary>Spells reward execution more than basic attacks (combo timing, landing the full hit): x(1 + this x (mechanics - 0.6)).
        /// Raised with the mage pass (2026-11-21): bigger mage spells had made a 78 v 72 team only a coin flip.</summary>
        public static float SkillDamageSpell = 0.9f;
        /// <summary>Champion damage on champions only (towers, minions and monsters untouched): sets how long fights last and how often someone gets away.</summary>
        public static float ChampVsChamp = 0.75f;
        public const float PassiveGold = 2f;
        /// <summary>
        /// Teleport (2026-11-25, role targets: the top laner joined 30% of the team's kills - the lane is too far from
        /// everything): the top laner's own spell. First ready at TeleportFirst s, a TeleportChannel s channel (damage or
        /// crowd control cuts it: back on cooldown for TeleportCut s), then TeleportCd s. Brain.TryTeleport decides.
        /// </summary>
        public static float TeleportFirst = 300f, TeleportCd = 120f, TeleportChannel = 3.5f, TeleportCut = 30f;
        public int[] Teleports = new int[2];
        /// <summary>
        /// For the post-game screen (2026-11-25): team 0's gold lead every GoldSampleEvery s, and every champion kill
        /// (time, killer cid or -1, victim cid) - kept whether or not events are recorded.
        /// </summary>
        public const float GoldSampleEvery = 20f;
        public List<float> goldDiff = new List<float>();
        public List<Vector3Int> killLog = new List<Vector3Int>();   // x = time in tenths of a second, y = killer cid, z = victim cid
        float nextGoldSample;
        public static float SupportGoldMul = 1.15f;   // supports don't farm: a bigger trickle (1.75 until 2026-11-25: they out-earned every carry - role targets want them last)
        public const float RangedRecover = 0.18f;
        /// <summary>A melee swing plants you for a moment too, so a runner at the same speed gets away from a melee chaser.</summary>
        public static float MeleeRecover = 0.15f;
        /// <summary>Death timer: base + per level + per minute past `RespawnFrom`, max 60 s.</summary>
        public static float RespawnBase = 8f, RespawnPerLevel = 1.6f, RespawnFrom = 6f, RespawnPerMin = 2.2f;
        public const float GuardRange = 3.0f, GuardReduce = 0.2f;
        public static readonly float[] AutoDmg = new float[6], SpellDmg = new float[6];   // (tests) champion damage on champions by class: basic attacks / abilities
        public static float TowerVsChamp = 1.5f;    // was 1.35 (2026-11-24)   // tower shots on champions (before the ramp)
        public static float ChampVsTower = 1.5f;      // champion damage on structures (sieges and lane pushes)

        public List<Unit> units = new List<Unit>();
        public List<Unit>[] teams = { new List<Unit>(), new List<Unit>() };   // champions per side
        public List<Unit> minions = new List<Unit>();
        public List<Unit> structures = new List<Unit>();
        public Unit[,,] towers = new Unit[2, Map.Lanes, 2];
        public Unit[] cores = new Unit[2];
        public List<CampState> camps = new List<CampState>();
        public List<Projectile> shots = new List<Projectile>();
        public List<ZoneFx> zones = new List<ZoneFx>();
        public List<Echo> echoes = new List<Echo>();
        public List<SimEvent> events = new List<SimEvent>();
        public List<Ward> wards = new List<Ward>();
        // head coach strategy per team (Strat, -1 none) and how well the coach drills it (0..1)
        public int[] strat = { -1, -1 };
        public float[] stratPow = new float[2];
        /// <summary>Each team's game plan for this game (GamePlan; set by League.ApplyStaff, yours from the GAME PLAN screen).</summary>
        public GamePlan[] plans = { new GamePlan(), new GamePlan() };
        public float[] firstBigObj = { -1f, -1f };     // when each team first took a Drake / Colossus (scout reports)
        public float Strat(int team, Strat st) => team < 2 && strat[team] == (int)st ? stratPow[team] : 0f;
        // stat telemetry (tests, match summary)
        public int[] wardsPlaced = new int[2], wardsSwept = new int[2], bigSmites = new int[2], ganks = new int[2], roams = new int[2], gankKills = new int[2], gankDeaths = new int[2];

        public int[] score = new int[2];
        public int[] towersTaken = new int[2];
        public int[] drakes = new int[2];
        public int[] platesTaken = new int[2];   // tower plates broken by each team
        public float[] bountyGold = new float[2]; // objective bounty gold each team has claimed
        public int[] shutdowns = new int[2];      // shutdown bounties each team has claimed
        public int[] drakesTaken = new int[2];   // every drake a team has slain (the Ancient Drake and any past the soul too); `drakes` is the stacking buff, max 4
        public float[] colossusT = new float[2];
        public float time;
        public bool over;
        public int winner = -1;
        public System.Random rng;
        public int seed;
        public TeamCall[] calls = { new TeamCall(), new TeamCall() };
        public bool recordEvents = true;
        int nextId, stepCount;
        float nextWave = WaveFirst;

        public MatchSim(List<PlayerData>[] players, int[][] champs, int seed)
        {
            rng = new System.Random(seed); this.seed = seed;
            if (Terrain.NodeCount < 0) return;   // builds the walls (and with them the jungle ward spots) before any brain reads Vision.Spots
            for (int t = 0; t < 2; t++)
                for (int i = 0; i < players[t].Count; i++)
                {
                    var c = Champions.Get(champs[t][i]);
                    var p = players[t][i];
                    float m = p.mastery[c.index] / 100f;
                    var u = new Unit
                    {
                        id = nextId++, cid = t * 5 + i, kind = Kind.Champion, team = t, slot = i, champ = c, player = p,
                        baseHp = c.hp, baseAd = c.ad, baseArmor = c.armor, range = c.range, atkSpeed = c.atkSpeed, move = MoveOf(c),
                        statMul = 1f + Unit.MasteryStat * m,   // patches change the champion's own numbers now (Patches), not a multiplier
                    };
                    for (int k = 0; k < 10; k++) u.hitBy[k] = -99;
                    if (p.wantsOut) u.mood = -0.35f;          // a player who asked to leave plays tilted
                    u.mood += 0.25f * p.moodWeek;            // back fresh from a break, or tired after one was refused
                    RefreshStats(u);
                    u.hp = u.maxHp;
                    u.purse = StartGold;         // enough for a first green at the fountain
                    u.pos = Map.Spawn(t, i);
                    u.skillCd = 2f;
                    u.skill2Cd = 4f;
                    u.ultCd = 8f;
                    // trinkets: everyone wards a little, supports a lot; supports and junglers sweep; junglers smite
                    u.wardMax = i == 4 ? 3 : i == 1 ? 2 : 1;
                    u.wardCharges = i == 4 ? 2 : 1;
                    u.wardRecharge = i == 4 ? 40f : i == 1 ? 60f : 80f;
                    u.hasSweeper = i == 4 || i == 1;
                    u.hasSmite = i == 1;
                    u.hasTeleport = i == 0; u.tpCd = TeleportFirst;
                    u.smiteCharges = i == 1 ? 1 : 0; u.smiteRecharge = Unit.SmiteRechargeTime;
                    u.brain = new Brain(u, this);
                    units.Add(u);
                    teams[t].Add(u);
                }
            for (int t = 0; t < 2; t++)
            {
                for (int l = 0; l < Map.Lanes; l++)
                    for (int tier = 0; tier < 2; tier++)
                    {
                        var tw = Structure(Kind.Tower, t, Map.TowerPos(l, t, tier));
                        tw.lane = l; tw.tier = tier; tw.plates = tier == 0 ? PlateCount : 0;
                        towers[t, l, tier] = tw;
                    }
                cores[t] = Structure(Kind.Core, t, Map.Core(t));
            }
            foreach (var def in Map.Camps) camps.Add(new CampState { def = def, respawnAt = def.kind == CampKind.Drake ? DrakeFirst : def.kind == CampKind.Colossus ? ColossusFirst : JungleFirst });
            Emit(new SimEvent { type = Ev.Start });
        }

        public static float TowerHp = 3700f, CoreHp = 5500f;   // raised from 3400 / 5000 with the bigger map (defenders walk further)

        Unit Structure(Kind k, int team, Vector2 at)
        {
            bool core = k == Kind.Core;
            var u = new Unit
            {
                id = nextId++, kind = k, team = team, pos = at, home = at,
                maxHp = core ? CoreHp : TowerHp, ad = core ? 170 : 200, armor = 40, range = Map.TowerRange, atkSpeed = 0.85f, radius = core ? 1.4f : 0.9f, rangedNpc = true,
            };
            u.hp = u.maxHp;
            units.Add(u);
            structures.Add(u);
            return u;
        }

        public float Rand => (float)rng.NextDouble();
        public float Range(float a, float b) => a + Rand * (b - a);
        public float Minutes => time / 60f;
        /// <summary>Early lanes are less bloody (2026-11-27, user: "less blood - every touch shouldn't lead to death"):
        /// champion-on-champion damage starts at EarlyChampDamage and reaches full at EarlyDamageUntil minutes. Before it,
        /// 40% of lane deaths came within 3 s of the first hit.</summary>
        public static float EarlyChampDamage = 0.65f, EarlyDamageUntil = 14f;
        public float ChampDamageMul => duel ? 1f : Mathf.Lerp(EarlyChampDamage, 1f, Minutes / EarlyDamageUntil);   // lab duels: full damage

        public void Emit(SimEvent e) { if (recordEvents) events.Add(e); }

        // ================================================================ PINGS (2026-11-24)
        /// <summary>A team's warning that a ward spotted an enemy champion: where, when, and what it looks like.</summary>
        public struct Ping { public Unit who; public Vector2 at; public float time; public int kind; public Unit near; }
        public const int PingSpotted = 0, PingGank = 1, PingObjective = 2;
        public const float PingEvery = 10f, PingMemory = 12f;
        public readonly List<Ping>[] pings = { new List<Ping>(), new List<Ping>() };

        /// <summary>
        /// A ward of `team` just picked up `e`: the team is warned (at most once per enemy every PingEvery seconds).
        /// It reads as heading for an objective (a river monster that's up within 18 m), a gank (one of ours within
        /// 16 m), or just a sighting. Brains read the list (Brain.LaneTask, TeamCall.Setup); the view shows it.
        /// </summary>
        public void AddPing(int team, Unit e)
        {
            if (time - e.pingAt[team] < PingEvery) return;
            e.pingAt[team] = time;
            int kind = PingSpotted; Unit near = null;
            // an objective move: at the pit itself, or anywhere near it while we're on that call
            var call = calls[team];
            foreach (var c in camps)
            {
                if (!c.up || c.def.side != 2) continue;
                float d2 = (c.def.pos - e.pos).sqrMagnitude;
                if (d2 < 10f * 10f || (call.plan == Plan.Objective && call.target == c.unit && d2 < 20f * 20f)) { kind = PingObjective; near = c.unit; break; }
            }
            // a gank: someone who isn't that player's own lane opponent (the jungler, a roamer) close to one of ours
            if (kind == PingSpotted)
            {
                float bd = 16f * 16f;
                foreach (var a in teams[team])
                {
                    if (!a.alive || (a.pos - e.pos).sqrMagnitude >= bd) continue;
                    bool laneOpp = e.slot != 1 && e.brain.Lane == a.brain.Lane && a.slot != 1;
                    if (laneOpp) continue;
                    bd = (a.pos - e.pos).sqrMagnitude; near = a; kind = PingGank;
                }
            }
            var list = pings[team];
            list.RemoveAll(p => time - p.time > PingMemory);
            list.Add(new Ping { who = e, at = e.pos, time = time, kind = kind, near = near });
            Emit(new SimEvent { type = Ev.Ping, a = e.pos, x = e, y = near, u1 = team, v = kind });
        }

        public IEnumerable<Unit> EnemyChamps(Unit u) => teams[1 - u.team];
        public IEnumerable<Unit> Allies(Unit u) => teams[u.team];

        /// <summary>Everything an ability can hit for this unit's side: enemy champions, minions and jungle monsters.</summary>
        public IEnumerable<Unit> Hostiles(Unit u)
        {
            if (u.team == 2) { foreach (var c in teams[0]) yield return c; foreach (var c in teams[1]) yield return c; yield break; }
            foreach (var e in teams[1 - u.team]) if (e.alive) yield return e;
            foreach (var m in minions) if (m.alive && m.team != u.team) yield return m;
            foreach (var c in camps) if (c.up && c.unit.alive) yield return c.unit;
        }

        // ================================================================ STEP
        public void Step()
        {
            if (over) return;
            time += Dt;
            bool flip = (stepCount++ & 1) == 1;
            avgGold = (TeamGold(0) + TeamGold(1)) / 10f;
            if (time >= nextGoldSample) { nextGoldSample += GoldSampleEvery; goldDiff.Add(TeamGold(0) - TeamGold(1)); }
            if (duel) DuelStep();
            if (time >= nextWave) { SpawnWaves(); nextWave += WaveEvery; }
            for (int t = 0; t < 2; t++)
            {
                if (colossusT[t] > 0) colossusT[t] -= Dt;
                if (ancientT[t] > 0) ancientT[t] -= Dt;
                calls[t].Tick(this, t);
            }
            foreach (var c in camps) if (!c.up && time >= c.respawnAt) SpawnCamp(c);
            // AncientLate with nobody on the soul: an ordinary drake nobody is fighting flies off and comes back as the
            // Ancient Drake (one already dead comes back as the Ancient Drake within a minute)
            foreach (var c in camps)
                if (!c.up && c.def.kind == CampKind.Drake && time >= AncientLate && time - Dt < AncientLate) c.respawnAt = Mathf.Min(c.respawnAt, AncientLate + 60f);
            foreach (var c in camps)
                if (c.up && c.def.kind == CampKind.Drake && !c.elder && time >= AncientLate && drakes[0] < 4 && drakes[1] < 4 && c.unit.hp >= c.unit.maxHp * 0.99f)
                {
                    c.up = false; c.unit.alive = false; c.respawnAt = time + 45f;
                    Emit(new SimEvent { type = Ev.CampDown, a = c.def.pos, y = c.unit, u1 = -1, v = (int)CampKind.Drake });
                }
            if (stepCount % 4 == 1) Vision.Update(this);

            for (int k = 0; k < 10; k++)
            {
                int t = flip ? 1 - k / 5 : k / 5;
                if (k % 5 >= teams[t].Count) continue;
                var u = teams[t][k % 5];
                if (!u.alive)
                {
                    u.respawn -= Dt;
                    if (u.respawn <= 0) Respawn(u);
                    continue;
                }
                TickChamp(u);
            }
            for (int k = 0; k < minions.Count; k++) { var mn = minions[flip ? minions.Count - 1 - k : k]; if (mn.alive) Npc.TickMinion(this, mn); }
            foreach (var c in camps) if (c.up && c.unit.alive) Npc.TickMonster(this, c.unit);
            for (int k = 0; k < structures.Count; k++) { var st = structures[flip ? structures.Count - 1 - k : k]; if (st.alive) Npc.TickStructure(this, st); }

            for (int k = shots.Count - 1; k >= 0; k--)
            {
                int i = flip ? shots.Count - 1 - k : k;
                if (i < shots.Count) StepShot(shots[i]);
            }
            shots.RemoveAll(p => p.dead);
            for (int i = zones.Count - 1; i >= 0; i--) { StepZone(zones[i]); if (zones[i].dead) zones.RemoveAt(i); }
            for (int i = echoes.Count - 1; i >= 0; i--) if (time >= echoes[i].due) { var ec = echoes[i]; echoes.RemoveAt(i); Abilities.RunEcho(this, ec); }

            // deaths land together: something hit on the same step still gets its own blow in
            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i];
                if (!u.dying) continue;
                u.dying = false;
                if (u.alive && u.hp <= 0) Kill(u.killer, u);
                u.killer = null;
            }
            if (minions.RemoveAll(m => !m.alive) > 0) units.RemoveAll(m => m.kind == Kind.Minion && !m.alive);
            Separate();
            CheckEnd();
        }

        void TickChamp(Unit u)
        {
            float dt = Dt;
            if (u.stun > 0) u.stun -= dt;
            if (u.slowT > 0) u.slowT -= dt;
            if (u.stealth > 0) u.stealth -= dt;
            if (u.tauntT > 0) { u.tauntT -= dt; if (u.tauntT <= 0 || u.tauntBy == null || !u.tauntBy.alive) u.tauntBy = null; }
            if (u.shieldT > 0) { u.shieldT -= dt; if (u.shieldT <= 0) u.shield = 0; }
            if (u.buffT > 0) u.buffT -= dt; else { u.buffAS = 0; u.buffLS = 0; u.buffDR = 0; u.buffSlow = 0; }
            if (u.hasteT > 0) u.hasteT -= dt; else { u.hasteMove = 0; u.hasteAS = 0; }
            if (u.groveT > 0) u.groveT -= dt;
            if (u.emberT > 0) u.emberT -= dt;
            if (u.rootT > 0) u.rootT -= dt;
            if (u.silenceT > 0) u.silenceT -= dt;
            if (u.fearT > 0) u.fearT -= dt;
            if (u.charmT > 0) u.charmT -= dt;
            if (u.stasisT > 0)
            {
                u.stasisT -= dt;
                if (u.stasisT <= 0 && u.stasisAb != null && u.stasisAb.endBurst > 0) { var sab = u.stasisAb; u.stasisAb = null; Abilities.Count(14); Abilities.Area(this, u, sab, u.pos, 2.6f, sab.endBurst, false); }
            }
            if (u.regenT > 0)
            {
                u.regenT -= dt; u.regenTick -= dt;
                if (u.regenTick <= 0) { u.regenTick = 0.5f; Heal(u.regenBy ?? u, u, u.regenRate * 0.5f); }
            }
            if (u.rewindT > 0)
            {
                u.rewindT -= dt;
                if (u.rewindT <= 0 && u.stun <= 0 && u.rootT <= 0)
                {
                    Abilities.Count(9);
                    Emit(new SimEvent { type = Ev.Blink, a = u.pos, b = u.rewindPos, x = u });
                    u.pos = u.rewindPos; u.dashT = 0; u.vel = Vector2.zero;
                }
            }
            if (u.reviveT > 0) u.reviveT -= dt;
            if (u.vulnT > 0) u.vulnT -= dt;
            if (u.shredT > 0) u.shredT -= dt;
            if (u.markT > 0) u.markT -= dt;
            if (u.burnT > 0)
            {
                u.burnT -= dt; u.burnTick -= dt;
                if (u.burnTick <= 0) { u.burnTick = 0.5f; Damage(u.burnBy, u, u.burnDps * 0.5f, BurnHit); if (!u.alive) return; }
            }
            float cdRate = u.groveT > 0 ? 1.25f : 1f;
            u.atkCd -= dt; u.skillCd -= dt * cdRate; u.skill2Cd -= dt * cdRate; u.ultCd -= dt * cdRate;
            if (u.recover > 0) u.recover -= dt;
            u.recentDamage *= Mathf.Exp(-dt / 1.5f);
            if (u.castFlash > 0) u.castFlash -= dt;
            if (u.revealT > 0) u.revealT -= dt;
            if (u.sweepCd > 0) u.sweepCd -= dt;
            if (u.smiteCd > 0) u.smiteCd -= dt;
            if (u.hasSmite && u.smiteCharges < Unit.SmiteMax) { u.smiteRecharge -= dt; if (u.smiteRecharge <= 0) { u.smiteCharges++; u.smiteRecharge = Unit.SmiteRechargeTime; } }
            if (u.wardCharges < u.wardMax) { u.wardCd -= dt; if (u.wardCd <= 0) { u.wardCharges++; u.wardCd = u.wardRecharge; } }
            if (time > WaveFirst) GiveGold(u, PassiveGold * dt * (u.slot == 4 ? SupportGoldMul : 1f));
            if (u.grievousT > 0) u.grievousT -= dt;
            if (u.shopT > 0) u.shopT -= dt;
            if (Map.InFountain(u.pos, u.team)) Shop(u);

            // regen: a little always, a lot at home
            float regen = 0.004f;
            if (Map.InFountain(u.pos, u.team)) regen = 0.25f;
            if (u.hp < u.maxHp) u.hp = Mathf.Min(u.maxHp, u.hp + u.maxHp * regen * dt);
            if (Map.InFountain(u.pos, 1 - u.team))
            {
                u.hp -= u.maxHp * 0.5f * dt;
                if (u.hp <= 0 && !u.dying) { u.dying = true; u.killer = null; }
            }

            if (u.tpCd > 0) u.tpCd -= dt;
            if (u.tpT > 0)
            {
                // Teleport: channel where we stand, then appear by the ally we picked (the view snaps on Ev.Recall)
                u.tpT -= dt;
                u.vel = Vector2.zero;
                if (u.tpT <= 0) { u.tpT = 0; u.pos = Map.Clamp(u.tpTo); Teleports[u.team]++; Emit(new SimEvent { type = Ev.Recall, a = u.pos, x = u }); }
                return;
            }
            if (u.recallT > 0)
            {
                u.recallT -= dt;
                u.vel = Vector2.zero;
                if (u.recallT <= 0)
                {
                    u.recallT = 0;
                    u.pos = Map.Spawn(u.team, u.slot);
                    Emit(new SimEvent { type = Ev.Recall, a = u.pos, x = u });
                }
                return;
            }
            if (u.dashT > 0) { StepDash(u); return; }
            if (u.stun > 0 || u.stasisT > 0) { u.vel = Vector2.zero; return; }
            // feared: runs from the caster; charmed: walks to them (neither can act)
            if ((u.fearT > 0 || u.charmT > 0) && u.forceBy != null && u.forceBy.alive)
            {
                Vector2 away = u.pos - u.forceBy.pos;
                if (away.sqrMagnitude < 1e-4f) away = u.facing;
                MoveToward(u, u.fearT > 0 ? Map.Clamp(u.pos + away.normalized * 3f) : u.forceBy.pos, u.fearT > 0 ? 0.05f : u.radius + u.forceBy.radius);
                return;
            }
            u.brain.Tick(dt);
        }

        // ================================================================ GROWTH
        public static int XpToNext(int level) => 140 + 90 * (level - 1);
        public const int MaxLevel = 16;
        public const float HpScale = 1.05f;   // champions are tougher on the big map than in a 3v3 arena: fights take longer

        public const float StartGold = 450f;
        public const float HpPerLevel = 0.1f, AdPerLevel = 0.05f, ArmorPerLevel = 1.6f, BaseMr = 30f, MrPerLevel = 1.25f;

        /// <summary>
        /// Champion move speeds pulled toward 3.5 (`MoveSpread` of the gap kept): assassins were 20% faster than
        /// marksmen and mages, so a lone jungler ran down any carry who backed off. Now ~8%.
        /// </summary>
        public static float MoveSpread = 0.45f;
        public static float MoveOf(ChampDef c) => 3.5f + (c.move - 3.5f) * MoveSpread;

        /// <summary>Marksmen scale: extra damage and attack speed per level on top of everyone's growth, so they are
        /// the weakest duelists early and the biggest sustained damage late.</summary>
        public static float CarryAdPerLevel = 0.07f, CarryAsPerLevel = 0.055f;   // marksmen grow into the carries (0.015 / 0.018 until 2026-11-25, 0.035 / 0.03 until 2026-11-27)
        /// <summary>Champion damage dealt by whoever plays support (2026-11-25, role targets: supports did as much damage as the carries).</summary>
        public static float SupportDamage = 0.7f;
        public const float MaxCdr = 0.4f, MaxAttacks = 2.5f;
        public const float SupportHealPower = 0.2f;   // supports' own heals and shields are stronger than anyone else's
        public const float MagicAutoAp = 0.35f, TankDamageHp = 0.04f, TankShieldHp = 0.08f;
        /// <summary>Mages fight with their spells: their basic attacks carry only 10% of their ability power (other
        /// magic champions 35%) and hit for 65% (2026-11-21: 41% of a mage's damage was basic attacks). Their spell
        /// cooldowns are 20% shorter to make up for it (`Champions.MageSpells`).</summary>
        public static float MageAutoAp = 0.1f, MageAutoMul = 0.65f;
        /// <summary>
        /// Marksmen's basic attacks on champions (2026-11-25, user: "ADC damage still sucks"). Measured: ADCs fight as
        /// long as anyone (~60 s a game) and do mid's damage per second, but are in range of their target 39% of a
        /// fight and only half their damage was attacks - the carry needs its attacks to count.
        /// </summary>
        public static float MarksmanAutoMul = 1.3f;

        /// <summary>Tanks and frontline supports: their abilities and shields grow with their bonus health.</summary>
        public static bool Tanky(Unit u) => u.IsChamp && (u.champ.role == Role.Tank || (u.champ.role == Role.Support && u.champ.Has(Tag.Frontline)));

        /// <summary>
        /// Levels raise base health, damage (and so every ability), armor and magic resist; everything else comes from
        /// the three item slots.
        /// </summary>
        public void RefreshStats(Unit u)
        {
            float oldMax = u.maxHp;
            float lv = u.level - 1;
            float hp = 0, ad = 0, ap = 0, arm = 0, mr = 0, aspd = 0, crit = 0, critDmg = 0, critRed = 0, cdr = 0, apen = 0, mpen = 0, ls = 0, heal = 0, mv = 0, thorns = 0;
            bool griev = false;
            foreach (int i in u.items)
            {
                var it = Items.Get(i);
                if (it == null) continue;
                hp += it.hp; ad += it.ad; ap += it.ap; arm += it.armor; mr += it.mr; aspd += it.attackSpeed; crit += it.crit; critDmg += it.critDmg;
                critRed += it.critReduce; cdr += it.cdr; apen += it.armorPen; mpen += it.magicPen; ls += it.lifesteal; heal += it.healPower; mv += it.move;
                thorns += it.thorns; griev |= it.grievous;
            }
            // power curve: early champions hit hardest early, late ones late (health moves half as much)
            float cm = u.champ != null && Champions.CurvesOn ? Champions.CurveMul(u.champ.curve, u.level) : 1f, chp = 1f + (cm - 1f) * 0.5f;
            u.maxHp = (u.baseHp * HpScale * (1f + HpPerLevel * lv) + hp) * u.statMul * (u.IsChamp ? DrakeHealthMul(u.team) : 1f) * chp;
            u.bonusHp = hp * u.statMul;
            bool carry = u.champ != null && u.champ.role == Role.Marksman;
            u.adBase = u.baseAd * (1f + (AdPerLevel + (carry ? CarryAdPerLevel : 0f)) * lv) * u.statMul * cm;
            u.ap = ap * u.statMul * cm;
            u.ad = u.adBase + ad * u.statMul * cm + (u.champ != null && u.champ.magic ? (u.champ.role == Role.Mage ? MageAutoAp : MagicAutoAp) * u.ap : 0f);   // magic champions' attacks carry some of their power
            u.armor = u.baseArmor + ArmorPerLevel * lv + arm;
            u.mr = BaseMr + MrPerLevel * lv + mr;
            if (u.champ != null) u.atkSpeed = Mathf.Min(MaxAttacks, u.champ.atkSpeed * (1f + aspd + (carry ? CarryAsPerLevel * lv : 0f)));
            u.critChance = Mathf.Clamp01(crit); u.critDmg = 1.75f + critDmg; u.critReduce = Mathf.Clamp01(critRed);
            u.cdr = Mathf.Min(MaxCdr, cdr); u.armorPen = Mathf.Min(0.6f, apen); u.magicPen = Mathf.Min(0.6f, mpen);
            u.lifesteal = ls; u.healPower = heal + (u.champ != null && u.champ.role == Role.Support ? SupportHealPower : 0f); u.moveBonus = mv; u.thorns = thorns; u.grievous = griev;
            if (oldMax > 0 && u.alive) u.hp = Mathf.Min(u.maxHp, u.hp + (u.maxHp - oldMax));
        }

        public void GiveGold(Unit u, float g)
        {
            u.gold += g;       // earned (scoreboards)
            u.purse += g;      // to spend at the fountain
        }

        /// <summary>What abilities scale with: physical = damage (tanks also a little of their bonus health); magic = base damage + ability power.</summary>
        public float SpellBase(Unit u, AbilityDef ab)
        {
            if (!u.IsChamp) return u.ad;
            if (ab != null && ab.magic) return u.adBase + u.ap;
            if (Tanky(u)) return u.ad + u.bonusHp * TankDamageHp;
            return u.ad;
        }

        /// <summary>Heals and shields: base damage + ability power, raised by heal and shield power.</summary>
        public float HealBase(Unit u) => u.IsChamp ? (u.adBase + u.ap + (Tanky(u) ? u.bonusHp * TankShieldHp : 0f)) * (1f + u.healPower) : u.ad;

        /// <summary>At their own fountain a champion buys the next step of its build (Brain.NextBuy) as long as the gold lasts.</summary>
        void Shop(Unit u)
        {
            if (u.shopT > 0) return;
            u.shopT = 0.5f;
            for (int guard = 0; guard < 6; guard++)
            {
                var next = u.brain.NextBuy(out int slot, out int price);
                if (next == null || u.purse < price) break;
                u.purse -= price;
                u.items[slot] = next.index;
                RefreshStats(u);
                Emit(new SimEvent { type = Ev.Buy, a = u.pos, x = u, u1 = next.index, v = price });
            }
        }

        /// <summary>The magic counterpart of thorns damage (a basic attack hitting a thorns item).</summary>
        public static readonly AbilityDef ThornsHit = new AbilityDef { name = "Thorns", magic = true };

        public void GiveXp(Unit u, float x)
        {
            if (u.level >= MaxLevel) return;
            u.xp += x;
            bool up = false;
            while (u.level < MaxLevel && u.xp >= XpToNext(u.level)) { u.xp -= XpToNext(u.level); u.level++; up = true; }
            if (up) { RefreshStats(u); Emit(new SimEvent { type = Ev.LevelUp, a = u.pos, x = u }); }
        }

        void ShareXp(int team, Vector2 at, float x, float r = 11f)
        {
            if (team < 0 || team > 1) return;
            int n = 0;
            foreach (var c in teams[team]) if (c.alive && (c.pos - at).sqrMagnitude < r * r) n++;
            if (n == 0) return;
            float each = x * (n == 1 ? 1f : 1.3f / n + 0.1f);
            foreach (var c in teams[team]) if (c.alive && (c.pos - at).sqrMagnitude < r * r) GiveXp(c, each);
        }

        // ================================================================ SPAWNS
        void SpawnWaves()
        {
            float m = Minutes;
            for (int t = 0; t < 2; t++)
                for (int l = 0; l < Map.Lanes; l++)
                    for (int k = 0; k < WaveMelee + WaveRanged; k++)
                    {
                        bool ranged = k >= WaveMelee;
                        bool colossus = colossusT[t] > 0;
                        float boost = colossus ? 1.5f : 1f;
                        if (!towers[1 - t, l, 1].alive) boost *= 1.6f;          // their inner tower is down: super minions
                        var mn = new Unit
                        {
                            id = nextId++, kind = Kind.Minion, team = t, lane = l, wp = 1, rangedNpc = ranged,
                            maxHp = (ranged ? 260 : 340) * MinionHpMul * (1f + 0.07f * m) * boost, ad = (ranged ? 22 : 15) * MinionAdMul * (1f + 0.05f * m) * boost,
                            armor = 8, range = ranged ? 4f : 1.1f, atkSpeed = ranged ? 0.8f : 1f, move = 3.2f, radius = 0.32f, colossusBuffed = colossus,
                        };
                        mn.hp = mn.maxHp;
                        mn.pos = Map.Along(l, t, 1.5f + k * 0.9f) + new Vector2(Range(-0.3f, 0.3f), Range(-0.3f, 0.3f));
                        mn.npcThink = Range(0, 0.3f);
                        minions.Add(mn);
                        units.Add(mn);
                    }
        }

        void SpawnCamp(CampState c)
        {
            float m = Minutes, g = 1f + 0.05f * m;
            float hp, ad, arm, rng = 1.3f, rad = 0.6f;
            switch (c.def.kind)
            {
                case CampKind.Small: hp = 700; ad = 18; arm = 15; break;
                case CampKind.BuffGrove: case CampKind.BuffEmber: hp = 1500; ad = 28; arm = 25; rad = 0.8f; break;
                case CampKind.Drake: hp = 4400; ad = 85; arm = 35; rng = 3.5f; rad = 1.2f; break;
                default: hp = 7500; ad = 105; arm = 50; rng = 2f; rad = 1.4f; break;
            }
            if (c.unit == null)
            {
                c.unit = new Unit { id = nextId++, kind = Kind.Monster, team = 2, camp = c, home = c.def.pos };
                for (int k = 0; k < 10; k++) c.unit.hitBy[k] = -99;
                units.Add(c.unit);
            }
            var u = c.unit;
            c.elder = c.def.kind == CampKind.Drake && AncientNext;
            if (c.elder) { hp *= 1.7f; ad *= 1.6f; arm += 15f; }
            u.alive = true; u.maxHp = hp * g; u.hp = u.maxHp; u.ad = ad * g; u.armor = arm; u.range = rng; u.radius = rad;
            u.atkSpeed = 0.8f; u.move = 3.4f; u.pos = c.def.pos; u.rangedNpc = rng > 2.5f; u.npcTarget = null; u.npcThink = 0; u.stuckT = 0; u.stun = 0; u.slowT = 0;
            c.up = true;
            if (c.def.side == 2) Emit(new SimEvent { type = Ev.Objective, a = c.def.pos, x = u, v = 1 });
        }

        // ================================================================ MOVEMENT
        public void MoveToward(Unit u, Vector2 goal, float stopDist = 0.05f)
        {
            if (u.recover > 0) { u.vel = Vector2.zero; return; }
            if (u.IsChamp)
            {
                goal = Terrain.Steer(this, u, goal, out bool waypoint);
                if (waypoint) stopDist = 0.05f;
            }
            Vector2 d = goal - u.pos;
            float dist = d.magnitude;
            if (dist <= stopDist) { u.vel = Vector2.zero; return; }
            float sp = u.MoveSpeed(this);
            Vector2 step = d / dist * Mathf.Min(sp * Dt, dist - stopDist);
            u.vel = step / Dt;
            var np = Map.Clamp(u.pos + step);
            if (Terrain.Wall(np))
            {
                // slide along the forest edge
                var sx = u.pos + new Vector2(step.x, 0); var sy = u.pos + new Vector2(0, step.y);
                np = !Terrain.Wall(sx) ? sx : !Terrain.Wall(sy) ? sy : Terrain.Nearest(np);
            }
            u.pos = np;
            if (step.sqrMagnitude > 1e-6f) u.facing = step.normalized;
        }

        void Separate()
        {
            var list = units;
            int n = list.Count;
            for (int i = 0; i < n; i++)
            {
                var a = list[i];
                if (!a.alive || a.dashT > 0 || a.IsStructure) continue;
                for (int j = i + 1; j < n; j++)
                {
                    var b = list[j];
                    if (!b.alive || b.dashT > 0 || b.IsStructure) continue;   // towers sit on the lane line: walk through, don't get stuck
                    if (a.IsChamp && b.IsChamp && a.team == b.team) continue;  // teammates pass through each other (no body-blocking in paths)
                    Vector2 d = b.pos - a.pos;
                    float min = a.radius + b.radius;
                    float sq = d.sqrMagnitude;
                    if (sq >= min * min || sq < 1e-6f) continue;
                    float dist = Mathf.Sqrt(sq);
                    Vector2 push = d / dist * (min - dist);
                    a.pos = Map.Clamp(a.pos - push * 0.5f);
                    b.pos = Map.Clamp(b.pos + push * 0.5f);
                }
            }
            // nobody ends up inside the forest (dashes, knockbacks, crowding)
            foreach (var c in units) if (c.alive && c.IsChamp && c.dashT <= 0) c.pos = Terrain.PushOut(c.pos, c.radius * 0.8f);
        }

        // ================================================================ COMBAT
        public bool InRange(Unit u, Unit t) => t != null && (t.pos - u.pos).magnitude <= u.range + t.radius + u.radius * 0.5f;
        public bool CanAttack(Unit u, Unit t) => t != null && t.alive && u.atkCd <= 0 && InRange(u, t) && !Invulnerable(t);

        public void Attack(Unit u, Unit t)
        {
            u.atkCd = u.AttackInterval;
            u.lastAttackTime = time;
            if (u.IsChamp && u.bush >= 0) u.revealT = 1.2f;
            u.facing = (t.pos - u.pos).normalized;
            float dmg = u.ad * (u.empower > 0 ? 1f + u.empower : 1f) * (u.IsChamp && u.champ.role == Role.Mage ? MageAutoMul : 1f);
            u.empower = 0;
            // crits: x1.75 (more with crit damage items), less against crit reduction
            bool crit = u.IsChamp && u.critChance > 0 && Rand < u.critChance;
            if (crit) dmg *= 1f + (u.critDmg - 1f) * (1f - t.critReduce);
            if (u.Ranged)
            {
                if (u.IsChamp) u.recover = RangedRecover;
                shots.Add(new Projectile { owner = u, team = u.team, homing = t, pos = u.pos, speed = u.IsStructure ? 12f : 10f, left = 30f, width = 0.2f, dmg = dmg, born = time, crit = crit, slow = u.buffT > 0 ? u.buffSlow : 0 });
            }
            else
            {
                Damage(u, t, dmg, null, crit);
                if (u.buffT > 0 && u.buffSlow > 0 && t.alive && !t.IsStructure) { Slow(t, u.buffSlow, 1.2f); Abilities.Count(13); }
                if (u.IsChamp) { u.recover = MeleeRecover; Emit(new SimEvent { type = Ev.Attack, a = u.pos, b = t.pos, x = u, y = t }); }
            }
        }

        /// <summary>Inner towers are shielded until the outer one in their lane falls; the core until any inner tower falls.</summary>
        public bool Invulnerable(Unit t)
        {
            if (t.stasisT > 0) return true;
            if (t.kind == Kind.Tower) return t.tier == 1 && towers[t.team, t.lane, 0].alive;
            if (t.kind == Kind.Core)
            {
                for (int l = 0; l < Map.Lanes; l++) if (!towers[t.team, l, 1].alive) return false;
                return true;
            }
            return false;
        }

        public bool MinionsNear(int team, Vector2 at, float r)
        {
            foreach (var m in minions) if (m.alive && m.team == team && (m.pos - at).sqrMagnitude < r * r) return true;
            return false;
        }

        public void Damage(Unit src, Unit dst, float raw, AbilityDef ab, bool crit = false)
        {
            if (!dst.alive || Invulnerable(dst)) return;
            // minions trade with each other slowly, like real waves: a minion stays in last-hit range longer and the
            // wave clash lasts long enough to farm (their damage to champions and towers is unchanged)
            if (src != null && src.kind == Kind.Minion && dst.kind == Kind.Minion) raw *= MinionClash;
            // armor against physical, magic resist against magic (non-champions use armor for both); pen cuts either
            bool magic = ab != null && ab.magic;
            float res = magic && dst.IsChamp ? dst.mr : dst.armor;
            if (src != null && src.IsChamp) res *= 1f - (magic ? src.magicPen : src.armorPen);
            if (dst.shredT > 0) res *= 1f - dst.shredAmt;
            float mul = 100f / (100f + Mathf.Max(0, res));
            if (dst.buffT > 0) mul *= 1f - dst.buffDR;
            if (dst.vulnT > 0) mul *= 1f + dst.vulnAmt;
            if (src != null && src.team < 2)
            {
                if (src.IsChamp)
                {
                    mul *= DrakeDamageMul(src.team);
                    if (colossusT[src.team] > 0) mul *= 1f + ColossusDamage;
                    if (src.brain != null) mul *= 1f + (ab != null ? SkillDamageSpell : SkillDamage) * (src.brain.effMech - 0.6f);
                    if (dst.IsChamp) mul *= ChampVsChamp;
                    if (dst.IsChamp && src.slot == 4) mul *= SupportDamage;
                    if (dst.IsChamp && ab == null && src.champ.role == Role.Marksman) mul *= MarksmanAutoMul;   // role targets: the carry's attacks
                    if (src.emberT > 0) mul *= 1.15f;
                    if (dst.IsStructure && colossusT[src.team] > 0) mul *= 1.4f;
                    if (dst.kind == Kind.Monster && src.brain != null) mul *= src.brain.MonsterDamage;
                    if (src.team < 2)
                    {
                        // strategy drills: the plan the coach practises works a little better
                        int st = src.team;
                        if (dst.IsStructure && src.IsChamp && src.slot == 0) mul *= 1f + 0.25f * Strat(st, ClutchLeague.Strat.SplitPush);
                        if (dst.kind == Kind.Monster && dst.camp != null && dst.camp.def.side == 2) mul *= 1f + 0.2f * Strat(st, ClutchLeague.Strat.ObjectiveRush);
                        if (dst.IsStructure && Minutes < 16f) mul *= 1f + 0.2f * Strat(st, ClutchLeague.Strat.EarlyGroup);
                        if (src.IsChamp && dst.IsChamp)
                        {
                            float tf = Strat(st, ClutchLeague.Strat.Teamfight);
                            if (tf > 0) { int near = 0; foreach (var a in teams[st]) if (a != src && a.alive && (a.pos - src.pos).sqrMagnitude < 64f) near++; if (near >= 2) mul *= 1f + 0.08f * tf; }
                            float pk = Strat(st, ClutchLeague.Strat.Picks);
                            if (pk > 0) { int theirs = 0; foreach (var e in teams[dst.team]) if (e != dst && e.alive && (e.pos - dst.pos).sqrMagnitude < 49f) theirs++; if (theirs == 0) mul *= 1f + 0.1f * pk; }
                            float sc = Strat(st, ClutchLeague.Strat.Scale);
                            if (sc > 0) mul *= Minutes > 22f ? 1f + 0.1f * sc : Minutes < 12f ? 1f - 0.04f * sc : 1f;
                        }
                    }
                }
                // towers shrug off champions who have no minions with them
                if (dst.IsStructure && !MinionsNear(src.team, dst.pos, 9f)) mul *= 0.4f;
            }
            if (dst.IsChamp && !dst.champ.Has(Tag.Frontline) && Guarded(dst)) mul *= 1f - GuardReduce;
            if (dst.IsChamp && src != null && src.kind == Kind.Tower)
            {
                // towers punish dives: heavy shots that ramp up on the same champion (+25% a shot, up to double)
                if (src.rampTarget == dst) src.ramp = Mathf.Min(0.6f, src.ramp + 0.2f); else { src.rampTarget = dst; src.ramp = 0; }
                mul *= TowerVsChamp * (1f + src.ramp) * (1f + 0.03f * Minutes);
            }
            if (dst.IsStructure && src != null && src.IsChamp) mul *= ChampVsTower;
            if (dst.IsChamp && src != null && src.IsChamp) mul *= ChampDamageMul;
            float dmg = raw * mul;
            // a mark: the marker's next hit on it detonates for extra
            if (src != null && dst.markT > 0 && dst.markBy == src && ab != BurnHit)
            {
                dmg += dst.markAmt * mul;
                dst.markT = 0;
                Emit(new SimEvent { type = Ev.Status, a = dst.pos, x = src, y = dst, u1 = (int)StatusFx.MarkPop });
            }
            if (dst.shield > 0)
            {
                float absorbed = Mathf.Min(dst.shield, dmg);
                dst.shield -= absorbed;
                dmg -= absorbed;
            }
            dst.hp -= dmg;
            dst.recentDamage += dmg;
            if (dst.plates > 0 && dst.kind == Kind.Tower) BreakPlates(src, dst);
            // cheating death: back up at a quarter health instead
            if (dst.IsChamp && dst.hp <= 0 && dst.reviveT > 0)
            {
                dst.hp = dst.maxHp * 0.25f;
                dst.reviveT = 0;
                Emit(new SimEvent { type = Ev.Status, a = dst.pos, x = src, y = dst, u1 = (int)StatusFx.Revive });
            }
            // the Ancient Drake's buff: a champion hit down to 25% or less is executed
            if (src != null && src.IsChamp && dst.IsChamp && ancientT[src.team] > 0 && dst.hp > 0 && dst.hp <= dst.maxHp * AncientExecute) { dst.hp = 0; executes[src.team]++; }
            if (dst.IsChamp) { dst.dmgTaken += dmg; if (dst.recallT > 0) dst.recallT = 0; if (dst.tpT > 0) { dst.tpT = 0; dst.tpCd = TeleportCut; } }
            if (src != null)
            {
                if (dst.IsChamp) src.dmgDealt += dmg;
                if (dst.IsChamp && src.IsChamp) { if (ab == null) AutoDmg[(int)src.champ.role] += dmg; else SpellDmg[(int)src.champ.role] += dmg; }
                if (dst.IsStructure) src.structDmg += dmg;
                if (src.cid >= 0 && dst.kind == Kind.Monster) dst.hitBy[src.cid] = time;   // who a monster may turn on (Npc.TickMonster)
                if (src.cid >= 0 && dst.IsChamp)
                {
                    dst.hitBy[src.cid] = time;
                    float fade = Mathf.Exp(-(time - dst.dmgByT) / 8f); dst.dmgByT = time;
                    for (int k = 0; k < 10; k++) dst.dmgBy[k] *= fade;
                    dst.dmgBy[src.cid] += dmg; dst.dmgTot[src.cid] += dmg;
                }
                if (src.buffT > 0 && src.buffLS > 0) Heal(src, src, dmg * src.buffLS);
                if (src.IsChamp && ab == null && src.lifesteal > 0 && !dst.IsStructure) Heal(src, src, dmg * src.lifesteal);
                if (src.IsChamp && src.grievous && dst.IsChamp) dst.grievousT = Items.GrievousTime;
                // thorns: a basic attack from a champion bounces part of its damage back as magic
                if (ab == null && src.IsChamp && dst.IsChamp && dst.thorns > 0 && src.alive) Damage(dst, src, raw * dst.thorns, ThornsHit);
                if (dst.kind == Kind.Monster && (dst.npcTarget == null || !dst.npcTarget.alive)) dst.npcTarget = src;
                if (src.IsChamp && dst.IsChamp) CallForHelp(src, dst);
            }
            Emit(new SimEvent { type = Ev.Hit, a = dst.pos, v = dmg, x = src, y = dst, crit = ab != null || crit });
            if (dst.hp <= 0 && !dst.dying) { dst.dying = true; dst.killer = src; }
        }

        /// <summary>Hitting a champion near its tower or minions makes them turn on you.</summary>
        void CallForHelp(Unit src, Unit dst)
        {
            foreach (var tw in structures)
                if (tw.alive && tw.team == dst.team && (tw.pos - src.pos).sqrMagnitude < (tw.range + 0.4f) * (tw.range + 0.4f)) { tw.npcTarget = src; tw.aggroT = 3f; }
            foreach (var m in minions)
                if (m.alive && m.team == dst.team && (m.pos - src.pos).sqrMagnitude < 25f) { m.npcTarget = src; m.aggroT = 2f; }
        }

        public bool Guarded(Unit u)
        {
            foreach (var a in teams[u.team])
                if (a != u && a.alive && a.champ.Has(Tag.Frontline) && (a.pos - u.pos).sqrMagnitude < GuardRange * GuardRange) return true;
            return false;
        }

        public void Heal(Unit src, Unit dst, float amt, AbilityDef ab = null)
        {
            if (!dst.alive) return;
            if (dst.grievousT > 0) amt *= 1f - Items.GrievousCut;
            float real = Mathf.Min(amt, dst.maxHp - dst.hp);
            if (real <= 0) return;
            dst.hp += real;
            src.healing += real;
            Emit(new SimEvent { type = Ev.Heal, a = dst.pos, v = real, x = src, y = dst, ab = ab });
        }

        public void GiveShield(Unit src, Unit dst, float amt, float dur, AbilityDef ab = null)
        {
            if (!dst.alive) return;
            dst.shield = Mathf.Max(dst.shield, amt);
            dst.shieldT = Mathf.Max(dst.shieldT, dur);
            src.shielding += amt;
            Emit(new SimEvent { type = Ev.Shield, a = dst.pos, v = amt, x = src, y = dst, ab = ab });
        }

        public void Stun(Unit src, Unit dst, float t)
        {
            if (t <= 0 || !dst.alive || dst.IsStructure) return;
            if (dst.kind == Kind.Monster && dst.camp.def.side == 2) t *= 0.3f;   // objectives shrug off most crowd control
            if (src != null && dst.IsChamp) src.ccTime += t;
            dst.stun = Mathf.Max(dst.stun, t);
            dst.dashT = 0;
            dst.recallT = 0;
            if (dst.tpT > 0) { dst.tpT = 0; dst.tpCd = TeleportCut; }
            dst.vel = Vector2.zero;
        }

        /// <summary>Damage over time, ticked twice a second (TickChamp).</summary>
        public static readonly AbilityDef BurnHit = new AbilityDef { name = "Burn", magic = true };

        /// <summary>Takes crowd control off a unit (cleanse).</summary>
        public void Cleanse(Unit u)
        {
            bool had = u.stun > 0 || u.slowT > 0 || u.rootT > 0 || u.silenceT > 0 || u.fearT > 0 || u.charmT > 0 || u.burnT > 0 || u.tauntBy != null;
            u.stun = 0; u.slowT = 0; u.rootT = 0; u.silenceT = 0; u.fearT = 0; u.charmT = 0; u.burnT = 0; u.tauntBy = null; u.tauntT = 0;
            if (had) Emit(new SimEvent { type = Ev.Status, a = u.pos, y = u, u1 = (int)StatusFx.Cleanse });
        }

        public void Slow(Unit dst, float amt, float dur)
        {
            if (amt <= 0 || dst.IsStructure) return;
            dst.slowAmt = Mathf.Max(dst.slowT > 0 ? dst.slowAmt : 0, amt);
            dst.slowT = Mathf.Max(dst.slowT, dur);
        }

        /// <summary>Tests only: every death with its killer.</summary>
        public static System.Action<Unit, Unit> TestKill;

        void Kill(Unit src, Unit dst)
        {
            if (over) return;
            TestKill?.Invoke(src, dst);
            dst.alive = false;
            dst.hp = 0;
            switch (dst.kind)
            {
                case Kind.Minion:
                {
                    if (src != null && src.IsChamp) { GiveGold(src, dst.rangedNpc ? RangedGold : MeleeGold); src.cs++; }
                    ShareXp(1 - dst.team, dst.pos, dst.rangedNpc ? RangedXp : MeleeXp);
                    break;
                }
                case Kind.Monster:
                {
                    var c = dst.camp;
                    c.up = false;
                    var k = c.def.kind;
                    c.respawnAt = time + (k == CampKind.Small ? 75 : k == CampKind.Drake ? (c.elder ? 240f : DrakeRespawn) : k == CampKind.Colossus ? 240 : 120);
                    int team = src != null && src.team < 2 ? src.team : -1;
                    float objBounty = 0;
                    if (team >= 0)
                    {
                        bool epic = k == CampKind.Drake || k == CampKind.Colossus;
                        if (k == CampKind.Drake) drakesTaken[team]++;
                        if (src.IsChamp) { GiveGold(src, (k == CampKind.Small ? 45 : 80) * (epic ? 1f : CampGoldMul)); src.cs += k == CampKind.Small ? 2 : 4; }
                        ShareXp(team, dst.pos, k == CampKind.Small ? 55 * CampXpMul : epic ? 200 : 110 * CampXpMul, 9f);
                        if (k == CampKind.BuffGrove && src.IsChamp) src.groveT = 90f;
                        if (k == CampKind.BuffEmber && src.IsChamp) src.emberT = 90f;
                        if (k == CampKind.Drake && c.elder) { ancientT[team] = AncientTime; foreach (var a in teams[team]) GiveGold(a, 120); }
                        else if (k == CampKind.Drake) { drakes[team] = Mathf.Min(4, drakes[team] + 1); foreach (var a in teams[team]) { GiveGold(a, 60); RefreshStats(a); } }
                        if (k == CampKind.Colossus) { colossusT[team] = ColossusTime; foreach (var a in teams[team]) GiveGold(a, 100); }
                        if (epic) objBounty = PayObjBounty(team);
                        if (c.def.side == 2) { foreach (var a in teams[team]) a.brain.Mood(0.2f); foreach (var a in teams[1 - team]) a.brain.Mood(-0.12f); if (firstBigObj[team] < 0) firstBigObj[team] = time; }
                    }
                    Emit(new SimEvent { type = Ev.CampDown, a = dst.pos, x = src, y = dst, u1 = team, v = (int)k, r = objBounty });
                    break;
                }
                case Kind.Tower:
                {
                    int team = 1 - dst.team;
                    towersTaken[team]++;
                    float tb = PayObjBounty(team);
                    foreach (var a in teams[team]) { GiveGold(a, 150); a.brain.Mood(0.15f); }
                    foreach (var a in teams[1 - team]) a.brain.Mood(-0.1f);
                    Emit(new SimEvent { type = Ev.TowerDown, a = dst.pos, x = src, y = dst, u1 = team, r = tb });
                    break;
                }
                case Kind.Core:
                    EndMatch(1 - dst.team);
                    break;
                case Kind.Champion:
                    ChampDied(src, dst);
                    if (duel) EndMatch(1 - dst.team);   // a lab duel ends on the first death (MatchSim.Duel.cs)
                    break;
            }
        }

        /// <summary>How long after an enemy champion's last hit a death still counts as their kill (or an assist).</summary>
        public const float CreditWindow = 8f;

        void ChampDied(Unit src, Unit dst)
        {
            dst.deaths++;
            foreach (var e in teams[1 - dst.team]) if (e.alive && e.brain.GankTarget == dst && (e.pos - dst.pos).sqrMagnitude < 144f) { gankKills[e.team]++; break; }
            if (dst.brain.GankTarget != null) gankDeaths[dst.team]++;
            // short deaths early, long ones late: a won late teamfight can end the game
            dst.respawn = Mathf.Min(60f, RespawnBase + dst.level * RespawnPerLevel + Mathf.Max(0f, Minutes - RespawnFrom) * RespawnPerMin);
            dst.shield = 0; dst.stun = 0; dst.dashT = 0; dst.stealth = 0; dst.tauntBy = null; dst.recallT = 0; dst.tpT = 0;
            ClearEffects(dst);
            // reset on kill: the ability that just landed comes straight back
            if (src != null && src.IsChamp && src.lastAb != null && src.lastAb.resetOnKill && time - src.lastAbT < 2.5f)
            {
                if (src.lastAb == src.champ.ult) src.ultCd = 0; else if (src.lastAb == src.champ.skill2) src.skill2Cd = 0; else src.skillCd = 0;
                Emit(new SimEvent { type = Ev.Status, a = src.pos, y = src, u1 = (int)StatusFx.Reset });
            }
            int scorer = 1 - dst.team;
            if (src == null || !src.IsChamp || src.team != scorer)
            {
                // tower, minion, monster or fountain: credit the last champion who hit them, if recent
                float best = -99; Unit last = null;
                foreach (var e in teams[scorer]) if (dst.hitBy[e.cid] > best) { best = dst.hitBy[e.cid]; last = e; }
                src = last != null && time - best < CreditWindow ? last : null;
            }
            // an execution (no enemy champion hit them in the last CreditWindow s) is a death, not a kill for the
            // other team (2026-11-24, user): no team kill, no bounty, no assists
            if (src != null) score[scorer]++;
            float shut = src != null ? Shutdown(dst) + KillBounty(scorer) : 0f;
            // someone who keeps dying is worth less each time (they stop feeding the lead)
            float cheap = Mathf.Max(DeathStreakFloor, 1f - DeathStreakCut * Mathf.Max(0, dst.dstreak - 1));
            float bounty = (250 * cheap + shut) * KillGoldMul;
            if (shut > 0) shutdowns[scorer]++;
            dst.streak = 0; dst.dstreak++;
            // catching up: a kill on someone higher level teaches more
            float catchUp = src != null ? Mathf.Min(CatchUpXpMax, 1f + CatchUpXp * Mathf.Max(0, dst.level - src.level)) : 1f;
            if (src != null) { src.kills++; src.streak++; src.dstreak = 0; GiveGold(src, bounty); GiveXp(src, (90 + 35 * dst.level) * KillXpMul * catchUp); src.brain.Mood(0.35f); }
            dst.brain.Mood(-0.45f);
            var helpers = src == null ? new List<Unit>() : teams[scorer].Where(e => e != src && time - dst.hitBy[e.cid] < CreditWindow).ToList();
            if (src != null && helpers.Count == 0) src.soloKills++;
            killLog.Add(new Vector3Int(Mathf.RoundToInt(time * 10f), src != null ? src.cid : -1, dst.cid));
            foreach (var h in helpers) { h.assists++; h.dstreak = 0; GiveGold(h, (120f / Mathf.Max(1, helpers.Count) + 40) * cheap); GiveXp(h, (50 + 20 * dst.level) * Mathf.Min(CatchUpXpMax, 1f + CatchUpXp * Mathf.Max(0, dst.level - h.level))); h.brain.Mood(0.15f); }
            Emit(new SimEvent { type = Ev.Kill, a = dst.pos, x = src, y = dst, u1 = src?.cid ?? -1, u2 = dst.cid, r = shut });
        }

        void ClearEffects(Unit u)
        {
            u.rootT = u.silenceT = u.fearT = u.charmT = u.stasisT = u.reviveT = u.burnT = u.vulnT = u.shredT = u.markT = 0;
            u.forceBy = null; u.burnBy = null; u.markBy = null;
            u.charge[0] = u.charge[1] = u.charge[2] = 0;
        }

        void Respawn(Unit u)
        {
            u.alive = true;
            u.hp = u.maxHp;
            u.pos = Map.Spawn(u.team, u.slot);
            u.slowT = 0; u.stun = 0; u.buffT = 0; u.hasteT = 0; u.shield = 0; u.recentDamage = 0;
            ClearEffects(u);
            for (int k = 0; k < 10; k++) { u.hitBy[k] = -99; u.dmgBy[k] = 0; u.dmgTot[k] = 0; }
            u.brain.OnRespawn();
            Emit(new SimEvent { type = Ev.Respawn, a = u.pos, x = u, u1 = u.cid });
        }

        // ================================================================ WARDS / SWEEPER / SMITE
        public bool PlaceWard(Unit u, Vector2 at)
        {
            if (u.wardCharges <= 0) return false;
            u.wardCharges--;
            if (u.wardCharges < u.wardMax && u.wardCd <= 0) u.wardCd = u.wardRecharge;
            // a team keeps at most 3 wards per player out; the oldest goes
            int mine = 0; Ward oldest = null;
            foreach (var w in wards) if (w.owner == u) { mine++; if (oldest == null || w.expire < oldest.expire) oldest = w; }
            if (mine >= 3 && oldest != null) oldest.dead = true;
            wards.Add(new Ward { team = u.team, pos = at, expire = time + Vision.WardLife, owner = u });
            wardsPlaced[u.team]++;
            Emit(new SimEvent { type = Ev.Ward, a = at, x = u, u1 = u.team });
            return true;
        }

        /// <summary>Clears enemy wards round the user and reveals anyone hiding in a bush there.</summary>
        public int Sweep(Unit u)
        {
            if (!u.hasSweeper || u.sweepCd > 0) return 0;
            u.sweepCd = u.slot == 4 ? 40f : 55f;
            int n = 0;
            foreach (var w in wards)
                if (!w.dead && w.team != u.team && (w.pos - u.pos).sqrMagnitude < Vision.SweepRadius * Vision.SweepRadius) { w.dead = true; n++; wardsSwept[u.team]++; Emit(new SimEvent { type = Ev.Sweep, a = w.pos, x = u, v = 1 }); }
            foreach (var e in teams[1 - u.team])
                if (e.alive && (e.pos - u.pos).sqrMagnitude < Vision.SweepRadius * Vision.SweepRadius) e.revealT = Mathf.Max(e.revealT, 2f);
            Emit(new SimEvent { type = Ev.Sweep, a = u.pos, x = u, r = Vision.SweepRadius });
            return n;
        }

        public float SmiteDamage(Unit u) => 400f + 40f * u.level;

        public bool Smite(Unit u, Unit monster)
        {
            if (!u.hasSmite || u.smiteCharges <= 0 || u.smiteCd > 0 || monster == null || !monster.alive || monster.kind != Kind.Monster) return false;
            if ((monster.pos - u.pos).sqrMagnitude > 25f) return false;
            u.smiteCd = 1f;
            if (u.smiteCharges == Unit.SmiteMax) u.smiteRecharge = Unit.SmiteRechargeTime;
            u.smiteCharges--;
            Emit(new SimEvent { type = Ev.Smite, a = monster.pos, x = u, y = monster });
            // true damage: ignores armour
            float dmg = SmiteDamage(u);
            monster.hp -= dmg;
            monster.recentDamage += dmg;
            if (monster.npcTarget == null) monster.npcTarget = u;
            Emit(new SimEvent { type = Ev.Hit, a = monster.pos, v = dmg, x = u, y = monster, crit = true });
            if (monster.hp <= 0 && !monster.dying) { monster.dying = true; monster.killer = u; if (monster.camp != null && monster.camp.def.side == 2) bigSmites[u.team]++; }
            return true;
        }

        // ================================================================ DASH / SHOTS / ZONES
        public void StartDash(Unit u, Vector2 to, float speed, AbilityDef ab, Unit target)
        {
            float dist = (to - u.pos).magnitude;
            u.dashFrom = u.pos;
            u.dashTo = Map.Clamp(to);
            u.dashT = Mathf.Max(0.05f, dist / speed);
            u.dashTotal = u.dashT;
            u.dashAb = ab;
            u.dashTarget = target;
            Emit(new SimEvent { type = Ev.Dash, a = u.pos, b = u.dashTo, x = u, ab = ab });
        }

        void StepDash(Unit u)
        {
            float step = Mathf.Min(1f, Dt / u.dashT);
            Vector2 d = u.dashTo - u.pos;
            u.vel = d / Mathf.Max(Dt, u.dashT);
            u.pos = Map.Clamp(u.pos + d * step);
            if (d.sqrMagnitude > 1e-4f) u.facing = d.normalized;
            u.dashT -= Dt;
            if (u.dashT <= 0)
            {
                u.dashT = 0;
                u.vel = Vector2.zero;
                if (u.dashAb != null) Abilities.OnDashLand(this, u, u.dashAb, u.dashTarget);
                u.dashAb = null;
                u.dashTarget = null;
            }
        }

        /// <summary>Is this point inside an enemy wind wall (AbilityDef.blockShots)?</summary>
        bool Blocked(int team, Vector2 p)
        {
            foreach (var z in zones) if (z.blocker && z.team != team && (p - z.pos).sqrMagnitude < z.radius * z.radius) return true;
            return false;
        }

        void StepShot(Projectile s)
        {
            if (s.owner != null && (s.owner.IsChamp) && Blocked(s.team, s.pos)) { Abilities.Count(8); s.dead = true; Emit(new SimEvent { type = Ev.Dodge, a = s.pos }); return; }
            if (s.homing != null)
            {
                if (!s.homing.alive) { s.dead = true; return; }
                Vector2 d = s.homing.pos - s.pos;
                float dist = d.magnitude;
                if (dist <= s.speed * Dt + s.homing.radius * 0.5f)
                {
                    s.dead = true;
                    Damage(s.owner, s.homing, s.dmg, null, s.crit);
                    if (s.slow > 0 && s.homing.alive && !s.homing.IsStructure) { Slow(s.homing, s.slow, 1.2f); Abilities.Count(13); }
                    return;
                }
                s.pos += d / dist * s.speed * Dt;
                return;
            }
            s.pos += s.dir * s.speed * Dt;
            s.left -= s.speed * Dt;
            foreach (var e in Hostiles(s.owner))
            {
                if (s.hit.Contains(e)) continue;
                if ((e.pos - s.pos).sqrMagnitude > (e.radius + s.width) * (e.radius + s.width)) continue;
                s.hit.Add(e);
                Abilities.OnShotHit(this, s, e);
                if (!s.ab.pierce) { s.dead = true; return; }
            }
            if (s.left <= 0 && s.ab.returns && !s.returned && s.owner.alive)
            {
                // a boomerang: comes back to the caster, hitting everything again on the way
                s.returned = true;
                Vector2 back = s.owner.pos - s.pos;
                s.left = back.magnitude;
                s.dir = back.sqrMagnitude > 1e-4f ? back.normalized : -s.dir;
                s.hit.Clear();
                return;
            }
            if (s.left <= 0 || Mathf.Abs(s.pos.x) > Map.Half || Mathf.Abs(s.pos.y) > Map.Half) s.dead = true;
        }

        void StepZone(ZoneFx z)
        {
            if (z.blocker)
            {
                // a wind wall: nothing to hit, it just stands there (StepShot checks it) and shows itself
                z.lingerT -= Dt; z.tickT -= Dt;
                if (z.tickT <= 0) { z.tickT = 0.5f; Emit(new SimEvent { type = Ev.Pulse, a = z.pos, r = z.radius, x = z.owner, ab = z.ab }); }
                if (z.lingerT <= 0) z.dead = true;
                return;
            }
            if (z.lingerT > 0)
            {
                // a field that stays: burns everyone inside twice a second
                z.lingerT -= Dt; z.tickT -= Dt;
                if (z.tickT <= 0) { z.tickT = 0.5f; Abilities.Tick(this, z); }
                if (z.lingerT <= 0) z.dead = true;
                return;
            }
            z.timer -= Dt;
            if (z.trap)
            {
                // armed: goes off the moment an enemy champion steps in, or fizzles
                bool tripped = false;
                foreach (var e in teams[1 - z.team]) if (e.alive && e.stasisT <= 0 && (e.pos - z.pos).sqrMagnitude <= (z.radius + e.radius * 0.5f) * (z.radius + e.radius * 0.5f)) { tripped = true; break; }
                if (!tripped) { if (z.timer <= 0) z.dead = true; return; }
                z.trap = false;
            }
            else if (z.timer > 0) return;
            Abilities.Detonate(this, z);
            if (z.ab.linger > 0 && !z.weak) { z.lingerT = z.ab.linger; z.tickT = 0.5f; }
            else z.dead = true;
        }

        // ================================================================ END
        void CheckEnd()
        {
            if (over || time < TimeCap) return;
            // time's up: most towers, then kills, then gold
            int w;
            if (towersTaken[0] != towersTaken[1]) w = towersTaken[0] > towersTaken[1] ? 0 : 1;
            else if (score[0] != score[1]) w = score[0] > score[1] ? 0 : 1;
            else w = TeamGold(0) >= TeamGold(1) ? 0 : 1;
            EndMatch(w);
        }

        void EndMatch(int w)
        {
            if (over) return;
            over = true;
            winner = w;
            Emit(new SimEvent { type = Ev.End, u1 = w });
        }

        public float TeamGold(int t) => teams[t].Sum(u => u.gold);

        /// <summary>The extra gold on this champion's head right now (0 for most): kill streak + how far above the
        /// game's average champion their gold is.</summary>
        public float Shutdown(Unit u)
        {
            if (u == null || !u.IsChamp) return 0f;
            float avg = avgGold;
            float b = ShutdownPerKill * Mathf.Max(0, u.streak - 1) + ShutdownGoldShare * Mathf.Max(0f, u.gold - ShutdownFedOver * avg);
            return b < 50f ? 0f : Mathf.Min(ShutdownCap, Mathf.Round(b / 10f) * 10f);
        }

        /// <summary>What this team gets (all of it, shared out) for its next tower, drake or Colossus: 0 unless it is
        /// ObjBountyFrom or more gold behind.</summary>
        public float ObjBounty(int team)
        {
            float gap = TeamGold(1 - team) - TeamGold(team);
            if (gap < ObjBountyFrom) return 0f;
            return Mathf.Min(ObjBountyCap, Mathf.Round(gap * ObjBountyShare / 50f) * 50f);
        }

        float avgGold;   // the average champion's gold this tick (Shutdown)

        /// <summary>Plates still on this tower (none after PlatesUntil).</summary>
        public int PlatesOn(Unit tw) => time < PlatesUntil ? tw.plates : 0;

        /// <summary>A kill by a team ObjBountyFrom or more gold behind pays KillBountyShare of the gap on top (at most KillBountyCap).</summary>
        public float KillBounty(int team)
        {
            float gap = TeamGold(1 - team) - TeamGold(team);
            if (gap < ObjBountyFrom) return 0f;
            return Mathf.Min(KillBountyCap, Mathf.Round(gap * KillBountyShare / 10f) * 10f);
        }

        float PayObjBounty(int team)
        {
            float b = ObjBounty(team);
            if (b <= 0) return 0f;
            foreach (var a in teams[team]) GiveGold(a, b / teams[team].Count);
            bountyGold[team] += b;
            return b;
        }

        /// <summary>Plates fall as an outer tower loses health (and all at once at PlatesUntil, for nothing).</summary>
        void BreakPlates(Unit src, Unit tw)
        {
            if (time >= PlatesUntil) { tw.plates = 0; return; }
            int left = Mathf.Max(0, Mathf.CeilToInt(tw.hp / tw.maxHp * (PlateCount + 1)) - 1);
            int team = 1 - tw.team;
            while (tw.plates > left)
            {
                tw.plates--;
                platesTaken[team]++;
                var near = teams[team].Where(a => a.alive && (a.pos - tw.pos).sqrMagnitude < PlateShare * PlateShare).ToList();
                if (near.Count == 0 && src != null && src.IsChamp) near.Add(src);
                foreach (var a in near) GiveGold(a, PlateGold / near.Count);
                Emit(new SimEvent { type = Ev.Plate, a = tw.pos, x = src, y = tw, u1 = team, u2 = tw.plates, v = near.Count > 0 ? PlateGold : 0 });
            }
        }

        /// <summary>The raw performance number behind MVP and game scores.</summary>
        public float RawScore(Unit u) => u.kills * 3 + u.assists * 1.5f - u.deaths * 1.5f + u.dmgDealt / 1500f + (u.healing + u.shielding) / 1200f
                                         + u.ccTime * 0.3f + u.structDmg / 2500f + u.cs * 0.03f + (u.team == winner ? 3 : 0);

        public Unit Mvp()
        {
            Unit best = null; float bs = float.MinValue;
            foreach (var u in teams[0].Concat(teams[1]))
            {
                float s = RawScore(u);
                if (s > bs) { bs = s; best = u; }
            }
            return best;
        }

        /// <summary>
        /// Game score 1-10 for one champion: 6 is the average of the ten players in that game, each standard deviation
        /// above or below is 1.5 points. Relative to the game, so short stomps and long games rate alike.
        /// </summary>
        public float GameScore(Unit u)
        {
            var all = teams[0].Concat(teams[1]).ToList();
            float mean = all.Average(x => RawScore(x));
            float sd = Mathf.Sqrt(all.Average(x => (RawScore(x) - mean) * (RawScore(x) - mean)));
            return Mathf.Clamp(6f + 1.5f * (RawScore(u) - mean) / Mathf.Max(1f, sd), 1f, 10f);
        }

        /// <summary>Plays a whole match with no view (league games, tests).</summary>
        public void RunToEnd()
        {
            recordEvents = false;
            int guard = 0, max = (int)(TimeCap / Dt) + 100;
            while (!over && guard++ < max) Step();
        }
    }
}
