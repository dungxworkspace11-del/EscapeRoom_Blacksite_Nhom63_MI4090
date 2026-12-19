using System;
using System.Collections;
using System.Collections.Generic;
using EscapeRoom.App.Audio;
using EscapeRoom.App.Builder;
using EscapeRoom.App.Input;
using EscapeRoom.App.Interaction;
using EscapeRoom.App.Player;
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
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using InputActionType = EscapeRoom.Core.Enums.InputActionType;

namespace EscapeRoom.App.Bridge
{
    /// <summary>
    /// Composition Root mỏng của Scene_Gameplay:
    /// Nối GameSession (Core thuần C#) với PlayerRigController, Views, Input, 5-Bus Audio, VFX Pool,
    /// HudView, RadioCommsView, ToastView, GameFeelController, FacilityLightingPreset và Airlock Streaming.
    /// </summary>
    public class GameplayController : MonoBehaviour, IHudObserver
    {
        private const string FinalVictoryEpilogue =
            "Lõi tắt. Công thức chết cùng nó, và lần này không còn ai nhớ để viết lại.\n" +
            "Cửa mở ra trời sáng. Một y tá hỏi tên bạn.\n" +
            "Bạn nghĩ một lúc, rồi nhận ra mình được quyền chọn.";

        private const float ClueBoardInteractRange = 2.4f;
        private const float VerticalInteractTolerance = 2.0f;
        private const float LockedDoorBumpRange = 1.65f;
        private const float HintCooldownSeconds = 1.5f;
        private const float AirlockEntryClearanceZ = 1.15f;
        private const float FinalChamberVictoryDepthZ = 1.2f;

        [Header("Core & Scene Systems")]
        [SerializeField] private UnityInputAdapter _inputAdapter;
        [SerializeField] private LevelSceneBuilder _levelBuilder;
        [SerializeField] private VfxPool _vfxPool;
        [SerializeField] private AudioManager _audioManager;
        [SerializeField] private HudView _hudView;
        [SerializeField] private PlayerRigController _playerRig;

        [Header("Blacksite Feedback & Lighting")]
        [SerializeField] private GameplayFeedbackMediator _feedbackMediator;
        [SerializeField] private GameFeelController _gameFeelController;
        [SerializeField] private FacilityLightingPreset _lightingPreset;
        [SerializeField] private RadioCommsView _radioCommsView;
        [SerializeField] private ToastView _toastView;

        private JsonLevelLoader _levelLoader;
        private JsonSaveManager _saveManager;
        private SaveSlotRegistry _slotRegistry;
        private GameSession _session;

        private IReadOnlyList<string> _availableLevelIds = Array.Empty<string>();
        private readonly List<LevelLoreEntry> _unlockedLoreEntries = new List<LevelLoreEntry>();
        private readonly HashSet<string> _matchedAtmIds = new HashSet<string>(StringComparer.Ordinal);
        private LevelDataDto _currentLevelDto;
        private LevelLoreEntry _currentLoreEntry;
        private BuiltLevelContainer _sceneContainer;

        private LevelDataDto _pendingNextLevelDto;
        private BuiltLevelContainer _pendingNextContainer;
        private float _transitionEntryThresholdZ;
        private bool _isAwaitingAirlockWalkthrough;
        private bool _isAwaitingFinalChamberEntry;
        private float _finalChamberThresholdZ;
        private int _lastShapeInteractFrame = -1;
        private float _lastHintAcceptedTime = -99f;
        private readonly HashSet<string> _knownUnlockedAtmIds = new HashSet<string>(StringComparer.Ordinal);

        private readonly Dictionary<string, AtmView> _atmViews = new Dictionary<string, AtmView>(StringComparer.Ordinal);
        private readonly List<ShapeHolderView> _shapeViews = new List<ShapeHolderView>();
        private readonly Dictionary<string, KeycardView> _keycardViews = new Dictionary<string, KeycardView>(StringComparer.Ordinal);
        private readonly Dictionary<string, LaserView> _laserViews = new Dictionary<string, LaserView>(StringComparer.Ordinal);
        private readonly Dictionary<string, DroneView> _droneViews = new Dictionary<string, DroneView>(StringComparer.Ordinal);
        private DoorView _doorView;
        private ClueBoardView _clueBoardView;
        private HackableComputerView _hackableComputerView;
        private WalkieTalkiePickupView _walkieTalkieView;
        private CompanionTargetPingVfx _targetPingVfx;
        private CompanionDirector _companionDirector;

        private DroneDifficulty _currentDroneDifficulty = DroneDifficulty.Easy;
        private bool _isJournalOpen;
        private bool _isInspectModalOpen;
        private bool _isComputerHologramOpen;
        private bool _isTransitioningCameraFocus;
        private bool _isNearClueBoard;
        private bool _isNearHackableComputer;
        private bool _isNearWalkieTalkie;
        private bool _suppressTransitionVfx;
        private bool _awaitingTransitionRelease;
        private float _nextTelemetryUpdateTime;
        private float _smoothedFps = 60f;

        public GameSession Session => _session;

        private Transform PlayerTransform => _playerRig != null ? _playerRig.PlayerRoot : null;

        private void Awake()
        {
            ResolveSceneReferences();
            InitializeServices();
            SubscribeEvents();
        }

