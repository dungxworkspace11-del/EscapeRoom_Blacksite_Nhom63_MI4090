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

            if (!_keyBindings.TryGetValue(action, out Key boundKey))
            {
                return false;
            }

            return Keyboard.current[boundKey].wasPressedThisFrame;
        }

        /// <summary>
        /// Trả về tọa độ hiện tại của người chơi theo chuẩn Vec3 thuần C# của Core.
        /// </summary>
        public Vec3 GetPlayerPosition()
        {
            if (_playerCapsuleTransform == null)
            {
                return Vec3.Zero;
            }

            return _playerCapsuleTransform.position.ToCoreVec3();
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