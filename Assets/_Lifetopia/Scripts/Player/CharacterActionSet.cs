using System;
using UnityEngine;

namespace Lifetopia.Player
{
    /// <summary>
    /// Authored action poses for one character (M3.8-B, Animation Pack 02): farming in 4 directions,
    /// fishing in the directions that have art (Pack 02: Down only; a side set can be added without code changes). Same 128x128 cells, PPU 64 and foot pivot as <see cref="CharacterAnimationSet"/>.
    /// Read-only at runtime. Assets that point to original art are local-only; with no set assigned the
    /// player simply keeps its idle/walk art (public build).
    /// </summary>
    [CreateAssetMenu(menuName = "Lifetopia/Character Action Set", fileName = "CharacterActionSet")]
    public sealed class CharacterActionSet : ScriptableObject
    {
        [Serializable]
        public sealed class ActionClip
        {
            [Min(0f)] public float framesPerSecond = 10f;
            public bool loop;
            [Tooltip("Zero-based frame that triggers cosmetic feedback (VFX). -1 = none.")]
            public int contactFrame = -1;
            public Sprite[] down = Array.Empty<Sprite>();
            public Sprite[] left = Array.Empty<Sprite>();
            public Sprite[] right = Array.Empty<Sprite>();
            public Sprite[] up = Array.Empty<Sprite>();
            [Tooltip("Optional rod tip per frame of the DOWN frames (offset from the feet in world units), for fishing clips.")]
            public Vector2[] rodTips = Array.Empty<Vector2>();
            [Tooltip("Rod tips per frame of the LEFT / RIGHT / UP frames (fishing clips that have those directions).")]
            public Vector2[] rodTipsLeft = Array.Empty<Vector2>();
            public Vector2[] rodTipsRight = Array.Empty<Vector2>();
            public Vector2[] rodTipsUp = Array.Empty<Vector2>();

            /// <summary>Rod tips that belong to the frames of <paramref name="direction"/>.</summary>
            public Vector2[] RodTipsFor(FacingDirection direction) => direction switch
            {
                FacingDirection.Left => rodTipsLeft,
                FacingDirection.Right => rodTipsRight,
                FacingDirection.Up => rodTipsUp,
                _ => rodTips
            };

            public Sprite[] For(FacingDirection direction) => direction switch
            {
                FacingDirection.Left => left,
                FacingDirection.Right => right,
                FacingDirection.Up => up,
                _ => down
            };
        }

        [SerializeField] private ActionClip hoe = new ActionClip { contactFrame = 2 };
        [SerializeField] private ActionClip plant = new ActionClip { contactFrame = 2 };
        [SerializeField] private ActionClip water = new ActionClip { contactFrame = 2 };
        [SerializeField] private ActionClip harvest = new ActionClip { contactFrame = 2 };
        [Tooltip("Played over the session's cast time (frames are stretched to castSeconds).")]
        [SerializeField] private ActionClip cast = new ActionClip { contactFrame = 2 };
        [SerializeField] private ActionClip fishWait = new ActionClip { framesPerSecond = 4f, loop = true };
        [SerializeField] private ActionClip reel = new ActionClip { loop = true };
        [SerializeField] private ActionClip fishCatch = new ActionClip { contactFrame = 2 };
        [SerializeField] private ActionClip fail = new ActionClip();

        public ActionClip Get(CharacterAction action) => action switch
        {
            CharacterAction.Hoe => hoe,
            CharacterAction.Plant => plant,
            CharacterAction.Water => water,
            CharacterAction.Harvest => harvest,
            CharacterAction.Cast => cast,
            CharacterAction.FishWait => fishWait,
            CharacterAction.Reel => reel,
            CharacterAction.Catch => fishCatch,
            CharacterAction.Fail => fail,
            _ => null
        };

        /// <summary>
        /// Frames for <paramref name="action"/> facing <paramref name="direction"/>. A direction without art falls
        /// back to Down (fishing has only Down); null when the action has no complete clip at all.
        /// </summary>
        public Sprite[] Frames(CharacterAction action, FacingDirection direction, out FacingDirection resolved)
        {
            resolved = direction;
            ActionClip clip = Get(action);
            if (clip == null) return null;
            Sprite[] frames = clip.For(direction);
            if (IsComplete(frames)) return frames;
            resolved = FacingDirection.Down;
            frames = clip.down;
            return IsComplete(frames) ? frames : null;
        }

        public static bool IsComplete(Sprite[] frames)
        {
            if (frames == null || frames.Length == 0) return false;
            foreach (Sprite s in frames) if (s == null) return false;
            return true;
        }
    }
}
