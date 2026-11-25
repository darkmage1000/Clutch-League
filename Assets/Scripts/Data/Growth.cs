using System;
using System.Linq;
using UnityEngine;

namespace ClutchLeague
{
    /// <summary>
    /// How players develop. Stats run 0-100. A rookie is 16 and has 100 points spread over the role's seven stats at
    /// random, so some rookies look special and some look raw. Every week a player gains points by age (handed out
    /// as +1 / +2 bumps, mostly into what they're training), growth slows to nothing at 26 (30 for a rare Late
    /// Bloomer), then they lose points every week - slowly at 27, fast by 31, and by 32 they're weaker than a rookie.
    /// Better coaching means more points per week. A year is WeeksPerYear training weeks (the off-season runs as a
    /// bootcamp so the calendar doesn't change how fast players grow).
    /// </summary>
    public static class Growth
    {
        public const int WeeksPerYear = 24;
        public const int RookieAge = 16;
        public const int RookiePoints = 100;
        public const double LateBloomerChance = 0.06;
        /// <summary>
        /// Pace of all growth, and the taper near a ceiling (2026-11-24, user: "I have 22 year olds at max
        /// development"): a point aimed at a stat lands with chance room / Taper (at least TaperMin), so the last
        /// points before a ceiling come slowly and players top out around 24-26 instead of 21-22.
        /// </summary>
        public static float Pace = 0.85f, Taper = 20f, TaperMin = 0.2f;
        /// <summary>Weekly stat-up rolls by star rating (index 1-5): the stars are what drive growth.</summary>
        public static readonly float[] StarMul = { 1f, 0.55f, 0.75f, 1f, 1.25f, 1.55f };

        /// <summary>Points gained (or lost, negative) this week at an age.</summary>
        public static int WeeklyPoints(PlayerData p, System.Random r)
        {
            int age = p.age;
            if (p.lateBloomer)
            {
                // grows on through 29, then ages four years later than everyone else
                if (age >= 26 && age <= 29) return 1;
                if (age >= 30) age -= 4;
            }
            if (age <= 18) return r.Next(3, 6);
            if (age <= 23) return r.Next(1, 5);
            if (age == 24) return r.Next(1, 3);
            if (age == 25) return 1;
            if (age == 26) return 0;
            switch (age)
            {
                case 27: return -1;
                case 28: return -2;
                case 29: return -5;
                case 30: return -9;
                case 31: return -15;
                default: return -25;
            }
        }

        /// <summary>A brand-new rookie's stats: 100 points spread at random over the role's seven (2026-11-25: none
        /// wasted on stats the role doesn't use; they start at 0).</summary>
        public static void SeedRookie(PlayerData p, System.Random r)
        {
            var role = PlayerData.RoleStats(p.position);
            var w = new float[PlayerData.StatCount];
            float sum = 0;
            for (int i = 0; i < w.Length; i++)
            {
                float x = (float)r.NextDouble();
                w[i] = Array.IndexOf(role, (Stat)i) >= 0 ? x * x + 0.05f : 0f;   // squared: spiky talents
                sum += w[i];
            }
            int left = RookiePoints;
            for (int i = 0; i < w.Length; i++) { p.stats[i] = Mathf.FloorToInt(RookiePoints * w[i] / sum); left -= p.stats[i]; }
            while (left-- > 0) p.stats[(int)role[r.Next(0, role.Length)]]++;
            p.age = RookieAge;
            p.lateBloomer = r.NextDouble() < LateBloomerChance;
            p.growthBank = 0;
            // ceilings: talent sets the level, the role's stats go higher, and a rookie who already shows a stat
            // tends to have more room in it; a late bloomer has a little extra everywhere
            // stars set the ceiling: a 3-star tops out as an ordinary pro, a 5-star can be the best in the world
            float talent = (p.stars - 1) / 4f;
            for (int i = 0; i < w.Length; i++)
            {
                bool own = Array.IndexOf(role, (Stat)i) >= 0;
                float c = (own ? 47f : 28f) + 44f * talent + (float)(r.NextDouble() * 20 - 10) + p.stats[i] * 0.6f + (p.lateBloomer ? 5f : 0f);
                p.cap[i] = Mathf.Clamp(Mathf.RoundToInt(c), p.stats[i] + 5, 100);
            }
        }