        private void Start()
        {
            _unlockedLoreEntries.Clear();

            if (GameLaunchContext.IsTransitionServiceActive)
            {
                return;
            }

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

        public IEnumerator PrepareInitialLevelCoroutine(Action<float> onProgress)
        {
            _awaitingTransitionRelease = true;
            onProgress?.Invoke(0.2f);
            yield return null;

            string pendingSlot = GameLaunchContext.ConsumePendingLoadSlot();
            if (!string.IsNullOrEmpty(pendingSlot))
            {
                LoadFromSaveSlot(pendingSlot, holdStart: true);
            }
            else
            {
                StartLevel(GameLaunchContext.SelectedLevelId, holdStart: true);
            }

            onProgress?.Invoke(0.85f);
            yield return null;
            onProgress?.Invoke(1.0f);
        }

        public void BeginPreparedSession()
        {
            _awaitingTransitionRelease = false;
            bool isPlaying = _session != null && _session.CurrentStateType == GameStateType.Playing;
            ApplyCursorAndMovementState(isPlaying);
            PublishCurrentSectorEntered();
        }

        private void Update()
        {
            if (_awaitingTransitionRelease || _session == null || _inputAdapter == null)
            {
                return;
            }

            if (_hudView != null && _hudView.IsListeningForKeyRebind)
            {
                return;
            }

            if (HandleAdminHotkeysAndPanel())
            {
                return;
            }

            UpdateAdminTelemetry();

            if (_hudView != null && _hudView.IsDeathOrGameOverVisible)
            {
                if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                {
                    HandleRestartCurrentLevel();
                }

                return;
            }

            if (_hudView != null && _hudView.SaveSlotMenuModal != null && _hudView.SaveSlotMenuModal.IsOpen)
            {
                return;
            }

            if (_isTransitioningCameraFocus || _isComputerHologramOpen)
            {
                return;
            }

            if (HandleInspectModalInput())
            {
                return;
            }

            if (HandleJournalToggleInput())
            {
                return;
            }

            if (_isAwaitingAirlockWalkthrough)
            {
                HandleWalkthroughUtilityInputs();
                CheckAirlockWalkthroughTransition();
                return;
            }

            if (_isAwaitingFinalChamberEntry)
            {
                HandleWalkthroughUtilityInputs();
                CheckFinalChamberVictoryEntry();
                return;
            }

            bool canLaserBefore = _session.RuleEngine.CanTriggerLaserPenalty;
            bool canDroneBefore = _session.RuleEngine.CanTriggerDronePenalty;
            float remainingBefore = _session.RemainingTime;
            int scoreBefore = _session.Score;
            int stepsBefore = _session.StepCount;

            if (_session.CurrentStateType == GameStateType.Playing)
            {
                if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame && _radioCommsView != null)
                {
                    _radioCommsView.DismissCurrentDialog();
                }

                string activeLevelId = _currentLevelDto != null ? _currentLevelDto.LevelId : string.Empty;
                bool isCurrentRoomHacked = _hackableComputerView == null || GameLaunchContext.IsLevelHacked(activeLevelId);

                if (_inputAdapter.WasRawHintPressedThisFrame())
                {
                    if (!HasEffectiveRadio())
                    {
                        if (_companionDirector != null)
                        {
                            _companionDirector.OnHintPressedWithoutRadio();
                        }
                    }
                    else if (!isCurrentRoomHacked)
                    {
                        _lastHintAcceptedTime = Time.unscaledTime;
                        if (_companionDirector != null)
                        {
                            _companionDirector.OnHintWithoutHack();
                        }

                        if (_targetPingVfx != null && _hackableComputerView != null)
                        {
                            _targetPingVfx.ShowPing(
                                _hackableComputerView.transform.position,
                                "HACKABLE_COMPUTER",
                                UiElementFactory.PhosphorAmberColor);
                        }
                    }
                }

                bool hintAllowedNow = HasEffectiveRadio() &&
                                      isCurrentRoomHacked &&
                                      (Time.unscaledTime - _lastHintAcceptedTime >= HintCooldownSeconds);
                _inputAdapter.AllowHintAction = hintAllowedNow;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            _session.FixedUpdate(dt);

            if (_session.CurrentStateType == GameStateType.Playing && AdminModeService.IsTimerFrozen)
            {
                _session.RuleEngine.RestoreState(remainingBefore, _session.Score, _session.StepCount);
                if (_hudView != null)
                {
                    _hudView.OnTimerChanged(_session.RemainingTime);
                }
            }

            if (_session.CurrentStateType == GameStateType.Playing)
            {
                EvaluateDeterministicFeedback(canLaserBefore, canDroneBefore, remainingBefore, scoreBefore, stepsBefore);
                CheckNewlyUnlockedKeycardAtms();
                UpdateProximitySecondaryInteractions();
                SyncDynamicViews(dt);
                UpdateUrgencyAudio(true);
                if (_companionDirector != null)
                {
                    _companionDirector.OnTick(dt, _session.RemainingTime, _matchedAtmIds.Count, HasEffectiveRadio());
                }
            }
            else
            {
                UpdateUrgencyAudio(false);
            }
        }

        private void HandleWalkthroughUtilityInputs()
        {
            if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame && _radioCommsView != null)
            {
                _radioCommsView.DismissCurrentDialog();
            }

            if (_inputAdapter != null && _inputAdapter.IsActionPressed(InputActionType.Pause))
            {
                if (_hudView != null)
                {
                    _hudView.OnGameStateChanged(GameStateType.Paused);
                }
                ApplyCursorAndMovementState(false);
            }
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (_audioManager != null)
            {
                _audioManager.UpdateHeartbeat(999f, false);
                _audioManager.SetTensionMode(false);
            }

            UnsubscribeEvents();

            if (_session != null)
            {
                _session.UnsubscribeHudObserver(this);
                if (_hudView != null)
                {
                    _session.UnsubscribeHudObserver(_hudView);
                }

                if (_feedbackMediator != null)
                {
                    _session.UnsubscribeHudObserver(_feedbackMediator);
                    _session.UnsubscribeAudioObserver(_feedbackMediator);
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

            UpdateObjectiveTracker();

            if (_suppressTransitionVfx || _session == null || _session.CurrentLevel == null)
            {
                return;
            }

            RoomLevel room = _session.CurrentLevel;
            if (_levelBuilder != null)
            {
                _levelBuilder.RefreshLockMatchVisuals(room);
            }

            SyncShapeHoldersMatchState(room);
            RefreshAllAtmLiveSlotReadouts(room);
            CheckAndNotifyNewlyMatchedLocks(room);

            if (!string.IsNullOrEmpty(_session.NearestAtmId))
            {
                bool firstSlotThisFrame = _lastShapeInteractFrame != Time.frameCount;
                _lastShapeInteractFrame = Time.frameCount;

                if (firstSlotThisFrame)
                {
                    if (_atmViews.TryGetValue(_session.NearestAtmId, out AtmView view) && view != null)
                    {
                        view.OnInteracted(true);
                    }

                    if (_companionDirector != null)
                    {
                        _companionDirector.OnShapeChanged(slotIndex);
                    }

                    IAtmDevice atmDevice = room.GetAtmById(_session.NearestAtmId);
                    if (atmDevice != null)
                    {
                        if (!IsAtmMatched(room, atmDevice))
                        {
                            string colorVn = LockTextLocalizer.ColorToVietnamese(atmDevice.Color);
                            string shapeVn = LockTextLocalizer.ShapeToVietnamese(newShape);
                            ShowHudToast($"Khóa {colorVn} → {shapeVn}", ToastKind.Info, $"LOCK_{atmDevice.Id}");
                        }

                        if (atmDevice.AffectedSlotIndices.Count > 1)
                        {
                            if (_feedbackMediator != null)
                            {
                                _feedbackMediator.PublishMultiSlotLockTriggered(_session.NearestAtmId, atmDevice.AffectedSlotIndices);
                            }

                            if (_companionDirector != null && HasEffectiveRadio())
                            {
                                _companionDirector.OnLinkedLockTriggered(_session.NearestAtmId, atmDevice.AffectedSlotIndices);
                            }
                        }
                    }

                    AtmDevice atm = room.GetAtmEntityById(_session.NearestAtmId);
                    if (_vfxPool != null && atm != null && _sceneContainer != null)
                    {
                        _vfxPool.SpawnAt(_sceneContainer.WorldOrigin + atm.Position.ToUnityVector3() + Vector3.up * 1.1f);
                    }
                }
            }
        }

        public void OnInventoryChanged(IReadOnlyList<string> keycardIds)
        {
            UpdateObjectiveTracker();

            if (!_suppressTransitionVfx && keycardIds != null && keycardIds.Count > 0)
            {
                string latest = keycardIds[keycardIds.Count - 1];
                if (_targetPingVfx != null)
                {
                    _targetPingVfx.ClearPingIfTarget(latest);
                }

                if (_companionDirector != null)
                {
                    _companionDirector.OnKeycardCollected(keycardIds);
                }

                string keyDisplayName = ResolveKeycardDisplayName(latest);
                ShowHudToast($"Đã thu thập thẻ từ {keyDisplayName}", ToastKind.Keycard);
            }
        }

        public void OnAtmProximityChanged(string atmId, bool isInRange, string promptMessage)
        {
            if (!string.IsNullOrEmpty(atmId) && _atmViews.TryGetValue(atmId, out AtmView atmView) && atmView != null)
            {
                bool isLockedMissingKey = false;
                bool isLockedHasKey = false;
                RoomLevel room = _session != null ? _session.CurrentLevel : null;
                IAtmDevice atmDevice = room != null ? room.GetAtmById(atmId) : null;
                if (atmDevice != null && room != null)
                {
                    bool hasKey = !string.IsNullOrWhiteSpace(atmDevice.RequiredKeycardId) &&
                                  room.Inventory.HasKeycard(atmDevice.RequiredKeycardId);
                    isLockedMissingKey = atmDevice.IsLocked && !hasKey;
                    isLockedHasKey = atmDevice.IsLocked && hasKey;
                }

                string effectivePrompt = promptMessage;
                string crosshairPrompt = promptMessage;
                if (isInRange && atmDevice != null && room != null)
                {
                    string interactKey = _inputAdapter != null ? _inputAdapter.GetBoundKeyName(InputActionType.Interact) : "E";
                    if (string.IsNullOrWhiteSpace(interactKey)) interactKey = "E";

                    if (isLockedHasKey)
                    {
                        effectivePrompt = $"Nhấn [{interactKey}] quẹt thẻ {atmDevice.RequiredKeycardId} mở niêm phong";
                        crosshairPrompt = effectivePrompt;
                    }
                    else if (!isLockedMissingKey)
                    {
                        string liveSummary = BuildLiveSlotSummary(room, atmDevice);
                        atmView.SetLiveSlotSummary(liveSummary);
                        string colorVn = LockTextLocalizer.ColorToVietnamese(atmDevice.Color);
                        string linkedTag = atmDevice.AffectedSlotIndices != null && atmDevice.AffectedSlotIndices.Count > 1
                            ? " (LIÊN KẾT)"
                            : string.Empty;
                        effectivePrompt = $"Nhấn [{interactKey}] xoay Khóa {colorVn}{linkedTag}";
                        crosshairPrompt = string.IsNullOrWhiteSpace(liveSummary)
                            ? effectivePrompt
                            : $"{effectivePrompt}  |  {liveSummary.Replace("\n", " • ")}";
                    }
                }

                atmView.SetHighlight(isInRange, effectivePrompt, isLockedMissingKey);
                if (_hudView != null)
                {
                    _hudView.SetCrosshairTarget(isInRange, isLockedMissingKey, isInRange ? crosshairPrompt : string.Empty);
                }

                if (isInRange && _targetPingVfx != null)
                {
                    _targetPingVfx.ClearPingIfTarget(atmId);
                }

                if (!_suppressTransitionVfx && _companionDirector != null && HasEffectiveRadio())
                {
                    _companionDirector.OnAtmProximity(_session, atmId, isInRange, isLockedMissingKey, atmDevice != null ? atmDevice.RequiredKeycardId : string.Empty);
                }

                if (!_suppressTransitionVfx && isInRange && isLockedMissingKey && atmDevice != null)
                {
                    string colorVn = LockTextLocalizer.ColorToVietnamese(atmDevice.Color);
                    string reqKey = ResolveKeycardDisplayName(atmDevice.RequiredKeycardId);
                    ShowHudToast($"Khóa {colorVn} đã niêm phong — Cần thẻ từ {reqKey}", ToastKind.Warning, $"LOCKED_{atmId}");
                }
            }
            else if (!isInRange && !_isNearClueBoard && !_isNearHackableComputer && !_isNearWalkieTalkie && _hudView != null)
            {
                _hudView.SetCrosshairTarget(false, false, string.Empty);
            }
        }

        public void OnHintProvided(string hintMessage)
        {
            if (!_suppressTransitionVfx && _companionDirector != null)
            {
                _lastHintAcceptedTime = Time.unscaledTime;
                string targetEntityId = _companionDirector.OnBfsHint(_session, hintMessage);
                TriggerCompanionPing(targetEntityId);
            }
        }

        public void OnDoorUnlocked()
        {
            if (!_suppressTransitionVfx)
            {
                for (int i = 0; i < _shapeViews.Count; i++)
                {
                    if (_shapeViews[i] != null)
                    {
                        _shapeViews[i].PlayUnlockCascadeBeat(i * 0.10f);
                    }
                }
            }

            if (_doorView != null)
            {
                _doorView.SetUnlocked(true, immediate: _suppressTransitionVfx);
            }

            if (!_suppressTransitionVfx)
            {
                ShowHudToast("Tất cả khóa đã khớp — Cổng thoát hiểm đã mở!", ToastKind.Success, "DOOR_UNLOCKED");
            }

            SetBeaconsUnlocked(true);
            UpdateObjectiveTracker();

            if (!_suppressTransitionVfx && _companionDirector != null)
            {
                _companionDirector.OnDoorUnlocked();
            }

            if (!_suppressTransitionVfx && _vfxPool != null && _sceneContainer != null && _sceneContainer.DoorInstance != null)
            {
                _vfxPool.SpawnAt(_sceneContainer.DoorInstance.transform.position + new Vector3(0f, 1.5f, 0f));
            }

            if (!_suppressTransitionVfx && _levelBuilder != null)
            {
                if (GameLaunchContext.IsCampaignMode && HasNextLevel())
                {
                    EnsureNextRoomPreloaded();
                }
                else
                {
                    // Both LV10 Finale and Level Select single-sector exits get an illuminated exit chamber (never black void).
                    _levelBuilder.EnsureFinalExitChamber(_currentLevelDto);
                }
            }
        }

        public void OnGameStateChanged(GameStateType newState)
        {
            if (newState == GameStateType.Victory && GameLaunchContext.IsCampaignMode && HasNextLevel())
            {
                EnsureNextRoomPreloaded();
                _isAwaitingAirlockWalkthrough = true;
                if (_hudView != null)
                {
                    _hudView.SetSuppressVictoryOverlay(true);
                }

                ApplyCursorAndMovementState(true);
                return;
            }

            bool isFinalLevel = string.Equals(_session?.CurrentLevel?.LevelId, "LV10", StringComparison.OrdinalIgnoreCase);
            if (newState == GameStateType.Victory && isFinalLevel && !_isAwaitingFinalChamberEntry)
            {
                if (_levelBuilder != null)
                {
                    _levelBuilder.EnsureFinalExitChamber(_currentLevelDto);
                }

                _finalChamberThresholdZ = ComputeExitThresholdZ(FinalChamberVictoryDepthZ);
                if (PlayerTransform != null && PlayerTransform.position.z < _finalChamberThresholdZ)
                {
                    _isAwaitingFinalChamberEntry = true;
                    if (_hudView != null)
                    {
                        _hudView.SetSuppressVictoryOverlay(true);
                    }

                    ApplyCursorAndMovementState(true);
                    return;
                }
            }

            if (_hudView != null)
            {
                _hudView.SetSuppressVictoryOverlay(false);
            }

            bool isPlaying = newState == GameStateType.Playing && !_awaitingTransitionRelease;
            ApplyCursorAndMovementState(isPlaying);

            if (newState != GameStateType.Playing)
            {
                UpdateUrgencyAudio(false);
            }

            if (_session == null || _hudView == null)
            {
                return;
            }

            if (newState == GameStateType.Victory)
            {
                PresentVictoryOverlay(isFinalLevel);
            }
            else if (newState == GameStateType.GameOver)
            {
                _hudView.SetGameOverSummary("Hết thời gian! Giao thức phong tỏa đã đóng kín phân khu.", 0);
            }
        }

        private void PresentVictoryOverlay(bool isFinalLevel)
        {
            if (_hudView == null || _session == null)
            {
                return;
            }

            _hudView.SetSuppressVictoryOverlay(false);
            _hudView.OnGameStateChanged(GameStateType.Victory);
            string epilogue = isFinalLevel ? GameTextCatalog.GetVictoryEpilogue(FinalVictoryEpilogue) : string.Empty;
            _hudView.SetVictorySummary(0, _session.RemainingTime, _session.StepCount, epilogue);
            if (_vfxPool != null && _sceneContainer != null && _sceneContainer.DoorInstance != null)
            {
                _vfxPool.SpawnAt(_sceneContainer.DoorInstance.transform.position + new Vector3(0f, 1.6f, 0f));
            }
        }

        private float ComputeExitThresholdZ(float extraDepth)
        {
            if (_sceneContainer != null && _sceneContainer.RoomAnchors != null && _sceneContainer.RoomAnchors.ExitAnchor != null)
            {
                return _sceneContainer.RoomAnchors.ExitAnchor.position.z + extraDepth;
            }

            if (_sceneContainer != null && _currentLevelDto != null)
            {
                return _sceneContainer.WorldOrigin.z + _currentLevelDto.GridHeight + extraDepth;
            }

            return extraDepth;
        }

        private void CheckFinalChamberVictoryEntry()
        {
            if (PlayerTransform == null)
            {
                _isAwaitingFinalChamberEntry = false;
                ApplyCursorAndMovementState(false);
                PresentVictoryOverlay(isFinalLevel: true);
                return;
            }

            if (PlayerTransform.position.z < _finalChamberThresholdZ)
            {
                return;
            }

            _isAwaitingFinalChamberEntry = false;
            ApplyCursorAndMovementState(false);
            PresentVictoryOverlay(isFinalLevel: true);
        }

        private void CheckAndNotifyNewlyMatchedLocks(RoomLevel room)
        {
            if (room == null)
            {
                return;
            }

            IReadOnlyList<IAtmDevice> atms = room.Atms;
            for (int i = 0; i < atms.Count; i++)
            {
                IAtmDevice atm = atms[i];
                if (atm == null)
                {
                    continue;
                }

                bool isMatched = IsAtmMatched(room, atm);
                if (isMatched)
                {
                    if (_matchedAtmIds.Add(atm.Id))
                    {
                        AtmDevice entity = room.GetAtmEntityById(atm.Id);
                        if (_vfxPool != null && entity != null && _sceneContainer != null)
                        {
                            _vfxPool.SpawnAt(_sceneContainer.WorldOrigin + entity.Position.ToUnityVector3() + Vector3.up * 1.15f);
                        }

                        if (!_suppressTransitionVfx)
                        {
                            string colorVn = LockTextLocalizer.ColorToVietnamese(atm.Color);
                            int matchedSlots = 0;
                            for (int s = 0; s < room.ShapeSlots.Count; s++)
                            {
                                if (room.ShapeSlots[s].IsMatched) matchedSlots++;
                            }
                            int remainingLocks = Mathf.Max(0, room.ShapeSlots.Count - matchedSlots);
                            int pIdx = atm.PrimarySlotIndex;
                            string shapeVn = (pIdx >= 0 && pIdx < room.ShapeSlots.Count)
                                ? LockTextLocalizer.ShapeToVietnamese(room.ShapeSlots[pIdx].CurrentShape)
                                : string.Empty;

                            string matchToast = remainingLocks > 0
                                ? $"Khóa {colorVn} đã khớp ({shapeVn}) — Còn {remainingLocks} khóa"
                                : $"Khóa {colorVn} đã khớp ({shapeVn}) — Hoàn tất!";
                            ShowHudToast(matchToast, ToastKind.Success, $"LOCK_{atm.Id}");

                            if (_gameFeelController != null)
                            {
                                _gameFeelController.TriggerLockMatchedFeedback($"KHỚP KHÓA {colorVn.ToUpperInvariant()}");
                            }

                            if (_companionDirector != null)
                            {
                                _companionDirector.OnAtmMatched(atm.Color, matchedSlots, room.ShapeSlots.Count);
                            }
                        }
                    }
                }
                else
                {
                    _matchedAtmIds.Remove(atm.Id);
                }
            }
        }

        private static bool IsAtmMatched(RoomLevel room, IAtmDevice atm)
        {
            IReadOnlyList<int> slots = atm.AffectedSlotIndices;
            if (slots == null || slots.Count == 0)
            {
                int idx = atm.PrimarySlotIndex;
                return idx >= 0 && idx < room.ShapeSlots.Count && room.ShapeSlots[idx].IsMatched;
            }

            for (int i = 0; i < slots.Count; i++)
            {
                int idx = slots[i];
                if (idx < 0 || idx >= room.ShapeSlots.Count || !room.ShapeSlots[idx].IsMatched)
                {
                    return false;
                }
            }

            return true;
        }

        private void EvaluateDeterministicFeedback(bool canLaserBefore, bool canDroneBefore, float remainingBefore, int scoreBefore, int stepsBefore)
        {
            if (_session == null)
            {
                return;
            }

            GameConfigDto cfg = _session.GameConfig;
            bool canLaserAfter = _session.RuleEngine.CanTriggerLaserPenalty;
            bool canDroneAfter = _session.RuleEngine.CanTriggerDronePenalty;

            if (AdminModeService.IsGodModeEnabled)
            {
                if ((canLaserBefore && !canLaserAfter) || (canDroneBefore && !canDroneAfter))
                {
                    _session.RuleEngine.RestoreState(remainingBefore, scoreBefore, _session.StepCount);
                    if (_hudView != null)
                    {
                        _hudView.OnTimerChanged(_session.RemainingTime);
                    }
                }
                return;
            }

            if (canLaserBefore && !canLaserAfter)
            {
                if (_feedbackMediator != null)
                {
                    _feedbackMediator.PublishPenalty(PenaltyKind.LaserHit, cfg.LaserPenaltySeconds, cfg.LaserPenaltyScore);
                }

                string deathReason = "Bạn đã chạm phải hàng rào tia Laser đang kích hoạt!";
                if (_companionDirector != null)
                {
                    _companionDirector.OnLaserDeath();
                    deathReason = $"Bạn đã chạm hàng rào tia Laser!\n\nK.A.I: \"{_companionDirector.GetLaserDeathQuip()}\"";
                }

                if (_hudView != null)
                {
                    _hudView.ShowLaserDeathOverlay(
                        deathReason,
                        HandleRestartCurrentLevel,
                        ReturnToMainMenu);
                }

                _session.Pause();
                return;
            }

            if (canDroneBefore && !canDroneAfter)
            {
                if (_feedbackMediator != null)
                {
                    _feedbackMediator.PublishPenalty(PenaltyKind.DroneCatch, cfg.DroneCatchPenaltySeconds, cfg.DroneCatchPenaltyScore);
                }

                if (_companionDirector != null)
                {
                    _companionDirector.OnDroneCaught(Mathf.RoundToInt(cfg.DroneCatchPenaltySeconds));
                }
            }

            if (scoreBefore - _session.Score == cfg.HintPenaltyScore &&
                canLaserBefore == canLaserAfter &&
                canDroneBefore == canDroneAfter &&
                _session.StepCount == stepsBefore &&
                cfg.HintPenaltyScore > 0 &&
                _feedbackMediator != null)
            {
                _feedbackMediator.PublishPenalty(PenaltyKind.HintUsed, 0f, cfg.HintPenaltyScore);
            }
        }

        private void UpdateUrgencyAudio(bool isPlaying)
        {
            if (_audioManager == null || _session == null)
            {
                return;
            }

            float remaining = _session.RemainingTime;
            bool hasActiveChase = false;
            for (int i = 0; i < _session.Drones.Count; i++)
            {
                if (_session.Drones[i].CurrentState == DroneStateType.Chase)
                {
                    hasActiveChase = true;
                    break;
                }
            }

            _audioManager.SetTensionMode(isPlaying && (remaining <= 25f || hasActiveChase));
            _audioManager.UpdateHeartbeat(remaining, isPlaying);
        }

        private void UpdateProximitySecondaryInteractions()
        {
            if (_session == null || _session.CurrentStateType != GameStateType.Playing || PlayerTransform == null)
            {
                return;
            }

            Vector3 playerPos = PlayerTransform.position;

            bool noActiveLock = string.IsNullOrEmpty(_session.NearestAtmId);

            if (_walkieTalkieView != null && !_walkieTalkieView.IsCollected && noActiveLock)
            {
                Vector3 radioPos = _walkieTalkieView.transform.position;
                float radioDistXZ = Vector2.Distance(new Vector2(playerPos.x, playerPos.z), new Vector2(radioPos.x, radioPos.z));
                bool inRadioRange = radioDistXZ <= ClueBoardInteractRange &&
                                    Mathf.Abs(playerPos.y - radioPos.y) <= VerticalInteractTolerance;

                if (inRadioRange != _isNearWalkieTalkie)
                {
                    _isNearWalkieTalkie = inRadioRange;
                    _walkieTalkieView.SetHighlight(inRadioRange, _walkieTalkieView.PromptActionLabel, false);
                    if (_hudView != null)
                    {
                        _hudView.SetCrosshairTarget(inRadioRange, false, inRadioRange ? _walkieTalkieView.PromptActionLabel : string.Empty);
                    }
                }

                if (inRadioRange && _inputAdapter.IsActionPressed(InputActionType.Interact))
                {
                    _isNearWalkieTalkie = false;
                    _walkieTalkieView.Collect();
                    GameLaunchContext.HasAcquiredRadio = true;
                    SyncRadioStateToSystems();
                    UpdateObjectiveTracker();
                    if (_hudView != null)
                    {
                        _hudView.SetCrosshairTarget(false, false, string.Empty);
                    }
                    if (_companionDirector != null)
                    {
                        _companionDirector.OnWalkieTalkiePickedUp(_currentLevelDto, _currentLoreEntry);
                    }
                    ShowHudToast("Đã kết nối K.A.I. // Bấm [J] mở Điện thoại", ToastKind.Info, "WALKIE_ONLINE");
                    return;
                }

                if (inRadioRange)
                {
                    return;
                }
            }
            else if (_isNearWalkieTalkie)
            {
                _isNearWalkieTalkie = false;
                if (_walkieTalkieView != null) _walkieTalkieView.SetHighlight(false, string.Empty, false);
                if (noActiveLock && !_isNearClueBoard && !_isNearHackableComputer && _hudView != null)
                {
                    _hudView.SetCrosshairTarget(false, false, string.Empty);
                }
            }

            if (_hackableComputerView != null && noActiveLock)
            {
                Vector3 compPos = _hackableComputerView.transform.position;
                float compDistXZ = Vector2.Distance(new Vector2(playerPos.x, playerPos.z), new Vector2(compPos.x, compPos.z));
                bool inCompRange = compDistXZ <= ClueBoardInteractRange &&
                                   Mathf.Abs(playerPos.y - compPos.y) <= VerticalInteractTolerance;

                if (inCompRange != _isNearHackableComputer)
                {
                    _isNearHackableComputer = inCompRange;
                    _hackableComputerView.SetHighlight(inCompRange, _hackableComputerView.PromptActionLabel, false);
                    if (_hudView != null)
                    {
                        _hudView.SetCrosshairTarget(inCompRange, false, inCompRange ? _hackableComputerView.PromptActionLabel : string.Empty);
                    }
                }

                if (inCompRange && _inputAdapter.IsActionPressed(InputActionType.Interact))
                {
                    bool isLv01 = _currentLevelDto != null &&
                                  string.Equals(_currentLevelDto.LevelId, "LV01", StringComparison.OrdinalIgnoreCase);
                    if (isLv01 && !HasEffectiveRadio())
                    {
                        if (_companionDirector != null)
                        {
                            _companionDirector.OnComputerNeedsRadioFirst();
                        }
                        return;
                    }

                    OpenHackableComputerModal();
                    return;
                }

                if (inCompRange)
                {
                    return;
                }
            }
            else if (_isNearHackableComputer)
            {
                _isNearHackableComputer = false;
                if (_hackableComputerView != null)
                {
                    _hackableComputerView.SetHighlight(false, string.Empty, false);
                }
                if (noActiveLock && !_isNearClueBoard && _hudView != null)
                {
                    _hudView.SetCrosshairTarget(false, false, string.Empty);
                }
            }

            if (_clueBoardView != null && _sceneContainer != null && _sceneContainer.ClueBoardInstance != null && noActiveLock)
            {
                Vector3 boardPos = _sceneContainer.ClueBoardInstance.transform.position;
                float distXZ = Vector2.Distance(new Vector2(playerPos.x, playerPos.z), new Vector2(boardPos.x, boardPos.z));
                bool inRange = distXZ <= ClueBoardInteractRange &&
                               Mathf.Abs(playerPos.y - boardPos.y) <= VerticalInteractTolerance;

                if (inRange != _isNearClueBoard)
                {
                    _isNearClueBoard = inRange;
                    _clueBoardView.SetHighlight(inRange, _clueBoardView.PromptActionLabel, false);
                    if (_hudView != null)
                    {
                        _hudView.SetCrosshairTarget(inRange, false, inRange ? _clueBoardView.PromptActionLabel : string.Empty);
                    }

                    if (inRange && _companionDirector != null && HasEffectiveRadio())
                    {
                        _companionDirector.OnClueBoardEntered();
                    }
                }

                if (inRange && _inputAdapter.IsActionPressed(InputActionType.Interact))
                {
                    OpenClueInspectModal();
                    return;
                }
            }
            else if (_isNearClueBoard)
            {
                _isNearClueBoard = false;
                if (_clueBoardView != null)
                {
                    _clueBoardView.SetHighlight(false, string.Empty, false);
                }

                if (noActiveLock && _hudView != null)
                {
                    _hudView.SetCrosshairTarget(false, false, string.Empty);
                }
            }

            if (_doorView != null && !_doorView.IsUnlocked && _sceneContainer != null && _sceneContainer.DoorInstance != null && noActiveLock && !_isNearClueBoard && !_isNearHackableComputer && !_isNearWalkieTalkie)
            {
                Vector3 doorPos = _sceneContainer.DoorInstance.transform.position;
                float doorDistXZ = Vector2.Distance(new Vector2(playerPos.x, playerPos.z), new Vector2(doorPos.x, doorPos.z));
                bool inDoorVertical = Mathf.Abs(playerPos.y - doorPos.y) <= VerticalInteractTolerance;
                if (inDoorVertical && doorDistXZ <= LockedDoorBumpRange && _inputAdapter.IsActionPressed(InputActionType.Interact))
                {
                    _doorView.PlayLockedShake();
                    if (_companionDirector != null && HasEffectiveRadio())
                    {
                        int unmatched = 0;
                        RoomLevel r = _session.CurrentLevel;
                        if (r != null)
                        {
                            for (int i = 0; i < r.ShapeSlots.Count; i++)
                            {
                                if (!r.ShapeSlots[i].IsMatched) unmatched++;
                            }
                        }
                        _companionDirector.OnLockedDoorBumped(unmatched);
                        ShowHudToast($"Cổng thoát hiểm đang khóa — Còn {Mathf.Max(1, unmatched)} khóa chưa khớp!", ToastKind.Warning, "DOOR_LOCKED");
                    }
                }
            }
        }

        private void OpenHackableComputerModal()
        {
            if (_hudView == null || _hudView.ComputerHologramModal == null || _hackableComputerView == null)
            {
                return;
            }

            string levelId = _currentLevelDto != null
                ? _currentLevelDto.LevelId
                : (!string.IsNullOrWhiteSpace(_hackableComputerView.LevelId) ? _hackableComputerView.LevelId : "LV01");
            string sectorName = _currentLoreEntry != null && !string.IsNullOrWhiteSpace(_currentLoreEntry.LevelName)
                ? _currentLoreEntry.LevelName
                : (_currentLevelDto != null ? _currentLevelDto.LevelName : levelId);
            string loreTitle = _currentLoreEntry != null ? _currentLoreEntry.LoreTitle : string.Empty;
            string loreText = _currentLoreEntry != null ? _currentLoreEntry.LoreText : string.Empty;
            string clueText = _currentLoreEntry != null ? _currentLoreEntry.ClueText : string.Empty;
            List<GameTextCatalog.TerminalFileEntry> extraFiles = GameTextCatalog.GetLevelTerminalFiles(levelId);
            bool needsHack = !_hackableComputerView.IsHacked;

            _isComputerHologramOpen = true;
            _isTransitioningCameraFocus = true;
            ApplyCursorAndMovementState(false);
            _hudView.SetInspectModalActive(true);
            _hackableComputerView.SetHologramActive(true);

            Action onArrived = () =>
            {
                _isTransitioningCameraFocus = false;
                if (!_isComputerHologramOpen || _hudView == null || _hudView.ComputerHologramModal == null)
                {
                    return;
                }

                _hudView.ComputerHologramModal.OpenForTerminal(
                    levelId,
                    sectorName,
                    loreTitle,
                    loreText,
                    clueText,
                    extraFiles,
                    needsHack,
                    onHackCompleted: () =>
                    {
                        bool isFirstRoom1Hack = string.Equals(levelId, "LV01", StringComparison.OrdinalIgnoreCase) &&
                                                !GameLaunchContext.HackedRoom1Guide;
                        GameLaunchContext.MarkLevelHacked(levelId);
                        if (_hackableComputerView != null)
                        {
                            _hackableComputerView.SetHacked(true);
                        }
                        if (_targetPingVfx != null)
                        {
                            _targetPingVfx.ClearPingIfTarget("HACKABLE_COMPUTER");
                        }
                        if (_companionDirector != null)
                        {
                            _companionDirector.OnComputerHacked(levelId, isFirstRoom1Hack);
                        }
                        ShowHudToast($"K.A.I. đã giải mã dữ liệu {sectorName} → Đã lưu vào Điện thoại [J]", ToastKind.Success, $"HACK_{levelId}");
                    });
            };

            if (_playerRig != null && _hackableComputerView.ScreenFocusAnchor != null)
            {
                _playerRig.EnterCameraFocus(_hackableComputerView.ScreenFocusAnchor, 0.45f, onArrived);
            }
            else
            {
                onArrived();
            }
        }

        private void HandleComputerHologramClosed()
        {
            if (_hackableComputerView != null)
            {
                _hackableComputerView.SetHologramActive(false);
            }

            Action finishReturn = () =>
            {
                _isTransitioningCameraFocus = false;
                _isComputerHologramOpen = false;
                if (_hudView != null)
                {
                    _hudView.SetInspectModalActive(false);
                }

                bool isPlayingNow = !_isJournalOpen &&
                                    ((_session != null && _session.CurrentStateType == GameStateType.Playing) ||
                                     _isAwaitingAirlockWalkthrough ||
                                     _isAwaitingFinalChamberEntry);
                ApplyCursorAndMovementState(isPlayingNow);
            };

            if (_playerRig != null && _playerRig.IsCameraFocused)
            {
                _isTransitioningCameraFocus = true;
                _playerRig.ExitCameraFocus(0.35f, finishReturn);
            }
            else
            {
                finishReturn();
            }
        }

        private void OpenClueInspectModal()
        {
            if (_hudView == null || _hudView.ClueInspectOverlay == null || _currentLoreEntry == null)
            {
                return;
            }

            _isInspectModalOpen = true;
            _hudView.SetInspectModalActive(true);
            _hudView.ClueInspectOverlay.Open(new InteractableModalContext
            {
                EntityId = "CLUE_BOARD",
                Title = $"HỒ SƠ {_currentLoreEntry.LevelId}: {_currentLoreEntry.LevelName}",
                Subtitle = _currentLoreEntry.LoreTitle,
                BodyText = _currentLoreEntry.LoreText,
                ClueText = LockTextLocalizer.Localize(_currentLoreEntry.ClueText)
            });

            if (_companionDirector != null && HasEffectiveRadio())
            {
                _companionDirector.OnTerminalRead();
            }

            ApplyCursorAndMovementState(false);
        }

        private bool HandleInspectModalInput()
        {
            if (!_isInspectModalOpen)
            {
                return false;
            }

            if (_inputAdapter.IsActionPressed(InputActionType.Pause) || _inputAdapter.IsActionPressed(InputActionType.Interact))
            {
                if (_hudView != null && _hudView.ClueInspectOverlay != null)
                {
                    _hudView.ClueInspectOverlay.Close();
                }
            }

            return true;
        }

        private void HandleInspectModalClosed()
        {
            _isInspectModalOpen = false;
            if (_hudView != null)
            {
                _hudView.SetInspectModalActive(false);
            }

            bool isPlayingNow = !_isJournalOpen && (_session.CurrentStateType == GameStateType.Playing || _isAwaitingAirlockWalkthrough || _isAwaitingFinalChamberEntry);
            ApplyCursorAndMovementState(isPlayingNow);
        }

        private bool HandleJournalToggleInput()
        {
            if (_isJournalOpen)
            {
                if (_inputAdapter.WasJournalPressedThisFrame() || _inputAdapter.IsActionPressed(InputActionType.Pause))
                {
                    SetJournalOpen(false);
                }

                return true;
            }

            bool canOpenJournal = _session.CurrentStateType == GameStateType.Playing || _isAwaitingAirlockWalkthrough || _isAwaitingFinalChamberEntry;
            if (canOpenJournal && _inputAdapter.WasJournalPressedThisFrame())
            {
                if (!HasEffectiveRadio())
                {
                    if (_companionDirector != null)
                    {
                        _companionDirector.OnPhoneLockedNeedRadio();
                    }
                    return true;
                }

                SetJournalOpen(true);
                return true;
            }

            return false;
        }

        private void SetJournalOpen(bool isOpen)
        {
            _isJournalOpen = isOpen;
            if (_hudView != null)
            {
                _hudView.SetJournalOpen(isOpen);
            }

            if (isOpen && _companionDirector != null)
            {
                _companionDirector.OnJournalOpened();
            }

            bool isPlayingNow = !isOpen && !_isInspectModalOpen && (_session.CurrentStateType == GameStateType.Playing || _isAwaitingAirlockWalkthrough || _isAwaitingFinalChamberEntry);
            ApplyCursorAndMovementState(isPlayingNow);
        }

        private void CloseJournalFromButton()
        {
            if (_isJournalOpen)
            {
                SetJournalOpen(false);
            }
        }

        private void EnsureNextRoomPreloaded()
        {
            if (_pendingNextContainer != null || _session?.CurrentLevel == null || _levelBuilder == null)
            {
                return;
            }

            string nextId = GetNextLevelId(_session.CurrentLevel.LevelId);
            if (string.IsNullOrEmpty(nextId))
            {
                return;
            }

            try
            {
                _pendingNextLevelDto = _levelLoader.LoadLevel(nextId);
                _pendingNextContainer = _levelBuilder.PreloadNextRoom(_currentLevelDto, _pendingNextLevelDto);
                if (_pendingNextContainer != null)
                {
                    LevelLoreEntry nextLore = LevelLoreReader.ReadForLevel(GameLaunchContext.LevelsDirectory, _pendingNextLevelDto);
                    ApplyLoreToClueBoard(_pendingNextContainer, nextLore);

                    _transitionEntryThresholdZ = _pendingNextContainer.RoomAnchors != null && _pendingNextContainer.RoomAnchors.EntryAnchor != null
                        ? _pendingNextContainer.RoomAnchors.EntryAnchor.position.z + AirlockEntryClearanceZ
                        : _pendingNextContainer.WorldOrigin.z + AirlockEntryClearanceZ;
                }
            }
            catch (InvalidLevelDataException ex)
            {
                Debug.LogError($"[GameplayController] Loi preload phong '{nextId}': {ex.Message}");
                _pendingNextLevelDto = null;
                _pendingNextContainer = null;
            }
        }

        private void CheckAirlockWalkthroughTransition()
        {
            if (PlayerTransform == null || _pendingNextContainer == null || _pendingNextLevelDto == null)
            {
                _isAwaitingAirlockWalkthrough = false;
                return;
            }

            if (PlayerTransform.position.z < _transitionEntryThresholdZ)
            {
                return;
            }

            _isAwaitingAirlockWalkthrough = false;
            if (_hudView != null)
            {
                _hudView.SetSuppressVictoryOverlay(false);
            }

            BuiltLevelContainer promoted = _levelBuilder.PromoteNextRoom(_pendingNextLevelDto);
            _currentLevelDto = _pendingNextLevelDto;
            _sceneContainer = promoted;
            _pendingNextLevelDto = null;
            _pendingNextContainer = null;

            ResetCachedViews();
            CacheAndInitializeViews(_currentLevelDto);
            if (_inputAdapter != null)
            {
                _inputAdapter.SetRoomWorldOrigin(_sceneContainer.WorldOrigin);
            }

            if (_lightingPreset != null)
            {
                _lightingPreset.ApplyForLevel(_currentLevelDto.LevelId);
            }

            _suppressTransitionVfx = true;
            try
            {
                _session.StartLevel(_currentLevelDto.LevelId);
            }
            finally
            {
                _suppressTransitionVfx = false;
            }

            _currentDroneDifficulty = ResolveCurrentDifficulty(_currentLevelDto);
            ApplyCursorAndMovementState(_session.CurrentStateType == GameStateType.Playing);
            SyncAllViewsImmediate();
            UpdateLoreAndJournal(_currentLevelDto, _sceneContainer);
            UpdateHudHeaderAndStrategies();
            UpdateObjectiveTracker();
            PerformSilentAutosave();
            PublishCurrentSectorEntered();
        }

        private void StartLevel(string levelId, bool holdStart = false)
        {
            try
            {
                _isAwaitingAirlockWalkthrough = false;
                _isAwaitingFinalChamberEntry = false;
                _isJournalOpen = false;
                _isInspectModalOpen = false;
                _isNearClueBoard = false;
                _pendingNextLevelDto = null;
                _pendingNextContainer = null;
                if (_hudView != null)
                {
                    _hudView.SetSuppressVictoryOverlay(false);
                }

                if (_feedbackMediator != null)
                {
                    _feedbackMediator.ResetSessionTracking();
                }

                _currentLevelDto = _levelLoader.LoadLevel(levelId);
                ResetCachedViews();
                _sceneContainer = _levelBuilder.BuildLevel(_currentLevelDto, PlayerTransform);
                CacheAndInitializeViews(_currentLevelDto);
                if (_inputAdapter != null)
                {
                    _inputAdapter.SetRoomWorldOrigin(_sceneContainer.WorldOrigin);
                }

                if (_lightingPreset != null)
                {
                    _lightingPreset.ApplyForLevel(_currentLevelDto.LevelId);
                }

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
                ApplyCursorAndMovementState(!holdStart && _session.CurrentStateType == GameStateType.Playing);
                SyncAllViewsImmediate();
                UpdateLoreAndJournal(_currentLevelDto, _sceneContainer);
                UpdateHudHeaderAndStrategies();
                UpdateObjectiveTracker();

                if (!holdStart)
                {
                    PublishCurrentSectorEntered();
                }
            }
            catch (InvalidLevelDataException ex)
            {
                Debug.LogError($"[GameplayController] Loi nap man choi '{levelId}': {ex.Message}");
                ReturnToMainMenu();
            }
        }

        private void PublishCurrentSectorEntered()
        {
            if (_currentLevelDto == null || _currentLoreEntry == null)
            {
                return;
            }

            bool hasRadio = HasEffectiveRadio();
            SyncRadioStateToSystems();

            if (_feedbackMediator != null)
            {
                _feedbackMediator.PublishSectorEntered(_currentLevelDto.LevelId, _currentLoreEntry);
            }

            if (_companionDirector != null)
            {
                _companionDirector.OnSectorEntered(_currentLevelDto, _currentLoreEntry, hasRadio);
            }
            else if (hasRadio && _radioCommsView != null && !string.IsNullOrWhiteSpace(_currentLoreEntry.RadioIntro))
            {
                _radioCommsView.EnqueueMessage("K.A.I // TRỢ LÝ GIẢI MÃ", _currentLoreEntry.RadioIntro);
            }
        }

        private bool HasEffectiveRadio()
        {
            if (_walkieTalkieView == null)
            {
                return true;
            }

            return GameLaunchContext.HasAcquiredRadio || _walkieTalkieView.IsCollected;
        }

        private void SyncRadioStateToSystems()
        {
            bool hasRadio = HasEffectiveRadio();
            if (_inputAdapter != null)
            {
                string activeLevelId = _currentLevelDto != null ? _currentLevelDto.LevelId : string.Empty;
                bool isHacked = _hackableComputerView == null || GameLaunchContext.IsLevelHacked(activeLevelId);
                _inputAdapter.AllowHintAction = hasRadio && isHacked;
            }

            if (_hudView != null)
            {
                _hudView.SetRadioAcquired(hasRadio);
            }

            if (_radioCommsView != null)
            {
                _radioCommsView.SetRadioAcquiredVisual(hasRadio);
            }
        }

        private void TriggerCompanionPing(string entityId)
        {
            if (_targetPingVfx == null || string.IsNullOrWhiteSpace(entityId))
            {
                return;
            }

            if (string.Equals(entityId, "DOOR", StringComparison.OrdinalIgnoreCase) &&
                _sceneContainer != null &&
                _sceneContainer.DoorInstance != null)
            {
                _targetPingVfx.ShowPing(_sceneContainer.DoorInstance.transform.position, "DOOR", UiElementFactory.EmeraldPhosphorColor);
                return;
            }

            if (_keycardViews.TryGetValue(entityId, out KeycardView keyView) && keyView != null)
            {
                _targetPingVfx.ShowPing(keyView.transform.position, entityId, UiElementFactory.PhosphorAmberColor);
                return;
            }

            if (_atmViews.TryGetValue(entityId, out AtmView atmView) && atmView != null)
            {
                _targetPingVfx.ShowPing(atmView.transform.position, entityId, UiElementFactory.CyanAccentColor);
            }
        }

        private void UpdateLoreAndJournal(LevelDataDto dto, BuiltLevelContainer container)
        {
            if (dto == null)
            {
                return;
            }

            _currentLoreEntry = LevelLoreReader.ReadForLevel(GameLaunchContext.LevelsDirectory, dto);
            ApplyLoreToClueBoard(container, _currentLoreEntry);

            bool exists = false;
            for (int i = 0; i < _unlockedLoreEntries.Count; i++)
            {
                if (string.Equals(_unlockedLoreEntries[i].LevelId, _currentLoreEntry.LevelId, StringComparison.OrdinalIgnoreCase))
                {
                    _unlockedLoreEntries[i] = _currentLoreEntry;
                    exists = true;
                    break;
                }
            }

            if (!exists)
            {
                _unlockedLoreEntries.Add(_currentLoreEntry);
            }

            if (_hudView != null)
            {
                _hudView.SetJournalEntries(_unlockedLoreEntries);
            }
        }

        private static void ApplyLoreToClueBoard(BuiltLevelContainer container, LevelLoreEntry lore)
        {
            if (container == null || container.ClueBoardInstance == null || lore == null)
            {
                return;
            }

            ClueBoardView clueView = container.ClueBoardInstance.GetComponent<ClueBoardView>();
            if (clueView == null)
            {
                return;
            }

            string clue = LockTextLocalizer.Localize(lore.ClueText);
            string boardText = string.IsNullOrWhiteSpace(lore.LoreText)
                ? clue
                : $"{lore.LoreTitle}\n\n{lore.LoreText}\n\n[Manh mối] {clue}";
            clueView.SetClueText(boardText);
        }

        private void ResetCachedViews()
        {
            _atmViews.Clear();
            _matchedAtmIds.Clear();
            _knownUnlockedAtmIds.Clear();
            _shapeViews.Clear();
            _keycardViews.Clear();
            _laserViews.Clear();
            _droneViews.Clear();
            _doorView = null;
            _clueBoardView = null;
            _hackableComputerView = null;
            _walkieTalkieView = null;
            _isNearClueBoard = false;
            _isNearHackableComputer = false;
            _isNearWalkieTalkie = false;
            _isComputerHologramOpen = false;
            _isTransitioningCameraFocus = false;
            if (_targetPingVfx != null) _targetPingVfx.ClearPing();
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
                _clueBoardView = _sceneContainer.ClueBoardInstance.GetComponent<ClueBoardView>();
            }

            _hackableComputerView = _sceneContainer.LevelRoot != null
                ? _sceneContainer.LevelRoot.GetComponentInChildren<HackableComputerView>(includeInactive: true)
                : null;
            if (_hackableComputerView != null)
            {
                string levelId = dto != null ? dto.LevelId : "LV01";
                _hackableComputerView.Initialize(levelId, GameLaunchContext.IsLevelHacked(levelId));
            }

            _walkieTalkieView = _sceneContainer.LevelRoot != null
                ? _sceneContainer.LevelRoot.GetComponentInChildren<WalkieTalkiePickupView>(includeInactive: true)
                : null;
            if (_walkieTalkieView != null)
            {
                bool alreadyCollected = GameLaunchContext.HasAcquiredRadio ||
                                        !string.Equals(dto != null ? dto.LevelId : string.Empty, "LV01", StringComparison.OrdinalIgnoreCase);
                _walkieTalkieView.SetCollectedImmediate(alreadyCollected);
            }

            SyncRadioStateToSystems();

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
                    string capturedId = pair.Key;
                    view.OnBeamStateChanged += isActive =>
                    {
                        if (_feedbackMediator != null)
                        {
                            _feedbackMediator.PublishLaserCycle(capturedId, isActive);
                        }
                    };
                    _laserViews[pair.Key] = view;
                }
            }

