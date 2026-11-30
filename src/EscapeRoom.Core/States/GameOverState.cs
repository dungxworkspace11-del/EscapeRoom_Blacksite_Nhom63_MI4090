using EscapeRoom.Core.Enums;

namespace EscapeRoom.Core.States
{
    /// <summary>
    /// Trạng thái kết thúc thua cuộc khi hết thời gian đếm ngược.
    /// </summary>
    public sealed class GameOverState : GameStateBase
    {
        public GameOverState()
            : base(GameStateType.GameOver)
        {
        }
    }
}
