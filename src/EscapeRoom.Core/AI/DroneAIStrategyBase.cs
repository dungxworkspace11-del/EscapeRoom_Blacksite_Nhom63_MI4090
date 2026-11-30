using System;
using System.Collections.Generic;
using EscapeRoom.Core.DTOs;
using EscapeRoom.Core.Entities;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;

namespace EscapeRoom.Core.AI
{
    /// <summary>
    /// Lớp nền chiến lược AI cho Security Drone (Strategy Pattern + Template Method).
    /// </summary>
    public abstract class DroneAIStrategyBase : IDroneAIStrategy
    {
        protected const float ArrivalTolerance = 0.12f;

        private readonly DroneDifficulty _difficulty;
        private readonly AStarPathfinder _pathfinder;

        protected DroneAIStrategyBase(DroneDifficulty difficulty, AStarPathfinder pathfinder = null)
        {
            _difficulty = difficulty;
            _pathfinder = pathfinder ?? new AStarPathfinder();
        }

        public DroneDifficulty Difficulty => _difficulty;
        protected AStarPathfinder Pathfinder => _pathfinder;

        public DroneStateType EvaluateNextState(DroneContextDto context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            Vec3 homePosition = ResolveHomePosition(context);
            bool inAlertRange = IsPlayerInAlertRange(context.CurrentPosition, context.PlayerPosition, context.AlertRadius);
            bool isAtHome = Vec3.DistanceXZ(context.CurrentPosition, homePosition) <= ArrivalTolerance;

            switch (context.CurrentState)
            {
                case DroneStateType.Patrol:
                    return inAlertRange ? DroneStateType.Alert : DroneStateType.Patrol;

                case DroneStateType.Alert:
                    return EvaluateAlert(inAlertRange, isAtHome);

                case DroneStateType.Chase:
                    return EvaluateChase(inAlertRange);

                case DroneStateType.Return:
                    if (inAlertRange)
                    {
                        return DroneStateType.Alert;
                    }

                    return isAtHome ? DroneStateType.Patrol : DroneStateType.Return;

                default:
                    return DroneStateType.Patrol;
            }
        }

        public Vec3 ComputeNextPosition(DroneContextDto context, IRoomGrid grid, float deltaTime)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            if (grid == null)
            {
                throw new ArgumentNullException(nameof(grid));
            }

