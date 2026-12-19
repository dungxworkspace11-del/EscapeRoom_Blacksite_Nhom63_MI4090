using System;
using System.Collections;
using EscapeRoom.App.Audio;
using EscapeRoom.Core.Enums;
using UnityEngine;

namespace EscapeRoom.App.Views
{
    /// <summary>
    /// Stage 3 Seam #2: Hợp đồng điều khiển trình diễn cửa thoát hiểm (2 cánh trượt ngang, 1 cánh trượt ngang hoặc trượt dọc).
    /// </summary>
    public interface IDoorPresentation
    {
        bool IsUnlocked { get; }
        event Action<bool> OnDoorMotionStarted;
        void SetUnlocked(bool isUnlocked, bool immediate = false);
        void PlayLockedShake();
    }

    /// <summary>
    /// Lớp View cho cửa thoát hiểm: dùng localPosition tránh lỗi khi dời prefab,
    /// hỗ trợ 2 cánh trượt ngang / 1 cánh trượt ngang (`base_door01`) / fallback trượt dọc,
    /// tự tính biên trượt theo Renderer.bounds, chốt cơ học, đèn spill, và chuỗi mở khóa 4 bước (~1.10s).
    /// </summary>
    public class DoorView : MonoBehaviour, IDoorPresentation
    {
        private const float MinHorizontalSlideDistance = 0.85f;
        private const float HorizontalPocketClearance = 0.04f;
        private const float Stage1UnlockBeepDuration = 0.22f;
        private const float Stage2SlideDuration = 0.80f;
        private const float Stage3ColliderDisableProgress = 0.66f; // ~0.75s trong chuỗi 1.02s
        private const float CloseSequenceDuration = 0.75f;
        private const float CloseColliderEnableProgress = 0.82f;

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
        [SerializeField] private Color _amberStatusColor = new Color(0.961f, 0.620f, 0.043f, 1f); // #F59E0B
        [SerializeField] private Color _unlockedStatusColor = new Color(0.063f, 0.725f, 0.506f, 1f); // #10B981

        [Header("Single-Leaf Sliding Door")]
        [SerializeField] private Transform _singleSlidingLeaf;
        [SerializeField] private Vector3 _singleSlideOffset = new Vector3(-1.4f, 0f, 0f);

        [Header("Horizontal Bounds, Bolts & Spill Light")]
        [SerializeField] private bool _autoComputeSlideFromBounds = true;
        [SerializeField] private Transform[] _boltTransforms;
        [SerializeField] private Vector3 _boltRetractLocalAxis = new Vector3(-1f, 0f, 0f);
        [SerializeField] private float _boltRetractDistance = 0.16f;
        [SerializeField] private Light _openSpillLight;
        [SerializeField] private float _spillLightTargetIntensity = 2.2f;

        [Header("3D Audio")]
        [SerializeField] private SpatialAudioEmitter _audioEmitter;
        [SerializeField] private AudioClip _doorSlideClip;
        [SerializeField] private AudioClip _doorLockedClip;
        [SerializeField] private AudioClip _doorUnlockBeepClip;
        [SerializeField] private AudioClip _doorMotorLoopClip;
        [SerializeField] private AudioClip _doorThudClip;
        [SerializeField] private AudioClip _doorCloseClip;

        public event Action<bool> OnDoorMotionStarted;

        private Vector3 _closedLocalPos;
        private Vector3 _leftClosedLocalPos;
        private Vector3 _rightClosedLocalPos;
        private Vector3 _singleClosedLocalPos;
        private Vector3[] _boltClosedLocalPositions;
        private Collider[] _colliders;
        private Material _statusMaterialInstance;
        private float _effectiveSlideHeight;
        private float _effectiveWingSlideDistance;
        private Vector3 _effectiveSingleSlideOffset;
        private bool _isUnlocked;
        private bool _isShaking;
        private Coroutine _motionCoroutine;

        public bool IsUnlocked => _isUnlocked;
        public bool AutoSlideFromBounds => _autoSlideFromBounds;
        public float ConfiguredSlideHeight => _openSlideHeight;

        private void Awake()
        {
            _closedLocalPos = transform.localPosition;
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

            if (_singleSlidingLeaf != null)
            {
                _singleClosedLocalPos = _singleSlidingLeaf.localPosition;
            }

            CacheBoltClosedPositions();

            if (_statusBarRenderer != null)
            {
                _statusMaterialInstance = _statusBarRenderer.material;
            }

            if (_openSpillLight != null)
            {
                if (_spillLightTargetIntensity <= 0.01f && _openSpillLight.intensity > 0.01f)
                {
                    _spillLightTargetIntensity = _openSpillLight.intensity;
                }

                _openSpillLight.intensity = 0f;
                _openSpillLight.enabled = false;
            }

            _effectiveSlideHeight = ComputeEffectiveSlideHeight();
            ComputeHorizontalSlideDistances();
            ApplyStatusColor(_lockedStatusColor);
        }

