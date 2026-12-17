using UnityEngine;

namespace EscapeRoom.App.Builder
{
    /// <summary>
    /// Đèn báo động xoay hành lang BLACKSITE-09 (180°/giây), chuyển Đỏ -> Xanh khi phòng mở khóa.
    /// </summary>
    public class EmergencyBeaconLight : MonoBehaviour
    {
        [SerializeField] private Transform _rotorTransform;
        [SerializeField] private Light _beaconLight;
        [SerializeField] private MeshRenderer _bulbRenderer;
        [SerializeField] private float _rotationSpeedDegPerSec = 180f;
        [SerializeField] private Color _lockedColor = new Color(1f, 0.16f, 0.12f, 1f);
        [SerializeField] private Color _unlockedColor = new Color(0.18f, 1f, 0.48f, 1f);
        [SerializeField] private float _lockedIntensity = 3.2f;
        [SerializeField] private float _unlockedIntensity = 1.6f;

        private Material _bulbMaterialInstance;
        private bool _isUnlocked;

        private void Awake()
        {
            if (_rotorTransform == null)
            {
                _rotorTransform = transform;
            }

            if (_beaconLight == null)
            {
                _beaconLight = GetComponentInChildren<Light>(includeInactive: true);
            }

            if (_bulbRenderer != null)
            {
                _bulbMaterialInstance = _bulbRenderer.material;
            }

            SetUnlocked(false);
        }

        private void OnDestroy()
        {
            if (_bulbMaterialInstance != null)
            {
                Destroy(_bulbMaterialInstance);
            }
        }

        private void Update()
        {
            if (_rotorTransform == null || _isUnlocked)
            {
                return;
            }

            _rotorTransform.Rotate(0f, _rotationSpeedDegPerSec * Time.deltaTime, 0f, Space.Self);
        }

        public void SetUnlocked(bool isUnlocked)
        {
            _isUnlocked = isUnlocked;
            Color targetColor = isUnlocked ? _unlockedColor : _lockedColor;

            if (_beaconLight != null)
            {
                _beaconLight.color = targetColor;
                _beaconLight.intensity = isUnlocked ? _unlockedIntensity : _lockedIntensity;
            }

            if (_bulbMaterialInstance != null)
            {
                _bulbMaterialInstance.color = targetColor;
                if (_bulbMaterialInstance.HasProperty("_EmissionColor"))
                {
                    _bulbMaterialInstance.EnableKeyword("_EMISSION");
                    _bulbMaterialInstance.SetColor("_EmissionColor", targetColor * (isUnlocked ? 1.5f : 3.0f));
                }
            }
        }
    }
}
