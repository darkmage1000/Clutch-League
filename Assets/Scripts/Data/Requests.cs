using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ClutchLeague
{
    public enum ReqKind { PlayChamp, Start, Break, Train }

    [Serializable]
    public class PlayerRequest { public int player, kind, champ = -1, stat = -1, week, season; }

    /// <summary>
    /// Your players ask for things during the season; how you answer moves their loyalty.
    ///   Play my champion - an off-meta comfort pick. Granting is a promise for the next match week: keep it (+5) or
    ///                      break it (-8, worse than just saying no: -4).
    ///   Let me start     - a sub as good as the starter. Grant: they start (+6), the benched starter is put out (-3). Deny -6.
    ///   I need a break   - a tired starter. Grant: they sit out the next match (+5) and come back fresh. Deny: -5 and
    ///                      they play that week tired.
    ///   Train this       - a stat or champion as their training focus. Grant +3, deny -2.
    /// An unanswered request counts as a no when the week ends.
    /// </summary>
    public static class Requests
    {
        public const int MaxOpen = 2;
        static LeagueSave S => League.S;

        public static string Text(PlayerRequest q)
        {
            var p = League.P(q.player);
            switch ((ReqKind)q.kind)
            {
                case ReqKind.PlayChamp: return $"{p.name}: \"Let me play {Champions.Get(q.champ).name} next match. Nobody else plays it, but I'm good on it.\"";
                case ReqKind.Start: return $"{p.name}: \"I'm as good as {League.P(League.Mine.roster[p.position]).name}. Let me start.\"";
                case ReqKind.Break: return $"{p.name}: \"I'm running on empty. Can I sit out the next match?\"";
                default: return $"{p.name}: \"I want to work on {(q.champ >= 0 ? Champions.Get(q.champ).name : PlayerData.StatName[q.stat])} in training.\"";
            }
        }

        static void Loyal(PlayerData p, int d) => p.loyalty = Mathf.Clamp(p.loyalty + d, 0, 100);

        /// <summary>End of a season week: settle promises, rests and moods, deny what went unanswered, maybe ask something new.</summary>
        public static void Week(System.Random r)
        {
            if (S.myTeam < 0) return;
            var me = League.Mine;
            foreach (var id in me.roster)
            {
                var p = League.P(id);
                p.moodWeek = 0;
                if (p.restWeeks > 0 && --p.restWeeks == 0) p.moodWeek = 1;          // back from a break, fresh
                if (p.promiseChamp >= 0)
                {
                    if (p.promiseKept) { Loyal(p, 5); League.Note($"{p.name} got to play {Champions.Get(p.promiseChamp).name}. Loyalty up."); p.promiseChamp = -1; }
                    else if (--p.promiseWeeks <= 0) { Loyal(p, -8); League.Note($"You promised {p.name} {Champions.Get(p.promiseChamp).name} and didn't deliver. Loyalty down."); p.promiseChamp = -1; }
                    p.promiseKept = false;
                }
            }
            foreach (var q in S.requests.ToList()) Answer(q, false, true);
            if (S.phase > 1) return;
            // new requests
            foreach (var id in me.roster.OrderBy(_ => r.Next()))
            {
                if (S.requests.Count >= MaxOpen) break;
                var p = League.P(id);
                if (p.promiseChamp >= 0 || p.restWeeks > 0) continue;
                int idx = me.roster.IndexOf(id);
                bool starter = idx < League.TeamSize;
                var req = new PlayerRequest { player = id, week = S.week, season = S.season };
                if (!starter && p.age > 20 && p.Overall >= League.P(me.roster[p.position]).Overall - 2f && r.NextDouble() < 0.3) req.kind = (int)ReqKind.Start;
                else if (starter && S.week >= 3 && (p.age >= 25 || p[Stat.Focus] < 55) && r.NextDouble() < 0.06) req.kind = (int)ReqKind.Break;
                else if (starter && r.NextDouble() < 0.07)
                {
                    int c = Enumerable.Range(0, Champions.Count).Where(x => Champions.Get(x).Plays(idx) && p.mastery[x] >= 75 && League.MetaPower(x) < 1f)
                                      .OrderByDescending(x => p.mastery[x]).DefaultIfEmpty(-1).First();
                    if (c < 0) continue;
                    req.kind = (int)ReqKind.PlayChamp; req.champ = c;
                }
                else if (r.NextDouble() < 0.05)
                {
                    req.kind = (int)ReqKind.Train;
                    if (r.NextDouble() < 0.5) req.champ = p.TopChamps(4)[r.Next(4)];
                    else req.stat = (int)PlayerData.RoleStats(p.position).Take(3).OrderBy(st => p[st]).First();
                }
                else continue;
                S.requests.Add(req);
                League.Note($"{p.name} has a request (Home).");
            }
        }

        public static void Answer(PlayerRequest q, bool grant, bool timedOut = false)
        {
            S.requests.Remove(q);
            var p = League.P(q.player);
            var me = League.Mine;
            if (p.teamIdx != S.myTeam) return;
            if (timedOut) League.Note($"You never answered {p.name}.");
            switch ((ReqKind)q.kind)
            {
                case ReqKind.PlayChamp:
                    if (grant) { Loyal(p, 3); p.promiseChamp = q.champ; p.promiseWeeks = 2; p.promiseKept = false; }
                    else Loyal(p, -4);
                    break;
                case ReqKind.Start:
                    if (grant)
                    {
                        int at = me.roster.IndexOf(p.id), slot = p.position;
                        if (at >= League.TeamSize && slot < me.roster.Count)
                        {
                            var benched = League.P(me.roster[slot]);
                            League.SwapRoster(S.myTeam, at, slot);
                            Loyal(benched, -3);
                        }
                        Loyal(p, 6);
                    }
                    else Loyal(p, -6);
                    break;
                case ReqKind.Break:
                    if (grant) { Loyal(p, 5); p.restWeeks = 1; }
                    else { Loyal(p, -5); p.moodWeek = -1; }
                    break;
                default:
                    if (grant)
                    {
                        if (q.champ >= 0) { p.focus = PlayerData.StatCount; p.focusChamp = q.champ; }
                        else p.focus = q.stat;
                        Loyal(p, 3);
                    }
                    else Loyal(p, -2);
                    break;
            }
        }

        /// <summary>After one of your games: did a promised champion get played by that player?</summary>
        public static void CheckPromises(List<PlayerData> starters, int[] lineup)
        {
            for (int i = 0; i < starters.Count && i < lineup.Length; i++)
                if (starters[i].promiseChamp >= 0 && lineup[i] == starters[i].promiseChamp) starters[i].promiseKept = true;
        }
    }
}
