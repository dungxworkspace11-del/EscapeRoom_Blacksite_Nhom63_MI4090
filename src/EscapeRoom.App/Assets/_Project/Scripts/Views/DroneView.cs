using EscapeRoom.Core.Enums;
using UnityEngine;

namespace EscapeRoom.App.Views
{
    /// <summary>
    /// Lớp View mỏng cho AI Security Drone: hiển thị vị trí, hướng bay và màu mắt cảm biến theo DroneStateType.
    /// </summary>
    public class DroneView : MonoBehaviour
    {
        [SerializeField] private MeshRenderer _eyeRenderer;
        [SerializeField] private float _positionLerpSpeed = 12f;
        [SerializeField] private float _rotationLerpSpeed = 10f;

        private Material _eyeMaterialInstance;
        private DroneStateType _lastState = DroneStateType.Patrol;

        private void Awake()
        {
            if (_eyeRenderer == null)
            {
                Transform eye = transform.Find("Eye");
                if (eye != null)
                {
                    _eyeRenderer = eye.GetComponent<MeshRenderer>();
                }
            }

            if (_eyeRenderer != null)
            {
                _eyeMaterialInstance = _eyeRenderer.material;
            }

            ApplyStateColor(DroneStateType.Patrol);
        }

        private void OnDestroy()
        {
            if (_eyeMaterialInstance != null)
            {
                Destroy(_eyeMaterialInstance);
            }
        }

        /// <summary>
        /// Cập nhật tọa độ hiển thị và màu mắt cảm biến của Drone theo trạng thái từ Core.
        /// </summary>
        public void SyncState(Vector3 targetWorldPosition, DroneStateType state, float deltaTime)
        {
            Vector3 flatTarget = new Vector3(targetWorldPosition.x, 0f, targetWorldPosition.z);
            Vector3 moveDirection = flatTarget - transform.position;
            moveDirection.y = 0f;

            if (moveDirection.sqrMagnitude > 0.0004f)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDirection.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, _rotationLerpSpeed * deltaTime);
            }

            transform.position = Vector3.Lerp(transform.position, flatTarget, _positionLerpSpeed * deltaTime);

            if (_lastState != state)
            {
                _lastState = state;
                ApplyStateColor(state);
            }
        }

        private void ApplyStateColor(DroneStateType state)
        {
            if (_eyeMaterialInstance == null)
            {
                return;
            }

            Color color = ResolveStateColor(state);
            _eyeMaterialInstance.color = color;
            if (_eyeMaterialInstance.HasProperty("_EmissionColor"))
            {
                _eyeMaterialInstance.SetColor("_EmissionColor", color * 2f);
            }
        }

        private static Color ResolveStateColor(DroneStateType state)
        {
            switch (state)
            {
                case DroneStateType.Alert:
                    return Color.yellow;
                case DroneStateType.Chase:
                    return Color.red;
                case DroneStateType.Return:
                    return Color.green;
                default:
                    return Color.cyan;
            }
        }
    }
}