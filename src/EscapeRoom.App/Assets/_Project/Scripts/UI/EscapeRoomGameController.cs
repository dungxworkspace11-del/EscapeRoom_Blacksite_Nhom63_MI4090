using System;
using System.Collections.Generic;
using System.IO;
using EscapeRoom.App.Audio;
using EscapeRoom.App.Bridge;
using EscapeRoom.App.Builder;
using EscapeRoom.App.Input;
using EscapeRoom.App.Pool;
using EscapeRoom.App.Views;
using EscapeRoom.Core.AI;
using EscapeRoom.Core.Devices;
using EscapeRoom.Core.DTOs;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;
using EscapeRoom.Core.Rules;
using EscapeRoom.Core.World;
using EscapeRoom.Data;
using StarterAssets;
using UnityEngine;

namespace EscapeRoom.App.UI
{
    /// <summary>
    /// Lớp điều phối mỏng phía Unity: kết nối GameSession (Core) & EscapeRoom.Data
    /// với LevelSceneBuilder, UnityInputAdapter, AudioManager, VfxPool, Views và HUD.
    /// Không chứa luật chơi hay tính toán nghiệp vụ.
    /// </summary>
    public class EscapeRoomGameController : MonoBehaviour, IHudObserver
    {
        private const string DefaultSaveSlot = "save_slot_1";

        [Header("Scene References")]
        [SerializeField] private LevelSceneBuilder _sceneBuilder;
        [SerializeField] private UnityInputAdapter _inputAdapter;
        [SerializeField] private AudioManager _audioManager;
        [SerializeField] private VfxPool _vfxPool;
        [SerializeField] private Transform _playerCapsuleTransform;
        [SerializeField] private EscapeRoomHudPresenter _hudPresenter;

        private JsonLevelLoader _levelRepository;
        private JsonSaveManager _saveManager;
        private HighScoreBoard _highScoreBoard;
        private GameSession _session;
        private BuiltLevelContainer _builtLevel;
        private StarterAssetsInputs _starterInputs;
        private MonoBehaviour _firstPersonController;

        private readonly Dictionary<string, AtmView> _atmViews = new Dictionary<string, AtmView>(StringComparer.Ordinal);
        private readonly Dictionary<string, DroneView> _droneViews = new Dictionary<string, DroneView>(StringComparer.Ordinal);
        private readonly Dictionary<string, KeycardView> _keycardViews = new Dictionary<string, KeycardView>(StringComparer.Ordinal);
        private readonly Dictionary<string, LaserView> _laserViews = new Dictionary<string, LaserView>(StringComparer.Ordinal);
        private readonly List<ShapeHolderView> _shapeHolderViews = new List<ShapeHolderView>();
        private DoorView _doorView;
        private ClueBoardView _clueBoardView;

        private IReadOnlyList<string> _availableLevelIds = Array.Empty<string>();
        private string _currentLevelId = "LV01";
        private DroneDifficulty _overrideDifficulty = DroneDifficulty.Easy;

        public GameSession Session => _session;
        public IReadOnlyList<string> AvailableLevelIds => _availableLevelIds;
        public string CurrentLevelId => _currentLevelId;
        public DroneDifficulty CurrentDroneDifficulty => _overrideDifficulty;
        public bool HasSavedGame => _saveManager != null && _saveManager.Exists(DefaultSaveSlot);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureMountedInGameplayScene()
        {
            if (FindFirstObjectByType<EscapeRoomGameController>() != null)
            {
                return;
            }

            LevelSceneBuilder builder = FindFirstObjectByType<LevelSceneBuilder>();
            if (builder == null)
            {
                return;
            }

            builder.gameObject.AddComponent<EscapeRoomGameController>();
        }

        private void Awake()
        {
            ResolveSceneDependencies();
            InitializeServices();
            InitializeHud();
            ApplyCursorAndMovementState(GameStateType.MainMenu);
        }

        private void Update()
        {
            if (_session == null)
            {
                return;
            }

            _session.FixedUpdate(Time.deltaTime);

            if (_session.CurrentStateType == GameStateType.Playing)
            {
                SyncDynamicViews(Time.deltaTime);
            }
        }

        private void OnDestroy()
        {
            if (_session == null)
            {
                return;
            }

            _session.UnsubscribeHudObserver(this);
            if (_hudPresenter != null)
            {
                _session.UnsubscribeHudObserver(_hudPresenter);
            }

            if (_audioManager != null)
            {
                _session.UnsubscribeAudioObserver(_audioManager);
            }
        }

