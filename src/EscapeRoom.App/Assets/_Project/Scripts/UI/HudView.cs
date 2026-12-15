using System;
using System.Collections.Generic;
using EscapeRoom.App.Audio;
using EscapeRoom.App.Input;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;
using InputActionType = EscapeRoom.Core.Enums.InputActionType;

namespace EscapeRoom.App.UI
{
    /// <summary>
    /// Lớp UI/HUD mỏng trong Scene_Gameplay, thực thi IHudObserver (Observer Pattern).
    /// Hiển thị đồng hồ làm tròn giây, điểm, màn chơi, kho thẻ, gợi ý BFS và 4 bảng Pause/Settings/Victory/GameOver.
    /// </summary>
    public class HudView : MonoBehaviour, IHudObserver
    {
        public event Action OnResumeClicked;
        public event Action OnSaveClicked;
        public event Action OnLoadClicked;
        public event Action OnRestartClicked;
        public event Action OnNextLevelClicked;
        public event Action OnMainMenuClicked;
        public event Action<string> OnSaveHighScoreClicked;
        public event Action OnToggleDroneAiClicked;
        public event Action OnToggleScoringClicked;

        private AudioManager _audioManager;
        private UnityInputAdapter _inputAdapter;

        private Canvas _hudCanvas;
        private GameObject _hudRoot;
        private GameObject _pauseOverlay;
        private GameObject _settingsOverlay;
        private GameObject _victoryOverlay;
        private GameObject _gameOverOverlay;

        private TMP_Text _levelTitleText;
        private TMP_Text _timerText;
        private TMP_Text _scoreText;
        private TMP_Text _inventoryText;
        private TMP_Text _hintText;
        private TMP_Text _controlsHintText;
        private TMP_Text _pauseStatusText;
        private TMP_Text _victorySummaryText;
        private TMP_Text _gameOverSummaryText;
        private TMP_InputField _playerNameInput;
        private Button _nextLevelButton;
        private Button _saveHighScoreButton;

        private TMP_Text _rebindStatusText;
        private TMP_Text _droneAiButtonLabel;
        private TMP_Text _scoringButtonLabel;
        private readonly Dictionary<InputActionType, TMP_Text> _keyButtonLabels = new Dictionary<InputActionType, TMP_Text>();
        private InputActionType? _listeningAction;
        private int _lastRebindFrame = -1;

        public bool IsListeningForKeyRebind => _listeningAction.HasValue || _lastRebindFrame == Time.frameCount;

        private void Awake()
        {
            BuildUiHierarchy();
        }

        private void Update()
        {
            if (_listeningAction.HasValue)
            {
                PollKeyRebind();
            }
        }

        /// <summary>
        /// Liên kết AudioManager và UnityInputAdapter cho bảng Settings trong game.
        /// </summary>
        public void BindServices(AudioManager audioManager, UnityInputAdapter inputAdapter)
        {
            _audioManager = audioManager;
            _inputAdapter = inputAdapter;
            RefreshSettingsControls();
            RefreshControlsHint();
        }

        /// <summary>
        /// Hiển thị tên màn chơi hiện tại lên thanh HUD trên cùng.
        /// </summary>
        public void SetLevelHeader(string levelId, string levelName, bool hasNextLevel)
        {
            if (_levelTitleText != null)
            {
                _levelTitleText.text = $"{levelId}: {levelName}";
            }

            if (_nextLevelButton != null)
            {
                _nextLevelButton.gameObject.SetActive(hasNextLevel);
            }

            if (_saveHighScoreButton != null)
            {
                _saveHighScoreButton.interactable = true;
                TMP_Text lbl = _saveHighScoreButton.GetComponentInChildren<TMP_Text>();
                if (lbl != null)
                {
                    lbl.text = "Luu diem vao Bang Xep Hang";
                }
            }

            if (_hintText != null)
            {
                _hintText.text = "Tim cac may ATM de xoay hinh mo cua.";
            }
        }