            foreach (KeyValuePair<string, GameObject> pair in _sceneContainer.DroneInstances)
            {
                DroneView view = pair.Value != null ? pair.Value.GetComponent<DroneView>() : null;
                if (view != null)
                {
                    string capturedId = pair.Key;
                    view.OnStateChanged += (prev, next) =>
                    {
                        if (_feedbackMediator != null)
                        {
                            _feedbackMediator.PublishDroneStateChanged(capturedId, prev, next);
                        }

                        if (next == DroneStateType.Chase && !_suppressTransitionVfx)
                        {
                            if (_companionDirector != null)
                            {
                                _companionDirector.OnDroneChase();
                            }
                        }
                    };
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
                if (_shapeViews[i] != null)
                {
                    _shapeViews[i].SetShape(shapes[i]);
                }
            }

            _matchedAtmIds.Clear();
            _knownUnlockedAtmIds.Clear();
            IReadOnlyList<IAtmDevice> atms = room.Atms;
            for (int i = 0; i < atms.Count; i++)
            {
                IAtmDevice atm = atms[i];
                if (atm != null && IsAtmMatched(room, atm))
                {
                    _matchedAtmIds.Add(atm.Id);
                }

                if (atm != null && !atm.IsLocked && !string.IsNullOrWhiteSpace(atm.RequiredKeycardId))
                {
                    _knownUnlockedAtmIds.Add(atm.Id);
                }
            }

            if (_levelBuilder != null)
            {
                _levelBuilder.RefreshLockMatchVisuals(room);
            }

            SyncShapeHoldersMatchState(room);
            RefreshAllAtmLiveSlotReadouts(room);

            if (_doorView != null)
            {
                _doorView.SetUnlocked(room.Door.IsUnlocked, immediate: true);
            }

            SetBeaconsUnlocked(room.Door.IsUnlocked);
            SyncDynamicViews(1f);
        }

