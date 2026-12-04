using TMPro;
using Lifetopia.Core;
using Lifetopia.Quests;
using UnityEngine;
using UnityEngine.UI;

namespace Lifetopia.UI
{
    /// <summary>
    /// Quest tracker on its own overlay canvas (built in code), top-left under the controls hint:
    /// quest title, step counter and the active step's instruction. Tap/click toggles a compact view
    /// (title + counter only) for small screens. Hidden while any modal blocks gameplay (bag, market,
    /// menu, decorating, fishing) so it never covers their controls. After the last step it shows the
    /// reward for a few seconds, then hides for good. Updates only on quest events.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public sealed class QuestHud : MonoBehaviour
    {
        [SerializeField] private QuestHost quests;
        [SerializeField] private GameplayInputGate gate;

        [Header("Layout (reference pixels, HudScale 1600x900)")]
        [SerializeField] private Vector2 position = new Vector2(14f, -86f);
        [SerializeField] private float width = 420f;
        [SerializeField] private float expandedHeight = 100f;
        [SerializeField] private float compactHeight = 52f;
        [SerializeField] private int sortingOrder = 4;
        [Tooltip("Real seconds the completion message stays visible.")]
        [SerializeField, Range(1f, 20f)] private float completeMessageSeconds = 6f;

        private RectTransform _panel;
        private TMP_Text _title, _counter, _step;
        private Image _marker, _chevron;
        private RectTransform _progressTrack, _progressFill;
        private bool _compact;
        private bool _subscribed;
        private float _hideAt = -1f;
        private bool _finishedShown;

        public bool IsVisible => _panel != null && _panel.gameObject.activeSelf;
        public string StepText => _step != null ? _step.text : "";
        public string CounterText => _counter != null ? _counter.text : "";
        public bool IsCompact => _compact;

        private void Start()
        {
            if (quests == null || quests.Progress == null)
            {
                Debug.LogWarning("[Lifetopia] QuestHud has no quest to show.", this);
                enabled = false;
                return;
            }
            Build();
            quests.Progress.Changed += Refresh;
            quests.RewardPaid += OnRewardPaid;
            if (gate != null) gate.BlockedChanged += OnGateChanged;
            _subscribed = true;
            Refresh();
        }

        private void OnDestroy()
        {
            if (!_subscribed) return;
            quests.Progress.Changed -= Refresh;
            quests.RewardPaid -= OnRewardPaid;
            if (gate != null) gate.BlockedChanged -= OnGateChanged;
        }

        private void Update()
        {
            if (_hideAt >= 0f && Time.unscaledTime >= _hideAt)
            {
                _hideAt = -1f;
                _finishedShown = true;
                Refresh();
            }
        }

        /// <summary>Toggles the compact view (also on tap).</summary>
        public void ToggleCompact()
        {
            _compact = !_compact;
            Refresh();
        }

        private void OnRewardPaid(int amount)
        {
            _hideAt = Time.unscaledTime + completeMessageSeconds;
            Refresh();
        }

        private void OnGateChanged(bool _) => Refresh();

        private void Refresh()
        {
            if (_panel == null) return;
            QuestProgress p = quests.Progress;
            bool celebrating = _hideAt >= 0f;
            bool show = (p.HasActiveStep || (celebrating && !_finishedShown)) && (gate == null || !gate.IsBlocked);
            _panel.gameObject.SetActive(show);
            if (!show) return;

            _title.text = "Quest: " + p.Definition.Title;
            if (p.HasActiveStep)
            {
                _counter.text = $"{p.StepIndex + 1}/{p.Definition.StepCount}";
                int required = p.ActiveStepRequired;
                _step.text = required > 1 ? $"{p.ActiveStep.text} ({p.StepProgress}/{required})" : p.ActiveStep.text;
            }
            else
            {
                _counter.text = "Done";
                int reward = p.Definition.RewardCoins;
                _step.text = reward > 0 ? $"Quest complete! +{reward} coins" : "Quest complete!";
            }
            _step.gameObject.SetActive(!_compact);
            _panel.sizeDelta = new Vector2(width, _compact ? compactHeight : expandedHeight);

            // Visual only: share of finished steps (the quest logic and reward are unchanged).
            int count = Mathf.Max(1, p.Definition.StepCount);
            float done = p.HasActiveStep ? p.StepIndex / (float)count : 1f;
            _progressFill.anchorMax = new Vector2(Mathf.Clamp01(done), 1f);
            _progressTrack.gameObject.SetActive(!_compact);
            if (_marker != null) UiSkins.ApplyIcon(_marker, p.HasActiveStep ? UiIcon.QuestBullet : UiIcon.QuestComplete);
            if (_chevron != null) UiSkins.ApplyIcon(_chevron, _compact ? UiIcon.ChevronDown : UiIcon.ChevronUp);
        }

        private void Build()
        {
            RectTransform safe = UiBuild.SetupOverlayCanvas(gameObject, sortingOrder, HudScale.MinCssPerReferencePixel);
            Image border = UiBuild.Panel(safe, "QuestPanel", UiPalette.Wood, 16);
            border.raycastTarget = true;
            _panel = border.rectTransform;
            UiBuild.Place(_panel, new Vector2(0f, 1f), position, new Vector2(width, expandedHeight), new Vector2(0f, 1f));
            var button = border.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(ToggleCompact);

            Image fill = UiBuild.Panel(_panel, "Fill", UiPalette.Cream, 14);
            UiBuild.Stretch(fill.rectTransform, 4f);
            bool skinned = UiSkins.ApplyFrame(border, UiFrame.QuestPanel);
            if (skinned) fill.enabled = false;
            if (skinned && UiSkins.Icon(UiIcon.QuestBullet) != null)
            {
                _marker = UiBuild.NewRect("Marker", fill.transform).gameObject.AddComponent<Image>();
                _marker.raycastTarget = false;
                UiBuild.Place(_marker.rectTransform, new Vector2(0f, 1f), new Vector2(4f, -8f), new Vector2(26f, 26f), new Vector2(0f, 1f));
            }
            else
            {
                Image accent = UiBuild.Panel(fill.transform, "Accent", UiPalette.Leaf, 6);
                UiBuild.Place(accent.rectTransform, new Vector2(0f, 1f), new Vector2(10f, -12f), new Vector2(8f, 24f), new Vector2(0f, 1f));
            }
            if (skinned && UiSkins.Icon(UiIcon.ChevronUp) != null)
            {
                _chevron = UiBuild.NewRect("Chevron", fill.transform).gameObject.AddComponent<Image>();
                _chevron.raycastTarget = false;
                _chevron.color = new Color(1f, 1f, 1f, 0.7f);
                UiBuild.Place(_chevron.rectTransform, new Vector2(1f, 1f), new Vector2(-10f, -12f), new Vector2(20f, 20f), new Vector2(1f, 1f));
            }
            float counterRight = _chevron != null ? -34f : -12f;

            _title = UiBuild.Label(fill.transform, "Title", "", 22, FontStyle.Bold, TextAnchor.MiddleLeft, UiPalette.DeepLeaf, heading: true);
            UiBuild.Place(_title.rectTransform, new Vector2(0f, 1f), new Vector2(34f, -6f), new Vector2(width - 140f, 36f), new Vector2(0f, 1f));
            _counter = UiBuild.Label(fill.transform, "Counter", "", 20, FontStyle.Bold, TextAnchor.MiddleRight, UiPalette.Ink);
            UiBuild.Place(_counter.rectTransform, new Vector2(1f, 1f), new Vector2(counterRight, -6f), new Vector2(84f, 36f), new Vector2(1f, 1f));
            _step = UiBuild.Label(fill.transform, "Step", "", 21, FontStyle.Normal, TextAnchor.UpperLeft, UiPalette.Ink);
            UiBuild.Place(_step.rectTransform, new Vector2(0f, 1f), new Vector2(34f, -42f), new Vector2(width - 54f, expandedHeight - 64f), new Vector2(0f, 1f));

            Image track = UiBuild.SkinnedPanel(fill.transform, "Progress", UiFrame.ProgressTrack, new Color(UiPalette.Sand.r, UiPalette.Sand.g, UiPalette.Sand.b, 0.9f), 4);
            if (UiSkins.Current != null) track.pixelsPerUnitMultiplier = 6f; // thin bar: small slice borders
            _progressTrack = track.rectTransform;
            UiBuild.Place(_progressTrack, new Vector2(0f, 0f), new Vector2(34f, 10f), new Vector2(width - 54f, 9f), new Vector2(0f, 0f));
            Image bar = UiBuild.SkinnedPanel(_progressTrack, "Fill", UiFrame.ProgressFill, UiPalette.Leaf, 4);
            if (UiSkins.Current != null) bar.pixelsPerUnitMultiplier = 6f;
            _progressFill = bar.rectTransform;
            _progressFill.anchorMin = Vector2.zero;
            _progressFill.anchorMax = new Vector2(0f, 1f);
            _progressFill.offsetMin = _progressFill.offsetMax = Vector2.zero;
        }
    }
}
