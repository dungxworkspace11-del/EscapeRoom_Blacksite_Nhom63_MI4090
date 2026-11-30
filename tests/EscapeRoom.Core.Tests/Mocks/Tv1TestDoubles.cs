using System;
using System.Collections.Generic;
using EscapeRoom.Core.DTOs;
using EscapeRoom.Core.Entities;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;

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
}
