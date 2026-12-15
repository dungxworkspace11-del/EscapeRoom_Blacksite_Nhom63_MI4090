# Escape Room 3D — MI4090 (K69)

Dự án Bài tập lớn môn **Lập trình hướng đối tượng (MI4090)** xây dựng game giải đố Escape Room 3D góc nhìn thứ nhất trên **Unity 6 (`6000.3.29f1` URP)** theo kiến trúc **3 tầng tách biệt hoàn toàn Core Logic thuần C# (`netstandard2.1`, 0% `UnityEngine`)** khỏi tầng dữ liệu JSON và tầng trình diễn Unity.

---

## 1. Kiến trúc 3 tầng & Phân công Nhóm 02 người

### Kiến trúc 3 tầng (Acyclic Dependency)
1. **`src/EscapeRoom.Core`** (`netstandard2.1`, `<Nullable>disable</Nullable>`, **0% `UnityEngine`**):
   - Chứa toàn bộ luật chơi, State Machine, Command Pattern, Scoring Strategy, AI Security Drone (A* + FSM + Strategy), World/Devices (Factory Method + Decorator), Swept AABB Collision và BFS Puzzle Hint Solver.
   - Chỉ giao tiếp ra ngoài qua hợp đồng trong `Interfaces/CoreInterfaces.cs`, `DTOs/GameDtos.cs`, `Enums/GameEnums.cs` và `Entities/`.
2. **`src/EscapeRoom.Data`** (`netstandard2.1`, `Newtonsoft.Json 13.0.4`):
   - Cài đặt `ILevelRepository` (`JsonLevelLoader`), `ISaveStorage` (`JsonSaveManager`), `IHighScoreStorage` (`HighScoreBoard`), cùng các ngoại lệ tùy chỉnh (`InvalidLevelDataException`, `SaveCorruptedException`).
   - Lưu trữ 10 màn chơi dữ liệu (`Levels/level_01.json` .. `level_10.json`) và thông số cân bằng (`Config/config.json`).
3. **`src/EscapeRoom.App`** (Unity `6000.3.29f1`, URP):
   - Tầng Presentation mỏng: `Scene_MainMenu.unity` (`MainMenuController`), `Scene_Gameplay.unity` (`GameplayController` làm Composition Root nối `GameSession`, `HudView : IHudObserver`, `LevelSceneBuilder`, `UnityInputAdapter : IInputProvider`, `AudioManager : IAudioObserver`, `VfxPool` và 7 `*View` 3D).

### Ma trận phân công dọc (TV1 vs TV2)
| Thành viên | Phạm vi sở hữu trong mã nguồn | Pattern / Thuật toán chính |
| :--- | :--- | :--- |
| **TV1** | `Core/States/`, `Core/Commands/`, `Core/Rules/`, `Core/AI/`, tích hợp Pha 5 `GameplayController` ↔ `GameSession`, `tests/...` (TV1 + Mocks), `README.md`, `docs/TV1_*.md` | **State**, **Command**, **Observer** (`IHudObserver`, `IAudioObserver`), **Strategy + Template Method** (`IDroneAIStrategy`, `IScoringStrategy`), **A\* Pathfinding** (Manhattan + Min-Heap), **Drone FSM** |
| **TV2** | `Core/Interfaces/`, `Core/Enums/`, `Core/DTOs/`, `Core/Entities/`, `Core/Devices/`, `Core/World/`, `Core/Collision/`, `Core/Solver/`, toàn bộ `EscapeRoom.Data/`, `App` (Scene, Prefab, `MainMenuController`, `HudView`, `UiElementFactory`, `Views/`, `Audio/`, `Input/`, `Builder/`, `Pool/`), 4 file test TV2 | **Factory Method** (`PuzzleDeviceFactoryBase`), **Decorator** (`LockedAtmDecorator`, `LinkedAtmDecorator`), **Swept AABB (Slab Method)**, **BFS PuzzleHintSolver**, **Object Pool** (`VfxPool`), **JSON Data Persistence** |

---

## 2. Cấu trúc thư mục dự án

