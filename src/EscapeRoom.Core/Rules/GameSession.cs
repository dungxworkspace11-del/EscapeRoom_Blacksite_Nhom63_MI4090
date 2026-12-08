using System;
using System.Collections.Generic;
using EscapeRoom.Core.AI;
using EscapeRoom.Core.Collision;
using EscapeRoom.Core.Commands;
using EscapeRoom.Core.Devices;
using EscapeRoom.Core.DTOs;
using EscapeRoom.Core.Entities;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;
using EscapeRoom.Core.Solver;
using EscapeRoom.Core.States;
using EscapeRoom.Core.World;

namespace EscapeRoom.Core.Rules
{
    /// <summary>
    /// Bộ điều phối trung tâm của Core Logic: vòng đời State, Command, Rules, AI Drones, Save/Load và Observer HUD/Audio.
    /// Hoàn toàn thuần C# (0% phụ thuộc UnityEngine).
    /// </summary>
    public sealed class GameSession
    {
        private readonly IInputProvider _inputProvider;
        private readonly ILevelRepository _levelRepository;
        private readonly ISaveStorage _saveStorage;
        private readonly IHighScoreStorage _highScoreStorage;
        private readonly PuzzleDeviceFactoryBase _deviceFactory;
        private readonly CollisionDetector _collisionDetector;
        private readonly PuzzleHintSolver _hintSolver;
        private readonly GameStateMachine _stateMachine;
        private readonly ICommand _pauseCommand;
        private readonly ICommand _interactCommand;
        private readonly ICommand _hintCommand;

        private readonly List<IHudObserver> _hudObservers = new List<IHudObserver>();
        private readonly List<IAudioObserver> _audioObservers = new List<IAudioObserver>();
        private readonly List<SecurityDrone> _drones = new List<SecurityDrone>();

        private RuleEngine _ruleEngine;
        private IScoringStrategy _scoringStrategy = new StandardScoringStrategy();
        private RoomLevel _currentLevel;
        private GameConfigDto _gameConfig;
        private Vec3 _previousPlayerPosition;
        private Vec3 _currentPlayerPosition;
        private string _nearestAtmId = string.Empty;
        private int _optimalStepCount;
        private string _playerName = "Player";

        public GameSession(
            IInputProvider inputProvider,
            ILevelRepository levelRepository = null,
            ISaveStorage saveStorage = null,
            IHighScoreStorage highScoreStorage = null,
            PuzzleDeviceFactoryBase deviceFactory = null,
            CollisionDetector collisionDetector = null,
            PuzzleHintSolver hintSolver = null)
        {
            if (inputProvider == null)
            {
                throw new ArgumentNullException(nameof(inputProvider));
            }

            _inputProvider = inputProvider;
            _levelRepository = levelRepository;
            _saveStorage = saveStorage;
            _highScoreStorage = highScoreStorage;
            _deviceFactory = deviceFactory ?? new PuzzleDeviceFactory();
            _collisionDetector = collisionDetector ?? new CollisionDetector();
            _hintSolver = hintSolver ?? new PuzzleHintSolver();

            _gameConfig = LoadConfigOrDefault();
            _ruleEngine = new RuleEngine(0f, _gameConfig);

            IGameState[] states =
            {
                new MainMenuState(),
                new PlayingState(OnPlayingUpdate),
                new PausedState(),
                new VictoryState(),
                new GameOverState()
            };

            _stateMachine = new GameStateMachine(states, GameStateType.MainMenu);
            _stateMachine.StateChanged += NotifyGameStateChanged;

            _pauseCommand = new PauseCommand(_inputProvider, this);
            _interactCommand = new InteractCommand(_inputProvider, this);
            _hintCommand = new HintCommand(_inputProvider, this);
        }

