using System;
using System.Collections.Generic;
using EscapeRoom.Core.AI;
using EscapeRoom.Core.DTOs;
using EscapeRoom.Core.Entities;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;
using EscapeRoom.Core.Rules;

namespace EscapeRoom.Core.Tests.Mocks
{
    internal sealed class MockInputProvider : IInputProvider
    {
        private readonly Dictionary<InputActionType, Queue<bool>> _queuedPresses =
            new Dictionary<InputActionType, Queue<bool>>();
        private readonly Dictionary<InputActionType, string> _bindings =
            new Dictionary<InputActionType, string>
            {
                { InputActionType.Interact, "E" },
                { InputActionType.Hint, "H" },
                { InputActionType.Pause, "Escape" }
            };

        public Vec3 PlayerPosition { get; set; } = Vec3.Zero;

        public void EnqueueActionPress(InputActionType action)
        {
            if (!_queuedPresses.TryGetValue(action, out Queue<bool> queue))
            {
                queue = new Queue<bool>();
                _queuedPresses[action] = queue;
            }

            queue.Enqueue(true);
        }

        public bool IsActionPressed(InputActionType action)
        {
            if (_queuedPresses.TryGetValue(action, out Queue<bool> queue) && queue.Count > 0)
            {
                return queue.Dequeue();
            }

            return false;
        }

        public Vec3 GetPlayerPosition() => PlayerPosition;

        public void RebindKey(InputActionType action, string newKeyName)
        {
            if (!string.IsNullOrWhiteSpace(newKeyName))
            {
                _bindings[action] = newKeyName.Trim();
            }
        }

        public string GetBoundKeyName(InputActionType action)
        {
            return _bindings.TryGetValue(action, out string keyName) ? keyName : string.Empty;
        }
    }

    internal sealed class MockSaveStorage : ISaveStorage
    {
        private readonly Dictionary<string, GameSaveDto> _slots =
            new Dictionary<string, GameSaveDto>(StringComparer.Ordinal);

        public void Save(string slotName, GameSaveDto saveData)
        {
            _slots[slotName] = saveData;
        }

        public GameSaveDto Load(string slotName)
        {
            return _slots.TryGetValue(slotName, out GameSaveDto data) ? data : null;
        }

        public bool Exists(string slotName) => _slots.ContainsKey(slotName);

        public void Delete(string slotName) => _slots.Remove(slotName);
    }

    internal sealed class MockLevelRepository : ILevelRepository
    {
        private readonly Dictionary<string, LevelDataDto> _levels =
            new Dictionary<string, LevelDataDto>(StringComparer.Ordinal);
        private readonly GameConfigDto _config;

        public MockLevelRepository(GameConfigDto config = null, params LevelDataDto[] levels)
        {
            _config = config ?? new GameConfigDto();
            if (levels != null)
            {
                foreach (LevelDataDto level in levels)
                {
                    if (level != null && !string.IsNullOrWhiteSpace(level.LevelId))
                    {
                        _levels[level.LevelId] = level;
                    }
                }
            }
        }

        public void RegisterLevel(LevelDataDto level)
        {
            _levels[level.LevelId] = level;
        }

        public LevelDataDto LoadLevel(string levelId)
        {
            if (!_levels.TryGetValue(levelId, out LevelDataDto level))
            {
                throw new KeyNotFoundException($"Mock level '{levelId}' not found.");
            }

            return level;
        }

        public IReadOnlyList<string> GetAvailableLevelIds() => new List<string>(_levels.Keys);

        public GameConfigDto LoadGameConfig() => _config;
    }

    internal sealed class MockHighScoreStorage : IHighScoreStorage
    {
        private readonly List<HighScoreEntryDto> _entries = new List<HighScoreEntryDto>();

        public IReadOnlyList<HighScoreEntryDto> LoadAll() => _entries.AsReadOnly();

        public void SaveEntry(HighScoreEntryDto entry)
        {
            _entries.Add(entry);
        }
    }

    internal sealed class MockRoomGrid : IRoomGrid
    {
        private readonly HashSet<GridCoord> _blocked;

        public MockRoomGrid(int width, int height, float cellSize = 1.0f, params GridCoord[] blockedCells)
        {
            Width = width;
            Height = height;
            CellSize = cellSize;
            Origin = Vec3.Zero;
            _blocked = new HashSet<GridCoord>(blockedCells ?? Array.Empty<GridCoord>());
        }

