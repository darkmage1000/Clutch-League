using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ClutchLeague
{
    /// <summary>
    /// FULL SCREEN side panels: each team's five players down its side of the map - health (with shield), level,
    /// K/D/A and one stat you pick with the STAT button (CS, damage dealt, damage taken, heals + shields, gold earned),
    /// with a bar against the best of all ten.
    /// </summary>
    public partial class Game
    {
        class SideRow
        {
            public Unit u;
            public Image hp, shield, stat, veil;
            public Image[] cdFill = new Image[3];     // dark sweep over each ability icon while it recharges
            public Image[] icon = new Image[3];
            public Text lvl, kda, val, dead;
        }

        static int sideStat;   // remembered between matches
        static readonly string[] SideStatName = { "CS", "DAMAGE DEALT", "DAMAGE TAKEN", "HEALS + SHIELDS", "GOLD EARNED" };
        const float SideW = 290, SideRowH = 100, SideGap = 6, SideIcon = 28;

        void BuildSidePanels(List<Unit> mine, List<Unit> theirs, Color myCol, Color thCol, string myTag, string thTag)
        {
            hud.side.Clear();
            SidePanel(mine, true, myCol, myTag);
            SidePanel(theirs, false, thCol, thTag);
            // the stat switch, bottom left (FULL SCREEN / ZOOM are bottom right)
            var b = U.Button(screen, "", () => { sideStat = (sideStat + 1) % SideStatName.Length; SideStatLabel(); }, U.Btn, 19);
            ((RectTransform)b.transform).At(0, 0, 10, 14, SideW, 64, 0, 0);
            hud.statBtn = (RectTransform)b.transform;
            hud.sideBtn = b.GetComponentInChildren<Text>();
            hud.fullOnly.Add(b.gameObject);
            SideStatLabel();
        }

        void SideStatLabel()
        {
            if (hud?.sideBtn == null) return;
            hud.sideBtn.text = "STAT: " + SideStatName[sideStat] + "  >";
            foreach (var h in hud.sideHeads) h.text = SideStatName[sideStat];
        }

        void SidePanel(List<Unit> team, bool left, Color col, string tag)
        {
            float h = 70 + team.Count * (SideRowH + SideGap);
            var panel = U.Box(screen, new Color(0.05f, 0.06f, 0.09f, 0.82f));
            panel.rectTransform.At(left ? 0 : 1, 0.5f, left ? 10 : -10, 20, SideW, h, left ? 0 : 1, 0.5f);
            hud.fullOnly.Add(panel.gameObject);
            hud.sidePanels.Add(panel.rectTransform);
            var t = panel.transform;
            var stripe = U.Box(t, col, U.Square); stripe.rectTransform.At(0.5f, 1, 0, 0, SideW, 6, 0.5f, 1);
            var tl = U.Label(t, tag, 26, U.Text, left ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, FontStyle.Bold);
            tl.rectTransform.At(0, 1, 12, -6, SideW - 24, 34, 0, 1);
            var head = U.Label(t, "", 17, U.Dim, left ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, FontStyle.Bold);
            head.rectTransform.At(0, 1, 12, -6, SideW - 24, 34, 0, 1);
            hud.sideHeads.Add(head);
            // the team's Colossus / Ancient buff timers (empty when they have none)
            var buff = U.Label(t, "", 19, Color.Lerp(col, Color.white, 0.35f), left ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, FontStyle.Bold);
            buff.rectTransform.At(0, 1, 12, -38, SideW - 24, 28, 0, 1);
            hud.sideBuffs.Add(buff);
            for (int i = 0; i < team.Count; i++) hud.side.Add(SideRowFor(t, team[i], left, -70 - i * (SideRowH + SideGap)));
        }

        SideRow SideRowFor(Transform parent, Unit u, bool left, float y)
        {
            var r = new SideRow { u = u };
            var box = U.Box(parent, new Color(0.09f, 0.1f, 0.14f, 0.95f));
            box.rectTransform.At(0, 1, 6, y, SideW - 12, SideRowH, 0, 1);
            box.raycastTarget = true;
            box.gameObject.AddComponent<TapTarget>().onTap = () => { Sfx.Click(); view.Follow(u); };
            var t = box.transform;
            var role = Champions.RoleColor[(int)u.champ.role];
            var stripe = U.Box(t, role, U.Square); stripe.rectTransform.At(0, 0.5f, 0, 0, 5, SideRowH, 0, 0.5f);
            U.Portrait(t, u.champ, 54).rectTransform.At(0, 0.5f, 10, 0, 54, 54, 0, 0.5f);
            var badge = U.Box(t, new Color(0.05f, 0.05f, 0.08f, 0.95f), U.Circle); badge.rectTransform.At(0, 0, 46, 4, 24, 24, 0, 0);
            r.lvl = U.Label(badge.transform, "1", 15, U.Accent, TextAnchor.MiddleCenter, FontStyle.Bold); r.lvl.rectTransform.Fill();
            float x = 72, w = SideW - 12 - x - 8;
            // name + champion on one line, clipped at the K/D/A
            var clip = U.Rect(t, "Name"); clip.At(0, 1, x, -5, w - 70, 26, 0, 1);
            clip.gameObject.AddComponent<RectMask2D>();
            var nm = U.Label(clip, $"<b>{u.player.name}</b>  <size=15><color=#{U.Hex(role)}>{u.champ.name}</color></size>", 20, U.Text, TextAnchor.UpperLeft);
            nm.horizontalOverflow = HorizontalWrapMode.Overflow;
            nm.rectTransform.Fill();
            r.kda = U.Label(t, "0/0/0", 18, U.Text, TextAnchor.UpperRight, FontStyle.Bold); r.kda.rectTransform.At(1, 1, -8, -6, 80, 24, 1, 1);
            // health, with the shield over its top half
            var hpBack = U.Bar(t, new Color(0, 0, 0, 0.6f), left ? U.Good : U.Red, 1f, out r.hp);
            hpBack.rectTransform.At(0, 1, x, -34, w, 13, 0, 1);
            r.shield = U.Box(hpBack.transform, new Color(0.85f, 0.9f, 1f, 0.85f), U.Square);
            r.shield.rectTransform.anchorMin = new Vector2(0, 0.6f); r.shield.rectTransform.anchorMax = new Vector2(0, 1);
            r.shield.rectTransform.offsetMin = r.shield.rectTransform.offsetMax = Vector2.zero;
            // the picked stat: a thin bar against the best of all ten, and the number
            var stBack = U.Bar(t, new Color(0, 0, 0, 0.5f), U.Accent, 0f, out r.stat);
            stBack.rectTransform.At(0, 1, x, -56, w - 74, 8, 0, 1);
            r.val = U.Label(t, "0", 19, U.Text, TextAnchor.MiddleRight, FontStyle.Bold); r.val.rectTransform.At(1, 1, -8, -46, 72, 28, 1, 1);
            // the three abilities with their cooldowns (the ult is greyed until level 6)
            var abs = new[] { u.champ.skill, u.champ.skill2, u.champ.ult };
            for (int k = 0; k < 3; k++)
            {
                var tile = AbilityArt.Tile(t, abs[k], SideIcon, k == 2);
                tile.rectTransform.At(0, 1, x + k * (SideIcon + 6), -66, SideIcon, SideIcon, 0, 1);
                r.icon[k] = tile.transform.GetChild(0).GetComponent<Image>();
                var cd = U.Box(tile.transform, new Color(0, 0, 0, 0.72f), U.Square, "Cd");
                cd.rectTransform.Fill();
                cd.type = Image.Type.Filled; cd.fillMethod = Image.FillMethod.Radial360;
                cd.fillOrigin = (int)Image.Origin360.Top; cd.fillClockwise = false;
                cd.fillAmount = 0;
                r.cdFill[k] = cd;
            }
            r.veil = U.Box(t, new Color(0, 0, 0, 0.6f)); r.veil.rectTransform.Fill(); r.veil.enabled = false;
            r.dead = U.Label(t, "", 26, U.Red, TextAnchor.MiddleCenter, FontStyle.Bold); r.dead.rectTransform.At(0, 0.5f, 10, 0, 54, 54, 0, 0.5f);
            return r;
        }

        static float SideValue(Unit u)
        {
            switch (sideStat)
            {
                case 0: return u.cs;
                case 1: return u.dmgDealt;
                case 2: return u.dmgTaken;
                case 3: return u.healing + u.shielding;
                default: return u.gold;
            }
        }

        static string SideText(float v)
        {
            if (sideStat == 0) return ((int)v).ToString();
            return v >= 10000f ? $"{v / 1000f:0.0}k" : Mathf.RoundToInt(v).ToString("N0");
        }

        void TickSidePanels()
        {
            if (!matchFull || hud.side.Count == 0) return;
            float best = 1f;
            foreach (var r in hud.side) best = Mathf.Max(best, SideValue(r.u));
            foreach (var r in hud.side)
            {
                var u = r.u;
                U.SetBar(r.hp, u.alive ? u.HpPct : 0f);
                r.shield.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(u.shield / u.maxHp), 1);
                r.lvl.text = u.level.ToString();
                r.kda.text = $"{u.kills}/{u.deaths}/{u.assists}";
                float v = SideValue(u);
                U.SetBar(r.stat, v / best);
                r.val.text = SideText(v);
                r.veil.enabled = !u.alive;
                r.dead.text = u.alive ? "" : Mathf.CeilToInt(u.respawn).ToString();
                var abs = new[] { u.champ.skill, u.champ.skill2, u.champ.ult };
                for (int k = 0; k < 3; k++)
                {
                    bool locked = k == 2 && u.level < Brain.UltLevel;
                    r.cdFill[k].fillAmount = locked ? 1f : Mathf.Clamp01(u.CdOf(abs[k]) / Mathf.Max(0.1f, abs[k].cd));
                    r.icon[k].color = locked ? new Color(0.55f, 0.55f, 0.55f, 1f) : Color.white;
                }
            }
        }
    }
}