        public GameStateType CurrentStateType => _stateMachine.CurrentStateType;
        public RoomLevel CurrentLevel => _currentLevel;
        public RuleEngine RuleEngine => _ruleEngine;
        public GameConfigDto GameConfig => _gameConfig;
        public float RemainingTime => _ruleEngine.RemainingTime;
        public int Score => _ruleEngine.Score;
        public int StepCount => _ruleEngine.StepCount;
        public Vec3 CurrentPlayerPosition => _currentPlayerPosition;
        public string NearestAtmId => _nearestAtmId;
        public int OptimalStepCount => _optimalStepCount;
        public string ScoringStrategyName => _scoringStrategy.StrategyName;
        public IReadOnlyList<SecurityDrone> Drones => _drones.AsReadOnly();

        public string PlayerName
        {
            get => _playerName;
            set => _playerName = string.IsNullOrWhiteSpace(value) ? "Player" : value.Trim();
        }

        public void SubscribeHudObserver(IHudObserver observer)
        {
            if (observer == null)
            {
                throw new ArgumentNullException(nameof(observer));
            }

            if (!_hudObservers.Contains(observer))
            {
                _hudObservers.Add(observer);
            }
        }

        public bool UnsubscribeHudObserver(IHudObserver observer)
        {
            if (observer == null)
            {
                throw new ArgumentNullException(nameof(observer));
            }

            return _hudObservers.Remove(observer);
        }

        public void SubscribeAudioObserver(IAudioObserver observer)
        {
            if (observer == null)
            {
                throw new ArgumentNullException(nameof(observer));
            }

            if (!_audioObservers.Contains(observer))
            {
                _audioObservers.Add(observer);
                foreach (SecurityDrone drone in _drones)
                {
                    drone.SubscribeAudioObserver(observer);
                }
            }
        }

        public bool UnsubscribeAudioObserver(IAudioObserver observer)
        {
            if (observer == null)
            {
                throw new ArgumentNullException(nameof(observer));
            }

            foreach (SecurityDrone drone in _drones)
            {
                drone.UnsubscribeAudioObserver(observer);
            }

            return _audioObservers.Remove(observer);
        }

        public bool StartLevel(string levelId)
        {
            if (_levelRepository == null)
            {
                throw new InvalidOperationException("ILevelRepository is required to load a level by ID.");
            }

            if (string.IsNullOrWhiteSpace(levelId))
            {
                throw new ArgumentException("Level ID cannot be null or empty.", nameof(levelId));
            }

            LevelDataDto levelData = _levelRepository.LoadLevel(levelId);
            GameConfigDto config = _levelRepository.LoadGameConfig() ?? new GameConfigDto();
            return StartLevel(levelData, config);
        }

        public bool StartLevel(LevelDataDto levelData, GameConfigDto config = null)
        {
            if (levelData == null)
            {
                throw new ArgumentNullException(nameof(levelData));
            }

            _gameConfig = config ?? LoadConfigOrDefault();
            InitializeLevel(levelData, _gameConfig);

            if (CurrentStateType == GameStateType.Paused)
            {
                _stateMachine.TryTransitionTo(GameStateType.MainMenu);
            }

            if (CurrentStateType == GameStateType.Playing)
            {
                SyncFullHudSnapshot();
                return true;
            }

            if (!_stateMachine.TryTransitionTo(GameStateType.Playing))
            {
                return false;
            }

            SyncFullHudSnapshot();
            return true;
        }

        public bool Pause() => _stateMachine.TryTransitionTo(GameStateType.Paused);

        public bool Resume() => _stateMachine.TryTransitionTo(GameStateType.Playing);

        public bool TogglePause()
        {
            switch (CurrentStateType)
            {
                case GameStateType.Playing:
                    return Pause();
                case GameStateType.Paused:
                    return Resume();
                default:
                    return false;
            }
        }

        public bool ReturnToMainMenu()
        {
            return _stateMachine.TryTransitionTo(GameStateType.MainMenu);
        }

