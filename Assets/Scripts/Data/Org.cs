using System;
using UnityEngine;

namespace ClutchLeague
{
    public enum Region { NA, SA, EU, CH, KR, OC }

    /// <summary>The six regional leagues: two divisions of eight orgs each, stronger regions have stronger players.</summary>
    public static class Regions
    {
        public const int Count = 6;
        public const int TeamsPer = 8;
        public static readonly string[] Code = { "NA", "SA", "EU", "CH", "KR", "OC" };
        public static readonly string[] Name = { "North America", "South America", "Europe", "China", "Korea", "Oceania" };
        /// <summary>The region's level: a "regular" starter sits a little under it, a star well above it.</summary>
        public static readonly int[] Base = { 70, 64, 72, 75, 76, 62 };
        /// <summary>Old flat ladder (starter overall by standing); kept for reference, rosters now use StarsFor.</summary>
        public static readonly int[] RankOffset = { 7, 5, 2, 0, -2, -5, -7, -9 };

        /// <summary>
        /// How many stars a Division 1 roster starts with, by its place in the region (best org first): one, maybe two
        /// contenders (3-4 stars), three mid teams (2-3), two lower teams (1) and a bottom team (none). The rest of the
        /// five are regulars, and the lower teams also carry weak players (`WeakFor`). So a season isn't decided before
        /// it starts: skill matters, but a mid team with a hot star on a buffed champion can beat the favourite.
        /// </summary>
        public static int StarsFor(int rank, System.Random r) => rank == 0 ? 4 : rank == 1 ? (r.NextDouble() < 0.5 ? 4 : 3) : rank <= 4 ? r.Next(2, 4) : rank <= 6 ? 1 : 0;
        public static int WeakFor(int rank) => rank <= 4 ? 0 : 2;
        /// <summary>Player overall vs the region's Base: a star, a regular, a weak starter.</summary>
        public static int StarLo = 8, StarHi = 13, RegLo = -4, RegHi = 1, WeakLo = -10, WeakHi = -5;

        /// <summary>
        /// Division 2 starters' overall vs the region's Base by standing: its best orgs are about a lower or bottom
        /// Division 1 team, its worst are far off the pace. Bottom two of Division 1 and top two of Division 2 swap
        /// every season.
        /// </summary>
        public static readonly int[] Div2Offset = { -3, -5, -7, -9, -11, -13, -16, -19 };
        public const int Swap = 2;   // teams promoted / relegated per region each season

        public static readonly string[][] Div2Teams =
        {
            new[] { "Rust Belt", "Prairie Fire", "Lakeside Lions", "Mojave Rats", "Harbor Hawks", "Pine Barrens", "Static Cats", "Bayou Gators" },
            new[] { "Cerro Lobos", "Atacama Rush", "Selva Pumas", "Pampa Blitz", "Lima Llamas", "Tango Tempo", "Bahia Bolts", "Cusco Comets" },
            new[] { "Rhine Ravens", "Baltic Storm", "Alpine Foxes", "Lisbon Lights", "Danube Dogs", "Celtic Fog", "Nordic Ash", "Bavarian Bulls" },
            new[] { "Jade Rabbit", "Yellow River", "Bamboo Blades", "Lucky Lanterns", "Stone Lion", "Misty Peak", "Tea House", "Swift Crane" },
            new[] { "Busan Gulls", "Neon Alley", "Hanok Heroes", "Seoul Sparks", "Ginkgo Guard", "Night Market", "Iron Magpies", "Red Pepper" },
            new[] { "Perth Pelicans", "Wombat Warriors", "Kakapo Crew", "Uluru Rocks", "Bush Turkeys", "Darwin Crocs", "Bondi Breakers", "Fiord Falcons" },
        };
        public static readonly string[][] Div2Tags =
        {
            new[] { "RBT", "PFR", "LKL", "MJR", "HBH", "PNB", "STC", "BYG" },
            new[] { "CLB", "ATR", "SPM", "PBZ", "LLM", "TTP", "BBT", "CCM" },
            new[] { "RRV", "BLS", "ALF", "LSL", "DND", "CFG", "NDA", "BVB" },
            new[] { "JRB", "YRV", "BMB", "LLN", "STL", "MSP", "TEA", "SWC" },
            new[] { "BSG", "NAL", "HNH", "SSP", "GKG", "NTM", "IMG", "RPP" },
            new[] { "PPL", "WBW", "KKC", "ULR", "BST", "DCR", "BDB", "FFC" },
        };
        public static readonly string[] DivName = { "Division 1", "Division 2" };

        public static readonly string[][] Teams =
        {
            new[] { "Copper Wolves", "Neon Tide", "Vanta Owls", "Storm Saints", "Glasshouse", "Ninth Gate", "Paper Tigers", "Rookery" },
            new[] { "Andes Condors", "Pampas Wolves", "Rio Vipers", "Aurora Austral", "Jaguar Nation", "Samba Surge", "Inti Sun", "Patagonia Gale" },
            new[] { "Iron Crowns", "Midnight Atelier", "Old Harbor", "Silver Lynx", "Kestrel Union", "Blackforge", "Velvet Rooks", "North Signal" },
            new[] { "Golden Koi", "Thunder Pagoda", "Azure Qilin", "Pearl River", "Iron Lantern", "Cloud Peak", "Silk Comet", "Red Kiln" },
            new[] { "Han River Drakes", "Blue Lotus", "Jade Tempest", "Moonfall", "Crimson Crane", "Volt Haneul", "Tiger Bay", "Paper Cranes" },
            new[] { "Reef Sharks", "Outback Dingoes", "Southern Cross", "Harbour Bats", "Kiwi Thunder", "Coral Coast", "Tasman Tide", "Desert Emus" },
        };
        public static readonly string[][] Tags =
        {
            new[] { "CPW", "NTD", "VOW", "SSA", "GLH", "NGT", "PTG", "RKY" },
            new[] { "ADC", "PMW", "RVP", "AUA", "JGN", "SBS", "INT", "PTG" },
            new[] { "IRC", "MDA", "OHB", "SLX", "KSU", "BKF", "VLR", "NSG" },
            new[] { "GKO", "TPG", "AZQ", "PRV", "ILT", "CLP", "SKC", "RKN" },
            new[] { "HRD", "BLT", "JDT", "MNF", "CRC", "VHN", "TGB", "PCR" },
            new[] { "RFS", "ODG", "SCX", "HBB", "KWT", "CRL", "TST", "DEM" },
        };
    }

