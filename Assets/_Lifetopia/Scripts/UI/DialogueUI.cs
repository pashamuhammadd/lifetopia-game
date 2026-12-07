using TMPro;
using System;
using Lifetopia.Controls;
using Lifetopia.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Lifetopia.UI
{
    /// <summary>
    /// Simple modal dialogue box. While open it blocks gameplay input through the
    /// GameplayInputGate, so the player stands still and E/tap advances the text instead.
    /// Escape (Cancel) closes it immediately. Clicking/tapping the panel also advances.
    /// M3.8-B: optional speaker portrait (NPCs with local art). Without a portrait the layout is exactly the
    /// approved M3.8-A one; with one, the portrait shows at the left and the listed texts shift right.
    /// </summary>
    public sealed class DialogueUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text speakerLabel;
        [SerializeField] private TMP_Text bodyLabel;
        [SerializeField] private TMP_Text continueHint;
        [SerializeField] private Button advanceButton;

        [Header("Portrait (optional)")]
        [SerializeField] private Image portraitImage;
        [Tooltip("Moved right by Portrait Inset while a portrait is shown (nameplate, speaker, body, hint).")]
        [SerializeField] private RectTransform[] shiftWithPortrait = Array.Empty<RectTransform>();
        [SerializeField, Min(0f)] private float portraitInset = 184f;

        [SerializeField] private PlayerInputReader input;
        [SerializeField] private GameplayInputGate gate;

        [SerializeField] private string continueText = "Press E or tap to continue";
        [SerializeField] private string closeText = "Press E or tap to close";

        private string[] _lines = Array.Empty<string>();
        private int _index;
        private Vector2[] _baseMin;
        private Vector2[] _baseMax;
        private bool _shifted;

        public event Action Opened;
        public event Action Closed;
        /// <summary>Raised when the next line is shown (not on open or close; M3.8-C sound).</summary>
        public event Action LineAdvanced;

        /// <summary>Speaker of the open dialogue (empty when closed).</summary>
        public string Speaker { get; private set; } = "";

        public bool IsOpen { get; private set; }

        /// <summary>Index of the line currently shown (for tests).</summary>
        public int LineIndex => _index;
        /// <summary>True while a portrait is shown (for tests).</summary>
        public bool ShowsPortrait => portraitImage != null && portraitImage.gameObject.activeSelf && portraitImage.sprite != null;

        private void Awake()
        {
            if (panel != null) panel.SetActive(false);
            if (portraitImage != null) portraitImage.gameObject.SetActive(false);
            if (advanceButton != null) advanceButton.onClick.AddListener(Advance);
        }

        private void OnDestroy()
        {
            if (advanceButton != null) advanceButton.onClick.RemoveListener(Advance);
            if (IsOpen && gate != null) gate.Unblock(this);
        }

        public void Open(string speaker, string[] lines) => Open(speaker, lines, null);

        public void Open(string speaker, string[] lines, Sprite portrait)
        {
            if (IsOpen || lines == null || lines.Length == 0) return;
            SetPortrait(portrait);

            _lines = lines;
            _index = 0;
            IsOpen = true;
            Speaker = speaker ?? "";
            if (panel != null) panel.SetActive(true);
            if (speakerLabel != null) speakerLabel.text = speaker;
            ShowLine();

            if (gate != null) gate.Block(this);
            if (input != null)
            {
                input.UiSubmitPerformed += Advance;
                input.CancelPerformed += Close;
            }
            Opened?.Invoke();
        }

        public void Advance()
        {
            if (!IsOpen) return;
            if (_index + 1 < _lines.Length)
            {
                _index++;
                ShowLine();
                LineAdvanced?.Invoke();
            }
            else
            {
                Close();
            }
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            Speaker = "";
            if (panel != null) panel.SetActive(false);
            if (input != null)
            {
                input.UiSubmitPerformed -= Advance;
                input.CancelPerformed -= Close;
            }
            if (gate != null) gate.Unblock(this);
            SetPortrait(null);
            Closed?.Invoke();
        }

        private void SetPortrait(Sprite portrait)
        {
            bool show = portrait != null && portraitImage != null;
            if (portraitImage != null)
            {
                portraitImage.sprite = portrait;
                portraitImage.preserveAspect = true;
                portraitImage.gameObject.SetActive(show);
            }
            if (show == _shifted || shiftWithPortrait == null) return;
            if (_baseMin == null)
            {
                _baseMin = new Vector2[shiftWithPortrait.Length];
                _baseMax = new Vector2[shiftWithPortrait.Length];
                for (int i = 0; i < shiftWithPortrait.Length; i++)
                {
                    if (shiftWithPortrait[i] == null) continue;
                    _baseMin[i] = shiftWithPortrait[i].offsetMin;
                    _baseMax[i] = shiftWithPortrait[i].offsetMax;
                }
            }
            for (int i = 0; i < shiftWithPortrait.Length; i++)
            {
                RectTransform rt = shiftWithPortrait[i];
                if (rt == null) continue;
                Vector2 min = _baseMin[i], max = _baseMax[i];
                if (show)
                {
                    min.x += portraitInset;
                    if (Mathf.Approximately(rt.anchorMin.x, rt.anchorMax.x)) max.x += portraitInset; // fixed width: move
                }
                rt.offsetMin = min;
                rt.offsetMax = max;
            }
            _shifted = show;
        }

        private void ShowLine()
        {
            if (bodyLabel != null) bodyLabel.text = _lines[_index];
            if (continueHint != null) continueHint.text = _index + 1 < _lines.Length ? continueText : closeText;
        }
    }
}
