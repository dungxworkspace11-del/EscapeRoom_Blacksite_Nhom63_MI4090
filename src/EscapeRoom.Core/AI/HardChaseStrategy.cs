using EscapeRoom.Core.DTOs;
using EscapeRoom.Core.Enums;

namespace EscapeRoom.Core.AI
{
    /// <summary>
    /// Chiến lược truy đuổi chủ động (Hard): chuyển Alert -> Chase và dùng A* bám theo người chơi.
    /// </summary>
    public sealed class HardChaseStrategy : DroneAIStrategyBase
    {
        private const float ChaseSpeedMultiplier = 1.15f;

        public HardChaseStrategy(AStarPathfinder pathfinder = null)
            : base(DroneDifficulty.Hard, pathfinder)
        {
        }

        protected override DroneStateType EvaluateAlert(bool inAlertRange, bool isAtHome)
        {
            if (inAlertRange)
            {
                return DroneStateType.Chase;
            }

            return isAtHome ? DroneStateType.Patrol : DroneStateType.Return;
        }

        protected override DroneStateType EvaluateChase(bool inAlertRange)
        {
            return inAlertRange ? DroneStateType.Chase : DroneStateType.Return;
        }

        protected override float GetEffectiveSpeed(DroneContextDto context)
        {
            return context.CurrentState == DroneStateType.Chase
                ? context.Speed * ChaseSpeedMultiplier
                : context.Speed;
        }
    }
}
