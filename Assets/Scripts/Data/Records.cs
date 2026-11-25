using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ClutchLeague
{
    [Serializable]
    public class RecordEntry
    {
        public string key, who, team, vs, champ;
        public float value;
        public int season;
    }

    [Serializable]
    public class HallEntry
    {
        public string name, team;
        public int position, inducted, retiredAge, games, kills, deaths, assists, mvps, titles, myClub;
        public float peak, legacy;
    }

    /// <summary>
    /// The record book and the Hall of Fame (2026-11-25, user: "record book and hall of fame").
    ///   Single-game records (`Books`) from every game played in full (your league and your own games - the rest of
    ///     the world is decided by team strength and has no box scores): most kills / assists / champion damage / CS,
    ///     best CS a minute (15+ minute games), the fastest win, the longest game, most kills by a team, the biggest
    ///     comeback (largest gold deficit a winner overturned). A new record makes the news.
    ///   Career leaders are read live from every player, retired included (games, kills, assists, MVPs, titles).
    ///   Titles: every player on a roster that wins a regional title, Worlds, the Challenger Cup or a Contenders Cup
    ///     gets one (PlayerData.titles; League.AwardTitle).
    ///   Hall of Fame: when a player retires, Legacy() = games x0.15 + kills x0.04 + assists x0.02 + MVPs x1 + titles
    ///     x12 + 20 for a peak overall of 90+ (10 for 85+); HallBar (150) or more and they're inducted - a long, great
    ///     career (stars at 24 sit around 80-95; a ten-season star career is ~250).
    /// </summary>
    public static class Records
    {
        public const float HallBar = 150f;
        static LeagueSave S => League.S;

        public static readonly (string key, string name, bool higher, string unit)[] Books =
        {
            ("kills", "Most kills in a game", true, ""), ("assists", "Most assists in a game", true, ""),
            ("damage", "Most champion damage in a game", true, ""), ("cs", "Most CS in a game", true, ""),
            ("csmin", "Best CS per minute (15+ min)", true, "/min"), ("teamkills", "Most kills by a team", true, ""),
            ("fastest", "Fastest win", false, "min"), ("longest", "Longest game", true, "min"),
            ("comeback", "Biggest comeback (gold deficit)", true, "k"),
        };

        public static RecordEntry Get(string key) => S.records.FirstOrDefault(r => r.key == key);

        static void Try(string key, float value, string who, string team, string vs, string champ, bool higher)
        {
            var cur = Get(key);
            if (cur != null && (higher ? value <= cur.value : value >= cur.value)) return;
            var name = Books.First(b => b.key == key).name;
            if (cur == null) { cur = new RecordEntry { key = key }; S.records.Add(cur); }
            else if (cur.season < S.season) League.Note($"NEW RECORD - {name}: {Show(key, value)} by {who} ({team}), beating {Show(key, cur.value)} by {cur.who} (season {cur.season}).");   // the book's first season fills quietly
            cur.value = value; cur.who = who; cur.team = team; cur.vs = vs; cur.champ = champ; cur.season = S.season;
        }

        public static string Show(string key, float v) => key == "fastest" || key == "longest" ? $"{(int)v / 60}:{(int)v % 60:00}"
            : key == "csmin" ? $"{v:0.0}" : key == "comeback" ? $"{v / 1000f:0.0}k" : $"{v:0}";

        /// <summary>Checks a finished game (blue = team on side 0, red = side 1) against the book.</summary>
        public static void Check(MatchSim sim, int blue, int red)
        {
            if (sim == null || S.records == null) return;
            int[] tm = { blue, red };
            float mins = sim.time / 60f;
            for (int side = 0; side < 2; side++)
            {
                string tag = League.T(tm[side]).tag, vs = League.T(tm[1 - side]).tag;
                foreach (var u in sim.teams[side])
                {
                    Try("kills", u.kills, u.player.name, tag, vs, u.champ.name, true);
                    Try("assists", u.assists, u.player.name, tag, vs, u.champ.name, true);
                    Try("damage", u.dmgDealt, u.player.name, tag, vs, u.champ.name, true);
                    Try("cs", u.cs, u.player.name, tag, vs, u.champ.name, true);
                    if (mins >= 15f) Try("csmin", u.cs / mins, u.player.name, tag, vs, u.champ.name, true);
                }
                Try("teamkills", sim.score[side], League.T(tm[side]).name, tag, vs, "", true);
            }
            int w = sim.winner;
            string wt = League.T(tm[w]).name, wtag = League.T(tm[w]).tag, ltag = League.T(tm[1 - w]).tag;
            Try("fastest", sim.time, wt, wtag, ltag, "", false);
            Try("longest", sim.time, wt, wtag, ltag, "", true);
            float worst = 0;
            foreach (var g in sim.goldDiff) { float mine = w == 0 ? g : -g; if (mine < worst) worst = mine; }
            if (worst < -1000f) Try("comeback", -worst, wt, wtag, ltag, "", true);
        }

        public static float Legacy(PlayerData p) => p.games * 0.15f + p.kills * 0.04f + p.assists * 0.02f + p.mvps * 1f + p.titles * 12f
            + (p.peakOvr >= 90f ? 20f : p.peakOvr >= 85f ? 10f : 0f);

        /// <summary>A player retires: into the Hall of Fame if the career is good enough.</summary>
        public static void Retire(PlayerData p, int lastTeam)
        {
            float lg = Legacy(p);
            if (lg < HallBar || S.hall.Any(h => h.name == p.name)) return;
            S.hall.Add(new HallEntry
            {
                name = p.name, team = lastTeam >= 0 ? League.T(lastTeam).tag : "-", position = p.position, inducted = S.season, retiredAge = p.age,
                games = p.games, kills = p.kills, deaths = p.deaths, assists = p.assists, mvps = p.mvps, titles = p.titles, peak = p.peakOvr, legacy = lg,
                myClub = lastTeam == S.myTeam ? 1 : 0,
            });
            League.Note($"HALL OF FAME: {p.name} ({Champions.SlotName[p.position]}) is inducted - {p.titles} titles, peak {p.peakOvr:0}.");
        }
    }
}
