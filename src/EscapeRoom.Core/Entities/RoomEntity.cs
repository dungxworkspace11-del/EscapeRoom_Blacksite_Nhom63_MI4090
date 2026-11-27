using System;
using System.Collections.Generic;
using EscapeRoom.Core.Enums;

namespace EscapeRoom.Core.Entities
{
    /// <summary>
    /// Lớp thực thể trừu tượng gốc cho mọi đối tượng trong phòng (ATM, Keycard, Laser, Door, Drone).
    /// Bảo đảm nguyên lý Kế thừa (Inheritance) và Đa hình (Polymorphism / LSP).
    /// </summary>
    public abstract class RoomEntity
    {
        protected string _id;
        protected Vec3 _position;
        protected AabbBounds _bounds;
        protected bool _isActive;

        public string Id => _id;
        public Vec3 Position => _position;
        public AabbBounds Bounds => _bounds;
        public bool IsActive => _isActive;

        protected RoomEntity(string id, Vec3 position, Vec3 boundsSize, bool isActive = true)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Entity Id không được để trống.", nameof(id));
            }

            _id = id;
            _position = position;
            _bounds = new AabbBounds(position, boundsSize);
            _isActive = isActive;
        }

        /// <summary>
        /// Cập nhật trạng thái thực thể theo bước thời gian cố định deltaTime.
        /// </summary>
        public abstract void Update(float deltaTime);

        /// <summary>
        /// Cập nhật vị trí mới và đồng bộ lại hộp va chạm AABB.
        /// </summary>
        protected void SetPosition(Vec3 newPosition)
        {
            _position = newPosition;
            _bounds = new AabbBounds(newPosition, _bounds.Size);
        }

        /// <summary>
        /// Bật hoặc tắt trạng thái hoạt động của thực thể.
        /// </summary>
        public virtual void SetActive(bool isActive)
        {
            _isActive = isActive;
        }
    }

    /// <summary>
    /// Kết quả trả về khi người chơi tương tác với một đối tượng IInteractable.
    /// </summary>
    public class InteractionResult
    {
        public bool Success { get; }
        public string Message { get; }
        public AudioEventType AudioEvent { get; }
        public IReadOnlyList<int> AffectedSlotIndices { get; }

        public InteractionResult(
            bool success,
            string message,
            AudioEventType audioEvent,
            IReadOnlyList<int> affectedSlotIndices = null)
        {
            Success = success;
            Message = message ?? string.Empty;
            AudioEvent = audioEvent;
            AffectedSlotIndices = affectedSlotIndices ?? Array.Empty<int>();
        }
    }
}