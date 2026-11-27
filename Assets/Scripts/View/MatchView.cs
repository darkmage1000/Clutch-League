using System.Collections.Generic;
using UnityEngine;

namespace ClutchLeague
{
    /// <summary>
    /// Draws a running MatchSim: painted map, champions, minions, monsters, towers, skillshots, telegraphs,
    /// numbers, particles, shake. A director camera follows the action (fights, objectives, sieges); the HUD
    /// minimap can point it somewhere else. Mirrors the map for the red side so your base is always bottom-left.
    /// </summary>
    public partial class MatchView : MonoBehaviour
    {
        public MatchSim sim;
        public float speed = 4f;
        public bool paused;
        public System.Action<SimEvent> onEvent;
        public bool mirror;
        public int mineTeam;

        float acc;
        Color[] teamCol;
        Transform root;
        Camera cam;
        public Vector2 camFocus;           // in sim space
        Vector2 camShown;
        float camHold, shake, directorT;
        public float ViewSize = 9.5f;
        // director zoom: in on harassment, fights, kills and objective set-ups, back out when it's quiet
        public bool autoZoom = true;
        // full screen: the whole map, and in close only for real action (a fight, a tower going down, an objective)
        public bool overview;
        public const float OverviewSize = Map.Half + 1f, OverviewMaxFit = 13f;
        /// <summary>Share of the screen's height the HUD covers at the top (the score bar), set by MatchScreen. The
        /// camera keeps what it frames below it: the whole map fits under the bar in full screen (2026-11-24, user:
        /// top lane was hidden under the UI in full screen).</summary>
        public float topInset;
        float Base => overview ? OverviewSize / Mathf.Max(0.5f, 1f - topInset) : ViewSize;
        public const float ZoomHarass = 7.5f, ZoomFight = 6.5f, ZoomKill = 6f, ZoomSetup = 8f, ZoomTower = 8.5f;
        float zoomWant, zoomShown, killPunch;

        public string ZoomReason { get; private set; } = "";
        float Size => cam != null ? cam.orthographicSize : ViewSize;

        const float TextScale = 0.06f;
        const float ChampScale = 1.5f;

        class View
        {
            public TextMesh intent;
            public string lastIntent;
            public Unit u;
            public Transform t;
            public SpriteRenderer body, ring, flash, pointer, stun, hpBg, hp, shield;
            public TextMesh label, tag;
            public Vector2 prev, cur;
            public float hitFlash, barW, barY;
            public bool champ, dead;
            public ChampRig rig;
            public BeastRig beast;
            public UnityEngine.Rendering.SortingGroup group;
            public SpriteRenderer foot, baseSr, crystalSr, aura, bubble, orbitA, orbitB;
            public SpriteRenderer[] plateTicks;   // outer towers: a gold tick on the health bar for each plate still on
            public Transform crystal;
            public Sprite rubble;
            public float crystalFlash, lastAtk = -99;
            public Color auraCol;
            public SpriteRenderer statusIcon, statusRing;
            public SpriteRenderer buffGlow, buffRing, buffCore;   // the Colossus buff (ColossusGlow)
        }

        class ShotV { public SpriteRenderer sr; public float h0, d0; }

        // fog of war (from our team's view), bushes, wards
        Texture2D fogTex; Color32[] fogPx; SpriteRenderer fogSr; float fogT;
        const int FogN = 72;
        class WardV { public Transform t; public SpriteRenderer orb, glow, range; }
        readonly Dictionary<Ward, WardV> wardViews = new Dictionary<Ward, WardV>();
        readonly List<Ward> wardGone = new List<Ward>();
        readonly List<(Vector2 p, float r)> fogEyes = new List<(Vector2, float)>();
        public bool showFog = true;
        public bool showIntent = true;
        Vfx vfx;
        Material addMat, defMat;

        readonly Dictionary<Unit, View> views = new Dictionary<Unit, View>();
        readonly List<Unit> gone = new List<Unit>();
        readonly Dictionary<Projectile, ShotV> shotViews = new Dictionary<Projectile, ShotV>();
        readonly Dictionary<ZoneFx, SpriteRenderer[]> zoneViews = new Dictionary<ZoneFx, SpriteRenderer[]>();
        readonly Stack<SpriteRenderer> spritePool = new Stack<SpriteRenderer>();

        struct Part { public SpriteRenderer sr; public Vector2 v; public float life, max, size, grow; public Color c; public bool ring; }
        readonly List<Part> parts = new List<Part>();
        struct Float { public TextMesh tm; public float life; public Vector3 v; }
        readonly List<Float> floats = new List<Float>();
        readonly Stack<TextMesh> textPool = new Stack<TextMesh>();

        // ================================================================ SETUP
        public void Begin(MatchSim s, bool mirrorMap, Color blueTeam, Color redTeam)
        {
            sim = s;
            mirror = mirrorMap;
            mineTeam = mirrorMap ? 1 : 0;
            teamCol = new[] { blueTeam, redTeam };
            cam = Camera.main;
            root = new GameObject("Match").transform;
            var map = Sprite(MapArt.Sprite, Color.white, 0, null, "map");
            defMat = map.sharedMaterial;
            addMat = Resources.Load<Material>("FxAdditive");
            vfx = new Vfx(root, p => W(p));
            for (int t = 0; t < 2; t++)
            {
                var c = teamCol[t];
                var glow = Sprite(U.Soft, new Color(c.r, c.g, c.b, 0.35f), 1, null, "baseGlow");
                glow.transform.localPosition = W(Map.Fountain(t));
                glow.transform.localScale = Vector3.one * 12f;
                var f = Sprite(U.Ring, new Color(c.r, c.g, c.b, 0.6f), 2, null, "fountain");
                f.transform.localPosition = W(Map.Fountain(t));
                f.transform.localScale = Vector3.one * Map.FountainR * 2f;
            }
            BuildBushes();
            fogTex = new Texture2D(FogN, FogN, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            fogPx = new Color32[FogN * FogN];
            fogSr = Sprite(UnityEngine.Sprite.Create(fogTex, new Rect(0, 0, FogN, FogN), new Vector2(0.5f, 0.5f), FogN / (Map.Half * 2f)), Color.white, 6, null, "fog");
            UpdateFog();
            camFocus = camShown = Map.Core(mineTeam) * 0.6f;
            FitCamera();
            acc = 0;
        }

        public void FitCamera()
        {
            if (cam == null) return;
            cam.orthographic = true;
            zoomWant = zoomShown = ViewSize;
            cam.orthographicSize = ViewSize;
        }

        public void Teardown()
        {
            if (root != null) Destroy(root.gameObject);
            views.Clear(); wardViews.Clear(); shotViews.Clear(); zoneViews.Clear(); spritePool.Clear(); parts.Clear(); floats.Clear(); textPool.Clear();
            sim = null;
            vfx = null;
            if (cam != null) { cam.transform.position = new Vector3(0, 0, -10); cam.orthographicSize = 9; }
        }

        /// <summary>Sim space to world space (mirrored across the river for the red side).</summary>
        public Vector3 W(Vector2 p, float z = 0) => mirror ? new Vector3(-p.y, -p.x, z) : new Vector3(p.x, p.y, z);
        public Vector2 FromWorld(Vector2 w) => mirror ? new Vector2(-w.y, -w.x) : w;

        SpriteRenderer Sprite(Sprite sp, Color c, int order, Transform parent = null, string name = "s")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent ?? root, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp; sr.color = c; sr.sortingOrder = order;
            return sr;
        }

        TextMesh Text(string s, float size, Color c, int order, Transform parent = null)
        {
            var go = new GameObject("txt");
            go.transform.SetParent(parent ?? root, false);
            var tm = go.AddComponent<TextMesh>();
            tm.font = U.Font; tm.text = s; tm.fontSize = 64; tm.characterSize = size * TextScale;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = c;
            tm.fontStyle = FontStyle.Bold;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = U.Font.material;
            mr.sortingOrder = order;
            return tm;
        }

