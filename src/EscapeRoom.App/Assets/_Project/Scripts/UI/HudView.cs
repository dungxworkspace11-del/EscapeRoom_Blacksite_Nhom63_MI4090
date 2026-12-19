using System;
using System.Collections.Generic;
using System.Text;
using EscapeRoom.App.Audio;
using EscapeRoom.App.Bridge;
using EscapeRoom.App.Input;
using EscapeRoom.App.Player;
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
    /// HUD BLACKSITE-09 phong cách Retro CRT (Ảnh 8) + Sổ Tay 2 Cột RPG Codex (Ảnh 9):
    /// - Bỏ dải Actionbar dài dưới đáy, bỏ hoàn toàn UI điểm số & nền đặc UI.Outline.
    /// - Giữ Mission Ledger Top-Left, CRT Clock Top-Center, 2 keycap gọn góc dưới phải.
    /// - Pause, Settings, Victory, GameOver, LaserDeath dùng khung CRT 9-slice + UiPanelAnimator.
    /// - Sổ tay [J] chia 2 cột: Danh mục phân khu bên trái + Trang giấy hồ sơ cổ bên phải.
    /// </summary>
    public class HudView : MonoBehaviour, IHudObserver
    {
        public event Action OnResumeClicked;
        public event Action OnSaveClicked;
        public event Action OnLoadClicked;
        public event Action OnRestartClicked;
        public event Action OnNextLevelClicked;
        public event Action OnMainMenuClicked;
        public event Action OnToggleDroneAiClicked;
        public event Action OnToggleScoringClicked;
        public event Action OnCloseJournalClicked;
        public event Action<string> OnSaveNewSlotRequested;
        public event Action<string, string> OnOverwriteSlotRequested;
        public event Action<string> OnLoadSlotRequested;
        public event Action<string> OnDeleteSlotRequested;

        [Header("Fonts")]
        [SerializeField] private TMP_FontAsset _titleFont;
        [SerializeField] private TMP_FontAsset _bodyFont;
        [SerializeField] private TMP_FontAsset _monoFont;

        [Header("Optional Child Modules")]
        [SerializeField] private RadioCommsView _radioCommsView;
        [SerializeField] private ToastView _toastView;
        [SerializeField] private ClueInspectOverlay _clueInspectOverlay;
        [SerializeField] private SaveSlotMenuModal _saveSlotMenuModal;
        [SerializeField] private ComputerHologramModal _computerHologramModal;
        [SerializeField] private WalkiePhoneOverlay _walkiePhoneOverlay;
        [SerializeField] private AdminConsoleOverlay _adminConsoleOverlay;

        private AudioManager _audioManager;
        private UnityInputAdapter _inputAdapter;

        private Canvas _hudCanvas;
        private GameObject _hudRoot;
        private GameObject _pauseOverlay;
        private GameObject _settingsOverlay;
        private GameObject _victoryOverlay;
        private GameObject _gameOverOverlay;
        private GameObject _laserDeathOverlay;
        private GameObject _journalOverlay;

        private UiPanelAnimator _pauseAnim;
        private UiPanelAnimator _settingsAnim;
        private UiPanelAnimator _victoryAnim;
        private UiPanelAnimator _gameOverAnim;
        private UiPanelAnimator _laserDeathAnim;
        private UiPanelAnimator _journalAnim;

        private TMP_Text _levelTitleText;
        private TMP_Text _timerText;
        private RectTransform _timerCapsuleRect;
        private Image _keycardChipBg;
        private TMP_Text _inventoryText;
        private TMP_Text _objectiveText;
        private GameObject _crosshairPromptPill;
        private TMP_Text _crosshairPromptText;
        private Image _crosshairImage;
        private GameObject _keycapBarRoot;
        private TMP_Text _pauseStatusText;
        private GameObject _victoryEpilogueBox;
        private ScrollRect _victoryEpilogueScroll;
        private TMP_Text _victorySummaryText;
        private TMP_Text _victoryEpilogueText;
        private TMP_Text _gameOverSummaryText;
        private TMP_Text _laserDeathReasonText;
        private Button _nextLevelButton;
        private bool _hasRadio = true;
        private string _currentLevelId = "LV01";
        private string _currentLevelName = string.Empty;

        // 2-Column RPG Codex Journal State
        private readonly List<LevelLoreEntry> _journalEntries = new List<LevelLoreEntry>();
        private readonly Dictionary<string, MenuButtonHoverFx> _journalTabFx = new Dictionary<string, MenuButtonHoverFx>(StringComparer.OrdinalIgnoreCase);
        private Transform _journalListContainer;
        private TMP_Text _journalSelectedHeader;
        private TMP_Text _journalLoreBodyText;
        private TMP_Text _journalClueCalloutText;
        private ScrollRect _journalLoreScroll;
        private ScrollRect _journalClueScroll;
        private string _selectedJournalLevelId = string.Empty;

        private Action _laserRetryCallback;
        private Action _laserMenuCallback;

        private TMP_Text _rebindStatusText;
        private TMP_Text _droneAiButtonLabel;
        private TMP_Text _scoringButtonLabel;
        private bool _suppressVictoryOverlay;
        private bool _isLaserDeathVisible;
        private bool _isHudHiddenForCapture;
        private float _lastTimerPulseSec = -1f;
        private readonly Dictionary<InputActionType, TMP_Text> _keyButtonLabels = new Dictionary<InputActionType, TMP_Text>();
        private InputActionType? _listeningAction;
        private int _lastRebindFrame = -1;

        public bool IsListeningForKeyRebind => _listeningAction.HasValue || _lastRebindFrame == Time.frameCount;
        public bool IsDeathOrGameOverVisible =>
            (_laserDeathOverlay != null && _laserDeathOverlay.activeSelf) ||
            (_gameOverOverlay != null && _gameOverOverlay.activeSelf);

        public ClueInspectOverlay ClueInspectOverlay
        {
            get
            {
                EnsureClueInspectOverlay();
                return _clueInspectOverlay;
            }
        }

        public SaveSlotMenuModal SaveSlotMenuModal
        {
            get
            {
                EnsureStage3Modals();
                return _saveSlotMenuModal;
            }
        }

        public ComputerHologramModal ComputerHologramModal
        {
            get
            {
                EnsureStage3Modals();
                return _computerHologramModal;
            }
        }

        public WalkiePhoneOverlay WalkiePhoneOverlay
        {
            get
            {
                EnsureStage3Modals();
                return _walkiePhoneOverlay;
            }
        }

        public AdminConsoleOverlay AdminConsoleOverlay
        {
            get
            {
                EnsureStage3Modals();
                return _adminConsoleOverlay;
            }
        }

        public void SetCaptureHideHud(bool hidden)
        {
            _isHudHiddenForCapture = hidden;
            AdminModeService.IsHudHiddenForCapture = hidden;

            if (_hudRoot != null)
            {
                bool inspectOpen = (_clueInspectOverlay != null && _clueInspectOverlay.IsOpen)
                                   || (_computerHologramModal != null && _computerHologramModal.IsOpen);
                bool phoneOpen = _walkiePhoneOverlay != null && _walkiePhoneOverlay.IsOpen;
                SetActiveSafe(_hudRoot, !hidden && !inspectOpen && !phoneOpen && !_isLaserDeathVisible);
            }

            if (_hudCanvas != null)
            {
                Transform toastStack = _hudCanvas.transform.Find("ToastStack");
                if (toastStack != null)
                {
                    SetActiveSafe(toastStack.gameObject, !hidden);
                }
            }

            if (_adminConsoleOverlay != null)
            {
                _adminConsoleOverlay.SyncPersistentWidgets();
            }
        }

        public RadioCommsView RadioCommsView => _radioCommsView;
        public ToastView ToastView => _toastView;

        private void Awake()
        {
            BuildUiHierarchy();
            if (LoadingScreenOverlay.Instance != null)
            {
                LoadingScreenOverlay.Instance.SetFonts(_titleFont, _bodyFont, _monoFont);
            }
        }

        private void Update()
        {
            if (_listeningAction.HasValue)
            {
                PollKeyRebind();
            }
        }

        public void BindServices(AudioManager audioManager, UnityInputAdapter inputAdapter)
        {
            _audioManager = audioManager != null ? audioManager : AudioManager.Instance;
            _inputAdapter = inputAdapter;
            RefreshSettingsControls();
            RefreshControlsHint();
        }

        public void BindFeedbackModules(RadioCommsView radioComms, ToastView toastView)
        {
            if (radioComms != null)
            {
                _radioCommsView = radioComms;
                _radioCommsView.SetFonts(_titleFont, _bodyFont, _monoFont);
                if (_hudRoot != null)
                {
                    _radioCommsView.BuildIntoParent(_hudRoot.transform);
                }
            }

            if (toastView != null)
            {
                _toastView = toastView;
                _toastView.SetFonts(_bodyFont, _monoFont);
                if (_hudCanvas != null)
                {
                    _toastView.BuildIntoParent(_hudCanvas.transform);
                }
            }
        }

        public void SetRadioAcquired(bool hasRadio)
        {
            _hasRadio = hasRadio;
            RefreshControlsHint();
        }

        public void SetLevelHeader(string levelId, string levelName, bool hasNextLevel)
        {
            _isLaserDeathVisible = false;
            _currentLevelId = string.IsNullOrWhiteSpace(levelId) ? "LV01" : levelId.Trim().ToUpperInvariant();
            _currentLevelName = levelName ?? string.Empty;
            SetActiveSafe(_laserDeathOverlay, false);

            if (_levelTitleText != null)
            {
                string cleanName = string.IsNullOrWhiteSpace(levelName) ? string.Empty : levelName.ToUpperInvariant();
                _levelTitleText.text = $"{levelId} // {cleanName}";
            }

            if (_nextLevelButton != null)
            {
                _nextLevelButton.gameObject.SetActive(hasNextLevel);
            }

            SetCrosshairTarget(false, false, string.Empty);
        }

        public void SetObjectiveSummary(
            int matchedSlots,
            int totalSlots,
            bool doorUnlocked,
            int collectedKeycards,
            int totalKeycards,
            PlayerViewMode viewMode,
            bool flashlightOn)
        {
            if (_objectiveText == null)
            {
                return;
            }

            StringBuilder sb = new StringBuilder();
            if (!_hasRadio)
            {
                sb.AppendLine("• <color=#F2B84B>Tìm bộ đàm phát tín hiệu trên bàn</color>");
            }

            if (totalKeycards > 0)
            {
                string keyState = collectedKeycards >= totalKeycards
                    ? "<color=#3EDC94>ĐỦ THẺ</color>"
                    : $"{collectedKeycards}/{totalKeycards}";
                sb.AppendLine($"• Thẻ an ninh: {keyState}");
            }

            if (doorUnlocked)
            {
                sb.AppendLine("• Cổng thoát hiểm: <color=#3EDC94>ĐÃ MỞ — BƯỚC QUA</color>");
            }
            else
            {
                sb.AppendLine($"• Khớp khóa mật mã: {matchedSlots}/{totalSlots}");
            }

            string viewLabel = viewMode == PlayerViewMode.FirstPerson ? "FPS" : "TPS";
            string lightLabel = flashlightOn ? "Bật" : "Tắt";
            sb.Append($"• [Shift] Chạy  |  {viewLabel} [V]  |  Đèn: {lightLabel} [F]");
            _objectiveText.text = sb.ToString();
        }

        public void SetCrosshairTarget(bool inRange, bool isLocked, string promptMessage)
        {
            if (_crosshairImage != null)
            {
                RectTransform rect = _crosshairImage.rectTransform;
                if (!inRange)
                {
                    _crosshairImage.color = new Color(1f, 1f, 1f, 0.72f);
                    rect.sizeDelta = new Vector2(5f, 5f);
                }
                else if (isLocked)
                {
                    _crosshairImage.color = UiElementFactory.AmberAccentColor;
                    rect.sizeDelta = new Vector2(10f, 10f);
                }
                else
                {
                    _crosshairImage.color = UiElementFactory.PhosphorAmberColor;
                    rect.sizeDelta = new Vector2(10f, 10f);
                }
            }

            if (_crosshairPromptText != null)
            {
                string localized = LockTextLocalizer.Localize(promptMessage);
                bool show = inRange && !string.IsNullOrWhiteSpace(localized);
                if (_crosshairPromptPill != null)
                {
                    _crosshairPromptPill.SetActive(show);
                }
                else
                {
                    _crosshairPromptText.gameObject.SetActive(show);
                }
                _crosshairPromptText.text = show ? localized : string.Empty;
                _crosshairPromptText.color = isLocked
                    ? UiElementFactory.AmberAccentColor
                    : UiElementFactory.PhosphorAmberColor;
            }
        }

        public void SetCampaignScoreOffset(int offset)
        {
            // Giữ tương thích chữ ký công khai (UI không hiển thị điểm số).
        }

        public void SetSuppressVictoryOverlay(bool suppress)
        {
            _suppressVictoryOverlay = suppress;
        }

        public void ShowLaserDeathOverlay(string reason, Action onRetry, Action onMainMenu)
        {
            _isLaserDeathVisible = true;
            _laserRetryCallback = onRetry;
            _laserMenuCallback = onMainMenu;

            if (_laserDeathReasonText != null)
            {
                _laserDeathReasonText.text = string.IsNullOrWhiteSpace(reason)
                    ? "Bạn đã chạm phải hàng rào tia Laser đang kích hoạt!"
                    : reason;
            }

            SetActiveSafe(_hudRoot, false);
            SetActiveSafe(_pauseOverlay, false);
            SetActiveSafe(_settingsOverlay, false);
            SetActiveSafe(_journalOverlay, false);
            if (_walkiePhoneOverlay != null && _walkiePhoneOverlay.IsOpen) _walkiePhoneOverlay.Close();
            if (_computerHologramModal != null && _computerHologramModal.IsOpen) _computerHologramModal.Close();
            if (_saveSlotMenuModal != null && _saveSlotMenuModal.IsOpen) _saveSlotMenuModal.Close();
            SetActiveSafe(_victoryOverlay, false);
            SetActiveSafe(_gameOverOverlay, false);
            SetActiveSafe(_laserDeathOverlay, true);
            if (_laserDeathAnim != null) _laserDeathAnim.PlayShow();
        }

        public void AppendKaiLog(string speaker, string message)
        {
            EnsureStage3Modals();
            if (_walkiePhoneOverlay != null)
            {
                _walkiePhoneOverlay.AppendKaiLog(speaker, message);
            }
        }

        public void SetJournalEntries(IReadOnlyList<LevelLoreEntry> entries)
        {
            EnsureStage3Modals();
            if (_walkiePhoneOverlay != null)
            {
                _walkiePhoneOverlay.SetLoreEntries(entries);
            }

            _journalEntries.Clear();
            if (entries != null)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    if (entries[i] != null)
                    {
                        _journalEntries.Add(entries[i]);
                    }
                }
            }

            RebuildJournalSidebar();
            if (_journalEntries.Count > 0)
            {
                SelectJournalEntry(_journalEntries[_journalEntries.Count - 1].LevelId);
            }
            else
            {
                if (_journalSelectedHeader != null) _journalSelectedHeader.text = "CHƯA MỞ KHÓA HỒ SƠ";
                if (_journalLoreBodyText != null) _journalLoreBodyText.text = "Hãy khám phá các máy tính phân khu để lưu lại dữ liệu.";
                if (_journalClueCalloutText != null) _journalClueCalloutText.text = "Chưa có manh mối giải mã.";
            }
        }

        public void SetJournalOpen(bool isOpen)
        {
            EnsureStage3Modals();
            SetActiveSafe(_journalOverlay, false);

            if (_walkiePhoneOverlay != null)
            {
                if (isOpen && !_walkiePhoneOverlay.IsOpen)
                {
                    _walkiePhoneOverlay.Open(_currentLevelId);
                }
                else if (!isOpen && _walkiePhoneOverlay.IsOpen)
                {
                    _walkiePhoneOverlay.Close();
                }
            }

            if (_hudRoot != null)
            {
                bool inspectOpen = (_clueInspectOverlay != null && _clueInspectOverlay.IsOpen)
                                   || (_computerHologramModal != null && _computerHologramModal.IsOpen);
                SetActiveSafe(_hudRoot, !isOpen && !inspectOpen && !_isLaserDeathVisible && !_isHudHiddenForCapture);
            }
        }

        public void SetInspectModalActive(bool isOpen)
        {
            if (_hudRoot != null)
            {
                bool phoneOpen = _walkiePhoneOverlay != null && _walkiePhoneOverlay.IsOpen;
                SetActiveSafe(_hudRoot, !isOpen && !phoneOpen && !_isLaserDeathVisible && !_isHudHiddenForCapture);
            }
        }

        public void SetStrategyLabels(string droneMode, string scoringName)
        {
            if (_droneAiButtonLabel != null)
            {
                _droneAiButtonLabel.text = $"DRONE AI: {droneMode}".ToUpperInvariant();
            }

            if (_scoringButtonLabel != null)
            {
                string shortName = string.Equals(scoringName, "TimeBonusScoringStrategy", StringComparison.Ordinal)
                    ? "TimeBonus"
                    : "Standard";
                _scoringButtonLabel.text = $"CHẾ ĐỘ LUẬT: {shortName}".ToUpperInvariant();
            }
        }

        public void ShowPauseStatus(string message)
        {
            if (_pauseStatusText != null)
            {
                _pauseStatusText.text = LockTextLocalizer.Localize(message ?? string.Empty);
            }
        }

        public void SetVictorySummary(int finalScore, float remainingSeconds, int stepsTaken, string epilogue = "")
        {
            if (_victorySummaryText != null)
            {
                int roundedSec = Mathf.Max(0, Mathf.CeilToInt(remainingSeconds));
                _victorySummaryText.text = $"Thời gian còn lại: {roundedSec}s  |  Số bước giải mã: {stepsTaken}";
            }

            if (_victoryEpilogueText != null)
            {
                bool hasEpilogue = !string.IsNullOrWhiteSpace(epilogue);
                if (_victoryEpilogueBox != null)
                {
                    _victoryEpilogueBox.SetActive(hasEpilogue);
                }
                _victoryEpilogueText.gameObject.SetActive(hasEpilogue);
                _victoryEpilogueText.text = hasEpilogue ? epilogue : string.Empty;
                if (_victoryEpilogueScroll != null)
                {
                    _victoryEpilogueScroll.verticalNormalizedPosition = 1f;
                }
            }
        }

        public void SetGameOverSummary(string reason, int currentScore)
        {
            if (_gameOverSummaryText != null)
            {
                _gameOverSummaryText.text = string.IsNullOrWhiteSpace(reason)
                    ? "Hết thời gian! Giao thức phong tỏa đã đóng kín phân khu."
                    : reason;
            }
        }

        public void OnTimerChanged(float remainingSeconds)
        {
            if (_timerText == null)
            {
                return;
            }

            int rounded = Mathf.Max(0, Mathf.CeilToInt(remainingSeconds));
            int mins = rounded / 60;
            int secs = rounded % 60;
            _timerText.text = mins > 0 ? $"{mins:00}:{secs:00}" : $"{secs:00}s";

            if (rounded <= 15)
            {
                _timerText.color = new Color(1f, 0.34f, 0.32f, 1f);
                if (_timerCapsuleRect != null && !Mathf.Approximately(_lastTimerPulseSec, rounded))
                {
                    _lastTimerPulseSec = rounded;
                    LeanTween.cancel(_timerCapsuleRect);
                    _timerCapsuleRect.localScale = Vector3.one * 1.09f;
                    LeanTween.scale(_timerCapsuleRect, Vector3.one, 0.28f).setEaseOutCubic().setIgnoreTimeScale(true);
                }
            }
            else if (rounded <= 30)
            {
                _timerText.color = UiElementFactory.AmberAccentColor;
            }
            else
            {
                _timerText.color = UiElementFactory.PhosphorAmberColor;
            }
        }

        public void OnScoreChanged(int newScore)
        {
            // Bỏ hiển thị điểm số khỏi HUD theo thiết kế BLACKSITE-09.
        }

        public void OnShapeChanged(int slotIndex, ShapeType newShape)
        {
            // Phản hồi tự nhiên do CompanionDirector & Toast xử lý; không in dòng actionbar thô.
        }

        public void OnInventoryChanged(IReadOnlyList<string> keycardIds)
        {
            if (_inventoryText == null)
            {
                return;
            }

            if (keycardIds == null || keycardIds.Count == 0)
            {
                _inventoryText.text = "THẺ TỪ: CHƯA CÓ";
                _inventoryText.color = UiElementFactory.MutedSlateColor;
                if (_keycardChipBg != null) _keycardChipBg.color = Color.white;
                return;
            }

            _inventoryText.text = $"THẺ: {string.Join(", ", keycardIds)}";
            _inventoryText.color = UiElementFactory.EmeraldPhosphorColor;
            if (_keycardChipBg != null) _keycardChipBg.color = new Color(0.8f, 1.1f, 0.9f, 1f);
        }

        public void OnAtmProximityChanged(string atmId, bool isInRange, string promptMessage)
        {
            // Crosshair ở tâm màn hình phụ trách nhắc phím [E]; không dùng actionbar dài.
        }

        public void OnHintProvided(string hintMessage)
        {
            // CompanionDirector tiếp nhận gợi ý BFS và diễn đạt thành lời thoại tự nhiên trong Chatbot.
        }

        public void OnDoorUnlocked()
        {
            // CompanionDirector & Toast thông báo mở cổng thoát hiểm.
        }

        public void OnGameStateChanged(GameStateType newState)
        {
            _listeningAction = null;
            GameStateType effectiveState = (newState == GameStateType.Victory && _suppressVictoryOverlay)
                ? GameStateType.Playing
                : newState;

            if (effectiveState == GameStateType.Playing)
            {
                _isLaserDeathVisible = false;
            }

            if (_isLaserDeathVisible && effectiveState == GameStateType.Paused)
            {
                SetActiveSafe(_hudRoot, false);
                SetActiveSafe(_pauseOverlay, false);
                SetActiveSafe(_laserDeathOverlay, true);
                return;
            }

            bool inspectOpen = (_clueInspectOverlay != null && _clueInspectOverlay.IsOpen)
                               || (_computerHologramModal != null && _computerHologramModal.IsOpen);
            bool phoneOpen = _walkiePhoneOverlay != null && _walkiePhoneOverlay.IsOpen;
            SetActiveSafe(_hudRoot, effectiveState == GameStateType.Playing && !inspectOpen && !phoneOpen && !_isLaserDeathVisible && !_isHudHiddenForCapture);

            bool showPause = effectiveState == GameStateType.Paused && !_isLaserDeathVisible;
            SetActiveSafe(_pauseOverlay, showPause);
            if (showPause && _pauseAnim != null) _pauseAnim.PlayShow();

            SetActiveSafe(_settingsOverlay, false);
            SetActiveSafe(_journalOverlay, false);
            if (effectiveState != GameStateType.Paused && _saveSlotMenuModal != null && _saveSlotMenuModal.IsOpen)
            {
                _saveSlotMenuModal.Close();
            }

            bool showVictory = effectiveState == GameStateType.Victory;
            SetActiveSafe(_victoryOverlay, showVictory);
            if (showVictory && _victoryAnim != null) _victoryAnim.PlayShow();

            bool showGameOver = effectiveState == GameStateType.GameOver;
            SetActiveSafe(_gameOverOverlay, showGameOver);
            if (showGameOver && _gameOverAnim != null) _gameOverAnim.PlayShow();

            SetActiveSafe(_laserDeathOverlay, _isLaserDeathVisible);

            if (showPause)
            {
                ShowPauseStatus(string.Empty);
            }
        }

        private void BuildUiHierarchy()
        {
            if (_hudCanvas != null)
            {
                return;
            }

            _hudCanvas = UiElementFactory.CreateOverlayCanvas("Gameplay_HUD_Canvas", sortingOrder: 20);
            _hudCanvas.transform.SetParent(transform, false);

            BuildActiveHud(_hudCanvas.transform);
            BuildPauseOverlay(_hudCanvas.transform);
            BuildSettingsOverlay(_hudCanvas.transform);
            BuildJournalOverlay(_hudCanvas.transform);
            BuildVictoryOverlay(_hudCanvas.transform);
            BuildGameOverOverlay(_hudCanvas.transform);
            BuildLaserDeathOverlay(_hudCanvas.transform);

            EnsureClueInspectOverlay();
            EnsureStage3Modals();

            if (_radioCommsView != null)
            {
                _radioCommsView.SetFonts(_titleFont, _bodyFont, _monoFont);
                _radioCommsView.BuildIntoParent(_hudRoot.transform);
            }

            if (_toastView != null)
            {
                _toastView.SetFonts(_bodyFont, _monoFont);
                _toastView.BuildIntoParent(_hudCanvas.transform);
            }

            OnGameStateChanged(GameStateType.Playing);
        }

        private void EnsureStage3Modals()
        {
            if (_hudCanvas == null)
            {
                BuildUiHierarchy();
                return;
            }

            if (_saveSlotMenuModal == null)
            {
                _saveSlotMenuModal = GetComponentInChildren<SaveSlotMenuModal>(includeInactive: true);
                if (_saveSlotMenuModal == null)
                {
                    _saveSlotMenuModal = gameObject.AddComponent<SaveSlotMenuModal>();
                }
                _saveSlotMenuModal.SetFonts(_titleFont, _bodyFont, _monoFont);
                _saveSlotMenuModal.BuildIntoParent(_hudCanvas.transform);
                _saveSlotMenuModal.OnSaveNewRequested += name => OnSaveNewSlotRequested?.Invoke(name);
                _saveSlotMenuModal.OnOverwriteRequested += (slotId, name) => OnOverwriteSlotRequested?.Invoke(slotId, name);
                _saveSlotMenuModal.OnLoadRequested += slotId => OnLoadSlotRequested?.Invoke(slotId);
                _saveSlotMenuModal.OnDeleteRequested += slotId => OnDeleteSlotRequested?.Invoke(slotId);
            }

            if (_computerHologramModal == null)
            {
                _computerHologramModal = GetComponentInChildren<ComputerHologramModal>(includeInactive: true);
                if (_computerHologramModal == null)
                {
                    _computerHologramModal = gameObject.AddComponent<ComputerHologramModal>();
                }
                _computerHologramModal.SetFonts(_titleFont, _bodyFont, _monoFont);
                _computerHologramModal.BuildIntoParent(_hudCanvas.transform);
            }

            if (_walkiePhoneOverlay == null)
            {
                _walkiePhoneOverlay = GetComponentInChildren<WalkiePhoneOverlay>(includeInactive: true);
                if (_walkiePhoneOverlay == null)
                {
                    _walkiePhoneOverlay = gameObject.AddComponent<WalkiePhoneOverlay>();
                }
                _walkiePhoneOverlay.SetFonts(_titleFont, _bodyFont, _monoFont);
                _walkiePhoneOverlay.BuildIntoParent(_hudCanvas.transform);
                _walkiePhoneOverlay.OnClosed += () => OnCloseJournalClicked?.Invoke();
            }

            if (_adminConsoleOverlay == null)
            {
                _adminConsoleOverlay = GetComponentInChildren<AdminConsoleOverlay>(includeInactive: true);
                if (_adminConsoleOverlay == null)
                {
                    _adminConsoleOverlay = gameObject.AddComponent<AdminConsoleOverlay>();
                }
                _adminConsoleOverlay.SetFonts(_titleFont, _bodyFont, _monoFont);
                _adminConsoleOverlay.BuildIntoParent(_hudCanvas.transform);
            }
        }

        private string BuildDefaultSaveDisplayName()
        {
            string sectorLabel = string.IsNullOrWhiteSpace(_currentLevelName)
                ? _currentLevelId
                : $"{_currentLevelId} - {_currentLevelName}";
            return $"{sectorLabel} ({DateTime.Now:HH:mm})";
        }

        private void OpenSaveSlotManagerFromPause()
        {
            PlayClick();
            EnsureStage3Modals();
            if (_saveSlotMenuModal != null)
            {
                _saveSlotMenuModal.Open(SaveSlotMenuMode.SaveAndLoad, BuildDefaultSaveDisplayName());
            }
        }

        private void EnsureClueInspectOverlay()
        {
            if (_hudCanvas == null)
            {
                BuildUiHierarchy();
                return;
            }

            if (_clueInspectOverlay == null)
            {
                _clueInspectOverlay = GetComponentInChildren<ClueInspectOverlay>(includeInactive: true);
                if (_clueInspectOverlay == null)
                {
                    _clueInspectOverlay = gameObject.AddComponent<ClueInspectOverlay>();
                }
            }

            _clueInspectOverlay.SetFonts(_titleFont, _bodyFont);
            _clueInspectOverlay.BuildIntoParent(_hudCanvas.transform);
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

            // 1. Top-Left Mission Cyber Card
            GameObject missionCard = UiElementFactory.CreateGlassCard(_hudRoot.transform, "MissionCrtCard", 420f, 196f, UiElementFactory.CyanAccentColor);
            RectTransform missionRect = missionCard.GetComponent<RectTransform>();
            missionRect.anchorMin = new Vector2(0f, 1f);
            missionRect.anchorMax = new Vector2(0f, 1f);
            missionRect.pivot = new Vector2(0f, 1f);
            missionRect.anchoredPosition = new Vector2(20f, -18f);
            UiElementFactory.AddVerticalLayout(missionCard, 6f, 14);

            _levelTitleText = UiElementFactory.CreateText(missionCard.transform, "LevelTitle", "LV01 // PHÂN KHU A1", 17f, TextAlignmentOptions.MidlineLeft, UiElementFactory.CyanAccentColor, 24f, _titleFont);
            _levelTitleText.fontStyle = FontStyles.Bold;
            _levelTitleText.textWrappingMode = TextWrappingModes.NoWrap;
            _levelTitleText.overflowMode = TextOverflowModes.Ellipsis;

            GameObject chipObj = UiElementFactory.CreateCrtInsetBox(missionCard.transform, "KeycardChip", 28f);
            _keycardChipBg = chipObj.GetComponent<Image>();

            _inventoryText = UiElementFactory.CreateText(chipObj.transform, "InventoryText", "THẺ TỪ: CHƯA CÓ", 13f, TextAlignmentOptions.MidlineLeft, UiElementFactory.MutedSlateColor, 22f, _monoFont);
            _inventoryText.fontStyle = FontStyles.Bold;
            _inventoryText.textWrappingMode = TextWrappingModes.NoWrap;
            _inventoryText.overflowMode = TextOverflowModes.Ellipsis;
            StretchWithPadding(_inventoryText.rectTransform, 10f, 2f);

            _objectiveText = UiElementFactory.CreateText(missionCard.transform, "ObjectiveText", "• Khớp khóa mật mã: 0/3", 15f, TextAlignmentOptions.TopLeft, UiElementFactory.BoneCreamColor, 96f, _bodyFont);
            LayoutElement objLayout = _objectiveText.GetComponent<LayoutElement>();
            objLayout.flexibleHeight = 1f;

            // 2. Top-Center Retro CRT Timer
            GameObject timerCapsule = UiElementFactory.CreateGlassCard(_hudRoot.transform, "TimerCrtCapsule", 168f, 58f, UiElementFactory.AmberAccentColor);
            _timerCapsuleRect = timerCapsule.GetComponent<RectTransform>();
            _timerCapsuleRect.anchorMin = new Vector2(0.5f, 1f);
            _timerCapsuleRect.anchorMax = new Vector2(0.5f, 1f);
            _timerCapsuleRect.pivot = new Vector2(0.5f, 1f);
            _timerCapsuleRect.anchoredPosition = new Vector2(0f, -18f);

            _timerText = UiElementFactory.CreateText(timerCapsule.transform, "TimerText", "02:00", 30f, TextAlignmentOptions.Center, UiElementFactory.PhosphorAmberColor, 46f, _monoFont);
            _timerText.fontStyle = FontStyles.Bold;
            StretchWithPadding(_timerText.rectTransform, 8f, 4f);

            // 3. Center Crosshair + Compact Center Prompt Pill below crosshair
            GameObject crosshair = UiElementFactory.CreateCenteredCard(_hudRoot.transform, "Crosshair", new Color(1f, 1f, 1f, 0.72f), 5f, 5f);
            _crosshairImage = crosshair.GetComponent<Image>();
            _crosshairImage.raycastTarget = false;

            _crosshairPromptPill = new GameObject("CrosshairPromptPill");
            _crosshairPromptPill.transform.SetParent(_hudRoot.transform, false);
            RectTransform pillRect = _crosshairPromptPill.AddComponent<RectTransform>();
            pillRect.anchorMin = new Vector2(0.5f, 0.5f);
            pillRect.anchorMax = new Vector2(0.5f, 0.5f);
            pillRect.pivot = new Vector2(0.5f, 1f);
            pillRect.anchoredPosition = new Vector2(0f, -20f);

            Image pillBg = _crosshairPromptPill.AddComponent<Image>();
            pillBg.color = new Color(0.024f, 0.047f, 0.078f, 0.74f);
            pillBg.raycastTarget = false;

            HorizontalLayoutGroup pillH = _crosshairPromptPill.AddComponent<HorizontalLayoutGroup>();
            pillH.padding = new RectOffset(14, 14, 5, 5);
            pillH.childAlignment = TextAnchor.MiddleCenter;
            pillH.childControlWidth = true;
            pillH.childControlHeight = true;
            pillH.childForceExpandWidth = false;
            pillH.childForceExpandHeight = false;

            ContentSizeFitter pillFitter = _crosshairPromptPill.AddComponent<ContentSizeFitter>();
            pillFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            pillFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            GameObject promptObj = new GameObject("CrosshairPrompt");
            promptObj.transform.SetParent(_crosshairPromptPill.transform, false);
            TextMeshProUGUI promptTmp = promptObj.AddComponent<TextMeshProUGUI>();
            promptTmp.text = string.Empty;
            promptTmp.fontSize = 16.5f;
            promptTmp.fontStyle = FontStyles.Bold;
            promptTmp.alignment = TextAlignmentOptions.Center;
            promptTmp.textWrappingMode = TextWrappingModes.NoWrap;
            promptTmp.color = UiElementFactory.PhosphorAmberColor;
            promptTmp.raycastTarget = false;
            TMP_FontAsset promptFont = _bodyFont != null ? _bodyFont : TMP_Settings.defaultFontAsset;
            if (promptFont != null) promptTmp.font = promptFont;
            _crosshairPromptText = promptTmp;
            _crosshairPromptPill.SetActive(false);

            // 4. Compact Bottom-Right Shortcuts Only (No clumsy bottom actionbar!)
            _keycapBarRoot = UiElementFactory.CreateCrtInsetBox(_hudRoot.transform, "CompactShortcutCorner");
            RectTransform cornerRt = _keycapBarRoot.GetComponent<RectTransform>();
            cornerRt.anchorMin = new Vector2(1f, 0f);
            cornerRt.anchorMax = new Vector2(1f, 0f);
            cornerRt.pivot = new Vector2(1f, 0f);
            cornerRt.anchoredPosition = new Vector2(-20f, 18f);
            cornerRt.sizeDelta = new Vector2(360f, 38f);

            HorizontalLayoutGroup cornerH = _keycapBarRoot.AddComponent<HorizontalLayoutGroup>();
            cornerH.spacing = 8f;
            cornerH.padding = new RectOffset(10, 10, 4, 4);
            cornerH.childAlignment = TextAnchor.MiddleCenter;
            cornerH.childControlWidth = true;
            cornerH.childControlHeight = true;
            cornerH.childForceExpandWidth = false;

            RebuildKeycapBar("E", "H", "Esc");
        }

        private void RebuildKeycapBar(string interactKey, string hintKey, string pauseKey)
        {
            if (_keycapBarRoot == null)
            {
                return;
            }

            for (int i = _keycapBarRoot.transform.childCount - 1; i >= 0; i--)
            {
                Destroy(_keycapBarRoot.transform.GetChild(i).gameObject);
            }

            if (_hasRadio)
            {
                UiElementFactory.CreateKeycapBadge(_keycapBarRoot.transform, hintKey, "Hỏi K.A.I", _monoFont, _bodyFont);
            }
            else
            {
                UiElementFactory.CreateKeycapBadge(_keycapBarRoot.transform, interactKey, "Nhặt bộ đàm", _monoFont, _bodyFont);
            }
            UiElementFactory.CreateKeycapBadge(_keycapBarRoot.transform, "J", "Điện thoại", _monoFont, _bodyFont);
            UiElementFactory.CreateKeycapBadge(_keycapBarRoot.transform, pauseKey, "Menu", _monoFont, _bodyFont);
        }

        private void BuildPauseOverlay(Transform parent)
        {
            _pauseOverlay = CreateBackdrop(parent, "PauseOverlay");
            (GameObject card, Transform body, UiPanelAnimator anim) = UiElementFactory.CreateCrtWindow(
                _pauseOverlay.transform,
                "PauseCard",
                "TẠM DỪNG // SYSTEM LEDGER",
                560f,
                630f,
                () => { PlayClick(); OnResumeClicked?.Invoke(); },
                _titleFont);
            _pauseAnim = anim;
            UiElementFactory.AddVerticalLayout(body.gameObject, 10f, 6);

            UiElementFactory.CreateRpgButton(body, "BtnResume", "TIẾP TỤC CHƠI", () => { PlayClick(); OnResumeClicked?.Invoke(); }, _titleFont, height: 48f, fontSize: 19f);
            UiElementFactory.CreateRpgButton(body, "BtnSaveLoadManager", "LƯU / TẢI GAME (HỒ SƠ)", OpenSaveSlotManagerFromPause, _titleFont, height: 48f, fontSize: 18f);
            UiElementFactory.CreateRpgButton(body, "BtnQuickSave", "LƯU NHANH (JSON)", () => { PlayClick(); OnSaveClicked?.Invoke(); }, _bodyFont, height: 44f, fontSize: 17f);

            Button droneBtn = UiElementFactory.CreateRpgButton(body, "BtnToggleDroneAi", "DRONE AI: EASY", () => { PlayClick(); OnToggleDroneAiClicked?.Invoke(); }, _monoFont, height: 44f, fontSize: 17f);
            Transform droneLblTf = droneBtn.transform.Find("Label");
            _droneAiButtonLabel = droneLblTf != null ? droneLblTf.GetComponent<TMP_Text>() : null;

            Button scoreBtn = UiElementFactory.CreateRpgButton(body, "BtnToggleScoring", "CHẾ ĐỘ LUẬT: STANDARD", () => { PlayClick(); OnToggleScoringClicked?.Invoke(); }, _monoFont, height: 44f, fontSize: 17f);
            Transform scoreLblTf = scoreBtn.transform.Find("Label");
            _scoringButtonLabel = scoreLblTf != null ? scoreLblTf.GetComponent<TMP_Text>() : null;

            UiElementFactory.CreateRpgButton(body, "BtnSettings", "CẤU HÌNH ÂM THANH & PHÍM", OpenSettingsFromPause, _bodyFont, height: 46f, fontSize: 18f);
            UiElementFactory.CreateRpgButton(body, "BtnRestart", "CHƠI LẠI PHÂN KHU NÀY", () => { PlayClick(); OnRestartClicked?.Invoke(); }, _bodyFont, height: 46f, fontSize: 18f);
            UiElementFactory.CreateRpgButton(body, "BtnMainMenu", "VỀ MENU CHÍNH", () => { PlayClick(); OnMainMenuClicked?.Invoke(); }, _bodyFont, height: 46f, fontSize: 18f);
            _pauseStatusText = UiElementFactory.CreateText(body, "StatusText", string.Empty, 16f, TextAlignmentOptions.Center, UiElementFactory.EmeraldPhosphorColor, 28f, _bodyFont);
        }

        private void BuildSettingsOverlay(Transform parent)
        {
            _settingsOverlay = CreateBackdrop(parent, "SettingsOverlay");
            (GameObject card, Transform body, UiPanelAnimator anim) = UiElementFactory.CreateCrtWindow(
                _settingsOverlay.transform,
                "SettingsCard",
                "CẤU HÌNH ÂM THANH & PHÍM",
                680f,
                600f,
                CloseSettingsToPause,
                _titleFont);
            _settingsAnim = anim;
            UiElementFactory.AddVerticalLayout(body.gameObject, 10f, 4);

            GameObject audioBox = UiElementFactory.CreateCrtInsetBox(body, "PauseAudioInset", 184f);
            UiElementFactory.AddVerticalLayout(audioBox, 8f, 14);
            UiElementFactory.CreateLabeledSlider(audioBox.transform, "BgmSlider", "Âm lượng Nhạc nền", 0.5f, OnBgmSliderChanged, _bodyFont);
            UiElementFactory.CreateLabeledSlider(audioBox.transform, "SfxSlider", "Âm lượng Hiệu ứng", 0.8f, OnSfxSliderChanged, _bodyFont);
            UiElementFactory.CreateLabeledToggle(audioBox.transform, "MuteToggle", "Tắt tiếng (Mute)", false, OnMuteToggled, _bodyFont);

            GameObject keysBox = UiElementFactory.CreateCrtInsetBox(body, "PauseKeysInset", 220f);
            UiElementFactory.AddVerticalLayout(keysBox, 8f, 14);
            AddKeybindRow(keysBox.transform, InputActionType.Interact, "Tương tác Khóa / Hồ sơ");
            AddKeybindRow(keysBox.transform, InputActionType.Hint, "Hỏi gợi ý Trợ lý K.A.I");
            AddKeybindRow(keysBox.transform, InputActionType.Pause, "Mở bảng Tạm dừng");
            _rebindStatusText = UiElementFactory.CreateText(keysBox.transform, "RebindStatus", "Bấm vào ô phím để đổi phím mới.", 15f, TextAlignmentOptions.Center, UiElementFactory.PhosphorAmberColor, 26f, _bodyFont);

            GameObject footer = new GameObject("SettingsFooter");
            footer.transform.SetParent(body, false);
            HorizontalLayoutGroup footerH = footer.AddComponent<HorizontalLayoutGroup>();
            footerH.spacing = 12f;
            footerH.childControlWidth = true;
            footerH.childControlHeight = true;
            footerH.childForceExpandWidth = true;
            LayoutElement footerL = footer.AddComponent<LayoutElement>();
            footerL.minHeight = 46f;
            footerL.preferredHeight = 46f;

            UiElementFactory.CreateButton(footer.transform, "BtnResetKeys", "Khôi phục (E/H/Esc)", Color.white, ResetKeyBindings, height: 46f, fontSize: 17f, font: _bodyFont);
            UiElementFactory.CreateButton(footer.transform, "BtnBackPause", "Quay lại", Color.white, CloseSettingsToPause, height: 46f, fontSize: 18f, font: _bodyFont);
        }

        private void BuildJournalOverlay(Transform parent)
        {
            _journalOverlay = CreateBackdrop(parent, "JournalOverlay");
            (GameObject card, Transform body, UiPanelAnimator anim) = UiElementFactory.CreateRpgParchmentWindow(
                _journalOverlay.transform,
                "JournalCard",
                "SỔ TAY HỒ SƠ — BLACKSITE-09",
                "Đồng hồ tạm dừng  |  [J] / [Esc] Cất sổ",
                1040f,
                670f,
                () => { PlayClick(); OnCloseJournalClicked?.Invoke(); },
                _titleFont,
                _bodyFont);
            _journalAnim = anim;

            HorizontalLayoutGroup split = body.gameObject.AddComponent<HorizontalLayoutGroup>();
            split.spacing = 16f;
            split.childControlWidth = true;
            split.childControlHeight = true;
            split.childForceExpandWidth = false;
            split.childForceExpandHeight = true;

            // Left column (Scrollable Journal Chapter List with RectMask2D so 10+ entries never clip)
            GameObject leftList = UiElementFactory.CreateCrtInsetBox(body, "JournalChapterList");
            LayoutElement leftLayout = leftList.AddComponent<LayoutElement>();
            leftLayout.minWidth = 280f;
            leftLayout.preferredWidth = 290f;

            VerticalLayoutGroup leftOuterV = leftList.AddComponent<VerticalLayoutGroup>();
            leftOuterV.spacing = 6f;
            leftOuterV.padding = new RectOffset(10, 10, 12, 12);
            leftOuterV.childControlWidth = true;
            leftOuterV.childControlHeight = true;
            leftOuterV.childForceExpandWidth = true;
            leftOuterV.childForceExpandHeight = false;

            UiElementFactory.CreateText(leftList.transform, "ListCap", "MỤC LỤC HỒ SƠ", 14f, TextAlignmentOptions.MidlineLeft, UiElementFactory.PhosphorAmberColor, 22f, _monoFont);

            GameObject listScrollObj = new GameObject("ChapterScroll");
            listScrollObj.transform.SetParent(leftList.transform, false);
            listScrollObj.AddComponent<RectTransform>();
            LayoutElement listScrollLayout = listScrollObj.AddComponent<LayoutElement>();
            listScrollLayout.flexibleHeight = 1f;

            ScrollRect listScroll = listScrollObj.AddComponent<ScrollRect>();
            listScroll.horizontal = false;
            listScroll.vertical = true;
            listScroll.movementType = ScrollRect.MovementType.Clamped;
            listScroll.scrollSensitivity = 30f;

            GameObject listViewport = new GameObject("Viewport");
            listViewport.transform.SetParent(listScrollObj.transform, false);
            RectTransform listVpRt = listViewport.AddComponent<RectTransform>();
            StretchWithPadding(listVpRt, 0f, 0f);
            listViewport.AddComponent<RectMask2D>();
            listScroll.viewport = listVpRt;

            GameObject listContent = new GameObject("Content");
            listContent.transform.SetParent(listViewport.transform, false);
            RectTransform listContentRt = listContent.AddComponent<RectTransform>();
            listContentRt.anchorMin = new Vector2(0f, 1f);
            listContentRt.anchorMax = new Vector2(1f, 1f);
            listContentRt.pivot = new Vector2(0.5f, 1f);
            listContentRt.anchoredPosition = Vector2.zero;
            listContentRt.sizeDelta = new Vector2(0f, 200f);

            VerticalLayoutGroup leftV = listContent.AddComponent<VerticalLayoutGroup>();
            leftV.spacing = 6f;
            leftV.padding = new RectOffset(0, 0, 2, 6);
            leftV.childControlWidth = true;
            leftV.childControlHeight = true;
            leftV.childForceExpandWidth = true;
            leftV.childForceExpandHeight = false;

            ContentSizeFitter listFitter = listContent.AddComponent<ContentSizeFitter>();
            listFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            listFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            listScroll.content = listContentRt;

            _journalListContainer = listContent.transform;

            // Right column (Ảnh 9 bottom-right multi-pane parchment aesthetic)
            GameObject rightCol = new GameObject("JournalPagesColumn");
            rightCol.transform.SetParent(body, false);
            LayoutElement rightLayout = rightCol.AddComponent<LayoutElement>();
            rightLayout.flexibleWidth = 1f;

            VerticalLayoutGroup rightV = rightCol.AddComponent<VerticalLayoutGroup>();
            rightV.spacing = 10f;
            rightV.childControlWidth = true;
            rightV.childControlHeight = true;
            rightV.childForceExpandWidth = true;
            rightV.childForceExpandHeight = false;

            // Top Banner
            GameObject topBanner = UiElementFactory.CreateCrtInsetBox(rightCol.transform, "ChapterHeaderBanner", 54f);
            UiElementFactory.AddVerticalLayout(topBanner, 2f, 12);
            _journalSelectedHeader = UiElementFactory.CreateText(topBanner.transform, "SelectedChapter", "CHƯƠNG 01", 20f, TextAlignmentOptions.MidlineLeft, UiElementFactory.PhosphorAmberColor, 30f, _titleFont);
            _journalSelectedHeader.fontStyle = FontStyles.Bold;

            // Main Parchment Story Scroll
            GameObject storyPage = UiElementFactory.CreateParchmentSurface(rightCol.transform, "LoreParchmentPage");
            LayoutElement storyLayout = storyPage.AddComponent<LayoutElement>();
            storyLayout.minHeight = 300f;
            storyLayout.preferredHeight = 320f;
            storyLayout.flexibleHeight = 1f;

            ScrollRect scrollRect = storyPage.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 32f;
            _journalLoreScroll = scrollRect;

            GameObject viewportObj = new GameObject("Viewport");
            viewportObj.transform.SetParent(storyPage.transform, false);
            RectTransform viewportRect = viewportObj.AddComponent<RectTransform>();
            StretchWithPadding(viewportRect, 22f, 18f);
            viewportObj.AddComponent<RectMask2D>();
            scrollRect.viewport = viewportRect;

            GameObject contentObj = new GameObject("Content");
            contentObj.transform.SetParent(viewportObj.transform, false);
            RectTransform contentRect = contentObj.AddComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(0f, 260f);

            VerticalLayoutGroup contentLayout = contentObj.AddComponent<VerticalLayoutGroup>();
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;

            ContentSizeFitter fitter = contentObj.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            GameObject textObj = new GameObject("JournalBody");
            textObj.transform.SetParent(contentObj.transform, false);
            TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.text = "Chưa có ghi chép nào.";
            tmp.fontSize = 19f;
            tmp.alignment = TextAlignmentOptions.TopLeft;
            tmp.color = UiElementFactory.ParchmentInkColor;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            if (_bodyFont != null) tmp.font = _bodyFont;
            _journalLoreBodyText = tmp;
            scrollRect.content = contentRect;

            // Bottom Clue / Tactical Analysis Spiral Note (only inside Journal [J], scrollable so 4-5 lock clues never clip)
            GameObject clueNote = UiElementFactory.CreateSpiralNoteSurface(rightCol.transform, "ClueAnalysisNote");
            LayoutElement clueLayout = clueNote.AddComponent<LayoutElement>();
            clueLayout.minHeight = 160f;
            clueLayout.preferredHeight = 172f;

            ScrollRect clueScroll = clueNote.AddComponent<ScrollRect>();
            clueScroll.horizontal = false;
            clueScroll.vertical = true;
            clueScroll.movementType = ScrollRect.MovementType.Clamped;
            clueScroll.scrollSensitivity = 30f;
            _journalClueScroll = clueScroll;

            GameObject clueViewport = new GameObject("Viewport");
            clueViewport.transform.SetParent(clueNote.transform, false);
            RectTransform clueVpRt = clueViewport.AddComponent<RectTransform>();
            clueVpRt.anchorMin = Vector2.zero;
            clueVpRt.anchorMax = Vector2.one;
            clueVpRt.offsetMin = new Vector2(46f, 14f);
            clueVpRt.offsetMax = new Vector2(-20f, -14f);
            clueViewport.AddComponent<RectMask2D>();
            clueScroll.viewport = clueVpRt;

            GameObject clueContent = new GameObject("Content");
            clueContent.transform.SetParent(clueViewport.transform, false);
            RectTransform clueContentRt = clueContent.AddComponent<RectTransform>();
            clueContentRt.anchorMin = new Vector2(0f, 1f);
            clueContentRt.anchorMax = new Vector2(1f, 1f);
            clueContentRt.pivot = new Vector2(0.5f, 1f);
            clueContentRt.anchoredPosition = Vector2.zero;
            clueContentRt.sizeDelta = new Vector2(0f, 140f);

            VerticalLayoutGroup clueV = clueContent.AddComponent<VerticalLayoutGroup>();
            clueV.padding = new RectOffset(0, 0, 2, 6);
            clueV.childControlWidth = true;
            clueV.childControlHeight = true;
            clueV.childForceExpandWidth = true;
            clueV.childForceExpandHeight = false;

            ContentSizeFitter clueFitter = clueContent.AddComponent<ContentSizeFitter>();
            clueFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            clueFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            clueScroll.content = clueContentRt;

            _journalClueCalloutText = UiElementFactory.CreateAutoHeightText(clueContent.transform, "ClueBody", string.Empty, 17f, TextAlignmentOptions.TopLeft, new Color(0.45f, 0.11f, 0.10f, 1f), _bodyFont);
        }

        private void RebuildJournalSidebar()
        {
            if (_journalListContainer == null)
            {
                return;
            }

            _journalTabFx.Clear();
            for (int i = _journalListContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(_journalListContainer.GetChild(i).gameObject);
            }

            for (int i = _journalEntries.Count - 1; i >= 0; i--)
            {
                LevelLoreEntry entry = _journalEntries[i];
                string capturedId = entry.LevelId;
                string shortTitle = string.IsNullOrWhiteSpace(entry.LevelName)
                    ? capturedId
                    : $"{capturedId} // {entry.LevelName}";

                Button btn = UiElementFactory.CreateRpgButton(
                    _journalListContainer,
                    $"JournalTab_{capturedId}",
                    shortTitle,
                    () =>
                    {
                        PlayClick();
                        SelectJournalEntry(capturedId);
                    },
                    _bodyFont,
                    height: 44f,
                    fontSize: 15f);

                MenuButtonHoverFx fx = btn.GetComponent<MenuButtonHoverFx>();
                if (fx != null)
                {
                    _journalTabFx[capturedId] = fx;
                }
            }
        }

        private void SelectJournalEntry(string levelId)
        {
            _selectedJournalLevelId = levelId;
            foreach (KeyValuePair<string, MenuButtonHoverFx> pair in _journalTabFx)
            {
                if (pair.Value != null)
                {
                    pair.Value.SetSelected(string.Equals(pair.Key, levelId, StringComparison.OrdinalIgnoreCase));
                }
            }

            LevelLoreEntry selected = null;
            for (int i = 0; i < _journalEntries.Count; i++)
            {
                if (string.Equals(_journalEntries[i].LevelId, levelId, StringComparison.OrdinalIgnoreCase))
                {
                    selected = _journalEntries[i];
                    break;
                }
            }

            if (selected == null)
            {
                return;
            }

            if (_journalSelectedHeader != null)
            {
                _journalSelectedHeader.text = $"[{selected.LevelId}]  {selected.LoreTitle}";
            }

            if (_journalLoreBodyText != null)
            {
                _journalLoreBodyText.text = string.IsNullOrWhiteSpace(selected.LoreText)
                    ? "Không có ghi chú thêm ở khu vực này."
                    : selected.LoreText;
            }

            if (_journalClueCalloutText != null)
            {
                string clue = LockTextLocalizer.Localize(selected.ClueText);
                _journalClueCalloutText.text = string.IsNullOrWhiteSpace(clue)
                    ? "<b>[GHI CHÚ GIẢI MÃ]</b>\nKhu vực này chưa ghi nhận manh mối mật mã."
                    : $"<b>[GHI CHÚ GIẢI MÃ & CHIẾN THUẬT]</b>\n{clue}";
            }

            if (_journalLoreScroll != null) _journalLoreScroll.verticalNormalizedPosition = 1f;
            if (_journalClueScroll != null) _journalClueScroll.verticalNormalizedPosition = 1f;
        }

        private void BuildVictoryOverlay(Transform parent)
        {
            _victoryOverlay = CreateBackdrop(parent, "VictoryOverlay");
            (GameObject card, Transform body, UiPanelAnimator anim) = UiElementFactory.CreateCrtWindow(
                _victoryOverlay.transform,
                "VictoryCard",
                "THOÁT PHÂN KHU THÀNH CÔNG",
                640f,
                540f,
                null,
                _titleFont,
                UiElementFactory.EmeraldPhosphorColor);
            _victoryAnim = anim;
            UiElementFactory.AddVerticalLayout(body.gameObject, 12f, 8);

            GameObject statsBox = UiElementFactory.CreateCrtInsetBox(body, "VictoryStatsInset", 64f);
            UiElementFactory.AddVerticalLayout(statsBox, 4f, 14);
            _victorySummaryText = UiElementFactory.CreateText(statsBox.transform, "Summary", "Thời gian còn lại: 0s", 19f, TextAlignmentOptions.Center, UiElementFactory.CyanAccentColor, 36f, _monoFont);

            _victoryEpilogueBox = UiElementFactory.CreateCrtInsetBox(body, "VictoryEpilogueInset");
            LayoutElement epLayout = _victoryEpilogueBox.AddComponent<LayoutElement>();
            epLayout.minHeight = 140f;
            epLayout.preferredHeight = 176f;
            epLayout.flexibleHeight = 1f;

            ScrollRect epScroll = _victoryEpilogueBox.AddComponent<ScrollRect>();
            epScroll.horizontal = false;
            epScroll.vertical = true;
            epScroll.movementType = ScrollRect.MovementType.Clamped;
            epScroll.scrollSensitivity = 30f;
            _victoryEpilogueScroll = epScroll;

            GameObject epViewport = new GameObject("Viewport");
            epViewport.transform.SetParent(_victoryEpilogueBox.transform, false);
            RectTransform epVpRt = epViewport.AddComponent<RectTransform>();
            StretchWithPadding(epVpRt, 16f, 12f);
            epViewport.AddComponent<RectMask2D>();
            epScroll.viewport = epVpRt;

            GameObject epContent = new GameObject("Content");
            epContent.transform.SetParent(epViewport.transform, false);
            RectTransform epContentRt = epContent.AddComponent<RectTransform>();
            epContentRt.anchorMin = new Vector2(0f, 1f);
            epContentRt.anchorMax = new Vector2(1f, 1f);
            epContentRt.pivot = new Vector2(0.5f, 1f);
            epContentRt.anchoredPosition = Vector2.zero;
            epContentRt.sizeDelta = new Vector2(0f, 120f);

            VerticalLayoutGroup epV = epContent.AddComponent<VerticalLayoutGroup>();
            epV.padding = new RectOffset(2, 2, 2, 6);
            epV.childControlWidth = true;
            epV.childControlHeight = true;
            epV.childForceExpandWidth = true;
            epV.childForceExpandHeight = false;

            ContentSizeFitter epFitter = epContent.AddComponent<ContentSizeFitter>();
            epFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            epFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            epScroll.content = epContentRt;

            _victoryEpilogueText = UiElementFactory.CreateAutoHeightText(epContent.transform, "Epilogue", string.Empty, 17f, TextAlignmentOptions.TopLeft, UiElementFactory.BoneCreamColor, _bodyFont);
            _victoryEpilogueBox.SetActive(false);

            _nextLevelButton = UiElementFactory.CreateRpgButton(
                body,
                "BtnNextLevel",
                "SANG PHÂN KHU TIẾP THEO",
                () => { PlayClick(); OnNextLevelClicked?.Invoke(); },
                _titleFont,
                height: 50f,
                fontSize: 19f);

            UiElementFactory.CreateRpgButton(body, "BtnReplay", "CHƠI LẠI PHÂN KHU NÀY", () => { PlayClick(); OnRestartClicked?.Invoke(); }, _bodyFont, height: 46f, fontSize: 18f);
            UiElementFactory.CreateRpgButton(body, "BtnMainMenu", "VỀ MENU CHÍNH", () => { PlayClick(); OnMainMenuClicked?.Invoke(); }, _bodyFont, height: 46f, fontSize: 18f);
        }

        private void BuildGameOverOverlay(Transform parent)
        {
            _gameOverOverlay = CreateBackdrop(parent, "GameOverOverlay");
            (GameObject card, Transform body, UiPanelAnimator anim) = UiElementFactory.CreateCrtWindow(
                _gameOverOverlay.transform,
                "GameOverCard",
                "PHONG TỎA KHẨN CẤP // HẾT GIỜ",
                560f,
                400f,
                null,
                _titleFont,
                UiElementFactory.HazardCrimsonColor);
            _gameOverAnim = anim;
            UiElementFactory.AddVerticalLayout(body.gameObject, 12f, 8);

            GameObject msgBox = UiElementFactory.CreateCrtInsetBox(body, "MsgBox", 96f);
            UiElementFactory.AddVerticalLayout(msgBox, 4f, 14);
            _gameOverSummaryText = UiElementFactory.CreateText(msgBox.transform, "Summary", "Hết thời gian!", 18f, TextAlignmentOptions.Center, UiElementFactory.BoneCreamColor, 64f, _bodyFont);

            UiElementFactory.CreateRpgButton(body, "BtnRetry", "THỬ LẠI PHÂN KHU NÀY", () => { PlayClick(); OnRestartClicked?.Invoke(); }, _titleFont, height: 48f, fontSize: 18f);
            UiElementFactory.CreateRpgButton(body, "BtnLoadSave", "TẢI BẢN LƯU GẦN NHẤT", () => { PlayClick(); OnLoadClicked?.Invoke(); }, _bodyFont, height: 46f, fontSize: 18f);
            UiElementFactory.CreateRpgButton(body, "BtnMainMenu", "VỀ MENU CHÍNH", () => { PlayClick(); OnMainMenuClicked?.Invoke(); }, _bodyFont, height: 46f, fontSize: 18f);
        }

        private void BuildLaserDeathOverlay(Transform parent)
        {
            _laserDeathOverlay = CreateBackdrop(parent, "LaserDeathOverlay");
            (GameObject card, Transform body, UiPanelAnimator anim) = UiElementFactory.CreateCrtWindow(
                _laserDeathOverlay.transform,
                "LaserDeathCard",
                "TÍN HIỆU MẤT // NHIỄM XẠ LASER",
                580f,
                380f,
                null,
                _titleFont,
                UiElementFactory.HazardCrimsonColor);
            _laserDeathAnim = anim;
            UiElementFactory.AddVerticalLayout(body.gameObject, 14f, 8);

            GameObject msgBox = UiElementFactory.CreateCrtInsetBox(body, "LaserMsgInset", 104f);
            UiElementFactory.AddVerticalLayout(msgBox, 4f, 16);
            _laserDeathReasonText = UiElementFactory.CreateText(msgBox.transform, "Reason", "Bạn đã chạm phải hàng rào tia Laser đang kích hoạt!", 18f, TextAlignmentOptions.Center, UiElementFactory.BoneCreamColor, 68f, _bodyFont);

            UiElementFactory.CreateRpgButton(
                body,
                "BtnLaserRetry",
                "CHƠI LẠI NGAY [R]",
                () =>
                {
                    PlayClick();
                    if (_laserRetryCallback != null) _laserRetryCallback.Invoke();
                    else OnRestartClicked?.Invoke();
                },
                _titleFont,
                height: 50f,
                fontSize: 19f);

            UiElementFactory.CreateRpgButton(
                body,
                "BtnLaserMenu",
                "VỀ MENU CHÍNH",
                () =>
                {
                    PlayClick();
                    if (_laserMenuCallback != null) _laserMenuCallback.Invoke();
                    else OnMainMenuClicked?.Invoke();
                },
                _bodyFont,
                height: 46f,
                fontSize: 18f);
        }

        private void AddKeybindRow(Transform parent, InputActionType action, string caption)
        {
            GameObject row = new GameObject($"KeyRow_{action}");
            row.transform.SetParent(parent, false);

            HorizontalLayoutGroup hLayout = row.AddComponent<HorizontalLayoutGroup>();
            hLayout.spacing = 12f;
            hLayout.childAlignment = TextAnchor.MiddleLeft;
            hLayout.childControlWidth = true;
            hLayout.childControlHeight = true;
            hLayout.childForceExpandWidth = false;
            hLayout.childForceExpandHeight = false;

            LayoutElement rowLayout = row.AddComponent<LayoutElement>();
            rowLayout.minHeight = 40f;
            rowLayout.preferredHeight = 40f;

            TMP_Text lbl = UiElementFactory.CreateText(row.transform, "Label", caption, 17f, TextAlignmentOptions.MidlineLeft, UiElementFactory.BoneCreamColor, 34f, _bodyFont);
            LayoutElement lblLayout = lbl.GetComponent<LayoutElement>();
            lblLayout.minWidth = 300f;
            lblLayout.preferredWidth = 300f;

            Button btn = UiElementFactory.CreateButton(
                row.transform,
                $"BtnBind_{action}",
                action.ToString(),
                Color.white,
                () => BeginKeyRebind(action),
                height: 36f,
                fontSize: 16f,
                font: _monoFont);

            LayoutElement btnLayout = btn.GetComponent<LayoutElement>();
            btnLayout.minWidth = 200f;
            btnLayout.preferredWidth = 200f;

            _keyButtonLabels[action] = btn.GetComponentInChildren<TMP_Text>();
        }

        private void BeginKeyRebind(InputActionType action)
        {
            PlayClick();
            _listeningAction = action;
            if (_rebindStatusText != null)
            {
                _rebindStatusText.text = $"Hãy bấm 1 phím bất kỳ cho '{action}'...";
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
                        _rebindStatusText.text = $"Đã gán phím {keyControl.keyCode} cho '{targetAction}'.";
                    }

                    return;
                }
            }
        }

        private void ResetKeyBindings()
        {
            PlayClick();
            _listeningAction = null;
            if (_inputAdapter != null)
            {
                _inputAdapter.ResetDefaultBindings();
            }

            RefreshSettingsControls();
            RefreshControlsHint();

            if (_rebindStatusText != null)
            {
                _rebindStatusText.text = "Đã khôi phục phím mặc định.";
            }
        }

        private void OpenSettingsFromPause()
        {
            PlayClick();
            RefreshSettingsControls();
            SetActiveSafe(_pauseOverlay, false);
            SetActiveSafe(_settingsOverlay, true);
            if (_settingsAnim != null) _settingsAnim.PlayShow();
        }

        private void CloseSettingsToPause()
        {
            PlayClick();
            _listeningAction = null;
            SetActiveSafe(_settingsOverlay, false);
            SetActiveSafe(_pauseOverlay, true);
            if (_pauseAnim != null) _pauseAnim.PlayShow();
        }

        private void RefreshSettingsControls()
        {
            AudioManager activeAudio = _audioManager != null ? _audioManager : AudioManager.Instance;
            if (activeAudio != null && _settingsOverlay != null)
            {
                Slider[] sliders = _settingsOverlay.GetComponentsInChildren<Slider>(includeInactive: true);
                if (sliders.Length >= 2)
                {
                    UiElementFactory.SyncSliderVisual(sliders[0], activeAudio.BgmVolume);
                    UiElementFactory.SyncSliderVisual(sliders[1], activeAudio.SfxVolume);
                }

                Toggle muteToggle = _settingsOverlay.GetComponentInChildren<Toggle>(includeInactive: true);
                if (muteToggle != null)
                {
                    muteToggle.SetIsOnWithoutNotify(activeAudio.IsMuted);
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
            if (_inputAdapter == null)
            {
                return;
            }

            string interactKey = _inputAdapter.GetBoundKeyName(InputActionType.Interact);
            string hintKey = _inputAdapter.GetBoundKeyName(InputActionType.Hint);
            string pauseKey = _inputAdapter.GetBoundKeyName(InputActionType.Pause);
            RebuildKeycapBar(interactKey, hintKey, pauseKey);
        }

        private void OnBgmSliderChanged(float value)
        {
            AudioManager audio = _audioManager != null ? _audioManager : AudioManager.Instance;
            if (audio != null) audio.SetBgmVolume(value);
        }

        private void OnSfxSliderChanged(float value)
        {
            AudioManager audio = _audioManager != null ? _audioManager : AudioManager.Instance;
            if (audio != null) audio.SetSfxVolume(value);
        }

        private void OnMuteToggled(bool isMuted)
        {
            AudioManager audio = _audioManager != null ? _audioManager : AudioManager.Instance;
            if (audio != null) audio.SetMuted(isMuted);
        }

        private void PlayClick()
        {
            AudioManager audio = _audioManager != null ? _audioManager : AudioManager.Instance;
            if (audio != null) audio.PlayUiClick();
        }

        private static GameObject CreateBackdrop(Transform parent, string name)
        {
            return UiElementFactory.CreatePanel(
                parent,
                name,
                new Color(0.02f, 0.022f, 0.03f, 0.78f),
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
