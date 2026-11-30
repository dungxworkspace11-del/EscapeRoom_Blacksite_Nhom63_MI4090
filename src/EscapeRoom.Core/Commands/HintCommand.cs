using System;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;
using EscapeRoom.Core.Rules;

namespace EscapeRoom.Core.Commands
{
    /// <summary>
    /// Lệnh đóng gói thao tác xin gợi ý BFS từ IInputProvider (Command Pattern).
    /// </summary>
    public sealed class HintCommand : ICommand
    {
        private readonly IInputProvider _inputProvider;
        private readonly GameSession _session;

        public HintCommand(IInputProvider inputProvider, GameSession session)
        {
            if (inputProvider == null)
            {
                throw new ArgumentNullException(nameof(inputProvider));
            }

            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            _inputProvider = inputProvider;
            _session = session;
        }

        public void Execute()
        {
            if (_inputProvider.IsActionPressed(InputActionType.Hint))
            {
                _session.RequestHint();
            }
        }
    }
}
