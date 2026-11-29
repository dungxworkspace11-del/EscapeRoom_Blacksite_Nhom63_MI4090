using System;

namespace EscapeRoom.Data.Exceptions
{
    /// <summary>
    /// Ngoại lệ tùy chỉnh khi tệp lưu tiến trình (save_slot_*.json) hoặc bảng điểm cao (highscore.json) bị hỏng/thiếu trường.
    /// </summary>
    public class SaveCorruptedException : Exception
    {
        public string SlotOrFileName { get; }

        public SaveCorruptedException(string message, string slotOrFileName = null)
            : base(message)
        {
            SlotOrFileName = slotOrFileName ?? string.Empty;
        }

        public SaveCorruptedException(string message, Exception innerException, string slotOrFileName = null)
            : base(message, innerException)
        {
            SlotOrFileName = slotOrFileName ?? string.Empty;
        }
    }
}