using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GamblersParadise.UI
{
    /// <summary>Small helpers for building uGUI from code (placeholder UI until art arrives).</summary>
    public static class UIFactory
    {
        public static readonly Color PanelColor = new Color(0.05f, 0.03f, 0.08f, 0.78f);
        public static readonly Color Gold = new Color(1f, 0.82f, 0.3f);
        public static readonly Color Felt = new Color(0.07f, 0.35f, 0.18f);

        private static Font _font;

        public static Font Font => _font != null ? _font : _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static Canvas CreateCanvas(string name, int sortingOrder, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null || Object.FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            Object.DontDestroyOnLoad(go);
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(string name, Transform parent, float inset = 0f)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        public static Image Panel(RectTransform rt, Color color)
        {
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        public static Text Label(Transform parent, string text, int size, TextAnchor alignment, Color color, float inset = 0f)
        {
            RectTransform rt = Stretch("Label", parent, inset);
            var label = rt.gameObject.AddComponent<Text>();
            label.font = Font;
            label.text = text;
            label.fontSize = size;
            label.alignment = alignment;
            label.color = color;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            var shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectDistance = new Vector2(2f, -2f);
            return label;
        }

        /// <summary>A horizontal bar; set its value with <see cref="SetFill"/>.</summary>
        public static RectTransform Bar(Transform parent, Color background, Color fill, out RectTransform fillRect)
        {
            RectTransform bg = Stretch("Bar", parent);
            Panel(bg, background);
            fillRect = Stretch("Fill", bg, 3f);
            Panel(fillRect, fill);
            fillRect.anchorMax = new Vector2(1f, 1f);
            return bg;
        }

        public static void SetFill(RectTransform fillRect, float fraction)
        {
            fillRect.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
        }
    }
}