        View Make(Unit u)
        {
            var v = new View { u = u, prev = u.pos, cur = u.pos, champ = u.IsChamp };
            v.t = new GameObject(u.Name).transform;
            v.t.SetParent(root, false);
            Color tc = u.team < 2 ? teamCol[u.team] : new Color(0.85f, 0.75f, 0.55f);
            switch (u.kind)
            {
                case Kind.Champion:
                {
                    v.group = v.t.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>();
                    var sh = Sprite(U.Soft, new Color(0, 0, 0, 0.5f), -5, v.t, "shadow");
                    sh.transform.localScale = new Vector3(1.6f, 0.55f, 1);
                    v.foot = Sprite(U.Ring, new Color(tc.r, tc.g, tc.b, 0.95f), -4, v.t, "teamRing");
                    v.foot.transform.localScale = new Vector3(1.35f, 0.5f, 1);
                    v.ring = Sprite(U.Circle, new Color(tc.r, tc.g, tc.b, 0.22f), -6, v.t, "teamPad");
                    v.ring.transform.localScale = new Vector3(1.3f, 0.48f, 1);
                    v.rig = new ChampRig();
                    v.rig.Build(v.t, u.champ);
                    v.stun = Sprite(U.Ring, new Color(1f, 0.9f, 0.3f, 0), 40, v.t, "stun");
                    v.stun.transform.localScale = new Vector3(0.9f, 0.32f, 1);
                    v.barW = 1.15f; v.barY = v.rig.Height + 0.12f;
                    v.stun.transform.localPosition = new Vector3(0, v.rig.Height + 0.02f, 0);
                    v.tag = Text(u.player.name, 0.48f, Color.white, 51, v.t); v.tag.transform.localPosition = new Vector3(0, v.barY + 0.3f, 0);
                    v.intent = Text("", 0.64f, Color.white, 52, v.t); v.intent.transform.localPosition = new Vector3(0, v.barY + 0.85f, 0);
                    break;
                }
                case Kind.Minion:
                {
                    v.group = v.t.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>();
                    var sh = Sprite(U.Soft, new Color(0, 0, 0, 0.45f), -5, v.t, "shadow"); sh.transform.localScale = new Vector3(0.95f, 0.32f, 1);
                    v.foot = Sprite(U.Ring, new Color(tc.r, tc.g, tc.b, 0.75f), -4, v.t, "teamRing"); v.foot.transform.localScale = new Vector3(0.8f, 0.3f, 1);
                    v.rig = new ChampRig();
                    v.rig.Build(v.t, UnitArt.Minion(tc, u.rangedNpc));
                    v.barW = 0.6f; v.barY = v.rig.Height + 0.08f;
                    break;
                }
                case Kind.Monster:
                {
                    var def = u.camp.def;
                    bool big = def.side == 2;
                    v.group = v.t.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>();
                    var sh = Sprite(U.Soft, new Color(0, 0, 0, 0.5f), -5, v.t, "shadow"); sh.transform.localScale = new Vector3(u.radius * 3.2f, u.radius * 1.1f, 1);
                    if (UnitArt.IsBiped(def.kind))
                    {
                        v.rig = new ChampRig();
                        v.rig.Build(v.t, UnitArt.BipedMonster(def.kind));
                        v.barY = v.rig.Height + 0.15f;
                    }
                    else
                    {
                        v.beast = new BeastRig();
                        v.beast.Build(v.t, UnitArt.Beast(def.name + (int)def.kind, UnitArt.BeastOf(def.kind, def.name == "Mirewings")));
                        v.barY = v.beast.Height + 0.15f;
                    }
                    if (big) { v.label = Text(def.kind == CampKind.Drake ? "DRAKE" : "COLOSSUS", 0.45f, new Color(0.85f, 0.95f, 1f), 36, v.t); v.label.transform.localPosition = new Vector3(0, -0.45f, 0); }
                    v.barW = big ? 2.4f : 1.2f;
                    break;
                }
                default:
                {
                    bool core = u.kind == Kind.Core;
                    var art = UnitArt.Structure(core, tc);
                    if (!core) { var range = Sprite(U.Ring, new Color(tc.r, tc.g, tc.b, 0.12f), 3, root, "range"); range.transform.localPosition = W(u.pos); range.transform.localScale = Vector3.one * Map.TowerRange * 2f; }
                    v.group = v.t.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>();
                    var sh = Sprite(U.Soft, new Color(0, 0, 0, 0.55f), -5, v.t, "shadow"); sh.transform.localScale = core ? new Vector3(4f, 1.5f, 1) : new Vector3(2.2f, 0.8f, 1);
                    v.baseSr = Sprite(art.baseS, Color.white, 0, v.t, "base");
                    v.rubble = art.rubble;
                    v.crystal = new GameObject("crystal").transform;
                    v.crystal.SetParent(v.t, false);
                    v.crystal.localPosition = new Vector3(0, core ? 2.1f : 2.35f, 0);
                    v.aura = Sprite(U.Soft, new Color(tc.r, tc.g, tc.b, 0.5f), 1, v.crystal, "glow");
                    if (addMat != null) v.aura.sharedMaterial = addMat;
                    v.aura.transform.localScale = Vector3.one * (core ? 4.5f : 2.2f);
                    v.crystalSr = Sprite(art.top, Color.white, 2, v.crystal, "gem");
                    v.auraCol = tc;
                    v.barW = core ? 3f : 2f; v.barY = core ? 3.5f : 3.15f;
                    break;
                }
            }
            v.hpBg = Sprite(U.Square, new Color(0, 0, 0, 0.75f), 50, v.t, "hpbg");
            v.hpBg.transform.localPosition = new Vector3(0, v.barY, 0);
            v.hpBg.transform.localScale = new Vector3(v.barW, u.IsChamp ? 0.14f : 0.12f, 1);
            Color hpCol = u.team == mineTeam ? new Color(0.4f, 0.9f, 0.5f) : u.team < 2 ? new Color(1f, 0.4f, 0.4f) : new Color(0.95f, 0.8f, 0.35f);
            v.hp = Sprite(U.Square, hpCol, 51, v.t, "hp");
            if (u.IsChamp) v.shield = Sprite(U.Square, new Color(0.85f, 0.9f, 1f, 0.9f), 52, v.t, "shield");
            views[u] = v;
            return v;
        }

        // ================================================================ RUN
        void Update()
        {
            if (sim == null) return;
            float dt = Time.deltaTime;
            if (!paused && !sim.over)
            {
                acc += dt * speed;
                int guard = 0;
                while (acc >= MatchSim.Dt && !sim.over && guard++ < 60)
                {
                    foreach (var v in views.Values) v.prev = v.u.pos;
                    sim.Step();
                    foreach (var v in views.Values) v.cur = v.u.pos;
                    acc -= MatchSim.Dt;
                    Consume();
                }
            }
            float alpha = sim.over ? 1f : Mathf.Clamp01(acc / MatchSim.Dt);
            Sync();
            DrawUnits(alpha, dt);
            DrawWards();
            DrawPitTimers();
            fogT -= dt;
            if (fogT <= 0) { fogT = 0.15f; UpdateFog(); }
            DrawShots();
            DrawZones();
            TickParts(dt);
            TickFloats(dt);
            vfx.Tick(dt);
            shake = Mathf.Max(shake, vfx.shake); vfx.shake = 0;
            TickFollow(dt);
            Director(dt);
        }

        /// <summary>Create views for new units, remove views for minions that are gone.</summary>
        void Sync()
        {
            foreach (var u in sim.units) if (!views.ContainsKey(u)) Make(u);
            gone.Clear();
            foreach (var kv in views) if (kv.Key.kind == Kind.Minion && !kv.Key.alive && (kv.Value.rig == null || kv.Value.rig.DeathDone)) gone.Add(kv.Key);
            foreach (var u in gone) { Destroy(views[u].t.gameObject); views.Remove(u); }
        }

        public void SkipToEnd()
        {
            // already over (a second tap, or it ended by itself): the End event has been sent once, never send another
            // (2026-11-24: a double tap counted the same game twice - 0-3 in a best of 3)
            if (sim.over) return;
            sim.recordEvents = false;
            int g = 0;
            while (!sim.over && g++ < 40000) sim.Step();
            sim.recordEvents = true;
            foreach (var v in views.Values) v.prev = v.cur = v.u.pos;
            sim.events.Add(new SimEvent { type = Ev.End, u1 = sim.winner });
            Consume();
        }

        // ================================================================ CAMERA
        /// <summary>Point the camera somewhere (minimap tap). The director takes over again after a few seconds.</summary>
        /// <summary>Put the camera on a spot at once (no glide), e.g. the start of a lab duel.</summary>
        public void SnapTo(Vector2 simPos, float hold = 6f) { LookAt(simPos, hold); camShown = simPos; }

        public void LookAt(Vector2 simPos, float hold = 6f)
        {
            followed = null;
            camFocus = simPos;
            camHold = hold;
        }

        void Director(float dt)
        {
            if (cam == null) return;
            camHold -= dt;
            directorT -= dt;
            if (camHold <= 0 && directorT <= 0)
            {
                directorT = 0.5f;
                if (followed == null)
                {
                    Vector2 f = PickFocus(out float score);
                    // don't hop around: only move for something clearly better, or when the current spot went quiet
                    Vector2 cur = camFocus;
                    float curScore = ScoreAt(cur);
                    if (score > curScore * 1.35f + 0.5f || curScore < 0.5f) camFocus = f;
                }
                else camFocus = followed.pos;
                zoomWant = WantZoom();
            }
            if (followed != null) camFocus = followed.pos;   // following a champion: always on them (MatchView.Follow.cs)
            killPunch -= dt;
            float follow = 1f - Mathf.Exp(-dt * (followed != null ? 6f : 3f));
            camShown = Vector2.Lerp(camShown, camFocus, follow);
            // zoom eases in quickly and out slowly, so a fight doesn't pump the camera
            float want = !autoZoom || camHold > 0 ? Base : killPunch > 0 ? ZoomKill : zoomWant;
            if (followed != null) want = Mathf.Min(want, ViewSize);
            float rate = want < zoomShown ? 2.6f : 0.9f;
            zoomShown = Mathf.Lerp(zoomShown, want, 1f - Mathf.Exp(-dt * rate));
            cam.orthographicSize = zoomShown;
            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            // zoomed in on action, the camera may run past the map edge so a fight in a corner stays in the middle
            float edge = Mathf.Lerp(7f, 1f, Mathf.Clamp01((zoomShown - ZoomFight) / (ViewSize - ZoomFight)));
            float hx = Mathf.Max(0, Map.Half - zoomShown * aspect + edge), hy = Mathf.Max(0, Map.Half - zoomShown + edge + 0.5f);
            Vector3 w = W(camShown);
            w.x = Mathf.Clamp(w.x, -hx, hx); w.y = Mathf.Clamp(w.y, -hy, hy);
            shake = Mathf.Max(0, shake - dt * 2.2f);
            Vector2 o = Random.insideUnitCircle * shake * 0.35f;
            float drop = -0.8f * Mathf.Clamp01((OverviewSize - zoomShown) / (OverviewSize - ViewSize));   // no offset with the whole map in view
            // what the camera frames sits in the middle of the space under the score bar
            float lift = zoomShown * topInset;
            cam.transform.position = new Vector3(w.x + o.x, w.y + o.y + drop + lift, -10);
        }

