using Lifetopia.Controls;
using Lifetopia.Core;
using Lifetopia.SaveSystem;
using UnityEngine;
using UnityEngine.UI;

namespace Lifetopia.UI
{
    /// <summary>
    /// Small game menu on its own overlay canvas (built in code): a "Menu" button left of the time HUD opens a
    /// window with the save status and "New Game". New Game asks for confirmation before
    /// <see cref="SaveGameHost.StartNewGame"/> deletes the local save.
    /// While open it blocks gameplay and pauses game time (like the bag); a full-screen backdrop swallows taps.
    /// Esc (Cancel) closes it. The Menu button hides while another modal blocks gameplay (bag, market,
    /// decorating, fishing), so it never competes with their controls.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public sealed class GameMenuUI : MonoBehaviour
    {
        [SerializeField] private SaveGameHost save;
        [SerializeField] private GameplayInputGate gate;
        [SerializeField] private PlayerInputReader input;

        [Header("Layout (reference pixels, 1280x720)")]
        [Tooltip("Menu button position from the top-right of the safe area (left of the time HUD).")]
        [SerializeField] private Vector2 buttonPosition = new Vector2(-446f, -20f);
        [SerializeField] private Vector2 buttonSize = new Vector2(96f, 64f);
        [SerializeField, Range(0.3f, 1.5f)] private float minCssPerReferencePixel = 0.62f;
        [SerializeField] private int sortingOrder = 12;

        private GameObject _menuButton, _backdrop, _mainView, _confirmView;
        private Text _status;
        private bool _built;

        public bool IsOpen { get; private set; }
        public bool IsConfirming => IsOpen && _confirmView != null && _confirmView.activeSelf;

        // Exposed for automated UI tests.
        public Button MenuButton { get; private set; }
        public Button NewGameButton { get; private set; }
        public Button ConfirmButton { get; private set; }
        public Button CancelButton { get; private set; }
        public Button CloseButton { get; private set; }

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
            return true;
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            _backdrop.SetActive(false);
            gate.Unblock(this);
        }

        public void AskNewGame()
        {
            if (IsOpen) ShowConfirm(true);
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
            if (IsConfirming) ShowConfirm(false);
            else Close();
        }

        private void OnGateChanged(bool blocked)
        {
            // Hidden while any other modal is open; stays visible (behind the backdrop) while this menu is open.
            if (_menuButton != null) _menuButton.SetActive(!blocked || IsOpen);
        }

        private void OnSaved(SaveWriteResult _) { if (IsOpen) RefreshStatus(); }

        private void ShowConfirm(bool confirm)
        {
            _mainView.SetActive(!confirm);
            _confirmView.SetActive(confirm);
            ConfirmButton.interactable = true;
            CancelButton.interactable = true;
        }

        private void RefreshStatus()
        {
            if (_status == null) return;
            if (!save.SavingEnabled) _status.text = "Saving is turned off.";
            else if (save.LastWriteResult != SaveWriteResult.Ok) _status.text = "Progress can't be saved in this browser right now.";
            else if (save.LastSavedAt < 0f) _status.text = "Progress saves automatically on this device.";
            else
            {
                int seconds = Mathf.Max(0, Mathf.RoundToInt(Time.unscaledTime - save.LastSavedAt));
                _status.text = seconds < 5 ? "Progress saved on this device just now."
                    : $"Progress saved on this device {seconds} s ago.";
            }
        }

