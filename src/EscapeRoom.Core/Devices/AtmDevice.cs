using System;
using System.Collections.Generic;
using EscapeRoom.Core.Entities;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;

namespace EscapeRoom.Core.Devices
{
    /// <summary>
    /// Máy ATM cơ bản (ConcreteComponent trong Decorator Pattern).
    /// Khi người chơi tương tác sẽ trả về chỉ số cột hình cần xoay.
    /// </summary>
    public class AtmDevice : RoomEntity, IAtmDevice
    {
        private readonly AtmColor _color;
        private readonly float _rotationY;
        private readonly int _primarySlotIndex;
        private readonly IReadOnlyList<int> _affectedSlotIndices;
        private AtmStateType _state;

        public AtmColor Color => _color;
        public float RotationY => _rotationY;
        public AtmStateType State => _state;
        public int PrimarySlotIndex => _primarySlotIndex;
        public IReadOnlyList<int> AffectedSlotIndices => _affectedSlotIndices;
        public bool IsLocked => _state == AtmStateType.Locked;
        public string RequiredKeycardId => string.Empty;

        public AtmDevice(
            string id,
            AtmColor color,
            Vec3 position,
            float rotationY,
            Vec3 triggerSize,
            int primarySlotIndex)
            : base(id, position, triggerSize, isActive: true)
        {
            if (primarySlotIndex < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(primarySlotIndex), "Chỉ số cột hình không được âm.");
            }

            _color = color;
            _rotationY = rotationY;
            _primarySlotIndex = primarySlotIndex;
            _affectedSlotIndices = new List<int> { primarySlotIndex }.AsReadOnly();
            _state = AtmStateType.Active;
        }

        /// <summary>
        /// Kiểm tra máy ATM có sẵn sàng nhận lệnh tương tác hay không.
        /// </summary>
        public bool CanInteract(IReadOnlyCollection<string> ownedKeycardIds)
        {
            return _isActive && _state == AtmStateType.Active;
        }

        /// <summary>
        /// Thực hiện tương tác xoay cột hình tương ứng của máy ATM.
        /// </summary>
        public InteractionResult Interact(IReadOnlyCollection<string> ownedKeycardIds)
        {
            if (!_isActive)
            {
                return new InteractionResult(false, "May ATM tam ngung hoat dong.", AudioEventType.AtmLocked);
            }

            if (_state == AtmStateType.Solved)
            {
                return new InteractionResult(false, "Mat ma phong da duoc giai.", AudioEventType.AtmInteract);
            }

            return new InteractionResult(
                true,
                $"Da xoay hinh tai ATM {_color}.",
                AudioEventType.AtmInteract,
                _affectedSlotIndices);
        }

        /// <summary>
        /// Mở khóa trạng thái ATM nếu đang bị khóa.
        /// </summary>
        public void Unlock()
        {
            if (_state == AtmStateType.Locked)
            {
                _state = AtmStateType.Active;
            }
        }

        /// <summary>
        /// Chuyển ATM sang trạng thái đã giải xong khi mở được cửa thoát hiểm.
        /// </summary>
        public void MarkSolved()
        {
            _state = AtmStateType.Solved;
        }

        public override void Update(float deltaTime)
        {
            // ATM cơ bản không thay đổi vị trí hay trạng thái theo khung hình.
        }
    }
}