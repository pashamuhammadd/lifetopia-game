using TMPro;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace Lifetopia.UI
{
    /// <summary>
    /// Small helpers for HUD pieces built in code (rounded placeholder panels in Art Bible colours, TextMeshPro
    /// labels via UiText). Used by the quest tracker and the game menu; layout values are reference pixels of the
    /// shared HUD Canvas Scaler (<see cref="HudScale"/>, 1600x900 since M3.8-A).
    /// </summary>
    public static class UiBuild
    {
        /// <summary>Screen Space Overlay canvas set up like the village HUD (HudScale reference, match 0.5) with a
        /// safe-area child and touch hit areas.</summary>
        public static RectTransform SetupOverlayCanvas(GameObject host, int sortingOrder, float minCssPerReferencePixel)
        {
            var canvas = host.GetComponent<Canvas>();
            if (canvas == null) canvas = host.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = host.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = host.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = HudScale.ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = HudScale.Match;
            if (host.GetComponent<GraphicRaycaster>() == null) host.AddComponent<GraphicRaycaster>();
            var minScale = host.GetComponent<CanvasMinScale>();
            if (minScale == null) minScale = host.AddComponent<CanvasMinScale>();
            minScale.Configure(minCssPerReferencePixel);
            if (host.GetComponent<TouchHitAreas>() == null) host.AddComponent<TouchHitAreas>();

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

        /// <summary>Panel that uses the skin frame <paramref name="role"/> when a skin is registered, else the rounded
        /// placeholder in <paramref name="fallback"/>.</summary>
        public static Image SkinnedPanel(Transform parent, string name, UiFrame role, Color fallback, int radius)
        {
            Image img = Panel(parent, name, fallback, radius);
            UiSkins.ApplyFrame(img, role);
            return img;
        }

        public static TMP_Text Label(Transform parent, string name, string value, int size, FontStyle style, TextAnchor align, Color color,
            bool heading = false)
        {
            return UiText.Create(parent, name, value, size, UiText.Style(style), UiText.Align(align), color, heading);
        }

        /// <summary>Wooden framed button (shadow, frame, fill, centred label). Returns the Button; label via <paramref name="label"/>.
        /// With a registered <see cref="UiSkin"/> that has <paramref name="skin"/>, the button uses that 9-slice art with
        /// pressed/disabled Sprite Swap states instead of the placeholder frame, and shows <paramref name="icon"/> left of
        /// the label when the skin has it. Callbacks, size and hit area are the same either way.</summary>
        public static Button WoodButton(Transform parent, string name, string text, Color fill, int fontSize, Action onClick, out TMP_Text label,
            UiFrame skin = UiFrame.None, UiIcon icon = UiIcon.None)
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
            label = Label(fillImg.transform, "Label", text, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter, UiPalette.LabelOn(fill), heading: true);
            Stretch(label.rectTransform, 4f);

            if (UiSkins.ApplyFrame(shadow, skin))
            {
                shadow.color = Color.white; // the placeholder shadow is 35 % alpha; the button art is opaque
                frame.enabled = false;
                fillImg.enabled = false;
                UiSkins.ApplyStates(button, shadow, skin);
                label.rectTransform.offsetMin = new Vector2(10f, 6f); // the art has a 6 px lip at the bottom
                label.rectTransform.offsetMax = new Vector2(-10f, -2f);
            }
            Sprite iconSprite = UiSkins.Icon(icon);
            if (iconSprite != null)
            {
                RectTransform iconRt = NewRect("Icon", fillImg.transform);
                var iconImg = iconRt.gameObject.AddComponent<Image>();
                UiSkins.ApplyIcon(iconImg, icon);
                iconImg.raycastTarget = false;
                float size = Mathf.Clamp(fontSize * 1.5f, 28f, 44f);
                Place(iconRt, new Vector2(0f, 0.5f), new Vector2(16f, 2f), new Vector2(size, size), new Vector2(0f, 0.5f));
                label.rectTransform.offsetMin = new Vector2(16f + size + 6f, label.rectTransform.offsetMin.y);
            }
            return button;
        }
    }
}
