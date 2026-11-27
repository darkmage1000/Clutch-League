using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ClutchLeague
{
    /// <summary>
    /// Follow a champion (2026-11-27, user: "let me tap a player in watch mode and keep the focus on them").
    /// Tap a champion on the map (or their card / side-panel row, see MatchScreen) and the camera stays on them -
    /// through fights, deaths and respawns - with a pulsing ring under their feet. The director's zoom still works
    /// round them (in FULL SCREEN it comes in to the normal view). Tap them again, the FOLLOWING chip or the minimap
    /// to let go. A tap only counts when it starts and ends on the map (not on a button, the minimap or a card) and
    /// hardly moves; it picks the nearest champion you can see within FollowTapReach (more when zoomed out).
    /// </summary>
    public partial class MatchView
    {
        public Unit followed;
        public static float FollowTapReach = 1.7f;
        SpriteRenderer followRing;
        Vector2 tapDown; bool tapping;
        static readonly List<RaycastResult> uiHits = new List<RaycastResult>();

        public void Follow(Unit u)
        {
            followed = u == null || followed == u ? null : u;
            camHold = 0; directorT = 0;
            if (followed != null) camFocus = followed.pos;
        }

        void TickFollow(float dt)
        {
            if (cam != null)
            {
                if (Input.GetMouseButtonDown(0)) { tapping = !OverUi(Input.mousePosition); tapDown = Input.mousePosition; }
                if (Input.GetMouseButtonUp(0) && tapping)
                {
                    tapping = false;
                    if (((Vector2)Input.mousePosition - tapDown).magnitude < 30f * Screen.height / 1080f) TapAt(Input.mousePosition);
                }
            }
            // the ring under the champion being followed
            if (followRing == null)
            {
                followRing = Sprite(U.Ring, Color.white, -3, null, "follow");
                followRing.gameObject.SetActive(false);
            }
            bool show = followed != null && followed.alive && views.ContainsKey(followed);
            if (!show && followRing.transform.parent != root) followRing.transform.SetParent(root, false);
            followRing.gameObject.SetActive(show);
            if (show)
            {
                var v = views[followed];
                float p = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
                // inside the champion's sorting group, just above its team ring
                if (followRing.transform.parent != v.t) { followRing.transform.SetParent(v.t, false); followRing.transform.localPosition = Vector3.zero; }
                followRing.transform.localScale = new Vector3(2.1f + 0.25f * p, 0.8f + 0.1f * p, 1);
                followRing.color = new Color(1f, 0.85f, 0.3f, 0.55f + 0.4f * p);
            }
        }

        public void TapAt(Vector2 screen)
        {
            Vector2 at = FromWorld(cam.ScreenToWorldPoint(screen));
            float reach = Mathf.Max(FollowTapReach, zoomShown * 0.13f);
            Unit best = null; float bd = reach * reach;
            foreach (var t in sim.teams)
                foreach (var c in t)
                {
                    if (!c.alive || (showFog && c.team != mineTeam && !c.seen[mineTeam])) continue;
                    // the body is drawn a little above the feet
                    float d = Mathf.Min((c.pos - at).sqrMagnitude, (c.pos + FromWorld(new Vector2(0, 0.8f)) - at).sqrMagnitude);
                    if (d < bd) { bd = d; best = c; }
                }
            if (best != null) { Follow(best); Sfx.Click(); }
        }

        /// <summary>Did the pointer land on something on the HUD that takes taps (a button, the minimap, a card)?</summary>
        static bool OverUi(Vector2 pos)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            uiHits.Clear();
            es.RaycastAll(new PointerEventData(es) { position = pos }, uiHits);
            foreach (var h in uiHits)
            {
                var g = h.gameObject;
                if (g.GetComponentInParent<Selectable>() != null || g.GetComponentInParent<IPointerDownHandler>() != null
                    || g.GetComponentInParent<IPointerClickHandler>() != null || g.GetComponentInParent<IDragHandler>() != null) return true;
            }
            return false;
        }
    }
}
