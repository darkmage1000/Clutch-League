using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ClutchLeague
{
    /// <summary>
    /// Starting a career: you are the owner. Name yourself, then inherit an org in one of the six regions or found
    /// your own (random roster with every role covered, random staff, new facilities, entry sponsors, no revenue
    /// share), then pick the career rules.
    /// </summary>
    public partial class Game
    {
        int setupRegion, setupDiv;
        string foundName = "", foundTag = "";
        int foundColor, foundRegion, foundDiv = 1;

        static readonly Color[] OrgColors =
        {
            new Color(0.95f, 0.45f, 0.25f), new Color(0.25f, 0.75f, 0.95f), new Color(0.6f, 0.4f, 0.95f), new Color(0.95f, 0.85f, 0.3f),
            new Color(0.35f, 0.85f, 0.45f), new Color(0.95f, 0.3f, 0.45f), new Color(0.9f, 0.9f, 0.95f), new Color(0.2f, 0.95f, 0.75f),
        };

        void SetupBackground(string title, string sub)
        {
            Clear();
            U.Arena(screen);
            var t = U.Label(screen, title, 64, U.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.rectTransform.At(0.5f, 1, 0, -70, 1600, 100);
            var h = U.Label(screen, sub, 30, U.Dim, TextAnchor.MiddleCenter);
            h.rectTransform.At(0.5f, 1, 0, -140, 1700, 50);
        }

        Button BackButton(System.Action back)
        {
            var b = U.Button(screen, "BACK", back, U.Btn, 30);
            ((RectTransform)b.transform).At(0, 1, 40, -40, 200, 90, 0, 1);
            return b;
        }

        // ---------------------------------------------------------------- 1. OWNER
        void ShowNewCareer()
        {
            League.NewCareer(System.Environment.TickCount & 0x7fffffff);
            ShowOwner();
        }

        void ShowOwner()
        {
            SetupBackground("YOU ARE THE OWNER", "You run the org: the roster, the staff, the money. Your coaches run the drafts.");
            BackButton(ShowTitle);
            var box = U.Box(screen, U.Panel); box.rectTransform.At(0.5f, 0.5f, 0, -20, 1100, 420);
            var l = U.Label(box.transform, "YOUR NAME", 30, U.Dim, TextAnchor.UpperLeft, FontStyle.Bold); l.rectTransform.Fill(50, 0, 50, 40);
            var input = U.Input(box.transform, "Owner name", League.S.owner.name == "Owner" ? "" : League.S.owner.name, v => League.S.owner.name = v, 44, 24);
            ((RectTransform)input.transform).At(0.5f, 1, 0, -100, 1000, 110, 0.5f, 1);
            var next = U.Button(box.transform, "NEXT", () =>
            {
                if (string.IsNullOrWhiteSpace(League.S.owner.name) || League.S.owner.name == "Owner") League.S.owner.name = "The Owner";
                ShowOrgChoice();
            }, U.Accent, 40, U.Bg);
            ((RectTransform)next.transform).At(0.5f, 0, 0, 40, 420, 110, 0.5f, 0);
        }

        // ---------------------------------------------------------------- 2. INHERIT OR FOUND
        void ShowOrgChoice()
        {
            SetupBackground("YOUR ORG", $"Welcome, {League.S.owner.name}. Buy an existing org or build one from nothing.");
            BackButton(ShowOwner);
            Card(0.28f, "INHERIT AN ORG", "Take over a team in NA, SA, EU, CH, KR or OC.\n\nTop orgs come with stars, strong staff, real facilities, big sponsors, a fanbase and a share of league revenue. Bottom orgs come with a project.", () => { setupRegion = 0; ShowInherit(); });
            Card(0.72f, "FOUND AN ORG", "Name it, pick its colours, region and division.\n\nYou start with random players (every role covered), random staff, brand-new facilities, entry-level sponsors and no revenue share. Earn everything.", () => { foundRegion = 0; ShowFound(); });

            void Card(float x, string title, string body, System.Action go)
            {
                var c = U.Box(screen, U.Panel);
                c.rectTransform.At(x, 0.45f, 0, 0, 780, 640);
                c.raycastTarget = true;
                c.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx.Pick(); go(); });
                var t = U.Label(c.transform, title, 50, U.Accent, TextAnchor.UpperCenter, FontStyle.Bold); t.rectTransform.Fill(30, 0, 30, 50);
                var b = U.Label(c.transform, body, 32, U.Text, TextAnchor.UpperLeft); b.rectTransform.Fill(50, 130, 50, 150);
                var btn = U.Button(c.transform, "CHOOSE", go, U.Accent, 36, U.Bg);
                ((RectTransform)btn.transform).At(0.5f, 0, 0, 40, 380, 100, 0.5f, 0);
            }
        }

        static string Stars(int n, int max = 5) => U.Col(new string('★', n), U.Accent) + U.Col(new string('★', max - n), new Color(0.27f, 0.29f, 0.36f));

        void RegionTabs(int current, System.Action<int> pick)
        {
            var row = U.Row(screen, 12, TextAnchor.MiddleCenter);
            ((RectTransform)row.transform).At(0.5f, 1, 0, -230, 1500, 90);
            for (int r = 0; r < Regions.Count; r++)
            {
                int rr = r;
                var b = U.Button(row.transform, Regions.Code[r], () => pick(rr), r == current ? U.Accent : U.Btn, 34, r == current ? U.Bg : U.Text);
                b.Size(90, 220);
            }
        }

        // ---------------------------------------------------------------- 2a. INHERIT
        void ShowInherit()
        {
            SetupBackground("INHERIT AN ORG", $"{Regions.Name[setupRegion]} {Regions.DivName[setupDiv]}: stronger regions have stronger players. Stars = org prestige." + (setupDiv == 1 ? " Finish top 2 to go up." : ""));
            BackButton(ShowOrgChoice);
            // regions, then the two divisions, in one row
            var row = U.Row(screen, 12, TextAnchor.MiddleCenter);
            ((RectTransform)row.transform).At(0.5f, 1, 0, -230, 1700, 90);
            for (int r = 0; r < Regions.Count; r++)
            {
                int rr = r;
                var b = U.Button(row.transform, Regions.Code[r], () => { setupRegion = rr; ShowInherit(); }, r == setupRegion ? U.Accent : U.Btn, 34, r == setupRegion ? U.Bg : U.Text);
                b.Size(90, 170);
            }
            for (int d = 0; d < 2; d++)
            {
                int dd = d;
                var b = U.Button(row.transform, "DIV " + (d + 1), () => { setupDiv = dd; ShowInherit(); }, d == setupDiv ? U.Good : U.Btn, 30, d == setupDiv ? U.Bg : U.Text);
                b.Size(90, 170);
            }
            var grid = U.Rect(screen, "Grid");
            grid.Fill(60, 40, 60, 290);
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(430, 360); gl.spacing = new Vector2(20, 20);
            gl.childAlignment = TextAnchor.UpperCenter;
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 4;
            foreach (int i in League.TeamsIn(setupRegion, setupDiv).OrderByDescending(i => League.T(i).org.tier).ThenByDescending(League.TeamRating))
            {
                int idx = i;
                var team = League.T(i);
                var o = team.org;
                var card = U.Box(grid, U.Panel);
                card.raycastTarget = true;
                card.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx.Pick(); League.Inherit(idx); ShowCareerSettings(); });
                var stripe = U.Box(card.transform, team.Color, U.Square); stripe.rectTransform.At(0.5f, 1, 0, 0, 430, 12, 0.5f, 1);
                var nm = U.Label(card.transform, team.name, 36, U.Text, TextAnchor.UpperLeft, FontStyle.Bold); nm.rectTransform.Fill(22, 0, 16, 30);
                var st = U.Label(card.transform, Stars(o.tier) + $"   <color=#{U.Hex(U.Dim)}>rating</color> {League.TeamRating(i):0}", 28, U.Text, TextAnchor.UpperLeft); st.rectTransform.Fill(22, 0, 16, 80);
                string body =
                    $"<color=#{U.Hex(U.Dim)}>Budget</color> {team.gold} G   <color=#{U.Hex(U.Dim)}>Fans</color> {team.fans}\n" +
                    $"<color=#{U.Hex(U.Dim)}>Training</color> Lv{o.training}   <color=#{U.Hex(U.Dim)}>Merch</color> Lv{o.merch}\n" +
                    $"<color=#{U.Hex(U.Dim)}>Sponsors</color> tier {o.sponsorTier}   <color=#{U.Hex(U.Dim)}>Rev share</color> {o.revShare * 100:0}%\n" +
                    $"<color=#{U.Hex(U.Dim)}>Coaches</color> B&P {team.coach.banPick} · plan {team.coach.gamePlan} · talk {team.coach.sweetTalk} · res {team.coach.research} · train +{League.CoachTrainingPct(i):0}%";
                var bl = U.Label(card.transform, body, 24, U.Text, TextAnchor.UpperLeft); bl.rectTransform.Fill(22, 60, 16, 128);
                var star = League.Starters(i).OrderByDescending(p => p.Overall).First();
                var sl = U.Label(card.transform, $"Star: {U.Col(star.Tier, U.TierColor(star.Tier))} {star.name} ({Champions.SlotName[star.position]})", 22, U.Dim, TextAnchor.LowerLeft);
                sl.rectTransform.Fill(22, 18, 16, 0);
            }
        }

        // ---------------------------------------------------------------- 2b. FOUND
        void ShowFound()
        {
            SetupBackground("FOUND AN ORG", "It takes the weakest spot in the division you pick. Random players and staff, new everything.");
            BackButton(ShowOrgChoice);
            var box = U.Box(screen, U.Panel); box.rectTransform.At(0.5f, 0.46f, 0, 0, 1500, 760);
            var t = box.transform;
            var l1 = U.Label(t, "ORG NAME", 26, U.Dim, TextAnchor.UpperLeft, FontStyle.Bold); l1.rectTransform.Fill(50, 0, 50, 36);
            var nameIn = U.Input(t, "e.g. Midnight Comets", foundName, v => foundName = v, 38, 22);
            ((RectTransform)nameIn.transform).At(0, 1, 50, -80, 900, 96, 0, 1);
            var l2 = U.Label(t, "TAG", 26, U.Dim, TextAnchor.UpperLeft, FontStyle.Bold); l2.rectTransform.Fill(1000, 0, 50, 36);
            var tagIn = U.Input(t, "MCO", foundTag, v => foundTag = v.ToUpper(), 38, 4);
            ((RectTransform)tagIn.transform).At(0, 1, 1000, -80, 300, 96, 0, 1);

            var l3 = U.Label(t, "COLOURS", 26, U.Dim, TextAnchor.UpperLeft, FontStyle.Bold); l3.rectTransform.Fill(50, 0, 50, 216);
            for (int i = 0; i < OrgColors.Length; i++)
            {
                int ci = i;
                var sw = U.Button(t, i == foundColor ? "✓" : "", () => { foundColor = ci; ShowFound(); }, OrgColors[i], 40, U.Bg);
                ((RectTransform)sw.transform).At(0, 1, 50 + i * 120, -260, 100, 100, 0, 1);
            }
            var l4 = U.Label(t, "REGION                                                                                         DIVISION", 26, U.Dim, TextAnchor.UpperLeft, FontStyle.Bold); l4.rectTransform.Fill(50, 0, 50, 396);
            for (int r = 0; r < Regions.Count; r++)
            {
                int rr = r;
                bool on = r == foundRegion;
                var b = U.Button(t, Regions.Code[r], () => { foundRegion = rr; ShowFound(); }, on ? U.Accent : U.Btn, 34, on ? U.Bg : U.Text);
                ((RectTransform)b.transform).At(0, 1, 50 + r * 150, -440, 135, 96, 0, 1);
            }
            for (int d = 0; d < 2; d++)
            {
                int dd = d;
                bool on = d == foundDiv;
                var b = U.Button(t, "DIV " + (d + 1), () => { foundDiv = dd; ShowFound(); }, on ? U.Good : U.Btn, 34, on ? U.Bg : U.Text);
                ((RectTransform)b.transform).At(0, 1, 1010 + d * 220, -440, 200, 96, 0, 1);
            }
            var note = U.Label(t, $"{Regions.Name[foundRegion]}: an average starter there is about {Regions.Base[foundRegion]} overall. You start below that. " +
                (foundDiv == 0 ? "Division 1: you take its weakest spot - the bottom two are relegated each season, but the money, fans and playoffs are here."
                               : "Division 2: you take its weakest spot - weaker rivals and smaller money; finish top two to go up."), 26, U.Dim, TextAnchor.UpperLeft);
            note.rectTransform.Fill(50, 0, 50, 556);
            var go = U.Button(t, "FOUND IT", () =>
            {
                string n = string.IsNullOrWhiteSpace(foundName) ? "New Blood" : foundName.Trim();
                string tg = string.IsNullOrWhiteSpace(foundTag) ? new string(n.Where(char.IsLetter).Take(3).ToArray()).ToUpper() : foundTag.Trim().ToUpper();
                if (tg.Length == 0) tg = "NEW";
                League.Found(n, tg, OrgColors[foundColor], foundRegion, foundDiv);
                Sfx.Pick();
                ShowCareerSettings();
            }, U.Accent, 38, U.Bg);
            ((RectTransform)go.transform).At(1, 0, -50, 40, 400, 110, 1, 0);
        }

        // ---------------------------------------------------------------- 3. RULES
        void ShowCareerSettings()
        {
            var st = League.S.settings;
            SetupBackground("CAREER RULES", $"{League.Mine.name} · {Regions.Name[League.MyRegion]}. These stay for the whole career.");
            BackButton(() => { League.NewCareer(System.Environment.TickCount & 0x7fffffff); ShowOrgChoice(); });
            var col = U.Column(screen, 18);
            ((RectTransform)col.transform).At(0.5f, 0.5f, 0, -20, 1600, 640);
            Option(col.transform, "PATCH NOTES", "How much each new patch shakes up champion strength.", CareerSettings.PatchName, st.patch, v => st.patch = v);
            Option(col.transform, "NEW CHAMPIONS PER SEASON", "Fresh champions join the pool every season.", new[] { "1", "2", "3" }, st.newChamps - 1, v => st.newChamps = v + 1);
            Option(col.transform, "TOURNAMENT STYLE", "Playoffs and international events.", CareerSettings.TourneyName, st.tourney, v => st.tourney = v);
            Option(col.transform, "DRAFT MODE", CareerSettings.DraftDesc[st.draftMode], CareerSettings.DraftName, st.draftMode, v => st.draftMode = v);
            var go = U.Button(screen, "OPEN THE TRANSFER WINDOW", () => { League.Save(); tab = Tab.Transfers; ShowHub(); }, U.Accent, 34, U.Bg);
            ((RectTransform)go.transform).At(0.5f, 0, 0, 50, 520, 120, 0.5f, 0);

            void Option(Transform parent, string title, string desc, string[] opts, int cur, System.Action<int> set)
            {
                var row = U.Box(parent, U.Panel); row.Size(140);
                var tl = U.Label(row.transform, title, 28, U.Text, TextAnchor.UpperLeft, FontStyle.Bold); tl.rectTransform.Fill(30, 0, 30, 22);
                var dl = U.Label(row.transform, desc, 22, U.Dim, TextAnchor.UpperLeft); dl.rectTransform.Fill(30, 0, 1000, 70);
                for (int i = 0; i < opts.Length; i++)
                {
                    int ii = i;
                    bool on = i == cur;
                    float w = opts.Length > 3 ? 230 : 300;
                    var b = U.Button(row.transform, opts[i], () => { set(ii); ShowCareerSettings(); }, on ? U.Accent : U.Btn, opts[i].Length > 12 ? 20 : 24, on ? U.Bg : U.Text);
                    ((RectTransform)b.transform).At(1, 0.5f, -20 - (opts.Length - 1 - i) * (w + 10), 0, w, 84, 1, 0.5f);
                }
            }
        }
    }
}