        /// <summary>
        /// One week of training. Gains are scaled by coaching (1 = average) and talent; half of them go into the
        /// stat being trained (or champion mastery), the rest into the role's stats with a little spill elsewhere.
        /// Losses come off stats at random, the higher ones a bit more.
        /// </summary>
        public static void Week(PlayerData p, float coaching, System.Random r)
        {
            int pts = WeeklyPoints(p, r);
            if (pts > 0)
            {
                p.growthBank += pts * coaching * StarMul[Mathf.Clamp(p.stars, 1, 5)] * Pace;
                int give = Mathf.FloorToInt(p.growthBank);
                p.growthBank -= give;
                var role = PlayerData.RoleStats(p.position);
                while (give > 0)
                {
                    int bump = Mathf.Min(give, r.Next(1, 3));
                    give -= bump;
                    bool trained = r.NextDouble() < 0.5;
                    if (trained && (p.focus < 0 || p.focus >= PlayerData.StatCount))
                    {
                        // champion practice: mastery climbs fast (and faster on a champion that suits them)
                        float k = p.Prefers(Champions.Get(p.focusChamp)) ? 1.5f : 1f;
                        p.mastery[p.focusChamp] = Mathf.Min(100, p.mastery[p.focusChamp] + Mathf.RoundToInt(bump * 2.5f * k));
                        p.KeepMasteryCap(p.focusChamp);   // a fourth mastered champion pushes the weakest one under the line
                        continue;
                    }
                    // the rest goes into the role's seven (2026-11-25: 30% used to spill into any of the eleven)
                    int st = trained ? p.focus : (int)role[r.Next(0, role.Length)];
                    // a stat at its ceiling passes the point to the role stat with the most room left; at every
                    // ceiling the work goes nowhere (that's a player who has peaked)
                    if (p.stats[st] >= p.cap[st])
                    {
                        st = -1; int room = 0;
                        foreach (var x in role) { int left = p.cap[(int)x] - p.stats[(int)x]; if (left > room) { room = left; st = (int)x; } }
                        if (st < 0) continue;
                    }
                    if (Taper > 0f && r.NextDouble() > Mathf.Max(TaperMin, (p.cap[st] - p.stats[st]) / Taper)) continue;   // near the ceiling: slow
                    p.stats[st] = Mathf.Min(p.cap[st], p.stats[st] + bump);
                }
            }
            else if (pts < 0)
            {
                // aging comes off the role's seven (the others aren't used, so losing them would soften decline)
                var role = PlayerData.RoleStats(p.position);
                for (int k = 0; k < -pts; k++)
                {
                    int a = (int)role[r.Next(0, role.Length)], b = (int)role[r.Next(0, role.Length)];
                    int st = p.stats[a] >= p.stats[b] ? a : b;
                    if (p.stats[st] > 0) p.stats[st]--;
                }
            }
        }

        /// <summary>
        /// A training week that's recorded (League.EndWeek): what each stat gained (or lost), the champion mastery
        /// from practice, and the lane overall afterwards - so the roster can show who is growing and who isn't.
        /// </summary>
        public static void Tracked(PlayerData p, float coaching, System.Random r)
        {
            var before = (int[])p.stats.Clone();
            int fc = Mathf.Clamp(p.focusChamp, 0, p.mastery.Length - 1), mBefore = p.mastery[fc];
            Week(p, coaching, r);
            if (p.gainLast == null || p.gainLast.Length < PlayerData.StatCount) p.gainLast = new int[PlayerData.StatCount];
            int sum = 0;
            for (int i = 0; i < PlayerData.StatCount; i++) { p.gainLast[i] = p.stats[i] - before[i]; sum += p.gainLast[i]; }
            p.masteryGainLast = p.mastery[fc] - mBefore;
            if (p.gainLog == null) p.gainLog = new System.Collections.Generic.List<int>();
            if (p.ovrLog == null) p.ovrLog = new System.Collections.Generic.List<float>();
            p.gainLog.Add(sum); p.ovrLog.Add(p.Overall);
            if (p.Overall > p.peakOvr) p.peakOvr = p.Overall;
            while (p.gainLog.Count > 8) p.gainLog.RemoveAt(0);
            while (p.ovrLog.Count > 9) p.ovrLog.RemoveAt(0);
        }

        /// <summary>Every stat of the player's role at its ceiling: training can't raise them any more.</summary>
        public static bool Peaked(PlayerData p)
        {
            foreach (var st in PlayerData.RoleStats(p.position)) if (p[st] < p.cap[(int)st]) return false;
            return true;
        }

        /// <summary>A coach's 40-99 training rating as a growth multiplier (0.75 - 1.3).</summary>
        public static float CoachMul(int training) => Mathf.Lerp(0.75f, 1.3f, Mathf.InverseLerp(40, 99, training));