        public void SetAllDronesStrategy(IDroneAIStrategy strategy)
        {
            if (strategy == null)
            {
                throw new ArgumentNullException(nameof(strategy));
            }

            foreach (SecurityDrone drone in _drones)
            {
                drone.SetStrategy(strategy);
            }
        }

        public void SetScoringStrategy(IScoringStrategy strategy)
        {
            if (strategy == null)
            {
                throw new ArgumentNullException(nameof(strategy));
            }

            _scoringStrategy = strategy;
            _ruleEngine.ScoreCalculator.SetStrategy(strategy);
        }

        public void FixedUpdate(float deltaTime)
        {
            if (deltaTime < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime), "Delta time cannot be negative.");
            }

            _pauseCommand.Execute();
            _stateMachine.Update(deltaTime);
        }

        public bool TryInteract()
        {
            if (CurrentStateType != GameStateType.Playing || _currentLevel == null)
            {
                return false;
            }

            if (string.IsNullOrEmpty(_nearestAtmId))
            {
                return false;
            }

            bool wasDoorUnlocked = _currentLevel.Door.IsUnlocked;
            ShapeType[] previousShapes = _currentLevel.GetCurrentShapes();

            InteractionResult result = _currentLevel.InteractWithAtm(_nearestAtmId);
            NotifyAudio(result.AudioEvent);

            if (!result.Success)
            {
                NotifyAtmProximity(_nearestAtmId, true, result.Message);
                return false;
            }

            if (result.AffectedSlotIndices != null && result.AffectedSlotIndices.Count > 0)
            {
                _ruleEngine.IncrementStepCount();
            }

            ShapeType[] currentShapes = _currentLevel.GetCurrentShapes();
            for (int i = 0; i < currentShapes.Length; i++)
            {
                if (i >= previousShapes.Length || currentShapes[i] != previousShapes[i])
                {
                    NotifyShapeChanged(i, currentShapes[i]);
                }
            }

            NotifyAtmProximity(_nearestAtmId, true, BuildAtmPrompt(_nearestAtmId));

            if (!wasDoorUnlocked && _currentLevel.Door.IsUnlocked)
            {
                NotifyDoorUnlocked();
                NotifyAudio(AudioEventType.DoorUnlocked);
            }

            return true;
        }

        public PuzzleHintResult RequestHint()
        {
            if (CurrentStateType != GameStateType.Playing || _currentLevel == null)
            {
                return null;
            }

            PuzzleHintResult hint = _hintSolver.SolveForLevel(_currentLevel, ignoreLockedState: true);
            _ruleEngine.ApplyHintPenalty();
            NotifyScoreChanged(_ruleEngine.Score);
            NotifyHintProvided(hint.HintMessage);
            return hint;
        }

        public void SaveGame(string slotName)
        {
            if (_saveStorage == null)
            {
                throw new InvalidOperationException("ISaveStorage is required to save game progress.");
            }

            if (_currentLevel == null)
            {
                throw new InvalidOperationException("Cannot save game before a level is started.");
            }

            GameSaveDto saveDto = new GameSaveDto
            {
                LevelId = _currentLevel.LevelId,
                SavedAtUtc = DateTime.UtcNow.ToString("O"),
                RemainingTime = _ruleEngine.RemainingTime,
                Score = _ruleEngine.Score,
                StepCount = _ruleEngine.StepCount,
                PlayerPosition = Vec3Dto.FromVec3(_currentPlayerPosition)
            };

            _currentLevel.PopulateSaveDto(saveDto);

            foreach (SecurityDrone drone in _drones)
            {
                saveDto.DroneStates.Add(drone.ExportSaveState());
            }

            _saveStorage.Save(slotName, saveDto);
        }

        public bool LoadGame(string slotName)
        {
            if (_saveStorage == null || !_saveStorage.Exists(slotName))
            {
                return false;
            }

            GameSaveDto saveDto = _saveStorage.Load(slotName);
            if (saveDto == null)
            {
                return false;
            }

            if (_levelRepository != null)
            {
                LevelDataDto levelData = _levelRepository.LoadLevel(saveDto.LevelId);
                GameConfigDto config = _levelRepository.LoadGameConfig() ?? _gameConfig;
                InitializeLevel(levelData, config);
            }
            else if (_currentLevel == null || !string.Equals(_currentLevel.LevelId, saveDto.LevelId, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("ILevelRepository is required to load a different saved level.");
            }

            _currentLevel.RestoreFromSaveDto(saveDto);
            RestoreDrones(saveDto.DroneStates);

            _ruleEngine.RestoreState(saveDto.RemainingTime, saveDto.Score, saveDto.StepCount);

            Vec3 restoredPlayerPos = saveDto.PlayerPosition != null
                ? saveDto.PlayerPosition.ToVec3()
                : _currentLevel.PlayerSpawn;
            _previousPlayerPosition = restoredPlayerPos;
            _currentPlayerPosition = restoredPlayerPos;
            _nearestAtmId = string.Empty;

            if (CurrentStateType == GameStateType.Paused)
            {
                _stateMachine.TryTransitionTo(GameStateType.MainMenu);
            }

            if (CurrentStateType != GameStateType.Playing)
            {
                _stateMachine.TryTransitionTo(GameStateType.Playing);
            }

            SyncFullHudSnapshot();
            if (_currentLevel.Door.IsUnlocked)
            {
                NotifyDoorUnlocked();
            }

            return true;
        }

        private void OnPlayingUpdate(float deltaTime)
        {
            if (_currentLevel == null)
            {
                return;
            }

            _ruleEngine.TickTimer(deltaTime);
            NotifyTimerChanged(_ruleEngine.RemainingTime);

            if (_ruleEngine.IsTimeExpired)
            {
                TriggerGameOver();
                return;
            }

            _currentLevel.UpdateEntities(deltaTime);

            _currentPlayerPosition = _inputProvider.GetPlayerPosition();
            foreach (SecurityDrone drone in _drones)
            {
                drone.Update(deltaTime, _currentPlayerPosition);
            }

            CollisionFrameResult frame = _collisionDetector.EvaluateFrame(
                _currentLevel,
                _previousPlayerPosition,
                _currentPlayerPosition);
            _previousPlayerPosition = _currentPlayerPosition;

            ProcessCollectedKeycards(frame.TouchedKeycardIds);
            UpdateAtmProximity(frame.ActiveAtmId);

            if (frame.HitLaserIds.Count > 0 && _ruleEngine.TryApplyLaserHitPenalty())
            {
                NotifyTimerChanged(_ruleEngine.RemainingTime);
                NotifyScoreChanged(_ruleEngine.Score);
                NotifyAudio(AudioEventType.LaserHit);

                if (_ruleEngine.IsTimeExpired)
                {
                    TriggerGameOver();
                    return;
                }
            }

            if (IsCaughtByAnyDrone(_currentPlayerPosition) && _ruleEngine.TryApplyDroneCatchPenalty())
            {
                NotifyTimerChanged(_ruleEngine.RemainingTime);
                NotifyScoreChanged(_ruleEngine.Score);
                NotifyAudio(AudioEventType.DroneAlert);

                if (_ruleEngine.IsTimeExpired)
                {
                    TriggerGameOver();
                    return;
                }
            }

            if (frame.EnteredUnlockedDoor)
            {
                TriggerVictory();
                return;
            }

            _interactCommand.Execute();
            _hintCommand.Execute();
        }

        private void InitializeLevel(LevelDataDto levelData, GameConfigDto config)
        {
            _gameConfig = config ?? new GameConfigDto();
            _currentLevel = new RoomLevel(levelData, _deviceFactory);
            ScoreCalculator calculator = new ScoreCalculator(_scoringStrategy);
            _ruleEngine = new RuleEngine(Math.Max(0f, levelData.TimeLimitSeconds), _gameConfig, calculator);

            _previousPlayerPosition = _currentLevel.PlayerSpawn;
            _currentPlayerPosition = _currentLevel.PlayerSpawn;
            _nearestAtmId = string.Empty;

            PuzzleHintResult initialHint = _hintSolver.SolveForLevel(_currentLevel, ignoreLockedState: true);
            _optimalStepCount = initialHint.IsSolvable ? initialHint.OptimalStepCount : 0;

            RebuildDrones(levelData);
        }

        private void RebuildDrones(LevelDataDto levelData)
        {
            _drones.Clear();
            if (levelData.Drones == null || _currentLevel == null)
            {
                return;
            }

            foreach (DroneConfigDto droneConfig in levelData.Drones)
            {
                if (droneConfig == null)
                {
                    continue;
                }

                SecurityDrone drone = SecurityDrone.FromConfig(droneConfig, _currentLevel.Grid);
                foreach (IAudioObserver audioObserver in _audioObservers)
                {
                    drone.SubscribeAudioObserver(audioObserver);
                }

                _drones.Add(drone);
            }
        }

        private void RestoreDrones(List<DroneSaveStateDto> savedDrones)
        {
            if (savedDrones == null)
            {
                return;
            }

            Dictionary<string, DroneSaveStateDto> lookup = new Dictionary<string, DroneSaveStateDto>(StringComparer.Ordinal);
            foreach (DroneSaveStateDto state in savedDrones)
            {
                if (state != null && !string.IsNullOrWhiteSpace(state.Id))
                {
                    lookup[state.Id] = state;
                }
            }

            foreach (SecurityDrone drone in _drones)
            {
                if (lookup.TryGetValue(drone.Id, out DroneSaveStateDto saved))
                {
                    drone.RestoreFromSaveState(saved);
                }
            }
        }

        private void ProcessCollectedKeycards(IReadOnlyList<string> touchedKeycards)
        {
            if (touchedKeycards == null || touchedKeycards.Count == 0)
            {
                return;
            }

            bool anyCollected = false;
            foreach (string keycardId in touchedKeycards)
            {
                if (_currentLevel.TryCollectKeycard(keycardId))
                {
                    anyCollected = true;
                    NotifyAudio(AudioEventType.KeycardPickup);
                }
            }

            if (anyCollected)
            {
                NotifyInventoryChanged(_currentLevel.Inventory.GetOwnedKeycardIds());
                if (!string.IsNullOrEmpty(_nearestAtmId))
                {
                    NotifyAtmProximity(_nearestAtmId, true, BuildAtmPrompt(_nearestAtmId));
                }
            }
        }

        private void UpdateAtmProximity(string activeAtmId)
        {
            string normalized = activeAtmId ?? string.Empty;
            if (string.Equals(_nearestAtmId, normalized, StringComparison.Ordinal))
            {
                return;
            }

            if (!string.IsNullOrEmpty(_nearestAtmId))
            {
                NotifyAtmProximity(_nearestAtmId, false, string.Empty);
            }

            _nearestAtmId = normalized;
            if (!string.IsNullOrEmpty(_nearestAtmId))
            {
                NotifyAtmProximity(_nearestAtmId, true, BuildAtmPrompt(_nearestAtmId));
            }
        }

        private string BuildAtmPrompt(string atmId)
        {
            IAtmDevice atm = _currentLevel?.GetAtmById(atmId);
            if (atm == null)
            {
                return string.Empty;
            }

            string interactKey = _inputProvider.GetBoundKeyName(InputActionType.Interact);
            if (string.IsNullOrWhiteSpace(interactKey))
            {
                interactKey = "E";
            }

            if (atm.IsLocked && !_currentLevel.Inventory.HasKeycard(atm.RequiredKeycardId))
            {
                return $"ATM {atm.Color} da khoa (Can {atm.RequiredKeycardId})";
            }

            return $"Nhan [{interactKey}] xoay ATM {atm.Color}";
        }

        private bool IsCaughtByAnyDrone(Vec3 playerPosition)
        {
            foreach (SecurityDrone drone in _drones)
            {
                if (drone.HasCaughtPlayer(playerPosition))
                {
                    return true;
                }
            }

            return false;
        }

        private void TriggerVictory()
        {
            _ruleEngine.FinalizeVictoryScore(_optimalStepCount);
            NotifyScoreChanged(_ruleEngine.Score);

            if (_highScoreStorage != null && _currentLevel != null)
            {
                _highScoreStorage.SaveEntry(new HighScoreEntryDto
                {
                    PlayerName = _playerName,
                    LevelId = _currentLevel.LevelId,
                    Score = _ruleEngine.Score,
                    CompletedAtUtc = DateTime.UtcNow.ToString("O")
                });
            }

            _stateMachine.TryTransitionTo(GameStateType.Victory);
            NotifyAudio(AudioEventType.Victory);
        }

        private void TriggerGameOver()
        {
            _stateMachine.TryTransitionTo(GameStateType.GameOver);
            NotifyAudio(AudioEventType.GameOver);
        }

        private GameConfigDto LoadConfigOrDefault()
        {
            return _levelRepository != null
                ? (_levelRepository.LoadGameConfig() ?? new GameConfigDto())
                : new GameConfigDto();
        }

        private void SyncFullHudSnapshot()
        {
            NotifyTimerChanged(_ruleEngine.RemainingTime);
            NotifyScoreChanged(_ruleEngine.Score);

            if (_currentLevel == null)
            {
                return;
            }

            ShapeType[] shapes = _currentLevel.GetCurrentShapes();
            for (int i = 0; i < shapes.Length; i++)
            {
                NotifyShapeChanged(i, shapes[i]);
            }

            NotifyInventoryChanged(_currentLevel.Inventory.GetOwnedKeycardIds());
        }

        private void ForEachHudObserver(Action<IHudObserver> action)
        {
            IHudObserver[] snapshot = _hudObservers.ToArray();
            for (int i = 0; i < snapshot.Length; i++)
            {
                action(snapshot[i]);
            }
        }

        private void NotifyTimerChanged(float remainingSeconds)
        {
            ForEachHudObserver(observer => observer.OnTimerChanged(remainingSeconds));
        }

        private void NotifyScoreChanged(int newScore)
        {
            ForEachHudObserver(observer => observer.OnScoreChanged(newScore));
        }

        private void NotifyShapeChanged(int slotIndex, ShapeType newShape)
        {
            ForEachHudObserver(observer => observer.OnShapeChanged(slotIndex, newShape));
        }

        private void NotifyInventoryChanged(IReadOnlyList<string> keycardIds)
        {
            ForEachHudObserver(observer => observer.OnInventoryChanged(keycardIds));
        }

        private void NotifyAtmProximity(string atmId, bool isInRange, string promptMessage)
        {
            ForEachHudObserver(observer => observer.OnAtmProximityChanged(atmId, isInRange, promptMessage));
        }

        private void NotifyHintProvided(string hintMessage)
        {
            ForEachHudObserver(observer => observer.OnHintProvided(hintMessage));
        }

        private void NotifyDoorUnlocked()
        {
            ForEachHudObserver(observer => observer.OnDoorUnlocked());
        }

        private void NotifyGameStateChanged(GameStateType newState)
        {
            ForEachHudObserver(observer => observer.OnGameStateChanged(newState));
        }

        private void NotifyAudio(AudioEventType audioEvent)
        {
            IAudioObserver[] snapshot = _audioObservers.ToArray();
            for (int i = 0; i < snapshot.Length; i++)
            {
                snapshot[i].OnPlayAudio(audioEvent);
            }
        }
    }
}
