using System.Collections;
using System.Collections.Generic;
using EscapeRoom.App.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeRoom.App.UI
{
    /// <summary>
    /// Hộp thoại Trợ lý toàn năng K.A.I phong cách Cyber-Cyan HUD:
    /// - Tách hoàn toàn 2 gốc cố định (không dùng LeanTween.size nên không bao giờ bị bóp 40px):
    ///   1) DialogOverlayRoot (1120x176, đáy giữa màn hình) trượt êm khi K.A.I nói, bấm [Tab] ẩn nhanh.
    ///   2) IdleRadioChip (360x40, góc dưới trái) chỉ hiện khi Dialog đang thu gọn.
    /// </summary>
    public class RadioCommsView : MonoBehaviour
    {
        private readonly struct ChatMessage
        {
            public readonly string Speaker;
            public readonly string Text;
            public readonly CompanionMood Mood;

            public ChatMessage(string speaker, string text, CompanionMood mood)
            {
                Speaker = speaker;
                Text = text;
                Mood = mood;
            }
        }

        private const float DialogTargetY = 22f;
        private const float DialogHiddenY = -210f;

        [SerializeField] private float _charsPerSecond = 58f;
        [SerializeField] private float _autoHideDelay = 6.2f;

        private TMP_FontAsset _titleFont;
        private TMP_FontAsset _bodyFont;
        private TMP_FontAsset _monoFont;

        private GameObject _commsRoot;
        private GameObject _dialogRoot;
        private RectTransform _dialogRect;
        private CanvasGroup _dialogCg;
        private GameObject _idleChipRoot;
        private Image _idleDotImage;
        private TMP_Text _idleText;

        private Image _portraitImage;
        private Image _statusDotImage;
        private TMP_Text _speakerBadgeText;
        private TMP_Text _statusLabelText;
        private TMP_Text _tabHintText;
        private TMP_Text _previousBubbleText;
        private TMP_Text _currentBubbleText;

        private readonly Queue<ChatMessage> _queue = new Queue<ChatMessage>();
        private Coroutine _playbackCoroutine;
        private string _lastCommittedMessage = string.Empty;
        private bool _hasRadio;
        private bool _isDialogVisible;
        private int _moveTweenId = -1;
        private int _alphaTweenId = -1;

        private void Awake()
        {
            BuildUiIfNeeded();
            ShowIdleChipImmediate();
        }

        private void OnEnable()
        {
            if (_queue.Count > 0 && _playbackCoroutine == null && isActiveAndEnabled)
            {
                _playbackCoroutine = StartCoroutine(ProcessQueueCoroutine());
            }
        }

        private void OnDisable()
        {
            CancelDialogTweens();
            if (_playbackCoroutine != null)
            {
                StopCoroutine(_playbackCoroutine);
                _playbackCoroutine = null;
            }
        }

        public void SetFonts(TMP_FontAsset titleFont, TMP_FontAsset bodyFont, TMP_FontAsset monoFont)
        {
            if (titleFont != null) _titleFont = titleFont;
            if (bodyFont != null) _bodyFont = bodyFont;
            if (monoFont != null) _monoFont = monoFont;
            ApplyFonts();
        }

        public void BuildIntoParent(Transform parent)
        {
            if (_commsRoot == null)
            {
                BuildUiIfNeeded(parent);
                ShowIdleChipImmediate();
            }
            else if (parent != null && _commsRoot.transform.parent != parent)
            {
                _commsRoot.transform.SetParent(parent, false);
            }
        }

        public void SetRadioAcquiredVisual(bool hasRadio)
        {
            _hasRadio = hasRadio;
            if (_idleDotImage != null)
            {
                _idleDotImage.color = hasRadio
                    ? UiElementFactory.CyanAccentColor
                    : UiElementFactory.PhosphorAmberColor;
            }

            if (_idleText != null)
            {
                _idleText.text = hasRadio
                    ? "BỘ ĐÀM K.A.I TRỰC TUYẾN — BẤM [H] ĐỂ HỎI"
                    : "TÍN HIỆU LẠ TRÊN BÀN — LẠI GẦN NHẶT [E]";
                _idleText.color = hasRadio
                    ? UiElementFactory.CyanAccentColor
                    : UiElementFactory.PhosphorAmberColor;
            }
        }

        public void DismissCurrentDialog()
        {
            _queue.Clear();
            if (_playbackCoroutine != null)
            {
                StopCoroutine(_playbackCoroutine);
                _playbackCoroutine = null;
            }

            if (_isDialogVisible)
            {
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayRadioChirp(isOpening: false);
                }
                HideDialogAnimated();
            }
        }

        public void EnqueueMessage(string speaker, string message)
        {
            EnqueueCompanionMessage(speaker, message, CompanionMood.Calm, urgent: false);
        }

        public void EnqueueCompanionMessage(string speaker, string message, CompanionMood mood = CompanionMood.Calm, bool urgent = false)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            BuildUiIfNeeded();

            if (urgent)
            {
                _queue.Clear();
                if (_playbackCoroutine != null)
                {
                    StopCoroutine(_playbackCoroutine);
                    _playbackCoroutine = null;
                }
            }

            string cleanSpeaker = string.IsNullOrWhiteSpace(speaker) ? "K.A.I // TRỢ LÝ" : speaker.Trim();
            _queue.Enqueue(new ChatMessage(cleanSpeaker, message.Trim(), mood));

            if (_playbackCoroutine == null && isActiveAndEnabled)
            {
                _playbackCoroutine = StartCoroutine(ProcessQueueCoroutine());
            }
        }

        public void ClearQueue()
        {
            _queue.Clear();
            _lastCommittedMessage = string.Empty;
            if (_playbackCoroutine != null)
            {
                StopCoroutine(_playbackCoroutine);
                _playbackCoroutine = null;
            }

            ShowIdleChipImmediate();
        }

        private IEnumerator ProcessQueueCoroutine()
        {
            float charInterval = 1f / Mathf.Max(20f, _charsPerSecond);

            while (_queue.Count > 0)
            {
                yield return new WaitUntil(() => _commsRoot != null && _commsRoot.activeInHierarchy);
                if (_queue.Count == 0)
                {
                    break;
                }

                ChatMessage msg = _queue.Dequeue();
                ShowDialogAnimated(msg.Mood, msg.Speaker);

                if (_previousBubbleText != null)
                {
                    bool hasPrev = !string.IsNullOrWhiteSpace(_lastCommittedMessage);
                    _previousBubbleText.gameObject.SetActive(hasPrev);
                    _previousBubbleText.text = hasPrev ? $"> {_lastCommittedMessage}" : string.Empty;
                }

                bool isStatic = msg.Mood == CompanionMood.StaticSignal;
                if (_statusLabelText != null)
                {
                    _statusLabelText.text = isStatic ? "TÍN HIỆU YẾU" : "đang nhập...";
                }

                if (_currentBubbleText != null)
                {
                    _currentBubbleText.maxVisibleCharacters = 999;
                    string[] dots = isStatic ? new[] { "~ ~", "~ ~ ~" } : new[] { ".", "..", "..." };
                    for (int d = 0; d < dots.Length; d++)
                    {
                        _currentBubbleText.text = dots[d];
                        yield return new WaitForSecondsRealtime(0.08f);
                    }
                }

                if (_statusLabelText != null)
                {
                    _statusLabelText.text = isStatic ? "PHÁT VỌNG TỪ BÀN" : "KÊNH TRỰC TUYẾN";
                }

                if (_currentBubbleText != null)
                {
                    _currentBubbleText.text = msg.Text;
                    _currentBubbleText.maxVisibleCharacters = 0;
                    _currentBubbleText.ForceMeshUpdate();
                }

                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayRadioChirp(isOpening: true);
                }

                int totalChars = _currentBubbleText != null ? _currentBubbleText.textInfo.characterCount : msg.Text.Length;
                if (totalChars <= 0) totalChars = msg.Text.Length;

                for (int i = 1; i <= totalChars; i++)
                {
                    while (_commsRoot == null || !_commsRoot.activeInHierarchy)
                    {
                        yield return null;
                    }

                    if (_currentBubbleText != null)
                    {
                        _currentBubbleText.maxVisibleCharacters = i;
                    }

                    if (i % 4 == 1 && AudioManager.Instance != null)
                    {
                        AudioManager.Instance.PlayTypewriterBlip();
                    }

                    yield return new WaitForSecondsRealtime(charInterval);
                }

                _lastCommittedMessage = msg.Text;

                float waitTime = _queue.Count > 0 ? 1.15f : _autoHideDelay;
                float waited = 0f;
                while (waited < waitTime)
                {
                    if (_commsRoot != null && _commsRoot.activeInHierarchy)
                    {
                        waited += Time.unscaledDeltaTime;
                    }
                    yield return null;
                }
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayRadioChirp(isOpening: false);
            }

            HideDialogAnimated();
            _playbackCoroutine = null;
        }

        private void ShowDialogAnimated(CompanionMood mood, string speaker)
        {
            if (_idleChipRoot != null) _idleChipRoot.SetActive(false);
            if (_dialogRoot != null && !_dialogRoot.activeSelf) _dialogRoot.SetActive(true);

            if (_portraitImage != null)
            {
                _portraitImage.sprite = UiThemeSprites.GetCompanionPortrait(mood);
            }

            Color accent = ResolveMoodColor(mood);
            if (_statusDotImage != null) _statusDotImage.color = accent;
            if (_speakerBadgeText != null)
            {
                _speakerBadgeText.text = speaker;
                _speakerBadgeText.color = accent;
            }

            if (_isDialogVisible)
            {
                return;
            }

            _isDialogVisible = true;
            CancelDialogTweens();

            if (_dialogRect != null)
            {
                Vector2 pos = _dialogRect.anchoredPosition;
                pos.y = DialogHiddenY;
                _dialogRect.anchoredPosition = pos;
                _moveTweenId = LeanTween.moveY(_dialogRect, DialogTargetY, 0.24f)
                    .setEaseOutQuint()
                    .setIgnoreTimeScale(true)
                    .uniqueId;
            }

            if (_dialogCg != null)
            {
                _dialogCg.alpha = 0f;
                _alphaTweenId = LeanTween.alphaCanvas(_dialogCg, 1f, 0.18f)
                    .setIgnoreTimeScale(true)
                    .uniqueId;
            }
        }

        private void HideDialogAnimated()
        {
            _isDialogVisible = false;
            CancelDialogTweens();

            if (_dialogRect != null && gameObject.activeInHierarchy)
            {
                _moveTweenId = LeanTween.moveY(_dialogRect, DialogHiddenY, 0.20f)
                    .setEaseInQuad()
                    .setIgnoreTimeScale(true)
                    .setOnComplete(() =>
                    {
                        if (!_isDialogVisible && _dialogRoot != null)
                        {
                            _dialogRoot.SetActive(false);
                            if (_idleChipRoot != null) _idleChipRoot.SetActive(true);
                        }
                    })
                    .uniqueId;
            }
            else
            {
                ShowIdleChipImmediate();
            }

            if (_dialogCg != null && gameObject.activeInHierarchy)
            {
                _alphaTweenId = LeanTween.alphaCanvas(_dialogCg, 0f, 0.18f)
                    .setIgnoreTimeScale(true)
                    .uniqueId;
            }
        }

        private void ShowIdleChipImmediate()
        {
            _isDialogVisible = false;
            CancelDialogTweens();

            if (_dialogRoot != null) _dialogRoot.SetActive(false);
            if (_idleChipRoot != null) _idleChipRoot.SetActive(true);
            SetRadioAcquiredVisual(_hasRadio);
        }

        private void CancelDialogTweens()
        {
            if (_moveTweenId >= 0)
            {
                LeanTween.cancel(_moveTweenId);
                _moveTweenId = -1;
            }

            if (_alphaTweenId >= 0)
            {
                LeanTween.cancel(_alphaTweenId);
                _alphaTweenId = -1;
            }
        }

        private void BuildUiIfNeeded(Transform optionalParent = null)
        {
            if (_commsRoot != null)
            {
                return;
            }

            Transform parent = optionalParent;
            if (parent == null)
            {
                Canvas canvas = UiElementFactory.CreateOverlayCanvas("RadioComms_Canvas", sortingOrder: 25);
                canvas.transform.SetParent(transform, false);
                parent = canvas.transform;
            }

            _commsRoot = new GameObject("CommsRoot");
            _commsRoot.transform.SetParent(parent, false);
            RectTransform rootRt = _commsRoot.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // 1. Compact Idle Chip (bottom-left, separate RectTransform)
            _idleChipRoot = UiElementFactory.CreateCrtInsetBox(_commsRoot.transform, "IdleRadioChip");
            RectTransform idleRt = _idleChipRoot.GetComponent<RectTransform>();
            idleRt.anchorMin = new Vector2(0f, 0f);
            idleRt.anchorMax = new Vector2(0f, 0f);
            idleRt.pivot = new Vector2(0f, 0f);
            idleRt.anchoredPosition = new Vector2(20f, 18f);
            idleRt.sizeDelta = new Vector2(390f, 40f);
            _idleChipRoot.GetComponent<Image>().raycastTarget = false;

            HorizontalLayoutGroup idleH = _idleChipRoot.AddComponent<HorizontalLayoutGroup>();
            idleH.spacing = 10f;
            idleH.padding = new RectOffset(14, 14, 6, 6);
            idleH.childAlignment = TextAnchor.MiddleLeft;
            idleH.childControlWidth = true;
            idleH.childControlHeight = true;
            idleH.childForceExpandWidth = false;

            GameObject idleDot = new GameObject("IdleDot");
            idleDot.transform.SetParent(_idleChipRoot.transform, false);
            _idleDotImage = idleDot.AddComponent<Image>();
            _idleDotImage.color = UiElementFactory.PhosphorAmberColor;
            _idleDotImage.raycastTarget = false;
            LayoutElement idleDotL = idleDot.AddComponent<LayoutElement>();
            idleDotL.minWidth = 8f;
            idleDotL.minHeight = 8f;
            idleDotL.preferredWidth = 8f;
            idleDotL.preferredHeight = 8f;

            _idleText = UiElementFactory.CreateText(
                _idleChipRoot.transform,
                "IdleText",
                "TÍN HIỆU LẠ TRÊN BÀN — LẠI GẦN NHẶT [E]",
                13f,
                TextAlignmentOptions.MidlineLeft,
                UiElementFactory.PhosphorAmberColor,
                22f,
                _monoFont);
            _idleText.fontStyle = FontStyles.Bold;
            _idleText.textWrappingMode = TextWrappingModes.NoWrap;
            _idleText.overflowMode = TextOverflowModes.Ellipsis;
            _idleText.raycastTarget = false;
            _idleText.GetComponent<LayoutElement>().flexibleWidth = 1f;

            // 2. Wide Horizontal Bottom-Center Dialog Overlay (1120x176, CyberDialogFrame)
            _dialogRoot = new GameObject("DialogOverlayRoot");
            _dialogRoot.transform.SetParent(_commsRoot.transform, false);
            _dialogRect = _dialogRoot.AddComponent<RectTransform>();
            _dialogRect.anchorMin = new Vector2(0.5f, 0f);
            _dialogRect.anchorMax = new Vector2(0.5f, 0f);
            _dialogRect.pivot = new Vector2(0.5f, 0f);
            _dialogRect.anchoredPosition = new Vector2(0f, DialogTargetY);
            _dialogRect.sizeDelta = new Vector2(1120f, 176f);

            Image frameImg = _dialogRoot.AddComponent<Image>();
            frameImg.sprite = UiThemeSprites.CyberDialogFrame;
            frameImg.type = Image.Type.Sliced;
            frameImg.color = Color.white;
            frameImg.raycastTarget = false;

            _dialogCg = _dialogRoot.AddComponent<CanvasGroup>();
            _dialogCg.blocksRaycasts = false;
            _dialogCg.interactable = false;

            HorizontalLayoutGroup hGroup = _dialogRoot.AddComponent<HorizontalLayoutGroup>();
            hGroup.spacing = 14f;
            hGroup.padding = new RectOffset(20, 20, 14, 14);
            hGroup.childAlignment = TextAnchor.MiddleLeft;
            hGroup.childControlWidth = true;
            hGroup.childControlHeight = true;
            hGroup.childForceExpandWidth = false;
            hGroup.childForceExpandHeight = true;

            // Left CRT Portrait Frame (144x144)
            GameObject portraitFrame = UiElementFactory.CreateCrtInsetBox(_dialogRoot.transform, "PortraitFrame");
            LayoutElement pfLayout = portraitFrame.AddComponent<LayoutElement>();
            pfLayout.minWidth = 144f;
            pfLayout.preferredWidth = 144f;

            GameObject portObj = new GameObject("PortraitSprite");
            portObj.transform.SetParent(portraitFrame.transform, false);
            _portraitImage = portObj.AddComponent<Image>();
            _portraitImage.sprite = UiThemeSprites.GetCompanionPortrait(CompanionMood.Calm);
            _portraitImage.preserveAspect = true;
            _portraitImage.raycastTarget = false;
            RectTransform pRt = portObj.GetComponent<RectTransform>();
            pRt.anchorMin = Vector2.zero;
            pRt.anchorMax = Vector2.one;
            pRt.offsetMin = new Vector2(8f, 8f);
            pRt.offsetMax = new Vector2(-8f, -8f);

            // Right Wide Dialogue Column
            GameObject rightCol = new GameObject("DialogueColumn");
            rightCol.transform.SetParent(_dialogRoot.transform, false);
            LayoutElement rightLayout = rightCol.AddComponent<LayoutElement>();
            rightLayout.flexibleWidth = 1f;

            VerticalLayoutGroup rightV = rightCol.AddComponent<VerticalLayoutGroup>();
            rightV.spacing = 6f;
            rightV.childControlWidth = true;
            rightV.childControlHeight = true;
            rightV.childForceExpandWidth = true;
            rightV.childForceExpandHeight = false;

            // Header row (Dot + Speaker + Status + [Tab] hint)
            GameObject hdrRow = new GameObject("HeaderRow");
            hdrRow.transform.SetParent(rightCol.transform, false);
            HorizontalLayoutGroup hdrH = hdrRow.AddComponent<HorizontalLayoutGroup>();
            hdrH.spacing = 8f;
            hdrH.childAlignment = TextAnchor.MiddleLeft;
            hdrH.childControlWidth = true;
            hdrH.childControlHeight = true;
            hdrH.childForceExpandWidth = false;
            LayoutElement hdrL = hdrRow.AddComponent<LayoutElement>();
            hdrL.minHeight = 22f;
            hdrL.preferredHeight = 22f;

            GameObject dotGo = new GameObject("Dot");
            dotGo.transform.SetParent(hdrRow.transform, false);
            _statusDotImage = dotGo.AddComponent<Image>();
            _statusDotImage.color = UiElementFactory.CyanAccentColor;
            _statusDotImage.raycastTarget = false;
            LayoutElement dotL = dotGo.AddComponent<LayoutElement>();
            dotL.minWidth = 9f;
            dotL.minHeight = 9f;
            dotL.preferredWidth = 9f;
            dotL.preferredHeight = 9f;

            _speakerBadgeText = UiElementFactory.CreateText(hdrRow.transform, "SpeakerBadge", "K.A.I // TRỢ LÝ GIẢI MÃ", 15f, TextAlignmentOptions.MidlineLeft, UiElementFactory.CyanAccentColor, 22f, _monoFont);
            _speakerBadgeText.fontStyle = FontStyles.Bold;
            _speakerBadgeText.textWrappingMode = TextWrappingModes.NoWrap;
            _speakerBadgeText.GetComponent<LayoutElement>().flexibleWidth = 1f;

            _statusLabelText = UiElementFactory.CreateText(hdrRow.transform, "StatusTag", "KÊNH TRỰC TUYẾN", 13f, TextAlignmentOptions.MidlineRight, UiElementFactory.MutedSlateColor, 20f, _monoFont);
            _statusLabelText.textWrappingMode = TextWrappingModes.NoWrap;

            _tabHintText = UiElementFactory.CreateText(hdrRow.transform, "TabHint", " | [Tab] Ẩn", 13f, TextAlignmentOptions.MidlineRight, UiElementFactory.PhosphorAmberColor, 20f, _monoFont);
            _tabHintText.textWrappingMode = TextWrappingModes.NoWrap;

            // Chat Feed Inset Box (with RectMask2D so 2 lines + previous bubble never overflow 176px frame)
            GameObject feedBox = UiElementFactory.CreateCrtInsetBox(rightCol.transform, "ChatFeedInset");
            feedBox.AddComponent<RectMask2D>();
            LayoutElement feedL = feedBox.AddComponent<LayoutElement>();
            feedL.flexibleHeight = 1f;

            VerticalLayoutGroup feedV = feedBox.AddComponent<VerticalLayoutGroup>();
            feedV.spacing = 4f;
            feedV.padding = new RectOffset(14, 14, 8, 8);
            feedV.childControlWidth = true;
            feedV.childControlHeight = true;
            feedV.childForceExpandWidth = true;
            feedV.childForceExpandHeight = false;

            _previousBubbleText = UiElementFactory.CreateText(feedBox.transform, "PreviousBubble", string.Empty, 14f, TextAlignmentOptions.TopLeft, new Color(0.64f, 0.74f, 0.82f, 0.72f), 22f, _bodyFont);
            _previousBubbleText.textWrappingMode = TextWrappingModes.NoWrap;
            _previousBubbleText.overflowMode = TextOverflowModes.Ellipsis;
            _previousBubbleText.gameObject.SetActive(false);

            _currentBubbleText = UiElementFactory.CreateText(feedBox.transform, "CurrentBubble", string.Empty, 20f, TextAlignmentOptions.TopLeft, UiElementFactory.BoneCreamColor, 64f, _bodyFont);
            _currentBubbleText.textWrappingMode = TextWrappingModes.Normal;
            _currentBubbleText.enableAutoSizing = true;
            _currentBubbleText.fontSizeMin = 15f;
            _currentBubbleText.fontSizeMax = 20f;
            _currentBubbleText.GetComponent<LayoutElement>().flexibleHeight = 1f;

            ApplyFonts();
        }

        private void ApplyFonts()
        {
            if (_monoFont != null)
            {
                if (_idleText != null) _idleText.font = _monoFont;
                if (_speakerBadgeText != null) _speakerBadgeText.font = _monoFont;
                if (_statusLabelText != null) _statusLabelText.font = _monoFont;
                if (_tabHintText != null) _tabHintText.font = _monoFont;
            }

            if (_bodyFont != null)
            {
                if (_previousBubbleText != null) _previousBubbleText.font = _bodyFont;
                if (_currentBubbleText != null) _currentBubbleText.font = _bodyFont;
            }
        }

        private static Color ResolveMoodColor(CompanionMood mood)
        {
            switch (mood)
            {
                case CompanionMood.Hint:
                    return UiElementFactory.CyanAccentColor;
                case CompanionMood.Alert:
                    return UiElementFactory.HazardCrimsonColor;
                case CompanionMood.Solved:
                    return UiElementFactory.EmeraldPhosphorColor;
                case CompanionMood.StaticSignal:
                    return UiElementFactory.PhosphorAmberColor;
                default:
                    return UiElementFactory.CyanAccentColor;
            }
        }
    }
}