        private void SyncShapeHoldersMatchState(RoomLevel room)
        {
            if (room == null)
            {
                return;
            }

            Material matchedEmerald = _levelBuilder != null ? _levelBuilder.GetMatchedEmeraldMaterial() : null;
            for (int i = 0; i < _shapeViews.Count && i < room.ShapeSlots.Count; i++)
            {
                ShapeHolderView view = _shapeViews[i];
                if (view == null)
                {
                    continue;
                }

                bool matched = room.ShapeSlots[i].IsMatched;
                view.SetMatched(matched, matched ? matchedEmerald : null);
            }
        }

        private void RefreshAllAtmLiveSlotReadouts(RoomLevel room)
        {
            if (room == null)
            {
                return;
            }

            IReadOnlyList<IAtmDevice> atms = room.Atms;
            for (int i = 0; i < atms.Count; i++)
            {
                IAtmDevice atm = atms[i];
                if (atm == null) continue;
                if (_atmViews.TryGetValue(atm.Id, out AtmView view) && view != null)
                {
                    view.SetLiveSlotSummary(BuildLiveSlotSummary(room, atm));
                }
            }
        }

        private static string BuildLiveSlotSummary(RoomLevel room, IAtmDevice atm)
        {
            if (room == null || atm == null)
            {
                return string.Empty;
            }

            IReadOnlyList<int> slots = atm.AffectedSlotIndices;
            if (slots == null || slots.Count == 0)
            {
                int idx = atm.PrimarySlotIndex;
                if (idx < 0 || idx >= room.ShapeSlots.Count) return string.Empty;
                return FormatSingleSlotStatus(room.ShapeSlots[idx]);
            }

            if (slots.Count == 1)
            {
                int idx = slots[0];
                if (idx < 0 || idx >= room.ShapeSlots.Count) return string.Empty;
                return FormatSingleSlotStatus(room.ShapeSlots[idx]);
            }

            var lines = new List<string>(slots.Count);
            for (int i = 0; i < slots.Count; i++)
            {
                int idx = slots[i];
                if (idx < 0 || idx >= room.ShapeSlots.Count) continue;
                lines.Add(FormatSingleSlotStatus(room.ShapeSlots[idx]));
            }

            return string.Join("\n", lines);
        }

