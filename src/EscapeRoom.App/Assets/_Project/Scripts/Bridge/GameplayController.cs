using System;
using System.Collections.Generic;
using EscapeRoom.App.Audio;
using EscapeRoom.App.Builder;
using EscapeRoom.App.Input;
using EscapeRoom.App.Pool;
using EscapeRoom.App.UI;
using EscapeRoom.App.Views;
using EscapeRoom.Core.AI;
using EscapeRoom.Core.Devices;
using EscapeRoom.Core.DTOs;
using EscapeRoom.Core.Entities;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;
using EscapeRoom.Core.Rules;
using EscapeRoom.Core.World;
using EscapeRoom.Data;
using EscapeRoom.Data.Exceptions;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EscapeRoom.App.Bridge
{
    /// <summary>
    /// Composition Root mỏng của Scene_Gameplay (Pha 5):
    /// Nối GameSession (Core thuần C#) và EscapeRoom.Data với 7 View 3D, Input, Audio, VFX Pool và HudView.
    /// Không chứa luật chơi, không tự đếm giờ hay tự tính AI/điểm.
    /// </summary>
    public class GameplayController : MonoBehaviour, IHudObserver
    {
        [Header("He thong tren Scene_Gameplay")]
        [SerializeField] private UnityInputAdapter _inputAdapter;
        [SerializeField] private LevelSceneBuilder _levelBuilder;
        [SerializeField] private VfxPool _vfxPool;
        [SerializeField] private AudioManager _audioManager;
        [SerializeField] private HudView _hudView;
        [SerializeField] private Transform _playerCapsuleTransform;

        private JsonLevelLoader _levelLoader;
        private JsonSaveManager _saveManager;
        private HighScoreBoard _highScoreBoard;
        private GameSession _session;

        private IReadOnlyList<string> _availableLevelIds = Array.Empty<string>();
        private LevelDataDto _currentLevelDto;
        private BuiltLevelContainer _sceneContainer;

        private readonly Dictionary<string, AtmView> _atmViews = new Dictionary<string, AtmView>(StringComparer.Ordinal);
        private readonly List<ShapeHolderView> _shapeViews = new List<ShapeHolderView>();
        private readonly Dictionary<string, KeycardView> _keycardViews = new Dictionary<string, KeycardView>(StringComparer.Ordinal);
        private readonly Dictionary<string, LaserView> _laserViews = new Dictionary<string, LaserView>(StringComparer.Ordinal);
        private readonly Dictionary<string, DroneView> _droneViews = new Dictionary<string, DroneView>(StringComparer.Ordinal);
        private DoorView _doorView;

        private Behaviour _playerMoveController;
        private DroneDifficulty _currentDroneDifficulty = DroneDifficulty.Easy;
        private bool _suppressTransitionVfx;

        public GameSession Session => _session;

        private void Awake()
        {
            ResolveSceneReferences();
            InitializeServices();
            SubscribeHudEvents();
        }

        private void Start()
        {
            string pendingSlot = GameLaunchContext.ConsumePendingLoadSlot();
            if (!string.IsNullOrEmpty(pendingSlot))
            {
                LoadFromSaveSlot(pendingSlot);
            }
            else
            {
                StartLevel(GameLaunchContext.SelectedLevelId);
            }
        }

        private void Update()
        {
            if (_session == null || _inputAdapter == null)
            {
                return;
            }

            if (_hudView != null && _hudView.IsListeningForKeyRebind)
            {
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            _session.FixedUpdate(dt);

            if (_session.CurrentStateType == GameStateType.Playing)
            {
                SyncDynamicViews(dt);
            }
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            UnsubscribeHudEvents();

            if (_session != null)
            {
                _session.UnsubscribeHudObserver(this);
                if (_hudView != null)
                {
                    _session.UnsubscribeHudObserver(_hudView);
                }

                if (_audioManager != null)
                {
                    _session.UnsubscribeAudioObserver(_audioManager);
                }
            }
        }

        public void OnTimerChanged(float remainingSeconds) { }

        public void OnScoreChanged(int newScore) { }

        public void OnShapeChanged(int slotIndex, ShapeType newShape)
        {
            if (slotIndex >= 0 && slotIndex < _shapeViews.Count && _shapeViews[slotIndex] != null)
            {
                _shapeViews[slotIndex].SetShape(newShape);
            }

            if (_suppressTransitionVfx || _vfxPool == null || _session?.CurrentLevel == null)
            {
                return;
            }

            if (!string.IsNullOrEmpty(_session.NearestAtmId))
            {
                AtmDevice atm = _session.CurrentLevel.GetAtmEntityById(_session.NearestAtmId);
                if (atm != null)
                {
                    _vfxPool.SpawnAt(atm.Position.ToUnityVector3() + Vector3.up * 1.1f);
                }
            }
        }

        public void OnInventoryChanged(IReadOnlyList<string> keycardIds) { }

        public void OnAtmProximityChanged(string atmId, bool isInRange, string promptMessage)
        {
            if (!string.IsNullOrEmpty(atmId) && _atmViews.TryGetValue(atmId, out AtmView atmView) && atmView != null)
            {
                atmView.SetPromptVisible(isInRange, promptMessage);
            }
        }

        public void OnHintProvided(string hintMessage) { }

        public void OnDoorUnlocked()
        {
            _doorView?.SetUnlocked(true, immediate: _suppressTransitionVfx);

            if (!_suppressTransitionVfx && _vfxPool != null && _sceneContainer?.DoorInstance != null)
            {
                _vfxPool.SpawnAt(_sceneContainer.DoorInstance.transform.position + new Vector3(0f, 1.5f, 0f));
            }
        }

        public void OnGameStateChanged(GameStateType newState)
        {
            bool isPlaying = newState == GameStateType.Playing;
            ApplyCursorAndMovementState(isPlaying);

            if (_session == null || _hudView == null)
            {
                return;
            }

            if (newState == GameStateType.Victory)
            {
                _hudView.SetVictorySummary(_session.Score, _session.RemainingTime, _session.StepCount);
                if (_vfxPool != null && _sceneContainer?.DoorInstance != null)
                {
                    _vfxPool.SpawnAt(_sceneContainer.DoorInstance.transform.position + new Vector3(0f, 1.6f, 0f));
                }
            }
            else if (newState == GameStateType.GameOver)
            {
                _hudView.SetGameOverSummary("Het thoi gian! Ban chua kip thoat khoi phong.", _session.Score);
            }
        }

        private void StartLevel(string levelId)
        {
            try
            {
                _currentLevelDto = _levelLoader.LoadLevel(levelId);
                BuildRuntimeLevel(_currentLevelDto);

                _suppressTransitionVfx = true;
                try
                {
                    if (!_session.StartLevel(levelId))
                    {
                        ReturnToMainMenu();
                        return;
                    }
                }
                finally
                {
                    _suppressTransitionVfx = false;
                }

                _currentDroneDifficulty = ResolveCurrentDifficulty(_currentLevelDto);
                ApplyCursorAndMovementState(_session.CurrentStateType == GameStateType.Playing);
                SyncAllViewsImmediate();
                UpdateHudHeaderAndStrategies();
            }
            catch (InvalidLevelDataException ex)
            {
                Debug.LogError($"[GameplayController] Loi nap man choi '{levelId}': {ex.Message}");
                ReturnToMainMenu();
            }
        }

        private void BuildRuntimeLevel(LevelDataDto dto)
        {
            ResetCachedViews();
            _sceneContainer = _levelBuilder.BuildLevel(dto, _playerCapsuleTransform);
            CacheAndInitializeViews(dto);
        }

        private void ResetCachedViews()
        {
            _atmViews.Clear();
            _shapeViews.Clear();
            _keycardViews.Clear();
            _laserViews.Clear();
            _droneViews.Clear();
            _doorView = null;
        }

        private void CacheAndInitializeViews(LevelDataDto dto)
        {
            if (_sceneContainer == null)
            {
                return;
            }

            if (_sceneContainer.DoorInstance != null)
            {
                _doorView = _sceneContainer.DoorInstance.GetComponent<DoorView>();
            }

            if (_sceneContainer.ClueBoardInstance != null)
            {
                ClueBoardView clueView = _sceneContainer.ClueBoardInstance.GetComponent<ClueBoardView>();
                clueView?.SetClueText(dto.ClueText);
            }

            foreach (GameObject holderObj in _sceneContainer.ShapeHolderInstances)
            {
                ShapeHolderView view = holderObj != null ? holderObj.GetComponent<ShapeHolderView>() : null;
                if (view != null)
                {
                    _shapeViews.Add(view);
                }
            }

            if (dto.Atms != null)
            {
                foreach (AtmConfigDto atmCfg in dto.Atms)
                {
                    if (atmCfg != null && _sceneContainer.AtmInstances.TryGetValue(atmCfg.Id, out GameObject atmObj) && atmObj != null)
                    {
                        AtmView view = atmObj.GetComponent<AtmView>();
                        if (view != null)
                        {
                            view.Initialize(atmCfg.Id, atmCfg.Color, _levelBuilder.GetMaterialForColor(atmCfg.Color));
                            _atmViews[atmCfg.Id] = view;
                        }
                    }
                }
            }

            foreach (KeyValuePair<string, GameObject> pair in _sceneContainer.KeycardInstances)
            {
                KeycardView view = pair.Value != null ? pair.Value.GetComponent<KeycardView>() : null;
                if (view != null)
                {
                    _keycardViews[pair.Key] = view;
                }
            }

            foreach (KeyValuePair<string, GameObject> pair in _sceneContainer.LaserInstances)
            {
                LaserView view = pair.Value != null ? pair.Value.GetComponent<LaserView>() : null;
                if (view != null)
                {
                    _laserViews[pair.Key] = view;
                }
            }

            foreach (KeyValuePair<string, GameObject> pair in _sceneContainer.DroneInstances)
            {
                DroneView view = pair.Value != null ? pair.Value.GetComponent<DroneView>() : null;
                if (view != null)
                {
                    _droneViews[pair.Key] = view;
                }
            }
        }

        private void SyncAllViewsImmediate()
        {
            RoomLevel room = _session?.CurrentLevel;
            if (room == null)
            {
                return;
            }

            ShapeType[] shapes = room.GetCurrentShapes();
            for (int i = 0; i < shapes.Length && i < _shapeViews.Count; i++)
            {
                _shapeViews[i]?.SetShape(shapes[i]);
            }

            _doorView?.SetUnlocked(room.Door.IsUnlocked, immediate: true);
            SyncDynamicViews(1f);
        }

        private void SyncDynamicViews(float deltaTime)
        {
            RoomLevel room = _session?.CurrentLevel;
            if (room == null)
            {
                return;
            }

            foreach (KeycardItem keycard in room.Keycards)
            {
                if (_keycardViews.TryGetValue(keycard.Id, out KeycardView view) && view != null)
                {
                    view.SetCollected(keycard.IsCollected);
                }
            }

            foreach (LaserTrap laser in room.Lasers)
            {
                if (_laserViews.TryGetValue(laser.Id, out LaserView view) && view != null)
                {
                    view.SetBeamActive(laser.IsBeamActive);
                }
            }

            foreach (SecurityDrone drone in _session.Drones)
            {
                if (_droneViews.TryGetValue(drone.Id, out DroneView view) && view != null)
                {
                    view.SyncState(drone.Position.ToUnityVector3(), drone.CurrentState, deltaTime);
                }
            }
        }

        private void SaveCurrentGame()
        {
            if (_session?.CurrentLevel == null)
            {
                return;
            }

            try
            {
                _session.SaveGame(GameLaunchContext.DefaultSaveSlotName);
                _hudView?.ShowPauseStatus("Da luu tien trinh thanh cong (save_slot_1.json)!");
            }
            catch (SaveCorruptedException ex)
            {
                _hudView?.ShowPauseStatus($"Loi luu game: {ex.Message}");
            }
        }

        private void LoadFromSaveSlot(string slotName)
        {
            try
            {
                if (!_saveManager.Exists(slotName))
                {
                    _hudView?.ShowPauseStatus("Chua co file luu de tai.");
                    if (_session.CurrentLevel == null)
                    {
                        StartLevel("LV01");
                    }

                    return;
                }

                GameSaveDto preview = _saveManager.Load(slotName);
                _currentLevelDto = _levelLoader.LoadLevel(preview.LevelId);
                BuildRuntimeLevel(_currentLevelDto);

                _suppressTransitionVfx = true;
                try
                {
                    if (!_session.LoadGame(slotName))
                    {
                        _hudView?.ShowPauseStatus("Khong the tai file luu.");
                        return;
                    }
                }
                finally
                {
                    _suppressTransitionVfx = false;
                }

                _levelBuilder.TeleportPlayerSafely(
                    _playerCapsuleTransform,
                    _session.CurrentPlayerPosition.ToUnityVector3());

                _currentDroneDifficulty = ResolveCurrentDifficulty(_currentLevelDto);
                ApplyCursorAndMovementState(_session.CurrentStateType == GameStateType.Playing);
                SyncAllViewsImmediate();
                UpdateHudHeaderAndStrategies();
                _hudView?.ShowPauseStatus("Da tai tien trinh thanh cong!");
            }
            catch (Exception ex) when (ex is SaveCorruptedException || ex is InvalidLevelDataException)
            {
                Debug.LogError($"[GameplayController] Loi tai Save '{slotName}': {ex.Message}");
                _hudView?.ShowPauseStatus($"Khong the tai file luu: {ex.Message}");
                if (_session?.CurrentLevel == null)
                {
                    StartLevel("LV01");
                }
            }
        }

        private void SaveHighScoreEntry(string playerName)
        {
            if (_session?.CurrentLevel == null)
            {
                return;
            }

            try
            {
                _highScoreBoard.SaveEntry(new HighScoreEntryDto
                {
                    PlayerName = playerName,
                    LevelId = _session.CurrentLevel.LevelId,
                    Score = _session.Score,
                    CompletedAtUtc = DateTime.UtcNow.ToString("O")
                });
            }
            catch (SaveCorruptedException ex)
            {
                Debug.LogError($"[GameplayController] Loi luu HighScore: {ex.Message}");
            }
        }

        private void LoadNextLevel()
        {
            string currentId = _session?.CurrentLevel != null
                ? _session.CurrentLevel.LevelId
                : (_currentLevelDto != null ? _currentLevelDto.LevelId : string.Empty);

            string nextId = GetNextLevelId(currentId);
            if (!string.IsNullOrEmpty(nextId))
            {
                StartLevel(nextId);
            }
            else
            {
                ReturnToMainMenu();
            }
        }

        private void ReturnToMainMenu()
        {
            _session?.ReturnToMainMenu();
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(GameLaunchContext.MainMenuSceneName);
        }

        private void HandleResumeClicked() => _session?.Resume();

        private void HandleLoadDefaultSlot() => LoadFromSaveSlot(GameLaunchContext.DefaultSaveSlotName);

        private void HandleRestartCurrentLevel()
        {
            string levelId = _session?.CurrentLevel != null
                ? _session.CurrentLevel.LevelId
                : (_currentLevelDto != null ? _currentLevelDto.LevelId : GameLaunchContext.SelectedLevelId);
            StartLevel(levelId);
        }

        private void HandleToggleDroneAiClicked()
        {
            if (_session == null)
            {
                return;
            }

            _currentDroneDifficulty = _currentDroneDifficulty == DroneDifficulty.Easy
                ? DroneDifficulty.Hard
                : DroneDifficulty.Easy;

            IDroneAIStrategy strategy = SecurityDrone.CreateStrategy(_currentDroneDifficulty);
            _session.SetAllDronesStrategy(strategy);
            _hudView?.SetStrategyLabels(_currentDroneDifficulty.ToString(), _session.ScoringStrategyName);
            _hudView?.ShowPauseStatus($"Drone AI -> {_currentDroneDifficulty}");
        }

        private void HandleToggleScoringClicked()
        {
            if (_session == null)
            {
                return;
            }

            bool isStandard = string.Equals(
                _session.ScoringStrategyName,
                nameof(StandardScoringStrategy),
                StringComparison.Ordinal);

            IScoringStrategy next = isStandard
                ? (IScoringStrategy)new TimeBonusScoringStrategy()
                : new StandardScoringStrategy();

            _session.SetScoringStrategy(next);
            _hudView?.SetStrategyLabels(_currentDroneDifficulty.ToString(), _session.ScoringStrategyName);
            _hudView?.ShowPauseStatus($"Scoring -> {_session.ScoringStrategyName}");
        }

        private void UpdateHudHeaderAndStrategies()
        {
            if (_session?.CurrentLevel == null || _hudView == null)
            {
                return;
            }

            bool hasNext = !string.IsNullOrEmpty(GetNextLevelId(_session.CurrentLevel.LevelId));
            _hudView.SetLevelHeader(_session.CurrentLevel.LevelId, _session.CurrentLevel.LevelName, hasNext);
            _hudView.SetStrategyLabels(_currentDroneDifficulty.ToString(), _session.ScoringStrategyName);
        }

        private void ApplyCursorAndMovementState(bool isPlaying)
        {
            Time.timeScale = isPlaying ? 1f : 0f;
            Cursor.lockState = isPlaying ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !isPlaying;

            if (_playerMoveController != null)
            {
                _playerMoveController.enabled = isPlaying;
            }
        }

        private DroneDifficulty ResolveCurrentDifficulty(LevelDataDto dto)
        {
            if (_session != null && _session.Drones.Count > 0)
            {
                return _session.Drones[0].Difficulty;
            }

            if (dto?.Drones != null)
            {
                foreach (DroneConfigDto drone in dto.Drones)
                {
                    if (drone != null && drone.Difficulty == DroneDifficulty.Hard)
                    {
                        return DroneDifficulty.Hard;
                    }
                }
            }

            return DroneDifficulty.Easy;
        }

        private string GetNextLevelId(string currentLevelId)
        {
            for (int i = 0; i < _availableLevelIds.Count - 1; i++)
            {
                if (string.Equals(_availableLevelIds[i], currentLevelId, StringComparison.OrdinalIgnoreCase))
                {
                    return _availableLevelIds[i + 1];
                }
            }

            return string.Empty;
        }

        private void ResolveSceneReferences()
        {
            if (_inputAdapter == null)
            {
                _inputAdapter = GetComponent<UnityInputAdapter>() ?? FindFirstObjectByType<UnityInputAdapter>();
            }

            if (_levelBuilder == null)
            {
                _levelBuilder = GetComponent<LevelSceneBuilder>() ?? FindFirstObjectByType<LevelSceneBuilder>();
            }

            if (_vfxPool == null)
            {
                _vfxPool = GetComponent<VfxPool>() ?? FindFirstObjectByType<VfxPool>();
            }

            if (_audioManager == null)
            {
                _audioManager = GetComponent<AudioManager>() ?? FindFirstObjectByType<AudioManager>();
            }

            if (_hudView == null)
            {
                _hudView = GetComponent<HudView>() ?? FindFirstObjectByType<HudView>();
            }

            if (_playerCapsuleTransform == null)
            {
                GameObject capsuleObj = GameObject.Find("PlayerCapsule");
                if (capsuleObj != null)
                {
                    _playerCapsuleTransform = capsuleObj.transform;
                }
            }

            if (_playerCapsuleTransform != null)
            {
                _inputAdapter?.SetPlayerTransform(_playerCapsuleTransform);
                _playerMoveController = _playerCapsuleTransform.GetComponent("FirstPersonController") as Behaviour;
            }
        }

        private void InitializeServices()
        {
            _levelLoader = new JsonLevelLoader(GameLaunchContext.LevelsDirectory, GameLaunchContext.ConfigFilePath);
            _saveManager = new JsonSaveManager(GameLaunchContext.SavesDirectory);
            _highScoreBoard = new HighScoreBoard(GameLaunchContext.HighScoreFilePath);
            _availableLevelIds = _levelLoader.GetAvailableLevelIds();

            // Truyền highScoreStorage = null để chỉ ghi HighScore khi người chơi nhập tên tại VictoryOverlay.
            _session = new GameSession(_inputAdapter, _levelLoader, _saveManager, highScoreStorage: null);
            _session.SubscribeHudObserver(this);

            if (_hudView != null)
            {
                _session.SubscribeHudObserver(_hudView);
            }

            if (_audioManager != null)
            {
                _session.SubscribeAudioObserver(_audioManager);
            }

            _hudView?.BindServices(_audioManager, _inputAdapter);
        }

        private void SubscribeHudEvents()
        {
            if (_hudView == null)
            {
                return;
            }

            _hudView.OnResumeClicked += HandleResumeClicked;
            _hudView.OnSaveClicked += SaveCurrentGame;
            _hudView.OnLoadClicked += HandleLoadDefaultSlot;
            _hudView.OnRestartClicked += HandleRestartCurrentLevel;
            _hudView.OnNextLevelClicked += LoadNextLevel;
            _hudView.OnMainMenuClicked += ReturnToMainMenu;
            _hudView.OnSaveHighScoreClicked += SaveHighScoreEntry;
            _hudView.OnToggleDroneAiClicked += HandleToggleDroneAiClicked;
            _hudView.OnToggleScoringClicked += HandleToggleScoringClicked;
        }

        private void UnsubscribeHudEvents()
        {
            if (_hudView == null)
            {
                return;
            }

            _hudView.OnResumeClicked -= HandleResumeClicked;
            _hudView.OnSaveClicked -= SaveCurrentGame;
            _hudView.OnLoadClicked -= HandleLoadDefaultSlot;
            _hudView.OnRestartClicked -= HandleRestartCurrentLevel;
            _hudView.OnNextLevelClicked -= LoadNextLevel;
            _hudView.OnMainMenuClicked -= ReturnToMainMenu;
            _hudView.OnSaveHighScoreClicked -= SaveHighScoreEntry;
            _hudView.OnToggleDroneAiClicked -= HandleToggleDroneAiClicked;
            _hudView.OnToggleScoringClicked -= HandleToggleScoringClicked;
        }
    }
}
