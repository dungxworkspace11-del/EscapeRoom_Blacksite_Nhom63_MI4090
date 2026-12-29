# BLACKSITE-09 - Escape Room 3D (MI4090 - Nhóm 63)

Đồ án Bài tập lớn học phần **Lập trình hướng đối tượng (MI4090)** xây dựng trò chơi phiêu lưu giải đố thoát hiểm 3D góc nhìn thứ nhất/thứ ba (**BLACKSITE-09**) trên **Unity 6 (`6000.3.29f1` URP)** theo kiến trúc **3 tầng tách biệt hoàn toàn (Acyclic Dependency)**, trong đó toàn bộ tầng logic lõi viết bằng C# thuần (`netstandard2.1`, **0% `UnityEngine`**).

- **Đơn vị:** Khoa Toán – Tin, Đại học Bách khoa Hà Nội (HUST)
- **Lớp học phần:** `174374-MI4090` - **Nhóm 63**
- **Giảng viên hướng dẫn:** **TS. Trần Ngọc Thăng**
- **Thành viên thực hiện:**
  - **TV1:** Nguyễn Huy Đức (`202418871`) - Git: `jackOfNoneTrade`
  - **TV2:** Nguyễn Tiến Dũng (`202418878`) - Git: `Nguyen Tien Dung`

---

## 1. Kiến trúc 3 tầng & Phân công Nhóm 02 người

### Kiến trúc 3 tầng (Acyclic Dependency)
1. **`src/EscapeRoom.Core`** (`netstandard2.1`, `<Nullable>disable</Nullable>`, **44 tệp `.cs`**, **0% `UnityEngine`**):
   - Chứa toàn bộ luật chơi (`R01`–`R10`), State Machine, Command Pattern, Scoring Strategy, AI Security Drone (A* Min-Heap + FSM + Strategy), World/Devices (Factory Method + Decorator), Swept AABB Collision (Slab Method) và BFS Puzzle Hint Solver.
   - Giao tiếp ra ngoài hoàn toàn qua 13 giao diện trong `Interfaces/CoreInterfaces.cs`, DTO (`DTOs/GameDtos.cs`), Enum (`Enums/GameEnums.cs`) và Value Objects (`Entities/`).
2. **`src/EscapeRoom.Data`** (`netstandard2.1`, `Newtonsoft.Json 13.0.4`, **5 tệp `.cs` + 11 tệp JSON**):
   - Cài đặt `ILevelRepository` (`JsonLevelLoader`), `ISaveStorage` (`JsonSaveManager`), `IHighScoreStorage` (`HighScoreBoard`) và 2 ngoại lệ tùy chỉnh (`InvalidLevelDataException`, `SaveCorruptedException`).
   - Lưu trữ 10 phân khu dữ liệu (`Levels/level_01.json` .. `level_10.json`) và thông số cân bằng (`Config/config.json`). Khi đồng bộ sang `StreamingAssets/` của Unity cùng tệp bản địa hóa `Config/game_text_vn.json` tạo thành **12 tệp JSON**.
3. **`src/EscapeRoom.App`** (Unity 6 `6000.3.29f1` URP, **49 Runtime `.cs` + 6 Editor `.cs`**):
   - Tầng trình diễn mỏng gồm 2 Scene (`Scene_MainMenu.unity` & `Scene_Gameplay.unity`), `GameplayController` đóng vai trò Composition Root nối `GameSession` với `HudView : IHudObserver`, `AudioManager : IAudioObserver`, `UnityInputAdapter : IInputProvider`, `LevelSceneBuilder`, `VfxPool`, `SaveSlotRegistry`, `WalkiePhoneOverlay`, `ComputerHologramModal`, `AdminConsoleOverlay`, `PlayerRigController` và các `*View` 3D.
4. **`tests/EscapeRoom.Core.Tests`** (`net10.0`, `xUnit 2.9.3`, **7 tệp `.cs`**, **44/44 PASS**):
   - Kiểm thử hoàn toàn Headless không cần mở Unity Editor (24 ca TV1 + 20 ca TV2 + 7 nhóm Test Doubles trong `Mocks/Tv1TestDoubles.cs`).

