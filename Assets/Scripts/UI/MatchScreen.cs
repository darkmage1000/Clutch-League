using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ClutchLeague
{
    /// <summary>Tap / drag on the minimap to look somewhere; the director camera takes over again after a few seconds.</summary>
    public class MinimapInput : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public System.Action<Vector2> onPoint;   // normalized 0..1 inside the map
        public void OnPointerDown(PointerEventData e) => Send(e);
        public void OnDrag(PointerEventData e) => Send(e);
        void Send(PointerEventData e)
        {
            var rt = (RectTransform)transform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var lp))
                onPoint?.Invoke(new Vector2(lp.x / rt.rect.width + 0.5f, lp.y / rt.rect.height + 0.5f));
        }
    }

    public partial class Game
    {
        class Card
        {
            public Unit u;
            public Image hp, shield, ult, veil;
            public Outline sel;   // lit while the camera follows this player
            public Image[] items = new Image[Items.Slots];
            public int[] shown = { -2, -2, -2 };
            public Text kda, status, lvl, mood;
        }

        class Hud
        {
            public Text scoreL, scoreR, timer, banner, feed, infoL, infoR;
            public List<Card> cards = new List<Card>();
            public Button[] speeds;
            public float bannerT;
            public List<string> feedLines = new List<string>();
            public Dictionary<Unit, Mode> lastMode = new Dictionary<Unit, Mode>();
            public Dictionary<Unit, float> lastSaid = new Dictionary<Unit, float>();   // one feed line per player per 15 s
            public Plan[] lastPlan = { Plan.Lane, Plan.Lane };
            public Unit[] lastPlanTarget = new Unit[2];
            public Text planL, planR;
            public float endT = -1;
            public RectTransform mini;
            public Dictionary<Unit, Image> dots = new Dictionary<Unit, Image>();
            public RectTransform bar;
            public Text buffL, buffR;
            public List<Text> sideBuffs = new List<Text>();     // the same buff timers in the FULL SCREEN side panels
            public List<(Image img, float born)> pingMarks = new List<(Image, float)>();   // ward pings flashing on the minimap
            public Image camBox;
            public List<GameObject> chrome = new List<GameObject>();   // what FULL SCREEN hides
            public Button full, zoom;
            public List<GameObject> fullOnly = new List<GameObject>();   // what only FULL SCREEN shows
            public RectTransform miniBg, statBtn;                            // moved / resized for FULL SCREEN (FitHud)
            public List<RectTransform> sidePanels = new List<RectTransform>();
            public Button opacity;
            public Button follow;   // FOLLOWING <name> - tap to stop (MatchView.Follow.cs)
            public List<SideRow> side = new List<SideRow>();
            public List<Text> sideHeads = new List<Text>();
            public Text sideBtn;
        }

        Hud hud;
        static float watchSpeed = 2f;
        static bool matchFull, matchZoom = true;   // remembered between matches
        static readonly float[] Speeds = { 1f, 2f, 4f, 8f };   // 1x = real time

        void ShowMatch()
        {
            Clear();
            Sfx.PlayMusic(Sfx.Track.Match);
            var sim = series.sim;
            int mySide = series.MySide;
            var myT = League.Mine; var thT = League.T(series.Opponent);
            Color blueCol = League.T(series.TeamOnSide(0)).Color, redCol = League.T(series.TeamOnSide(1)).Color;
            view.Begin(sim, mySide == 1, blueCol, redCol);
            view.speed = watchSpeed;
            view.onEvent = OnMatchEvent;

            hud = new Hud();
            // ---- score bar
            var bar = U.Box(screen, new Color(0.06f, 0.07f, 0.1f, 0.92f));
            bar.rectTransform.At(0.5f, 1, 0, -6, 860, 128, 0.5f, 1);
            var lStripe = U.Box(bar.transform, myT.Color, U.Square); lStripe.rectTransform.At(0, 0.5f, 0, 0, 10, 128, 0, 0.5f);
            var rStripe = U.Box(bar.transform, thT.Color, U.Square); rStripe.rectTransform.At(1, 0.5f, 0, 0, 10, 128, 1, 0.5f);
            // team colours glowing in from each end, a gold edge under the clock
            var lGlow = U.Box(bar.transform, new Color(myT.r, myT.g, myT.b, 0.28f), U.Grad, "GlowL"); lGlow.rectTransform.At(0, 0.5f, 0, 0, 128, 300, 0.5f, 0.5f); lGlow.rectTransform.localEulerAngles = new Vector3(0, 0, -90); lGlow.rectTransform.anchoredPosition = new Vector2(150, 0);
            var rGlow = U.Box(bar.transform, new Color(thT.r, thT.g, thT.b, 0.28f), U.Grad, "GlowR"); rGlow.rectTransform.At(1, 0.5f, 0, 0, 128, 300, 0.5f, 0.5f); rGlow.rectTransform.localEulerAngles = new Vector3(0, 0, 90); rGlow.rectTransform.anchoredPosition = new Vector2(-150, 0);
            var edge = U.Box(bar.transform, U.Accent, U.Square, "Edge"); edge.rectTransform.At(0.5f, 0, 0, 0, 220, 4, 0.5f, 0);
            var lt = U.Label(bar.transform, myT.tag, 38, U.Text, TextAnchor.UpperLeft, FontStyle.Bold); lt.rectTransform.Fill(30, 0, 0, 14);
            var rt = U.Label(bar.transform, thT.tag, 38, U.Text, TextAnchor.UpperRight, FontStyle.Bold); rt.rectTransform.Fill(0, 0, 30, 14);
            hud.infoL = U.Label(bar.transform, "", 22, U.Dim, TextAnchor.LowerLeft); hud.infoL.rectTransform.Fill(30, 14, 0, 0);
            hud.infoR = U.Label(bar.transform, "", 22, U.Dim, TextAnchor.LowerRight); hud.infoR.rectTransform.Fill(0, 14, 30, 0);
            // each team's current call, under the score bar
            hud.planL = U.Label(screen, "", 24, U.Blue, TextAnchor.UpperLeft, FontStyle.Bold); hud.planL.rectTransform.At(0, 1, 326, -140, 560, 36, 0, 1);
            hud.planR = U.Label(screen, "", 24, U.Red, TextAnchor.UpperRight, FontStyle.Bold); hud.planR.rectTransform.At(1, 1, -30, -140, 700, 36, 1, 1);
            hud.bar = bar.rectTransform;
            hud.buffL = U.Label(screen, "", 26, Color.Lerp(myT.Color, Color.white, 0.35f), TextAnchor.UpperLeft, FontStyle.Bold); hud.buffL.rectTransform.At(0, 1, 326, -176, 560, 36, 0, 1);
            hud.buffR = U.Label(screen, "", 26, Color.Lerp(thT.Color, Color.white, 0.35f), TextAnchor.UpperRight, FontStyle.Bold); hud.buffR.rectTransform.At(1, 1, -30, -176, 700, 36, 1, 1);
            foreach (var bt in new[] { hud.buffL, hud.buffR }) { var o = bt.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, 0.85f); o.effectDistance = new Vector2(2, -2); hud.chrome.Add(bt.gameObject); }
            hud.scoreL = U.Label(bar.transform, "0", 66, U.Text, TextAnchor.MiddleRight, FontStyle.Bold); hud.scoreL.rectTransform.At(0.5f, 0.5f, -95, 8, 200, 100, 1, 0.5f);
            hud.scoreR = U.Label(bar.transform, "0", 66, U.Text, TextAnchor.MiddleLeft, FontStyle.Bold); hud.scoreR.rectTransform.At(0.5f, 0.5f, 95, 8, 200, 100, 0, 0.5f);
            hud.timer = U.Label(bar.transform, "0:00", 32, U.Accent, TextAnchor.MiddleCenter, FontStyle.Bold); hud.timer.rectTransform.At(0.5f, 0.5f, 0, 18, 180, 50);
            var gameL = U.Label(bar.transform, $"G{series.game}  {series.MyWins}-{series.TheirWins}", 22, U.Dim, TextAnchor.MiddleCenter); gameL.rectTransform.At(0.5f, 0.5f, 0, -22, 180, 34);

            hud.banner = U.Label(screen, "", 64, U.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            hud.banner.rectTransform.At(0.5f, 0.66f, 0, 0, 1600, 110);
            var ol = hud.banner.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0, 0, 0, 0.8f); ol.effectDistance = new Vector2(3, -3);

            CasterSetup(screen);
            hud.feed = U.Label(screen, "", 23, U.Text, TextAnchor.UpperRight);
            hud.feed.rectTransform.At(1, 1, -20, -184, 600, 240, 1, 1);
            hud.chrome.Add(hud.planL.gameObject); hud.chrome.Add(hud.planR.gameObject); hud.chrome.Add(hud.feed.gameObject);

            // ---- minimap
            var miniBg = U.Box(screen, new Color(0, 0, 0, 0.85f), U.Square);
            miniBg.rectTransform.At(0, 1, 12, -12, 300, 300, 0, 1);
            hud.miniBg = miniBg.rectTransform;
            var raw = U.Rect(miniBg.transform, "Map").gameObject.AddComponent<RawImage>();
            raw.texture = MapArt.Texture;
            raw.rectTransform.Fill(4, 4, 4, 4);
            raw.raycastTarget = true;
            var mi = raw.gameObject.AddComponent<MinimapInput>();
            mi.onPoint = n => view.LookAt(view.FromWorld(new Vector2((n.x - 0.5f) * Map.Half * 2f, (n.y - 0.5f) * Map.Half * 2f)));
            hud.mini = raw.rectTransform;
            hud.chrome.Add(miniBg.gameObject);
            hud.camBox = U.Box(hud.mini, new Color(1, 1, 1, 0.5f), U.Ring); // replaced each frame by a frame of 4 bars below
            hud.camBox.enabled = false;
            BuildCamFrame();

            // ---- player cards (5 + 5 along the bottom)
            var mine = sim.teams[mySide];
            var theirs = sim.teams[1 - mySide];
            for (int i = 0; i < mine.Count; i++) hud.cards.Add(MakeCard(mine[i], true, i));
            for (int i = 0; i < theirs.Count; i++) hud.cards.Add(MakeCard(theirs[i], false, i));
            BuildSidePanels(mine, theirs, myT.Color, thT.Color, myT.tag, thT.tag);

            // ---- speed controls (top right)
            hud.speeds = new Button[Speeds.Length];
            for (int i = 0; i < Speeds.Length; i++)
            {
                float sp = Speeds[i];
                var b = U.Button(screen, sp + "x", () => { watchSpeed = sp; view.speed = sp; highlights = false; }, U.Btn, 28);
                ((RectTransform)b.transform).At(1, 1, -20 - (Speeds.Length - i) * 98 - 140, -14, 90, 84, 1, 1);
                hud.speeds[i] = b;
            }
            HighlightSetup(screen);
            var skip = U.Button(screen, "SKIP", () => { view.SkipToEnd(); }, U.Btn, 26);
            ((RectTransform)skip.transform).At(1, 1, -20, -14, 130, 84, 1, 1);
            // ---- full screen (just the map, the score and these buttons) and the director's zoom
            hud.full = U.Button(screen, "", () => { matchFull = !matchFull; ApplyFull(); }, U.Btn, 22);
            ((RectTransform)hud.full.transform).At(1, 0, -10, 168, 190, 64, 1, 0);
            hud.zoom = U.Button(screen, "", () => { matchZoom = !matchZoom; ApplyFull(); }, U.Btn, 22);
            ((RectTransform)hud.zoom.transform).At(1, 0, -210, 168, 170, 64, 1, 0);
            HudOpacitySetup();
            hud.follow = U.Button(screen, "", () => { Sfx.Click(); view.Follow(null); }, U.Accent, 24, U.Bg);
            ((RectTransform)hud.follow.transform).At(0.5f, 0, -130, 250, 620, 52, 0.5f, 0);   // just above the caster line
            hud.follow.gameObject.SetActive(false);
            ApplyFull();
            Sfx.Whistle();
        }

        Image[] camFrame;

        /// <summary>FULL SCREEN hides the cards, minimap, feed and plan lines and shows the side panels; the buttons drop to the corner.</summary>
        void ApplyFull()
        {
            if (hud == null) return;
            // FULL SCREEN keeps the whole HUD (2026-11-25, user: "make all the ui addons fit full screen") and adds the
            // side panels; FitHud makes room for them
            foreach (var g in hud.chrome) if (g != null) g.SetActive(true);
            foreach (var g in hud.fullOnly) if (g != null) g.SetActive(matchFull);
            FitHud();
            view.autoZoom = matchZoom;
            view.overview = matchFull;
            hud.full.GetComponentInChildren<Text>().text = matchFull ? "SHOW HUD" : "FULL SCREEN";
            hud.zoom.GetComponentInChildren<Text>().text = matchZoom ? "ZOOM: ON" : "ZOOM: OFF";
            float y = 168;   // the cards stay in FULL SCREEN now, so the buttons stay above them
            ((RectTransform)hud.full.transform).anchoredPosition = new Vector2(-10, y);
            ((RectTransform)hud.zoom.transform).anchoredPosition = new Vector2(-210, y);
        }

        void BuildCamFrame()
        {
            camFrame = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                camFrame[i] = U.Box(hud.mini, new Color(1, 1, 1, 0.8f), U.Square);
                camFrame[i].rectTransform.anchorMin = camFrame[i].rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            }
        }

        Vector2 MiniPos(Vector2 sim)
        {
            Vector3 w = view.W(sim);
            var r = hud.mini.rect;
            return new Vector2(w.x / (Map.Half * 2f) * r.width, w.y / (Map.Half * 2f) * r.height);
        }

        Card MakeCard(Unit u, bool left, int i)
        {
            var c = new Card { u = u };
            var box = U.Box(screen, new Color(0.08f, 0.09f, 0.12f, 0.92f));
            hud.chrome.Add(box.gameObject);
            float w = 180, h = 112;
            box.rectTransform.At(left ? 0 : 1, 0, left ? 10 + i * (w + 6) : -10 - (4 - i) * (w + 6), 10, w, h, left ? 0 : 1, 0);
            var t = box.transform;
            box.raycastTarget = true;
            box.gameObject.AddComponent<TapTarget>().onTap = () => { Sfx.Click(); view.Follow(u); };
            c.sel = box.gameObject.AddComponent<Outline>(); c.sel.effectColor = new Color(1f, 0.85f, 0.3f); c.sel.effectDistance = new Vector2(4, -4); c.sel.enabled = false;
            var stripe = U.Box(t, Champions.RoleColor[(int)u.champ.role], U.Square); stripe.rectTransform.At(0, 0.5f, 0, 0, 6, h, 0, 0.5f);
            U.Portrait(t, u.champ, 44).rectTransform.At(0, 1, 8, -4, 44, 44, 0, 1);
            var badge = U.Box(t, new Color(0.05f, 0.05f, 0.08f, 0.9f), U.Circle); badge.rectTransform.At(0, 1, 36, -30, 22, 22, 0, 1);
            c.lvl = U.Label(badge.transform, "1", 15, U.Accent, TextAnchor.MiddleCenter, FontStyle.Bold); c.lvl.rectTransform.Fill();
            var nm = U.Label(t, $"<b>{u.player.name}</b>", 22, U.Text, TextAnchor.UpperLeft); nm.rectTransform.At(0, 1, 54, -6, 130, 26, 0, 1);
            var ch = U.Label(t, $"{Champions.SlotName[u.slot]} {u.champ.name}", 17, Champions.RoleColor[(int)u.champ.role], TextAnchor.UpperLeft); ch.rectTransform.At(0, 1, 54, -30, 132, 22, 0, 1);
            var hpBack = U.Bar(t, new Color(0, 0, 0, 0.6f), left ? U.Good : U.Red, 1f, out c.hp);
            hpBack.rectTransform.At(0, 1, 12, -56, 162, 12, 0, 1);
            c.shield = U.Box(hpBack.transform, new Color(0.85f, 0.9f, 1f, 0.85f), U.Square);
            c.shield.rectTransform.anchorMin = new Vector2(0, 0.6f); c.shield.rectTransform.anchorMax = new Vector2(0, 1); c.shield.rectTransform.offsetMin = c.shield.rectTransform.offsetMax = Vector2.zero;
            c.kda = U.Label(t, "0/0/0", 21, U.Text, TextAnchor.LowerLeft, FontStyle.Bold); c.kda.rectTransform.Fill(12, 8, 0, 0);
            var ul = U.Bar(t, new Color(0, 0, 0, 0.6f), U.Accent, 1f, out c.ult); ul.rectTransform.At(1, 0, -10, 12, 30, 16, 1, 0);
            c.status = U.Label(t, "", 17, U.Dim, TextAnchor.LowerRight); c.status.rectTransform.Fill(0, 32, 10, 0);
            c.mood = U.Label(t, "", 15, U.Dim, TextAnchor.UpperRight, FontStyle.Bold); c.mood.rectTransform.At(1, 1, -6, -32, 90, 20, 1, 1);
            c.veil = U.Box(t, new Color(0, 0, 0, 0.6f)); c.veil.rectTransform.Fill();
            c.veil.enabled = false;
            // the three item slots, on a strip just above the card
            for (int k = 0; k < Items.Slots; k++)
            {
                c.items[k] = ItemArt.Tile(t, null, 34);
                c.items[k].rectTransform.At(0, 1, 6 + k * 38, 40, 34, 34, 0, 1);
            }

            // minimap dot
            var md = U.Box(hud.mini, left ? U.Blue : U.Red, U.Circle);
            md.rectTransform.anchorMin = md.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            md.rectTransform.sizeDelta = new Vector2(16, 16);
            hud.dots[u] = md;
            return c;
        }

        void TickMatchHud()
        {
            if (hud == null || series?.sim == null) return;
            var sim = series.sim;
            int my = series.MySide, th = 1 - my;
            hud.scoreL.text = sim.score[my].ToString();
            hud.scoreR.text = sim.score[th].ToString();
            hud.timer.text = $"{(int)sim.time / 60}:{(int)sim.time % 60:00}";
            hud.infoL.text = $"towers {sim.towersTaken[my]}  ·  {sim.TeamGold(my) / 1000f:0.0}k  ·  {Drakes(sim, my)}";
            hud.infoR.text = $"{Drakes(sim, th)}  ·  {sim.TeamGold(th) / 1000f:0.0}k  ·  towers {sim.towersTaken[th]}";
            // the Colossus / Ancient buff timers, big and in each team's colour, out of the score bar (2026-11-24)
            string bl = BuffLine(sim, my), br = BuffLine(sim, th);
            if (hud.buffL != null) { hud.buffL.text = bl; hud.buffR.text = br; }
            foreach (var t2 in hud.sideBuffs) t2.text = t2.alignment == TextAnchor.MiddleLeft ? bl : br;
            // the camera keeps the map under the score bar in full screen
            if (hud.bar != null)
            {
                var corners = new Vector3[4]; hud.bar.GetWorldCorners(corners);
                view.topInset = matchFull ? Mathf.Clamp01(1f - corners[0].y / Mathf.Max(1, Screen.height)) : 0f;
            }
            hud.planL.text = "PLAN: " + PlanText(sim, my, true);
            hud.planR.text = "THEIR PLAN: " + PlanText(sim, th, false);
            ReportDecisions(sim, my);
            TickSidePanels();

            foreach (var c in hud.cards)
            {
                var u = c.u;
                U.SetBar(c.hp, u.HpPct);
                c.shield.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(u.shield / u.maxHp), 1);
                c.kda.text = $"{u.kills}/{u.deaths}/{u.assists}  <size=17><color=#{U.Hex(U.Dim)}>{u.cs} cs</color></size>";
                c.lvl.text = u.level.ToString();
                U.SetBar(c.ult, u.level < Brain.UltLevel ? 0f : 1f - Mathf.Clamp01(u.ultCd / u.champ.ult.cd));
                c.veil.enabled = !u.alive;
                c.status.text = !u.alive ? U.Col($"{Mathf.CeilToInt(u.respawn)}s", U.Red) : u.brain.mode == Mode.Recall ? "recall" : u.brain.mode == Mode.Retreat ? "retreat" : u.brain.mode == Mode.Gank ? U.Col("gank", U.Accent) : u.brain.mode == Mode.Plan ? sim.calls[u.team].plan.ToString().ToLower() : "";
                // mood (attitude), focus fading late in long games, smite charges
                string m = u.mood > 0.35f ? U.Col("ON FIRE", new Color(1f, 0.6f, 0.2f)) : u.mood < -0.35f ? U.Col("TILTED", new Color(0.6f, 0.65f, 1f)) : "";
                if (u.brain.fatigue < 0.9f) m = (m.Length > 0 ? m + " " : "") + U.Col("tired", U.Dim);
                if (u.hasSmite) m = (m.Length > 0 ? m + " " : "") + U.Col("S" + u.smiteCharges, new Color(1f, 0.85f, 0.35f));
                c.mood.text = m;
                for (int k = 0; k < Items.Slots; k++)
                    if (c.shown[k] != u.items[k]) { c.shown[k] = u.items[k]; c.items[k].sprite = ItemArt.Icon(Items.Get(u.items[k])); }
                c.sel.enabled = view.followed == u;
                var dot = hud.dots[c.u];
                dot.rectTransform.sizeDelta = Vector2.one * (view.followed == u ? 26 : 16);
                dot.enabled = u.alive && (u.team == view.mineTeam || u.seen[view.mineTeam] || !view.showFog);
                if (u.alive) dot.rectTransform.anchoredPosition = MiniPos(u.pos);
            }
            var fu = view.followed;
            hud.follow.gameObject.SetActive(fu != null);
            if (fu != null) hud.follow.GetComponentInChildren<Text>().text = $"FOLLOWING {fu.player.name} ({fu.champ.name}){(fu.alive ? "" : $" · back in {Mathf.CeilToInt(fu.respawn)}s")}  <size=18>TAP TO STOP</size>";
            // ward pings: grow and fade over 2.5 s
            for (int i = hud.pingMarks.Count - 1; i >= 0; i--)
            {
                var (img, born) = hud.pingMarks[i];
                float k = (Time.unscaledTime - born) / 2.5f;
                if (k >= 1f || img == null) { if (img != null) Destroy(img.gameObject); hud.pingMarks.RemoveAt(i); continue; }
                img.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(24f, 56f, (k * 2.5f) % 1f);
                var c = img.color; c.a = 1f - k; img.color = c;
            }
            // camera frame on the minimap
            if (camFrame != null && Camera.main != null)
            {
                var cp = Camera.main.transform.position;
                float hh = Camera.main.orthographicSize, hw = hh * Camera.main.aspect;
                var r = hud.mini.rect;
                float sx = r.width / (Map.Half * 2f), sy = r.height / (Map.Half * 2f);
                Vector2 c0 = new Vector2(cp.x * sx, cp.y * sy);
                float w = hw * 2 * sx, h = hh * 2 * sy;
                camFrame[0].rectTransform.anchoredPosition = c0 + new Vector2(0, h / 2); camFrame[0].rectTransform.sizeDelta = new Vector2(w, 2);
                camFrame[1].rectTransform.anchoredPosition = c0 - new Vector2(0, h / 2); camFrame[1].rectTransform.sizeDelta = new Vector2(w, 2);
                camFrame[2].rectTransform.anchoredPosition = c0 + new Vector2(w / 2, 0); camFrame[2].rectTransform.sizeDelta = new Vector2(2, h);
                camFrame[3].rectTransform.anchoredPosition = c0 - new Vector2(w / 2, 0); camFrame[3].rectTransform.sizeDelta = new Vector2(2, h);
            }
            for (int i = 0; i < hud.speeds.Length; i++)
            {
                bool on = Mathf.Approximately(view.speed, Speeds[i]);
                hud.speeds[i].GetComponent<Image>().color = on ? U.Accent : U.Btn;
                hud.speeds[i].GetComponentInChildren<Text>().color = on ? U.Bg : U.Text;
            }
            if (hud.bannerT > 0)
            {
                hud.bannerT -= Time.deltaTime;
                var col = hud.banner.color; col.a = Mathf.Clamp01(hud.bannerT / 0.4f); hud.banner.color = col;
                hud.banner.transform.localScale = Vector3.one * (1f + Mathf.Max(0, hud.bannerT - 1.3f) * 0.6f);
            }
            CasterTick(Time.deltaTime);
            HighlightTick();
            if (hud.endT >= 0)
            {
                hud.endT -= Time.deltaTime;
                if (hud.endT < 0) ShowResults();
            }
        }

        void Banner(string s, Color c, float t = 1.6f)
        {
            if (hud == null) return;
            hud.banner.text = s; hud.banner.color = c; hud.bannerT = t;
        }

        // every drake taken counts (the Ancient Drake after 15:00 too - it used to leave the count where it was)
        static string Drakes(MatchSim sim, int t) => $"drakes {sim.drakesTaken[t]}" + (sim.drakes[t] >= 4 ? " " + U.Col("SOUL", U.Accent) : "");

        /// <summary>A team's objective buffs with their time left, e.g. "COLOSSUS 1:27 · ANCIENT 2:10" (empty without one).</summary>
        static string BuffLine(MatchSim sim, int t)
        {
            string s = "";
            if (sim.colossusT[t] > 0) s += "COLOSSUS " + Clock(sim.colossusT[t]);
            if (sim.ancientT[t] > 0) s += (s.Length > 0 ? "  ·  " : "") + "ANCIENT " + Clock(sim.ancientT[t]);
            float ob = sim.ObjBounty(t);
            if (ob > 0) s += (s.Length > 0 ? "  ·  " : "") + $"BOUNTY +{ob:0}";
            return s;
        }

        static string Clock(float x) { int n = Mathf.CeilToInt(x); return (n / 60) + ":" + (n % 60).ToString("00"); }

        static string Buffs(MatchSim sim, int t, Color c, bool after)
        {
            string s = "";
            if (sim.colossusT[t] > 0) s += U.Col($"COLOSSUS {Mathf.CeilToInt(sim.colossusT[t])}", c);
            if (sim.ancientT[t] > 0) s += (s.Length > 0 ? "  ·  " : "") + U.Col($"ANCIENT {Mathf.CeilToInt(sim.ancientT[t])}", c);
            if (s.Length == 0) return "";
            return after ? "  ·  " + s : s + "  ·  ";
        }

        /// <summary>A team's current call in words (theirs only as far as your team can see it).</summary>
        static string PlanText(MatchSim sim, int team, bool mine)
        {
            var c = sim.calls[team];
            if (c.plan == Plan.Lane || c.target == null) return "laning";
            if (!mine && !c.target.IsStructure && !(c.target.kind == Kind.Monster && c.target.seen[1 - team]))
            {
                bool seenAny = false;
                foreach (var u in sim.teams[team]) if (u.alive && u.seen[1 - team] && u.brain.mode == Mode.Plan) seenAny = true;
                if (!seenAny) return "unknown";
            }
            string lane = c.target.camp == null ? (Map.LaneAt(c.target.pos, 8f) == 0 ? "top" : Map.LaneAt(c.target.pos, 8f) == 1 ? "mid" : Map.LaneAt(c.target.pos, 8f) == 2 ? "bot" : "base") : "";
            switch (c.plan)
            {
                case Plan.Objective: return c.target.camp != null ? "take the " + c.target.camp.Name.ToLower() : "take the colossus";
                case Plan.Siege: return $"siege {lane} {(c.target.kind == Kind.Core ? "core" : "tower")}";
                default: return $"defend {lane}";
            }
        }

        /// <summary>
        /// Play-by-play of decisions: ganks and roams, recalls, the first player to start a fight, and new team calls.
        /// The other team's moves are only reported when your team can see them.
        /// </summary>
        void ReportDecisions(MatchSim sim, int my)
        {
            Color Side(int team) => team == my ? U.Blue : U.Red;
            for (int t = 0; t < 2; t++)
            {
                var c = sim.calls[t];
                if (c.plan != hud.lastPlan[t] || c.target != hud.lastPlanTarget[t])
                {
                    if (c.plan != Plan.Lane && (t == my || PlanText(sim, t, false) != "unknown"))
                    {
                        // ours: who called it and how the team voted; theirs: only what we can see
                        if (t == my && c.planCaller != null)
                            Feed(U.Col($"{c.planCaller.player.name} calls: {PlanText(sim, t, true)}", Side(t)) + $"  <color=#{U.Hex(U.Dim)}>{c.lastVotesFor + 1} with it{(c.lastVotesAgainst > 0 ? $", {c.lastVotesAgainst} play their own game" : "")}</color>");
                        else
                            Feed(U.Col((t == my ? League.Mine.tag : League.T(series.Opponent).tag) + " call: " + PlanText(sim, t, t == my), Side(t)));
                    }
                    hud.lastPlan[t] = c.plan; hud.lastPlanTarget[t] = c.target;
                }
                bool teamFighting = false;
                foreach (var u in sim.teams[t]) if (hud.lastMode.TryGetValue(u, out var pm) && pm == Mode.Fight) teamFighting = true;
                foreach (var u in sim.teams[t])
                {
                    var m = u.alive ? u.brain.mode : Mode.Lane;
                    hud.lastMode.TryGetValue(u, out var prev);
                    hud.lastMode[u] = m;
                    if (m == prev || !u.alive) continue;
                    bool visible = t == my || u.seen[my];
                    if (!visible) continue;
                    if (m != Mode.Gank && m != Mode.Recall && m != Mode.Fight) continue;
                    if (hud.lastSaid.TryGetValue(u, out var said) && sim.time - said < 15f) continue;
                    hud.lastSaid[u] = sim.time;
                    string who = U.Col(u.player.name, Side(t));
                    if (m == Mode.Gank) Feed(who + " " + u.brain.Intent(out _));
                    else if (m == Mode.Recall) Feed(who + " recalls");
                    else if (m == Mode.Fight && !teamFighting)
                    {
                        string vs = u.brain.target != null && u.brain.target.IsChamp ? " on " + U.Col(u.brain.target.player.name, Side(u.brain.target.team)) : "";
                        Feed(who + " starts a fight" + vs);
                        teamFighting = true;
                    }
                }
            }
        }

        void Feed(string line)
        {
            hud.feedLines.Insert(0, line);
            if (hud.feedLines.Count > 8) hud.feedLines.RemoveAt(8);
            hud.feed.text = string.Join("\n", hud.feedLines);
        }

        int killsSoFar;
        float pingFeedAt = -99f;

        void OnMatchEvent(SimEvent e)
        {
            if (hud == null) return;
            CasterEvent(e);
            var sim = series.sim;
            int my = series.MySide;
            Color Side(int team) => team == my ? U.Blue : U.Red;
            switch (e.type)
            {
                case Ev.Ping:
                {
                    if (e.u1 != my || e.x == null) break;
                    // flash on the minimap where the ward saw them
                    var pc = e.v == MatchSim.PingObjective ? new Color(1f, 0.55f, 0.25f) : e.v == MatchSim.PingGank ? new Color(1f, 0.32f, 0.3f) : new Color(1f, 0.85f, 0.35f);
                    var mark = U.Box(hud.mini, pc, U.Ring);
                    mark.rectTransform.anchorMin = mark.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                    mark.rectTransform.sizeDelta = new Vector2(40, 40);
                    mark.rectTransform.anchoredPosition = MiniPos(e.a);
                    mark.raycastTarget = false;
                    hud.pingMarks.Add((mark, Time.unscaledTime));
                    // the feed only for the warnings that matter (a gank on someone, a move on an objective), one every 6 s
                    if (Time.unscaledTime - pingFeedAt < 6f) break;
                    if (e.v != MatchSim.PingSpotted) pingFeedAt = Time.unscaledTime;
                    if (e.v == MatchSim.PingGank && e.y != null) Feed($"{U.Col("! WARD", pc)} {U.Col(e.x.champ.name, U.Red)} coming for {U.Col(e.y.player.name, U.Blue)}");
                    else if (e.v == MatchSim.PingObjective && e.y != null && e.y.camp != null) Feed($"{U.Col("! WARD", pc)} {U.Col(e.x.champ.name, U.Red)} at the {e.y.camp.def.name}");
                    break;
                }
                case Ev.Start: killsSoFar = 0; Banner("WELCOME TO THE ARENA", U.Accent, 1.6f); break;
                case Ev.Kill:
                {
                    var victim = e.y; var killer = e.x;
                    if (killer != null) killsSoFar++;   // an execution isn't first blood
                    string k = killer != null ? killer.player.name : "Executed";
                    Feed($"{U.Col(k, killer != null ? Side(killer.team) : U.Dim)} > {U.Col(victim.player.name, Side(victim.team))}" + (e.r > 0 ? U.Col($"  SHUTDOWN +{e.r:0}", U.Accent) : ""));
                    if (killer == null) { }
                    else if (killsSoFar == 1) Banner("FIRST BLOOD", Side(1 - victim.team));
                    else if (sim.teams[victim.team].All(x => !x.alive)) Banner("ACE!", Side(1 - victim.team), 2f);
                    else if (killer != null && killer.kills >= 3 && killer.kills % 3 == 0) Banner(killer.player.name.ToUpper() + " IS ON FIRE", Side(killer.team));
                    break;
                }
                case Ev.TowerDown:
                    Banner(e.u1 == my ? "TOWER DESTROYED" : "WE LOST A TOWER", Side(e.u1));
                    Feed(U.Col((e.u1 == my ? League.Mine.tag : League.T(series.Opponent).tag) + " take a tower", Side(e.u1)) + (e.r > 0 ? U.Col($"  BOUNTY +{e.r:0}", U.Accent) : ""));
                    break;
                case Ev.CampDown:
                    if (e.y.camp.def.side == 2 && e.u1 >= 0)
                    {
                        string nm = e.y.camp.Name.ToUpper();
                        Banner(e.u1 == my ? nm + " SLAIN" : "THEY TOOK THE " + nm, Side(e.u1));
                        Feed(U.Col((e.u1 == my ? League.Mine.tag : League.T(series.Opponent).tag) + " slay the " + e.y.camp.Name, Side(e.u1)) + (e.r > 0 ? U.Col($"  BOUNTY +{e.r:0}", U.Accent) : ""));
                        if (e.y.camp.def.kind == CampKind.Colossus)
                        {
                            Feed(U.Col($"COLOSSUS BUFF ({(int)MatchSim.ColossusTime / 60}:{(int)MatchSim.ColossusTime % 60:00}): +{MatchSim.ColossusDamage * 100f:0}% damage, towers melt, empowered minions - they glow gold", MatchView.ColossusCol));
                            Banner(e.u1 == my ? "COLOSSUS BUFF!" : "THEY HAVE THE COLOSSUS", MatchView.ColossusCol, 2.2f);
                        }
                        if (e.y.camp.Name == "Ancient Drake") Feed(U.Col("Ancient buff: champions hit at 25% health or less are executed", U.Accent));
                        else if (e.y.camp.def.kind == CampKind.Drake && sim.drakes[e.u1] == 4) Feed(U.Col("DRAKE SOUL: +30% damage, +26% health", U.Accent));
                    }
                    break;
                case Ev.Objective:
                    if (e.x != null && e.x.camp != null) Feed(U.Col(e.x.camp.Name + " has spawned", U.Accent));
                    break;
                case Ev.Plate:
                    if (e.v > 0 && e.y != null)
                        Feed(U.Col((e.u1 == my ? League.Mine.tag : League.T(series.Opponent).tag) + $" break a {(e.y.lane == 0 ? "top" : e.y.lane == 1 ? "mid" : "bot")} plate +{e.v:0}", Side(e.u1)));
                    break;
                case Ev.Cast:
                    if (e.v > 0 && e.x != null && e.x.IsChamp) Feed(U.Col(e.x.player.name, Side(e.x.team)) + " " + U.Col(e.x.champ.ult.name, U.Accent));
                    break;
                case Ev.Buy:
                {
                    // finished items (purple): yours always, theirs only once you can see them
                    var it = Items.Get(e.u1);
                    if (it != null && it.tier == ItemTier.Purple && e.x != null && (e.x.team == my || e.x.seen[my]))
                        Feed(U.Col(e.x.player.name, Side(e.x.team)) + " builds " + U.Col(it.name, Items.TierColor[2]));
                    break;
                }
                case Ev.End:
                {
                    bool won = e.u1 == my;
                    Banner(won ? "VICTORY" : "DEFEAT", won ? U.Accent : U.Red, 2.2f);
                    if (won) { Sfx.Win(); Sfx.Cheer(); } else Sfx.Lose();
                    OnGameOver();
                    hud.endT = 1.6f;
                    break;
                }
            }
        }

        void ShowResults()
        {
            var sim = series.sim;
            int my = series.MySide;
            bool won = sim.winner == my;
            U.Clear(popup);
            var dim = U.Box(popup, new Color(0, 0, 0, 0.72f), U.Square); dim.rectTransform.Fill(); dim.raycastTarget = true;
            var box = U.Box(popup, U.Panel2);
            box.rectTransform.At(0.5f, 0.5f, 0, 0, 1800, 1040);
            var t = box.transform;
            var h = U.Label(t, won ? "VICTORY" : "DEFEAT", 66, won ? U.Accent : U.Red, TextAnchor.UpperCenter, FontStyle.Bold); h.rectTransform.Fill(0, 0, 0, 18);
            string seriesTxt = $"{sim.score[my]} - {sim.score[1 - my]} kills  ·  towers {sim.towersTaken[my]} - {sim.towersTaken[1 - my]}  ·  {(int)sim.time / 60}:{(int)sim.time % 60:00}  ·  series {series.MyWins}-{series.TheirWins}"
                               + (series.Done ? (series.MyWins > series.TheirWins ? "  ·  SERIES WON" : "  ·  SERIES LOST") : "");
            var s = U.Label(t, seriesTxt, 28, U.Text, TextAnchor.UpperCenter); s.rectTransform.Fill(0, 0, 0, 98);
            string potg = PlayOfTheGame(sim);
            if (potg != "") { var pg = U.Label(t, $"{U.Col("PLAY OF THE GAME", U.Accent)}   {potg}", 22, U.Text, TextAnchor.UpperCenter); pg.rectTransform.Fill(0, 0, 0, 134); }
            var gg = U.Button(t, "GOLD GRAPH", ShowGoldGraph, U.Btn, 26);
            ((RectTransform)gg.transform).At(0, 0, 40, 30, 280, 100, 0, 0);

            Scoreboard(t, sim, my, series.TeamOnSide, -172);
            var btn = U.Button(t, series.Done ? "CONTINUE" : "NEXT GAME", AfterResults, U.Accent, 36, U.Bg);
            ((RectTransform)btn.transform).At(0.5f, 0, 0, 30, 440, 100, 0.5f, 0);
        }
    
        /// <summary>
        /// After a quick-simmed series: the result, a tab per game, and that game's scoreboard (the same one as after a
        /// watched match). CONTINUE goes on with the week.
        /// </summary>
        void ShowQuickResults(Fixture f, List<QuickGame> games, string headline, int pick)
        {
            int me = League.S.myTeam, opp = f.a == me ? f.b : f.a;
            int Winner(QuickGame q) => q.sim.winner == 0 ? q.blue : q.red;
            int myWins = games.Count(q => Winner(q) == me), theirWins = games.Count - myWins;
            bool won = myWins > theirWins;
            U.Clear(popup);
            var dim = U.Box(popup, new Color(0, 0, 0, 0.72f), U.Square); dim.rectTransform.Fill(); dim.raycastTarget = true;
            var box = U.Box(popup, U.Panel2);
            box.rectTransform.At(0.5f, 0.5f, 0, 0, 1800, 1040);
            var t = box.transform;
            var h = U.Label(t, won ? "SERIES WON" : "SERIES LOST", 58, won ? U.Accent : U.Red, TextAnchor.UpperCenter, FontStyle.Bold); h.rectTransform.Fill(0, 0, 0, 14);
            var sub = U.Label(t, $"{League.T(me).name}  <b>{myWins} - {theirWins}</b>  {League.T(opp).name}   <size=20><color=#{U.Hex(U.Dim)}>QUICK SIM</color></size>", 28, U.Text, TextAnchor.UpperCenter);
            sub.rectTransform.Fill(0, 0, 0, 82);
            for (int i = 0; i < games.Count; i++)
            {
                int gi = i;
                bool w = Winner(games[i]) == me, on = i == pick;
                var tab = U.Button(t, $"GAME {i + 1}  {(w ? U.Col("W", on ? U.Bg : U.Good) : U.Col("L", on ? U.Bg : U.Red))}", () => { Sfx.Click(); ShowQuickResults(f, games, headline, gi); },
                    on ? U.Accent : U.Btn, 24, on ? U.Bg : U.Text);
                ((RectTransform)tab.transform).At(0, 1, 30 + i * 200, -128, 190, 58, 0, 1);
            }
            var cont = U.Button(t, "CONTINUE", () => { U.Clear(popup); quickGames = new List<QuickGame>(); AfterRound(headline); }, U.Accent, 30, U.Bg);
            ((RectTransform)cont.transform).At(1, 1, -30, -124, 300, 64, 1, 1);
            var g = games[pick];
            int my = g.blue == me ? 0 : 1;
            var sim = g.sim;
            var line = U.Label(t, $"Game {pick + 1}: {(sim.winner == my ? U.Col("VICTORY", U.Accent) : U.Col("DEFEAT", U.Red))}  ·  {sim.score[my]} - {sim.score[1 - my]} kills  ·  towers {sim.towersTaken[my]} - {sim.towersTaken[1 - my]}  ·  {(int)sim.time / 60}:{(int)sim.time % 60:00}", 24, U.Text, TextAnchor.UpperLeft);
            line.rectTransform.At(0, 1, 34, -196, 1400, 34, 0, 1);
            Scoreboard(t, sim, my, side => side == 0 ? g.blue : g.red, -232);
        }

        /// <summary>Both teams' score lines for one game: winner first, then loser. `teamOnSide` maps a sim side to a team index.</summary>
        void Scoreboard(Transform t, MatchSim sim, int my, System.Func<int, int> teamOnSide, float top)
        {
            var mvp = sim.Mvp();
            var all = sim.teams[0].Concat(sim.teams[1]).ToList();
            // the best in each column is drawn in gold; damage columns get a bar against the game's highest
            float maxDealt = all.Max(u => u.dmgDealt), maxTaken = all.Max(u => u.dmgTaken), maxHeal = all.Max(u => u.healing), maxShield = all.Max(u => u.shielding);
            float maxGold = all.Max(u => u.gold); int maxCs = all.Max(u => u.cs);
            string[] heads = { "PLAYER", "CHAMPION", "K / D / A", "CS", "GOLD", "ITEMS", "DAMAGE DONE", "DAMAGE TAKEN", "HEALING", "SHIELDING" };
            float[] xs = { 84, 330, 540, 690, 780, 900, 1060, 1230, 1400, 1560 };
            const float rowH = 56, teamH = 54;
            float y = top;
            for (int k = 0; k < heads.Length; k++)
            {
                var hl = U.Label(t, heads[k], 19, U.Dim, TextAnchor.MiddleLeft, FontStyle.Bold);
                hl.rectTransform.At(0, 1, xs[k], y, 200, 34, 0, 1);
            }
            y -= 38;
            int winSide = sim.winner;
            foreach (var side in new[] { winSide, 1 - winSide })
            {
                bool winner = side == winSide;
                var T = League.T(teamOnSide(side));
                var team = sim.teams[side];
                var th = U.Box(t, new Color(T.Color.r, T.Color.g, T.Color.b, 0.22f), U.Square);
                th.rectTransform.At(0, 1, 30, y, 1740, teamH - 6, 0, 1);
                var tag = U.Label(th.transform, winner ? "WINNER" : "LOSER", 26, winner ? U.Accent : U.Red, TextAnchor.MiddleLeft, FontStyle.Bold);
                tag.rectTransform.Fill(16, 0, 0, 0);
                var tn = U.Label(th.transform, $"<b>{T.name}</b>{(side == my ? $"  <size=20><color=#{U.Hex(U.Dim)}>YOUR TEAM</color></size>" : "")}", 28, U.Text, TextAnchor.MiddleLeft);
                tn.rectTransform.Fill(160, 0, 0, 0);
                var tt = U.Label(th.transform, $"Kills <b>{sim.score[side]}</b>    Towers <b>{sim.towersTaken[side]}</b>    Gold <b>{sim.TeamGold(side) / 1000f:0.0}k</b>    Damage <b>{team.Sum(u => u.dmgDealt) / 1000f:0.0}k</b>", 24, U.Text, TextAnchor.MiddleRight);
                tt.rectTransform.Fill(0, 0, 20, 0);
                y -= teamH;
                foreach (var u in team)
                {
                    var row = U.Box(t, new Color(1, 1, 1, side == my ? 0.06f : 0.025f), U.Square);
                    row.rectTransform.At(0, 1, 30, y, 1740, rowH - 4, 0, 1);
                    var rt = row.transform;
                    Color tc = side == my ? U.Blue : U.Red;
                    void Cell(string txt, float x, float w, Color c, int size = 24)
                    {
                        var l = U.Label(rt, txt, size, c, TextAnchor.MiddleLeft); l.rectTransform.At(0, 0.5f, x - 30, 0, w, rowH - 4, 0, 0.5f);
                        l.horizontalOverflow = HorizontalWrapMode.Overflow; U.Fit(l, 16);
                    }
                    void Num(float v, float best, float x, Color barCol)
                    {
                        if (best > 0)
                        {
                            var bar = U.Box(rt, new Color(barCol.r, barCol.g, barCol.b, 0.28f), U.Square);
                            bar.rectTransform.At(0, 0, x - 30, 6, Mathf.Max(2f, 150f * v / best), 6, 0, 0);
                        }
                        bool top = best > 0 && v >= best - 0.5f;
                        if (v < 0.5f) { Cell("-", x, 160, new Color(1, 1, 1, 0.25f)); return; }
                        Cell(top ? $"<b>{Mathf.RoundToInt(v):N0}</b>" : Mathf.RoundToInt(v).ToString("N0"), x, 160, top ? U.Accent : U.Text);
                    }
                    U.Portrait(rt, u.champ, 46).rectTransform.At(0, 0.5f, 4, 0, 46, 46, 0, 0.5f);
                    Cell((u == mvp ? U.Col("MVP ", U.Accent) : "") + "<b>" + u.player.name + "</b>", xs[0] + 10, 236, tc);
                    Cell($"<size=18><color=#{U.Hex(Champions.RoleColor[(int)u.champ.role])}>{SlotShort[u.slot]}</color></size> {u.champ.name}", xs[1], 210, U.Text);
                    Cell($"{u.kills} / {u.deaths} / {u.assists}", xs[2], 150, U.Text);
                    Cell(u.cs == maxCs ? $"<b>{u.cs}</b>" : u.cs.ToString(), xs[3], 90, u.cs == maxCs ? U.Accent : U.Text);
                    Cell($"{u.gold / 1000f:0.0}k", xs[4], 110, u.gold >= maxGold - 0.5f ? U.Accent : U.Text);
                    for (int k = 0; k < Items.Slots; k++)
                        ItemArt.Tile(rt, Items.Get(u.items[k]), 42).rectTransform.At(0, 0.5f, xs[5] - 30 + k * 48, 0, 42, 42, 0, 0.5f);
                    Num(u.dmgDealt, maxDealt, xs[6], new Color(1f, 0.45f, 0.35f));
                    Num(u.dmgTaken, maxTaken, xs[7], new Color(0.6f, 0.6f, 0.75f));
                    Num(u.healing, maxHeal, xs[8], U.Good);
                    Num(u.shielding, maxShield, xs[9], new Color(0.5f, 0.8f, 1f));
                    y -= rowH;
                }
                y -= 10;
            }
        }
    }
}
