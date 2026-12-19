using System;
using System.Collections.Generic;
using EscapeRoom.App.Audio;
using EscapeRoom.App.Bridge;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeRoom.App.UI
{
    /// <summary>
    /// Bảng Điều Khiển Quản Trị (Admin Console [F1]) phong cách Sci-Fi Amber-Red Terminal.
    /// Kèm 2 widget HUD nhẹ: huy hiệu [ADMIN OVERRIDE] và thẻ Live Telemetry (tự ẩn khi bật [F3] Quay Phim).
    /// </summary>
    public class AdminConsoleOverlay : MonoBehaviour
    {
        private static readonly string[] AllLevels =
        {
            "LV01", "LV02", "LV03", "LV04", "LV05",
            "LV06", "LV07", "LV08", "LV09", "LV10"
        };

        private static readonly Color AdminAmberRed = new Color(0.96f, 0.38f, 0.20f, 1f);
        private static readonly Color AdminAmberGlow = new Color(0.98f, 0.62f, 0.22f, 1f);

        public event Action<string> OnTeleportLevelRequested;
        public event Action OnNextLevelRequested;
        public event Action OnRestartLevelRequested;
        public event Action OnSolveAndUnlockDoorRequested;
        public event Action OnGiveAllKeycardsRequested;
        public event Action OnUnlockAllDataRequested;
        public event Action<bool> OnGodModeToggled;
        public event Action<bool> OnFreezeTimerToggled;
        public event Action<float> OnAddTimeRequested;
        public event Action OnToggleDroneStrategyRequested;
        public event Action OnToggleScoringStrategyRequested;
        public event Action<bool> OnNoClipToggled;
        public event Action<float> OnSpeedSelected;
        public event Action<bool> OnHideHudToggled;
        public event Action OnReloadLoreRequested;
        public event Action<bool> OnTelemetryToggled;
        public event Action OnClosed;

        [SerializeField] private TMP_FontAsset _titleFont;
        [SerializeField] private TMP_FontAsset _bodyFont;
        [SerializeField] private TMP_FontAsset _monoFont;

        private GameObject _root;
        private GameObject _panelRoot;
        private UiPanelAnimator _panelAnim;
        private GameObject _overrideBadgeRoot;
        private GameObject _telemetryCardRoot;
        private TMP_Text _telemetryBodyText;

        private Toggle _godModeToggle;
        private Toggle _freezeTimerToggle;
        private Toggle _noClipToggle;
        private Toggle _hideHudToggle;
        private Toggle _telemetryToggle;

        private TMP_Text _droneStrategyLabel;
        private TMP_Text _scoringStrategyLabel;
        private TMP_Text _activeSectorText;
        private readonly Dictionary<string, Image> _levelBtnBg = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<float, Image> _speedBtnBg = new Dictionary<float, Image>();

        private bool _isOpen;

        public bool IsOpen => _isOpen;

        private void Awake()
        {
            BuildUi();
            SetPanelVisibleImmediate(false);
            SyncPersistentWidgets();
        }

        public void SetFonts(TMP_FontAsset titleFont, TMP_FontAsset bodyFont, TMP_FontAsset monoFont)
        {
            if (titleFont != null) _titleFont = titleFont;
            if (bodyFont != null) _bodyFont = bodyFont;
            if (monoFont != null) _monoFont = monoFont;
        }

        public void BuildIntoParent(Transform parent)
        {
            if (_root == null)
            {
                BuildUi(parent);
                SetPanelVisibleImmediate(false);
                SyncPersistentWidgets();
            }
            else if (parent != null && _root.transform.parent != parent)
            {
                _root.transform.SetParent(parent, false);
            }

            if (_root != null)
            {
                _root.transform.SetAsLastSibling();
            }
        }

        public void Open()
        {
            if (_root == null)
            {
                BuildUi();
            }

            _isOpen = true;
            AdminModeService.IsPanelOpen = true;
            if (_root != null) _root.transform.SetAsLastSibling();
            if (_panelRoot != null) _panelRoot.SetActive(true);
            if (_panelAnim != null) _panelAnim.PlayShow();
            SyncPersistentWidgets();
            PlayClick();
        }

        public void Close()
        {
            if (!_isOpen)
            {
                return;
            }

            _isOpen = false;
            AdminModeService.IsPanelOpen = false;
            SetPanelVisibleImmediate(false);
            SyncPersistentWidgets();
            PlayClick();
            OnClosed?.Invoke();
        }

        public void RefreshStates(string currentLevelId, string droneStrategyName, string scoringStrategyName)
        {
            if (_activeSectorText != null)
            {
                _activeSectorText.text = $"PHÂN KHU HIỆN TẠI: {(string.IsNullOrWhiteSpace(currentLevelId) ? "LV01" : currentLevelId.ToUpperInvariant())}";
            }

            if (_godModeToggle != null) _godModeToggle.SetIsOnWithoutNotify(AdminModeService.IsGodModeEnabled);
            if (_freezeTimerToggle != null) _freezeTimerToggle.SetIsOnWithoutNotify(AdminModeService.IsTimerFrozen);
            if (_noClipToggle != null) _noClipToggle.SetIsOnWithoutNotify(AdminModeService.IsNoClipEnabled);
            if (_hideHudToggle != null) _hideHudToggle.SetIsOnWithoutNotify(AdminModeService.IsHudHiddenForCapture);
            if (_telemetryToggle != null) _telemetryToggle.SetIsOnWithoutNotify(AdminModeService.IsTelemetryVisible);

            if (_droneStrategyLabel != null)
            {
                _droneStrategyLabel.text = $"ĐỔI DRONE AI: {(string.IsNullOrWhiteSpace(droneStrategyName) ? "EASY" : droneStrategyName.ToUpperInvariant())}";
            }

            if (_scoringStrategyLabel != null)
            {
                string shortScore = string.Equals(scoringStrategyName, "TimeBonusScoringStrategy", StringComparison.OrdinalIgnoreCase)
                    ? "TIMEBONUS"
                    : "STANDARD";
                _scoringStrategyLabel.text = $"ĐỔI TÍNH ĐIỂM: {shortScore}";
            }

            foreach (KeyValuePair<string, Image> pair in _levelBtnBg)
            {
                if (pair.Value != null)
                {
                    bool active = string.Equals(pair.Key, currentLevelId, StringComparison.OrdinalIgnoreCase);
                    pair.Value.color = active ? AdminAmberRed : new Color(0.85f, 0.88f, 0.92f, 1f);
                }
            }

            foreach (KeyValuePair<float, Image> pair in _speedBtnBg)
            {
                if (pair.Value != null)
                {
                    bool active = Mathf.Abs(AdminModeService.SpeedMultiplier - pair.Key) < 0.15f;
                    pair.Value.color = active ? AdminAmberGlow : new Color(0.85f, 0.88f, 0.92f, 1f);
                }
            }

            SyncPersistentWidgets();
        }

        public void UpdateTelemetry(string text)
        {
            if (_telemetryBodyText != null)
            {
                _telemetryBodyText.text = text ?? string.Empty;
            }
        }

        public void SyncPersistentWidgets()
        {
            bool hideForCapture = AdminModeService.IsHudHiddenForCapture;
            if (_overrideBadgeRoot != null)
            {
                bool showBadge = !hideForCapture && AdminModeService.IsAnyAdminOverrideActive;
                if (_overrideBadgeRoot.activeSelf != showBadge)
                {
                    _overrideBadgeRoot.SetActive(showBadge);
                }
            }

            if (_telemetryCardRoot != null)
            {
                bool showTel = !hideForCapture && AdminModeService.IsTelemetryVisible;
                if (_telemetryCardRoot.activeSelf != showTel)
                {
                    _telemetryCardRoot.SetActive(showTel);
                }
            }
        }

        private void SetPanelVisibleImmediate(bool visible)
        {
            _isOpen = visible;
            if (_panelRoot != null && _panelRoot.activeSelf != visible)
            {
                _panelRoot.SetActive(visible);
            }
        }

        private void BuildUi(Transform optionalParent = null)
        {
            if (_root != null)
            {
                return;
            }

            Transform parent = optionalParent;
            if (parent == null)
            {
                Canvas canvas = UiElementFactory.CreateOverlayCanvas("AdminConsole_Canvas", sortingOrder: 60);
                canvas.transform.SetParent(transform, false);
                parent = canvas.transform;
            }

            _root = new GameObject("AdminConsoleRoot");
            _root.transform.SetParent(parent, false);
            RectTransform rootRt = _root.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            BuildOverrideBadge(_root.transform);
            BuildTelemetryCard(_root.transform);
            BuildAdminPanel(_root.transform);
        }

        private void BuildOverrideBadge(Transform parent)
        {
            _overrideBadgeRoot = UiElementFactory.CreateCrtInsetBox(parent, "AdminOverrideBadge");
            RectTransform rt = _overrideBadgeRoot.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(20f, -222f);
            rt.sizeDelta = new Vector2(216f, 30f);

            Image bg = _overrideBadgeRoot.GetComponent<Image>();
            if (bg != null)
            {
                bg.color = new Color(0.95f, 0.42f, 0.25f, 0.92f);
                bg.raycastTarget = false;
            }

            TMP_Text txt = UiElementFactory.CreateText(
                _overrideBadgeRoot.transform,
                "BadgeLabel",
                "[ADMIN OVERRIDE]",
                12f,
                TextAlignmentOptions.Center,
                new Color(1f, 0.90f, 0.72f, 1f),
                24f,
                _monoFont);
            txt.fontStyle = FontStyles.Bold;
            txt.characterSpacing = 1.4f;
            txt.raycastTarget = false;
            RectTransform txtRt = txt.rectTransform;
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;

            _overrideBadgeRoot.SetActive(false);
        }

        private void BuildTelemetryCard(Transform parent)
        {
            _telemetryCardRoot = UiElementFactory.CreateCrtInsetBox(parent, "AdminTelemetryCard");
            RectTransform rt = _telemetryCardRoot.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-20f, 64f);
            rt.sizeDelta = new Vector2(340f, 132f);

            Image bg = _telemetryCardRoot.GetComponent<Image>();
            if (bg != null)
            {
                bg.color = new Color(0.86f, 0.92f, 0.98f, 0.90f);
                bg.raycastTarget = false;
            }

            ContentSizeFitter fitter = _telemetryCardRoot.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            VerticalLayoutGroup v = _telemetryCardRoot.AddComponent<VerticalLayoutGroup>();
            v.spacing = 4f;
            v.padding = new RectOffset(14, 14, 10, 10);
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;

            TMP_Text hdr = UiElementFactory.CreateText(
                _telemetryCardRoot.transform,
                "TelemetryHeader",
                "DEV // LIVE TELEMETRY",
                11f,
                TextAlignmentOptions.MidlineLeft,
                AdminAmberGlow,
                16f,
                _monoFont);
            hdr.fontStyle = FontStyles.Bold;
            hdr.raycastTarget = false;

            _telemetryBodyText = UiElementFactory.CreateAutoHeightText(
                _telemetryCardRoot.transform,
                "TelemetryBody",
                "FPS: -- | Pos: (0, 0, 0)",
                13f,
                TextAlignmentOptions.TopLeft,
                UiElementFactory.BoneCreamColor,
                _monoFont);
            _telemetryBodyText.raycastTarget = false;

            _telemetryCardRoot.SetActive(false);
        }

        private void BuildAdminPanel(Transform parent)
        {
            (GameObject win, Transform body, UiPanelAnimator anim) = UiElementFactory.CreateCrtWindow(
                parent,
                "AdminConsoleWindow",
                "ADMIN TERMINAL // [F1]",
                440f,
                760f,
                Close,
                _titleFont,
                AdminAmberRed);

            _panelRoot = win;
            _panelAnim = anim;

            RectTransform winRt = win.GetComponent<RectTransform>();
            winRt.anchorMin = new Vector2(1f, 0.5f);
            winRt.anchorMax = new Vector2(1f, 0.5f);
            winRt.pivot = new Vector2(1f, 0.5f);
            winRt.anchoredPosition = new Vector2(-18f, 0f);

            Image frameImg = win.GetComponent<Image>();
            if (frameImg != null)
            {
                frameImg.color = new Color(1f, 0.82f, 0.78f, 0.96f);
            }

            UiElementFactory.AddVerticalLayout(body.gameObject, 8f, 2);

            _activeSectorText = UiElementFactory.CreateText(
                body,
                "ActiveSectorLine",
                "PHÂN KHU HIỆN TẠI: LV01",
                13f,
                TextAlignmentOptions.MidlineLeft,
                AdminAmberGlow,
                20f,
                _monoFont);
            _activeSectorText.fontStyle = FontStyles.Bold;

            // ScrollRect container for all 5 command groups
            GameObject scrollBox = UiElementFactory.CreateCrtInsetBox(body, "AdminScrollBox");
            scrollBox.AddComponent<LayoutElement>().flexibleHeight = 1f;

            ScrollRect scroll = scrollBox.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 32f;

            GameObject vp = new GameObject("Viewport");
            vp.transform.SetParent(scrollBox.transform, false);
            RectTransform vpRt = vp.AddComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = new Vector2(10f, 10f);
            vpRt.offsetMax = new Vector2(-10f, -10f);
            vp.AddComponent<RectMask2D>();
            scroll.viewport = vpRt;

            GameObject content = new GameObject("Content");
            content.transform.SetParent(vp.transform, false);
            RectTransform contentRt = content.AddComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = new Vector2(0f, 600f);

            VerticalLayoutGroup cv = content.AddComponent<VerticalLayoutGroup>();
            cv.spacing = 8f;
            cv.padding = new RectOffset(2, 4, 2, 12);
            cv.childControlWidth = true;
            cv.childControlHeight = true;
            cv.childForceExpandWidth = true;
            cv.childForceExpandHeight = false;

            ContentSizeFitter cf = content.AddComponent<ContentSizeFitter>();
            cf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            cf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = contentRt;

            // Group 1: ĐIỀU HƯỚNG PHÂN KHU
            AddSectionHeader(content.transform, "1. ĐIỀU HƯỚNG PHÂN KHU");
            BuildLevelGridRow(content.transform, 0, 5);
            BuildLevelGridRow(content.transform, 5, 10);

            GameObject navRow = CreateHorizontalRow(content.transform, "NavActionsRow", 36f);
            CreateCompactButton(navRow.transform, "BtnNextRoom", "Phòng Tiếp Theo", AdminAmberGlow, () => { PlayClick(); OnNextLevelRequested?.Invoke(); });
            CreateCompactButton(navRow.transform, "BtnRestartRoom", "Chơi Lại Phòng", Color.white, () => { PlayClick(); OnRestartLevelRequested?.Invoke(); });

            // Group 2: GIẢI ĐỐ & DỮ LIỆU
            AddSectionHeader(content.transform, "2. GIẢI ĐỐ & DỮ LIỆU");
            CreateActionButton(content.transform, "BtnSolveDoor", "Mở Khóa & Mở Cửa Ngay", UiElementFactory.EmeraldPhosphorColor, () => { PlayClick(); OnSolveAndUnlockDoorRequested?.Invoke(); });
            CreateActionButton(content.transform, "BtnAllKeys", "Cấp Tất Cả Thẻ Từ", AdminAmberGlow, () => { PlayClick(); OnGiveAllKeycardsRequested?.Invoke(); });
            CreateActionButton(content.transform, "BtnUnlockAllData", "Hack Toàn Bộ + Bộ Đàm", UiElementFactory.CyanAccentColor, () => { PlayClick(); OnUnlockAllDataRequested?.Invoke(); });

            // Group 3: SINH TỒN & AI
            AddSectionHeader(content.transform, "3. SINH TỒN & AI");
            _godModeToggle = CreateCompactToggle(content.transform, "ToggleGodMode", "Bất Tử (Laser + Drone)", AdminModeService.IsGodModeEnabled, v => { PlayClick(); OnGodModeToggled?.Invoke(v); });
            _freezeTimerToggle = CreateCompactToggle(content.transform, "ToggleFreezeTimer", "Đóng Băng Thời Gian", AdminModeService.IsTimerFrozen, v => { PlayClick(); OnFreezeTimerToggled?.Invoke(v); });
            CreateActionButton(content.transform, "BtnAdd60s", "+60 Giây", UiElementFactory.EmeraldPhosphorColor, () => { PlayClick(); OnAddTimeRequested?.Invoke(60f); });

            Button droneBtn = CreateActionButton(content.transform, "BtnDroneAi", "ĐỔI DRONE AI (EASY ↔ HARD)", Color.white, () => { PlayClick(); OnToggleDroneStrategyRequested?.Invoke(); });
            _droneStrategyLabel = droneBtn.GetComponentInChildren<TMP_Text>(includeInactive: true);

            Button scoreBtn = CreateActionButton(content.transform, "BtnScoring", "ĐỔI TÍNH ĐIỂM (STANDARD ↔ TIMEBONUS)", Color.white, () => { PlayClick(); OnToggleScoringStrategyRequested?.Invoke(); });
            _scoringStrategyLabel = scoreBtn.GetComponentInChildren<TMP_Text>(includeInactive: true);

            // Group 4: DI CHUYỂN & QUAY PHIM
            AddSectionHeader(content.transform, "4. DI CHUYỂN & QUAY PHIM");
            _noClipToggle = CreateCompactToggle(content.transform, "ToggleNoClip", "NoClip / Bay Tự Do [F2]", AdminModeService.IsNoClipEnabled, v => { PlayClick(); OnNoClipToggled?.Invoke(v); });

            GameObject speedRow = CreateHorizontalRow(content.transform, "SpeedRow", 36f);
            BuildSpeedButton(speedRow.transform, "1×", 1f);
            BuildSpeedButton(speedRow.transform, "1.8×", 1.8f);
            BuildSpeedButton(speedRow.transform, "2.8×", 2.8f);

            _hideHudToggle = CreateCompactToggle(content.transform, "ToggleHideHud", "Ẩn HUD Quay Phim [F3]", AdminModeService.IsHudHiddenForCapture, v => { PlayClick(); OnHideHudToggled?.Invoke(v); });

            // Group 5: CÔNG CỤ DEV
            AddSectionHeader(content.transform, "5. CÔNG CỤ DEV");
            CreateActionButton(content.transform, "BtnReloadLore", "Reload Lore JSON Nóng", UiElementFactory.CyanAccentColor, () => { PlayClick(); OnReloadLoreRequested?.Invoke(); });
            _telemetryToggle = CreateCompactToggle(content.transform, "ToggleTelemetry", "Live Telemetry", AdminModeService.IsTelemetryVisible, v => { PlayClick(); OnTelemetryToggled?.Invoke(v); });
        }

        private void AddSectionHeader(Transform parent, string title)
        {
            TMP_Text txt = UiElementFactory.CreateText(
                parent,
                $"Header_{title}",
                $"> {title}",
                13f,
                TextAlignmentOptions.MidlineLeft,
                AdminAmberRed,
                22f,
                _monoFont);
            txt.fontStyle = FontStyles.Bold;
        }

        private void BuildLevelGridRow(Transform parent, int startIdx, int endIdx)
        {
            GameObject row = CreateHorizontalRow(parent, $"LevelRow_{startIdx}", 34f);
            for (int i = startIdx; i < endIdx && i < AllLevels.Length; i++)
            {
                string capturedId = AllLevels[i];
                Button btn = CreateCompactButton(row.transform, $"Btn_{capturedId}", capturedId, Color.white, () =>
                {
                    PlayClick();
                    OnTeleportLevelRequested?.Invoke(capturedId);
                });
                Image bg = btn.GetComponent<Image>();
                if (bg != null)
                {
                    _levelBtnBg[capturedId] = bg;
                }
            }
        }

        private void BuildSpeedButton(Transform parent, string label, float mult)
        {
            Button btn = CreateCompactButton(parent, $"BtnSpeed_{label}", $"Tốc độ {label}", Color.white, () =>
            {
                PlayClick();
                OnSpeedSelected?.Invoke(mult);
            });
            Image bg = btn.GetComponent<Image>();
            if (bg != null)
            {
                _speedBtnBg[mult] = bg;
            }
        }

        private GameObject CreateHorizontalRow(Transform parent, string name, float height)
        {
            GameObject row = new GameObject(name);
            row.transform.SetParent(parent, false);
            HorizontalLayoutGroup h = row.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 6f;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = true;
            LayoutElement l = row.AddComponent<LayoutElement>();
            l.minHeight = height;
            l.preferredHeight = height;
            return row;
        }

        private Button CreateCompactButton(Transform parent, string name, string label, Color tint, Action onClick)
        {
            return UiElementFactory.CreateButton(parent, name, label, tint, onClick, height: 34f, fontSize: 13f, font: _monoFont);
        }

        private Button CreateActionButton(Transform parent, string name, string label, Color tint, Action onClick)
        {
            return UiElementFactory.CreateButton(parent, name, label, tint, onClick, height: 38f, fontSize: 14f, font: _bodyFont);
        }

        private Toggle CreateCompactToggle(Transform parent, string name, string label, bool initialValue, Action<bool> onChanged)
        {
            GameObject row = new GameObject(name);
            row.transform.SetParent(parent, false);

            HorizontalLayoutGroup h = row.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 10f;
            h.padding = new RectOffset(4, 4, 2, 2);
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;

            LayoutElement rowL = row.AddComponent<LayoutElement>();
            rowL.minHeight = 34f;
            rowL.preferredHeight = 34f;

            TMP_Text lbl = UiElementFactory.CreateText(row.transform, "Label", label, 14.5f, TextAlignmentOptions.MidlineLeft, UiElementFactory.BoneCreamColor, 28f, _bodyFont);
            lbl.GetComponent<LayoutElement>().flexibleWidth = 1f;

            GameObject togGo = new GameObject("Toggle");
            togGo.transform.SetParent(row.transform, false);
            RectTransform togRt = togGo.AddComponent<RectTransform>();
            togRt.sizeDelta = new Vector2(28f, 28f);
            LayoutElement togL = togGo.AddComponent<LayoutElement>();
            togL.minWidth = 28f;
            togL.preferredWidth = 28f;
            togL.minHeight = 28f;
            togL.preferredHeight = 28f;

            Image bg = togGo.AddComponent<Image>();
            bg.sprite = UiThemeSprites.CrtScreenInset;
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;

            GameObject check = UiElementFactory.CreatePanel(
                togGo.transform,
                "Checkmark",
                AdminAmberRed,
                new Vector2(0.2f, 0.2f),
                new Vector2(0.8f, 0.8f),
                Vector2.zero,
                Vector2.zero);

            Toggle toggle = togGo.AddComponent<Toggle>();
            toggle.targetGraphic = bg;
            toggle.graphic = check.GetComponent<Image>();
            toggle.isOn = initialValue;
            if (onChanged != null)
            {
                toggle.onValueChanged.AddListener(v => onChanged.Invoke(v));
            }

            return toggle;
        }

        private static void PlayClick()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayUiClick();
            }
        }
    }
}
