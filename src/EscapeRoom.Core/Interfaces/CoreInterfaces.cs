using System.Collections.Generic;
using EscapeRoom.Core.DTOs;
using EscapeRoom.Core.Entities;
using EscapeRoom.Core.Enums;

namespace EscapeRoom.Core.Interfaces
{
    /// <summary>
    /// Hợp đồng nhận điều khiển trừu tượng (tách biệt hoàn toàn Core khỏi Unity Input System).
    /// </summary>
    public interface IInputProvider
    {
        bool IsActionPressed(InputActionType action);
        Vec3 GetPlayerPosition();
        void RebindKey(InputActionType action, string newKeyName);
        string GetBoundKeyName(InputActionType action);
    }

    /// <summary>
    /// Observer nhận sự kiện cập nhật giao diện HUD (Core chỉ phát sự kiện, không biết UI).
    /// </summary>
    public interface IHudObserver
    {
        void OnTimerChanged(float remainingSeconds);
        void OnScoreChanged(int newScore);
        void OnShapeChanged(int slotIndex, ShapeType newShape);
        void OnInventoryChanged(IReadOnlyList<string> keycardIds);
        void OnAtmProximityChanged(string atmId, bool isInRange, string promptMessage);
        void OnHintProvided(string hintMessage);
        void OnDoorUnlocked();
        void OnGameStateChanged(GameStateType newState);
    }

    /// <summary>
    /// Observer nhận sự kiện phát hiệu ứng âm thanh SFX / BGM.
    /// </summary>
    public interface IAudioObserver
    {
        void OnPlayAudio(AudioEventType audioEvent);
    }

    /// <summary>
    /// Hợp đồng lưu và tải tiến trình chơi JSON (Save/Load 100% trạng thái 2 phân hệ).
    /// </summary>
    public interface ISaveStorage
    {
        void Save(string slotName, GameSaveDto saveData);
        GameSaveDto Load(string slotName);
        bool Exists(string slotName);
        void Delete(string slotName);
    }

    /// <summary>
    /// Hợp đồng lưu và đọc bảng xếp hạng điểm cao (highscore.json).
    /// </summary>
    public interface IHighScoreStorage
    {
        IReadOnlyList<HighScoreEntryDto> LoadAll();
        void SaveEntry(HighScoreEntryDto entry);
    }

    /// <summary>
    /// Hợp đồng nạp dữ liệu 10 màn chơi (level_01..10.json) và file cân bằng game (config.json).
    /// </summary>
    public interface ILevelRepository
    {
        LevelDataDto LoadLevel(string levelId);
        IReadOnlyList<string> GetAvailableLevelIds();
        GameConfigDto LoadGameConfig();
    }

    /// <summary>
    /// Hợp đồng chung cho mọi đối tượng người chơi có thể bấm phím tương tác.
    /// </summary>
    public interface IInteractable
    {
        string Id { get; }
        bool CanInteract(IReadOnlyCollection<string> ownedKeycardIds);
        InteractionResult Interact(IReadOnlyCollection<string> ownedKeycardIds);
    }

    /// <summary>
    /// Hợp đồng máy ATM (nền tảng cho Decorator Pattern: LockedAtmDecorator, LinkedAtmDecorator).
    /// </summary>
    public interface IAtmDevice : IInteractable
    {
        AtmColor Color { get; }
        AtmStateType State { get; }
        int PrimarySlotIndex { get; }
        IReadOnlyList<int> AffectedSlotIndices { get; }
        bool IsLocked { get; }
        string RequiredKeycardId { get; }
        void Unlock();
        void MarkSolved();
    }

    /// <summary>
    /// Hợp đồng bản đồ lưới phòng (TV2 cài đặt trong World/, TV1 dùng cho A* Pathfinding).
    /// </summary>
    public interface IRoomGrid
    {
        int Width { get; }
        int Height { get; }
        float CellSize { get; }
        Vec3 Origin { get; }
        bool IsInBounds(GridCoord coord);
        bool IsWalkable(GridCoord coord);
        GridCellType GetCellType(GridCoord coord);
        GridCoord WorldToGrid(Vec3 worldPosition);
        Vec3 GridToWorld(GridCoord coord);
    }

    /// <summary>
    /// Hợp đồng chiến lược AI cho Security Drone (Strategy Pattern do TV1 cài đặt).
    /// </summary>
    public interface IDroneAIStrategy
    {
        DroneDifficulty Difficulty { get; }
        Vec3 ComputeNextPosition(DroneContextDto context, IRoomGrid grid, float deltaTime);
    }

    /// <summary>
    /// Hợp đồng trạng thái vòng đời trò chơi (State Pattern do TV1 cài đặt).
    /// </summary>
    public interface IGameState
    {
        GameStateType StateType { get; }
        void Enter();
        void Update(float deltaTime);
        void Exit();
    }

    /// <summary>
    /// Hợp đồng đóng gói thao tác người chơi (Command Pattern do TV1 cài đặt).
    /// </summary>
    public interface ICommand
    {
        void Execute();
    }
}