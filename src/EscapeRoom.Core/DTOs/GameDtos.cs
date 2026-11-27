using System.Collections.Generic;
using EscapeRoom.Core.Entities;
using EscapeRoom.Core.Enums;

namespace EscapeRoom.Core.DTOs
{
    /// <summary>
    /// DTO lưu tọa độ 3 chiều trong tệp JSON.
    /// </summary>
    public class Vec3Dto
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }

        public Vec3Dto() { }

        public Vec3Dto(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public Vec3 ToVec3() => new Vec3(X, Y, Z);
        public static Vec3Dto FromVec3(Vec3 v) => new Vec3Dto(v.X, v.Y, v.Z);
    }

    /// <summary>
    /// DTO lưu tọa độ ô lưới 2D (X, Z) trong tệp JSON.
    /// </summary>
    public class GridCoordDto
    {
        public int X { get; set; }
        public int Z { get; set; }

        public GridCoord ToGridCoord() => new GridCoord(X, Z);
    }

    /// <summary>
    /// Cấu hình 1 máy ATM trong tệp level_XX.json.
    /// </summary>
    public class AtmConfigDto
    {
        public string Id { get; set; }
        public AtmColor Color { get; set; }
        public Vec3Dto Position { get; set; } = new Vec3Dto();
        public float RotationY { get; set; }
        public Vec3Dto TriggerSize { get; set; } = new Vec3Dto(1.8f, 2.2f, 1.8f);
        public int TargetSlotIndex { get; set; }
        public ShapeType InitialShape { get; set; }
        public string RequiredKeycardId { get; set; }
        public List<int> LinkedSlotIndices { get; set; } = new List<int>();
    }

    /// <summary>
    /// Cấu hình 1 thẻ từ trong tệp level_XX.json.
    /// </summary>
    public class KeycardConfigDto
    {
        public string Id { get; set; }
        public string DisplayName { get; set; }
        public Vec3Dto Position { get; set; } = new Vec3Dto();
        public Vec3Dto PickupSize { get; set; } = new Vec3Dto(1.2f, 1.5f, 1.2f);
    }

    /// <summary>
    /// Cấu hình 1 cụm tia Laser trong tệp level_XX.json.
    /// </summary>
    public class LaserConfigDto
    {
        public string Id { get; set; }
        public Vec3Dto Position { get; set; } = new Vec3Dto();
        public Vec3Dto Size { get; set; } = new Vec3Dto(0.5f, 2.5f, 3.0f);
        public float ActiveDuration { get; set; } = 2.5f;
        public float InactiveDuration { get; set; } = 2.0f;
        public float InitialPhaseOffset { get; set; }
    }

    /// <summary>
    /// Cấu hình 1 AI Security Drone trong tệp level_XX.json.
    /// </summary>
    public class DroneConfigDto
    {
        public string Id { get; set; }
        public DroneDifficulty Difficulty { get; set; }
        public float Speed { get; set; } = 2.5f;
        public float AlertRadius { get; set; } = 5.0f;
        public float CatchRadius { get; set; } = 1.2f;
        public List<Vec3Dto> Waypoints { get; set; } = new List<Vec3Dto>();
    }

    /// <summary>
    /// Dữ liệu đầy đủ của 1 màn chơi (level_01.json .. level_10.json).
    /// </summary>
    public class LevelDataDto
    {
        public string LevelId { get; set; }
        public string LevelName { get; set; }
        public string RoomPrefabName { get; set; }
        public float TimeLimitSeconds { get; set; }
        public int ShapeCount { get; set; } = 3;
        public int GridWidth { get; set; }
        public int GridHeight { get; set; }
        public float CellSize { get; set; } = 1.0f;
        public Vec3Dto GridOrigin { get; set; } = new Vec3Dto();
        public Vec3Dto PlayerSpawn { get; set; } = new Vec3Dto();
        public Vec3Dto DoorPosition { get; set; } = new Vec3Dto();
        public Vec3Dto DoorTriggerSize { get; set; } = new Vec3Dto(2.0f, 2.5f, 1.5f);
        public string ClueText { get; set; }
        public List<ShapeType> TargetShapes { get; set; } = new List<ShapeType>();
        public List<GridCoordDto> BlockedCells { get; set; } = new List<GridCoordDto>();
        public List<AtmConfigDto> Atms { get; set; } = new List<AtmConfigDto>();
        public List<KeycardConfigDto> Keycards { get; set; } = new List<KeycardConfigDto>();
        public List<LaserConfigDto> Lasers { get; set; } = new List<LaserConfigDto>();
        public List<DroneConfigDto> Drones { get; set; } = new List<DroneConfigDto>();
    }

    /// <summary>
    /// Tệp cấu hình cân bằng game ngoài code (config.json).
    /// </summary>
    public class GameConfigDto
    {
        public int BaseClearScore { get; set; } = 1000;
        public int TimeBonusPerSecond { get; set; } = 10;
        public int OptimalStepBonus { get; set; } = 300;
        public float LaserPenaltySeconds { get; set; } = 10f;
        public int LaserPenaltyScore { get; set; } = 150;
        public float LaserHitCooldownSeconds { get; set; } = 1.5f;
        public float DroneCatchPenaltySeconds { get; set; } = 15f;
        public int DroneCatchPenaltyScore { get; set; } = 200;
        public float DroneHitCooldownSeconds { get; set; } = 2.0f;
        public int HintPenaltyScore { get; set; } = 50;
    }

    /// <summary>
    /// Ngữ cảnh truyền vào IDroneAIStrategy để tính bước di chuyển của AI Drone.
    /// </summary>
    public class DroneContextDto
    {
        public string DroneId { get; set; }
        public Vec3 CurrentPosition { get; set; }
        public Vec3 PlayerPosition { get; set; }
        public DroneStateType CurrentState { get; set; }
        public float Speed { get; set; }
        public float AlertRadius { get; set; }
        public float CatchRadius { get; set; }
        public int CurrentWaypointIndex { get; set; }
        public float StateTimer { get; set; }
        public List<Vec3> Waypoints { get; set; } = new List<Vec3>();
    }

    /// <summary>
    /// Trạng thái lưu của 1 tia Laser để khôi phục 100% khi Load game.
    /// </summary>
    public class LaserSaveStateDto
    {
        public string Id { get; set; }
        public float ElapsedCycleTime { get; set; }
        public bool IsBeamActive { get; set; }
    }

    /// <summary>
    /// Trạng thái lưu của 1 AI Drone (phân hệ TV1) để khôi phục 100% khi Load game.
    /// </summary>
    public class DroneSaveStateDto
    {
        public string Id { get; set; }
        public Vec3Dto Position { get; set; } = new Vec3Dto();
        public DroneStateType State { get; set; }
        public int CurrentWaypointIndex { get; set; }
        public float StateTimer { get; set; }
    }

    /// <summary>
    /// DTO lưu/tải tiến trình chơi chung cho cả 2 phân hệ (save_slot_1.json).
    /// </summary>
    public class GameSaveDto
    {
        public string LevelId { get; set; }
        public string SavedAtUtc { get; set; }
        public float RemainingTime { get; set; }
        public int Score { get; set; }
        public int StepCount { get; set; }
        public Vec3Dto PlayerPosition { get; set; } = new Vec3Dto();
        public List<ShapeType> CurrentShapes { get; set; } = new List<ShapeType>();
        public List<string> CollectedKeycardIds { get; set; } = new List<string>();
        public List<string> UnlockedAtmIds { get; set; } = new List<string>();
        public List<LaserSaveStateDto> LaserStates { get; set; } = new List<LaserSaveStateDto>();
        public List<DroneSaveStateDto> DroneStates { get; set; } = new List<DroneSaveStateDto>();
    }

    /// <summary>
    /// 1 bản ghi trong bảng xếp hạng điểm cao (highscore.json).
    /// </summary>
    public class HighScoreEntryDto
    {
        public string PlayerName { get; set; }
        public string LevelId { get; set; }
        public int Score { get; set; }
        public string CompletedAtUtc { get; set; }
    }
}