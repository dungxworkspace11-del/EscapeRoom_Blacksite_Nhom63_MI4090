using System;
using System.Collections.Generic;
using EscapeRoom.Core.Entities;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;

namespace EscapeRoom.Core.Devices
{
    /// <summary>
    /// Decorator niêm phong máy ATM: yêu cầu người chơi sở hữu đúng thẻ từ để mở khóa.
    /// Chuyển trạng thái rõ ràng Locked -> Active khi mở khóa thành công.
    /// </summary>
    public class LockedAtmDecorator : AtmDecoratorBase
    {
        private readonly string _requiredKeycardId;
        private bool _isLocked;

        public override AtmStateType State => _isLocked ? AtmStateType.Locked : _innerAtm.State;
        public override bool IsLocked => _isLocked;
        public override string RequiredKeycardId => _requiredKeycardId;

        public LockedAtmDecorator(IAtmDevice innerAtm, string requiredKeycardId)
            : base(innerAtm)
        {
            if (string.IsNullOrWhiteSpace(requiredKeycardId))
            {
                throw new ArgumentException("RequiredKeycardId không được để trống.", nameof(requiredKeycardId));
            }

            _requiredKeycardId = requiredKeycardId;
            _isLocked = true;
        }

        /// <summary>
        /// Khi đang khóa, chỉ cho phép tương tác nếu người chơi đã sở hữu đúng thẻ từ.
        /// </summary>
        public override bool CanInteract(IReadOnlyCollection<string> ownedKeycardIds)
        {
            if (_isLocked)
            {
                return HasRequiredKeycard(ownedKeycardIds);
            }

            return _innerAtm.CanInteract(ownedKeycardIds);
        }

        /// <summary>
        /// Lần bấm đầu tiên có thẻ sẽ mở khóa ATM; các lần sau ủy quyền xoay hình cho lớp bên trong.
        /// </summary>
        public override InteractionResult Interact(IReadOnlyCollection<string> ownedKeycardIds)
        {
            if (!_isLocked)
            {
                return _innerAtm.Interact(ownedKeycardIds);
            }

            if (!HasRequiredKeycard(ownedKeycardIds))
            {
                return new InteractionResult(
                    false,
                    $"ATM {Color} bi khoa! Can the tu {_requiredKeycardId}.",
                    AudioEventType.AtmLocked);
            }

            _isLocked = false;
            _innerAtm.Unlock();

            return new InteractionResult(
                true,
                $"Da mo khoa ATM {Color} bang the {_requiredKeycardId}!",
                AudioEventType.AtmUnlocked);
        }

        /// <summary>
        /// Mở khóa trực tiếp (dùng khi khôi phục trạng thái đã mở khóa từ file Save JSON).
        /// </summary>
        public override void Unlock()
        {
            _isLocked = false;
            _innerAtm.Unlock();
        }

        private bool HasRequiredKeycard(IReadOnlyCollection<string> ownedKeycardIds)
        {
            if (ownedKeycardIds == null)
            {
                return false;
            }

            foreach (string keycardId in ownedKeycardIds)
            {
                if (string.Equals(keycardId, _requiredKeycardId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}