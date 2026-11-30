using System;
using System.Collections.Generic;
using EscapeRoom.Core.Enums;

namespace EscapeRoom.Core.AI
{
    /// <summary>
    /// Máy trạng thái hữu hạn 4 trạng thái cho Drone: Patrol -> Alert -> Chase -> Return.
    /// </summary>
    public sealed class DroneFsm
    {
        private static readonly IReadOnlyDictionary<DroneStateType, HashSet<DroneStateType>> TransitionTable =
            new Dictionary<DroneStateType, HashSet<DroneStateType>>
            {
                {
                    DroneStateType.Patrol,
                    new HashSet<DroneStateType> { DroneStateType.Alert }
                },
                {
                    DroneStateType.Alert,
                    new HashSet<DroneStateType> { DroneStateType.Chase, DroneStateType.Return, DroneStateType.Patrol }
                },
                {
                    DroneStateType.Chase,
                    new HashSet<DroneStateType> { DroneStateType.Return, DroneStateType.Alert }
                },
                {
                    DroneStateType.Return,
                    new HashSet<DroneStateType> { DroneStateType.Patrol, DroneStateType.Alert }
                }
            };

        private DroneStateType _currentState;

        public DroneFsm(DroneStateType initialState = DroneStateType.Patrol)
        {
            _currentState = initialState;
        }

        public DroneStateType CurrentState => _currentState;

        public event Action<DroneStateType> StateChanged;

        public static bool IsValidTransition(DroneStateType fromState, DroneStateType toState)
        {
            if (fromState == toState)
            {
                return false;
            }

            return TransitionTable.TryGetValue(fromState, out HashSet<DroneStateType> allowed)
                && allowed.Contains(toState);
        }

        public bool CanTransitionTo(DroneStateType nextState)
        {
            return IsValidTransition(_currentState, nextState);
        }

        public bool TryTransitionTo(DroneStateType nextState)
        {
            if (!CanTransitionTo(nextState))
            {
                return false;
            }

            _currentState = nextState;
            StateChanged?.Invoke(nextState);
            return true;
        }

        public void TransitionTo(DroneStateType nextState)
        {
            if (!TryTransitionTo(nextState))
            {
                throw new InvalidOperationException(
                    $"Invalid drone FSM transition from '{_currentState}' to '{nextState}'.");
            }
        }

        public void ForceState(DroneStateType state)
        {
            _currentState = state;
        }

        public void Reset(DroneStateType initialState = DroneStateType.Patrol)
        {
            _currentState = initialState;
        }
    }
}
