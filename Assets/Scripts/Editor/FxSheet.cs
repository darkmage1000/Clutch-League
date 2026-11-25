using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace ClutchLeague.EditorTools
{
    /// <summary>
    /// Ability effect contact sheets (Play mode, after UiShot.TestMatch): stages abilities side by side on the map,
    /// each as the event its kind sends (zone landing, nova, cone, beam, dash...), runs the effects `t` seconds and
    /// renders the camera to Previews/Abilities/&lt;file&gt;.png with the ability names under them.
    /// </summary>
    public static class FxSheet
    {
        const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;

        public static string Stage(string names, string file, float t = 0.3f, int cols = 5)
        {
            var view = UiShot.View;
            var vfx = (Vfx)typeof(MatchView).GetField("vfx", BF).GetValue(view);
            var sim = view.sim;
            System.Func<Vector2, Vector3> W = q => view.W(q);
            vfx.Clear();
            var abs = new List<AbilityDef>(); var owners = new List<Unit>();
            foreach (var n in names.Split(','))
            {
                string name = n.Trim();
                foreach (var c in Champions.All)
                    foreach (var a in new[] { c.skill, c.skill2, c.ult })
                        if (a != null && a.name == name) { abs.Add(a); owners.Add(null); goto found; }
                found:;
            }
            Unit any = sim.teams[0][0], foe = sim.teams[1][0];
            var champOf = new Dictionary<AbilityDef, ChampDef>();
            foreach (var c in Champions.All) foreach (var a in new[] { c.skill, c.skill2, c.ult }) if (a != null) champOf[a] = c;
            Vector2 centre = any.pos;
            float gap = 9f;
            int rows = (abs.Count + cols - 1) / cols;
            var labels = new List<GameObject>();
            for (int i = 0; i < abs.Count; i++)
            {
                var ab = abs[i];
                Vector2 p = centre + new Vector2((i % cols - (cols - 1) * 0.5f) * gap, -((i / cols) - (rows - 1) * 0.5f) * gap * 0.75f);
                var savedChamp = any.champ;
                bool ult = champOf[ab].ult == ab;
                any.champ = champOf[ab];
                float r = Mathf.Max(1.6f, ab.radius);
                var e = new SimEvent { a = p, b = p + new Vector2(4f, 0), x = any, y = foe, ab = ab, r = r, v = ult ? 1 : 0 };
                var cast = e; cast.type = Ev.Cast;
                switch (ab.kind)
                {
                    case AbKind.Zone: e.v = 0.2f; vfx.OnZone(e); vfx.Tick(0.2f); vfx.OnDetonate(e); break;
                    case AbKind.Cone: e.v = ab.arc; e.b = p + new Vector2(Mathf.Max(2.5f, ab.radius), 0); vfx.OnCone(e); break;
                    case AbKind.Beam: e.r = ab.width; e.a = p - new Vector2(2.5f, 0); e.b = p + new Vector2(3f, 0); vfx.OnBeam(e); break;
                    case AbKind.Global: e.crit = true; vfx.OnBeam(e); break;
                    case AbKind.Chain: e.a = p - new Vector2(2.5f, 0); e.b = p + new Vector2(2f, 0); vfx.OnChain(e); break;
                    case AbKind.Shot: case AbKind.Hook: vfx.OnShotHit(e); break;
                    case AbKind.Dash: case AbKind.Sweep: case AbKind.Tumble: case AbKind.Leap:
                        e.a = p - new Vector2(2.5f, 0); e.b = p + new Vector2(2f, 0); vfx.OnDash(e);
                        if (ab.kind == AbKind.Leap) vfx.OnNova(e);
                        break;
                    case AbKind.Blink: e.a = p - new Vector2(2.5f, 0); e.b = p + new Vector2(1.5f, 0); any.lastAb = ab; vfx.OnBlink(e); break;
                    case AbKind.Heal: case AbKind.Shield:
                        e.y = any; if (ab.kind == AbKind.Heal) vfx.OnHeal(e); else vfx.OnShield(e);
                        if (ab.radius > 0) vfx.OnNova(e);
                        break;
                    case AbKind.Execute: cast.y = foe; foe.pos = p; vfx.OnCast(cast); break;
                    case AbKind.Buff: case AbKind.Stasis: any.pos = p; vfx.OnCast(cast); break;
                    default: vfx.OnNova(e); break;
                }
                if (ab.kind != AbKind.Execute && ab.kind != AbKind.Buff && ab.kind != AbKind.Stasis) { cast.a = p; vfx.OnCast(cast); }
                any.champ = savedChamp;
                var lab = new GameObject("lab"); var tm = lab.AddComponent<TextMesh>();
                tm.font = U.Font; tm.text = ab.name + (ult ? " (R)" : ""); tm.fontSize = 64; tm.characterSize = 0.045f; tm.anchor = TextAnchor.MiddleCenter; tm.color = Color.white;
                lab.GetComponent<MeshRenderer>().sharedMaterial = U.Font.material; lab.GetComponent<MeshRenderer>().sortingOrder = 5000;
                lab.transform.position = W(p) + new Vector3(0, -1.6f, -0.5f);
                labels.Add(lab);
            }
            for (float k = 0; k < t; k += 1f / 30f) vfx.Tick(1f / 30f);
            var cam = Camera.main;
            var saved = cam.transform.position; float savedSize = cam.orthographicSize;
            var mid = W(centre);
            cam.transform.position = new Vector3(mid.x, mid.y, saved.z);
            cam.orthographicSize = Mathf.Max(rows * gap * 0.75f * 0.62f, cols * gap / cam.aspect * 0.55f);
            int w = 1600, h = 900;
            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            cam.targetTexture = null; RenderTexture.active = null;
            cam.transform.position = saved; cam.orthographicSize = savedSize;
            foreach (var l in labels) Object.DestroyImmediate(l);
            System.IO.Directory.CreateDirectory("Previews/Abilities");
            string path = "Previews/Abilities/" + file + ".png";
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.Destroy(rt);
            return path + " (" + abs.Count + ")";
        }
    }
}
