using System;
using Lifetopia.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Lifetopia.UI
{
    /// <summary>
    /// The Settings page of the Game Menu (M3.8-C), built in code: Music, Ambience, Sound Effects sliders, Mute All,
    /// Reset to Default and Back. Changes apply at once through <see cref="AudioManager"/> (which saves them on their
    /// own key after a short delay). Mute All keeps the slider values. Uses UI Asset Pack 02 Batch P when the local skin
    /// is registered, plain rounded shapes otherwise (public build).
    /// Layout (reference px): every row is <see cref="RowHeight"/> high so each control is about 44 CSS px on a phone at
    /// the HUD minimum scale (0.52 CSS px per reference px); the whole row is the touch target.
    /// Keyboard: Up/Down choose a row, Left/Right change a slider by 10 %, Enter/Space toggle, Esc goes back (menu).
    /// </summary>
    public sealed class AudioSettingsView
    {
        public const float RowHeight = 86f;
        public const float RowGap = 4f;
        public const float WindowWidth = 620f;
        public const float WindowHeight = 552f;

        private readonly AudioManager _audio;
        private readonly Action _onBack;
        private readonly Slider[] _sliders = new Slider[3];
        private readonly TMP_Text[] _values = new TMP_Text[3];
        private Toggle _mute;
        private bool _syncing;
        private bool _subscribed;

        public GameObject Root { get; private set; }
        public Slider MusicSlider => _sliders[0];
        public Slider AmbienceSlider => _sliders[1];
        public Slider SfxSlider => _sliders[2];
        public Toggle MuteToggle => _mute;
        public Button ResetButton { get; private set; }
        public Button BackButton { get; private set; }

        public AudioSettingsView(AudioManager audio, Action onBack)
        {
            _audio = audio;
            _onBack = onBack;
        }

        public static AudioBus BusAt(int row) => row == 0 ? AudioBus.Music : row == 1 ? AudioBus.Ambience : AudioBus.Sfx;

        public void Build(Transform parent)
        {
            RectTransform root = UiBuild.NewRect("Settings", parent);
            UiBuild.Stretch(root, 24f);
            Root = root.gameObject;

            TMP_Text title = UiBuild.Label(root, "Title", "Settings", 34, FontStyle.Bold, TextAnchor.UpperCenter, UiPalette.Ink, heading: true);
            UiBuild.Place(title.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(520f, 46f), new Vector2(0.5f, 1f));

            float y = -50f;
            string[] names = { "Music", "Ambience", "Sound Effects" };
            UiIcon[] icons = { UiIcon.Music, UiIcon.Music, UiIcon.Sfx };
            for (int i = 0; i < 3; i++)
            {
                int row = i;
                _sliders[i] = BuildSliderRow(root, names[i], icons[i], y, out _values[i]);
                _sliders[i].onValueChanged.AddListener(v => OnSlider(row, v));
                y -= RowHeight + RowGap;
            }
            _mute = BuildMuteRow(root, y);
            _mute.onValueChanged.AddListener(OnMute);

            ResetButton = UiBuild.WoodButton(root, "Reset", "Reset to Default", UiPalette.Cream, 22, OnReset, out _, UiFrame.ButtonCream, UiIcon.Restart);
            UiBuild.Place((RectTransform)ResetButton.transform, new Vector2(0.5f, 0f), new Vector2(-136f, 4f), new Vector2(260f, 72f), new Vector2(0.5f, 0f));
            BackButton = UiBuild.WoodButton(root, "Back", "Back", UiPalette.Leaf, 24, () => _onBack?.Invoke(), out _, UiFrame.ButtonLeaf);
            UiBuild.Place((RectTransform)BackButton.transform, new Vector2(0.5f, 0f), new Vector2(136f, 4f), new Vector2(260f, 72f), new Vector2(0.5f, 0f));

            LinkNavigation();
            Root.SetActive(false);
        }

        /// <summary>Shows the page with the current values and selects the first slider (keyboard).</summary>
        public void Show()
        {
            if (Root == null) return;
            Sync(_audio != null ? _audio.Settings : AudioSettingsData.Default);
            if (_audio != null && !_subscribed) { _audio.SettingsChanged += Sync; _subscribed = true; }
            Root.SetActive(true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(MusicSlider.gameObject);
        }

        public void Hide()
        {
            if (Root == null) return;
            if (_audio != null && _subscribed) { _audio.SettingsChanged -= Sync; _subscribed = false; }
            if (Root.activeSelf && EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null
                && EventSystem.current.currentSelectedGameObject.transform.IsChildOf(Root.transform))
                EventSystem.current.SetSelectedGameObject(null);
            Root.SetActive(false);
        }

        public bool IsShown => Root != null && Root.activeSelf;

        /// <summary>Percent text for a slider value (tests).</summary>
        public static string Percent(float v) => Mathf.RoundToInt(Mathf.Clamp01(v) * 100f) + "%";

        private void Sync(AudioSettingsData s)
        {
            _syncing = true;
            for (int i = 0; i < 3; i++)
            {
                float v = s.Volume(BusAt(i));
                _sliders[i].SetValueWithoutNotify(v);
                _values[i].text = Percent(v);
            }
            _mute.SetIsOnWithoutNotify(s.muted);
            RefreshMuteVisual(s.muted);
            _syncing = false;
        }

        private void OnSlider(int row, float v)
        {
            _values[row].text = Percent(v);
            if (_syncing || _audio == null) return;
            _audio.SetVolume(BusAt(row), v);
            // Effects preview: one click per 10 % step crossed, at most every PreviewInterval (a drag never rattles).
            if (BusAt(row) == AudioBus.Sfx && ShouldPreview(_lastPreviewStep, v, Time.unscaledTime - _lastPreviewTime))
            {
                _lastPreviewStep = PreviewStep(v);
                _lastPreviewTime = Time.unscaledTime;
                _audio.PlaySfx(AudioCue.UiClick);
            }
        }

        public const float PreviewInterval = 0.2f;
        private int _lastPreviewStep = -1;
        private float _lastPreviewTime = float.NegativeInfinity;

        public static int PreviewStep(float v) => Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(v) * 10f), 0, 10);

        /// <summary>True when the slider reached another 10 % step and the last preview is old enough (tests).</summary>
        public static bool ShouldPreview(int lastStep, float v, float secondsSinceLast) =>
            PreviewStep(v) != lastStep && secondsSinceLast >= PreviewInterval;

        private void OnMute(bool on)
        {
            RefreshMuteVisual(on);
            if (_syncing || _audio == null) return;
            if (on) { _audio.PlaySfx(AudioCue.UiToggle); _audio.SetMuted(true); }
            else { _audio.SetMuted(false); _audio.PlaySfx(AudioCue.UiToggle); }
        }

        private void OnReset()
        {
            if (_audio == null) return;
            _audio.ResetToDefault();
            _audio.PlaySfx(AudioCue.UiClick);
        }

        // ---- Building ----------------------------------------------------------------------------------------

        private Slider BuildSliderRow(RectTransform root, string label, UiIcon icon, float y, out TMP_Text value)
        {
            RectTransform row = Row(root, label + "Row", y);
            AddIconAndLabel(row, label, icon);

            RectTransform sliderRt = UiBuild.NewRect("Slider", row);
            // The whole right part of the row is the hit area (transparent), the track is drawn inside it.
            sliderRt.anchorMin = new Vector2(0f, 0f);
            sliderRt.anchorMax = new Vector2(1f, 1f);
            sliderRt.pivot = new Vector2(0.5f, 0.5f);
            sliderRt.offsetMin = new Vector2(232f, 0f);
            sliderRt.offsetMax = new Vector2(-94f, 0f);
            var hit = sliderRt.gameObject.AddComponent<NonDrawingGraphic>();
            hit.raycastTarget = true;

            Image track = UiBuild.SkinnedPanel(sliderRt, "Track", UiFrame.SliderTrack, new Color(UiPalette.Sand.r * 0.92f, UiPalette.Sand.g * 0.88f, UiPalette.Sand.b * 0.82f, 1f), 12);
            Center(track.rectTransform, 24f, 10f);

            RectTransform fillArea = UiBuild.NewRect("FillArea", sliderRt);
            Center(fillArea, 24f, 14f);
            Image fill = UiBuild.Panel(fillArea, "Fill", UiPalette.Leaf, 12);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.offsetMin = new Vector2(-4f, 3f);
            fill.rectTransform.offsetMax = new Vector2(4f, -3f);

            RectTransform handleArea = UiBuild.NewRect("HandleArea", sliderRt);
            Center(handleArea, RowHeight, 22f);
            Image handle = UiBuild.Panel(handleArea, "Handle", UiPalette.Wood, 22);
            handle.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            handle.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            handle.rectTransform.sizeDelta = new Vector2(44f, 44f);
            if (UiSkins.ApplyIcon(handle, UiIcon.SliderThumb)) handle.type = Image.Type.Simple;
            else
            {
                // Plain thumb: wood ring with a cream centre.
                Image inner = UiBuild.Panel(handle.transform, "Inner", UiPalette.Cream, 18);
                UiBuild.Stretch(inner.rectTransform, 4f);
            }

            var slider = sliderRt.gameObject.AddComponent<Slider>();
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            ColorBlock colors = slider.colors;
            colors.highlightedColor = new Color(1f, 0.97f, 0.88f, 1f);
            colors.selectedColor = new Color(0.86f, 0.95f, 0.8f, 1f);
            colors.pressedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            slider.colors = colors;

            value = UiBuild.Label(row, "Value", "0%", 24, FontStyle.Bold, TextAnchor.MiddleRight, UiPalette.Ink);
            UiBuild.Place(value.rectTransform, new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(72f, RowHeight), new Vector2(1f, 0.5f));
            return slider;
        }

        private Image _toggleOff, _toggleOn, _toggleKnob;
        private bool _skinnedToggle;

        private Toggle BuildMuteRow(RectTransform root, float y)
        {
            RectTransform row = Row(root, "MuteRow", y);
            var hit = row.gameObject.AddComponent<NonDrawingGraphic>();
            hit.raycastTarget = true;
            AddIconAndLabel(row, "Mute All", UiIcon.Mute);

            RectTransform sw = UiBuild.NewRect("Switch", row);
            UiBuild.Place(sw, new Vector2(1f, 0.5f), new Vector2(-4f, 0f), new Vector2(120f, 72f), new Vector2(1f, 0.5f));
            _toggleOff = sw.gameObject.AddComponent<Image>();
            _toggleOff.raycastTarget = false;
            RectTransform onRt = UiBuild.NewRect("On", sw);
            UiBuild.Stretch(onRt);
            _toggleOn = onRt.gameObject.AddComponent<Image>();
            _toggleOn.raycastTarget = false;
            _skinnedToggle = UiSkins.ApplyIcon(_toggleOff, UiIcon.ToggleOff) & UiSkins.ApplyIcon(_toggleOn, UiIcon.ToggleOn);
            if (!_skinnedToggle)
            {
                // Plain switch: sand pill (off) / leaf pill (on) with a cream knob.
                _toggleOff.sprite = RoundedSprites.Get(30);
                _toggleOff.type = Image.Type.Sliced;
                _toggleOff.color = UiPalette.Wood;
                _toggleOn.sprite = RoundedSprites.Get(30);
                _toggleOn.type = Image.Type.Sliced;
                _toggleOn.color = UiPalette.Leaf;
                onRt.offsetMin = new Vector2(4f, 4f);
                onRt.offsetMax = new Vector2(-4f, -4f);
                _toggleKnob = UiBuild.Panel(sw, "Knob", UiPalette.Cream, 24);
                _toggleKnob.rectTransform.sizeDelta = new Vector2(52f, 52f);
            }

            var toggle = row.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = hit;
            toggle.graphic = null; // visuals are switched in RefreshMuteVisual (no fade)
            toggle.transition = Selectable.Transition.None;
            return toggle;
        }

        private void RefreshMuteVisual(bool on)
        {
            if (_toggleOn == null) return;
            _toggleOn.enabled = on;
            if (!_skinnedToggle) _toggleOff.color = on ? UiPalette.Leaf : new Color(0.72f, 0.62f, 0.5f, 1f);
            if (_toggleKnob != null)
            {
                RectTransform k = _toggleKnob.rectTransform;
                k.anchorMin = k.anchorMax = new Vector2(on ? 1f : 0f, 0.5f);
                k.pivot = new Vector2(on ? 1f : 0f, 0.5f);
                k.anchoredPosition = new Vector2(on ? -10f : 10f, 0f);
            }
        }

        private static RectTransform Row(RectTransform root, string name, float y)
        {
            RectTransform row = UiBuild.NewRect(name, root);
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = new Vector2(1f, 1f);
            row.pivot = new Vector2(0.5f, 1f);
            row.sizeDelta = new Vector2(0f, RowHeight);
            row.anchoredPosition = new Vector2(0f, y);
            Image band = UiBuild.SkinnedPanel(row, "Band", UiFrame.PanelInset, new Color(UiPalette.Sand.r, UiPalette.Sand.g, UiPalette.Sand.b, 0.45f), 14);
            UiBuild.Stretch(band.rectTransform, 3f);
            return row;
        }

        private static void AddIconAndLabel(RectTransform row, string label, UiIcon icon)
        {
            RectTransform iconRt = UiBuild.NewRect("Icon", row);
            UiBuild.Place(iconRt, new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(44f, 44f), new Vector2(0f, 0.5f));
            var img = iconRt.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            bool hasIcon = UiSkins.ApplyIcon(img, icon);
            img.enabled = hasIcon;
            TMP_Text text = UiBuild.Label(row, "Label", label, 24, FontStyle.Bold, TextAnchor.MiddleLeft, UiPalette.Ink);
            float left = hasIcon ? 70f : 20f;
            UiBuild.Place(text.rectTransform, new Vector2(0f, 0.5f), new Vector2(left, 0f), new Vector2(232f - left, RowHeight), new Vector2(0f, 0.5f));
        }

        private static void Center(RectTransform rt, float height, float horizontalInset)
        {
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(-2f * horizontalInset, height);
            rt.anchoredPosition = Vector2.zero;
        }

        private void LinkNavigation()
        {
            Selectable[] order = { _sliders[0], _sliders[1], _sliders[2], _mute, BackButton };
            for (int i = 0; i < order.Length; i++)
            {
                Navigation n = new Navigation { mode = Navigation.Mode.Explicit };
                n.selectOnUp = i > 0 ? order[i - 1] : null;
                n.selectOnDown = i + 1 < order.Length ? order[i + 1] : null;
                if (order[i] == BackButton) n.selectOnLeft = ResetButton;
                order[i].navigation = n;
            }
            ResetButton.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit, selectOnUp = _mute, selectOnRight = BackButton,
            };
        }
    }
}