### Ma trận phân công dọc & Đối chiếu Git (`45 commits`, `29 non-merge`)
Lịch sử Git trên nhánh `main` gồm **45 commits** (**29 commits thực chất non-merge**: 13 TV1 / 16 TV2, trải dài 32 ngày từ `2026-11-27` đến `2026-12-29`). Tỷ lệ đóng góp lõi OOP thuần C# (`Core + Data + Tests`, 56 tệp `.cs`) đạt chuẩn cân đối **40%–60%** (`git blame`: **44,9% TV1 / 55,1% TV2**; theo tác giả khởi tạo tệp trong [TeamContributions.md](docs/Delivery/TeamContributions.md): **43,9% / 56,1%** lõi OOP và **58,9% / 41,1%** toàn bộ 111 tệp `.cs`).

| Thành viên | Phạm vi sở hữu trong mã nguồn | Pattern / Thuật toán chính | Kiểm thử & Hồ sơ |
| :--- | :--- | :--- | :--- |
| **TV1 - Nguyễn Huy Đức (`202418871`)** | `Core/States/`, `Core/Commands/`, `Core/Rules/`, `Core/AI/`, tích hợp Pha 5 `GameplayController` ↔ `GameSession`, hệ thống K.A.I / Walkie-Phone / Hologram / `SaveSlotRegistry` / `AdminConsole` | **State**, **Command**, **Observer** (`IHudObserver`, `IAudioObserver`), **Strategy + Template Method** (`IDroneAIStrategy`, `IScoringStrategy`), **A\* Pathfinding** (Manhattan + Min-Heap), **Drone FSM** | **24/44 xUnit tests** + 7 nhóm Mocks (`Tv1TestDoubles.cs`), báo cáo LaTeX & tài liệu kỹ thuật |
| **TV2 - Nguyễn Tiến Dũng (`202418878`)** | `Core/Interfaces/`, `Enums/`, `DTOs/`, `Entities/`, `Devices/`, `World/`, `Collision/`, `Solver/`, toàn bộ `EscapeRoom.Data/` + 10 màn JSON, nền `App/` (2 Scenes, 10 Room Prefabs, `MainMenuController`, `HudView`, `Views/`, `Audio/`, `Input/`, `Builder/`, `Pool/`) | **Factory Method** (`PuzzleDeviceFactoryBase`), **Decorator** (`LockedAtmDecorator`, `LinkedAtmDecorator`), **Swept AABB (Slab Method)**, **BFS `PuzzleHintSolver`**, **Object Pool** (`VfxPool`), **JSON Data Persistence** | **20/44 xUnit tests** (4 tệp kiểm thử, duyệt đủ 10/10 JSON), cân bằng màn chơi & Unity 3D/UI |

---

## 2. Cấu trúc thư mục dự án

