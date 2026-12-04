using System.Collections.Generic;
using UnityEngine;

namespace Lifetopia.UI
{
    /// <summary>
    /// Pure math for invisible touch hit areas (unit tested). All rects are in the same space
    /// (the parent RectTransform of the target and its sibling targets), in reference pixels.
    /// </summary>
    public static class TouchHitMath
    {
        /// <summary>Minimum target edge in reference pixels for a canvas drawing <paramref name="cssPerReferencePixel"/>.</summary>
        public static float MinEdgeReference(float minCssPixels, float cssPerReferencePixel)
            => cssPerReferencePixel > 0.0001f ? minCssPixels / cssPerReferencePixel : 0f;

        /// <summary>
        /// Padding (left, right, bottom, top) that grows <paramref name="self"/> to at least <paramref name="minEdge"/>
        /// on both axes, capped by <paramref name="maxPadding"/> per side and by half the free gap to every
        /// neighbouring target (neighbours may grow too, so each side takes at most half), so a grown area never
        /// covers another button. Neighbours that do not face <paramref name="self"/> on an axis are ignored.
        /// </summary>
        public static Vector4 Padding(Rect self, float minEdge, float maxPadding, IReadOnlyList<Rect> neighbours)
        {
            float padX = Mathf.Clamp((minEdge - self.width) * 0.5f, 0f, maxPadding);
            float padY = Mathf.Clamp((minEdge - self.height) * 0.5f, 0f, maxPadding);
            float left = padX, right = padX, bottom = padY, top = padY;
            if (neighbours == null || (padX <= 0f && padY <= 0f)) return new Vector4(left, right, bottom, top);

            foreach (Rect n in neighbours)
            {
                if (n == self) continue;
                // Horizontal neighbours: their vertical span meets our (grown) vertical span.
                if (n.yMin < self.yMax + top && n.yMax > self.yMin - bottom)
                {
                    if (n.xMin >= self.xMax) right = Mathf.Min(right, HalfGap(n.xMin - self.xMax));
                    else if (n.xMax <= self.xMin) left = Mathf.Min(left, HalfGap(self.xMin - n.xMax));
                }
                // Vertical neighbours: their horizontal span meets our (grown) horizontal span.
                if (n.xMin < self.xMax + right && n.xMax > self.xMin - left)
                {
                    if (n.yMin >= self.yMax) top = Mathf.Min(top, HalfGap(n.yMin - self.yMax));
                    else if (n.yMax <= self.yMin) bottom = Mathf.Min(bottom, HalfGap(self.yMin - n.yMax));
                }
            }
            return new Vector4(left, right, bottom, top);
        }

        private static float HalfGap(float gap) => Mathf.Max(0f, gap * 0.5f);
    }
}
