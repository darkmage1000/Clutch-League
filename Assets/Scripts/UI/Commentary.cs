using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ClutchLeague
{
    /// <summary>
    /// The caster (2026-11-25, user: "commentary"): one line at a time under the map, like a broadcast. Big moments
    /// win over small ones (first blood, multi-kills, shutdowns, aces, steals, Teleports, comebacks, objectives,
    /// towers); in quiet spells the caster talks about the game (gold lead, farm, the next objective, streaks).
    /// Driven by the match's events (OnMatchEvent -> CasterEvent) and the HUD tick (CasterTick).
    /// </summary>
    public partial class Game
    {
        Text casterText; Image casterBox;
        float casterT, casterQuietAt; int casterPrio;
        readonly Dictionary<Unit, float> multiAt = new Dictionary<Unit, float>();
        readonly Dictionary<Unit, int> multiN = new Dictionary<Unit, int>(), streak = new Dictionary<Unit, int>();
        System.Random crng = new System.Random();
        int casterKills;

        void CasterSetup(Transform screen)
        {
            casterBox = U.Box(screen, new Color(0.03f, 0.04f, 0.06f, 0.82f));
            casterBox.rectTransform.At(0.5f, 0, -130, 186, 900, 54, 0.5f, 0);   // clear of the HUD / HIGHLIGHTS / ZOOM buttons
            casterBox.raycastTarget = false;
            casterText = U.Label(casterBox.transform, "", 25, U.Text, TextAnchor.MiddleCenter);
            casterText.rectTransform.Fill(16, 0, 16, 0);
            casterBox.gameObject.SetActive(false);
            casterT = 0; casterPrio = 0; casterQuietAt = 25f; casterKills = 0;
            multiAt.Clear(); multiN.Clear(); streak.Clear(); casterSaid.Clear();
            crng = new System.Random(series.sim.seed);
        }

        string Pick(params string[] lines) => lines[crng.Next(lines.Length)];

        /// <summary>A line on screen for a few seconds; a bigger moment replaces a smaller one still showing.</summary>
        void Say(string line, int prio, float secs = 4.5f)
        {
            if (casterText == null || (casterT > 0 && prio < casterPrio)) return;
            casterText.text = $"{U.Col("CASTER", U.Accent)}   {line}";
            casterT = secs; casterPrio = prio;
            casterBox.gameObject.SetActive(true);
            casterQuietAt = series.sim.time + 22f + crng.Next(0, 10);
        }

        void CasterTick(float dt)
        {
            if (casterText == null) return;
            if (casterT > 0)
            {
                casterT -= dt;
                var c = casterText.color; c.a = Mathf.Clamp01(casterT / 0.5f); casterText.color = c;
                if (casterT <= 0) { casterBox.gameObject.SetActive(false); casterPrio = 0; }
            }
            var sim = series.sim;
            if (!sim.over && sim.time >= casterQuietAt) Filler(sim);
        }

        string Name(Unit u) => U.Col(u.player.name, u.team == series.MySide ? U.Blue : U.Red);
        string TeamT(int team) => U.Col(League.T(series.TeamOnSide(team)).tag, team == series.MySide ? U.Blue : U.Red);

        void CasterEvent(SimEvent e)
        {
            var sim = series.sim;
            switch (e.type)
            {
                case Ev.Kill:
                {
                    var k = e.x; var v = e.y;
                    if (v == null || !v.IsChamp) break;
                    int vStreak = streak.TryGetValue(v, out var vs) ? vs : 0;
                    streak[v] = 0;
                    if (k == null) { Say(Pick($"{Name(v)} gets executed - nobody's going to claim that one.", $"{Name(v)} goes down with no enemy champion near - no kill for anyone."), 2); break; }
                    casterKills++;
                    streak[k] = (streak.TryGetValue(k, out var ks) ? ks : 0) + 1;
                    // multi-kills: kills by the same player within 10 seconds
                    int n = multiAt.TryGetValue(k, out var at) && sim.time - at < 10f ? multiN[k] + 1 : 1;
                    multiAt[k] = sim.time; multiN[k] = n;
                    float gd = sim.TeamGold(k.team) - sim.TeamGold(1 - k.team);
                    if (n >= 5) Say($"PENTAKILL! {Name(k)} has wiped out the entire team!", 10, 6f);
                    else if (n == 4) Say($"QUADRA KILL for {Name(k)}! One more!", 9, 5f);
                    else if (n == 3) Say(Pick($"TRIPLE KILL! {Name(k)} is taking over this fight!", $"{Name(k)} with the triple - what a play!"), 8);
                    else if (sim.teams[v.team].All(x => !x.alive)) Say(Pick($"ACE! {TeamT(k.team)} wipe the board!", $"That's an ACE for {TeamT(k.team)} - nobody left standing!"), 8);
                    else if (casterKills == 1) Say(Pick($"FIRST BLOOD to {Name(k)}, on {Name(v)}!", $"And {Name(k)} draws first blood!"), 7);
                    else if (e.r >= 300f) Say(Pick($"SHUTDOWN! {Name(k)} cashes in {e.r:0} gold on {Name(v)}!", $"That's a {e.r:0} gold shutdown for {Name(k)} - {Name(v)} was worth a fortune!"), 7);
                    else if (vStreak >= 3) Say(Pick($"SHUTDOWN! {Name(k)} ends {Name(v)}'s run of {vStreak}!", $"{Name(v)} was on {vStreak} kills - {Name(k)} shuts it down!"), 7);
                    else if (n == 2) Say(Pick($"Double kill for {Name(k)}!", $"{Name(k)} picks up two!"), 6);
                    else if (gd < -2500f && sim.time > 600f) Say(Pick($"{TeamT(k.team)} are behind but {Name(k)} keeps them in it!", $"A big one for the side that's down - {Name(k)} on {Name(v)}."), 5);
                    else if (streak[k] >= 4) Say(Pick($"{Name(k)} is unstoppable - {streak[k]} kills without dying!", $"Somebody stop {Name(k)}! That's {streak[k]} in a row."), 5);
                    else if (sim.time < 600f && v.slot == 3) Say(Pick($"{Name(v)} goes down in the bot lane - that hurts the carry.", $"{Name(k)} catches {Name(v)}, the marksman's going to fall behind."), 3);
                    else Say(Pick($"{Name(k)} takes down {Name(v)}.", $"{Name(v)} is caught out by {Name(k)}!", $"{Name(k)} finds {Name(v)} - good pick.", $"There goes {Name(v)}, courtesy of {Name(k)}."), 3);
                    break;
                }
                case Ev.CampDown:
                {
                    if (e.y == null || e.y.camp == null || e.y.camp.def.side != 2 || e.u1 < 0) break;
                    string nm = e.y.camp.Name;
                    // a steal: the other side was hitting it in the last few seconds and our smite took it
                    bool contested = false;
                    foreach (var en in sim.teams[1 - e.u1]) if (en.cid >= 0 && sim.time - e.y.hitBy[en.cid] < 3f) contested = true;
                    if (contested && e.x != null && e.x.hasSmite) Say(Pick($"STOLEN! {Name(e.x)} snatches the {nm} out from under them!", $"What a smite from {Name(e.x)} - the {nm} goes to {TeamT(e.u1)}!"), 9, 5f);
                    else if (e.r > 0) Say(Pick($"{TeamT(e.u1)} take the {nm} and its {e.r:0} gold bounty - they're clawing back!", $"Bounty on the {nm} - {e.r:0} gold to {TeamT(e.u1)}. This game isn't over."), 7);
                    else if (nm == "Ancient Drake") Say($"{TeamT(e.u1)} take the Ancient Drake - every low-health target is an execute now!", 7);
                    else if (e.y.camp.def.kind == CampKind.Drake && sim.drakes[e.u1] == 4) Say($"That's the DRAKE SOUL for {TeamT(e.u1)}!", 7);
                    else if (e.y.camp.def.kind == CampKind.Colossus) Say(Pick($"{TeamT(e.u1)} secure the Colossus - here comes the push.", $"Colossus down for {TeamT(e.u1)}! Towers better watch out."), 6);
                    else Say(Pick($"{TeamT(e.u1)} take the {nm}.", $"The {nm} goes to {TeamT(e.u1)}, that's drake number {sim.drakesTaken[e.u1]}."), 4);
                    break;
                }
                case Ev.TowerDown:
                    if (e.r > 0) { Say(Pick($"{TeamT(e.u1)} take a tower AND its {e.r:0} gold bounty - the comeback is on!", $"Bounty claimed! {TeamT(e.u1)} get {e.r:0} extra gold for that tower."), 6); break; }
                    Say(Pick($"{TeamT(e.u1)} bring down a tower.", $"Another tower falls for {TeamT(e.u1)} - {sim.towersTaken[e.u1]} so far.", $"The tower crumbles, {TeamT(e.u1)} open up the map."), 4);
                    break;
                case Ev.Recall:
                    if (e.x != null && e.x.hasTeleport && !Map.InFountain(e.x.pos, e.x.team))
                        Say(Pick($"{Name(e.x)} TELEPORTS in - top lane joins the party!", $"Here comes {Name(e.x)} on the Teleport!"), 6);
                    break;
                case Ev.Plate:
                    if (e.v > 0 && e.u2 == 0 && sim.time > 60f) Say(Pick($"{TeamT(e.u1)} strip the last plate off that tower - good gold.", $"Every plate gone from that tower - {TeamT(e.u1)} cash in."), 3);
                    break;
                case Ev.Objective:
                    if (e.x != null && e.x.camp != null && sim.time > 60f) Say(Pick($"The {e.x.camp.Name} is up - who wants it more?", $"{e.x.camp.Name} has spawned. Watch the river."), 3);
                    break;
                case Ev.End:
                    Say(Pick($"It's over - {TeamT(e.u1)} take the game!", $"GG! {TeamT(e.u1)} close it out!"), 10, 6f);
                    break;
            }
        }

        readonly HashSet<string> casterSaid = new HashSet<string>();

        /// <summary>A line about the players: a lane matchup, how well someone knows their champion, their season, their
        /// fans, their age - never the same line twice in a game.</summary>
        string PlayerTalk(MatchSim sim)
        {
            var lines = new List<string>();
            string[] lane = { "top", "the jungle", "mid", "bot", "support" };
            for (int sl = 0; sl < 5; sl++)
            {
                var x = sim.teams[0][sl]; var y = sim.teams[1][sl];
                lines.Add($"In {lane[sl]}: {Name(x)} on {x.champ.name} against {Name(y)} on {y.champ.name}.");
            }
            foreach (var tm in sim.teams)
                foreach (var u in tm)
                {
                    var p = u.player; int m = p.mastery[u.champ.index];
                    if (m >= 85) lines.Add($"{Name(u)} has played a lot of {u.champ.name} - {m} mastery. Comfort pick.");
                    else if (m < 40) lines.Add($"{Name(u)} on {u.champ.name} is a surprise - only {m} mastery on it.");
                    if (p.sGames >= 3) lines.Add($"{Name(u)}: {p.sKills} kills and {p.sAssists} assists in {p.sGames} games this season.");
                    if (p.fans >= 3000) lines.Add($"{Name(u)} brings a big following - {p.fans:N0} fans tuned in for them.");
                    if (p.age <= 18) lines.Add($"Only {p.age}, {Name(u)} is one of the youngest on the stage today.");
                    else if (p.age >= 28) lines.Add($"{Name(u)}, {p.age} now, the veteran presence for {TeamT(u.team)}.");
                    if (p.mvps >= 10) lines.Add($"{Name(u)} has {p.mvps} MVPs in their career - one to watch.");
                }
            var fresh = lines.Where(l => !casterSaid.Contains(l)).ToList();
            if (fresh.Count == 0) { casterSaid.Clear(); fresh = lines; }
            string pick = fresh[crng.Next(fresh.Count)];
            casterSaid.Add(pick);
            return pick;
        }

        /// <summary>Talk when nothing's happening: the state of the game, farm, the next objective, someone on a streak.</summary>
        void Filler(MatchSim sim)
        {
            int a = series.MySide, b = 1 - a;
            // early on, before anything has happened, the caster talks about the players (2026-11-25, user: "caster
            // doesn't need to say dead even game 20 secs in, talk about players until a kill or a good amount of time")
            if ((casterKills == 0 && sim.time < 300f) || sim.time < 150f) { Say(PlayerTalk(sim), 1, 5f); return; }
            float gd = sim.TeamGold(a) - sim.TeamGold(b);
            var all = sim.teams[0].Concat(sim.teams[1]).ToList();
            var farmer = all.OrderByDescending(u => u.cs).First();
            var hot = all.OrderByDescending(u => streak.TryGetValue(u, out var s) ? s : 0).First();
            int hotN = streak.TryGetValue(hot, out var hs) ? hs : 0;
            var drake = sim.camps.FirstOrDefault(c => c.def.kind == CampKind.Drake);
            var options = new List<string>();
            if (Mathf.Abs(gd) > 1500f) { int lead = gd > 0 ? a : b; options.Add($"{TeamT(lead)} are {Mathf.Abs(gd) / 1000f:0.0}k gold ahead. {(sim.time > 900 ? "Can they close it?" : "Plenty of game left though.")}"); }
            else if (sim.time > 480f) options.Add(Pick("Dead even on gold - this one could go either way.", "Nothing between these teams right now.", "Very tight game so far."));
            else options.Add(PlayerTalk(sim));
            options.Add($"{Name(farmer)} is farming well: {farmer.cs} CS at {(int)sim.time / 60} minutes.");
            if (hotN >= 3) options.Add($"Keep an eye on {Name(hot)} - {hotN} kills without dying.");
            if (drake != null && !drake.up && drake.respawnAt - sim.time < 45f && drake.respawnAt > sim.time) options.Add($"Drake is back in {Mathf.CeilToInt(drake.respawnAt - sim.time)} seconds, both teams will want vision there.");
            if (sim.towersTaken[0] + sim.towersTaken[1] == 0 && sim.time > 600f) options.Add("Still no towers down - very careful play from both sides.");
            if (sim.drakesTaken[a] + sim.drakesTaken[b] > 0) options.Add($"Drakes: {TeamT(a)} {sim.drakesTaken[a]}, {TeamT(b)} {sim.drakesTaken[b]}.");
            Say(options[crng.Next(options.Count)], 1, 4f);
        }
    }
}