        public int Width { get; }
        public int Height { get; }
        public float CellSize { get; }
        public Vec3 Origin { get; }

        public bool IsInBounds(GridCoord coord)
            => coord.X >= 0 && coord.X < Width && coord.Z >= 0 && coord.Z < Height;

        public bool IsWalkable(GridCoord coord)
            => IsInBounds(coord) && !_blocked.Contains(coord);

        public GridCellType GetCellType(GridCoord coord)
        {
            if (!IsInBounds(coord))
            {
                return GridCellType.Wall;
            }

            return _blocked.Contains(coord) ? GridCellType.Obstacle : GridCellType.Empty;
        }

        public GridCoord WorldToGrid(Vec3 worldPosition)
            => new GridCoord(
                (int)Math.Floor((worldPosition.X - Origin.X) / CellSize),
                (int)Math.Floor((worldPosition.Z - Origin.Z) / CellSize));

        public Vec3 GridToWorld(GridCoord coord)
            => new Vec3(
                Origin.X + (coord.X + 0.5f) * CellSize,
                Origin.Y,
                Origin.Z + (coord.Z + 0.5f) * CellSize);
    }

    internal sealed class SpyHudObserver : IHudObserver
    {
        public List<float> TimerEvents { get; } = new List<float>();
        public List<int> ScoreEvents { get; } = new List<int>();
        public List<(int SlotIndex, ShapeType Shape)> ShapeEvents { get; } = new List<(int, ShapeType)>();
        public List<IReadOnlyList<string>> InventoryEvents { get; } = new List<IReadOnlyList<string>>();
        public List<(string AtmId, bool IsInRange, string Prompt)> AtmProximityEvents { get; } = new List<(string, bool, string)>();
        public List<string> HintEvents { get; } = new List<string>();
        public int DoorUnlockedCount { get; private set; }
        public List<GameStateType> StateEvents { get; } = new List<GameStateType>();

        public void OnTimerChanged(float remainingSeconds) => TimerEvents.Add(remainingSeconds);
        public void OnScoreChanged(int newScore) => ScoreEvents.Add(newScore);
        public void OnShapeChanged(int slotIndex, ShapeType newShape) => ShapeEvents.Add((slotIndex, newShape));
        public void OnInventoryChanged(IReadOnlyList<string> keycardIds) => InventoryEvents.Add(keycardIds);
        public void OnAtmProximityChanged(string atmId, bool isInRange, string promptMessage) => AtmProximityEvents.Add((atmId, isInRange, promptMessage));
        public void OnHintProvided(string hintMessage) => HintEvents.Add(hintMessage);
        public void OnDoorUnlocked() => DoorUnlockedCount++;
        public void OnGameStateChanged(GameStateType newState) => StateEvents.Add(newState);
    }

    internal sealed class SpyAudioObserver : IAudioObserver
    {
        public List<AudioEventType> Events { get; } = new List<AudioEventType>();

        public void OnPlayAudio(AudioEventType audioEvent) => Events.Add(audioEvent);
    }

    internal sealed class SelfUnsubscribingHudObserver : IHudObserver
    {
        private readonly GameSession _session;
        public int CallCount { get; private set; }

        public SelfUnsubscribingHudObserver(GameSession session)
        {
            _session = session;
        }

        public void OnTimerChanged(float remainingSeconds)
        {
            CallCount++;
            _session.UnsubscribeHudObserver(this);
        }

        public void OnScoreChanged(int newScore) { }
        public void OnShapeChanged(int slotIndex, ShapeType newShape) { }
        public void OnInventoryChanged(IReadOnlyList<string> keycardIds) { }
        public void OnAtmProximityChanged(string atmId, bool isInRange, string promptMessage) { }
        public void OnHintProvided(string hintMessage) { }
        public void OnDoorUnlocked() { }
        public void OnGameStateChanged(GameStateType newState) { }
    }

    internal sealed class SelfUnsubscribingAudioObserver : IAudioObserver
    {
        private readonly Action<IAudioObserver> _unsubscribeAction;
        public int CallCount { get; private set; }

        public SelfUnsubscribingAudioObserver(Action<IAudioObserver> unsubscribeAction)
        {
            _unsubscribeAction = unsubscribeAction;
        }

        public void OnPlayAudio(AudioEventType audioEvent)
        {
            CallCount++;
            _unsubscribeAction(this);
        }
    }
}
