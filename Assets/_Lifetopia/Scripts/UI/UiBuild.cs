using System;
using UnityEngine;
using UnityEngine.UI;

namespace Lifetopia.UI
{
    /// <summary>
    /// Small helpers for HUD pieces built in code (rounded placeholder panels in Art Bible colours, legacy
    /// Text). Used by the quest tracker and the game menu; layout values are reference pixels of the
    /// 1280x720 Canvas Scaler.
    /// </summary>
    public static class UiBuild
    {
        private static Font _font;

        public static Font DefaultFont => _font != null ? _font : (_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        /// <summary>Screen Space Overlay canvas set up like the village HUD (1280x720, match 0.5) with a safe-area child.</summary>
        public static RectTransform SetupOverlayCanvas(GameObject host, int sortingOrder, float minCssPerReferencePixel)
        {
            var canvas = host.GetComponent<Canvas>();
            if (canvas == null) canvas = host.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = host.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = host.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            if (host.GetComponent<GraphicRaycaster>() == null) host.AddComponent<GraphicRaycaster>();
            var minScale = host.GetComponent<CanvasMinScale>();
            if (minScale == null) minScale = host.AddComponent<CanvasMinScale>();
            minScale.Configure(minCssPerReferencePixel);

            RectTransform safe = NewRect("SafeArea", host.transform);
            Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            return safe;
        }

        public static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2 pivot)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        public static void Stretch(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        public static Image Panel(Transform parent, string name, Color color, int radius)
        {
            RectTransform rt = NewRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = RoundedSprites.Get(radius);
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Text Label(Transform parent, string name, string value, int size, FontStyle style, TextAnchor align, Color color)
        {
            RectTransform rt = NewRect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = DefaultFont;
            t.text = value;
            t.fontSize = size;
            t.fontStyle = style;
            t.alignment = align;
            t.color = color;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Min(size, 16); // never below ~10 CSS px at the minimum canvas scale
            t.resizeTextMaxSize = size;
            return t;
        }

        /// <summary>Wooden framed button (shadow, frame, fill, centred label). Returns the Button; label via <paramref name="label"/>.</summary>
        public static Button WoodButton(Transform parent, string name, string text, Color fill, int fontSize, Action onClick, out Text label)
        {
            Image shadow = Panel(parent, name, new Color(0.25f, 0.17f, 0.10f, 0.35f), 16);
            shadow.raycastTarget = true;
            Image frame = Panel(shadow.transform, "Frame", UiPalette.Wood, 16);
            Stretch(frame.rectTransform);
            frame.rectTransform.offsetMin = new Vector2(0f, 4f);
            Image fillImg = Panel(frame.transform, "Fill", fill, 14);
            Stretch(fillImg.rectTransform, 4f);
            var button = shadow.gameObject.AddComponent<Button>();
            button.targetGraphic = fillImg;
            ColorBlock colors = button.colors;
            colors.disabledColor = new Color(0.78f, 0.78f, 0.78f, 0.6f);
            button.colors = colors;
            if (onClick != null) button.onClick.AddListener(() => onClick());
            label = Label(fillImg.transform, "Label", text, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter, UiPalette.LabelOn(fill));
            Stretch(label.rectTransform, 4f);
            return button;
        }
    }
}
