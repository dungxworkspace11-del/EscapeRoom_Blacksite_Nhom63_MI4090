using UnityEngine;

namespace EscapeRoom.App.UI
{
    /// <summary>
    /// Hiệu ứng thở nhẹ cho Main Camera trong Scene_MainMenu (±0.14m X, ±0.05m Y, ±0.7° yaw trong chu kỳ 14s).
    /// Tắt ngay lập tức khi bắt đầu cutscene Portal Transition.
    /// </summary>
    public class MenuCameraSway : MonoBehaviour
    {
        [SerializeField] private bool _isSwayEnabled = true;
        [SerializeField] private float _amplitudeX = 0.14f;
        [SerializeField] private float _amplitudeY = 0.05f;
        [SerializeField] private float _yawAmplitudeDeg = 0.7f;
        [SerializeField] private float _cycleDurationSeconds = 14f;

        private Vector3 _baseLocalPosition;
        private Vector3 _baseLocalEuler;
        private bool _hasBaseTransform;
        private float _elapsed;

        public bool IsSwayEnabled => _isSwayEnabled;

        private void Start()
        {
            CacheBaseTransform();
        }

        private void Update()
        {
            if (!_isSwayEnabled)
            {
                return;
            }

            CacheBaseTransform();
            _elapsed += Time.unscaledDeltaTime;
            float freq = (Mathf.PI * 2f) / Mathf.Max(2f, _cycleDurationSeconds);
            float phase = _elapsed * freq;

            float offsetX = Mathf.Sin(phase) * _amplitudeX;
            float offsetY = Mathf.Sin(phase * 1.4f + 0.6f) * _amplitudeY;
            float yawOffset = Mathf.Sin(phase * 0.85f) * _yawAmplitudeDeg;

            transform.localPosition = _baseLocalPosition + new Vector3(offsetX, offsetY, 0f);
            transform.localRotation = Quaternion.Euler(
                _baseLocalEuler.x,
                _baseLocalEuler.y + yawOffset,
                _baseLocalEuler.z);
        }

        public void SetSwayEnabled(bool isEnabled)
        {
            _isSwayEnabled = isEnabled;
        }

        private void CacheBaseTransform()
        {
            if (!_hasBaseTransform)
            {
                _baseLocalPosition = transform.localPosition;
                _baseLocalEuler = transform.localEulerAngles;
                _hasBaseTransform = true;
            }
        }
    }
}
