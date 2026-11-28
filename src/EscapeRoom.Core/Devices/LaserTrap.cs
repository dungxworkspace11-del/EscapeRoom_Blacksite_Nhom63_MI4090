using System;
using EscapeRoom.Core.DTOs;
using EscapeRoom.Core.Entities;

namespace EscapeRoom.Core.Devices
{
    /// <summary>
    /// Bẫy cụm tia Laser bật/tắt theo chu kỳ thời gian cố định deltaTime.
    /// </summary>
    public class LaserTrap : RoomEntity
    {
        private readonly float _activeDuration;
        private readonly float _inactiveDuration;
        private float _elapsedCycleTime;
        private bool _isBeamActive;

        public float ActiveDuration => _activeDuration;
        public float InactiveDuration => _inactiveDuration;
        public float TotalCycleDuration => _activeDuration + _inactiveDuration;
        public float ElapsedCycleTime => _elapsedCycleTime;
        public bool IsBeamActive => _isActive && _isBeamActive;

        public LaserTrap(
            string id,
            Vec3 position,
            Vec3 size,
            float activeDuration,
            float inactiveDuration,
            float initialPhaseOffset = 0f)
            : base(id, position, size, isActive: true)
        {
            if (activeDuration <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(activeDuration), "Thời gian bật Laser phải lớn hơn 0.");
            }

            if (inactiveDuration < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(inactiveDuration), "Thời gian tắt Laser không được âm.");
            }

            _activeDuration = activeDuration;
            _inactiveDuration = inactiveDuration;
            _elapsedCycleTime = NormalizeCycleTime(initialPhaseOffset);
            _isBeamActive = _elapsedCycleTime < _activeDuration;
        }

        /// <summary>
        /// Cập nhật chu kỳ bật/tắt tia Laser độc lập FPS theo deltaTime.
        /// </summary>
        public override void Update(float deltaTime)
        {
            if (!_isActive || deltaTime <= 0f)
            {
                return;
            }

            _elapsedCycleTime = NormalizeCycleTime(_elapsedCycleTime + deltaTime);
            _isBeamActive = _elapsedCycleTime < _activeDuration;
        }

        /// <summary>
        /// Xuất trạng thái chu kỳ hiện tại để ghi vào save_slot_1.json.
        /// </summary>
        public LaserSaveStateDto ExportSaveState()
        {
            return new LaserSaveStateDto
            {
                Id = _id,
                ElapsedCycleTime = _elapsedCycleTime,
                IsBeamActive = _isBeamActive
            };
        }

        /// <summary>
        /// Khôi phục chính xác pha bật/tắt khi Load game từ JSON.
        /// </summary>
        public void RestoreSaveState(LaserSaveStateDto state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            _elapsedCycleTime = NormalizeCycleTime(state.ElapsedCycleTime);
            _isBeamActive = state.IsBeamActive;
        }

        private float NormalizeCycleTime(float time)
        {
            float total = TotalCycleDuration;
            float mod = time % total;
            if (mod < 0f)
            {
                mod += total;
            }

            return mod;
        }
    }
}