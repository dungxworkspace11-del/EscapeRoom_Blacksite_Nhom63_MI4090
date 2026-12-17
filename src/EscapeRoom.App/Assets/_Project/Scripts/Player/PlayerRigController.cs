using System;
using EscapeRoom.App.Audio;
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

        [Header("First-Person Settings")]
        [SerializeField] private float _fpsFov = 75f;
        [SerializeField] private float _fpsNearClip = 0.08f;
        [SerializeField] private float _fpsEyeHeight = 1.62f;
        [SerializeField] private bool _autoFlashlightInFps = true;

        [Header("Initial State")]
        [SerializeField] private PlayerViewMode _initialViewMode = PlayerViewMode.FirstPerson;
        [SerializeField] private bool _initialFlashlightOn = true;

        public event Action<PlayerViewMode> OnViewModeChanged;
        public event Action<bool> OnFlashlightToggled;

        private CharacterController _characterController;
        private StarterAssetsInputs _starterInputs;
        private PlayerInput _playerInput;
        private Animator _animator;
        private ThirdPersonController _thirdPersonController;
        private int _animIDJump;
        private int _animIDFreeFall;
        private Vector3 _tpsCameraRootLocalPos = new Vector3(0f, 1.375f, 0f);
        private PlayerViewMode _currentViewMode = PlayerViewMode.FirstPerson;
        private bool _isFlashlightOn;
        private bool _isMovementEnabled = true;

        public Transform PlayerRoot => _playerRoot != null ? _playerRoot : transform;
        public Transform CameraRoot => _cameraRoot;
        public Camera MainCamera => _mainCamera;
        public PlayerViewMode CurrentViewMode => _currentViewMode;
        public bool IsFlashlightOn => _isFlashlightOn;
        public bool IsMovementEnabled => _isMovementEnabled;

        private void Awake()
        {
            _animIDJump = Animator.StringToHash("Jump");
            _animIDFreeFall = Animator.StringToHash("FreeFall");
            ResolveReferences();
            if (_cameraRoot != null)
            {
                _tpsCameraRootLocalPos = _cameraRoot.localPosition;
            }

            ApplyCharacterCollisionBounds();
            DisableJumpIfZeroHeight();
            SetViewMode(_initialViewMode, notify: false);
            SetFlashlightEnabled(_initialFlashlightOn, playAudio: false);
        }

        private void OnEnable()
        {
            DisableJumpIfZeroHeight();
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

            if (_starterInputs != null && (_playerInput == null || _playerInput.actions == null || !_playerInput.inputIsActive))
            {
                PollFallbackMovementInput();
            }
        }

        private void LateUpdate()
        {
            SuppressZeroHeightJump();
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
            _starterInputs.JumpInput(false);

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

            if (_bodyRenderers != null)
            {
                ShadowCastingMode shadowMode = isFps ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
                for (int i = 0; i < _bodyRenderers.Length; i++)
                {
                    if (_bodyRenderers[i] != null)
                    {
                        _bodyRenderers[i].shadowCastingMode = shadowMode;
                    }
                }
            }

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
                _movementBehaviour.enabled = isEnabled;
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

            Cursor.lockState = isEnabled ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !isEnabled;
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

            if (_characterController != null)
            {
                _characterController.enabled = true;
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

            if (_bodyRenderers == null || _bodyRenderers.Length == 0)
            {
                _bodyRenderers = _playerRoot.GetComponentsInChildren<Renderer>(includeInactive: true);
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
        }
    }
}
