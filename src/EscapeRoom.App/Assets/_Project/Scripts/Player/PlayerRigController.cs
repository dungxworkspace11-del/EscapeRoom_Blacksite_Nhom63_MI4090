using System;
using System.Collections;
using EscapeRoom.App.Audio;
using EscapeRoom.App.Bridge;
using StarterAssets;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace EscapeRoom.App.Player
{
    public enum PlayerViewMode
    {
        ThirdPerson = 0,
        FirstPerson = 1
    }

    /// <summary>
    /// Stage 3 Seam #5: Facade duy nhất sở hữu PlayerRig (TPS/FPS toggle [V], Đèn pin [F],
    /// Teleport an toàn và khóa/mở di chuyển đồng bộ StarterAssetsInputs).
    /// </summary>
    public class PlayerRigController : MonoBehaviour
    {
        [Header("Rig References")]
        [SerializeField] private Transform _playerRoot;
        [SerializeField] private Transform _cameraRoot;
        [SerializeField] private CinemachineCamera _followCamera;
        [SerializeField] private CinemachineThirdPersonFollow _tpsFollow;
        [SerializeField] private Renderer[] _bodyRenderers;
        [SerializeField] private GameObject _flashlightRoot;
        [SerializeField] private Behaviour _movementBehaviour;
        [SerializeField] private Camera _mainCamera;

        [Header("Third-Person Settings")]
        [SerializeField] private float _tpsFov = 65f;
        [SerializeField] private float _tpsNearClip = 0.1f;
        [SerializeField] private float _tpsDistance = 2.6f;
        [SerializeField] private Vector3 _tpsShoulderOffset = new Vector3(0.45f, 0.25f, 0f);
        [SerializeField] private float _tpsCameraSide = 1f;
        [SerializeField] private float _tpsTopClamp = 70f;
        [SerializeField] private float _tpsBottomClamp = -35f;

        [Header("First-Person Settings")]
        [SerializeField] private float _fpsFov = 75f;
        [SerializeField] private float _fpsNearClip = 0.08f;
        [SerializeField] private float _fpsEyeHeight = 1.62f;
        [SerializeField] private float _fpsTopClamp = 80f;
        [SerializeField] private float _fpsBottomClamp = -80f;
        [SerializeField] private bool _autoFlashlightInFps = true;

        [Header("Stair Smoothing & FPS Feel")]
        [SerializeField] private float _stairSmoothTime = 0.075f;
        [SerializeField] private float _headbobAmplitude = 0.022f;
        [SerializeField] private float _headbobWalkFreq = 9.5f;
        [SerializeField] private float _headbobSprintFreq = 13.5f;
        [SerializeField] private float _sprintFovBoost = 4f;
        [SerializeField] private float _fovLerpSpeed = 8f;

        [Header("Initial State")]
        [SerializeField] private PlayerViewMode _initialViewMode = PlayerViewMode.FirstPerson;
        [SerializeField] private bool _initialFlashlightOn = true;

        [Header("Admin NoClip Settings")]
        [SerializeField] private float _noClipBaseSpeed = 6.5f;
        [SerializeField] private float _noClipLookSensitivity = 0.14f;

        public event Action<PlayerViewMode> OnViewModeChanged;
        public event Action<bool> OnFlashlightToggled;

        private CharacterController _characterController;
        private StarterAssetsInputs _starterInputs;
        private PlayerInput _playerInput;
        private Animator _animator;
        private ThirdPersonController _thirdPersonController;
        private CinemachineBrain _cinemachineBrain;
        private Coroutine _cameraFocusCoroutine;
        private bool _isCameraFocused;
        private bool _hasSavedPreFocusState;
        private Vector3 _preFocusCamPos;
        private Quaternion _preFocusCamRot = Quaternion.identity;
        private bool _preFocusMovementEnabled = true;
        private bool _preFocusBrainEnabled = true;
        private Transform _activeFocusTarget;
        private int _animIDSpeed;
        private int _animIDMotionSpeed;
        private int _animIDJump;
        private int _animIDFreeFall;
        private float _baseFootstepVolume = 0.28f;
        private bool _isSubscribedToAudio;
        private Vector3 _tpsCameraRootLocalPos = new Vector3(0f, 1.375f, 0f);
        private PlayerViewMode _currentViewMode = PlayerViewMode.FirstPerson;
        private bool _isFlashlightOn;
        private bool _isMovementEnabled = true;
        private float _smoothedRigWorldY;
        private float _stairVelY;
        private float _headbobPhase;
        private float _currentHeadbobOffset;
        private bool _isNoClipEnabled;
        private float _baseMoveSpeed = 3.4f;
        private float _baseSprintSpeed = 5.4f;
        private float _adminSpeedMultiplier = 1f;
        private float _noClipYaw;
        private float _noClipPitch;

        public Transform PlayerRoot => _playerRoot != null ? _playerRoot : transform;
        public Transform CameraRoot => _cameraRoot;
        public Camera MainCamera => _mainCamera;
        public PlayerViewMode CurrentViewMode => _currentViewMode;
        public bool IsFps => _currentViewMode == PlayerViewMode.FirstPerson;
        public bool IsFlashlightOn => _isFlashlightOn;
        public bool IsMovementEnabled => _isMovementEnabled;
        public bool IsCameraFocused => _isCameraFocused;
        public bool IsNoClipEnabled => _isNoClipEnabled;

        private void Awake()
        {
            _animIDSpeed = Animator.StringToHash("Speed");
            _animIDMotionSpeed = Animator.StringToHash("MotionSpeed");
            _animIDJump = Animator.StringToHash("Jump");
            _animIDFreeFall = Animator.StringToHash("FreeFall");
            ResolveReferences();
            if (_thirdPersonController != null)
            {
                if (_thirdPersonController.MoveSpeed > 0.01f)
                {
                    _baseMoveSpeed = _thirdPersonController.MoveSpeed;
                }

                if (_thirdPersonController.SprintSpeed > 0.01f)
                {
                    _baseSprintSpeed = _thirdPersonController.SprintSpeed;
                }

                if (_thirdPersonController.FootstepAudioVolume > 0.001f)
                {
                    _baseFootstepVolume = _thirdPersonController.FootstepAudioVolume;
                }
            }

            if (_cameraRoot != null)
            {
                _tpsCameraRootLocalPos = _cameraRoot.localPosition;
            }

            _smoothedRigWorldY = PlayerRoot.position.y;
            ApplyCharacterCollisionBounds();
            DisableJumpIfZeroHeight();
            SetViewMode(_initialViewMode, notify: false);
            SetFlashlightEnabled(_initialFlashlightOn, playAudio: false);
            SyncFootstepAudioVolume();
        }

        private void OnEnable()
        {
            DisableJumpIfZeroHeight();
            SubscribeAudioVolume();
            SyncFootstepAudioVolume();
        }

        private void Start()
        {
            SubscribeAudioVolume();
            SyncFootstepAudioVolume();
        }

        private void OnDisable()
        {
            if (_isSubscribedToAudio && AudioManager.Instance != null)
            {
                AudioManager.Instance.OnVolumeChanged -= SyncFootstepAudioVolume;
            }

            _isSubscribedToAudio = false;

            if (_cameraFocusCoroutine != null)
            {
                StopCoroutine(_cameraFocusCoroutine);
                _cameraFocusCoroutine = null;
            }

            if (_isCameraFocused && _cinemachineBrain != null)
            {
                _cinemachineBrain.enabled = _preFocusBrainEnabled;
            }

            _isCameraFocused = false;
            _hasSavedPreFocusState = false;
            _activeFocusTarget = null;
        }

        private void Update()
        {
            SuppressZeroHeightJump();

            if (!_isMovementEnabled || Keyboard.current == null)
            {
                return;
            }

            if (Keyboard.current.vKey.wasPressedThisFrame)
            {
                ToggleViewMode();
            }

            if (Keyboard.current.fKey.wasPressedThisFrame)
            {
                ToggleFlashlight();
            }

            if (_isNoClipEnabled && !_isCameraFocused)
            {
                UpdateNoClipFlight();
                return;
            }

            if (_starterInputs != null && (_playerInput == null || _playerInput.actions == null || !_playerInput.inputIsActive))
            {
                PollFallbackMovementInput();
            }
        }

        private void LateUpdate()
        {
            SuppressZeroHeightJump();
            SyncFootstepAudioVolume();

            if (_isCameraFocused)
            {
                ResetAnimatorLocomotionState();
                if (_cameraFocusCoroutine == null && _activeFocusTarget != null && _mainCamera != null)
                {
                    _mainCamera.transform.SetPositionAndRotation(_activeFocusTarget.position, _activeFocusTarget.rotation);
                }

                return;
            }

            if (_isNoClipEnabled)
            {
                ResetAnimatorLocomotionState();
                if (_isMovementEnabled)
                {
                    UpdateNoClipLook();
                }

                return;
            }

            if (_isMovementEnabled)
            {
                UpdateStairAndHeadbobCamera();
            }
            else
            {
                ResetAnimatorLocomotionState();
                RelaxHeadbobWhenStopped();
            }

            UpdateSprintFov();
        }

        private void DisableJumpIfZeroHeight()
        {
            if (_thirdPersonController == null || _thirdPersonController.JumpHeight > 0.001f)
            {
                return;
            }

            if (_playerInput != null && _playerInput.actions != null)
            {
                InputAction jumpAction = _playerInput.actions.FindAction("Jump", throwIfNotFound: false);
                if (jumpAction != null && jumpAction.enabled)
                {
                    jumpAction.Disable();
                }
            }

            SuppressZeroHeightJump();
        }

        private void SuppressZeroHeightJump()
        {
            if (_thirdPersonController != null && _thirdPersonController.JumpHeight > 0.001f)
            {
                return;
            }

            if (_starterInputs != null && _starterInputs.jump)
            {
                _starterInputs.JumpInput(false);
            }

            if (_animator != null && _animator.isActiveAndEnabled)
            {
                _animator.SetBool(_animIDJump, false);
                _animator.SetBool(_animIDFreeFall, false);
            }
        }

        private void PollFallbackMovementInput()
        {
            Vector2 move = Vector2.zero;
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) move.y += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) move.y -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) move.x += 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) move.x -= 1f;
            if (move.sqrMagnitude > 1f) move.Normalize();

            _starterInputs.MoveInput(move);
            _starterInputs.SprintInput(Keyboard.current.leftShiftKey.isPressed);
            bool allowJump = _thirdPersonController != null && _thirdPersonController.JumpHeight > 0.001f;
            _starterInputs.JumpInput(allowJump && Keyboard.current.spaceKey.wasPressedThisFrame);

            if (_starterInputs.cursorInputForLook && Mouse.current != null)
            {
                Vector2 delta = Mouse.current.delta.ReadValue();
                _starterInputs.LookInput(new Vector2(delta.x * 0.05f, -delta.y * 0.05f));
            }
            else
            {
                _starterInputs.LookInput(Vector2.zero);
            }
        }

        public void ToggleViewMode()
        {
            PlayerViewMode nextMode = _currentViewMode == PlayerViewMode.ThirdPerson
                ? PlayerViewMode.FirstPerson
                : PlayerViewMode.ThirdPerson;

            SetViewMode(nextMode, notify: true);
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayViewToggle();
            }

            if (_autoFlashlightInFps && nextMode == PlayerViewMode.FirstPerson && !_isFlashlightOn)
            {
                SetFlashlightEnabled(true, playAudio: false);
            }
        }

        public void SetViewMode(PlayerViewMode mode, bool notify = true)
        {
            _currentViewMode = mode;
            bool isFps = mode == PlayerViewMode.FirstPerson;

            if (_cameraRoot != null)
            {
                Vector3 targetLocal = _tpsCameraRootLocalPos;
                if (isFps)
                {
                    targetLocal.y = _fpsEyeHeight;
                }

                _cameraRoot.localPosition = targetLocal;
            }

            if (_followCamera != null)
            {
                var lens = _followCamera.Lens;
                lens.FieldOfView = isFps ? _fpsFov : _tpsFov;
                lens.NearClipPlane = isFps ? _fpsNearClip : _tpsNearClip;
                _followCamera.Lens = lens;
            }

            if (_tpsFollow != null)
            {
                _tpsFollow.CameraDistance = isFps ? 0f : _tpsDistance;
                _tpsFollow.ShoulderOffset = isFps ? Vector3.zero : _tpsShoulderOffset;
                _tpsFollow.CameraSide = isFps ? 0.5f : _tpsCameraSide;
                _tpsFollow.AvoidObstacles.Enabled = !isFps;
            }

            if (_thirdPersonController != null)
            {
                _thirdPersonController.TopClamp = isFps ? _fpsTopClamp : _tpsTopClamp;
                _thirdPersonController.BottomClamp = isFps ? _fpsBottomClamp : _tpsBottomClamp;
            }

            if (_bodyRenderers != null)
            {
                ShadowCastingMode shadowMode = isFps
                    ? ShadowCastingMode.ShadowsOnly
                    : ShadowCastingMode.On;
                ApplyBodyShadowMode(shadowMode);
            }

            _smoothedRigWorldY = PlayerRoot.position.y;
            _stairVelY = 0f;
            _currentHeadbobOffset = 0f;
            _headbobPhase = 0f;

            if (notify)
            {
                OnViewModeChanged?.Invoke(_currentViewMode);
            }
        }

        public void ToggleFlashlight()
        {
            SetFlashlightEnabled(!_isFlashlightOn, playAudio: true);
        }

        public void SetFlashlightEnabled(bool isEnabled, bool playAudio = true)
        {
            _isFlashlightOn = isEnabled;
            if (_flashlightRoot != null && _flashlightRoot.activeSelf != isEnabled)
            {
                _flashlightRoot.SetActive(isEnabled);
            }

            if (playAudio && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayFlashlightToggle();
            }

            OnFlashlightToggled?.Invoke(_isFlashlightOn);
        }

        public void SetMovementEnabled(bool isEnabled)
        {
            _isMovementEnabled = isEnabled;

            if (_movementBehaviour != null)
            {
                _movementBehaviour.enabled = isEnabled && !_isNoClipEnabled;
            }

            if (_starterInputs != null)
            {
                _starterInputs.cursorLocked = isEnabled;
                _starterInputs.cursorInputForLook = isEnabled;
                if (!isEnabled)
                {
                    _starterInputs.move = Vector2.zero;
                    _starterInputs.look = Vector2.zero;
                    _starterInputs.jump = false;
                    _starterInputs.sprint = false;
                }
            }

            if (!isEnabled)
            {
                ResetAnimatorLocomotionState();
            }

            SyncFootstepAudioVolume();

            Cursor.lockState = isEnabled ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !isEnabled;
        }

        public void EnterCameraFocus(Transform targetPose, float duration = 0.45f, Action onArrived = null)
        {
            if (targetPose == null)
            {
                onArrived?.Invoke();
                return;
            }

            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
            }

            if (_mainCamera == null)
            {
                onArrived?.Invoke();
                return;
            }

            if (_cinemachineBrain == null)
            {
                _cinemachineBrain = _mainCamera.GetComponent<CinemachineBrain>();
            }

            if (!_hasSavedPreFocusState)
            {
                _preFocusCamPos = _mainCamera.transform.position;
                _preFocusCamRot = _mainCamera.transform.rotation;
                _preFocusMovementEnabled = _isMovementEnabled;
                _preFocusBrainEnabled = _cinemachineBrain == null || _cinemachineBrain.enabled;
                _hasSavedPreFocusState = true;
            }

            _isCameraFocused = true;
            _activeFocusTarget = targetPose;

            SetMovementEnabled(false);
            if (_cinemachineBrain != null)
            {
                _cinemachineBrain.enabled = false;
            }

            ApplyBodyShadowMode(ShadowCastingMode.ShadowsOnly);

            if (_cameraFocusCoroutine != null)
            {
                StopCoroutine(_cameraFocusCoroutine);
                _cameraFocusCoroutine = null;
            }

            if (!gameObject.activeInHierarchy || duration <= 0.01f)
            {
                _mainCamera.transform.SetPositionAndRotation(targetPose.position, targetPose.rotation);
                onArrived?.Invoke();
                return;
            }

            _cameraFocusCoroutine = StartCoroutine(EnterCameraFocusCoroutine(targetPose, duration, onArrived));
        }

        public void ExitCameraFocus(float duration = 0.35f, Action onReturned = null)
        {
            if (!_isCameraFocused && !_hasSavedPreFocusState)
            {
                onReturned?.Invoke();
                return;
            }

            if (_cameraFocusCoroutine != null)
            {
                StopCoroutine(_cameraFocusCoroutine);
                _cameraFocusCoroutine = null;
            }

            _activeFocusTarget = null;

            if (_mainCamera == null || !gameObject.activeInHierarchy || duration <= 0.01f)
            {
                CompleteExitCameraFocus(onReturned);
                return;
            }

            _cameraFocusCoroutine = StartCoroutine(ExitCameraFocusCoroutine(duration, onReturned));
        }

        private IEnumerator EnterCameraFocusCoroutine(Transform targetPose, float duration, Action onArrived)
        {
            Vector3 startPos = _mainCamera.transform.position;
            Quaternion startRot = _mainCamera.transform.rotation;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                if (_mainCamera == null || targetPose == null)
                {
                    break;
                }

                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                _mainCamera.transform.SetPositionAndRotation(
                    Vector3.Lerp(startPos, targetPose.position, t),
                    Quaternion.Slerp(startRot, targetPose.rotation, t));
                yield return null;
            }

            if (_mainCamera != null && targetPose != null)
            {
                _mainCamera.transform.SetPositionAndRotation(targetPose.position, targetPose.rotation);
            }

            _cameraFocusCoroutine = null;
            onArrived?.Invoke();
        }

        private IEnumerator ExitCameraFocusCoroutine(float duration, Action onReturned)
        {
            Vector3 startPos = _mainCamera.transform.position;
            Quaternion startRot = _mainCamera.transform.rotation;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                if (_mainCamera == null)
                {
                    break;
                }

                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                _mainCamera.transform.SetPositionAndRotation(
                    Vector3.Lerp(startPos, _preFocusCamPos, t),
                    Quaternion.Slerp(startRot, _preFocusCamRot, t));
                yield return null;
            }

            CompleteExitCameraFocus(onReturned);
        }

        private void CompleteExitCameraFocus(Action onReturned)
        {
            if (_mainCamera != null && _hasSavedPreFocusState)
            {
                _mainCamera.transform.SetPositionAndRotation(_preFocusCamPos, _preFocusCamRot);
            }

            if (_cinemachineBrain != null)
            {
                _cinemachineBrain.enabled = _preFocusBrainEnabled;
            }

            ApplyBodyShadowMode(IsFps ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On);

            bool restoreMovement = _preFocusMovementEnabled;
            _isCameraFocused = false;
            _hasSavedPreFocusState = false;
            _activeFocusTarget = null;
            _cameraFocusCoroutine = null;

            SetMovementEnabled(restoreMovement);
            onReturned?.Invoke();
        }

        public void SetNoClipEnabled(bool enabled)
        {
            _isNoClipEnabled = enabled;
            AdminModeService.IsNoClipEnabled = enabled;

            Transform root = PlayerRoot;
            if (_characterController == null && root != null)
            {
                _characterController = root.GetComponent<CharacterController>();
            }

            if (enabled)
            {
                if (_characterController != null)
                {
                    _characterController.enabled = false;
                }

                if (_movementBehaviour != null)
                {
                    _movementBehaviour.enabled = false;
                }

                Transform refCam = _cameraRoot != null ? _cameraRoot : (_mainCamera != null ? _mainCamera.transform : root);
                if (refCam != null)
                {
                    Vector3 euler = refCam.eulerAngles;
                    _noClipYaw = euler.y;
                    float pitch = euler.x;
                    if (pitch > 180f)
                    {
                        pitch -= 360f;
                    }

                    _noClipPitch = Mathf.Clamp(pitch, -85f, 85f);
                }

                ResetAnimatorLocomotionState();
            }
            else
            {
                if (root != null)
                {
                    Vector3 pos = root.position;
                    if (pos.y < 0.05f)
                    {
                        pos.y = 0.05f;
                        root.position = pos;
                    }

                    Physics.SyncTransforms();
                    _smoothedRigWorldY = root.position.y;
                    _stairVelY = 0f;
                }

                if (_characterController != null)
                {
                    _characterController.enabled = true;
                }

                if (_movementBehaviour != null)
                {
                    _movementBehaviour.enabled = _isMovementEnabled;
                }
            }

            SyncFootstepAudioVolume();
        }

        public void SetAdminSpeedMultiplier(float multiplier)
        {
            float clamped = Mathf.Clamp(multiplier, 1f, 3f);
            _adminSpeedMultiplier = clamped;
            AdminModeService.SpeedMultiplier = clamped;

            if (_thirdPersonController != null)
            {
                _thirdPersonController.MoveSpeed = _baseMoveSpeed * clamped;
                _thirdPersonController.SprintSpeed = _baseSprintSpeed * clamped;
            }
        }

        private void UpdateNoClipFlight()
        {
            if (Keyboard.current == null)
            {
                return;
            }

            Transform root = PlayerRoot;
            if (root == null)
            {
                return;
            }

            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
            }

            Transform basis = _mainCamera != null ? _mainCamera.transform : (_cameraRoot != null ? _cameraRoot : root);
            Vector3 moveDir = Vector3.zero;
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) moveDir += basis.forward;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) moveDir -= basis.forward;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) moveDir += basis.right;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) moveDir -= basis.right;
            if (Keyboard.current.spaceKey.isPressed) moveDir += Vector3.up;
            if (Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.rightCtrlKey.isPressed) moveDir += Vector3.down;

            if (moveDir.sqrMagnitude > 0.0001f)
            {
                moveDir.Normalize();
                float boost = Keyboard.current.leftShiftKey.isPressed ? 2f : 1f;
                float speedScale = Mathf.Clamp(AdminModeService.SpeedMultiplier, 1f, 3f);
                float dt = Time.timeScale > 0f ? Time.deltaTime : Time.unscaledDeltaTime;
                root.position += moveDir * (_noClipBaseSpeed * boost * speedScale * dt);
            }
        }

        private void UpdateNoClipLook()
        {
            if (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 delta = Mouse.current.delta.ReadValue();
                _noClipYaw += delta.x * _noClipLookSensitivity;
                _noClipPitch = Mathf.Clamp(_noClipPitch - delta.y * _noClipLookSensitivity, -85f, 85f);
            }

            if (_cameraRoot != null)
            {
                _cameraRoot.rotation = Quaternion.Euler(_noClipPitch, _noClipYaw, 0f);
            }
        }

        public void TeleportSafely(Vector3 worldPosition, float yawDegrees = 0f)
        {
            Transform root = PlayerRoot;
            if (root == null)
            {
                return;
            }

            if (_characterController == null)
            {
                _characterController = root.GetComponent<CharacterController>();
            }

            if (_characterController != null)
            {
                _characterController.enabled = false;
            }

            root.position = worldPosition;
            root.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
            Physics.SyncTransforms();

            if (_characterController != null && !_isNoClipEnabled)
            {
                _characterController.enabled = true;
            }

            _smoothedRigWorldY = worldPosition.y;
            _stairVelY = 0f;
            _currentHeadbobOffset = 0f;
            _headbobPhase = 0f;
        }

        private void UpdateStairAndHeadbobCamera()
        {
            if (!IsFps || _cameraRoot == null)
            {
                return;
            }

            float playerWorldY = PlayerRoot.position.y;
            _smoothedRigWorldY = Mathf.SmoothDamp(
                _smoothedRigWorldY,
                playerWorldY,
                ref _stairVelY,
                Mathf.Max(0.01f, _stairSmoothTime));

            float stairOffset = Mathf.Clamp(_smoothedRigWorldY - playerWorldY, -0.35f, 0.35f);
            float horizontalSpeed = GetHorizontalSpeed();
            bool isGrounded = IsPlayerGrounded();
            bool isSprinting = IsSprintingAndMoving(horizontalSpeed);

            float targetBob = 0f;
            if (isGrounded && horizontalSpeed > 0.25f)
            {
                float freq = isSprinting ? _headbobSprintFreq : _headbobWalkFreq;
                _headbobPhase += Time.deltaTime * freq;
                targetBob = Mathf.Sin(_headbobPhase) * _headbobAmplitude;
            }
            else
            {
                _headbobPhase = 0f;
            }

            _currentHeadbobOffset = Mathf.Lerp(_currentHeadbobOffset, targetBob, Time.deltaTime * 12f);

            Vector3 localPos = _tpsCameraRootLocalPos;
            localPos.y = _fpsEyeHeight + stairOffset + _currentHeadbobOffset;
            _cameraRoot.localPosition = localPos;
        }

        private void UpdateSprintFov()
        {
            if (_followCamera == null)
            {
                return;
            }

            float horizontalSpeed = GetHorizontalSpeed();
            float baseFov = IsFps ? _fpsFov : _tpsFov;
            float targetFov = baseFov + (IsSprintingAndMoving(horizontalSpeed) ? _sprintFovBoost : 0f);

            var lens = _followCamera.Lens;
            if (Mathf.Abs(lens.FieldOfView - targetFov) > 0.02f)
            {
                lens.FieldOfView = Mathf.Lerp(lens.FieldOfView, targetFov, Time.deltaTime * _fovLerpSpeed);
                _followCamera.Lens = lens;
            }
        }

        private float GetHorizontalSpeed()
        {
            if (_characterController == null)
            {
                return 0f;
            }

            Vector3 v = _characterController.velocity;
            return new Vector2(v.x, v.z).magnitude;
        }

        private bool IsPlayerGrounded()
        {
            if (_thirdPersonController != null)
            {
                return _thirdPersonController.Grounded;
            }

            return _characterController == null || _characterController.isGrounded;
        }

        private bool IsSprintingAndMoving(float horizontalSpeed)
        {
            if (!_isMovementEnabled)
            {
                return false;
            }

            bool sprintHeld = (_starterInputs != null && _starterInputs.sprint)
                || (Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed);
            return sprintHeld && horizontalSpeed > 2.4f;
        }

        private void ResetAnimatorLocomotionState()
        {
            if (_animator != null && _animator.isActiveAndEnabled)
            {
                _animator.SetFloat(_animIDSpeed, 0f);
                _animator.SetFloat(_animIDMotionSpeed, 0f);
                _animator.SetBool(_animIDJump, false);
                _animator.SetBool(_animIDFreeFall, false);
            }
        }

        private void RelaxHeadbobWhenStopped()
        {
            if (!IsFps || _cameraRoot == null)
            {
                return;
            }

            _headbobPhase = 0f;
            if (Mathf.Abs(_currentHeadbobOffset) > 0.0005f)
            {
                _currentHeadbobOffset = Mathf.Lerp(_currentHeadbobOffset, 0f, Time.unscaledDeltaTime * 12f);
                Vector3 localPos = _tpsCameraRootLocalPos;
                localPos.y = _fpsEyeHeight + _currentHeadbobOffset;
                _cameraRoot.localPosition = localPos;
            }
        }

        private void SubscribeAudioVolume()
        {
            if (!_isSubscribedToAudio && AudioManager.Instance != null)
            {
                AudioManager.Instance.OnVolumeChanged += SyncFootstepAudioVolume;
                _isSubscribedToAudio = true;
            }
        }

        private void SyncFootstepAudioVolume()
        {
            if (_thirdPersonController == null)
            {
                return;
            }

            bool isMuted = AudioManager.Instance != null && AudioManager.Instance.IsMuted;
            float sfxScale = AudioManager.Instance != null ? AudioManager.Instance.SfxVolume : 0.8f;
            bool suppressStoppedSteps = !_isMovementEnabled
                || _isNoClipEnabled
                || Time.timeScale <= 0f
                || (IsPlayerGrounded() && GetHorizontalSpeed() < 0.18f);

            _thirdPersonController.FootstepAudioVolume = (isMuted || suppressStoppedSteps)
                ? 0f
                : Mathf.Clamp01(_baseFootstepVolume * sfxScale);
        }

        private void ApplyBodyShadowMode(ShadowCastingMode shadowMode)
        {
            if (_bodyRenderers == null)
            {
                return;
            }

            for (int i = 0; i < _bodyRenderers.Length; i++)
            {
                if (_bodyRenderers[i] != null)
                {
                    _bodyRenderers[i].shadowCastingMode = shadowMode;
                }
            }
        }

        private void ResolveReferences()
        {
            if (_playerRoot == null)
            {
                _playerRoot = transform;
            }

            _characterController = _playerRoot.GetComponent<CharacterController>();
            _starterInputs = _playerRoot.GetComponent<StarterAssetsInputs>();
            _playerInput = _playerRoot.GetComponent<PlayerInput>();
            _animator = _playerRoot.GetComponent<Animator>();
            if (_animator != null)
            {
                // Giữ sự kiện Animation footstep luôn chạy ngay cả khi body renderers chuyển ShadowsOnly ở FPS.
                _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }

            _thirdPersonController = _playerRoot.GetComponent<ThirdPersonController>();

            if (_movementBehaviour == null)
            {
                _movementBehaviour = _playerRoot.GetComponent<ThirdPersonController>() as Behaviour;
                if (_movementBehaviour == null)
                {
                    _movementBehaviour = _playerRoot.GetComponent("FirstPersonController") as Behaviour;
                }
            }

            if (_cameraRoot == null)
            {
                Transform camTarget = _playerRoot.Find("PlayerCameraRoot");
                if (camTarget != null)
                {
                    _cameraRoot = camTarget;
                }
            }

            if (_followCamera == null)
            {
                _followCamera = FindFirstObjectByType<CinemachineCamera>();
            }

            if (_tpsFollow == null && _followCamera != null)
            {
                _tpsFollow = _followCamera.GetComponent<CinemachineThirdPersonFollow>();
            }

            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
            }

            if (_cinemachineBrain == null && _mainCamera != null)
            {
                _cinemachineBrain = _mainCamera.GetComponent<CinemachineBrain>();
            }

            if (_bodyRenderers == null || _bodyRenderers.Length == 0)
            {
                Renderer[] allRenderers = _playerRoot.GetComponentsInChildren<Renderer>(includeInactive: true);
                if (_flashlightRoot != null)
                {
                    var filtered = new System.Collections.Generic.List<Renderer>(allRenderers.Length);
                    Transform flashTf = _flashlightRoot.transform;
                    for (int i = 0; i < allRenderers.Length; i++)
                    {
                        Renderer r = allRenderers[i];
                        if (r != null && !r.transform.IsChildOf(flashTf))
                        {
                            filtered.Add(r);
                        }
                    }

                    _bodyRenderers = filtered.ToArray();
                }
                else
                {
                    _bodyRenderers = allRenderers;
                }
            }
        }

        private void ApplyCharacterCollisionBounds()
        {
            if (_characterController != null && _characterController.radius > 0.30f)
            {
                _characterController.radius = 0.28f;
                _characterController.skinWidth = Mathf.Min(_characterController.skinWidth, 0.03f);
            }

            CapsuleCollider capCol = PlayerRoot.GetComponent<CapsuleCollider>();
            if (capCol != null && capCol.radius > 0.30f)
            {
                capCol.radius = 0.28f;
            }

            if (_thirdPersonController != null && _thirdPersonController.GroundLayers.value == 0)
            {
                _thirdPersonController.GroundLayers = 1;
            }
        }
    }
}
