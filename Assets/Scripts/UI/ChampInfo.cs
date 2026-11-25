using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ClutchLeague
{
    /// <summary>
    /// A champion's full card in a popup: who it is, its six stats against the rest of the roster, every ability with
    /// its numbers spelled out, how it is doing in the league, and (in a draft) how well your players know it.
    /// </summary>
    public partial class Game
    {
        static readonly string[] AbKey = { "Q", "W", "R" };

        /// <summary>Opens the card. `mine` = your five starters (draft), to list who plays it best.</summary>
        public void ShowChampInfo(ChampDef c, List<PlayerData> mine = null)
        {
            U.Clear(popup);
            var dim = U.Box(popup, new Color(0, 0, 0, 0.75f), U.Square, "Dim");
            dim.rectTransform.Fill();
            dim.raycastTarget = true;
            dim.gameObject.AddComponent<Button>().onClick.AddListener(() => U.Clear(popup));
            var box = U.Box(popup, U.Panel2);
            box.raycastTarget = true;
            box.rectTransform.At(0.5f, 0.5f, 0, 0, 1760, 1000);
            var bt = box.transform;
            var stripe = U.Box(bt, Champions.RoleColor[(int)c.role], U.Square); stripe.rectTransform.At(0, 1, 0, 0, 1760, 8, 0, 1);

            // ---- left: who it is, stats, league form
            U.Portrait(bt, c, 170).rectTransform.At(0, 1, 36, -36, 170, 170, 0, 1);
            var nm = U.Label(bt, $"<b>{c.name}</b>", 54, U.Text, TextAnchor.UpperLeft);
            nm.rectTransform.At(0, 1, 230, -34, 420, 70, 0, 1);
            string pos = string.Join(" / ", Enumerable.Range(0, 5).Where(c.Plays).Select(i => Champions.SlotName[i]));
            var sub = U.Label(bt, $"{U.Col(Champions.RoleName(c.role), Champions.RoleColor[(int)c.role])}  ·  {(c.magic ? U.Col("MAGIC", U.Blue) : U.Col("PHYSICAL", new Color(1f, 0.6f, 0.35f)))}  ·  {(c.Ranged ? "RANGED" : "MELEE")}\n{U.Col("Strong " + Champions.CurveName[(int)c.curve].ToLower(), Champions.CurveColor[(int)c.curve])}  <color=#{U.Hex(U.Dim)}>·  Plays {pos}</color>", 24, U.Text, TextAnchor.UpperLeft);
            sub.rectTransform.At(0, 1, 232, -104, 440, 70, 0, 1);
            var blurb = U.Label(bt, $"<i>{c.blurb}</i>\n<color=#{U.Hex(U.Dim)}>{TagText(c)}</color>", 22, U.Text, TextAnchor.UpperLeft);
            blurb.rectTransform.At(0, 1, 36, -222, 640, 90, 0, 1);

            var st = U.Label(bt, "STATS", 22, U.Accent, TextAnchor.UpperLeft, FontStyle.Bold);
            st.rectTransform.At(0, 1, 36, -318, 300, 30, 0, 1);
            var stats = new (string label, System.Func<ChampDef, float> get, string fmt)[]
            {
                ("Health", x => x.hp, "0"),
                ("Attack", x => x.ad, "0"),
                ("Armor", x => x.armor, "0"),
                ("Attack speed", x => x.atkSpeed, "0.00"),
                ("Range", x => x.range, "0.0"),
                ("Move speed", x => x.move, "0.00"),
            };
            for (int i = 0; i < stats.Length; i++) StatRow(bt, c, -356 - i * 60, stats[i].label, stats[i].get, stats[i].fmt);

            string form = "";
            if (League.S != null && League.S.meta.Count > c.index)
            {
                var m = League.S.meta[c.index];
                string wr = m.picks > 0 ? $"{100f * m.wins / m.picks:0}%" : "-";
                string patch = Mathf.Abs(c.patch - 1f) < 0.005f ? "untouched" : U.Col($"{(c.patch > 1 ? "+" : "")}{(c.patch - 1f) * 100:0}%", c.patch > 1 ? U.Good : U.Red);
                form = $"<b>THIS SEASON</b>   <color=#{U.Hex(U.Text)}>Win {wr}  ·  Picks {m.picks}  ·  Bans {m.bans}  ·  Patch {patch}</color>";
                var changes = Patches.ChangesOf(League.S, c).Take(3).ToList();
                if (changes.Count > 0) form += "\n<b>PATCHES</b>   " + string.Join("  ·  ", changes.Select(x => $"{x.season}.{x.patch} {U.Col(x.text, x.buff ? U.Good : U.Red)}"));
            }
            if (mine != null)
            {
                var best = mine.Select((p, i) => (p, i)).Where(t => c.Plays(t.i)).OrderByDescending(t => t.p.mastery[c.index]).ToList();
                if (best.Count == 0) best = mine.Select((p, i) => (p, i)).OrderByDescending(t => t.p.mastery[c.index]).Take(2).ToList();
                form += (form.Length > 0 ? "\n" : "") + "<b>YOUR PLAYERS</b>   <color=#" + U.Hex(U.Text) + ">" + string.Join("  ·  ", best.Select(t =>
                {
                    int ms = t.p.mastery[c.index];
                    return $"{SlotShort[t.i]} {t.p.name} {U.Col(ms.ToString(), ms >= 75 ? U.Good : ms >= 50 ? U.Text : U.Dim)}";
                })) + "</color>";
            }
            var fl = U.Label(bt, form, 22, U.Dim, TextAnchor.UpperLeft);
            fl.rectTransform.At(0, 0, 36, 30, 680, 80, 0, 0);

            // ---- right: the three abilities
            var abs = new[] { c.skill, c.skill2, c.ult };
            for (int i = 0; i < 3; i++)
            {
                var ab = abs[i];
                bool ult = i == 2;
                var card = U.Box(bt, U.Panel);
                card.rectTransform.At(1, 1, -36, -36 - i * 284, 980, 270, 1, 1);
                var ct = card.transform;
                AbilityArt.Tile(ct, ab, 100, ult).rectTransform.At(0, 1, 18, -20, 100, 100, 0, 1);
                var key = U.Box(ct, ult ? U.Accent : U.Btn, U.Circle);
                key.rectTransform.At(0, 1, 92, -94, 38, 38, 0, 1);
                var kl = U.Label(key.transform, AbKey[i], 22, ult ? U.Bg : U.Text, TextAnchor.MiddleCenter, FontStyle.Bold); kl.rectTransform.Fill();
                var an = U.Label(ct, $"<b>{(ult ? U.Col(ab.name, U.Accent) : ab.name)}</b>   <size=22><color=#{U.Hex(U.Dim)}>{KindName(ab)}  ·  {ab.cd:0}s cooldown{(ult ? "  ·  ULTIMATE" : "")}</color></size>", 34, U.Text, TextAnchor.UpperLeft);
                an.rectTransform.Fill(146, 0, 20, 24);
                var desc = U.Label(ct, ab.desc, 24, U.Text, TextAnchor.UpperLeft);
                desc.rectTransform.At(0, 1, 146, -76, 810, 40, 0, 1);
                float dh = Mathf.Max(30f, desc.preferredHeight);
                desc.rectTransform.sizeDelta = new Vector2(810, dh);
                FactChips(ct, AbilityFacts(ab), 146, -76 - dh - 16, 810, ult);
            }

            var close = U.Button(bt, "CLOSE", () => U.Clear(popup), U.Btn, 28);
            ((RectTransform)close.transform).At(1, 0, -36, 28, 300, 84, 1, 0);
        }

        /// <summary>An ability's numbers as small chips in rows (a chip never breaks across lines).</summary>
        static void FactChips(Transform parent, IEnumerable<string> facts, float x, float y, float w, bool ult)
        {
            float cx = 0, cy = y;
            var tint = ult ? new Color(1f, 0.74f, 0.2f, 0.13f) : new Color(0.45f, 0.62f, 1f, 0.13f);
            foreach (var f in facts)
            {
                var chip = U.Box(parent, tint);
                var l = U.Label(chip.transform, f, 20, new Color(0.8f, 0.88f, 1f), TextAnchor.MiddleCenter);
                l.horizontalOverflow = HorizontalWrapMode.Overflow;
                float cw = Mathf.Min(w, l.preferredWidth + 24);
                if (cx > 0 && cx + cw > w) { cx = 0; cy -= 40; }
                chip.rectTransform.At(0, 1, x + cx, cy, cw, 34, 0, 1);
                l.rectTransform.Fill();
                cx += cw + 8;
            }
        }

        static void StatRow(Transform parent, ChampDef c, float y, string label, System.Func<ChampDef, float> get, string fmt)
        {
            float v = get(c), lo = float.MaxValue, hi = float.MinValue;
            foreach (var x in Champions.All) { float g = get(x); lo = Mathf.Min(lo, g); hi = Mathf.Max(hi, g); }
            float t = hi > lo ? (v - lo) / (hi - lo) : 0.5f;
            string rank = t >= 0.8f ? "very high" : t >= 0.6f ? "high" : t >= 0.4f ? "average" : t >= 0.2f ? "low" : "very low";
            Color col = t >= 0.6f ? U.Good : t >= 0.4f ? U.Text : U.Dim;
            var l = U.Label(parent, label, 24, U.Text, TextAnchor.MiddleLeft);
            l.rectTransform.At(0, 1, 36, y, 200, 44, 0, 1);
            var bar = U.Bar(parent, U.Bg, Color.Lerp(U.Dim, Champions.RoleColor[(int)c.role], 0.7f), 0.1f + 0.9f * t, out _);
            bar.rectTransform.At(0, 1, 236, y - 12, 250, 20, 0, 1);
            var val = U.Label(parent, $"<b>{v.ToString(fmt)}</b>  <size=19>{U.Col(rank, col)}</size>", 24, U.Text, TextAnchor.MiddleLeft);
            val.rectTransform.At(0, 1, 500, y, 200, 44, 0, 1);
        }

        static string TagText(ChampDef c)
        {
            var names = new List<string>();
            foreach (Tag t in System.Enum.GetValues(typeof(Tag)))
                if (t != Tag.None && c.Has(t)) names.Add(t == Tag.AoE ? "AoE" : t.ToString());
            return string.Join("  ·  ", names);
        }

        public static string KindName(AbilityDef ab)
        {
            switch (ab.kind)
            {
                case AbKind.Dash: return "Dash";
                case AbKind.Leap: return "Leap";
                case AbKind.Nova: return "Burst around self";
                case AbKind.Shot: return ab.returns ? "Boomerang shot" : "Skillshot";
                case AbKind.Hook: return "Hook";
                case AbKind.Zone: return ab.trap > 0 ? "Hidden trap" : ab.linger > 0 ? "Lingering field" : "Ground strike";
                case AbKind.Heal: return ab.global ? "Map-wide heal" : ab.radius > 0 ? "Group heal" : "Heal";
                case AbKind.Shield: return ab.global ? "Map-wide shield" : ab.radius > 0 ? "Group shield" : "Shield";
                case AbKind.Buff: return "Self buff";
                case AbKind.Haste: return "Team haste";
                case AbKind.Blink: return "Blink strike";
                case AbKind.Execute: return "Execute";
                case AbKind.Tumble: return "Tumble";
                case AbKind.Cone: return "Cone";
                case AbKind.Beam: return "Beam";
                case AbKind.Chain: return "Chain lightning";
                case AbKind.Sweep: return "Dash-through";
                case AbKind.Global: return "Map-wide strike";
                case AbKind.Stasis: return "Stasis";
            }
            return ab.kind.ToString();
        }

        /// <summary>The ability's numbers as short facts ("160% magic damage", "stun 1.4s", "radius 2.4 m"...).</summary>
        public static List<string> AbilityFacts(AbilityDef ab)
        {
            var f = new List<string>();
            string P(float x) => $"{x * 100:0}%";
            string S(float x) => $"{x:0.#}s";
            bool support = ab.kind == AbKind.Heal || ab.kind == AbKind.Shield || ab.kind == AbKind.Buff || ab.kind == AbKind.Haste || ab.kind == AbKind.Stasis || ab.kind == AbKind.Tumble;
            if (ab.kind == AbKind.Heal && ab.power > 0) f.Add($"heals {P(ab.power)} of attack + AP");
            else if (ab.kind == AbKind.Shield && ab.power > 0) f.Add($"shield {P(ab.power)} of attack + AP for {S(ab.duration)}");
            else if (!support && ab.power > 0) f.Add($"{P(ab.power)} of attack{(ab.magic ? " + AP as magic" : " as physical")} damage" + (ab.kind == AbKind.Execute ? " (up to x2.5 on low health)" : ""));
            if (ab.charges > 0) f.Add($"{ab.charges + 1} casts in a row");
            if (ab.chains > 0) f.Add($"jumps to {ab.chains} more");
            if (ab.range > 0 && ab.kind != AbKind.Global) f.Add($"range {ab.range:0.#} m");
            if (ab.radius > 0) f.Add(ab.kind == AbKind.Cone ? $"cone {ab.radius:0.#} m, {ab.arc * 2:0}°" : $"radius {ab.radius:0.#} m");
            if (ab.delay > 0) f.Add($"lands after {S(ab.delay)}");
            if (ab.stun > 0) f.Add($"stun {S(ab.stun)}");
            if (ab.taunt) f.Add("taunts");
            if (ab.root > 0) f.Add($"root {S(ab.root)}");
            if (ab.silence > 0) f.Add($"silence {S(ab.silence)}");
            if (ab.fear > 0) f.Add($"fear {S(ab.fear)}");
            if (ab.charm > 0) f.Add($"charm {S(ab.charm)}");
            if (ab.slow > 0) f.Add($"slow {P(ab.slow)} for {S(ab.slowDur)}");
            if (ab.knock > 0) f.Add($"knocks back {ab.knock:0.#} m");
            if (ab.knock < 0) f.Add($"pulls in {-ab.knock:0.#} m");
            if (ab.burn > 0) f.Add($"burns {P(ab.burn)} more over {S(ab.burnTime)}");
            if (ab.vuln > 0) f.Add($"+{P(ab.vuln)} damage taken for {S(ab.debuffTime)}");
            if (ab.shred > 0) f.Add($"-{P(ab.shred)} armor & MR for {S(ab.debuffTime)}");
            if (ab.mark > 0) f.Add($"marks: next hit +{P(ab.mark)}");
            if (ab.drain > 0) f.Add($"heals self {P(ab.drain)} of damage");
            if (ab.pierce) f.Add("passes through");
            if (ab.returns) f.Add("hits again coming back");
            if (ab.linger > 0) f.Add($"stays {S(ab.linger)}");
            if (ab.trap > 0) f.Add($"stays armed {S(ab.trap)}");
            if (ab.kind == AbKind.Buff && ab.value > 0) f.Add($"+{P(ab.value)} attack speed");
            if (ab.kind == AbKind.Haste && ab.value > 0) f.Add($"+{P(ab.value)} move speed");
            if (ab.kind == AbKind.Haste && ab.power > 0) f.Add($"+{P(ab.power)} attack speed");
            if (ab.kind == AbKind.Tumble && ab.value > 0) f.Add($"next attack +{P(ab.value)}");
            if (ab.selfHeal > 0) f.Add(ab.kind == AbKind.Buff ? $"lifesteal {P(ab.selfHeal)}" : $"self heal {P(ab.selfHeal)}");
            if (ab.selfDR > 0) f.Add($"-{P(ab.selfDR)} damage taken");
            if (ab.stealth > 0) f.Add($"stealth {S(ab.stealth)}");
            if (ab.speedUp > 0) f.Add($"+{P(ab.speedUp)} move speed");
            if (ab.cleanse) f.Add("cleanses crowd control");
            if (ab.revive > 0) f.Add($"cheats death for {S(ab.revive)}");
            if (ab.resetOnKill) f.Add("resets on a kill");
            if ((support || ab.kind == AbKind.Nova) && ab.duration > 0 && ab.kind != AbKind.Shield) f.Add($"lasts {S(ab.duration)}");
            return f;
        }
    }
}