```text
BTL_OOP_Nhom63_BLACKSITE09/
├── BTL_OOP_Nhom63_BLACKSITE09_BaoCao.pdf  # Báo cáo học thuật chính thức (47 trang, đồng bộ với docs/latex_report/)
├── EscapeRoom.sln                         # Solution .NET (Core, Data, Core.Tests)
├── README.md                              # Tài liệu hướng dẫn chính
├── GAME_LORE_AND_DIALOGUE.json            # Cốt truyện BLACKSITE-09, thoại K.A.I & hồ sơ phân khu
├── sync-to-unity.ps1                      # Build Release, đồng bộ 2 DLL + 11 JSON sang Unity & đối chiếu SHA-256
├── .gitignore                             # Loại trừ cache Unity/.NET, Builds/, *.mp4, aux LaTeX
├── Builds/                                # [Đóng gói trên Google Drive, loại trừ khỏi GitHub do >100 MB]
│   └── BLACKSITE09_Win64/
│       └── BLACKSITE09.exe                # Bản thực thi độc lập Windows x64 (~456 MB)
├── docs/                                  # Hồ sơ thiết kế, QA, bàn giao, trình bày & báo cáo LaTeX
│   ├── AsBuilt.md                         # Bản đồ 1 trang: Kiến trúc & Luật chơi R01-R10 <-> Mã nguồn <-> Test
│   ├── GitVaBanGiao.md                    # Bảng kiểm hồ sơ bàn giao & hướng dẫn nghiệm thu
│   ├── Design/                            # Algorithms_And_Specs, UML_Diagrams, GameDesign_Lore, UnityMap_And_ModelGuide
│   ├── QA/                                # TestTraceability_And_BugLog, Compatibility, AutomatedTests, MutationTesting, Performance, Regression, Playtesting
│   ├── Delivery/                          # CleanRoom, TeamContributions, file-ownership.csv, git-history.txt
│   ├── Presentation/                      # Blacksite_Slide_OOP.pptx (~9,2 MB), README.md (+ video_demo.mp4 trên Drive)
│   └── latex_report/                      # Nguồn LaTeX (.tex), hình chụp (images/) & bản PDF biên dịch (47 trang)
├── src/
│   ├── EscapeRoom.Core/                   # Tầng 1: Pure C# Core (44 .cs, netstandard2.1, 0% UnityEngine)
│   │   ├── AI/                            # AStarPathfinder, DroneFsm, DroneAIStrategyBase, Easy/Hard, SecurityDrone
│   │   ├── Collision/                     # CollisionDetector (Swept AABB), CollisionFrameResult
│   │   ├── Commands/                      # InteractCommand, HintCommand, PauseCommand
│   │   ├── Devices/                       # AtmDevice, Decorators, DoorLock, KeycardItem, LaserTrap, ShapeSlot, Factory
│   │   ├── DTOs/                          # GameDtos.cs
│   │   ├── Entities/                      # Vec3, GridCoord, AabbBounds, RoomEntity
│   │   ├── Enums/                         # GameEnums.cs
│   │   ├── Interfaces/                    # CoreInterfaces.cs (13 interfaces)
│   │   ├── Rules/                         # GameSession, RuleEngine, ScoreCalculator, Scoring Strategies
│   │   ├── Solver/                        # PuzzleHintSolver (BFS), PuzzleHintResult
│   │   ├── States/                        # GameStateBase, GameStateMachine, 5 Concrete States
│   │   └── World/                         # RoomLevel, RoomGrid, GridCell, PlayerInventory, ClueNote
│   ├── EscapeRoom.Data/                   # Tầng 2: Data Persistence (5 .cs + 11 JSON, Newtonsoft.Json)
│   │   ├── Config/config.json
│   │   ├── Exceptions/                    # InvalidLevelDataException, SaveCorruptedException
│   │   ├── Levels/level_01..10.json
│   │   ├── HighScoreBoard.cs
│   │   ├── JsonLevelLoader.cs
│   │   └── JsonSaveManager.cs
│   └── EscapeRoom.App/                    # Tầng 3: Unity 6 (6000.3.29f1) URP (49 Runtime + 6 Editor .cs)
│       ├── Assets/_Project/
│       │   ├── Plugins/                   # EscapeRoom.Core.dll, EscapeRoom.Data.dll (đồng bộ từ Release)
│       │   ├── Scenes/                    # Scene_MainMenu.unity (0), Scene_Gameplay.unity (1)
│       │   └── Scripts/                   # Audio, Bridge, Builder, Editor, Input, Player, Pool, UI, Views
│       └── Assets/StreamingAssets/        # 12 JSON (config.json, game_text_vn.json, level_01..10.json)
└── tests/
    ├── Run-AllChecks.ps1                  # Cổng kiểm định 1 lệnh (4 gates: 0% Unity, Release build, 44 xUnit, SHA-256)
    └── EscapeRoom.Core.Tests/             # Bộ kiểm thử tự động xUnit (7 .cs, net10.0, 44/44 PASS)
```

---

## 3. Phân bổ Sản phẩm Bàn giao (GitHub vs Google Drive)

