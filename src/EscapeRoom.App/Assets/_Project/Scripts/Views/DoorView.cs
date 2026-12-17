using System;
using EscapeRoom.App.Audio;
using UnityEngine;

namespace EscapeRoom.App.Views
{
    /// <summary>
    /// Stage 3 Seam #2: Hợp đồng điều khiển trình diễn cửa thoát hiểm (2 cánh trượt ngang hoặc 1 cánh trượt dọc).
    /// </summary>
    public interface IDoorPresentation
    {
        bool IsUnlocked { get; }
        event Action<bool> OnDoorMotionStarted;
        void SetUnlocked(bool isUnlocked, bool immediate = false);
        void PlayLockedShake();
    }

    /// <summary>
    /// Lớp View cho cửa thoát hiểm: hỗ trợ cửa 2 cánh trượt ngang (±0.95m) kèm StatusBar/StatusLight Đỏ -> Xanh,
    /// âm thanh 3D, rung khi bị khóa, và fallback trượt dọc cho Room prefab cũ.
    /// </summary>
    public class DoorView : MonoBehaviour, IDoorPresentation
    {
        [Header("Legacy Vertical Fallback")]
        [SerializeField] private float _openSlideHeight = 2.8f;
        [SerializeField] private bool _autoSlideFromBounds = true;
        [SerializeField] private float _extraClearance = 0.25f;
        [SerializeField] private float _openDuration = 0.8f;

        [Header("2-Leaf Blast Door")]
        [SerializeField] private Transform _leftWing;
        [SerializeField] private Transform _rightWing;
        [SerializeField] private float _wingSlideDistance = 0.95f;
        [SerializeField] private MeshRenderer _statusBarRenderer;
        [SerializeField] private Light _statusLight;
        [SerializeField] private Color _lockedStatusColor = new Color(1f, 0.16f, 0.14f, 1f);
        [SerializeField] private Color _unlockedStatusColor = new Color(0.18f, 1f, 0.48f, 1f);

        [Header("3D Audio")]
        [SerializeField] private SpatialAudioEmitter _audioEmitter;
        [SerializeField] private AudioClip _doorSlideClip;
        [SerializeField] private AudioClip _doorLockedClip;

        public event Action<bool> OnDoorMotionStarted;

        private Vector3 _closedPosition;
        private Vector3 _leftClosedLocalPos;
        private Vector3 _rightClosedLocalPos;
        private Collider[] _colliders;
        private Material _statusMaterialInstance;
        private float _effectiveSlideHeight;
        private bool _isUnlocked;
        private bool _isShaking;

        public bool IsUnlocked => _isUnlocked;
        public bool AutoSlideFromBounds => _autoSlideFromBounds;
        public float ConfiguredSlideHeight => _openSlideHeight;

        private void Awake()
        {
            _closedPosition = transform.position;
            _colliders = GetComponentsInChildren<Collider>(includeInactive: true);
            AutoResolveBlastDoorParts();

            if (_leftWing != null)
            {
                _leftClosedLocalPos = _leftWing.localPosition;
            }

            if (_rightWing != null)
            {
                _rightClosedLocalPos = _rightWing.localPosition;
            }

            if (_statusBarRenderer != null)
            {
                _statusMaterialInstance = _statusBarRenderer.material;
            }

            _effectiveSlideHeight = ComputeEffectiveSlideHeight();
            ApplyStatusVisuals(false);
        }

        private void OnDestroy()
        {
            if (_statusMaterialInstance != null)
            {
                Destroy(_statusMaterialInstance);
            }
        }

        public float ComputeEffectiveSlideHeight()
        {
            float slide = _openSlideHeight;
            if (!_autoSlideFromBounds)
            {
                return slide;
            }

            Renderer[] renderers = GetComponentsInChildren<Renderer>(includeInactive: true);
            bool hasBounds = false;
            Bounds combined = new Bounds(transform.position, Vector3.zero);
            foreach (Renderer r in renderers)
            {
                if (r == null)
                {
                    continue;
                }

                if (!hasBounds)
                {
                    combined = r.bounds;
                    hasBounds = true;
                }
                else
                {
                    combined.Encapsulate(r.bounds);
                }
            }

            if (hasBounds)
            {
                slide = Mathf.Max(slide, combined.size.y + Mathf.Max(0f, _extraClearance));
            }

            return slide;
        }

