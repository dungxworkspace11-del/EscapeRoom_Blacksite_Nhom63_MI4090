using System;
using System.Collections.Generic;
using EscapeRoom.Core.DTOs;
using EscapeRoom.Core.Interfaces;

namespace EscapeRoom.Core.Devices
{
    /// <summary>
    /// Lớp Creator trừu tượng của Factory Method Pattern (nhóm Creational).
    /// Định nghĩa hợp đồng khởi tạo các thiết bị giải đố tách biệt khỏi logic khởi tạo cụ thể.
    /// </summary>
    public abstract class PuzzleDeviceFactoryBase
    {
        public abstract IAtmDevice CreateAtm(AtmConfigDto config);
        public abstract KeycardItem CreateKeycard(KeycardConfigDto config);
        public abstract LaserTrap CreateLaser(LaserConfigDto config);
        public abstract DoorLock CreateDoor(LevelDataDto levelData);

        /// <summary>
        /// Khởi tạo toàn bộ danh sách máy ATM của một màn chơi thông qua Factory Method.
        /// </summary>
        public List<IAtmDevice> CreateAllAtms(IEnumerable<AtmConfigDto> configs)
        {
            List<IAtmDevice> devices = new List<IAtmDevice>();
            if (configs == null)
            {
                return devices;
            }

            foreach (AtmConfigDto config in configs)
            {
                devices.Add(CreateAtm(config));
            }

            return devices;
        }

        /// <summary>
        /// Khởi tạo toàn bộ danh sách thẻ từ của một màn chơi.
        /// </summary>
        public List<KeycardItem> CreateAllKeycards(IEnumerable<KeycardConfigDto> configs)
        {
            List<KeycardItem> keycards = new List<KeycardItem>();
            if (configs == null)
            {
                return keycards;
            }

            foreach (KeycardConfigDto config in configs)
            {
                keycards.Add(CreateKeycard(config));
            }

            return keycards;
        }

        /// <summary>
        /// Khởi tạo toàn bộ danh sách cụm tia Laser của một màn chơi.
        /// </summary>
        public List<LaserTrap> CreateAllLasers(IEnumerable<LaserConfigDto> configs)
        {
            List<LaserTrap> lasers = new List<LaserTrap>();
            if (configs == null)
            {
                return lasers;
            }

            foreach (LaserConfigDto config in configs)
            {
                lasers.Add(CreateLaser(config));
            }

            return lasers;
        }
    }
}