Do giới hạn dung lượng tệp tối đa **100 MB/file** của GitHub, các tệp nhị phân cỡ lớn (`Builds/BLACKSITE09_Win64/` và `docs/Presentation/video_demo.mp4`) được loại trừ qua `.gitignore` và đóng gói đầy đủ trong thư mục nộp bài **Google Drive**:

| Hạng mục bàn giao | GitHub (`main`) | Google Drive (Gói nộp bài) | Ghi chú kỹ thuật |
| :--- | :---: | :---: | :--- |
| Mã nguồn 3 tầng (`src/EscapeRoom.{Core,Data,App}`) & `tests/` | Có | Có (đã loại `Library/`, `bin/`, `obj/`) | Đầy đủ mã nguồn, Prefab, Scene, 2 DLL Plugin & 12 JSON |
| Báo cáo học thuật PDF (47 trang) & nguồn LaTeX (`docs/latex_report/`) | Có | Có | 2 bản PDF (gốc & `docs/latex_report/`) khớp tuyệt đối SHA-256 |
| Slide thuyết trình (`docs/Presentation/Blacksite_Slide_OOP.pptx`, ~9,2 MB) | Có | Có | Slide bảo vệ đồ án MI4090 Nhóm 63 |
| Toàn bộ hồ sơ Thiết kế, QA (CSV/MD) & Minh chứng Git (`docs/`) | Có | Có | Không chứa tệp ghi chú nội bộ ngoài phạm vi nộp |
| **Bản thực thi Windows x64 (`Builds/BLACKSITE09_Win64/BLACKSITE09.exe`, ~456 MB)** | Không (`.gitignore`) | **Có** | Chứa `sharedassets*.resS` >100 MB; tải từ Drive để chạy trực tiếp |
| **Video Demo Gameplay (`docs/Presentation/video_demo.mp4`, ~291 MB)** | Không (`.gitignore`) | **Có** | Vượt ngưỡng 100 MB của GitHub; xem trực tiếp trong thư mục nộp Drive |

---

## 4. Hướng dẫn Kiểm chứng Clean-Room (≤ 3 phút)

### Yêu cầu môi trường
- **.NET SDK** (hỗ trợ build `netstandard2.1` và chạy test `net10.0`, ví dụ `.NET 10 SDK`).
- **Windows 10/11** (PowerShell 5.1+).
- *(Chỉ cần khi mở mã nguồn Unity hoặc build lại `.exe`)* **Unity Hub & Unity Editor `6000.3.29f1`** (URP + Windows Build Support).

### Bước 1 - Chạy trọn gói 4 cổng kiểm định tự động (.NET CLI, ~8 giây)
Mở PowerShell tại thư mục gốc `BTL_OOP_Nhom63_BLACKSITE09/` và chạy:

```powershell
# Chạy 4 cổng: [1/4] 0% UnityEngine -> [2/4] Release build -> [3/4] 44/44 xUnit PASS -> [4/4] 13/13 SHA-256 match
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\Run-AllChecks.ps1
```

Kết quả mong đợi: `EXIT=0` gồm **0** tham chiếu `UnityEngine`/`UnityEditor` trong 49 tệp `Core + Data`, build `Release` **0 Warnings / 0 Errors**, **44/44 xUnit PASS** (xuất báo cáo vào `TestResults/core-results.{trx,csv}` và `core-console.log`), và **13/13 SHA-256 MATCH** (`2 DLL + 11 JSON`).

### Bước 2 - Xác thực đồng bộ Core/Data ↔ Unity (SHA-256 Drift Check)
```powershell
# Chỉ kiểm tra khớp SHA-256 giữa Core/Data và Unity Plugins/StreamingAssets (không build lại):
powershell -NoProfile -ExecutionPolicy Bypass -File .\sync-to-unity.ps1 -VerifyOnly

# Hoặc build lại Release và đồng bộ mới toàn bộ 2 DLL + 11 JSON khi vừa sửa mã nguồn:
powershell -NoProfile -ExecutionPolicy Bypass -File .\sync-to-unity.ps1
```

