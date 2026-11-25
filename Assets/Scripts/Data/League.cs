using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace ClutchLeague
{
    /// <summary>Trainable player stats (40-99). Every player has all of them; their main role decides which are strong.</summary>
    public enum Stat { CS, Harass, Roam, Pathing, Smiting, Ganking, Warding, SkillHit, SkillDodge, Focus, Attitude }

    /// <summary>Rolled when a player is generated; can't be trained.</summary>
    public enum Playstyle { Even, Aggressive, Passive }
    public enum Pref { Carry, Support, Poke, Melee }

    [Serializable]
    public class PlayerData
    {
        public const int StatCount = 11;
        public static readonly string[] StatName = { "CS", "Harass", "Roam", "Pathing", "Smiting", "Ganking", "Warding", "Skill hit", "Skill dodge", "Focus", "Attitude" };
        public static readonly string[] StatShort = { "CS", "HAR", "ROAM", "PATH", "SMITE", "GANK", "WARD", "HIT", "DODGE", "FOC", "ATT" };
        public static readonly Stat[] Laner = { Stat.CS, Stat.Harass, Stat.Roam, Stat.SkillHit, Stat.SkillDodge, Stat.Focus, Stat.Attitude };
        public static readonly Stat[] Jungler = { Stat.Pathing, Stat.Smiting, Stat.Ganking, Stat.SkillHit, Stat.SkillDodge, Stat.Focus, Stat.Attitude };
        public static readonly Stat[] Supporter = { Stat.Warding, Stat.Harass, Stat.Roam, Stat.SkillHit, Stat.SkillDodge, Stat.Focus, Stat.Attitude };
        public static Stat[] RoleStats(int slot) => slot == 1 ? Jungler : slot == 4 ? Supporter : Laner;

        /// <summary>
        /// Only a role's seven stats exist for it (2026-11-25, user: "remove ganking, warding and pathing from laners ...
        /// remove cs and harass from roles that don't need it so stats aren't just wasted"): training, rookies' starting
        /// points and aging only touch them. Where the match AI still needs a reading outside the seven, it reads the
        /// role's stand-in: laners ward by Roam (map sense), junglers ward by Pathing, read the map (Roam) and harass by
        /// Ganking and last-hit by Pathing, supports last-hit by Harass and path / gank by Roam; nobody but a jungler
        /// smites, so Smiting falls back on Focus.
        /// </summary>
        public static Stat StandIn(int slot, Stat st)
        {
            var rs = RoleStats(slot);
            if (Array.IndexOf(rs, st) >= 0) return st;
            switch (st)
            {
                case Stat.Warding: return slot == 1 ? Stat.Pathing : Stat.Roam;
                case Stat.Roam: return Stat.Ganking;                                   // only junglers lack it
                case Stat.Pathing: case Stat.Ganking: return slot == 1 ? st : Stat.Roam;
                case Stat.CS: return slot == 1 ? Stat.Pathing : Stat.Harass;
                case Stat.Harass: return Stat.Ganking;                                 // only junglers lack it
                default: return Stat.Focus;                                            // Smiting
            }
        }

        public int id;
        public string name;
        public int[] stats = new int[StatCount];
        public Playstyle style;
        public Pref pref;
        public int age;
        public int stars = 3;            // potential 1-5: sets weekly growth rolls and how high they can go (most are 3)
        public int shotcall;             // 1-100, rolled once, never trained: how often they make the team's calls
        public bool lateBloomer;         // rare: keeps growing until 30 and ages four years later
        public int[] cap = new int[StatCount];   // ceiling per stat (hidden; scouts and analysts can read it)
        public float growthBank;         // fractional growth points carried to next week
        public bool retired;
        public int[] mastery;            // per champion, 0-100
        public int fans;                 // the player's own fanbase (Streaming): grows from streams and how they play
        public int salary;
        public int teamIdx = -1;         // -1 = free agent
        // what they want this window (Transfers.Prepare)
        public int askSalary, patience, walkedFrom = -1, feeAsk, clubPatience;
        public bool wantsStarter, raised, feeRaised;
        // loyalty and contract
        public int loyalty = 50;         // 0-100: high = re-signs cheaply and patiently; under 25 = asks to leave
        public int contractYears;        // seasons left; 0 at the window = contract up (re-sign or they leave)
        public bool expiring, wantsOut, blocked;   // blocked = not for sale (set by their club)
        // requests (Requests.cs)
        public int promiseChamp = -1, promiseWeeks, restWeeks, moodWeek;   // moodWeek: +1 fresh / -1 tired for this week's match
        public bool promiseKept;
        public float greed;
        public int region;               // home region (free agents are listed there)
        public int position;             // main lane slot: 0 top, 1 jungle, 2 mid, 3 bot, 4 support
        public int focus;                // training focus: a Stat index, or StatCount = a champion's mastery
        public int focusChamp;
        // career
        public int games, kills, deaths, assists, mvps, soloKills;
        public int titles;             // titles won on a roster (Records: regional, Worlds, Challenger Cup, Contenders Cup)
        public float peakOvr;          // best overall reached (Hall of Fame)
        // this season (reset in NewSeason): read by the Standings page's season leaders
        public int sGames, sKills, sDeaths, sAssists, sSolo, sMvps;
        public float sScore;             // sum of game scores (1-10); average = sScore / sGames
        public float SeasonAvgScore => sGames > 0 ? sScore / sGames : 0f;
        // training history (Growth.Tracked): what last week's training gave, and the last 8 weeks
        public int[] gainLast = new int[StatCount];      // per stat, last training week
        public int newSeason = -1;                        // the season they joined the free-agent pool (League.SeasonIntake; "NEW" tag)
        public int masteryGainLast;                      // champion mastery from last week's practice
        public List<int> gainLog = new List<int>();      // stat points gained per training week, newest last (max 8)
        public List<float> ovrLog = new List<float>();   // lane overall at the end of each of those weeks

        public int this[Stat st] { get => stats[(int)st]; set => stats[(int)st] = Mathf.Clamp(value, 0, 100); }

        /// <summary>How good this player is in a lineup slot: the role's own three stats count most, then hit / dodge, then focus / attitude.</summary>
        public float RoleOverall(int slot)
        {
            var rs = RoleStats(slot);
            float sum = 0, w = 0;
            for (int i = 0; i < rs.Length; i++)
            {
                float k = i < 3 ? 1.25f : i < 5 ? 1f : 0.65f;
                sum += this[rs[i]] * k; w += k;
            }
            return sum / w;
        }

        public float Overall => RoleOverall(position);
        public string StyleName => style == Playstyle.Even ? "Even" : style.ToString();
        public string PrefName => pref + " pref";

        /// <summary>Does a champion suit this player's preference (they learn it faster)?</summary>
        public bool Prefers(ChampDef c)
        {
            switch (pref)
            {
                case Pref.Carry: return c.role == Role.Marksman || c.role == Role.Mage || c.role == Role.Assassin;
                case Pref.Support: return c.role == Role.Support || c.Plays(4);
                case Pref.Poke: return c.Ranged;
                default: return !c.Ranged;
            }
        }
        public string Tier => TierOf(Overall);
        public static string TierOf(float o) => o >= 86 ? "S" : o >= 78 ? "A" : o >= 68 ? "B" : o >= 58 ? "C" : "D";
        // young players with room to grow are worth more than their stats today
        public int Value => Mathf.RoundToInt(Mathf.Pow(Mathf.Max(1, Overall - 35 + Mathf.Max(0, 23 - age) * (0.6f + 0.35f * stars)), 2f) * 1.6f + 40);

        public int BestChamp()
        {
            int b = 0;
            for (int i = 1; i < mastery.Length; i++) if (mastery[i] > mastery[b]) b = i;
            return b;
        }

        public List<int> TopChamps(int n) =>
            Enumerable.Range(0, mastery.Length).OrderByDescending(i => mastery[i]).Take(n).ToList();

        /// <summary>Mastery 75+ is a mastered champion; nobody holds more than MaxMastered at a time.</summary>
        public const int MasterLine = 75, MaxMastered = 3;
        public int MasteredCount() { int n = 0; foreach (var m in mastery) if (m >= MasterLine) n++; return n; }

        /// <summary>
        /// At most MaxMastered champions at master level: when another one gets there, the weakest of the others
        /// slips to just under the line (never `keep`, the one being practised).
        /// </summary>
        public void KeepMasteryCap(int keep = -1)
        {
            if (mastery == null) return;
            while (MasteredCount() > MaxMastered)
            {
                int low = -1;
                for (int i = 0; i < mastery.Length; i++) if (mastery[i] >= MasterLine && i != keep && (low < 0 || mastery[i] < mastery[low])) low = i;
                if (low < 0) break;
                mastery[low] = MasterLine - 1;
            }
        }
    }

    [Serializable]
    public class TeamData
    {
        public string name, tag;
        public float r, g, b;
        public List<int> roster = new List<int>(); // player ids; first TeamSize are starters
        public List<int> academy = new List<int>();   // your academy (Academy): your club's, not on the roster
        public int academyW, academyL;                 // this season's academy league record
        public List<CoachData> coaches = new List<CoachData>();   // up to CoachData.Max; the first is the head coach
        /// <summary>The org's coaching as one: for each stat, the best coach's number.</summary>
        public CoachData coach => CoachData.Composite(coaches);
        public int region;
        public int div;                  // 0 = Division 1, 1 = Division 2 (bottom two / top two swap each season)
        public OrgData org = new OrgData();
        public int gold;
        public int fans;
        public int wins, losses, gameWins, gameLosses;
        // what scouts can learn about a team this season (full matches only)
        public int[] champPicks;
        public int seasonGames, earlyObjs;
        public int titles;
        public int intlTitles;           // World Championship / Challenger Cup wins

        public Color Color => new Color(r, g, b);
    }

    [Serializable]
    public class Fixture
    {
        public int week, a, b, region, div;
        public bool played;
        public int sa, sb;     // games won
        public string stage;   // "", "Semifinal", "Final"
        public int bo;         // best of, when the stage doesn't decide it (Contenders Cup); 0 = by stage
        public int vote;       // % of fans who picked team a, kept when it's played (Media); 0 = not yet
    }

    [Serializable]
    public class ChampStat { public int picks, wins, bans; }

    /// <summary>A club's offer for one of your players during the window.</summary>
    [Serializable]
    public class Bid { public int player, team, fee; }

    /// <summary>A scouting trip: what kind of player to look for, and for how long.</summary>
    [Serializable]
    public class ScoutTask
    {
        public bool active;
        public int role = -1;        // -1 any
        public int region = -1;      // -1 any
        public int maxAge = 30;
        public int weeksLeft;
    }

    /// <summary>What the scout reported about a player (estimates: a poor eye gets them wrong).</summary>
    [Serializable]
    public class ScoutNote
    {
        public int player;
        public int estNow, estPeak;  // estimated overall now and at their ceiling
        public int week, season;
    }

    [Serializable]
    public class LeagueSave
    {
        public int version = 5;
        public int seed;
        public int season = 1, week = 1;
        public int phase;      // 0 regular season, 1 playoffs, 2 season over, 3 transfer window (off-season)
        public List<Bid> bids = new List<Bid>();   // other clubs' offers for your players this window
        public List<PlayerRequest> requests = new List<PlayerRequest>();   // your players' open requests
        public int windowWeek;
        public int myTeam = -1;
        public OwnerData owner = new OwnerData();
        public CareerSettings settings = new CareerSettings();
        public List<PlayerData> players = new List<PlayerData>();
        public List<TeamData> teams = new List<TeamData>();
        public List<Fixture> fixtures = new List<Fixture>();
        public List<ChampStat> meta = new List<ChampStat>();
        public List<string> news = new List<string>();
        public List<RecordEntry> records = new List<RecordEntry>();   // the record book (Records)
        public List<HallEntry> hall = new List<HallEntry>();           // the Hall of Fame
        public List<Goal> goals = new List<Goal>();                    // this season's board and sponsor goals (Objectives)
        public List<CoachData> staffPool = new List<CoachData>();   // staff without a team
        // the living game
        public List<float> patchPower = new List<float>();
        public bool growthV2;   // slower growth with a taper (Growth.Pace / Taper); old saves get room once (Growth.RoomForOldSaves)
        public List<PatchChange> patchLog = new List<PatchChange>();   // every concrete patch change, in order (Patches)
        public int patch;
        public string patchNotes = "";
        public List<int> newChampSeeds = new List<int>();
        public int baseChamps;        // size of the base roster when saved (0 = before wave 3: 30)
        public List<string> seedOrder = new List<string>();      // playoff seeds per region
        public List<string> d2Seeds = new List<string>();        // Contenders Cup seeds per region (Cups)
        public string d2Paid = "";                                // regions whose Contenders Cup has paid out this season
        public int reportWeek, reportFans;                         // Clutch Daily's last season report (Media)
        public int allStarSeason;                                  // the season the All-Star break was last held (AllStars)
        public string scrimOffers = "", scrimKey = "";              // this week's scrim offers (Scrims)
        public string worldsSeeds = "", cupSeeds = "";           // international events this season (Internationals)
        public List<SoloAccount> soloq = new List<SoloAccount>();        // ranked solo queue accounts, every server (SoloQueue)
        public List<SoloRegion> soloRegions = new List<SoloRegion>();    // each server's champion stats
        public float sfx = 0.8f, music = 0.5f;
    }

    /// <summary>The league: generation, schedule, standings, economy, training, save / load.</summary>
    public static class League
    {
        public const int TeamSize = 5;
        public const int RosterMax = 7;
        public const int WeeklyIncomePerFan = 1;
        public const int WinBonus = 250;
        public const float SalaryRate = 0.025f;   // weekly salary = this x signing value

        public static LeagueSave S;
        static System.Random rng;

        public static string SavePath => Path.Combine(Application.persistentDataPath, "clutch_save.json");
        public static bool HasSave
        {
            get
            {
                try { return File.Exists(SavePath) && File.ReadAllText(SavePath).Contains("\"version\":5"); }
                catch { return false; }
            }
        }

        /// <summary>One line about the saved career for the title screen ("Vanta Owls - NA Division 1 - Season 2, week 3 - 4-1"), or null.</summary>
        public static string SaveSummary()
        {
            try
            {
                if (!HasSave) return null;
                var s = JsonUtility.FromJson<LeagueSave>(File.ReadAllText(SavePath));
                if (s == null || s.myTeam < 0 || s.myTeam >= s.teams.Count) return null;
                var t = s.teams[s.myTeam];
                string ph = s.phase == 0 ? $"week {s.week}" : s.phase == 1 ? "playoffs" : s.phase == 4 ? "internationals" : s.phase == 3 ? "transfer window" : "season over";
                return $"{t.name}  ·  {Regions.Code[t.region]} {Regions.DivName[t.div]}  ·  Season {s.season}, {ph}  ·  {t.wins}-{t.losses}";
            }
            catch { return null; }
        }

        public static PlayerData P(int id) => S.players[id];
        public static TeamData T(int i) => S.teams[i];
        public static TeamData Mine => S.teams[S.myTeam];
        public static int Weeks => Regions.TeamsPer - 1;
        public static int MyRegion => S.myTeam >= 0 ? S.teams[S.myTeam].region : 0;
        public static int MyDiv => S.myTeam >= 0 ? S.teams[S.myTeam].div : 0;
        /// <summary>A region's Division 1 (the league that has playoffs and titles).</summary>
        public static IEnumerable<int> TeamsIn(int region) => TeamsIn(region, 0);
        public static IEnumerable<int> TeamsIn(int region, int div) => Enumerable.Range(0, S.teams.Count).Where(i => S.teams[i].region == region && S.teams[i].div == div);

        /// <summary>The five who play: roster order, except a player on a granted break is covered by the best rested sub.</summary>
        public static List<PlayerData> Starters(int team)
        {
            var roster = S.teams[team].roster;
            var five = roster.Take(TeamSize).Select(P).ToList();
            if (!five.Any(p => p.restWeeks > 0)) return five;
            var bench = roster.Skip(TeamSize).Select(P).Where(p => p.restWeeks <= 0).ToList();
            for (int i = 0; i < five.Count; i++)
            {
                if (five[i].restWeeks <= 0 || bench.Count == 0) continue;
                int slot = i;
                var sub = bench.OrderByDescending(p => SlotValue(p, slot)).First();
                bench.Remove(sub); five[i] = sub;
            }
            return five;
        }

        // ================================================================ NEW CAREER
        /// <summary>
        /// Builds the world: six regions of eight orgs. Orgs higher in a region have better players, staff,
        /// facilities, sponsors, fans and a bigger revenue share. The owner then inherits one or founds their own.
        /// </summary>
        public static void NewCareer(int seed)
        {
            rng = new System.Random(seed);
            Champions.ResetToBase();
            S = new LeagueSave { seed = seed, baseChamps = Champions.BaseCount, growthV2 = true };
            for (int i = 0; i < Champions.Count; i++) S.meta.Add(new ChampStat());
            Patches.Sync(S);
            var used = new HashSet<string>();
            for (int reg = 0; reg < Regions.Count; reg++)
            {
                for (int div = 0; div < 2; div++)
                    for (int k = 0; k < Regions.TeamsPer; k++) MakeTeam(used, reg, div, k);
                TopUpBoard(used, reg, FreeAgents);
            }
            for (int k = 0; k < 24; k++) S.staffPool.Add(MakeCoach(used, R(40, 84)));
            MakeSchedule();
            Transfers.Open(rng);
        }

        public const int FreeAgents = 30;   // free agent board size per region

        /// <summary>
        /// One org at its place in a region and division. Division 1: stars / regulars / weak starters by rank
        /// (`Regions.StarsFor`, `WeakFor`), prestige tier 5 down to 1. Division 2: starters round the region's Base +
        /// `Div2Offset[rank]`, tier 1-2, small staff, little revenue share.
        /// </summary>
        static void MakeTeam(HashSet<string> used, int reg, int div, int k)
        {
            var c = Color.HSVToRGB((reg * 0.17f + k * 0.125f + div * 0.0625f) % 1f, 0.55f + 0.3f * ((k + reg + div) % 2), div == 0 ? 0.95f : 0.8f);
            int tier = div == 1 ? (k < 2 ? 2 : 1) : k < 2 ? 5 : k < 3 ? 4 : k < 5 ? 3 : k < 7 ? 2 : 1;
            var names = div == 0 ? Regions.Teams[reg] : Regions.Div2Teams[reg];
            var tags = div == 0 ? Regions.Tags[reg] : Regions.Div2Tags[reg];
            var team = new TeamData { name = names[k], tag = tags[k], r = c.r, g = c.g, b = c.b, region = reg, div = div };
            SetupOrg(team, tier, false);
            if (div == 1) { team.org.revShare = 0.01f * tier; team.gold = 1500 + tier * 500; team.fans = 120 + tier * 80; }
            int staffLevel = div == 0 ? 50 + tier * 7 : 42 + tier * 4;
            for (int k2 = 0; k2 < (tier >= 4 ? 3 : 2); k2++) { var co = MakeCoach(used, staffLevel - k2 * 4); co.salary = co.MinSalary; team.coaches.Add(co); }
            S.teams.Add(team);
            int t = S.teams.Count - 1;
            int B = Regions.Base[reg];
            // which starters are stars and which are weak (Division 1)
            var order = Enumerable.Range(0, TeamSize).OrderBy(_ => rng.Next()).ToList();
            int stars = div == 0 ? Regions.StarsFor(k, rng) : 0, weak = div == 0 ? Regions.WeakFor(k) : 0;
            for (int j = 0; j < 6; j++)
            {
                int pos = j < TeamSize ? j : R(0, TeamSize);
                int target, minAge = 18, maxAge = 28, tries = 14;
                if (j >= TeamSize) { target = div == 0 ? B + R(-12, -4) : B + Regions.Div2Offset[k] + R(-8, -2); minAge = 17; maxAge = 21; }
                else if (div == 1) { target = B + Regions.Div2Offset[k] + R(-3, 4); minAge = 17; maxAge = 29; }
                else
                {
                    int place = order.IndexOf(j);
                    if (place < stars) { target = B + R(Regions.StarLo, Regions.StarHi + 1); minAge = 19; maxAge = 27; tries = 30; }
                    else if (place >= TeamSize - weak) { target = B + R(Regions.WeakLo, Regions.WeakHi + 1); minAge = 17; }
                    else target = B + R(Regions.RegLo, Regions.RegHi + 1);
                }
                var p = MakePlayer(used, target, pos, minAge, maxAge, tries);
                p.teamIdx = t; p.region = reg; p.contractYears = R(1, 4); p.loyalty = R(35, 85);
                team.roster.Add(p.id);
            }
        }

        /// <summary>Business side by prestige tier (1-5): money, fans, facilities, sponsors, revenue share.</summary>
        static void SetupOrg(TeamData team, int tier, bool founded)
        {
            team.org = new OrgData
            {
                tier = tier, founded = founded,
                training = founded ? 1 : Mathf.Clamp(tier, 1, 5),
                merch = founded ? 0 : Mathf.Clamp(tier - 1, 0, 5),
                sponsorTier = founded ? 1 : Mathf.Clamp(tier, 1, 5),
                revShare = founded ? 0f : 0.02f + 0.02f * tier,
            };
            team.gold = founded ? 6000 : 2500 + tier * 1000;   // a founder puts in their own money
            team.fans = founded ? 150 : 250 * tier * tier + 200;
        }

        static readonly string[] FirstNames = { "Alex", "Sam", "Jordan", "Robin", "Kai", "Noor", "Mika", "Ren", "Lea", "Theo", "Ines", "Yuki", "Omar", "Sora", "Nia", "Pavel", "Lucia", "Hana", "Ezra", "Mara" };

        /// <summary>A coach around a level, usually with one standout skill and one weak one.</summary>
        static CoachData MakeCoach(HashSet<string> used, int level)
        {
            string name = FirstNames[R(0, FirstNames.Length)] + " \"" + Handle(used) + "\"";
            var v = new int[5];
            for (int i = 0; i < 5; i++) v[i] = level + R(-10, 11);
            v[R(0, 5)] += R(6, 16);            // specialty
            v[R(0, 5)] -= R(6, 16);            // blind spot
            for (int i = 0; i < 5; i++) v[i] = Mathf.Clamp(v[i], 30, 99);
            return new CoachData { name = name, age = R(26, 58), strat = R(0, 6), banPick = v[0], gamePlan = v[1], sweetTalk = v[2], research = v[3], training = v[4] };
        }

        /// <summary>The owner takes over an existing org.</summary>
        public static void Inherit(int t)
        {
            S.myTeam = t;
            Note($"{S.owner.name} buys {T(t).name} ({Regions.Code[T(t).region]}).");
        }

        /// <summary>
        /// The owner founds a new org. It takes the last seed in its region (that org sells its spot): random players
        /// with every role covered, one of each staff role, new facilities, entry-level sponsors and no revenue share.
        /// </summary>
        public static void Found(string name, string tag, Color col, int region, int div = 1)
        {
            int t = TeamsIn(region, div).OrderBy(i => T(i).org.tier).ThenBy(i => TeamRating(i)).First();   // a new org takes the weakest spot in the division it picks
            var team = T(t);
            foreach (var id in team.roster.ToList()) Release(t, P(id));
            team.name = name; team.tag = tag; team.r = col.r; team.g = col.g; team.b = col.b;
            team.wins = team.losses = team.gameWins = team.gameLosses = team.titles = 0;
            SetupOrg(team, 1, true);
            var used = new HashSet<string>(S.players.Select(p => p.name));
            team.coaches.Clear();
            for (int k = 0; k < 2; k++) { var co = MakeCoach(used, R(42, 62)); co.salary = co.MinSalary; team.coaches.Add(co); }
            // random players: one for every role, then a sixth anywhere
            for (int j = 0; j < 6; j++)
            {
                int pos = j < TeamSize ? j : R(0, TeamSize);
                var p = j == 5 && rng.NextDouble() < 0.5 ? MakeRookie(used, pos) : MakePlayer(used, Regions.Base[region] + R(-16, -2), pos, 17, 26);
                p.teamIdx = t; p.region = region; p.contractYears = 2; p.loyalty = 50;
                team.roster.Add(p.id);
            }
            S.myTeam = t;
            Note($"{S.owner.name} founds {name} in {Regions.Name[region]} {Regions.DivName[div]}.");
        }

        // ================================================================ COACHES
        /// <summary>Weekly growth multiplier from the training facility (+6% a level). Stars set the rolls.</summary>
        /// <summary>
        /// Weekly growth multiplier: every coach's training boost added together (up to 10% each, so +30% with three
        /// great trainers), on top of the training facility (+6% a level).
        /// </summary>
        public static float TrainingMul(int t) => (1f + CoachTrainingPct(t) / 100f) * (1f + 0.06f * (T(t).org.training - 1));
        public static float CoachTrainingPct(int t) => T(t).coaches.Sum(c => c.TrainingPct);

        /// <summary>Make a coach the head coach (their favourite plan is the one the team leans toward).</summary>
        public static void MakeHeadCoach(int t, CoachData c)
        {
            var list = T(t).coaches;
            if (!list.Remove(c)) return;
            list.Insert(0, c);
        }

        static float N(int v) => Mathf.InverseLerp(30, 99, v);
        /// <summary>How well the coaches read the meta in the draft (ban &amp; pick, helped by research).</summary>
        public static float MetaRead(int t) { var c = T(t).coach; return N(Mathf.RoundToInt(c.banPick * 0.65f + c.research * 0.35f)); }
        public static float StratPower(int t) => N(T(t).coach.gamePlan);
        public static float SweetTalk(int t) => N(T(t).coach.sweetTalk);
        public static float Research(int t) => N(T(t).coach.research);

        /// <summary>
        /// Coaches set the game plan for each match from the comp they drafted (see GamePlan). Weak game planners
        /// sometimes misread the comp; how well the plan is executed is their Game plan rating.
        /// </summary>
        public static void ApplyStaff(MatchSim sim, int blue, int red, int[] lineupBlue = null, int[] lineupRed = null)
        {
            sim.strat[0] = GamePlan(blue, lineupBlue); sim.stratPow[0] = StratPower(blue);
            sim.strat[1] = GamePlan(red, lineupRed); sim.stratPow[1] = StratPower(red);
            sim.plans[0] = GamePlans.CoachPick(blue, lineupBlue);
            sim.plans[1] = GamePlans.CoachPick(red, lineupRed);
        }

        /// <summary>The plan a team's coaches call for a comp: the best fit, leaning toward the head coach's favourite.</summary>
        public static int GamePlan(int t, int[] lineup)
        {
            var c = T(t).coach;
            if (lineup == null) return c.strat;
            float skill = N(c.gamePlan);
            var r = new System.Random(S.seed + t * 131 + lineup.Sum() * 7 + S.week * 3 + S.season * 11);
            int best = c.strat; float bs = float.MinValue;
            for (int st = 0; st < 6; st++)
            {
                float fit = 0;
                for (int sl = 0; sl < lineup.Length; sl++) if (lineup[sl] >= 0) fit += DraftAI.StratFit(Champions.Get(lineup[sl]), st, sl);
                fit += st == c.strat ? 0.4f : 0f;
                fit += (float)(r.NextDouble() - 0.5) * Mathf.Lerp(3f, 0.2f, skill);     // a poor game planner misreads the comp
                if (fit > bs) { bs = fit; best = st; }
            }
            return best;
        }

        public static void SetupDraft(DraftState d, int blue, int red) { d.metaRead[0] = MetaRead(blue); d.metaRead[1] = MetaRead(red); }

        public static int StaffSalaries(TeamData team) => team.coaches.Sum(c => c.salary);

        /// <summary>Hire a coach from the pool at their minimum salary (coaches don't haggle).</summary>
        public static bool HireCoach(int t, CoachData c)
        {
            var team = T(t);
            if (team.coaches.Count >= CoachData.Max || !S.staffPool.Contains(c)) return false;
            if (!Business.Affordable(t, 0, c.MinSalary)) return false;          // never hire into the red
            S.staffPool.Remove(c);
            c.salary = c.MinSalary;
            team.coaches.Add(c);
            return true;
        }

        public static void FireCoach(int t, CoachData c)
        {
            var team = T(t);
            if (!team.coaches.Remove(c)) return;
            S.staffPool.Add(c);
        }

        // ---------------------------------------------------------------- what research lets you see
        /// <summary>
        /// Stars as your coaches see them: exact for your own players, otherwise off by a star now and then
        /// (often with poor research). Stable for a player so the board doesn't flicker.
        /// </summary>
        public static int StarsSeen(PlayerData p)
        {
            if (S.myTeam < 0 || p.teamIdx == S.myTeam) return p.stars;
            float res = Research(S.myTeam);
            var r = new System.Random(p.id * 7919 + S.season * 31 + S.myTeam);
            if (r.NextDouble() < Mathf.Lerp(0.55f, 0.05f, res)) return Mathf.Clamp(p.stars + (r.NextDouble() < 0.5 ? -1 : 1), 1, 5);
            return p.stars;
        }

        /// <summary>Overall as your coaches see it (a few points out with poor research).</summary>
        /// <summary>One stat as your coaches see it: exact for your players, a few points out with poor research.</summary>
        public static int StatSeen(PlayerData p, int st)
        {
            if (S.myTeam < 0 || p.teamIdx == S.myTeam) return p.stats[st];
            float res = Research(S.myTeam);
            var r = new System.Random(p.id * 7907 + st * 131 + S.season * 17 + S.myTeam);
            return Mathf.Clamp(Mathf.RoundToInt(p.stats[st] + (float)(r.NextDouble() * 2 - 1) * Mathf.Lerp(10f, 0.5f, res)), 0, 100);
        }

        public static int OverallSeen(PlayerData p)
        {
            if (S.myTeam < 0 || p.teamIdx == S.myTeam) return Mathf.RoundToInt(p.Overall);
            float res = Research(S.myTeam);
            var r = new System.Random(p.id * 104729 + S.season * 17 + S.myTeam);
            return Mathf.RoundToInt(p.Overall + (float)(r.NextDouble() * 2 - 1) * Mathf.Lerp(8f, 0.5f, res));
        }

        /// <summary>The overall a player would have at their ceilings (hidden; scouts estimate it).</summary>
        public static float PeakOverall(PlayerData p)
        {
            var copy = new int[PlayerData.StatCount];
            for (int i = 0; i < copy.Length; i++) copy[i] = Mathf.Max(p.stats[i], p.cap[i]);
            var keep = p.stats; p.stats = copy;
            float o = p.RoleOverall(p.position);
            p.stats = keep;
            return o;
        }

        static float Gauss()
        {
            double u1 = 1.0 - rng.NextDouble(), u2 = rng.NextDouble();
            return (float)(Math.Sqrt(-2 * Math.Log(u1)) * Math.Cos(2 * Math.PI * u2));
        }

        static int R(int a, int b) => rng.Next(a, b);
        static float Rf(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        static int Clamp(int v) => Mathf.Clamp(v, 40, 99);

        static readonly string[] Syl1 = { "Ze", "Ka", "Vo", "Ri", "Mo", "Lu", "Xa", "Ty", "Pe", "Do", "Fi", "Gra", "Bri", "Sko", "Ny", "Ja", "Qu", "Ha", "Ce", "Wy" };
        static readonly string[] Syl2 = { "ro", "ni", "va", "ze", "lo", "ky", "ra", "mi", "to", "xi", "de", "ba", "su", "", "" };
        static readonly string[] Syl3 = { "x", "n", "k", "s", "th", "o", "a", "r", "z", "e", "sh", "ck", "l", "" };

        /// <summary>A solo queue handle for an amateur: a player-style name, sometimes with numbers or a tag.</summary>
        public static string LadderName(System.Random r, HashSet<string> used)
        {
            string[] pre = { "", "", "", "x", "The", "Lil", "Not", "Mr", "Tilt", "Its" };
            for (int tries = 0; tries < 200; tries++)
            {
                string n = Syl1[r.Next(Syl1.Length)] + Syl2[r.Next(Syl2.Length)] + Syl3[r.Next(Syl3.Length)];
                int k = r.Next(10);
                if (k < 3) n = pre[r.Next(pre.Length)] + n;
                if (k >= 6) n += r.Next(1, 100);
                if (n.Length < 3 || used.Contains(n)) continue;
                used.Add(n);
                return n;
            }
            string f = "Player" + used.Count;
            used.Add(f);
            return f;
        }

        static string Handle(HashSet<string> used)
        {
            for (int tries = 0; tries < 200; tries++)
            {
                string n = Syl1[R(0, Syl1.Length)] + Syl2[R(0, Syl2.Length)] + Syl3[R(0, Syl3.Length)];
                if (n.Length < 3 || used.Contains(n)) continue;
                used.Add(n);
                return n;
            }
            string f = "Pro" + used.Count;
            used.Add(f);
            return f;
        }

        /// <summary>
        /// A player who already has a career: a rookie (16, 100 random points) played forward to an age with average-ish
        /// coaching. A handful of candidates are rolled and the one closest to the wanted overall is kept.
        /// </summary>
        static PlayerData MakePlayer(HashSet<string> used, int target, int position, int minAge = 18, int maxAge = 28, int attempts = 14)
        {
            PlayerData best = null; float bd = float.MaxValue;
            for (int tries = 0; tries < attempts; tries++)
            {
                var c = Blank(position);
                Growth.SeedRookie(c, rng);
                Growth.FastForward(c, R(minAge, maxAge + 1), Rf(0.85f, 1.2f), rng);
                float d = Mathf.Abs(c.RoleOverall(position) - target);
                if (d < bd) { bd = d; best = c; }
            }
            return Finish(used, best);
        }

        /// <summary>A 16-year-old with 100 points spread at random: a lottery ticket.</summary>
        static PlayerData MakeRookie(HashSet<string> used, int position)
        {
            var p = Blank(position);
            Growth.SeedRookie(p, rng);
            return Finish(used, p);
        }

        /// <summary>
        /// Keeps a region's free agent board at a size: rookies (16-17), prospects, players in their prime and
        /// veterans near the end, each a rookie played forward to their age.
        /// </summary>
        static void TopUpBoard(HashSet<string> used, int region, int size)
        {
            int have = S.players.Count(p => p.teamIdx < 0 && !p.retired && p.region == region);
            for (int k = have; k < size; k++)
            {
                double r = rng.NextDouble();
                int age = r < 0.25 ? R(16, 18) : r < 0.55 ? R(18, 22) : r < 0.85 ? R(22, 28) : R(28, 33);
                // nobody elite is left unsigned: a free agent tops out about at a regular starter's level
                PlayerData p = null;
                for (int tries = 0; tries < 12; tries++)
                {
                    p = Blank(R(0, TeamSize));
                    Growth.SeedRookie(p, rng);
                    Growth.FastForward(p, age, Rf(0.85f, 1.15f), rng);
                    if (p.Overall <= Regions.Base[region] + 1) break;
                }
                Finish(used, p).region = region;
            }
        }

        /// <summary>The owner moves the window on a week (AI clubs make their moves); after the last week the season starts.</summary>
        public static void WindowWeek() { rng = rng ?? new System.Random(S.seed); Transfers.NextWeek(rng); }
        public static void CloseWindow() { rng = rng ?? new System.Random(S.seed); Transfers.Close(rng); }

        public static void FillAllRosters() => FillRosters(new HashSet<string>(S.players.Select(p => p.name)));

        /// <summary>Potential: most players are 3 stars; a fifth are 4, a few are 5, some are 1-2.</summary>
        public static int RollStars()
        {
            double r = rng.NextDouble();
            return r < 0.04 ? 1 : r < 0.20 ? 2 : r < 0.72 ? 3 : r < 0.93 ? 4 : 5;
        }

        static PlayerData Blank(int position) => new PlayerData { stars = RollStars(), mastery = new int[Champions.Count], position = position };

        static PlayerData Finish(HashSet<string> used, PlayerData p)
        {
            int position = p.position;
            p.id = S.players.Count; p.name = Handle(used);
            p.shotcall = R(1, 101);
            // traits: a playstyle and a champion preference (leaning on the position)
            double sr = rng.NextDouble();
            p.style = sr < 0.4 ? Playstyle.Even : sr < 0.7 ? Playstyle.Aggressive : Playstyle.Passive;
            if (rng.NextDouble() < 0.3) p.pref = (Pref)R(0, 4);
            else p.pref = position == 4 ? Pref.Support : position == 3 ? (rng.NextDouble() < 0.6 ? Pref.Carry : Pref.Poke)
                        : position == 2 ? (rng.NextDouble() < 0.5 ? Pref.Carry : Pref.Poke) : Pref.Melee;
            // a champion pool built round their position and their years in the game: a 16-year-old has a favourite
            // or two but masters nothing; by about 24 a pro has two or three mastered signatures (75+, never more
            // than three at a time - PlayerData.KeepMasteryCap); off-position champions stay shaky
            float exp = Mathf.Clamp01((p.age - Growth.RookieAge) / 8f);
            for (int i = 0; i < Champions.Count; i++)
                p.mastery[i] = Champions.Get(i).Plays(position) ? R(20 + (int)(10 * exp), 36 + (int)(25 * exp)) : R(5, 21 + (int)(10 * exp));
            var homeChamps = Enumerable.Range(0, Champions.Count).Where(i => Champions.Get(i).Plays(position)).OrderBy(_ => rng.Next()).Take(exp < 0.25f ? R(1, 3) : R(2, 4));
            foreach (var i in homeChamps) p.mastery[i] = R(45 + (int)(30 * exp), 63 + (int)(33 * exp));
            for (int i = 0; i < Champions.Count; i++) if (p.Prefers(Champions.Get(i))) p.mastery[i] = Mathf.Min(100, p.mastery[i] + R(2, 6));
            p.KeepMasteryCap();
            p.salary = Mathf.RoundToInt(p.Value * SalaryRate);
            p.focusChamp = p.BestChamp();
            p.fans = Streaming.StartFans(p, rng);
            S.players.Add(p);
            return p;
        }

        static void MakeSchedule()
        {
            S.fixtures.Clear();
            for (int reg = 0; reg < Regions.Count; reg++) MakeSchedule(reg);
        }

        static void MakeSchedule(int region) { MakeSchedule(region, 0); MakeSchedule(region, 1); }

        /// <summary>Round robin inside one region's division (circle method).</summary>
        static void MakeSchedule(int region, int div)
        {
            var order = TeamsIn(region, div).ToList();
            int n = order.Count;
            if (n < 2) return;
            for (int w = 0; w < n - 1; w++)
            {
                for (int i = 0; i < n / 2; i++)
                {
                    int a = order[i], b = order[n - 1 - i];
                    if (w % 2 == 1) (a, b) = (b, a);
                    S.fixtures.Add(new Fixture { week = w + 1, a = a, b = b, stage = "", region = region, div = div });
                }
                // circle method: keep the first, rotate the rest
                var last = order[n - 1];
                order.RemoveAt(n - 1);
                order.Insert(1, last);
            }
        }

        // ================================================================ QUERIES
        public static Fixture MyFixture()
        {
            return S.fixtures.FirstOrDefault(f => !f.played && (f.a == S.myTeam || f.b == S.myTeam) && FixtureWeek(f) == S.week);
        }

        static int FixtureWeek(Fixture f) => f.week;

        /// <summary>Your own league table (your region and division).</summary>
        public static List<int> Standings() => Standings(MyRegion, MyDiv);

        /// <summary>A region's Division 1 table.</summary>
        public static List<int> Standings(int region) => Standings(region, 0);

        public static List<int> Standings(int region, int div)
        {
            return TeamsIn(region, div)
                .OrderByDescending(i => S.teams[i].wins)
                .ThenByDescending(i => S.teams[i].gameWins - S.teams[i].gameLosses)
                .ThenByDescending(i => S.teams[i].gameWins).ToList();
        }

        public static float TeamRating(int t) => Starters(t).Average(p => p.Overall);

        public static int BestOf(Fixture f) => f.bo > 0 ? f.bo : f.stage == "Final" || f.stage == "Grand Final" ? 5 : 3;

        public static void Note(string s)
        {
            S.news.Insert(0, "S" + S.season + " W" + S.week + "  " + s);
            if (S.news.Count > 40) S.news.RemoveAt(S.news.Count - 1);
        }

        // ================================================================ RESULTS
        public static void RecordGame(int teamA, int teamB, int winner, int[] picksA, int[] picksB, int[] bans, MatchSim sim)
        {
            foreach (var c in picksA) { S.meta[c].picks++; if (winner == 0) S.meta[c].wins++; }
            foreach (var c in picksB) { S.meta[c].picks++; if (winner == 1) S.meta[c].wins++; }
            foreach (var c in bans) if (c >= 0) S.meta[c].bans++;
            if (teamA == S.myTeam) Requests.CheckPromises(Starters(teamA), picksA);
            if (teamB == S.myTeam) Requests.CheckPromises(Starters(teamB), picksB);
            Records.Check(sim, teamA, teamB);
            Objectives.OnGame(sim, teamA, teamB);
            Track(teamA, picksA, sim != null && sim.firstBigObj[0] >= 0 && sim.firstBigObj[0] < 540f);
            Track(teamB, picksB, sim != null && sim.firstBigObj[1] >= 0 && sim.firstBigObj[1] < 540f);
            if (sim != null)
            {
                var mvp = sim.Mvp();
                foreach (var u in sim.teams[0].Concat(sim.teams[1]))
                {
                    var p = u.player;
                    p.games++; p.kills += u.kills; p.deaths += u.deaths; p.assists += u.assists; p.soloKills += u.soloKills;
                    if (u == mvp) p.mvps++;
                    p.sGames++; p.sKills += u.kills; p.sDeaths += u.deaths; p.sAssists += u.assists; p.sSolo += u.soloKills;
                    p.fans += Streaming.GameFans(u.kills, sim.winner == u.team, u == mvp);
                    p.sScore += sim.GameScore(u);
                    if (u == mvp) p.sMvps++;
                }
            }
        }

        static void Track(int t, int[] picks, bool earlyObj)
        {
            var team = T(t);
            if (team.champPicks == null || team.champPicks.Length < Champions.Count)
            {
                var a = new int[Champions.Count];
                if (team.champPicks != null) Array.Copy(team.champPicks, a, team.champPicks.Length);
                team.champPicks = a;
            }
            foreach (var c in picks) team.champPicks[c]++;
            team.seasonGames++;
            if (earlyObj) team.earlyObjs++;
        }

        public static void RecordSeries(Fixture f, int sa, int sb)
        {
            Media.Lock(f);   // the fans' pick from before the result
            f.played = true; f.sa = sa; f.sb = sb;
            var A = S.teams[f.a]; var B = S.teams[f.b];
            // the table's game count is the regular season's (cup and playoff games would change promotion tiebreaks)
            if (f.stage == "") { A.gameWins += sa; A.gameLosses += sb; B.gameWins += sb; B.gameLosses += sa; }
            var winT = sa > sb ? A : B; var loseT = sa > sb ? B : A;
            if (f.stage == "")
            {
                winT.wins++; loseT.losses++;
            }
            winT.gold += WinBonus + Business.SponsorWinBonus(winT);
            winT.fans += winT.div == 0 ? Business.FanWin : Business.FanWin2; loseT.fans += winT.div == 0 ? Business.FanLoss : Business.FanLoss2;
            Objectives.OnSeries(f);
            if (f.a == S.myTeam || f.b == S.myTeam || (f.stage != "" && f.region == MyRegion) || (f.region < 0 && f.stage.Contains("Final")))
                Note($"{A.tag} {sa}-{sb} {B.tag}" + (f.stage != "" ? "  (" + f.stage + ")" : ""));
        }

        /// <summary>Champion strength in the current meta: base 1, nudged by league win rate once it has games.</summary>
        public static float MetaPower(int c)
        {
            if (S == null || S.meta.Count <= c) return 1f;
            var m = S.meta[c];
            if (m.picks < 4) return Champions.Get(c).patch;
            float wr = (m.wins + 2f) / (m.picks + 4f);
            float patch = Champions.Get(c).patch;
            float conf = Mathf.Min(1f, m.picks / 30f);
            return patch * (1f + Mathf.Clamp((wr - 0.5f) * 0.6f * conf, -0.12f, 0.12f));
        }

        // ================================================================ WEEK / TRAINING / ECONOMY
        /// <summary>Weekly upkeep: training, salaries, sponsor income, AI roster moves.</summary>
        public static void EndWeek()
        {
            rng = rng ?? new System.Random(S.seed + S.week * 31 + S.season * 977);
            for (int t = 0; t < S.teams.Count; t++)
            {
                var team = S.teams[t];
                if (t != S.myTeam) AiPlanTraining(t);
                if (S.phase <= 1) Transfers.LoyaltyWeek(t);
                float train = TrainingMul(t);
                if (t == S.myTeam) foreach (var id in team.roster) Growth.FixFocus(P(id));   // a choice that stopped helping moves on
                foreach (var id in team.roster) Growth.Tracked(P(id), train, rng);
                if (t == S.myTeam) Academy.Week(train, rng);   // your academy trains and plays its league
            if (t == 0) foreach (var fa in S.players) if (fa.teamIdx < 0 && !fa.retired) Growth.Tracked(fa, 0.8f, rng);   // free agents train alone
                Business.Tick(t);
                if (t != S.myTeam) AiMarket(t);
            }
            if (S.phase <= 1) Requests.Week(rng);
            else foreach (var p in S.players) p.moodWeek = 0;   // a press answer's mood lasts one match in the internationals too
            Streaming.Week(false);
            SoloQueue.Week();
            // mid-season patch
            if (S.phase == 0 && S.week == Weeks / 2 + 1) { Patches.Apply(S, rng); Note(S.patchNotes); }
        }


        /// <summary>AI coaches train the weakest part of each starter, or the champion they'd need for the meta.</summary>
        static void AiPlanTraining(int t)
        {
            foreach (var id in S.teams[t].roster)
            {
                var p = P(id);
                // a coach trains the weakest stat of the player's role, or their best champion until it's polished
                int best = p.BestChamp();
                var rs = PlayerData.RoleStats(p.position);
                var low = rs.OrderBy(st => p[st]).First();
                if (p.mastery[best] < 85 && rng.NextDouble() < 0.4) { p.focus = PlayerData.StatCount; p.focusChamp = best; }
                else p.focus = (int)low;
            }
        }

        /// <summary>AI teams sign a clearly better free agent when they can afford one and release their weakest bench player.</summary>
        static void AiMarket(int t)
        {
            var team = S.teams[t];
            AiSetLineup(t);
            // the free agent who would most improve a starting position
            PlayerData pick = null; float gain = 4f;
            foreach (var fa in S.players.Where(p => p.teamIdx < 0 && !p.retired && Business.Affordable(t, 0, Transfers.Ask(p, t))))
            {
                float g = SlotValue(fa, fa.position) - SlotValue(P(team.roster[fa.position]), fa.position);
                if (g > gain) { gain = g; pick = fa; }
            }
            if (pick == null || rng.NextDouble() > 0.5) return;
            Transfers.Complete(pick, t, Transfers.Ask(pick, t), true, 0, null);
            AiSetLineup(t);
            if (team.roster.Count > RosterMax) Release(t, P(team.roster.Skip(TeamSize).OrderBy(id => P(id).Overall).First()));
            if (team.region == MyRegion) Note($"{team.tag} sign {pick.name} ({pick.Tier} {Champions.SlotName[pick.position]}).");
        }

        public static void Release(int t, PlayerData p)
        {
            var team = S.teams[t];
            team.roster.Remove(p.id);
            if (team.academy != null) team.academy.Remove(p.id);
            p.teamIdx = -1;
        }

        public static void SwapRoster(int t, int i, int j)
        {
            var r = S.teams[t].roster;
            (r[i], r[j]) = (r[j], r[i]);
        }

        /// <summary>Lineup slot of a roster index (first five are Top, Jungle, Mid, Bot, Support).</summary>
        public static string SlotName(int i) => i < TeamSize ? Champions.SlotName[i] : "BENCH";

        /// <summary>How good a player is in a slot: their level, cut if it isn't their position, plus their pool for it.</summary>
        public static float SlotValue(PlayerData p, int slot)
        {
            float pool = (float)Enumerable.Range(0, Champions.Count).Where(c => Champions.Get(c).Plays(slot)).Select(c => p.mastery[c]).OrderByDescending(m => m).Take(3).Average();
            return p.RoleOverall(slot) + pool * 0.08f;
        }

        /// <summary>AI teams put the best player they have in each position (greedy, strongest pick first).</summary>
        public static void AiSetLineup(int t)
        {
            var r = S.teams[t].roster;
            var left = new List<int>(r);
            var slots = new int[TeamSize];
            var open = Enumerable.Range(0, TeamSize).ToList();
            while (open.Count > 0 && left.Count > 0)
            {
                float best = float.MinValue; int bp = -1, bs = -1;
                foreach (var id in left)
                    foreach (var sl in open)
                    {
                        float v = SlotValue(P(id), sl);
                        if (v > best) { best = v; bp = id; bs = sl; }
                    }
                slots[bs] = bp; open.Remove(bs); left.Remove(bp);
            }
            r.Clear(); r.AddRange(slots); r.AddRange(left);
        }

        // ================================================================ PLAYOFFS / NEW SEASON
        public static void StartPlayoffs()
        {
            S.phase = 1;
            for (int reg = 0; reg < Regions.Count; reg++) Playoffs.Start(reg);
            for (int reg = 0; reg < Regions.Count; reg++) Cups.Start(reg);   // Division 2's Contenders Cup, alongside
            Note($"Playoffs begin ({CareerSettings.TourneyName[S.settings.tourney].ToLower()}).");
        }

        /// <summary>Puts the semifinal winners of each region into its final (once both semis are played).</summary>
        public static string MakeFinals()
        {
            string mine = "";
            for (int reg = 0; reg < Regions.Count; reg++)
            {
                string m = Cups.Advance(reg);
                if (m != "") mine = m;
            }
            for (int reg = 0; reg < Regions.Count; reg++)
                if (Playoffs.Advance(reg) && reg == MyRegion)
                {
                    var f = S.fixtures.Last(x => x.region == reg && x.div == 0);
                    if (f.stage == "Final") Note($"Final: {T(f.a).tag} v {T(f.b).tag}, best of 5.");
                }
            return mine;
        }

        /// <summary>Every region's Division 1 final and Contenders Cup is played: phase 1 is over.</summary>
        public static bool AllFinalsPlayed => Enumerable.Range(0, Regions.Count).All(reg => S.fixtures.Any(x => x.region == reg && x.div == 0 && x.stage == "Final" && x.played) && Cups.Done(reg));

        /// <summary>A title for every player on the roster (the record book counts them).</summary>
        public static void AwardTitle(int t) { foreach (var id in T(t).roster) P(id).titles++; }

        public static int Champion() => Champion(MyRegion);

        public static int Champion(int region)
        {
            var f = S.fixtures.FirstOrDefault(x => x.region == region && x.div == 0 && x.stage == "Final" && x.played);
            if (f == null) return -1;
            return f.sa > f.sb ? f.a : f.b;
        }

        public static void NewSeason()
        {
            rng = new System.Random(S.seed + S.season * 7919);
            Objectives.Check(seasonOver: true);   // sponsor and board goals still open are missed
            // the books close on the season: revenue share by final standing, sponsors, AI owners reinvest
            for (int reg = 0; reg < Regions.Count; reg++) { Business.SeasonEnd(reg, Standings(reg, 0), Champion(reg)); Business.SeasonEnd(reg, Standings(reg, 1), -1, 1); }
            S.worldsSeeds = S.cupSeeds = ""; S.d2Paid = "";
            Transfers.SeasonEnd();
            for (int reg = 0; reg < Regions.Count; reg++) PromoteRelegate(reg);
            S.season++; S.week = 1; S.phase = 0; S.reportWeek = 0;
            foreach (var t in S.teams) { t.wins = t.losses = t.gameWins = t.gameLosses = 0; t.academyW = t.academyL = 0; t.champPicks = new int[Champions.Count]; t.seasonGames = t.earlyObjs = 0; }
            foreach (var p in S.players) { p.sGames = p.sKills = p.sDeaths = p.sAssists = p.sSolo = p.sMvps = 0; p.sScore = 0; }
            foreach (var c in S.staffPool) c.age++;
            // off-season bootcamp: the rest of the year's training weeks, then everyone is a year older
            int boot = Mathf.Max(0, Growth.WeeksPerYear - (Weeks + 2));
            foreach (var p in S.players)
            {
                if (p.retired) continue;
                float coaching = p.teamIdx >= 0 ? TrainingMul(p.teamIdx) : 0.8f;
                for (int w = 0; w < boot; w++) Growth.Week(p, coaching, rng);
                p.age++;
                // everyone retires at 34; free agents past their best go sooner
                if (p.age >= RetireAge || (p.teamIdx < 0 && p.age >= 29 && p.RoleOverall(p.position) < 40))
                {
                    Records.Retire(p, p.teamIdx);   // the Hall of Fame, if the career earns it
                    if (p.teamIdx >= 0)
                    {
                        if (p.teamIdx == S.myTeam) Note($"{p.name} retires at {p.age}.");
                        Release(p.teamIdx, p);
                    }
                    p.retired = true;
                    continue;
                }
                p.salary = Mathf.RoundToInt(p.Value * SalaryRate);
            }
            var used = new HashSet<string>(S.players.Select(p => p.name));
            SeasonIntake(used);
            FillRosters(used);
            // the living game: new champions, then a fresh patch
            foreach (var c in Patches.Release(S, rng)) Note($"New champion: {c.name} ({Champions.RoleName(c.role).ToLower()}).");
            Patches.Apply(S, rng);
            Note(S.patchNotes);
            // the meta drifts: halve the weight of last season
            foreach (var m in S.meta) { m.picks /= 2; m.wins /= 2; m.bans /= 2; }
            SoloQueue.NewSeason();
            for (int reg = 0; reg < Regions.Count; reg++) TopUpBoard(used, reg, FreeAgents - 4);
            MakeSchedule();
            Transfers.Open(rng);
        }

        public const int RetireAge = 34;

        // ---------------------------------------------------------------- SEASON INTAKE (2026-11-24)
        /// <summary>New faces every off-season, per region: rookies, prospects and a few players in their prime.</summary>
        public const int IntakeRookies = 4, IntakeProspects = 3, IntakePrime = 3, BoardMax = FreeAgents + 12;
        /// <summary>New coaches every off-season (the pool is shared), and when coaches in the pool retire / the pool's cap.</summary>
        public const int IntakeCoaches = 10, CoachRetireAge = 63, StaffPoolMax = 50;

        /// <summary>
        /// The off-season intake (user: "add new players and coaches every season to free agent list"). Before, a
        /// season added 3 rookies and 2 prospects a region and no coaches at all - the coach pool only shrank as
        /// people were hired. Now: per region 4 rookies (16), 3 prospects (17-20) and 3 players in their prime
        /// (21-27, up to about a division regular), and 10 new coaches (mostly solid, a couple good, now and then a
        /// great one); pool coaches retire at 63. Each board and the pool are trimmed of their weakest old entries so
        /// they don't grow forever. Newcomers carry `newSeason` = this season (NEW on the lists). A news line says how many.
        /// </summary>
        static void SeasonIntake(HashSet<string> used)
        {
            int players = 0;
            for (int reg = 0; reg < Regions.Count; reg++)
            {
                for (int k = 0; k < IntakeRookies; k++) { var p = MakeRookie(used, R(0, TeamSize)); p.region = reg; p.newSeason = S.season; players++; }
                for (int k = 0; k < IntakeProspects; k++) { var p = MakePlayer(used, Regions.Base[reg] + R(-22, -4), R(0, TeamSize), 17, 20); p.region = reg; p.newSeason = S.season; players++; }
                for (int k = 0; k < IntakePrime; k++) { var p = MakePlayer(used, Regions.Base[reg] + R(-12, 1), R(0, TeamSize), 21, 27); p.region = reg; p.newSeason = S.season; players++; }
                // the board stays a readable size: the weakest older free agents who weren't just added drop out
                var board = S.players.Where(p => p.teamIdx < 0 && !p.retired && p.region == reg).ToList();
                foreach (var p in board.Where(p => p.newSeason != S.season && p.age >= 23).OrderBy(p => p.Value).Take(Mathf.Max(0, board.Count - BoardMax)))
                    p.retired = true;
            }
            // coaches: the old ones in the pool retire, new ones come in, the weakest older ones drop off past the cap
            S.staffPool.RemoveAll(c => c.age >= CoachRetireAge);
            var cu = new HashSet<string>(S.staffPool.Select(c => c.name).Concat(S.teams.SelectMany(t => t.coaches).Select(c => c.name)));
            int coaches = 0;
            for (int k = 0; k < IntakeCoaches; k++)
            {
                double r = rng.NextDouble();
                int level = r < 0.6 ? R(40, 62) : r < 0.9 ? R(60, 78) : R(76, 90);
                var c = MakeCoach(cu, level);
                c.age = R(25, 46); c.newSeason = S.season;
                S.staffPool.Add(c); coaches++;
            }
            if (S.staffPool.Count > StaffPoolMax)
            {
                var drop = S.staffPool.Where(c => c.newSeason != S.season).OrderBy(c => c.Best).Take(S.staffPool.Count - StaffPoolMax).ToList();
                foreach (var c in drop) S.staffPool.Remove(c);
            }
            Note($"Off-season: {players} new players joined the free-agent boards ({players / Regions.Count} per region) and {coaches} new coaches are looking for work.");
        }

        /// <summary>
        /// Season end in a region: the bottom `Regions.Swap` of Division 1 go down, the top of Division 2 come up
        /// (only once Division 2 has played a season - an old save that just gained Division 2 waits a year).
        /// </summary>
        static void PromoteRelegate(int reg)
        {
            var d2 = Standings(reg, 1);
            if (d2.Count < Regions.Swap || d2.All(t => T(t).wins + T(t).losses == 0)) return;
            var d1 = Standings(reg, 0);
            var down = d1.Skip(d1.Count - Regions.Swap).ToList();
            var up = d2.Take(Regions.Swap).ToList();
            foreach (var t in down) T(t).div = 1;
            foreach (var t in up) { T(t).div = 0; T(t).gold += Business.PromotionGrant; T(t).fans += 300; }
            if (reg == MyRegion)
            {
                Note($"Promoted to Division 1: {string.Join(", ", up.Select(t => T(t).name))}. Relegated: {string.Join(", ", down.Select(t => T(t).name))}.");
                if (up.Contains(S.myTeam)) Note($"{Mine.name} are promoted to Division 1!");
                if (down.Contains(S.myTeam)) Note($"{Mine.name} are relegated to Division 2.");
            }
        }

        /// <summary>
        /// Saves from before Division 2: builds it (players, staff, free agents). It plays from the next season, or
        /// from now if the season hasn't started; promotion waits until it has played a season.
        /// </summary>
        static void EnsureDivision2()
        {
            if (S.teams.Any(t => t.div == 1)) return;
            var used = new HashSet<string>(S.players.Select(p => p.name));
            for (int reg = 0; reg < Regions.Count; reg++)
            {
                for (int k = 0; k < Regions.TeamsPer; k++) MakeTeam(used, reg, 1, k);
                TopUpBoard(used, reg, FreeAgents);
            }
            if (S.phase == 0 && !S.fixtures.Any(f => f.played))
                for (int reg = 0; reg < Regions.Count; reg++) MakeSchedule(reg, 1);
            Note("Division 2 is founded in every region: the bottom two of Division 1 and the top two of Division 2 swap each season.");
        }

        /// <summary>
        /// After retirements every team needs five starters: the best free agent for an empty position joins
        /// (a fresh prospect if nobody fits). Your own empty spots are filled the same way and you're told.
        /// </summary>
        static void FillRosters(HashSet<string> used)
        {
            for (int t = 0; t < S.teams.Count; t++)
            {
                var team = S.teams[t];
                while (team.roster.Count < TeamSize || Enumerable.Range(0, TeamSize).Any(sl => !team.roster.Any(id => P(id).position == sl)) && team.roster.Count < RosterMax)
                {
                    int need = Enumerable.Range(0, TeamSize).FirstOrDefault(sl => !team.roster.Any(id => P(id).position == sl));
                    // the best free agent the org can afford; if it can't afford anyone, the cheapest (a team must field five)
                    int tt = t;
                    var pool = S.players.Where(p => p.teamIdx < 0 && !p.retired && p.position == need).ToList();
                    var fa = pool.Where(p => Business.Affordable(tt, 0, Transfers.Ask(p, tt))).OrderByDescending(p => p.Overall).FirstOrDefault()
                             ?? pool.OrderBy(p => Transfers.Ask(p, tt)).FirstOrDefault()
                             ?? MakeRookie(used, need);
                    fa.salary = Transfers.Ask(fa, t);
                    fa.teamIdx = t; fa.contractYears = 1; fa.loyalty = 45;
                    team.roster.Add(fa.id);
                    if (t == S.myTeam) Note($"{fa.name} joins to fill the {Champions.SlotName[need]} spot.");
                }
                if (t != S.myTeam) AiSetLineup(t);
            }
        }

        // ================================================================ SAVE / LOAD
        public static void Save()
        {
            try { File.WriteAllText(SavePath, JsonUtility.ToJson(S)); }
            catch (Exception e) { Debug.LogWarning("Save failed: " + e.Message); }
        }

        public static bool Load()
        {
            try
            {
                if (!HasSave) return false;
                var loaded = JsonUtility.FromJson<LeagueSave>(File.ReadAllText(SavePath));
                if (loaded == null || loaded.version < 5) return false;   // older careers used a different player model
                S = loaded;
                rng = new System.Random(S.seed + S.week * 31 + S.season * 977);
                int oldBase = S.baseChamps > 0 ? S.baseChamps : 30;
                if (oldBase < Champions.BaseCount) ShiftChampions(S, oldBase, Champions.BaseCount - oldBase, rng);
                S.baseChamps = Champions.BaseCount;
                Patches.Restore(S, rng);
                foreach (var p in S.players) if (p.shotcall <= 0) p.shotcall = 1 + (p.id * 37 + 11) % 100;   // saves from before shotcalling
                foreach (var p in S.players) p.KeepMasteryCap();       // saves from before the three-mastered rule
                foreach (var p in S.players) if (p.fans <= 0) p.fans = Streaming.StartFans(p, rng);   // saves from before streaming
                EnsureDivision2();
                foreach (var p in S.players) { if (p.gainLast == null || p.gainLast.Length < PlayerData.StatCount) p.gainLast = new int[PlayerData.StatCount]; if (p.gainLog == null) p.gainLog = new List<int>(); if (p.ovrLog == null) p.ovrLog = new List<float>(); }
                foreach (var p in S.players) if (p.peakOvr <= 0) p.peakOvr = p.Overall;   // saves from before the Hall of Fame
                if (S.records == null) S.records = new List<RecordEntry>();
                if (S.hall == null) S.hall = new List<HallEntry>();
                if (S.goals == null) S.goals = new List<Goal>();
                foreach (var tm in S.teams) if (tm.academy == null) tm.academy = new List<int>();
                Objectives.EnsureSeason();   // a save from before season goals gets them from now on
                SoloQueue.Ensure();   // saves from before solo queue
                if (!S.growthV2) { Growth.RoomForOldSaves(S); S.growthV2 = true; }
                // saves from before coaches had a training stat
                foreach (var c in S.teams.SelectMany(x => x.coaches).Concat(S.staffPool)) if (c.training <= 0) c.training = 30 + (c.banPick + c.research) / 4;
                return true;
            }
            catch (Exception e) { Debug.LogWarning("Load failed: " + e.Message); return false; }
        }

        /// <summary>
        /// New base champions were added to the game: everything the save stores by champion number at or past the old
        /// base roster (season-released champions) moves up by `add`, and the new champions get fresh entries
        /// (players start with low mastery on them, like any new release).
        /// </summary>
        static void ShiftChampions(LeagueSave s, int oldBase, int add, System.Random r)
        {
            int Shift(int c) => c >= oldBase ? c + add : c;
            foreach (var p in s.players)
            {
                var m = new List<int>(p.mastery);
                var fresh = new List<int>();
                for (int i = 0; i < add; i++) fresh.Add(Champions.Get(oldBase + i).Plays(p.position) ? r.Next(20, 50) : r.Next(5, 25));
                m.InsertRange(Mathf.Min(oldBase, m.Count), fresh);
                p.mastery = m.ToArray();
                p.focusChamp = Shift(p.focusChamp);
                if (p.promiseChamp >= 0) p.promiseChamp = Shift(p.promiseChamp);
            }
            if (s.meta.Count >= oldBase) for (int i = 0; i < add; i++) s.meta.Insert(oldBase, new ChampStat());
            if (s.patchPower.Count >= oldBase) for (int i = 0; i < add; i++) s.patchPower.Insert(oldBase, 1f);
            foreach (var t in s.teams)
                if (t.champPicks != null && t.champPicks.Length >= oldBase)
                {
                    var l = new List<int>(t.champPicks); l.InsertRange(oldBase, new int[add]); t.champPicks = l.ToArray();
                }
            foreach (var q in s.requests) if (q.champ >= 0) q.champ = Shift(q.champ);
        }

        public static void DeleteSave()
        {
            try { if (HasSave) File.Delete(SavePath); } catch { }
        }
    }
}
