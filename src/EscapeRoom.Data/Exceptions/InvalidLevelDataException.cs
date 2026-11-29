using System;

namespace EscapeRoom.Data.Exceptions
{
    /// <summary>
    /// Ngoại lệ tùy chỉnh khi tệp cấu hình màn chơi (level_XX.json) hoặc config.json bị thiếu, hỏng hoặc sai dữ liệu.
    /// </summary>
    public class InvalidLevelDataException : Exception
    {
        public string LevelId { get; }

        public InvalidLevelDataException(string message, string levelId = null)
            : base(message)
        {
            LevelId = levelId ?? string.Empty;
        }

        public InvalidLevelDataException(string message, Exception innerException, string levelId = null)
            : base(message, innerException)
        {
            LevelId = levelId ?? string.Empty;
        }
    }
}