### Bước 3 - Chạy bản phát hành độc lập Windows x64 (`.exe`)
Từ gói bàn giao trên Google Drive (hoặc sau khi tự build từ Unity), mở trực tiếp:
```text
Builds/BLACKSITE09_Win64/BLACKSITE09.exe
```
*(Thư mục `BLACKSITE09_Data/StreamingAssets/` đi kèm cùng cấp đã chứa đầy đủ 12/12 tệp JSON).*

### Bước 4 - Mở & chạy trên Unity Editor `6000.3.29f1` (tùy chọn build lại `.exe`)
1. Mở **Unity Hub** -> **Add** -> **Add project from disk** -> trỏ tới `src/EscapeRoom.App` (phiên bản **`6000.3.29f1`**).
2. Mở scene khởi động `Assets/_Project/Scenes/Scene_MainMenu.unity` (Scene `0` trong `EditorBuildSettings.asset`, tiếp theo là `Scene_Gameplay.unity` ở vị trí `1`) và nhấn **Play**.
3. Để xuất lại file thực thi Windows x64 bằng công cụ 1-click tích hợp (`BlacksiteReleaseBuildTool.cs`), chọn menu **`Tools -> EscapeRoom -> Build Windows x64 Release (.exe)`** -> xuất ra `Builds/BLACKSITE09_Win64/BLACKSITE09.exe`.

---

## 5. Tổng quan 10 Màn chơi, Tính năng & Bảng Điều khiển

### Danh sách 10 phân khu (`src/EscapeRoom.Data/Levels/level_01..10.json`)
| Level | Tên phân khu (`LevelName`) | Prefab | Giới hạn | Hình × Cột | ATM / Thẻ / Laser / Drone |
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

### Điểm nhấn gameplay & kỹ thuật OOP
- **Trợ lý AI K.A.I. & Walkie-Phone `[J]`:** Kết nối bộ đàm ngay từ `LV01`, đồng bộ thoại động và nhật ký giải mã từ `GAME_LORE_AND_DIALOGUE.json` (`WalkiePhoneOverlay`).
- **Trạm máy tính & Hologram 2 cột `[E]`:** Hack máy tính phân khu để mở giao diện `ComputerHologramModal`, đọc hồ sơ mật của K. và mở quyền xin gợi ý BFS `[H]`.
- **Lưu & Tải đa slot đặt tên tùy ý:** `SaveSlotRegistry` kết hợp `JsonSaveManager` lưu song song `<slot>.json` + `<slot>.meta.json` và kênh `autosave`, khôi phục 100% trạng thái 2 phân hệ TV1 & TV2; có `Bảng xếp hạng` (`HighScoreBoard`) tại `Scene_MainMenu`.
- **Hoán đổi Strategy nóng tại Runtime (`Pause & Settings`):** Chuyển trực tiếp **Drone AI (`Easy` ↔ `Hard A*`)** và **Luật tính điểm (`Standard 1.0x` ↔ `TimeBonus 1.5x`)**, chỉnh âm lượng 5-bus BGM/SFX/Mute và đổi phím bấm bền vững qua `PlayerPrefs`.
- **Chế độ kiểm thử Admin (`[F1]` / `[F2]` / `[F3]`):** `AdminModeService` cho phép dịch chuyển nhanh `LV01`–`LV10`, God Mode, đóng băng thời gian, mở cửa, NoClip và ẩn sạch HUD phục vụ nghiệm thu/quay demo mà không phá vỡ bất biến tầng Core.