        /// <summary>
        /// How close to go on what the camera is watching: a fight (three or more champions trading blows, both
        /// teams) close; two champions trading in lane a little less; a team gathering on or hitting the drake or
        /// colossus a touch in; anything else the normal view. A kill punches in for a moment on its own.
        /// </summary>
        float WantZoom()
        {
            Vector2 f = camFocus;
            int champs = 0; bool blue = false, red = false; float lowest = 1f;
            Vector2 lo = new Vector2(1e6f, 1e6f), hi = -lo;
            foreach (var t in sim.teams)
                foreach (var c in t)
                {
                    if (!c.alive || (c.pos - f).sqrMagnitude > 9f * 9f) continue;
                    if (c.recentDamage <= 0) continue;
                    champs++; if (c.team == 0) blue = true; else red = true;
                    lowest = Mathf.Min(lowest, c.HpPct);
                    Vector3 w = W(c.pos); lo = Vector2.Min(lo, w); hi = Vector2.Max(hi, w);
                }
            // full screen ignores lane poke: two champions only count once one of them is in real danger
            bool real = champs >= 3 || (champs == 2 && (!overview || lowest < 0.4f));
            float cap = overview ? OverviewMaxFit : ViewSize;
            if (blue && red && champs >= 2 && real)
            {
                // frame everyone in it: centre on them and go only as close as still shows all of them
                if (camHold <= 0) camFocus = FromWorld((lo + hi) * 0.5f);
                float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
                float fit = Mathf.Max((hi.y - lo.y) * 0.5f + 2.8f, ((hi.x - lo.x) * 0.5f + 2.5f) / aspect);
                ZoomReason = champs >= 3 ? "fight" : "harass";
                return Mathf.Clamp(fit, champs >= 3 ? ZoomFight : ZoomHarass, cap);
            }
            // a tower being knocked down by champions
            foreach (var st in sim.structures)
            {
                if (!st.alive || st.recentDamage <= 0 || st.hp >= st.maxHp || (st.pos - f).sqrMagnitude > 10f * 10f) continue;
                bool champsOn = false;
                foreach (var c in sim.teams[1 - st.team]) if (c.alive && (c.pos - st.pos).sqrMagnitude < 8f * 8f && c.brain.target == st) champsOn = true;
                if (!champsOn) continue;
                if (camHold <= 0) camFocus = st.pos;
                ZoomReason = "tower";
                return ZoomTower;
            }
            foreach (var c in sim.camps)
            {
                if (!c.up || c.def.side != 2 || (c.def.pos - f).sqrMagnitude > 12f * 12f) continue;
                bool hit = c.unit.hp < c.unit.maxHp * 0.98f;
                bool setUp = false;
                for (int t = 0; t < 2; t++)
                    if (sim.calls[t].plan == Plan.Objective && sim.calls[t].target == c.unit)
                    {
                        int n = 0;
                        foreach (var a in sim.teams[t]) if (a.alive && (a.pos - c.def.pos).sqrMagnitude < 14f * 14f) n++;
                        if (n >= 2) setUp = true;
                    }
                if (hit || setUp) { if (overview && camHold <= 0) camFocus = c.def.pos; ZoomReason = "objective"; return ZoomSetup; }
            }
            ZoomReason = "";
            if (overview && camHold <= 0) camFocus = Vector2.zero;
            return Base;
        }

        /// <summary>Where is the most interesting thing happening? Fights first, then objectives and sieges.</summary>
        Vector2 PickFocus(out float best)
        {
            best = 0; Vector2 at = camFocus;
            foreach (var a in sim.teams[0])
            {
                if (!a.alive) continue;
                foreach (var b in sim.teams[1])
                {
                    if (!b.alive || (a.pos - b.pos).sqrMagnitude > 81f) continue;
                    Vector2 mid = (a.pos + b.pos) * 0.5f;
                    float sc = ScoreAt(mid);
                    if (sc > best) { best = sc; at = mid; }
                }
            }
            foreach (var c in sim.camps)
                if (c.up && c.def.side == 2 && c.unit.hp < c.unit.maxHp * 0.98f)
                {
                    float sc = ScoreAt(c.def.pos) + 2f;
                    if (sc > best) { best = sc; at = c.def.pos; }
                }
            // a team gathering for the drake / colossus (before anyone hits it)
            for (int t = 0; t < 2; t++)
            {
                var call = sim.calls[t];
                if (call.plan != Plan.Objective || call.target == null || call.target.camp == null) continue;
                Vector2 cp = call.target.camp.def.pos;
                int n = 0;
                foreach (var a in sim.teams[t]) if (a.alive && (a.pos - cp).sqrMagnitude < 14f * 14f) n++;
                if (n < 2) continue;
                float sc = ScoreAt(cp) + 1.5f;
                if (sc > best) { best = sc; at = cp; }
            }
            foreach (var st in sim.structures)
                if (st.alive && st.recentDamage > 0 && st.hp < st.maxHp)
                {
                    float sc = ScoreAt(st.pos) + 1f;
                    if (sc > best) { best = sc; at = st.pos; }
                }
            if (best <= 0.01f)
            {
                // quiet: watch our jungler, or mid
                var j = sim.teams[mineTeam][1];
                at = j.alive ? j.pos : Vector2.zero;
                best = 0.3f;
            }
            return at;
        }

        float ScoreAt(Vector2 p)
        {
            float sc = 0; bool blue = false, red = false;
            foreach (var t in sim.teams)
                foreach (var c in t)
                    if (c.alive && (c.pos - p).sqrMagnitude < 64f) { sc += 1f + c.recentDamage / c.maxHp * 4f; if (c.team == 0) blue = true; else red = true; }
            return blue && red ? sc * 1.5f : sc * 0.4f;
        }

        // ================================================================ EVENTS
        int champKills;
        readonly Dictionary<Unit, Vector2> multiKills = new Dictionary<Unit, Vector2>();   // killer -> (kills in the streak, time of the last)

        /// <summary>The sound of a kill: first blood, a multikill (kills by one champion less than 10 s apart), an ace, or the plain kill chime.</summary>
        void KillSting(SimEvent e)
        {
            if (e.y == null || !e.y.IsChamp) { Sfx.Kill(); return; }
            champKills++;
            bool sting = false;
            if (champKills == 1) { Sfx.FirstBlood(); sting = true; }
            if (e.x != null && e.x.IsChamp)
            {
                if (!multiKills.TryGetValue(e.x, out var m) || sim.time - m.y > 10f) m = Vector2.zero;
                m.x++; m.y = sim.time; multiKills[e.x] = m;
                if (m.x >= 2 && !sting) { Sfx.Multi((int)m.x); sting = true; }
            }
            bool ace = true;
            foreach (var u in sim.teams[e.y.team]) if (u.alive) { ace = false; break; }
            if (ace) { Sfx.Ace(); sting = true; }
            if (!sting) Sfx.Kill();
        }

