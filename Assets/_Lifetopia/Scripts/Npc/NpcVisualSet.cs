using UnityEngine;

namespace Lifetopia.Npc
{
    /// <summary>
    /// Static NPC art: one idle sprite per direction plus a dialogue portrait.
    /// Assets that point to original (local-only) artwork live in the git-excluded LocalArt folder and are
    /// referenced only from local scenes; the public scene leaves the field empty and shows a placeholder.
    /// </summary>
    [CreateAssetMenu(menuName = "Lifetopia/NPC/NPC Visual Set", fileName = "NpcVisualSet")]
    public sealed class NpcVisualSet : ScriptableObject
    {
        [SerializeField] private string npcId = "";
        [SerializeField] private string displayName = "";
        [Tooltip("Idle sprites, pivot at the feet (0.5, 0.125), PPU 64.")]
        [SerializeField] private Sprite down;
        [SerializeField] private Sprite left;
        [SerializeField] private Sprite right;
        [SerializeField] private Sprite up;
        [SerializeField] private Sprite portrait;

        [Header("Idle breathing (M3.8-B, optional)")]
        [Tooltip("Looping idle frames per direction (same size/pivot as the static sprites). Empty = static sprite.")]
        [SerializeField, Min(0f)] private float idleFramesPerSecond = 4f;
        [SerializeField] private Sprite[] idleDown = System.Array.Empty<Sprite>();
        [SerializeField] private Sprite[] idleLeft = System.Array.Empty<Sprite>();
        [SerializeField] private Sprite[] idleRight = System.Array.Empty<Sprite>();
        [SerializeField] private Sprite[] idleUp = System.Array.Empty<Sprite>();

        public string NpcId => npcId;
        public string DisplayName => displayName;
        public Sprite Portrait => portrait;
        public bool IsComplete => down != null && left != null && right != null && up != null;

        public float IdleFramesPerSecond => idleFramesPerSecond;

        /// <summary>Idle loop for <paramref name="facing"/>; null when that direction has no complete loop.</summary>
        public Sprite[] IdleFrames(Player.FacingDirection facing)
        {
            Sprite[] frames;
            switch (facing)
            {
                case Player.FacingDirection.Left: frames = idleLeft; break;
                case Player.FacingDirection.Right: frames = idleRight; break;
                case Player.FacingDirection.Up: frames = idleUp; break;
                default: frames = idleDown; break;
            }
            return Player.CharacterActionSet.IsComplete(frames) && frames.Length > 1 ? frames : null;
        }

        public Sprite For(Player.FacingDirection facing)
        {
            switch (facing)
            {
                case Player.FacingDirection.Left: return left;
                case Player.FacingDirection.Right: return right;
                case Player.FacingDirection.Up: return up;
                default: return down;
            }
        }
    }
}
