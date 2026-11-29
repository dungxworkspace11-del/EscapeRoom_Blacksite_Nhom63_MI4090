using UnityEngine;

namespace EscapeRoom.App.Views
{
    /// <summary>
    /// Lớp View mỏng cho thẻ từ: tạo chuyển động xoay nổi và ẩn đối tượng khi đã được nhặt.
    /// </summary>
    public class KeycardView : MonoBehaviour
    {
        [SerializeField] private Transform _cardMeshTransform;
        [SerializeField] private float _rotateSpeed = 75f;
        [SerializeField] private float _bobAmplitude = 0.08f;
        [SerializeField] private float _bobFrequency = 2.5f;

        private Vector3 _baseLocalPosition;
        private bool _isCollected;

        private void Awake()
        {
            if (_cardMeshTransform == null)
            {
                Transform found = transform.Find("CardMesh");
                _cardMeshTransform = found != null ? found : transform;
            }

            _baseLocalPosition = _cardMeshTransform.localPosition;
        }

        private void Update()
        {
            if (_isCollected || _cardMeshTransform == null)
            {
                return;
            }

            _cardMeshTransform.Rotate(0f, _rotateSpeed * Time.deltaTime, 0f, Space.World);
            float offsetY = Mathf.Sin(Time.time * _bobFrequency) * _bobAmplitude;
            _cardMeshTransform.localPosition = _baseLocalPosition + new Vector3(0f, offsetY, 0f);
        }

        /// <summary>
        /// Ẩn hoặc hiện thẻ từ khớp trạng thái IsCollected của KeycardItem trong Core.
        /// </summary>
        public void SetCollected(bool isCollected)
        {
            _isCollected = isCollected;
            gameObject.SetActive(!isCollected);
        }
    }
}