using System;
using UnityEngine;
using UnityEngine.UI;

namespace ClutchLeague
{
    /// <summary>Code-built uGUI helpers. Everything is made at runtime: no prefabs, no inspector wiring.</summary>
    public static partial class U
    {
        public static Font Font;
        public static Sprite Rounded, Circle, Ring, Soft, Square, Tri, Grad;
        static Sprite crest;
        /// <summary>The Clutch League crest (Resources/UI/crest.png, made by Tools/make_icon.py), or null.</summary>
        public static Sprite Crest
        {
            get
            {
                if (crest == null) { var tx = Resources.Load<Texture2D>("UI/crest"); if (tx != null) crest = Sprite.Create(tx, new UnityEngine.Rect(0, 0, tx.width, tx.height), new Vector2(0.5f, 0.5f), 100f); }
                return crest;
            }
        }

        // palette: arena night, court lights
        public static readonly Color Bg = new Color(0.055f, 0.06f, 0.085f);
        public static readonly Color Panel = new Color(0.1f, 0.11f, 0.155f, 0.9f);
        public static readonly Color Panel2 = new Color(0.15f, 0.165f, 0.215f, 0.98f);
        public static readonly Color Line = new Color(0.25f, 0.27f, 0.34f);
        public static readonly Color Text = new Color(0.93f, 0.94f, 0.97f);
        public static readonly Color Dim = new Color(0.62f, 0.66f, 0.74f);
        public static readonly Color Accent = new Color(1f, 0.74f, 0.2f);     // trophy gold
        public static readonly Color Blue = new Color(0.32f, 0.62f, 1f);
        public static readonly Color Red = new Color(1f, 0.38f, 0.4f);
        public static readonly Color Good = new Color(0.4f, 0.9f, 0.5f);
        public static readonly Color Btn = new Color(0.23f, 0.255f, 0.335f);

        public static void Init()
        {
            if (Font != null) return;
            // Inter for reading, Rajdhani (bold) for titles, buttons, tabs and numbers - see Resources/Fonts/FONTS.txt
            var builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Font = Resources.Load<Font>("Fonts/Inter-Regular") ?? builtin;
            Strong = Resources.Load<Font>("Fonts/Inter-SemiBold") ?? Font;
            Display = Resources.Load<Font>("Fonts/Rajdhani-Bold") ?? Strong;
            Rounded = MakeRounded(64, 16);
            Circle = MakeCircle(128, 0);
            Ring = MakeCircle(128, 7);
            Soft = MakeSoft(64);
            Square = MakeSquare();
            Tri = MakeTri(64);
            Grad = MakeGrad(64);
            StyleInit();
        }

        /// <summary>Vertical fade: opaque at the bottom, clear at the top (tint it; flip with a negative Y scale).</summary>
        static Sprite MakeGrad(int s)
        {
            var t = Tex(s); var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++) px[y * s + x] = new Color32(255, 255, 255, (byte)(Mathf.Pow(1f - (y + 0.5f) / s, 1.6f) * 255));
            t.SetPixels32(px); t.Apply(false, true);
            return Sprite.Create(t, new UnityEngine.Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        }

        // ---------------------------------------------------------------- sprites
        static Texture2D Tex(int s) => new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };

