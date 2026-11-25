using UnityEngine;
using UnityEngine.UI;

namespace ClutchLeague
{
    /// <summary>
    /// Small ambient motion for menu art (title screen lights): the graphic's alpha breathes between `lo` and `hi`
    /// times its colour at start, and it can sway (rotation) and drift sideways. Unscaled time, so it runs in menus.
    /// </summary>
    /// <summary>A page coming in: fades from clear and rises 24 px over 0.22 s (unscaled time).</summary>
    public class UiFadeIn : MonoBehaviour
    {
        CanvasGroup g; RectTransform rt; Vector2 end; float t;
        void Start()
        {
            g = GetComponent<CanvasGroup>(); if (g == null) g = gameObject.AddComponent<CanvasGroup>();
            rt = (RectTransform)transform; end = rt.anchoredPosition;
            g.alpha = 0f; rt.anchoredPosition = end - new Vector2(0, 24);
        }
        void Update()
        {
            t += Time.unscaledDeltaTime / 0.22f;
            float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);
            g.alpha = k; rt.anchoredPosition = end - new Vector2(0, 24 * (1 - k));
            if (t >= 1f) Destroy(this);
        }
    }

    /// <summary>The gold tick on a panel's top edge: hidden once laid out if the panel is narrow (draft tiles, chips).</summary>
    public class UiTick : MonoBehaviour
    {
        void LateUpdate()
        {
            var p = (RectTransform)transform.parent;
            if (p.rect.width <= 1f) return;          // not laid out yet
            if (p.rect.width < 360f) gameObject.SetActive(false);
            Destroy(this);
        }
    }

    public class UiPulse : MonoBehaviour
    {
        public float speed = 0.6f, lo = 0.6f, hi = 1f, sway, drift, phase;
        Graphic g; Color baseCol; RectTransform rt; float baseRot; Vector2 basePos;

        void Start()
        {
            g = GetComponent<Graphic>(); rt = (RectTransform)transform;
            if (g != null) baseCol = g.color;
            baseRot = rt.localEulerAngles.z; basePos = rt.anchoredPosition;
        }

        void Update()
        {
            float t = Time.unscaledTime * speed + phase;
            float k = Mathf.Lerp(lo, hi, 0.5f + 0.5f * Mathf.Sin(t));
            if (g != null) g.color = new Color(baseCol.r, baseCol.g, baseCol.b, baseCol.a * k);
            if (sway != 0) rt.localEulerAngles = new Vector3(0, 0, baseRot + Mathf.Sin(t * 0.7f) * sway);
            if (drift != 0) rt.anchoredPosition = basePos + new Vector2(Mathf.Sin(t * 0.5f) * drift, 0);
        }
    }
}
