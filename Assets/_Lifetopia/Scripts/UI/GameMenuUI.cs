using System;
using TMPro;
using Lifetopia.Audio;
using Lifetopia.Controls;
using Lifetopia.Core;
using Lifetopia.SaveSystem;
using UnityEngine;
using UnityEngine.UI;

namespace Lifetopia.UI
{
    /// <summary>
    /// Small game menu on its own overlay canvas (built in code): a "Menu" button left of the time HUD opens a
    /// window with the actual save status, Resume Game, Controls (the real bindings) and "New Game". New Game
    /// asks for confirmation before
    /// <see cref="SaveGameHost.StartNewGame"/> deletes the local save.
    /// While open it blocks gameplay and pauses game time (like the bag); a full-screen backdrop swallows taps.
    /// Esc (Cancel) closes it. The Menu button hides while another modal blocks gameplay (bag, market,
    /// decorating, fishing), so it never competes with their controls.
    /// M3.8-C: Settings (audio volumes, Mute All) when an <see cref="AudioManager"/> is assigned; the window grows while
    /// the Settings page is shown so each row stays about 44 CSS px high on phones.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public sealed class GameMenuUI : MonoBehaviour
    {
        [SerializeField] private SaveGameHost save;
        [SerializeField] private GameplayInputGate gate;
        [SerializeField] private PlayerInputReader input;
        [Tooltip("Optional (M3.8-C): shows the Settings page.")]
        [SerializeField] private AudioManager audioManager;

        [Header("Layout (reference pixels, HudScale 1600x900)")]
        [Tooltip("Menu button position from the top-right of the safe area (left of the time HUD).")]
        [SerializeField] private Vector2 buttonPosition = new Vector2(-446f, -20f);
        [SerializeField] private Vector2 buttonSize = new Vector2(96f, 64f);
        [SerializeField] private int sortingOrder = 12;

        private GameObject _menuButton, _backdrop, _mainView, _confirmView, _controlsView;
        private RectTransform _window;
        private AudioSettingsView _settings;
        private static readonly Vector2 MainWindowSize = new Vector2(580f, 420f);
        private TMP_Text _status;
        private Image _statusIcon;
        private bool _built;

        public bool IsOpen { get; private set; }
        public bool IsConfirming => IsOpen && _confirmView != null && _confirmView.activeSelf;

        // Exposed for automated UI tests.
        public Button MenuButton { get; private set; }
        public Button NewGameButton { get; private set; }
        public Button ConfirmButton { get; private set; }
        public Button CancelButton { get; private set; }
        /// <summary>"Resume Game" (closes the menu).</summary>
        public Button CloseButton { get; private set; }
        public Button ControlsButton { get; private set; }
        public bool IsShowingControls => IsOpen && _controlsView != null && _controlsView.activeSelf;
        public Button SettingsButton { get; private set; }
        public AudioSettingsView SettingsView => _settings;
        public bool IsShowingSettings => IsOpen && _settings != null && _settings.IsShown;

        /// <summary>Menu opened / closed (sounds). <see cref="Navigated"/>: a page change inside the menu.</summary>
        public event Action Opened;
        public event Action Closed;
        public event Action Navigated;

        /// <summary>Accurate input help (keep in sync with the input actions, PlayerInputReader and DecoratingController).</summary>
        public const string ControlsText =
            "Move: WASD / Arrow keys, or the joystick\n" +
            "Interact: E, or the Interact button\n" +
            "Bag: B or I     Hotbar: 1-5, or tap a slot\n" +
            "Menu and close: Esc\n" +
            "Decorating: arrows move, E place, R rotate,\nTab next item, Delete store";

        private void Start()
        {
            if (save == null || gate == null)
            {
                Debug.LogError("[Lifetopia] GameMenuUI needs a SaveGameHost and a GameplayInputGate.", this);
                enabled = false;
                return;
            }
            Build();
            gate.BlockedChanged += OnGateChanged;
            if (input != null) input.CancelPerformed += OnCancel;
            save.Saved += OnSaved;
            OnGateChanged(gate.IsBlocked);
        }

        private void OnDestroy()
        {
            if (gate != null)
            {
                gate.BlockedChanged -= OnGateChanged;
                if (IsOpen) gate.Unblock(this);
            }
            if (input != null) input.CancelPerformed -= OnCancel;
            if (save != null) save.Saved -= OnSaved;
        }

        public bool Open()
        {
            if (!_built || IsOpen || gate.IsBlocked) return false;
            IsOpen = true;
            gate.Block(this, true);
            _backdrop.SetActive(true);
            ShowConfirm(false);
            RefreshStatus();
            Opened?.Invoke();
            return true;
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            _settings?.Hide();
            _backdrop.SetActive(false);
            gate.Unblock(this);
            Closed?.Invoke();
        }

        public void AskNewGame()
        {
            if (!IsOpen) return;
            ShowConfirm(true);
            Navigated?.Invoke();
        }

        public void ConfirmNewGame()
        {
            if (!IsConfirming) return;
            ConfirmButton.interactable = false;
            CancelButton.interactable = false;
            gate.Unblock(this);
            IsOpen = false;
            save.StartNewGame();
        }

        private void OnCancel()
        {
            if (!IsOpen) return;
            if (IsConfirming || IsShowingControls || IsShowingSettings) { ShowConfirm(false); Navigated?.Invoke(); }
            else Close();
        }

        private void OnGateChanged(bool blocked)
        {
            // Hidden while any other modal is open; stays visible (behind the backdrop) while this menu is open.
            if (_menuButton != null) _menuButton.SetActive(!blocked || IsOpen);
        }

        private void OnSaved(SaveWriteResult _) { if (IsOpen) RefreshStatus(); }

        public void ShowControls()
        {
            if (!IsOpen) return;
            _mainView.SetActive(false);
            _confirmView.SetActive(false);
            _controlsView.SetActive(true);
            Navigated?.Invoke();
        }

        /// <summary>Opens the Settings page (audio). No-op without an AudioManager.</summary>
        public void ShowSettings()
        {
            if (!IsOpen || _settings == null) return;
            _mainView.SetActive(false);
            _confirmView.SetActive(false);
            _controlsView.SetActive(false);
            _window.sizeDelta = new Vector2(AudioSettingsView.WindowWidth, AudioSettingsView.WindowHeight);
            _settings.Show();
            Navigated?.Invoke();
        }

        private void ShowConfirm(bool confirm)
        {
            _settings?.Hide();
            if (_window != null) _window.sizeDelta = MainWindowSize;
            _mainView.SetActive(!confirm);
            _confirmView.SetActive(confirm);
            _controlsView.SetActive(false);
            ConfirmButton.interactable = true;
            CancelButton.interactable = true;
        }

        private void RefreshStatus()
        {
            if (_status == null) return;
            UiIcon icon;
            if (!save.SavingEnabled) { _status.text = "Saving is turned off."; icon = UiIcon.SaveWarning; }
            else if (save.LastWriteResult != SaveWriteResult.Ok) { _status.text = "Progress can't be saved in this browser right now."; icon = UiIcon.SaveWarning; }
            else if (save.LastSavedAt < 0f) { _status.text = "Progress saves automatically on this device."; icon = UiIcon.SavePending; }
            else
            {
                int seconds = Mathf.Max(0, Mathf.RoundToInt(Time.unscaledTime - save.LastSavedAt));
                _status.text = seconds < 5 ? "Progress saved on this device just now."
                    : $"Progress saved on this device {seconds} s ago.";
                icon = UiIcon.SaveOk;
            }
            if (_statusIcon != null) _statusIcon.enabled = UiSkins.ApplyIcon(_statusIcon, icon);
        }

        private void Build()
        {
            if (_built) return;
            _built = true;
            RectTransform safe = UiBuild.SetupOverlayCanvas(gameObject, sortingOrder, HudScale.MinCssPerReferencePixel);

            MenuButton = UiBuild.WoodButton(safe, "MenuButton", "Menu", UiPalette.Cream, 24, () => Open(), out TMP_Text menuLabel, UiFrame.ButtonCream);
            _menuButton = MenuButton.gameObject;
            Vector2 menuSize = buttonSize;
            Sprite menuIcon = UiSkins.Icon(UiIcon.Menu);
            if (menuIcon != null)
            {
                // Skinned: a compact icon button (the touch hit area grows to 44 CSS px via TouchHitAreas).
                menuSize = new Vector2(buttonSize.y, buttonSize.y);
                menuLabel.gameObject.SetActive(false);
                RectTransform iconRt = UiBuild.NewRect("Icon", _menuButton.transform);
                UiBuild.Stretch(iconRt, 13f);
                iconRt.offsetMin += new Vector2(0f, 3f);
                var iconImg = iconRt.gameObject.AddComponent<Image>();
                UiSkins.ApplyIcon(iconImg, UiIcon.Menu);
                iconImg.raycastTarget = false;
            }
            UiBuild.Place((RectTransform)_menuButton.transform, new Vector2(1f, 1f), buttonPosition, menuSize, new Vector2(1f, 1f));

            // Backdrop: dims the game and swallows taps (joystick, world) while the menu is open.
            Image backdrop = UiBuild.Panel(transform, "Backdrop", new Color(0.12f, 0.09f, 0.06f, 0.45f), 2);
            UiBuild.Stretch(backdrop.rectTransform);
            backdrop.raycastTarget = true;
            _backdrop = backdrop.gameObject;
            Image border = UiBuild.Panel(backdrop.transform, "Window", UiPalette.Wood, 20);
            UiBuild.Place(border.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, MainWindowSize, new Vector2(0.5f, 0.5f));
            _window = border.rectTransform;
            border.raycastTarget = true;
            Image window = UiBuild.Panel(border.transform, "Fill", UiPalette.Cream, 18);
            UiBuild.Stretch(window.rectTransform, 5f);
            if (UiSkins.ApplyFrame(border, UiFrame.PanelModal)) window.enabled = false;

            // Main: title, save status, Resume / Controls / New Game.
            _mainView = UiBuild.NewRect("Main", window.transform).gameObject;
            UiBuild.Stretch((RectTransform)_mainView.transform, 24f);
            TMP_Text title = UiBuild.Label(_mainView.transform, "Title", "Menu", 34, FontStyle.Bold, TextAnchor.UpperCenter, UiPalette.Ink, heading: true);
            UiBuild.Place(title.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(500f, 46f), new Vector2(0.5f, 1f));
            RectTransform statusRow = UiBuild.NewRect("StatusRow", _mainView.transform);
            UiBuild.Place(statusRow, new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(500f, 56f), new Vector2(0.5f, 1f));
            RectTransform iconRect = UiBuild.NewRect("StatusIcon", statusRow);
            UiBuild.Place(iconRect, new Vector2(0f, 0.5f), new Vector2(4f, 0f), new Vector2(36f, 36f), new Vector2(0f, 0.5f));
            _statusIcon = iconRect.gameObject.AddComponent<Image>();
            _statusIcon.raycastTarget = false;
            _statusIcon.enabled = false;
            _status = UiBuild.Label(statusRow, "Status", "", 21, FontStyle.Normal, TextAnchor.MiddleCenter, UiPalette.Ink);
            UiBuild.Stretch(_status.rectTransform);
            if (UiSkins.Current != null) _status.rectTransform.offsetMin = new Vector2(46f, 0f);

            Vector2 wide = new Vector2(360f, 64f);
            CloseButton = UiBuild.WoodButton(_mainView.transform, "Resume", "Resume Game", UiPalette.Leaf, 24, Close, out _, UiFrame.ButtonLeaf, UiIcon.Play);
            UiBuild.Place((RectTransform)CloseButton.transform, new Vector2(0.5f, 0f), new Vector2(0f, 168f), wide, new Vector2(0.5f, 0f));
            ControlsButton = UiBuild.WoodButton(_mainView.transform, "Controls", "Controls", UiPalette.Cream, 24, ShowControls, out _, UiFrame.ButtonCream, UiIcon.Help);
            if (audioManager != null)
            {
                // Settings and Controls share the middle row (the window keeps its size).
                Vector2 half = new Vector2(176f, 64f);
                SettingsButton = UiBuild.WoodButton(_mainView.transform, "SettingsButton", "Settings", UiPalette.Cream, 24, ShowSettings, out _, UiFrame.ButtonCream, UiIcon.Settings);
                UiBuild.Place((RectTransform)SettingsButton.transform, new Vector2(0.5f, 0f), new Vector2(-92f, 88f), half, new Vector2(0.5f, 0f));
                UiBuild.Place((RectTransform)ControlsButton.transform, new Vector2(0.5f, 0f), new Vector2(92f, 88f), half, new Vector2(0.5f, 0f));
            }
            else UiBuild.Place((RectTransform)ControlsButton.transform, new Vector2(0.5f, 0f), new Vector2(0f, 88f), wide, new Vector2(0.5f, 0f));
            NewGameButton = UiBuild.WoodButton(_mainView.transform, "NewGame", "New Game", UiPalette.Coral, 24, AskNewGame, out _, UiFrame.ButtonCoral, UiIcon.Restart);
            UiBuild.Place((RectTransform)NewGameButton.transform, new Vector2(0.5f, 0f), new Vector2(0f, 8f), wide, new Vector2(0.5f, 0f));

            // Controls help: the real bindings only.
            _controlsView = UiBuild.NewRect("Controls", window.transform).gameObject;
            UiBuild.Stretch((RectTransform)_controlsView.transform, 24f);
            TMP_Text controlsTitle = UiBuild.Label(_controlsView.transform, "Title", "Controls", 34, FontStyle.Bold, TextAnchor.UpperCenter, UiPalette.Ink, heading: true);
            UiBuild.Place(controlsTitle.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(500f, 46f), new Vector2(0.5f, 1f));
            Image controlsBox = UiBuild.SkinnedPanel(_controlsView.transform, "List", UiFrame.PanelInset, new Color(UiPalette.Sand.r, UiPalette.Sand.g, UiPalette.Sand.b, 0.45f), 14);
            UiBuild.Place(controlsBox.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(520f, 204f), new Vector2(0.5f, 1f));
            TMP_Text controls = UiBuild.Label(controlsBox.transform, "Text", ControlsText, 20, FontStyle.Normal, TextAnchor.MiddleLeft, UiPalette.Ink);
            UiBuild.Stretch(controls.rectTransform, 16f);
            Button back = UiBuild.WoodButton(_controlsView.transform, "Back", "Back", UiPalette.Leaf, 24, () => ShowConfirm(false), out _, UiFrame.ButtonLeaf);
            UiBuild.Place((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(236f, 64f), new Vector2(0.5f, 0f));

            _confirmView = UiBuild.NewRect("Confirm", window.transform).gameObject;
            UiBuild.Stretch((RectTransform)_confirmView.transform, 24f);
            TMP_Text askTitle = UiBuild.Label(_confirmView.transform, "Title", "Start a new game?", 32, FontStyle.Bold, TextAnchor.UpperCenter, UiPalette.Ink, heading: true);
            UiBuild.Place(askTitle.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(500f, 46f), new Vector2(0.5f, 1f));
            TMP_Text warning = UiBuild.Label(_confirmView.transform, "Warning",
                "Your coins, items, farm, house and quest progress on this device will be deleted.",
                22, FontStyle.Normal, TextAnchor.MiddleCenter, UiPalette.Ink);
            UiBuild.Place(warning.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(500f, 100f), new Vector2(0.5f, 1f));
            CancelButton = UiBuild.WoodButton(_confirmView.transform, "Cancel", "Cancel", UiPalette.Cream, 24, () => ShowConfirm(false), out _, UiFrame.ButtonCream);
            UiBuild.Place((RectTransform)CancelButton.transform, new Vector2(0.5f, 0f), new Vector2(-130f, 8f), new Vector2(240f, 72f), new Vector2(0.5f, 0f));
            ConfirmButton = UiBuild.WoodButton(_confirmView.transform, "ConfirmNewGame", "Delete & Restart", UiPalette.Coral, 24, ConfirmNewGame, out _, UiFrame.ButtonCoral);
            UiBuild.Place((RectTransform)ConfirmButton.transform, new Vector2(0.5f, 0f), new Vector2(130f, 8f), new Vector2(240f, 72f), new Vector2(0.5f, 0f));

            if (audioManager != null)
            {
                _settings = new AudioSettingsView(audioManager, () => { ShowConfirm(false); Navigated?.Invoke(); });
                _settings.Build(window.transform);
            }

            _controlsView.SetActive(false);
            _confirmView.SetActive(false);
            _backdrop.SetActive(false);
            TouchHitAreas hits = GetComponent<TouchHitAreas>();
            if (hits != null) hits.Rescan();
        }
    }
}
