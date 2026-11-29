using EscapeRoom.Core.Enums;
using UnityEngine;

namespace EscapeRoom.App.Views
{
    /// <summary>
    /// Lớp View mỏng cho cột hình mật mã treo trên cửa thoát hiểm.
    /// Hiển thị đúng 1 trong 4 hình khối (Cube, Sphere, Cylinder, Capsule) theo ShapeType từ Core.
    /// </summary>
    public class ShapeHolderView : MonoBehaviour
    {
        [SerializeField] private GameObject _cubeObject;
        [SerializeField] private GameObject _sphereObject;
        [SerializeField] private GameObject _cylinderObject;
        [SerializeField] private GameObject _capsuleObject;
        [SerializeField] private float _idleRotateSpeed = 35f;

        private ShapeType _displayedShape = ShapeType.Cube;

        public ShapeType DisplayedShape => _displayedShape;

        private void Awake()
        {
            AutoResolveShapeChildren();
        }

        private void Update()
        {
            transform.Rotate(0f, _idleRotateSpeed * Time.deltaTime, 0f, Space.World);
        }

        /// <summary>
        /// Chuyển đổi hình khối đang hiển thị khớp với trạng thái ShapeSlot trong Core.
        /// </summary>
        public void SetShape(ShapeType shape)
        {
            _displayedShape = shape;
            SetActiveSafe(_cubeObject, shape == ShapeType.Cube);
            SetActiveSafe(_sphereObject, shape == ShapeType.Sphere);
            SetActiveSafe(_cylinderObject, shape == ShapeType.Cylinder);
            SetActiveSafe(_capsuleObject, shape == ShapeType.Capsule);
        }

        private void AutoResolveShapeChildren()
        {
            if (_cubeObject == null)
            {
                _cubeObject = FindDirectChild("Cube");
            }

            if (_sphereObject == null)
            {
                _sphereObject = FindDirectChild("Sphere");
            }

            if (_cylinderObject == null)
            {
                _cylinderObject = FindDirectChild("Cylinder");
            }

            if (_capsuleObject == null)
            {
                _capsuleObject = FindDirectChild("Capsule");
            }
        }

        private GameObject FindDirectChild(string childName)
        {
            Transform child = transform.Find(childName);
            return child != null ? child.gameObject : null;
        }

        private static void SetActiveSafe(GameObject target, bool isActive)
        {
            if (target != null && target.activeSelf != isActive)
            {
                target.SetActive(isActive);
            }
        }
    }
}