using System;
using System.Collections.Generic;
using EscapeRoom.Core.DTOs;
using EscapeRoom.Core.Entities;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;

namespace EscapeRoom.Core.AI
{
    /// <summary>
    /// Thực thể AI Security Drone đóng gói hoàn toàn trường private, kết hợp DroneFsm, A* và Strategy hoán đổi runtime.
    /// </summary>
    public sealed class SecurityDrone
    {
        private readonly string _id;
        private readonly IRoomGrid _grid;
        private readonly DroneFsm _fsm;
        private readonly List<Vec3> _waypoints;
        private readonly List<IAudioObserver> _audioObservers = new List<IAudioObserver>();

        private IDroneAIStrategy _strategy;
        private Vec3 _position;
        private float _speed;
        private float _alertRadius;
        private float _catchRadius;
        private int _currentWaypointIndex;
        private float _stateTimer;

        public SecurityDrone(
            string id,
            IRoomGrid grid,
            IEnumerable<Vec3> waypoints,
            IDroneAIStrategy initialStrategy = null,
            float speed = 2.5f,
            float alertRadius = 5.0f,
            float catchRadius = 1.2f)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Drone ID cannot be null or empty.", nameof(id));
            }

            if (grid == null)
            {
                throw new ArgumentNullException(nameof(grid));
            }

            if (speed < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(speed), "Drone speed cannot be negative.");
            }

            _id = id;
            _grid = grid;
            _fsm = new DroneFsm(DroneStateType.Patrol);
            _fsm.StateChanged += OnFsmStateChanged;
            _strategy = initialStrategy ?? new EasyPatrolStrategy();
            _speed = speed;
            _alertRadius = Math.Max(0f, alertRadius);
            _catchRadius = Math.Max(0f, catchRadius);

            _waypoints = waypoints != null ? new List<Vec3>(waypoints) : new List<Vec3>();
            if (_waypoints.Count == 0)
            {
                _waypoints.Add(grid.GridToWorld(new GridCoord(0, 0)));
            }

            _position = _waypoints[0];
            _currentWaypointIndex = _waypoints.Count > 1 ? 1 : 0;
        }

        public static SecurityDrone FromConfig(
            DroneConfigDto config,
            IRoomGrid grid,
            IDroneAIStrategy overrideStrategy = null)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            List<Vec3> waypoints = new List<Vec3>();
            if (config.Waypoints != null)
            {
                foreach (Vec3Dto wp in config.Waypoints)
                {
                    if (wp != null)
                    {
                        waypoints.Add(wp.ToVec3());
                    }
                }
            }

            IDroneAIStrategy strategy = overrideStrategy ?? CreateStrategy(config.Difficulty);
            return new SecurityDrone(
                config.Id,
                grid,
                waypoints,
                strategy,
                config.Speed,
                config.AlertRadius,
                config.CatchRadius);
        }

        public static IDroneAIStrategy CreateStrategy(DroneDifficulty difficulty)
        {
            return difficulty == DroneDifficulty.Hard
                ? (IDroneAIStrategy)new HardChaseStrategy()
                : new EasyPatrolStrategy();
        }

        public string Id => _id;
        public Vec3 Position => _position;
        public DroneStateType CurrentState => _fsm.CurrentState;
        public DroneDifficulty Difficulty => _strategy.Difficulty;
        public float Speed => _speed;
        public float AlertRadius => _alertRadius;
        public float CatchRadius => _catchRadius;
        public int CurrentWaypointIndex => _currentWaypointIndex;
        public float StateTimer => _stateTimer;
        public IReadOnlyList<Vec3> Waypoints => _waypoints.AsReadOnly();

        public void SubscribeAudioObserver(IAudioObserver observer)
        {
            if (observer == null)
            {
                throw new ArgumentNullException(nameof(observer));
            }

            if (!_audioObservers.Contains(observer))
            {
                _audioObservers.Add(observer);
            }
        }

        public bool UnsubscribeAudioObserver(IAudioObserver observer)
        {
            if (observer == null)
            {
                throw new ArgumentNullException(nameof(observer));
            }

            return _audioObservers.Remove(observer);
        }

        public void SetStrategy(IDroneAIStrategy newStrategy)
        {
            if (newStrategy == null)
            {
                throw new ArgumentNullException(nameof(newStrategy));
            }

            _strategy = newStrategy;
        }

        public bool HasCaughtPlayer(Vec3 playerPosition)
        {
            return Vec3.DistanceXZ(_position, playerPosition) <= _catchRadius;
        }

        public void Update(float deltaTime, Vec3 playerPosition)
        {
            if (deltaTime < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime), "Delta time cannot be negative.");
            }

            DroneContextDto context = new DroneContextDto
            {
                DroneId = _id,
                CurrentPosition = _position,
                PlayerPosition = playerPosition,
                CurrentState = _fsm.CurrentState,
                Speed = _speed,
                AlertRadius = _alertRadius,
                CatchRadius = _catchRadius,
                CurrentWaypointIndex = _currentWaypointIndex,
                StateTimer = _stateTimer,
                Waypoints = new List<Vec3>(_waypoints)
            };

            DroneStateType previousState = _fsm.CurrentState;
            Vec3 nextPos = _strategy.ComputeNextPosition(context, _grid, deltaTime);

            _position = nextPos;
            _currentWaypointIndex = context.CurrentWaypointIndex;
            _stateTimer = context.StateTimer;

            if (context.CurrentState != previousState)
            {
                if (previousState == DroneStateType.Chase && context.CurrentState == DroneStateType.Patrol)
                {
                    _fsm.TryTransitionTo(DroneStateType.Return);
                }

                if (!_fsm.TryTransitionTo(context.CurrentState))
                {
                    _fsm.ForceState(context.CurrentState);
                }
            }
        }

        public DroneSaveStateDto ExportSaveState()
        {
            return new DroneSaveStateDto
            {
                Id = _id,
                Position = Vec3Dto.FromVec3(_position),
                State = _fsm.CurrentState,
                CurrentWaypointIndex = _currentWaypointIndex,
                StateTimer = _stateTimer
            };
        }

        public void RestoreFromSaveState(DroneSaveStateDto saveState)
        {
            if (saveState == null)
            {
                throw new ArgumentNullException(nameof(saveState));
            }

            if (saveState.Position != null)
            {
                _position = saveState.Position.ToVec3();
            }

            _fsm.ForceState(saveState.State);
            _currentWaypointIndex = Math.Max(0, saveState.CurrentWaypointIndex);
            _stateTimer = Math.Max(0f, saveState.StateTimer);
        }

        private void OnFsmStateChanged(DroneStateType newState)
        {
            if (newState == DroneStateType.Alert || newState == DroneStateType.Chase)
            {
                IAudioObserver[] snapshot = _audioObservers.ToArray();
                for (int i = 0; i < snapshot.Length; i++)
                {
                    snapshot[i].OnPlayAudio(AudioEventType.DroneAlert);
                }
            }
        }
    }
}
