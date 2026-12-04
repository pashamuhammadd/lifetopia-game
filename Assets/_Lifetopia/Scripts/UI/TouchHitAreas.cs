using System.Collections.Generic;
using Lifetopia.Controls;
using UnityEngine;
using UnityEngine.UI;

namespace Lifetopia.UI
{
    /// <summary>
    /// Keeps HUD buttons easy to press on phones while their visuals stay small (M3.8-A).
    /// Put on a HUD canvas root. It finds the pressable elements below it (Selectable buttons/tabs,
    /// inventory/hotbar slots, touch action buttons) and gives each one that is drawn smaller than
    /// <see cref="HudScale.MinTouchCssPixels"/> an invisible child (<see cref="NonDrawingGraphic"/>) that
    /// extends the raycast area. Pointer events on that child bubble up to the element, so clicks, drags and
    /// drops behave exactly as on the visual. A grown area never reaches into a neighbouring target
    /// (<see cref="TouchHitMath"/>). Recomputed only when the canvas scale or screen changes; elements created
    /// later can be added with <see cref="Rescan"/>.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    [DisallowMultipleComponent]
    public sealed class TouchHitAreas : MonoBehaviour
    {
        private const string HitAreaName = "TouchHitArea";

        [Tooltip("Largest invisible growth per side, in reference pixels.")]
        [SerializeField, Range(0f, 64f)] private float maxPaddingPerSide = 28f;

        private readonly List<RectTransform> _targets = new List<RectTransform>();
        private readonly Dictionary<RectTransform, RectTransform> _hitAreas = new Dictionary<RectTransform, RectTransform>();
        private readonly List<Rect> _neighbours = new List<Rect>();
        private Canvas _canvas;
        private bool _scanned;
        private float _lastScale = -1f;
        private int _lastW, _lastH;

        /// <summary>CSS px per reference px used for the last layout (tests and reports).</summary>
        public float CssPerReferencePixel { get; private set; }

        /// <summary>Number of elements that currently have a grown hit area.</summary>
        public int GrownCount { get; private set; }

        /// <summary>Find targets again on the next LateUpdate (call after building UI in code).</summary>
        public void Rescan() => _scanned = false;

        private void Awake() => _canvas = GetComponent<Canvas>();

        private void OnEnable() => _lastScale = -1f;

        private void LateUpdate()
        {
            if (_canvas == null) return;
            bool changed = !_scanned;
            if (!_scanned) Scan();
            float scale = _canvas.scaleFactor;
            if (changed || !Mathf.Approximately(scale, _lastScale) || Screen.width != _lastW || Screen.height != _lastH)
            {
                _lastScale = scale;
                _lastW = Screen.width;
                _lastH = Screen.height;
                ApplyAll(scale);
            }
        }

        private void Scan()
        {
            _scanned = true;
            _targets.Clear();
            var seen = new HashSet<RectTransform>();
            foreach (Selectable s in GetComponentsInChildren<Selectable>(true)) Add(s.transform, seen);
            foreach (ItemSlotView s in GetComponentsInChildren<ItemSlotView>(true)) Add(s.transform, seen);
            foreach (TouchActionButton s in GetComponentsInChildren<TouchActionButton>(true)) Add(s.transform, seen);
        }

        private void Add(Transform t, HashSet<RectTransform> seen)
        {
            if (t is RectTransform rt && t.name != HitAreaName && seen.Add(rt)) _targets.Add(rt);
        }

        private void ApplyAll(float scaleFactor)
        {
            CssPerReferencePixel = scaleFactor / HudScale.DevicePixelRatio(Screen.dpi);
            float minEdge = TouchHitMath.MinEdgeReference(HudScale.MinTouchCssPixels, CssPerReferencePixel);
            int grown = 0;
            foreach (RectTransform target in _targets)
            {
                if (target == null) continue;
                _neighbours.Clear();
                foreach (RectTransform other in _targets)
                    if (other != null && other != target && other.parent == target.parent) _neighbours.Add(RectInParent(other));

                Vector4 pad = TouchHitMath.Padding(RectInParent(target), minEdge, maxPaddingPerSide, _neighbours);
                bool needed = pad.x > 0.5f || pad.y > 0.5f || pad.z > 0.5f || pad.w > 0.5f;
                _hitAreas.TryGetValue(target, out RectTransform hit);
                if (!needed)
                {
                    if (hit != null) hit.gameObject.SetActive(false);
                    continue;
                }
                if (hit == null) hit = _hitAreas[target] = CreateHitArea(target);
                hit.gameObject.SetActive(true);
                hit.offsetMin = new Vector2(-pad.x, -pad.z);
                hit.offsetMax = new Vector2(pad.y, pad.w);
                grown++;
            }
            GrownCount = grown;
        }

        /// <summary>Rect of <paramref name="rt"/> in its parent's local space (HUD elements are unrotated).</summary>
        private static Rect RectInParent(RectTransform rt)
        {
            Rect r = rt.rect;
            Vector3 s = rt.localScale;
            Vector2 p = rt.localPosition;
            return new Rect(p.x + r.xMin * s.x, p.y + r.yMin * s.y, r.width * s.x, r.height * s.y);
        }

        private static RectTransform CreateHitArea(RectTransform target)
        {
            var go = new GameObject(HitAreaName, typeof(RectTransform), typeof(CanvasRenderer), typeof(NonDrawingGraphic), typeof(LayoutElement));
            go.GetComponent<LayoutElement>().ignoreLayout = true;
            var rt = (RectTransform)go.transform;
            rt.SetParent(target, false);
            rt.SetAsFirstSibling(); // behind the element's own visuals
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            go.GetComponent<NonDrawingGraphic>().raycastTarget = true;
            return rt;
        }
    }
}
