using EscapeRoom.App.Interaction;
using UnityEngine;

namespace EscapeRoom.App.Views
{
    /// <summary>
    /// Stage 3A.1: View 3D cho máy tính phân khu có thể hack bởi K.A.I.
    /// Hiển thị dấu chấm than (!) màu Amber phía trên màn hình (nhấp nhô + xoay mặt về Camera.main theo trục Y)
    /// khi chưa hack, ẩn hoàn toàn khi đã hack, và cung cấp ScreenFocusAnchor để camera zoom mượt.
    /// </summary>
    public class HackableComputerView : MonoBehaviour, IInteractableView
    {
        private static readonly Color UnhackedAmberColor = new Color(0.961f, 0.620f, 0.043f, 1f); // #F59E0B
        private static readonly Color HackedEmeraldColor = new Color(0.063f, 0.725f, 0.506f, 1f); // #10B981
        private static readonly Color HologramCyanColor = new Color(0.220f, 0.741f, 0.973f, 1f);  // #38BDF8

        [SerializeField] private string _levelId = string.Empty;
        [SerializeField] private Transform _screenFocusAnchor;
        [SerializeField] private Transform _markerRoot;
        [SerializeField] private Light _statusLight;

        private Material[] _markerMaterials;
        private Vector3 _markerBaseLocalPos = new Vector3(0f, 0.72f, 0f);
        private bool _hasCachedMarkerPos;
        private bool _isHologramActive;
        private bool _isInRange;
        private float _pulsePhase;

        public string LevelId => _levelId;
        public Transform ScreenFocusAnchor => _screenFocusAnchor;
        public Transform MarkerRoot => _markerRoot;
        public bool IsHacked { get; private set; }

        public string EntityId => string.IsNullOrEmpty(_levelId) ? "HACK_COMPUTER" : "HACK_COMPUTER_" + _levelId;
        public string PromptActionLabel => !IsHacked
            ? "Nhấn [E] để K.A.I. hack máy tính phân khu"
            : "Nhấn [E] mở dữ liệu Hologram";
        public bool CanOpenModal => true;

        private void Awake()
        {
            _pulsePhase = Mathf.Abs(GetInstanceID() * 0.29f);
            AutoResolveReferences();
            CacheMarkerTransform();
            CacheMarkerMaterials();
            ApplyMarkerAndLightState(IsHacked ? 1f : 0.85f);
        }

        private void OnDestroy()
        {
            if (_markerMaterials != null)
            {
                for (int i = 0; i < _markerMaterials.Length; i++)
                {
                    if (_markerMaterials[i] != null)
                    {
                        Destroy(_markerMaterials[i]);
                        _markerMaterials[i] = null;
                    }
                }

                _markerMaterials = null;
            }
        }

        private void Update()
        {
            float t = Time.unscaledTime;

            if (!IsHacked && _markerRoot != null && _markerRoot.gameObject.activeSelf)
            {
                if (!_hasCachedMarkerPos)
                {
                    CacheMarkerTransform();
                }

                // Gentle vertical bob above the monitor
                float bob = Mathf.Sin(t * 3.2f + _pulsePhase) * 0.045f;
                _markerRoot.localPosition = _markerBaseLocalPos + new Vector3(0f, bob, 0f);

                // Smooth Y-axis-only billboard toward Camera.main so '!' stays upright
                Camera mainCam = Camera.main;
                if (mainCam != null)
                {
                    Vector3 toCam = mainCam.transform.position - _markerRoot.position;
                    toCam.y = 0f;
                    if (toCam.sqrMagnitude > 0.0001f)
                    {
                        Quaternion targetRot = Quaternion.LookRotation(toCam.normalized, Vector3.up);
                        _markerRoot.rotation = Quaternion.Slerp(_markerRoot.rotation, targetRot, Mathf.Clamp01(Time.unscaledDeltaTime * 12f));
                    }
                }

                float pulseSpeed = _isInRange ? 6.0f : 3.2f;
                float pulse = 0.65f + 0.35f * (0.5f + 0.5f * Mathf.Sin(t * pulseSpeed + _pulsePhase));
                ApplyMarkerAndLightState(pulse);
            }
            else if (_isHologramActive && _statusLight != null)
            {
                float holoPulse = 0.85f + 0.25f * Mathf.Sin(t * 4.5f + _pulsePhase);
                _statusLight.color = HologramCyanColor;
                _statusLight.intensity = 1.25f * holoPulse;
            }
        }

