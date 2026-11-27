using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ClutchLeague
{
    /// <summary>
    /// 1V1 LAB (2026-11-27, user: "a 1v1 mode where I can test every character and pick my player stats on each for a
    /// true test" / "give me the ability to level the champs, grant items"). From the Champions tab. Each side: champion,
    /// level, mastery, playstyle, the seven laner stats and three item slots (pick any item, or AUTO BUILD from a gold
    /// amount = the build the AI would buy). WATCH DUEL plays one on the map; RUN 20 plays twenty headless and shows the
    /// win rate, average length, the winner's health left and damage. Settings live in Lab (session only).
    /// </summary>
    public partial class Game
    {
        string labResult = "";
        MatchSim labSim;
        Image[] labHp; Text[] labHpText; Text labTimer, labBanner;
        Image[,] labCd, labIcon; Text[,] labCdText;
        bool labWatching;

        public void ShowLab()
        {
            if (labWatching) { view.Teardown(); labWatching = false; labSim = null; }
            Clear();
            var title = U.Label(screen, "<b>1V1 LAB</b>   <size=24>test any champion against any other, with the player stats, level and items you choose</size>", 44, U.Text, TextAnchor.UpperLeft);
            title.rectTransform.At(0, 1, 30, -18, 1500, 60, 0, 1);
            var back = U.Button(screen, "BACK", () => { Sfx.Click(); ShowHub(); }, U.Btn, 26);
            ((RectTransform)back.transform).At(1, 1, -20, -14, 180, 70, 1, 1);
            for (int t = 0; t < 2; t++) LabPanel(t);

            var watch = U.Button(screen, "WATCH DUEL", () => { Sfx.Click(); WatchLabDuel(); }, U.Accent, 30, U.Bg);
            ((RectTransform)watch.transform).At(0.5f, 0, -330, 96, 300, 84, 0.5f, 0);
            var run = U.Button(screen, $"RUN {Lab.Runs} DUELS", () => { Sfx.Click(); RunLab(); }, U.Btn, 28);
            ((RectTransform)run.transform).At(0.5f, 0, 0, 96, 300, 84, 0.5f, 0);
            var swap = U.Button(screen, "SWAP SIDES", () => { Sfx.Click(); var a = Lab.Sides[0]; Lab.Sides[0] = Lab.Sides[1]; Lab.Sides[1] = a; labResult = ""; ShowLab(); }, U.Btn, 26);
            ((RectTransform)swap.transform).At(0.5f, 0, 330, 96, 300, 84, 0.5f, 0);
            var res = U.Label(screen, labResult, 24, U.Text, TextAnchor.UpperCenter);
            res.rectTransform.At(0.5f, 0, 0, 84, 1800, 76, 0.5f, 1);
        }

        void LabPanel(int t)
        {
            var sd = Lab.Sides[t];
            bool left = t == 0;
            Color tc = left ? U.Blue : U.Red;
            var panel = U.Box(screen, U.Panel2);
            panel.rectTransform.At(left ? 0 : 1, 1, left ? 20 : -20, -92, 930, 790, left ? 0 : 1, 1);
            var p = panel.transform;
            var stripe = U.Box(p, tc, U.Square); stripe.rectTransform.At(0, 1, 0, 0, 930, 6, 0, 1);
            var ch = Champions.Get(sd.champ);
            // champion
            U.Portrait(p, ch, 110).rectTransform.At(0, 1, 20, -20, 110, 110, 0, 1);
            var nm = U.Label(p, $"{U.Col(left ? "BLUE" : "RED", tc)}  <b>{ch.name}</b>\n<size=22>{U.Col(Champions.RoleName(ch.role), Champions.RoleColor[(int)ch.role])} · {(ch.Ranged ? "ranged" : "melee")} · {(ch.magic ? "magic" : "physical")}</size>", 34, U.Text, TextAnchor.UpperLeft);
            nm.rectTransform.At(0, 1, 146, -22, 520, 90, 0, 1);
            var pick = U.Button(p, "CHANGE", () => { Sfx.Click(); LabPickChamp(t); }, U.Btn, 24);
            ((RectTransform)pick.transform).At(1, 1, -20, -30, 200, 64, 1, 1);

            // level, mastery, style
            Stepper(p, "LEVEL", sd.level.ToString(), 20, -150, () => { sd.level = Mathf.Max(1, sd.level - 1); ShowLab(); }, () => { sd.level = Mathf.Min(MatchSim.MaxLevel, sd.level + 1); ShowLab(); });
            Stepper(p, "MASTERY", sd.mastery.ToString(), 375, -150, () => { sd.mastery = Mathf.Max(0, sd.mastery - 10); ShowLab(); }, () => { sd.mastery = Mathf.Min(100, sd.mastery + 10); ShowLab(); });
            var st = U.Button(p, sd.style.ToString().ToUpper(), () => { sd.style = (Playstyle)(((int)sd.style + 1) % 3); ShowLab(); }, U.Btn, 22);
            ((RectTransform)st.transform).At(1, 1, -20, -150, 180, 60, 1, 1);

            // stats: the seven laner stats, two columns, -5 / +5
            var sh = U.Label(p, "PLAYER STATS", 22, U.Accent, TextAnchor.UpperLeft, FontStyle.Bold); sh.rectTransform.At(0, 1, 20, -226, 300, 30, 0, 1);
            for (int i = 0; i < 3; i++)
            {
                int v = i == 0 ? 50 : i == 1 ? 75 : 99;
                var q = U.Button(p, "ALL " + v, () => { for (int k = 0; k < sd.stats.Length; k++) sd.stats[k] = v; ShowLab(); }, U.Btn, 20);
                ((RectTransform)q.transform).At(1, 1, -20 - (2 - i) * 132, -220, 124, 46, 1, 1);
            }
            for (int i = 0; i < PlayerData.Laner.Length; i++)
            {
                int k = i;
                float x = i < 4 ? 20 : 470, y = -280 - (i % 4) * 66;
                Stepper(p, PlayerData.StatName[(int)PlayerData.Laner[i]].ToUpper(), sd.stats[i].ToString(), x, y,
                    () => { sd.stats[k] = Mathf.Max(0, sd.stats[k] - 5); ShowLab(); }, () => { sd.stats[k] = Mathf.Min(100, sd.stats[k] + 5); ShowLab(); }, 200);
            }
            var hint = U.Label(p, "CS, Harass and Roam are a laner's game sense: decisions, spacing, when to commit.", 18, U.Dim, TextAnchor.UpperLeft);
            hint.rectTransform.At(0, 1, 470, -478, 440, 50, 0, 1);

            // items
            var ih = U.Label(p, sd.HandItems ? "ITEMS (picked)" : $"ITEMS (auto build for {sd.gold} G)", 22, U.Accent, TextAnchor.UpperLeft, FontStyle.Bold);
            ih.rectTransform.At(0, 1, 20, -546, 500, 30, 0, 1);
            int[] shown = sd.HandItems ? sd.items : LabAutoItems(t);
            for (int k = 0; k < 3; k++)
            {
                int slot = k;
                var it = Items.Get(shown[k]);
                var tile = ItemArt.Tile(p, it, 96); tile.rectTransform.At(0, 1, 20 + k * 112, -584, 96, 96, 0, 1);
                tile.raycastTarget = true;
                tile.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx.Click(); LabPickItem(t, slot); });
                if (!sd.HandItems) { var dim = U.Box(tile.transform, new Color(0, 0, 0, 0.35f)); dim.rectTransform.Fill(); dim.raycastTarget = false; }
            }
            var iname = U.Label(p, string.Join("\n", shown.Where(x => x >= 0).Select(x => U.Col(Items.Get(x).name, Items.TierColor[(int)Items.Get(x).tier]))), 20, U.Text, TextAnchor.UpperLeft);
            iname.rectTransform.At(0, 1, 360, -584, 300, 100, 0, 1);
            int gi = System.Array.IndexOf(Lab.GoldSteps, sd.gold); if (gi < 0) gi = 3;
            Stepper(p, "GOLD", sd.gold.ToString(), 20, -700, () => { sd.gold = Lab.GoldSteps[Mathf.Max(0, gi - 1)]; ShowLab(); }, () => { sd.gold = Lab.GoldSteps[Mathf.Min(Lab.GoldSteps.Length - 1, gi + 1)]; ShowLab(); }, 120);
            var auto = U.Button(p, "AUTO BUILD", () => { Sfx.Click(); sd.items = new[] { -1, -1, -1 }; ShowLab(); }, sd.HandItems ? U.Btn : U.Accent, 22, sd.HandItems ? U.Text : U.Bg);
            ((RectTransform)auto.transform).At(1, 1, -20, -700, 220, 60, 1, 1);
            var tip = U.Label(p, "Tap an item slot to pick any item. AUTO BUILD = what the AI buys with the gold.", 18, U.Dim, TextAnchor.UpperLeft);
            tip.rectTransform.At(0, 1, 20, -764, 880, 26, 0, 1);
        }

        /// <summary>A label, a value and - / + buttons.</summary>
        void Stepper(Transform p, string label, string value, float x, float y, System.Action minus, System.Action plus, float labelW = 130)
        {
            var l = U.Label(p, label, 20, U.Dim, TextAnchor.MiddleLeft, FontStyle.Bold); l.rectTransform.At(0, 1, x, y, labelW, 60, 0, 1);
            U.Fit(l, 14);
            var m = U.Button(p, "-", () => { Sfx.Click(); minus(); }, U.Btn, 30); ((RectTransform)m.transform).At(0, 1, x + labelW, y, 60, 60, 0, 1);
            var v = U.Label(p, value, 30, U.Text, TextAnchor.MiddleCenter, FontStyle.Bold); v.rectTransform.At(0, 1, x + labelW + 60, y, 90, 60, 0, 1);
            var pl = U.Button(p, "+", () => { Sfx.Click(); plus(); }, U.Btn, 30); ((RectTransform)pl.transform).At(0, 1, x + labelW + 150, y, 60, 60, 0, 1);
        }

        /// <summary>What the AI would buy with this side's gold against the other side (shown greyed until picked by hand).</summary>
        int[] LabAutoItems(int t)
        {
            var keep = Lab.Sides[t].items; Lab.Sides[t].items = new[] { -1, -1, -1 };
            var sim = Lab.NewDuel(1);
            Lab.Sides[t].items = keep;
            return (int[])sim.duelists[t].items.Clone();
        }

        void LabPickChamp(int t)
        {
            U.Clear(popup);
            var veil = U.Box(popup, new Color(0, 0, 0, 0.75f), U.Square, "Dim"); veil.rectTransform.Fill(); veil.raycastTarget = true;
            veil.gameObject.AddComponent<Button>().onClick.AddListener(() => U.Clear(popup));
            var box = U.Box(popup, U.Panel2); box.raycastTarget = true; box.rectTransform.At(0.5f, 0.5f, 0, 0, 1700, 980, 0.5f, 0.5f);
            var h = U.Label(box.transform, "<b>PICK A CHAMPION</b>", 36, U.Text, TextAnchor.UpperLeft); h.rectTransform.At(0, 1, 30, -20, 800, 50, 0, 1);
            var close = U.Button(box.transform, "CLOSE", () => U.Clear(popup), U.Btn, 24); ((RectTransform)close.transform).At(1, 1, -20, -16, 180, 64, 1, 1);
            var list = U.Scroll(box.transform, out var sr, 10);
            ((RectTransform)sr.transform).Fill(20, 20, 20, 96);
            var all = Champions.All.OrderBy(c => c.role).ThenBy(c => c.name).ToList();
            const int per = 10;
            for (int r0 = 0; r0 < all.Count; r0 += per)
            {
                var row = U.Row(list, 10, TextAnchor.MiddleLeft); row.Size(150);
                for (int k = r0; k < Mathf.Min(all.Count, r0 + per); k++)
                {
                    var c = all[k];
                    bool on = Lab.Sides[t].champ == c.index;
                    var b = U.Button(row.transform, "", () => { Sfx.Click(); Lab.Sides[t].champ = c.index; Lab.Sides[t].items = new[] { -1, -1, -1 }; labResult = ""; U.Clear(popup); ShowLab(); }, on ? U.Accent : U.Btn, 18, on ? U.Bg : U.Text);
                    b.Size(150, 156);
                    U.Portrait(b.transform, c, 84).rectTransform.At(0.5f, 1, 0, -8, 84, 84, 0.5f, 1);
                    var bl = b.GetComponentInChildren<Text>();
                    bl.text = $"<b>{c.name}</b>\n<size=15>{U.Col(Champions.RoleName(c.role), on ? U.Bg : Champions.RoleColor[(int)c.role])}</size>";
                    bl.alignment = TextAnchor.LowerCenter; bl.rectTransform.Fill(4, 6, 4, 90); U.Fit(bl, 12);
                }
            }
        }

        void LabPickItem(int t, int slot)
        {
            U.Clear(popup);
            var veil = U.Box(popup, new Color(0, 0, 0, 0.75f), U.Square, "Dim"); veil.rectTransform.Fill(); veil.raycastTarget = true;
            veil.gameObject.AddComponent<Button>().onClick.AddListener(() => U.Clear(popup));
            var box = U.Box(popup, U.Panel2); box.raycastTarget = true; box.rectTransform.At(0.5f, 0.5f, 0, 0, 1500, 980, 0.5f, 0.5f);
            var h = U.Label(box.transform, $"<b>ITEM SLOT {slot + 1}</b>", 36, U.Text, TextAnchor.UpperLeft); h.rectTransform.At(0, 1, 30, -20, 600, 50, 0, 1);
            var none = U.Button(box.transform, "EMPTY SLOT", () => { SetLabItem(t, slot, -1); }, U.Btn, 22); ((RectTransform)none.transform).At(1, 1, -220, -16, 220, 64, 1, 1);
            var close = U.Button(box.transform, "CLOSE", () => U.Clear(popup), U.Btn, 24); ((RectTransform)close.transform).At(1, 1, -20, -16, 180, 64, 1, 1);
            var list = U.Scroll(box.transform, out var sr, 6);
            ((RectTransform)sr.transform).Fill(20, 20, 20, 96);
            foreach (var it in Items.All.OrderByDescending(x => (int)x.tier).ThenBy(x => x.name))
            {
                var itc = it;
                var row = U.Button(list, "", () => { Sfx.Click(); SetLabItem(t, slot, itc.index); }, U.Btn, 20);
                row.Size(84);
                ItemArt.Tile(row.transform, it, 68).rectTransform.At(0, 0.5f, 10, 0, 68, 68, 0, 0.5f);
                var tx = row.GetComponentInChildren<Text>();
                tx.text = $"<b>{U.Col(it.name, Items.TierColor[(int)it.tier])}</b>  <size=18><color=#{U.Hex(U.Dim)}>{it.total} G</color></size>\n<size=18>{Items.StatLine(it)}</size>";
                tx.alignment = TextAnchor.MiddleLeft; tx.rectTransform.Fill(92, 4, 10, 4); U.Fit(tx, 12);
            }
        }

        void SetLabItem(int t, int slot, int item)
        {
            var sd = Lab.Sides[t];
            // first hand pick: start from the auto build so the other slots don't empty
            if (!sd.HandItems) sd.items = LabAutoItems(t);
            sd.items[slot] = item;
            labResult = "";
            U.Clear(popup);
            ShowLab();
        }

        void RunLab()
        {
            var r = Lab.Run(Lab.Runs, Random.Range(1, 1000000));
            var a = Champions.Get(Lab.Sides[0].champ); var b = Champions.Get(Lab.Sides[1].champ);
            labResult = $"{U.Col(a.name, U.Blue)} {r.blueWins} - {r.games - r.blueWins} {U.Col(b.name, U.Red)}   ({100f * r.blueWins / r.games:0}% blue)   ·   avg {r.time / r.games:0.0} s   ·   winner kept {100f * r.hpLeftWinner / r.games:0}% health   ·   damage {r.dmgBlue / r.games:0} vs {r.dmgRed / r.games:0}{(r.timeouts > 0 ? $"   ·   {r.timeouts} went to the {MatchSim.DuelCap:0} s limit" : "")}";
            ShowLab();
        }

        // ---------------------------------------------------------------- watching one
        void WatchLabDuel()
        {
            Clear();
            labSim = Lab.NewDuel(Random.Range(1, 1000000));
            view.Begin(labSim, false, U.Blue, U.Red);
            view.showFog = false;
            view.speed = 1f;
            view.onEvent = null;
            // the camera starts on the duel (it used to glide in from the base and miss the opening)
            view.SnapTo((labSim.duelists[0].pos + labSim.duelists[1].pos) * 0.5f, 1f);
            labWatching = true;
            labHp = new Image[2]; labHpText = new Text[2];
            labCd = new Image[2, 3]; labIcon = new Image[2, 3]; labCdText = new Text[2, 3];
            for (int t = 0; t < 2; t++)
            {
                var u = labSim.duelists[t]; bool left = t == 0;
                float ax = left ? 0 : 1, sx = left ? 1 : -1;
                var card = U.Box(screen, new Color(0.06f, 0.07f, 0.1f, 0.92f));
                card.rectTransform.At(ax, 1, 20 * sx, -14, 700, 200, ax, 1);
                U.Portrait(card.transform, u.champ, 100).rectTransform.At(ax, 1, 14 * sx, -14, 100, 100, ax, 1);
                var nm = U.Label(card.transform, $"<b>{u.champ.name}</b>  <size=22>Lv {u.level} · {string.Join(", ", u.items.Where(x => x >= 0).Select(x => Items.Get(x).name))}</size>", 30, U.Text, left ? TextAnchor.UpperLeft : TextAnchor.UpperRight);
                nm.rectTransform.At(ax, 1, 128 * sx, -10, 560, 44, ax, 1); U.Fit(nm, 16);
                var bar = U.Bar(card.transform, new Color(0, 0, 0, 0.6f), left ? U.Blue : U.Red, 1f, out labHp[t]);
                bar.rectTransform.At(ax, 1, 128 * sx, -60, 556, 30, ax, 1);
                labHpText[t] = U.Label(bar.transform, "", 18, U.Text, TextAnchor.MiddleCenter, FontStyle.Bold); labHpText[t].rectTransform.Fill();
                // the three abilities: icon with a cooldown sweep, name and time left (the ult is locked before level 6)
                var abs = new[] { u.champ.skill, u.champ.skill2, u.champ.ult };
                for (int k = 0; k < 3; k++)
                {
                    float x = (14 + k * 228) * sx;
                    var tile = AbilityArt.Tile(card.transform, abs[k], 64, k == 2);
                    tile.rectTransform.At(ax, 1, x, -116, 64, 64, ax, 1);
                    labIcon[t, k] = tile.transform.GetChild(0).GetComponent<Image>();
                    var cd = U.Box(tile.transform, new Color(0, 0, 0, 0.72f), U.Square, "Cd");
                    cd.rectTransform.Fill();
                    cd.type = Image.Type.Filled; cd.fillMethod = Image.FillMethod.Radial360;
                    cd.fillOrigin = (int)Image.Origin360.Top; cd.fillClockwise = false; cd.fillAmount = 0;
                    labCd[t, k] = cd;
                    var an = U.Label(card.transform, $"<b>{(k == 2 ? "R" : k == 0 ? "Q" : "W")} {abs[k].name}</b>", 18, k == 2 ? U.Accent : U.Text, left ? TextAnchor.UpperLeft : TextAnchor.UpperRight);
                    an.rectTransform.At(ax, 1, x + 72 * sx, -118, 150, 26, ax, 1); U.Fit(an, 12);
                    labCdText[t, k] = U.Label(card.transform, "", 22, U.Good, left ? TextAnchor.UpperLeft : TextAnchor.UpperRight, FontStyle.Bold);
                    labCdText[t, k].rectTransform.At(ax, 1, x + 72 * sx, -148, 150, 30, ax, 1);
                }
            }
            labTimer = U.Label(screen, "0.0", 40, U.Accent, TextAnchor.UpperCenter, FontStyle.Bold); labTimer.rectTransform.At(0.5f, 1, 0, -20, 300, 60, 0.5f, 1);
            labBanner = U.Label(screen, "", 60, U.Text, TextAnchor.MiddleCenter, FontStyle.Bold); labBanner.rectTransform.At(0.5f, 0.8f, 0, 0, 1600, 110);
            var ol = labBanner.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0, 0, 0, 0.8f); ol.effectDistance = new Vector2(3, -3);
            float[] speeds = { 0.5f, 1f, 2f };
            for (int i = 0; i < speeds.Length; i++)
            {
                float sp = speeds[i];
                var b = U.Button(screen, sp + "x", () => { view.speed = sp; }, U.Btn, 26);
                ((RectTransform)b.transform).At(0, 0, 20 + i * 104, 20, 96, 72, 0, 0);
            }
            var again = U.Button(screen, "AGAIN", () => { Sfx.Click(); view.Teardown(); WatchLabDuel(); }, U.Accent, 28, U.Bg);
            ((RectTransform)again.transform).At(1, 0, -230, 20, 200, 72, 1, 0);
            var back = U.Button(screen, "BACK TO LAB", () => { Sfx.Click(); ShowLab(); }, U.Btn, 26);
            ((RectTransform)back.transform).At(1, 0, -20, 20, 200, 72, 1, 0);
        }

        void TickLab()
        {
            if (!labWatching || labSim == null || labHp == null) return;
            for (int t = 0; t < 2; t++)
            {
                var u = labSim.duelists[t];
                U.SetBar(labHp[t], u.alive ? u.HpPct : 0f);
                labHpText[t].text = $"{Mathf.Max(0, Mathf.CeilToInt(u.alive ? u.hp : 0))} / {Mathf.RoundToInt(u.maxHp)}";
                var abs = new[] { u.champ.skill, u.champ.skill2, u.champ.ult };
                for (int k = 0; k < 3; k++)
                {
                    bool locked = k == 2 && u.level < Brain.UltLevel;
                    float left = u.CdOf(abs[k]), full = Mathf.Max(0.1f, abs[k].cd * (1f - u.cdr));
                    labCd[t, k].fillAmount = locked ? 1f : Mathf.Clamp01(left / full);
                    labIcon[t, k].color = locked ? new Color(0.55f, 0.55f, 0.55f, 1f) : Color.white;
                    labCdText[t, k].text = locked ? U.Col($"Lv {Brain.UltLevel}", U.Dim) : left > 0.05f ? U.Col($"{left:0.0} s", U.Red) : "READY";
                }
            }
            labTimer.text = $"{labSim.time:0.0} s";
            // keep the camera between the two duelists
            var da = labSim.duelists[0]; var db = labSim.duelists[1];
            view.LookAt(da.alive && db.alive ? (da.pos + db.pos) * 0.5f : da.alive ? da.pos : db.pos, 0.5f);
            if (labSim.over && labBanner.text == "")
            {
                var w = labSim.duelists[labSim.winner];
                labBanner.text = $"{U.Col(w.champ.name.ToUpper() + " WINS", labSim.winner == 0 ? U.Blue : U.Red)}\n<size=30>{(labSim.timedOut ? $"time limit - {100f * w.HpPct:0}% health to {100f * labSim.duelists[1 - labSim.winner].HpPct:0}%" : $"{100f * w.HpPct:0}% health left, {labSim.time:0.0} s")}</size>";
            }
        }
    }
}
