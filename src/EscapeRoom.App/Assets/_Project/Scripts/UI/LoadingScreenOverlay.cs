using EscapeRoom.App.Bridge;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeRoom.App.UI
{
    /// <summary>
    /// Màn hình chờ bất đồng bộ dùng chung giữa Scene_MainMenu và Scene_Gameplay (DontDestroyOnLoad, sortingOrder = 100).
    /// Dark obsidian glass + cyan hairline accent, không hiển thị điểm số.
    /// </summary>
    public class LoadingScreenOverlay : MonoBehaviour
    {
        public static LoadingScreenOverlay Instance { get; private set; }

        [SerializeField] private TMP_FontAsset _titleFont;
        [SerializeField] private TMP_FontAsset _bodyFont;
        [SerializeField] private TMP_FontAsset _monoFont;
        [SerializeField] private Canvas _canvas;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private TMP_Text _chapterTitleText;
        [SerializeField] private TMP_Text _loreTitleText;
        [SerializeField] private TMP_Text _loreBodyText;
        [SerializeField] private TMP_Text _metaSummaryText;
        [SerializeField] private TMP_Text _progressPercentText;
        [SerializeField] private Image _progressFillBar;

        private GameObject _fullCardRoot;
        private GameObject _sectorBannerRoot;
        private TMP_Text _sectorBannerText;
        private ScrollRect _loreScroll;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureUiBuilt();
            HideImmediate();
        }

        public static LoadingScreenOverlay EnsureInstance()
        {
            if (Instance != null)
            {
                return Instance;
            }

            LoadingScreenOverlay existing = FindFirstObjectByType<LoadingScreenOverlay>();
            if (existing != null)
            {
                return existing;
            }

            GameObject obj = new GameObject("LoadingScreenOverlay");
            return obj.AddComponent<LoadingScreenOverlay>();
        }

        public void SetFonts(TMP_FontAsset titleFont, TMP_FontAsset bodyFont, TMP_FontAsset monoFont)
        {
            if (titleFont != null) _titleFont = titleFont;
            if (bodyFont != null) _bodyFont = bodyFont;
            if (monoFont != null) _monoFont = monoFont;
            ApplyFonts();
        }

        public void ShowForIntent(LoadIntent intent, LoadingInfo info)
        {
            EnsureUiBuilt();

            if (_canvas != null)
            {
                _canvas.gameObject.SetActive(true);
            }

            bool isSectorOnly = intent == LoadIntent.SectorTransition;
            if (_fullCardRoot != null)
            {
                _fullCardRoot.SetActive(!isSectorOnly);
            }

            if (_sectorBannerRoot != null)
            {
                _sectorBannerRoot.SetActive(isSectorOnly);
            }

            string chapter = !string.IsNullOrWhiteSpace(info?.ChapterTitle)
                ? info.ChapterTitle
                : (info?.LevelId ?? "BLACKSITE-09");

            if (isSectorOnly)
            {
                if (_sectorBannerText != null)
                {
                    _sectorBannerText.text = $"ĐANG CHUYỂN PHÂN KHU: {chapter}";
                }
            }
            else
            {
                if (_chapterTitleText != null)
                {
                    _chapterTitleText.text = $"CƠ SỞ NGẦM BLACKSITE-09 — {chapter}";
                }

                if (_loreTitleText != null)
                {
                    _loreTitleText.text = !string.IsNullOrWhiteSpace(info?.LoreTitle)
                        ? info.LoreTitle
                        : "Khởi tạo phân khu...";
                }

                if (_loreBodyText != null)
                {
                    _loreBodyText.text = !string.IsNullOrWhiteSpace(info?.LoreText)
                        ? info.LoreText
                        : "Đang giải mã dữ liệu kết cấu khu vực và hệ thống cảm biến an ninh.";
                }

                if (_metaSummaryText != null)
                {
                    string meta = intent == LoadIntent.SaveRestore && !string.IsNullOrWhiteSpace(info?.SaveSummary)
                        ? info.SaveSummary
                        : (info?.MetaSummary ?? string.Empty);
                    _metaSummaryText.text = meta;
                    _metaSummaryText.gameObject.SetActive(!string.IsNullOrWhiteSpace(meta));
                }

                if (_loreScroll != null)
                {
                    _loreScroll.verticalNormalizedPosition = 1f;
                }
            }

            SetProgress(0f);
        }

        public void SetProgress(float normalized)
        {
            float clamped = Mathf.Clamp01(normalized);
            if (_progressFillBar != null)
            {
                _progressFillBar.fillAmount = clamped;
            }

            if (_progressPercentText != null)
            {
                _progressPercentText.text = $"{Mathf.RoundToInt(clamped * 100f)}%";
            }
        }

        public void FadeIn(float duration)
        {
            EnsureUiBuilt();
            if (_canvas != null)
            {
                _canvas.gameObject.SetActive(true);
            }

            if (_canvasGroup == null)
            {
                return;
            }

            LeanTween.cancel(_canvasGroup.gameObject);
            _canvasGroup.blocksRaycasts = true;
            _canvasGroup.interactable = true;

            if (duration <= 0.01f)
            {
                _canvasGroup.alpha = 1f;
                return;
            }

            LeanTween.alphaCanvas(_canvasGroup, 1f, duration).setIgnoreTimeScale(true);
        }

        public void FadeOut(float duration)
        {
            if (_canvasGroup == null)
            {
                HideImmediate();
                return;
            }

            LeanTween.cancel(_canvasGroup.gameObject);
            if (duration <= 0.01f)
            {
                HideImmediate();
                return;
            }

            LeanTween.alphaCanvas(_canvasGroup, 0f, duration)
                .setIgnoreTimeScale(true)
                .setOnComplete(HideImmediate);
        }

        public void HideImmediate()
        {
            if (_canvasGroup != null)
            {
                LeanTween.cancel(_canvasGroup.gameObject);
                _canvasGroup.alpha = 0f;
                _canvasGroup.blocksRaycasts = false;
                _canvasGroup.interactable = false;
            }

            if (_canvas != null)
            {
                _canvas.gameObject.SetActive(false);
            }
        }

        private void EnsureUiBuilt()
        {
            if (_canvas != null && _canvasGroup != null)
            {
                return;
            }

            _canvas = UiElementFactory.CreateOverlayCanvas("LoadingScreen_Canvas", sortingOrder: 100);
            _canvas.transform.SetParent(transform, false);

            GameObject rootPanel = UiElementFactory.CreatePanel(
                _canvas.transform,
                "Backdrop",
                new Color(0.02f, 0.03f, 0.05f, 0.98f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);

            _canvasGroup = rootPanel.AddComponent<CanvasGroup>();
            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = false;

            TMP_FontAsset defaultFont = TMP_Settings.defaultFontAsset;
            TMP_FontAsset titleFont = _titleFont != null ? _titleFont : defaultFont;
            TMP_FontAsset bodyFont = _bodyFont != null ? _bodyFont : defaultFont;
            TMP_FontAsset monoFont = _monoFont != null ? _monoFont : bodyFont;

            _fullCardRoot = UiElementFactory.CreateGlassCard(rootPanel.transform, "LoadingCard", 860f, 520f, UiElementFactory.CyanAccentColor);
            UiElementFactory.AddVerticalLayout(_fullCardRoot, 14f, 34);

            _chapterTitleText = UiElementFactory.CreateText(
                _fullCardRoot.transform,
                "ChapterTitle",
                "CƠ SỞ NGẦM BLACKSITE-09",
                26f,
                TextAlignmentOptions.Center,
                UiElementFactory.CyanAccentColor,
                40f,
                titleFont);

            _loreTitleText = UiElementFactory.CreateText(
                _fullCardRoot.transform,
                "LoreTitle",
                string.Empty,
                21f,
                TextAlignmentOptions.Center,
                UiElementFactory.AmberAccentColor,
                34f,
                titleFont);

            GameObject loreBox = UiElementFactory.CreateCrtInsetBox(_fullCardRoot.transform, "LoreBox");
            LayoutElement loreLayout = loreBox.AddComponent<LayoutElement>();
            loreLayout.minHeight = 200f;
            loreLayout.preferredHeight = 200f;
            loreLayout.flexibleHeight = 1f;

            ScrollRect loreScroll = loreBox.AddComponent<ScrollRect>();
            loreScroll.horizontal = false;
            loreScroll.vertical = true;
            loreScroll.movementType = ScrollRect.MovementType.Clamped;
            loreScroll.scrollSensitivity = 30f;
            _loreScroll = loreScroll;

            GameObject loreViewport = new GameObject("Viewport");
            loreViewport.transform.SetParent(loreBox.transform, false);
            RectTransform vpRect = loreViewport.AddComponent<RectTransform>();
            vpRect.anchorMin = Vector2.zero;
            vpRect.anchorMax = Vector2.one;
            vpRect.offsetMin = new Vector2(20f, 16f);
            vpRect.offsetMax = new Vector2(-20f, -16f);
            loreViewport.AddComponent<RectMask2D>();
            loreScroll.viewport = vpRect;

            GameObject loreContent = new GameObject("Content");
            loreContent.transform.SetParent(loreViewport.transform, false);
            RectTransform contentRect = loreContent.AddComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(0f, 160f);

            VerticalLayoutGroup contentV = loreContent.AddComponent<VerticalLayoutGroup>();
            contentV.childControlWidth = true;
            contentV.childControlHeight = true;
            contentV.childForceExpandWidth = true;
            contentV.childForceExpandHeight = false;

            ContentSizeFitter contentFitter = loreContent.AddComponent<ContentSizeFitter>();
            contentFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            contentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            loreScroll.content = contentRect;

            _loreBodyText = UiElementFactory.CreateAutoHeightText(
                loreContent.transform,
                "LoreBody",
                string.Empty,
                19f,
                TextAlignmentOptions.TopLeft,
                new Color(0.88f, 0.91f, 0.96f, 1f),
                bodyFont);

            _metaSummaryText = UiElementFactory.CreateText(
                _fullCardRoot.transform,
                "MetaSummary",
                string.Empty,
                17f,
                TextAlignmentOptions.Center,
                new Color(0.28f, 0.95f, 0.65f, 1f),
                28f,
                monoFont);

            BuildProgressBar(_fullCardRoot.transform, monoFont);

            _sectorBannerRoot = UiElementFactory.CreateGlassCard(rootPanel.transform, "SectorBanner", 680f, 120f, UiElementFactory.CyanAccentColor);
            UiElementFactory.AddVerticalLayout(_sectorBannerRoot, 8f, 24);
            _sectorBannerText = UiElementFactory.CreateText(
                _sectorBannerRoot.transform,
                "SectorBannerText",
                "ĐANG CHUYỂN PHÂN KHU...",
                25f,
                TextAlignmentOptions.Center,
                UiElementFactory.CyanAccentColor,
                60f,
                titleFont);

            ApplyFonts();
        }

        private void ApplyFonts()
        {
            TMP_FontAsset defaultFont = TMP_Settings.defaultFontAsset;
            TMP_FontAsset titleFont = _titleFont != null ? _titleFont : defaultFont;
            TMP_FontAsset bodyFont = _bodyFont != null ? _bodyFont : defaultFont;
            TMP_FontAsset monoFont = _monoFont != null ? _monoFont : bodyFont;

            if (titleFont != null)
            {
                if (_chapterTitleText != null) _chapterTitleText.font = titleFont;
                if (_loreTitleText != null) _loreTitleText.font = titleFont;
                if (_sectorBannerText != null) _sectorBannerText.font = titleFont;
            }

            if (bodyFont != null)
            {
                if (_loreBodyText != null) _loreBodyText.font = bodyFont;
            }

            if (monoFont != null)
            {
                if (_metaSummaryText != null) _metaSummaryText.font = monoFont;
                if (_progressPercentText != null) _progressPercentText.font = monoFont;
            }
        }

        private void BuildProgressBar(Transform parent, TMP_FontAsset monoFont)
        {
            GameObject barRow = new GameObject("ProgressRow");
            barRow.transform.SetParent(parent, false);
            HorizontalLayoutGroup hLayout = barRow.AddComponent<HorizontalLayoutGroup>();
            hLayout.spacing = 14f;
            hLayout.childAlignment = TextAnchor.MiddleCenter;
            hLayout.childControlWidth = true;
            hLayout.childControlHeight = true;
            hLayout.childForceExpandWidth = false;
            hLayout.childForceExpandHeight = false;

            LayoutElement rowLayout = barRow.AddComponent<LayoutElement>();
            rowLayout.minHeight = 28f;
            rowLayout.preferredHeight = 28f;

            GameObject barBg = UiElementFactory.CreatePanel(
                barRow.transform,
                "ProgressBg",
                new Color(0.10f, 0.14f, 0.20f, 1f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);
            LayoutElement bgLayout = barBg.AddComponent<LayoutElement>();
            bgLayout.minWidth = 500f;
            bgLayout.preferredWidth = 680f;
            bgLayout.flexibleWidth = 1f;
            bgLayout.minHeight = 14f;
            bgLayout.preferredHeight = 14f;

            GameObject fillObj = UiElementFactory.CreatePanel(
                barBg.transform,
                "ProgressFill",
                UiElementFactory.CyanAccentColor,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);
            _progressFillBar = fillObj.GetComponent<Image>();
            _progressFillBar.sprite = UiElementFactory.WhiteSprite;
            _progressFillBar.type = Image.Type.Filled;
            _progressFillBar.fillMethod = Image.FillMethod.Horizontal;
            _progressFillBar.fillAmount = 0f;

            _progressPercentText = UiElementFactory.CreateText(
                barRow.transform,
                "ProgressPercent",
                "0%",
                18f,
                TextAlignmentOptions.MidlineRight,
                Color.white,
                28f,
                monoFont);
            LayoutElement pctLayout = _progressPercentText.GetComponent<LayoutElement>();
            pctLayout.minWidth = 72f;
            pctLayout.preferredWidth = 72f;
        }
    }
}