        private void OnDisable()
        {
            CancelActiveMotion(restoreShakeRoot: true);
        }

        private void OnDestroy()
        {
            CancelActiveMotion(restoreShakeRoot: false);

            if (_audioEmitter != null)
            {
                _audioEmitter.StopLoop();
            }

            if (_statusMaterialInstance != null)
            {
                Destroy(_statusMaterialInstance);
                _statusMaterialInstance = null;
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
            if (!changed && !immediate && _motionCoroutine == null)
            {
                return;
            }

            _isUnlocked = isUnlocked;
            CancelActiveMotion(restoreShakeRoot: true);

            if (immediate || !gameObject.activeInHierarchy)
            {
                SetCollidersEnabled(!isUnlocked);
                ApplyStatusColor(isUnlocked ? _unlockedStatusColor : _lockedStatusColor);
                ApplyDoorProgressImmediate(isUnlocked ? 1f : 0f);
                ApplyBoltsProgress(isUnlocked ? 1f : 0f);
                ApplySpillLightProgress(isUnlocked ? 1f : 0f);
                return;
            }

            if (isUnlocked)
            {
                _motionCoroutine = StartCoroutine(OpenSequenceCoroutine());
            }
            else
            {
                _motionCoroutine = StartCoroutine(CloseSequenceCoroutine(changed));
            }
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
            else if (AudioManager.Instance != null)
            {
                AudioManager.Instance.OnPlayAudio(AudioEventType.AtmLocked);
            }

            LeanTween.cancel(gameObject);
            transform.localPosition = _closedLocalPos;
            LeanTween.moveLocalX(gameObject, _closedLocalPos.x + 0.045f, 0.045f)
                .setLoopPingPong(2)
                .setEaseInOutSine()
                .setOnComplete(() =>
                {
                    if (this != null)
                    {
                        transform.localPosition = _closedLocalPos;
                        _isShaking = false;
                    }
                });
        }

        private IEnumerator OpenSequenceCoroutine()
        {
            // Giữ collider BẬT tại t=0 cho tới khi cánh trượt đủ rộng (~0.75s)
            SetCollidersEnabled(true);

            // Stage 1 (0.00..0.22s): Nháy đèn Amber #F59E0B, phát tiếng unlock beep & rút chốt cơ học
            PlayUnlockBeep();

            float elapsed = 0f;
            while (elapsed < Stage1UnlockBeepDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Stage1UnlockBeepDuration);
                bool amberBlinkOn = Mathf.FloorToInt(elapsed / 0.07f) % 2 == 0;
                ApplyStatusColor(amberBlinkOn ? _amberStatusColor : _amberStatusColor * 0.45f);
                ApplyBoltsProgress(EaseInOutCubic(t));
                yield return null;
            }

            ApplyBoltsProgress(1f);

            // Stage 2 (0.22..1.02s): Phát tín hiệu mở cửa, trượt cánh, chạy motor loop & bật dần spill light
            OnDoorMotionStarted?.Invoke(true);
            StartOpenMotorAudio();

            float slideDuration = Mathf.Max(0.25f, _openDuration > 0.01f ? _openDuration : Stage2SlideDuration);
            float slideElapsed = 0f;
            bool collidersDisabled = false;

            while (slideElapsed < slideDuration)
            {
                slideElapsed += Time.deltaTime;
                float rawT = Mathf.Clamp01(slideElapsed / slideDuration);
                float easedT = EaseInOutCubic(rawT);

                ApplyDoorProgressImmediate(easedT);
                ApplySpillLightProgress(easedT);

                // Stage 3 (~0.75s / >=66% hành trình mở): Tắt collider để người chơi đi qua mượt
                if (!collidersDisabled && rawT >= Stage3ColliderDisableProgress)
                {
                    collidersDisabled = true;
                    SetCollidersEnabled(false);
                }

                yield return null;
            }

            // Stage 4 (1.02s): Ngắt motor loop, phát tiếng thud cuối hành trình & chốt xanh Emerald
            if (_audioEmitter != null)
            {
                _audioEmitter.StopLoop();
            }

            ApplyDoorProgressImmediate(1f);
            ApplySpillLightProgress(1f);
            SetCollidersEnabled(false);
            PlayDoorEndThud();
            ApplyStatusColor(_unlockedStatusColor);

            _motionCoroutine = null;
        }