        // ---------------------------------------------------------------- WHAT TRAINING CAN STILL DO (2026-11-24)
        /// <summary>The age a player stops gaining stat points (26; 30 for a late bloomer). Training does nothing from then.</summary>
        public static int StopAge(PlayerData p) => p.lateBloomer ? 30 : 26;
        public static bool Grows(PlayerData p) => p.age < StopAge(p);

        /// <summary>Stat points a typical week gives at this age (before coaching and stars): 4 / 2.5 / 1.5 / 1 / 0.</summary>
        public static float TypicalPoints(PlayerData p)
        {
            if (!Grows(p)) return 0f;
            if (p.lateBloomer && p.age >= 26) return 1f;
            return (p.age <= 18 ? 4f : p.age <= 23 ? 2.5f : p.age == 24 ? 1.5f : 1f) * Pace;
        }

        /// <summary>Points left before a stat reaches the player's ceiling.</summary>
        public static int Room(PlayerData p, int st) => Mathf.Max(0, p.cap[st] - p.stats[st]);

        /// <summary>A stat worth training: one their position uses, still under its ceiling.</summary>
        public static bool StatHelps(PlayerData p, int st) => st >= 0 && st < PlayerData.StatCount && Array.IndexOf(PlayerData.RoleStats(p.position), (Stat)st) >= 0 && Room(p, st) > 0;

        /// <summary>A champion worth practising: one played in their position, not already at 100 mastery.</summary>
        public static bool ChampHelps(PlayerData p, int c) => c >= 0 && c < Champions.Count && Champions.Get(c).Plays(p.position) && p.mastery[c] < 100;

        /// <summary>What we'd suggest: the role stat with the most room (its own three first), else their best champion with room.</summary>
        public static int Suggested(PlayerData p)
        {
            var rs = PlayerData.RoleStats(p.position);
            int best = -1, room = 0;
            for (int k = 0; k < rs.Length; k++) { int st = (int)rs[k], r = Room(p, st) + (k < 3 ? 6 : 0); if (Room(p, st) > 0 && r > room) { room = r; best = st; } }
            return best >= 0 ? best : PlayerData.StatCount;
        }

        /// <summary>A focus that no longer helps (a stat their position doesn't use or one at its ceiling, a champion
        /// they don't play or have at 100) is swapped for the suggestion before the week's training.</summary>
        public static void FixFocus(PlayerData p)
        {
            bool champ = p.focus < 0 || p.focus >= PlayerData.StatCount;
            if (champ ? ChampHelps(p, p.focusChamp) : StatHelps(p, p.focus)) return;
            int s = Suggested(p);
            if (s < PlayerData.StatCount) { p.focus = s; return; }
            int bc = -1;
            for (int c = 0; c < Champions.Count; c++) if (ChampHelps(p, c) && (bc < 0 || p.mastery[c] > p.mastery[bc])) bc = c;
            if (bc >= 0) { p.focus = PlayerData.StatCount; p.focusChamp = bc; }
        }

        /// <summary>
        /// Saves from before the slower growth (2026-11-24): every stat their position uses that a player under 25
        /// had already taken to its ceiling gets 2 more points of room per year under 25, so they keep
        /// growing into their mid-twenties like players who start now. Everyone in the league gets it, once.
        /// </summary>
        public static void RoomForOldSaves(LeagueSave S)
        {
            foreach (var p in S.players)
            {
                if (p.retired || p.age >= 25) continue;
                int add = 2 * (25 - p.age);
                foreach (var st in PlayerData.RoleStats(p.position))
                    if (p.stats[(int)st] >= p.cap[(int)st]) p.cap[(int)st] = Mathf.Min(100, p.cap[(int)st] + add);
            }
        }

        /// <summary>The training focus an average coach picks: the weakest of the role's own three stats.</summary>
        public static void AutoFocus(PlayerData p)
        {
            var rs = PlayerData.RoleStats(p.position);
            p.focus = (int)rs.Take(3).OrderBy(st => p[st]).First();
        }

        /// <summary>Plays a rookie's career forward to an age (for players who exist when a career starts).</summary>
        public static void FastForward(PlayerData p, int toAge, float coaching, System.Random r)
        {
            while (p.age < toAge)
            {
                for (int w = 0; w < WeeksPerYear; w++)
                {
                    if (w % 6 == 0) AutoFocus(p);
                    Week(p, coaching, r);
                }
                p.age++;
            }
        }
    }
}
