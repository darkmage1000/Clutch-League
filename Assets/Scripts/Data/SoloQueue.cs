using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ClutchLeague
{
    /// <summary>One ranked account on a region's server: a pro (player id) or an amateur.</summary>
    [Serializable]
    public class SoloAccount
    {
        public string name;
        public int region;
        public int player = -1;          // a pro's PlayerData id; -1 = an amateur
        public float skill;              // amateurs: their level (pros are read from their stats each week)
        public float mmr;
        public int wins, losses;         // this season
        public int role;                 // main position slot
        public int[] mains = new int[0]; // amateurs' favourite champions
        public int[] played = new int[0];// games per champion this season (pros and amateurs): their most played is shown
    }

    /// <summary>A champion on one server this season.</summary>
    [Serializable]
    public class SoloChamp { public int picks, wins; public float bans; }

    [Serializable]
    public class SoloRegion { public int games; public List<SoloChamp> champs = new List<SoloChamp>(); }

    /// <summary>
    /// Ranked solo queue on each region's server (2026-11-24). Every pro and free agent has an account, plus
    /// `Amateurs` per region (a handful of them as good as pros). Each week every account plays a batch of games:
    /// pros about as much as they stream (Streaming.Hours: starters least, the bench and the off-season most),
    /// amateurs 10-35. A game is won with the chance that the account's true level beats the MMR it's playing at,
    /// nudged by the champion's patch strength; MMR moves 22 a game, so it drifts toward true level with real streaks.
    /// The champions played (pros from their mastery, amateurs from their mains, everyone sometimes the meta pick)
    /// build each server's win and pick rates; bans follow strength and popularity. A new season soft-resets MMR and
    /// halves the champion stats.
    /// </summary>
    public static class SoloQueue
    {
        public const int Amateurs = 300;
        public const float Gain = 22f;
        static LeagueSave S => League.S;

        // ---------------------------------------------------------------- ranks
        public static readonly string[] Tiers = { "Iron", "Bronze", "Silver", "Gold", "Platinum", "Emerald", "Diamond", "Master", "Grandmaster", "Challenger" };
        public static readonly Color[] TierCol =
        {
            new Color(0.55f, 0.5f, 0.48f), new Color(0.72f, 0.48f, 0.3f), new Color(0.72f, 0.76f, 0.82f), new Color(1f, 0.8f, 0.3f), new Color(0.35f, 0.85f, 0.8f),
            new Color(0.3f, 0.85f, 0.5f), new Color(0.55f, 0.65f, 1f), new Color(0.8f, 0.45f, 1f), new Color(1f, 0.4f, 0.4f), new Color(1f, 0.85f, 0.45f),
        };
        public const float MasterAt = 2100f;
        /// <summary>The MMR a level 0-100 player settles at: 50 -> 1700, 80 -> 2540.</summary>
        public static float TrueMmr(float skill) => 300f + skill * 28f;

        /// <summary>
        /// Tier index and the text ("Challenger 612 LP", "Diamond II 45 LP") for an account at a ladder place. The
        /// server shows its top 250: 1-50 Challenger, 51-150 Grandmaster, 151-250 Master, LP = MMR above the 250th
        /// (`cutoff`). Below that, 200 MMR per tier under the cutoff (Diamond, Emerald, Platinum...), 50 per division.
        /// </summary>
        public static int Tier(SoloAccount a, int place, float cutoff, out string text)
        {
            if (place <= 250)
            {
                int t = place <= 50 ? 9 : place <= 150 ? 8 : 7;
                text = $"{Tiers[t]} {Mathf.Max(0, Mathf.RoundToInt(a.mmr - cutoff))} LP";
                return t;
            }
            float below = Mathf.Max(0f, cutoff - a.mmr);
            int tier = Mathf.Clamp(6 - (int)(below / 200f), 0, 6);
            float into = 200f - (below - (6 - tier) * 200f);
            into = Mathf.Clamp(into, 0f, 199.9f);
            int div = 4 - Mathf.Clamp((int)(into / 50f), 0, 3);
            string[] roman = { "", "I", "II", "III", "IV" };
            text = $"{Tiers[tier]} {roman[div]} {Mathf.RoundToInt(into % 50f * 2f)} LP";
            return tier;
        }

        /// <summary>The MMR of a server's 250th account (the Master line).</summary>
        public static float Cutoff(List<SoloAccount> ladder) => ladder.Count == 0 ? MasterAt : ladder[Mathf.Min(249, ladder.Count - 1)].mmr;

        // ---------------------------------------------------------------- set up / upkeep
        /// <summary>Accounts for every player and the amateurs (new careers and older saves), champion tables sized.</summary>
        public static void Ensure()
        {
            if (S == null) return;
            var r = new System.Random(S.seed * 7 + 41);
            if (S.soloq == null) S.soloq = new List<SoloAccount>();
            if (S.soloRegions == null) S.soloRegions = new List<SoloRegion>();
            while (S.soloRegions.Count < Regions.Count) S.soloRegions.Add(new SoloRegion());
            foreach (var reg in S.soloRegions) while (reg.champs.Count < Champions.Count) reg.champs.Add(new SoloChamp());
            var have = new HashSet<int>(S.soloq.Where(a => a.player >= 0).Select(a => a.player));
            foreach (var p in S.players)
            {
                if (p.retired || have.Contains(p.id)) continue;
                S.soloq.Add(new SoloAccount { name = p.name, region = HomeRegion(p), player = p.id, mmr = TrueMmr(ProSkill(p)) + (float)(r.NextDouble() * 200 - 100), role = p.position, played = new int[Champions.Count] });
            }
            for (int reg = 0; reg < Regions.Count; reg++)
            {
                int n = S.soloq.Count(a => a.player < 0 && a.region == reg);
                var used = new HashSet<string>(S.soloq.Select(a => a.name));
                for (; n < Amateurs; n++)
                {
                    // most amateurs are 35-65; a long tail reaches pro level (the best few are 80+)
                    float sk = Mathf.Clamp(50f + Gauss(r) * 11f, 20f, 88f);
                    int role = r.Next(0, 5);
                    var pool = Enumerable.Range(0, Champions.Count).Where(c => Champions.Get(c).Plays(role)).ToList();
                    if (pool.Count == 0) pool = Enumerable.Range(0, Champions.Count).ToList();
                    var mains = new int[3];
                    for (int k = 0; k < 3; k++) mains[k] = pool[r.Next(pool.Count)];
                    S.soloq.Add(new SoloAccount { name = League.LadderName(r, used), region = reg, skill = sk, mmr = TrueMmr(sk) + (float)(r.NextDouble() * 300 - 150), role = role, mains = mains, played = new int[Champions.Count] });
                }
            }
            foreach (var a in S.soloq)
            {
                if (a.played == null || a.played.Length < Champions.Count) { var p2 = new int[Champions.Count]; if (a.played != null) Array.Copy(a.played, p2, a.played.Length); a.played = p2; }
                if (a.mains == null) a.mains = new int[0];
            }
        }

        static float Gauss(System.Random r) { double u1 = 1.0 - r.NextDouble(), u2 = r.NextDouble(); return (float)(Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2.0 * Math.PI * u2)); }

        static int HomeRegion(PlayerData p) => p.teamIdx >= 0 ? League.T(p.teamIdx).region : p.region;

        /// <summary>A pro's solo queue level: their lane overall, with a little from their best champion.</summary>
        public static float ProSkill(PlayerData p) => p.Overall * 0.9f + p.mastery[p.BestChamp()] * 0.1f;

        static float Power(int c) => Champions.Get(c).patch;

        /// <summary>One week of ranked for every account on every server.</summary>
        public static void Week()
        {
            if (S == null) return;
            Ensure();
            var r = new System.Random(S.seed + S.season * 911 + S.week * 53 + S.windowWeek * 7 + S.phase * 3);
            int n = Champions.Count;
            var gamesBy = new int[Regions.Count];
            // the meta pick: what people copy when they aren't on their mains (strong champions, steeply)
            var meta = new float[n]; float metaSum = 0;
            for (int c = 0; c < n; c++) { meta[c] = Mathf.Pow(Power(c), 12f); metaSum += meta[c]; }
            foreach (var a in S.soloq)
            {
                PlayerData p = a.player >= 0 ? League.P(a.player) : null;
                if (p != null && p.retired) continue;
                if (p != null) { a.region = HomeRegion(p); a.role = p.position; a.name = p.name; }
                else a.skill = Mathf.Clamp(a.skill + Gauss(r) * 0.4f, 20f, 90f);
                float skill = p != null ? ProSkill(p) : a.skill;
                float target = TrueMmr(skill);
                int games = p != null ? 6 + Mathf.RoundToInt(Streaming.Hours(p) * 1.6f) : r.Next(10, 36);
                var sr = S.soloRegions[a.region];
                for (int g = 0; g < games; g++)
                {
                    int champ = PickChamp(a, p, r, meta, metaSum);
                    float pw = 1f / (1f + Mathf.Pow(10f, (a.mmr - target) / 400f));
                    pw = Mathf.Clamp01(pw + (Power(champ) - 1f) * 1.4f);
                    bool win = r.NextDouble() < pw;
                    a.mmr += win ? Gain : -Gain;
                    if (win) a.wins++; else a.losses++;
                    a.played[champ]++;
                    var sc = sr.champs[champ]; sc.picks++; if (win) sc.wins++;
                }
                gamesBy[a.region] += games;
            }
            // games on a server = picks / 10; bans: 10 a game, shared by strength and popularity
            for (int reg = 0; reg < Regions.Count; reg++)
            {
                var sr = S.soloRegions[reg];
                float games = gamesBy[reg] / 10f;
                sr.games += Mathf.RoundToInt(games);
                float sum = 0; var w = new float[n];
                for (int c = 0; c < n; c++) { var sc = sr.champs[c]; float pop = (sc.picks + 5f) / (sr.games * 10f + 5f * n); w[c] = Mathf.Pow(Power(c), 14f) * (0.3f + pop * n); sum += w[c]; }
                for (int c = 0; c < n; c++) sr.champs[c].bans += games * Mathf.Min(0.85f, 10f * w[c] / sum) * (0.9f + 0.2f * (float)r.NextDouble());
            }
        }

        static int PickChamp(SoloAccount a, PlayerData p, System.Random r, float[] meta, float metaSum)
        {
            double roll = r.NextDouble();
            if (roll < 0.15)
            {
                // the meta pick
                float x = (float)r.NextDouble() * metaSum;
                for (int c = 0; c < meta.Length; c++) { x -= meta[c]; if (x <= 0) return c; }
                return meta.Length - 1;
            }
            if (p != null)
            {
                // a pro plays what they're good at
                var top = p.TopChamps(3).ToList();
                return roll < 0.6 ? top[0] : roll < 0.82 ? top[Mathf.Min(1, top.Count - 1)] : top[Mathf.Min(2, top.Count - 1)];
            }
            if (a.mains.Length == 0) return r.Next(0, meta.Length);
            return roll < 0.55 ? a.mains[0] : roll < 0.8 ? a.mains[1 % a.mains.Length] : a.mains[2 % a.mains.Length];
        }

        /// <summary>A new season: MMR soft reset toward 1500, records cleared, champion stats halved.</summary>
        public static void NewSeason()
        {
            if (S?.soloq == null) return;
            foreach (var a in S.soloq) { a.mmr = 1500f + (a.mmr - 1500f) * 0.6f; a.wins = a.losses = 0; if (a.played != null) for (int i = 0; i < a.played.Length; i++) a.played[i] /= 2; }
            foreach (var sr in S.soloRegions) { sr.games /= 2; foreach (var c in sr.champs) { c.picks /= 2; c.wins /= 2; c.bans /= 2; } }
        }

        /// <summary>A server's ladder, best first (retired players left out).</summary>
        public static List<SoloAccount> Ladder(int region) =>
            S.soloq.Where(a => a.region == region && (a.player < 0 || !League.P(a.player).retired)).OrderByDescending(a => a.mmr).ToList();

        public static int Main(SoloAccount a)
        {
            int best = -1, n = 0;
            for (int c = 0; c < a.played.Length; c++) if (a.played[c] > n) { n = a.played[c]; best = c; }
            return best;
        }
    }
}
