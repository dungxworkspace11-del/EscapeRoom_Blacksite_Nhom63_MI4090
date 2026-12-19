using System.Collections.Generic;
using EscapeRoom.Core.Enums;
using UnityEngine;

namespace EscapeRoom.App.Views
{
    /// <summary>
    /// Lớp View mỏng cho cột hình mật mã treo trên cửa thoát hiểm.
    /// Hiển thị đúng 1 trong 4 hình khối (Cube, Sphere, Cylinder, Capsule) theo ShapeType từ Core,
    /// kèm hiệu ứng pop khi đổi hình, dừng xoay + đổi vật liệu khi khớp ngàm và cascade pulse khi mở khóa.
    /// </summary>
    public class ShapeHolderView : MonoBehaviour
    {
        [SerializeField] private GameObject _cubeObject;
        [SerializeField] private GameObject _sphereObject;
        [SerializeField] private GameObject _cylinderObject;
        [SerializeField] private GameObject _capsuleObject;
        [SerializeField] private float _idleRotateSpeed = 35f;
        [SerializeField] private float _shapeSwapPopDuration = 0.18f;

        private readonly Dictionary<GameObject, Material> _defaultMaterials = new Dictionary<GameObject, Material>(4);
        private ShapeType _displayedShape = ShapeType.Cube;
        private Vector3 _baseLocalScale = Vector3.one;
        private Quaternion _baseLocalRotation = Quaternion.identity;
        private Material _matchedMaterial;
        private bool _hasInitializedShape;
        private bool _isMatched;
        private int _scaleTweenId = -1;
        private int _rotTweenId = -1;
        private int _cascadeTweenId = -1;

        public ShapeType DisplayedShape => _displayedShape;
        public bool IsMatched => _isMatched;

        private void Awake()
        {
            _baseLocalScale = transform.localScale == Vector3.zero ? Vector3.one : transform.localScale;
            _baseLocalRotation = transform.localRotation;
            AutoResolveShapeChildren();
            CacheDefaultMaterial(_cubeObject);
            CacheDefaultMaterial(_sphereObject);
            CacheDefaultMaterial(_cylinderObject);
            CacheDefaultMaterial(_capsuleObject);
        }

        private void OnDestroy()
        {
            CancelTweenId(ref _scaleTweenId);
            CancelTweenId(ref _rotTweenId);
            CancelTweenId(ref _cascadeTweenId);
        }

        private void Update()
        {
            if (!_isMatched && Mathf.Abs(_idleRotateSpeed) > 0.01f)
            {
                transform.Rotate(0f, _idleRotateSpeed * Time.deltaTime, 0f, Space.World);
            }
        }

        /// <summary>
        /// Chuyển đổi hình khối đang hiển thị khớp với trạng thái ShapeSlot trong Core.
        /// </summary>
        public void SetShape(ShapeType shape)
        {
            bool changed = _hasInitializedShape && _displayedShape != shape;
            _hasInitializedShape = true;
            _displayedShape = shape;

            SetActiveSafe(_cubeObject, shape == ShapeType.Cube);
            SetActiveSafe(_sphereObject, shape == ShapeType.Sphere);
            SetActiveSafe(_cylinderObject, shape == ShapeType.Cylinder);
            SetActiveSafe(_capsuleObject, shape == ShapeType.Capsule);

            ApplyMaterialToActiveShape();

            if (changed && gameObject.activeInHierarchy)
            {
                CancelTweenId(ref _scaleTweenId);
                transform.localScale = _baseLocalScale * 0.55f;
                _scaleTweenId = LeanTween.scale(gameObject, _baseLocalScale, _shapeSwapPopDuration)
                    .setEaseOutBack()
                    .id;
            }
        }

        /// <summary>
        /// Đánh dấu ngàm hình khối đã khớp: dừng xoay mượt về góc 0°, đổi vật liệu phát sáng và nảy nhẹ.
        /// </summary>
        public void SetMatched(bool isMatched, Material matchedMat = null)
        {
            bool wasMatched = _isMatched;
            _isMatched = isMatched;
            if (matchedMat != null)
            {
                _matchedMaterial = matchedMat;
            }

            ApplyMaterialToActiveShape();

            if (isMatched)
            {
                CancelTweenId(ref _rotTweenId);
                if (gameObject.activeInHierarchy)
                {
                    _rotTweenId = LeanTween.rotateLocal(gameObject, _baseLocalRotation.eulerAngles, 0.28f)
                        .setEaseOutCubic()
                        .id;

                    if (!wasMatched)
                    {
                        CancelTweenId(ref _scaleTweenId);
                        transform.localScale = _baseLocalScale * 1.22f;
                        _scaleTweenId = LeanTween.scale(gameObject, _baseLocalScale, 0.24f)
                            .setEaseOutBack()
                            .id;
                    }
                }
                else
                {
                    transform.localRotation = _baseLocalRotation;
                }
            }
            else
            {
                CancelTweenId(ref _rotTweenId);
            }
        }

        /// <summary>
        /// Nhịp phóng đại tuần tự khi toàn bộ cột hình đã khớp và cửa thoát hiểm sắp mở.
        /// </summary>
        public void PlayUnlockCascadeBeat(float delaySeconds)
        {
            CancelTweenId(ref _cascadeTweenId);
            if (!gameObject.activeInHierarchy)
            {
                return;
            }

            _cascadeTweenId = LeanTween.delayedCall(gameObject, Mathf.Max(0f, delaySeconds), TriggerCascadePunch).id;
        }

        private void TriggerCascadePunch()
        {
            _cascadeTweenId = -1;
            if (this == null || !gameObject.activeInHierarchy)
            {
                return;
            }

            CancelTweenId(ref _scaleTweenId);
            transform.localScale = _baseLocalScale * 1.38f;
            _scaleTweenId = LeanTween.scale(gameObject, _baseLocalScale, 0.26f)
                .setEaseOutBack()
                .id;
        }

        private void ApplyMaterialToActiveShape()
        {
            GameObject activeObj = GetObjectForShape(_displayedShape);
            if (activeObj == null)
            {
                return;
            }

            Renderer rend = activeObj.GetComponent<Renderer>();
            if (rend == null)
            {
                return;
            }

            if (_isMatched && _matchedMaterial != null)
            {
                rend.sharedMaterial = _matchedMaterial;
            }
            else if (_defaultMaterials.TryGetValue(activeObj, out Material defaultMat) && defaultMat != null)
            {
                rend.sharedMaterial = defaultMat;
            }
        }

        private GameObject GetObjectForShape(ShapeType shape)
        {
            switch (shape)
            {
                case ShapeType.Cube: return _cubeObject;
                case ShapeType.Sphere: return _sphereObject;
                case ShapeType.Cylinder: return _cylinderObject;
                case ShapeType.Capsule: return _capsuleObject;
                default: return _cubeObject;
            }
        }

        private void CacheDefaultMaterial(GameObject target)
        {
            if (target == null)
            {
                return;
            }

            Renderer rend = target.GetComponent<Renderer>();
            if (rend != null && rend.sharedMaterial != null)
            {
                _defaultMaterials[target] = rend.sharedMaterial;
            }
        }

        private static void CancelTweenId(ref int tweenId)
        {
            if (tweenId != -1)
            {
                LeanTween.cancel(tweenId);
                tweenId = -1;
            }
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