        public void StartLevelById(string levelId)
        {
            if (_session == null || string.IsNullOrWhiteSpace(levelId))
            {
                return;
            }

            _currentLevelId = levelId;
            LevelDataDto levelData = _levelRepository.LoadLevel(levelId);
            _overrideDifficulty = ResolveDefaultDifficulty(levelData);
            _hudPresenter?.ResetLevelHud();
            BuildSceneForLevel(levelData);

            _session.StartLevel(levelId);
            SyncAllStaticAndInitialViews(levelData);
        }

        public void RestartCurrentLevel()
        {
            StartLevelById(_currentLevelId);
        }

        public void StartNextLevel()
        {
            if (_availableLevelIds == null || _availableLevelIds.Count == 0)
            {
                RestartCurrentLevel();
                return;
            }

            int idx = -1;
            for (int i = 0; i < _availableLevelIds.Count; i++)
            {
                if (string.Equals(_availableLevelIds[i], _currentLevelId, StringComparison.Ordinal))
                {
                    idx = i;
                    break;
                }
            }

            int nextIdx = idx >= 0 && idx + 1 < _availableLevelIds.Count ? idx + 1 : 0;
            StartLevelById(_availableLevelIds[nextIdx]);
        }

        public void ResumeGame()
        {
            _session?.Resume();
        }

        public void ReturnToMainMenu()
        {
            _session?.ReturnToMainMenu();
            _sceneBuilder?.ClearCurrentLevel();
            ClearCachedViews();
        }

        public void SaveCurrentGame()
        {
            if (_session == null || _session.CurrentLevel == null)
            {
                return;
            }

            _session.SaveGame(DefaultSaveSlot);
            _hudPresenter?.ShowStatusBanner("Da luu tien trinh!");
        }

        public void LoadSavedGame()
        {
            if (_session == null || !HasSavedGame)
            {
                _hudPresenter?.ShowStatusBanner("Chua co du lieu luu.");
                return;
            }

            GameSaveDto preview = _saveManager.Load(DefaultSaveSlot);
            _currentLevelId = preview.LevelId;
            LevelDataDto levelData = _levelRepository.LoadLevel(preview.LevelId);
            _overrideDifficulty = ResolveDefaultDifficulty(levelData);
            _hudPresenter?.ResetLevelHud();
            BuildSceneForLevel(levelData);

            if (_session.LoadGame(DefaultSaveSlot))
            {
                _sceneBuilder.TeleportPlayerSafely(
                    _playerCapsuleTransform,
                    _session.CurrentPlayerPosition.ToUnityVector3());
                SyncAllStaticAndInitialViews(levelData);
                _hudPresenter?.ShowStatusBanner("Da tai tien trinh!");
            }
        }

        public void ToggleDroneStrategyDifficulty()
        {
            if (_session == null)
            {
                return;
            }

            _overrideDifficulty = _overrideDifficulty == DroneDifficulty.Easy
                ? DroneDifficulty.Hard
                : DroneDifficulty.Easy;

            IDroneAIStrategy strategy = SecurityDrone.CreateStrategy(_overrideDifficulty);
            _session.SetAllDronesStrategy(strategy);
            _hudPresenter?.ShowStatusBanner($"Drone AI: {_overrideDifficulty}");
        }

        public void ToggleScoringStrategy()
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
            _hudPresenter?.ShowStatusBanner($"Scoring: {next.StrategyName}");
        }

        public void AdjustBgmVolume(float delta)
        {
            if (_audioManager == null)
            {
                return;
            }

            _audioManager.SetBgmVolume(_audioManager.BgmVolume + delta);
        }

        public void AdjustSfxVolume(float delta)
        {
            if (_audioManager == null)
            {
                return;
            }

            _audioManager.SetSfxVolume(_audioManager.SfxVolume + delta);
        }

        public void ToggleInteractKeyBinding()
        {
            if (_inputAdapter == null)
            {
                return;
            }

            string current = _inputAdapter.GetBoundKeyName(InputActionType.Interact);
            string next = string.Equals(current, "E", StringComparison.OrdinalIgnoreCase) ? "F" : "E";
            _inputAdapter.RebindKey(InputActionType.Interact, next);
            _hudPresenter?.RefreshSettingsDisplay();
        }