            if (deltaTime < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime), "Delta time cannot be negative.");
            }

            DroneStateType nextState = EvaluateNextState(context);
            if (nextState != context.CurrentState && DroneFsm.IsValidTransition(context.CurrentState, nextState))
            {
                context.CurrentState = nextState;
                context.StateTimer = 0f;
            }
            else
            {
                context.StateTimer += deltaTime;
            }

            if (deltaTime == 0f || context.Speed <= 0f)
            {
                return context.CurrentPosition;
            }

            if (context.CurrentState == DroneStateType.Patrol && context.Waypoints != null && context.Waypoints.Count > 1)
            {
                int currentIdx = NormalizeWaypointIndex(context.CurrentWaypointIndex, context.Waypoints.Count);
                if (Vec3.DistanceXZ(context.CurrentPosition, context.Waypoints[currentIdx]) <= ArrivalTolerance)
                {
                    context.CurrentWaypointIndex = (currentIdx + 1) % context.Waypoints.Count;
                }
            }

            Vec3 targetWorld = ResolveMovementTarget(context, grid);
            float maxDistance = GetEffectiveSpeed(context) * deltaTime;
            Vec3 movedPosition = MoveTowardsXZ(context.CurrentPosition, targetWorld, maxDistance);

            if (context.CurrentState == DroneStateType.Patrol && context.Waypoints != null && context.Waypoints.Count > 0)
            {
                int index = NormalizeWaypointIndex(context.CurrentWaypointIndex, context.Waypoints.Count);
                if (Vec3.DistanceXZ(movedPosition, context.Waypoints[index]) <= ArrivalTolerance)
                {
                    context.CurrentWaypointIndex = (index + 1) % context.Waypoints.Count;
                }
            }
            else if (context.CurrentState == DroneStateType.Return)
            {
                Vec3 homePosition = ResolveHomePosition(context);
                if (Vec3.DistanceXZ(movedPosition, homePosition) <= ArrivalTolerance
                    && !IsPlayerInAlertRange(movedPosition, context.PlayerPosition, context.AlertRadius))
                {
                    context.CurrentState = DroneStateType.Patrol;
                    context.StateTimer = 0f;
                }
            }

            context.CurrentPosition = movedPosition;
            return movedPosition;
        }

        protected abstract DroneStateType EvaluateAlert(bool inAlertRange, bool isAtHome);

        protected abstract DroneStateType EvaluateChase(bool inAlertRange);

        protected virtual float GetEffectiveSpeed(DroneContextDto context)
        {
            return context.Speed;
        }

        protected static bool IsPlayerInAlertRange(Vec3 dronePosition, Vec3 playerPosition, float alertRadius)
        {
            return alertRadius > 0f && Vec3.DistanceXZ(dronePosition, playerPosition) <= alertRadius;
        }

        private Vec3 ResolveMovementTarget(DroneContextDto context, IRoomGrid grid)
        {
            switch (context.CurrentState)
            {
                case DroneStateType.Alert:
                    return context.CurrentPosition;

                case DroneStateType.Chase:
                    return ResolvePathStepOrDirect(grid, context.CurrentPosition, context.PlayerPosition, allowDirectFallback: false);

                case DroneStateType.Return:
                    return ResolvePathStepOrDirect(grid, context.CurrentPosition, ResolveHomePosition(context), allowDirectFallback: true);

                case DroneStateType.Patrol:
                default:
                    if (context.Waypoints == null || context.Waypoints.Count == 0)
                    {
                        return context.CurrentPosition;
                    }

                    int index = NormalizeWaypointIndex(context.CurrentWaypointIndex, context.Waypoints.Count);
                    return ResolvePathStepOrDirect(grid, context.CurrentPosition, context.Waypoints[index], allowDirectFallback: true);
            }
        }

        private Vec3 ResolvePathStepOrDirect(IRoomGrid grid, Vec3 currentPos, Vec3 goalPos, bool allowDirectFallback)
        {
            GridCoord startCell = grid.WorldToGrid(currentPos);
            GridCoord goalCell = grid.WorldToGrid(goalPos);

            if (startCell == goalCell)
            {
                return new Vec3(goalPos.X, currentPos.Y, goalPos.Z);
            }

            IReadOnlyList<GridCoord> path = _pathfinder.FindPath(grid, startCell, goalCell);
            if (path.Count > 1)
            {
                Vec3 nextCenter = grid.GridToWorld(path[1]);
                return new Vec3(nextCenter.X, currentPos.Y, nextCenter.Z);
            }

            return allowDirectFallback
                ? new Vec3(goalPos.X, currentPos.Y, goalPos.Z)
                : currentPos;
        }

        private static Vec3 ResolveHomePosition(DroneContextDto context)
        {
            if (context.Waypoints != null && context.Waypoints.Count > 0)
            {
                return context.Waypoints[0];
            }

            return context.CurrentPosition;
        }

        private static int NormalizeWaypointIndex(int index, int count)
        {
            if (count <= 0)
            {
                return 0;
            }

            int mod = index % count;
            return mod < 0 ? mod + count : mod;
        }

        private static Vec3 MoveTowardsXZ(Vec3 current, Vec3 target, float maxDistance)
        {
            float dx = target.X - current.X;
            float dz = target.Z - current.Z;
            float distSq = dx * dx + dz * dz;

            if (distSq <= 1e-8f || maxDistance <= 0f)
            {
                return current;
            }

            float dist = (float)Math.Sqrt(distSq);
            if (dist <= maxDistance)
            {
                return new Vec3(target.X, current.Y, target.Z);
            }

            float scale = maxDistance / dist;
            return new Vec3(current.X + dx * scale, current.Y, current.Z + dz * scale);
        }
    }
}
