using System;
using EscapeRoom.Core.Entities;

namespace EscapeRoom.Core.Devices
{
    /// <summary>
    /// Vật phẩm thẻ từ đặt trong phòng để mở khóa máy ATM bị niêm phong.
    /// </summary>
    public class KeycardItem : RoomEntity
    {
        private readonly string _displayName;
        private bool _isCollected;

        public string DisplayName => _displayName;
        public bool IsCollected => _isCollected;

        public KeycardItem(string id, string displayName, Vec3 position, Vec3 pickupSize)
            : base(id, position, pickupSize, isActive: true)
        {
            _displayName = string.IsNullOrWhiteSpace(displayName) ? id : displayName;
            _isCollected = false;
        }

        /// <summary>
        /// Đánh dấu thẻ từ đã được người chơi nhặt và tắt hiện diện trong phòng.
        /// </summary>
        public bool Collect()
        {
            if (_isCollected || !_isActive)
            {
                return false;
            }

            _isCollected = true;
            _isActive = false;
            return true;
        }

        /// <summary>
        /// Khôi phục trạng thái đã nhặt/chưa nhặt khi Load game từ JSON.
        /// </summary>
        public void RestoreCollectedState(bool isCollected)
        {
            _isCollected = isCollected;
            _isActive = !isCollected;
        }

        public override void Update(float deltaTime)
        {
            // Thẻ từ đứng yên trong Core; hiệu ứng xoay nổi do lớp View xử lý.
        }
    }
}