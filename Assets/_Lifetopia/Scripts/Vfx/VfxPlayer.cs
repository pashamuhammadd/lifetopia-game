using UnityEngine;

namespace Lifetopia.Vfx
{
    /// <summary>
    /// Plays <see cref="VfxSet"/> effects with a small fixed pool of SpriteRenderers created once (no particle
    /// systems, no per-frame allocation; mobile friendly). When all slots are busy the oldest is reused.
    /// Runs only while an effect is visible. Purely cosmetic: it never touches game state.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VfxPlayer : MonoBehaviour
    {
        [SerializeField] private VfxSet set;
        [SerializeField, Range(1, 8)] private int poolSize = 4;
        [Tooltip("Sorting layer/order of the effects (draw above characters).")]
        [SerializeField] private string sortingLayer = "World";
        [SerializeField] private int sortingOrder = 40;

        private SpriteRenderer[] _slots;
        private Sprite[][] _frames;
        private float[] _time;
        private int _next;
        private int _active;

        public VfxSet Set => set;
        /// <summary>Effects currently visible (for tests).</summary>
        public int ActiveCount => _active;

        /// <summary>Runtime assignment (tests / tools).</summary>
        public void SetVisuals(VfxSet visuals) => set = visuals;

        private void Awake()
        {
            EnsurePool();
            enabled = false;
        }

        private void EnsurePool()
        {
            if (_slots != null) return;
            _slots = new SpriteRenderer[poolSize];
            _frames = new Sprite[poolSize][];
            _time = new float[poolSize];
            for (int i = 0; i < poolSize; i++)
            {
                var go = new GameObject("Vfx_" + i);
                go.transform.SetParent(transform, false);
                var r = go.AddComponent<SpriteRenderer>();
                r.sortingLayerName = sortingLayer;
                r.sortingOrder = sortingOrder;
                r.enabled = false;
                _slots[i] = r;
                _time[i] = -1f;
            }
        }

        /// <summary>Shows <paramref name="kind"/> at <paramref name="worldPosition"/>; false when there is no art.</summary>
        public bool Play(VfxKind kind, Vector3 worldPosition)
        {
            if (set == null || !set.Has(kind)) return false;
            EnsurePool();
            int i = _next;
            _next = (_next + 1) % _slots.Length;
            if (_time[i] < 0f) _active++;
            _frames[i] = set.Frames(kind);
            _time[i] = 0f;
            SpriteRenderer r = _slots[i];
            r.transform.position = new Vector3(worldPosition.x, worldPosition.y, 0f);
            r.sprite = _frames[i][0];
            r.enabled = true;
            enabled = true;
            return true;
        }

        /// <summary>Hides every effect at once (scene change, New Game).</summary>
        public void Clear()
        {
            if (_slots == null) return;
            for (int i = 0; i < _slots.Length; i++) Hide(i);
            enabled = false;
        }

        private void OnDisable()
        {
            if (_slots == null) return;
            for (int i = 0; i < _slots.Length; i++) Hide(i);
        }

        private void Hide(int i)
        {
            if (_time[i] >= 0f) _active--;
            _time[i] = -1f;
            _frames[i] = null;
            if (_slots[i] != null) _slots[i].enabled = false;
        }

        private void LateUpdate()
        {
            float fps = set != null ? set.FramesPerSecond : 12f;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_time[i] < 0f) continue;
                _time[i] += Time.deltaTime;
                int frame = (int)(_time[i] * fps);
                if (_frames[i] == null || frame >= _frames[i].Length) { Hide(i); continue; }
                _slots[i].sprite = _frames[i][frame];
            }
            if (_active <= 0) { _active = 0; enabled = false; }
        }
    }
}
