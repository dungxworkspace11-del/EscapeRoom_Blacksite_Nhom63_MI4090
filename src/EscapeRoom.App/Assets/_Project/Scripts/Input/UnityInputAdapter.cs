using System;
using System.Collections.Generic;
using EscapeRoom.App.Bridge;
using EscapeRoom.Core.Entities;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;
using UnityEngine;
using UnityEngine.InputSystem;
using InputActionType = EscapeRoom.Core.Enums.InputActionType;

namespace EscapeRoom.App.Input
{
    /// <summary>
    /// Adapter điều khiển dùng Unity New Input System (thực thi IInputProvider theo nguyên lý DIP).
    /// Hỗ trợ đổi phím tại runtime (KeyBinding) và tự lưu cấu hình phím.
    /// </summary>
    public class UnityInputAdapter : MonoBehaviour, IInputProvider
    {
        private const string KeyPrefPrefix = "EscapeRoom_KeyBind_";

        [SerializeField] private Transform _playerCapsuleTransform;

        private readonly Dictionary<InputActionType, Key> _keyBindings = new Dictionary<InputActionType, Key>();
        private Vector3 _roomWorldOrigin = Vector3.zero;

        public Vector3 RoomWorldOrigin => _roomWorldOrigin;
        public bool AllowHintAction { get; set; } = true;

        private void Awake()
        {
            InitializeDefaultBindings();
            LoadSavedBindings();
        }

        /// <summary>
        /// Gán Transform của PlayerCapsule (dùng khi Player được sinh hoặc tìm tự động).
        /// </summary>
        public void SetPlayerTransform(Transform playerTransform)
        {
            _playerCapsuleTransform = playerTransform;
        }

        /// <summary>
        /// Kiểm tra hành động có vừa được bấm trong khung hình hiện tại hay không.
        /// </summary>
        public bool IsActionPressed(InputActionType action)
        {
            if (Keyboard.current == null)
            {
                return false;
            }

            if (action == InputActionType.Hint && !AllowHintAction)
            {
                return false;
            }

            if (!_keyBindings.TryGetValue(action, out Key boundKey))
            {
                return false;
            }

            return Keyboard.current[boundKey].wasPressedThisFrame;
        }

        public bool WasRawHintPressedThisFrame()
        {
            if (Keyboard.current == null)
            {
                return false;
            }

            return _keyBindings.TryGetValue(InputActionType.Hint, out Key boundKey) &&
                   Keyboard.current[boundKey].wasPressedThisFrame;
        }

        /// <summary>
        /// Gán gốc tọa độ thế giới của phòng hiện tại để quy đổi tọa độ người chơi về cục bộ [0..W, 0..H] cho Core.
        /// </summary>
        public void SetRoomWorldOrigin(Vector3 origin)
        {
            _roomWorldOrigin = origin;
        }

        /// <summary>
        /// Kiểm tra phím mở Sổ tay Lore [J] trong khung hình hiện tại.
        /// </summary>
        public bool WasJournalPressedThisFrame()
        {
            return Keyboard.current != null && Keyboard.current[Key.J].wasPressedThisFrame;
        }

        /// <summary>
        /// Trả về tọa độ hiện tại của người chơi theo chuẩn Vec3 thuần C# của Core (cục bộ theo phòng).
        /// </summary>
        public Vec3 GetPlayerPosition()
        {
            if (_playerCapsuleTransform == null)
            {
                return Vec3.Zero;
            }

            return (_playerCapsuleTransform.position - _roomWorldOrigin).ToCoreVec3();
        }

        /// <summary>
        /// Đổi phím gắn với một hành động tại runtime (ví dụ đổi Interact từ "E" sang "F").
        /// </summary>
        public void RebindKey(InputActionType action, string newKeyName)
        {
            if (string.IsNullOrWhiteSpace(newKeyName))
            {
                return;
            }

            if (Enum.TryParse(newKeyName.Trim(), ignoreCase: true, out Key parsedKey) && parsedKey != Key.None)
            {
                _keyBindings[action] = parsedKey;
                PlayerPrefs.SetString(KeyPrefPrefix + action, parsedKey.ToString());
                PlayerPrefs.Save();
            }
        }

        /// <summary>
        /// Lấy tên phím đang được gắn cho hành động (hiển thị lên HUD và bảng Settings).
        /// </summary>
        public string GetBoundKeyName(InputActionType action)
        {
            if (_keyBindings.TryGetValue(action, out Key boundKey))
            {
                return boundKey.ToString();
            }

            return string.Empty;
        }

        /// <summary>
        /// Khôi phục toàn bộ phím bấm về mặc định (E / H / Escape).
        /// </summary>
        public void ResetDefaultBindings()
        {
            InitializeDefaultBindings();
            foreach (KeyValuePair<InputActionType, Key> pair in _keyBindings)
            {
                PlayerPrefs.SetString(KeyPrefPrefix + pair.Key, pair.Value.ToString());
            }

            PlayerPrefs.Save();
        }

        private void InitializeDefaultBindings()
        {
            _keyBindings[InputActionType.Interact] = Key.E;
            _keyBindings[InputActionType.Hint] = Key.H;
            _keyBindings[InputActionType.Pause] = Key.Escape;
        }

        private void LoadSavedBindings()
        {
            InputActionType[] actions = (InputActionType[])Enum.GetValues(typeof(InputActionType));
            foreach (InputActionType action in actions)
            {
                string saved = PlayerPrefs.GetString(KeyPrefPrefix + action, string.Empty);
                if (!string.IsNullOrWhiteSpace(saved) &&
                    Enum.TryParse(saved, ignoreCase: true, out Key parsedKey) &&
                    parsedKey != Key.None)
                {
                    _keyBindings[action] = parsedKey;
                }
            }
        }
    }
}