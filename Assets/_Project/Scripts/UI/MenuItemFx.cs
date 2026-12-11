// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Nisanur.
// Selected-state look for a menu row: amber text, left bar, small slide to the right.
// Mouse hover selects the row too, so mouse and keyboard always agree on which row is active.
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Clink.UI
{
    public class MenuItemFx : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
    {
        public Text label;
        public Image bar;
        public bool IsSelected { get; private set; }

        /// <summary>Raised when any menu row becomes selected (menus use it for the "clink" + sound ring).</summary>
        public static event Action<MenuItemFx> Selected;

        float amount; // 0 = idle, 1 = selected

        void OnEnable() { amount = IsSelected ? 1f : 0f; Apply(); }

        public void OnSelect(BaseEventData e)
        {
            IsSelected = true;
            Selected?.Invoke(this);
        }

        public void OnDeselect(BaseEventData e) { IsSelected = false; }

        public void OnPointerEnter(PointerEventData e)
        {
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != gameObject)
                EventSystem.current.SetSelectedGameObject(gameObject);
        }

        void Update()
        {
            float target = IsSelected ? 1f : 0f;
            amount = Mathf.MoveTowards(amount, target, Time.unscaledDeltaTime / 0.12f);
            Apply();
        }

        void Apply()
        {
            if (label == null || bar == null) return;
            float e = amount * amount * (3f - 2f * amount);
            label.color = Color.Lerp(Palette.Paper.A(0.82f), Palette.Signal, e);
            label.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(0f, 26f, e), 0f);
            bar.color = Palette.Signal.A(e);
            bar.rectTransform.sizeDelta = new Vector2(6f, 0f);
            bar.rectTransform.localScale = new Vector3(1f, Mathf.Lerp(0.3f, 1f, e), 1f);
        }
    }
}
