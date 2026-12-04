using UnityEngine;

namespace Lifetopia.UI
{
    /// <summary>
    /// Single source for the HUD size (M3.8-A, founder: HUD about 20 % smaller so more of the world shows).
    /// Every HUD canvas uses the same Canvas Scaler reference resolution and the same phone minimum, so the
    /// village HUD, quest tracker, game menu and interior HUD always line up with each other.
    /// - Layout values in code and prefabs stay in "reference pixels" (unchanged numbers); raising the
    ///   reference resolution from 1280x720 to 1600x900 draws every one of them at 0.8x.
    /// - Phones: <see cref="MinCssPerReferencePixel"/> keeps text readable (see <see cref="CanvasMinScale"/>).
    /// - Touch: visuals may be small, hit areas are grown to <see cref="MinTouchCssPixels"/> by
    ///   <see cref="TouchHitAreas"/>.
    /// </summary>
    public static class HudScale
    {
        /// <summary>Canvas Scaler reference resolution for all HUD canvases (was 1280x720 until M3.8-A).</summary>
        public static readonly Vector2 ReferenceResolution = new Vector2(1600f, 900f);

        /// <summary>Canvas Scaler width/height match for all HUD canvases.</summary>
        public const float Match = 0.5f;

        /// <summary>
        /// Smallest CSS pixels per reference pixel (phones). Was 0.62 (housing/quest/menu); 0.52 keeps the HUD
        /// about 15 % smaller on a 390 px high phone while 22 px text stays ~11.4 CSS px.
        /// </summary>
        public const float MinCssPerReferencePixel = 0.52f;

        /// <summary>Minimum touch target edge in CSS pixels (Art Bible 06: at least 44 x 44).</summary>
        public const float MinTouchCssPixels = 44f;

        /// <summary>Web reports Screen.dpi = 96 x devicePixelRatio; elsewhere fall back to 1.</summary>
        public static float DevicePixelRatio(float dpi) => dpi > 1f ? dpi / 96f : 1f;
    }
}
