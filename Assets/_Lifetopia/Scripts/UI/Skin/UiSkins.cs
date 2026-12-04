using System;
using UnityEngine;
using UnityEngine.UI;

namespace Lifetopia.UI
{
    /// <summary>
    /// The UI skin in use (null = public placeholder look). Registered by <see cref="LocalArtBindings"/> in
    /// local scenes; views ask it for sprites by role and keep their placeholder graphics when it has none.
    /// </summary>
    public static class UiSkins
    {
        public static UiSkin Current { get; private set; }

        /// <summary>Raised when the skin is registered or removed (views built earlier can restyle).</summary>
        public static event Action Changed;

        public static void Register(UiSkin skin)
        {
            if (skin == null || Current == skin) return;
            Current = skin;
            Changed?.Invoke();
        }

        public static void Unregister(UiSkin skin)
        {
            if (skin == null || Current != skin) return;
            Current = null;
            Changed?.Invoke();
        }

        public static bool TryGetFrame(UiFrame role, out UiSkin.Frame frame)
        {
            if (Current != null) return Current.TryGetFrame(role, out frame);
            frame = default;
            return false;
        }

        public static Sprite Icon(UiIcon icon) => Current != null ? Current.GetIcon(icon) : null;

        /// <summary>Sets a 9-sliced frame sprite on <paramref name="image"/> (white tint, fill centre).
        /// Returns false and leaves the image untouched when no skin provides the role.</summary>
        public static bool ApplyFrame(Image image, UiFrame role)
        {
            if (image == null || !TryGetFrame(role, out UiSkin.Frame f)) return false;
            image.sprite = f.normal;
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.pixelsPerUnitMultiplier = f.pixelsPerUnitMultiplier > 0f ? f.pixelsPerUnitMultiplier : 1f;
            Color c = Color.white;
            c.a = image.color.a;
            image.color = c;
            return true;
        }

        /// <summary>Uses the frame's pressed/disabled sprites as the Selectable's Sprite Swap states.
        /// The Selectable keeps its callbacks, navigation and interactable state.</summary>
        public static void ApplyStates(Selectable selectable, Image target, UiFrame role)
        {
            if (selectable == null || target == null || !TryGetFrame(role, out UiSkin.Frame f)) return;
            selectable.targetGraphic = target;
            selectable.transition = Selectable.Transition.SpriteSwap;
            SpriteState s = selectable.spriteState;
            s.pressedSprite = f.pressed;
            s.disabledSprite = f.disabled;
            s.highlightedSprite = null;
            s.selectedSprite = null;
            selectable.spriteState = s;
        }

        /// <summary>Sets an icon sprite (Simple, aspect kept). Returns false when the skin has none.</summary>
        public static bool ApplyIcon(Image image, UiIcon icon)
        {
            Sprite sprite = Icon(icon);
            if (image == null || sprite == null) return false;
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.color = Color.white;
            return true;
        }
    }
}
