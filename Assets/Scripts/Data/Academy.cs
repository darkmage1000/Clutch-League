using System.Linq;
using UnityEngine;

namespace ClutchLeague
{
    /// <summary>
    /// The academy (2026-11-25, user: "academy team"): your club's development squad, up to Size players aged MaxAge
    /// or younger, kept in TeamData.academy. They belong to your club (teamIdx = yours) but aren't on the main roster:
    /// they don't play league games, can't be bought, and are paid WageMul of a normal salary. Every week they train
    /// like the main roster (your coaches and facilities), and in the regular season they play an academy league game
    /// against a region academy of their level: a win is a little extra growth (GameGrowth of a training week) on top.
    /// Call up (to the bench, if there's room), send down (a bench player MaxAge or younger) or release them.
    /// Free agents MaxAge or younger can be signed straight to the academy.
    /// </summary>
    public static class Academy
    {
        public const int Size = 5, MaxAge = 21;
        public const float WageMul = 0.4f, GameGrowth = 0.35f;
        static LeagueSave S => League.S;

        public static TeamData Mine => League.Mine;
        public static bool Full => Mine.academy.Count >= Size;
        public static int Wage(PlayerData p) => Mathf.Max(5, Mathf.RoundToInt(Transfers.Ask(p, S.myTeam) * WageMul));

        public static bool CanSign(PlayerData p, out string why)
        {
            why = "";
            if (p.teamIdx >= 0 || p.retired) { why = "Only free agents."; return false; }
            if (p.age > MaxAge) { why = $"Academy players are {MaxAge} or younger."; return false; }
            if (Full) { why = $"The academy is full ({Size})."; return false; }
            if (!Business.Affordable(S.myTeam, 0, Wage(p), 0, out why)) return false;
            return true;
        }

        public static void Sign(PlayerData p)
        {
            p.teamIdx = S.myTeam; p.salary = Wage(p); p.contractYears = 2; p.loyalty = 55;
            Mine.academy.Add(p.id);
            League.Note($"{p.name} joins your academy ({Champions.SlotName[p.position]}, age {p.age}).");
        }

        public static bool CallUp(PlayerData p, out string why)
        {
            why = "";
            if (Mine.roster.Count >= League.RosterMax) { why = $"The main roster is full ({League.RosterMax})."; return false; }
            Mine.academy.Remove(p.id); Mine.roster.Add(p.id);
            p.salary = Mathf.Max(p.salary, Transfers.Ask(p, S.myTeam));
            League.Note($"{p.name} is called up from the academy.");
            return true;
        }

        public static bool SendDown(PlayerData p, out string why)
        {
            why = "";
            int i = Mine.roster.IndexOf(p.id);
            if (i < League.TeamSize) { why = "Only bench players can be sent down."; return false; }
            if (p.age > MaxAge) { why = $"Only players {MaxAge} or younger."; return false; }
            if (Full) { why = "The academy is full."; return false; }
            Mine.roster.Remove(p.id); Mine.academy.Add(p.id);
            p.salary = Wage(p);
            League.Note($"{p.name} is sent down to the academy.");
            return true;
        }

        public static void Release(PlayerData p) { Mine.academy.Remove(p.id); p.teamIdx = -1; League.Note($"{p.name} leaves your academy."); }

        /// <summary>Weekly (League.EndWeek): training, and in the regular season an academy league game.</summary>
        public static void Week(float coaching, System.Random r)
        {
            var me = Mine;
            me.academy.RemoveAll(id => League.P(id).retired || League.P(id).teamIdx != S.myTeam);
            if (me.academy.Count == 0) return;
            foreach (var id in me.academy) Growth.Tracked(League.P(id), coaching, r);
            if (S.phase != 0) return;
            float ours = (float)me.academy.Average(id => League.P(id).Overall);
            float theirs = Regions.Base[me.region] - 22f + (float)(r.NextDouble() * 16 - 8);
            float p = 1f / (1f + Mathf.Exp(-(ours - theirs) / 6f)) * Mathf.Min(1f, me.academy.Count / (float)League.TeamSize);
            bool won = r.NextDouble() < p;
            if (won) { me.academyW++; foreach (var id in me.academy) Growth.Week(League.P(id), coaching * GameGrowth, r); }
            else me.academyL++;
        }
    }
}
