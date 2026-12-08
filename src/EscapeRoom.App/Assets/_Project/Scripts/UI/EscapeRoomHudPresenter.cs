using System;
using System.Collections.Generic;
using System.Text;
using EscapeRoom.App.Audio;
using EscapeRoom.App.Input;
using EscapeRoom.Core.DTOs;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeRoom.App.UI
{
    /// <summary>
    /// Lớp View/Presenter UGUI mỏng thực thi IHudObserver: hiển thị HUD, Main Menu, Pause, Victory và GameOver.
    /// Không chứa bất kỳ nghiệp vụ trò chơi nào.
    /// </summary>
    public class EscapeRoomHudPresenter : MonoBehaviour, IHudObserver
    {
        private EscapeRoomGameController _controller;
        private UnityInputAdapter _inputAdapter;
        private AudioManager _audioManager;

        private Canvas _canvas;
        private GameObject _hudPanel;
        private GameObject _mainMenuPanel;
        private GameObject _pausePanel;
        private GameObject _endPanel;

        private Text _timerText;
        private Text _scoreText;
        private Text _shapesText;
        private Text _inventoryText;
        private Text _promptText;
        private Text _hintText;
        private Text _endTitleText;
        private Text _endSummaryText;
        private Text _highScoreText;
        private Text _controlsHintText;
        private Text _settingsInfoText;
        private Button _continueButton;

        private readonly Dictionary<int, ShapeType> _slotShapes = new Dictionary<int, ShapeType>();
        private float _hintClearTimer;
        private Font _defaultFont;

        public void Bind(
            EscapeRoomGameController controller,
            UnityInputAdapter inputAdapter,
            AudioManager audioManager)
        {
            _controller = controller;
            _inputAdapter = inputAdapter;
            _audioManager = audioManager;

            BuildUiHierarchyIfNeeded();
            RefreshMainMenuData();
            OnGameStateChanged(GameStateType.MainMenu);
        }

        private void Update()
        {
            if (_hintClearTimer > 0f)
            {
                _hintClearTimer -= Time.deltaTime;
                if (_hintClearTimer <= 0f && _hintText != null)
                {
                    _hintText.text = string.Empty;
                }
            }
        }

        public void ResetLevelHud()
        {
            _slotShapes.Clear();
            _hintClearTimer = 0f;

            if (_shapesText != null)
            {
                _shapesText.text = "SHAPES: -";
            }

            if (_promptText != null)
            {
                _promptText.text = string.Empty;
            }

            if (_hintText != null)
            {
                _hintText.text = string.Empty;
            }

            RefreshSettingsDisplay();
        }

        public void ShowStatusBanner(string message)
        {
            if (_hintText != null)
            {
                _hintText.text = message ?? string.Empty;
                _hintClearTimer = 3.5f;
            }

            RefreshSettingsDisplay();
        }

        public void RefreshSettingsDisplay()
        {
            string interactKey = _inputAdapter != null ? _inputAdapter.GetBoundKeyName(InputActionType.Interact) : "E";
            string hintKey = _inputAdapter != null ? _inputAdapter.GetBoundKeyName(InputActionType.Hint) : "H";
            string pauseKey = _inputAdapter != null ? _inputAdapter.GetBoundKeyName(InputActionType.Pause) : "Escape";

            if (_controlsHintText != null)
            {
                _controlsHintText.text = $"[{interactKey}] Tuong tac ATM  |  [{hintKey}] Goi y  |  [{pauseKey}] Tam dung";
            }

            if (_settingsInfoText != null)
            {
                int bgmPct = _audioManager != null ? Mathf.RoundToInt(_audioManager.BgmVolume * 100f) : 50;
                int sfxPct = _audioManager != null ? Mathf.RoundToInt(_audioManager.SfxVolume * 100f) : 80;
                string muteLabel = (_audioManager != null && _audioManager.IsMuted) ? "Muted" : "On";
                string aiLabel = _controller != null ? _controller.CurrentDroneDifficulty.ToString() : "Easy";
                string scoringLabel = _controller?.Session != null
                    ? _controller.Session.ScoringStrategyName.Replace("ScoringStrategy", string.Empty)
                    : "Standard";
                _settingsInfoText.text =
                    $"Audio: {muteLabel}  |  BGM: {bgmPct}%  |  SFX: {sfxPct}%  |  Drone AI: {aiLabel}\n" +
                    $"Scoring: {scoringLabel}  |  Keybind: Interact=[{interactKey}]  Hint=[{hintKey}]";
            }
        }

        public void OnTimerChanged(float remainingSeconds)
        {
            if (_timerText == null)
            {
                return;
            }

            float clamped = Mathf.Max(0f, remainingSeconds);
            int minutes = Mathf.FloorToInt(clamped / 60f);
            float seconds = clamped - minutes * 60f;
            _timerText.text = $"TIME: {minutes:00}:{seconds:00.0}";
        }

        public void OnScoreChanged(int newScore)
        {
            if (_scoreText != null)
            {
                _scoreText.text = $"SCORE: {newScore}";
            }
        }

        public void OnShapeChanged(int slotIndex, ShapeType newShape)
        {
            _slotShapes[slotIndex] = newShape;
            if (_shapesText == null)
            {
                return;
            }

            List<int> keys = new List<int>(_slotShapes.Keys);
            keys.Sort();
            StringBuilder sb = new StringBuilder("SHAPES: ");
            for (int i = 0; i < keys.Count; i++)
            {
                if (i > 0)
                {
                    sb.Append(" | ");
                }

                sb.Append(_slotShapes[keys[i]]);
            }

            _shapesText.text = sb.ToString();
        }

        public void OnInventoryChanged(IReadOnlyList<string> keycardIds)
        {
            if (_inventoryText == null)
            {
                return;
            }

            if (keycardIds == null || keycardIds.Count == 0)
            {
                _inventoryText.text = "KEYCARDS: (none)";
                return;
            }

            _inventoryText.text = "KEYCARDS: " + string.Join(", ", keycardIds);
        }

        public void OnAtmProximityChanged(string atmId, bool isInRange, string promptMessage)
        {
            if (_promptText != null)
            {
                _promptText.text = isInRange ? (promptMessage ?? string.Empty) : string.Empty;
            }
        }

        public void OnHintProvided(string hintMessage)
        {
            ShowStatusBanner($"GOI Y: {hintMessage}");
        }

        public void OnDoorUnlocked()
        {
            ShowStatusBanner("CUA THOAT HIEM DA MO! Hay chay toi cua!");
        }

        public void OnGameStateChanged(GameStateType newState)
        {
            if (_hudPanel != null)
            {
                _hudPanel.SetActive(newState == GameStateType.Playing || newState == GameStateType.Paused);
            }

            if (_mainMenuPanel != null)
            {
                _mainMenuPanel.SetActive(newState == GameStateType.MainMenu);
                if (newState == GameStateType.MainMenu)
                {
                    _slotShapes.Clear();
                    RefreshMainMenuData();
                }
            }

            if (_pausePanel != null)
            {
                _pausePanel.SetActive(newState == GameStateType.Paused);
                if (newState == GameStateType.Paused)
                {
                    RefreshSettingsDisplay();
                }
            }

            if (_endPanel != null)
            {
                bool isEnd = newState == GameStateType.Victory || newState == GameStateType.GameOver;
                _endPanel.SetActive(isEnd);
                if (isEnd && _controller?.Session != null)
                {
                    bool isVictory = newState == GameStateType.Victory;
                    _endTitleText.text = isVictory ? "VICTORY!" : "GAME OVER";
                    _endSummaryText.text =
                        $"Level: {_controller.CurrentLevelId}\n" +
                        $"Final Score: {_controller.Session.Score}\n" +
                        $"Steps: {_controller.Session.StepCount}";
                }
            }
        }

        private void RefreshMainMenuData()
        {
            if (_continueButton != null)
            {
                _continueButton.interactable = _controller != null && _controller.HasSavedGame;
            }

            if (_highScoreText == null || _controller == null)
            {
                return;
            }

            IReadOnlyList<HighScoreEntryDto> entries = _controller.GetHighScores();
            if (entries.Count == 0)
            {
                _highScoreText.text = "HIGH SCORES:\n(Chua co ky luc)";
                return;
            }

            StringBuilder sb = new StringBuilder("HIGH SCORES:\n");
            int limit = Math.Min(5, entries.Count);
            for (int i = 0; i < limit; i++)
            {
                HighScoreEntryDto entry = entries[i];
                sb.AppendLine($"{i + 1}. {entry.LevelId} - {entry.Score} pts ({entry.PlayerName})");
            }

            _highScoreText.text = sb.ToString();
        }

        private void BuildUiHierarchyIfNeeded()
        {
            if (_canvas != null)
            {
                return;
            }

            _defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_defaultFont == null)
            {
                _defaultFont = Font.CreateDynamicFontFromOSFont("Arial", 18);
            }

            GameObject canvasObj = new GameObject("EscapeRoom_Canvas");
            canvasObj.transform.SetParent(transform, false);
            _canvas = canvasObj.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 50;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasObj.AddComponent<GraphicRaycaster>();

            BuildHudPanel(canvasObj.transform);
            BuildMainMenuPanel(canvasObj.transform);
            BuildPausePanel(canvasObj.transform);
            BuildEndPanel(canvasObj.transform);
        }

        private void BuildHudPanel(Transform root)
        {
            _hudPanel = CreatePanel(root, "HUD_Panel", new Color(0f, 0f, 0f, 0f), stretch: true);

            GameObject topBar = CreatePanel(_hudPanel.transform, "TopBar", new Color(0.06f, 0.08f, 0.12f, 0.72f), stretch: false);
            RectTransform topRect = topBar.GetComponent<RectTransform>();
            topRect.anchorMin = new Vector2(0f, 1f);
            topRect.anchorMax = new Vector2(1f, 1f);
            topRect.pivot = new Vector2(0.5f, 1f);
            topRect.sizeDelta = new Vector2(0f, 92f);

            _timerText = CreateText(topBar.transform, "TimerText", "TIME: 00:00.0", 28, TextAnchor.MiddleLeft,
                new Vector2(24f, 0f), new Vector2(320f, 80f), new Vector2(0f, 0.5f));
            _scoreText = CreateText(topBar.transform, "ScoreText", "SCORE: 0", 28, TextAnchor.MiddleLeft,
                new Vector2(360f, 0f), new Vector2(260f, 80f), new Vector2(0f, 0.5f));
            _shapesText = CreateText(topBar.transform, "ShapesText", "SHAPES: -", 22, TextAnchor.MiddleCenter,
                new Vector2(0f, 0f), new Vector2(680f, 80f), new Vector2(0.5f, 0.5f));
            _inventoryText = CreateText(topBar.transform, "InventoryText", "KEYCARDS: (none)", 22, TextAnchor.MiddleRight,
                new Vector2(-24f, 0f), new Vector2(380f, 80f), new Vector2(1f, 0.5f));

            _hintText = CreateText(_hudPanel.transform, "HintText", string.Empty, 24, TextAnchor.MiddleCenter,
                new Vector2(0f, -125f), new Vector2(1100f, 60f), new Vector2(0.5f, 1f), Color.yellow);
            _promptText = CreateText(_hudPanel.transform, "PromptText", string.Empty, 26, TextAnchor.MiddleCenter,
                new Vector2(0f, 110f), new Vector2(850f, 60f), new Vector2(0.5f, 0f), Color.cyan);

            _controlsHintText = CreateText(_hudPanel.transform, "ControlsHint",
                string.Empty,
                18, TextAnchor.MiddleCenter, new Vector2(0f, 28f), new Vector2(900f, 36f), new Vector2(0.5f, 0f),
                new Color(0.85f, 0.9f, 0.95f, 0.85f));
            RefreshSettingsDisplay();
        }

        private void BuildMainMenuPanel(Transform root)
        {
            _mainMenuPanel = CreatePanel(root, "MainMenu_Panel", new Color(0.05f, 0.07f, 0.11f, 0.92f), stretch: true);

            CreateText(_mainMenuPanel.transform, "Title", "ESCAPE ROOM 3D", 54, TextAnchor.MiddleCenter,
                new Vector2(0f, -90f), new Vector2(900f, 80f), new Vector2(0.5f, 1f), Color.cyan);
            CreateText(_mainMenuPanel.transform, "Subtitle", "Chon man choi (LV01 - LV10) de bat dau test", 24, TextAnchor.MiddleCenter,
                new Vector2(0f, -155f), new Vector2(900f, 40f), new Vector2(0.5f, 1f), Color.white);

            _continueButton = CreateButton(_mainMenuPanel.transform, "BtnContinue", "Tiep tuc (Load Save)",
                new Vector2(0f, 150f), new Vector2(320f, 52f), () => _controller?.LoadSavedGame());

            IReadOnlyList<string> levelIds = _controller != null
                ? _controller.AvailableLevelIds
                : new[] { "LV01" };

            int cols = 5;
            for (int i = 0; i < levelIds.Count; i++)
            {
                string levelId = levelIds[i];
                int row = i / cols;
                int col = i % cols;
                float x = (col - 2) * 180f;
                float y = 60f - row * 72f;
                CreateButton(_mainMenuPanel.transform, $"Btn_{levelId}", levelId,
                    new Vector2(x, y), new Vector2(155f, 54f), () => _controller?.StartLevelById(levelId));
            }

            _highScoreText = CreateText(_mainMenuPanel.transform, "HighScoresText", "HIGH SCORES:", 20, TextAnchor.UpperCenter,
                new Vector2(0f, -150f), new Vector2(720f, 200f), new Vector2(0.5f, 0.5f), new Color(0.9f, 0.95f, 1f));
        }

        private void BuildPausePanel(Transform root)
        {
            _pausePanel = CreatePanel(root, "Pause_Panel", new Color(0.04f, 0.05f, 0.09f, 0.86f), stretch: true);

            CreateText(_pausePanel.transform, "PauseTitle", "PAUSED & SETTINGS", 44, TextAnchor.MiddleCenter,
                new Vector2(0f, 250f), new Vector2(600f, 70f), new Vector2(0.5f, 0.5f), Color.white);

            _settingsInfoText = CreateText(_pausePanel.transform, "SettingsInfo", string.Empty, 20, TextAnchor.MiddleCenter,
                new Vector2(0f, 195f), new Vector2(960f, 56f), new Vector2(0.5f, 0.5f), Color.cyan);

            CreateButton(_pausePanel.transform, "BtnResume", "Tiep tuc choi",
                new Vector2(-180f, 120f), new Vector2(320f, 48f), () => _controller?.ResumeGame());
            CreateButton(_pausePanel.transform, "BtnSave", "Luu tien trinh (Save)",
                new Vector2(-180f, 60f), new Vector2(320f, 48f), () => _controller?.SaveCurrentGame());
            CreateButton(_pausePanel.transform, "BtnLoad", "Tai lai Save (Load)",
                new Vector2(-180f, 0f), new Vector2(320f, 48f), () => _controller?.LoadSavedGame());
            CreateButton(_pausePanel.transform, "BtnSwapAi", "Doi Strategy Drone (Easy/Hard)",
                new Vector2(-180f, -60f), new Vector2(320f, 48f), () => _controller?.ToggleDroneStrategyDifficulty());
            CreateButton(_pausePanel.transform, "BtnSwapScore", "Doi Scoring (Standard/Time)",
                new Vector2(-180f, -120f), new Vector2(320f, 48f), () => _controller?.ToggleScoringStrategy());
            CreateButton(_pausePanel.transform, "BtnMainMenu", "Ve Menu Chinh",
                new Vector2(-180f, -180f), new Vector2(320f, 48f), () => _controller?.ReturnToMainMenu());

            CreateButton(_pausePanel.transform, "BtnBgmDown", "BGM -15%",
                new Vector2(100f, 120f), new Vector2(150f, 48f), () => { _controller?.AdjustBgmVolume(-0.15f); RefreshSettingsDisplay(); });
            CreateButton(_pausePanel.transform, "BtnBgmUp", "BGM +15%",
                new Vector2(265f, 120f), new Vector2(150f, 48f), () => { _controller?.AdjustBgmVolume(0.15f); RefreshSettingsDisplay(); });
            CreateButton(_pausePanel.transform, "BtnSfxDown", "SFX -15%",
                new Vector2(100f, 60f), new Vector2(150f, 48f), () => { _controller?.AdjustSfxVolume(-0.15f); RefreshSettingsDisplay(); });
            CreateButton(_pausePanel.transform, "BtnSfxUp", "SFX +15%",
                new Vector2(265f, 60f), new Vector2(150f, 48f), () => { _controller?.AdjustSfxVolume(0.15f); RefreshSettingsDisplay(); });
            CreateButton(_pausePanel.transform, "BtnMute", "Bat/Tat Am Thanh (Mute)",
                new Vector2(182f, 0f), new Vector2(315f, 48f), () =>
                {
                    if (_audioManager != null)
                    {
                        _audioManager.SetMuted(!_audioManager.IsMuted);
                        RefreshSettingsDisplay();
                    }
                });
            CreateButton(_pausePanel.transform, "BtnRebindInteract", "Doi phim Interact (E/F)",
                new Vector2(182f, -60f), new Vector2(315f, 48f), () => _controller?.ToggleInteractKeyBinding());
            CreateButton(_pausePanel.transform, "BtnRebindHint", "Doi phim Hint (H/G)",
                new Vector2(182f, -120f), new Vector2(315f, 48f), () => _controller?.ToggleHintKeyBinding());

            RefreshSettingsDisplay();
        }

        private void BuildEndPanel(Transform root)
        {
            _endPanel = CreatePanel(root, "End_Panel", new Color(0.04f, 0.05f, 0.09f, 0.9f), stretch: true);

            _endTitleText = CreateText(_endPanel.transform, "EndTitle", "VICTORY!", 54, TextAnchor.MiddleCenter,
                new Vector2(0f, 160f), new Vector2(600f, 80f), new Vector2(0.5f, 0.5f), Color.yellow);
            _endSummaryText = CreateText(_endPanel.transform, "EndSummary", string.Empty, 28, TextAnchor.MiddleCenter,
                new Vector2(0f, 50f), new Vector2(700f, 130f), new Vector2(0.5f, 0.5f), Color.white);

            CreateButton(_endPanel.transform, "BtnNextLevel", "Man tiep theo",
                new Vector2(0f, -55f), new Vector2(300f, 52f), () => _controller?.StartNextLevel());
            CreateButton(_endPanel.transform, "BtnRetry", "Choi lai man nay",
                new Vector2(0f, -118f), new Vector2(300f, 52f), () => _controller?.RestartCurrentLevel());
            CreateButton(_endPanel.transform, "BtnEndMenu", "Ve Menu Chinh",
                new Vector2(0f, -181f), new Vector2(300f, 52f), () => _controller?.ReturnToMainMenu());
        }

        private static GameObject CreatePanel(Transform parent, string name, Color color, bool stretch)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Image image = obj.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = color.a > 0.01f;

            if (stretch)
            {
                RectTransform rect = obj.GetComponent<RectTransform>();
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }

            return obj;
        }

        private Text CreateText(
            Transform parent,
            string name,
            string content,
            int fontSize,
            TextAnchor alignment,
            Vector2 anchoredPosition,
            Vector2 size,
            Vector2 anchor,
            Color? color = null)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rect = obj.AddComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            Text text = obj.AddComponent<Text>();
            text.font = _defaultFont;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color ?? Color.white;
            text.text = content;
            text.raycastTarget = false;
            return text;
        }

        private Button CreateButton(
            Transform parent,
            string name,
            string label,
            Vector2 anchoredPosition,
            Vector2 size,
            Action onClick)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rect = obj.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            Image bg = obj.AddComponent<Image>();
            bg.color = new Color(0.16f, 0.25f, 0.38f, 0.95f);

            Button button = obj.AddComponent<Button>();
            button.targetGraphic = bg;
            button.onClick.AddListener(() => onClick?.Invoke());

            CreateText(obj.transform, "Label", label, 22, TextAnchor.MiddleCenter,
                Vector2.zero, size, new Vector2(0.5f, 0.5f), Color.white);
            return button;
        }
    }
}
