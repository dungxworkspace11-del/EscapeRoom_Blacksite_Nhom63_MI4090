using EscapeRoom.App.Interaction;
using EscapeRoom.App.UI;
using EscapeRoom.Core.Enums;
using TMPro;
using UnityEngine;

namespace EscapeRoom.App.Views
{
    /// <summary>
    /// Lớp View cho Bảng khóa an ninh (Cipher Lock / Keypad gắn tường):
    /// Thực thi IInteractableView (Seam #1), cache _defaultPanelScale tránh phình màn hình,
    /// hỗ trợ đổi beacon sang màu Emerald #10B981 khi khớp ngàm.
    /// </summary>
    public class AtmView : MonoBehaviour, IInteractableView
    {
        private const string DefaultPanelName = "ScreenPanel";
        private const string DefaultBeaconName = "ColorBeacon";

        private static readonly Color MatchedEmeraldColor = new Color(0.063f, 0.725f, 0.506f, 1f);

        [SerializeField] private GameObject _screenPanel;
        [SerializeField] private TMP_Text _screenText;
        [SerializeField] private MeshRenderer _accentRenderer;
        [SerializeField] private Light _matchBeaconLight;
        [SerializeField] private Transform _chassisTransform;
        [SerializeField] private float _tweenDuration = 0.25f;

        private string _atmId = string.Empty;
        private AtmColor _atmColor = AtmColor.Green;
        private Vector3 _defaultPanelScale = Vector3.one;
        private Vector3 _defaultChassisScale = Vector3.one;
        private Vector3 _defaultAccentScale = Vector3.one;
        private Vector3 _defaultAccentLocalPos = Vector3.zero;
        private float _idlePhase;
        private Material _defaultAccentMaterial;
        private Color _defaultBeaconLightColor = Color.white;
        private bool _hasDefaultLightColor;
        private bool _isPromptVisible;
        private bool _isLocked;
        private bool _isMatched;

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
            }

            if (_chassisTransform != null)
            {
                _defaultChassisScale = _chassisTransform.localScale;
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
                _hasDefaultLightColor = true;
            }

            HideImmediate();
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

            float pulse = 1f + wave * (_isMatched ? 0.08f : 0.04f);
            _accentRenderer.transform.localScale = new Vector3(
                _defaultAccentScale.x * pulse,
                _defaultAccentScale.y * (1f + wave * 0.12f),
                _defaultAccentScale.z * pulse);
        }

        public void Initialize(string atmId, AtmColor color, Material accentMaterial)
        {
            _atmId = atmId ?? string.Empty;
            _atmColor = color;
            _defaultAccentMaterial = accentMaterial;
            _isMatched = false;

            ApplyColorHint(accentMaterial);
            if (_matchBeaconLight != null && _hasDefaultLightColor)
            {
                _matchBeaconLight.color = _defaultBeaconLightColor;
            }

            SetPromptText($"Khóa {LockTextLocalizer.ColorToVietnamese(color)}");
            HideImmediate();
        }

        public void SetMatchState(bool isMatched, Material matchedMaterial, Material defaultMaterial = null)
        {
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
                LeanTween.cancel(_accentRenderer.gameObject);
                _accentRenderer.transform.localScale = _defaultAccentScale * (success ? 1.35f : 1.15f);
                LeanTween.scale(_accentRenderer.gameObject, _defaultAccentScale, 0.20f).setEaseOutQuad();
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
            if (_screenText != null)
            {
                _screenText.text = LockTextLocalizer.Localize(message ?? string.Empty);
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
