using EscapeRoom.Core.Enums;

namespace EscapeRoom.Core.AI
{
    /// <summary>
    /// Chiến lược tuần tra thận trọng (Easy): đi theo waypoint qua A*, giữ trạng thái Alert khi phát hiện người chơi.
    /// </summary>
    public sealed class EasyPatrolStrategy : DroneAIStrategyBase
    {
        public EasyPatrolStrategy(AStarPathfinder pathfinder = null)
            : base(DroneDifficulty.Easy, pathfinder)
        {
        }

        protected override DroneStateType EvaluateAlert(bool inAlertRange, bool isAtHome)
        {
            if (inAlertRange)
            {
                return DroneStateType.Alert;
            }

            return isAtHome ? DroneStateType.Patrol : DroneStateType.Return;
        }

        protected override DroneStateType EvaluateChase(bool inAlertRange)
        {
            return DroneStateType.Return;
        }
    }
}
