using EscapeRoom.Core.Entities;

namespace EscapeRoom.Core.Devices
{
    /// <summary>
    /// Cửa thoát hiểm của phòng; chỉ mở khi toàn bộ ShapeSlot khớp tổ hợp đích.
    /// </summary>
    public class DoorLock : RoomEntity
    {
        private bool _isUnlocked;

        public bool IsUnlocked => _isUnlocked;

        public DoorLock(string id, Vec3 position, Vec3 triggerSize)
            : base(id, position, triggerSize, isActive: true)
        {
            _isUnlocked = false;
        }

        /// <summary>
        /// Mở khóa cửa thoát hiểm. Trả về true nếu trạng thái thực sự đổi từ khóa sang mở.
        /// </summary>
        public bool Unlock()
        {
            if (_isUnlocked)
            {
                return false;
            }

            _isUnlocked = true;
            return true;
        }

        /// <summary>
        /// Đặt lại trạng thái khóa cửa (dùng khi chơi lại hoặc nạp save chưa giải xong).
        /// </summary>
        public void Lock()
        {
            _isUnlocked = false;
        }

        public override void Update(float deltaTime)
        {
            // Cửa thoát hiểm không tự di chuyển theo khung hình.
        }
    }
}