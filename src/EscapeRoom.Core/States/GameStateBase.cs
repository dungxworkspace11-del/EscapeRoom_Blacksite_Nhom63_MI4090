using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;

namespace EscapeRoom.Core.States
{
    /// <summary>
    /// Lớp nền trừu tượng cho các trạng thái vòng đời trò chơi (State Pattern).
    /// </summary>
    public abstract class GameStateBase : IGameState
    {
        private readonly GameStateType _stateType;

        protected GameStateBase(GameStateType stateType)
        {
            _stateType = stateType;
        }

        public GameStateType StateType => _stateType;

        public virtual void Enter()
        {
        }

        public virtual void Update(float deltaTime)
        {
        }

        public virtual void Exit()
        {
        }
    }
}