    /// <summary>The game plan a coach sets for a match, read from the drafted comp.</summary>
    public enum Strat { SplitPush, ObjectiveRush, Teamfight, Scale, EarlyGroup, Picks }

    /// <summary>
    /// A coach. An org has up to three; for each stat the best coach's number is what counts.
    ///   Ban &amp; pick - drafting: counters, denial, comp sense and reading the meta.
    ///   Game plan  - reads the drafted comp and picks the right plan (front-to-back fights, picks, split push...),
    ///                and how well the team executes it.
    ///   Sweet talker - talks players down when they ask for more than they're worth, and stops them raising the price.
    ///   Research   - how much is known about recruits (stars, true level) and the next opponent.
    /// </summary>
    [Serializable]
    public class CoachData
    {
        public const int Max = 3;
        public string name;
        public int age;
        public int salary;        // weekly, agreed when hired
        public int banPick, gamePlan, sweetTalk, research;   // 30-99
        public int training;      // 30-99: each coach adds TrainingPct to weekly growth, and the three stack
        public int strat;         // the plan they lean toward when the comp allows it
        public int newSeason = -1;  // the season they joined the coach pool (League.SeasonIntake; "NEW" tag)

        public int draft => banPick;          // what the draft AI reads
        public int strategy => gamePlan;
        public int Best => Mathf.Max(Mathf.Max(Mathf.Max(banPick, gamePlan), Mathf.Max(sweetTalk, research)), training);
        /// <summary>This coach's training boost: 0% at 30 up to 10% at 99. An org's coaches add theirs together.</summary>
        public float TrainingPct => Mathf.Lerp(0f, 10f, Mathf.InverseLerp(30, 99, training));
        /// <summary>The least a coach will work for: their best skill and how rounded they are.</summary>
        public int MinSalary => 20 + Mathf.RoundToInt(Mathf.Pow(Mathf.Max(0, Best - 35) / 10f, 2f) * 6f + (banPick + gamePlan + sweetTalk + research + training - 250) * 0.2f);

        public static string StratName(int s) => s switch { 0 => "Split push", 1 => "Big monster rush", 2 => "Front-to-back fights", 3 => "Scale", 4 => "Early group", _ => "Look for picks" };

        public static CoachData Composite(System.Collections.Generic.List<CoachData> list)
        {
            var c = new CoachData { name = list.Count > 0 ? list[0].name : "No coach", banPick = 30, gamePlan = 30, sweetTalk = 30, research = 30, training = 30, strat = list.Count > 0 ? list[0].strat : 2 };
            foreach (var x in list)
            {
                c.banPick = Mathf.Max(c.banPick, x.banPick); c.gamePlan = Mathf.Max(c.gamePlan, x.gamePlan);
                c.sweetTalk = Mathf.Max(c.sweetTalk, x.sweetTalk); c.research = Mathf.Max(c.research, x.research);
                c.training = Mathf.Max(c.training, x.training);
            }
            return c;
        }
    }

    /// <summary>The business side of an org.</summary>
    [Serializable]
    public class OrgData
    {
        public int tier = 1;              // 1-5 prestige
        public int training = 1;          // training facility level 1-5 (growth, recovery)
        public int merch;                 // merch shop level 0-5 (weekly income per fan)
        public int sponsorTier = 1;       // 1-5 sponsor deals (weekly income)
        public float revShare;            // league revenue share (0 for a brand-new org), grows with results
        public bool founded;              // created by the owner (not inherited)
        public int content;               // content team level 0-5 (streams, videos: fans every week)
        public int lastFanEvent = -99;    // absolute week (season x 100 + week) of the last fan event
    }

    [Serializable]
    public class OwnerData
    {
        public string name = "Owner";
    }

    /// <summary>Rules picked when the career starts.</summary>
    [Serializable]
    public class CareerSettings
    {
        public int patch = 1;            // 0 small, 1 medium, 2 big: how much each new patch shakes champion strength
        public int newChamps = 1;        // new champions released each season (1-3)
        public int tourney;              // 0 single elim, 1 double elim, 2 swiss, 3 groups (playoffs / internationals)
        public int draftMode;            // 0 standard, 1 fearless (a team can't replay a champion in a set), 2 hardcore fearless

        public static readonly string[] PatchName = { "Small", "Medium", "Big" };
        public static readonly string[] TourneyName = { "Single elimination", "Double elimination", "Swiss", "Groups" };
        public static readonly string[] DraftName = { "Standard", "Fearless", "Hardcore fearless" };
        public static readonly string[] DraftDesc =
        {
            "Any champion can be picked again next game.",
            "A team can't play a champion it already played in the series.",
            "Once either team plays a champion, nobody can pick it for the rest of the series.",
        };
    }
}
