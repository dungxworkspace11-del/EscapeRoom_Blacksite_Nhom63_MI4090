using System;
using System.Collections.Generic;
using EscapeRoom.App.Audio;
using EscapeRoom.App.Bridge;
using EscapeRoom.App.Input;
using EscapeRoom.App.Views;
using EscapeRoom.Core.DTOs;
using EscapeRoom.Core.Enums;
using EscapeRoom.Data;
using EscapeRoom.Data.Exceptions;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;
using InputActionType = EscapeRoom.Core.Enums.InputActionType;

namespace EscapeRoom.App.UI
{
    /// <summary>
    /// Điều khiển Scene_MainMenu phong cách RPG Tactical + Retro CRT Intel Ledger (Ảnh 8):
    /// Hành lang 3D tối & Camera Sway bên phải; cột lệnh RPG + Tooltip ngữ cảnh bên trái;
    /// Chọn Phân khu kiểu Intel Ledger 2 cột + Cài đặt Console CRT có hoạt ảnh LeanTween.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Scene Services")]
        [SerializeField] private AudioManager _audioManager;
        [SerializeField] private UnityInputAdapter _inputAdapter;

        [Header("Fonts")]
        [SerializeField] private TMP_FontAsset _titleFont;
        [SerializeField] private TMP_FontAsset _bodyFont;
        [SerializeField] private TMP_FontAsset _monoFont;

        [Header("Portal Cutscene References")]
        [SerializeField] private DoorView _backdropDoor;
        [SerializeField] private Light _portalBurstLight;
        [SerializeField] private MenuPortalTransition _portalTransition;

        private JsonLevelLoader _levelLoader;
        private JsonSaveManager _saveManager;
        private SaveSlotRegistry _slotRegistry;
        private SaveSlotMenuModal _saveSlotModal;

        private CanvasGroup _uiCollapseGroup;
        private GameObject _mainPanel;
        private GameObject _levelSelectPanel;
        private GameObject _settingsPanel;

        private UiPanelAnimator _mainAnim;
        private UiPanelAnimator _levelAnim;
        private UiPanelAnimator _settingsAnim;

        private TMP_Text _spinePageLabel;
        private TMP_Text _tooltipTitleText;
        private TMP_Text _tooltipBodyText;
        private Image _signalDotImage;

        // Intel Ledger preview state for Level Select
        private readonly List<LevelDataDto> _cachedLevels = new List<LevelDataDto>();
        private readonly Dictionary<string, MenuButtonHoverFx> _levelCardFx = new Dictionary<string, MenuButtonHoverFx>(StringComparer.OrdinalIgnoreCase);
        private string _selectedPreviewLevelId = "LV01";
        private TMP_Text _previewHeaderText;
        private TMP_Text _previewLoreText;
        private TMP_Text _previewMetaText;
        private ScrollRect _previewLoreScroll;
        private Button _deploySelectedButton;

        private Button _continueButton;
        private TMP_Text _statusText;
        private TMP_Text _rebindStatusText;
        private Toggle _muteToggle;
        private Toggle _adminModeToggle;
        private readonly Dictionary<InputActionType, TMP_Text> _keyLabels = new Dictionary<InputActionType, TMP_Text>();
        private InputActionType? _listeningAction;

        private AudioManager ActiveAudio => _audioManager != null ? _audioManager : AudioManager.Instance;

        private void Awake()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (_audioManager == null)
            {
                _audioManager = AudioManager.Instance != null ? AudioManager.Instance : FindFirstObjectByType<AudioManager>();
            }

            if (_inputAdapter == null)
            {
                _inputAdapter = FindFirstObjectByType<UnityInputAdapter>();
            }

            if (_backdropDoor == null)
            {
                _backdropDoor = FindFirstObjectByType<DoorView>();
            }

            if (_portalTransition == null)
            {
                _portalTransition = GetComponent<MenuPortalTransition>();
                if (_portalTransition == null)
                {
                    _portalTransition = gameObject.AddComponent<MenuPortalTransition>();
                }
            }

            _levelLoader = new JsonLevelLoader(GameLaunchContext.LevelsDirectory, GameLaunchContext.ConfigFilePath);
            _saveManager = new JsonSaveManager(GameLaunchContext.SavesDirectory);
            _slotRegistry = new SaveSlotRegistry(GameLaunchContext.SavesDirectory);