### Bảng phím điều khiển đầy đủ
| Phím mặc định | Hành động | Ghi chú |
| :--- | :--- | :--- |
| `W / A / S / D` (hoặc Phím mũi tên) | Di chuyển nhân vật | Khóa khi ở `Paused`, `Victory`, `GameOver` hoặc mở modal |
| Chuột (`Mouse`) | Xoay camera | Tự động khóa con trỏ khi `Playing`, mở lại khi `Paused`/Modal |
| `Left Shift` | Chạy nhanh (Sprint) | `PlayerRigController` |
| `Space` | Nhảy | `PlayerRigController` |
| `E` *(đổi được)* | Tương tác ATM / Computer Hologram / Manh mối / Nhặt bộ đàm | Mở khóa ATM (khi có thẻ từ), xoay cột hình hoặc mở `ComputerHologramModal` |
| `H` *(đổi được)* | Xin gợi ý bước giải tối ưu (BFS) | Dùng `PuzzleHintSolver`, trừ `HintPenaltyScore = 50` (kẹp `>= 0`) |
| `J` | Mở / Đóng Bộ đàm cầm tay (`Walkie-Phone`) | Xem thoại K.A.I & tài liệu giải mã (`WalkiePhoneOverlay`) |
| `F` | Bật / Tắt Đèn pin cầm tay (`Flashlight`) | Chiếu sáng các phân khu tối |
| `V` | Chuyển góc nhìn (`POV`) | Chuyển đổi 1st-person ↔ 3rd-person |
| `Esc` *(đổi được)* | Tạm dừng / Tiếp tục (`Paused` ↔ `Playing`) | Đóng băng bộ đếm thời gian, Drone và bẫy Laser |
| `F1` | Mở / Đóng Admin Console (`AdminModeService`) | Chuyển nhanh `LV01`–`LV10`, God Mode, đóng băng giờ, telemetry |
| `F2` | Bật / Tắt NoClip (Admin) | Bay tự do xuyên vật cản để kiểm tra không gian 3D |
| `F3` | Ẩn / Hiện toàn bộ HUD (Admin) | Chế độ sạch HUD phục vụ chụp ảnh / quay phim báo cáo |

---

## 6. Hồ sơ Tài liệu, Kiểm định QA & Báo cáo

- **Báo cáo & Trình bày:**
  - [Báo cáo học thuật LaTeX PDF (47 trang)](BTL_OOP_Nhom63_BLACKSITE09_BaoCao.pdf) · [Mã nguồn LaTeX (.tex)](docs/latex_report/BTL_OOP_Nhom63_BLACKSITE09_BaoCao.tex)
  - [Slide thuyết trình (Blacksite_Slide_OOP.pptx)](docs/Presentation/Blacksite_Slide_OOP.pptx) · [Thông tin Slide & Video Demo](docs/Presentation/README.md)
- **Tổng quan & Bàn giao:**
  - [Bản đồ Kiến trúc & Luật chơi (As-Built)](docs/AsBuilt.md) · [Hồ sơ Git & Bàn giao](docs/GitVaBanGiao.md)
  - [Phân công Nhóm & Số liệu Git](docs/Delivery/TeamContributions.md) · [Quy trình Clean-Room](docs/Delivery/CleanRoom.md) · [Thống kê 111 tệp `.cs`](docs/Delivery/file-ownership.csv) · [Lịch sử Git](docs/Delivery/git-history.txt)
- **Thiết kế & Sơ đồ:**
  - [Đặc tả Luật chơi, Use Case & Thuật toán](docs/Design/Algorithms_And_Specs.md) · [Hệ thống Sơ đồ UML 2.5 & 3 tầng](docs/Design/UML_Diagrams.md)
  - [Thiết kế Cốt truyện & Lore](docs/Design/GameDesign_Lore.md) · [Hướng dẫn Map & Model Unity](docs/Design/UnityMap_And_ModelGuide.md)
- **Kiểm định QA & Script tự động:**
  - [Ma trận Kiểm thử & Bug Log](docs/QA/TestTraceability_And_BugLog.md) · [Ma trận Tương thích QA](docs/QA/Compatibility.md)
  - [Automated Tests (44/44 xUnit CSV)](docs/QA/AutomatedTests/README.md) · [Mutation Testing (8/8 Killed)](docs/QA/MutationTesting/README.md) · [Headless Performance (6 kịch bản)](docs/QA/Performance/README.md) · [Regression Before/After](docs/QA/Regression/README.md) · [Playtesting Checklist](docs/QA/Playtesting/README.md)
  - [Script kiểm định trọn gói (Run-AllChecks.ps1)](tests/Run-AllChecks.ps1) · [Script đồng bộ Unity (sync-to-unity.ps1)](sync-to-unity.ps1)
