using System;
using System.Collections.Generic;
using UnityEngine;

namespace EscapeRoom.App.UI
{
    /// <summary>
    /// Điều khiển hoạt ảnh đóng/mở chuẩn RPG & Retro CRT bằng LeanTween (ignoreTimeScale).
    /// Hỗ trợ bật nguồn CRT, rút tờ hồ sơ giấy (Note) và stagger từng hàng nút con.
    /// </summary>
    public class UiPanelAnimator : MonoBehaviour
    {
        public enum TransitionStyle
        {
            CrtPowerOn = 0,
            PaperSlide = 1
        }

        [SerializeField] private TransitionStyle _style = TransitionStyle.CrtPowerOn;
        [SerializeField] private RectTransform _animatedTarget;
        [SerializeField] private Transform _staggerContainer;
        [SerializeField] private float _openDuration = 0.24f;

        private CanvasGroup _canvasGroup;
        private Vector2 _defaultAnchoredPos;
        private bool _hasDefaultPos;
        private readonly List<int> _staggerTweenIds = new List<int>();

        private void OnDisable()
        {
            CancelStaggerTweens();
            if (_staggerContainer == null)
            {
                return;
            }

            for (int i = 0; i < _staggerContainer.childCount; i++)
            {
                Transform child = _staggerContainer.GetChild(i);
                if (child == null) continue;
                CanvasGroup cg = child.GetComponent<CanvasGroup>();
                if (cg != null)
                {
                    cg.alpha = 1f;
                }
            }
        }

        public void Configure(TransitionStyle style, RectTransform animatedTarget, Transform staggerContainer = null)
        {
            _style = style;
            _animatedTarget = animatedTarget;
            _staggerContainer = staggerContainer;
            CacheDefaults();
        }

        public void PlayShow()
        {
            CacheDefaults();
            RectTransform target = _animatedTarget != null ? _animatedTarget : transform as RectTransform;
            if (target == null)
            {
                return;
            }

            EnsureCanvasGroup(target.gameObject);
            LeanTween.cancel(target.gameObject);
            LeanTween.cancel(_canvasGroup.gameObject);

            if (_style == TransitionStyle.PaperSlide)
            {
                _canvasGroup.alpha = 0f;
                target.anchoredPosition = _defaultAnchoredPos + new Vector2(0f, -44f);
                target.localRotation = Quaternion.Euler(0f, 0f, -1.8f);
                target.localScale = new Vector3(0.96f, 0.96f, 1f);

                LeanTween.alphaCanvas(_canvasGroup, 1f, _openDuration * 0.85f).setIgnoreTimeScale(true);
                LeanTween.move(target, _defaultAnchoredPos, _openDuration).setEaseOutCubic().setIgnoreTimeScale(true);
                LeanTween.rotateLocal(target.gameObject, Vector3.zero, _openDuration).setEaseOutBack().setIgnoreTimeScale(true);
                LeanTween.scale(target, Vector3.one, _openDuration).setEaseOutBack().setIgnoreTimeScale(true);
            }
            else
            {
                _canvasGroup.alpha = 0f;
                target.localScale = new Vector3(0.94f, 0.86f, 1f);
                LeanTween.alphaCanvas(_canvasGroup, 1f, _openDuration * 0.8f).setIgnoreTimeScale(true);
                LeanTween.scale(target, Vector3.one, _openDuration).setEaseOutBack().setIgnoreTimeScale(true);
            }

            PlayStaggerChildren();
        }

        public void PlayHide(Action onComplete)
        {
            RectTransform target = _animatedTarget != null ? _animatedTarget : transform as RectTransform;
            if (target == null || !gameObject.activeInHierarchy)
            {
                onComplete?.Invoke();
                return;
            }

            EnsureCanvasGroup(target.gameObject);
            LeanTween.cancel(target.gameObject);
            LeanTween.alphaCanvas(_canvasGroup, 0f, 0.14f).setIgnoreTimeScale(true);
            LeanTween.scale(target, new Vector3(0.95f, 0.95f, 1f), 0.14f)
                .setEaseInQuad()
                .setIgnoreTimeScale(true)
                .setOnComplete(() => onComplete?.Invoke());
        }

        private void CancelStaggerTweens()
        {
            for (int i = 0; i < _staggerTweenIds.Count; i++)
            {
                if (_staggerTweenIds[i] >= 0)
                {
                    LeanTween.cancel(_staggerTweenIds[i]);
                }
            }
            _staggerTweenIds.Clear();
        }

        private void PlayStaggerChildren()
        {
            CancelStaggerTweens();
            if (_staggerContainer == null)
            {
                return;
            }

            int idx = 0;
            for (int i = 0; i < _staggerContainer.childCount; i++)
            {
                Transform child = _staggerContainer.GetChild(i);
                if (child == null || !child.gameObject.activeSelf || child.name == "HazardHeader" || child.name == "TopBar")
                {
                    continue;
                }

                CanvasGroup childCg = child.GetComponent<CanvasGroup>();
                if (childCg == null)
                {
                    childCg = child.gameObject.AddComponent<CanvasGroup>();
                }

                childCg.alpha = 0f;
                float delay = Mathf.Min(0.24f, idx * 0.028f);
                int tweenId = LeanTween.alphaCanvas(childCg, 1f, 0.16f)
                    .setDelay(delay)
                    .setIgnoreTimeScale(true)
                    .uniqueId;
                _staggerTweenIds.Add(tweenId);
                idx++;
            }
        }

        private void CacheDefaults()
        {
            RectTransform target = _animatedTarget != null ? _animatedTarget : transform as RectTransform;
            if (!_hasDefaultPos && target != null)
            {
                _defaultAnchoredPos = target.anchoredPosition;
                _hasDefaultPos = true;
            }
        }

        private void EnsureCanvasGroup(GameObject targetGo)
        {
            if (_canvasGroup == null)
            {
                _canvasGroup = targetGo.GetComponent<CanvasGroup>();
                if (_canvasGroup == null)
                {
                    _canvasGroup = targetGo.AddComponent<CanvasGroup>();
                }
            }
        }
    }
}
