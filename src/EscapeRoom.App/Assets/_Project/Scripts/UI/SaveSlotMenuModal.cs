using System;
using System.Collections.Generic;
using System.Globalization;
using EscapeRoom.App.Audio;
using EscapeRoom.App.Bridge;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EscapeRoom.App.UI
{
    public enum SaveSlotMenuMode
    {
        LoadOnly = 0,
        SaveAndLoad = 1
    }

    /// <summary>
    /// Bảng Quản lý File Lưu dùng chung cho Scene_MainMenu (LoadOnly) và Pause Menu (SaveAndLoad).
    /// Hỗ trợ tạo không giới hạn tệp lưu đặt tên tùy ý, ghi đè, tải, và xóa xác nhận 2 bước.
    /// </summary>
    public class SaveSlotMenuModal : MonoBehaviour
    {
        public event Action<string> OnLoadRequested;
        public event Action<string> OnSaveNewRequested;
        public event Action<string, string> OnOverwriteRequested;
        public event Action<string> OnDeleteRequested;
        public event Action OnClosed;

        [SerializeField] private TMP_FontAsset _titleFont;
        [SerializeField] private TMP_FontAsset _bodyFont;
        [SerializeField] private TMP_FontAsset _monoFont;

        private SaveSlotRegistry _registry;
        private GameObject _root;
        private UiPanelAnimator _animator;
        private GameObject _saveNewRow;
        private TMP_InputField _saveNameInput;
        private TMP_Text _statusText;
        private Transform _listContent;
        private ScrollRect _listScroll;
        private SaveSlotMenuMode _mode = SaveSlotMenuMode.LoadOnly;
        private bool _isOpen;
        private string _pendingDeleteSlotId = string.Empty;

        public bool IsOpen => _isOpen;

        private SaveSlotRegistry Registry
        {
            get
            {
                if (_registry == null)
                {
                    _registry = new SaveSlotRegistry(GameLaunchContext.SavesDirectory);
                }
                return _registry;
            }
        }

        private void Awake()
        {
            BuildUi();
            SetVisibleImmediate(false);
        }

        private void Update()
        {
            if (!_isOpen || Keyboard.current == null)
            {
                return;
            }

            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Close();
            }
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
                SetVisibleImmediate(false);
            }
            else if (parent != null && _root.transform.parent != parent)
            {
                _root.transform.SetParent(parent, false);
            }
        }

        public void Open(SaveSlotMenuMode mode, string defaultSaveName = "")
        {
            if (_root == null)
            {
                BuildUi();
            }

            _mode = mode;
            _pendingDeleteSlotId = string.Empty;

            if (_saveNewRow != null)
            {
                _saveNewRow.SetActive(mode == SaveSlotMenuMode.SaveAndLoad);
            }

            if (_saveNameInput != null && mode == SaveSlotMenuMode.SaveAndLoad)
            {
                string fallbackName = $"Hồ sơ - {DateTime.Now:HH:mm dd/MM}";
                _saveNameInput.text = string.IsNullOrWhiteSpace(defaultSaveName) ? fallbackName : defaultSaveName.Trim();
            }

            ShowStatusMessage(string.Empty, isError: false);
            RefreshList();

            _isOpen = true;
            _root.SetActive(true);
            if (_animator != null)
            {
                _animator.PlayShow();
            }

            PlayClick();
        }

        public void RefreshList()
        {
            if (_listContent == null)
            {
                return;
            }

            for (int i = _listContent.childCount - 1; i >= 0; i--)
            {
                Destroy(_listContent.GetChild(i).gameObject);
            }

            IReadOnlyList<SaveSlotEntry> slots = Registry.ListSlots();
            if (slots.Count == 0)
            {
                TMP_Text emptyText = UiElementFactory.CreateText(
                    _listContent,
                    "EmptyNotice",
                    _mode == SaveSlotMenuMode.SaveAndLoad
                        ? "Chưa có tệp lưu nào. Nhập tên ở trên và bấm [LƯU MỚI] để tạo hồ sơ đầu tiên."
                        : "Chưa có tệp lưu nào trong thư mục Saves.",
                    17f,
                    TextAlignmentOptions.Center,
                    UiElementFactory.MutedSlateColor,
                    72f,
                    _bodyFont);
                emptyText.textWrappingMode = TextWrappingModes.Normal;
            }
            else
            {
                for (int i = 0; i < slots.Count; i++)
                {
                    BuildSlotCard(_listContent, slots[i]);
                }
            }

            if (_listScroll != null)
            {
                _listScroll.verticalNormalizedPosition = 1f;
            }
        }

        public void ShowStatusMessage(string message, bool isError = false)
        {
            if (_statusText == null)
            {
                return;
            }

            bool hasMsg = !string.IsNullOrWhiteSpace(message);
            _statusText.gameObject.SetActive(hasMsg);
            _statusText.text = hasMsg ? message : string.Empty;
            _statusText.color = isError
                ? UiElementFactory.HazardCrimsonColor
                : UiElementFactory.EmeraldPhosphorColor;
        }

        public void Close()
        {
            if (!_isOpen)
            {
                return;
            }

            _isOpen = false;
            _pendingDeleteSlotId = string.Empty;
            PlayClick();

            if (_animator != null && _root != null && _root.activeInHierarchy)
            {
                _animator.PlayHide(() =>
                {
                    if (!_isOpen)
                    {
                        SetVisibleImmediate(false);
                    }
                    OnClosed?.Invoke();
                });
            }
            else
            {
                SetVisibleImmediate(false);
                OnClosed?.Invoke();
            }
        }

        private void SetVisibleImmediate(bool visible)
        {
            _isOpen = visible;
            if (_root != null && _root.activeSelf != visible)
            {
                _root.SetActive(visible);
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
                Canvas canvas = UiElementFactory.CreateOverlayCanvas("SaveSlotMenu_Canvas", sortingOrder: 45);
                canvas.transform.SetParent(transform, false);
                parent = canvas.transform;
            }

            _root = UiElementFactory.CreatePanel(
                parent,
                "SaveSlotBackdrop",
                new Color(0.015f, 0.02f, 0.03f, 0.84f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);

            (GameObject win, Transform body, UiPanelAnimator anim) = UiElementFactory.CreateCrtWindow(
                _root.transform,
                "SaveSlotWindow",
                "QUẢN LÝ FILE LƯU // BLACKSITE-09",
                900f,
                650f,
                Close,
                _titleFont,
                UiElementFactory.CyanAccentColor);
            _animator = anim;

            UiElementFactory.AddVerticalLayout(body.gameObject, 10f, 6);

            // Top Bar for creating unlimited custom-named saves (SaveAndLoad mode only)
            _saveNewRow = UiElementFactory.CreateCrtInsetBox(body, "SaveNewBar", 68f);
            HorizontalLayoutGroup topH = _saveNewRow.AddComponent<HorizontalLayoutGroup>();
            topH.spacing = 12f;
            topH.padding = new RectOffset(14, 14, 10, 10);
            topH.childAlignment = TextAnchor.MiddleLeft;
            topH.childControlWidth = true;
            topH.childControlHeight = true;
            topH.childForceExpandWidth = false;
            topH.childForceExpandHeight = false;

            _saveNameInput = UiElementFactory.CreateInputField(
                _saveNewRow.transform,
                "SaveNameInput",
                "Nhập tên bản lưu tùy ý...",
                string.Empty,
                _bodyFont);
            LayoutElement inputL = _saveNameInput.GetComponent<LayoutElement>();
            inputL.flexibleWidth = 1f;
            inputL.minHeight = 46f;
            inputL.preferredHeight = 46f;

            Button btnSaveNew = UiElementFactory.CreateButton(
                _saveNewRow.transform,
                "BtnSaveNew",
                "LƯU MỚI",
                UiElementFactory.EmeraldPhosphorColor,
                HandleSaveNewClicked,
                height: 46f,
                fontSize: 17f,
                font: _titleFont);
            LayoutElement saveBtnL = btnSaveNew.GetComponent<LayoutElement>();
            saveBtnL.minWidth = 156f;
            saveBtnL.preferredWidth = 156f;

            _statusText = UiElementFactory.CreateText(
                body,
                "SaveStatusText",
                string.Empty,
                15f,
                TextAlignmentOptions.MidlineLeft,
                UiElementFactory.EmeraldPhosphorColor,
                22f,
                _bodyFont);
            _statusText.gameObject.SetActive(false);

            // Scrollable Save Slots List
            GameObject listBox = UiElementFactory.CreateCrtInsetBox(body, "SaveListBox");
            LayoutElement listLayout = listBox.AddComponent<LayoutElement>();
            listLayout.minHeight = 360f;
            listLayout.flexibleHeight = 1f;

            _listScroll = listBox.AddComponent<ScrollRect>();
            _listScroll.horizontal = false;
            _listScroll.vertical = true;
            _listScroll.movementType = ScrollRect.MovementType.Clamped;
            _listScroll.scrollSensitivity = 32f;

            GameObject viewport = new GameObject("Viewport");
            viewport.transform.SetParent(listBox.transform, false);
            RectTransform vpRt = viewport.AddComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = new Vector2(12f, 12f);
            vpRt.offsetMax = new Vector2(-12f, -12f);
            viewport.AddComponent<RectMask2D>();
            _listScroll.viewport = vpRt;

            GameObject content = new GameObject("Content");
            content.transform.SetParent(viewport.transform, false);
            RectTransform contentRt = content.AddComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = new Vector2(0f, 200f);

            VerticalLayoutGroup contentV = content.AddComponent<VerticalLayoutGroup>();
            contentV.spacing = 8f;
            contentV.padding = new RectOffset(4, 4, 2, 8);
            contentV.childControlWidth = true;
            contentV.childControlHeight = true;
            contentV.childForceExpandWidth = true;
            contentV.childForceExpandHeight = false;

            ContentSizeFitter fitter = content.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _listScroll.content = contentRt;
            _listContent = content.transform;

            // Footer
            Button closeBtn = UiElementFactory.CreateButton(
                body,
                "BtnCloseSaveMenu",
                "ĐÓNG ([Esc])",
                Color.white,
                Close,
                height: 44f,
                fontSize: 17f,
                font: _bodyFont);
            LayoutElement closeL = closeBtn.GetComponent<LayoutElement>();
            closeL.minHeight = 44f;
        }

        private void BuildSlotCard(Transform parent, SaveSlotEntry entry)
        {
            GameObject card = UiElementFactory.CreateCrtInsetBox(parent, $"SlotCard_{entry.SlotId}", 82f);
            HorizontalLayoutGroup row = card.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 10f;
            row.padding = new RectOffset(14, 14, 10, 10);
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;

            // Info column
            GameObject infoCol = new GameObject("InfoCol");
            infoCol.transform.SetParent(card.transform, false);
            LayoutElement infoL = infoCol.AddComponent<LayoutElement>();
            infoL.flexibleWidth = 1f;

            VerticalLayoutGroup infoV = infoCol.AddComponent<VerticalLayoutGroup>();
            infoV.spacing = 3f;
            infoV.childControlWidth = true;
            infoV.childControlHeight = true;
            infoV.childForceExpandWidth = true;
            infoV.childForceExpandHeight = false;

            string badge = entry.IsCorrupted
                ? "<color=#EF4444>[FILE HỎNG]</color> "
                : (entry.IsAutosave ? "<color=#38BDF8>[AUTOSAVE]</color> " : string.Empty);

            TMP_Text nameTxt = UiElementFactory.CreateText(
                infoCol.transform,
                "SlotName",
                $"{badge}{entry.DisplayName}",
                18f,
                TextAlignmentOptions.MidlineLeft,
                entry.IsCorrupted ? UiElementFactory.HazardCrimsonColor : UiElementFactory.BoneCreamColor,
                26f,
                _titleFont);
            nameTxt.fontStyle = FontStyles.Bold;
            nameTxt.textWrappingMode = TextWrappingModes.NoWrap;
            nameTxt.overflowMode = TextOverflowModes.Ellipsis;

            string timeStr = entry.SavedAtUtc > DateTime.MinValue
                ? entry.SavedAtUtc.ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)
                : "--/-- --:--";

            string subtitle;
            if (entry.IsCorrupted)
            {
                subtitle = $"Không thể đọc tệp '{entry.SlotId}.json'  |  {timeStr}";
            }
            else
            {
                int remSec = Mathf.Max(0, Mathf.CeilToInt(entry.RemainingSeconds));
                int hackedCount = entry.HackedLevelIds != null ? entry.HackedLevelIds.Count : 0;
                subtitle = $"{entry.LevelDisplayName}  |  Còn {remSec}s  |  {hackedCount}/10 hồ sơ  |  {timeStr}";
            }

            TMP_Text metaTxt = UiElementFactory.CreateText(
                infoCol.transform,
                "SlotMeta",
                subtitle,
                14f,
                TextAlignmentOptions.MidlineLeft,
                entry.IsCorrupted ? new Color(0.95f, 0.55f, 0.55f, 1f) : UiElementFactory.MutedSlateColor,
                22f,
                _monoFont);
            metaTxt.textWrappingMode = TextWrappingModes.NoWrap;
            metaTxt.overflowMode = TextOverflowModes.Ellipsis;

            // Action Buttons
            string capturedSlotId = entry.SlotId;
            string capturedDisplayName = entry.DisplayName;

            if (!entry.IsCorrupted)
            {
                Button loadBtn = UiElementFactory.CreateButton(
                    card.transform,
                    "BtnLoad",
                    "TẢI",
                    UiElementFactory.CyanAccentColor,
                    () =>
                    {
                        PlayClick();
                        OnLoadRequested?.Invoke(capturedSlotId);
                    },
                    height: 40f,
                    fontSize: 15f,
                    font: _titleFont);
                LayoutElement loadL = loadBtn.GetComponent<LayoutElement>();
                loadL.minWidth = 84f;
                loadL.preferredWidth = 84f;
            }

            if (_mode == SaveSlotMenuMode.SaveAndLoad && !entry.IsAutosave && !entry.IsCorrupted)
            {
                Button overwriteBtn = UiElementFactory.CreateButton(
                    card.transform,
                    "BtnOverwrite",
                    "GHI ĐÈ",
                    UiElementFactory.AmberAccentColor,
                    () =>
                    {
                        PlayClick();
                        OnOverwriteRequested?.Invoke(capturedSlotId, capturedDisplayName);
                    },
                    height: 40f,
                    fontSize: 15f,
                    font: _titleFont);
                LayoutElement owL = overwriteBtn.GetComponent<LayoutElement>();
                owL.minWidth = 96f;
                owL.preferredWidth = 96f;
            }

            bool isConfirmingDelete = string.Equals(_pendingDeleteSlotId, capturedSlotId, StringComparison.OrdinalIgnoreCase);
            Button deleteBtn = UiElementFactory.CreateButton(
                card.transform,
                "BtnDelete",
                isConfirmingDelete ? "Xác nhận xóa?" : "XÓA",
                isConfirmingDelete ? UiElementFactory.HazardCrimsonColor : new Color(0.55f, 0.20f, 0.20f, 1f),
                () => HandleDeleteClicked(capturedSlotId),
                height: 40f,
                fontSize: isConfirmingDelete ? 13f : 15f,
                font: _bodyFont);
            LayoutElement delL = deleteBtn.GetComponent<LayoutElement>();
            delL.minWidth = isConfirmingDelete ? 132f : 82f;
            delL.preferredWidth = isConfirmingDelete ? 132f : 82f;
        }

        private void HandleSaveNewClicked()
        {
            PlayClick();
            string customName = _saveNameInput != null ? _saveNameInput.text.Trim() : string.Empty;
            if (string.IsNullOrWhiteSpace(customName))
            {
                customName = $"Hồ sơ - {DateTime.Now:HH:mm dd/MM}";
            }

            _pendingDeleteSlotId = string.Empty;
            OnSaveNewRequested?.Invoke(customName);
        }

        private void HandleDeleteClicked(string slotId)
        {
            PlayClick();
            if (!string.Equals(_pendingDeleteSlotId, slotId, StringComparison.OrdinalIgnoreCase))
            {
                _pendingDeleteSlotId = slotId;
                RefreshList();
                return;
            }

            _pendingDeleteSlotId = string.Empty;
            if (OnDeleteRequested != null)
            {
                OnDeleteRequested.Invoke(slotId);
            }
            else
            {
                Registry.DeleteSlot(slotId);
                RefreshList();
                ShowStatusMessage($"Đã xóa bản lưu '{slotId}'.", isError: false);
            }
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
