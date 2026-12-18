// AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Nisanur.
// Settings rows: the label turns signal amber while its control is selected; mouse hover selects it,
// so mouse and keyboard always agree on the active row (same idea as MenuItemFx).
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Clink.UI
{
    public class SelectTint : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
    {
        public Text label;
        public Text value;

        public void OnSelect(BaseEventData e) { Paint(true); }
        public void OnDeselect(BaseEventData e) { Paint(false); }

        public void OnPointerEnter(PointerEventData e)
        {
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != gameObject)
                EventSystem.current.SetSelectedGameObject(gameObject);
        }

        void OnEnable() { Paint(EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject); }

        void Paint(bool on)
        {
            if (label != null) label.color = on ? Palette.Signal : Palette.Paper.A(0.82f);
            if (value != null) value.color = on ? Palette.Signal : Palette.Muted;
        }
    }
}
