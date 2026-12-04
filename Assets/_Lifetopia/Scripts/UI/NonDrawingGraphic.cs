using UnityEngine;
using UnityEngine.UI;

namespace Lifetopia.UI
{
    /// <summary>
    /// A UI Graphic that draws nothing but still receives raycasts (no overdraw, no texture).
    /// Used for invisible touch hit areas; pointer events bubble up to the parent button.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class NonDrawingGraphic : Graphic
    {
        public override void SetMaterialDirty() { }
        public override void SetVerticesDirty() { }

        protected override void OnPopulateMesh(VertexHelper vh) => vh.Clear();
    }
}
