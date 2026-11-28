using System;
using System.Collections.Generic;
using EscapeRoom.Core.Devices;

namespace EscapeRoom.Core.World
{
    /// <summary>
    /// Kho lưu thẻ từ của người chơi (quan hệ Aggregation 0..* với KeycardItem).
    /// </summary>
    public class PlayerInventory
    {
        private readonly Dictionary<string, KeycardItem> _keycards = new Dictionary<string, KeycardItem>();

        public int Count => _keycards.Count;

        /// <summary>
        /// Thêm thẻ từ vào kho (nhận tham chiếu từ bên ngoài, không trùng lặp Id).
        /// </summary>
        public bool AddKeycard(KeycardItem keycard)
        {
            if (keycard == null)
            {
                throw new ArgumentNullException(nameof(keycard));
            }

            if (_keycards.ContainsKey(keycard.Id))
            {
                return false;
            }

            _keycards.Add(keycard.Id, keycard);
            return true;
        }

        /// <summary>
        /// Kiểm tra người chơi đã sở hữu thẻ từ theo mã hay chưa.
        /// </summary>
        public bool HasKeycard(string keycardId)
        {
            if (string.IsNullOrWhiteSpace(keycardId))
            {
                return false;
            }

            return _keycards.ContainsKey(keycardId);
        }

        /// <summary>
        /// Trả về danh sách chỉ đọc các mã thẻ từ đang sở hữu (phục vụ kiểm tra ATM và lưu JSON).
        /// </summary>
        public IReadOnlyList<string> GetOwnedKeycardIds()
        {
            return new List<string>(_keycards.Keys).AsReadOnly();
        }

        /// <summary>
        /// Trả về danh sách chỉ đọc các đối tượng thẻ từ đang giữ trong kho.
        /// </summary>
        public IReadOnlyList<KeycardItem> GetAllKeycards()
        {
            return new List<KeycardItem>(_keycards.Values).AsReadOnly();
        }

        /// <summary>
        /// Xóa sạch kho thẻ khi chơi lại hoặc nạp trạng thái lưu mới.
        /// </summary>
        public void Clear()
        {
            _keycards.Clear();
        }
    }
}