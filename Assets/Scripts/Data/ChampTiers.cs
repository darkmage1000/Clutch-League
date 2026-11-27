using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ClutchLeague
{
    /// <summary>
    /// Champion tier list (2026-11-27, user: "in the champions tab show our research level's idea of which champions are
    /// S-C tier: 100 research gets it right from their stats and win rates, 75 mostly right, 50 is 50/50, below that just
    /// bad at guessing").
    /// True strength (Score): the league win rate (shrunk toward 50% by WinPrior games, so a champion with few games
    /// leans on the rest), base stats against the others of its class (effective health and attack damage x speed,
    /// each against the class median), and the patch. Tiers by rank: S the top TierShare[0], A the next, B, then C.
    /// Your read (Seen): the same scores plus noise of NoiseFor(research) x their spread, re-ranked into the same
    /// shares. The noise is fixed per champion for a patch (seeded by season and patch count), so a guess doesn't
    /// flicker week to week; the true scores still move with the win rates.
    /// Measured accuracy (share of champions put in their true tier, Accuracy): see CLAUDE.md.
    /// </summary>
    public static class ChampTiers
    {
        public static readonly string[] Names = { "S", "A", "B", "C" };
        public static readonly float[] TierShare = { 0.15f, 0.25f, 0.35f, 0.25f };
        public static float WinPrior = 12f, WinW = 6f, StatW = 1f, PatchW = 4f;

        static int key = int.MinValue;
        static int[] trueT, seenT;
        static float[] scores; static float scoreMean, scoreSd = 1f;
        static readonly Dictionary<string, float[]> reads = new Dictionary<string, float[]>();

        /// <summary>
        /// A coach's read of every champion (2026-11-27: the drafts use it too): the true scores plus noise by the
        /// coach's research, in units of the scores' spread (z, mean 0). Fixed per coach, season and patch, so the
        /// Champions tab (your coach's read) and your coach's draft suggestions agree.
        /// </summary>
        public static float[] ReadFor(CoachData coach)
        {
            Ensure();
            int research = coach != null ? coach.research : 30;
            string id = (coach?.name ?? "?") + "|" + research;
            if (reads.TryGetValue(id, out var r0)) return r0;
            var S = League.S;
            int patches = S?.patchLog?.Count ?? 0;
            int h = 17; foreach (char ch in coach?.name ?? "?") h = h * 31 + ch;
            float noise = NoiseFor(research);
            var z = new float[scores.Length];
            for (int c = 0; c < z.Length; c++)
            {
                var r = new System.Random(c * 7919 + (S?.season ?? 0) * 104729 + patches * 613 + h);
                double u1 = 1.0 - r.NextDouble(), u2 = r.NextDouble();
                float g = (float)(System.Math.Sqrt(-2 * System.Math.Log(u1)) * System.Math.Cos(2 * System.Math.PI * u2));
                z[c] = (scores[c] - scoreMean) / scoreSd + g * noise;
            }
            reads[id] = z;
            return z;
        }

        /// <summary>The research rating that reads the tiers (your staff's best).</summary>
        public static int ResearchLevel => League.S == null || League.S.myTeam < 0 ? 30 : League.T(League.S.myTeam).coach.research;

        /// <summary>Noise in units of the score spread: none at 99+, 0.2 at 75, 0.85 at 50, 3 at 30.</summary>
        public static float NoiseFor(int research)
        {
            if (research >= 99) return 0f;
            if (research >= 75) return Mathf.Lerp(0.2f, 0f, (research - 75) / 24f);
            if (research >= 50) return Mathf.Lerp(0.85f, 0.2f, (research - 50) / 25f);
            return Mathf.Lerp(3f, 0.85f, Mathf.Clamp01((research - 30) / 20f));
        }

        /// <summary>How the read is described next to the research level.</summary>
        public static string ReadWord(int research) => research >= 95 ? "spot on" : research >= 72 ? "mostly right" : research >= 50 ? "a coin flip" : "guesswork";

        public static float Score(int c)
        {
            var ch = Champions.Get(c);
            var m = League.S != null && League.S.meta.Count > c ? League.S.meta[c] : null;
            float wr = m == null ? 0.5f : (m.wins + WinPrior * 0.5f) / (m.picks + WinPrior);
            var peers = Champions.All.Where(x => x.role == ch.role).ToList();
            float medE = Median(peers.Select(Ehp)), medD = Median(peers.Select(Dps));
            float stats = 0.5f * Mathf.Log(Ehp(ch) / Mathf.Max(1f, medE)) + 0.5f * Mathf.Log(Dps(ch) / Mathf.Max(0.01f, medD));
            return (wr - 0.5f) * WinW + stats * StatW + (ch.patch - 1f) * PatchW;
        }

        static float Ehp(ChampDef c) => c.hp * (100f + c.armor) / 100f;
        static float Dps(ChampDef c) => c.ad * c.atkSpeed;
        static float Median(IEnumerable<float> v) { var l = v.OrderBy(x => x).ToList(); return l.Count == 0 ? 1f : l[l.Count / 2]; }

        public static int True(int c) { Ensure(); return trueT[c]; }
        public static int Seen(int c) { Ensure(); return seenT[c]; }

        /// <summary>Share of champions your staff puts in their true tier right now.</summary>
        public static float Accuracy() { Ensure(); int ok = 0; for (int i = 0; i < trueT.Length; i++) if (trueT[i] == seenT[i]) ok++; return ok / (float)Mathf.Max(1, trueT.Length); }

        static void Ensure()
        {
            var S = League.S;
            int n = Champions.Count;
            int patches = S?.patchLog?.Count ?? 0;
            int k = S == null ? 0 : (S.season * 100 + S.week) * 1000 + ResearchLevel + patches * 7 + n * 131071 + S.meta.Sum(x => x.picks) * 3;
            if (k == key && trueT != null && trueT.Length == n) return;
            key = k;
            reads.Clear();
            var score = new float[n];
            for (int c = 0; c < n; c++) score[c] = Score(c);
            trueT = Rank(score);
            scores = score;
            scoreMean = score.Average();
            scoreSd = Mathf.Max(0.0001f, Mathf.Sqrt(score.Select(x => (x - scoreMean) * (x - scoreMean)).Average()));
            seenT = Rank(ReadFor(S != null && S.myTeam >= 0 ? League.T(S.myTeam).coach : null));
        }

        static int[] Rank(float[] s)
        {
            int n = s.Length;
            var order = Enumerable.Range(0, n).OrderByDescending(i => s[i]).ToList();
            var t = new int[n];
            int at = 0;
            for (int tier = 0; tier < 4; tier++)
            {
                int cnt = tier == 3 ? n - at : Mathf.RoundToInt(n * TierShare[tier]);
                for (int i = 0; i < cnt && at < n; i++) t[order[at++]] = tier;
            }
            return t;
        }

        /// <summary>(tests) accuracy at a given research level with the current scores, averaged over seeds.</summary>
        public static float AccuracyAt(int research, int seeds = 20)
        {
            int n = Champions.Count;
            var score = new float[n];
            for (int c = 0; c < n; c++) score[c] = Score(c);
            var tt = Rank(score);
            float mean = score.Average(), sd = Mathf.Sqrt(score.Select(x => (x - mean) * (x - mean)).Average());
            float noise = NoiseFor(research) * sd, sum = 0;
            for (int k = 0; k < seeds; k++)
            {
                var r = new System.Random(k * 977 + research);
                var seen = new float[n];
                for (int c = 0; c < n; c++)
                {
                    double u1 = 1.0 - r.NextDouble(), u2 = r.NextDouble();
                    seen[c] = score[c] + (float)(System.Math.Sqrt(-2 * System.Math.Log(u1)) * System.Math.Cos(2 * System.Math.PI * u2)) * noise;
                }
                var st = Rank(seen); int ok = 0;
                for (int c = 0; c < n; c++) if (st[c] == tt[c]) ok++;
                sum += ok / (float)n;
            }
            return sum / seeds;
        }
    }
}
