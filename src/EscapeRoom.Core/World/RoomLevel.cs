using System;
using System.Collections.Generic;
using EscapeRoom.Core.Devices;
using EscapeRoom.Core.DTOs;
using EscapeRoom.Core.Entities;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;

namespace EscapeRoom.Core.World
{
    /// <summary>
    /// Đại diện một màn chơi đang hoạt động (tạo từ LevelDataDto qua PuzzleDeviceFactoryBase).
    /// Quản lý bản đồ lưới, cột hình, kho thẻ, thiết bị và đồng bộ trạng thái Save/Load.
    /// </summary>
    public class RoomLevel
    {
        private readonly string _levelId;
        private readonly string _levelName;
        private readonly string _roomPrefabName;
        private readonly float _timeLimitSeconds;
        private readonly int _shapeCount;
        private readonly Vec3 _playerSpawn;

        private readonly RoomGrid _grid;
        private readonly ClueNote _clue;
        private readonly DoorLock _door;
        private readonly PlayerInventory _inventory;

        private readonly List<ShapeSlot> _shapeSlots;
        private readonly List<IAtmDevice> _atms;
        private readonly Dictionary<string, IAtmDevice> _atmLookup;
        private readonly Dictionary<string, AtmDevice> _baseAtmEntityLookup;
        private readonly List<KeycardItem> _keycards;
        private readonly List<LaserTrap> _lasers;
        private readonly List<RoomEntity> _allEntities;

        public string LevelId => _levelId;
        public string LevelName => _levelName;
        public string RoomPrefabName => _roomPrefabName;
        public float TimeLimitSeconds => _timeLimitSeconds;
        public int ShapeCount => _shapeCount;
        public Vec3 PlayerSpawn => _playerSpawn;

        public RoomGrid Grid => _grid;
        public ClueNote Clue => _clue;
        public DoorLock Door => _door;
        public PlayerInventory Inventory => _inventory;

        public IReadOnlyList<ShapeSlot> ShapeSlots => _shapeSlots.AsReadOnly();
        public IReadOnlyList<IAtmDevice> Atms => _atms.AsReadOnly();
        public IReadOnlyList<KeycardItem> Keycards => _keycards.AsReadOnly();
        public IReadOnlyList<LaserTrap> Lasers => _lasers.AsReadOnly();
        public IReadOnlyList<RoomEntity> AllEntities => _allEntities.AsReadOnly();

        public RoomLevel(LevelDataDto levelData, PuzzleDeviceFactoryBase deviceFactory)
        {
            if (levelData == null)
            {
                throw new ArgumentNullException(nameof(levelData));
            }

            if (deviceFactory == null)
            {
                throw new ArgumentNullException(nameof(deviceFactory));
            }

            _levelId = levelData.LevelId;
            _levelName = levelData.LevelName ?? levelData.LevelId;
            _roomPrefabName = levelData.RoomPrefabName ?? "Room_Small";
            _timeLimitSeconds = levelData.TimeLimitSeconds;
            _shapeCount = levelData.ShapeCount;
            _playerSpawn = (levelData.PlayerSpawn ?? new Vec3Dto()).ToVec3();

            _grid = BuildGrid(levelData);
            _clue = new ClueNote(levelData.LevelId, levelData.ClueText);
            _door = deviceFactory.CreateDoor(levelData);
            _inventory = new PlayerInventory();

            _atms = deviceFactory.CreateAllAtms(levelData.Atms);
            _keycards = deviceFactory.CreateAllKeycards(levelData.Keycards);
            _lasers = deviceFactory.CreateAllLasers(levelData.Lasers);
            _shapeSlots = BuildShapeSlots(levelData);

            _atmLookup = new Dictionary<string, IAtmDevice>();
            _baseAtmEntityLookup = new Dictionary<string, AtmDevice>();
            _allEntities = new List<RoomEntity>();

            RegisterEntities();
            SyncSolvedState();
        }

        /// <summary>
        /// Cập nhật đa hình toàn bộ thực thể trong phòng theo bước thời gian deltaTime (LSP).
        /// </summary>
        public void UpdateEntities(float deltaTime)
        {
            foreach (RoomEntity entity in _allEntities)
            {
                entity.Update(deltaTime);
            }
        }

        /// <summary>
        /// Thực hiện tương tác với máy ATM theo mã định danh, xoay cột hình và kiểm tra mở cửa.
        /// </summary>
        public InteractionResult InteractWithAtm(string atmId)
        {
            if (string.IsNullOrWhiteSpace(atmId) || !_atmLookup.TryGetValue(atmId, out IAtmDevice atm))
            {
                return new InteractionResult(false, "Khong tim thay may ATM.", AudioEventType.AtmLocked);
            }

            InteractionResult result = atm.Interact(_inventory.GetOwnedKeycardIds());
            if (result.Success && result.AffectedSlotIndices.Count > 0)
            {
                CycleSlots(result.AffectedSlotIndices);
                SyncSolvedState();
            }

            return result;
        }