        public void Initialize(string levelId, bool alreadyHacked)
        {
            _levelId = levelId ?? string.Empty;
            SetHacked(alreadyHacked);
            SetHologramActive(false);
        }

        public void SetHacked(bool hacked)
        {
            IsHacked = hacked;
            AutoResolveReferences();
            if (_markerRoot != null)
            {
                if (!_hasCachedMarkerPos)
                {
                    CacheMarkerTransform();
                }

                if (hacked)
                {
                    _markerRoot.localPosition = _markerBaseLocalPos;
                }

                _markerRoot.gameObject.SetActive(!hacked);
            }

            CacheMarkerMaterials();
            ApplyMarkerAndLightState(hacked ? 1f : 0.85f);
        }

        public void SetHologramActive(bool active)
        {
            _isHologramActive = active;
            if (!active)
            {
                ApplyMarkerAndLightState(IsHacked ? 1f : 0.85f);
            }
        }

        public void ConfigureEditorReferences(
            Transform focusAnchor,
            Transform markerRoot,
            Light statusLight)
        {
            _screenFocusAnchor = focusAnchor;
            _markerRoot = markerRoot;
            _statusLight = statusLight;
        }

        public void SetHighlight(bool inRange, string prompt, bool isLocked)
        {
            _isInRange = inRange;
            if (IsHacked && !_isHologramActive)
            {
                ApplyMarkerAndLightState(inRange ? 1.2f : 1f);
            }
        }

        public void OnInteracted(bool success)
        {
        }

        private void ApplyMarkerAndLightState(float intensityScale)
        {
            if (_markerRoot != null && _markerRoot.gameObject.activeSelf == IsHacked)
            {
                _markerRoot.gameObject.SetActive(!IsHacked);
            }

            Color targetColor = _isHologramActive
                ? HologramCyanColor
                : (IsHacked ? HackedEmeraldColor : UnhackedAmberColor);

            if (_statusLight != null)
            {
                _statusLight.color = targetColor;
                _statusLight.intensity = (IsHacked ? 0.65f : 0.85f) * intensityScale;
            }

            if (!IsHacked && _markerMaterials != null)
            {
                for (int i = 0; i < _markerMaterials.Length; i++)
                {
                    Material mat = _markerMaterials[i];
                    if (mat == null)
                    {
                        continue;
                    }

                    if (mat.HasProperty("_BaseColor"))
                    {
                        mat.SetColor("_BaseColor", UnhackedAmberColor);
                    }
                    else
                    {
                        mat.color = UnhackedAmberColor;
                    }

                    if (mat.HasProperty("_EmissionColor"))
                    {
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", UnhackedAmberColor * (2.2f * intensityScale));
                    }
                }
            }
        }

        private void CacheMarkerMaterials()
        {
            if (!Application.isPlaying || _markerMaterials != null || _markerRoot == null)
            {
                return;
            }

            Renderer[] renderers = _markerRoot.GetComponentsInChildren<Renderer>(includeInactive: true);
            if (renderers == null || renderers.Length == 0)
            {
                return;
            }

            _markerMaterials = new Material[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    _markerMaterials[i] = renderers[i].material;
                }
            }
        }

        private void CacheMarkerTransform()
        {
            if (_markerRoot != null)
            {
                _markerBaseLocalPos = _markerRoot.localPosition;
                _hasCachedMarkerPos = true;
            }
        }

        private void AutoResolveReferences()
        {
            if (_screenFocusAnchor == null)
            {
                _screenFocusAnchor = transform.Find("ScreenFocusAnchor");
            }

            if (_markerRoot == null)
            {
                _markerRoot = transform.Find("ExclamationMarker");
            }

            if (_statusLight == null)
            {
                _statusLight = GetComponentInChildren<Light>(includeInactive: true);
            }
        }
    }
}
