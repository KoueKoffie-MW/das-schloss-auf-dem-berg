using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Schloss
{
    /// <summary>Pointer down/up helper for the 2-second Parent Gate hold ring.</summary>
    public class ParentHoldTrigger : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public Action OnDown;
        public Action OnUp;

        public void OnPointerDown(PointerEventData eventData) => OnDown?.Invoke();
        public void OnPointerUp(PointerEventData eventData) => OnUp?.Invoke();
        public void OnPointerExit(PointerEventData eventData) => OnUp?.Invoke();
    }
}
