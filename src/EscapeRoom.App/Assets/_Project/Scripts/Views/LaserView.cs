using System;
using EscapeRoom.App.Audio;
using UnityEngine;

namespace EscapeRoom.App.Views
{
    /// <summary>
    /// Lớp View cho cụm tia Laser: bật/tắt hình ảnh tia đỏ và âm thanh 3D theo trạng thái IsBeamActive của Core.
    /// </summary>
    public class LaserView : MonoBehaviour
    {
        private const float ChargeTelegraphLeadSeconds = 0.65f;

        [SerializeField] private GameObject _beamVisual;
        [SerializeField] private SpatialAudioEmitter _audioEmitter;
        [SerializeField] private AudioClip _beamHumLoopClip;
        [SerializeField] private AudioClip _beamToggleClip;

        public event Action<bool> OnBeamStateChanged;

        private bool _hasInitializedState;
        private bool _isBeamActive;
        private bool _isChargingTelegraph;
        private Light _telegraphLight;
        private Renderer[] _pylonCapRenderers;
        private Material _telegraphWarningMat;
        private Material[] _originalCapMaterials;
        private bool _warningVisualApplied;

        public bool IsBeamActive => _isBeamActive;
        public bool IsChargingTelegraph => _isChargingTelegraph;

        private void Awake()
        {
            if (_beamVisual == null)
            {
                Transform found = transform.Find("BeamVisual");
                if (found != null)
                {
                    _beamVisual = found.gameObject;
                }
            }

            if (_audioEmitter == null)
            {
                _audioEmitter = GetComponent<SpatialAudioEmitter>();
            }

            CacheTelegraphVisuals();
        }

        private void OnDisable()
        {
            if (_audioEmitter != null)
            {
                _audioEmitter.StopLoop();
            }
        }

        private void OnDestroy()
        {
            if (_audioEmitter != null)
            {
                _audioEmitter.StopLoop();
            }

            if (_telegraphWarningMat != null)
            {
                Destroy(_telegraphWarningMat);
            }
        }

        public void SyncCycle(bool isActive, float elapsedCycleTime, float inactiveDuration)
        {
            SetBeamActive(isActive);

            bool shouldWarn = false;
            if (!isActive && inactiveDuration > 0.05f)
            {
                // ElapsedCycleTime counts from 0..ActiveDuration (active) then ActiveDuration..TotalCycleDuration (inactive).
                // Remaining inactive time before reactivation:
                float totalActivePlusInactive = Mathf.Max(0f, elapsedCycleTime);
                // Because Core only exposes inactiveDuration & elapsedCycleTime, detect final ChargeTelegraphLeadSeconds
                // when caller passes remainingInactive or elapsed > activeDuration:
                float lead = Mathf.Min(ChargeTelegraphLeadSeconds, inactiveDuration * 0.55f);
                shouldWarn = elapsedCycleTime >= 0f && elapsedCycleTime <= lead;
            }

            ApplyTelegraphState(shouldWarn);
        }

        public void SyncCycle(bool isActive, float elapsedCycleTime, float activeDuration, float inactiveDuration)
        {
            SetBeamActive(isActive);

            bool shouldWarn = false;
            if (!isActive && inactiveDuration > 0.05f)
            {
                float total = activeDuration + inactiveDuration;
                float remainingOff = total - elapsedCycleTime;
                float lead = Mathf.Min(ChargeTelegraphLeadSeconds, inactiveDuration * 0.55f);
                shouldWarn = remainingOff > 0f && remainingOff <= lead;
            }

            ApplyTelegraphState(shouldWarn);
        }

