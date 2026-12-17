using System;
using System.Collections.Generic;
using EscapeRoom.App.Audio;
using EscapeRoom.App.Builder;
using EscapeRoom.App.Input;
using EscapeRoom.App.Pool;
using EscapeRoom.App.UI;
using EscapeRoom.App.Views;
using EscapeRoom.Core.Collision;
using EscapeRoom.Core.Devices;
using EscapeRoom.Core.DTOs;
using EscapeRoom.Core.Entities;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;
using EscapeRoom.Core.Solver;
using EscapeRoom.Core.World;
using EscapeRoom.Data;
using EscapeRoom.Data.Exceptions;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EscapeRoom.App.Bridge
{
    /// <summary>
    /// Lớp Composition Root của Scene_Gameplay: vận hành bản đồ 10 phòng liên thông World_10Rooms_Map.
    /// Giải xong Phòng N -> cửa trượt mở -> đi thẳng sang Phòng N+1 không bị teleport; giữ nguyên Chọn màn & Save/Load.
    /// Lưu ý Pha 5: phần đếm giờ/Drone tuần tra tạm thời tại đây sẽ ủy quyền cho GameSession & SecurityDrone của TV1.
    /// </summary>
    public class GameplayController : MonoBehaviour
    {
        private const float PreviousDoorCloseClearance = 1.8f;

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
        private PuzzleDeviceFactory _deviceFactory;
        private CollisionDetector _collisionDetector;
        private PuzzleHintSolver _hintSolver;

        private GameConfigDto _gameConfig;
        private readonly List<string> _availableLevelIds = new List<string>();
        private readonly Dictionary<string, LevelDataDto> _levelDtos = new Dictionary<string, LevelDataDto>(StringComparer.OrdinalIgnoreCase);

        private LevelDataDto _currentLevelDto;
        private RoomLevel _roomLevel;
        private BuiltLevelContainer _sceneContainer;

        private readonly Dictionary<string, AtmView> _atmViews = new Dictionary<string, AtmView>();
        private readonly List<ShapeHolderView> _shapeViews = new List<ShapeHolderView>();
        private readonly Dictionary<string, KeycardView> _keycardViews = new Dictionary<string, KeycardView>();
        private readonly Dictionary<string, LaserView> _laserViews = new Dictionary<string, LaserView>();
        private readonly Dictionary<string, DroneView> _droneViews = new Dictionary<string, DroneView>();
        private DoorView _doorView;

        private readonly List<DroneSaveStateDto> _droneRuntimeStates = new List<DroneSaveStateDto>();
        private Behaviour _playerMoveController;

        private string _pendingCleanupRoomId = string.Empty;
        private DoorView _pendingDoorToClose;
        private Vec3 _pendingDoorPosition;

        private GameStateType _currentState = GameStateType.Playing;
        private float _remainingTime;
        private int _score;
        private int _stepCount;
        private int _initialOptimalSteps;
        private bool _wasDoorUnlocked;
        private string _activeAtmId = string.Empty;
        private Vec3 _previousPlayerPos;
        private float _laserHitCooldown;
        private float _droneHitCooldown;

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
                StartLevelFromScratch(GameLaunchContext.SelectedLevelId);
            }
        }

        private void Update()
        {
            if (_roomLevel == null || _inputAdapter == null)
            {
                return;
            }

            if (_hudView != null && _hudView.IsListeningForKeyRebind)
            {
                return;
            }

            if (_inputAdapter.IsActionPressed(InputActionType.Pause))
            {
                if (_currentState == GameStateType.Playing)
                {
                    SetGameState(GameStateType.Paused);
                }
                else if (_currentState == GameStateType.Paused)
                {
                    SetGameState(GameStateType.Playing);
                }

                return;
            }

            if (_currentState != GameStateType.Playing)
            {
                return;
            }

            if (_inputAdapter.IsActionPressed(InputActionType.Interact) && !string.IsNullOrEmpty(_activeAtmId))
            {
                HandleAtmInteraction(_activeAtmId);
            }

            if (_inputAdapter.IsActionPressed(InputActionType.Hint))
            {
                HandleHintRequest();
            }
        }

        private void FixedUpdate()
        {
            if (_currentState != GameStateType.Playing || _roomLevel == null)
            {
                return;
            }

            float dt = Time.fixedDeltaTime;
            UpdateTimer(dt);
            if (_currentState != GameStateType.Playing)
            {
                return;
            }

            _laserHitCooldown = Mathf.Max(0f, _laserHitCooldown - dt);
            _droneHitCooldown = Mathf.Max(0f, _droneHitCooldown - dt);

            _roomLevel.UpdateEntities(dt);
            SyncLaserViews();

            Vec3 currentPlayerPos = _inputAdapter.GetPlayerPosition();
            CheckClosePreviousDoorBehindPlayer(currentPlayerPos);
            ProcessCollisions(currentPlayerPos);
            UpdatePlaceholderDrones(currentPlayerPos, dt);
            _previousPlayerPos = currentPlayerPos;
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            UnsubscribeHudEvents();
        }

        /// <summary>
        /// Khởi động mới từ một phòng bất kỳ (Main Menu, Chọn màn, hoặc Chơi lại): reset 10 cửa và dịch chuyển về PlayerSpawn.
        /// </summary>
        private void StartLevelFromScratch(string levelId)
        {
            if (!_levelDtos.TryGetValue(levelId, out LevelDataDto dto))
            {
                Debug.LogError($"[GameplayController] Không tìm thấy dữ liệu cho màn '{levelId}'.");
                ReturnToMainMenu();
                return;
            }

            ClearPendingPreviousRoom();
            _levelBuilder.ClearAllRoomDevices();
            _levelBuilder.ResetAllDoorsToLocked();

            _score = 0;
            ActivateRoom(dto, teleportToSpawn: true);
            SetGameState(GameStateType.Playing);
        }

        /// <summary>
        /// Kích hoạt logic Core + View cho 1 phòng (có thể teleport khi chọn màn mới hoặc giữ nguyên vị trí khi đi bộ nối tiếp).
        /// </summary>
        private void ActivateRoom(LevelDataDto dto, bool teleportToSpawn)
        {
            HideActiveAtmPrompt();

            _currentLevelDto = dto;
            _roomLevel = new RoomLevel(dto, _deviceFactory);
            _sceneContainer = _levelBuilder.BuildOrGetRoomDevices(dto);
            CacheAndInitializeViews(dto, _sceneContainer);

            _remainingTime = dto.TimeLimitSeconds;
            _stepCount = 0;
            _laserHitCooldown = 0f;
            _droneHitCooldown = 0f;
            _wasDoorUnlocked = _roomLevel.Door.IsUnlocked;

            if (teleportToSpawn)
            {
                Vector3 spawnPos = _roomLevel.PlayerSpawn.ToUnityVector3();
                _levelBuilder.TeleportPlayerSafely(_playerCapsuleTransform, spawnPos);
                _previousPlayerPos = _roomLevel.PlayerSpawn;
            }
            else
            {
                _previousPlayerPos = _inputAdapter.GetPlayerPosition();
            }

            PuzzleHintResult baseline = _hintSolver.SolveForLevel(_roomLevel, ignoreLockedState: true);
            _initialOptimalSteps = baseline.IsSolvable ? baseline.OptimalStepCount : 0;

            InitializeDroneStatesFromDto(dto);
            SyncAllViewsImmediate();
            NotifyInitialHudState();
        }

        /// <summary>
        /// Sinh sẵn thiết bị và hình khởi đầu của Phòng N+1 ngay khi cửa Phòng N mở để người chơi thấy phòng tiếp theo sẵn sàng.
        /// </summary>
        private void PreloadNextRoomVisuals(string currentLevelId)
        {
            string nextId = GetNextLevelId(currentLevelId);
            if (string.IsNullOrEmpty(nextId) || !_levelDtos.TryGetValue(nextId, out LevelDataDto nextDto))
            {
                return;
            }

            BuiltLevelContainer nextContainer = _levelBuilder.BuildOrGetRoomDevices(nextDto);
            InitializeContainerVisualsOnly(nextDto, nextContainer);
        }

        private void CacheAndInitializeViews(LevelDataDto dto, BuiltLevelContainer container)
        {
            _atmViews.Clear();
            _shapeViews.Clear();
            _keycardViews.Clear();
            _laserViews.Clear();
            _droneViews.Clear();

            _doorView = container.DoorInstance != null
                ? container.DoorInstance.GetComponent<DoorView>()
                : _levelBuilder.GetDoorView(dto.LevelId);

            if (container.ClueBoardInstance != null)
            {
                ClueBoardView clueView = container.ClueBoardInstance.GetComponentInChildren<ClueBoardView>(includeInactive: true);
                clueView?.SetClueText(_roomLevel.Clue.Content);
            }

            foreach (GameObject holderObj in container.ShapeHolderInstances)
            {
                ShapeHolderView view = holderObj.GetComponent<ShapeHolderView>();
                if (view != null)
                {
                    _shapeViews.Add(view);
                }
            }

            if (dto.Atms != null)
            {
                foreach (AtmConfigDto atmCfg in dto.Atms)
                {
                    if (container.AtmInstances.TryGetValue(atmCfg.Id, out GameObject atmObj))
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

            foreach (KeyValuePair<string, GameObject> pair in container.KeycardInstances)
            {
                KeycardView view = pair.Value.GetComponent<KeycardView>();
                if (view != null)
                {
                    _keycardViews[pair.Key] = view;
                }
            }

            foreach (KeyValuePair<string, GameObject> pair in container.LaserInstances)
            {
                LaserView view = pair.Value.GetComponent<LaserView>();
                if (view != null)
                {
                    _laserViews[pair.Key] = view;
                }
            }

            foreach (KeyValuePair<string, GameObject> pair in container.DroneInstances)
            {
                DroneView view = pair.Value.GetComponent<DroneView>();
                if (view != null)
                {
                    _droneViews[pair.Key] = view;
                }
            }
        }

        private void InitializeContainerVisualsOnly(LevelDataDto dto, BuiltLevelContainer container)
        {
            if (container.ClueBoardInstance != null)
            {
                ClueBoardView clueView = container.ClueBoardInstance.GetComponentInChildren<ClueBoardView>(includeInactive: true);
                clueView?.SetClueText(dto.ClueText);
            }

            if (dto.Atms == null)
            {
                return;
            }

            foreach (AtmConfigDto atmCfg in dto.Atms)
            {
                if (container.AtmInstances.TryGetValue(atmCfg.Id, out GameObject atmObj))
                {
                    AtmView view = atmObj.GetComponent<AtmView>();
                    view?.Initialize(atmCfg.Id, atmCfg.Color, _levelBuilder.GetMaterialForColor(atmCfg.Color));
                }

                if (atmCfg.TargetSlotIndex >= 0 && atmCfg.TargetSlotIndex < container.ShapeHolderInstances.Count)
                {
                    ShapeHolderView shapeView = container.ShapeHolderInstances[atmCfg.TargetSlotIndex].GetComponent<ShapeHolderView>();
                    shapeView?.SetShape(atmCfg.InitialShape);
                }
            }
        }

        private void UpdateTimer(float dt)
        {
            _remainingTime = Mathf.Max(0f, _remainingTime - dt);
            _hudView.OnTimerChanged(_remainingTime);

            if (_remainingTime <= 0f)
            {
                _audioManager?.OnPlayAudio(AudioEventType.GameOver);
                _hudView.SetGameOverSummary($"Het thoi gian tai {_roomLevel.LevelId}! Ban chua kip thoat khoi phong.", _score);
                SetGameState(GameStateType.GameOver);
            }
        }

        private void ProcessCollisions(Vec3 currentPlayerPos)
        {
            CollisionFrameResult collision = _collisionDetector.EvaluateFrame(_roomLevel, _previousPlayerPos, currentPlayerPos);

            UpdateAtmProximity(collision.ActiveAtmId);

            foreach (string keycardId in collision.TouchedKeycardIds)
            {
                if (_roomLevel.TryCollectKeycard(keycardId))
                {
                    if (_keycardViews.TryGetValue(keycardId, out KeycardView cardView))
                    {
                        cardView.SetCollected(true);
                    }

                    _audioManager?.OnPlayAudio(AudioEventType.KeycardPickup);
                    _hudView.OnInventoryChanged(_roomLevel.Inventory.GetOwnedKeycardIds());
                }
            }

            if (collision.HitLaserIds.Count > 0 && _laserHitCooldown <= 0f)
            {
                _laserHitCooldown = _gameConfig.LaserHitCooldownSeconds;
                ApplyPenalty(_gameConfig.LaserPenaltySeconds, _gameConfig.LaserPenaltyScore, AudioEventType.LaserHit);
            }

            if (collision.EnteredUnlockedDoor)
            {
                HandleDoorPassed();
            }
        }

        private void HandleDoorPassed()
        {
            string nextId = GetNextLevelId(_currentLevelDto.LevelId);
            if (!string.IsNullOrEmpty(nextId) && _levelDtos.TryGetValue(nextId, out LevelDataDto nextDto))
            {
                TransitionToNextRoomSeamless(nextDto);
            }
            else
            {
                HandleFinalVictory();
            }
        }

        /// <summary>
        /// Chuyển mượt sang Phòng N+1 khi người chơi bước qua cửa Phòng N mà không teleport.
        /// Cửa Phòng N vẫn mở cho đến khi người chơi đi qua hẳn vào lòng Phòng N+1 rồi mới đóng lại sau lưng.
        /// </summary>
        private void TransitionToNextRoomSeamless(LevelDataDto nextDto)
        {
            int roomBonus = CalculateCurrentRoomClearBonus();
            _score += roomBonus;

            string completedRoomId = _currentLevelDto.LevelId;
            DoorView completedDoorView = _doorView;
            Vec3 completedDoorPos = _roomLevel.Door.Position;

            if (_vfxPool != null && _sceneContainer.DoorInstance != null)
            {
                _vfxPool.SpawnAt(_sceneContainer.DoorInstance.transform.position + new Vector3(0f, 1.5f, 0f));
            }

            _audioManager?.OnPlayAudio(AudioEventType.Victory);

            // Nếu vẫn còn phòng cũ trước đó chưa đóng cửa, dọn sạch ngay để giữ tối đa 2 phòng sống.
            FinalizePendingPreviousRoom();

            _pendingCleanupRoomId = completedRoomId;
            _pendingDoorToClose = completedDoorView;
            _pendingDoorPosition = completedDoorPos;

            ActivateRoom(nextDto, teleportToSpawn: false);
            _hudView.ShowStatusMessage($"HOAN THANH {completedRoomId}! +{roomBonus} diem -> Dang vao {nextDto.LevelId}: {nextDto.LevelName}");
        }

        private void CheckClosePreviousDoorBehindPlayer(Vec3 currentPlayerPos)
        {
            if (string.IsNullOrEmpty(_pendingCleanupRoomId))
            {
                return;
            }

            float distanceFromPrevDoor = Vec3.DistanceXZ(currentPlayerPos, _pendingDoorPosition);
            GridCoord currentGridCell = _roomLevel.Grid.WorldToGrid(currentPlayerPos);
            bool isInsideNewRoom = _roomLevel.Grid.IsInBounds(currentGridCell);

            if (isInsideNewRoom && distanceFromPrevDoor >= PreviousDoorCloseClearance)
            {
                FinalizePendingPreviousRoom();
            }
        }

        private void FinalizePendingPreviousRoom()
        {
            if (_pendingDoorToClose != null)
            {
                _pendingDoorToClose.SetUnlocked(false, immediate: false);
                _pendingDoorToClose = null;
            }

            if (!string.IsNullOrEmpty(_pendingCleanupRoomId))
            {
                _levelBuilder.ClearRoomDevices(_pendingCleanupRoomId);
                _pendingCleanupRoomId = string.Empty;
            }
        }

        private void ClearPendingPreviousRoom()
        {
            _pendingDoorToClose = null;
            _pendingCleanupRoomId = string.Empty;
        }

        private void UpdateAtmProximity(string newActiveAtmId)
        {
            if (string.Equals(_activeAtmId, newActiveAtmId, StringComparison.Ordinal))
            {
                return;
            }

            HideActiveAtmPrompt();
            _activeAtmId = newActiveAtmId;

            if (!string.IsNullOrEmpty(_activeAtmId) && _atmViews.TryGetValue(_activeAtmId, out AtmView currView))
            {
                string prompt = BuildAtmPromptText(_activeAtmId);
                currView.SetPromptVisible(true, prompt);
                _hudView.OnAtmProximityChanged(_activeAtmId, true, prompt);
            }
        }

        private void HideActiveAtmPrompt()
        {
            if (!string.IsNullOrEmpty(_activeAtmId) && _atmViews.TryGetValue(_activeAtmId, out AtmView prevView))
            {
                prevView.SetPromptVisible(false, string.Empty);
                _hudView.OnAtmProximityChanged(_activeAtmId, false, string.Empty);
            }

            _activeAtmId = string.Empty;
        }

        private void HandleAtmInteraction(string atmId)
        {
            InteractionResult result = _roomLevel.InteractWithAtm(atmId);
            _audioManager?.OnPlayAudio(result.AudioEvent);

            if (result.Success && result.AffectedSlotIndices.Count > 0)
            {
                _stepCount++;
                foreach (int slotIndex in result.AffectedSlotIndices)
                {
                    ShapeType newShape = _roomLevel.ShapeSlots[slotIndex].CurrentShape;
                    if (slotIndex >= 0 && slotIndex < _shapeViews.Count)
                    {
                        _shapeViews[slotIndex].SetShape(newShape);
                    }

                    _hudView.OnShapeChanged(slotIndex, newShape);
                }
            }

            if (_atmViews.TryGetValue(atmId, out AtmView atmView))
            {
                atmView.SetPromptText(BuildAtmPromptText(atmId));
            }

            if (!_wasDoorUnlocked && _roomLevel.Door.IsUnlocked)
            {
                _wasDoorUnlocked = true;
                _doorView?.SetUnlocked(true);
                _audioManager?.OnPlayAudio(AudioEventType.DoorUnlocked);
                _hudView.OnDoorUnlocked();

                // Sinh sẵn thiết bị Phòng N+1 để nhìn qua khung cửa đã thấy phòng tiếp theo chờ sẵn.
                PreloadNextRoomVisuals(_roomLevel.LevelId);

                if (_vfxPool != null && _sceneContainer.DoorInstance != null)
                {
                    Vector3 vfxPos = _sceneContainer.DoorInstance.transform.position + new Vector3(0f, 1.5f, 0f);
                    _vfxPool.SpawnAt(vfxPos);
                }
            }
        }

        private void HandleHintRequest()
        {
            PuzzleHintResult hint = _hintSolver.SolveForLevel(_roomLevel, ignoreLockedState: true);
            _score = Mathf.Max(0, _score - _gameConfig.HintPenaltyScore);
            _hudView.OnScoreChanged(_score);
            _hudView.OnHintProvided(hint.HintMessage);
            _audioManager?.OnPlayAudio(AudioEventType.AtmInteract);
        }

        private void HandleFinalVictory()
        {
            _score += CalculateCurrentRoomClearBonus();
            _hudView.OnScoreChanged(_score);
            _hudView.SetVictorySummary(_score, _remainingTime, _stepCount);
            _audioManager?.OnPlayAudio(AudioEventType.Victory);

            if (_vfxPool != null && _sceneContainer.DoorInstance != null)
            {
                _vfxPool.SpawnAt(_sceneContainer.DoorInstance.transform.position + new Vector3(0f, 1.6f, 0f));
            }

            SetGameState(GameStateType.Victory);
        }

        private int CalculateCurrentRoomClearBonus()
        {
            int timeBonus = Mathf.RoundToInt(_remainingTime) * _gameConfig.TimeBonusPerSecond;
            int stepBonus = (_initialOptimalSteps > 0 && _stepCount <= _initialOptimalSteps)
                ? _gameConfig.OptimalStepBonus
                : 0;
            return _gameConfig.BaseClearScore + timeBonus + stepBonus;
        }

        private void ApplyPenalty(float penaltySeconds, int penaltyScore, AudioEventType audioEvent)
        {
            _remainingTime = Mathf.Max(0f, _remainingTime - penaltySeconds);
            _score = Mathf.Max(0, _score - penaltyScore);
            _hudView.OnTimerChanged(_remainingTime);
            _hudView.OnScoreChanged(_score);
            _audioManager?.OnPlayAudio(audioEvent);

            if (_remainingTime <= 0f)
            {
                _audioManager?.OnPlayAudio(AudioEventType.GameOver);
                _hudView.SetGameOverSummary("Het thoi gian do dinh phat bay / Drone!", _score);
                SetGameState(GameStateType.GameOver);
            }
        }

        // TODO (Pha 5): Thay phần di chuyển Drone tạm thời này bằng SecurityDrone + AStarPathfinder + Strategy của TV1.
        private void UpdatePlaceholderDrones(Vec3 playerPos, float dt)
        {
            if (_currentLevelDto == null || _currentLevelDto.Drones == null)
            {
                return;
            }

            for (int i = 0; i < _currentLevelDto.Drones.Count && i < _droneRuntimeStates.Count; i++)
            {
                DroneConfigDto cfg = _currentLevelDto.Drones[i];
                DroneSaveStateDto state = _droneRuntimeStates[i];
                if (cfg.Waypoints == null || cfg.Waypoints.Count == 0)
                {
                    continue;
                }

                Vec3 currentPos = state.Position.ToVec3();
                Vec3 targetWp = cfg.Waypoints[state.CurrentWaypointIndex % cfg.Waypoints.Count].ToVec3();
                Vec3 delta = targetWp - currentPos;
                float distToWp = delta.Magnitude;

                if (distToWp < 0.25f)
                {
                    state.CurrentWaypointIndex = (state.CurrentWaypointIndex + 1) % cfg.Waypoints.Count;
                }
                else
                {
                    Vec3 nextPos = currentPos + delta.Normalized * (cfg.Speed * dt);
                    state.Position = Vec3Dto.FromVec3(nextPos);
                    currentPos = nextPos;
                }

                float distToPlayer = Vec3.DistanceXZ(currentPos, playerPos);
                state.State = distToPlayer <= cfg.AlertRadius ? DroneStateType.Alert : DroneStateType.Patrol;

                if (distToPlayer <= cfg.CatchRadius && _droneHitCooldown <= 0f)
                {
                    _droneHitCooldown = _gameConfig.DroneHitCooldownSeconds;
                    ApplyPenalty(_gameConfig.DroneCatchPenaltySeconds, _gameConfig.DroneCatchPenaltyScore, AudioEventType.DroneAlert);
                }

                if (_droneViews.TryGetValue(cfg.Id, out DroneView view))
                {
                    view.SyncState(currentPos.ToUnityVector3(), state.State, dt);
                }
            }
        }

        private void SaveCurrentGame()
        {
            if (_roomLevel == null)
            {
                return;
            }

            try
            {
                GameSaveDto dto = new GameSaveDto
                {
                    RemainingTime = _remainingTime,
                    Score = _score,
                    StepCount = _stepCount,
                    PlayerPosition = Vec3Dto.FromVec3(_inputAdapter.GetPlayerPosition()),
                    DroneStates = new List<DroneSaveStateDto>(_droneRuntimeStates)
                };

                _roomLevel.PopulateSaveDto(dto);
                _saveManager.Save(GameLaunchContext.DefaultSaveSlotName, dto);
                _hudView.ShowPauseStatus("Da luu tien trinh thanh cong (save_slot_1.json)!");
            }
            catch (SaveCorruptedException ex)
            {
                _hudView.ShowPauseStatus($"Loi luu game: {ex.Message}");
            }
        }

        private void LoadFromSaveSlot(string slotName)
        {
            try
            {
                GameSaveDto saved = _saveManager.Load(slotName);
                if (!_levelDtos.TryGetValue(saved.LevelId, out LevelDataDto dto))
                {
                    throw new InvalidLevelDataException($"Không tìm thấy màn '{saved.LevelId}' trong danh sách JSON.", saved.LevelId);
                }

                ClearPendingPreviousRoom();
                _levelBuilder.ClearAllRoomDevices();
                _levelBuilder.ResetAllDoorsToLocked();
                HideActiveAtmPrompt();

                _currentLevelDto = dto;
                _roomLevel = new RoomLevel(dto, _deviceFactory);
                _sceneContainer = _levelBuilder.BuildOrGetRoomDevices(dto);
                CacheAndInitializeViews(dto, _sceneContainer);

                _roomLevel.RestoreFromSaveDto(saved);
                _remainingTime = saved.RemainingTime;
                _score = saved.Score;
                _stepCount = saved.StepCount;
                _wasDoorUnlocked = _roomLevel.Door.IsUnlocked;
                _laserHitCooldown = 0f;
                _droneHitCooldown = 0f;

                Vec3 restoredPos = saved.PlayerPosition.ToVec3();
                _levelBuilder.TeleportPlayerSafely(_playerCapsuleTransform, restoredPos.ToUnityVector3());
                _previousPlayerPos = restoredPos;

                PuzzleHintResult baseline = _hintSolver.SolveForLevel(_roomLevel, ignoreLockedState: true);
                _initialOptimalSteps = baseline.IsSolvable ? baseline.OptimalStepCount : 0;

                RestoreDroneStates(saved.DroneStates);
                SyncAllViewsImmediate();

                if (_roomLevel.Door.IsUnlocked)
                {
                    PreloadNextRoomVisuals(_roomLevel.LevelId);
                }

                NotifyInitialHudState();
                SetGameState(GameStateType.Playing);
            }
            catch (Exception ex) when (ex is SaveCorruptedException || ex is InvalidLevelDataException)
            {
                Debug.LogError($"[GameplayController] Lỗi tải Save '{slotName}': {ex.Message}");
                _hudView.ShowPauseStatus($"Khong the tai file luu: {ex.Message}");
                if (_roomLevel == null)
                {
                    StartLevelFromScratch("LV01");
                }
            }
        }

        private void SaveHighScoreEntry(string playerName)
        {
            if (_roomLevel == null)
            {
                return;
            }

            try
            {
                _highScoreBoard.SaveEntry(new HighScoreEntryDto
                {
                    PlayerName = playerName,
                    LevelId = _roomLevel.LevelId,
                    Score = _score
                });
            }
            catch (SaveCorruptedException ex)
            {
                Debug.LogError($"[GameplayController] Lỗi lưu HighScore: {ex.Message}");
            }
        }

        private void LoadNextLevelFromVictory()
        {
            string nextId = GetNextLevelId(_currentLevelDto != null ? _currentLevelDto.LevelId : string.Empty);
            if (!string.IsNullOrEmpty(nextId))
            {
                StartLevelFromScratch(nextId);
            }
            else
            {
                ReturnToMainMenu();
            }
        }

        private void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(GameLaunchContext.MainMenuSceneName);
        }

        private void SetGameState(GameStateType newState)
        {
            _currentState = newState;
            bool isPlaying = newState == GameStateType.Playing;

            Time.timeScale = isPlaying ? 1f : 0f;
            Cursor.lockState = isPlaying ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !isPlaying;

            if (_playerMoveController != null)
            {
                _playerMoveController.enabled = isPlaying;
            }

            _hudView.OnGameStateChanged(newState);
        }

        private void SyncAllViewsImmediate()
        {
            for (int i = 0; i < _roomLevel.ShapeSlots.Count && i < _shapeViews.Count; i++)
            {
                _shapeViews[i].SetShape(_roomLevel.ShapeSlots[i].CurrentShape);
            }

            foreach (KeycardItem keycard in _roomLevel.Keycards)
            {
                if (_keycardViews.TryGetValue(keycard.Id, out KeycardView view))
                {
                    view.SetCollected(keycard.IsCollected);
                }
            }

            _doorView?.SetUnlocked(_roomLevel.Door.IsUnlocked, immediate: true);
            SyncLaserViews();

            foreach (DroneSaveStateDto droneState in _droneRuntimeStates)
            {
                if (_droneViews.TryGetValue(droneState.Id, out DroneView view))
                {
                    view.SyncState(droneState.Position.ToVec3().ToUnityVector3(), droneState.State, 1f);
                }
            }
        }

        private void SyncLaserViews()
        {
            foreach (LaserTrap laser in _roomLevel.Lasers)
            {
                if (_laserViews.TryGetValue(laser.Id, out LaserView view))
                {
                    view.SetBeamActive(laser.IsBeamActive);
                }
            }
        }

        private void NotifyInitialHudState()
        {
            bool hasNext = !string.IsNullOrEmpty(GetNextLevelId(_roomLevel.LevelId));
            _hudView.SetLevelHeader(_roomLevel.LevelId, _roomLevel.LevelName, hasNext);
            _hudView.OnTimerChanged(_remainingTime);
            _hudView.OnScoreChanged(_score);
            _hudView.OnInventoryChanged(_roomLevel.Inventory.GetOwnedKeycardIds());
        }

        private string BuildAtmPromptText(string atmId)
        {
            IAtmDevice atm = _roomLevel.GetAtmById(atmId);
            if (atm == null)
            {
                return string.Empty;
            }

            if (atm.State == AtmStateType.Solved)
            {
                return "Da giai xong!";
            }

            string interactKey = _inputAdapter.GetBoundKeyName(InputActionType.Interact);
            if (atm.IsLocked)
            {
                return _roomLevel.Inventory.HasKeycard(atm.RequiredKeycardId)
                    ? $"[{interactKey}] Mo khoa ({atm.RequiredKeycardId})"
                    : $"BI KHOA!\nCan the {atm.RequiredKeycardId}";
            }

            return $"[{interactKey}] Xoay hinh\nATM {atm.Color}";
        }

        private void InitializeDroneStatesFromDto(LevelDataDto dto)
        {
            _droneRuntimeStates.Clear();
            if (dto.Drones == null)
            {
                return;
            }

            foreach (DroneConfigDto droneCfg in dto.Drones)
            {
                Vec3Dto startPos = droneCfg.Waypoints != null && droneCfg.Waypoints.Count > 0
                    ? new Vec3Dto(droneCfg.Waypoints[0].X, droneCfg.Waypoints[0].Y, droneCfg.Waypoints[0].Z)
                    : new Vec3Dto();

                _droneRuntimeStates.Add(new DroneSaveStateDto
                {
                    Id = droneCfg.Id,
                    Position = startPos,
                    State = DroneStateType.Patrol,
                    CurrentWaypointIndex = 0,
                    StateTimer = 0f
                });
            }
        }

        private void RestoreDroneStates(List<DroneSaveStateDto> savedDrones)
        {
            InitializeDroneStatesFromDto(_currentLevelDto);
            if (savedDrones == null)
            {
                return;
            }

            for (int i = 0; i < _droneRuntimeStates.Count; i++)
            {
                foreach (DroneSaveStateDto saved in savedDrones)
                {
                    if (string.Equals(_droneRuntimeStates[i].Id, saved.Id, StringComparison.Ordinal))
                    {
                        _droneRuntimeStates[i] = saved;
                        break;
                    }
                }
            }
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
            _deviceFactory = new PuzzleDeviceFactory();
            _collisionDetector = new CollisionDetector();
            _hintSolver = new PuzzleHintSolver();

            _gameConfig = _levelLoader.LoadGameConfig();

            _availableLevelIds.Clear();
            _levelDtos.Clear();
            List<LevelDataDto> orderedDtos = new List<LevelDataDto>();

            foreach (string levelId in _levelLoader.GetAvailableLevelIds())
            {
                LevelDataDto dto = _levelLoader.LoadLevel(levelId);
                _availableLevelIds.Add(dto.LevelId);
                _levelDtos[dto.LevelId] = dto;
                orderedDtos.Add(dto);
            }

            _levelBuilder.InitializeWorldMap(orderedDtos);
            _hudView.BindServices(_audioManager, _inputAdapter);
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
            _hudView.OnNextLevelClicked += LoadNextLevelFromVictory;
            _hudView.OnMainMenuClicked += ReturnToMainMenu;
            _hudView.OnSaveHighScoreClicked += SaveHighScoreEntry;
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
            _hudView.OnNextLevelClicked -= LoadNextLevelFromVictory;
            _hudView.OnMainMenuClicked -= ReturnToMainMenu;
            _hudView.OnSaveHighScoreClicked -= SaveHighScoreEntry;
        }

        private void HandleResumeClicked() => SetGameState(GameStateType.Playing);
        private void HandleLoadDefaultSlot() => LoadFromSaveSlot(GameLaunchContext.DefaultSaveSlotName);

        private void HandleRestartCurrentLevel()
        {
            string levelId = _currentLevelDto != null ? _currentLevelDto.LevelId : GameLaunchContext.SelectedLevelId;
            StartLevelFromScratch(levelId);
        }
    }
}