using System;
using EscapeRoom.App.Audio;
using EscapeRoom.Core.Enums;
using UnityEngine;

namespace EscapeRoom.App.Views
{
    /// <summary>
    /// Lớp View cho AI Security Drone: đồng bộ vị trí, hướng bay, hiệu ứng nhấp nhô,
    /// màu mắt + đèn rọi sàn SpotLight và âm thanh quạt 3D đổi pitch theo Patrol/Alert/Chase.
    /// </summary>
    public class DroneView : MonoBehaviour
    {
        [SerializeField] private MeshRenderer _eyeRenderer;
        [SerializeField] private Transform _visualRoot;
        [SerializeField] private Light _scanSpotLight;
        [SerializeField] private SpatialAudioEmitter _audioEmitter;
        [SerializeField] private AudioClip _fanLoopClip;
        [SerializeField] private float _positionLerpSpeed = 12f;
        [SerializeField] private float _rotationLerpSpeed = 10f;
        [SerializeField] private float _hoverAmplitude = 0.08f;
        [SerializeField] private float _hoverFrequency = 3.2f;

        public event Action<DroneStateType, DroneStateType> OnStateChanged;

        private Material _eyeMaterialInstance;
        private DroneStateType _lastState = DroneStateType.Patrol;
        private Vector3 _visualBaseLocalPos;
        private float _phaseOffset;

        public DroneStateType CurrentState => _lastState;

        private void Awake()
        {
            _phaseOffset = UnityEngine.Random.Range(0f, Mathf.PI * 2f);

            if (_eyeRenderer == null)
            {
                Transform eye = transform.Find("Eye");
                if (eye != null)
                {
                    _eyeRenderer = eye.GetComponent<MeshRenderer>();
                }
            }

            if (_visualRoot != null)
            {
                _visualBaseLocalPos = _visualRoot.localPosition;
            }

            if (_scanSpotLight == null)
            {
                _scanSpotLight = GetComponentInChildren<Light>(includeInactive: true);
            }

            if (_audioEmitter == null)
            {
                _audioEmitter = GetComponent<SpatialAudioEmitter>();
            }

            if (_eyeRenderer != null)
            {
                _eyeMaterialInstance = _eyeRenderer.material;
            }

            ApplyStateVisualsAndAudio(DroneStateType.Patrol);
        }

        private void OnDestroy()
        {
            if (_eyeMaterialInstance != null)
            {
                Destroy(_eyeMaterialInstance);
            }
        }

        public void SyncState(Vector3 targetWorldPosition, DroneStateType state, float deltaTime)
        {
            float bobOffset = Mathf.Sin(Time.time * _hoverFrequency + _phaseOffset) * _hoverAmplitude;
            Vector3 flatTarget = new Vector3(
                targetWorldPosition.x,
                _visualRoot != null ? 0f : Mathf.Max(0f, bobOffset),
                targetWorldPosition.z);

            Vector3 moveDirection = flatTarget - transform.position;
            moveDirection.y = 0f;

            if (moveDirection.sqrMagnitude > 0.0004f)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDirection.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, _rotationLerpSpeed * deltaTime);
            }

            transform.position = Vector3.Lerp(transform.position, flatTarget, _positionLerpSpeed * deltaTime);

            if (_visualRoot != null)
            {
                _visualRoot.localPosition = _visualBaseLocalPos + new Vector3(0f, bobOffset, 0f);
            }

            if (_lastState != state)
            {
                DroneStateType prev = _lastState;
                _lastState = state;
                ApplyStateVisualsAndAudio(state);
                OnStateChanged?.Invoke(prev, state);
            }
        }

        private void ApplyStateVisualsAndAudio(DroneStateType state)
        {
            Color color = ResolveStateColor(state);

            if (_eyeMaterialInstance != null)
            {
                _eyeMaterialInstance.color = color;
                if (_eyeMaterialInstance.HasProperty("_EmissionColor"))
                {
                    _eyeMaterialInstance.EnableKeyword("_EMISSION");
                    _eyeMaterialInstance.SetColor("_EmissionColor", color * 2.4f);
                }
            }

            if (_scanSpotLight != null)
            {
                _scanSpotLight.color = color;
                _scanSpotLight.intensity = state == DroneStateType.Chase ? 4.5f : 2.8f;
            }

            if (_audioEmitter != null && _fanLoopClip != null)
            {
                float pitch = ResolveFanPitch(state);
                _audioEmitter.SetLoopClip(_fanLoopClip, shouldPlay: true, volumeScale: 0.55f, pitch: pitch);
            }
        }

        private static Color ResolveStateColor(DroneStateType state)
        {
            switch (state)
            {
                case DroneStateType.Alert:
                    return new Color(1f, 0.85f, 0.15f, 1f);
                case DroneStateType.Chase:
                    return new Color(1f, 0.15f, 0.15f, 1f);
                case DroneStateType.Return:
                    return new Color(0.25f, 1f, 0.45f, 1f);
                default:
                    return new Color(0.18f, 0.88f, 1f, 1f);
            }
        }

        private static float ResolveFanPitch(DroneStateType state)
        {
            switch (state)
            {
                case DroneStateType.Alert:
                    return 1.2f;
                case DroneStateType.Chase:
                    return 1.55f;
                case DroneStateType.Return:
                    return 1.0f;
                default:
                    return 0.92f;
            }
        }
    }
}