        private void CacheTelegraphVisuals()
        {
            var caps = new System.Collections.Generic.List<Renderer>();
            foreach (Transform child in transform)
            {
                if (child.name.StartsWith("Pylon", StringComparison.OrdinalIgnoreCase))
                {
                    Transform cap = child.Find("BeaconCap");
                    if (cap != null)
                    {
                        Renderer rend = cap.GetComponent<Renderer>();
                        if (rend != null)
                        {
                            caps.Add(rend);
                        }
                    }
                }
            }

            _pylonCapRenderers = caps.ToArray();
            _originalCapMaterials = new Material[_pylonCapRenderers.Length];
            for (int i = 0; i < _pylonCapRenderers.Length; i++)
            {
                _originalCapMaterials[i] = _pylonCapRenderers[i].sharedMaterial;
            }

            GameObject lightGo = new GameObject("LaserTelegraphLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            _telegraphLight = lightGo.AddComponent<Light>();
            _telegraphLight.type = LightType.Point;
            _telegraphLight.color = new Color(1f, 0.78f, 0.14f, 1f);
            _telegraphLight.range = 6.5f;
            _telegraphLight.intensity = 0f;
            _telegraphLight.shadows = LightShadows.None;
            _telegraphLight.enabled = false;
        }

        private void ApplyTelegraphState(bool shouldWarn)
        {
            bool enteredWarning = shouldWarn && !_isChargingTelegraph;
            _isChargingTelegraph = shouldWarn;

            if (enteredWarning && _audioEmitter != null && _beamToggleClip != null)
            {
                _audioEmitter.PlayOneShot(_beamToggleClip, 0.28f);
            }

            if (shouldWarn)
            {
                bool flashOn = Mathf.Sin(Time.unscaledTime * 36f) > 0f;
                if (_telegraphLight != null)
                {
                    _telegraphLight.enabled = true;
                    _telegraphLight.intensity = flashOn ? 6.5f : 1.5f;
                }

                EnsureWarningMaterial();
                if (_telegraphWarningMat != null && _pylonCapRenderers != null)
                {
                    for (int i = 0; i < _pylonCapRenderers.Length; i++)
                    {
                        if (_pylonCapRenderers[i] != null)
                        {
                            _pylonCapRenderers[i].sharedMaterial = flashOn ? _telegraphWarningMat : _originalCapMaterials[i];
                        }
                    }

                    _warningVisualApplied = true;
                }
            }
            else
            {
                if (_telegraphLight != null && _telegraphLight.enabled)
                {
                    _telegraphLight.intensity = 0f;
                    _telegraphLight.enabled = false;
                }

                if (_warningVisualApplied && _pylonCapRenderers != null)
                {
                    for (int i = 0; i < _pylonCapRenderers.Length; i++)
                    {
                        if (_pylonCapRenderers[i] != null && i < _originalCapMaterials.Length && _originalCapMaterials[i] != null)
                        {
                            _pylonCapRenderers[i].sharedMaterial = _originalCapMaterials[i];
                        }
                    }

                    _warningVisualApplied = false;
                }
            }
        }

        private void EnsureWarningMaterial()
        {
            if (_telegraphWarningMat != null)
            {
                return;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            if (shader == null)
            {
                return;
            }

            _telegraphWarningMat = new Material(shader);
            Color amber = new Color(1f, 0.80f, 0.12f, 1f);
            if (_telegraphWarningMat.HasProperty("_BaseColor"))
            {
                _telegraphWarningMat.SetColor("_BaseColor", amber);
            }
            else
            {
                _telegraphWarningMat.color = amber;
            }

            if (_telegraphWarningMat.HasProperty("_EmissionColor"))
            {
                _telegraphWarningMat.EnableKeyword("_EMISSION");
                _telegraphWarningMat.SetColor("_EmissionColor", amber * 3.8f);
            }
        }

        public void SetBeamActive(bool isActive)
        {
            bool changed = !_hasInitializedState || _isBeamActive != isActive;
            _hasInitializedState = true;
            _isBeamActive = isActive;

            if (_beamVisual != null && _beamVisual.activeSelf != isActive)
            {
                _beamVisual.SetActive(isActive);
            }

            if (changed)
            {
                if (_audioEmitter != null)
                {
                    if (_beamHumLoopClip != null)
                    {
                        _audioEmitter.SetLoopClip(_beamHumLoopClip, isActive, volumeScale: 0.45f, pitch: 1f);
                    }

                    if (_beamToggleClip != null)
                    {
                        _audioEmitter.PlayOneShot(_beamToggleClip, isActive ? 0.65f : 0.4f);
                    }
                }

                OnBeamStateChanged?.Invoke(isActive);
            }
        }
    }
}
