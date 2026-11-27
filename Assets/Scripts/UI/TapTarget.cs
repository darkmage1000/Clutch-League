using UnityEngine;

namespace ClutchLeague
{
    /// <summary>A HUD element that does something when tapped, without being a Button (cards keep the HUD opacity).</summary>
    public class TapTarget : MonoBehaviour, UnityEngine.EventSystems.IPointerClickHandler
    {
        public System.Action onTap;
        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData e) => onTap?.Invoke();
    }
}