        void Consume()
        {
            foreach (var e in sim.events)
            {
                switch (e.type)
                {
                    case Ev.Hit:
                    {
                        if (e.y == null || !views.TryGetValue(e.y, out var v)) break;
                        v.hitFlash = 0.12f;
                        bool champHit = e.y.IsChamp;
                        bool show = champHit || e.y.IsStructure || (e.y.kind == Kind.Monster && e.y.camp.def.side == 2) || (e.x != null && e.x.IsChamp && e.y.kind == Kind.Monster);
                        if (show && e.v >= 1f)
                            Number(e.a, Mathf.RoundToInt(e.v).ToString(), e.crit ? new Color(1f, 0.85f, 0.3f) : champHit ? new Color(1, 1, 1, 0.95f) : new Color(1, 1, 1, 0.6f), e.crit ? 0.9f : champHit ? 0.65f : 0.5f);
                        if (champHit && !e.crit) Burst(e.a, 2, new Color(1, 1, 1, 0.8f), 0.18f, 3.5f);
                        if (e.x != null && e.x.IsChamp && e.x.Ranged && !e.crit) vfx.OnBasicHit(e.x, e.y.pos);
                        if (champHit && e.x != null && e.x.IsChamp) { Sfx.Hit(e.crit); if (e.crit) shake = Mathf.Max(shake, 0.2f); }
                        break;
                    }
                    case Ev.Heal:
                        if (e.v >= 5f) Number(e.a, "+" + Mathf.RoundToInt(e.v), new Color(0.45f, 1f, 0.55f), 0.7f);
                        vfx.OnHeal(e);
                        if (e.ab != null && OnScreen(e.a)) Sfx.Heal();
                        break;
                    case Ev.Shield:
                        vfx.OnShield(e);
                        if (OnScreen(e.a)) Sfx.ShieldUp();
                        break;
                    case Ev.Buy:
                    {
                        var it = Items.Get(e.u1);
                        if (it != null && it.tier == ItemTier.Purple) Ring(e.a, 0.3f, 1.8f, Items.TierColor[2], 0.6f);
                        if (e.x != null && e.x.team == mineTeam) Sfx.Buy();
                        onEvent?.Invoke(e);
                        break;
                    }
                    case Ev.Attack:
                        if (e.x != null && !e.x.Ranged) vfx.OnMelee(e);
                        if (e.x != null && e.x.IsChamp && !e.x.Ranged && OnScreen(e.a)) Sfx.Swing(Vfx.Basic(e.x.champ).swing);
                        break;
                    case Ev.Cast:
                        vfx.OnCast(e);
                        if (e.x != null && e.ab != null && e.x.IsChamp && (AbilityNames == 2 || (AbilityNames == 1 && e.v > 0)))
                            Callout(e.a, e.ab.name, Color.Lerp(teamCol[e.x.team], Color.white, 0.45f), e.v > 0);
                        if (e.ab != null && (e.v > 0 || OnScreen(e.a))) { Sfx.Cast(e.ab, e.v > 0); if (e.ab.kind == AbKind.Buff || e.ab.kind == AbKind.Stasis) Sfx.Buff(); }
                        onEvent?.Invoke(e);
                        break;
                    case Ev.Nova:
                        vfx.OnNova(e);
                        if (OnScreen(e.a)) Sfx.Impact(e.ab);
                        break;
                    case Ev.Zone:
                        vfx.OnZone(e);
                        break;
                    case Ev.Detonate:
                        vfx.OnDetonate(e);
                        if (OnScreen(e.a)) Sfx.Impact(e.ab, 0.9f);
                        break;
                    case Ev.ShotHit:
                        vfx.OnShotHit(e);
                        if (OnScreen(e.a)) Sfx.Impact(e.ab, 0.6f);
                        break;
                    case Ev.Dash:
                        if (e.x != null) vfx.OnDash(e);
                        if (e.x != null && OnScreen(e.a)) { if (e.ab == null) Sfx.HookPull(); else Sfx.Dash(); }
                        break;
                    case Ev.Blink:
                        vfx.OnBlink(e);
                        if (OnScreen(e.a)) Sfx.Blink();
                        if (e.x != null && views.TryGetValue(e.x, out var bv)) bv.prev = bv.cur = e.x.pos;
                        break;
                    case Ev.Kill:
                        Burst(e.a, 26, teamCol[e.y.team], 0.35f, 6f);
                        Ring(e.a, 0.4f, 3.2f, Color.white, 0.5f);
                        vfx.OnKill(e.a, teamCol[e.y.team]);
                        shake = Mathf.Max(shake, 0.5f);
                        // a champion kill on (or near) screen: punch in on it for a moment
                        if (e.y.IsChamp && OnScreen(e.y.pos) && zoomShown < 12f) { killPunch = 1.3f; if (camHold <= 0) camFocus = Vector2.Lerp(camFocus, e.y.pos, 0.5f); }
                        KillSting(e);
                        if (e.r > 0) Number(e.a + Vector2.up * 0.9f, "SHUTDOWN +" + Mathf.RoundToInt(e.r), GoldCol, 0.75f);
                        onEvent?.Invoke(e);
                        break;
                    case Ev.Respawn:
                    case Ev.Recall:
                        if (e.x != null && views.TryGetValue(e.x, out var rv)) rv.prev = rv.cur = e.x.pos;
                        Ring(e.a, 0.3f, 2f, teamCol[e.x.team], 0.4f);
                        if (e.x != null && e.x.team == mineTeam) { if (e.type == Ev.Recall) Sfx.Recall(); else Sfx.Respawn(); }
                        break;
                    case Ev.TowerDown:
                        Burst(e.a, 40, teamCol[e.y.team], 0.45f, 7f);
                        Ring(e.a, 0.5f, 7f, Color.white, 0.7f);
                        shake = Mathf.Max(shake, 0.8f);
                        Sfx.TowerDown();
                        if (e.r > 0) Number(e.a + Vector2.up * 1.2f, "BOUNTY +" + Mathf.RoundToInt(e.r), GoldCol, 0.85f);
                        onEvent?.Invoke(e);
                        break;
                    case Ev.CampDown:
                        Burst(e.a, e.y.camp.def.side == 2 ? 40 : 10, new Color(0.9f, 0.8f, 0.4f), 0.3f, 5f);
                        if (e.y.camp.def.side == 2) { Ring(e.a, 0.5f, 7f, new Color(0.5f, 0.85f, 1f), 0.7f); Sfx.Relic(); Sfx.Roar(); shake = Mathf.Max(shake, 0.5f); }
                        if (e.r > 0) Number(e.a + Vector2.up * 1.2f, "BOUNTY +" + Mathf.RoundToInt(e.r), GoldCol, 0.85f);
                        onEvent?.Invoke(e);
                        break;
                    case Ev.Plate:
                        // a plate breaks off an outer tower: stone chips and the gold it paid
                        Burst(e.a + Vector2.up * 0.6f, 14, new Color(0.75f, 0.72f, 0.66f), 0.25f, 4f);
                        Burst(e.a + Vector2.up * 0.6f, 8, GoldCol, 0.2f, 3f);
                        if (e.v > 0) Number(e.a + Vector2.up * 0.5f, "PLATE +" + Mathf.RoundToInt(e.v), GoldCol, 0.6f);
                        if (OnScreen(e.a)) Sfx.Buy();
                        onEvent?.Invoke(e);
                        break;
                    case Ev.Smite:
                        vfx.OnSmite(e.a, e.y != null && e.y.hp <= 0);
                        if (OnScreen(e.a)) Sfx.Smite();
                        break;
                    case Ev.Ward:
                        if (e.u1 == mineTeam || !showFog) { vfx.OnWard(e.a, teamCol[e.u1]); if (OnScreen(e.a)) Sfx.Ward(); }
                        break;
                    case Ev.Ping:
                        // a ward spotted an enemy: a ring where they were seen and a "!" over it, for our team
                        if (e.x != null && (e.u1 == mineTeam || !showFog))
                        {
                            var pc = e.v == MatchSim.PingObjective ? new Color(1f, 0.55f, 0.25f) : e.v == MatchSim.PingGank ? new Color(1f, 0.32f, 0.3f) : new Color(1f, 0.85f, 0.35f);
                            bool warn = e.v != MatchSim.PingSpotted;   // a plain sighting is quiet: ring and minimap only
                            Ring(e.a, 0.3f, warn ? 2.6f : 1.6f, pc, warn ? 0.9f : 0.6f);
                            if (warn) { Ring(e.a, 0.2f, 1.5f, pc, 0.6f); Callout(e.a, "! " + e.x.champ.name, pc, true); }
                            if (warn && e.u1 == mineTeam) Sfx.Ping(true);
                        }
                        onEvent?.Invoke(e);
                        break;
                    case Ev.Sweep:
                        if (e.x != null && (e.x.team == mineTeam || e.x.seen[mineTeam] || !showFog)) { vfx.OnSweep(e.a, e.r, e.v > 0); if (e.v > 0 && OnScreen(e.a)) Sfx.WardBreak(); }
                        break;
                    case Ev.Objective:
                        Ring(e.a, 0.5f, 5f, new Color(0.5f, 0.85f, 1f), 0.8f);
                        onEvent?.Invoke(e);
                        break;
                    case Ev.LevelUp:
                        if (e.x != null && e.x.team == mineTeam) { Ring(e.a, 0.4f, 1.8f, new Color(1f, 0.85f, 0.4f), 0.4f); if (OnScreen(e.a)) Sfx.LevelUp(); }
                        break;
                    case Ev.Dodge:
                        Burst(e.a, 4, new Color(1, 1, 1, 0.5f), 0.12f, 2f);
                        if (OnScreen(e.a)) Sfx.Dodge();
                        break;
                    case Ev.Cone: vfx.OnCone(e); if (OnScreen(e.a)) Sfx.Impact(e.ab); break;
                    case Ev.Beam: vfx.OnBeam(e); if (e.crit || OnScreen(e.a) || OnScreen(e.b)) Sfx.Impact(e.ab); break;
                    case Ev.Chain: vfx.OnChain(e); if (OnScreen(e.b)) Sfx.Impact(e.ab, e.v == 0 ? 0.8f : 0.45f); break;
                    case Ev.Pulse: vfx.OnPulse(e); break;
                    case Ev.Knock:
                        vfx.OnKnock(e);
                        break;
                    case Ev.Status:
                    {
                        vfx.OnStatus(e);
                        if (OnScreen(e.a)) Sfx.Status((StatusFx)e.u1);
                        string word = null; Color wc = Color.white;
                        switch ((StatusFx)e.u1)
                        {
                            case StatusFx.Silence: word = "SILENCED"; wc = new Color(0.8f, 0.8f, 0.85f); break;
                            case StatusFx.Fear: word = "FEARED"; wc = new Color(0.75f, 0.5f, 1f); break;
                            case StatusFx.Charm: word = "CHARMED"; wc = new Color(1f, 0.55f, 0.8f); break;
                            case StatusFx.Root: word = "ROOTED"; wc = new Color(0.55f, 0.9f, 0.45f); break;
                            case StatusFx.Revive: if (e.v == 0) { word = "CHEATED DEATH"; wc = new Color(1f, 0.9f, 0.45f); } break;
                            case StatusFx.Reset: word = "RESET!"; wc = new Color(0.6f, 0.95f, 1f); break;
                        }
                        if (word != null && e.y != null && e.y.IsChamp) Number(e.a + Vector2.up * 0.6f, word, wc, 0.45f);
                        break;
                    }
                    case Ev.Start:
                    case Ev.End:
                        if (e.type == Ev.Start) { Sfx.Horn(); champKills = 0; multiKills.Clear(); }
                        onEvent?.Invoke(e);
                        break;
                }
            }
            sim.events.Clear();
        }

