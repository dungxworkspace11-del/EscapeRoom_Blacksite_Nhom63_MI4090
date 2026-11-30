using System;
using System.Collections.Generic;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;

namespace EscapeRoom.Core.States
{
    /// <summary>
    /// Điều phối chuyển đổi trạng thái vòng đời trò chơi theo bảng chuyển hợp lệ (không dùng if-else lồng nhau).
    /// </summary>
    public sealed class GameStateMachine
    {
        private static readonly IReadOnlyDictionary<GameStateType, HashSet<GameStateType>> TransitionTable =
            new Dictionary<GameStateType, HashSet<GameStateType>>
            {
                {
                    GameStateType.MainMenu,
                    new HashSet<GameStateType> { GameStateType.Playing }
                },
                {
                    GameStateType.Playing,
                    new HashSet<GameStateType> { GameStateType.Paused, GameStateType.Victory, GameStateType.GameOver, GameStateType.MainMenu }
                },
                {
                    GameStateType.Paused,
                    new HashSet<GameStateType> { GameStateType.Playing, GameStateType.MainMenu }
                },
                {
                    GameStateType.Victory,
                    new HashSet<GameStateType> { GameStateType.MainMenu, GameStateType.Playing }
                },
                {
                    GameStateType.GameOver,
                    new HashSet<GameStateType> { GameStateType.MainMenu, GameStateType.Playing }
                }
            };

        private readonly Dictionary<GameStateType, IGameState> _states;
        private IGameState _currentState;

        public GameStateMachine(
            IEnumerable<IGameState> states,
            GameStateType initialState = GameStateType.MainMenu)
        {
            if (states == null)
            {
                throw new ArgumentNullException(nameof(states));
            }

            _states = new Dictionary<GameStateType, IGameState>();
            foreach (IGameState state in states)
            {
                if (state != null)
                {
                    _states[state.StateType] = state;
                }
            }

            if (!_states.TryGetValue(initialState, out IGameState startState))
            {
                throw new ArgumentException($"Initial state '{initialState}' is not registered.", nameof(initialState));
            }

            _currentState = startState;
            _currentState.Enter();
        }

        public GameStateType CurrentStateType => _currentState.StateType;
        public IGameState CurrentState => _currentState;

        public event Action<GameStateType> StateChanged;

        public bool CanTransitionTo(GameStateType nextState)
        {
            if (nextState == _currentState.StateType || !_states.ContainsKey(nextState))
            {
                return false;
            }

            return TransitionTable.TryGetValue(_currentState.StateType, out HashSet<GameStateType> allowed)
                && allowed.Contains(nextState);
        }

        public bool TryTransitionTo(GameStateType nextState)
        {
            if (!CanTransitionTo(nextState))
            {
                return false;
            }

            IGameState targetState = _states[nextState];
            _currentState.Exit();
            _currentState = targetState;
            _currentState.Enter();
            StateChanged?.Invoke(nextState);
            return true;
        }

        public void TransitionTo(GameStateType nextState)
        {
            if (!TryTransitionTo(nextState))
            {
                throw new InvalidOperationException(
                    $"Invalid state transition from '{_currentState.StateType}' to '{nextState}'.");
            }
        }

        public void Update(float deltaTime)
        {
            _currentState.Update(deltaTime);
        }
    }
}
