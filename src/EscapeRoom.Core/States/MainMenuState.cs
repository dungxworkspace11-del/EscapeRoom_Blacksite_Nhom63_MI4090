using EscapeRoom.Core.Enums;

namespace EscapeRoom.Core.States
{
    /// <summary>
    /// Trạng thái màn hình chính trước khi bắt đầu phiên chơi.
    /// </summary>
    public sealed class MainMenuState : GameStateBase
    {
        public MainMenuState()
            : base(GameStateType.MainMenu)
        {
        }
    }
}