```text
EscapeRoom_NhomXX_v2026/
├── EscapeRoom.sln
├── README.md
├── sync-to-unity.ps1                     # Build Release & đồng bộ DLL + JSON sang Unity
├── docs/                                 # Tài liệu thiết kế, UML, Ma trận test & Bug Log
│   ├── TV1_Algorithms_And_Specs.md
│   ├── TV1_UML_Diagrams.md
│   └── TV1_Test_Traceability_And_BugLog.md
├── src/
│   ├── EscapeRoom.Core/                  # Tầng 1: Pure C# Core (netstandard2.1, 0% UnityEngine)
│   │   ├── AI/                           # AStarPathfinder, DroneFsm, DroneAIStrategyBase, Easy/Hard, SecurityDrone
│   │   ├── Collision/                    # CollisionDetector (Swept AABB), CollisionFrameResult
│   │   ├── Commands/                     # InteractCommand, HintCommand, PauseCommand
│   │   ├── Devices/                      # AtmDevice, Decorators, DoorLock, KeycardItem, LaserTrap, ShapeSlot, Factory
│   │   ├── DTOs/                         # GameDtos.cs
│   │   ├── Entities/                     # Vec3, GridCoord, AabbBounds, RoomEntity
│   │   ├── Enums/                        # GameEnums.cs
│   │   ├── Interfaces/                   # CoreInterfaces.cs
│   │   ├── Rules/                        # GameSession, RuleEngine, ScoreCalculator, Strategies
│   │   ├── Solver/                       # PuzzleHintSolver (BFS), PuzzleHintResult
│   │   ├── States/                       # GameStateBase, GameStateMachine, MainMenu/Playing/Paused/Victory/GameOver
│   │   └── World/                        # RoomLevel, RoomGrid, GridCell, PlayerInventory, ClueNote
│   ├── EscapeRoom.Data/                  # Tầng 2: Data Persistence (Newtonsoft.Json)
│   │   ├── Config/config.json
│   │   ├── Exceptions/                   # InvalidLevelDataException, SaveCorruptedException
│   │   ├── Levels/level_01..10.json
│   │   ├── HighScoreBoard.cs
│   │   ├── JsonLevelLoader.cs
│   │   └── JsonSaveManager.cs
│   └── EscapeRoom.App/                   # Tầng 3: Unity 6000.3.29f1 URP
│       ├── Assets/_Project/
│       │   ├── Plugins/                  # EscapeRoom.Core.dll, EscapeRoom.Data.dll
│       │   ├── Scenes/                   # Scene_MainMenu.unity (0), Scene_Gameplay.unity (1)
│       │   ├── Scripts/                  # Audio, Bridge (GameplayController), Builder, Input, Pool, UI (MainMenu/HudView), Views
│       │   └── ...
│       └── Assets/StreamingAssets/       # Config/config.json & Levels/level_01..10.json
└── tests/
    └── EscapeRoom.Core.Tests/            # Bộ test xUnit (net10.0)
        ├── Mocks/Tv1TestDoubles.cs       # Mock cô lập TV2 & Observer test doubles
        ├── CollisionDetectorTests.cs
        ├── DataPersistenceAndExceptionsTests.cs
        ├── DroneAiAndPathfindingTests.cs
        ├── FactoryAndDecoratorTests.cs
        ├── GameSessionAndRulesTests.cs
        └── PuzzleHintSolverTests.cs
```

---

## 3. Yêu cầu môi trường (Clean-room Setup)

- **.NET SDK** (hỗ trợ build `netstandard2.1` và chạy test `net10.0`, ví dụ `.NET 10 SDK`).
- **Unity Hub & Unity Editor `6000.3.29f1`** (theo `src/EscapeRoom.App/ProjectSettings/ProjectVersion.txt`) kèm module **Universal Render Pipeline (URP)** và **Windows Build Support (IL2CPP/Mono)** nếu build `.exe`.
- **Hệ điều hành**: Windows 10/11 (PowerShell 5.1+ để chạy `sync-to-unity.ps1`).

