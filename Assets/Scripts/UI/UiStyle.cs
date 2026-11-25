using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ClutchLeague
{
    /// <summary>
    /// The game look shared by every screen: angled ("chamfered") panels with a soft top-to-bottom shade, bevelled
    /// buttons that press in, a shine that crosses the gold buttons, the arena backdrop behind the menus, and the
    /// hub's tab icons. Built in code at start-up like the rest of the UI (U.Init calls StyleInit).
    /// </summary>
    public static partial class U
    {
        public static Font Strong, Display;
        /// <summary>Panels and cards (cut corners top-left / bottom-right), buttons (cut corners and a bevel).</summary>
        public static Sprite Chamfer, ChamferBtn, Shine, Backdrop;

        static void StyleInit()
        {
            Chamfer = MakeChamfer(64, 13, 1f, 0.8f, false);
            ChamferBtn = MakeChamfer(64, 15, 1f, 0.82f, true);
            Shine = MakeShine(64);
            Backdrop = MakeBackdrop(480, 270);
        }

        /// <summary>
        /// A box with the top-left and bottom-right corners cut at 45 degrees, shaded lighter at the top. Buttons add a
        /// bright top edge and a dark bottom edge (a bevel). Sliced, so it stretches to any size.
        /// </summary>
        static Sprite MakeChamfer(int s, int cut, float top, float bottom, bool bevel)
        {
            var t = Tex(s); var px = new Color32[s * s];
            float inv = 1f / Mathf.Sqrt(2f);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float fx = x + 0.5f, fy = y + 0.5f;
                    float dTL = (fx + (s - fy) - cut) * inv;        // distance inside the top-left cut
                    float dBR = ((s - fx) + fy - cut) * inv;        // and the bottom-right one
                    float a = Mathf.Clamp01(Mathf.Min(dTL, dBR) + 0.5f);
                    float v = Mathf.Lerp(bottom, top, fy / s);
                    if (bevel)
                    {
                        if (fy > s - 3) v = 1f;                     // light catches the top edge
                        else if (fy < 4) v = 0.5f;                  // the bottom edge is in shadow
                        else v *= 0.9f;
                    }
                    byte g = (byte)(Mathf.Clamp01(v) * 255);
                    px[y * s + x] = new Color32(g, g, g, (byte)(a * 255));
                }
            t.SetPixels32(px); t.Apply(false, true);
            float b = cut + 3;
            return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        /// <summary>A soft diagonal streak of light (the shine that sweeps across gold buttons).</summary>
        static Sprite MakeShine(int s)
        {
            var t = Tex(s); var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Mathf.Abs((x - s * 0.5f) + (y - s * 0.5f) * 0.45f) / (s * 0.22f);
                    float a = Mathf.Clamp01(1f - d); a *= a;
                    px[y * s + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            t.SetPixels32(px); t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        }

        /// <summary>
        /// The menu backdrop: an arena at night - navy fading to violet round a bright middle, a faint hex grid,
        /// a warm floor glow and a dark vignette.
        /// </summary>
        static Sprite MakeBackdrop(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            Color navy = new Color(0.035f, 0.04f, 0.075f), violet = new Color(0.13f, 0.075f, 0.24f), floor = new Color(0.55f, 0.32f, 0.1f);
            float hexR = 13f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w, v = y / (float)h;
                    // light from the top middle
                    float dTop = Vector2.Distance(new Vector2(u, v * 0.62f), new Vector2(0.5f, 0.62f));
                    var c = Color.Lerp(navy, violet, Mathf.Clamp01(1f - dTop * 1.5f) * 0.9f);
                    // floor glow
                    float dFloor = Vector2.Distance(new Vector2(u, v * 2.2f), new Vector2(0.5f, -0.2f));
                    c += floor * Mathf.Clamp01(1f - dFloor) * 0.22f;
                    // hex grid (pointy hexagons): distance to the nearest cell centre vs its edge
                    float hx = x / (hexR * 1.732f), hy = y / (hexR * 1.5f);
                    int row = Mathf.FloorToInt(hy);
                    float off = (row & 1) == 1 ? 0.5f : 0f;
                    float best = 9f;
                    for (int dr = -1; dr <= 1; dr++)
                        for (int dc = -1; dc <= 1; dc++)
                        {
                            int rr = row + dr; float o = (rr & 1) == 1 ? 0.5f : 0f;
                            float cx = (Mathf.Floor(hx - o) + dc + 0.5f + o) * hexR * 1.732f, cy = (rr + 0.5f) * hexR * 1.5f;
                            float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                            if (d < best) best = d;
                        }
                    float edge = Mathf.Clamp01(1f - Mathf.Abs(best - hexR * 0.86f) / 1.1f);
                    c += new Color(0.5f, 0.6f, 1f) * edge * 0.045f * Mathf.Clamp01(1.2f - dTop);
                    // vignette
                    float dv = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f));
                    c *= Mathf.Lerp(1f, 0.55f, Mathf.Clamp01((dv - 0.35f) / 0.45f));
                    px[y * w + x] = new Color(c.r, c.g, c.b, 1f);
                }
            t.SetPixels32(px); t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>The arena backdrop filling `parent`, with two slow stage lights.</summary>
        public static Image Arena(Transform parent)
        {
            var bg = Box(parent, Color.white, Backdrop, "Backdrop");
            bg.type = Image.Type.Simple;
            bg.rectTransform.Fill();
            for (int k = 0; k < 2; k++)
            {
                var beam = Box(bg.transform, k == 0 ? new Color(0.45f, 0.6f, 1f, 0.07f) : new Color(1f, 0.7f, 0.3f, 0.06f), Soft, "Beam");
                beam.rectTransform.At(k == 0 ? 0.3f : 0.72f, 0.8f, 0, 0, 380, 1500);
                beam.rectTransform.localEulerAngles = new Vector3(0, 0, k == 0 ? -24 : 24);
                var p = beam.gameObject.AddComponent<UiPulse>(); p.speed = 0.3f; p.lo = 0.5f; p.hi = 1f; p.sway = 3f; p.phase = k * 2.5f;
            }
            return bg;
        }

        // ---------------------------------------------------------------- hub tabs
        static readonly System.Collections.Generic.Dictionary<string, Sprite> icons = new System.Collections.Generic.Dictionary<string, Sprite>();

        /// <summary>A white tab icon (home, roster, coaches, org, transfers, standings, champions, settings).</summary>
        public static Sprite TabIcon(string key)
        {
            if (icons.TryGetValue(key, out var sp)) return sp;
            var p = new ChampArt.Part();
            Color W = Color.white, D = new Color(0.25f, 0.25f, 0.3f);
            Vector2 V(float x, float y) => new Vector2(x, y);
            switch (key)
            {
                case "home":
                    p.Tri(V(-0.3f, 0.02f), V(0.3f, 0.02f), V(0, 0.3f), W, 0, false);
                    p.Box(V(0, -0.13f), V(0.21f, 0.16f), 0.02f, W, 0, 0, false);
                    p.Box(V(0, -0.19f), V(0.06f, 0.1f), 0.02f, D, 0, 0, false); break;
                case "roster":
                    p.Circle(V(-0.11f, 0.12f), 0.09f, W, 0, false); p.Box(V(-0.11f, -0.13f), V(0.13f, 0.13f), 0.08f, W, 0, 0, false);
                    p.Circle(V(0.13f, 0.08f), 0.075f, W, 0, false); p.Box(V(0.14f, -0.15f), V(0.11f, 0.11f), 0.07f, W, 0, 0, false); break;
                case "coaches":
                    p.Box(V(0, -0.02f), V(0.2f, 0.27f), 0.04f, W, 0, 0, false); p.Box(V(0, 0.25f), V(0.09f, 0.05f), 0.02f, D, 0, 0, false);
                    for (int i = 0; i < 3; i++) p.Line(V(-0.12f, 0.1f - i * 0.11f), V(0.12f, 0.1f - i * 0.11f), 0.018f, D); break;
                case "org":
                    p.Capsule(V(-0.18f, -0.3f), V(-0.18f, 0.3f), 0.025f, W, 0, false);
                    p.Quad(V(-0.16f, 0.28f), V(0.26f, 0.2f), V(0.2f, 0.06f), V(-0.16f, 0.02f), W, 0, false); break;
                case "transfers":
                    p.Capsule(V(-0.22f, 0.1f), V(0.14f, 0.1f), 0.03f, W, 0, false); p.Tri(V(0.12f, 0.2f), V(0.12f, 0f), V(0.28f, 0.1f), W, 0, false);
                    p.Capsule(V(0.22f, -0.12f), V(-0.14f, -0.12f), 0.03f, W, 0, false); p.Tri(V(-0.12f, -0.02f), V(-0.12f, -0.22f), V(-0.28f, -0.12f), W, 0, false); break;
                case "standings":
                    p.Box(V(0, 0.14f), V(0.17f, 0.14f), 0.08f, W, 0, 0, false);
                    p.Line(V(-0.17f, 0.2f), V(-0.26f, 0.1f), 0.025f, W); p.Line(V(0.17f, 0.2f), V(0.26f, 0.1f), 0.025f, W);
                    p.Box(V(0, -0.08f), V(0.035f, 0.1f), 0.01f, W, 0, 0, false); p.Box(V(0, -0.22f), V(0.14f, 0.045f), 0.02f, W, 0, 0, false); break;
                case "champions":
                    p.Capsule(V(-0.22f, -0.22f), V(0.2f, 0.24f), 0.03f, W, 0, false); p.Capsule(V(0.22f, -0.22f), V(-0.2f, 0.24f), 0.03f, W, 0, false);
                    p.Line(V(-0.24f, -0.08f), V(-0.08f, -0.24f), 0.028f, W); p.Line(V(0.24f, -0.08f), V(0.08f, -0.24f), 0.028f, W); break;
                case "soloq":
                    // a ranked emblem: a crest with two chevrons
                    p.Quad(V(-0.2f, 0.24f), V(0.2f, 0.24f), V(0.18f, -0.05f), V(-0.18f, -0.05f), W, 0, false);
                    p.Tri(V(-0.18f, -0.05f), V(0.18f, -0.05f), V(0, -0.29f), W, 0, false);
                    p.Line(V(-0.11f, 0.1f), V(0, 0.02f), 0.03f, D); p.Line(V(0, 0.02f), V(0.11f, 0.1f), 0.03f, D);
                    p.Line(V(-0.11f, -0.02f), V(0, -0.1f), 0.03f, D); p.Line(V(0, -0.1f), V(0.11f, -0.02f), 0.03f, D); break;
                case "settings":
                    Motifs.Draw(p, Motif.Gear, W, W, D, 1f); break;
                default:
                    p.Circle(Vector2.zero, 0.2f, W, 0, false); break;
            }
            sp = p.Bake(0f);
            icons[key] = sp;
            return sp;
        }

        /// <summary>
        /// A hub tab: icon and name on a bevelled plate. The open tab is gold, glows and points into the page.
        /// </summary>
        public static Button NavTab(Transform parent, string label, string icon, bool on, Action onClick)
        {
            var img = Box(parent, on ? Accent : new Color(0.12f, 0.135f, 0.19f, 0.94f), ChamferBtn, "Tab");
            img.type = Image.Type.Sliced;
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            var cb = b.colors; cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f); cb.pressedColor = new Color(0.8f, 0.8f, 0.8f); cb.fadeDuration = 0.06f; b.colors = cb;
            b.onClick.AddListener(() => onClick?.Invoke());
            img.gameObject.AddComponent<UiPress>();
            var sh = img.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.45f); sh.effectDistance = new Vector2(0, -4);
            Color fg = on ? Bg : new Color(0.8f, 0.84f, 0.92f);
            var ic = Box(img.transform, fg, TabIcon(icon), "Icon");
            ic.type = Image.Type.Simple; ic.preserveAspect = true;
            ic.rectTransform.At(0, 0.5f, 26, 0, 46, 46, 0, 0.5f);
            var t = Label(img.transform, label, 30, fg, TextAnchor.MiddleLeft, FontStyle.Bold);
            t.rectTransform.Fill(88, 2, 10, 2);
            if (on)
            {
                var notch = Box(img.transform, Accent, Tri, "Notch");
                notch.rectTransform.At(1, 0.5f, -2, 0, 20, 36, 0, 0.5f);
                AddShine(img);
            }
            else
            {
                var edge = Box(img.transform, new Color(1f, 1f, 1f, 0.05f), Square, "Edge");
                edge.rectTransform.At(0, 0.5f, 0, 0, 4, 60, 0, 0.5f);
            }
            return b;
        }

        /// <summary>A streak of light that crosses the image every few seconds (clipped to it).</summary>
        public static void AddShine(Image img)
        {
            // its own clipping box, so the image's other children (a tab's arrow) aren't clipped
            var clip = Rect(img.transform, "ShineClip");
            clip.Fill(4, 4, 4, 4);
            clip.gameObject.AddComponent<RectMask2D>();
            clip.SetAsFirstSibling();
            var s = Box(clip, new Color(1f, 1f, 1f, 0.35f), Shine, "Shine");
            s.type = Image.Type.Simple;
            s.rectTransform.anchorMin = new Vector2(0, 0); s.rectTransform.anchorMax = new Vector2(0, 1);
            s.rectTransform.sizeDelta = new Vector2(90, 30);
            s.gameObject.AddComponent<UiShine>();
        }
    }

    /// <summary>Buttons sink a little while pressed and spring back.</summary>
    public class UiPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        float target = 1f, cur = 1f;
        public void OnPointerDown(PointerEventData e) { var b = GetComponent<Selectable>(); if (b == null || b.interactable) target = 0.95f; }
        public void OnPointerUp(PointerEventData e) => target = 1f;
        public void OnPointerExit(PointerEventData e) => target = 1f;
        void Update()
        {
            if (Mathf.Abs(cur - target) < 0.001f) return;
            cur = Mathf.MoveTowards(cur, target, Time.unscaledDeltaTime * (target < cur ? 1.4f : 0.8f));
            transform.localScale = new Vector3(cur, cur, 1f);
        }
    }

    /// <summary>Moves a shine streak across its parent from left to right, then waits.</summary>
    public class UiShine : MonoBehaviour
    {
        public float period = 3.2f, cross = 0.7f;
        float t;
        RectTransform rt, parent;
        void Start() { rt = (RectTransform)transform; parent = (RectTransform)transform.parent; t = UnityEngine.Random.Range(0f, period); }
        void Update()
        {
            t += Time.unscaledDeltaTime;
            if (t > period) t -= period;
            float k = t / cross;
            float w = parent.rect.width;
            rt.anchoredPosition = new Vector2(Mathf.Lerp(-120f, w + 120f, Mathf.Clamp01(k)), 0);
        }
    }
}
