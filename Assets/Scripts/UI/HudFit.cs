using UnityEngine;
using UnityEngine.UI;

namespace ClutchLeague
{
    /// <summary>
    /// The match HUD in FULL SCREEN and its opacity (2026-11-25, user: "make all the ui addons fit full screen with an
    /// ability to choose how translucent it is - currently they go away if you swap to full screen").
    /// FULL SCREEN now keeps the cards, minimap, feed, plan lines and caster, and adds the side panels; FitHud makes
    /// room: the minimap at FullMiniScale, the side panels at FullSideScale hung under it, the STAT button above the
    /// left cards, the feed beside the right panel. HUD (next to HIGHLIGHTS) cycles the overlay's opacity through
    /// OpacitySteps, remembered in PlayerPrefs "hudOpacity"; the buttons always stay solid.
    /// </summary>
    public partial class Game
    {
        public static float FullMiniScale = 0.75f, FullSideScale = 0.84f, FullSideTop = 248f;
        static readonly float[] OpacitySteps = { 1f, 0.85f, 0.7f, 0.55f, 0.4f };
        static float hudOpacity = -1f;
        static float HudOpacity { get { if (hudOpacity < 0) hudOpacity = PlayerPrefs.GetFloat("hudOpacity", 1f); return hudOpacity; } }

        void HudOpacitySetup()
        {
            hud.opacity = U.Button(screen, "", () =>
            {
                int i = System.Array.FindIndex(OpacitySteps, x => Mathf.Approximately(x, HudOpacity));
                hudOpacity = OpacitySteps[(i + 1) % OpacitySteps.Length];
                PlayerPrefs.SetFloat("hudOpacity", hudOpacity);
                ApplyHudOpacity();
            }, U.Btn, 22);
            ((RectTransform)hud.opacity.transform).At(1, 0, -590, 168, 150, 64, 1, 0);
        }

        void FitHud()
        {
            if (hud == null) return;
            bool full = matchFull;
            if (hud.miniBg != null) hud.miniBg.localScale = Vector3.one * (full ? FullMiniScale : 1f);
            foreach (var p in hud.sidePanels)
            {
                bool left = p.anchorMin.x < 0.5f;
                // hang the panels from the top, under the minimap, scaled to clear the cards
                p.anchorMin = p.anchorMax = new Vector2(left ? 0 : 1, 1);
                p.pivot = new Vector2(left ? 0 : 1, 1);
                p.anchoredPosition = new Vector2(left ? 10 : -10, -FullSideTop);
                p.localScale = Vector3.one * FullSideScale;
            }
            if (hud.statBtn != null) { hud.statBtn.anchoredPosition = new Vector2(10, full ? 212 : 14); hud.statBtn.sizeDelta = new Vector2(SideW, full ? 52 : 64); }
            if (hud.feed != null) hud.feed.rectTransform.anchoredPosition = new Vector2(full ? -20 - SideW * FullSideScale - 14 : -20, -184);
            if (hud.opacity != null) ((RectTransform)hud.opacity.transform).anchoredPosition = new Vector2(-590, 168);
            ApplyHudOpacity();
        }

        /// <summary>The chosen opacity on everything that overlays the map (not the buttons).</summary>
        void ApplyHudOpacity()
        {
            if (hud == null) return;
            float a = HudOpacity;
            void Set(GameObject g)
            {
                if (g == null) return;
                if (g.GetComponent<Button>() != null) return;
                var cg = g.GetComponent<CanvasGroup>();
                if (cg == null) cg = g.AddComponent<CanvasGroup>();
                cg.alpha = a;
            }
            foreach (var g in hud.chrome) Set(g);
            foreach (var p in hud.sidePanels) Set(p.gameObject);
            if (casterBox != null) Set(casterBox.gameObject);
            if (hud.opacity != null) hud.opacity.GetComponentInChildren<Text>().text = $"HUD {Mathf.RoundToInt(a * 100)}%";
        }
    }
}
