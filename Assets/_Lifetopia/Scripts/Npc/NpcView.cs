using Lifetopia.Player;
using UnityEngine;

namespace Lifetopia.Npc
{
    /// <summary>
    /// Shows a static NPC: the directional sprite from <see cref="NpcVisualSet"/> when assigned (local scene),
    /// otherwise the labelled placeholder child (public scene). The root sits at the feet; renderers sort by
    /// pivot on the World layer like the player. No walking or action animation in M3.5.
    /// M3.8-B: when the visual set has idle frames for the facing direction, they loop (breathing); otherwise the
    /// static sprite stays. Each NPC starts at a different phase so they do not breathe in sync.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NpcView : MonoBehaviour
    {
        [SerializeField] private NpcVisualSet visuals;
        [SerializeField] private SpriteRenderer art;
        [Tooltip("Shown when no visual set is assigned (public placeholder).")]
        [SerializeField] private GameObject placeholder;
        [SerializeField] private FacingDirection restingFacing = FacingDirection.Down;

        private Sprite[] _idle;
        private float _idleTime;
        private int _idleShown = -1;

        public FacingDirection Facing { get; private set; }
        /// <summary>True while an idle loop is playing (for tests).</summary>
        public bool IsBreathing => _idle != null;
        public int IdleFrame => _idleShown;
        public NpcVisualSet Visuals => visuals;
        public bool UsesArt => visuals != null && visuals.IsComplete && art != null;

        private void Awake()
        {
            if (art != null) art.enabled = UsesArt;
            if (placeholder != null) placeholder.SetActive(!UsesArt);
            _idleTime = Random.Range(0f, 1f);
            SetFacing(restingFacing);
        }

        private void Update()
        {
            if (_idle == null) { enabled = false; return; }
            _idleTime += Time.deltaTime;
            ShowIdle(SpriteFrameMath.FrameIndex(_idleTime, visuals.IdleFramesPerSecond, _idle.Length));
        }

        private void ShowIdle(int index)
        {
            if (index == _idleShown) return;
            _idleShown = index;
            art.sprite = _idle[index];
        }

        /// <summary>Turns to look at <paramref name="worldPoint"/> (4 directions, larger axis wins).</summary>
        public void FaceTowards(Vector2 worldPoint)
        {
            SetFacing(DirectionTo((Vector2)transform.position, worldPoint, restingFacing));
        }

        public void ResetFacing() => SetFacing(restingFacing);

        public void SetFacing(FacingDirection facing)
        {
            Facing = facing;
            if (!UsesArt) return;
            art.sprite = visuals.For(facing);
            _idle = visuals.IdleFrames(facing);
            _idleShown = -1;
            if (_idle != null) ShowIdle(SpriteFrameMath.FrameIndex(_idleTime, visuals.IdleFramesPerSecond, _idle.Length));
            enabled = _idle != null;
        }

        /// <summary>Pure helper (tested): 4-way direction from <paramref name="from"/> to <paramref name="to"/>.</summary>
        public static FacingDirection DirectionTo(Vector2 from, Vector2 to, FacingDirection fallback)
        {
            Vector2 d = to - from;
            if (d.sqrMagnitude < 0.0001f) return fallback;
            if (Mathf.Abs(d.x) > Mathf.Abs(d.y)) return d.x < 0f ? FacingDirection.Left : FacingDirection.Right;
            return d.y < 0f ? FacingDirection.Down : FacingDirection.Up;
        }
    }
}
