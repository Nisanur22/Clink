// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Nisanur.
// Builds the uGUI elements in code (no TextMeshPro setup needed).
// Look: lab steel, hazard orange (the lab's wall stripes), signal amber for the selected item (the pressure plate
// colour) and Listener cyan for sound rings. Font: Chakra Petch (SIL Open Font License, Google Fonts repo),
// in Resources/UI; falls back to Unity's built-in font if missing.
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Clink.UI
{
    public static class Palette
    {
        public static readonly Color Steel = Hex(0x1C252D);
        public static readonly Color Hazard = Hex(0xF0731E);
        public static readonly Color Signal = Hex(0xFFC23A);
        public static readonly Color Listener = Hex(0x74E0F5);
        public static readonly Color Paper = Hex(0xE9EEF2);
        public static readonly Color Muted = Hex(0x9AA8B4);
        public static readonly Color Alarm = Hex(0xE5392B);

        public static Color Hex(int rgb, float a = 1f)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);
        }

        public static Color A(this Color c, float a) { c.a = a; return c; }
    }

    public static class UIFactory
    {
        static Font regular, bold;

        public static Font Font
        {
            get
            {
                if (regular == null) regular = Resources.Load<Font>("UI/ChakraPetch-Medium");
                if (regular == null) regular = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return regular;
            }
        }

        public static Font Bold
        {
            get
            {
                if (bold == null) bold = Resources.Load<Font>("UI/ChakraPetch-Bold");
                return bold != null ? bold : Font;
            }
        }

        public static Canvas Canvas(string name, int order)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            c.pixelPerfect = true; // snap UI to whole pixels: sharper text
            var s = go.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080);
            s.matchWidthOrHeight = 0.5f;
            EnsureEventSystem();
            return c;
        }

        public static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Object.DontDestroyOnLoad(es);
        }

        public static RectTransform Panel(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = color.a > 0.5f; // full-screen dimmers block clicks; light tints don't
            return rt;
        }

        /// <summary>Horizontal gradient (left colour → right colour) as a full-rect image.</summary>
        public static RawImage Gradient(Transform parent, string name, Color left, Color right, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var tex = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 64; x++)
            {
                float t = x / 63f;
                tex.SetPixel(x, 0, Color.Lerp(left, right, t * t * (3f - 2f * t)));
            }
            tex.Apply();
            var ri = go.GetComponent<RawImage>();
            ri.texture = tex;
            ri.raycastTarget = false;
            return ri;
        }

        public static Text Text(Transform parent, string name, string text, int size, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 boxSize, bool isBold = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Outline));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = boxSize;
            var t = go.GetComponent<Text>();
            t.font = isBold ? Bold : Font;
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.color = Palette.Paper;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            // a thin, solid outline reads as a crisp edge over the 3D scene
            var o = go.GetComponent<Outline>();
            o.effectColor = new Color(0f, 0f, 0f, 0.85f);
            o.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        /// <summary>A left-aligned column that stacks menu items top to bottom.</summary>
        public static RectTransform Column(Transform parent, string name, Vector2 topLeft, float width)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(VerticalLayoutGroup));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = topLeft;
            rt.sizeDelta = new Vector2(width, 0f);
            var v = go.GetComponent<VerticalLayoutGroup>();
            v.spacing = 6f;
            v.childAlignment = TextAnchor.UpperLeft;
            v.childControlWidth = true; v.childControlHeight = false;
            v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            return rt;
        }

        /// <summary>
        /// A menu row: plain text, no box. When selected (mouse or keyboard) it turns signal amber, slides right and
        /// shows an amber bar on the left.
        /// </summary>
        public static Button MenuItem(Transform column, string label, UnityEngine.Events.UnityAction onClick, int size = 44)
        {
            var go = new GameObject("Button_" + label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(MenuItemFx));
            go.transform.SetParent(column, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0f, size + 26f);
            var img = go.GetComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0f); // invisible hit area
            var b = go.GetComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(onClick);

            var bar = new GameObject("Bar", typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(go.transform, false);
            var brt = bar.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0f, 0.2f); brt.anchorMax = new Vector2(0f, 0.8f);
            brt.pivot = new Vector2(0f, 0.5f);
            brt.sizeDelta = new Vector2(6f, 0f);
            bar.GetComponent<Image>().color = Palette.Signal;
            bar.GetComponent<Image>().raycastTarget = false;

            var t = Text(go.transform, "Label", label, size, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(700f, size + 20f), true);
            var fx = go.GetComponent<MenuItemFx>();
            fx.label = t;
            fx.bar = bar.GetComponent<Image>();
            return b;
        }

        /// <summary>Kept for older callers: a menu row placed at a position instead of inside a column.</summary>
        public static Button Button(Transform parent, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick)
        {
            var col = Column(parent, "Col_" + label, Vector2.zero, 600f);
            col.anchorMin = col.anchorMax = col.pivot = new Vector2(0.5f, 0.5f);
            col.anchoredPosition = pos + new Vector2(120f, 0f);
            return MenuItem(col, label, onClick);
        }

        /// <summary>Wires Up/Down keyboard navigation through the given items and selects the first one.</summary>
        public static void LinkVertical(params Selectable[] items)
        {
            for (int i = 0; i < items.Length; i++)
            {
                var n = new Navigation { mode = Navigation.Mode.Explicit };
                n.selectOnUp = items[(i - 1 + items.Length) % items.Length];
                n.selectOnDown = items[(i + 1) % items.Length];
                items[i].navigation = n;
            }
        }

        public static void Select(Selectable s)
        {
            if (s == null || EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(s.gameObject);
        }
    }
}
