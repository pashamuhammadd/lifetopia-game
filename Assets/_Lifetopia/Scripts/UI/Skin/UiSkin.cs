using System;
using UnityEngine;

namespace Lifetopia.UI
{
    /// <summary>Frame (9-slice) roles a UI Image can take from the active <see cref="UiSkin"/>.</summary>
    public enum UiFrame
    {
        None = 0,
        PanelMain, PanelModal, PanelHud, PanelInset, PanelToast, PanelTooltip, PanelHeader,
        ButtonCream, ButtonLeaf, ButtonCoral,
        Slot, SlotSelected, HotbarFrame, Row, RowSelected, TabActive, TabInactive,
        ScrollTrack, ScrollThumb, ProgressTrack, ProgressFill, QuestPanel, DialoguePanel, Nameplate,
        // M3.8-C (Batch P)
        SliderTrack,
    }

    /// <summary>Simple (non-sliced) icons a UI Image can take from the active <see cref="UiSkin"/>.</summary>
    public enum UiIcon
    {
        None = 0,
        Menu, SaveOk, SavePending, SaveWarning, Help, Keyboard, ChevronUp, ChevronDown, Plus, Minus, Play, Restart,
        Sunrise, Sunset, QuestBullet, QuestComplete, QuestReward, DialogueNext, InteractHand,
        // M3.8-C (Batch P)
        Settings, Music, Sfx, Mute, SliderThumb, ToggleOn, ToggleOff,
    }

    /// <summary>
    /// A set of UI sprites (M3.8-A, UI Asset Pack 02). The asset itself lives with the LOCAL artwork and is
    /// registered at runtime by <see cref="LocalArtBindings"/>; tracked scenes and prefabs only name roles
    /// (<see cref="UiFrame"/>, <see cref="UiIcon"/>), never sprites. Without a registered skin every view keeps
    /// its code-drawn placeholder look, so the public repository builds and plays unchanged.
    /// </summary>
    [CreateAssetMenu(menuName = "Lifetopia/UI Skin", fileName = "UiSkin")]
    public sealed class UiSkin : ScriptableObject
    {
        [Serializable]
        public struct Frame
        {
            public UiFrame role;
            public Sprite normal;
            [Tooltip("Optional: used as the pressed state of a Selectable on this Image (Sprite Swap).")]
            public Sprite pressed;
            [Tooltip("Optional: used as the disabled state of a Selectable on this Image (Sprite Swap).")]
            public Sprite disabled;
            [Tooltip("Image.pixelsPerUnitMultiplier: higher = thinner slice borders on small elements.")]
            [Min(0.1f)] public float pixelsPerUnitMultiplier;
        }

        [Serializable]
        public struct Icon
        {
            public UiIcon icon;
            public Sprite sprite;
        }

        [SerializeField] private Frame[] frames = Array.Empty<Frame>();
        [SerializeField] private Icon[] icons = Array.Empty<Icon>();

        [Header("Touch controls (optional; empty = keep the approved generated skin)")]
        [SerializeField] private Sprite joystickBaseIdle;
        [SerializeField] private Sprite joystickBaseActive;
        [SerializeField] private Sprite joystickThumbIdle;
        [SerializeField] private Sprite joystickThumbActive;
        [SerializeField] private Sprite interactNormal;
        [SerializeField] private Sprite interactPressed;
        [SerializeField] private Sprite interactDisabled;

        public Sprite JoystickBaseIdle => joystickBaseIdle;
        public Sprite JoystickBaseActive => joystickBaseActive;
        public Sprite JoystickThumbIdle => joystickThumbIdle;
        public Sprite JoystickThumbActive => joystickThumbActive;
        public Sprite InteractNormal => interactNormal;
        public Sprite InteractPressed => interactPressed;
        public Sprite InteractDisabled => interactDisabled;

        public bool TryGetFrame(UiFrame role, out Frame frame)
        {
            if (role != UiFrame.None && frames != null)
                foreach (Frame f in frames)
                    if (f.role == role && f.normal != null) { frame = f; return true; }
            frame = default;
            return false;
        }

        public Sprite GetIcon(UiIcon icon)
        {
            if (icon != UiIcon.None && icons != null)
                foreach (Icon i in icons)
                    if (i.icon == icon) return i.sprite;
            return null;
        }

#if UNITY_EDITOR
        /// <summary>Editor setup only: fills the asset (see the M3.8-A setup steps).</summary>
        public void EditorSet(Frame[] newFrames, Icon[] newIcons, Sprite[] touch)
        {
            frames = newFrames;
            icons = newIcons;
            joystickBaseIdle = touch[0]; joystickBaseActive = touch[1];
            joystickThumbIdle = touch[2]; joystickThumbActive = touch[3];
            interactNormal = touch[4]; interactPressed = touch[5]; interactDisabled = touch[6];
        }

        /// <summary>Editor setup only: adds or replaces one frame role (M3.8-C Batch P).</summary>
        public void EditorUpsertFrame(Frame frame)
        {
            var list = new System.Collections.Generic.List<Frame>(frames ?? Array.Empty<Frame>());
            list.RemoveAll(f => f.role == frame.role);
            list.Add(frame);
            frames = list.ToArray();
        }

        /// <summary>Editor setup only: adds or replaces one icon (M3.8-C Batch P).</summary>
        public void EditorUpsertIcon(UiIcon role, Sprite sprite)
        {
            var list = new System.Collections.Generic.List<Icon>(icons ?? Array.Empty<Icon>());
            list.RemoveAll(i => i.icon == role);
            list.Add(new Icon { icon = role, sprite = sprite });
            icons = list.ToArray();
        }
#endif
    }
}
