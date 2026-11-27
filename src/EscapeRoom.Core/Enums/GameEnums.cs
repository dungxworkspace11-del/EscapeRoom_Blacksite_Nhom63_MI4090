namespace EscapeRoom.Core.Enums
{
    /// <summary>
    /// Trạng thái vòng đời tổng thể của trò chơi (dùng cho State Pattern).
    /// </summary>
    public enum GameStateType
    {
        MainMenu = 0,
        Playing = 1,
        Paused = 2,
        Victory = 3,
        GameOver = 4
    }

    /// <summary>
    /// Các loại hình khối hiển thị trên cột mật mã (Màn 1-5 dùng 3 hình đầu, Màn 6-10 dùng cả 4).
    /// </summary>
    public enum ShapeType
    {
        Cube = 0,
        Sphere = 1,
        Cylinder = 2,
        Capsule = 3
    }

    /// <summary>
    /// Màu định danh của máy ATM và cột hình phát sáng tương ứng.
    /// </summary>
    public enum AtmColor
    {
        Green = 0,
        Red = 1,
        Purple = 2,
        Yellow = 3,
        Cyan = 4
    }

    /// <summary>
    /// Trạng thái hoạt động của máy ATM (dùng cho State Machine thiết bị).
    /// </summary>
    public enum AtmStateType
    {
        Locked = 0,
        Active = 1,
        Solved = 2
    }

    /// <summary>
    /// 4 trạng thái FSM của AI Security Drone.
    /// </summary>
    public enum DroneStateType
    {
        Patrol = 0,
        Alert = 1,
        Chase = 2,
        Return = 3
    }

    /// <summary>
    /// Mức độ khó của chiến lược AI Drone (dùng cho Strategy Pattern).
    /// </summary>
    public enum DroneDifficulty
    {
        Easy = 0,
        Hard = 1
    }

    /// <summary>
    /// Loại ô trên lưới phòng (dùng cho RoomGrid và thuật toán A*).
    /// </summary>
    public enum GridCellType
    {
        Empty = 0,
        Wall = 1,
        Obstacle = 2
    }

    /// <summary>
    /// Các hành động điều khiển trừu tượng (cấm hard-code phím trong Core).
    /// </summary>
    public enum InputActionType
    {
        Interact = 0,
        Hint = 1,
        Pause = 2
    }

    /// <summary>
    /// Các sự kiện âm thanh phát ra qua Observer Pattern.
    /// </summary>
    public enum AudioEventType
    {
        AtmInteract = 0,
        AtmLocked = 1,
        AtmUnlocked = 2,
        KeycardPickup = 3,
        LaserHit = 4,
        DroneAlert = 5,
        DoorUnlocked = 6,
        Victory = 7,
        GameOver = 8
    }
}