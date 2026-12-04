using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Lifetopia.UI
{
    /// <summary>
    /// Desktop keyboard help strip (M3.8-A). Click/tap it to collapse it to its keyboard icon (or "Keys" without
    /// the UI skin) and again to expand it. Visibility on touch devices is still decided by
    /// <see cref="TouchControlsVisibility"/>; the collapsed state lasts for the session only (not saved).
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class KeyboardHintUI : MonoBehaviour
    {
        [SerializeField] private Button toggle;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Image icon;
        [SerializeField] private string collapsedText = "Keys";

        private RectTransform _rt;
        private string _fullText;
        private float _expandedWidth;

        public bool IsCollapsed { get; private set; }

        private void Start()
        {
            _rt = (RectTransform)transform;
            _expandedWidth = _rt.sizeDelta.x;
            _fullText = label != null ? label.text : "";
            if (toggle != null) toggle.onClick.AddListener(Toggle);
            if (label != null && icon != null && icon.enabled)
                label.rectTransform.offsetMin = new Vector2(56f, label.rectTransform.offsetMin.y); // room for the keyboard icon
        }

        public void Toggle()
        {
            IsCollapsed = !IsCollapsed;
            bool hasIcon = icon != null && icon.enabled && icon.sprite != null;
            if (label != null)
            {
                label.gameObject.SetActive(!IsCollapsed || !hasIcon);
                label.text = IsCollapsed ? collapsedText : _fullText;
            }
            float collapsed = hasIcon ? 64f : 96f;
            _rt.sizeDelta = new Vector2(IsCollapsed ? collapsed : _expandedWidth, _rt.sizeDelta.y);
        }

#if UNITY_EDITOR
        public void EditorConfigure(Button newToggle, TMP_Text newLabel, Image newIcon)
        {
            toggle = newToggle;
            label = newLabel;
            icon = newIcon;
        }
#endif
    }
}
