using UnityEngine;

namespace EscapeRoom.App.Views
{
    /// <summary>
    /// Lớp View mỏng cho cửa thoát hiểm: trượt mở bằng LeanTween và tắt Collider khi Core mở khóa cửa.
    /// </summary>
    public class DoorView : MonoBehaviour
    {
        [SerializeField] private float _openSlideHeight = 2.8f;
        [SerializeField] private float _openDuration = 0.8f;

        private Vector3 _closedPosition;
        private Collider[] _colliders;
        private bool _isUnlocked;

        public bool IsUnlocked => _isUnlocked;

        private void Awake()
        {
            _closedPosition = transform.position;
            _colliders = GetComponentsInChildren<Collider>(includeInactive: true);
        }

        /// <summary>
        /// Cập nhật trạng thái đóng hoặc mở của cửa thoát hiểm.
        /// </summary>
        public void SetUnlocked(bool isUnlocked, bool immediate = false)
        {
            _isUnlocked = isUnlocked;
            SetCollidersEnabled(!isUnlocked);
            LeanTween.cancel(gameObject);

            Vector3 targetPos = isUnlocked
                ? _closedPosition + new Vector3(0f, _openSlideHeight, 0f)
                : _closedPosition;

            if (immediate)
            {
                transform.position = targetPos;
                return;
            }

            LeanTween.move(gameObject, targetPos, _openDuration).setEaseOutCubic();
        }

        private void SetCollidersEnabled(bool isEnabled)
        {
            if (_colliders == null)
            {
                return;
            }

            foreach (Collider col in _colliders)
            {
                if (col != null)
                {
                    col.enabled = isEnabled;
                }
            }
        }
    }
}