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
        private Material _radarMaterialInstance;
        private LineRenderer _alertRingRenderer;
        private LineRenderer _catchRingRenderer;
        private DroneStateType _lastState = DroneStateType.Patrol;
        private DroneDifficulty _difficulty = DroneDifficulty.Easy;
        private float _alertRadius = 3.8f;
        private float _catchRadius = 1.2f;
        private Vector3 _visualBaseLocalPos;
        private float _floorY;
        private float _phaseOffset;
        private bool _isAudioSilenced;

        public DroneStateType CurrentState => _lastState;

        private void Awake()
        {
            _phaseOffset = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            _floorY = transform.parent != null ? transform.parent.position.y : 0f;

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

            EnsureRadarRings();
            ApplyStateVisualsAndAudio(DroneStateType.Patrol);
        }

        public void ConfigureRadar(float alertRadius, float catchRadius, DroneDifficulty difficulty)
        {
            _alertRadius = Mathf.Max(0.5f, alertRadius);
            _catchRadius = Mathf.Clamp(catchRadius, 0.4f, _alertRadius);
            _difficulty = difficulty;
            EnsureRadarRings();
            RebuildRingGeometry(_alertRingRenderer, _alertRadius, 0.06f);
            RebuildRingGeometry(_catchRingRenderer, _catchRadius, 0.045f);
            ApplyRadarColors(_lastState);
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

            if (_eyeMaterialInstance != null)
            {
                Destroy(_eyeMaterialInstance);
            }

            if (_radarMaterialInstance != null)
            {
                Destroy(_radarMaterialInstance);
            }
        }

        private void LateUpdate()
        {
            PinRadarRingsToFloor();
        }

        public void SyncState(Vector3 targetWorldPosition, DroneStateType state, float deltaTime)
        {
            float bobOffset = Mathf.Sin(Time.time * _hoverFrequency + _phaseOffset) * _hoverAmplitude;
            Vector3 flatTarget = new Vector3(
                targetWorldPosition.x,
                _visualRoot != null ? _floorY : _floorY + Mathf.Max(0f, bobOffset),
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

            PinRadarRingsToFloor();
            UpdateRadarPulse();
        }

        public void SetAudioSilenced(bool silenced)
        {
            _isAudioSilenced = silenced;

            if (_audioEmitter == null)
            {
                _audioEmitter = GetComponent<SpatialAudioEmitter>();
            }

            if (_audioEmitter == null)
            {
                return;
            }

            if (silenced)
            {
                _audioEmitter.StopLoop();
            }
            else if (_fanLoopClip != null)
            {
                _audioEmitter.SetLoopClip(_fanLoopClip, shouldPlay: true, volumeScale: 0.55f, pitch: ResolveFanPitch(_lastState));
            }
        }

        private void ApplyStateVisualsAndAudio(DroneStateType state)
        {
            Color color = ResolveStateColor(state);

            if (_eyeMaterialInstance != null)
            {
                if (_eyeMaterialInstance.HasProperty("_BaseColor"))
                {
                    _eyeMaterialInstance.SetColor("_BaseColor", color);
                }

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

            if (!_isAudioSilenced && _audioEmitter != null && _fanLoopClip != null)
            {
                float pitch = ResolveFanPitch(state);
                _audioEmitter.SetLoopClip(_fanLoopClip, shouldPlay: true, volumeScale: 0.55f, pitch: pitch);
            }

            ApplyRadarColors(state);
        }

        private void EnsureRadarRings()
        {
            if (_radarMaterialInstance == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null)
                {
                    shader = Shader.Find("Universal Render Pipeline/Unlit");
                }

                if (shader != null)
                {
                    _radarMaterialInstance = new Material(shader);
                }
            }

            if (_alertRingRenderer == null)
            {
                _alertRingRenderer = CreateRingChild("RadarAlertRing", _alertRadius, 0.06f);
            }

            if (_catchRingRenderer == null)
            {
                _catchRingRenderer = CreateRingChild("RadarCatchRing", _catchRadius, 0.045f);
            }

            PinRadarRingsToFloor();
        }

        private void PinRadarRingsToFloor()
        {
            float ringLocalY = (_floorY + 0.04f) - transform.position.y;
            if (_alertRingRenderer != null)
            {
                _alertRingRenderer.transform.localPosition = new Vector3(0f, ringLocalY, 0f);
            }

            if (_catchRingRenderer != null)
            {
                _catchRingRenderer.transform.localPosition = new Vector3(0f, ringLocalY, 0f);
            }
        }

        private LineRenderer CreateRingChild(string childName, float radius, float width)
        {
            Transform existing = transform.Find(childName);
            GameObject ringObj = existing != null ? existing.gameObject : new GameObject(childName);
            if (existing == null)
            {
                ringObj.transform.SetParent(transform, false);
            }

            ringObj.transform.localPosition = new Vector3(0f, (_floorY + 0.04f) - transform.position.y, 0f);
            ringObj.transform.localRotation = Quaternion.identity;

            LineRenderer lr = ringObj.GetComponent<LineRenderer>();
            if (lr == null)
            {
                lr = ringObj.AddComponent<LineRenderer>();
            }

            lr.useWorldSpace = false;
            lr.loop = true;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.alignment = LineAlignment.View;
            lr.numCapVertices = 2;
            lr.numCornerVertices = 2;
            if (_radarMaterialInstance != null)
            {
                lr.sharedMaterial = _radarMaterialInstance;
            }

            RebuildRingGeometry(lr, radius, width);
            return lr;
        }

        private static void RebuildRingGeometry(LineRenderer lr, float radius, float width)
        {
            if (lr == null) return;
            const int segments = 48;
            lr.positionCount = segments;
            lr.startWidth = width;
            lr.endWidth = width;
            for (int i = 0; i < segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                lr.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
            }
        }

        private void ApplyRadarColors(DroneStateType state)
        {
            Color baseCol = ResolveStateColor(state);
            if (_alertRingRenderer != null)
            {
                float alpha = state == DroneStateType.Chase ? 0.85f : (state == DroneStateType.Alert ? 0.72f : (_difficulty == DroneDifficulty.Hard ? 0.55f : 0.42f));
                Color ringCol = new Color(baseCol.r, baseCol.g, baseCol.b, alpha);
                _alertRingRenderer.startColor = ringCol;
                _alertRingRenderer.endColor = ringCol;
            }

            if (_catchRingRenderer != null)
            {
                Color catchCol = new Color(1f, 0.18f, 0.18f, state == DroneStateType.Chase ? 0.90f : 0.58f);
                _catchRingRenderer.startColor = catchCol;
                _catchRingRenderer.endColor = catchCol;
            }
        }

        private void UpdateRadarPulse()
        {
            if (_alertRingRenderer == null) return;
            if (_lastState == DroneStateType.Chase || _lastState == DroneStateType.Alert)
            {
                float pulse = 0.55f + 0.45f * Mathf.Sin(Time.time * (_lastState == DroneStateType.Chase ? 10f : 5.5f));
                Color c = ResolveStateColor(_lastState);
                Color pulsed = new Color(c.r, c.g, c.b, Mathf.Lerp(0.35f, 0.92f, pulse));
                _alertRingRenderer.startColor = pulsed;
                _alertRingRenderer.endColor = pulsed;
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