        // ================================================================ DRAW
        // ================================================================ BUSHES / WARDS / FOG
        void BuildBushes()
        {
            var rng = new System.Random(11);
            for (int bi = 0; bi < Vision.Bushes.Count; bi++)
            {
                var b = Vision.Bushes[bi]; float br = Vision.BushSize[bi];
                var bt = new GameObject("bush").transform;
                bt.SetParent(root, false);
                bt.localPosition = W(b);
                var shade = Sprite(U.Soft, new Color(0.05f, 0.12f, 0.05f, 0.55f), 4, bt, "bushShade");
                shade.transform.localScale = new Vector3(br * 2.6f, br * 1.6f, 1);
                int leaves = Mathf.RoundToInt(9f * br * br / (Vision.BushR * Vision.BushR));   // leaves by area: a big bush is a thicket
                for (int i = 0; i < Mathf.Clamp(leaves, 4, 18); i++)
                {
                    float ang = (float)rng.NextDouble() * Mathf.PI * 2f, rr = (float)rng.NextDouble() * br * 0.75f;
                    var leaf = Sprite(U.Circle, Color.Lerp(new Color(0.16f, 0.36f, 0.16f), new Color(0.3f, 0.52f, 0.22f), (float)rng.NextDouble()), 5, bt, "leaf");
                    leaf.transform.localPosition = new Vector3(Mathf.Cos(ang) * rr, Mathf.Sin(ang) * rr * 0.7f, 0);
                    float s = 0.8f + (float)rng.NextDouble() * 0.7f;
                    leaf.transform.localScale = new Vector3(s, s * 0.8f, 1);
                    var hi = Sprite(U.Circle, new Color(0.55f, 0.75f, 0.35f, 0.5f), 5, leaf.transform, "hi");
                    hi.transform.localPosition = new Vector3(-0.12f, 0.12f, 0); hi.transform.localScale = Vector3.one * 0.4f;
                }
            }
        }

        // ---- the river objectives' respawn timers, over the empty pit (2026-11-24): big enough to read with the whole
        // map in view (they grow with the camera's view)
        readonly Dictionary<CampState, TextMesh[]> pitTimers = new Dictionary<CampState, TextMesh[]>();
        void DrawPitTimers()
        {
            if (sim.duel) return;   // 1v1 lab: no drake or Colossus
            foreach (var c in sim.camps)
            {
                if (c.def.side != 2) continue;
                if (!pitTimers.TryGetValue(c, out var tm))
                {
                    tm = new TextMesh[2];
                    for (int k = 0; k < 2; k++) tm[k] = Text("", 0.5f, k == 0 ? new Color(0, 0, 0, 0.8f) : new Color(0.85f, 0.95f, 1f), 3090 + k);
                    pitTimers[c] = tm;
                }
                bool show = !c.up && c.respawnAt > sim.time;
                for (int k = 0; k < 2; k++)
                {
                    if (tm[k].gameObject.activeSelf != show) tm[k].gameObject.SetActive(show);
                    if (!show) continue;
                    int secs = Mathf.CeilToInt(c.respawnAt - sim.time);
                    bool ancient = c.def.kind == CampKind.Drake && (sim.AncientNext || c.respawnAt >= MatchSim.AncientLate);
                    string name = ancient ? "ANCIENT" : c.def.kind == CampKind.Drake ? "DRAKE" : "COLOSSUS";
                    string txt = name + "\n" + (secs / 60) + ":" + (secs % 60).ToString("00");
                    if (tm[k].text != txt) tm[k].text = txt;
                    if (k == 1) tm[k].color = secs <= 30 ? new Color(1f, 0.8f, 0.3f) : new Color(0.85f, 0.95f, 1f);
                    float sc = Mathf.Clamp(Size / ViewSize, 1f, 4.2f) * 1.9f;
                    tm[k].characterSize = 0.5f * TextScale * sc;
                    tm[k].transform.localPosition = W(c.def.pos) + new Vector3(k == 0 ? 0.05f * sc : 0f, k == 0 ? -0.05f * sc : 0f, -0.4f);
                }
            }
        }

        void DrawWards()
        {
            foreach (var w in sim.wards)
            {
                bool visible = !showFog || w.team == mineTeam;
                if (!visible)
                    foreach (var c in sim.teams[mineTeam]) if (c.alive && (c.pos - w.pos).sqrMagnitude < 9f) { visible = true; break; }
                if (!wardViews.TryGetValue(w, out var wv))
                {
                    if (w.dead) continue;
                    wv = new WardV { t = new GameObject("ward").transform };
                    wv.t.SetParent(root, false);
                    var tc = teamCol[w.team];
                    wv.range = Sprite(U.Circle, new Color(tc.r, tc.g, tc.b, 0.05f), 7, wv.t, "wardSight");
                    wv.range.transform.localScale = Vector3.one * Vision.WardSight * 2f;
                    var sh = Sprite(U.Soft, new Color(0, 0, 0, 0.45f), 9, wv.t, "sh"); sh.transform.localScale = new Vector3(0.6f, 0.22f, 1);
                    var stick = Sprite(U.Square, new Color(0.25f, 0.2f, 0.16f), 10, wv.t, "stick");
                    stick.transform.localScale = new Vector3(0.09f, 0.5f, 1); stick.transform.localPosition = new Vector3(0, 0.25f, 0);
                    wv.glow = Sprite(U.Soft, new Color(tc.r, tc.g, tc.b, 0.6f), 11, wv.t, "glow");
                    if (addMat != null) wv.glow.sharedMaterial = addMat;
                    wv.glow.transform.localPosition = new Vector3(0, 0.55f, 0); wv.glow.transform.localScale = Vector3.one * 0.9f;
                    wv.orb = Sprite(U.Circle, Color.Lerp(tc, Color.white, 0.35f), 12, wv.t, "orb");
                    wv.orb.transform.localPosition = new Vector3(0, 0.55f, 0); wv.orb.transform.localScale = Vector3.one * 0.26f;
                    wv.t.localPosition = W(w.pos, -w.pos.y * 0.001f);
                    wardViews[w] = wv;
                }
                if (wv.t.gameObject.activeSelf != visible) wv.t.gameObject.SetActive(visible);
                float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 3f + w.pos.x);
                wv.glow.transform.localScale = Vector3.one * 0.9f * pulse;
                // fades in its last 10 seconds
                float left = w.expire - sim.time;
                var oc = wv.orb.color; oc.a = Mathf.Clamp01(left / 10f) * 0.8f + 0.2f; wv.orb.color = oc;
            }
            wardGone.Clear();
            foreach (var kv in wardViews) if (kv.Key.dead || !sim.wards.Contains(kv.Key)) wardGone.Add(kv.Key);
            foreach (var w in wardGone) { Destroy(wardViews[w].t.gameObject); wardViews.Remove(w); }
        }

