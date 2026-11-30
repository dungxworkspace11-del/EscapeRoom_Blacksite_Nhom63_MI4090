using System;
using System.Collections.Generic;
using System.Text;
using EscapeRoom.App.Audio;
using EscapeRoom.App.Bridge;
using EscapeRoom.App.Input;
using EscapeRoom.Core.DTOs;
using EscapeRoom.Core.Enums;
using EscapeRoom.Data;
using EscapeRoom.Data.Exceptions;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using InputActionType = EscapeRoom.Core.Enums.InputActionType;

namespace EscapeRoom.App.UI
{
    /// <summary>
    /// Điều khiển Scene_MainMenu gồm 4 màn hình: Main Menu, Chọn 10 màn chơi, Bảng điểm cao và Cài đặt.
    /// Đọc danh sách màn chơi từ JsonLevelLoader, kiểm tra Save từ JsonSaveManager và BXH từ HighScoreBoard.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private AudioManager _audioManager;
        [SerializeField] private UnityInputAdapter _inputAdapter;

        private JsonLevelLoader _levelLoader;
        private JsonSaveManager _saveManager;
        private HighScoreBoard _highScoreBoard;

        private GameObject _mainPanel;
        private GameObject _levelSelectPanel;
        private GameObject _highScorePanel;
        private GameObject _settingsPanel;

        private Button _continueButton;
        private TMP_Text _statusText;
        private TMP_Text _highScoreListText;
        private TMP_Text _rebindStatusText;
        private readonly Dictionary<InputActionType, TMP_Text> _keyLabels = new Dictionary<InputActionType, TMP_Text>();
        private InputActionType? _listeningAction;

        private void Awake()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (_audioManager == null)
            {
                _audioManager = FindFirstObjectByType<AudioManager>();
            }

            if (_inputAdapter == null)
            {
                _inputAdapter = FindFirstObjectByType<UnityInputAdapter>();
            }

            _levelLoader = new JsonLevelLoader(GameLaunchContext.LevelsDirectory, GameLaunchContext.ConfigFilePath);
            _saveManager = new JsonSaveManager(GameLaunchContext.SavesDirectory);
            _highScoreBoard = new HighScoreBoard(GameLaunchContext.HighScoreFilePath);

