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
        private const float LockedDoorBumpRange = 1.65f;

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

        private readonly Dictionary<string, AtmView> _atmViews = new Dictionary<string, AtmView>(StringComparer.Ordinal);
        private readonly List<ShapeHolderView> _shapeViews = new List<ShapeHolderView>();
        private readonly Dictionary<string, KeycardView> _keycardViews = new Dictionary<string, KeycardView>(StringComparer.Ordinal);
        private readonly Dictionary<string, LaserView> _laserViews = new Dictionary<string, LaserView>(StringComparer.Ordinal);
        private readonly Dictionary<string, DroneView> _droneViews = new Dictionary<string, DroneView>(StringComparer.Ordinal);
        private DoorView _doorView;
        private ClueBoardView _clueBoardView;
        private WalkieTalkiePickupView _walkieTalkieView;
        private CompanionTargetPingVfx _targetPingVfx;
        private CompanionDirector _companionDirector;

        private DroneDifficulty _currentDroneDifficulty = DroneDifficulty.Easy;
        private bool _isJournalOpen;
        private bool _isInspectModalOpen;
        private bool _isNearClueBoard;
        private bool _isNearWalkieTalkie;
        private bool _suppressTransitionVfx;
        private bool _awaitingTransitionRelease;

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

            if (_hudView != null && _hudView.IsDeathOrGameOverVisible)
            {
                if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                {
                    HandleRestartCurrentLevel();
                }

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
                CheckAirlockWalkthroughTransition();
                return;
            }

            bool canLaserBefore = _session.RuleEngine.CanTriggerLaserPenalty;
            bool canDroneBefore = _session.RuleEngine.CanTriggerDronePenalty;
            int scoreBefore = _session.Score;
            int stepsBefore = _session.StepCount;

            if (_session.CurrentStateType == GameStateType.Playing)
            {
                if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame && _radioCommsView != null)
                {
                    _radioCommsView.DismissCurrentDialog();
                }

                if (!HasEffectiveRadio() && _inputAdapter.WasRawHintPressedThisFrame() && _companionDirector != null)
                {
                    _companionDirector.OnHintPressedWithoutRadio();
                }
            }

            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            _session.FixedUpdate(dt);

            if (_session.CurrentStateType == GameStateType.Playing)
            {
                EvaluateDeterministicFeedback(canLaserBefore, canDroneBefore, scoreBefore, stepsBefore);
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

            CheckAndNotifyNewlyMatchedLocks(room);

            if (!string.IsNullOrEmpty(_session.NearestAtmId))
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
                if (atmDevice != null && atmDevice.AffectedSlotIndices.Count > 1 && _feedbackMediator != null)
                {
                    _feedbackMediator.PublishMultiSlotLockTriggered(_session.NearestAtmId, atmDevice.AffectedSlotIndices);
                }

                AtmDevice atm = room.GetAtmEntityById(_session.NearestAtmId);
                if (_vfxPool != null && atm != null && _sceneContainer != null)
                {
                    _vfxPool.SpawnAt(_sceneContainer.WorldOrigin + atm.Position.ToUnityVector3() + Vector3.up * 1.1f);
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
            }
        }

        public void OnAtmProximityChanged(string atmId, bool isInRange, string promptMessage)
        {
            if (!string.IsNullOrEmpty(atmId) && _atmViews.TryGetValue(atmId, out AtmView atmView) && atmView != null)
            {
                bool isLocked = false;
                IAtmDevice atmDevice = _session?.CurrentLevel?.GetAtmById(atmId);
                if (atmDevice != null && _session != null && _session.CurrentLevel != null)
                {
                    isLocked = atmDevice.IsLocked && !_session.CurrentLevel.Inventory.HasKeycard(atmDevice.RequiredKeycardId);
                }

                atmView.SetHighlight(isInRange, promptMessage, isLocked);
                if (_hudView != null)
                {
                    _hudView.SetCrosshairTarget(isInRange, isLocked, isInRange ? promptMessage : string.Empty);
                }

                if (isInRange && _targetPingVfx != null)
                {
                    _targetPingVfx.ClearPingIfTarget(atmId);
                }

                if (!_suppressTransitionVfx && _companionDirector != null && HasEffectiveRadio())
                {
                    _companionDirector.OnAtmProximity(_session, atmId, isInRange, isLocked, atmDevice != null ? atmDevice.RequiredKeycardId : string.Empty);
                }
            }
            else if (!isInRange && !_isNearClueBoard && !_isNearWalkieTalkie && _hudView != null)
            {
                _hudView.SetCrosshairTarget(false, false, string.Empty);
            }
        }

        public void OnHintProvided(string hintMessage)
        {
            if (!_suppressTransitionVfx && _companionDirector != null)
            {
                string targetEntityId = _companionDirector.OnBfsHint(_session, hintMessage);
                TriggerCompanionPing(targetEntityId);
            }
        }

        public void OnDoorUnlocked()
        {
            if (_doorView != null)
            {
                _doorView.SetUnlocked(true, immediate: _suppressTransitionVfx);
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
                else if (!HasNextLevel())
                {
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
                    _hudView.OnHintProvided("ĐÃ MỞ KHÓA CỔNG! Hãy bước thẳng qua cửa để sang phân khu tiếp theo.");
                }

                ApplyCursorAndMovementState(true);
                return;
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
                bool isFinalLevel = string.Equals(_session.CurrentLevel?.LevelId, "LV10", StringComparison.OrdinalIgnoreCase);
                string epilogue = isFinalLevel ? FinalVictoryEpilogue : string.Empty;
                _hudView.SetVictorySummary(0, _session.RemainingTime, _session.StepCount, epilogue);
                if (_vfxPool != null && _sceneContainer != null && _sceneContainer.DoorInstance != null)
                {
                    _vfxPool.SpawnAt(_sceneContainer.DoorInstance.transform.position + new Vector3(0f, 1.6f, 0f));
                }
            }
            else if (newState == GameStateType.GameOver)
            {
                _hudView.SetGameOverSummary("Hết thời gian! Giao thức phong tỏa đã đóng kín phân khu.", 0);
            }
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

                        if (!_suppressTransitionVfx && _companionDirector != null)
                        {
                            int matchedSlots = 0;
                            for (int s = 0; s < room.ShapeSlots.Count; s++)
                            {
                                if (room.ShapeSlots[s].IsMatched) matchedSlots++;
                            }
                            _companionDirector.OnAtmMatched(atm.Color, matchedSlots, room.ShapeSlots.Count);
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

        private void EvaluateDeterministicFeedback(bool canLaserBefore, bool canDroneBefore, int scoreBefore, int stepsBefore)
        {
            if (_session == null)
            {
                return;
            }

            GameConfigDto cfg = _session.GameConfig;
            bool canLaserAfter = _session.RuleEngine.CanTriggerLaserPenalty;
            bool canDroneAfter = _session.RuleEngine.CanTriggerDronePenalty;

            if (canLaserBefore && !canLaserAfter)
            {
                if (_feedbackMediator != null)
                {
                    _feedbackMediator.PublishPenalty(PenaltyKind.LaserHit, cfg.LaserPenaltySeconds, cfg.LaserPenaltyScore);
                }

                if (_companionDirector != null)
                {
                    _companionDirector.OnLaserDeath();
                }

                if (_hudView != null)
                {
                    _hudView.ShowLaserDeathOverlay(
                        "Bạn đã chạm phải hàng rào tia Laser đang kích hoạt!",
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
                bool inRadioRange = radioDistXZ <= ClueBoardInteractRange;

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
                if (noActiveLock && _hudView != null) _hudView.SetCrosshairTarget(false, false, string.Empty);
            }

            if (_clueBoardView != null && _sceneContainer != null && _sceneContainer.ClueBoardInstance != null && noActiveLock)
            {
                Vector3 boardPos = _sceneContainer.ClueBoardInstance.transform.position;
                float distXZ = Vector2.Distance(new Vector2(playerPos.x, playerPos.z), new Vector2(boardPos.x, boardPos.z));
                bool inRange = distXZ <= ClueBoardInteractRange;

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

            if (_doorView != null && !_doorView.IsUnlocked && _sceneContainer != null && _sceneContainer.DoorInstance != null && noActiveLock && !_isNearClueBoard && !_isNearWalkieTalkie)
            {
                Vector3 doorPos = _sceneContainer.DoorInstance.transform.position;
                float doorDistXZ = Vector2.Distance(new Vector2(playerPos.x, playerPos.z), new Vector2(doorPos.x, doorPos.z));
                if (doorDistXZ <= LockedDoorBumpRange && _inputAdapter.IsActionPressed(InputActionType.Interact))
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
                    }
                }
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

            bool isPlayingNow = !_isJournalOpen && (_session.CurrentStateType == GameStateType.Playing || _isAwaitingAirlockWalkthrough);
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

            bool canOpenJournal = _session.CurrentStateType == GameStateType.Playing || _isAwaitingAirlockWalkthrough;
            if (canOpenJournal && _inputAdapter.WasJournalPressedThisFrame())
            {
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

            bool isPlayingNow = !isOpen && !_isInspectModalOpen && (_session.CurrentStateType == GameStateType.Playing || _isAwaitingAirlockWalkthrough);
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
                        ? _pendingNextContainer.RoomAnchors.EntryAnchor.position.z + 0.55f
                        : _pendingNextContainer.WorldOrigin.z + 0.55f;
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
            PublishCurrentSectorEntered();
        }

        private void StartLevel(string levelId, bool holdStart = false)
        {
            try
            {
                _isAwaitingAirlockWalkthrough = false;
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
                _inputAdapter.AllowHintAction = hasRadio;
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
            _shapeViews.Clear();
            _keycardViews.Clear();
            _laserViews.Clear();
            _droneViews.Clear();
            _doorView = null;
            _clueBoardView = null;
            _walkieTalkieView = null;
            _isNearClueBoard = false;
            _isNearWalkieTalkie = false;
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

            _walkieTalkieView = FindFirstObjectByType<WalkieTalkiePickupView>(FindObjectsInactive.Include);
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
            IReadOnlyList<IAtmDevice> atms = room.Atms;
            for (int i = 0; i < atms.Count; i++)
            {
                IAtmDevice atm = atms[i];
                if (atm != null && IsAtmMatched(room, atm))
                {
                    _matchedAtmIds.Add(atm.Id);
                }
            }

            if (_levelBuilder != null)
            {
                _levelBuilder.RefreshLockMatchVisuals(room);
            }

            if (_doorView != null)
            {
                _doorView.SetUnlocked(room.Door.IsUnlocked, immediate: true);
            }

            SetBeaconsUnlocked(room.Door.IsUnlocked);
            SyncDynamicViews(1f);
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
                    view.SetBeamActive(laser.IsBeamActive);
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
            if (_session?.CurrentLevel == null)
            {
                return;
            }

            try
            {
                _session.SaveGame(GameLaunchContext.DefaultSaveSlotName);
                if (_hudView != null)
                {
                    _hudView.ShowPauseStatus("Đã lưu tiến trình thành công (save_slot_1.json)!");
                }
            }
            catch (SaveCorruptedException ex)
            {
                if (_hudView != null)
                {
                    _hudView.ShowPauseStatus($"Lỗi lưu game: {ex.Message}");
                }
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
                    ChapterTitle = $"{nextDto.LevelId}: {nextDto.LevelName}",
                    LoreTitle = nextLore.LoreTitle,
                    LoreText = nextLore.LoreText
                };

                SceneTransitionService.EnsureInstance().RunSectorTransition(
                    info,
                    buildWork: () => StartLevel(nextId, holdStart: true),
                    onReadyToStart: BeginPreparedSession);
            }
            else
            {
                ReturnToMainMenu();
            }
        }

        private void ReturnToMainMenu()
        {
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

            _hudView.SetLevelHeader(_session.CurrentLevel.LevelId, _session.CurrentLevel.LevelName, HasNextLevel());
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

            _companionDirector = new CompanionDirector(_radioCommsView);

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

                if (_hudView.ClueInspectOverlay != null)
                {
                    _hudView.ClueInspectOverlay.OnClosed += HandleInspectModalClosed;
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

                if (_hudView.ClueInspectOverlay != null)
                {
                    _hudView.ClueInspectOverlay.OnClosed -= HandleInspectModalClosed;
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
    }
}