        /// <summary>
        /// Cập nhật nhãn hiển thị 2 Strategy của TV1 trên màn hình Pause.
        /// </summary>
        public void SetStrategyLabels(string droneMode, string scoringName)
        {
            if (_droneAiButtonLabel != null)
            {
                _droneAiButtonLabel.text = $"Drone AI: {droneMode}";
            }

            if (_scoringButtonLabel != null)
            {
                string shortName = string.Equals(scoringName, "TimeBonusScoringStrategy", StringComparison.Ordinal)
                    ? "TimeBonus (1.5x)"
                    : "Standard (1.0x)";
                _scoringButtonLabel.text = $"Tinh diem: {shortName}";
            }
        }

        /// <summary>
        /// Hiển thị thông báo trạng thái ngắn gọn (ví dụ đã lưu/tải JSON thành công hoặc lỗi).
        /// </summary>
        public void ShowPauseStatus(string message)
        {
            if (_pauseStatusText != null)
            {
                _pauseStatusText.text = message ?? string.Empty;
            }
        }

        /// <summary>
        /// Hiển thị thống kê cuối màn khi chiến thắng.
        /// </summary>
        public void SetVictorySummary(int finalScore, float remainingSeconds, int stepsTaken)
        {
            if (_victorySummaryText != null)
            {
                int roundedSec = Mathf.Max(0, Mathf.CeilToInt(remainingSeconds));
                _victorySummaryText.text = $"Diem tong: {finalScore}  |  Thoi gian du: {roundedSec}s  |  So buoc: {stepsTaken}";
            }
        }

        /// <summary>
        /// Hiển thị lý do thua cuộc trên bảng Game Over.
        /// </summary>
        public void SetGameOverSummary(string reason, int currentScore)
        {
            if (_gameOverSummaryText != null)
            {
                _gameOverSummaryText.text = $"{reason}\nDiem hien tai: {currentScore}";
            }
        }

        public void OnTimerChanged(float remainingSeconds)
        {
            if (_timerText == null)
            {
                return;
            }

            int rounded = Mathf.Max(0, Mathf.CeilToInt(remainingSeconds));
            _timerText.text = $"{rounded}s";
            _timerText.color = rounded <= 15 ? new Color(1f, 0.35f, 0.35f, 1f) : Color.white;
        }

        public void OnScoreChanged(int newScore)
        {
            if (_scoreText != null)
            {
                _scoreText.text = $"DIEM: {newScore}";
            }
        }

        public void OnShapeChanged(int slotIndex, ShapeType newShape)
        {
            if (_hintText != null)
            {
                _hintText.text = $"Cot {slotIndex + 1} -> {newShape}";
            }
        }

        public void OnInventoryChanged(IReadOnlyList<string> keycardIds)
        {
            if (_inventoryText == null)
            {
                return;
            }

            if (keycardIds == null || keycardIds.Count == 0)
            {
                _inventoryText.text = "THE TU: (Chua co)";
                return;
            }

            _inventoryText.text = "THE TU: " + string.Join(", ", keycardIds);
        }

        public void OnAtmProximityChanged(string atmId, bool isInRange, string promptMessage)
        {
            if (_hintText != null && isInRange && !string.IsNullOrWhiteSpace(promptMessage))
            {
                _hintText.text = promptMessage;
            }
        }

        public void OnHintProvided(string hintMessage)
        {
            if (_hintText != null)
            {
                _hintText.text = $"[GOI Y BFS] {hintMessage}";
            }
        }

        public void OnDoorUnlocked()
        {
            if (_hintText != null)
            {
                _hintText.text = "CUA THOAT HIEM DA MO! Hay di ra ngoai de chien thang!";
            }
        }

