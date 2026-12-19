using System.Collections;
using EscapeRoom.App.Interaction;
using EscapeRoom.App.UI;
using EscapeRoom.Core.Enums;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeRoom.App.Views
{
    /// <summary>
    /// Lớp View cho Bảng khóa an ninh (Cipher Lock / Keypad gắn tường):
    /// Thực thi IInteractableView (Seam #1), cache _defaultPanelScale tránh phình màn hình,
    /// xoay núm vặn khi thao tác, rung khung máy khi bị khóa, và pulse Emerald #10B981 khi khớp ngàm.
    /// </summary>
    public class AtmView : MonoBehaviour, IInteractableView
    {
        private const string DefaultPanelName = "ScreenPanel";
        private const string DefaultBeaconName = "ColorBeacon";

        private static readonly Color MatchedEmeraldColor = new Color(0.063f, 0.725f, 0.506f, 1f);
        private static readonly Color DeniedRedColor = new Color(1f, 0.18f, 0.18f, 1f);

        [SerializeField] private GameObject _screenPanel;
        [SerializeField] private TMP_Text _screenText;
        [SerializeField] private MeshRenderer _accentRenderer;
        [SerializeField] private Light _matchBeaconLight;
        [SerializeField] private Transform _chassisTransform;
        [SerializeField] private Transform _dialTransform;
        [SerializeField] private Vector3 _dialStepEuler = new Vector3(0f, 0f, 90f);
        [SerializeField] private float _tweenDuration = 0.25f;

        private string _atmId = string.Empty;
        private AtmColor _atmColor = AtmColor.Green;
        private string _basePromptMessage = string.Empty;
        private string _liveSlotSummary = string.Empty;
        private Vector3 _defaultPanelScale = Vector3.one;
        private Vector3 _defaultChassisScale = Vector3.one;
        private Vector3 _defaultChassisLocalPos = Vector3.zero;
        private Vector3 _defaultAccentScale = Vector3.one;
        private Vector3 _defaultAccentLocalPos = Vector3.zero;
        private Vector3 _dialBaseLocalEuler = Vector3.zero;
        private int _dialStepCount;
        private float _idlePhase;
        private float _accentPopEndTime;
        private Material _defaultAccentMaterial;
        private Color _defaultBeaconLightColor = Color.white;
        private float _defaultBeaconLightIntensity = 3.5f;
        private bool _hasDefaultLightColor;
        private bool _isPromptVisible;
        private bool _isLocked;
        private bool _isMatched;
        private Graphic[] _screenGraphics;
        private Color[] _defaultScreenGraphicColors;
        private Coroutine _flashCoroutine;
        private Coroutine _shakeCoroutine;

        public string AtmId => _atmId;
        public bool IsPromptVisible => _isPromptVisible;
        public bool IsMatched => _isMatched;

        public string EntityId => _atmId;
        public string PromptActionLabel => _isLocked ? "Khóa — Cần thẻ từ" : "Xoay khớp khóa [E]";
        public bool CanOpenModal => false;

        private void Awake()
        {
            AutoResolveReferences();
            if (_screenPanel != null)
            {
                Vector3 currentScale = _screenPanel.transform.localScale;
                _defaultPanelScale = currentScale == Vector3.zero ? Vector3.one : currentScale;
                CacheScreenGraphicColors();
            }

            if (_chassisTransform != null)
            {
                _defaultChassisScale = _chassisTransform.localScale;
                _defaultChassisLocalPos = _chassisTransform.localPosition;
            }

            if (_dialTransform != null)
            {
                _dialBaseLocalEuler = _dialTransform.localEulerAngles;
            }

            if (_accentRenderer != null)
            {
                _defaultAccentScale = _accentRenderer.transform.localScale;
                _defaultAccentLocalPos = _accentRenderer.transform.localPosition;
                _idlePhase = Mathf.Abs(GetInstanceID() * 0.37f);
            }

            if (_matchBeaconLight != null)
            {
                _defaultBeaconLightColor = _matchBeaconLight.color;
                _defaultBeaconLightIntensity = _matchBeaconLight.intensity;
                _hasDefaultLightColor = true;
            }

            HideImmediate();
        }

        private void OnDestroy()
        {
            if (_flashCoroutine != null)
            {
                StopCoroutine(_flashCoroutine);
                _flashCoroutine = null;
            }

            if (_shakeCoroutine != null)
            {
                StopCoroutine(_shakeCoroutine);
                _shakeCoroutine = null;
            }

            if (_dialTransform != null)
            {
                LeanTween.cancel(_dialTransform.gameObject);
            }

            if (_chassisTransform != null)
            {
                LeanTween.cancel(_chassisTransform.gameObject);
            }

            if (_screenPanel != null)
            {
                LeanTween.cancel(_screenPanel);
            }

            if (_accentRenderer != null)
            {
                LeanTween.cancel(_accentRenderer.gameObject);
            }
        }

        private void Update()
        {
            if (_accentRenderer == null)
            {
                return;
            }

            // Procedural idle holo-beacon pulse & gentle float (Terminal_01.fbx has no baked keyframes)
            float speed = _isMatched ? 4.2f : 2.1f;
            float wave = Mathf.Sin(Time.time * speed + _idlePhase);
            Vector3 pos = _defaultAccentLocalPos;
            pos.y += wave * (_isMatched ? 0.024f : 0.014f);
            _accentRenderer.transform.localPosition = pos;

            if (Time.time >= _accentPopEndTime)
            {
                float pulse = 1f + wave * (_isMatched ? 0.08f : 0.04f);
                _accentRenderer.transform.localScale = new Vector3(
                    _defaultAccentScale.x * pulse,
                    _defaultAccentScale.y * (1f + wave * 0.12f),
                    _defaultAccentScale.z * pulse);
            }
        }

        public void Initialize(string atmId, AtmColor color, Material accentMaterial)
        {
            _atmId = atmId ?? string.Empty;
            _atmColor = color;
            _defaultAccentMaterial = accentMaterial;
            _isMatched = false;
            _liveSlotSummary = string.Empty;

            ApplyColorHint(accentMaterial);
            if (_matchBeaconLight != null && _hasDefaultLightColor)
            {
                _matchBeaconLight.color = _defaultBeaconLightColor;
            }

            _basePromptMessage = $"Khóa {LockTextLocalizer.ColorToVietnamese(color)}";
            RefreshScreenText();
            HideImmediate();
        }

        public void SetLiveSlotSummary(string summaryText)
        {
            _liveSlotSummary = summaryText ?? string.Empty;
            RefreshScreenText();
        }

        public void SetMatchState(bool isMatched, Material matchedMaterial, Material defaultMaterial = null)
        {
            bool newlyMatched = !_isMatched && isMatched;
            _isMatched = isMatched;
            Material targetMat = isMatched
                ? (matchedMaterial != null ? matchedMaterial : _defaultAccentMaterial)
                : (defaultMaterial != null ? defaultMaterial : _defaultAccentMaterial);

            if (targetMat != null)
            {
                ApplyColorHint(targetMat);
            }

            if (_matchBeaconLight != null)
            {
                _matchBeaconLight.color = isMatched
                    ? MatchedEmeraldColor
                    : (_hasDefaultLightColor ? _defaultBeaconLightColor : Color.white);
            }

            if (newlyMatched && gameObject.activeInHierarchy)
            {
                PlayMatchedLockInEffects();
            }
        }

        public void SetHighlight(bool inRange, string prompt, bool isLocked)
        {
            _isLocked = isLocked;
            SetPromptVisible(inRange, prompt);
        }

        public void OnInteracted(bool success)
        {
            if (_screenPanel != null && _isPromptVisible)
            {
                LeanTween.cancel(_screenPanel);
                _screenPanel.transform.localScale = _defaultPanelScale * (success ? 1.12f : 0.92f);
                LeanTween.scale(_screenPanel, _defaultPanelScale, 0.16f).setEaseOutBack();
            }

            if (_chassisTransform != null)
            {
                LeanTween.cancel(_chassisTransform.gameObject);
                _chassisTransform.localScale = new Vector3(
                    _defaultChassisScale.x * (success ? 1.035f : 0.98f),
                    _defaultChassisScale.y * (success ? 0.965f : 1.02f),
                    _defaultChassisScale.z * (success ? 1.035f : 0.98f));
                LeanTween.scale(_chassisTransform.gameObject, _defaultChassisScale, 0.22f).setEaseOutBack();
            }

            if (_accentRenderer != null)
            {
                _accentPopEndTime = Time.time + 0.22f;
                LeanTween.cancel(_accentRenderer.gameObject);
                _accentRenderer.transform.localScale = _defaultAccentScale * (success ? 1.35f : 1.15f);
                LeanTween.scale(_accentRenderer.gameObject, _defaultAccentScale, 0.20f).setEaseOutQuad();
            }

            if (success)
            {
                if (_dialTransform != null)
                {
                    _dialStepCount++;
                    LeanTween.cancel(_dialTransform.gameObject);
                    Vector3 targetEuler = _dialBaseLocalEuler + _dialStepEuler * _dialStepCount;
                    LeanTween.rotateLocal(_dialTransform.gameObject, targetEuler, 0.24f).setEaseOutBack();
                }
            }
            else
            {
                TriggerDeniedShakeAndFlash();
            }
        }

        public void SetPromptVisible(bool isVisible, string promptMessage)
        {
            if (!string.IsNullOrEmpty(promptMessage))
            {
                SetPromptText(promptMessage);
            }

            if (_screenPanel == null || _isPromptVisible == isVisible)
            {
                return;
            }

            _isPromptVisible = isVisible;
            LeanTween.cancel(_screenPanel);

            if (isVisible)
            {
                _screenPanel.SetActive(true);
                LeanTween.scale(_screenPanel, _defaultPanelScale, _tweenDuration).setEaseOutBack();
            }
            else
            {
                LeanTween.scale(_screenPanel, Vector3.zero, _tweenDuration)
                    .setEaseInQuad()
                    .setOnComplete(DisablePanelIfHidden);
            }
        }

        public void SetPromptText(string message)
        {
            _basePromptMessage = LockTextLocalizer.Localize(message ?? string.Empty);
            RefreshScreenText();
        }

        private void RefreshScreenText()
        {
            if (_screenText == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(_liveSlotSummary))
            {
                _screenText.text = _basePromptMessage;
            }
            else if (string.IsNullOrWhiteSpace(_basePromptMessage))
            {
                _screenText.text = _liveSlotSummary;
            }
            else
            {
                _screenText.text = $"{_basePromptMessage}\n{_liveSlotSummary}";
            }
        }

        private void HideImmediate()
        {
            _isPromptVisible = false;
            if (_screenPanel == null)
            {
                return;
            }

            LeanTween.cancel(_screenPanel);
            _screenPanel.transform.localScale = Vector3.zero;
            _screenPanel.SetActive(false);
        }

        private void DisablePanelIfHidden()
        {
            if (!_isPromptVisible && _screenPanel != null)
            {
                _screenPanel.SetActive(false);
            }
        }

        private void AutoResolveReferences()
        {
            if (_screenText == null)
            {
                _screenText = GetComponentInChildren<TMP_Text>(includeInactive: true);
            }

            if (_screenPanel == null && _screenText != null && _screenText.transform.parent != null)
            {
                _screenPanel = _screenText.transform.parent.gameObject;
            }

            if (_screenPanel == null)
            {
                Transform found = FindChildRecursive(transform, DefaultPanelName);
                if (found != null)
                {
                    _screenPanel = found.gameObject;
                }
            }

            if (_accentRenderer == null)
            {
                Transform beacon = FindChildRecursive(transform, DefaultBeaconName);
                if (beacon != null)
                {
                    _accentRenderer = beacon.GetComponent<MeshRenderer>();
                }
            }

            if (_matchBeaconLight == null)
            {
                _matchBeaconLight = GetComponentInChildren<Light>(includeInactive: true);
            }

            if (_chassisTransform == null)
            {
                Transform chassis = FindChildRecursive(transform, "Chassis");
                if (chassis != null)
                {
                    _chassisTransform = chassis;
                }
            }

            if (_dialTransform == null)
            {
                _dialTransform = FindChildRecursive(transform, "DialCore");
                if (_dialTransform == null)
                {
                    _dialTransform = FindChildRecursive(transform, "RotateDial");
                }
            }
        }

        private void PlayMatchedLockInEffects()
        {
            if (_chassisTransform != null)
            {
                LeanTween.cancel(_chassisTransform.gameObject);
                _chassisTransform.localScale = _defaultChassisScale * 1.06f;
                LeanTween.scale(_chassisTransform.gameObject, _defaultChassisScale, 0.28f).setEaseOutBack();
            }

            if (_accentRenderer != null)
            {
                _accentPopEndTime = Time.time + 0.34f;
                LeanTween.cancel(_accentRenderer.gameObject);
                _accentRenderer.transform.localScale = _defaultAccentScale * 1.55f;
                LeanTween.scale(_accentRenderer.gameObject, _defaultAccentScale, 0.32f).setEaseOutBack();
            }

            if (_screenPanel != null && _isPromptVisible)
            {
                LeanTween.cancel(_screenPanel);
                _screenPanel.transform.localScale = _defaultPanelScale * 1.18f;
                LeanTween.scale(_screenPanel, _defaultPanelScale, 0.24f).setEaseOutBack();
            }

            StartFlashRoutine(MatchedEmeraldColor, 0.34f, boostLightIntensity: true);
        }

        private void TriggerDeniedShakeAndFlash()
        {
            if (!gameObject.activeInHierarchy)
            {
                return;
            }

            if (_chassisTransform != null)
            {
                if (_shakeCoroutine != null)
                {
                    StopCoroutine(_shakeCoroutine);
                    _chassisTransform.localPosition = _defaultChassisLocalPos;
                }

                _shakeCoroutine = StartCoroutine(LateralShakeCoroutine());
            }

            StartFlashRoutine(DeniedRedColor, 0.22f, boostLightIntensity: false);
        }

        private IEnumerator LateralShakeCoroutine()
        {
            const float duration = 0.22f;
            const float amplitude = 0.025f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float damping = 1f - progress;
                float offsetX = Mathf.Sin(progress * Mathf.PI * 6f) * amplitude * damping;
                if (_chassisTransform != null)
                {
                    _chassisTransform.localPosition = _defaultChassisLocalPos + new Vector3(offsetX, 0f, 0f);
                }

                yield return null;
            }

            if (_chassisTransform != null)
            {
                _chassisTransform.localPosition = _defaultChassisLocalPos;
            }

            _shakeCoroutine = null;
        }

        private void StartFlashRoutine(Color flashColor, float duration, bool boostLightIntensity)
        {
            if (!gameObject.activeInHierarchy)
            {
                return;
            }

            if (_flashCoroutine != null)
            {
                StopCoroutine(_flashCoroutine);
                RestoreFlashColors();
            }

            _flashCoroutine = StartCoroutine(FlashBeaconAndScreenCoroutine(flashColor, duration, boostLightIntensity));
        }

        private IEnumerator FlashBeaconAndScreenCoroutine(Color flashColor, float duration, bool boostLightIntensity)
        {
            if (_matchBeaconLight != null)
            {
                _matchBeaconLight.color = flashColor;
                if (boostLightIntensity)
                {
                    _matchBeaconLight.intensity = _defaultBeaconLightIntensity * 2.2f;
                }
            }

            if (_screenGraphics != null && _defaultScreenGraphicColors != null)
            {
                for (int i = 0; i < _screenGraphics.Length; i++)
                {
                    Graphic g = _screenGraphics[i];
                    if (g != null)
                    {
                        g.color = Color.Lerp(_defaultScreenGraphicColors[i], flashColor, 0.72f);
                    }
                }
            }

            float elapsed = 0f;
            Color targetBeaconColor = _isMatched
                ? MatchedEmeraldColor
                : (_hasDefaultLightColor ? _defaultBeaconLightColor : Color.white);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                if (_matchBeaconLight != null)
                {
                    _matchBeaconLight.color = Color.Lerp(flashColor, targetBeaconColor, t);
                    if (boostLightIntensity)
                    {
                        _matchBeaconLight.intensity = Mathf.Lerp(
                            _defaultBeaconLightIntensity * 2.2f,
                            _defaultBeaconLightIntensity,
                            t);
                    }
                }

                if (_screenGraphics != null && _defaultScreenGraphicColors != null)
                {
                    for (int i = 0; i < _screenGraphics.Length; i++)
                    {
                        Graphic g = _screenGraphics[i];
                        if (g != null)
                        {
                            Color peak = Color.Lerp(_defaultScreenGraphicColors[i], flashColor, 0.72f);
                            g.color = Color.Lerp(peak, _defaultScreenGraphicColors[i], t);
                        }
                    }
                }

                yield return null;
            }

            RestoreFlashColors();
            _flashCoroutine = null;
        }

        private void RestoreFlashColors()
        {
            if (_matchBeaconLight != null)
            {
                _matchBeaconLight.color = _isMatched
                    ? MatchedEmeraldColor
                    : (_hasDefaultLightColor ? _defaultBeaconLightColor : Color.white);
                _matchBeaconLight.intensity = _defaultBeaconLightIntensity;
            }

            if (_screenGraphics != null && _defaultScreenGraphicColors != null)
            {
                for (int i = 0; i < _screenGraphics.Length; i++)
                {
                    if (_screenGraphics[i] != null)
                    {
                        _screenGraphics[i].color = _defaultScreenGraphicColors[i];
                    }
                }
            }
        }

        private void CacheScreenGraphicColors()
        {
            if (_screenPanel == null)
            {
                return;
            }

            _screenGraphics = _screenPanel.GetComponentsInChildren<Graphic>(includeInactive: true);
            _defaultScreenGraphicColors = new Color[_screenGraphics.Length];
            for (int i = 0; i < _screenGraphics.Length; i++)
            {
                _defaultScreenGraphicColors[i] = _screenGraphics[i] != null ? _screenGraphics[i].color : Color.white;
            }
        }

        private void ApplyColorHint(Material accentMaterial)
        {
            if (accentMaterial == null || _accentRenderer == null)
            {
                return;
            }

            _accentRenderer.sharedMaterial = accentMaterial;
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
    }
}
