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

        private Transform _container;
        private readonly List<GameObject> _activeToasts = new List<GameObject>();

        private void Awake()
        {
            BuildContainerIfNeeded();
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
        }

        public void ShowToast(string message, ToastKind kind = ToastKind.Info)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            BuildContainerIfNeeded();
            TrimOverflowToasts();

            (Color accentColor, string prefix) = ResolveStyle(kind);

            GameObject card = new GameObject("ToastCard");
            card.transform.SetParent(_container, false);

            RectTransform rect = card.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(400f, 54f);

            Image bg = card.AddComponent<Image>();
            bg.sprite = UiThemeSprites.CrtTerminalFrame;
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;

            GameObject accentStrip = UiElementFactory.CreatePanel(
                card.transform,
                "LeftAccentBar",
                accentColor,
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(8f, 8f),
                new Vector2(13f, -8f));
            accentStrip.GetComponent<Image>().raycastTarget = false;
            LayoutElement stripIgnore = accentStrip.AddComponent<LayoutElement>();
            stripIgnore.ignoreLayout = true;

            CanvasGroup cg = card.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;

            LayoutElement layout = card.AddComponent<LayoutElement>();
            layout.minWidth = 380f;
            layout.preferredWidth = 400f;
            layout.minHeight = 52f;
            layout.preferredHeight = 54f;

            HorizontalLayoutGroup hGroup = card.AddComponent<HorizontalLayoutGroup>();
            hGroup.padding = new RectOffset(22, 14, 8, 8);
            hGroup.childAlignment = TextAnchor.MiddleLeft;
            hGroup.childControlWidth = true;
            hGroup.childControlHeight = true;

            TMP_Text txt = UiElementFactory.CreateText(
                card.transform,
                "ToastText",
                $"{prefix}{message.Trim()}",
                16f,
                TextAlignmentOptions.MidlineLeft,
                accentColor,
                32f);
            txt.textWrappingMode = TextWrappingModes.Normal;

            _activeToasts.Add(card);

            rect.localScale = new Vector3(0.95f, 0.95f, 1f);
            LeanTween.alphaCanvas(cg, 1f, 0.18f).setIgnoreTimeScale(true);
            LeanTween.scale(rect, Vector3.one, 0.2f).setEaseOutBack().setIgnoreTimeScale(true);

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayToast();
            }

            StartCoroutine(AutoDismissCoroutine(card, cg));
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
            rect.sizeDelta = new Vector2(410f, 220f);

            VerticalLayoutGroup vLayout = containerObj.AddComponent<VerticalLayoutGroup>();
            vLayout.spacing = 8f;
            vLayout.childAlignment = TextAnchor.UpperRight;
            vLayout.childControlWidth = false;
            vLayout.childControlHeight = false;
            vLayout.childForceExpandWidth = false;
            vLayout.childForceExpandHeight = false;

            _container = containerObj.transform;
        }

        private static (Color text, string prefix) ResolveStyle(ToastKind kind)
        {
            switch (kind)
            {
                case ToastKind.Keycard:
                    return (UiElementFactory.PhosphorAmberColor, "[THẺ TỪ] ");
                case ToastKind.Warning:
                    return (UiElementFactory.AmberAccentColor, "[CẢNH BÁO] ");
                case ToastKind.Success:
                    return (UiElementFactory.EmeraldPhosphorColor, "[HOÀN TẤT] ");
                case ToastKind.Danger:
                    return (new Color(1f, 0.36f, 0.36f, 1f), "[NGUY HIỂM] ");
                default:
                    return (UiElementFactory.BoneCreamColor, "[HỒ SƠ] ");
            }
        }
    }
}
