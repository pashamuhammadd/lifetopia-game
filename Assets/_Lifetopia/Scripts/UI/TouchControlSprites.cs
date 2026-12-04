using UnityEngine;

namespace Lifetopia.UI
{
    /// <summary>
    /// Procedurally drawn, original touch-control sprites in the Art Bible palette (M3.8-A): cream body,
    /// warm brown (Ink) outline, soft green (Leaf) accents, soft drop shadow. Drawn once per run and cached,
    /// so no PNG is needed and the public placeholder build looks the same as the local one.
    /// Textures are 256 x 256, Bilinear, no mipmaps (Art Bible 07), anti-aliased edges.
    /// </summary>
    public static class TouchControlSprites
    {
        public const int Size = 256;

        private static Sprite _joystickBase, _joystickThumb, _actionButton;

        /// <summary>Ring with a semi-transparent cream face, green guide ring and four direction notches.</summary>
        public static Sprite JoystickBase => _joystickBase != null ? _joystickBase : (_joystickBase = Make("ui_joystick_base_gen", DrawBase));

        /// <summary>Solid cream thumb with brown outline, green centre and a small highlight.</summary>
        public static Sprite JoystickThumb => _joystickThumb != null ? _joystickThumb : (_joystickThumb = Make("ui_joystick_thumb_gen", DrawThumb));

        /// <summary>Round action button (Interact): cream face, brown outline, thin green inner ring.</summary>
        public static Sprite ActionButton => _actionButton != null ? _actionButton : (_actionButton = Make("ui_action_button_gen", DrawAction));

        public enum Kind { JoystickBase, JoystickThumb, ActionButton }

        private delegate Color PixelFn(float x, float y, float r); // x, y relative to centre (px), r = outer radius

        /// <summary>Colour of one texel (texture coordinates, 0..Size-1) as drawn into the sprite (unit tests;
        /// the runtime textures are not CPU-readable to save memory).</summary>
        public static Color Pixel(Kind kind, int x, int y)
        {
            PixelFn fn = kind == Kind.JoystickBase ? DrawBase : kind == Kind.JoystickThumb ? (PixelFn)DrawThumb : DrawAction;
            float c = (Size - 1) * 0.5f;
            return fn(x - c, y - c, OuterRadius);
        }

        private const float OuterRadius = Size * 0.5f - 6f; // room for the shadow

        private static Sprite Make(string name, PixelFn fn)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            var px = new Color32[Size * Size];
            float c = (Size - 1) * 0.5f;
            float r = OuterRadius;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    px[y * Size + x] = fn(x - c, y - c, r);
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        // ---- drawing helpers (straight alpha, "over" compositing) ----

        /// <summary>1 inside radius <paramref name="r"/>, 0 outside, ~1.5 px anti-aliased edge.</summary>
        private static float Disc(float d, float r) => Mathf.Clamp01((r - d) / 1.5f + 0.5f);

        private static float Ring(float d, float rOuter, float width) => Disc(d, rOuter) * (1f - Disc(d, rOuter - width));

        private static Color Over(Color dst, Color src, float coverage)
        {
            float a = src.a * coverage;
            if (a <= 0f) return dst;
            float outA = a + dst.a * (1f - a);
            if (outA <= 0f) return Color.clear;
            Color rgb = (src * a + dst * dst.a * (1f - a)) / outA;
            rgb.a = outA;
            return rgb;
        }

        private static Color A(Color c, float a) { c.a = a; return c; }

        private static readonly Color Shadow = new Color(0.25f, 0.17f, 0.10f, 1f);

        private static Color DrawShadow(float x, float y, float r)
        {
            float d = Mathf.Sqrt(x * x + (y + 4f) * (y + 4f)); // 4 px lower
            float soft = Mathf.Clamp01((r + 3f - d) / 6f);
            return A(Shadow, 0.22f * soft);
        }

        private static Color DrawBase(float x, float y, float r)
        {
            float d = Mathf.Sqrt(x * x + y * y);
            Color c = DrawShadow(x, y, r);
            c = Over(c, A(UiPalette.Cream, 0.42f), Disc(d, r - 3f));                  // face
            c = Over(c, A(UiPalette.Leaf, 0.55f), Ring(d, r * 0.64f, 4f));           // guide ring
            c = Over(c, A(UiPalette.Ink, 0.92f), Ring(d, r, 7f));                    // outline
            c = Over(c, A(UiPalette.Cream, 0.55f), Ring(d, r - 7f, 2.5f));           // inner light edge
            // four rounded direction notches (up, down, left, right)
            float notch = Notch(x, y, r) + Notch(-x, -y, r) + Notch(y, x, r) + Notch(-y, -x, r);
            c = Over(c, A(UiPalette.Wood, 0.8f), Mathf.Clamp01(notch));
            return c;
        }

        /// <summary>Small triangle pointing up near the rim (coverage 0..1).</summary>
        private static float Notch(float x, float y, float r)
        {
            float tip = r * 0.86f, baseY = r * 0.74f, halfW = r * 0.09f;
            if (y < baseY - 1.5f || y > tip + 1.5f) return 0f;
            float t = Mathf.InverseLerp(baseY, tip, y);          // 0 at base, 1 at tip
            float w = Mathf.Lerp(halfW, 0f, t);
            float edgeX = Mathf.Clamp01((w - Mathf.Abs(x)) / 1.5f + 0.5f);
            float edgeY = Mathf.Clamp01((y - baseY) / 1.5f + 0.5f) * Mathf.Clamp01((tip - y) / 1.5f + 0.5f);
            return edgeX * edgeY;
        }

        private static Color DrawThumb(float x, float y, float r)
        {
            float d = Mathf.Sqrt(x * x + y * y);
            Color c = DrawShadow(x, y, r);
            c = Over(c, UiPalette.Cream, Disc(d, r - 2f));                              // body
            float shade = Mathf.Clamp01(0.5f - y / (2f * r));                          // darker toward the bottom
            c = Over(c, A(UiPalette.Sand, 0.55f * shade), Disc(d, r - 2f));
            c = Over(c, A(UiPalette.DeepLeaf, 0.9f), Disc(d, r * 0.47f));              // green centre rim
            c = Over(c, UiPalette.Leaf, Disc(d, r * 0.47f - 5f));                      // green centre
            float hx = x + r * 0.12f, hy = y - r * 0.14f;                              // centre highlight
            c = Over(c, A(Color.white, 0.35f), Disc(Mathf.Sqrt(hx * hx + hy * hy), r * 0.2f));
            c = Over(c, A(UiPalette.Ink, 1f), Ring(d, r, 9f));                          // outline
            float gx = x + r * 0.32f, gy = y - r * 0.42f;                               // gloss on the body
            c = Over(c, A(Color.white, 0.45f), Disc(Mathf.Sqrt(gx * gx * 1.8f + gy * gy * 4f), r * 0.26f) * Disc(d, r - 9f));
            return c;
        }

        private static Color DrawAction(float x, float y, float r)
        {
            float d = Mathf.Sqrt(x * x + y * y);
            Color c = DrawShadow(x, y, r);
            c = Over(c, A(UiPalette.Cream, 0.86f), Disc(d, r - 3f));                   // face
            float shade = Mathf.Clamp01(0.5f - y / (2f * r));
            c = Over(c, A(UiPalette.Sand, 0.45f * shade), Disc(d, r - 3f));
            c = Over(c, A(UiPalette.Leaf, 0.75f), Ring(d, r * 0.86f, 4f));             // green inner ring
            c = Over(c, A(UiPalette.Ink, 0.95f), Ring(d, r, 7f));                       // outline
            return c;
        }
    }
}
