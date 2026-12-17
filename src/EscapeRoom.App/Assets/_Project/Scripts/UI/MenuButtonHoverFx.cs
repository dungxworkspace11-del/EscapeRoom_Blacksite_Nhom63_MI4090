using System;
using EscapeRoom.App.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EscapeRoom.App.UI
{
    /// <summary>
    /// Hiệu ứng nút RPG / Retro CRT với sprite 9-slice, chuyển màu hổ phách,
    /// ký tự chỉ hướng trượt ngang + phóng nhẹ bằng LeanTween (ignoreTimeScale).
    /// </summary>
    public class MenuButtonHoverFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Image _highlightBg;
        [SerializeField] private TMP_Text _labelText;
        [SerializeField] private Graphic _arrowGlyph;
        [SerializeField] private RectTransform _labelRect;
        [SerializeField] private Color _idleTextColor = new Color(0.93f, 0.90f, 0.84f, 1f);
        [SerializeField] private Color _hoverTextColor = new Color(0.96f, 0.82f, 0.45f, 1f);
        [SerializeField] private Color _highlightColor = Color.white;
        [SerializeField] private float _slideOffsetX = 9f;
        [SerializeField] private float _tweenDuration = 0.14f;

        private Sprite _idleSprite;
        private Sprite _hoverSprite;
        private Color _idleBgColor = new Color(1f, 1f, 1f, 0f);
        private float _baseLabelX;
        private bool _hasBaseX;
        private bool _isHovered;
        private bool _isSelected;
        private bool _useRpgFrame;
        private Action _onHoverEnter;
        private int _slideTweenId = -1;
        private int _scaleTweenId = -1;

        private void Awake()
        {
            CacheBasePosition();
            ApplyVisualState(immediate: true);
        }

        private void OnDisable()
        {
            _isHovered = false;
            ApplyVisualState(immediate: true);
        }

        public void Configure(Image highlightBg, TMP_Text labelText, Graphic arrowGlyph, RectTransform labelRect)
        {
            _highlightBg = highlightBg;
            _labelText = labelText;
            _arrowGlyph = arrowGlyph;
            _labelRect = labelRect;
            _useRpgFrame = false;
            _idleBgColor = new Color(1f, 1f, 1f, 0f);
            _hoverTextColor = new Color(0.06f, 0.05f, 0.04f, 1f);
            _highlightColor = new Color(0.90f, 0.68f, 0.28f, 1f);
            _hasBaseX = false;
            CacheBasePosition();
            ApplyVisualState(immediate: true);
        }

        public void ConfigureRpg(
            Image frameBg,
            TMP_Text labelText,
            Graphic arrowGlyph,
            RectTransform labelRect,
            Color idleBgColor,
            Color hoverBgColor,
            Color idleTextColor,
            Color hoverTextColor,
            Sprite idleSprite,
            Sprite hoverSprite,
            Action onHoverEnter = null)
        {
            _highlightBg = frameBg;
            _labelText = labelText;
            _arrowGlyph = arrowGlyph;
            _labelRect = labelRect;
            _idleBgColor = idleBgColor;
            _highlightColor = hoverBgColor;
            _idleTextColor = idleTextColor;
            _hoverTextColor = hoverTextColor;
            _idleSprite = idleSprite;
            _hoverSprite = hoverSprite;
            _onHoverEnter = onHoverEnter;
            _useRpgFrame = true;
            _hasBaseX = false;
            CacheBasePosition();
            ApplyVisualState(immediate: true);
        }

        public void SetHoverCallback(Action onHoverEnter)
        {
            _onHoverEnter = onHoverEnter;
        }

        public void SetSelected(bool isSelected)
        {
            _isSelected = isSelected;
            ApplyVisualState(immediate: false);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            Button btn = GetComponent<Button>();
            if (btn != null && !btn.interactable)
            {
                return;
            }

            _isHovered = true;
            ApplyVisualState(immediate: false);
            _onHoverEnter?.Invoke();

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayTypewriterBlip();
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
            ApplyVisualState(immediate: false);
        }

        private void CacheBasePosition()
        {
            if (!_hasBaseX && _labelRect != null)
            {
                _baseLabelX = _labelRect.anchoredPosition.x;
                _hasBaseX = true;
            }
        }

        private void ApplyVisualState(bool immediate)
        {
            CacheBasePosition();
            bool active = _isHovered || _isSelected;

            if (_highlightBg != null)
            {
                if (_useRpgFrame)
                {
                    if (_idleSprite != null && _hoverSprite != null)
                    {
                        _highlightBg.sprite = active ? _hoverSprite : _idleSprite;
                    }
                    _highlightBg.color = active ? _highlightColor : _idleBgColor;
                }
                else
                {
                    Color targetBg = _highlightColor;
                    targetBg.a = active ? 1f : 0f;
                    _highlightBg.color = targetBg;
                }
            }

            if (_labelText != null)
            {
                _labelText.color = active ? _hoverTextColor : _idleTextColor;
            }

            if (_arrowGlyph != null)
            {
                Color arrowCol = _hoverTextColor;
                arrowCol.a = active ? 1f : (_useRpgFrame ? 0.35f : 0f);
                _arrowGlyph.color = arrowCol;
            }

            if (_labelRect != null)
            {
                if (_slideTweenId >= 0)
                {
                    LeanTween.cancel(_slideTweenId);
                    _slideTweenId = -1;
                }

                float targetX = active ? _baseLabelX + _slideOffsetX : _baseLabelX;
                if (immediate || !gameObject.activeInHierarchy)
                {
                    Vector2 pos = _labelRect.anchoredPosition;
                    pos.x = targetX;
                    _labelRect.anchoredPosition = pos;
                }
                else
                {
                    _slideTweenId = LeanTween.moveX(_labelRect, targetX, _tweenDuration)
                        .setEaseOutCubic()
                        .setIgnoreTimeScale(true)
                        .uniqueId;
                }
            }

            if (_useRpgFrame)
            {
                if (_scaleTweenId >= 0)
                {
                    LeanTween.cancel(_scaleTweenId);
                    _scaleTweenId = -1;
                }

                Vector3 targetScale = active ? new Vector3(1.018f, 1.018f, 1f) : Vector3.one;
                if (immediate || !gameObject.activeInHierarchy)
                {
                    transform.localScale = targetScale;
                }
                else
                {
                    _scaleTweenId = LeanTween.scale(gameObject, targetScale, _tweenDuration)
                        .setEaseOutBack()
                        .setIgnoreTimeScale(true)
                        .uniqueId;
                }
            }
        }
    }
}