        public void ToggleHintKeyBinding()
        {
            if (_inputAdapter == null)
            {
                return;
            }

            string current = _inputAdapter.GetBoundKeyName(InputActionType.Hint);
            string next = string.Equals(current, "H", StringComparison.OrdinalIgnoreCase) ? "G" : "H";
            _inputAdapter.RebindKey(InputActionType.Hint, next);
            _hudPresenter?.RefreshSettingsDisplay();
        }

        public IReadOnlyList<HighScoreEntryDto> GetHighScores()
        {
            return _highScoreBoard != null
                ? _highScoreBoard.LoadAll()
                : Array.Empty<HighScoreEntryDto>();
        }

        public void OnTimerChanged(float remainingSeconds) { }
        public void OnScoreChanged(int newScore) { }

        public void OnShapeChanged(int slotIndex, ShapeType newShape)
        {
            if (slotIndex >= 0 && slotIndex < _shapeHolderViews.Count && _shapeHolderViews[slotIndex] != null)
            {
                _shapeHolderViews[slotIndex].SetShape(newShape);
            }

            if (_vfxPool != null && _session?.CurrentLevel != null && !string.IsNullOrEmpty(_session.NearestAtmId))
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
            if (_doorView != null)
            {
                _doorView.SetUnlocked(true);
            }

            if (_vfxPool != null && _builtLevel?.DoorInstance != null)
            {
                _vfxPool.SpawnAt(_builtLevel.DoorInstance.transform.position + Vector3.up * 1.2f);
            }
        }

        public void OnGameStateChanged(GameStateType newState)
        {
            ApplyCursorAndMovementState(newState);
        }

        private void ResolveSceneDependencies()
        {
            if (_sceneBuilder == null)
            {
                _sceneBuilder = FindFirstObjectByType<LevelSceneBuilder>();
            }

            if (_inputAdapter == null)
            {
                _inputAdapter = FindFirstObjectByType<UnityInputAdapter>();
            }

            if (_audioManager == null)
            {
                _audioManager = FindFirstObjectByType<AudioManager>();
            }

            if (_vfxPool == null)
            {
                _vfxPool = FindFirstObjectByType<VfxPool>();
            }

            if (_playerCapsuleTransform == null)
            {
                GameObject playerCapsule = GameObject.Find("PlayerCapsule");
                if (playerCapsule != null)
                {
                    _playerCapsuleTransform = playerCapsule.transform;
                }
            }

            if (_playerCapsuleTransform != null)
            {
                _inputAdapter?.SetPlayerTransform(_playerCapsuleTransform);
                _starterInputs = _playerCapsuleTransform.GetComponent<StarterAssetsInputs>();
                _firstPersonController = _playerCapsuleTransform.GetComponent<FirstPersonController>();
            }
        }

        private void InitializeServices()
        {
            string levelsDir = Path.Combine(Application.streamingAssetsPath, "Levels");
            string configPath = Path.Combine(Application.streamingAssetsPath, "Config", "config.json");
            string savesDir = Path.Combine(Application.persistentDataPath, "Saves");
            string highScorePath = Path.Combine(Application.persistentDataPath, "highscore.json");

            _levelRepository = new JsonLevelLoader(levelsDir, configPath);
            _saveManager = new JsonSaveManager(savesDir);
            _highScoreBoard = new HighScoreBoard(highScorePath);
            _availableLevelIds = _levelRepository.GetAvailableLevelIds();
            if (_availableLevelIds.Count > 0)
            {
                _currentLevelId = _availableLevelIds[0];
            }

            _session = new GameSession(
                _inputAdapter,
                _levelRepository,
                _saveManager,
                _highScoreBoard);

            _session.SubscribeHudObserver(this);
            if (_audioManager != null)
            {
                _session.SubscribeAudioObserver(_audioManager);
            }
        }

        private void InitializeHud()
        {
            if (_hudPresenter == null)
            {
                _hudPresenter = GetComponent<EscapeRoomHudPresenter>();
            }

            if (_hudPresenter == null)
            {
                _hudPresenter = gameObject.AddComponent<EscapeRoomHudPresenter>();
            }

            _hudPresenter.Bind(this, _inputAdapter, _audioManager);
            _session.SubscribeHudObserver(_hudPresenter);
        }

        private void BuildSceneForLevel(LevelDataDto levelData)
        {
            ClearCachedViews();
            _builtLevel = _sceneBuilder.BuildLevel(levelData, _playerCapsuleTransform);
            CacheSceneViews(levelData);
        }