            BuildMenuCanvas();
            ShowOnlyPanel(_mainPanel);
        }

        private void Update()
        {
            if (_listeningAction.HasValue)
            {
                PollKeyRebind();
            }
        }

        private void BuildMenuCanvas()
        {
            Canvas canvas = UiElementFactory.CreateOverlayCanvas("MainMenu_Canvas", sortingOrder: 10);
            canvas.transform.SetParent(transform, false);

            UiElementFactory.CreatePanel(
                canvas.transform,
                "Background",
                new Color(0.05f, 0.08f, 0.13f, 1f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);

            BuildMainPanel(canvas.transform);
            BuildLevelSelectPanel(canvas.transform);
            BuildHighScorePanel(canvas.transform);
            BuildSettingsPanel(canvas.transform);
        }

        private void BuildMainPanel(Transform parent)
        {
            _mainPanel = UiElementFactory.CreateCenteredCard(parent, "MainPanel", new Color(0.09f, 0.13f, 0.2f, 0.96f), 580f, 680f);
            UiElementFactory.AddVerticalLayout(_mainPanel, 16f, 32);

            UiElementFactory.CreateText(_mainPanel.transform, "GameTitle", "ESCAPE ROOM 3D", 44f, TextAlignmentOptions.Center, new Color(0.45f, 0.88f, 1f, 1f), 58f);
            UiElementFactory.CreateText(_mainPanel.transform, "SubTitle", "OOP Edition - MI4090 (10 Man choi Data-Driven)", 20f, TextAlignmentOptions.Center, new Color(0.78f, 0.84f, 0.92f, 1f), 32f);

            UiElementFactory.CreateButton(_mainPanel.transform, "BtnPlay", "CHOI MOI (MAN 1)", new Color(0.18f, 0.65f, 0.38f, 1f), () => LaunchLevel("LV01"));

            _continueButton = UiElementFactory.CreateButton(
                _mainPanel.transform,
                "BtnContinue",
                "TIEP TUC / LOAD SAVE",
                new Color(0.18f, 0.5f, 0.78f, 1f),
                LaunchSavedGame);
            _continueButton.interactable = _saveManager.Exists(GameLaunchContext.DefaultSaveSlotName);

            UiElementFactory.CreateButton(_mainPanel.transform, "BtnLevelSelect", "CHON MAN CHOI (1 - 10)", new Color(0.28f, 0.42f, 0.7f, 1f), () => ShowOnlyPanel(_levelSelectPanel));
            UiElementFactory.CreateButton(_mainPanel.transform, "BtnHighScore", "BANG XEP HANG (HIGH SCORE)", new Color(0.68f, 0.5f, 0.18f, 1f), OpenHighScores);
            UiElementFactory.CreateButton(_mainPanel.transform, "BtnSettings", "CAI DAT (SETTINGS)", new Color(0.45f, 0.35f, 0.68f, 1f), OpenSettings);
            UiElementFactory.CreateButton(_mainPanel.transform, "BtnExit", "THOAT GAME", new Color(0.68f, 0.22f, 0.22f, 1f), QuitGame);

            _statusText = UiElementFactory.CreateText(_mainPanel.transform, "StatusText", string.Empty, 19f, TextAlignmentOptions.Center, new Color(1f, 0.8f, 0.45f, 1f), 32f);
        }

        private void BuildLevelSelectPanel(Transform parent)
        {
            _levelSelectPanel = UiElementFactory.CreateCenteredCard(parent, "LevelSelectPanel", new Color(0.09f, 0.13f, 0.2f, 0.97f), 920f, 680f);
            UiElementFactory.AddVerticalLayout(_levelSelectPanel, 18f, 28);

            UiElementFactory.CreateText(_levelSelectPanel.transform, "Title", "CHON MAN CHOI (LEVEL 01 - LEVEL 10)", 32f, TextAlignmentOptions.Center, Color.white, 46f);

            GameObject gridObj = new GameObject("LevelsGrid");
            gridObj.transform.SetParent(_levelSelectPanel.transform, false);
            GridLayoutGroup grid = gridObj.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(410f, 82f);
            grid.spacing = new Vector2(20f, 14f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.UpperCenter;

            LayoutElement gridLayout = gridObj.AddComponent<LayoutElement>();
            gridLayout.minHeight = 470f;
            gridLayout.preferredHeight = 470f;

            PopulateLevelButtons(gridObj.transform);

            UiElementFactory.CreateButton(_levelSelectPanel.transform, "BtnBack", "Quay lai Main Menu", new Color(0.55f, 0.25f, 0.25f, 1f), () => ShowOnlyPanel(_mainPanel), height: 50f);
        }

        private void BuildHighScorePanel(Transform parent)
        {
            _highScorePanel = UiElementFactory.CreateCenteredCard(parent, "HighScorePanel", new Color(0.09f, 0.13f, 0.2f, 0.97f), 760f, 640f);
            UiElementFactory.AddVerticalLayout(_highScorePanel, 16f, 28);

            UiElementFactory.CreateText(_highScorePanel.transform, "Title", "BANG XEP HANG DIEM CAO", 32f, TextAlignmentOptions.Center, new Color(1f, 0.85f, 0.35f, 1f), 46f);
            _highScoreListText = UiElementFactory.CreateText(_highScorePanel.transform, "ScoresText", "Chua co du lieu diem cao.", 22f, TextAlignmentOptions.TopLeft, Color.white, 440f);
            UiElementFactory.CreateButton(_highScorePanel.transform, "BtnBack", "Quay lai Main Menu", new Color(0.55f, 0.25f, 0.25f, 1f), () => ShowOnlyPanel(_mainPanel), height: 50f);
        }

        private void BuildSettingsPanel(Transform parent)
        {
            _settingsPanel = UiElementFactory.CreateCenteredCard(parent, "SettingsPanel", new Color(0.09f, 0.13f, 0.2f, 0.97f), 660f, 660f);
            UiElementFactory.AddVerticalLayout(_settingsPanel, 14f, 28);

            UiElementFactory.CreateText(_settingsPanel.transform, "Title", "CAI DAT HE THONG", 32f, TextAlignmentOptions.Center, Color.white, 46f);
            UiElementFactory.CreateLabeledSlider(_settingsPanel.transform, "BgmSlider", "Am luong Nhac nen", 0.5f, v => _audioManager?.SetBgmVolume(v));
            UiElementFactory.CreateLabeledSlider(_settingsPanel.transform, "SfxSlider", "Am luong Hieu ung", 0.8f, v => _audioManager?.SetSfxVolume(v));
            UiElementFactory.CreateLabeledToggle(_settingsPanel.transform, "MuteToggle", "Tat tieng (Mute)", false, m => _audioManager?.SetMuted(m));

            AddKeybindRow(_settingsPanel.transform, InputActionType.Interact, "Phim Tuong tac ATM");
            AddKeybindRow(_settingsPanel.transform, InputActionType.Hint, "Phim Goi y BFS");
            AddKeybindRow(_settingsPanel.transform, InputActionType.Pause, "Phim Tam dung");

            _rebindStatusText = UiElementFactory.CreateText(_settingsPanel.transform, "RebindStatus", "Bam vao nut phim de doi phim moi.", 19f, TextAlignmentOptions.Center, new Color(0.75f, 0.88f, 1f, 1f), 32f);
            UiElementFactory.CreateButton(_settingsPanel.transform, "BtnResetKeys", "Khoi phuc phim mac dinh", new Color(0.55f, 0.42f, 0.2f, 1f), ResetKeyBindings, height: 48f, fontSize: 20f);
            UiElementFactory.CreateButton(_settingsPanel.transform, "BtnBack", "Quay lai Main Menu", new Color(0.24f, 0.54f, 0.36f, 1f), CloseSettings, height: 50f);
        }

        private void PopulateLevelButtons(Transform gridParent)
        {
            try
            {
                IReadOnlyList<string> levelIds = _levelLoader.GetAvailableLevelIds();
                foreach (string levelId in levelIds)
                {
                    LevelDataDto dto = _levelLoader.LoadLevel(levelId);
                    string capturedId = dto.LevelId;
                    string caption = $"{dto.LevelId}: {dto.LevelName}\n({Mathf.RoundToInt(dto.TimeLimitSeconds)}s - {dto.Atms.Count} ATM)";
                    UiElementFactory.CreateButton(
                        gridParent,
                        $"Btn_{capturedId}",
                        caption,
                        new Color(0.16f, 0.34f, 0.52f, 1f),
                        () => LaunchLevel(capturedId),
                        height: 82f,
                        fontSize: 19f);
                }
            }
            catch (InvalidLevelDataException ex)
            {
                UiElementFactory.CreateText(gridParent, "ErrorText", $"Loi nap JSON man choi: {ex.Message}", 20f, TextAlignmentOptions.Center, Color.red, 80f);
            }
        }

        private void OpenHighScores()
        {
            ShowOnlyPanel(_highScorePanel);
            try
            {
                IReadOnlyList<HighScoreEntryDto> entries = _highScoreBoard.LoadAll();
                if (entries.Count == 0)
                {
                    _highScoreListText.text = "Chua co thanh tich nao. Hay hoan thanh 1 man choi va luu diem!";
                    return;
                }

                StringBuilder sb = new StringBuilder();
                int limit = Math.Min(entries.Count, 10);
                for (int i = 0; i < limit; i++)
                {
                    HighScoreEntryDto e = entries[i];
                    sb.AppendLine($"#{i + 1:00}  {e.PlayerName,-16}  |  {e.LevelId}  |  {e.Score} diem");
                }

                _highScoreListText.text = sb.ToString();
            }
            catch (SaveCorruptedException ex)
            {
                _highScoreListText.text = $"Loi doc highscore.json: {ex.Message}";
            }
        }

        private void OpenSettings()
        {
            ShowOnlyPanel(_settingsPanel);
            RefreshSettingsControls();
        }

        private void CloseSettings()
        {
            _listeningAction = null;
            ShowOnlyPanel(_mainPanel);
        }

        private void LaunchLevel(string levelId)
        {
            GameLaunchContext.PrepareNewLevel(levelId);
            SceneManager.LoadScene(GameLaunchContext.GameplaySceneName);
        }

        private void LaunchSavedGame()
        {
            if (!_saveManager.Exists(GameLaunchContext.DefaultSaveSlotName))
            {
                _statusText.text = "Chua co tep luu save_slot_1.json!";
                return;
            }

            GameLaunchContext.PrepareLoadFromSave(GameLaunchContext.DefaultSaveSlotName);
            SceneManager.LoadScene(GameLaunchContext.GameplaySceneName);
        }

        private void QuitGame()
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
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
            lblLayout.minWidth = 310f;
            lblLayout.preferredWidth = 310f;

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

            _keyLabels[action] = btn.GetComponentInChildren<TMP_Text>();
        }

        private void BeginKeyRebind(InputActionType action)
        {
            _listeningAction = action;
            _rebindStatusText.text = $"Hay bam 1 phim bat ky cho '{action}'...";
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
                    _inputAdapter?.RebindKey(targetAction, keyControl.keyCode.ToString());
                    RefreshSettingsControls();
                    _rebindStatusText.text = $"Da gan phim {keyControl.keyCode} cho '{targetAction}'.";
                    return;
                }
            }
        }

        private void ResetKeyBindings()
        {
            _listeningAction = null;
            _inputAdapter?.ResetDefaultBindings();
            RefreshSettingsControls();
            _rebindStatusText.text = "Da khoi phuc phim mac dinh.";
        }

        private void RefreshSettingsControls()
        {
            if (_audioManager != null)
            {
                Slider[] sliders = _settingsPanel.GetComponentsInChildren<Slider>(includeInactive: true);
                if (sliders.Length >= 2)
                {
                    sliders[0].SetValueWithoutNotify(_audioManager.BgmVolume);
                    sliders[1].SetValueWithoutNotify(_audioManager.SfxVolume);
                }

                Toggle muteToggle = _settingsPanel.GetComponentInChildren<Toggle>(includeInactive: true);
                if (muteToggle != null)
                {
                    muteToggle.SetIsOnWithoutNotify(_audioManager.IsMuted);
                }
            }

            if (_inputAdapter != null)
            {
                foreach (KeyValuePair<InputActionType, TMP_Text> pair in _keyLabels)
                {
                    pair.Value.text = _inputAdapter.GetBoundKeyName(pair.Key);
                }
            }
        }

        private void ShowOnlyPanel(GameObject activePanel)
        {
            _mainPanel.SetActive(activePanel == _mainPanel);
            _levelSelectPanel.SetActive(activePanel == _levelSelectPanel);
            _highScorePanel.SetActive(activePanel == _highScorePanel);
            _settingsPanel.SetActive(activePanel == _settingsPanel);
        }
    }
}