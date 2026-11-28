using System;
using EscapeRoom.Core.DTOs;
using EscapeRoom.Core.Entities;
using EscapeRoom.Core.Interfaces;

namespace EscapeRoom.Core.Devices
{
    /// <summary>
    /// ConcreteCreator của Factory Method Pattern.
    /// Sinh máy ATM (tự động bọc LinkedAtmDecorator và LockedAtmDecorator), Keycard, Laser và Door từ DTO JSON.
    /// </summary>
    public class PuzzleDeviceFactory : PuzzleDeviceFactoryBase
    {
        public override IAtmDevice CreateAtm(AtmConfigDto config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            Vec3 position = (config.Position ?? new Vec3Dto()).ToVec3();
            Vec3 triggerSize = (config.TriggerSize ?? new Vec3Dto(1.8f, 2.2f, 1.8f)).ToVec3();

            IAtmDevice device = new AtmDevice(
                config.Id,
                config.Color,
                position,
                config.RotationY,
                triggerSize,
                config.TargetSlotIndex);

            if (config.LinkedSlotIndices != null && config.LinkedSlotIndices.Count > 0)
            {
                device = new LinkedAtmDecorator(device, config.LinkedSlotIndices);
            }

            if (!string.IsNullOrWhiteSpace(config.RequiredKeycardId))
            {
                device = new LockedAtmDecorator(device, config.RequiredKeycardId);
            }

            return device;
        }

        public override KeycardItem CreateKeycard(KeycardConfigDto config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            Vec3 position = (config.Position ?? new Vec3Dto()).ToVec3();
            Vec3 pickupSize = (config.PickupSize ?? new Vec3Dto(1.2f, 1.5f, 1.2f)).ToVec3();

            return new KeycardItem(config.Id, config.DisplayName, position, pickupSize);
        }

        public override LaserTrap CreateLaser(LaserConfigDto config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            Vec3 position = (config.Position ?? new Vec3Dto()).ToVec3();
            Vec3 size = (config.Size ?? new Vec3Dto(0.5f, 2.5f, 3.0f)).ToVec3();

            return new LaserTrap(
                config.Id,
                position,
                size,
                config.ActiveDuration,
                config.InactiveDuration,
                config.InitialPhaseOffset);
        }

        public override DoorLock CreateDoor(LevelDataDto levelData)
        {
            if (levelData == null)
            {
                throw new ArgumentNullException(nameof(levelData));
            }

            Vec3 position = (levelData.DoorPosition ?? new Vec3Dto()).ToVec3();
            Vec3 triggerSize = (levelData.DoorTriggerSize ?? new Vec3Dto(2.0f, 2.5f, 1.5f)).ToVec3();

            return new DoorLock($"DOOR_{levelData.LevelId}", position, triggerSize);
        }
    }
}