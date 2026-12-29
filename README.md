# BLACKSITE-09 — Escape Room 3D (MI4090 — Nhóm 63)

Dự án Bài tập lớn môn **Lập trình hướng đối tượng (MI4090)** xây dựng game giải đố Escape Room 3D góc nhìn thứ nhất/thứ ba (**BLACKSITE-09**) trên **Unity 6 (`6000.3.29f1` URP)** theo kiến trúc **3 tầng tách biệt hoàn toàn Core Logic thuần C# (`netstandard2.1`, 0% `UnityEngine`)** khỏi tầng dữ liệu JSON và tầng trình diễn Unity.

- **Lớp học phần**: `174374-MI4090` — **Nhóm 63**
- **Giảng viên hướng dẫn**: **TS. Trần Ngọc Thăng**
- **Thành viên thực hiện**:
  - **TV1**: Nguyễn Huy Đức (`202418871`)
  - **TV2**: Nguyễn Tiến Dũng (`202418878`)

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
   - Tầng Presentation mỏng: `Scene_MainMenu.unity` (`MainMenuController`), `Scene_Gameplay.unity` (`GameplayController` làm Composition Root nối `GameSession`, `HudView : IHudObserver`, `LevelSceneBuilder`, `UnityInputAdapter : IInputProvider`, `AudioManager : IAudioObserver`, `VfxPool`, `SaveSlotRegistry`, `WalkiePhoneOverlay`, `ComputerHologramModal`, `AdminConsoleOverlay`, `PlayerRigController` và các `*View` 3D).

### Ma trận phân công dọc (TV1 vs TV2)
| Thành viên | Phạm vi sở hữu trong mã nguồn | Pattern / Thuật toán chính |
| :--- | :--- | :--- |
| **TV1 — Nguyễn Huy Đức (`202418871`)** | `Core/States/`, `Core/Commands/`, `Core/Rules/`, `Core/AI/`, tích hợp Pha 5 `GameplayController` ↔ `GameSession`, `tests/...` (24 test TV1 + Mocks), `README.md`, `docs/TV1_*.md` | **State**, **Command**, **Observer** (`IHudObserver`, `IAudioObserver`), **Strategy + Template Method** (`IDroneAIStrategy`, `IScoringStrategy`), **A\* Pathfinding** (Manhattan + Min-Heap), **Drone FSM** |
| **TV2 — Nguyễn Tiến Dũng (`202418878`)** | `Core/Interfaces/`, `Core/Enums/`, `Core/DTOs/`, `Core/Entities/`, `Core/Devices/`, `Core/World/`, `Core/Collision/`, `Core/Solver/`, toàn bộ `EscapeRoom.Data/`, `App` (Scene, Prefab, `MainMenuController`, `HudView`, `UiElementFactory`, `Views/`, `Audio/`, `Input/`, `Builder/`, `Pool/`), 4 file test TV2 (20 test) | **Factory Method** (`PuzzleDeviceFactoryBase`), **Decorator** (`LockedAtmDecorator`, `LinkedAtmDecorator`), **Swept AABB (Slab Method)**, **BFS PuzzleHintSolver**, **Object Pool** (`VfxPool`), **JSON Data Persistence** |

---

## 2. Cấu trúc thư mục dự án

