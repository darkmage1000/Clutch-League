using System.IO;
using System.Reflection;
using UnityEngine;

namespace ClutchLeague.EditorTools
{
    /// <summary>
    /// Screenshots of the menus while the editor isn't focused (the game view doesn't repaint then): renders the
    /// overlay canvas through the main camera into Previews/&lt;folder&gt;/&lt;name&gt;.png. Play mode only.
    /// Show(name) calls one of Game's private Show... methods first.
    /// </summary>
    public static class UiShot
    {
        const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;

        public static void Show(string method) => typeof(Game).GetMethod(method, BF).Invoke(Game.I, null);

        public static void Set(string field, object value) => typeof(Game).GetField(field, BF).SetValue(Game.I, value);

        /// <summary>
        /// Match screenshots: loads the save, plays the draft out with the AI against a team from your region and
        /// starts the match, skipping straight to `minutes`. Then Watch(...) runs the view frame by frame (1x speed,
        /// 30 fps) until the director's zoom reason matches (or `seconds` of game time pass).
        /// </summary>
        public static string TestMatch(float minutes = 7.5f)
        {
            if (!League.Load()) return "no save";
            var S = League.S; int me = S.myTeam, opp = -1;
            for (int i = 0; i < S.teams.Count; i++) if (i != me && S.teams[i].region == S.teams[me].region) { opp = i; break; }
            var series = new Series { f = new Fixture { a = me, b = opp } };
            series.firstPickTeam = me;
            typeof(Game).GetField("series", BF).SetValue(Game.I, series);
            League.AiSetLineup(opp);
            typeof(Game).GetMethod("StartDraft", BF).Invoke(Game.I, null);
            int guard = 0;
            while (!series.draft.Done && guard++ < 60) DraftAI.Step(series.draft);
            Game.I.StartMatch();
            var sim = series.sim;
            sim.recordEvents = false;
            while (sim.time < minutes * 60f && !sim.over) sim.Step();
            sim.recordEvents = true;
            Time.captureDeltaTime = 1f / 30f;
            View.speed = 1f;
            return $"{League.T(me).tag} v {League.T(opp).tag} at {sim.time / 60f:0.0} min";
        }

        public static MatchView View => (MatchView)typeof(Game).GetField("view", BF).GetValue(Game.I);

        public static string Watch(string reason, float seconds = 90f, float maxSize = 9f)
        {
            var v = View;
            var upd = typeof(MatchView).GetMethod("Update", BF);
            var hud = typeof(Game).GetMethod("TickMatchHud", BF);
            string log = "", last = null; int held = 0;
            for (int i = 0; i < seconds * 30; i++)
            {
                upd.Invoke(v, null);
                if (i % 3 == 0) hud.Invoke(Game.I, null);
                if (v.ZoomReason != last) { log += $"{i / 30}s:{(v.ZoomReason == "" ? "-" : v.ZoomReason)} "; last = v.ZoomReason; }
                bool hit = reason == null || (v.ZoomReason == reason && Camera.main.orthographicSize <= maxSize);
                if (hit) { if (++held > 25) break; } else held = 0;
            }
            hud.Invoke(Game.I, null);
            return log + $" size {Camera.main.orthographicSize:0.0}";
        }

        public static string Shot(string folder, string name)
        {
            var canvas = (Canvas)typeof(Game).GetField("canvas", BF).GetValue(Game.I);
            var cam = Camera.main;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 5;
            int w = Screen.width, h = Screen.height;
            var rt = new RenderTexture(w, h, 24);
            Canvas.ForceUpdateCanvases();
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            cam.targetTexture = null; RenderTexture.active = null;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Directory.CreateDirectory("Previews/" + folder);
            string p = "Previews/" + folder + "/" + name + ".png";
            File.WriteAllBytes(p, tex.EncodeToPNG());
            Object.DestroyImmediate(rt);
            return p;
        }
    }
}