        private IEnumerator CloseSequenceCoroutine(bool notify)
        {
            if (notify)
            {
                OnDoorMotionStarted?.Invoke(false);
            }

            if (_audioEmitter != null)
            {
                _audioEmitter.StopLoop();
                AudioClip closeClip = _doorCloseClip != null ? _doorCloseClip : _doorSlideClip;
                if (closeClip != null)
                {
                    _audioEmitter.PlayOneShot(closeClip, 0.85f);
                }
            }

            ApplyStatusColor(_amberStatusColor);

            float duration = Mathf.Max(0.25f, CloseSequenceDuration);
            float elapsed = 0f;
            bool collidersRestored = false;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float rawT = Mathf.Clamp01(elapsed / duration);
                float openFactor = 1f - EaseInOutCubic(rawT);

                ApplyDoorProgressImmediate(openFactor);
                ApplySpillLightProgress(openFactor);

                if (rawT >= 0.75f)
                {
                    float boltCloseT = Mathf.Clamp01((rawT - 0.75f) / 0.25f);
                    ApplyBoltsProgress(1f - boltCloseT);
                }

                if (!collidersRestored && rawT >= CloseColliderEnableProgress)
                {
                    collidersRestored = true;
                    SetCollidersEnabled(true);
                }

                yield return null;
            }

            ApplyDoorProgressImmediate(0f);
            ApplyBoltsProgress(0f);
            ApplySpillLightProgress(0f);
            SetCollidersEnabled(true);
            ApplyStatusColor(_lockedStatusColor);

            _motionCoroutine = null;
        }

        private void CancelActiveMotion(bool restoreShakeRoot)
        {
            if (_motionCoroutine != null)
            {
                StopCoroutine(_motionCoroutine);
                _motionCoroutine = null;
            }

            if (_audioEmitter != null)
            {
                _audioEmitter.StopLoop();
            }

            LeanTween.cancel(gameObject);
            if (_leftWing != null) LeanTween.cancel(_leftWing.gameObject);
            if (_rightWing != null) LeanTween.cancel(_rightWing.gameObject);
            if (_singleSlidingLeaf != null) LeanTween.cancel(_singleSlidingLeaf.gameObject);

            if (restoreShakeRoot && _isShaking)
            {
                transform.localPosition = _closedLocalPos;
            }

            _isShaking = false;
        }

        private void ApplyDoorProgressImmediate(float openT)
        {
            openT = Mathf.Clamp01(openT);

            if (_leftWing != null && _rightWing != null)
            {
                float dist = _effectiveWingSlideDistance > 0f ? _effectiveWingSlideDistance : _wingSlideDistance;
                _leftWing.localPosition = _leftClosedLocalPos + new Vector3(-dist * openT, 0f, 0f);
                _rightWing.localPosition = _rightClosedLocalPos + new Vector3(dist * openT, 0f, 0f);
                return;
            }

            if (_singleSlidingLeaf != null)
            {
                _singleSlidingLeaf.localPosition = _singleClosedLocalPos + (_effectiveSingleSlideOffset * openT);
                return;
            }

            if (_effectiveSlideHeight <= 0f)
            {
                _effectiveSlideHeight = ComputeEffectiveSlideHeight();
            }

            transform.localPosition = _closedLocalPos + new Vector3(0f, _effectiveSlideHeight * openT, 0f);
        }

        private void ApplyBoltsProgress(float retractT)
        {
            if (_boltTransforms == null || _boltClosedLocalPositions == null)
            {
                return;
            }

            Vector3 localAxis = _boltRetractLocalAxis.sqrMagnitude > 0.0001f
                ? _boltRetractLocalAxis.normalized
                : Vector3.left;

            int count = Mathf.Min(_boltTransforms.Length, _boltClosedLocalPositions.Length);
            for (int i = 0; i < count; i++)
            {
                Transform bolt = _boltTransforms[i];
                if (bolt == null)
                {
                    continue;
                }

                Vector3 retractDelta = (bolt.localRotation * localAxis) * (_boltRetractDistance * retractT);
                bolt.localPosition = _boltClosedLocalPositions[i] + retractDelta;
            }
        }

        private void ApplySpillLightProgress(float openT)
        {
            if (_openSpillLight == null)
            {
                return;
            }

            bool shouldEnable = openT > 0.01f;
            if (_openSpillLight.enabled != shouldEnable)
            {
                _openSpillLight.enabled = shouldEnable;
            }

            _openSpillLight.intensity = Mathf.Lerp(0f, _spillLightTargetIntensity, openT);
        }