        static Sprite MakeRounded(int s, int r)
        {
            var t = Tex(s); var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, r, s - r), cy = Mathf.Clamp(y + 0.5f, r, s - r);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    px[y * s + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(r - d + 0.5f) * 255));
                }
            t.SetPixels32(px); t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
        }

        static Sprite MakeCircle(int s, float ring)
        {
            var t = Tex(s); var px = new Color32[s * s];
            float R = s * 0.5f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(R, R));
                    float a = Mathf.Clamp01(R - d);
                    if (ring > 0) a *= Mathf.Clamp01(d - (R - ring));
                    px[y * s + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            t.SetPixels32(px); t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        }

        static Sprite MakeSoft(int s)
        {
            var t = Tex(s); var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(s * 0.5f, s * 0.5f)) / (s * 0.5f);
                    float a = Mathf.Clamp01(1f - d); a *= a;
                    px[y * s + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            t.SetPixels32(px); t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        }

        static Sprite MakeSquare()
        {
            var t = Tex(4); var px = new Color32[16];
            for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
            t.SetPixels32(px); t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
        }

        static Sprite MakeTri(int s)
        {
            var t = Tex(s); var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    // arrow pointing +x
                    float fx = (x + 0.5f) / s, fy = Mathf.Abs((y + 0.5f) / s - 0.5f) * 2f;
                    float a = Mathf.Clamp01((1f - fx - fy * 0.95f) * s * 0.5f);
                    px[y * s + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            t.SetPixels32(px); t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        }

        // ---------------------------------------------------------------- layout
        public static RectTransform Rect(Transform parent, string name = "R")
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Anchor at a normalized point and place with a pixel offset and size.</summary>
        public static RectTransform At(this RectTransform rt, float ax, float ay, float x, float y, float w, float h, float px = 0.5f, float py = 0.5f)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(ax, ay);
            rt.pivot = new Vector2(px, py);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static RectTransform Fill(this RectTransform rt, float l = 0, float b = 0, float r = 0, float t = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
            return rt;
        }

        public static RectTransform Span(this RectTransform rt, float x0, float y0, float x1, float y1)
        {
            rt.anchorMin = new Vector2(x0, y0); rt.anchorMax = new Vector2(x1, y1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static LayoutElement Size(this Component c, float h, float w = -1, float flexW = -1)
        {
            var le = c.gameObject.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = h; le.minHeight = h;
            if (w >= 0) { le.preferredWidth = w; le.minWidth = w; }
            if (flexW >= 0) le.flexibleWidth = flexW;
            return le;
        }

        // ---------------------------------------------------------------- widgets
        public static Image Box(Transform parent, Color c, Sprite sp = null, string name = "Box")
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sp ?? Chamfer;
            img.type = img.sprite == Rounded || img.sprite == Chamfer || img.sprite == ChamferBtn ? Image.Type.Sliced : Image.Type.Simple;
            img.color = c;
            img.raycastTarget = false;
            // panels get a faint rim so cards read as cards on the dark background
            if (img.sprite == Chamfer && (c == Panel || c == Panel2))
            {
                var o = rt.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(1f, 1f, 1f, c == Panel ? 0.06f : 0.09f);
                o.effectDistance = new Vector2(1.5f, -1.5f);
                if (c == Panel)
                {
                    // a gold tick along the top edge, from the cut corner (HUD style)
                    var tick = Box(rt, new Color(Accent.r, Accent.g, Accent.b, 0.75f), Square, "Tick");
                    tick.rectTransform.At(0, 1, 16, -1, 70, 3, 0, 1);
                    tick.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;   // panels used as layout rows
                    tick.gameObject.AddComponent<UiTick>();   // only on wide panels, not small tiles
                }
            }
            return img;
        }

        /// <summary>A small stat chip: a dim caption over a value (the header and summary strips use these).</summary>
        public static Image Chip(Transform parent, string caption, string value, Color valueCol, int valueSize = 30)
        {
            var box = Box(parent, Panel2, null, "Chip");
            var cap = Label(box.transform, caption.ToUpper(), 17, Dim, TextAnchor.UpperLeft, FontStyle.Bold);
            cap.rectTransform.Fill(16, 0, 10, 8);
            var val = Label(box.transform, value, valueSize, valueCol, TextAnchor.LowerLeft, FontStyle.Bold);
            val.rectTransform.Fill(16, 8, 10, 0);
            return box;
        }

        public static Text Label(Transform parent, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleLeft, FontStyle st = FontStyle.Normal)
        {
            var rt = Rect(parent, "T");
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font; t.text = s; t.fontSize = size; t.color = c; t.alignment = a; t.fontStyle = st;
            if (st == FontStyle.Bold)
            {
                // bold titles / numbers in the display face (it runs small, so a size up); small bold text in Inter SemiBold
                if (size >= 24) { t.font = Display; t.fontSize = Mathf.RoundToInt(size * 1.15f); }
                else t.font = Strong;
                t.fontStyle = FontStyle.Normal;
            }
            if (t.font != Display) t.lineSpacing = 0.92f;   // Inter's lines are taller than the old font's; keep rows the height they were
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            return t;
        }

        /// <summary>One line that shrinks to fit its box (down to `min`) instead of wrapping onto what's below.</summary>
        public static Text Fit(Text t, int min)
        {
            t.resizeTextForBestFit = true; t.resizeTextMinSize = min; t.resizeTextMaxSize = t.fontSize;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        public static Button Button(Transform parent, string s, Action onClick, Color? col = null, int size = 30, Color? textCol = null)
        {
            var img = Box(parent, col ?? Btn, ChamferBtn, "Btn");
            img.raycastTarget = true;
            var shadow = img.gameObject.AddComponent<Shadow>(); shadow.effectColor = new Color(0, 0, 0, 0.45f); shadow.effectDistance = new Vector2(0, -4);
            img.gameObject.AddComponent<UiPress>();
            var b = img.gameObject.AddComponent<Button>();
            var cb = b.colors;
            cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f);
            cb.pressedColor = new Color(0.75f, 0.75f, 0.75f);
            cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            cb.fadeDuration = 0.06f;
            b.colors = cb;
            b.onClick.AddListener(() => { Sfx.Click(); onClick?.Invoke(); });
            var t = Label(img.transform, s, size, textCol ?? Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.rectTransform.Fill(8, 2, 8, 2);
            var tc = textCol ?? Text;
            if (tc.grayscale > 0.5f) { var ts = t.gameObject.AddComponent<Shadow>(); ts.effectColor = new Color(0, 0, 0, 0.55f); ts.effectDistance = new Vector2(0, -2); }
            if (col.HasValue && col.Value == Accent) AddShine(img);
            return b;
        }

        /// <summary>A text box (opens the phone keyboard on tap).</summary>
        public static InputField Input(Transform parent, string placeholder, string value, Action<string> onChange, int size = 36, int maxChars = 24)
        {
            var img = Box(parent, new Color(0.06f, 0.07f, 0.1f), null, "Input");
            img.raycastTarget = true;
            var field = img.gameObject.AddComponent<InputField>();
            var ph = Label(img.transform, placeholder, size, new Color(1, 1, 1, 0.25f), TextAnchor.MiddleLeft);
            ph.rectTransform.Fill(24, 4, 24, 4);
            ph.fontStyle = FontStyle.Italic;
            var tx = Label(img.transform, "", size, Text, TextAnchor.MiddleLeft);
            tx.rectTransform.Fill(24, 4, 24, 4);
            tx.supportRichText = false;
            field.textComponent = tx;
            field.placeholder = ph;
            field.characterLimit = maxChars;
            field.text = value ?? "";
            field.onValueChanged.AddListener(v => onChange?.Invoke(v));
            return field;
        }

        public static Image Bar(Transform parent, Color bg, Color fill, float v, out Image fillImg)
        {
            var back = Box(parent, bg, Square, "Bar");
            fillImg = Box(back.transform, fill, Square, "Fill");
            var rt = fillImg.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = new Vector2(Mathf.Clamp01(v), 1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return back;
        }

        public static void SetBar(Image fill, float v)
        {
            var rt = fill.rectTransform;
            rt.anchorMax = new Vector2(Mathf.Clamp01(v), 1);
        }

        public static HorizontalLayoutGroup Row(Transform parent, float spacing = 12, TextAnchor a = TextAnchor.MiddleLeft)
        {
            var rt = Rect(parent, "Row");
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing; h.childAlignment = a;
            h.childForceExpandHeight = true; h.childForceExpandWidth = false;
            h.childControlHeight = true; h.childControlWidth = true;
            return h;
        }

        public static VerticalLayoutGroup Column(Transform parent, float spacing = 10)
        {
            var rt = Rect(parent, "Col");
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; v.childAlignment = TextAnchor.UpperLeft;
            v.childForceExpandHeight = false; v.childForceExpandWidth = true;
            v.childControlHeight = true; v.childControlWidth = true;
            return v;
        }

        /// <summary>A vertical scrolling list. Returns the content transform to add rows to.</summary>
        public static RectTransform Scroll(Transform parent, out ScrollRect sr, float spacing = 10)
        {
            var view = Box(parent, new Color(0, 0, 0, 0.01f), Square, "Scroll");
            view.raycastTarget = true;
            sr = view.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 40;
            view.gameObject.AddComponent<RectMask2D>();
            var content = Rect(view.transform, "Content");
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            var v = content.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; v.padding = new RectOffset(4, 4, 4, 12);
            v.childForceExpandHeight = false; v.childForceExpandWidth = true;
            v.childControlHeight = true; v.childControlWidth = true;
            var f = content.gameObject.AddComponent<ContentSizeFitter>();
            f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.content = content;
            sr.viewport = view.rectTransform;
            return content;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }

        /// <summary>A champion's portrait on a round badge in its role colour (greyed when taken).</summary>
        public static Image Portrait(Transform parent, ChampDef c, float size, bool dim = false)
        {
            var bg = Box(parent, dim ? new Color(0.18f, 0.18f, 0.2f) : Color.Lerp(Champions.RoleColor[(int)c.role], Bg, 0.55f), Circle, "Portrait");
            bg.rectTransform.sizeDelta = new Vector2(size, size);
            var ring = Box(bg.transform, dim ? new Color(0.3f, 0.3f, 0.32f) : Champions.RoleColor[(int)c.role], Ring, "Ring");
            ring.rectTransform.Fill();
            var art = Box(bg.transform, dim ? new Color(0.45f, 0.45f, 0.45f, 0.8f) : Color.white, ChampArt.Portrait(c), "Art");
            art.type = Image.Type.Simple;
            art.preserveAspect = true;
            art.rectTransform.Fill(size * 0.04f, size * 0.04f, size * 0.04f, size * 0.02f);
            return bg;
        }

        public static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
        public static string Col(string s, Color c) => $"<color=#{Hex(c)}>{s}</color>";

        public static Color TierColor(string tier)
        {
            switch (tier)
            {
                case "S": return new Color(1f, 0.74f, 0.2f);
                case "A": return new Color(0.75f, 0.5f, 1f);
                case "B": return new Color(0.35f, 0.7f, 1f);
                case "C": return new Color(0.45f, 0.85f, 0.5f);
                default: return new Color(0.6f, 0.6f, 0.6f);
            }
        }
    }
}
