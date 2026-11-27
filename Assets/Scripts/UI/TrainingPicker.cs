using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ClutchLeague
{
    /// <summary>
    /// Training picker (2026-11-24): tap TRAINING on a roster row. Only choices that still help are offered - the
    /// stats their position uses that are under their ceiling, and champions they play in that position below 100
    /// mastery. One tap picks and closes. A player past the growing age gets no picker at all (Growth.Grows).
    /// </summary>
    public partial class Game
    {
        void OpenTraining(PlayerData p)
        {
            U.Clear(popup);
            string dim = U.Hex(U.Dim);
            var veil = U.Box(popup, new Color(0, 0, 0, 0.75f), U.Square, "Dim"); veil.rectTransform.Fill(); veil.raycastTarget = true;
            veil.gameObject.AddComponent<Button>().onClick.AddListener(() => U.Clear(popup));
            var box = U.Box(popup, U.Panel2); box.raycastTarget = true; box.rectTransform.At(0.5f, 0.5f, 0, 0, 1640, 1040);
            var bt = box.transform;

            bool champFocus = p.focus < 0 || p.focus >= PlayerData.StatCount;
            float perWeek = Growth.TypicalPoints(p) * League.TrainingMul(League.S.myTeam) * Growth.StarMul[Mathf.Clamp(p.stars, 1, 5)];
            var head = U.Label(bt, $"<size=44><b>TRAINING</b></size>   <size=34>{p.name}</size>", 30, U.Text, TextAnchor.UpperLeft);
            head.rectTransform.At(0, 1, 40, -26, 1200, 60, 0, 1);
            var sub = U.Label(bt, $"{Champions.SlotName[p.position]} · age {p.age} · about {perWeek:0.0} stat points a week, half into what you pick here · grows until {Growth.StopAge(p)}{(p.lateBloomer ? " (late bloomer)" : "")}",
                22, U.Dim, TextAnchor.UpperLeft);
            sub.rectTransform.At(0, 1, 40, -90, 1560, 30, 0, 1);
            var close = U.Button(bt, "CLOSE", () => U.Clear(popup), U.Btn, 26);
            ((RectTransform)close.transform).At(1, 1, -30, -26, 200, 72, 1, 1);

            System.Action<int, int> pick = (focus, champ) =>
            {
                Sfx.Click();
                p.focus = focus; if (champ >= 0) p.focusChamp = champ;
                League.Save(); U.Clear(popup); ShowHub();
            };

            // ---- stats: the position's seven, minus any at the ceiling
            var sh = U.Label(bt, "STATS", 24, U.Accent, TextAnchor.UpperLeft, FontStyle.Bold); sh.rectTransform.At(0, 1, 40, -140, 400, 32, 0, 1);
            var rs = PlayerData.RoleStats(p.position).Select(x => (int)x).ToList();
            var open = rs.Where(st => Growth.StatHelps(p, st)).ToList();
            var maxed = rs.Where(st => !Growth.StatHelps(p, st)).Select(st => PlayerData.StatName[st]).ToList();
            int sug = Growth.Suggested(p);
            for (int i = 0; i < open.Count; i++)
            {
                int st = open[i]; bool on = !champFocus && p.focus == st; int room = Growth.Room(p, st);
                bool own = rs.IndexOf(st) < 3;
                var b = U.Button(bt, "", () => pick(st, -1), on ? U.Accent : U.Btn, 24, on ? U.Bg : U.Text);
                ((RectTransform)b.transform).At(0, 1, 40 + i * 222, -180, 210, 132, 0, 1);
                var bl = b.GetComponentInChildren<Text>();
                string roomTxt = room >= 15 ? "lots of room" : room >= 6 ? "some room" : "nearly maxed";
                Color tc = on ? U.Bg : U.Text;
                bl.text = $"<size=24><b>{PlayerData.StatName[st]}</b></size>\n<size=34><b>{p.stats[st]}</b></size>\n<size=18>{(st == sug ? "<b>" + U.Col("BEST", on ? U.Bg : U.Accent) + "</b> · " : "")}{U.Col(roomTxt, on ? U.Bg : room >= 15 ? U.Good : room >= 6 ? U.Text : U.Dim)}</size>";
                bl.color = tc; bl.alignment = TextAnchor.MiddleCenter; bl.lineSpacing = 0.9f;
                if (own) { var tag = U.Box(b.transform, on ? U.Bg : U.Accent, U.Square); tag.rectTransform.At(0, 1, 0, 0, 6, 132, 0, 1); }

            }
            string stNote = open.Count == 0 ? "Every stat their position uses is at its ceiling: only champion practice still helps." :
                $"Coloured edge = the position's own stats.{(maxed.Count > 0 ? "  At their ceiling (not offered): " + string.Join(", ", maxed) + "." : "")}";
            var sn = U.Label(bt, stNote, 20, U.Dim, TextAnchor.UpperLeft); sn.rectTransform.At(0, 1, 40, -320, 1560, 28, 0, 1);

            // ---- mastered now (2026-11-27, user: "show my roster's current mastered champs on the training screen so i
            // know if i should let them train a new one"): every champion at the line, any role, and which one slips first
            int mastered = p.MasteredCount();
            var masteredList = Enumerable.Range(0, p.mastery.Length).Where(c => p.mastery[c] >= PlayerData.MasterLine).OrderByDescending(c => p.mastery[c]).ToList();
            int slips = masteredList.Count >= PlayerData.MaxMastered ? masteredList[masteredList.Count - 1] : -1;
            var mh = U.Label(bt, $"MASTERED  <size=22>{mastered} of {PlayerData.MaxMastered}</size>", 24, U.Accent, TextAnchor.UpperLeft, FontStyle.Bold);
            mh.rectTransform.At(0, 1, 40, -366, 300, 32, 0, 1);
            string verdict = mastered < PlayerData.MaxMastered
                ? U.Col($"{PlayerData.MaxMastered - mastered} free: a new champion can reach {PlayerData.MasterLine} at no cost", U.Good)
                : U.Col($"Full: taking a new champion to {PlayerData.MasterLine} drops {Champions.Get(slips).name} to {PlayerData.MasterLine - 1}", U.Accent);
            var mv = U.Label(bt, verdict, 20, U.Text, TextAnchor.UpperLeft); mv.rectTransform.At(0, 1, 40, -402, 300, 66, 0, 1); U.Fit(mv, 14);
            for (int k = 0; k < PlayerData.MaxMastered; k++)
            {
                var chip = U.Box(bt, U.Btn); chip.rectTransform.At(0, 1, 360 + k * 410, -362, 396, 96, 0, 1);
                if (k >= masteredList.Count)
                {
                    var free = U.Label(chip.transform, "open slot", 22, U.Dim, TextAnchor.MiddleCenter); free.rectTransform.Fill();
                    continue;
                }
                int c = masteredList[k]; var cd = Champions.Get(c);
                U.Portrait(chip.transform, cd, 72).rectTransform.At(0, 0.5f, 12, 0, 72, 72, 0, 0.5f);
                bool focusOn = champFocus && p.focusChamp == c;
                string note = c == slips ? U.Col("slips first", U.Accent) : focusOn ? U.Col("training now", U.Good) : "";
                if (!cd.Plays(p.position)) note += (note.Length > 0 ? " · " : "") + U.Col("off-role", U.Dim);
                var cl = U.Label(chip.transform, $"<b>{cd.name}</b>  {U.Col(p.mastery[c].ToString(), U.Good)}\n<size=18>{note}</size>", 24, U.Text, TextAnchor.MiddleLeft);
                cl.rectTransform.Fill(96, 6, 8, 6);
                U.Fit(cl, 15);
            }

            // ---- champion practice: champions of their position below 100, best first
            var ch = U.Label(bt, "CHAMPION PRACTICE", 24, U.Accent, TextAnchor.UpperLeft, FontStyle.Bold); ch.rectTransform.At(0, 1, 40, -476, 600, 32, 0, 1);
            var cn = U.Label(bt, $"Mastery +2.5 per point (x1.5 if it suits them) · up to {PlayerData.MaxMastered} mastered ({PlayerData.MasterLine}+) at once",
                20, U.Dim, TextAnchor.UpperLeft);
            cn.rectTransform.At(0, 1, 360, -480, 1240, 28, 0, 1);
            var list = U.Scroll(bt, out var sr, 10);
            ((RectTransform)sr.transform).Fill(36, 30, 36, 520);
            var champs = Enumerable.Range(0, Champions.Count).Where(c => Growth.ChampHelps(p, c)).OrderByDescending(c => p.mastery[c]).ToList();
            const int perRow = 9;
            for (int r0 = 0; r0 < champs.Count; r0 += perRow)
            {
                var row = U.Row(list, 10, TextAnchor.MiddleLeft); row.Size(156);
                for (int k = r0; k < Mathf.Min(champs.Count, r0 + perRow); k++)
                {
                    int c = champs[k]; var cd = Champions.Get(c); int ms = p.mastery[c];
                    bool on = champFocus && p.focusChamp == c;
                    var b = U.Button(row.transform, "", () => pick(PlayerData.StatCount, c), on ? U.Accent : U.Btn, 18, on ? U.Bg : U.Text);
                    b.Size(156, 166);
                    var bl = b.GetComponentInChildren<Text>();
                    U.Portrait(b.transform, cd, 64).rectTransform.At(0.5f, 1, 0, -8, 64, 64, 0.5f, 1);
                    string extra = p.Prefers(cd) ? U.Col("suits", on ? U.Bg : U.Good)
                                 : "";
                    // practising a fourth champion up to the line pushes the weakest mastered one under it
                    if (slips >= 0 && ms < PlayerData.MasterLine) extra += (extra.Length > 0 ? " · " : "") + U.Col("bumps " + Champions.Get(slips).name, on ? U.Bg : U.Accent);
                    bl.text = $"<b>{cd.name}</b>\n{U.Col(ms.ToString(), on ? U.Bg : ms >= PlayerData.MasterLine ? U.Good : ms >= 50 ? U.Accent : U.Dim)}{(extra.Length > 0 ? "  <size=15>" + extra + "</size>" : "")}";
                    bl.alignment = TextAnchor.LowerCenter; bl.lineSpacing = 0.9f;
                    bl.rectTransform.Fill(4, 6, 4, 76);
                    U.Fit(bl, 13);
                }
            }
        }
    }
}