        /// <summary>Darkens everything our team can't see (champions, minions, towers, wards, fountain).</summary>
        void UpdateFog()
        {
            if (fogTex == null) return;
            fogSr.enabled = showFog;
            if (!showFog) return;
            var eyes = fogEyes;
            eyes.Clear();
            eyes.Add((Map.Fountain(mineTeam), Vision.FountainSight));
            foreach (var c in sim.teams[mineTeam]) if (c.alive) eyes.Add((c.pos, Vision.ChampSight));
            foreach (var m in sim.minions) if (m.alive && m.team == mineTeam) eyes.Add((m.pos, Vision.MinionSight));
            foreach (var st in sim.structures) if (st.alive && st.team == mineTeam) eyes.Add((st.pos, Vision.TowerSight));
            foreach (var w in sim.wards) if (!w.dead && w.team == mineTeam) eyes.Add((w.pos, Vision.WardSight));
            float cell = Map.Half * 2f / FogN;
            for (int j = 0; j < FogN; j++)
                for (int i = 0; i < FogN; i++)
                {
                    // texture pixel -> world -> sim position
                    var world = new Vector2(-Map.Half + (i + 0.5f) * cell, -Map.Half + (j + 0.5f) * cell);
                    var sp = FromWorld(world);
                    float lit = 0;
                    foreach (var e in eyes)
                    {
                        float d2 = (e.p - sp).sqrMagnitude;
                        if (d2 < e.r * e.r) { lit = 1; break; }
                        float rr = e.r + 1.2f;
                        if (d2 < rr * rr) lit = Mathf.Max(lit, 1f - (Mathf.Sqrt(d2) - e.r) / 1.2f);
                    }
                    fogPx[j * FogN + i] = new Color32(8, 12, 26, (byte)(150 * (1f - lit)));
                }
            fogTex.SetPixels32(fogPx);
            fogTex.Apply(false);
        }

        void DrawUnits(float a, float dt)
        {
            foreach (var v in views.Values)
            {
                var u = v.u;
                if (v.label != null && u.camp != null && u.camp.def.kind == CampKind.Drake)
                {
                    string want = u.camp.elder ? "ANCIENT DRAKE" : "DRAKE";
                    if (v.label.text != want) v.label.text = want;
                }
                bool show = u.alive || u.IsStructure || (v.rig != null && !v.rig.DeathDone) || (v.beast != null && !v.beast.DeathDone);
                if (v.t.gameObject.activeSelf != show) v.t.gameObject.SetActive(show);
                if (!show) continue;
                if (u.IsStructure && !u.alive)
                {
                    if (!v.dead)
                    {
                        v.dead = true;
                        v.baseSr.sprite = v.rubble;
                        v.crystal.gameObject.SetActive(false);
                        v.hp.enabled = v.hpBg.enabled = false;
                    }
                    v.t.localPosition = W(u.pos);
                    if (v.group != null) v.group.sortingOrder = 1000 - Mathf.RoundToInt(v.t.localPosition.y * 10f);
                    continue;
                }
                // fog: enemy champions and minions we can't see are hidden (structures always show)
                if (showFog && u.team < 2 && u.team != mineTeam && u.alive && !u.seen[mineTeam])
                {
                    if (v.t.gameObject.activeSelf) v.t.gameObject.SetActive(false);
                    continue;
                }
                if (!v.t.gameObject.activeSelf) v.t.gameObject.SetActive(true);
                Vector2 p = Vector2.Lerp(v.prev, v.cur, a);
                v.t.localPosition = W(p, -p.y * 0.001f);
                if (v.group != null) v.group.sortingOrder = 1000 - Mathf.RoundToInt(v.t.localPosition.y * 10f);
                float pct = Mathf.Clamp01(u.HpPct);
                bool bar = (u.IsChamp && u.alive) || (!u.IsChamp && pct < 0.999f);
                if (!u.alive)
                {
                    v.hp.enabled = v.hpBg.enabled = false;
                    if (v.shield != null) v.shield.enabled = false;
                    if (v.tag != null) v.tag.text = "";
                    if (v.intent != null) { v.intent.text = ""; v.lastIntent = ""; }
                    if (v.foot != null) v.foot.enabled = false;
                    if (v.ring != null) v.ring.enabled = false;
                    if (v.aura != null && u.IsChamp) v.aura.enabled = false;
                    if (v.bubble != null) v.bubble.enabled = false;
                    if (v.buffGlow != null) v.buffGlow.enabled = false;
                    v.rig?.Animate(u, dt, 1f, 0);
                    v.beast?.Animate(u, dt, 1f, 0);
                    continue;
                }
                if (v.foot != null) v.foot.enabled = true;
                if (u.IsChamp) v.ring.enabled = true;
                v.hp.enabled = v.hpBg.enabled = bar;
                if (bar)
                {
                    float w = v.barW * pct;
                    v.hp.transform.localPosition = new Vector3(-v.barW * 0.5f + w * 0.5f, v.barY, 0);
                    v.hp.transform.localScale = new Vector3(w, u.IsChamp ? 0.12f : 0.1f, 1);
                }
                v.hitFlash = Mathf.Max(0, v.hitFlash - dt);
                if (u.IsStructure) { AnimateStructure(v, dt); continue; }
                ColossusGlow(v);
                if (!u.IsChamp)
                {
                    float fx2 = W(u.facing).x;
                    v.rig?.Animate(u, dt, fx2, v.hitFlash);
                    v.beast?.Animate(u, dt, fx2, v.hitFlash);
                    continue;
                }
                ChampStatus(v, dt);

                float sw = Mathf.Clamp01(u.shield / u.maxHp) * v.barW;
                v.shield.enabled = sw > 0.01f;
                v.shield.transform.localPosition = new Vector3(-v.barW * 0.5f + sw * 0.5f, v.barY + 0.09f, 0);
                v.shield.transform.localScale = new Vector3(sw, 0.06f, 1);
                Vector3 f = W(u.facing);
                v.rig.Animate(u, dt, f.x, v.hitFlash);
                bool cc = u.stun > 0 || u.tauntBy != null;
                v.stun.color = new Color(1f, 0.9f, 0.3f, cc ? 0.9f : 0);
                if (cc) v.stun.transform.localRotation = Quaternion.Euler(0, 0, Time.time * 400f);
                var tc = teamCol[u.team];
                float pulse = u.recallT > 0 ? 0.5f + 0.5f * Mathf.Sin(Time.time * 10f) : 0;
                v.foot.color = Color.Lerp(new Color(tc.r, tc.g, tc.b, 0.95f), new Color(0.6f, 0.85f, 1f, 1f), pulse);
                v.tag.text = u.player.name + " " + u.level;
                if (v.intent != null && showIntent)
                {
                    string it = u.brain.Intent(out Color ic);
                    if (it != v.lastIntent) { v.intent.text = it; v.lastIntent = it; }
                    v.intent.color = ic;
                }
                else if (v.intent != null && v.intent.text != "") v.intent.text = "";
            }
        }