            BuildMenuCanvas();
            if (LoadingScreenOverlay.Instance != null)
            {
                LoadingScreenOverlay.Instance.SetFonts(_titleFont, _bodyFont, _monoFont);
            }
            ShowOnlyPanel(_mainPanel, _mainAnim, "> TRẠM CHỈ HUY");
        }

        private void Update()
        {
            if (_listeningAction.HasValue)
            {
                PollKeyRebind();
            }
            else if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (_saveSlotModal != null && _saveSlotModal.IsOpen)
                {
                    return;
                }

                if (_settingsPanel != null && _settingsPanel.activeSelf)
                {
                    CloseSettings();
                }
                else if (_levelSelectPanel != null && _levelSelectPanel.activeSelf)
                {
                    if (ActiveAudio != null) ActiveAudio.PlayUiClick();
                    ShowOnlyPanel(_mainPanel, _mainAnim, "> TRẠM CHỈ HUY");
                }
            }

            if (_signalDotImage != null)
            {
                float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3.2f);
                Color c = UiElementFactory.EmeraldPhosphorColor;
                c.a = pulse;
                _signalDotImage.color = c;
            }
        }

        private void BuildMenuCanvas()
        {
            Canvas canvas = UiElementFactory.CreateOverlayCanvas("MainMenu_Canvas", sortingOrder: 10);
            canvas.transform.SetParent(transform, false);

            GameObject collapseRoot = new GameObject("MenuCollapseRoot");
            collapseRoot.transform.SetParent(canvas.transform, false);
            RectTransform rootRect = collapseRoot.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;
            _uiCollapseGroup = collapseRoot.AddComponent<CanvasGroup>();

            BuildGradientScrim(collapseRoot.transform);
            BuildVerticalSpine(collapseRoot.transform);
            BuildMainPanel(collapseRoot.transform);
            BuildLevelSelectPanel(collapseRoot.transform);
            BuildSettingsPanel(collapseRoot.transform);
            BuildSaveSlotModal(collapseRoot.transform);
        }

        private void BuildSaveSlotModal(Transform parent)
        {
            _saveSlotModal = GetComponentInChildren<SaveSlotMenuModal>(includeInactive: true);
            if (_saveSlotModal == null)
            {
                _saveSlotModal = gameObject.AddComponent<SaveSlotMenuModal>();
            }

            _saveSlotModal.SetFonts(_titleFont, _bodyFont, _monoFont);
            _saveSlotModal.BuildIntoParent(parent);
            _saveSlotModal.OnLoadRequested += LaunchSavedSlot;
            _saveSlotModal.OnDeleteRequested += slotId =>
            {
                _slotRegistry.DeleteSlot(slotId);
                _saveSlotModal.RefreshList();
                _saveSlotModal.ShowStatusMessage($"Đã xóa bản lưu '{slotId}'.", isError: false);
                RefreshContinueButtonState();
            };
        }

        private void BuildGradientScrim(Transform parent)
        {
            GameObject scrim = UiElementFactory.CreatePanel(
                parent,
                "LeftReadabilityScrim",
                new Color(0.02f, 0.022f, 0.03f, 0.78f),
                new Vector2(0f, 0f),
                new Vector2(0.58f, 1f),
                Vector2.zero,
                Vector2.zero);

            Image scrimImg = scrim.GetComponent<Image>();
            if (scrimImg != null)
            {
                scrimImg.sprite = UiElementFactory.CreateHorizontalGradientSprite();
                scrimImg.type = Image.Type.Simple;
                scrimImg.raycastTarget = false;
            }
        }

        private void BuildVerticalSpine(Transform parent)
        {
            GameObject spine = UiElementFactory.CreatePanel(
                parent,
                "VerticalSpineRail",
                Color.white,
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(30f, 0f),
                new Vector2(88f, 0f));
            Image spineImg = spine.GetComponent<Image>();
            spineImg.sprite = UiThemeSprites.CrtTerminalFrame;
            spineImg.type = Image.Type.Sliced;

            GameObject hazard = UiElementFactory.CreatePanel(
                spine.transform,
                "SpineHazardEdge",
                Color.white,
                new Vector2(1f, 0f),
                new Vector2(1f, 1f),
                new Vector2(-4f, 0f),
                Vector2.zero);
            Image hazImg = hazard.GetComponent<Image>();
            hazImg.sprite = UiThemeSprites.HazardStripe;
            hazImg.type = Image.Type.Tiled;
            hazImg.raycastTarget = false;

            GameObject brandObj = new GameObject("VerticalBrand");
            brandObj.transform.SetParent(spine.transform, false);
            RectTransform brandRect = brandObj.AddComponent<RectTransform>();
            brandRect.anchorMin = new Vector2(0.5f, 1f);
            brandRect.anchorMax = new Vector2(0.5f, 1f);
            brandRect.pivot = new Vector2(0.5f, 0.5f);
            brandRect.sizeDelta = new Vector2(340f, 44f);
            brandRect.anchoredPosition = new Vector2(-1f, -210f);
            brandRect.localRotation = Quaternion.Euler(0f, 0f, 90f);

            TextMeshProUGUI brandTmp = brandObj.AddComponent<TextMeshProUGUI>();
            brandTmp.text = "BLACKSITE-09";
            brandTmp.fontSize = 21f;
            brandTmp.fontStyle = FontStyles.Bold;
            brandTmp.characterSpacing = 5f;
            brandTmp.alignment = TextAlignmentOptions.Center;
            brandTmp.color = UiElementFactory.PhosphorAmberColor;
            brandTmp.raycastTarget = false;
            if (_titleFont != null) brandTmp.font = _titleFont;

            GameObject pageObj = new GameObject("VerticalPageChevron");
            pageObj.transform.SetParent(spine.transform, false);
            RectTransform pageRect = pageObj.AddComponent<RectTransform>();
            pageRect.anchorMin = new Vector2(0.5f, 0f);
            pageRect.anchorMax = new Vector2(0.5f, 0f);
            pageRect.pivot = new Vector2(0.5f, 0.5f);
            pageRect.sizeDelta = new Vector2(300f, 36f);
            pageRect.anchoredPosition = new Vector2(-1f, 190f);
            pageRect.localRotation = Quaternion.Euler(0f, 0f, 90f);

            TextMeshProUGUI pageTmp = pageObj.AddComponent<TextMeshProUGUI>();
            pageTmp.text = "> TRẠM CHỈ HUY";
            pageTmp.fontSize = 14f;
            pageTmp.fontStyle = FontStyles.Bold;
            pageTmp.alignment = TextAlignmentOptions.Center;
            pageTmp.color = UiElementFactory.BoneCreamColor;
            pageTmp.raycastTarget = false;
            if (_monoFont != null) pageTmp.font = _monoFont;

            _spinePageLabel = pageTmp;
        }

        private void BuildMainPanel(Transform parent)
        {
            _mainPanel = new GameObject("MainSpineMenu");
            _mainPanel.transform.SetParent(parent, false);
            RectTransform rect = _mainPanel.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(490f, 710f);
            rect.anchoredPosition = new Vector2(118f, 0f);

            _mainAnim = _mainPanel.AddComponent<UiPanelAnimator>();
            _mainAnim.Configure(UiPanelAnimator.TransitionStyle.CrtPowerOn, rect, _mainPanel.transform);

            UiElementFactory.AddVerticalLayout(_mainPanel, 8f, 8);

            // Mini CRT Telemetry Header Badge (Ảnh 8)
            GameObject headerBox = UiElementFactory.CreateCrtInsetBox(_mainPanel.transform, "SignalStatusInset", 72f);
            HorizontalLayoutGroup hBar = headerBox.AddComponent<HorizontalLayoutGroup>();
            hBar.padding = new RectOffset(14, 14, 10, 10);
            hBar.spacing = 12f;
            hBar.childAlignment = TextAnchor.MiddleLeft;
            hBar.childControlWidth = true;
            hBar.childControlHeight = true;
            hBar.childForceExpandWidth = false;

            GameObject dotGo = new GameObject("LiveSignalDot");
            dotGo.transform.SetParent(headerBox.transform, false);
            _signalDotImage = dotGo.AddComponent<Image>();
            _signalDotImage.color = UiElementFactory.EmeraldPhosphorColor;
            LayoutElement dotLayout = dotGo.AddComponent<LayoutElement>();
            dotLayout.minWidth = 10f;
            dotLayout.minHeight = 10f;
            dotLayout.preferredWidth = 10f;
            dotLayout.preferredHeight = 10f;

            GameObject hdrCol = new GameObject("HeaderLabels");
            hdrCol.transform.SetParent(headerBox.transform, false);
            VerticalLayoutGroup hdrV = hdrCol.AddComponent<VerticalLayoutGroup>();
            hdrV.spacing = 2f;
            hdrV.childControlWidth = true;
            hdrV.childControlHeight = true;

            TMP_Text tag = UiElementFactory.CreateText(
                hdrCol.transform,
                "ProtocolTag",
                "MNEMOS // ĐỐI TƯỢNG 07 — BỘ ĐÀM K.A.I KẾT NỐI",
                13f,
                TextAlignmentOptions.MidlineLeft,
                UiElementFactory.PhosphorAmberColor,
                20f,
                _monoFont);
            tag.fontStyle = FontStyles.Bold;

            TMP_Text subHeader = UiElementFactory.CreateText(
                hdrCol.transform,
                "FacilityLine",
                "Hồ sơ phong tỏa: 10 Phân khu  |  Trạng thái: Sẵn sàng đột nhập",
                14f,
                TextAlignmentOptions.MidlineLeft,
                UiElementFactory.MutedSlateColor,
                22f,
                _bodyFont);

            TMP_Text title = UiElementFactory.CreateText(
                _mainPanel.transform,
                "GameTitle",
                "BLACKSITE-09",
                52f,
                TextAlignmentOptions.MidlineLeft,
                UiElementFactory.BoneCreamColor,
                60f,
                _titleFont);
            title.fontStyle = FontStyles.Bold;

            UiElementFactory.CreateText(
                _mainPanel.transform,
                "SubTitle",
                "Chiến dịch Thoát hiểm Phân khu 01 -> 10",
                17f,
                TextAlignmentOptions.MidlineLeft,
                UiElementFactory.PhosphorAmberColor,
                26f,
                _bodyFont);

            GameObject spacer = new GameObject("HeaderSpacer");
            spacer.transform.SetParent(_mainPanel.transform, false);
            LayoutElement spLayout = spacer.AddComponent<LayoutElement>();
            spLayout.minHeight = 8f;
            spLayout.preferredHeight = 8f;

            // RPG Command Buttons with live context tooltip descriptions
            UiElementFactory.CreateRpgButton(
                _mainPanel.transform,
                "BtnPlay",
                "KHỞI CHẠY CHIẾN DỊCH",
                LaunchCampaign,
                _titleFont,
                height: 46f,
                fontSize: 19f,
                onHoverEnter: () => SetTooltip("CHIẾN DỊCH PHÂN KHU A1 -> LÕI MNEMOS", "Bắt đầu từ Phòng Buồng Giam 09 cùng sự dẫn đường trực tiếp của trợ lý K.A.I."));

            _continueButton = UiElementFactory.CreateRpgButton(
                _mainPanel.transform,
                "BtnContinue",
                "CHƠI TIẾP",
                LaunchMostRecentSavedGame,
                _titleFont,
                height: 46f,
                fontSize: 19f,
                onHoverEnter: () => SetTooltip("TIẾP TỤC HỒ SƠ GẦN NHẤT", "Tải ngay bản lưu hợp lệ mới nhất (tự động lưu hoặc bản lưu tùy chỉnh)."));

            RefreshContinueButtonState();

            UiElementFactory.CreateRpgButton(
                _mainPanel.transform,
                "BtnSaveSlots",
                "QUẢN LÝ FILE LƯU",
                OpenSaveSlotMenu,
                _titleFont,
                height: 46f,
                fontSize: 19f,
                onHoverEnter: () => SetTooltip("QUẢN LÝ HỒ SƠ LƯU", "Xem toàn bộ tệp lưu tùy chỉnh & autosave, chọn tải hoặc xóa bản lưu cũ."));

            UiElementFactory.CreateRpgButton(
                _mainPanel.transform,
                "BtnLevelSelect",
                "HỒ SƠ PHÂN KHU (01 - 10)",
                () =>
                {
                    if (ActiveAudio != null) ActiveAudio.PlayUiClick();
                    ShowOnlyPanel(_levelSelectPanel, _levelAnim, "> INTEL LEDGER");
                },
                _titleFont,
                height: 46f,
                fontSize: 19f,
                onHoverEnter: () => SetTooltip("BẢNG INTEL PHÂN KHU", "Xem trước hồ sơ từng phân khu, thời gian giới hạn và triển khai trực tiếp."));

            UiElementFactory.CreateRpgButton(
                _mainPanel.transform,
                "BtnSettings",
                "CẤU HÌNH HỆ THỐNG",
                OpenSettings,
                _titleFont,
                height: 46f,
                fontSize: 19f,
                onHoverEnter: () => SetTooltip("BẢNG ĐIỀU KHIỂN ÂM THANH & PHÍM", "Điều chỉnh âm lượng bộ đàm, nhạc nền và gán lại các phím tương tác."));

            UiElementFactory.CreateRpgButton(
                _mainPanel.transform,
                "BtnExit",
                "NGẮT KẾT NỐI",
                QuitGame,
                _titleFont,
                height: 46f,
                fontSize: 19f,
                onHoverEnter: () => SetTooltip("THOÁT CHƯƠNG TRÌNH", "Đóng trạm điều khiển BLACKSITE-09 và trở về màn hình desktop."));

            // Contextual RPG Tooltip Inset Box
            GameObject tooltipBox = UiElementFactory.CreateCrtInsetBox(_mainPanel.transform, "CommandTooltipInset", 92f);
            UiElementFactory.AddVerticalLayout(tooltipBox, 4f, 12);

            _tooltipTitleText = UiElementFactory.CreateText(
                tooltipBox.transform,
                "TooltipTitle",
                "CHIẾN DỊCH PHÂN KHU A1 -> LÕI MNEMOS",
                14f,
                TextAlignmentOptions.MidlineLeft,
                UiElementFactory.PhosphorAmberColor,
                20f,
                _monoFont);
            _tooltipTitleText.fontStyle = FontStyles.Bold;

            _tooltipBodyText = UiElementFactory.CreateText(
                tooltipBox.transform,
                "TooltipBody",
                "Bắt đầu từ Phòng Buồng Giam 09 cùng sự dẫn đường trực tiếp của trợ lý K.A.I.",
                15f,
                TextAlignmentOptions.TopLeft,
                UiElementFactory.BoneCreamColor,
                42f,
                _bodyFont);

            _statusText = UiElementFactory.CreateText(
                _mainPanel.transform,
                "StatusText",
                string.Empty,
                16f,
                TextAlignmentOptions.MidlineLeft,
                UiElementFactory.HazardCrimsonColor,
                24f,
                _bodyFont);
        }

        private void SetTooltip(string heading, string description)
        {
            if (_tooltipTitleText != null) _tooltipTitleText.text = heading;
            if (_tooltipBodyText != null) _tooltipBodyText.text = description;
        }

        private void BuildLevelSelectPanel(Transform parent)
        {
            (GameObject win, Transform body, UiPanelAnimator anim) = UiElementFactory.CreateCrtWindow(
                parent,
                "LevelSelectPanel",
                "INTEL LEDGER // CHỌN PHÂN KHU (LV01 - LV10)",
                1040f,
                670f,
                () =>
                {
                    if (ActiveAudio != null) ActiveAudio.PlayUiClick();
                    ShowOnlyPanel(_mainPanel, _mainAnim, "> TRẠM CHỈ HUY");
                },
                _titleFont);

            win.GetComponent<RectTransform>().anchoredPosition = new Vector2(46f, 0f);
            _levelSelectPanel = win;
            _levelAnim = anim;

            HorizontalLayoutGroup split = body.gameObject.AddComponent<HorizontalLayoutGroup>();
            split.spacing = 16f;
            split.childControlWidth = true;
            split.childControlHeight = true;
            split.childForceExpandWidth = false;
            split.childForceExpandHeight = true;

            // Left column: 10 sector buttons inside recessed CRT screen
            GameObject leftListBox = UiElementFactory.CreateCrtInsetBox(body, "SectorListInset");
            LayoutElement leftLayout = leftListBox.AddComponent<LayoutElement>();
            leftLayout.minWidth = 530f;
            leftLayout.preferredWidth = 540f;

            VerticalLayoutGroup leftV = leftListBox.AddComponent<VerticalLayoutGroup>();
            leftV.spacing = 6f;
            leftV.padding = new RectOffset(10, 10, 10, 10);
            leftV.childControlWidth = true;
            leftV.childControlHeight = true;
            leftV.childForceExpandWidth = true;
            leftV.childForceExpandHeight = false;

            PopulateLevelButtons(leftListBox.transform);

            // Right column: Intel Preview + Deploy button (Ảnh 8 Ledger layout)
            GameObject rightCol = new GameObject("IntelPreviewColumn");
            rightCol.transform.SetParent(body, false);
            LayoutElement rightLayout = rightCol.AddComponent<LayoutElement>();
            rightLayout.flexibleWidth = 1f;

            VerticalLayoutGroup rightV = rightCol.AddComponent<VerticalLayoutGroup>();
            rightV.spacing = 12f;
            rightV.childControlWidth = true;
            rightV.childControlHeight = true;
            rightV.childForceExpandWidth = true;
            rightV.childForceExpandHeight = false;

            GameObject previewBox = UiElementFactory.CreateCrtInsetBox(rightCol.transform, "SectorIntelPreviewBox", 480f);
            LayoutElement previewLayout = previewBox.GetComponent<LayoutElement>();
            previewLayout.flexibleHeight = 1f;
            UiElementFactory.AddVerticalLayout(previewBox, 10f, 18);

            UiElementFactory.CreateText(previewBox.transform, "Badge", "HỒ SƠ PHÂN TÍCH PHÂN KHU", 14f, TextAlignmentOptions.MidlineLeft, UiElementFactory.MutedSlateColor, 22f, _monoFont);
            _previewHeaderText = UiElementFactory.CreateText(previewBox.transform, "Header", "LV01", 24f, TextAlignmentOptions.TopLeft, UiElementFactory.PhosphorAmberColor, 60f, _titleFont);
            _previewHeaderText.fontStyle = FontStyles.Bold;

            _previewMetaText = UiElementFactory.CreateText(previewBox.transform, "Meta", string.Empty, 16f, TextAlignmentOptions.MidlineLeft, UiElementFactory.EmeraldPhosphorColor, 38f, _monoFont);

            // Scrollable Cyber-Cyan Intel Briefing box (Note paper reserved strictly for Journal [J])
            GameObject loreBox = UiElementFactory.CreateCrtInsetBox(previewBox.transform, "BriefingScrollInset");
            LayoutElement loreBoxLayout = loreBox.AddComponent<LayoutElement>();
            loreBoxLayout.minHeight = 250f;
            loreBoxLayout.preferredHeight = 260f;
            loreBoxLayout.flexibleHeight = 1f;

            ScrollRect loreScroll = loreBox.AddComponent<ScrollRect>();
            loreScroll.horizontal = false;
            loreScroll.vertical = true;
            loreScroll.movementType = ScrollRect.MovementType.Clamped;
            loreScroll.scrollSensitivity = 32f;
            _previewLoreScroll = loreScroll;

            GameObject loreViewport = new GameObject("Viewport");
            loreViewport.transform.SetParent(loreBox.transform, false);
            RectTransform loreVpRect = loreViewport.AddComponent<RectTransform>();
            loreVpRect.anchorMin = Vector2.zero;
            loreVpRect.anchorMax = Vector2.one;
            loreVpRect.offsetMin = new Vector2(14f, 12f);
            loreVpRect.offsetMax = new Vector2(-14f, -12f);
            loreViewport.AddComponent<RectMask2D>();
            loreScroll.viewport = loreVpRect;

            GameObject loreContent = new GameObject("Content");
            loreContent.transform.SetParent(loreViewport.transform, false);
            RectTransform loreContentRect = loreContent.AddComponent<RectTransform>();
            loreContentRect.anchorMin = new Vector2(0f, 1f);
            loreContentRect.anchorMax = new Vector2(1f, 1f);
            loreContentRect.pivot = new Vector2(0.5f, 1f);
            loreContentRect.anchoredPosition = Vector2.zero;
            loreContentRect.sizeDelta = new Vector2(0f, 200f);

            VerticalLayoutGroup loreContentV = loreContent.AddComponent<VerticalLayoutGroup>();
            loreContentV.padding = new RectOffset(4, 4, 2, 6);
            loreContentV.childControlWidth = true;
            loreContentV.childControlHeight = true;
            loreContentV.childForceExpandWidth = true;
            loreContentV.childForceExpandHeight = false;

            ContentSizeFitter loreFitter = loreContent.AddComponent<ContentSizeFitter>();
            loreFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            loreFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            loreScroll.content = loreContentRect;

            _previewLoreText = UiElementFactory.CreateAutoHeightText(loreContent.transform, "LoreBody", string.Empty, 17f, TextAlignmentOptions.TopLeft, UiElementFactory.BoneCreamColor, _bodyFont);

            _deploySelectedButton = UiElementFactory.CreateRpgButton(
                rightCol.transform,
                "BtnDeploySector",
                "TRIỂN KHAI VÀO PHÂN KHU NÀY",
                () => LaunchLevel(_selectedPreviewLevelId),
                _titleFont,
                height: 54f,
                fontSize: 19f,
                hoverTint: new Color(1.25f, 1.08f, 0.80f, 1f));

            SelectSectorForPreview("LV01");
        }

        private void BuildSettingsPanel(Transform parent)
        {
            (GameObject win, Transform body, UiPanelAnimator anim) = UiElementFactory.CreateCrtWindow(
                parent,
                "SettingsPanel",
                "CẤU HÌNH HỆ THỐNG // CONSOLE",
                760f,
                692f,
                CloseSettings,
                _titleFont);

            win.GetComponent<RectTransform>().anchoredPosition = new Vector2(46f, 0f);
            _settingsPanel = win;
            _settingsAnim = anim;

            VerticalLayoutGroup mainV = body.gameObject.AddComponent<VerticalLayoutGroup>();
            mainV.spacing = 10f;
            mainV.childControlWidth = true;
            mainV.childControlHeight = true;
            mainV.childForceExpandWidth = true;
            mainV.childForceExpandHeight = false;

            // Section 1: Audio CRT Inset
            GameObject audioBox = UiElementFactory.CreateCrtInsetBox(body, "AudioConsoleInset", 216f);
            UiElementFactory.AddVerticalLayout(audioBox, 8f, 16);
            UiElementFactory.CreateText(audioBox.transform, "SecAudio", "> ÂM THANH & BỘ ĐÀM", 15f, TextAlignmentOptions.MidlineLeft, UiElementFactory.PhosphorAmberColor, 24f, _monoFont);
            UiElementFactory.CreateLabeledSlider(audioBox.transform, "BgmSlider", "Âm lượng Nhạc nền", 0.5f, v =>
            {
                if (ActiveAudio != null) ActiveAudio.SetBgmVolume(v);
            }, _bodyFont);
            UiElementFactory.CreateLabeledSlider(audioBox.transform, "SfxSlider", "Âm lượng Hiệu ứng", 0.8f, v =>
            {
                if (ActiveAudio != null) ActiveAudio.SetSfxVolume(v);
            }, _bodyFont);
            _muteToggle = UiElementFactory.CreateLabeledToggle(audioBox.transform, "MuteToggle", "Tắt toàn bộ tiếng (Mute)", false, m =>
            {
                if (ActiveAudio != null) ActiveAudio.SetMuted(m);
            }, _bodyFont);

            // Section 2: Keybind CRT Inset
            GameObject keysBox = UiElementFactory.CreateCrtInsetBox(body, "KeysConsoleInset", 244f);
            UiElementFactory.AddVerticalLayout(keysBox, 8f, 16);
            UiElementFactory.CreateText(keysBox.transform, "SecKeys", "> PHÍM ĐIỀU KHIỂN", 15f, TextAlignmentOptions.MidlineLeft, UiElementFactory.PhosphorAmberColor, 24f, _monoFont);
            AddKeybindRow(keysBox.transform, InputActionType.Interact, "Tương tác Khóa / Hồ sơ");
            AddKeybindRow(keysBox.transform, InputActionType.Hint, "Hỏi gợi ý Trợ lý K.A.I");
            AddKeybindRow(keysBox.transform, InputActionType.Pause, "Mở bảng Tạm dừng");
            _rebindStatusText = UiElementFactory.CreateText(keysBox.transform, "RebindStatus", "Bấm vào ô phím bên phải để gán lại phím mới.", 15f, TextAlignmentOptions.MidlineLeft, UiElementFactory.EmeraldPhosphorColor, 24f, _bodyFont);

            // Section 3: Admin Mode Toggle
            GameObject adminBox = UiElementFactory.CreateCrtInsetBox(body, "AdminToggleInset", 60f);
            UiElementFactory.AddVerticalLayout(adminBox, 4f, 8);
            _adminModeToggle = UiElementFactory.CreateLabeledToggle(
                adminBox.transform,
                "AdminModeToggle",
                "Bật phím tắt Chế độ Admin [F1]",
                AdminModeService.IsAdminEnabled,
                enabled => AdminModeService.IsAdminEnabled = enabled,
                _bodyFont);

            // Bottom action strip
            GameObject footerRow = new GameObject("SettingsFooter");
            footerRow.transform.SetParent(body, false);
            HorizontalLayoutGroup footerH = footerRow.AddComponent<HorizontalLayoutGroup>();
            footerH.spacing = 12f;
            footerH.childControlWidth = true;
            footerH.childControlHeight = true;
            footerH.childForceExpandWidth = true;

            LayoutElement footerLayout = footerRow.AddComponent<LayoutElement>();
            footerLayout.minHeight = 48f;
            footerLayout.preferredHeight = 48f;

            UiElementFactory.CreateButton(footerRow.transform, "BtnResetKeys", "Khôi phục mặc định", Color.white, ResetKeyBindings, height: 48f, fontSize: 18f, font: _bodyFont);
            UiElementFactory.CreateButton(footerRow.transform, "BtnBack", "Đóng & Lưu", Color.white, CloseSettings, height: 48f, fontSize: 18f, font: _bodyFont);
        }

        private void PopulateLevelButtons(Transform listParent)
        {
            _cachedLevels.Clear();
            _levelCardFx.Clear();

            try
            {
                IReadOnlyList<string> levelIds = _levelLoader.GetAvailableLevelIds();
                foreach (string levelId in levelIds)
                {
                    LevelDataDto dto = _levelLoader.LoadLevel(levelId);
                    _cachedLevels.Add(dto);
                    string capturedId = dto.LevelId;
                    string caption = $"{dto.LevelId} — {dto.LevelName}";

                    Button btn = UiElementFactory.CreateRpgButton(
                        listParent,
                        $"Btn_{capturedId}",
                        caption,
                        () => OnSectorRowClicked(capturedId),
                        _bodyFont,
                        height: 46f,
                        fontSize: 16f,
                        onHoverEnter: () => SelectSectorForPreview(capturedId));

                    MenuButtonHoverFx fx = btn.GetComponent<MenuButtonHoverFx>();
                    if (fx != null)
                    {
                        _levelCardFx[capturedId] = fx;
                    }
                }
            }
            catch (InvalidLevelDataException ex)
            {
                UiElementFactory.CreateText(listParent, "ErrorText", $"Lỗi nạp JSON màn chơi: {ex.Message}", 18f, TextAlignmentOptions.Center, Color.red, 60f, _bodyFont);
            }
        }

        private void OnSectorRowClicked(string levelId)
        {
            if (ActiveAudio != null) ActiveAudio.PlayUiClick();
            if (string.Equals(_selectedPreviewLevelId, levelId, StringComparison.OrdinalIgnoreCase))
            {
                LaunchLevel(levelId);
                return;
            }

            SelectSectorForPreview(levelId);
        }

        private void SelectSectorForPreview(string levelId)
        {
            _selectedPreviewLevelId = levelId;
            foreach (KeyValuePair<string, MenuButtonHoverFx> pair in _levelCardFx)
            {
                if (pair.Value != null)
                {
                    pair.Value.SetSelected(string.Equals(pair.Key, levelId, StringComparison.OrdinalIgnoreCase));
                }
            }

            LevelDataDto dto = null;
            for (int i = 0; i < _cachedLevels.Count; i++)
            {
                if (string.Equals(_cachedLevels[i].LevelId, levelId, StringComparison.OrdinalIgnoreCase))
                {
                    dto = _cachedLevels[i];
                    break;
                }
            }

            if (dto == null)
            {
                return;
            }

            LevelLoreEntry lore = LevelLoreReader.ReadForLevel(GameLaunchContext.LevelsDirectory, dto);
            int lockCount = dto.Atms != null ? dto.Atms.Count : 0;
            int hazardCount = (dto.Lasers != null ? dto.Lasers.Count : 0) + (dto.Drones != null ? dto.Drones.Count : 0);

            if (_previewHeaderText != null)
            {
                _previewHeaderText.text = $"{dto.LevelId} // {dto.LevelName}";
            }

            if (_previewMetaText != null)
            {
                _previewMetaText.text = $"Thời gian: {Mathf.RoundToInt(dto.TimeLimitSeconds)}s  |  {lockCount} Khóa  |  {hazardCount} Bẫy";
            }

            if (_previewLoreText != null)
            {
                string titleLine = string.IsNullOrWhiteSpace(lore.LoreTitle) ? string.Empty : $"<b>{lore.LoreTitle}</b>\n\n";
                _previewLoreText.text = $"{titleLine}{lore.LoreText}";
            }

            if (_previewLoreScroll != null)
            {
                _previewLoreScroll.verticalNormalizedPosition = 1f;
            }
        }

        private void OpenSettings()
        {
            if (ActiveAudio != null) ActiveAudio.PlayUiClick();
            ShowOnlyPanel(_settingsPanel, _settingsAnim, "> CẤU HÌNH");
            RefreshSettingsControls();
        }

        private void CloseSettings()
        {
            if (ActiveAudio != null) ActiveAudio.PlayUiClick();
            _listeningAction = null;
            ShowOnlyPanel(_mainPanel, _mainAnim, "> TRẠM CHỈ HUY");
        }

        private void LaunchCampaign()
        {
            GameLaunchContext.PrepareCampaign("LV01");
            LoadingInfo info = BuildLoadingInfo("LV01", saveSummary: string.Empty);
            StartPortalTransition(LoadIntent.SessionStart, info);
        }

        private void LaunchLevel(string levelId)
        {
            GameLaunchContext.PrepareNewLevel(levelId, isCampaignMode: false);
            LoadingInfo info = BuildLoadingInfo(levelId, saveSummary: string.Empty);
            StartPortalTransition(LoadIntent.SessionStart, info);
        }

        private void RefreshContinueButtonState()
        {
            if (_continueButton == null)
            {
                return;
            }

            bool hasSave = _slotRegistry != null && _slotRegistry.GetMostRecentValidSlot() != null;
            _continueButton.interactable = hasSave;

            Transform lblTr = _continueButton.transform.Find("Label");
            if (lblTr != null)
            {
                TMP_Text t = lblTr.GetComponent<TMP_Text>();
                if (t != null)
                {
                    t.color = hasSave
                        ? UiElementFactory.BoneCreamColor
                        : new Color(0.55f, 0.56f, 0.58f, 0.48f);
                }
            }
        }

        private void OpenSaveSlotMenu()
        {
            if (ActiveAudio != null) ActiveAudio.PlayUiClick();
            if (_saveSlotModal != null)
            {
                _saveSlotModal.Open(SaveSlotMenuMode.LoadOnly);
            }
        }

        private void LaunchMostRecentSavedGame()
        {
            SaveSlotEntry latest = _slotRegistry != null ? _slotRegistry.GetMostRecentValidSlot() : null;
            if (latest == null)
            {
                if (_statusText != null) _statusText.text = "Chưa có tệp lưu hợp lệ nào!";
                RefreshContinueButtonState();
                return;
            }

            LaunchSavedSlot(latest.SlotId);
        }

        private void LaunchSavedSlot(string slotId)
        {
            if (string.IsNullOrWhiteSpace(slotId) || !_saveManager.Exists(slotId))
            {
                if (_statusText != null) _statusText.text = $"Không tìm thấy tệp lưu '{slotId}'!";
                return;
            }

            try
            {
                GameSaveDto preview = _saveManager.Load(slotId);
                if (_saveSlotModal != null && _saveSlotModal.IsOpen)
                {
                    _saveSlotModal.Close();
                }

                GameLaunchContext.PrepareLoadFromSave(slotId);
                string saveSummary = $"Khôi phục bản lưu {preview.LevelId}  |  Còn {Mathf.CeilToInt(preview.RemainingTime)}s";
                LoadingInfo info = BuildLoadingInfo(preview.LevelId, saveSummary);
                StartPortalTransition(LoadIntent.SaveRestore, info);
            }
            catch (SaveCorruptedException ex)
            {
                if (_statusText != null) _statusText.text = $"Lỗi tệp lưu: {ex.Message}";
                if (_saveSlotModal != null && _saveSlotModal.IsOpen)
                {
                    _saveSlotModal.ShowStatusMessage($"Tệp lưu bị hỏng: {ex.Message}", isError: true);
                }
            }
        }

        private void StartPortalTransition(LoadIntent intent, LoadingInfo info)
        {
            LoadingScreenOverlay.EnsureInstance().SetFonts(_titleFont, _bodyFont, _monoFont);

            if (_portalTransition != null)
            {
                _portalTransition.PlaySequenceAndLoad(
                    _uiCollapseGroup,
                    _backdropDoor,
                    _portalBurstLight,
                    GameLaunchContext.GameplaySceneName,
                    intent,
                    info);
            }
            else
            {
                SceneTransitionService.EnsureInstance().LoadSceneWithOverlay(
                    GameLaunchContext.GameplaySceneName,
                    intent,
                    info);
            }
        }

        private LoadingInfo BuildLoadingInfo(string levelId, string saveSummary)
        {
            LoadingInfo info = new LoadingInfo
            {
                LevelId = levelId,
                ChapterTitle = levelId,
                SaveSummary = saveSummary ?? string.Empty
            };

            try
            {
                LevelDataDto dto = _levelLoader.LoadLevel(levelId);
                LevelLoreEntry lore = LevelLoreReader.ReadForLevel(GameLaunchContext.LevelsDirectory, dto);
                int lockCount = dto.Atms != null ? dto.Atms.Count : 0;
                int hazardCount = (dto.Lasers != null ? dto.Lasers.Count : 0) + (dto.Drones != null ? dto.Drones.Count : 0);

                info.ChapterTitle = $"{dto.LevelId}: {dto.LevelName}";
                info.LoreTitle = lore.LoreTitle;
                info.LoreText = lore.LoreText;
                info.MetaSummary = $"Giới hạn: {Mathf.RoundToInt(dto.TimeLimitSeconds)}s  |  {lockCount} Khóa an ninh  |  {hazardCount} Bẫy/Drone";
            }
            catch (InvalidLevelDataException ex)
            {
                Debug.LogWarning($"[MainMenuController] Khong doc duoc metadata LoadingInfo '{levelId}': {ex.Message}");
            }

            return info;
        }

        private void QuitGame()
        {
            if (ActiveAudio != null) ActiveAudio.PlayUiClick();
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
            hLayout.spacing = 14f;
            hLayout.childAlignment = TextAnchor.MiddleLeft;
            hLayout.childControlWidth = true;
            hLayout.childControlHeight = true;
            hLayout.childForceExpandWidth = false;
            hLayout.childForceExpandHeight = false;

            LayoutElement rowLayout = row.AddComponent<LayoutElement>();
            rowLayout.minHeight = 42f;
            rowLayout.preferredHeight = 42f;

            TMP_Text lbl = UiElementFactory.CreateText(row.transform, "Label", caption, 17f, TextAlignmentOptions.MidlineLeft, UiElementFactory.BoneCreamColor, 36f, _bodyFont);
            LayoutElement lblLayout = lbl.GetComponent<LayoutElement>();
            lblLayout.minWidth = 340f;
            lblLayout.preferredWidth = 340f;

            Button btn = UiElementFactory.CreateButton(
                row.transform,
                $"BtnBind_{action}",
                action.ToString(),
                Color.white,
                () => BeginKeyRebind(action),
                height: 38f,
                fontSize: 16f,
                font: _monoFont);

            LayoutElement btnLayout = btn.GetComponent<LayoutElement>();
            btnLayout.minWidth = 200f;
            btnLayout.preferredWidth = 200f;

            _keyLabels[action] = btn.GetComponentInChildren<TMP_Text>();
        }

        private void BeginKeyRebind(InputActionType action)
        {
            if (ActiveAudio != null) ActiveAudio.PlayUiClick();
            _listeningAction = action;
            if (_rebindStatusText != null) _rebindStatusText.text = $"Hãy bấm 1 phím bất kỳ cho '{action}'...";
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
                    if (_inputAdapter != null)
                    {
                        _inputAdapter.RebindKey(targetAction, keyControl.keyCode.ToString());
                    }

                    RefreshSettingsControls();
                    if (_rebindStatusText != null) _rebindStatusText.text = $"Đã gán phím {keyControl.keyCode} cho '{targetAction}'.";
                    return;
                }
            }
        }

        private void ResetKeyBindings()
        {
            if (ActiveAudio != null) ActiveAudio.PlayUiClick();
            _listeningAction = null;
            if (_inputAdapter != null)
            {
                _inputAdapter.ResetDefaultBindings();
            }

            RefreshSettingsControls();
            if (_rebindStatusText != null) _rebindStatusText.text = "Đã khôi phục phím mặc định.";
        }

        private void RefreshSettingsControls()
        {
            AudioManager audio = ActiveAudio;
            if (audio != null && _settingsPanel != null)
            {
                Slider[] sliders = _settingsPanel.GetComponentsInChildren<Slider>(includeInactive: true);
                if (sliders.Length >= 2)
                {
                    UiElementFactory.SyncSliderVisual(sliders[0], audio.BgmVolume);
                    UiElementFactory.SyncSliderVisual(sliders[1], audio.SfxVolume);
                }

                if (_muteToggle != null)
                {
                    _muteToggle.SetIsOnWithoutNotify(audio.IsMuted);
                }
            }

            if (_adminModeToggle != null)
            {
                _adminModeToggle.SetIsOnWithoutNotify(AdminModeService.IsAdminEnabled);
            }

            if (_inputAdapter != null)
            {
                foreach (KeyValuePair<InputActionType, TMP_Text> pair in _keyLabels)
                {
                    if (pair.Value != null)
                    {
                        pair.Value.text = _inputAdapter.GetBoundKeyName(pair.Key);
                    }
                }
            }
        }

        private void ShowOnlyPanel(GameObject activePanel, UiPanelAnimator activeAnim, string spineLabel)
        {
            if (_mainPanel != null) _mainPanel.SetActive(activePanel == _mainPanel);
            if (_levelSelectPanel != null) _levelSelectPanel.SetActive(activePanel == _levelSelectPanel);
            if (_settingsPanel != null) _settingsPanel.SetActive(activePanel == _settingsPanel);
            if (_spinePageLabel != null) _spinePageLabel.text = spineLabel;
            if (activeAnim != null)
            {
                activeAnim.PlayShow();
            }
        }
    }
}
