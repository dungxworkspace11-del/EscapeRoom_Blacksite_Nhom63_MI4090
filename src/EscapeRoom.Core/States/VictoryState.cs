using EscapeRoom.Core.Enums;

namespace EscapeRoom.Core.States
{
    /// <summary>
    /// Trạng thái chiến thắng khi người chơi mở khóa cửa và thoát khỏi phòng.
    /// </summary>
    public sealed class VictoryState : GameStateBase
    {
        public VictoryState()
            : base(GameStateType.Victory)
        {
        }
    }
}