        /// <summary>
        /// The Colossus buff, impossible to miss (2026-11-25, user: "make it obvious we took the golem buff, make the
        /// team glow and minions that are buffed glow till it ends"): a pulsing stone-gold glow under every champion of
        /// the team while the buff runs (it pulses faster in its last 10 s), and under every minion that spawned with it
        /// (their 1.5x stays as long as they live).
        /// </summary>
        public static Color ColossusCol = new Color(1f, 0.72f, 0.28f);
        void ColossusGlow(View v)
        {
            var u = v.u;
            bool on = u.IsChamp ? u.team < 2 && sim.colossusT[u.team] > 0 : u.kind == Kind.Minion && u.colossusBuffed;
            if (!on)
            {
                if (v.buffGlow != null) { v.buffGlow.enabled = false; v.buffRing.enabled = false; v.buffCore.enabled = false; }
                return;
            }
            if (v.buffGlow == null)
            {
                // a wide halo, a bright core on the body and a gold ring at the feet (sorted above the body's shadow)
                v.buffGlow = Sprite(U.Soft, ColossusCol, 2, v.t, "colossusGlow");
                v.buffCore = Sprite(U.Soft, ColossusCol, 3, v.t, "colossusCore");
                v.buffRing = Sprite(U.Ring, ColossusCol, 1, v.t, "colossusRing");
                if (addMat != null) { v.buffGlow.sharedMaterial = addMat; v.buffCore.sharedMaterial = addMat; }
                float h = u.IsChamp ? 0.6f : 0.3f;
                v.buffGlow.transform.localPosition = new Vector3(0, h, 0.01f);
                v.buffCore.transform.localPosition = new Vector3(0, h, 0.01f);
                v.buffRing.transform.localPosition = new Vector3(0, 0.02f, 0.01f);
            }
            v.buffGlow.enabled = v.buffRing.enabled = v.buffCore.enabled = true;
            float left = u.IsChamp ? sim.colossusT[u.team] : 99f;
            float speed = left < 10f ? 10f : 3.5f;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * speed + u.id);
            float k = u.IsChamp ? 1f : 0.55f;
            float size = (3.4f + 0.8f * pulse) * k;
            v.buffGlow.transform.localScale = new Vector3(size, size * 0.9f, 1);
            v.buffGlow.color = new Color(ColossusCol.r, ColossusCol.g, ColossusCol.b, 0.7f + 0.3f * pulse);
            v.buffCore.transform.localScale = Vector3.one * (1.4f * k);
            v.buffCore.color = new Color(1f, 0.9f, 0.55f, 0.45f + 0.35f * pulse);
            float rs = (1.7f + 0.25f * pulse) * k;
            v.buffRing.transform.localScale = new Vector3(rs, rs * 0.45f, 1);
            v.buffRing.color = new Color(ColossusCol.r, ColossusCol.g, ColossusCol.b, 0.75f + 0.25f * pulse);
        }

        void DrawShots()
        {
            var dead = new List<Projectile>();
            foreach (var kv in shotViews) if (kv.Key.dead) dead.Add(kv.Key);
            foreach (var d in dead) { Release(shotViews[d].sr); shotViews.Remove(d); }
            foreach (var s in sim.shots)
            {
                if (!shotViews.TryGetValue(s, out var sv))
                {
                    var sp = vfx.ProjLook(s, out var col, out var size, out var add);
                    var sr = Get(sp, col, 2950);
                    if (add && addMat != null) sr.sharedMaterial = addMat;
                    sr.transform.localScale = Vector3.one * size;
                    float h0 = s.owner.IsStructure ? (s.owner.kind == Kind.Core ? 2.1f : 2.35f) : s.owner.kind == Kind.Minion ? 0.55f : 0.85f;
                    Vector2 tgt = s.homing != null ? s.homing.pos : s.pos + s.dir * s.left;
                    sv = new ShotV { sr = sr, h0 = h0, d0 = Mathf.Max(0.5f, (tgt - s.pos).magnitude) };
                    shotViews[s] = sv;
                    if (s.owner.IsChamp) vfx.Muzzle(W(s.pos) + Vector3.up * h0, col, s.ab != null ? 1.4f : 0.8f);
                    if (s.owner.IsStructure && views.TryGetValue(s.owner, out var tv)) tv.crystalFlash = 0.35f;
                    if (s.ab == null && s.owner.IsChamp && OnScreen(s.pos)) Sfx.Shot(Vfx.Basic(s.owner.champ).proj);
                }
                // shots fly from where they were fired toward chest height
                float h = 0.85f;
                if (s.homing != null)
                {
                    float left = (s.homing.pos - s.pos).magnitude;
                    h = Mathf.Lerp(s.homing.IsChamp ? 0.85f : 0.5f, sv.h0, Mathf.Clamp01(left / sv.d0));
                }
                var wp = W(s.pos) + Vector3.up * h;
                sv.sr.transform.localPosition = wp;
                Vector2 dir = s.homing != null ? (s.homing.pos - s.pos).normalized : s.dir;
                Vector3 wd = W(dir);
                sv.sr.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(wd.y, wd.x) * Mathf.Rad2Deg);
                if (s.owner.IsChamp || s.owner.IsStructure) vfx.Trail(s, wp, sv.sr.color);
                if (s.hook && s.owner.alive) vfx.HookChain(W(s.owner.pos) + Vector3.up * 0.85f, wp);
            }
        }

        void DrawZones()
        {
            var dead = new List<ZoneFx>();
            foreach (var kv in zoneViews) if (kv.Key.dead) dead.Add(kv.Key);
            foreach (var d in dead) { foreach (var sr in zoneViews[d]) Release(sr); zoneViews.Remove(d); }
            foreach (var z in sim.zones)
            {
                if (!zoneViews.TryGetValue(z, out var arr))
                {
                    var c = z.owner.champ.color;
                    arr = new[] { Get(U.Circle, new Color(c.r, c.g, c.b, 0.15f), 10), Get(U.Ring, new Color(c.r, c.g, c.b, 0.9f), 11), Get(U.Circle, new Color(1f, 0.4f, 0.3f, 0.3f), 12) };
                    zoneViews[z] = arr;
                }
                float k = 1f - Mathf.Clamp01(z.timer / Mathf.Max(0.01f, z.delay));
                foreach (var sr in arr) sr.transform.localPosition = W(z.pos);
                arr[0].transform.localScale = Vector3.one * z.radius * 2f;
                arr[1].transform.localScale = Vector3.one * z.radius * 2f;
                arr[2].transform.localScale = Vector3.one * z.radius * 2f * k;
            }
        }

        // ================================================================ STRUCTURES / STATUS
        void AnimateStructure(View v, float dt)
        {
            var u = v.u;
            if (u.lastAttackTime != v.lastAtk) { v.lastAtk = u.lastAttackTime; v.crystalFlash = 0.35f; }
            v.crystalFlash = Mathf.Max(0, v.crystalFlash - dt);
            float t = Time.time + u.id;
            bool core = u.kind == Kind.Core;
            v.crystal.localPosition = new Vector3(0, (core ? 2.1f : 2.35f) + Mathf.Sin(t * 1.6f) * (core ? 0.12f : 0.06f), 0);
            v.crystal.localScale = Vector3.one * (1f + v.crystalFlash * 0.5f);
            if (core) v.crystalSr.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 0.7f) * 6f);
            float pulse = 0.4f + 0.15f * Mathf.Sin(t * 2.2f) + v.crystalFlash * 1.6f;
            v.aura.color = new Color(v.auraCol.r, v.auraCol.g, v.auraCol.b, Mathf.Clamp01(pulse));
            bool shielded = sim.Invulnerable(u);
            v.crystalSr.color = shielded ? new Color(0.75f, 0.75f, 0.8f) : Color.white;
            v.baseSr.color = v.hitFlash > 0 ? Color.Lerp(Color.white, new Color(1f, 0.6f, 0.6f), v.hitFlash / 0.12f) : Color.white;
            // plates: ticks on the health bar where each remaining plate breaks
            if (u.kind == Kind.Tower && u.tier == 0)
            {
                int on = sim.PlatesOn(u);
                if (v.plateTicks == null && on > 0)
                {
                    v.plateTicks = new SpriteRenderer[MatchSim.PlateCount];
                    for (int k = 0; k < v.plateTicks.Length; k++)
                    {
                        var tk = Sprite(U.Square, GoldCol, 53, v.t, "plate");
                        tk.transform.localPosition = new Vector3(-v.barW / 2f + v.barW * (k + 1) / (MatchSim.PlateCount + 1f), v.barY, -0.01f);
                        tk.transform.localScale = new Vector3(0.07f, 0.26f, 1);
                        v.plateTicks[k] = tk;
                    }
                }
                if (v.plateTicks != null) for (int k = 0; k < v.plateTicks.Length; k++) v.plateTicks[k].enabled = u.alive && k < on;
            }
        }

        /// <summary>Shield bubble, buff aura, jungle-buff orbs, CC ring, rig pose for a champion.</summary>
        void ChampStatus(View v, float dt)
        {
            var u = v.u;
            if (v.bubble == null)
            {
                v.bubble = Sprite(U.Circle, new Color(0.7f, 0.85f, 1f, 0), 30, v.t, "bubble");
                v.bubble.transform.localPosition = new Vector3(0, 0.9f, 0);
                v.aura = Sprite(U.Soft, new Color(1, 1, 1, 0), -3, v.t, "aura");
                v.aura.transform.localPosition = new Vector3(0, 0.9f, 0);
                v.orbitA = Sprite(U.Soft, new Color(0.5f, 1f, 0.5f, 0), 31, v.t, "grove");
                v.orbitB = Sprite(U.Soft, new Color(1f, 0.55f, 0.2f, 0), 31, v.t, "ember");
                if (addMat != null) { v.bubble.sharedMaterial = addMat; v.aura.sharedMaterial = addMat; v.orbitA.sharedMaterial = addMat; v.orbitB.sharedMaterial = addMat; }
                var buffAb = u.champ.skill.kind == AbKind.Buff || u.champ.skill.kind == AbKind.Haste ? u.champ.skill
                           : u.champ.skill2.kind == AbKind.Buff || u.champ.skill2.kind == AbKind.Haste ? u.champ.skill2 : u.champ.ult;
                v.auraCol = Vfx.Main(Vfx.Of(buffAb).e);
            }
            float t = Time.time;
            v.bubble.enabled = v.aura.enabled = true;
            float sh = Mathf.Clamp01(u.shield / Mathf.Max(1f, u.maxHp) * 3f);
            v.bubble.color = new Color(0.7f, 0.88f, 1f, sh * (0.28f + 0.08f * Mathf.Sin(t * 6f)));
            v.bubble.transform.localScale = Vector3.one * (2.3f + 0.08f * Mathf.Sin(t * 4f));
            float aura = (u.buffT > 0 ? 0.55f : 0) + (u.hasteT > 0 ? 0.35f : 0) + (u.recallT > 0 ? 0.5f : 0);
            Color ac = u.recallT > 0 ? new Color(0.6f, 0.85f, 1f) : u.hasteT > 0 && u.buffT <= 0 ? new Color(0.7f, 1f, 1f) : v.auraCol;
            v.aura.color = new Color(ac.r, ac.g, ac.b, aura * (0.75f + 0.25f * Mathf.Sin(t * 8f)));
            v.aura.transform.localScale = new Vector3(2.4f, 3f, 1) * (1f + 0.05f * Mathf.Sin(t * 5f));
            float oa = t * 3f;
            v.orbitA.color = new Color(0.5f, 1f, 0.5f, u.groveT > 0 ? 0.9f : 0);
            v.orbitA.transform.localPosition = new Vector3(Mathf.Cos(oa) * 0.7f, 0.9f + Mathf.Sin(oa) * 0.25f, 0);
            v.orbitA.transform.localScale = Vector3.one * 0.35f;
            v.orbitB.color = new Color(1f, 0.55f, 0.2f, u.emberT > 0 ? 0.9f : 0);
            v.orbitB.transform.localPosition = new Vector3(Mathf.Cos(oa + Mathf.PI) * 0.7f, 0.9f + Mathf.Sin(oa + Mathf.PI) * 0.25f, 0);
            v.orbitB.transform.localScale = Vector3.one * 0.35f;

            // ability effects on this champion: one icon over the head (the strongest), a ring at the feet
            if (v.statusIcon == null)
            {
                v.statusIcon = Sprite(U.Circle, new Color(1, 1, 1, 0), 32, v.t, "status");
                v.statusIcon.transform.localPosition = new Vector3(0, 2.05f, 0);
                v.statusRing = Sprite(U.Ring, new Color(1, 1, 1, 0), 2, v.t, "statusRing");
                v.statusRing.transform.localPosition = new Vector3(0, 0.05f, 0);
                if (addMat != null) v.statusRing.sharedMaterial = addMat;
            }
            Color ic = new Color(0, 0, 0, 0); float isz = 0.32f;
            if (u.silenceT > 0) ic = new Color(0.75f, 0.75f, 0.8f, 0.95f);
            else if (u.fearT > 0) ic = new Color(0.65f, 0.4f, 1f, 0.95f);
            else if (u.charmT > 0) ic = new Color(1f, 0.5f, 0.75f, 0.95f);
            else if (u.markT > 0) { ic = new Color(1f, 0.3f, 0.35f, 0.9f); isz = 0.26f + 0.04f * Mathf.Sin(t * 10f); }
            v.statusIcon.color = ic;
            v.statusIcon.transform.localScale = Vector3.one * isz;
            Color rc = new Color(0, 0, 0, 0); float rs = 1.4f;
            if (u.stasisT > 0) { rc = new Color(1f, 0.85f, 0.4f, 0.9f); rs = 2.3f + 0.1f * Mathf.Sin(t * 12f); }
            else if (u.rootT > 0) rc = new Color(0.45f, 0.85f, 0.35f, 0.9f);
            else if (u.reviveT > 0) { rc = new Color(1f, 0.9f, 0.5f, 0.5f + 0.3f * Mathf.Sin(t * 5f)); rs = 1.7f; }
            else if (u.vulnT > 0 || u.shredT > 0) rc = new Color(1f, 0.4f, 0.3f, 0.55f);
            v.statusRing.color = rc;
            v.statusRing.transform.localScale = new Vector3(rs, rs * 0.5f, 1);
            if (u.stasisT > 0) { v.bubble.color = new Color(1f, 0.85f, 0.4f, 0.45f); v.bubble.transform.localScale = Vector3.one * 2.6f; }
            if (u.burnT > 0) vfx.Embers(u.pos);
        }

        // ================================================================ FX
        SpriteRenderer Get(Sprite sp, Color c, int order)
        {
            SpriteRenderer sr = spritePool.Count > 0 ? spritePool.Pop() : Sprite(sp, c, order, null, "fx");
            sr.gameObject.SetActive(true);
            sr.sprite = sp; sr.color = c; sr.sortingOrder = order;
            if (defMat != null) sr.sharedMaterial = defMat;
            sr.transform.localRotation = Quaternion.identity;
            sr.transform.localScale = Vector3.one;
            return sr;
        }

        void Release(SpriteRenderer sr) { sr.gameObject.SetActive(false); spritePool.Push(sr); }

        bool OnScreen(Vector2 p)
        {
            Vector3 w = W(p);
            Vector3 c = cam != null ? cam.transform.position : Vector3.zero;
            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            return Mathf.Abs(w.x - c.x) < Size * aspect + 3f && Mathf.Abs(w.y - c.y) < Size + 3f;
        }

        void Burst(Vector2 at, int n, Color c, float size, float spd, float lift = 0)
        {
            if (parts.Count > 300 || !OnScreen(at)) return;
            for (int i = 0; i < n; i++)
            {
                var sr = Get(U.Soft, c, 3060);
                sr.transform.localPosition = W(at);
                var v = Random.insideUnitCircle * spd;
                v.y -= lift;
                float life = Random.Range(0.25f, 0.55f);
                parts.Add(new Part { sr = sr, v = v, life = life, max = life, size = size * Random.Range(0.7f, 1.4f), c = c });
            }
        }

        void Ring(Vector2 at, float from, float to, Color c, float life)
        {
            if (!OnScreen(at)) return;
            var sr = Get(U.Ring, c, 3055);
            sr.transform.localPosition = W(at);
            parts.Add(new Part { sr = sr, life = life, max = life, size = from, grow = (to - from) / life, c = c, ring = true });
        }

        void Fill(Vector2 at, float size, Color c, float life)
        {
            if (!OnScreen(at)) return;
            var sr = Get(U.Circle, c, 9);
            sr.transform.localPosition = W(at);
            parts.Add(new Part { sr = sr, life = life, max = life, size = size, grow = 0, c = c });
        }

        void Trail(Vector2 a, Vector2 b, Color c)
        {
            if (!OnScreen(a)) return;
            int n = 8;
            for (int i = 0; i < n; i++)
            {
                var sr = Get(U.Soft, new Color(c.r, c.g, c.b, 0.6f), 28);
                sr.transform.localPosition = W(Vector2.Lerp(a, b, i / (float)n));
                float life = 0.2f + i * 0.02f;
                parts.Add(new Part { sr = sr, life = life, max = life, size = 0.8f, c = sr.color });
            }
        }

        void TickParts(float dt)
        {
            for (int i = parts.Count - 1; i >= 0; i--)
            {
                var p = parts[i];
                p.life -= dt;
                if (p.life <= 0) { Release(p.sr); parts.RemoveAt(i); continue; }
                float k = p.life / p.max;
                p.size += p.grow * dt;
                p.sr.transform.localPosition += new Vector3(p.v.x, p.v.y, 0) * dt;
                p.v *= 1f - dt * 4f;
                p.sr.transform.localScale = Vector3.one * p.size * (p.ring ? 1f : (0.5f + 0.5f * k));
                p.sr.color = new Color(p.c.r, p.c.g, p.c.b, p.c.a * k);
                parts[i] = p;
            }
        }

        static readonly Color GoldCol = new Color(1f, 0.82f, 0.3f);

        void Number(Vector2 at, string s, Color c, float size)
        {
            if (floats.Count > 40 || !OnScreen(at)) return;
            TextMesh tm = textPool.Count > 0 ? textPool.Pop() : Text("", 1, Color.white, 3100);
            tm.gameObject.SetActive(true);
            tm.text = s; tm.color = c; tm.characterSize = size * TextScale; tm.GetComponent<MeshRenderer>().sortingOrder = 3100;
            tm.transform.localPosition = W(at) + new Vector3(Random.Range(-0.3f, 0.3f), 1.9f, -0.5f);
            floats.Add(new Float { tm = tm, life = 0.8f, v = new Vector3(Random.Range(-0.4f, 0.4f), 1.6f, 0) });
        }

        /// <summary>Ability names over the caster: 0 off, 1 ultimates (default), 2 every ability. Settings > ABILITY NAMES.</summary>
        public static int AbilityNames
        {
            get => PlayerPrefs.GetInt("abNames", 1);
            set => PlayerPrefs.SetInt("abNames", value);
        }

        /// <summary>The name of an ability over its caster, with a dark copy behind it so it reads on any ground.</summary>
        void Callout(Vector2 at, string s, Color c, bool big)
        {
            if (floats.Count > 40 || !OnScreen(at)) return;
            float size = big ? 0.62f : 0.42f, life = big ? 1.5f : 1.0f;
            for (int k = 0; k < 2; k++)
            {
                TextMesh tm = textPool.Count > 0 ? textPool.Pop() : Text("", 1, Color.white, 3100);
                tm.gameObject.SetActive(true);
                tm.text = big ? s.ToUpper() : s;
                tm.color = k == 0 ? new Color(0, 0, 0, 0.75f) : c;
                tm.characterSize = size * TextScale;
                tm.GetComponent<MeshRenderer>().sortingOrder = k == 0 ? 3099 : 3100;
                tm.transform.localPosition = W(at) + new Vector3(k == 0 ? 0.06f : 0f, 2.7f - (k == 0 ? 0.06f : 0f), -0.5f);
                floats.Add(new Float { tm = tm, life = life, v = new Vector3(0, 0.55f, 0) });
            }
        }

        void TickFloats(float dt)
        {
            for (int i = floats.Count - 1; i >= 0; i--)
            {
                var f = floats[i];
                f.life -= dt;
                if (f.life <= 0) { f.tm.gameObject.SetActive(false); textPool.Push(f.tm); floats.RemoveAt(i); continue; }
                f.tm.transform.localPosition += f.v * dt;
                f.v *= 1f - dt * 2.5f;
                var c = f.tm.color; c.a = Mathf.Clamp01(f.life / 0.35f); f.tm.color = c;
                floats[i] = f;
            }
        }
    }
}