        public void OnGameStateChanged(GameStateType newState)
        {
            _listeningAction = null;
            SetActiveSafe(_hudRoot, newState == GameStateType.Playing);
            SetActiveSafe(_pauseOverlay, newState == GameStateType.Paused);
            SetActiveSafe(_settingsOverlay, false);
            SetActiveSafe(_victoryOverlay, newState == GameStateType.Victory);
            SetActiveSafe(_gameOverOverlay, newState == GameStateType.GameOver);

            if (newState == GameStateType.Paused)
            {
                ShowPauseStatus(string.Empty);
            }
        }

        private void BuildUiHierarchy()
        {
            _hudCanvas = UiElementFactory.CreateOverlayCanvas("Gameplay_HUD_Canvas", sortingOrder: 20);
            _hudCanvas.transform.SetParent(transform, false);

            BuildActiveHud(_hudCanvas.transform);
            BuildPauseOverlay(_hudCanvas.transform);
            BuildSettingsOverlay(_hudCanvas.transform);
            BuildVictoryOverlay(_hudCanvas.transform);
            BuildGameOverOverlay(_hudCanvas.transform);

            OnGameStateChanged(GameStateType.Playing);
        }

        private void BuildActiveHud(Transform parent)
        {
            _hudRoot = new GameObject("ActiveHudRoot");
            _hudRoot.transform.SetParent(parent, false);
            RectTransform rootRect = _hudRoot.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            GameObject topBar = UiElementFactory.CreatePanel(
                _hudRoot.transform,
                "TopBar",
                new Color(0.06f, 0.08f, 0.12f, 0.78f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(20f, -92f),
                new Vector2(-20f, -16f));

            HorizontalLayoutGroup topLayout = topBar.AddComponent<HorizontalLayoutGroup>();
            topLayout.padding = new RectOffset(24, 24, 10, 10);
            topLayout.spacing = 24f;
            topLayout.childAlignment = TextAnchor.MiddleCenter;
            topLayout.childControlWidth = true;
            topLayout.childForceExpandWidth = true;

            _levelTitleText = UiElementFactory.CreateText(topBar.transform, "LevelTitle", "LV01", 26f, TextAlignmentOptions.MidlineLeft, new Color(0.55f, 0.88f, 1f, 1f), 50f);
            _timerText = UiElementFactory.CreateText(topBar.transform, "TimerText", "90s", 42f, TextAlignmentOptions.Center, Color.white, 56f);
            _scoreText = UiElementFactory.CreateText(topBar.transform, "ScoreText", "DIEM: 0", 26f, TextAlignmentOptions.MidlineRight, new Color(1f, 0.88f, 0.4f, 1f), 50f);

            GameObject invBox = UiElementFactory.CreatePanel(
                _hudRoot.transform,
                "InventoryBox",
                new Color(0.06f, 0.08f, 0.12f, 0.72f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(20f, -152f),
                new Vector2(460f, -104f));

            _inventoryText = UiElementFactory.CreateText(invBox.transform, "InventoryText", "THE TU: (Chua co)", 21f, TextAlignmentOptions.MidlineLeft, new Color(1f, 0.86f, 0.42f, 1f), 40f);
            StretchWithPadding(_inventoryText.rectTransform, 14f, 4f);

            GameObject crosshair = UiElementFactory.CreateCenteredCard(_hudRoot.transform, "Crosshair", new Color(1f, 1f, 1f, 0.85f), 8f, 8f);
            crosshair.name = "Crosshair";

            GameObject bottomBar = UiElementFactory.CreatePanel(
                _hudRoot.transform,
                "BottomHintBar",
                new Color(0.06f, 0.08f, 0.12f, 0.78f),
                new Vector2(0.15f, 0f),
                new Vector2(0.85f, 0f),
                new Vector2(0f, 18f),
                new Vector2(0f, 114f));

            UiElementFactory.AddVerticalLayout(bottomBar, 4f, 10);
            _hintText = UiElementFactory.CreateText(bottomBar.transform, "HintText", "Tim cac may ATM de xoay hinh mo cua.", 22f, TextAlignmentOptions.Center, new Color(0.6f, 1f, 0.72f, 1f), 40f);
            _controlsHintText = UiElementFactory.CreateText(bottomBar.transform, "ControlsHint", "[E] Tuong tac  |  [H] Goi y BFS  |  [Esc] Tam dung", 18f, TextAlignmentOptions.Center, new Color(0.82f, 0.86f, 0.92f, 1f), 28f);
        }

        private void BuildPauseOverlay(Transform parent)
        {
            _pauseOverlay = CreateBackdrop(parent, "PauseOverlay");
            GameObject card = UiElementFactory.CreateCenteredCard(_pauseOverlay.transform, "PauseCard", new Color(0.1f, 0.13f, 0.19f, 0.96f), 560f, 680f);
            UiElementFactory.AddVerticalLayout(card, 11f, 24);

            UiElementFactory.CreateText(card.transform, "Title", "TAM DUNG & LUU GAME", 30f, TextAlignmentOptions.Center, Color.white, 44f);
            UiElementFactory.CreateButton(card.transform, "BtnResume", "Tiep tuc choi (Resume)", new Color(0.18f, 0.62f, 0.36f, 1f), () => OnResumeClicked?.Invoke(), height: 48f, fontSize: 21f);
            UiElementFactory.CreateButton(card.transform, "BtnSave", "Luu tien trinh (Save JSON)", new Color(0.18f, 0.48f, 0.76f, 1f), () => OnSaveClicked?.Invoke(), height: 48f, fontSize: 21f);
            UiElementFactory.CreateButton(card.transform, "BtnLoad", "Tai tien trinh (Load JSON)", new Color(0.22f, 0.42f, 0.65f, 1f), () => OnLoadClicked?.Invoke(), height: 48f, fontSize: 21f);

            Button droneBtn = UiElementFactory.CreateButton(card.transform, "BtnToggleDroneAi", "Drone AI: Easy", new Color(0.32f, 0.46f, 0.62f, 1f), () => OnToggleDroneAiClicked?.Invoke(), height: 46f, fontSize: 20f);
            _droneAiButtonLabel = droneBtn.GetComponentInChildren<TMP_Text>();

            Button scoreBtn = UiElementFactory.CreateButton(card.transform, "BtnToggleScoring", "Tinh diem: Standard (1.0x)", new Color(0.32f, 0.46f, 0.62f, 1f), () => OnToggleScoringClicked?.Invoke(), height: 46f, fontSize: 20f);
            _scoringButtonLabel = scoreBtn.GetComponentInChildren<TMP_Text>();

            UiElementFactory.CreateButton(card.transform, "BtnSettings", "Cai dat am thanh & phim", new Color(0.45f, 0.36f, 0.68f, 1f), OpenSettingsFromPause, height: 48f, fontSize: 21f);
            UiElementFactory.CreateButton(card.transform, "BtnRestart", "Choi lai man nay", new Color(0.75f, 0.52f, 0.18f, 1f), () => OnRestartClicked?.Invoke(), height: 48f, fontSize: 21f);
            UiElementFactory.CreateButton(card.transform, "BtnMainMenu", "Ve Main Menu", new Color(0.68f, 0.24f, 0.24f, 1f), () => OnMainMenuClicked?.Invoke(), height: 48f, fontSize: 21f);
            _pauseStatusText = UiElementFactory.CreateText(card.transform, "StatusText", string.Empty, 19f, TextAlignmentOptions.Center, new Color(0.55f, 1f, 0.7f, 1f), 32f);
        }

        private void BuildSettingsOverlay(Transform parent)
        {
            _settingsOverlay = CreateBackdrop(parent, "SettingsOverlay");
            GameObject card = UiElementFactory.CreateCenteredCard(_settingsOverlay.transform, "SettingsCard", new Color(0.1f, 0.13f, 0.19f, 0.97f), 640f, 660f);
            UiElementFactory.AddVerticalLayout(card, 14f, 28);

            UiElementFactory.CreateText(card.transform, "Title", "CAI DAT AM THANH & PHIM BAM", 30f, TextAlignmentOptions.Center, Color.white, 46f);
            UiElementFactory.CreateLabeledSlider(card.transform, "BgmSlider", "Am luong Nhac nen", 0.5f, OnBgmSliderChanged);
            UiElementFactory.CreateLabeledSlider(card.transform, "SfxSlider", "Am luong Hieu ung", 0.8f, OnSfxSliderChanged);
            UiElementFactory.CreateLabeledToggle(card.transform, "MuteToggle", "Tat tieng (Mute)", false, OnMuteToggled);

            AddKeybindRow(card.transform, InputActionType.Interact, "Phim Tuong tac ATM");
            AddKeybindRow(card.transform, InputActionType.Hint, "Phim Goi y BFS");
            AddKeybindRow(card.transform, InputActionType.Pause, "Phim Tam dung");

            _rebindStatusText = UiElementFactory.CreateText(card.transform, "RebindStatus", "Bam vao nut phim de doi phim moi.", 19f, TextAlignmentOptions.Center, new Color(0.75f, 0.88f, 1f, 1f), 32f);
            UiElementFactory.CreateButton(card.transform, "BtnResetKeys", "Khoi phuc phim mac dinh (E / H / Esc)", new Color(0.55f, 0.42f, 0.2f, 1f), ResetKeyBindings, height: 48f, fontSize: 20f);
            UiElementFactory.CreateButton(card.transform, "BtnBackPause", "Quay lai", new Color(0.24f, 0.54f, 0.36f, 1f), CloseSettingsToPause, height: 50f);
        }

        private void BuildVictoryOverlay(Transform parent)
        {
            _victoryOverlay = CreateBackdrop(parent, "VictoryOverlay");
            GameObject card = UiElementFactory.CreateCenteredCard(_victoryOverlay.transform, "VictoryCard", new Color(0.08f, 0.18f, 0.14f, 0.96f), 600f, 560f);
            UiElementFactory.AddVerticalLayout(card, 14f, 28);

            UiElementFactory.CreateText(card.transform, "Title", "THOAT PHONG THANH CONG!", 34f, TextAlignmentOptions.Center, new Color(0.45f, 1f, 0.65f, 1f), 50f);
            _victorySummaryText = UiElementFactory.CreateText(card.transform, "Summary", "Diem tong: 0", 22f, TextAlignmentOptions.Center, Color.white, 48f);
            _playerNameInput = UiElementFactory.CreateInputField(card.transform, "PlayerNameInput", "Nhap ten luu Bang xep hang...", "Player");

            _saveHighScoreButton = UiElementFactory.CreateButton(
                card.transform,
                "BtnSaveScore",
                "Luu diem vao Bang Xep Hang",
                new Color(0.18f, 0.52f, 0.78f, 1f),
                HandleSaveHighScoreClicked);

            _nextLevelButton = UiElementFactory.CreateButton(
                card.transform,
                "BtnNextLevel",
                "Sang man tiep theo",
                new Color(0.18f, 0.65f, 0.38f, 1f),
                () => OnNextLevelClicked?.Invoke());

            UiElementFactory.CreateButton(card.transform, "BtnReplay", "Choi lai man nay", new Color(0.7f, 0.5f, 0.2f, 1f), () => OnRestartClicked?.Invoke());
            UiElementFactory.CreateButton(card.transform, "BtnMainMenu", "Ve Main Menu", new Color(0.55f, 0.24f, 0.24f, 1f), () => OnMainMenuClicked?.Invoke());
        }

        private void BuildGameOverOverlay(Transform parent)
        {
            _gameOverOverlay = CreateBackdrop(parent, "GameOverOverlay");
            GameObject card = UiElementFactory.CreateCenteredCard(_gameOverOverlay.transform, "GameOverCard", new Color(0.2f, 0.08f, 0.09f, 0.96f), 540f, 460f);
            UiElementFactory.AddVerticalLayout(card, 16f, 28);

            UiElementFactory.CreateText(card.transform, "Title", "GAME OVER", 38f, TextAlignmentOptions.Center, new Color(1f, 0.4f, 0.4f, 1f), 52f);
            _gameOverSummaryText = UiElementFactory.CreateText(card.transform, "Summary", "Het thoi gian!", 23f, TextAlignmentOptions.Center, Color.white, 64f);
            UiElementFactory.CreateButton(card.transform, "BtnRetry", "Thu lai man nay", new Color(0.2f, 0.6f, 0.38f, 1f), () => OnRestartClicked?.Invoke());
            UiElementFactory.CreateButton(card.transform, "BtnLoadSave", "Tai lai ban luu gan nhat", new Color(0.2f, 0.45f, 0.72f, 1f), () => OnLoadClicked?.Invoke());
            UiElementFactory.CreateButton(card.transform, "BtnMainMenu", "Ve Main Menu", new Color(0.62f, 0.22f, 0.22f, 1f), () => OnMainMenuClicked?.Invoke());
        }

        private void AddKeybindRow(Transform parent, InputActionType action, string caption)
        {
            GameObject row = new GameObject($"KeyRow_{action}");
            row.transform.SetParent(parent, false);

            HorizontalLayoutGroup hLayout = row.AddComponent<HorizontalLayoutGroup>();
            hLayout.spacing = 16f;
            hLayout.childAlignment = TextAnchor.MiddleLeft;
            hLayout.childForceExpandWidth = false;

            LayoutElement rowLayout = row.AddComponent<LayoutElement>();
            rowLayout.minHeight = 46f;
            rowLayout.preferredHeight = 46f;

            TMP_Text lbl = UiElementFactory.CreateText(row.transform, "Label", caption, 21f, TextAlignmentOptions.MidlineLeft, Color.white, 40f);
            LayoutElement lblLayout = lbl.GetComponent<LayoutElement>();
            lblLayout.minWidth = 300f;
            lblLayout.preferredWidth = 300f;

            Button btn = UiElementFactory.CreateButton(
                row.transform,
                $"BtnBind_{action}",
                action.ToString(),
                new Color(0.22f, 0.34f, 0.52f, 1f),
                () => BeginKeyRebind(action),
                height: 44f,
                fontSize: 20f);

            LayoutElement btnLayout = btn.GetComponent<LayoutElement>();
            btnLayout.minWidth = 220f;
            btnLayout.preferredWidth = 220f;

            _keyButtonLabels[action] = btn.GetComponentInChildren<TMP_Text>();
        }

        private void BeginKeyRebind(InputActionType action)
        {
            _listeningAction = action;
            if (_rebindStatusText != null)
            {
                _rebindStatusText.text = $"Hay bam 1 phim bat ky cho '{action}'...";
            }
        }

        private void PollKeyRebind()
        {
            if (Keyboard.current == null || !_listeningAction.HasValue)
            {
                return;
            }

            foreach (KeyControl keyControl in Keyboard.current.allKeys)
            {
                if (keyControl != null && keyControl.wasPressedThisFrame && keyControl.keyCode != Key.None)
                {
                    InputActionType targetAction = _listeningAction.Value;
                    _listeningAction = null;
                    _lastRebindFrame = Time.frameCount;

                    if (_inputAdapter != null)
                    {
                        _inputAdapter.RebindKey(targetAction, keyControl.keyCode.ToString());
                    }

                    RefreshSettingsControls();
                    RefreshControlsHint();

                    if (_rebindStatusText != null)
                    {
                        _rebindStatusText.text = $"Da gan phim {keyControl.keyCode} cho '{targetAction}'.";
                    }

                    return;
                }
            }
        }

        private void ResetKeyBindings()
        {
            _listeningAction = null;
            if (_inputAdapter != null)
            {
                _inputAdapter.ResetDefaultBindings();
            }

            RefreshSettingsControls();
            RefreshControlsHint();

            if (_rebindStatusText != null)
            {
                _rebindStatusText.text = "Da khoi phuc phim mac dinh.";
            }
        }

        private void OpenSettingsFromPause()
        {
            RefreshSettingsControls();
            SetActiveSafe(_pauseOverlay, false);
            SetActiveSafe(_settingsOverlay, true);
        }

        private void CloseSettingsToPause()
        {
            _listeningAction = null;
            SetActiveSafe(_settingsOverlay, false);
            SetActiveSafe(_pauseOverlay, true);
        }

        private void RefreshSettingsControls()
        {
            if (_audioManager != null && _settingsOverlay != null)
            {
                Slider[] sliders = _settingsOverlay.GetComponentsInChildren<Slider>(includeInactive: true);
                if (sliders.Length >= 2)
                {
                    sliders[0].SetValueWithoutNotify(_audioManager.BgmVolume);
                    sliders[1].SetValueWithoutNotify(_audioManager.SfxVolume);
                }

                Toggle muteToggle = _settingsOverlay.GetComponentInChildren<Toggle>(includeInactive: true);
                if (muteToggle != null)
                {
                    muteToggle.SetIsOnWithoutNotify(_audioManager.IsMuted);
                }
            }

            if (_inputAdapter != null)
            {
                foreach (KeyValuePair<InputActionType, TMP_Text> pair in _keyButtonLabels)
                {
                    if (pair.Value != null)
                    {
                        pair.Value.text = _inputAdapter.GetBoundKeyName(pair.Key);
                    }
                }
            }
        }

        private void RefreshControlsHint()
        {
            if (_controlsHintText == null || _inputAdapter == null)
            {
                return;
            }

            string interactKey = _inputAdapter.GetBoundKeyName(InputActionType.Interact);
            string hintKey = _inputAdapter.GetBoundKeyName(InputActionType.Hint);
            string pauseKey = _inputAdapter.GetBoundKeyName(InputActionType.Pause);
            _controlsHintText.text = $"[{interactKey}] Tuong tac ATM  |  [{hintKey}] Goi y BFS  |  [{pauseKey}] Tam dung";
        }

        private void HandleSaveHighScoreClicked()
        {
            string playerName = _playerNameInput != null ? _playerNameInput.text.Trim() : "Player";
            if (string.IsNullOrWhiteSpace(playerName))
            {
                playerName = "Player";
            }

            OnSaveHighScoreClicked?.Invoke(playerName);

            if (_saveHighScoreButton != null)
            {
                _saveHighScoreButton.interactable = false;
                TMP_Text lbl = _saveHighScoreButton.GetComponentInChildren<TMP_Text>();
                if (lbl != null)
                {
                    lbl.text = "Da luu vao Bang Xep Hang!";
                }
            }
        }

        private void OnBgmSliderChanged(float value)
        {
            if (_audioManager != null)
            {
                _audioManager.SetBgmVolume(value);
            }
        }

        private void OnSfxSliderChanged(float value)
        {
            if (_audioManager != null)
            {
                _audioManager.SetSfxVolume(value);
            }
        }

        private void OnMuteToggled(bool isMuted)
        {
            if (_audioManager != null)
            {
                _audioManager.SetMuted(isMuted);
            }
        }

        private static GameObject CreateBackdrop(Transform parent, string name)
        {
            return UiElementFactory.CreatePanel(
                parent,
                name,
                new Color(0f, 0f, 0f, 0.68f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);
        }

        private static void StretchWithPadding(RectTransform rect, float padX, float padY)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padX, padY);
            rect.offsetMax = new Vector2(-padX, -padY);
        }

        private static void SetActiveSafe(GameObject target, bool isActive)
        {
            if (target != null && target.activeSelf != isActive)
            {
                target.SetActive(isActive);
            }
        }
    }
}