```text
BTL_OOP_Nhom63_BLACKSITE09/
├── EscapeRoom.sln
├── README.md
├── GAME_LORE_AND_DIALOGUE.json           # Cốt truyện BLACKSITE-09, hội thoại K.A.I & dữ liệu máy tính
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
│       │   ├── Scripts/                  # Audio, Bridge (GameplayController, SaveSlotRegistry, AdminModeService), Builder, Editor (BlacksiteReleaseBuildTool), Input, Player (PlayerRigController), Pool, UI, Views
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

# 2. Chạy toàn bộ bộ test xUnit (44 tests: 24 TV1 + 20 TV2; trong đó CollisionDetectorTests có 8 [Fact])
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

## 6. Danh sách 10 màn chơi, Tính năng & Phím điều khiển

### Tổng quan 10 màn chơi (`src/EscapeRoom.Data/Levels/level_01..10.json`)
| Level | Tên phân khu (`LevelName`) | Prefab phòng | Giới hạn | Số hình × Cột | ATM / Thẻ / Laser / Drone |
| :--- | :--- | :---: | :---: | :---: | :---: |
| `LV01` | Phân Khu A1 - Khu Buồng Giam | `Room_01` | 120s | 3 × 3 | 3 / 0 / 0 / 0 |
| `LV02` | Phân Khu A2 - Buồng Khử Trùng | `Room_02` | 110s | 3 × 3 | 3 / 0 / 0 / 0 |
| `LV03` | Phân Khu B1 - Phòng Máy Chủ | `Room_03` | 105s | 3 × 4 | 4 / 0 / 0 / 0 |
| `LV04` | Phân Khu B2 - Kho Mẫu Vật | `Room_04` | 130s | 3 × 3 | 3 / 1 / 0 / 0 |
| `LV05` | Phân Khu C1 - Phòng Mạch Điện | `Room_05` | 135s | 3 × 3 | 3 / 0 / 0 / 0 |
| `LV06` | Phân Khu C2 - Khoang Ngủ Đông | `Room_06` | 155s | 4 × 4 | 4 / 1 / 0 / 0 |
| `LV07` | Phân Khu D1 - Hành Lang Cách Ly Laser | `Room_07` | 180s | 4 × 4 | 4 / 0 / 2 / 0 |
| `LV08` | Phân Khu D2 - Trạm An Ninh | `Room_08` | 170s | 4 × 4 | 4 / 0 / 0 / 1 |
| `LV09` | Phân Khu E1 - Kho Lưu Trữ Ký Ức | `Room_09` | 200s | 4 × 4 | 4 / 1 / 0 / 1 |
| `LV10` | Phân Khu E2 - Lõi MNEMOS | `Room_10` | 240s | 4 × 5 | 5 / 2 / 2 / 2 |

### Bảng điều khiển & Tính năng nổi bật (`BLACKSITE-09`)
| Phím mặc định | Hành động | Ghi chú |
| :--- | :--- | :--- |
| `W / A / S / D` (hoặc Phím mũi tên) | Di chuyển nhân vật | Khóa khi ở `Paused`, `Victory`, `GameOver` hoặc mở modal |
| Chuột (`Mouse`) | Xoay camera | Tự động khóa con trỏ khi `Playing`, mở lại khi `Paused`/Modal |
| `Left Shift` | Chạy nhanh (Sprint) | `PlayerRigController` / FirstPersonController |
| `Space` | Nhảy | `PlayerRigController` / FirstPersonController |
| `E` (đổi được trong Settings) | Tương tác ATM / Computer Hologram / Bảng manh mối / Nhặt bộ đàm | Mở khóa ATM (nếu có thẻ từ), xoay cột hình hoặc mở `ComputerHologramModal` đọc tệp cốt truyện |
| `H` (đổi được trong Settings) | Xin gợi ý bước đi tối ưu (BFS) | Trừ `HintPenaltyScore = 50` điểm (không âm) |
| `J` | Mở / Đóng Bộ đàm cầm tay (`Walkie-Phone`) | Xem nhật ký hội thoại K.A.I & tài liệu giải mã từ `GAME_LORE_AND_DIALOGUE.json` (`WalkiePhoneOverlay`) |
| `F` | Bật / Tắt Đèn pin cầm tay (`Flashlight`) | Chiếu sáng khu vực tối trong cơ sở BLACKSITE-09 |
| `V` | Chuyển góc nhìn (`POV`) | Chuyển đổi góc nhìn thứ nhất (1st-person) ↔ thứ ba (3rd-person) |
| `Esc` (đổi được trong Settings) | Tạm dừng / Tiếp tục (`Paused` ↔ `Playing`) | Đóng băng bộ đếm thời gian, Drone và Laser |
| `F1` | Mở / Đóng Admin Console (`AdminModeService`) | Dịch chuyển nhanh `LV01`–`LV10`, God Mode, đóng băng giờ, mở khóa cửa, Live Telemetry, reload lore |
| `F2` | Bật / Tắt NoClip (Admin) | Bay tự do xuyên vật cản để kiểm thử không gian 3D |
| `F3` | Ẩn / Hiện toàn bộ HUD (Admin) | Chế độ sạch HUD phục vụ chụp ảnh / quay phim báo cáo |

Trong màn hình **Pause & Settings** và **Quản lý File Lưu (`SaveSlotMenuModal`)**, người chơi có thể:
- **Lưu & Tải không giới hạn slot đặt tên tùy ý** thông qua `SaveSlotRegistry` (lưu song song `<slot>.json` + `<slot>.meta.json`) kèm kênh tự động lưu **`autosave`** (bảo toàn vị trí nhân vật, thẻ từ, trạng thái cột hình, đồng hồ, điểm, Drone và tiến trình hack máy tính/bộ đàm).
- **Cốt truyện & Hội thoại động (`GAME_LORE_AND_DIALOGUE.json`)**: Đồng bộ hội thoại K.A.I trên Walkie-Phone `[J]` và hồ sơ phân khu trên Computer Hologram `[E]`.
- Hoán đổi chiến lược AI Drone tại runtime (**Drone AI: Easy ↔ Hard**).
- Hoán đổi chiến lược tính điểm tại runtime (**Tinh diem: Standard (1.0x) ↔ TimeBonus (1.5x)**).
- Điều chỉnh thanh trượt âm lượng **BGM / SFX**, **Mute/Unmute** và **Rebind phím bấm** (lưu bền vững bằng `PlayerPrefs`, có nút khôi phục mặc định `E / H / Esc`).

---

## 7. Hướng dẫn Build file thực thi Windows (`.exe`)

1. Chạy `./sync-to-unity.ps1` để đảm bảo `Plugins/*.dll` và `StreamingAssets/*` (`Config/config.json`, `Config/game_text_vn.json`, `Levels/level_01..10.json`) mới nhất.
2. Mở dự án `src/EscapeRoom.App` trong Unity `6000.3.29f1` và kiểm tra thứ tự scene trong `EditorBuildSettings.asset`:
   - `0: Assets/_Project/Scenes/Scene_MainMenu.unity`
   - `1: Assets/_Project/Scenes/Scene_Gameplay.unity`
3. **Cách khuyến nghị (1-click bằng công cụ Release tích hợp)**: trên thanh menu Unity Editor, chọn **`Tools -> EscapeRoom -> Build Windows x64 Release (.exe)`** (`BlacksiteReleaseBuildTool.cs`). Công cụ tự kiểm tra đầy đủ các file `StreamingAssets` JSON và xuất bản build chuẩn Windows `x86_64` tại **`Builds/BLACKSITE09_Win64/BLACKSITE09.exe`**.
4. *(Tùy chọn thủ công)* Có thể mở **File -> Build Profiles / Build Settings**, chọn Platform **Windows** (`x86_64`), nhấn **Build** và trỏ thư mục đích tới `Builds/BLACKSITE09_Win64/BLACKSITE09.exe`.
5. Chạy file **`Builds/BLACKSITE09_Win64/BLACKSITE09.exe`** (thư mục `BLACKSITE09_Data/StreamingAssets/` nằm cùng cấp với `.exe` do Unity tự sao chép khi build).

---

## 8. Tài liệu kỹ thuật phần TV1
- [Đặc tả Luật chơi, Use Case & Thuật toán TV1](docs/TV1_Algorithms_And_Specs.md)
- [Hệ thống Sơ đồ UML 2.5 & Package 3 tầng (TV1 + Giao tiếp TV2)](docs/TV1_UML_Diagrams.md)
- [Ma trận Kiểm thử, Mutation Check, Bug Log & Playtest TV1](docs/TV1_Test_Traceability_And_BugLog.md)
