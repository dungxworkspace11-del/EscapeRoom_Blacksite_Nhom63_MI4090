using System;

namespace EscapeRoom.Core.World
{
    /// <summary>
    /// Nội dung bảng gợi ý đặt trên tường trong mỗi màn chơi.
    /// </summary>
    public class ClueNote
    {
        private readonly string _levelId;
        private readonly string _content;

        public string LevelId => _levelId;
        public string Content => _content;

        public ClueNote(string levelId, string content)
        {
            if (string.IsNullOrWhiteSpace(levelId))
            {
                throw new ArgumentException("LevelId không được để trống.", nameof(levelId));
            }

            _levelId = levelId;
            _content = content ?? string.Empty;
        }
    }
}