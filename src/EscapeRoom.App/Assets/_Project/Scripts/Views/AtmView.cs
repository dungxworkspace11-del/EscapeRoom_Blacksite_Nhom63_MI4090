using EscapeRoom.Core.Enums;
using TMPro;
using UnityEngine;

namespace EscapeRoom.App.Views
{
    /// <summary>
    /// Lớp View mỏng cho máy ATM: chỉ hiển thị thông điệp và chạy hiệu ứng bật/tắt màn hình bằng LeanTween.
    /// Không xử lý Collider trigger hay luật giải đố (toàn bộ logic do Core điều khiển).
    /// </summary>
    public class AtmView : MonoBehaviour
    {
        private const string DefaultPanelName = "ScreenPanel";
        private const string DefaultBeaconName = "ColorBeacon";

        [SerializeField] private GameObject _screenPanel;
        [SerializeField] private TMP_Text _screenText;
        [SerializeField] private MeshRenderer _accentRenderer;
        [SerializeField] private float _tweenDuration = 0.25f;

        private string _atmId = string.Empty;
        private bool _isPromptVisible;

        public string AtmId => _atmId;
        public bool IsPromptVisible => _isPromptVisible;

        private void Awake()
        {
            AutoResolveReferences();
            HideImmediate();
        }

        /// <summary>
        /// Khởi tạo thông tin hiển thị ban đầu cho ATM khi LevelSceneBuilder vừa sinh ra.
        /// </summary>
        public void Initialize(string atmId, AtmColor color, Material accentMaterial)
        {
            _atmId = atmId ?? string.Empty;
            ApplyColorHint(accentMaterial);
            SetPromptText($"ATM {color}");
            HideImmediate();
        }

        /// <summary>
        /// Cập nhật trạng thái bật/tắt bảng thông báo bằng LeanTween khi người chơi vào/ra vùng AABB.
        /// </summary>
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
                LeanTween.scale(_screenPanel, Vector3.one, _tweenDuration).setEaseOutBack();
            }
            else
            {
                LeanTween.scale(_screenPanel, Vector3.zero, _tweenDuration)
                    .setEaseInQuad()
                    .setOnComplete(DisablePanelIfHidden);
            }
        }

        /// <summary>
        /// Cập nhật nội dung chữ trên màn hình World Space của máy ATM.
        /// </summary>
        public void SetPromptText(string message)
        {
            if (_screenText != null)
            {
                _screenText.text = message ?? string.Empty;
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