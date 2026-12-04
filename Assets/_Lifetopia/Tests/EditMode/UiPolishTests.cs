using System.Collections.Generic;
using Lifetopia.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Lifetopia.Tests
{
    /// <summary>M3.8-A: shared HUD scale, touch hit areas and generated touch-control sprites.</summary>
    public class UiPolishTests
    {
        [Test]
        public void HudScale_IsTwentyPercentSmallerThanM37Layout()
        {
            Assert.AreEqual(0.8f, 1280f / HudScale.ReferenceResolution.x, 1e-4f);
            Assert.AreEqual(0.8f, 720f / HudScale.ReferenceResolution.y, 1e-4f);
            Assert.AreEqual(0.5f, HudScale.Match);
            Assert.Less(HudScale.MinCssPerReferencePixel, 0.62f, "phones also get a smaller HUD");
            Assert.GreaterOrEqual(22f * HudScale.MinCssPerReferencePixel, 11f, "22 px body text stays >= 11 CSS px");
        }

        [Test]
        public void DevicePixelRatio_FromWebDpi()
        {
            Assert.AreEqual(1f, HudScale.DevicePixelRatio(0f));
            Assert.AreEqual(3f, HudScale.DevicePixelRatio(288f), 1e-4f);
        }

        [Test]
        public void MinEdge_ConvertsCssToReferencePixels()
        {
            Assert.AreEqual(88f, TouchHitMath.MinEdgeReference(44f, 0.5f), 1e-4f);
            Assert.AreEqual(0f, TouchHitMath.MinEdgeReference(44f, 0f));
        }

        [Test]
        public void Padding_GrowsSmallTargetEvenlyUpToMinimum()
        {
            Vector4 p = TouchHitMath.Padding(new Rect(0, 0, 60, 40), 80f, 100f, null);
            Assert.AreEqual(new Vector4(10, 10, 20, 20), p);
        }

        [Test]
        public void Padding_NoneWhenTargetIsLargeEnough()
        {
            Assert.AreEqual(Vector4.zero, TouchHitMath.Padding(new Rect(0, 0, 120, 90), 80f, 100f, null));
        }

        [Test]
        public void Padding_CappedPerSide()
        {
            Vector4 p = TouchHitMath.Padding(new Rect(0, 0, 10, 10), 200f, 20f, null);
            Assert.AreEqual(new Vector4(20, 20, 20, 20), p);
        }

        [Test]
        public void Padding_NeverReachesIntoNeighbour()
        {
            // Two 60x60 buttons with an 8 px gap side by side; minimum 88.
            var a = new Rect(0, 0, 60, 60);
            var b = new Rect(68, 0, 60, 60);
            Vector4 pa = TouchHitMath.Padding(a, 88f, 100f, new List<Rect> { b });
            Vector4 pb = TouchHitMath.Padding(b, 88f, 100f, new List<Rect> { a });
            Assert.AreEqual(4f, pa.y, 1e-4f, "right side of A limited to half the gap");
            Assert.AreEqual(4f, pb.x, 1e-4f, "left side of B limited to half the gap");
            Assert.AreEqual(14f, pa.x, 1e-4f, "free side grows fully");
            Assert.AreEqual(14f, pa.w, 1e-4f, "top grows fully");
            Assert.LessOrEqual(a.xMax + pa.y, b.xMin - pb.x + 1e-4f, "grown areas do not overlap");
        }

        [Test]
        public void Padding_IgnoresNeighboursThatDoNotFace()
        {
            var a = new Rect(0, 0, 60, 60);
            var far = new Rect(200, 300, 60, 60); // diagonal, far away
            Assert.AreEqual(new Vector4(14, 14, 14, 14), TouchHitMath.Padding(a, 88f, 100f, new List<Rect> { far }));
        }

        [Test]
        public void TouchControlSprites_AreOpaqueRingsWithSemiTransparentBase()
        {
            Sprite baseSprite = TouchControlSprites.JoystickBase;
            Assert.AreSame(baseSprite, TouchControlSprites.JoystickBase, "cached");
            Assert.AreEqual(TouchControlSprites.Size, baseSprite.texture.width);
            Assert.AreEqual(TouchControlSprites.Size, TouchControlSprites.JoystickThumb.texture.width);
            Assert.AreEqual(TouchControlSprites.Size, TouchControlSprites.ActionButton.texture.width);
            Assert.IsFalse(baseSprite.texture.isReadable, "CPU copy released after upload");

            const TouchControlSprites.Kind B = TouchControlSprites.Kind.JoystickBase;
            const TouchControlSprites.Kind T = TouchControlSprites.Kind.JoystickThumb;
            const TouchControlSprites.Kind A = TouchControlSprites.Kind.ActionButton;
            foreach (var k in new[] { B, T, A })
                Assert.AreEqual(0f, TouchControlSprites.Pixel(k, 0, 0).a, 1e-3f, k + " corner is transparent");

            int mid = TouchControlSprites.Size / 2;
            Assert.That(TouchControlSprites.Pixel(B, mid, mid).a, Is.InRange(0.25f, 0.6f), "joystick base face is semi-transparent");
            Color thumbCentre = TouchControlSprites.Pixel(T, mid, mid);
            Assert.AreEqual(1f, thumbCentre.a, 1e-3f, "thumb is solid");
            Assert.Greater(thumbCentre.g, thumbCentre.r, "thumb has a green centre");
            Color rim = TouchControlSprites.Pixel(B, mid, TouchControlSprites.Size - 10); // inside the brown outline
            Assert.Greater(rim.a, 0.8f, "outline is clearly visible");
            Assert.Less(rim.r, 0.5f, "outline is dark brown");
        }

        [Test]
        public void CanvasMinScale_AppliesSharedReferenceResolution()
        {
            var go = new GameObject("HudCanvasTest", typeof(Canvas), typeof(CanvasScaler));
            try
            {
                var scaler = go.GetComponent<CanvasScaler>();
                scaler.referenceResolution = new Vector2(1280f, 720f);
                CanvasMinScale.ApplySharedReference(scaler); // what CanvasMinScale.Awake does at runtime
                Assert.AreEqual(HudScale.ReferenceResolution, scaler.referenceResolution);
                Assert.AreEqual(HudScale.Match, scaler.matchWidthOrHeight);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
