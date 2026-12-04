using TMPro;
using Lifetopia.Controls;
using UnityEngine;
using UnityEngine.UI;

namespace Lifetopia.UI
{
    /// <summary>
    /// Applies the M3.8-A touch-control look (<see cref="TouchControlSprites"/>) to the existing joystick and
    /// Interact button, replacing the placeholder circles at runtime in both the public and local scenes.
    /// The joystick base is calm while idle and becomes clearer while held, so it does not distract from play.
    /// Behaviour (input values, dead zone, press handling) is unchanged. When the registered <see cref="UiSkin"/>
    /// provides touch sprites (UI Asset Pack 02 Batch N, optional), those replace the generated ones (idle/active
    /// sprites instead of the opacity change); geometry, radius and hit areas stay exactly the same.
    /// </summary>
    public sealed class TouchControlsSkin : MonoBehaviour
    {
        [SerializeField] private VirtualJoystick joystick;
        [SerializeField] private Image joystickBase;
        [SerializeField] private Image joystickThumb;
        [SerializeField] private Image interactButton;
        [SerializeField] private TMP_Text interactLabel;

        [Header("Joystick base opacity")]
        [SerializeField, Range(0f, 1f)] private float idleAlpha = 0.72f;
        [SerializeField, Range(0f, 1f)] private float heldAlpha = 1f;

        private UiSkin _packSkin;

        public bool UsesPackSprites => _packSkin != null;

        private void Awake()
        {
            UiSkin skin = UiSkins.Current;
            if (skin != null && skin.JoystickBaseIdle != null && skin.JoystickThumbIdle != null && skin.InteractNormal != null)
                _packSkin = skin;
            Apply(joystickBase, _packSkin != null ? _packSkin.JoystickBaseIdle : TouchControlSprites.JoystickBase, _packSkin != null ? 1f : idleAlpha);
            Apply(joystickThumb, _packSkin != null ? _packSkin.JoystickThumbIdle : TouchControlSprites.JoystickThumb, 1f);
            Apply(interactButton, _packSkin != null ? _packSkin.InteractNormal : TouchControlSprites.ActionButton, 1f);
            if (interactLabel != null)
            {
                interactLabel.color = UiPalette.Ink;
                if (UiFonts.Heading != null) interactLabel.font = UiFonts.Heading;
                interactLabel.fontStyle = FontStyles.Normal;
            }
        }

        private void OnEnable()
        {
            if (joystick != null) joystick.HeldChanged += OnHeldChanged;
        }

        private void OnDisable()
        {
            if (joystick != null) joystick.HeldChanged -= OnHeldChanged;
            OnHeldChanged(false);
        }

        private void OnHeldChanged(bool held)
        {
            if (joystickBase == null) return;
            if (_packSkin != null)
            {
                Sprite b = held ? _packSkin.JoystickBaseActive : _packSkin.JoystickBaseIdle;
                Sprite t = held ? _packSkin.JoystickThumbActive : _packSkin.JoystickThumbIdle;
                if (b != null) joystickBase.sprite = b;
                if (t != null && joystickThumb != null) joystickThumb.sprite = t;
                return;
            }
            Color c = joystickBase.color;
            c.a = held ? heldAlpha : idleAlpha;
            joystickBase.color = c;
        }

        private static void Apply(Image image, Sprite sprite, float alpha)
        {
            if (image == null) return;
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.color = new Color(1f, 1f, 1f, alpha);
        }
    }
}
