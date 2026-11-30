using EscapeRoom.Core.Enums;

namespace EscapeRoom.Core.States
{
    /// <summary>
    /// Trạng thái tạm dừng: đóng băng đồng hồ đếm ngược và toàn bộ chuyển động.
    /// </summary>
    public sealed class PausedState : GameStateBase
    {
        public PausedState()
            : base(GameStateType.Paused)
        {
        }
    }
}