---

## 4. Build & Chạy kiểm thử tự động (.NET CLI)

Mở terminal tại thư mục gốc repository:

```powershell
# 1. Restore & Build toàn bộ solution (Debug)
dotnet restore EscapeRoom.sln
dotnet build EscapeRoom.sln --no-restore

# 2. Chạy toàn bộ bộ test xUnit (40 tests: 24 TV1 + 16 TV2)
dotnet test EscapeRoom.sln --no-build --verbosity normal
```

Kiểm chứng nhanh Core không phụ thuộc UnityEngine:
```powershell
Select-String -Path (Get-ChildItem src\EscapeRoom.Core -Recurse -Filter *.cs).FullName -Pattern "using UnityEngine"
```
(Kết quả phải trống hoàn toàn.)

---

## 5. Đồng bộ sang Unity & Chạy thử trong Unity Editor

1. **Đồng bộ DLL (`Release`) và JSON cấu hình vào Unity**:
   ```powershell
   ./sync-to-unity.ps1
   ```
   Script sẽ build `EscapeRoom.Data` (và `EscapeRoom.Core`) ở cấu hình `Release`, rồi copy `EscapeRoom.Core.dll`, `EscapeRoom.Data.dll` vào `src/EscapeRoom.App/Assets/_Project/Plugins/` và copy `config.json` + `level_01..10.json` vào `src/EscapeRoom.App/Assets/StreamingAssets/`.

2. **Mở dự án trên Unity Hub**:
   - Mở **Unity Hub** -> **Add** -> **Add project from disk** -> chọn thư mục `src/EscapeRoom.App`.
   - Mở dự án bằng đúng phiên bản **Unity `6000.3.29f1`**.

3. **Mở đúng Scene khởi động**:
   - Trong cửa sổ **Project**, mở `Assets/_Project/Scenes/Scene_MainMenu.unity` (đã cấu hình là scene `0` trong `EditorBuildSettings.asset`, tiếp theo là `Scene_Gameplay.unity`).
   - Khi chọn màn chơi hoặc tải Save, `MainMenuController` truyền ngữ cảnh qua `GameLaunchContext` sang `Scene_Gameplay.unity`, nơi `GameplayController` (Composition Root) khởi tạo `GameSession`, gắn `HudView` & `AudioManager` làm Observer và đồng bộ 7 `*View` 3D.

4. **Bấm Play & Kiểm thử 10 màn chơi (`LV01`–`LV10`)**:
   - Tại `Scene_MainMenu`, chọn **CHOI MOI (MAN 1)**, **CHON MAN CHOI (1 - 10)**, **TIEP TUC / LOAD SAVE**, **BANG XEP HANG** hoặc **CAI DAT**.

---

## 6. Danh sách 10 màn chơi & Phím điều khiển

### Tổng quan 10 màn chơi (`src/EscapeRoom.Data/Levels/`)
| Level | Tên màn | Khung phòng | Giới hạn | Số hình × Cột | ATM / Thẻ / Laser / Drone |
| :--- | :--- | :--- | :---: | :---: | :---: |
| `LV01` | Man 1 - Khoi dong | `Room_Small` | 90s | 3 × 3 | 3 / 0 / 0 / 0 |
| `LV02` | Man 2 - Dao vi tri | `Room_Small` | 80s | 3 × 3 | 3 / 0 / 0 / 0 |
| `LV03` | Man 3 - Bon tru tin hieu | `Room_Small` | 75s | 3 × 4 | 4 / 0 / 0 / 0 |
| `LV04` | Man 4 - Niem phong the tu | `Room_Medium` | 90s | 3 × 3 | 3 / 1 / 0 / 0 |
| `LV05` | Man 5 - Mach lien ket | `Room_Medium` | 95s | 3 × 3 | 3 / 0 / 0 / 0 |
| `LV06` | Man 6 - Ma tran bon hinh | `Room_Medium` | 110s | 4 × 4 | 4 / 1 / 0 / 0 |
| `LV07` | Man 7 - Hanh lang Laser | `Room_Partitioned` | 105s | 4 × 4 | 4 / 0 / 2 / 0 |
| `LV08` | Man 8 - Mat than tuan tra | `Room_Partitioned` | 115s | 4 × 4 | 4 / 0 / 0 / 1 |
| `LV09` | Man 9 - Truy duoi | `Room_Partitioned` | 125s | 4 × 4 | 4 / 1 / 0 / 1 |
| `LV10` | Man 10 - Thoat hiem cuoi cung | `Room_Partitioned` | 150s | 4 × 5 | 5 / 2 / 2 / 2 |

