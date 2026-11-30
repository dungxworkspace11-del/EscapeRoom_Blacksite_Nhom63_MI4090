using System;
using EscapeRoom.Core.Enums;

namespace EscapeRoom.Core.States
{
    /// <summary>
    /// Trạng thái đang chơi: thực thi vòng lặp mô phỏng FixedUpdate(deltaTime).
    /// </summary>
    public sealed class PlayingState : GameStateBase
    {
        private readonly Action<float> _onUpdate;

        public PlayingState(Action<float> onUpdate)
            : base(GameStateType.Playing)
        {
            if (onUpdate == null)
            {
                throw new ArgumentNullException(nameof(onUpdate));
            }

            _onUpdate = onUpdate;
        }

        public override void Update(float deltaTime)
        {
            if (deltaTime < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime), "Delta time cannot be negative.");
            }

            _onUpdate(deltaTime);
        }
    }
}
