using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ClutchLeague
{
    public partial class Game
    {
        RectTransform draftUi;
        int draftSel = -1, draftSlot = -1;
        int swapSel = -1;     // after the draft: the first of two players picked to trade champions
        float aiTimer;
        bool autoDraft;

        static readonly string[] SlotShort = { "TOP", "JG", "MID", "BOT", "SUP" };

        void ShowDraft()
        {
            Sfx.PlayMusic(Sfx.Track.Draft);
            Clear();
            draftSel = -1; draftSlot = -1; swapSel = -1;
            autoDraft = false;
            aiTimer = 0.9f;
            BuildDraft();
            Sfx.Whistle();
        }

        bool MyTurn => series != null && series.draft != null && !series.draft.Done && series.draft.Current.side == series.MySide && !autoDraft;

        void TickDraft()
        {
            if (draftUi == null || series?.draft == null || series.draft.Done) return;
            if (MyTurn && series.draft.Current.ban && series.draft.ShouldPassBan()) { series.draft.Apply(-1); BuildDraft(); return; }   // fearless: no champions to spare for bans
            if (MyTurn) return;
            aiTimer -= Time.deltaTime;
            if (aiTimer > 0) return;
            aiTimer = autoDraft ? 0.3f : 0.75f;
            var d = series.draft;
            bool ban = d.Current.ban;
            DraftAI.Step(d);
            if (ban) Sfx.Ban(); else Sfx.LockIn();
            draftSel = -1; draftSlot = -1;
            BuildDraft();
        }

        void LockIn()
        {
            var d = series.draft;
            if (!MyTurn || draftSel < 0 || d.Taken(draftSel) || (!d.Current.ban && d.locked[d.Current.side].Contains(draftSel))) return;
            bool ban = d.Current.ban;
            d.Apply(draftSel, draftSlot);
            if (ban) Sfx.Ban(); else Sfx.LockIn();
            draftSel = -1; draftSlot = -1;
            aiTimer = 0.75f;
            BuildDraft();
        }

        static string Positions(ChampDef c) => string.Join("/", Enumerable.Range(0, 5).Where(c.Plays).Select(i => SlotShort[i]));

        void BuildDraft()
        {
            U.Clear(screen);
            draftUi = U.Rect(screen, "Draft");
            draftUi.Fill();
            var d = series.draft;
            int mySide = series.MySide, theirSide = 1 - mySide;
            // draft over: their coach makes his role swaps; yours too if he drafted for you
            if (d.Done) { DraftAI.FinalSwaps(d, theirSide); if (autoDraft) DraftAI.FinalSwaps(d, mySide); }
            U.Arena(draftUi);

            TeamBand(mySide, true);
            TeamBand(theirSide, false);
            string turn = d.Done ? "SWAP & START" : (d.Current.side == mySide ? "YOUR " : "THEIR ") + (d.Current.ban ? "BAN" : "PICK");
            var mid = U.Label(draftUi, $"<size=24><color=#{U.Hex(U.Dim)}>GAME {series.game}  ·  SERIES {series.MyWins}-{series.TheirWins}</color></size>\n{turn}", 42, d.Done ? U.Good : (MyTurn ? U.Accent : U.Text), TextAnchor.MiddleCenter, FontStyle.Bold);
            mid.rectTransform.At(0.5f, 1, 0, -30, 380, 150, 0.5f, 1);

            // ---- champion grid
            var grid = U.Rect(draftUi, "Grid");
            grid.Span(0, 0, 0, 1); grid.offsetMin = new Vector2(20, 16); grid.offsetMax = new Vector2(1250, -240);
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            // the pool grows every season: more columns, shorter tiles
            int cols = Champions.Count <= 30 ? 6 : Champions.Count <= 42 ? 7 : 8;
            int rows = (Champions.Count + cols - 1) / cols;
            float cw = (1230f - 10f * (cols - 1)) / cols, chh = Mathf.Min(150f, (820f - 9f * (rows - 1)) / rows);
            gl.cellSize = new Vector2(cw, chh); gl.spacing = new Vector2(10, 9);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = cols;
            gl.childAlignment = TextAnchor.UpperCenter;
            var myPlayers = d.players[mySide];
            var myOpen = d.OpenSlots(mySide);
            foreach (var ch in Champions.All.OrderBy(x => x.role).ThenBy(x => x.name))
            {
                var c = ch;
                bool banned = d.bans[0].Contains(c.index) || d.bans[1].Contains(c.index);
                int pickedBy = d.picks[0].Contains(c.index) ? 0 : d.picks[1].Contains(c.index) ? 1 : -1;
                bool fearless = !banned && pickedBy < 0 && d.locked[mySide].Contains(c.index);
                bool taken = banned || pickedBy >= 0 || fearless;
                bool sel = draftSel == c.index;
                var tile = U.Box(grid, sel ? U.Accent : U.Panel);
                tile.raycastTarget = true;
                var btn = tile.gameObject.AddComponent<Button>();
                btn.onClick.AddListener(() =>
                {
                    Sfx.Click();
                    // a second tap on the picked tile opens the full card
                    if (draftSel == c.index) { ShowChampInfo(c, series.draft.players[series.MySide]); return; }
                    draftSel = c.index; draftSlot = -1; BuildDraft();
                });
                var inner = U.Box(tile.transform, sel ? U.Panel2 : U.Panel, null);
                inner.rectTransform.Fill(4, 4, 4, 4);
                U.Portrait(tile.transform, c, 64, taken).rectTransform.At(0, 1, 6, -8, 64, 64, 0, 1);
                var nm = U.Label(tile.transform, c.name, 22, taken ? U.Dim : U.Text, TextAnchor.UpperLeft, FontStyle.Bold); nm.rectTransform.anchorMin = new Vector2(0, 1); nm.rectTransform.anchorMax = new Vector2(1, 1); nm.rectTransform.pivot = new Vector2(0, 1);
                nm.rectTransform.offsetMin = new Vector2(72, -46); nm.rectTransform.offsetMax = new Vector2(-4, -14); U.Fit(nm, 12);   // fills the tile to its right edge, shrinks to fit
                var role = U.Label(tile.transform, Positions(c), 17, Champions.RoleColor[(int)c.role], TextAnchor.UpperLeft); role.rectTransform.anchorMin = new Vector2(0, 1); role.rectTransform.anchorMax = new Vector2(1, 1); role.rectTransform.pivot = new Vector2(0, 1);
                role.rectTransform.offsetMin = new Vector2(73, -72); role.rectTransform.offsetMax = new Vector2(-4, -48); U.Fit(role, 11);
                int best = Enumerable.Range(0, 5).Where(sl => c.Plays(sl)).Select(sl => myPlayers[sl].mastery[c.index]).DefaultIfEmpty(0).Max();
                var m = U.Label(tile.transform, $"your best {best}", 18, best >= 75 ? U.Good : U.Dim, TextAnchor.LowerLeft); m.rectTransform.Fill(16, 12, 6, 0);
                if (taken)
                {
                    var veil = U.Box(tile.transform, new Color(0, 0, 0, 0.6f)); veil.rectTransform.Fill(4, 4, 4, 4);
                    string tagTxt = banned ? "BANNED" : fearless ? "PLAYED" : League.T(series.TeamOnSide(pickedBy)).tag;
                    Color tc = banned ? U.Red : fearless ? U.Dim : (pickedBy == mySide ? U.Blue : U.Red);
                    var tl = U.Label(tile.transform, tagTxt, 30, tc, TextAnchor.MiddleCenter, FontStyle.Bold); tl.rectTransform.Fill();
                }
            }

            // ---- right panel: detail + coach
            var right = U.Box(draftUi, U.Panel);
            right.rectTransform.Span(1, 0, 1, 1); right.rectTransform.offsetMin = new Vector2(-650, 16); right.rectTransform.offsetMax = new Vector2(-20, -240);
            var rc = right.transform;

            if (d.Done) { SwapPanel(rc, d, mySide); return; }

            if (draftSel >= 0)
            {
                var c = Champions.Get(draftSel);
                var who = Enumerable.Range(0, 5).Where(c.Plays).Select(sl => myPlayers[sl]).OrderByDescending(p => p.mastery[c.index]).FirstOrDefault() ?? myPlayers[0];
                var nm = U.Label(rc, $"<b>{c.name}</b>  <size=22>{U.Col(Champions.RoleName(c.role), Champions.RoleColor[(int)c.role])} · {U.Col(Champions.CurveName[(int)c.curve], Champions.CurveColor[(int)c.curve])} · {Positions(c)}</size>", 36, U.Text, TextAnchor.UpperLeft);
                nm.rectTransform.Fill(30, 0, 200, 18);
                var full = U.Button(rc, "FULL INFO", () => ShowChampInfo(c, myPlayers), U.Btn, 22);
                ((RectTransform)full.transform).At(1, 1, -22, -14, 170, 54, 1, 1);
                string dimHex = U.Hex(U.Dim);
                var info = U.Label(rc, $"HP {c.hp:0} · ATK {c.ad:0} · ARM {c.armor:0} · AS {c.atkSpeed:0.00} · {(c.Ranged ? "range " + c.range.ToString("0.0") : "melee")} · {(c.magic ? "magic" : "physical")}\n<size=19><color=#{dimHex}>Your best: {who.name} ({who.mastery[c.index]}) · tap it again for the full card</color></size>", 21, U.Text, TextAnchor.UpperLeft);
                info.rectTransform.Fill(30, 0, 30, 64);
                var abs = new[] { c.skill, c.skill2, c.ult };
                for (int i = 0; i < 3; i++)
                {
                    var ab = abs[i]; bool ult = i == 2;
                    float y = -122 - i * 60;
                    AbilityArt.Tile(rc, ab, 52, ult).rectTransform.At(0, 1, 30, y, 52, 52, 0, 1);
                    var al = U.Label(rc, $"<b>{(ult ? U.Col(ab.name, U.Accent) : ab.name)}</b> <size=18><color=#{dimHex}>{AbKey[i]} · {KindName(ab)} · {ab.cd:0}s</color></size>\n<size=18><color=#{dimHex}>{ab.desc}</color></size>", 21, U.Text, TextAnchor.UpperLeft);
                    al.rectTransform.At(0, 1, 92, y + 2, 520, 60, 0, 1);
                    al.lineSpacing = 0.9f;
                }
            }
            else
            {
                var hint = U.Label(rc, MyTurn ? "Tap a champion, or take your coach's advice below." : "The other coach is deciding...", 26, U.Dim, TextAnchor.UpperLeft);
                hint.rectTransform.Fill(30, 0, 30, 30);
            }

            const float coachTop = 318f;
            var coachLbl = U.Label(rc, $"COACH {League.Mine.coach.name.ToUpper()} SAYS", 22, U.Accent, TextAnchor.UpperLeft, FontStyle.Bold);
            coachLbl.rectTransform.Fill(30, 0, 30, coachTop);
            if (MyTurn)
            {
                var sugg = DraftAI.Rank(d, mySide, 3, true);
                for (int i = 0; i < sugg.Count; i++)
                {
                    var sg = sugg[i];
                    var c = Champions.Get(sg.champ);
                    var b = U.Button(rc, "", () => { draftSel = sg.champ; draftSlot = sg.slot; BuildDraft(); }, draftSel == sg.champ ? U.Panel2 : U.Btn, 24);
                    var rt = (RectTransform)b.transform; rt.Span(0, 1, 1, 1); rt.offsetMin = new Vector2(30, -(coachTop + 36 + (i + 1) * 86)); rt.offsetMax = new Vector2(-30, -(coachTop + 36 + i * 86 + 6));
                    var t = b.GetComponentInChildren<Text>();
                    t.alignment = TextAnchor.MiddleLeft; t.fontStyle = FontStyle.Normal;
                    t.text = $"<b>{U.Col(c.name, c.color)}</b>\n<size=19><color=#{U.Hex(U.Dim)}>{sg.why}</color></size>";
                }
            }

            bool can = MyTurn && draftSel >= 0 && !d.Taken(draftSel) && (d.Current.ban || !d.locked[d.Current.side].Contains(draftSel));
            string slotTxt = "";
            if (can && !d.Current.ban) slotTxt = "\n<size=20>for " + Champions.SlotName[draftSlot >= 0 && myOpen.Contains(draftSlot) ? draftSlot : d.BestSlot(mySide, draftSel)] + (DraftState.InOrder ? $" · goes to {SlotShort[d.picks[mySide].Count]} for now" : "") + "</size>";
            var lockB = U.Button(rc, (d.Current.ban ? "BAN" : "LOCK IN") + slotTxt, LockIn, can ? (d.Current.ban ? U.Red : U.Accent) : U.Btn, 36, U.Bg);
            lockB.interactable = can;
            ((RectTransform)lockB.transform).At(0, 0, 30, 24, 330, 120, 0, 0);
            var auto = U.Button(rc, "COACH DRAFTS", () => { autoDraft = true; aiTimer = 0.2f; BuildDraft(); }, U.Btn, 26);
            ((RectTransform)auto.transform).At(1, 0, -30, 24, 230, 120, 1, 0);
        }

        /// <summary>
        /// After the draft: your five players and their champions. Tap one player, then another, to trade their
        /// champions (role swaps). The coach points out a swap that would help, if there is one.
        /// </summary>
        void SwapPanel(Transform rc, DraftState d, int mySide)
        {
            var h = U.Label(rc, "YOUR LINEUP", 28, U.Dim, TextAnchor.UpperLeft, FontStyle.Bold); h.rectTransform.Fill(30, 0, 30, 20);
            var hint = U.Label(rc, swapSel < 0 ? "Tap two players to swap their champions." : $"Swap {d.players[mySide][swapSel].name}'s champion with...", 22, swapSel < 0 ? U.Dim : U.Accent, TextAnchor.UpperLeft);
            hint.rectTransform.Fill(30, 0, 30, 58);
            var lineup = d.Lineup(mySide);
            for (int i = 0; i < lineup.Length; i++)
            {
                int slot = i;
                var p = d.players[mySide][i];
                var c = Champions.Get(lineup[i]);
                bool fits = c.Plays(i);
                bool sel = swapSel == i;
                var b = U.Button(rc, "", () =>
                {
                    Sfx.Click();
                    if (swapSel < 0) swapSel = slot;
                    else if (swapSel == slot) swapSel = -1;
                    else { d.Swap(mySide, swapSel, slot); swapSel = -1; Sfx.Pick(); }
                    BuildDraft();
                }, sel ? U.Accent : U.Btn, 22);
                var rt = (RectTransform)b.transform; rt.Span(0, 1, 1, 1);
                rt.offsetMin = new Vector2(30, -(100 + (i + 1) * 94)); rt.offsetMax = new Vector2(-30, -(100 + i * 94 + 8));
                b.GetComponentInChildren<Text>().text = "";
                var bt = b.transform;
                var pos = U.Label(bt, SlotShort[i], 24, sel ? U.Bg : U.Dim, TextAnchor.MiddleLeft, FontStyle.Bold); pos.rectTransform.At(0, 0.5f, 18, 0, 70, 60, 0, 0.5f);
                U.Portrait(bt, c, 66).rectTransform.At(0, 0.5f, 92, 0, 66, 66, 0, 0.5f);
                var nm = U.Label(bt, $"<b>{p.name}</b>  <size=20>on</size>  <b>{U.Col(c.name, sel ? U.Bg : c.color)}</b>", 26, sel ? U.Bg : U.Text, TextAnchor.UpperLeft);
                nm.rectTransform.Fill(172, 0, 10, 12);
                string fit = fits ? $"mastery {p.mastery[c.index]}" : U.Col($"OFF-POSITION ({Positions(c)})", sel ? U.Bg : U.Red) + $"  mastery {p.mastery[c.index]}";
                var fl = U.Label(bt, fit, 19, sel ? U.Bg : U.Dim, TextAnchor.LowerLeft); fl.rectTransform.Fill(172, 12, 10, 0);
            }
            // the coach's advice: how many champions sit with the wrong player, and a one-tap sort
            var best = DraftAI.BestAssignment(d, mySide);
            int wrong = 0;
            for (int k = 0; k < best.Length; k++) if (d.holder[mySide][k] != best[k]) wrong++;
            string advice = wrong == 0 ? "Coach: everyone has the right champion."
                : $"Coach: {wrong} players hold someone else's champion. Swap them, or let me.";
            var adv = U.Label(rc, advice, 21, wrong == 0 ? U.Good : U.Accent, TextAnchor.UpperLeft);
            adv.rectTransform.Span(0, 0, 1, 0); adv.rectTransform.offsetMin = new Vector2(30, 170); adv.rectTransform.offsetMax = new Vector2(wrong == 0 ? -30 : -200, 236);
            if (wrong > 0)
            {
                var doIt = U.Button(rc, "SORT IT", () => { DraftAI.SortLineup(d, mySide); swapSel = -1; Sfx.Pick(); BuildDraft(); }, U.Btn, 24);
                ((RectTransform)doIt.transform).At(1, 0, -30, 176, 150, 56, 1, 0);
            }
            int wrongNow = wrong;
            var go = U.Button(rc, "GAME PLAN", () =>
            {
                swapSel = -1;
                if (wrongNow == 0) { ShowGamePlan(); return; }
                Ask("NOT SWAPPED YET", $"{wrongNow} of your players still hold a champion meant for someone else.\nThey'll play it where they are.",
                    "SORT AND START", () => { DraftAI.SortLineup(d, mySide); ShowGamePlan(); }, "START AS IS", ShowGamePlan);
            }, U.Accent, 44, U.Bg);
            ((RectTransform)go.transform).At(0.5f, 0, 0, 24, 560, 130, 0.5f, 0);
        }

        void TeamBand(int side, bool left)
        {
            var d = series.draft;
            int team = series.TeamOnSide(side);
            var T = League.T(team);
            var band = U.Box(draftUi, U.Panel);
            band.rectTransform.At(left ? 0 : 1, 1, left ? 20 : -20, -16, 770, 210, left ? 0 : 1, 1);
            var stripe = U.Box(band.transform, T.Color, U.Square); stripe.rectTransform.At(left ? 0 : 1, 0.5f, 0, 0, 10, 210, left ? 0 : 1, 0.5f);
            var nm = U.Label(band.transform, $"<b>{T.name}</b>  <size=20><color=#{U.Hex(U.Dim)}>{(side == 0 ? "FIRST PICK" : "SECOND PICK")}</color></size>", 30, U.Text, left ? TextAnchor.UpperLeft : TextAnchor.UpperRight);
            nm.rectTransform.Fill(28, 0, 28, 10);
            var lineup = d.Lineup(side);
            for (int i = 0; i < League.TeamSize; i++)
            {
                float x = left ? 28 + i * 146 : -28 - (League.TeamSize - 1 - i) * 146;
                var slot = U.Box(band.transform, U.Panel2);
                slot.rectTransform.At(left ? 0 : 1, 1, x, -54, 138, 112, left ? 0 : 1, 1);
                var pos = U.Label(slot.transform, $"{SlotShort[i]} <color=#{U.Hex(U.Text)}>{d.players[side][i].name}</color>", 17, U.Dim, TextAnchor.UpperCenter); pos.rectTransform.Fill(2, 0, 2, 4);
                if (lineup[i] >= 0)
                {
                    var c = Champions.Get(lineup[i]);
                    U.Portrait(slot.transform, c, 58).rectTransform.At(0.5f, 1, 0, -22, 58, 58, 0.5f, 1);
                    // tap a picked champion for its card
                    slot.raycastTarget = true;
                    int sd = side;
                    slot.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx.Click(); ShowChampInfo(c, sd == series.MySide ? series.draft.players[sd] : null); });
                    var l = U.Label(slot.transform, c.name, 20, U.Text, TextAnchor.LowerCenter, FontStyle.Bold); l.rectTransform.Fill(4, 6, 4, 0); U.Fit(l, 13);
                }
            }
            string bans = string.Join("  ", d.bans[side].Select(b => U.Col("X ", U.Red) + Champions.Get(b).name));
            var bl = U.Label(band.transform, "BANS  " + bans, 20, U.Dim, left ? TextAnchor.LowerLeft : TextAnchor.LowerRight);
            bl.rectTransform.Fill(28, 10, 28, 0);
        }
    }
}
