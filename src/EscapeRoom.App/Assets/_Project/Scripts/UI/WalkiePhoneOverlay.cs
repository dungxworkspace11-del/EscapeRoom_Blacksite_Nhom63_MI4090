using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using EscapeRoom.App.Audio;
using EscapeRoom.App.Bridge;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeRoom.App.UI
{
    /// <summary>
    /// Giao diện Điện thoại Walkie-Phone cầm tay [J] thay thế hoàn toàn Sổ tay giấy cũ.
    /// Gồm 3 tab: DỮ LIỆU ĐÃ HACK (LV01..LV10), HƯỚNG DẪN (từ máy tính Phòng 1), và NHẬT KÝ K.A.I.
    /// </summary>
    public class WalkiePhoneOverlay : MonoBehaviour
    {
        private enum PhoneTab
        {
            HackedData = 0,
            Guide = 1,
            KaiLog = 2
        }

        private const int MaxKaiLogEntries = 40;
        private static readonly string[] AllSectorIds =
        {
            "LV01", "LV02", "LV03", "LV04", "LV05",
            "LV06", "LV07", "LV08", "LV09", "LV10"
        };

        public event Action OnClosed;

        [SerializeField] private TMP_FontAsset _titleFont;
        [SerializeField] private TMP_FontAsset _bodyFont;
        [SerializeField] private TMP_FontAsset _monoFont;

        private GameObject _root;
        private RectTransform _phoneRect;
        private CanvasGroup _phoneCg;
        private TMP_Text _statusSectorText;

        private MenuButtonHoverFx _tabDataFx;
        private MenuButtonHoverFx _tabGuideFx;
        private MenuButtonHoverFx _tabLogFx;

        private GameObject _dataTabRoot;
        private Transform _sectorListContainer;
        private TMP_Text _dataHeaderText;
        private TMP_Text _dataBodyText;
        private ScrollRect _dataBodyScroll;

        private GameObject _guideTabRoot;
        private TMP_Text _guideBodyText;
        private ScrollRect _guideScroll;

        private GameObject _logTabRoot;
        private TMP_Text _logBodyText;
        private ScrollRect _logScroll;

        private readonly Dictionary<string, LevelLoreEntry> _loreByLevel = new Dictionary<string, LevelLoreEntry>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, MenuButtonHoverFx> _sectorBtnFx = new Dictionary<string, MenuButtonHoverFx>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _kaiLogs = new List<string>();

        private PhoneTab _activeTab = PhoneTab.HackedData;
        private string _currentLevelId = "LV01";
        private string _selectedSectorId = "LV01";
        private Coroutine _slideCoroutine;
        private bool _isOpen;

        public bool IsOpen => _isOpen;

        private void Awake()
        {
            BuildUi();
            SetVisibleImmediate(false);
        }

        private void OnDisable()
        {
            if (_slideCoroutine != null)
            {
                StopCoroutine(_slideCoroutine);
                _slideCoroutine = null;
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

        public void SetLoreEntries(IReadOnlyList<LevelLoreEntry> entries)
        {
            _loreByLevel.Clear();
            if (entries != null)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    LevelLoreEntry e = entries[i];
                    if (e != null && !string.IsNullOrWhiteSpace(e.LevelId))
                    {
                        _loreByLevel[e.LevelId.Trim().ToUpperInvariant()] = e;
                    }
                }
            }

            if (_isOpen && _activeTab == PhoneTab.HackedData)
            {
                RebuildSectorList();
                SelectSector(_selectedSectorId);
            }
        }

        public void AppendKaiLog(string speaker, string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            string who = string.IsNullOrWhiteSpace(speaker) ? "K.A.I." : speaker.Trim();
            string stamp = DateTime.Now.ToString("HH:mm:ss");
            _kaiLogs.Add($"<color=#38BDF8>[{stamp}] {who}:</color>\n{message.Trim()}");

            while (_kaiLogs.Count > MaxKaiLogEntries)
            {
                _kaiLogs.RemoveAt(0);
            }

            if (_isOpen && _activeTab == PhoneTab.KaiLog)
            {
                RefreshKaiLogView();
            }
        }

        public void Open(string currentLevelId = "")
        {
            if (_root == null)
            {
                BuildUi();
            }

            if (!string.IsNullOrWhiteSpace(currentLevelId))
            {
                _currentLevelId = currentLevelId.Trim().ToUpperInvariant();
                _selectedSectorId = _currentLevelId;
            }

            if (_statusSectorText != null)
            {
                _statusSectorText.text = $"PHÂN KHU: {_currentLevelId}  |  [J] / [Esc] Cất thiết bị";
            }

            _isOpen = true;
            _root.SetActive(true);
            SwitchTab(_activeTab);

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayPhoneToggle(opening: true);
            }

            if (_slideCoroutine != null)
            {
                StopCoroutine(_slideCoroutine);
            }
            _slideCoroutine = StartCoroutine(SlideCoroutine(opening: true));
        }

        public void Close()
        {
            if (!_isOpen)
            {
                return;
            }

            _isOpen = false;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayPhoneToggle(opening: false);
            }

            if (_slideCoroutine != null)
            {
                StopCoroutine(_slideCoroutine);
                _slideCoroutine = null;
            }

            SetVisibleImmediate(false);
            OnClosed?.Invoke();
        }

        private IEnumerator SlideCoroutine(bool opening)
        {
            if (_phoneRect == null || _phoneCg == null)
            {
                yield break;
            }

            const float duration = 0.22f;
            float elapsed = 0f;
            float startY = opening ? -180f : 0f;
            float endY = opening ? 0f : -180f;
            float startA = opening ? 0f : 1f;
            float endA = opening ? 1f : 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                _phoneRect.anchoredPosition = new Vector2(0f, Mathf.Lerp(startY, endY, eased));
                _phoneCg.alpha = Mathf.Lerp(startA, endA, eased);
                yield return null;
            }

            _phoneRect.anchoredPosition = new Vector2(0f, endY);
            _phoneCg.alpha = endA;
            _slideCoroutine = null;
        }

        private void SwitchTab(PhoneTab tab)
        {
            _activeTab = tab;

            if (_tabDataFx != null) _tabDataFx.SetSelected(tab == PhoneTab.HackedData);
            if (_tabGuideFx != null) _tabGuideFx.SetSelected(tab == PhoneTab.Guide);
            if (_tabLogFx != null) _tabLogFx.SetSelected(tab == PhoneTab.KaiLog);

            if (_dataTabRoot != null) _dataTabRoot.SetActive(tab == PhoneTab.HackedData);
            if (_guideTabRoot != null) _guideTabRoot.SetActive(tab == PhoneTab.Guide);
            if (_logTabRoot != null) _logTabRoot.SetActive(tab == PhoneTab.KaiLog);

            if (tab == PhoneTab.HackedData)
            {
                RebuildSectorList();
                SelectSector(_selectedSectorId);
            }
            else if (tab == PhoneTab.Guide)
            {
                RefreshGuideView();
            }
            else
            {
                RefreshKaiLogView();
            }
        }

        private void RebuildSectorList()
        {
            if (_sectorListContainer == null)
            {
                return;
            }

            _sectorBtnFx.Clear();
            for (int i = _sectorListContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(_sectorListContainer.GetChild(i).gameObject);
            }

            for (int i = 0; i < AllSectorIds.Length; i++)
            {
                string sectorId = AllSectorIds[i];
                bool hacked = GameLaunchContext.IsLevelHacked(sectorId);

                string label = hacked
                    ? $"{sectorId}  [ĐÃ HACK]"
                    : $"{sectorId}  [CHƯA GIẢI MÃ]";

                Button btn = UiElementFactory.CreateRpgButton(
                    _sectorListContainer,
                    $"PhoneSector_{sectorId}",
                    label,
                    () =>
                    {
                        if (AudioManager.Instance != null) AudioManager.Instance.PlayUiClick();
                        SelectSector(sectorId);
                    },
                    _monoFont,
                    height: 42f,
                    fontSize: 14f);

                if (!hacked)
                {
                    Transform lblTf = btn.transform.Find("Label");
                    if (lblTf != null)
                    {
                        TMP_Text t = lblTf.GetComponent<TMP_Text>();
                        if (t != null) t.color = UiElementFactory.MutedSlateColor;
                    }
                }

                MenuButtonHoverFx fx = btn.GetComponent<MenuButtonHoverFx>();
                if (fx != null)
                {
                    _sectorBtnFx[sectorId] = fx;
                }
            }
        }

        private void SelectSector(string sectorId)
        {
            if (string.IsNullOrWhiteSpace(sectorId))
            {
                sectorId = "LV01";
            }

            _selectedSectorId = sectorId.Trim().ToUpperInvariant();
            foreach (KeyValuePair<string, MenuButtonHoverFx> pair in _sectorBtnFx)
            {
                if (pair.Value != null)
                {
                    pair.Value.SetSelected(string.Equals(pair.Key, _selectedSectorId, StringComparison.OrdinalIgnoreCase));
                }
            }

            bool hacked = GameLaunchContext.IsLevelHacked(_selectedSectorId);
            if (!hacked)
            {
                if (_dataHeaderText != null)
                {
                    _dataHeaderText.text = $"[{_selectedSectorId}] CHƯA GIẢI MÃ";
                    _dataHeaderText.color = UiElementFactory.MutedSlateColor;
                }

                if (_dataBodyText != null)
                {
                    _dataBodyText.text = $"Thiết bị chưa nhận được dữ liệu từ máy tính phân khu {_selectedSectorId}.\n\nHãy tìm máy tính trong phòng và nhấn [E] để K.A.I. hack hệ thống và tải mã cửa về Walkie-Phone.";
                }

                if (_dataBodyScroll != null) _dataBodyScroll.verticalNormalizedPosition = 1f;
                return;
            }

            _loreByLevel.TryGetValue(_selectedSectorId, out LevelLoreEntry lore);
            string title = lore != null && !string.IsNullOrWhiteSpace(lore.LoreTitle)
                ? lore.LoreTitle
                : $"HỒ SƠ PHÂN KHU {_selectedSectorId}";

            if (_dataHeaderText != null)
            {
                _dataHeaderText.text = $"[{_selectedSectorId}] {title}";
                _dataHeaderText.color = UiElementFactory.EmeraldPhosphorColor;
            }

            StringBuilder sb = new StringBuilder();
            if (lore != null && !string.IsNullOrWhiteSpace(lore.ClueText))
            {
                sb.AppendLine("<color=#F2B84B><b>[MÃ CỬA & GỢI Ý GIẢI MÃ]</b></color>");
                sb.AppendLine(LockTextLocalizer.Localize(lore.ClueText));
                sb.AppendLine();
            }

            if (lore != null && !string.IsNullOrWhiteSpace(lore.LoreText))
            {
                sb.AppendLine("<color=#22D3EE><b>[HỒ SƠ PHÂN KHU]</b></color>");
                sb.AppendLine(lore.LoreText);
                sb.AppendLine();
            }

            List<GameTextCatalog.TerminalFileEntry> terminalFiles = GameTextCatalog.GetLevelTerminalFiles(_selectedSectorId);
            if (terminalFiles != null && terminalFiles.Count > 0)
            {
                for (int i = 0; i < terminalFiles.Count; i++)
                {
                    GameTextCatalog.TerminalFileEntry f = terminalFiles[i];
                    if (f == null) continue;
                    sb.AppendLine($"<color=#34D399><b>[TỆP: {f.FileName}]</b></color>");
                    sb.AppendLine(f.Content ?? string.Empty);
                    sb.AppendLine();
                }
            }

            if (_dataBodyText != null)
            {
                _dataBodyText.text = sb.Length > 0
                    ? sb.ToString().TrimEnd()
                    : "Đã giải mã phân khu nhưng chưa có tệp bổ sung.";
            }

            if (_dataBodyScroll != null)
            {
                _dataBodyScroll.verticalNormalizedPosition = 1f;
            }
        }

        private void RefreshGuideView()
        {
            if (_guideBodyText == null)
            {
                return;
            }

            bool unlocked = GameLaunchContext.HackedRoom1Guide || GameLaunchContext.IsLevelHacked("LV01");
            if (!unlocked)
            {
                _guideBodyText.text = "<color=#F2B84B><b>[CHƯA MỞ KHÓA CẨM NANG THOÁT HIỂM]</b></color>\n\nHãy tiến lại gần máy tính trên bàn trực ở Phân khu A1 (LV01) và nhấn [E] để K.A.I. hack mạng lưới cơ sở và tải cẩm nang hướng dẫn về Walkie-Phone.";
            }
            else
            {
                List<GameTextCatalog.TerminalFileEntry> pages = GameTextCatalog.GetWalkiePhoneGuide();
                if (pages == null || pages.Count == 0)
                {
                    _guideBodyText.text = "Đã đồng bộ hệ thống. Di chuyển bằng WASD, nhấn [E] tương tác bảng khóa/máy tính, [H] hỏi gợi ý K.A.I., [J] mở Walkie-Phone.";
                }
                else
                {
                    StringBuilder sb = new StringBuilder();
                    for (int i = 0; i < pages.Count; i++)
                    {
                        GameTextCatalog.TerminalFileEntry p = pages[i];
                        if (p == null) continue;
                        if (sb.Length > 0) sb.AppendLine("\n");
                        string tag = string.IsNullOrWhiteSpace(p.Tag) ? string.Empty : $"  <color=#94A3B8>// {p.Tag}</color>";
                        sb.AppendLine($"<color=#22D3EE><b>{p.FileName}</b></color>{tag}");
                        sb.Append(p.Content ?? string.Empty);
                    }
                    _guideBodyText.text = sb.ToString();
                }
            }

            if (_guideScroll != null)
            {
                _guideScroll.verticalNormalizedPosition = 1f;
            }
        }

        private void RefreshKaiLogView()
        {
            if (_logBodyText == null)
            {
                return;
            }

            if (_kaiLogs.Count == 0)
            {
                _logBodyText.text = "Chưa có bản ghi tín hiệu K.A.I. nào trong phiên này.\nNhấn [H] trong lúc chơi để liên lạc trực tiếp với K.A.I.";
            }
            else
            {
                StringBuilder sb = new StringBuilder();
                for (int i = _kaiLogs.Count - 1; i >= 0; i--)
                {
                    if (sb.Length > 0) sb.AppendLine("\n");
                    sb.Append(_kaiLogs[i]);
                }
                _logBodyText.text = sb.ToString();
            }

            if (_logScroll != null)
            {
                _logScroll.verticalNormalizedPosition = 1f;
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
                Canvas canvas = UiElementFactory.CreateOverlayCanvas("WalkiePhone_Canvas", sortingOrder: 36);
                canvas.transform.SetParent(transform, false);
                parent = canvas.transform;
            }

            _root = UiElementFactory.CreatePanel(
                parent,
                "WalkiePhoneBackdrop",
                new Color(0.015f, 0.025f, 0.035f, 0.78f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);

            (GameObject frameGo, Transform bodyRoot, UiPanelAnimator _) = UiElementFactory.CreateCrtWindow(
                _root.transform,
                "WalkiePhoneFrame",
                "WALKIE-PHONE // K.A.I. TACTICAL HANDSET",
                1020f,
                660f,
                Close,
                _titleFont,
                UiElementFactory.CyanAccentColor);

            _phoneRect = frameGo.GetComponent<RectTransform>();
            _phoneCg = frameGo.GetComponent<CanvasGroup>();
            if (_phoneCg == null)
            {
                _phoneCg = frameGo.AddComponent<CanvasGroup>();
            }

            UiElementFactory.AddVerticalLayout(bodyRoot.gameObject, 10f, 4);

            // Top Device Status Strip (Signal + Sector + Battery)
            GameObject statusStrip = UiElementFactory.CreateCrtInsetBox(bodyRoot, "DeviceStatusStrip", 36f);
            HorizontalLayoutGroup statusH = statusStrip.AddComponent<HorizontalLayoutGroup>();
            statusH.spacing = 14f;
            statusH.padding = new RectOffset(14, 14, 4, 4);
            statusH.childAlignment = TextAnchor.MiddleLeft;
            statusH.childControlWidth = true;
            statusH.childControlHeight = true;
            statusH.childForceExpandWidth = false;
            statusH.childForceExpandHeight = false;

            TMP_Text sigTxt = UiElementFactory.CreateText(statusStrip.transform, "Signal", "[||||] K.A.I. LINK: ONLINE", 13f, TextAlignmentOptions.MidlineLeft, UiElementFactory.EmeraldPhosphorColor, 22f, _monoFont);
            sigTxt.fontStyle = FontStyles.Bold;
            sigTxt.GetComponent<LayoutElement>().minWidth = 230f;

            _statusSectorText = UiElementFactory.CreateText(statusStrip.transform, "Sector", "PHÂN KHU: LV01  |  [J] / [Esc] Cất thiết bị", 13f, TextAlignmentOptions.Center, UiElementFactory.PhosphorAmberColor, 22f, _monoFont);
            _statusSectorText.GetComponent<LayoutElement>().flexibleWidth = 1f;

            TMP_Text batTxt = UiElementFactory.CreateText(statusStrip.transform, "Battery", "BAT 94%", 13f, TextAlignmentOptions.MidlineRight, UiElementFactory.CyanAccentColor, 22f, _monoFont);
            batTxt.fontStyle = FontStyles.Bold;
            batTxt.GetComponent<LayoutElement>().minWidth = 90f;

            // 3 Navigation Tabs
            GameObject tabRow = new GameObject("PhoneTabsRow");
            tabRow.transform.SetParent(bodyRoot, false);
            HorizontalLayoutGroup tabH = tabRow.AddComponent<HorizontalLayoutGroup>();
            tabH.spacing = 10f;
            tabH.childControlWidth = true;
            tabH.childControlHeight = true;
            tabH.childForceExpandWidth = true;
            tabH.childForceExpandHeight = false;
            LayoutElement tabRowL = tabRow.AddComponent<LayoutElement>();
            tabRowL.minHeight = 44f;
            tabRowL.preferredHeight = 44f;

            Button tabDataBtn = UiElementFactory.CreateRpgButton(tabRow.transform, "TabHackedData", "DỮ LIỆU ĐÃ HACK", () => { PlayClick(); SwitchTab(PhoneTab.HackedData); }, _titleFont, height: 44f, fontSize: 16f);
            Button tabGuideBtn = UiElementFactory.CreateRpgButton(tabRow.transform, "TabGuide", "HƯỚNG DẪN", () => { PlayClick(); SwitchTab(PhoneTab.Guide); }, _titleFont, height: 44f, fontSize: 16f);
            Button tabLogBtn = UiElementFactory.CreateRpgButton(tabRow.transform, "TabKaiLog", "NHẬT KÝ K.A.I.", () => { PlayClick(); SwitchTab(PhoneTab.KaiLog); }, _titleFont, height: 44f, fontSize: 16f);

            _tabDataFx = tabDataBtn.GetComponent<MenuButtonHoverFx>();
            _tabGuideFx = tabGuideBtn.GetComponent<MenuButtonHoverFx>();
            _tabLogFx = tabLogBtn.GetComponent<MenuButtonHoverFx>();

            // Tab 1: Hacked Data (2-column)
            BuildHackedDataTab(bodyRoot);

            // Tab 2: Guide (scrollable)
            BuildSingleScrollTab(bodyRoot, "GuideTabRoot", out _guideTabRoot, out _guideScroll, out _guideBodyText);

            // Tab 3: K.A.I. Log (scrollable)
            BuildSingleScrollTab(bodyRoot, "KaiLogTabRoot", out _logTabRoot, out _logScroll, out _logBodyText);
        }

        private void BuildHackedDataTab(Transform parent)
        {
            _dataTabRoot = new GameObject("HackedDataTabRoot");
            _dataTabRoot.transform.SetParent(parent, false);
            _dataTabRoot.AddComponent<LayoutElement>().flexibleHeight = 1f;

            HorizontalLayoutGroup split = _dataTabRoot.AddComponent<HorizontalLayoutGroup>();
            split.spacing = 14f;
            split.childControlWidth = true;
            split.childControlHeight = true;
            split.childForceExpandWidth = false;
            split.childForceExpandHeight = true;

            // Left: Sector list
            GameObject leftBox = UiElementFactory.CreateCrtInsetBox(_dataTabRoot.transform, "SectorListBox");
            LayoutElement leftL = leftBox.AddComponent<LayoutElement>();
            leftL.minWidth = 275f;
            leftL.preferredWidth = 285f;

            ScrollRect listScroll = leftBox.AddComponent<ScrollRect>();
            listScroll.horizontal = false;
            listScroll.vertical = true;
            listScroll.movementType = ScrollRect.MovementType.Clamped;
            listScroll.scrollSensitivity = 30f;

            GameObject listVp = new GameObject("Viewport");
            listVp.transform.SetParent(leftBox.transform, false);
            RectTransform listVpRt = listVp.AddComponent<RectTransform>();
            listVpRt.anchorMin = Vector2.zero;
            listVpRt.anchorMax = Vector2.one;
            listVpRt.offsetMin = new Vector2(10f, 10f);
            listVpRt.offsetMax = new Vector2(-10f, -10f);
            listVp.AddComponent<RectMask2D>();
            listScroll.viewport = listVpRt;

            GameObject listContent = new GameObject("Content");
            listContent.transform.SetParent(listVp.transform, false);
            RectTransform listContentRt = listContent.AddComponent<RectTransform>();
            listContentRt.anchorMin = new Vector2(0f, 1f);
            listContentRt.anchorMax = new Vector2(1f, 1f);
            listContentRt.pivot = new Vector2(0.5f, 1f);
            listContentRt.anchoredPosition = Vector2.zero;
            listContentRt.sizeDelta = new Vector2(0f, 200f);

            VerticalLayoutGroup listV = listContent.AddComponent<VerticalLayoutGroup>();
            listV.spacing = 6f;
            listV.childControlWidth = true;
            listV.childControlHeight = true;
            listV.childForceExpandWidth = true;
            listV.childForceExpandHeight = false;

            ContentSizeFitter listFitter = listContent.AddComponent<ContentSizeFitter>();
            listFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            listFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            listScroll.content = listContentRt;
            _sectorListContainer = listContent.transform;

            // Right: Detail viewer
            GameObject rightBox = UiElementFactory.CreateCrtInsetBox(_dataTabRoot.transform, "SectorDetailBox");
            rightBox.AddComponent<LayoutElement>().flexibleWidth = 1f;

            VerticalLayoutGroup rightV = rightBox.AddComponent<VerticalLayoutGroup>();
            rightV.spacing = 10f;
            rightV.padding = new RectOffset(16, 16, 14, 14);
            rightV.childControlWidth = true;
            rightV.childControlHeight = true;
            rightV.childForceExpandWidth = true;
            rightV.childForceExpandHeight = false;

            _dataHeaderText = UiElementFactory.CreateText(rightBox.transform, "DetailHeader", "[LV01]", 20f, TextAlignmentOptions.MidlineLeft, UiElementFactory.EmeraldPhosphorColor, 28f, _titleFont);
            _dataHeaderText.fontStyle = FontStyles.Bold;

            GameObject scrollObj = new GameObject("DetailScroll");
            scrollObj.transform.SetParent(rightBox.transform, false);
            scrollObj.AddComponent<RectTransform>();
            scrollObj.AddComponent<LayoutElement>().flexibleHeight = 1f;

            _dataBodyScroll = scrollObj.AddComponent<ScrollRect>();
            _dataBodyScroll.horizontal = false;
            _dataBodyScroll.vertical = true;
            _dataBodyScroll.movementType = ScrollRect.MovementType.Clamped;
            _dataBodyScroll.scrollSensitivity = 32f;

            GameObject vp = new GameObject("Viewport");
            vp.transform.SetParent(scrollObj.transform, false);
            RectTransform vpRt = vp.AddComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = Vector2.zero;
            vpRt.offsetMax = Vector2.zero;
            vp.AddComponent<RectMask2D>();
            _dataBodyScroll.viewport = vpRt;

            GameObject content = new GameObject("Content");
            content.transform.SetParent(vp.transform, false);
            RectTransform contentRt = content.AddComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = new Vector2(0f, 200f);

            VerticalLayoutGroup contentV = content.AddComponent<VerticalLayoutGroup>();
            contentV.padding = new RectOffset(2, 6, 2, 10);
            contentV.childControlWidth = true;
            contentV.childControlHeight = true;
            contentV.childForceExpandWidth = true;
            contentV.childForceExpandHeight = false;

            ContentSizeFitter fitter = content.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _dataBodyScroll.content = contentRt;

            _dataBodyText = UiElementFactory.CreateAutoHeightText(content.transform, "DetailBody", string.Empty, 17f, TextAlignmentOptions.TopLeft, UiElementFactory.BoneCreamColor, _bodyFont);
        }

        private void BuildSingleScrollTab(Transform parent, string name, out GameObject tabRoot, out ScrollRect scrollRect, out TMP_Text bodyText)
        {
            tabRoot = UiElementFactory.CreateCrtInsetBox(parent, name);
            tabRoot.AddComponent<LayoutElement>().flexibleHeight = 1f;

            scrollRect = tabRoot.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 32f;

            GameObject vp = new GameObject("Viewport");
            vp.transform.SetParent(tabRoot.transform, false);
            RectTransform vpRt = vp.AddComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = new Vector2(20f, 16f);
            vpRt.offsetMax = new Vector2(-20f, -16f);
            vp.AddComponent<RectMask2D>();
            scrollRect.viewport = vpRt;

            GameObject content = new GameObject("Content");
            content.transform.SetParent(vp.transform, false);
            RectTransform contentRt = content.AddComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = new Vector2(0f, 200f);

            VerticalLayoutGroup contentV = content.AddComponent<VerticalLayoutGroup>();
            contentV.padding = new RectOffset(2, 6, 4, 12);
            contentV.childControlWidth = true;
            contentV.childControlHeight = true;
            contentV.childForceExpandWidth = true;
            contentV.childForceExpandHeight = false;

            ContentSizeFitter fitter = content.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scrollRect.content = contentRt;

            bodyText = UiElementFactory.CreateAutoHeightText(content.transform, "TabBody", string.Empty, 17f, TextAlignmentOptions.TopLeft, UiElementFactory.BoneCreamColor, _bodyFont);
            tabRoot.SetActive(false);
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