        private static string FormatSingleSlotStatus(ShapeSlot slot)
        {
            string colorVn = LockTextLocalizer.ColorToVietnamese(slot.Color);
            string shapeVn = LockTextLocalizer.ShapeToVietnamese(slot.CurrentShape);
            string mark = slot.IsMatched ? " [OK]" : string.Empty;
            return $"{colorVn}: {shapeVn}{mark}";
        }

        private void CheckNewlyUnlockedKeycardAtms()
        {
            RoomLevel room = _session?.CurrentLevel;
            if (room == null)
            {
                return;
            }

            IReadOnlyList<IAtmDevice> atms = room.Atms;
            for (int i = 0; i < atms.Count; i++)
            {
                IAtmDevice atm = atms[i];
                if (atm == null || string.IsNullOrWhiteSpace(atm.RequiredKeycardId) || atm.IsLocked)
                {
                    continue;
                }

                if (_knownUnlockedAtmIds.Add(atm.Id))
                {
                    if (_atmViews.TryGetValue(atm.Id, out AtmView view) && view != null)
                    {
                        view.OnInteracted(true);
                    }

                    AtmDevice entity = room.GetAtmEntityById(atm.Id);
                    if (_vfxPool != null && entity != null && _sceneContainer != null)
                    {
                        _vfxPool.SpawnAt(_sceneContainer.WorldOrigin + entity.Position.ToUnityVector3() + Vector3.up * 1.15f);
                    }

                    if (!_suppressTransitionVfx && _companionDirector != null && HasEffectiveRadio())
                    {
                        string unlockedColorVn = LockTextLocalizer.ColorToVietnamese(atm.Color);
                        _companionDirector.OnAtmUnlocked(unlockedColorVn, atm.RequiredKeycardId);
                        ShowHudToast($"Đã mở niêm phong Khóa {unlockedColorVn}", ToastKind.Success, $"UNLOCK_{atm.Id}");
                    }

                    if (string.Equals(_session.NearestAtmId, atm.Id, StringComparison.Ordinal))
                    {
                        OnAtmProximityChanged(atm.Id, true, string.Empty);
                    }
                }
            }
        }

        private void SyncDynamicViews(float deltaTime)
        {
            RoomLevel room = _session?.CurrentLevel;
            if (room == null)
            {
                return;
            }

            Vector3 origin = _sceneContainer != null ? _sceneContainer.WorldOrigin : Vector3.zero;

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
                    view.SyncCycle(laser.IsBeamActive, laser.ElapsedCycleTime, laser.ActiveDuration, laser.InactiveDuration);
                }
            }