        /// <summary>
        /// Nhặt thẻ từ trong phòng và thêm tham chiếu vào PlayerInventory.
        /// </summary>
        public bool TryCollectKeycard(string keycardId)
        {
            foreach (KeycardItem keycard in _keycards)
            {
                if (string.Equals(keycard.Id, keycardId, StringComparison.Ordinal) && keycard.Collect())
                {
                    _inventory.AddKeycard(keycard);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Lấy đối tượng IAtmDevice (có thể đã bọc Decorator) theo mã định danh.
        /// </summary>
        public IAtmDevice GetAtmById(string atmId)
        {
            if (string.IsNullOrWhiteSpace(atmId))
            {
                return null;
            }

            return _atmLookup.TryGetValue(atmId, out IAtmDevice atm) ? atm : null;
        }

        /// <summary>
        /// Lấy thực thể AtmDevice gốc để tra cứu vị trí và vùng va chạm AABB.
        /// </summary>
        public AtmDevice GetAtmEntityById(string atmId)
        {
            if (string.IsNullOrWhiteSpace(atmId))
            {
                return null;
            }

            return _baseAtmEntityLookup.TryGetValue(atmId, out AtmDevice entity) ? entity : null;
        }

        /// <summary>
        /// Kiểm tra toàn bộ cột hình mật mã đã khớp tổ hợp đích hay chưa.
        /// </summary>
        public bool AreAllSlotsMatched()
        {
            if (_shapeSlots.Count == 0)
            {
                return false;
            }

            foreach (ShapeSlot slot in _shapeSlots)
            {
                if (!slot.IsMatched)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Lấy mảng hình khối hiện tại (dùng cho thuật toán BFS PuzzleHintSolver và Save JSON).
        /// </summary>
        public ShapeType[] GetCurrentShapes()
        {
            ShapeType[] shapes = new ShapeType[_shapeSlots.Count];
            for (int i = 0; i < _shapeSlots.Count; i++)
            {
                shapes[i] = _shapeSlots[i].CurrentShape;
            }

            return shapes;
        }

        /// <summary>
        /// Lấy mảng tổ hợp hình đích cần đạt để mở cửa thoát hiểm.
        /// </summary>
        public ShapeType[] GetTargetShapes()
        {
            ShapeType[] targets = new ShapeType[_shapeSlots.Count];
            for (int i = 0; i < _shapeSlots.Count; i++)
            {
                targets[i] = _shapeSlots[i].TargetShape;
            }

            return targets;
        }

        /// <summary>
        /// Ghi toàn bộ trạng thái phân hệ World/Devices vào GameSaveDto (Save JSON).
        /// </summary>
        public void PopulateSaveDto(GameSaveDto saveDto)
        {
            if (saveDto == null)
            {
                throw new ArgumentNullException(nameof(saveDto));
            }

            saveDto.LevelId = _levelId;
            saveDto.CurrentShapes = new List<ShapeType>(GetCurrentShapes());
            saveDto.CollectedKeycardIds = new List<string>(_inventory.GetOwnedKeycardIds());
            saveDto.UnlockedAtmIds = CollectUnlockedAtmIds();
            saveDto.LaserStates = ExportLaserStates();
        }

        /// <summary>
        /// Khôi phục 100% trạng thái cột hình, thẻ từ, ATM mở khóa và pha Laser từ GameSaveDto.
        /// </summary>
        public void RestoreFromSaveDto(GameSaveDto saveDto)
        {
            if (saveDto == null)
            {
                throw new ArgumentNullException(nameof(saveDto));
            }

            RestoreKeycards(saveDto.CollectedKeycardIds);
            RestoreUnlockedAtms(saveDto.UnlockedAtmIds);
            RestoreShapes(saveDto.CurrentShapes);
            RestoreLasers(saveDto.LaserStates);
            SyncSolvedState();
        }

        private static RoomGrid BuildGrid(LevelDataDto data)
        {
            List<GridCoord> blocked = new List<GridCoord>();
            if (data.BlockedCells != null)
            {
                foreach (GridCoordDto dto in data.BlockedCells)
                {
                    blocked.Add(dto.ToGridCoord());
                }
            }

            Vec3 origin = (data.GridOrigin ?? new Vec3Dto()).ToVec3();
            return new RoomGrid(data.GridWidth, data.GridHeight, data.CellSize, origin, blocked);
        }

        private static List<ShapeSlot> BuildShapeSlots(LevelDataDto data)
        {
            List<ShapeSlot> slots = new List<ShapeSlot>();
            if (data.TargetShapes == null)
            {
                return slots;
            }

            for (int i = 0; i < data.TargetShapes.Count; i++)
            {
                AtmConfigDto atmCfg = FindAtmConfigBySlot(data.Atms, i);
                AtmColor color = atmCfg != null ? atmCfg.Color : AtmColor.Green;
                ShapeType initialShape = atmCfg != null ? atmCfg.InitialShape : ShapeType.Cube;

                slots.Add(new ShapeSlot(i, color, initialShape, data.TargetShapes[i], data.ShapeCount));
            }

            return slots;
        }

        private static AtmConfigDto FindAtmConfigBySlot(List<AtmConfigDto> atms, int slotIndex)
        {
            if (atms == null)
            {
                return null;
            }

            foreach (AtmConfigDto atm in atms)
            {
                if (atm.TargetSlotIndex == slotIndex)
                {
                    return atm;
                }
            }

            return null;
        }

        private void RegisterEntities()
        {
            _allEntities.Add(_door);

            foreach (IAtmDevice atm in _atms)
            {
                _atmLookup[atm.Id] = atm;
                AtmDevice baseEntity = AtmDecoratorBase.UnwrapBaseEntity(atm);
                if (baseEntity != null)
                {
                    _baseAtmEntityLookup[atm.Id] = baseEntity;
                    _allEntities.Add(baseEntity);
                }
            }

            _allEntities.AddRange(_keycards);
            _allEntities.AddRange(_lasers);
        }

        private void CycleSlots(IReadOnlyList<int> slotIndices)
        {
            foreach (int index in slotIndices)
            {
                if (index >= 0 && index < _shapeSlots.Count)
                {
                    _shapeSlots[index].CycleNext();
                }
            }
        }

        private void SyncSolvedState()
        {
            if (AreAllSlotsMatched())
            {
                _door.Unlock();
                foreach (IAtmDevice atm in _atms)
                {
                    atm.MarkSolved();
                }
            }
            else
            {
                _door.Lock();
            }
        }

        private List<string> CollectUnlockedAtmIds()
        {
            List<string> unlocked = new List<string>();
            foreach (IAtmDevice atm in _atms)
            {
                if (!atm.IsLocked && !string.IsNullOrWhiteSpace(atm.RequiredKeycardId))
                {
                    unlocked.Add(atm.Id);
                }
            }

            return unlocked;
        }

        private List<LaserSaveStateDto> ExportLaserStates()
        {
            List<LaserSaveStateDto> states = new List<LaserSaveStateDto>();
            foreach (LaserTrap laser in _lasers)
            {
                states.Add(laser.ExportSaveState());
            }

            return states;
        }

        private void RestoreKeycards(List<string> collectedIds)
        {
            _inventory.Clear();
            HashSet<string> collectedSet = new HashSet<string>(collectedIds ?? new List<string>());

            foreach (KeycardItem keycard in _keycards)
            {
                bool isCollected = collectedSet.Contains(keycard.Id);
                keycard.RestoreCollectedState(isCollected);
                if (isCollected)
                {
                    _inventory.AddKeycard(keycard);
                }
            }
        }

        private void RestoreUnlockedAtms(List<string> unlockedIds)
        {
            if (unlockedIds == null)
            {
                return;
            }

            foreach (string atmId in unlockedIds)
            {
                if (_atmLookup.TryGetValue(atmId, out IAtmDevice atm))
                {
                    atm.Unlock();
                }
            }
        }

        private void RestoreShapes(List<ShapeType> savedShapes)
        {
            if (savedShapes == null)
            {
                return;
            }

            int count = Math.Min(savedShapes.Count, _shapeSlots.Count);
            for (int i = 0; i < count; i++)
            {
                _shapeSlots[i].SetShape(savedShapes[i]);
            }
        }

        private void RestoreLasers(List<LaserSaveStateDto> savedLasers)
        {
            if (savedLasers == null)
            {
                return;
            }

            Dictionary<string, LaserSaveStateDto> stateMap = new Dictionary<string, LaserSaveStateDto>();
            foreach (LaserSaveStateDto state in savedLasers)
            {
                stateMap[state.Id] = state;
            }

            foreach (LaserTrap laser in _lasers)
            {
                if (stateMap.TryGetValue(laser.Id, out LaserSaveStateDto state))
                {
                    laser.RestoreSaveState(state);
                }
            }
        }
    }
}