        public void SetUnlocked(bool isUnlocked, bool immediate = false)
        {
            bool changed = _isUnlocked != isUnlocked;
            _isUnlocked = isUnlocked;
            SetCollidersEnabled(!isUnlocked);
            ApplyStatusVisuals(isUnlocked);

            if (!immediate && changed)
            {
                OnDoorMotionStarted?.Invoke(isUnlocked);
                if (isUnlocked && _doorSlideClip != null && _audioEmitter != null)
                {
                    _audioEmitter.PlayOneShot(_doorSlideClip, 0.9f);
                }
            }

            if (_leftWing != null && _rightWing != null)
            {
                LeanTween.cancel(_leftWing.gameObject);
                LeanTween.cancel(_rightWing.gameObject);

                Vector3 leftTarget = isUnlocked
                    ? _leftClosedLocalPos + new Vector3(-_wingSlideDistance, 0f, 0f)
                    : _leftClosedLocalPos;
                Vector3 rightTarget = isUnlocked
                    ? _rightClosedLocalPos + new Vector3(_wingSlideDistance, 0f, 0f)
                    : _rightClosedLocalPos;

                if (immediate)
                {
                    _leftWing.localPosition = leftTarget;
                    _rightWing.localPosition = rightTarget;
                }
                else
                {
                    LeanTween.moveLocal(_leftWing.gameObject, leftTarget, _openDuration).setEaseOutCubic();
                    LeanTween.moveLocal(_rightWing.gameObject, rightTarget, _openDuration).setEaseOutCubic();
                }

                return;
            }

            LeanTween.cancel(gameObject);
            if (_effectiveSlideHeight <= 0f)
            {
                _effectiveSlideHeight = ComputeEffectiveSlideHeight();
            }

            Vector3 targetPos = isUnlocked
                ? _closedPosition + new Vector3(0f, _effectiveSlideHeight, 0f)
                : _closedPosition;

            if (immediate)
            {
                transform.position = targetPos;
                return;
            }

            LeanTween.move(gameObject, targetPos, _openDuration).setEaseOutCubic();
        }

        public void PlayLockedShake()
        {
            if (_isShaking || _isUnlocked)
            {
                return;
            }

            _isShaking = true;
            if (_doorLockedClip != null && _audioEmitter != null)
            {
                _audioEmitter.PlayOneShot(_doorLockedClip, 0.85f);
            }

            Vector3 basePos = transform.position;
            LeanTween.moveX(gameObject, basePos.x + 0.045f, 0.045f)
                .setLoopPingPong(2)
                .setEaseInOutSine()
                .setOnComplete(() =>
                {
                    transform.position = basePos;
                    _isShaking = false;
                });
        }

        private void AutoResolveBlastDoorParts()
        {
            if (_leftWing == null)
            {
                _leftWing = transform.Find("DoorLeaf_L");
            }

            if (_rightWing == null)
            {
                _rightWing = transform.Find("DoorLeaf_R");
            }

            if (_statusBarRenderer == null)
            {
                Transform bar = transform.Find("StatusBar");
                if (bar != null)
                {
                    _statusBarRenderer = bar.GetComponent<MeshRenderer>();
                }
            }

            if (_statusLight == null)
            {
                Transform lightObj = transform.Find("StatusLight");
                if (lightObj != null)
                {
                    _statusLight = lightObj.GetComponent<Light>();
                }
            }

            if (_audioEmitter == null)
            {
                _audioEmitter = GetComponent<SpatialAudioEmitter>();
            }
        }

        private void ApplyStatusVisuals(bool isUnlocked)
        {
            Color targetColor = isUnlocked ? _unlockedStatusColor : _lockedStatusColor;

            if (_statusLight != null)
            {
                _statusLight.color = targetColor;
            }

            if (_statusMaterialInstance != null)
            {
                if (_statusMaterialInstance.HasProperty("_BaseColor"))
                {
                    _statusMaterialInstance.SetColor("_BaseColor", targetColor);
                }
                else
                {
                    _statusMaterialInstance.color = targetColor;
                }

                if (_statusMaterialInstance.HasProperty("_EmissionColor"))
                {
                    _statusMaterialInstance.EnableKeyword("_EMISSION");
                    _statusMaterialInstance.SetColor("_EmissionColor", targetColor * 2.4f);
                }
            }
        }

        private void SetCollidersEnabled(bool isEnabled)
        {
            if (_colliders == null)
            {
                return;
            }

            foreach (Collider col in _colliders)
            {
                if (col != null)
                {
                    col.enabled = isEnabled;
                }
            }
        }
    }
}