            foreach (SecurityDrone drone in _session.Drones)
            {
                if (_droneViews.TryGetValue(drone.Id, out DroneView view) && view != null)
                {
                    view.SyncState(origin + drone.Position.ToUnityVector3(), drone.CurrentState, deltaTime);
                }
            }
        }

        private void SetBeaconsUnlocked(bool isUnlocked)
        {
            if (_sceneContainer == null)
            {
                return;
            }

            for (int i = 0; i < _sceneContainer.EmergencyBeacons.Count; i++)
            {
                EmergencyBeaconLight beacon = _sceneContainer.EmergencyBeacons[i];
                if (beacon != null)
                {
                    beacon.SetUnlocked(isUnlocked);
                }
            }
        }

        private void UpdateObjectiveTracker()
        {
            if (_hudView == null || _session?.CurrentLevel == null)
            {
                return;
            }

            RoomLevel room = _session.CurrentLevel;
            int totalSlots = room.ShapeSlots.Count;
            int matchedSlots = 0;
            for (int i = 0; i < totalSlots; i++)
            {
                if (room.ShapeSlots[i].IsMatched)
                {
                    matchedSlots++;
                }
            }

            int totalKeycards = room.Keycards.Count;
            int collectedKeycards = room.Inventory.GetOwnedKeycardIds().Count;
            PlayerViewMode viewMode = _playerRig != null ? _playerRig.CurrentViewMode : PlayerViewMode.ThirdPerson;
            bool flashlightOn = _playerRig != null && _playerRig.IsFlashlightOn;

            _hudView.SetObjectiveSummary(matchedSlots, totalSlots, room.Door.IsUnlocked, collectedKeycards, totalKeycards, viewMode, flashlightOn);
        }

        private void SaveCurrentGame()
        {
            string targetSlot = !string.IsNullOrWhiteSpace(GameLaunchContext.ActiveSaveSlotName) &&
                                !string.Equals(GameLaunchContext.ActiveSaveSlotName, GameLaunchContext.AutosaveSlotName, StringComparison.OrdinalIgnoreCase)
                ? GameLaunchContext.ActiveSaveSlotName
                : GameLaunchContext.DefaultSaveSlotName;

            string levelLabel = _currentLoreEntry != null && !string.IsNullOrWhiteSpace(_currentLoreEntry.LevelName)
                ? $"{_currentLoreEntry.LevelId} - {_currentLoreEntry.LevelName}"
                : (_currentLevelDto != null ? _currentLevelDto.LevelId : "LV01");
            SaveToSlot(targetSlot, $"Lưu nhanh — {levelLabel}", isAutosave: false, showFeedback: true);
        }

        private void SaveToSlot(string slotId, string displayName, bool isAutosave, bool showFeedback)
        {
            if (_session == null || _session.CurrentLevel == null || string.IsNullOrWhiteSpace(slotId))
            {
                return;
            }

            try
            {
                _session.SaveGame(slotId);
                bool hasRadio = HasEffectiveRadio();
                GameLaunchContext.SaveRadioStateForSlot(slotId, hasRadio);
                if (!isAutosave)
                {
                    GameLaunchContext.ActiveSaveSlotName = slotId;
                }

                string levelId = _session.CurrentLevel.LevelId;
                string levelDisplay = _currentLoreEntry != null && !string.IsNullOrWhiteSpace(_currentLoreEntry.LevelName)
                    ? $"{levelId} // {_currentLoreEntry.LevelName}"
                    : $"{levelId} // {_session.CurrentLevel.LevelName}";

                if (_slotRegistry != null)
                {
                    _slotRegistry.SaveSlotMetadata(new SaveSlotMeta
                    {
                        SlotId = slotId,
                        DisplayName = string.IsNullOrWhiteSpace(displayName) ? slotId : displayName.Trim(),
                        LevelId = levelId,
                        LevelDisplayName = levelDisplay,
                        RemainingSeconds = _session.RemainingTime,
                        SavedAtIso = DateTime.UtcNow.ToString("O"),
                        HasAcquiredRadio = hasRadio,
                        HackedLevelIds = new List<string>(GameLaunchContext.HackedLevelIds),
                        HackedRoom1Guide = GameLaunchContext.HackedRoom1Guide,
                        IsAutosave = isAutosave
                    });
                }

                if (showFeedback && _hudView != null)
                {
                    string msg = $"Đã lưu hồ sơ \"{displayName}\" thành công!";
                    _hudView.ShowPauseStatus(msg);
                    if (_hudView.SaveSlotMenuModal != null && _hudView.SaveSlotMenuModal.IsOpen)
                    {
                        _hudView.SaveSlotMenuModal.RefreshList();
                        _hudView.SaveSlotMenuModal.ShowStatusMessage(msg, isError: false);
                    }
                }
            }
            catch (SaveCorruptedException ex)
            {
                if (showFeedback && _hudView != null)
                {
                    string err = $"Lỗi lưu game: {ex.Message}";
                    _hudView.ShowPauseStatus(err);
                    if (_hudView.SaveSlotMenuModal != null && _hudView.SaveSlotMenuModal.IsOpen)
                    {
                        _hudView.SaveSlotMenuModal.ShowStatusMessage(err, isError: true);
                    }
                }
            }
        }

        private void PerformSilentAutosave()
        {
            if (_session == null || _session.CurrentLevel == null)
            {
                return;
            }

            string levelId = _session.CurrentLevel.LevelId;
            if (string.Equals(levelId, "LV01", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            string levelName = _currentLoreEntry != null && !string.IsNullOrWhiteSpace(_currentLoreEntry.LevelName)
                ? _currentLoreEntry.LevelName
                : _session.CurrentLevel.LevelName;
            SaveToSlot(GameLaunchContext.AutosaveSlotName, $"Tự động lưu — {levelId}: {levelName}", isAutosave: true, showFeedback: false);
        }

        private void HandleSaveNewSlotRequested(string customName)
        {
            if (_slotRegistry == null)
            {
                return;
            }

            string slotId = _slotRegistry.BuildNewSlotId(customName);
            SaveToSlot(slotId, customName, isAutosave: false, showFeedback: true);
        }

        private void HandleOverwriteSlotRequested(string slotId, string displayName)
        {
            SaveToSlot(slotId, displayName, isAutosave: false, showFeedback: true);
        }

        private void HandleLoadSlotRequested(string slotId)
        {
            if (_hudView != null && _hudView.SaveSlotMenuModal != null && _hudView.SaveSlotMenuModal.IsOpen)
            {
                _hudView.SaveSlotMenuModal.Close();
            }

            LoadFromSaveSlot(slotId);
        }

        private void HandleDeleteSlotRequested(string slotId)
        {
            if (_slotRegistry != null)
            {
                _slotRegistry.DeleteSlot(slotId);
            }

            if (_hudView != null && _hudView.SaveSlotMenuModal != null)
            {
                _hudView.SaveSlotMenuModal.RefreshList();
                _hudView.SaveSlotMenuModal.ShowStatusMessage($"Đã xóa bản lưu '{slotId}'.", isError: false);
            }
        }

        private void LoadFromSaveSlot(string slotName, bool holdStart = false)
        {
            try
            {
                if (!_saveManager.Exists(slotName))
                {
                    if (_hudView != null)
                    {
                        _hudView.ShowPauseStatus("Chưa có file lưu để tải.");
                    }

                    if (_session.CurrentLevel == null)
                    {
                        StartLevel("LV01", holdStart);
                    }

                    return;
                }

                _isAwaitingAirlockWalkthrough = false;
                _isAwaitingFinalChamberEntry = false;
                _isJournalOpen = false;
                _isInspectModalOpen = false;
                _isNearClueBoard = false;
                _pendingNextLevelDto = null;
                _pendingNextContainer = null;
                if (_hudView != null)
                {
                    _hudView.SetSuppressVictoryOverlay(false);
                }

                if (_feedbackMediator != null)
                {
                    _feedbackMediator.ResetSessionTracking();
                }

                GameSaveDto preview = _saveManager.Load(slotName);
                SaveSlotMeta slotMeta = _slotRegistry != null ? _slotRegistry.TryLoadSlotMeta(slotName) : null;
                GameLaunchContext.ResetSessionProgress();
                GameLaunchContext.ActiveSaveSlotName = slotName;
                if (slotMeta != null)
                {
                    GameLaunchContext.HasAcquiredRadio = slotMeta.HasAcquiredRadio ||
                        !string.Equals(preview.LevelId, "LV01", StringComparison.OrdinalIgnoreCase);
                    GameLaunchContext.HackedRoom1Guide = slotMeta.HackedRoom1Guide;
                    if (slotMeta.HackedLevelIds != null)
                    {
                        for (int i = 0; i < slotMeta.HackedLevelIds.Count; i++)
                        {
                            GameLaunchContext.MarkLevelHacked(slotMeta.HackedLevelIds[i]);
                        }
                    }
                }
                else
                {
                    GameLaunchContext.HasAcquiredRadio = GameLaunchContext.LoadRadioStateForSlot(slotName, preview.LevelId, preview.StepCount);
                }
                _currentLevelDto = _levelLoader.LoadLevel(preview.LevelId);
                ResetCachedViews();
                _sceneContainer = _levelBuilder.BuildLevel(_currentLevelDto, PlayerTransform);
                CacheAndInitializeViews(_currentLevelDto);
                if (_inputAdapter != null)
                {
                    _inputAdapter.SetRoomWorldOrigin(_sceneContainer.WorldOrigin);
                }

                if (_lightingPreset != null)
                {
                    _lightingPreset.ApplyForLevel(_currentLevelDto.LevelId);
                }

                _suppressTransitionVfx = true;
                try
                {
                    if (!_session.LoadGame(slotName))
                    {
                        if (_hudView != null)
                        {
                            _hudView.ShowPauseStatus("Không thể tải file lưu.");
                        }

                        return;
                    }
                }
                finally
                {
                    _suppressTransitionVfx = false;
                }

                Vector3 restoredWorldPos = _sceneContainer.WorldOrigin + _session.CurrentPlayerPosition.ToUnityVector3();
                if (_playerRig != null)
                {
                    _playerRig.TeleportSafely(restoredWorldPos);
                }
                else if (_levelBuilder != null)
                {
                    _levelBuilder.TeleportPlayerSafely(PlayerTransform, restoredWorldPos);
                }

                _currentDroneDifficulty = ResolveCurrentDifficulty(_currentLevelDto);
                ApplyCursorAndMovementState(!holdStart && _session.CurrentStateType == GameStateType.Playing);
                SyncAllViewsImmediate();
                UpdateLoreAndJournal(_currentLevelDto, _sceneContainer);
                UpdateHudHeaderAndStrategies();
                UpdateObjectiveTracker();
                if (_hudView != null)
                {
                    _hudView.ShowPauseStatus("Đã tải tiến trình thành công!");
                }

                if (!holdStart)
                {
                    PublishCurrentSectorEntered();
                }
            }
            catch (Exception ex) when (ex is SaveCorruptedException || ex is InvalidLevelDataException)
            {
                Debug.LogError($"[GameplayController] Loi tai Save '{slotName}': {ex.Message}");
                if (_hudView != null)
                {
                    _hudView.ShowPauseStatus($"Không thể tải file lưu: {ex.Message}");
                }

                if (_session?.CurrentLevel == null)
                {
                    StartLevel("LV01", holdStart);
                }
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
                LevelDataDto nextDto = _levelLoader.LoadLevel(nextId);
                LevelLoreEntry nextLore = LevelLoreReader.ReadForLevel(GameLaunchContext.LevelsDirectory, nextDto);
                LoadingInfo info = new LoadingInfo
                {
                    LevelId = nextId,
                    ChapterTitle = $"{nextDto.LevelId}: {(!string.IsNullOrWhiteSpace(nextLore.LevelName) ? nextLore.LevelName : nextDto.LevelName)}",
                    LoreTitle = nextLore.LoreTitle,
                    LoreText = nextLore.LoreText
                };

                SceneTransitionService.EnsureInstance().RunSectorTransition(
                    info,
                    buildWork: () => StartLevel(nextId, holdStart: true),
                    onReadyToStart: () =>
                    {
                        PerformSilentAutosave();
                        BeginPreparedSession();
                    });
            }
            else
            {
                ReturnToMainMenu();
            }
        }

        private void ReturnToMainMenu()
        {
            AdminModeService.ResetRuntimeToggles();
            if (_playerRig != null)
            {
                _playerRig.SetNoClipEnabled(false);
                _playerRig.SetAdminSpeedMultiplier(1f);
            }

            _session?.ReturnToMainMenu();
            if (_audioManager != null)
            {
                _audioManager.UpdateHeartbeat(999f, false);
                _audioManager.SetTensionMode(false);
            }

            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(GameLaunchContext.MainMenuSceneName);
        }

        private void HandleResumeClicked()
        {
            if (_isAwaitingAirlockWalkthrough || _isAwaitingFinalChamberEntry)
            {
                if (_hudView != null)
                {
                    _hudView.OnGameStateChanged(GameStateType.Playing);
                }
                ApplyCursorAndMovementState(true);
                return;
            }

            _session?.Resume();
        }

        private void HandleLoadDefaultSlot()
        {
            SaveSlotEntry latest = _slotRegistry != null ? _slotRegistry.GetMostRecentValidSlot() : null;
            string slotId = latest != null ? latest.SlotId : GameLaunchContext.DefaultSaveSlotName;
            LoadFromSaveSlot(slotId);
        }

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
            if (_hudView != null)
            {
                _hudView.SetStrategyLabels(_currentDroneDifficulty.ToString(), _session.ScoringStrategyName);
                _hudView.ShowPauseStatus($"Drone AI -> {_currentDroneDifficulty}");
            }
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
            if (_hudView != null)
            {
                string vnLaw = isStandard ? "Thưởng thời gian" : "Chuẩn";
                _hudView.SetStrategyLabels(_currentDroneDifficulty.ToString(), _session.ScoringStrategyName);
                _hudView.ShowPauseStatus($"Chế độ luật -> {vnLaw}");
            }
        }

        private void UpdateHudHeaderAndStrategies()
        {
            if (_session?.CurrentLevel == null || _hudView == null)
            {
                return;
            }

            string displayName = _currentLoreEntry != null && !string.IsNullOrWhiteSpace(_currentLoreEntry.LevelName)
                ? _currentLoreEntry.LevelName
                : _session.CurrentLevel.LevelName;
            _hudView.SetLevelHeader(_session.CurrentLevel.LevelId, displayName, HasNextLevel());
            _hudView.SetStrategyLabels(_currentDroneDifficulty.ToString(), _session.ScoringStrategyName);
        }

        private bool HasNextLevel()
        {
            string currentId = _session?.CurrentLevel != null
                ? _session.CurrentLevel.LevelId
                : (_currentLevelDto != null ? _currentLevelDto.LevelId : string.Empty);
            return !string.IsNullOrEmpty(GetNextLevelId(currentId));
        }

        private void ApplyCursorAndMovementState(bool isPlaying)
        {
            Time.timeScale = isPlaying ? 1f : 0f;
            if (_playerRig != null)
            {
                _playerRig.SetMovementEnabled(isPlaying);
            }
            else
            {
                Cursor.lockState = isPlaying ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !isPlaying;
            }
        }

        private DroneDifficulty ResolveCurrentDifficulty(LevelDataDto dto)
        {
            if (_session != null && _session.Drones.Count > 0)
            {
                for (int i = 0; i < _session.Drones.Count; i++)
                {
                    if (_session.Drones[i].Difficulty == DroneDifficulty.Hard)
                    {
                        return DroneDifficulty.Hard;
                    }
                }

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
                _inputAdapter = GetComponent<UnityInputAdapter>();
                if (_inputAdapter == null) _inputAdapter = FindFirstObjectByType<UnityInputAdapter>();
            }

            if (_levelBuilder == null)
            {
                _levelBuilder = GetComponent<LevelSceneBuilder>();
                if (_levelBuilder == null) _levelBuilder = FindFirstObjectByType<LevelSceneBuilder>();
            }

            if (_vfxPool == null)
            {
                _vfxPool = GetComponent<VfxPool>();
                if (_vfxPool == null) _vfxPool = FindFirstObjectByType<VfxPool>();
            }

            if (AudioManager.Instance != null)
            {
                _audioManager = AudioManager.Instance;
            }
            else if (_audioManager == null)
            {
                _audioManager = FindFirstObjectByType<AudioManager>();
            }

            if (_hudView == null)
            {
                _hudView = GetComponent<HudView>();
                if (_hudView == null) _hudView = FindFirstObjectByType<HudView>();
            }

            if (_playerRig == null)
            {
                _playerRig = FindFirstObjectByType<PlayerRigController>();
            }

            if (_feedbackMediator == null)
            {
                _feedbackMediator = GetComponent<GameplayFeedbackMediator>();
                if (_feedbackMediator == null) _feedbackMediator = FindFirstObjectByType<GameplayFeedbackMediator>();
                if (_feedbackMediator == null) _feedbackMediator = gameObject.AddComponent<GameplayFeedbackMediator>();
            }

            if (_gameFeelController == null)
            {
                _gameFeelController = GetComponent<GameFeelController>();
                if (_gameFeelController == null) _gameFeelController = FindFirstObjectByType<GameFeelController>();
                if (_gameFeelController == null) _gameFeelController = gameObject.AddComponent<GameFeelController>();
            }

            _gameFeelController.BindMediator(_feedbackMediator);

            if (_lightingPreset == null)
            {
                _lightingPreset = GetComponent<FacilityLightingPreset>();
                if (_lightingPreset == null) _lightingPreset = FindFirstObjectByType<FacilityLightingPreset>();
                if (_lightingPreset == null) _lightingPreset = gameObject.AddComponent<FacilityLightingPreset>();
            }

            if (_radioCommsView == null)
            {
                _radioCommsView = GetComponentInChildren<RadioCommsView>(includeInactive: true);
                if (_radioCommsView == null) _radioCommsView = FindFirstObjectByType<RadioCommsView>();
                if (_radioCommsView == null) _radioCommsView = gameObject.AddComponent<RadioCommsView>();
            }

            if (_toastView == null)
            {
                _toastView = GetComponentInChildren<ToastView>(includeInactive: true);
                if (_toastView == null) _toastView = FindFirstObjectByType<ToastView>();
                if (_toastView == null) _toastView = gameObject.AddComponent<ToastView>();
            }

            if (_hudView != null)
            {
                _hudView.BindFeedbackModules(_radioCommsView, _toastView);
            }

            _companionDirector = new CompanionDirector(
                _radioCommsView,
                (speaker, msg) =>
                {
                    if (_hudView != null)
                    {
                        _hudView.AppendKaiLog(speaker, msg);
                    }
                });

            _targetPingVfx = GetComponentInChildren<CompanionTargetPingVfx>(includeInactive: true);
            if (_targetPingVfx == null)
            {
                _targetPingVfx = gameObject.AddComponent<CompanionTargetPingVfx>();
            }

            if (_inputAdapter != null)
            {
                if (_playerRig != null)
                {
                    _inputAdapter.SetPlayerTransform(_playerRig.PlayerRoot);
                }
                else
                {
                    CharacterController fallbackCc = FindFirstObjectByType<CharacterController>();
                    if (fallbackCc != null)
                    {
                        _inputAdapter.SetPlayerTransform(fallbackCc.transform);
                    }
                }
            }
        }

        private void InitializeServices()
        {
            _levelLoader = new JsonLevelLoader(GameLaunchContext.LevelsDirectory, GameLaunchContext.ConfigFilePath);
            _saveManager = new JsonSaveManager(GameLaunchContext.SavesDirectory);
            _slotRegistry = new SaveSlotRegistry(GameLaunchContext.SavesDirectory);
            _availableLevelIds = _levelLoader.GetAvailableLevelIds();

            _session = new GameSession(_inputAdapter, _levelLoader, _saveManager, highScoreStorage: null);
            _session.SubscribeHudObserver(this);

            if (_hudView != null)
            {
                _session.SubscribeHudObserver(_hudView);
            }

            if (_feedbackMediator != null)
            {
                _session.SubscribeHudObserver(_feedbackMediator);
                _session.SubscribeAudioObserver(_feedbackMediator);
            }

            if (_audioManager != null)
            {
                _session.SubscribeAudioObserver(_audioManager);
            }

            if (_hudView != null)
            {
                _hudView.BindServices(_audioManager, _inputAdapter);
            }
        }

        private void SubscribeEvents()
        {
            if (_hudView != null)
            {
                _hudView.OnResumeClicked += HandleResumeClicked;
                _hudView.OnSaveClicked += SaveCurrentGame;
                _hudView.OnLoadClicked += HandleLoadDefaultSlot;
                _hudView.OnRestartClicked += HandleRestartCurrentLevel;
                _hudView.OnNextLevelClicked += LoadNextLevel;
                _hudView.OnMainMenuClicked += ReturnToMainMenu;
                _hudView.OnToggleDroneAiClicked += HandleToggleDroneAiClicked;
                _hudView.OnToggleScoringClicked += HandleToggleScoringClicked;
                _hudView.OnCloseJournalClicked += CloseJournalFromButton;
                _hudView.OnSaveNewSlotRequested += HandleSaveNewSlotRequested;
                _hudView.OnOverwriteSlotRequested += HandleOverwriteSlotRequested;
                _hudView.OnLoadSlotRequested += HandleLoadSlotRequested;
                _hudView.OnDeleteSlotRequested += HandleDeleteSlotRequested;

                if (_hudView.ClueInspectOverlay != null)
                {
                    _hudView.ClueInspectOverlay.OnClosed += HandleInspectModalClosed;
                }

                if (_hudView.ComputerHologramModal != null)
                {
                    _hudView.ComputerHologramModal.OnClosed += HandleComputerHologramClosed;
                }

                if (_hudView.AdminConsoleOverlay != null)
                {
                    AdminConsoleOverlay admin = _hudView.AdminConsoleOverlay;
                    admin.OnTeleportLevelRequested += HandleAdminTeleportLevel;
                    admin.OnNextLevelRequested += HandleAdminNextLevel;
                    admin.OnRestartLevelRequested += HandleAdminRestartLevel;
                    admin.OnSolveAndUnlockDoorRequested += HandleAdminSolveAndUnlockDoor;
                    admin.OnGiveAllKeycardsRequested += HandleAdminGiveAllKeycards;
                    admin.OnUnlockAllDataRequested += HandleAdminUnlockAllData;
                    admin.OnGodModeToggled += HandleAdminGodModeToggled;
                    admin.OnFreezeTimerToggled += HandleAdminFreezeTimerToggled;
                    admin.OnAddTimeRequested += HandleAdminAddTime;
                    admin.OnToggleDroneStrategyRequested += HandleAdminToggleDroneStrategy;
                    admin.OnToggleScoringStrategyRequested += HandleAdminToggleScoringStrategy;
                    admin.OnNoClipToggled += HandleAdminNoClipToggled;
                    admin.OnSpeedSelected += HandleAdminSpeedSelected;
                    admin.OnHideHudToggled += HandleAdminHideHudToggled;
                    admin.OnReloadLoreRequested += HandleAdminReloadLore;
                    admin.OnTelemetryToggled += HandleAdminTelemetryToggled;
                    admin.OnClosed += HandleAdminConsoleClosed;
                }
            }

            if (_playerRig != null)
            {
                _playerRig.OnViewModeChanged += HandleViewModeChanged;
                _playerRig.OnFlashlightToggled += HandleFlashlightToggled;
            }
        }

        private void UnsubscribeEvents()
        {
            if (_hudView != null)
            {
                _hudView.OnResumeClicked -= HandleResumeClicked;
                _hudView.OnSaveClicked -= SaveCurrentGame;
                _hudView.OnLoadClicked -= HandleLoadDefaultSlot;
                _hudView.OnRestartClicked -= HandleRestartCurrentLevel;
                _hudView.OnNextLevelClicked -= LoadNextLevel;
                _hudView.OnMainMenuClicked -= ReturnToMainMenu;
                _hudView.OnToggleDroneAiClicked -= HandleToggleDroneAiClicked;
                _hudView.OnToggleScoringClicked -= HandleToggleScoringClicked;
                _hudView.OnCloseJournalClicked -= CloseJournalFromButton;
                _hudView.OnSaveNewSlotRequested -= HandleSaveNewSlotRequested;
                _hudView.OnOverwriteSlotRequested -= HandleOverwriteSlotRequested;
                _hudView.OnLoadSlotRequested -= HandleLoadSlotRequested;
                _hudView.OnDeleteSlotRequested -= HandleDeleteSlotRequested;

                if (_hudView.ClueInspectOverlay != null)
                {
                    _hudView.ClueInspectOverlay.OnClosed -= HandleInspectModalClosed;
                }

                if (_hudView.ComputerHologramModal != null)
                {
                    _hudView.ComputerHologramModal.OnClosed -= HandleComputerHologramClosed;
                }

                if (_hudView.AdminConsoleOverlay != null)
                {
                    AdminConsoleOverlay admin = _hudView.AdminConsoleOverlay;
                    admin.OnTeleportLevelRequested -= HandleAdminTeleportLevel;
                    admin.OnNextLevelRequested -= HandleAdminNextLevel;
                    admin.OnRestartLevelRequested -= HandleAdminRestartLevel;
                    admin.OnSolveAndUnlockDoorRequested -= HandleAdminSolveAndUnlockDoor;
                    admin.OnGiveAllKeycardsRequested -= HandleAdminGiveAllKeycards;
                    admin.OnUnlockAllDataRequested -= HandleAdminUnlockAllData;
                    admin.OnGodModeToggled -= HandleAdminGodModeToggled;
                    admin.OnFreezeTimerToggled -= HandleAdminFreezeTimerToggled;
                    admin.OnAddTimeRequested -= HandleAdminAddTime;
                    admin.OnToggleDroneStrategyRequested -= HandleAdminToggleDroneStrategy;
                    admin.OnToggleScoringStrategyRequested -= HandleAdminToggleScoringStrategy;
                    admin.OnNoClipToggled -= HandleAdminNoClipToggled;
                    admin.OnSpeedSelected -= HandleAdminSpeedSelected;
                    admin.OnHideHudToggled -= HandleAdminHideHudToggled;
                    admin.OnReloadLoreRequested -= HandleAdminReloadLore;
                    admin.OnTelemetryToggled -= HandleAdminTelemetryToggled;
                    admin.OnClosed -= HandleAdminConsoleClosed;
                }
            }

            if (_playerRig != null)
            {
                _playerRig.OnViewModeChanged -= HandleViewModeChanged;
                _playerRig.OnFlashlightToggled -= HandleFlashlightToggled;
            }
        }

        private void HandleViewModeChanged(PlayerViewMode mode)
        {
            if (_feedbackMediator != null)
            {
                _feedbackMediator.PublishViewModeChanged(mode);
            }

            UpdateObjectiveTracker();
        }

        private void HandleFlashlightToggled(bool isOn)
        {
            UpdateObjectiveTracker();
        }

        private void ShowHudToast(string message, ToastKind kind = ToastKind.Info, string replaceTag = null)
        {
            if (_toastView != null && !string.IsNullOrWhiteSpace(message))
            {
                _toastView.ShowToast(message, kind, replaceTag);
            }
        }

        private string ResolveKeycardDisplayName(string keycardId)
        {
            if (string.IsNullOrWhiteSpace(keycardId))
            {
                return string.Empty;
            }

            if (_currentLevelDto != null && _currentLevelDto.Keycards != null)
            {
                for (int i = 0; i < _currentLevelDto.Keycards.Count; i++)
                {
                    KeycardConfigDto kc = _currentLevelDto.Keycards[i];
                    if (kc != null &&
                        string.Equals(kc.Id, keycardId, StringComparison.OrdinalIgnoreCase) &&
                        !string.IsNullOrWhiteSpace(kc.DisplayName))
                    {
                        return $"{kc.DisplayName} ({kc.Id})";
                    }
                }
            }

            return keycardId;
        }

        private bool HandleAdminHotkeysAndPanel()
        {
            if (!AdminModeService.IsAdminEnabled || Keyboard.current == null || _hudView == null)
            {
                return false;
            }

            AdminConsoleOverlay admin = _hudView.AdminConsoleOverlay;
            if (admin == null)
            {
                return false;
            }

            if (Keyboard.current.f1Key.wasPressedThisFrame)
            {
                if (admin.IsOpen)
                {
                    admin.Close();
                }
                else
                {
                    RefreshAdminConsole();
                    admin.Open();
                    ApplyCursorAndMovementState(false);
                }
                return true;
            }

            if (Keyboard.current.f2Key.wasPressedThisFrame)
            {
                HandleAdminNoClipToggled(!AdminModeService.IsNoClipEnabled);
                return false;
            }

            if (Keyboard.current.f3Key.wasPressedThisFrame)
            {
                HandleAdminHideHudToggled(!AdminModeService.IsHudHiddenForCapture);
                return false;
            }

            if (admin.IsOpen)
            {
                if (Keyboard.current.escapeKey.wasPressedThisFrame)
                {
                    admin.Close();
                }
                return true;
            }

            return false;
        }

        private void HandleAdminConsoleClosed()
        {
            bool isPlayingNow = !_isJournalOpen &&
                                !_isInspectModalOpen &&
                                !_isComputerHologramOpen &&
                                ((_session != null && _session.CurrentStateType == GameStateType.Playing) ||
                                 _isAwaitingAirlockWalkthrough ||
                                 _isAwaitingFinalChamberEntry);
            ApplyCursorAndMovementState(isPlayingNow);
        }

        private void RefreshAdminConsole()
        {
            if (_hudView == null || _hudView.AdminConsoleOverlay == null)
            {
                return;
            }

            string levelId = _currentLevelDto != null ? _currentLevelDto.LevelId : GameLaunchContext.SelectedLevelId;
            string scoring = _session != null ? _session.ScoringStrategyName : "StandardScoringStrategy";
            _hudView.AdminConsoleOverlay.RefreshStates(levelId, _currentDroneDifficulty.ToString(), scoring);
        }

        private void UpdateAdminTelemetry()
        {
            if (Time.unscaledDeltaTime > 0.0001f)
            {
                float instantFps = 1f / Time.unscaledDeltaTime;
                _smoothedFps = Mathf.Lerp(_smoothedFps, instantFps, 0.12f);
            }

            if (!AdminModeService.IsTelemetryVisible || _hudView == null || _hudView.AdminConsoleOverlay == null)
            {
                return;
            }

            if (Time.unscaledTime < _nextTelemetryUpdateTime)
            {
                return;
            }
            _nextTelemetryUpdateTime = Time.unscaledTime + 0.2f;

            Vector3 p = PlayerTransform != null ? PlayerTransform.position : Vector3.zero;
            string sector = _currentLevelDto != null ? _currentLevelDto.LevelId : "--";
            string state = _session != null ? _session.CurrentStateType.ToString() : "None";
            string droneFsm = "None";
            if (_session != null && _session.Drones.Count > 0)
            {
                droneFsm = _session.Drones[0].CurrentState.ToString();
            }
            string scoreShort = _session != null && string.Equals(_session.ScoringStrategyName, "TimeBonusScoringStrategy", StringComparison.Ordinal)
                ? "TimeBonus"
                : "Standard";

            string text =
                $"FPS: {Mathf.RoundToInt(_smoothedFps)}  |  Sector: {sector}\n" +
                $"Pos: ({p.x:F1}, {p.y:F1}, {p.z:F1})\n" +
                $"State: {state}  |  Drone: {droneFsm}\n" +
                $"AI: {_currentDroneDifficulty}  |  Rule: {scoreShort}";
            _hudView.AdminConsoleOverlay.UpdateTelemetry(text);
        }

        private void HandleAdminTeleportLevel(string levelId)
        {
            if (_hudView != null && _hudView.AdminConsoleOverlay != null && _hudView.AdminConsoleOverlay.IsOpen)
            {
                _hudView.AdminConsoleOverlay.Close();
            }

            StartLevel(levelId);
            if (_playerRig != null)
            {
                _playerRig.SetNoClipEnabled(AdminModeService.IsNoClipEnabled);
                _playerRig.SetAdminSpeedMultiplier(AdminModeService.SpeedMultiplier);
            }
            RefreshAdminConsole();
            ShowHudToast($"[ADMIN] Dịch chuyển tới {levelId}", ToastKind.Info, "ADMIN_ACTION");
        }

        private void HandleAdminNextLevel()
        {
            if (_hudView != null && _hudView.AdminConsoleOverlay != null && _hudView.AdminConsoleOverlay.IsOpen)
            {
                _hudView.AdminConsoleOverlay.Close();
            }
            LoadNextLevel();
        }

        private void HandleAdminRestartLevel()
        {
            if (_hudView != null && _hudView.AdminConsoleOverlay != null && _hudView.AdminConsoleOverlay.IsOpen)
            {
                _hudView.AdminConsoleOverlay.Close();
            }
            HandleRestartCurrentLevel();
        }

        private void HandleAdminSolveAndUnlockDoor()
        {
            RoomLevel room = _session != null ? _session.CurrentLevel : null;
            if (room == null)
            {
                return;
            }

            for (int i = 0; i < room.ShapeSlots.Count; i++)
            {
                ShapeSlot slot = room.ShapeSlots[i];
                int guard = 0;
                while (!slot.IsMatched && guard < 6)
                {
                    slot.CycleNext();
                    guard++;
                }

                if (i < _shapeViews.Count && _shapeViews[i] != null)
                {
                    _shapeViews[i].SetShape(slot.CurrentShape);
                }
            }

            bool unlockedNow = room.Door.Unlock();
            if (_levelBuilder != null)
            {
                _levelBuilder.RefreshLockMatchVisuals(room);
            }

            SyncShapeHoldersMatchState(room);
            RefreshAllAtmLiveSlotReadouts(room);
            UpdateObjectiveTracker();

            if (unlockedNow || (_doorView != null && !_doorView.IsUnlocked))
            {
                if (_audioManager != null)
                {
                    _audioManager.OnPlayAudio(AudioEventType.DoorUnlocked);
                }
                OnDoorUnlocked();
            }

            ShowHudToast("[ADMIN] Đã khớp toàn bộ khóa & mở cửa thoát hiểm!", ToastKind.Success, "ADMIN_ACTION");
        }

        private void HandleAdminGiveAllKeycards()
        {
            RoomLevel room = _session != null ? _session.CurrentLevel : null;
            if (room == null)
            {
                return;
            }

            int added = 0;
            for (int i = 0; i < room.Keycards.Count; i++)
            {
                KeycardItem kc = room.Keycards[i];
                if (kc != null && room.TryCollectKeycard(kc.Id))
                {
                    added++;
                }

                if (kc != null && _keycardViews.TryGetValue(kc.Id, out KeycardView kv) && kv != null)
                {
                    kv.SetCollected(true);
                }
            }

            if (_hudView != null)
            {
                _hudView.OnInventoryChanged(room.Inventory.GetOwnedKeycardIds());
            }

            UpdateObjectiveTracker();
            ShowHudToast(
                added > 0 ? $"[ADMIN] Đã cấp {added} thẻ từ của phân khu!" : "[ADMIN] Bạn đã sở hữu tất cả thẻ từ!",
                ToastKind.Keycard,
                "ADMIN_ACTION");
        }

        private void HandleAdminUnlockAllData()
        {
            GameLaunchContext.HasAcquiredRadio = true;
            for (int i = 1; i <= 10; i++)
            {
                GameLaunchContext.MarkLevelHacked($"LV{i:00}");
            }

            if (_walkieTalkieView != null)
            {
                _walkieTalkieView.SetCollectedImmediate(true);
            }

            if (_hackableComputerView != null)
            {
                _hackableComputerView.SetHacked(true);
            }

            SyncRadioStateToSystems();
            UpdateObjectiveTracker();
            ShowHudToast("[ADMIN] Đã bật Bộ đàm + Hack toàn bộ 10/10 phân khu!", ToastKind.Success, "ADMIN_ACTION");
        }

        private void HandleAdminGodModeToggled(bool enabled)
        {
            AdminModeService.IsGodModeEnabled = enabled;
            RefreshAdminConsole();
            ShowHudToast(enabled ? "[ADMIN] Bật Bất Tử (Laser + Drone)" : "[ADMIN] Tắt Bất Tử", ToastKind.Warning, "ADMIN_ACTION");
        }

        private void HandleAdminFreezeTimerToggled(bool enabled)
        {
            AdminModeService.IsTimerFrozen = enabled;
            RefreshAdminConsole();
            ShowHudToast(enabled ? "[ADMIN] Đã đóng băng đồng hồ" : "[ADMIN] Đã tiếp tục đồng hồ", ToastKind.Info, "ADMIN_ACTION");
        }

        private void HandleAdminAddTime(float seconds)
        {
            if (_session == null || _session.RuleEngine == null)
            {
                return;
            }

            _session.RuleEngine.RestoreState(_session.RemainingTime + seconds, _session.Score, _session.StepCount);
            if (_hudView != null)
            {
                _hudView.OnTimerChanged(_session.RemainingTime);
            }
            ShowHudToast($"[ADMIN] Đã cộng thêm +{Mathf.RoundToInt(seconds)} giây!", ToastKind.Success, "ADMIN_ACTION");
        }

        private void HandleAdminToggleDroneStrategy()
        {
            HandleToggleDroneAiClicked();
            RefreshAdminConsole();
            ShowHudToast($"[ADMIN] Drone AI → {_currentDroneDifficulty}", ToastKind.Info, "ADMIN_ACTION");
        }

        private void HandleAdminToggleScoringStrategy()
        {
            HandleToggleScoringClicked();
            RefreshAdminConsole();
            string shortScore = _session != null && string.Equals(_session.ScoringStrategyName, "TimeBonusScoringStrategy", StringComparison.Ordinal)
                ? "TimeBonus"
                : "Standard";
            ShowHudToast($"[ADMIN] Chế độ tính điểm → {shortScore}", ToastKind.Info, "ADMIN_ACTION");
        }

        private void HandleAdminNoClipToggled(bool enabled)
        {
            AdminModeService.IsNoClipEnabled = enabled;
            if (_playerRig != null)
            {
                _playerRig.SetNoClipEnabled(enabled);
            }
            RefreshAdminConsole();
            ShowHudToast(enabled ? "[ADMIN] Bật NoClip / Bay Tự Do [F2]" : "[ADMIN] Tắt NoClip [F2]", ToastKind.Warning, "ADMIN_ACTION");
        }

        private void HandleAdminSpeedSelected(float multiplier)
        {
            AdminModeService.SpeedMultiplier = multiplier;
            if (_playerRig != null)
            {
                _playerRig.SetAdminSpeedMultiplier(multiplier);
            }
            RefreshAdminConsole();
            ShowHudToast($"[ADMIN] Tốc độ di chuyển: {multiplier:0.#}×", ToastKind.Info, "ADMIN_ACTION");
        }

        private void HandleAdminHideHudToggled(bool hidden)
        {
            if (_hudView != null)
            {
                _hudView.SetCaptureHideHud(hidden);
            }
            RefreshAdminConsole();
            if (!hidden)
            {
                ShowHudToast("[ADMIN] Đã hiện lại HUD [F3]", ToastKind.Info, "ADMIN_ACTION");
            }
        }

        private void HandleAdminReloadLore()
        {
            GameTextCatalog.ForceReload();
            if (_currentLevelDto != null && _sceneContainer != null)
            {
                UpdateLoreAndJournal(_currentLevelDto, _sceneContainer);
                UpdateHudHeaderAndStrategies();
            }
            ShowHudToast("Đã nạp lại GAME_LORE_AND_DIALOGUE.json!", ToastKind.Success, "ADMIN_ACTION");
        }

        private void HandleAdminTelemetryToggled(bool visible)
        {
            AdminModeService.IsTelemetryVisible = visible;
            _nextTelemetryUpdateTime = 0f;
            RefreshAdminConsole();
        }
    }
}
