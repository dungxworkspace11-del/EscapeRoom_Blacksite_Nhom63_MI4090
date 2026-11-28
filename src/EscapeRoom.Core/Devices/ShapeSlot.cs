using System;
using EscapeRoom.Core.Enums;

namespace EscapeRoom.Core.Devices
{
    /// <summary>
    /// Một cột hiển thị hình khối mật mã treo trên cửa thoát hiểm.
    /// </summary>
    public class ShapeSlot
    {
        private readonly int _slotIndex;
        private readonly AtmColor _color;
        private readonly int _shapeCount;
        private readonly ShapeType _targetShape;
        private ShapeType _currentShape;

        public int SlotIndex => _slotIndex;
        public AtmColor Color => _color;
        public int ShapeCount => _shapeCount;
        public ShapeType TargetShape => _targetShape;
        public ShapeType CurrentShape => _currentShape;
        public bool IsMatched => _currentShape == _targetShape;

        public ShapeSlot(
            int slotIndex,
            AtmColor color,
            ShapeType initialShape,
            ShapeType targetShape,
            int shapeCount)
        {
            if (slotIndex < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(slotIndex), "Chỉ số cột hình không được âm.");
            }

            if (shapeCount < 2 || shapeCount > 4)
            {
                throw new ArgumentOutOfRangeException(nameof(shapeCount), "Số loại hình khối phải từ 2 đến 4.");
            }

            ValidateShapeInRange(initialShape, shapeCount, nameof(initialShape));
            ValidateShapeInRange(targetShape, shapeCount, nameof(targetShape));

            _slotIndex = slotIndex;
            _color = color;
            _shapeCount = shapeCount;
            _currentShape = initialShape;
            _targetShape = targetShape;
        }

        /// <summary>
        /// Xoay vòng sang hình khối kế tiếp theo modulo ShapeCount (thay cho switch-case cứng).
        /// </summary>
        public ShapeType CycleNext()
        {
            int nextIndex = ((int)_currentShape + 1) % _shapeCount;
            _currentShape = (ShapeType)nextIndex;
            return _currentShape;
        }

        /// <summary>
        /// Gán trực tiếp hình khối hiện tại (dùng khi khôi phục trạng thái Load game).
        /// </summary>
        public void SetShape(ShapeType shape)
        {
            ValidateShapeInRange(shape, _shapeCount, nameof(shape));
            _currentShape = shape;
        }

        private static void ValidateShapeInRange(ShapeType shape, int shapeCount, string paramName)
        {
            int numeric = (int)shape;
            if (numeric < 0 || numeric >= shapeCount)
            {
                throw new ArgumentOutOfRangeException(paramName, $"Hình {shape} vượt quá phạm vi {shapeCount} hình của màn chơi.");
            }
        }
    }
}