### Bảng điều khiển & Cài đặt trong Pause (`PauseOverlay` / `SettingsOverlay`)
| Phím mặc định | Hành động | Ghi chú |
| :--- | :--- | :--- |
| `W / A / S / D` (hoặc Phím mũi tên) | Di chuyển nhân vật | Khóa khi ở `Paused`, `Victory`, `GameOver` |
| Chuột (`Mouse`) | Xoay góc nhìn thứ nhất | Tự động khóa con trỏ khi `Playing`, mở lại khi `Paused` |
| `Left Shift` | Chạy nhanh (Sprint) | Starter Assets FirstPersonController |
| `Space` | Nhảy | Starter Assets FirstPersonController |
| `E` (đổi được sang bất kỳ phím nào) | Tương tác ATM gần nhất | Mở khóa ATM (nếu có thẻ từ) hoặc xoay cột hình |
| `H` (đổi được sang bất kỳ phím nào) | Xin gợi ý bước đi tối ưu (BFS) | Trừ `HintPenaltyScore = 50` điểm (không âm) |
| `Esc` (đổi được trong Settings) | Tạm dừng / Tiếp tục (`Paused` ↔ `Playing`) | Đóng băng bộ đếm thời gian, Drone và Laser |

Trong màn hình **Pause & Settings**, người chơi có thể:
- Lưu tiến trình (**Luu tien trinh** -> `save_slot_1.json`) và Tải lại (**Tai tien trinh**).
- Hoán đổi chiến lược AI Drone tại runtime (**Drone AI: Easy ↔ Hard**).
- Hoán đổi chiến lược tính điểm tại runtime (**Tinh diem: Standard (1.0x) ↔ TimeBonus (1.5x)**).
- Điều chỉnh thanh trượt âm lượng **BGM / SFX**, **Mute/Unmute** và **Rebind phím bấm** (lưu bền vững bằng `PlayerPrefs`, có nút khôi phục mặc định `E / H / Esc`).

---

## 7. Hướng dẫn Build file thực thi Windows (`.exe`)

1. Chạy `./sync-to-unity.ps1` để đảm bảo `Plugins/*.dll` và `StreamingAssets/*` mới nhất.
2. Mở dự án trong Unity `6000.3.29f1` và kiểm tra **File -> Build Profiles / Build Settings**:
   - Đảm bảo thứ tự scene trong `EditorBuildSettings.asset` là: `0: Assets/_Project/Scenes/Scene_MainMenu.unity`, `1: Assets/_Project/Scenes/Scene_Gameplay.unity`.
   - Chọn Platform **Windows** (Architecture `x86_64`).
4. Nhấn **Build** (hoặc **Build And Run**), chọn thư mục xuất ngoài repo (ví dụ `Builds/Win64/`).
5. Chạy file `.exe` đã xuất trong thư mục build (thư mục `*_Data/StreamingAssets/` phải nằm cùng cấp với `.exe` — Unity tự sao chép khi build).

---

## 8. Tài liệu kỹ thuật phần TV1
- [Đặc tả Luật chơi, Use Case & Thuật toán TV1](docs/TV1_Algorithms_And_Specs.md)
- [Hệ thống Sơ đồ UML 2.5 & Package 3 tầng (TV1 + Giao tiếp TV2)](docs/TV1_UML_Diagrams.md)
- [Ma trận Kiểm thử, Mutation Check, Bug Log & Playtest TV1](docs/TV1_Test_Traceability_And_BugLog.md)
