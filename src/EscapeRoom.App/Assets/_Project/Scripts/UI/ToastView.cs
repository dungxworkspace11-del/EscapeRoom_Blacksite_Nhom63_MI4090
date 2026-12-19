using System.Collections;
using System.Collections.Generic;
using EscapeRoom.App.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeRoom.App.UI
{
    public enum ToastKind
    {
        Info = 0,
        Keycard = 1,
        Warning = 2,
        Success = 3,
        Danger = 4
    }

    /// <summary>
    /// Thông báo nổi góc trên phải phong cách Retro CRT (không Outline đặc, slide + fade).
    /// </summary>
    public class ToastView : MonoBehaviour
    {
        [SerializeField] private int _maxVisibleToasts = 3;
        [SerializeField] private float _displaySeconds = 3.2f;

        private TMP_FontAsset _bodyFont;
        private TMP_FontAsset _monoFont;
        private Transform _container;
        private readonly List<GameObject> _activeToasts = new List<GameObject>();
        private readonly Dictionary<string, GameObject> _taggedToasts = new Dictionary<string, GameObject>(System.StringComparer.OrdinalIgnoreCase);

        private void Awake()
        {
            BuildContainerIfNeeded();
        }

        public void SetFonts(TMP_FontAsset bodyFont, TMP_FontAsset monoFont = null)
        {
            if (bodyFont != null)
            {
                _bodyFont = bodyFont;
            }

            if (monoFont != null)
            {
                _monoFont = monoFont;
            }
        }

        public void BuildIntoParent(Transform parent)
        {
            if (_container == null)
            {
                BuildContainerIfNeeded(parent);
            }
            else if (parent != null && _container.parent != parent)
            {
                _container.SetParent(parent, false);
            }

            if (_container != null)
            {
                _container.SetAsLastSibling();
            }
        }

        public void ShowToast(string message, ToastKind kind = ToastKind.Info, string replaceTag = null)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            BuildContainerIfNeeded();
            if (_container != null)
            {
                _container.SetAsLastSibling();
            }

            if (!string.IsNullOrEmpty(replaceTag) &&
                _taggedToasts.TryGetValue(replaceTag, out GameObject existingCard) &&
                existingCard != null)
            {
                RemoveToast(existingCard);
            }

            TrimOverflowToasts();

            (Color accentColor, string prefix) = ResolveStyle(kind);

            GameObject card = new GameObject("ToastCard");
            card.transform.SetParent(_container, false);

            RectTransform rect = card.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(380f, 64f);

            Image bg = card.AddComponent<Image>();
            bg.sprite = UiThemeSprites.CyberInsetBox;
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.84f, 0.94f, 1f, 0.94f);
            bg.raycastTarget = false;

            GameObject accentStrip = UiElementFactory.CreatePanel(
                card.transform,
                "LeftAccentBar",
                accentColor,
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(6f, 6f),
                new Vector2(10f, -6f));
            accentStrip.GetComponent<Image>().raycastTarget = false;
            LayoutElement stripIgnore = accentStrip.AddComponent<LayoutElement>();
            stripIgnore.ignoreLayout = true;

            CanvasGroup cg = card.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            cg.interactable = false;

            LayoutElement layout = card.AddComponent<LayoutElement>();
            layout.minWidth = 380f;
            layout.preferredWidth = 380f;
            layout.minHeight = 64f;

            ContentSizeFitter cardFitter = card.AddComponent<ContentSizeFitter>();
            cardFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            cardFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            VerticalLayoutGroup vGroup = card.AddComponent<VerticalLayoutGroup>();
            vGroup.spacing = 3f;
            vGroup.padding = new RectOffset(20, 14, 9, 9);
            vGroup.childAlignment = TextAnchor.UpperLeft;
            vGroup.childControlWidth = true;
            vGroup.childControlHeight = true;
            vGroup.childForceExpandWidth = true;
            vGroup.childForceExpandHeight = false;

            TMP_Text header = UiElementFactory.CreateText(
                card.transform,
                "ToastHeader",
                $"K.A.I // {prefix}",
                11f,
                TextAlignmentOptions.MidlineLeft,
                accentColor,
                16f,
                _monoFont);
            header.fontStyle = FontStyles.Bold;
            header.characterSpacing = 1.1f;
            header.raycastTarget = false;

            TMP_Text txt = UiElementFactory.CreateAutoHeightText(
                card.transform,
                "ToastText",
                message.Trim(),
                14.5f,
                TextAlignmentOptions.TopLeft,
                new Color(0.94f, 0.98f, 1f, 1f),
                _bodyFont);
            txt.textWrappingMode = TextWrappingModes.Normal;
            txt.raycastTarget = false;

            _activeToasts.Add(card);
            if (!string.IsNullOrEmpty(replaceTag))
            {
                _taggedToasts[replaceTag] = card;
            }

            StartCoroutine(SlideInCoroutine(rect, cg));

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayToast();
            }

            StartCoroutine(AutoDismissCoroutine(card, cg));
        }

        private IEnumerator SlideInCoroutine(RectTransform rect, CanvasGroup cg)
        {
            if (rect == null || cg == null)
            {
                yield break;
            }

            cg.alpha = 0f;
            yield return null;
            if (rect == null || cg == null)
            {
                yield break;
            }

            const float duration = 0.20f;
            float elapsed = 0f;
            float targetX = rect.anchoredPosition.x;
            float startX = targetX + 44f;

            while (elapsed < duration)
            {
                if (rect == null || cg == null)
                {
                    yield break;
                }

                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                Vector2 p = rect.anchoredPosition;
                p.x = Mathf.Lerp(startX, targetX, eased);
                rect.anchoredPosition = p;
                cg.alpha = Mathf.Lerp(0f, 1f, eased);
                yield return null;
            }

            if (rect != null)
            {
                Vector2 finalPos = rect.anchoredPosition;
                finalPos.x = targetX;
                rect.anchoredPosition = finalPos;
            }

            if (cg != null)
            {
                cg.alpha = 1f;
            }
        }

        private IEnumerator AutoDismissCoroutine(GameObject card, CanvasGroup cg)
        {
            yield return new WaitForSecondsRealtime(_displaySeconds);

            if (card == null)
            {
                yield break;
            }

            if (cg != null)
            {
                LeanTween.alphaCanvas(cg, 0f, 0.22f).setIgnoreTimeScale(true);
                yield return new WaitForSecondsRealtime(0.22f);
            }

            RemoveToast(card);
        }

        private void TrimOverflowToasts()
        {
            int max = Mathf.Max(1, _maxVisibleToasts);
            while (_activeToasts.Count >= max)
            {
                GameObject oldest = _activeToasts[0];
                RemoveToast(oldest);
            }
        }

        private void RemoveToast(GameObject card)
        {
            _activeToasts.Remove(card);
            if (card != null)
            {
                string foundTag = null;
                foreach (KeyValuePair<string, GameObject> pair in _taggedToasts)
                {
                    if (pair.Value == card)
                    {
                        foundTag = pair.Key;
                        break;
                    }
                }
                if (foundTag != null)
                {
                    _taggedToasts.Remove(foundTag);
                }

                LeanTween.cancel(card);
                Destroy(card);
            }
        }

        private void BuildContainerIfNeeded(Transform optionalParent = null)
        {
            if (_container != null)
            {
                return;
            }

            Transform parent = optionalParent;
            if (parent == null)
            {
                Canvas canvas = UiElementFactory.CreateOverlayCanvas("Toast_Canvas", sortingOrder: 26);
                canvas.transform.SetParent(transform, false);
                parent = canvas.transform;
            }

            GameObject containerObj = new GameObject("ToastStack");
            containerObj.transform.SetParent(parent, false);
            RectTransform rect = containerObj.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-22f, -20f);
            rect.sizeDelta = new Vector2(380f, 360f);

            VerticalLayoutGroup vLayout = containerObj.AddComponent<VerticalLayoutGroup>();
            vLayout.spacing = 8f;
            vLayout.childAlignment = TextAnchor.UpperRight;
            vLayout.childControlWidth = true;
            vLayout.childControlHeight = true;
            vLayout.childForceExpandWidth = true;
            vLayout.childForceExpandHeight = false;

            _container = containerObj.transform;
            _container.SetAsLastSibling();
        }

        private static (Color text, string prefix) ResolveStyle(ToastKind kind)
        {
            switch (kind)
            {
                case ToastKind.Keycard:
                    return (UiElementFactory.PhosphorAmberColor, "THẺ AN NINH");
                case ToastKind.Warning:
                    return (UiElementFactory.AmberAccentColor, "CẢNH BÁO HỆ THỐNG");
                case ToastKind.Success:
                    return (UiElementFactory.EmeraldPhosphorColor, "CẬP NHẬT HỆ THỐNG");
                case ToastKind.Danger:
                    return (new Color(1f, 0.36f, 0.36f, 1f), "BÁO ĐỘNG NGUY HIỂM");
                default:
                    return (new Color(0.22f, 0.74f, 0.97f, 1f), "CẬP NHẬT HỆ THỐNG");
            }
        }
    }
}