        private void PlayUnlockBeep()
        {
            AudioClip beep = _doorUnlockBeepClip != null ? _doorUnlockBeepClip : _doorSlideClip;
            if (beep != null && _audioEmitter != null)
            {
                _audioEmitter.PlayOneShot(beep, 0.85f);
            }
            else if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayDoorUnlockSequenceBeep();
            }
        }

        private void StartOpenMotorAudio()
        {
            if (_audioEmitter == null)
            {
                return;
            }

            if (_doorMotorLoopClip != null)
            {
                _audioEmitter.SetLoopClip(_doorMotorLoopClip, shouldPlay: true, volumeScale: 0.85f);
            }
            else if (_doorSlideClip != null)
            {
                _audioEmitter.PlayOneShot(_doorSlideClip, 0.9f);
            }
        }

        private void PlayDoorEndThud()
        {
            if (_doorThudClip != null && _audioEmitter != null)
            {
                _audioEmitter.PlayOneShot(_doorThudClip, 0.95f);
            }
            else if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayDoorThud();
            }
        }

        private void ComputeHorizontalSlideDistances()
        {
            _effectiveWingSlideDistance = _wingSlideDistance;
            _effectiveSingleSlideOffset = _singleSlideOffset;

            if (!_autoComputeSlideFromBounds)
            {
                return;
            }

            if (_leftWing != null && _rightWing != null)
            {
                float leftWidth = ComputeWingLocalXExtent(_leftWing);
                float rightWidth = ComputeWingLocalXExtent(_rightWing);
                float maxLeafWidth = Mathf.Max(leftWidth, rightWidth);
                if (maxLeafWidth > 0.05f)
                {
                    _effectiveWingSlideDistance = Mathf.Max(
                        MinHorizontalSlideDistance,
                        maxLeafWidth - HorizontalPocketClearance);
                }
            }
            else if (_singleSlidingLeaf != null)
            {
                float singleWidth = ComputeWingLocalXExtent(_singleSlidingLeaf);
                if (singleWidth > 0.05f)
                {
                    float sign = _singleSlideOffset.x > 0.001f ? 1f : -1f;
                    float slideDist = Mathf.Max(
                        MinHorizontalSlideDistance,
                        singleWidth - HorizontalPocketClearance);
                    _effectiveSingleSlideOffset = new Vector3(
                        sign * slideDist,
                        _singleSlideOffset.y,
                        _singleSlideOffset.z);
                }
            }
        }

        private float ComputeWingLocalXExtent(Transform wing)
        {
            if (wing == null)
            {
                return 0f;
            }

            Renderer[] renderers = wing.GetComponentsInChildren<Renderer>(includeInactive: true);
            bool hasBounds = false;
            Bounds combined = new Bounds(wing.position, Vector3.zero);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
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

            if (!hasBounds)
            {
                return 0f;
            }

            Vector3 localRight = transform.right;
            float projectedWidth =
                Mathf.Abs(localRight.x) * combined.size.x +
                Mathf.Abs(localRight.y) * combined.size.y +
                Mathf.Abs(localRight.z) * combined.size.z;
            return projectedWidth;
        }

        private void CacheBoltClosedPositions()
        {
            if (_boltTransforms == null || _boltTransforms.Length == 0)
            {
                _boltClosedLocalPositions = null;
                return;
            }

            _boltClosedLocalPositions = new Vector3[_boltTransforms.Length];
            for (int i = 0; i < _boltTransforms.Length; i++)
            {
                if (_boltTransforms[i] != null)
                {
                    _boltClosedLocalPositions[i] = _boltTransforms[i].localPosition;
                }
            }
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

            if (_singleSlidingLeaf == null && _leftWing == null && _rightWing == null)
            {
                _singleSlidingLeaf = FindChildRecursive(transform, "base_door01");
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

            if (_openSpillLight == null)
            {
                Transform spillObj = transform.Find("OpenSpillLight");
                if (spillObj != null)
                {
                    _openSpillLight = spillObj.GetComponent<Light>();
                }
            }

            if (_audioEmitter == null)
            {
                _audioEmitter = GetComponent<SpatialAudioEmitter>();
            }
        }

        private void ApplyStatusColor(Color targetColor)
        {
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

        private static Transform FindChildRecursive(Transform parent, string targetName)
        {
            foreach (Transform child in parent)
            {
                if (child.name == targetName)
                {
                    return child;
                }

                Transform nested = FindChildRecursive(child, targetName);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }

        private static float EaseInOutCubic(float t)
        {
            return t < 0.5f
                ? 4f * t * t * t
                : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
        }
    }
}