        private void Build()
        {
            if (_built) return;
            _built = true;
            RectTransform safe = UiBuild.SetupOverlayCanvas(gameObject, sortingOrder, minCssPerReferencePixel);

            MenuButton = UiBuild.WoodButton(safe, "MenuButton", "Menu", UiPalette.Cream, 24, () => Open(), out _);
            _menuButton = MenuButton.gameObject;
            UiBuild.Place((RectTransform)_menuButton.transform, new Vector2(1f, 1f), buttonPosition, buttonSize, new Vector2(1f, 1f));

            // Backdrop: dims the game and swallows taps (joystick, world) while the menu is open.
            Image backdrop = UiBuild.Panel(transform, "Backdrop", new Color(0.12f, 0.09f, 0.06f, 0.45f), 2);
            UiBuild.Stretch(backdrop.rectTransform);
            backdrop.raycastTarget = true;
            _backdrop = backdrop.gameObject;
            Image border = UiBuild.Panel(backdrop.transform, "Window", UiPalette.Wood, 20);
            UiBuild.Place(border.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(570f, 340f), new Vector2(0.5f, 0.5f));
            border.raycastTarget = true;
            Image window = UiBuild.Panel(border.transform, "Fill", UiPalette.Cream, 18);
            UiBuild.Stretch(window.rectTransform, 5f);

            _mainView = UiBuild.NewRect("Main", window.transform).gameObject;
            UiBuild.Stretch((RectTransform)_mainView.transform, 24f);
            Text title = UiBuild.Label(_mainView.transform, "Title", "Menu", 34, FontStyle.Bold, TextAnchor.UpperCenter, UiPalette.Ink);
            UiBuild.Place(title.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(500f, 46f), new Vector2(0.5f, 1f));
            _status = UiBuild.Label(_mainView.transform, "Status", "", 22, FontStyle.Normal, TextAnchor.MiddleCenter, UiPalette.Ink);
            UiBuild.Place(_status.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -56f), new Vector2(500f, 60f), new Vector2(0.5f, 1f));
            NewGameButton = UiBuild.WoodButton(_mainView.transform, "NewGame", "New Game", UiPalette.Coral, 24, AskNewGame, out _);
            UiBuild.Place((RectTransform)NewGameButton.transform, new Vector2(0.5f, 0f), new Vector2(-126f, 0f), new Vector2(236f, 84f), new Vector2(0.5f, 0f));
            CloseButton = UiBuild.WoodButton(_mainView.transform, "Close", "Close", UiPalette.Leaf, 24, Close, out _);
            UiBuild.Place((RectTransform)CloseButton.transform, new Vector2(0.5f, 0f), new Vector2(126f, 0f), new Vector2(236f, 84f), new Vector2(0.5f, 0f));

            _confirmView = UiBuild.NewRect("Confirm", window.transform).gameObject;
            UiBuild.Stretch((RectTransform)_confirmView.transform, 24f);
            Text askTitle = UiBuild.Label(_confirmView.transform, "Title", "Start a new game?", 32, FontStyle.Bold, TextAnchor.UpperCenter, UiPalette.Ink);
            UiBuild.Place(askTitle.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(500f, 46f), new Vector2(0.5f, 1f));
            Text warning = UiBuild.Label(_confirmView.transform, "Warning",
                "Your coins, items, farm, house and quest progress on this device will be deleted.",
                22, FontStyle.Normal, TextAnchor.MiddleCenter, UiPalette.Ink);
            UiBuild.Place(warning.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(500f, 80f), new Vector2(0.5f, 1f));
            CancelButton = UiBuild.WoodButton(_confirmView.transform, "Cancel", "Cancel", UiPalette.Cream, 24, () => ShowConfirm(false), out _);
            UiBuild.Place((RectTransform)CancelButton.transform, new Vector2(0.5f, 0f), new Vector2(-126f, 0f), new Vector2(236f, 84f), new Vector2(0.5f, 0f));
            ConfirmButton = UiBuild.WoodButton(_confirmView.transform, "ConfirmNewGame", "Delete & Restart", UiPalette.Coral, 24, ConfirmNewGame, out _);
            UiBuild.Place((RectTransform)ConfirmButton.transform, new Vector2(0.5f, 0f), new Vector2(126f, 0f), new Vector2(236f, 84f), new Vector2(0.5f, 0f));

            _confirmView.SetActive(false);
            _backdrop.SetActive(false);
        }
    }
}
