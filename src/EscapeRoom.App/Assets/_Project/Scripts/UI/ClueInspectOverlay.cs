using System;
using EscapeRoom.App.Audio;
using EscapeRoom.App.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeRoom.App.UI
{
    /// <summary>
    /// Modal soi tờ ghi chú manh mối phong cách Giấy Kẻ Lò Xo (Ảnh 7/8) đặt trong Khung Sắt Tán Đinh RPG (Ảnh 9).
    /// Thực thi IInteractableModal (Seam #1) kèm hoạt ảnh rút giấy PaperSlide.
    /// </summary>
    public class ClueInspectOverlay : MonoBehaviour, IInteractableModal
    {
        public event Action OnClosed;

        [SerializeField] private TMP_FontAsset _titleFont;
        [SerializeField] private TMP_FontAsset _bodyFont;

        private GameObject _root;
        private UiPanelAnimator _animator;
        private ScrollRect _scrollRect;
        private GameObject _clueBox;
        private TMP_Text _windowTitleText;
        private TMP_Text _titleText;
        private TMP_Text _subtitleText;
        private TMP_Text _bodyText;
        private TMP_Text _clueText;
        private TMP_Text _autoSaveNoteHintText;
        private TMP_Text _closeButtonLabelText;
        private bool _isOpen;

        public bool IsOpen => _isOpen;

        private void Awake()
        {
            BuildUi();
            SetOpenImmediate(false);
        }

        public void SetFonts(TMP_FontAsset titleFont, TMP_FontAsset bodyFont)
        {
            if (titleFont != null) _titleFont = titleFont;
            if (bodyFont != null) _bodyFont = bodyFont;
            ApplyFontsToTexts();
        }

        public void BuildIntoParent(Transform parent)
        {
            if (_root == null)
            {
                BuildUi(parent);
                SetOpenImmediate(false);
            }
            else if (parent != null && _root.transform.parent != parent)
            {
                _root.transform.SetParent(parent, false);
            }
        }

        public void Open(InteractableModalContext context)
        {
            if (_root == null)
            {
                BuildUi();
            }

            if (context != null)
            {
                if (_titleText != null)
                {
                    _titleText.text = string.IsNullOrWhiteSpace(context.Title)
                        ? "HỒ SƠ PHÂN KHU BLACKSITE-09"
                        : context.Title;
                }

                if (_subtitleText != null)
                {
                    _subtitleText.text = context.Subtitle ?? string.Empty;
                    _subtitleText.gameObject.SetActive(!string.IsNullOrWhiteSpace(context.Subtitle));
                }

                if (_bodyText != null)
                {
                    _bodyText.text = context.BodyText ?? string.Empty;
                    _bodyText.gameObject.SetActive(!string.IsNullOrWhiteSpace(context.BodyText));
                }

                if (_clueText != null)
                {
                    bool hasClue = !string.IsNullOrWhiteSpace(context.ClueText);
                    _clueText.text = hasClue
                        ? $"<b>[MANH MỐI GIẢI MÃ]</b>\n{context.ClueText}"
                        : string.Empty;
                    _clueText.gameObject.SetActive(hasClue);
                    if (_clueBox != null)
                    {
                        _clueBox.SetActive(hasClue);
                    }
                }
            }

            if (_scrollRect != null)
            {
                _scrollRect.verticalNormalizedPosition = 1f;
            }

            _isOpen = true;
            _root.SetActive(true);
            if (_animator != null)
            {
                _animator.PlayShow();
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayUiClick();
            }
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
                AudioManager.Instance.PlayUiClick();
            }

            if (_animator != null && _root != null && _root.activeInHierarchy)
            {
                _animator.PlayHide(() =>
                {
                    if (!_isOpen)
                    {
                        SetOpenImmediate(false);
                    }
                    OnClosed?.Invoke();
                });
            }
            else
            {
                SetOpenImmediate(false);
                OnClosed?.Invoke();
            }
        }

        private void SetOpenImmediate(bool isOpen)
        {
            _isOpen = isOpen;
            if (_root != null && _root.activeSelf != isOpen)
            {
                _root.SetActive(isOpen);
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
                Canvas canvas = UiElementFactory.CreateOverlayCanvas("ClueInspect_Canvas", sortingOrder: 35);
                canvas.transform.SetParent(transform, false);
                parent = canvas.transform;
            }

            _root = UiElementFactory.CreatePanel(
                parent,
                "ClueInspectBackdrop",
                new Color(0.02f, 0.02f, 0.03f, 0.80f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);

            (GameObject frameGo, Transform bodyRoot, UiPanelAnimator animator) = UiElementFactory.CreateCrtWindow(
                _root.transform,
                "ClueInspectFrame",
                "MÁY TRẠM DỮ LIỆU // TERMINAL READOUT",
                840f,
                590f,
                Close,
                _titleFont,
                UiElementFactory.CyanAccentColor);
            _animator = animator;
            Transform winTitleTf = frameGo.transform.Find("TopBar/WindowTitle");
            if (winTitleTf != null)
            {
                _windowTitleText = winTitleTf.GetComponent<TMP_Text>();
            }

            UiElementFactory.AddVerticalLayout(bodyRoot.gameObject, 12f, 4);

            // Cyber Terminal Screen with ScrollRect + ContentSizeFitter (zero clipping or border overlap)
            GameObject screenBox = UiElementFactory.CreateCrtInsetBox(bodyRoot, "TerminalScreenInset");
            LayoutElement screenLayout = screenBox.AddComponent<LayoutElement>();
            screenLayout.minHeight = 400f;
            screenLayout.preferredHeight = 420f;
            screenLayout.flexibleHeight = 1f;

            ScrollRect scroll = screenBox.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 32f;
            _scrollRect = scroll;

            GameObject viewportObj = new GameObject("Viewport");
            viewportObj.transform.SetParent(screenBox.transform, false);
            RectTransform vpRect = viewportObj.AddComponent<RectTransform>();
            vpRect.anchorMin = Vector2.zero;
            vpRect.anchorMax = Vector2.one;
            vpRect.offsetMin = new Vector2(18f, 16f);
            vpRect.offsetMax = new Vector2(-18f, -16f);
            viewportObj.AddComponent<RectMask2D>();
            scroll.viewport = vpRect;

            GameObject contentObj = new GameObject("Content");
            contentObj.transform.SetParent(viewportObj.transform, false);
            RectTransform contentRect = contentObj.AddComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(0f, 200f);

            VerticalLayoutGroup contentV = contentObj.AddComponent<VerticalLayoutGroup>();
            contentV.spacing = 12f;
            contentV.padding = new RectOffset(8, 8, 6, 10);
            contentV.childControlWidth = true;
            contentV.childControlHeight = true;
            contentV.childForceExpandWidth = true;
            contentV.childForceExpandHeight = false;

            ContentSizeFitter contentFitter = contentObj.AddComponent<ContentSizeFitter>();
            contentFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            contentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = contentRect;

            _titleText = UiElementFactory.CreateAutoHeightText(
                contentObj.transform,
                "Title",
                "HỒ SƠ PHÂN KHU BLACKSITE-09",
                22f,
                TextAlignmentOptions.TopLeft,
                UiElementFactory.CyanAccentColor,
                _titleFont);
            _titleText.fontStyle = FontStyles.Bold;

            _subtitleText = UiElementFactory.CreateAutoHeightText(
                contentObj.transform,
                "Subtitle",
                string.Empty,
                18f,
                TextAlignmentOptions.TopLeft,
                UiElementFactory.PhosphorAmberColor,
                _bodyFont);
            _subtitleText.fontStyle = FontStyles.Bold;

            _bodyText = UiElementFactory.CreateAutoHeightText(
                contentObj.transform,
                "BodyText",
                string.Empty,
                18f,
                TextAlignmentOptions.TopLeft,
                UiElementFactory.BoneCreamColor,
                _bodyFont);

            // Auto-sizing Cyber Callout Box for Door Cipher Data
            GameObject clueStamp = UiElementFactory.CreateCrtInsetBox(contentObj.transform, "ClueDataBox");
            _clueBox = clueStamp;
            clueStamp.GetComponent<Image>().color = new Color(0.10f, 0.28f, 0.34f, 0.92f);

            VerticalLayoutGroup clueV = clueStamp.AddComponent<VerticalLayoutGroup>();
            clueV.padding = new RectOffset(16, 16, 14, 14);
            clueV.childControlWidth = true;
            clueV.childControlHeight = true;
            clueV.childForceExpandWidth = true;
            clueV.childForceExpandHeight = false;

            ContentSizeFitter clueFitter = clueStamp.AddComponent<ContentSizeFitter>();
            clueFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            clueFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _clueText = UiElementFactory.CreateAutoHeightText(
                clueStamp.transform,
                "ClueText",
                string.Empty,
                18f,
                TextAlignmentOptions.TopLeft,
                UiElementFactory.PhosphorAmberColor,
                _bodyFont);

            _autoSaveNoteHintText = UiElementFactory.CreateText(
                bodyRoot,
                "AutoSaveNoteHint",
                "Dữ liệu đã tự động lưu vào Sổ tay [J]  •  Bấm [E] hoặc [Esc] để rời máy trạm",
                14f,
                TextAlignmentOptions.Center,
                UiElementFactory.MutedSlateColor,
                22f,
                _bodyFont);

            Button closeBtn = UiElementFactory.CreateButton(
                bodyRoot,
                "BtnCloseInspect",
                "Rời máy trạm ([Esc] / [E])",
                Color.white,
                Close,
                height: 46f,
                fontSize: 18f,
                font: _bodyFont);
            _closeButtonLabelText = closeBtn.GetComponentInChildren<TMP_Text>(includeInactive: true);

            ApplyFontsToTexts();
        }

        private void ApplyFontsToTexts()
        {
            if (_titleFont != null)
            {
                if (_windowTitleText != null) _windowTitleText.font = _titleFont;
                if (_titleText != null) _titleText.font = _titleFont;
            }

            if (_bodyFont != null)
            {
                if (_subtitleText != null) _subtitleText.font = _bodyFont;
                if (_bodyText != null) _bodyText.font = _bodyFont;
                if (_clueText != null) _clueText.font = _bodyFont;
                if (_autoSaveNoteHintText != null) _autoSaveNoteHintText.font = _bodyFont;
                if (_closeButtonLabelText != null) _closeButtonLabelText.font = _bodyFont;
            }
        }
    }
}
