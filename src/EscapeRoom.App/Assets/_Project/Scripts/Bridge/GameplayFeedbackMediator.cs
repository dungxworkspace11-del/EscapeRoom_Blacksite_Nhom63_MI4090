using System;
using System.Collections.Generic;
using EscapeRoom.App.Player;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;
using UnityEngine;

namespace EscapeRoom.App.Bridge
{
    public enum PenaltyKind
    {
        LaserHit = 0,
        DroneCatch = 1,
        HintUsed = 2
    }

    /// <summary>
    /// Stage 3 Seam #4: Event bus tầng App tách rời Controller khỏi UI/Audio/GameFeel.
    /// Thực thi IHudObserver & IAudioObserver để nhận trực tiếp tín hiệu từ Core GameSession.
    /// </summary>
    public class GameplayFeedbackMediator : MonoBehaviour, IHudObserver, IAudioObserver
    {
        public event Action<string, LevelLoreEntry> OnSectorEntered;
        public event Action<PenaltyKind, float, int> OnPenaltyTriggered;
        public event Action<string, DroneStateType, DroneStateType> OnDroneStateChanged;
        public event Action<string, IReadOnlyList<int>> OnMultiSlotLockTriggered;
        public event Action<PlayerViewMode> OnViewModeChanged;
        public event Action<string, bool> OnLaserCycleSound;
        public event Action<string> OnKeycardCollected;
        public event Action<int, ShapeType> OnShapeSlotChanged;
        public event Action OnDoorUnlockedEvent;
        public event Action<float> OnTimerUpdated;
        public event Action<int> OnScoreUpdated;
        public event Action<GameStateType> OnGameStateUpdated;
        public event Action<string> OnHintMessage;
        public event Action<AudioEventType> OnAudioEvent;

        private readonly HashSet<string> _knownKeycards = new HashSet<string>(StringComparer.Ordinal);

        public void ResetSessionTracking()
        {
            _knownKeycards.Clear();
        }

        public void PublishSectorEntered(string levelId, LevelLoreEntry lore)
        {
            OnSectorEntered?.Invoke(levelId, lore);
        }

        public void PublishPenalty(PenaltyKind kind, float secondsLost, int scoreLost)
        {
            OnPenaltyTriggered?.Invoke(kind, secondsLost, scoreLost);
        }

        public void PublishDroneStateChanged(string droneId, DroneStateType previousState, DroneStateType nextState)
        {
            OnDroneStateChanged?.Invoke(droneId, previousState, nextState);
        }

        public void PublishMultiSlotLockTriggered(string lockId, IReadOnlyList<int> affectedSlots)
        {
            OnMultiSlotLockTriggered?.Invoke(lockId, affectedSlots);
        }

        public void PublishViewModeChanged(PlayerViewMode mode)
        {
            OnViewModeChanged?.Invoke(mode);
        }

        public void PublishLaserCycle(string laserId, bool isActive)
        {
            OnLaserCycleSound?.Invoke(laserId, isActive);
        }

        public void OnTimerChanged(float remainingSeconds) => OnTimerUpdated?.Invoke(remainingSeconds);

        public void OnScoreChanged(int newScore) => OnScoreUpdated?.Invoke(newScore);

        public void OnShapeChanged(int slotIndex, ShapeType newShape) => OnShapeSlotChanged?.Invoke(slotIndex, newShape);

        public void OnInventoryChanged(IReadOnlyList<string> keycardIds)
        {
            if (keycardIds == null)
            {
                return;
            }

            for (int i = 0; i < keycardIds.Count; i++)
            {
                string id = keycardIds[i];
                if (!string.IsNullOrEmpty(id) && _knownKeycards.Add(id))
                {
                    OnKeycardCollected?.Invoke(id);
                }
            }
        }

        public void OnAtmProximityChanged(string atmId, bool isInRange, string promptMessage) { }

        public void OnHintProvided(string hintMessage) => OnHintMessage?.Invoke(hintMessage);

        public void OnDoorUnlocked() => OnDoorUnlockedEvent?.Invoke();

        public void OnGameStateChanged(GameStateType newState) => OnGameStateUpdated?.Invoke(newState);

        public void OnPlayAudio(AudioEventType audioEvent) => OnAudioEvent?.Invoke(audioEvent);
    }
}
