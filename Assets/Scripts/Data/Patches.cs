using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ClutchLeague
{
    /// <summary>One concrete patch change: which champion, which number (Patches.Lever, ability slot), by how much, and its line in the notes.</summary>
    [System.Serializable]
    public class PatchChange
    {
        public int season, patch;
        public string champ;     // champion id
        public int lever, slot = -1;
        public float mul;
        public bool buff;
        public string text;
    }

    /// <summary>
    /// The living game: patches buff and nerf champions (start of every season and mid-season, sized by the career
    /// setting), and new champions join the pool each season. A new champion is generated from a seed - name, role,
    /// stats in line with its role, three abilities adapted from champions of that role, its own colours - so a
    /// save only stores the seeds.
    /// </summary>
    public static class Patches
    {
        public static readonly int[] ChampsTouched = { 5, 9, 14 };
        public static readonly float[] Strength = { 0.03f, 0.06f, 0.1f };

        // ================================================================ CONCRETE CHANGES (2026-11-24)
        // A patch no longer nudges a hidden multiplier: each touched champion gets one or two real number changes
        // (base health / attack / armour / attack speed / move speed, or one ability's damage, cooldown or crowd
        // control length), written into the patch notes and stored in `LeagueSave.patchLog`. On load the base numbers
        // are restored from a snapshot and every change is replayed in order. `ChampDef.patch` is now an estimate of
        // the net strength of a champion's changes (draft AI, solo queue, champion screens) - the match reads the
        // changed numbers themselves.
        public enum Lever { Hp, Ad, Armor, AtkSpeed, Move, AbPower, AbCd, AbCc, Legacy }

        /// <summary>How much champion strength 1% of each lever is worth (rough, from the launch balance work).</summary>
        static readonly float[] Weight = { 0.6f, 0.7f, 0.35f, 0.5f, 0.8f, 0.45f, 0.35f, 0.2f, 1f };
        public const float LeverMin = 0.7f, LeverMax = 1.3f;   // a lever never drifts more than 30% from launch

        // role -> the levers a patch reaches for
        static readonly Lever[][] RoleLevers =
        {
            new[] { Lever.Hp, Lever.Armor, Lever.AbCc, Lever.AbCd },            // tank
            new[] { Lever.Ad, Lever.Hp, Lever.AbPower, Lever.AbCd },            // fighter
            new[] { Lever.AbPower, Lever.Ad, Lever.AbCd, Lever.Move },          // assassin
            new[] { Lever.Ad, Lever.AtkSpeed, Lever.AbPower, Lever.Hp },        // marksman
            new[] { Lever.AbPower, Lever.AbCd, Lever.Hp, Lever.Move },          // mage
            new[] { Lever.AbPower, Lever.AbCd, Lever.Hp, Lever.AbCc },          // support
        };

        static readonly Dictionary<string, float[]> snap = new Dictionary<string, float[]>();
        const int AbVals = 8;   // per ability: power, cd, stun, root, slow, silence, fear, charm

        static float[] Read(ChampDef c)
        {
            var v = new float[5 + 3 * AbVals];
            v[0] = c.hp; v[1] = c.ad; v[2] = c.armor; v[3] = c.atkSpeed; v[4] = c.move;
            var abs = Abs(c);
            for (int k = 0; k < 3; k++)
            {
                var a = abs[k]; int o = 5 + k * AbVals; if (a == null) continue;
                v[o] = a.power; v[o + 1] = a.cd; v[o + 2] = a.stun; v[o + 3] = a.root; v[o + 4] = a.slow; v[o + 5] = a.silence; v[o + 6] = a.fear; v[o + 7] = a.charm;
            }
            return v;
        }

        static void Write(ChampDef c, float[] v)
        {
            c.hp = v[0]; c.ad = v[1]; c.armor = v[2]; c.atkSpeed = v[3]; c.move = v[4];
            var abs = Abs(c);
            for (int k = 0; k < 3; k++)
            {
                var a = abs[k]; int o = 5 + k * AbVals; if (a == null) continue;
                a.power = v[o]; a.cd = v[o + 1]; a.stun = v[o + 2]; a.root = v[o + 3]; a.slow = v[o + 4]; a.silence = v[o + 5]; a.fear = v[o + 6]; a.charm = v[o + 7];
            }
        }

        static AbilityDef[] Abs(ChampDef c) => new[] { c.skill, c.skill2, c.ult };

        /// <summary>The launch numbers of every champion now in the pool (taken once per champion, before any change).</summary>
        static void Snapshot() { foreach (var c in Champions.All) if (!snap.ContainsKey(c.id)) snap[c.id] = Read(c); }

        /// <summary>Puts a save's patch changes on the champions: launch numbers back, then every change in order.</summary>
        public static void Sync(LeagueSave s)
        {
            Snapshot();
            if (s.patchLog == null) s.patchLog = new List<PatchChange>();
            // saves from before concrete changes: their old strength multipliers become one "overall" change each
            while (s.patchPower.Count < Champions.Count) s.patchPower.Add(1f);
            if (s.patchLog.Count == 0)
                for (int i = 0; i < Champions.Count; i++)
                    if (Mathf.Abs(s.patchPower[i] - 1f) > 0.004f)
                        s.patchLog.Add(new PatchChange { season = s.season, patch = s.patch, champ = Champions.Get(i).id, lever = (int)Lever.Legacy, mul = s.patchPower[i], buff = s.patchPower[i] > 1f, text = $"overall strength {(s.patchPower[i] > 1 ? "+" : "")}{(s.patchPower[i] - 1f) * 100:0}% (an older patch)" });
            foreach (var c in Champions.All) { if (snap.TryGetValue(c.id, out var v)) Write(c, (float[])v.Clone()); c.patch = 1f; }
            foreach (var ch in s.patchLog)
            {
                var c = Champions.All.Find(x => x.id == ch.champ);
                if (c == null) continue;
                Pull(c, (Lever)ch.lever, ch.slot, ch.mul);
                c.patch += Impact((Lever)ch.lever, ch.mul);
            }
            for (int i = 0; i < Champions.Count; i++) { var c = Champions.Get(i); c.patch = Mathf.Clamp(c.patch, 0.75f, 1.3f); s.patchPower[i] = c.patch; }
        }

        static float Impact(Lever l, float mul) => l == Lever.AbCd ? (1f - mul) * Weight[(int)l] : (mul - 1f) * Weight[(int)l];

        /// <summary>One lever change on a champion's numbers.</summary>
        static void Pull(ChampDef c, Lever l, int slot, float mul)
        {
            var a = slot >= 0 ? Abs(c)[slot] : null;
            switch (l)
            {
                case Lever.Hp: c.hp *= mul; break;
                case Lever.Ad: c.ad *= mul; break;
                case Lever.Armor: c.armor *= mul; break;
                case Lever.AtkSpeed: c.atkSpeed *= mul; break;
                case Lever.Move: c.move *= mul; break;
                case Lever.AbPower: if (a != null) a.power *= mul; break;
                case Lever.AbCd: if (a != null) a.cd *= mul; break;
                case Lever.AbCc: if (a != null) { a.stun *= mul; a.root *= mul; a.slow = Mathf.Min(0.9f, a.slow * mul); a.silence *= mul; a.fear *= mul; a.charm *= mul; } break;
                case Lever.Legacy: c.hp *= mul; c.ad *= mul; break;
            }
        }

        /// <summary>Where a lever stands now as a share of launch (for the ±30% limit).</summary>
        static float Ratio(ChampDef c, Lever l, int slot)
        {
            if (!snap.TryGetValue(c.id, out var b)) return 1f;
            var now = Read(c);
            int i = l == Lever.Hp ? 0 : l == Lever.Ad ? 1 : l == Lever.Armor ? 2 : l == Lever.AtkSpeed ? 3 : l == Lever.Move ? 4 : -1;
            if (slot >= 0) { int o = 5 + slot * AbVals; i = l == Lever.AbPower ? o : l == Lever.AbCd ? o + 1 : o + 2; }
            if (i < 0) return 1f;
            if (l == Lever.AbCc) for (int k = 2; k < AbVals; k++) if (b[5 + slot * AbVals + k] > 0) { i = 5 + slot * AbVals + k; break; }
            return b[i] > 0 ? now[i] / b[i] : 1f;
        }

        static string CcName(AbilityDef a) => a.stun > 0 ? "stun" : a.root > 0 ? "root" : a.silence > 0 ? "silence" : a.fear > 0 ? "fear" : a.charm > 0 ? "charm" : a.slow > 0 ? "slow" : "";
        static bool Heals(AbilityDef a) => a.kind == AbKind.Heal || a.kind == AbKind.Shield || a.kind == AbKind.Haste;

        /// <summary>The patch notes line for one change, read off the numbers before and after.</summary>
        static string Describe(ChampDef c, Lever l, int slot, float[] before)
        {
            var after = Read(c);
            var a = slot >= 0 ? Abs(c)[slot] : null;
            int o = 5 + Mathf.Max(0, slot) * AbVals;
            switch (l)
            {
                case Lever.Hp: return $"base health {before[0]:0} → {after[0]:0}";
                case Lever.Ad: return $"base attack {before[1]:0.#} → {after[1]:0.#}";
                case Lever.Armor: return $"base armour {before[2]:0.#} → {after[2]:0.#}";
                case Lever.AtkSpeed: return $"attack speed {before[3]:0.00} → {after[3]:0.00}";
                case Lever.Move: return $"move speed {before[4]:0.00} → {after[4]:0.00}";
                case Lever.AbPower: return $"{a.name} {(Heals(a) ? "strength" : "damage")} {(after[o] / before[o] - 1f) * 100:+0;-0}%";
                case Lever.AbCd: return $"{a.name} cooldown {before[o + 1]:0.#} s → {after[o + 1]:0.#} s";
                case Lever.AbCc:
                {
                    string cc = CcName(a);
                    int k = cc == "stun" ? 2 : cc == "root" ? 3 : cc == "slow" ? 4 : cc == "silence" ? 5 : cc == "fear" ? 6 : 7;
                    return cc == "slow" ? $"{a.name} slow {before[o + k] * 100:0}% → {after[o + k] * 100:0}%" : $"{a.name} {cc} {before[o + k]:0.##} s → {after[o + k]:0.##} s";
                }
            }
            return "";
        }

        public static void Apply(LeagueSave s, System.Random rng)
        {
            Sync(s);
            s.patch++;
            int size = Mathf.Clamp(s.settings.patch, 0, 2);
            int buffs = 0, nerfs = 0;
            var names = new List<string>();
            // champions doing too well get nerfed more often, ones nobody plays get buffed
            var order = Enumerable.Range(0, Champions.Count).OrderBy(_ => rng.Next()).Take(ChampsTouched[size]).ToList();
            foreach (int ci in order)
            {
                var c = Champions.Get(ci);
                var m = s.meta[ci];
                float wr = m.picks >= 4 ? (m.wins + 2f) / (m.picks + 4f) : 0.5f;
                bool buff = wr < 0.5f ? rng.NextDouble() < 0.75 : wr > 0.55f ? rng.NextDouble() < 0.25 : rng.NextDouble() < 0.5;
                // a champion that's been pushed a long way one way is pulled back first
                if (c.patch > 1.15f) buff = false; else if (c.patch < 0.85f) buff = true;
                float d = Strength[size] * (0.5f + (float)rng.NextDouble() * 0.5f) * (buff ? 1 : -1);
                var pool = RoleLevers[(int)c.role];
                int count = rng.NextDouble() < 0.5 ? 1 : 2;
                var used = new HashSet<string>();
                for (int k = 0; k < count; k++)
                {
                    for (int tries = 0; tries < 8; tries++)
                    {
                        var l = pool[rng.Next(pool.Length)];
                        int slot = -1;
                        if (l == Lever.AbPower || l == Lever.AbCd || l == Lever.AbCc)
                        {
                            slot = rng.NextDouble() < 0.25 ? 2 : rng.Next(0, 2);
                            var a = Abs(c)[slot];
                            if (a == null || (l == Lever.AbPower && a.power <= 0) || (l == Lever.AbCd && a.cd <= 0) || (l == Lever.AbCc && CcName(a) == "")) continue;
                        }
                        if (!used.Add(l + ":" + slot)) continue;
                        float share = d / count;
                        float mul = l == Lever.AbCd ? 1f - share / Weight[(int)l] : 1f + share / Weight[(int)l];
                        // keep the lever within ±30% of launch
                        float r0 = Ratio(c, l, slot);
                        mul = Mathf.Clamp(r0 * mul, LeverMin, LeverMax) / Mathf.Max(0.01f, r0);
                        if (Mathf.Abs(mul - 1f) < 0.01f) continue;
                        var before = Read(c);
                        Pull(c, l, slot, mul);
                        c.patch = Mathf.Clamp(c.patch + Impact(l, mul), 0.75f, 1.3f);
                        bool isBuff = Impact(l, mul) > 0;
                        s.patchLog.Add(new PatchChange { season = s.season, patch = s.patch, champ = c.id, lever = (int)l, slot = slot, mul = mul, buff = isBuff, text = Describe(c, l, slot, before) });
                        break;
                    }
                }
                if (buff) buffs++; else nerfs++;
                names.Add((buff ? "+" : "-") + c.name);
            }
            for (int i = 0; i < Champions.Count; i++) s.patchPower[i] = Champions.Get(i).patch;
            s.patchNotes = $"Patch {s.season}.{s.patch}: {buffs} buffed, {nerfs} nerfed ({string.Join(", ", names)}). Details: Champions > PATCH NOTES.";
        }

        /// <summary>The changes of one champion (newest patch first), for the champion card.</summary>
        public static List<PatchChange> ChangesOf(LeagueSave s, ChampDef c) =>
            s?.patchLog == null ? new List<PatchChange>() : s.patchLog.Where(x => x.champ == c.id).OrderByDescending(x => x.season * 100 + x.patch).ToList();

        // ================================================================ NEW CHAMPIONS
        static readonly string[] A = { "Va", "Kor", "Zel", "Mor", "Thy", "Sil", "Ash", "Bre", "Cal", "Dru", "Esk", "Fyr", "Gal", "Hel", "Iro", "Jor", "Lys", "Nyr", "Oro", "Pyr", "Quo", "Rha", "Syl", "Tor", "Ula", "Vex", "Wyn", "Xan", "Yor", "Zar" };
        static readonly string[] B = { "eth", "ian", "ora", "ax", "is", "ul", "en", "ika", "os", "yn", "ara", "ok", "elle", "ius", "an", "ix", "a", "or" };

        public static ChampDef Make(int seed)
        {
            var r = new System.Random(seed);
            var roles = (Role[])System.Enum.GetValues(typeof(Role));
            var role = roles[r.Next(roles.Length)];
            var peers = Champions.All.Where(c => c.role == role && c.index < Champions.BaseCount).ToList();
            string name;
            do name = A[r.Next(A.Length)] + B[r.Next(B.Length)];
            while (Champions.All.Any(c => c.name == name));
            float V() => 0.94f + (float)r.NextDouble() * 0.12f;
            var t1 = peers[r.Next(peers.Count)]; var t2 = peers[r.Next(peers.Count)]; var t3 = peers[r.Next(peers.Count)];
            var col = Color.HSVToRGB((float)r.NextDouble(), 0.55f, 0.9f);
            var c = new ChampDef
            {
                id = "new_" + seed, name = name, role = role,
                hp = peers.Average(p => p.hp) * V(), ad = peers.Average(p => p.ad) * V(), armor = peers.Average(p => p.armor) * V(),
                range = t1.range, atkSpeed = peers.Average(p => p.atkSpeed) * V(), move = peers.Average(p => p.move),
                tags = t1.tags | (t3.tags & (Tag.Engage | Tag.Peel | Tag.Burst)), positions = t1.positions | t2.positions,
                color = col, blurb = $"New this season: a {role.ToString().ToLower()} built from fresh ideas.",
            };
            var names = new HashSet<string>();
            c.skill = Remix(t1.skill, r, names); c.skill2 = Remix(t2.skill2, r, names); c.ult = Remix(t3.ult, r, names);
            Vfx.CopyFx(c.skill.name, t1.skill.name); Vfx.CopyFx(c.skill2.name, t2.skill2.name); Vfx.CopyFx(c.ult.name, t3.ult.name);
            AbilityLooks.Derive(c.skill.name, t1.skill, seed * 7 + 1, col); AbilityLooks.Derive(c.skill2.name, t2.skill2, seed * 7 + 2, col); AbilityLooks.Derive(c.ult.name, t3.ult, seed * 7 + 3, col);
            Vfx.CopyBasic(c.id, t1.id);
            Champions.SetDamageType(c);
            c.curve = (Curve)(((seed % 3) + 3) % 3);   // from the seed itself, not the stream (older saves' new champions keep their stats)
            ChampArt.Recolor(c, t1, r);
            return c;
        }

        static readonly string[] Adj = { "Ember", "Frost", "Storm", "Iron", "Shadow", "Thorn", "Sun", "Moon", "Void", "Tide", "Ash", "Glass", "Wild", "Bone", "Star" };
        static readonly string[] Noun = { "Rush", "Burst", "Lash", "Veil", "Snare", "Roar", "Spiral", "Strike", "Bloom", "Surge", "Crash", "Pulse", "Fang", "Wake", "Rain" };

        static AbilityDef Remix(AbilityDef src, System.Random r, HashSet<string> names)
        {
            var a = (AbilityDef)typeof(AbilityDef).GetMethod("MemberwiseClone", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(src, null);
            string n;
            do n = Adj[r.Next(Adj.Length)] + " " + Noun[r.Next(Noun.Length)];
            while (names.Contains(n) || Champions.All.Any(c => c.skill.name == n || c.skill2?.name == n || c.ult.name == n));
            names.Add(n);
            a.name = n;
            a.power *= 0.92f + (float)r.NextDouble() * 0.16f;
            a.cd = Mathf.Round(a.cd * (0.9f + (float)r.NextDouble() * 0.2f));
            return a;
        }

        /// <summary>Adds the season's new champions (count from the career setting) and everything that sizes by champion count.</summary>
        public static List<ChampDef> Release(LeagueSave s, System.Random rng)
        {
            var added = new List<ChampDef>();
            for (int k = 0; k < Mathf.Clamp(s.settings.newChamps, 1, 3); k++)
            {
                int seed = s.seed * 31 + s.season * 977 + k * 13;
                s.newChampSeeds.Add(seed);
                added.Add(Champions.AddNew(Make(seed)));
            }
            Grow(s, rng);
            return added;
        }

        /// <summary>After champions are added: meta, patch power, and every player's mastery arrays.</summary>
        public static void Grow(LeagueSave s, System.Random rng)
        {
            while (s.meta.Count < Champions.Count) s.meta.Add(new ChampStat());
            Sync(s);
            foreach (var p in s.players)
            {
                if (p.mastery.Length >= Champions.Count) continue;
                var m = new int[Champions.Count];
                System.Array.Copy(p.mastery, m, p.mastery.Length);
                for (int i = p.mastery.Length; i < m.Length; i++)
                    m[i] = Champions.Get(i).Plays(p.position) ? rng.Next(20, 50) : rng.Next(5, 25);   // nobody has mastered a new champion
                p.mastery = m;
            }
        }

        /// <summary>A loaded or new save: the base roster plus the save's released champions, in order.</summary>
        public static void Restore(LeagueSave s, System.Random rng)
        {
            Champions.ResetToBase();
            foreach (var seed in s.newChampSeeds) Champions.AddNew(Make(seed));
            Grow(s, rng);
        }
    }
}
