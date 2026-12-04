using TMPro;
using UnityEngine;

namespace Lifetopia.UI
{
    /// <summary>
    /// Lifetopia typography (M3.8-A): Fredoka SemiBold for headings and primary buttons, Nunito Sans for body
    /// text, info, dialogue and descriptions. Both are SIL OFL 1.1 fonts from the official sources (see
    /// Assets/_Lifetopia/Fonts/README.md) baked into static TextMeshPro SDF atlases, so they are public-safe
    /// and need no runtime font file.
    /// </summary>
    public static class UiFonts
    {
        public const string BodyPath = "LifetopiaFonts/NunitoSans SDF";
        public const string HeadingPath = "LifetopiaFonts/Fredoka-SemiBold SDF";

        private static TMP_FontAsset _body, _heading;

        public static TMP_FontAsset Body => _body != null ? _body : (_body = Resources.Load<TMP_FontAsset>(BodyPath));
        public static TMP_FontAsset Heading => _heading != null ? _heading : (_heading = Resources.Load<TMP_FontAsset>(HeadingPath));
    }

    /// <summary>Creates and configures TextMeshPro labels with the shared Lifetopia text rules.</summary>
    public static class UiText
    {
        /// <summary>Smallest auto-size, in reference pixels: ~8.3 CSS px at the 0.52 mobile floor, as before.</summary>
        public const float MinAutoSize = 16f;

        public static TextMeshProUGUI Create(Transform parent, string name, string value, float size, FontStyles style,
            TextAlignmentOptions align, Color color, bool heading = false)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            Style(t, size, style, align, color, heading);
            t.text = value;
            return t;
        }

        /// <summary>Applies font, size (auto-size down to <see cref="MinAutoSize"/>), style, alignment and colour;
        /// wraps words and truncates overflow (no spill outside panels). Not a raycast target.</summary>
        public static void Style(TMP_Text t, float size, FontStyles style, TextAlignmentOptions align, Color color, bool heading = false)
        {
            if (t == null) return;
            TMP_FontAsset font = heading ? UiFonts.Heading : UiFonts.Body;
            if (font != null) t.font = font;
            if (heading && style == FontStyles.Bold) style = FontStyles.Normal; // Fredoka SemiBold is already bold
            t.fontStyle = style;
            t.alignment = align;
            t.color = color;
            t.raycastTarget = false;
            t.richText = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Truncate;
            t.enableAutoSizing = true;
            t.fontSizeMax = size;
            t.fontSizeMin = Mathf.Min(size, MinAutoSize);
            t.fontSize = size;
            t.margin = Vector4.zero;
        }

        public static TextAlignmentOptions Align(TextAnchor anchor)
        {
            switch (anchor)
            {
                case TextAnchor.UpperLeft: return TextAlignmentOptions.TopLeft;
                case TextAnchor.UpperCenter: return TextAlignmentOptions.Top;
                case TextAnchor.UpperRight: return TextAlignmentOptions.TopRight;
                case TextAnchor.MiddleLeft: return TextAlignmentOptions.Left;
                case TextAnchor.MiddleCenter: return TextAlignmentOptions.Center;
                case TextAnchor.MiddleRight: return TextAlignmentOptions.Right;
                case TextAnchor.LowerLeft: return TextAlignmentOptions.BottomLeft;
                case TextAnchor.LowerCenter: return TextAlignmentOptions.Bottom;
                case TextAnchor.LowerRight: return TextAlignmentOptions.BottomRight;
                default: return TextAlignmentOptions.Center;
            }
        }

        public static FontStyles Style(FontStyle style)
        {
            switch (style)
            {
                case FontStyle.Bold: return FontStyles.Bold;
                case FontStyle.Italic: return FontStyles.Italic;
                case FontStyle.BoldAndItalic: return FontStyles.Bold | FontStyles.Italic;
                default: return FontStyles.Normal;
            }
        }
    }
}
