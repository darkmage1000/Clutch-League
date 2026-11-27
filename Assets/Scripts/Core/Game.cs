using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ClutchLeague
{
    /// <summary>A best-of series being played by the user.</summary>
    public class Series
    {
        public Fixture f;
        public int wins0, wins1;     // games won by f.a / f.b
        public int game = 1;
        public int firstPickTeam;    // team index that gets first pick in the NEXT draft
        public int blue;             // team on draft side 0 for the game being played
        public DraftState draft;
        public GamePlan myPlan;      // your game plan for the game being played (GAME PLAN screen); null = not set yet
        public MatchSim sim;
        public MatchSim counted, continued;   // the game already added to the series score / already moved on from (no double counting)
        public List<int[]> playedA = new List<int[]>(), playedB = new List<int[]>();   // lineups f.a / f.b played in each game (fearless)
        public int Need => League.BestOf(f) / 2 + 1;
        public bool Done => wins0 >= Need || wins1 >= Need;
        public int TeamOnSide(int side) => side == 0 ? blue : (blue == f.a ? f.b : f.a);
        public int MySide => TeamOnSide(0) == League.S.myTeam ? 0 : 1;
        public int Opponent => f.a == League.S.myTeam ? f.b : f.a;
        public int MyWins => f.a == League.S.myTeam ? wins0 : wins1;
        public int TheirWins => f.a == League.S.myTeam ? wins1 : wins0;
    }

    /// <summary>
    /// Bootstrap and game flow. Builds the camera, canvas and audio in code, so any scene works: press Play.
    /// </summary>
    public partial class Game : MonoBehaviour
    {
        public static Game I;

        Canvas canvas;
        CanvasScaler scaler;
        RectTransform safe;       // inside the phone's safe area
        RectTransform screen;     // current screen's content
        RectTransform popup;      // modal layer
        MatchView view;
        Series series;
        Rect lastSafe;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I == null) new GameObject("Game").AddComponent<Game>();
        }

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.orientation = ScreenOrientation.AutoRotation;
            Screen.autorotateToPortrait = Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = Screen.autorotateToLandscapeRight = true;
            U.Init();
            Sfx.Init(gameObject);
            ChampArt.WarmAll();     // paint every champion once (portraits for the menus, parts for the match)
            SetupCamera();
            SetupCanvas();
            view = gameObject.AddComponent<MatchView>();
            ShowTitle();
        }

        void SetupCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 9;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = U.Bg;
            cam.transform.position = new Vector3(0, 0, -10);
            DontDestroyOnLoad(cam.gameObject);
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) l.enabled = false;
        }

        void SetupCanvas()
        {
            var go = new GameObject("UI", typeof(RectTransform));
            DontDestroyOnLoad(go);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            FitScaler();
            go.AddComponent<GraphicRaycaster>();
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                DontDestroyOnLoad(es);
            }
            safe = U.Rect(go.transform, "Safe");
            safe.Fill();
            screen = U.Rect(safe, "Screen");
            screen.Fill();
            popup = U.Rect(safe, "Popup");
            popup.Fill();
            ApplySafeArea();
        }

        /// <summary>Layouts are built for 1080 tall: wide phones get extra width, narrow screens (4:3 tablets) shrink to fit the width.</summary>
        void FitScaler()
        {
            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            scaler.matchWidthOrHeight = aspect >= 16f / 9f ? 1f : 0f;
        }

        void ApplySafeArea()
        {
            var r = Screen.safeArea;
            lastSafe = r;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            safe.anchorMin = new Vector2(r.xMin / Screen.width, r.yMin / Screen.height);
            safe.anchorMax = new Vector2(r.xMax / Screen.width, r.yMax / Screen.height);
            safe.offsetMin = safe.offsetMax = Vector2.zero;
        }

        int lastW, lastH;

        void Update()
        {
            if (Screen.safeArea != lastSafe) ApplySafeArea();
            if (Screen.width != lastW || Screen.height != lastH)
            {
                lastW = Screen.width; lastH = Screen.height;
                FitScaler();
                if (view.sim != null) view.FitCamera();
            }
            TickMatchHud();
            TickLab();
            TickDraft();
            TickRound();
            if (Input.GetKeyDown(KeyCode.Escape)) OnBack();
        }

        void OnBack()
        {
            if (popup.childCount > 0) { U.Clear(popup); return; }
        }

        void Clear()
        {
            U.Clear(screen);
            U.Clear(popup);
            hud = null;
            draftUi = null;
            labHp = null;
        }

        // ================================================================ POPUPS
        public void Toast(string title, string body, string button = "OK", System.Action then = null)
        {
            Sfx.Toast();
            U.Clear(popup);
            var dim = U.Box(popup, new Color(0, 0, 0, 0.7f), U.Square, "Dim");
            dim.rectTransform.Fill();
            dim.raycastTarget = true;
            var box = U.Box(popup, U.Panel2);
            box.rectTransform.At(0.5f, 0.5f, 0, 0, 1100, 640);
            var t = U.Label(box.transform, title, 54, U.Accent, TextAnchor.UpperCenter, FontStyle.Bold);
            t.rectTransform.Fill(40, 40, 40, 36);
            var b = U.Label(box.transform, body, 32, U.Text, TextAnchor.UpperCenter);
            b.rectTransform.Fill(60, 150, 60, 130);
            var btn = U.Button(box.transform, button, () => { U.Clear(popup); then?.Invoke(); }, U.Accent, 34, U.Bg);
            ((RectTransform)btn.transform).At(0.5f, 0, 0, 40, 360, 96, 0.5f, 0);
        }

        /// <summary>A question with two answers (the first is the safe one).</summary>
        public void Ask(string title, string body, string yes, System.Action onYes, string no, System.Action onNo)
        {
            U.Clear(popup);
            var dim = U.Box(popup, new Color(0, 0, 0, 0.7f), U.Square, "Dim");
            dim.rectTransform.Fill();
            dim.raycastTarget = true;
            var box = U.Box(popup, U.Panel2);
            box.rectTransform.At(0.5f, 0.5f, 0, 0, 1100, 560);
            var t = U.Label(box.transform, title, 50, U.Accent, TextAnchor.UpperCenter, FontStyle.Bold);
            t.rectTransform.Fill(40, 40, 40, 36);
            var b = U.Label(box.transform, body, 30, U.Text, TextAnchor.UpperCenter);
            b.rectTransform.Fill(60, 150, 60, 120);
            var y = U.Button(box.transform, yes, () => { U.Clear(popup); onYes?.Invoke(); }, U.Accent, 30, U.Bg);
            ((RectTransform)y.transform).At(0.5f, 0, -230, 40, 420, 96, 0.5f, 0);
            var n = U.Button(box.transform, no, () => { U.Clear(popup); onNo?.Invoke(); }, U.Btn, 30);
            ((RectTransform)n.transform).At(0.5f, 0, 230, 40, 420, 96, 0.5f, 0);
        }

        // ================================================================ SERIES FLOW
        public void PlayMyMatch()
        {
            var f = League.MyFixture();
            if (f == null) { FinishRound(); return; }
            series = new Series { f = f };
            series.firstPickTeam = f.a;     // home team picks first in game 1
            foreach (var t in new[] { f.a, f.b }) if (t != League.S.myTeam) League.AiSetLineup(t);
            StartDraft();
        }

        public void QuickSimMyMatch()
        {
            var f = League.MyFixture();
            if (f == null) { FinishRound(); return; }
            quickFixture = f;
            FinishRound(null, true);
        }

        Fixture quickFixture;
        /// <summary>One game of your quick-simmed series, kept for the post-match scoreboard.</summary>
        class QuickGame { public MatchSim sim; public int blue, red; }
        List<QuickGame> quickGames = new List<QuickGame>();
        System.Threading.Tasks.Task roundTask;
        string roundHeadline;
        float busyT;

        /// <summary>League games are full 5v5 matches; they run on a worker thread behind a "simulating" screen.</summary>
        void TickRound()
        {
            if (roundTask == null) return;
            busyT += Time.unscaledDeltaTime;
            if (busyLabel != null) busyLabel.text = "Simulating the round" + new string('.', 1 + (int)(busyT * 2f) % 3);
            if (!roundTask.IsCompleted) return;
            var ex = roundTask.Exception;
            roundTask = null;
            if (ex != null) Debug.LogException(ex);
            string headline = roundHeadline;
            if (quickFixture != null)
            {
                var f = quickFixture; quickFixture = null;
                string res = $"{League.T(f.a).name} {f.sa} - {f.sb} {League.T(f.b).name}";
                bool won = (f.a == League.S.myTeam) == (f.sa > f.sb);
                if (won) Sfx.Win(); else Sfx.Lose();
                headline = won ? "Win! " + res : "Loss. " + res;
                if (quickGames.Count > 0) { ShowQuickResults(f, quickGames, headline, 0); return; }
            }
            AfterRound(headline);
        }

        Text busyLabel;

        void ShowBusy()
        {
            Clear();
            U.Arena(screen);
            busyLabel = U.Label(screen, "Simulating the round...", 48, U.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            busyLabel.rectTransform.At(0.5f, 0.55f, 0, 0, 1400, 100);
            var sub = U.Label(screen, "Every league game is played out in full by the same AI you watch.", 28, U.Dim, TextAnchor.MiddleCenter);
            sub.rectTransform.At(0.5f, 0.45f, 0, 0, 1600, 60);
        }

        List<PlayerData> SidePlayers(int side) => League.Starters(series.TeamOnSide(side));

        void StartDraft()
        {
            series.blue = series.firstPickTeam;
            int blue = series.TeamOnSide(0), red = series.TeamOnSide(1);
            series.myPlan = null;
            series.draft = new DraftState(League.Starters(blue), League.Starters(red), League.T(blue).coach, League.T(red).coach);
            League.SetupDraft(series.draft, blue, red);
            bool aBlue = blue == series.f.a;
            series.draft.ApplyFearless(League.S.settings.draftMode, aBlue ? series.playedA : series.playedB, aBlue ? series.playedB : series.playedA);
            ShowDraft();
        }

        public void StartMatch()
        {
            var d = series.draft;
            int seed = League.S.seed + League.S.week * 1000 + series.game * 17 + League.S.season * 100000;
            series.sim = new MatchSim(new[] { SidePlayers(0), SidePlayers(1) }, new[] { d.Lineup(0), d.Lineup(1) }, seed);
            League.ApplyStaff(series.sim, series.TeamOnSide(0), series.TeamOnSide(1), d.Lineup(0), d.Lineup(1));
            if (series.myPlan != null) series.sim.plans[series.MySide] = series.myPlan;   // the GAME PLAN screen's choices
            ShowMatch();
        }

        public void OnGameOver()
        {
            var sim = series.sim;
            if (sim == null || series.counted == sim) return;   // each game counts once
            series.counted = sim;
            int winTeam = series.TeamOnSide(sim.winner);
            if (winTeam == series.f.a) series.wins0++; else series.wins1++;
            League.RecordGame(series.TeamOnSide(0), series.TeamOnSide(1), sim.winner, series.draft.Lineup(0), series.draft.Lineup(1), series.draft.AllBans(), sim);
            bool aBlue = series.TeamOnSide(0) == series.f.a;
            series.playedA.Add(series.draft.Lineup(aBlue ? 0 : 1)); series.playedB.Add(series.draft.Lineup(aBlue ? 1 : 0));
            // the loser of a game picks first in the next one
            series.firstPickTeam = winTeam == series.f.a ? series.f.b : series.f.a;
        }

        public void AfterResults()
        {
            if (series == null || series.continued == series.sim) return;   // a second tap on NEXT GAME / CONTINUE
            series.continued = series.sim;
            view.Teardown();
            if (!series.Done)
            {
                series.game++;
                StartDraft();
                return;
            }
            League.RecordSeries(series.f, series.wins0, series.wins1);
            bool won = series.MyWins > series.TheirWins;
            string res = $"{League.T(series.f.a).tag} {series.wins0} - {series.wins1} {League.T(series.f.b).tag}";
            series = null;
            FinishRound(won ? "Series won! " + res : "Series lost. " + res);
        }

        /// <summary>Plays every other series this round, then weekly upkeep, then moves the calendar on.</summary>
        public void FinishRound(string headline = null, bool includeMine = false)
        {
            var S = League.S;
            if (S.phase == 2) { ShowHub(); return; }
            if (roundTask != null) return;
            var all = S.fixtures.Where(x => !x.played && x.week == S.week).ToList();
            // other regions: decided by team strength (fast); our region is played out in full below
            // other regions and the other division: decided by team strength (fast); our own league is played out in full
            bool Mine(Fixture x) => (x.region == League.MyRegion && x.div == League.MyDiv) || x.a == S.myTeam || x.b == S.myTeam;
            foreach (var f in all.Where(x => !Mine(x))) LeagueSim.QuickSeries(f);
            var todo = all.Where(Mine).ToList();
            int me = S.myTeam;
            // lineups are set here on the main thread; the worker only plays the games
            foreach (var f in todo) foreach (var t in new[] { f.a, f.b }) if (t != me) League.AiSetLineup(t);   // your lineup is yours
            roundHeadline = headline;
            busyT = 0;
            ShowBusy();
            var qf = includeMine ? quickFixture : null;
            var qg = new List<QuickGame>();
            quickGames = qg;
            roundTask = System.Threading.Tasks.Task.Run(() =>
            {
                foreach (var f in todo)
                    LeagueSim.PlaySeries(f, false, false, f == qf ? (sim, b, r) => qg.Add(new QuickGame { sim = sim, blue = b, red = r }) : (System.Action<MatchSim, int, int>)null);
            });
        }

        void AfterRound(string headline)
        {
            var S = League.S;
            int playedWeek = S.week;
            League.EndWeek();
            string extra = "";
            bool regularOver = false;
            if (S.phase == 0)
            {
                S.week++;
                if (S.week > League.Weeks)
                {
                    regularOver = true;
                    League.StartPlayoffs();
                    var st = League.Standings();
                    int place = st.IndexOf(S.myTeam) + 1;
                    if (League.MyDiv == 1)
                        extra = (place <= Regions.Swap ? $"\nYou finished #{place} in Division 2: promoted to Division 1 next season!" : $"\nDivision 2 is over: you finished #{place} (the top {Regions.Swap} go up).")
                              + (Cups.Held(League.MyRegion) ? $"\nNext: the {Cups.Name}, all eight Division 2 teams, prize money for everyone." : "");
                    else
                        extra = (st.Take(Playoffs.Qualifiers(S.settings.tourney)).Contains(S.myTeam) ? "\nYou made the playoffs!" : "\nYour season is over. The playoffs go on without you.")
                              + (place > st.Count - Regions.Swap ? $"\nYou finished #{place}: relegated to Division 2 next season." : "");
                    if (League.MyDiv == 1 && place <= Regions.Swap) Sfx.Fanfare();
                    else if (League.MyDiv == 0 && place > st.Count - Regions.Swap) Sfx.Sad();
                }
            }
            else if (S.phase == 1)
            {
                // next rounds of the playoffs and the Contenders Cup (a finished cup pays out here)
                string cupMine = League.MakeFinals();
                if (cupMine != "") { extra += "\n" + cupMine; if (cupMine.StartsWith("You won")) { Sfx.Fanfare(); Sfx.Cheer(); } }
                if (League.AllFinalsPlayed)
                {
                    for (int reg = 0; reg < Regions.Count; reg++)
                    {
                        int c = League.Champion(reg);
                        League.T(c).titles++;
                        League.AwardTitle(c);
                        League.T(c).gold += 1500;
                    }
                    int champ = League.Champion();
                    League.Note($"{League.T(champ).name} are {Regions.Code[League.MyRegion]} champions of season {S.season}!");
                    extra += champ == S.myTeam ? "\n\nYOU ARE THE CHAMPIONS!" : $"\n\n{League.T(champ).name} win the title.";
                    if (champ == S.myTeam) { Sfx.Fanfare(); Sfx.Cheer(); }
                    // then the internationals
                    S.week++;
                    Internationals.Start(S.week);
                    if (Internationals.AllDone) S.phase = 2;
                    else
                    {
                        S.phase = 4;
                        extra += Internationals.InEvent(S.myTeam)
                            ? $"\nYou qualified for the {Internationals.Name(League.MyDiv == 0 ? Internationals.Worlds : Internationals.Cup)}!"
                            : "\nNext: the World Championship and the Challenger Cup.";
                    }
                }
                else S.week++;
            }
            else if (S.phase == 4)
            {
                if (Internationals.AllDone)
                {
                    string mine = Internationals.Payout();
                    S.phase = 2;
                    int wc = Internationals.Champion(Internationals.Worlds);
                    extra = (wc >= 0 ? $"\n\n{League.T(wc).name} are world champions!" : "") + (mine != "" ? "\n" + mine : "");
                    if (wc == S.myTeam) { Sfx.Fanfare(); Sfx.Cheer(); }
                }
                else
                {
                    Internationals.Advance(S.week + 1);
                    S.week++;
                }
            }
            // the press after an upset in your series, and Clutch Daily's report every 3-4 weeks (after the results)
            // board and sponsor goals met this week (placement is judged when the regular season ends)
            string goalLines = Objectives.Check(regularOver);
            if (goalLines != "") { extra += "\n" + goalLines; Sfx.CoinIn(); }
            pendingPress = Media.MyUpset(playedWeek);
            pendingAllStar = AllStars.Run(playedWeek);
            pendingReport = Media.ReportDue();
            League.Save();
            ShowHub();
            if (headline != null || extra != "")
                ShowRoundResults(headline ?? "Round complete", extra);
            else ShowMediaQueue();
        }

        string WeekSummary()
        {
            var S = League.S;
            var played = S.fixtures.Where(x => x.played).OrderByDescending(x => x.week).ThenBy(x => x.stage).ToList();
            if (played.Count == 0) return "";
            int lastWeek = played[0].week;
            var lines = played.Where(x => x.week == lastWeek).Select(x =>
            {
                string a = League.T(x.a).tag, b = League.T(x.b).tag;
                return (x.sa > x.sb ? $"<b>{a}</b>" : a) + $"  {x.sa} - {x.sb}  " + (x.sb > x.sa ? $"<b>{b}</b>" : b);
            });
            return string.Join("\n", lines);
        }
    }

    /// <summary>Headless series: both coaches draft, the same match engine plays it out.</summary>
    public static class LeagueSim
    {
        /// <summary>
        /// A series in another region, decided from team strength (starters' overall, head coach drafting) with an
        /// upset chance - fast enough to run five regions every week.
        /// </summary>
        public static void QuickSeries(Fixture f)
        {
            var S = League.S;
            League.AiSetLineup(f.a); League.AiSetLineup(f.b);
            float ra = League.TeamRating(f.a) + (League.T(f.a).coach.draft - 70) * 0.08f;
            float rb = League.TeamRating(f.b) + (League.T(f.b).coach.draft - 70) * 0.08f;
            float pa = 1f / (1f + Mathf.Exp(-(ra - rb) / 6.5f));
            var rng = new System.Random(S.seed + S.season * 100000 + f.week * 1000 + f.a * 50 + f.b * 7);
            int need = League.BestOf(f) / 2 + 1, w0 = 0, w1 = 0;
            while (w0 < need && w1 < need) { if (rng.NextDouble() < pa) w0++; else w1++; }
            League.RecordSeries(f, w0, w1);
        }

        public static void PlaySeries(Fixture f, bool includeMine, bool setLineups = true, System.Action<MatchSim, int, int> onGame = null)
        {
            var S = League.S;
            if (setLineups) foreach (var t in new[] { f.a, f.b }) if (t != S.myTeam || includeMine) League.AiSetLineup(t);
            int need = League.BestOf(f) / 2 + 1;
            int w0 = 0, w1 = 0, first = f.a, game = 0;
            var playedA = new List<int[]>(); var playedB = new List<int[]>();
            while (w0 < need && w1 < need)
            {
                game++;
                int blue = first, red = first == f.a ? f.b : f.a;
                var pb = League.Starters(blue); var pr = League.Starters(red);
                bool aBlue = blue == f.a;
                var d = DraftAI.AutoDraft(pb, pr, League.T(blue).coach, League.T(red).coach, League.MetaRead(blue), League.MetaRead(red),
                    x => x.ApplyFearless(S.settings.draftMode, aBlue ? playedA : playedB, aBlue ? playedB : playedA));
                playedA.Add(d.Lineup(aBlue ? 0 : 1)); playedB.Add(d.Lineup(aBlue ? 1 : 0));
                int seed = S.seed + S.season * 100000 + f.week * 1000 + f.a * 50 + f.b * 7 + game;
                var sim = new MatchSim(new[] { pb, pr }, new[] { d.Lineup(0), d.Lineup(1) }, seed);
                League.ApplyStaff(sim, blue, red, d.Lineup(0), d.Lineup(1));
                sim.RunToEnd();
                onGame?.Invoke(sim, blue, red);      // quick-simmed series of yours keep their games for the scoreboard
                int winTeam = sim.winner == 0 ? blue : red;
                if (winTeam == f.a) w0++; else w1++;
                League.RecordGame(blue, red, sim.winner, d.Lineup(0), d.Lineup(1), d.AllBans(), sim);
                first = winTeam == f.a ? f.b : f.a;
            }
            League.RecordSeries(f, w0, w1);
        }
    }
}
