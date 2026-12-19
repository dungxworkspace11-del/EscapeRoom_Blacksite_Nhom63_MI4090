using EscapeRoom.App.Audio;
using EscapeRoom.App.Interaction;
using UnityEngine;

namespace EscapeRoom.App.Views
{
    /// <summary>
    /// Vật phẩm Bộ đàm K.A.I đặt sát mặt bàn ở đầu LV01 (không xoay hay lơ lửng).
    /// Chớp đèn LED hổ phách, phát tiếng nhiễu sóng không gian định kỳ, thở vòng highlight khi tới gần,
    /// và bay mượt về phía camera khi nhặt [E].
    /// </summary>
    public class WalkieTalkiePickupView : MonoBehaviour, IInteractableView
    {
        private static readonly Color CollectedLedColor = new Color(0.12f, 0.92f, 0.72f, 1f);

        [SerializeField] private string _entityId = "WALKIE_TALKIE";
        [SerializeField] private Light _ledLight;
        [SerializeField] private Renderer _ledRenderer;
        [SerializeField] private GameObject _highlightIndicator;
        [SerializeField] private Transform _markerRoot;
        [SerializeField] private SpatialAudioEmitter _spatialEmitter;
        [SerializeField] private float _chirpInterval = 4.2f;

        private bool _isCollected;
        private bool _isInRange;
        private float _chirpTimer = 1.1f;
        private AudioClip _staticBurstClip;
        private Material _ledMatInstance;
        private Color _initialLedColor = new Color(0.95f, 0.55f, 0.12f, 1f);
        private Vector3 _initialScale = Vector3.one;
        private Vector3 _initialLocalPos = Vector3.zero;
        private Vector3 _highlightBaseScale = Vector3.one;
        private Vector3 _markerBaseLocalPos = new Vector3(0f, 0.42f, 0f);
        private bool _hasCachedMarkerPos;
        private float _markerPhase;
        private Collider[] _colliders;

        public string EntityId => _entityId;
        public string PromptActionLabel => "Nhặt Bộ Đàm K.A.I [E]";
        public bool CanOpenModal => false;
        public bool IsCollected => _isCollected;

        private void Awake()
        {
            _initialScale = transform.localScale == Vector3.zero ? Vector3.one : transform.localScale;
            _initialLocalPos = transform.localPosition;
            _markerPhase = Mathf.Abs(GetInstanceID() * 0.31f);
            _colliders = GetComponentsInChildren<Collider>(includeInactive: true);

            if (_ledLight == null) _ledLight = GetComponentInChildren<Light>(includeInactive: true);
            if (_ledLight != null) _initialLedColor = _ledLight.color;
            if (_spatialEmitter == null) _spatialEmitter = GetComponent<SpatialAudioEmitter>();
            ResolveMarkerReference();
            if (_markerRoot != null)
            {
                _markerRoot.gameObject.SetActive(!_isCollected);
            }
            if (_highlightIndicator != null)
            {
                Vector3 hlScale = _highlightIndicator.transform.localScale;
                _highlightBaseScale = hlScale == Vector3.zero ? Vector3.one : hlScale;
                _highlightIndicator.SetActive(false);
            }

            if (_ledRenderer != null) _ledMatInstance = _ledRenderer.material;
            _staticBurstClip = CreateStaticChirpClip();
        }

        private void OnDestroy()
        {
            LeanTween.cancel(gameObject);

            if (_staticBurstClip != null)
            {
                Destroy(_staticBurstClip);
                _staticBurstClip = null;
            }

            if (_ledMatInstance != null)
            {
                Destroy(_ledMatInstance);
                _ledMatInstance = null;
            }
        }

        private void Update()
        {
            if (_isCollected)
            {
                return;
            }

            float pulse = Mathf.Sin(Time.unscaledTime * 5.5f) > 0.2f ? 1f : 0.15f;
            if (_ledLight != null)
            {
                _ledLight.intensity = pulse * 2.2f;
            }

            if (_ledMatInstance != null && _ledMatInstance.HasProperty("_EmissionColor"))
            {
                _ledMatInstance.SetColor("_EmissionColor", new Color(0.95f, 0.55f, 0.12f, 1f) * (pulse * 2.4f));
            }

            if (_isInRange && _highlightIndicator != null && _highlightIndicator.activeSelf)
            {
                float breathe = 1f + Mathf.Sin(Time.unscaledTime * 4.5f) * 0.10f;
                _highlightIndicator.transform.localScale = new Vector3(
                    _highlightBaseScale.x * breathe,
                    _highlightBaseScale.y,
                    _highlightBaseScale.z * breathe);
            }

            if (_markerRoot != null && _markerRoot.gameObject.activeSelf)
            {
                if (!_hasCachedMarkerPos)
                {
                    _markerBaseLocalPos = _markerRoot.localPosition;
                    _hasCachedMarkerPos = true;
                }

                float bob = Mathf.Sin(Time.unscaledTime * 3.4f + _markerPhase) * 0.04f;
                _markerRoot.localPosition = _markerBaseLocalPos + new Vector3(0f, bob, 0f);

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
            }

            _chirpTimer -= Time.deltaTime;
            if (_chirpTimer <= 0f)
            {
                _chirpTimer = Mathf.Max(2.0f, _chirpInterval);
                if (_spatialEmitter != null && _staticBurstClip != null)
                {
                    _spatialEmitter.PlayOneShot(_staticBurstClip, 0.55f);
                }
            }
        }

