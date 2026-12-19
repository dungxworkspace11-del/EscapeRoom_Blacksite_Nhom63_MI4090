using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using EscapeRoom.App.Audio;
using EscapeRoom.App.Bridge;
using EscapeRoom.App.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EscapeRoom.App.UI
{
    /// <summary>
    /// Màn hình Hologram Sci-Fi Cyan nổi lên khi tương tác với máy tính phân khu.
    /// Hỗ trợ trình diễn hoạt ảnh K.A.I. giải mã (1.3s) lần đầu và trình duyệt tệp 2 cột
    /// (Mã cửa, Hồ sơ Lore, TerminalFiles, và Hướng dẫn thoát hiểm ở LV01).
    /// </summary>
    public class ComputerHologramModal : MonoBehaviour, IInteractableModal
    {
        private sealed class HologramFileItem
        {
            public string FileName;
            public string Tag;
            public string Content;
            public Color AccentColor;
        }

        public event Action OnClosed;

        [SerializeField] private TMP_FontAsset _titleFont;
        [SerializeField] private TMP_FontAsset _bodyFont;
        [SerializeField] private TMP_FontAsset _monoFont;

        private GameObject _root;
        private RectTransform _windowRect;
        private CanvasGroup _windowCg;
        private TMP_Text _headerTitleText;

        private GameObject _hackPhaseRoot;
        private TMP_Text _hackStatusText;
        private TMP_Text _hackLogText;
        private Image _hackProgressFill;
        private TMP_Text _hackPercentText;

        private GameObject _browserPhaseRoot;
        private Transform _fileListContainer;
        private TMP_Text _selectedFileNameText;
        private TMP_Text _selectedFileTagText;
        private TMP_Text _selectedFileBodyText;
        private ScrollRect _viewerScroll;

        private readonly List<HologramFileItem> _files = new List<HologramFileItem>();
        private readonly List<MenuButtonHoverFx> _fileButtonFx = new List<MenuButtonHoverFx>();

        private Coroutine _bootCoroutine;
        private Coroutine _hackCoroutine;
        private bool _isOpen;

        public bool IsOpen => _isOpen;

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

        private void OnDisable()
        {
            StopActiveCoroutines();
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.StopHackDecryptLoop();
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

        public void Open(InteractableModalContext context)
        {
            string levelId = context != null && !string.IsNullOrWhiteSpace(context.EntityId)
                ? context.EntityId
                : GameLaunchContext.SelectedLevelId;
            string title = context != null ? context.Title : "HỒ SƠ PHÂN KHU";
            string subtitle = context != null ? context.Subtitle : string.Empty;
            string body = context != null ? context.BodyText : string.Empty;
            string clue = context != null ? context.ClueText : string.Empty;

            List<GameTextCatalog.TerminalFileEntry> extraFiles = GameTextCatalog.GetLevelTerminalFiles(levelId);
            OpenForTerminal(levelId, subtitle, title, body, clue, extraFiles, needsHackSequence: false, onHackCompleted: null);
        }

        public void OpenForTerminal(
            string levelId,
            string sectorName,
            string loreTitle,
            string loreText,
            string clueText,
            List<GameTextCatalog.TerminalFileEntry> extraFiles,
            bool needsHackSequence,
            Action onHackCompleted = null)
        {
            if (_root == null)
            {
                BuildUi();
            }

            StopActiveCoroutines();

            string safeLevelId = string.IsNullOrWhiteSpace(levelId) ? "LV01" : levelId.Trim().ToUpperInvariant();
            string safeSector = string.IsNullOrWhiteSpace(sectorName) ? safeLevelId : $"{safeLevelId} // {sectorName.ToUpperInvariant()}";

            if (_headerTitleText != null)
            {
                _headerTitleText.text = $"HOLOGRAM TERMINAL // {safeSector}";
            }

            BuildFileItems(safeLevelId, loreTitle, loreText, clueText, extraFiles);
            PopulateFileList();

            _isOpen = true;
            _root.SetActive(true);

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayHologramOpen();
            }

            _bootCoroutine = StartCoroutine(BootScaleCoroutine());

            if (needsHackSequence)
            {
                if (_hackPhaseRoot != null) _hackPhaseRoot.SetActive(true);
                if (_browserPhaseRoot != null) _browserPhaseRoot.SetActive(false);
                _hackCoroutine = StartCoroutine(HackSequenceCoroutine(safeLevelId, onHackCompleted));
            }
            else
            {
                if (_hackPhaseRoot != null) _hackPhaseRoot.SetActive(false);
                if (_browserPhaseRoot != null) _browserPhaseRoot.SetActive(true);
                SelectFile(0);
            }
        }

        public void Close()
        {
            if (!_isOpen)
            {
                return;
            }

            _isOpen = false;
            StopActiveCoroutines();

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.StopHackDecryptLoop();
                AudioManager.Instance.PlayHologramClose();
            }

            SetVisibleImmediate(false);
            OnClosed?.Invoke();
        }

        private void StopActiveCoroutines()
        {
            if (_bootCoroutine != null)
            {
                StopCoroutine(_bootCoroutine);
                _bootCoroutine = null;
            }

            if (_hackCoroutine != null)
            {
                StopCoroutine(_hackCoroutine);
                _hackCoroutine = null;
            }
        }

        private IEnumerator BootScaleCoroutine()
        {
            if (_windowRect == null || _windowCg == null)
            {
                yield break;
            }

            const float duration = 0.22f;
            float elapsed = 0f;
            _windowCg.alpha = 0f;
            _windowRect.localScale = new Vector3(1f, 0.05f, 1f);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                _windowRect.localScale = new Vector3(1f, Mathf.Lerp(0.05f, 1f, eased), 1f);
                _windowCg.alpha = Mathf.Lerp(0f, 1f, eased);
                yield return null;
            }

            _windowRect.localScale = Vector3.one;
            _windowCg.alpha = 1f;
            _bootCoroutine = null;
        }

        private IEnumerator HackSequenceCoroutine(string levelId, Action onHackCompleted)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.StartHackDecryptLoop();
            }

            string[] logLines =
            {
                $"> K.A.I. UPLINK: Khởi tạo cổng kết nối phân khu {levelId}...",
                "> [0x4F9A] Vượt tường lửa nội bộ MNEMOS-CORE v4.2...",
                "> [0x8C12] Trích xuất khóa mã cửa & bản ghi an ninh...",
                "> [0xD304] Đồng bộ hóa dữ liệu về Walkie-Phone [J]...",
                "> [OK] GIẢI MÃ HOÀN TẤT — MỞ TRÌNH DUYỆT HOLOGRAM."
            };

            const float hackDuration = 1.3f;
            float elapsed = 0f;
            int lastLogCount = -1;

            if (_hackStatusText != null)
            {
                _hackStatusText.text = $"K.A.I. ĐANG GIẢI MÃ DỮ LIỆU PHÂN KHU {levelId}...";
            }

            while (elapsed < hackDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float norm = Mathf.Clamp01(elapsed / hackDuration);

                if (_hackProgressFill != null) _hackProgressFill.fillAmount = norm;
                if (_hackPercentText != null) _hackPercentText.text = $"{Mathf.RoundToInt(norm * 100f)}%";

                int visibleLines = Mathf.Clamp(Mathf.FloorToInt(norm * logLines.Length) + 1, 1, logLines.Length);
                if (visibleLines != lastLogCount && _hackLogText != null)
                {
                    lastLogCount = visibleLines;
                    StringBuilder sb = new StringBuilder();
                    for (int i = 0; i < visibleLines; i++)
                    {
                        sb.AppendLine(logLines[i]);
                    }
                    _hackLogText.text = sb.ToString();
                }

                yield return null;
            }

            if (_hackProgressFill != null) _hackProgressFill.fillAmount = 1f;
            if (_hackPercentText != null) _hackPercentText.text = "100%";

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.StopHackDecryptLoop();
                AudioManager.Instance.PlayHackSuccess();
            }

            onHackCompleted?.Invoke();

            float hold = 0f;
            while (hold < 0.24f)
            {
                hold += Time.unscaledDeltaTime;
                yield return null;
            }

            if (_hackPhaseRoot != null) _hackPhaseRoot.SetActive(false);
            if (_browserPhaseRoot != null) _browserPhaseRoot.SetActive(true);
            SelectFile(0);
            _hackCoroutine = null;
        }

        private void BuildFileItems(
            string levelId,
            string loreTitle,
            string loreText,
            string clueText,
            List<GameTextCatalog.TerminalFileEntry> extraFiles)
        {
            _files.Clear();

            string cleanClue = LockTextLocalizer.Localize(clueText);
            _files.Add(new HologramFileItem
            {
                FileName = "MA_CUA_PHAN_KHU.key",
                Tag = "MÃ KHÓA AN NINH // ƯU TIÊN",
                Content = string.IsNullOrWhiteSpace(cleanClue)
                    ? "Không phát hiện dữ liệu mã cửa cho phân khu này."
                    : cleanClue,
                AccentColor = UiElementFactory.PhosphorAmberColor
            });

            string loreHeader = string.IsNullOrWhiteSpace(loreTitle) ? string.Empty : $"<b>{loreTitle}</b>\n\n";
            _files.Add(new HologramFileItem
            {
                FileName = "HO_SO_LORE.log",
                Tag = "NHẬT KÝ PHÂN KHU",
                Content = string.IsNullOrWhiteSpace(loreText)
                    ? "Không có tệp ghi chép nào trong phân khu này."
                    : $"{loreHeader}{loreText}",
                AccentColor = UiElementFactory.CyanAccentColor
            });

            if (extraFiles != null)
            {
                for (int i = 0; i < extraFiles.Count; i++)
                {
                    GameTextCatalog.TerminalFileEntry f = extraFiles[i];
                    if (f == null || string.IsNullOrWhiteSpace(f.FileName))
                    {
                        continue;
                    }

                    _files.Add(new HologramFileItem
                    {
                        FileName = f.FileName.Trim(),
                        Tag = string.IsNullOrWhiteSpace(f.Tag) ? "TỆP HỆ THỐNG" : f.Tag.Trim().ToUpperInvariant(),
                        Content = f.Content ?? string.Empty,
                        AccentColor = UiElementFactory.EmeraldPhosphorColor
                    });
                }
            }

            if (string.Equals(levelId, "LV01", StringComparison.OrdinalIgnoreCase))
            {
                List<GameTextCatalog.TerminalFileEntry> guidePages = GameTextCatalog.GetWalkiePhoneGuide();
                if (guidePages != null && guidePages.Count > 0)
                {
                    StringBuilder sb = new StringBuilder();
                    for (int i = 0; i < guidePages.Count; i++)
                    {
                        GameTextCatalog.TerminalFileEntry g = guidePages[i];
                        if (g == null) continue;
                        if (sb.Length > 0) sb.AppendLine("\n");
                        sb.AppendLine($"<b>[{g.FileName}]</b>");
                        sb.Append(g.Content);
                    }

                    _files.Add(new HologramFileItem
                    {
                        FileName = "HUONG_DAN_THOAT_HIEM.sys",
                        Tag = "CẨM NANG SINH TỒN // ĐỒNG BỘ [J]",
                        Content = sb.ToString(),
                        AccentColor = UiElementFactory.EmeraldPhosphorColor
                    });
                }
            }
        }

        private void PopulateFileList()
        {
            if (_fileListContainer == null)
            {
                return;
            }

            _fileButtonFx.Clear();
            for (int i = _fileListContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(_fileListContainer.GetChild(i).gameObject);
            }

            for (int i = 0; i < _files.Count; i++)
            {
                int capturedIndex = i;
                HologramFileItem item = _files[i];
                Button btn = UiElementFactory.CreateRpgButton(
                    _fileListContainer,
                    $"HoloFile_{i}",
                    item.FileName,
                    () =>
                    {
                        if (AudioManager.Instance != null) AudioManager.Instance.PlayUiClick();
                        SelectFile(capturedIndex);
                    },
                    _monoFont,
                    height: 44f,
                    fontSize: 14f);

                MenuButtonHoverFx fx = btn.GetComponent<MenuButtonHoverFx>();
                _fileButtonFx.Add(fx);
            }
        }

        private void SelectFile(int index)
        {
            if (_files.Count == 0 || index < 0 || index >= _files.Count)
            {
                return;
            }

            for (int i = 0; i < _fileButtonFx.Count; i++)
            {
                if (_fileButtonFx[i] != null)
                {
                    _fileButtonFx[i].SetSelected(i == index);
                }
            }

            HologramFileItem item = _files[index];
            if (_selectedFileNameText != null)
            {
                _selectedFileNameText.text = item.FileName;
                _selectedFileNameText.color = item.AccentColor;
            }

            if (_selectedFileTagText != null)
            {
                _selectedFileTagText.text = item.Tag;
            }

            if (_selectedFileBodyText != null)
            {
                _selectedFileBodyText.text = item.Content;
            }

            if (_viewerScroll != null)
            {
                _viewerScroll.verticalNormalizedPosition = 1f;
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
                Canvas canvas = UiElementFactory.CreateOverlayCanvas("ComputerHologram_Canvas", sortingOrder: 38);
                canvas.transform.SetParent(transform, false);
                parent = canvas.transform;
            }

            _root = UiElementFactory.CreatePanel(
                parent,
                "HologramBackdrop",
                new Color(0.01f, 0.04f, 0.06f, 0.72f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);

            (GameObject frameGo, Transform bodyRoot, UiPanelAnimator _) = UiElementFactory.CreateCrtWindow(
                _root.transform,
                "HologramWindow",
                "HOLOGRAM TERMINAL // K.A.I. UPLINK",
                980f,
                640f,
                Close,
                _titleFont,
                UiElementFactory.CyanAccentColor);

            _windowRect = frameGo.GetComponent<RectTransform>();
            _windowCg = frameGo.GetComponent<CanvasGroup>();
            if (_windowCg == null)
            {
                _windowCg = frameGo.AddComponent<CanvasGroup>();
            }

            Transform titleTf = frameGo.transform.Find("TopBar/WindowTitle");
            if (titleTf != null)
            {
                _headerTitleText = titleTf.GetComponent<TMP_Text>();
            }

            UiElementFactory.AddVerticalLayout(bodyRoot.gameObject, 10f, 4);

            // Phase 1: Hack Decrypting Screen
            _hackPhaseRoot = UiElementFactory.CreateCrtInsetBox(bodyRoot, "HackSequencePhase");
            LayoutElement hackL = _hackPhaseRoot.AddComponent<LayoutElement>();
            hackL.flexibleHeight = 1f;
            UiElementFactory.AddVerticalLayout(_hackPhaseRoot, 14f, 36);

            _hackStatusText = UiElementFactory.CreateText(
                _hackPhaseRoot.transform,
                "HackStatus",
                "K.A.I. ĐANG GIẢI MÃ DỮ LIỆU...",
                22f,
                TextAlignmentOptions.Center,
                UiElementFactory.CyanAccentColor,
                34f,
                _titleFont);
            _hackStatusText.fontStyle = FontStyles.Bold;

            // Progress bar row
            GameObject progRow = new GameObject("HackProgressRow");
            progRow.transform.SetParent(_hackPhaseRoot.transform, false);
            HorizontalLayoutGroup progH = progRow.AddComponent<HorizontalLayoutGroup>();
            progH.spacing = 12f;
            progH.childAlignment = TextAnchor.MiddleCenter;
            progH.childControlWidth = true;
            progH.childControlHeight = true;
            progH.childForceExpandWidth = false;
            progH.childForceExpandHeight = false;
            LayoutElement progRowL = progRow.AddComponent<LayoutElement>();
            progRowL.minHeight = 28f;
            progRowL.preferredHeight = 28f;

            GameObject barBg = UiElementFactory.CreatePanel(
                progRow.transform,
                "BarBg",
                new Color(0.06f, 0.14f, 0.20f, 1f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);
            LayoutElement barBgL = barBg.AddComponent<LayoutElement>();
            barBgL.minWidth = 560f;
            barBgL.preferredWidth = 660f;
            barBgL.flexibleWidth = 1f;
            barBgL.minHeight = 16f;
            barBgL.preferredHeight = 16f;

            GameObject barFill = UiElementFactory.CreatePanel(
                barBg.transform,
                "BarFill",
                UiElementFactory.CyanAccentColor,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);
            _hackProgressFill = barFill.GetComponent<Image>();
            _hackProgressFill.sprite = UiElementFactory.WhiteSprite;
            _hackProgressFill.type = Image.Type.Filled;
            _hackProgressFill.fillMethod = Image.FillMethod.Horizontal;
            _hackProgressFill.fillAmount = 0f;

            _hackPercentText = UiElementFactory.CreateText(
                progRow.transform,
                "Percent",
                "0%",
                18f,
                TextAlignmentOptions.MidlineRight,
                UiElementFactory.EmeraldPhosphorColor,
                26f,
                _monoFont);
            _hackPercentText.fontStyle = FontStyles.Bold;
            LayoutElement pctL = _hackPercentText.GetComponent<LayoutElement>();
            pctL.minWidth = 64f;
            pctL.preferredWidth = 64f;

            GameObject logBox = UiElementFactory.CreateCrtInsetBox(_hackPhaseRoot.transform, "HackLogBox");
            LayoutElement logBoxL = logBox.AddComponent<LayoutElement>();
            logBoxL.flexibleHeight = 1f;
            UiElementFactory.AddVerticalLayout(logBox, 4f, 18);

            _hackLogText = UiElementFactory.CreateText(
                logBox.transform,
                "HackLog",
                string.Empty,
                16f,
                TextAlignmentOptions.TopLeft,
                UiElementFactory.EmeraldPhosphorColor,
                200f,
                _monoFont);
            _hackLogText.GetComponent<LayoutElement>().flexibleHeight = 1f;

            // Phase 2: 2-Column Hologram File Browser
            _browserPhaseRoot = new GameObject("HologramBrowserPhase");
            _browserPhaseRoot.transform.SetParent(bodyRoot, false);
            LayoutElement browserL = _browserPhaseRoot.AddComponent<LayoutElement>();
            browserL.flexibleHeight = 1f;

            HorizontalLayoutGroup split = _browserPhaseRoot.AddComponent<HorizontalLayoutGroup>();
            split.spacing = 14f;
            split.childControlWidth = true;
            split.childControlHeight = true;
            split.childForceExpandWidth = false;
            split.childForceExpandHeight = true;

            // Left Column: File List
            GameObject leftCol = UiElementFactory.CreateCrtInsetBox(_browserPhaseRoot.transform, "FileListColumn");
            LayoutElement leftL = leftCol.AddComponent<LayoutElement>();
            leftL.minWidth = 285f;
            leftL.preferredWidth = 295f;

            VerticalLayoutGroup leftV = leftCol.AddComponent<VerticalLayoutGroup>();
            leftV.spacing = 8f;
            leftV.padding = new RectOffset(10, 10, 12, 12);
            leftV.childControlWidth = true;
            leftV.childControlHeight = true;
            leftV.childForceExpandWidth = true;
            leftV.childForceExpandHeight = false;

            UiElementFactory.CreateText(
                leftCol.transform,
                "FilesCaption",
                "> TỆP DỮ LIỆU PHÂN KHU",
                13f,
                TextAlignmentOptions.MidlineLeft,
                UiElementFactory.CyanAccentColor,
                20f,
                _monoFont);

            GameObject fileScrollObj = new GameObject("FileListScroll");
            fileScrollObj.transform.SetParent(leftCol.transform, false);
            fileScrollObj.AddComponent<RectTransform>();
            fileScrollObj.AddComponent<LayoutElement>().flexibleHeight = 1f;

            ScrollRect fileScroll = fileScrollObj.AddComponent<ScrollRect>();
            fileScroll.horizontal = false;
            fileScroll.vertical = true;
            fileScroll.movementType = ScrollRect.MovementType.Clamped;
            fileScroll.scrollSensitivity = 28f;

            GameObject fileVp = new GameObject("Viewport");
            fileVp.transform.SetParent(fileScrollObj.transform, false);
            RectTransform fileVpRt = fileVp.AddComponent<RectTransform>();
            fileVpRt.anchorMin = Vector2.zero;
            fileVpRt.anchorMax = Vector2.one;
            fileVpRt.offsetMin = Vector2.zero;
            fileVpRt.offsetMax = Vector2.zero;
            fileVp.AddComponent<RectMask2D>();
            fileScroll.viewport = fileVpRt;

            GameObject fileContent = new GameObject("Content");
            fileContent.transform.SetParent(fileVp.transform, false);
            RectTransform fileContentRt = fileContent.AddComponent<RectTransform>();
            fileContentRt.anchorMin = new Vector2(0f, 1f);
            fileContentRt.anchorMax = new Vector2(1f, 1f);
            fileContentRt.pivot = new Vector2(0.5f, 1f);
            fileContentRt.anchoredPosition = Vector2.zero;
            fileContentRt.sizeDelta = new Vector2(0f, 160f);

            VerticalLayoutGroup fileContentV = fileContent.AddComponent<VerticalLayoutGroup>();
            fileContentV.spacing = 6f;
            fileContentV.childControlWidth = true;
            fileContentV.childControlHeight = true;
            fileContentV.childForceExpandWidth = true;
            fileContentV.childForceExpandHeight = false;

            ContentSizeFitter fileFitter = fileContent.AddComponent<ContentSizeFitter>();
            fileFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fileFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            fileScroll.content = fileContentRt;
            _fileListContainer = fileContent.transform;

            // Right Column: Content Viewer
            GameObject rightCol = UiElementFactory.CreateCrtInsetBox(_browserPhaseRoot.transform, "FileViewerColumn");
            LayoutElement rightL = rightCol.AddComponent<LayoutElement>();
            rightL.flexibleWidth = 1f;

            VerticalLayoutGroup rightV = rightCol.AddComponent<VerticalLayoutGroup>();
            rightV.spacing = 8f;
            rightV.padding = new RectOffset(16, 16, 14, 14);
            rightV.childControlWidth = true;
            rightV.childControlHeight = true;
            rightV.childForceExpandWidth = true;
            rightV.childForceExpandHeight = false;

            _selectedFileNameText = UiElementFactory.CreateText(
                rightCol.transform,
                "SelectedFileName",
                "MA_CUA_PHAN_KHU.key",
                20f,
                TextAlignmentOptions.MidlineLeft,
                UiElementFactory.PhosphorAmberColor,
                28f,
                _monoFont);
            _selectedFileNameText.fontStyle = FontStyles.Bold;

            _selectedFileTagText = UiElementFactory.CreateText(
                rightCol.transform,
                "SelectedFileTag",
                "MÃ KHÓA AN NINH",
                13f,
                TextAlignmentOptions.MidlineLeft,
                UiElementFactory.MutedSlateColor,
                20f,
                _monoFont);

            GameObject viewScrollObj = new GameObject("ViewerScroll");
            viewScrollObj.transform.SetParent(rightCol.transform, false);
            viewScrollObj.AddComponent<RectTransform>();
            viewScrollObj.AddComponent<LayoutElement>().flexibleHeight = 1f;

            _viewerScroll = viewScrollObj.AddComponent<ScrollRect>();
            _viewerScroll.horizontal = false;
            _viewerScroll.vertical = true;
            _viewerScroll.movementType = ScrollRect.MovementType.Clamped;
            _viewerScroll.scrollSensitivity = 32f;

            GameObject viewVp = new GameObject("Viewport");
            viewVp.transform.SetParent(viewScrollObj.transform, false);
            RectTransform viewVpRt = viewVp.AddComponent<RectTransform>();
            viewVpRt.anchorMin = Vector2.zero;
            viewVpRt.anchorMax = Vector2.one;
            viewVpRt.offsetMin = Vector2.zero;
            viewVpRt.offsetMax = Vector2.zero;
            viewVp.AddComponent<RectMask2D>();
            _viewerScroll.viewport = viewVpRt;

            GameObject viewContent = new GameObject("Content");
            viewContent.transform.SetParent(viewVp.transform, false);
            RectTransform viewContentRt = viewContent.AddComponent<RectTransform>();
            viewContentRt.anchorMin = new Vector2(0f, 1f);
            viewContentRt.anchorMax = new Vector2(1f, 1f);
            viewContentRt.pivot = new Vector2(0.5f, 1f);
            viewContentRt.anchoredPosition = Vector2.zero;
            viewContentRt.sizeDelta = new Vector2(0f, 200f);

            VerticalLayoutGroup viewContentV = viewContent.AddComponent<VerticalLayoutGroup>();
            viewContentV.padding = new RectOffset(2, 6, 4, 10);
            viewContentV.childControlWidth = true;
            viewContentV.childControlHeight = true;
            viewContentV.childForceExpandWidth = true;
            viewContentV.childForceExpandHeight = false;

            ContentSizeFitter viewFitter = viewContent.AddComponent<ContentSizeFitter>();
            viewFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            viewFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _viewerScroll.content = viewContentRt;

            _selectedFileBodyText = UiElementFactory.CreateAutoHeightText(
                viewContent.transform,
                "SelectedFileBody",
                string.Empty,
                18f,
                TextAlignmentOptions.TopLeft,
                UiElementFactory.BoneCreamColor,
                _bodyFont);

            // Footer bar
            GameObject footerRow = new GameObject("HologramFooter");
            footerRow.transform.SetParent(bodyRoot, false);
            HorizontalLayoutGroup footH = footerRow.AddComponent<HorizontalLayoutGroup>();
            footH.spacing = 12f;
            footH.childAlignment = TextAnchor.MiddleLeft;
            footH.childControlWidth = true;
            footH.childControlHeight = true;
            footH.childForceExpandWidth = false;
            footH.childForceExpandHeight = false;
            LayoutElement footL = footerRow.AddComponent<LayoutElement>();
            footL.minHeight = 44f;
            footL.preferredHeight = 44f;

            TMP_Text syncHint = UiElementFactory.CreateText(
                footerRow.transform,
                "SyncHint",
                "Dữ liệu đã tự động đồng bộ về Walkie-Phone [J]  •  Nhấn [Esc] để ngắt kết nối",
                14f,
                TextAlignmentOptions.MidlineLeft,
                UiElementFactory.MutedSlateColor,
                32f,
                _bodyFont);
            syncHint.GetComponent<LayoutElement>().flexibleWidth = 1f;

            Button disconnectBtn = UiElementFactory.CreateButton(
                footerRow.transform,
                "BtnDisconnect",
                "NGẮT KẾT NỐI",
                UiElementFactory.CyanAccentColor,
                Close,
                height: 42f,
                fontSize: 16f,
                font: _titleFont);
            LayoutElement discL = disconnectBtn.GetComponent<LayoutElement>();
            discL.minWidth = 190f;
            discL.preferredWidth = 190f;
        }
    }
}