        private void CacheSceneViews(LevelDataDto levelData)
        {
            if (_builtLevel == null)
            {
                return;
            }

            if (_builtLevel.DoorInstance != null)
            {
                _doorView = _builtLevel.DoorInstance.GetComponent<DoorView>();
            }

            if (_builtLevel.ClueBoardInstance != null)
            {
                _clueBoardView = _builtLevel.ClueBoardInstance.GetComponent<ClueBoardView>();
                _clueBoardView?.SetClueText(levelData.ClueText);
            }

            foreach (GameObject holderObj in _builtLevel.ShapeHolderInstances)
            {
                _shapeHolderViews.Add(holderObj != null ? holderObj.GetComponent<ShapeHolderView>() : null);
            }

            foreach (KeyValuePair<string, GameObject> pair in _builtLevel.AtmInstances)
            {
                AtmView view = pair.Value != null ? pair.Value.GetComponent<AtmView>() : null;
                if (view != null)
                {
                    AtmConfigDto cfg = FindAtmConfig(levelData, pair.Key);
                    AtmColor color = cfg != null ? cfg.Color : AtmColor.Green;
                    view.Initialize(pair.Key, color, _sceneBuilder.GetMaterialForColor(color));
                    _atmViews[pair.Key] = view;
                }
            }

            foreach (KeyValuePair<string, GameObject> pair in _builtLevel.KeycardInstances)
            {
                KeycardView view = pair.Value != null ? pair.Value.GetComponent<KeycardView>() : null;
                if (view != null)
                {
                    _keycardViews[pair.Key] = view;
                }
            }

            foreach (KeyValuePair<string, GameObject> pair in _builtLevel.LaserInstances)
            {
                LaserView view = pair.Value != null ? pair.Value.GetComponent<LaserView>() : null;
                if (view != null)
                {
                    _laserViews[pair.Key] = view;
                }
            }

            foreach (KeyValuePair<string, GameObject> pair in _builtLevel.DroneInstances)
            {
                DroneView view = pair.Value != null ? pair.Value.GetComponent<DroneView>() : null;
                if (view != null)
                {
                    _droneViews[pair.Key] = view;
                }
            }
        }

        private void SyncAllStaticAndInitialViews(LevelDataDto levelData)
        {
            RoomLevel room = _session.CurrentLevel;
            if (room == null)
            {
                return;
            }

            ShapeType[] shapes = room.GetCurrentShapes();
            for (int i = 0; i < shapes.Length && i < _shapeHolderViews.Count; i++)
            {
                _shapeHolderViews[i]?.SetShape(shapes[i]);
            }

            _doorView?.SetUnlocked(room.Door.IsUnlocked, immediate: true);
            _clueBoardView?.SetClueText(levelData.ClueText);
            SyncDynamicViews(0f);
        }

        private void SyncDynamicViews(float deltaTime)
        {
            RoomLevel room = _session.CurrentLevel;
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

        private void ClearCachedViews()
        {
            _atmViews.Clear();
            _droneViews.Clear();
            _keycardViews.Clear();
            _laserViews.Clear();
            _shapeHolderViews.Clear();
            _doorView = null;
            _clueBoardView = null;
        }

        private void ApplyCursorAndMovementState(GameStateType state)
        {
            bool isPlaying = state == GameStateType.Playing;

            if (_firstPersonController != null)
            {
                _firstPersonController.enabled = isPlaying;
            }

            if (_starterInputs != null)
            {
                _starterInputs.cursorLocked = isPlaying;
                _starterInputs.cursorInputForLook = isPlaying;
                if (!isPlaying)
                {
                    _starterInputs.move = Vector2.zero;
                    _starterInputs.look = Vector2.zero;
                    _starterInputs.jump = false;
                    _starterInputs.sprint = false;
                }
            }

            Cursor.lockState = isPlaying ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !isPlaying;
        }

        private static DroneDifficulty ResolveDefaultDifficulty(LevelDataDto levelData)
        {
            if (levelData?.Drones != null)
            {
                foreach (DroneConfigDto drone in levelData.Drones)
                {
                    if (drone != null && drone.Difficulty == DroneDifficulty.Hard)
                    {
                        return DroneDifficulty.Hard;
                    }
                }
            }

            return DroneDifficulty.Easy;
        }

        private static AtmConfigDto FindAtmConfig(LevelDataDto levelData, string atmId)
        {
            if (levelData.Atms == null)
            {
                return null;
            }

            foreach (AtmConfigDto atm in levelData.Atms)
            {
                if (string.Equals(atm.Id, atmId, StringComparison.Ordinal))
                {
                    return atm;
                }
            }

            return null;
        }
    }
}