        public void ConfigureExclamationMarker(Transform markerRoot)
        {
            _markerRoot = markerRoot;
            if (_markerRoot != null)
            {
                _markerBaseLocalPos = _markerRoot.localPosition;
                _hasCachedMarkerPos = true;
            }
        }

        public void SetHighlight(bool inRange, string prompt, bool isLocked)
        {
            _isInRange = inRange && !_isCollected;
            if (_highlightIndicator != null)
            {
                if (!_isInRange)
                {
                    _highlightIndicator.transform.localScale = _highlightBaseScale;
                }

                if (_highlightIndicator.activeSelf != _isInRange)
                {
                    _highlightIndicator.SetActive(_isInRange);
                }
            }
        }

        public void OnInteracted(bool success)
        {
            if (success)
            {
                Collect();
            }
        }

        public void Collect()
        {
            if (_isCollected)
            {
                return;
            }

            _isCollected = true;
            _isInRange = false;

            if (_highlightIndicator != null)
            {
                _highlightIndicator.transform.localScale = _highlightBaseScale;
                _highlightIndicator.SetActive(false);
            }

            ResolveMarkerReference();
            if (_markerRoot != null)
            {
                if (_hasCachedMarkerPos)
                {
                    _markerRoot.localPosition = _markerBaseLocalPos;
                }

                _markerRoot.gameObject.SetActive(false);
            }

            SetCollidersEnabled(false);

            if (_ledLight != null)
            {
                _ledLight.color = CollectedLedColor;
                _ledLight.intensity = 4.5f;
            }

            if (_ledMatInstance != null && _ledMatInstance.HasProperty("_EmissionColor"))
            {
                _ledMatInstance.SetColor("_EmissionColor", CollectedLedColor * 3.8f);
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayRadioChirp(isOpening: true);
            }

            LeanTween.cancel(gameObject);
            if (!gameObject.activeInHierarchy)
            {
                gameObject.SetActive(false);
                return;
            }

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                Vector3 flyTarget = mainCam.transform.position
                    + mainCam.transform.forward * 0.35f
                    - mainCam.transform.up * 0.12f;
                LeanTween.move(gameObject, flyTarget, 0.36f).setEaseInCubic();
            }

            LeanTween.scale(gameObject, Vector3.zero, 0.36f)
                .setEaseInBack()
                .setOnComplete(() =>
                {
                    if (this != null && gameObject != null)
                    {
                        gameObject.SetActive(false);
                    }
                });
        }

        public void SetCollectedImmediate(bool collected)
        {
            LeanTween.cancel(gameObject);
            _isCollected = collected;
            _isInRange = false;

            if (_highlightIndicator != null)
            {
                _highlightIndicator.transform.localScale = _highlightBaseScale;
                _highlightIndicator.SetActive(false);
            }

            ResolveMarkerReference();
            if (_markerRoot != null)
            {
                if (_hasCachedMarkerPos)
                {
                    _markerRoot.localPosition = _markerBaseLocalPos;
                }

                _markerRoot.gameObject.SetActive(false);
            }

            ResolveMarkerReference();
            if (_markerRoot != null)
            {
                if (_hasCachedMarkerPos)
                {
                    _markerRoot.localPosition = _markerBaseLocalPos;
                }

                _markerRoot.gameObject.SetActive(!collected);
            }

            if (!collected)
            {
                transform.localPosition = _initialLocalPos;
                transform.localScale = _initialScale;
                if (_ledLight != null)
                {
                    _ledLight.color = _initialLedColor;
                }

                SetCollidersEnabled(true);
            }

            gameObject.SetActive(!collected);
        }

        private void ResolveMarkerReference()
        {
            if (_markerRoot == null)
            {
                _markerRoot = transform.Find("ExclamationMarker");
            }

            if (_markerRoot != null && !_hasCachedMarkerPos)
            {
                _markerBaseLocalPos = _markerRoot.localPosition;
                _hasCachedMarkerPos = true;
            }
        }

        private void SetCollidersEnabled(bool isEnabled)
        {
            if (_colliders == null)
            {
                return;
            }

            for (int i = 0; i < _colliders.Length; i++)
            {
                if (_colliders[i] != null)
                {
                    _colliders[i].enabled = isEnabled;
                }
            }
        }

        private static AudioClip CreateStaticChirpClip()
        {
            const int sampleRate = 22050;
            int length = Mathf.RoundToInt(sampleRate * 0.28f);
            float[] data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)sampleRate;
                float env = Mathf.Sin(Mathf.PI * (i / (float)length));
                float carrier = Mathf.Sin(2f * Mathf.PI * 1420f * t) * 0.25f;
                float noise = (Mathf.PerlinNoise(i * 0.37f, 0.5f) * 2f - 1f) * 0.35f;
                data[i] = (carrier + noise) * env * 0.45f;
            }

            AudioClip clip = AudioClip.Create("RadioStaticChirp", length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}

