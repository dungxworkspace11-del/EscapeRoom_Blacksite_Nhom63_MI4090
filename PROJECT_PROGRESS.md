# PROJECT_PROGRESS — Dự án Escape Room 3D (`MI4090` — Lập trình Hướng đối tượng)

> **Mục đích file này:** Nguồn chân lý duy nhất (Single Source of Truth) lưu **100% ngữ cảnh, kiến trúc, phân công, đối chiếu Checklist của thầy, lịch sử Git và tiến trình hiện tại** của dự án.
> - **Khi mở phiên chat mới:** Chỉ cần yêu cầu AI: *"Đọc `PROJECT_PROGRESS.md` để nắm toàn bộ tiến trình dự án EscapeRoom MI4090 rồi làm tiếp phần [X]."*
> - **Quy tắc bảo trì:** Sau mỗi đợt code / merge / test / playtest quan trọng, cập nhật lại Mục 5, 6, 7 và ngày cập nhật bên dưới.
> - **Lưu ý Git:** File này phục vụ theo dõi tiến trình & nạp ngữ cảnh làm việc cá nhân — **không commit vào `main` khi nộp bài** (tương tự `Checklist_BTL_Game_v2026.xlsx` và `PhanCong_Va_10ManChoi_EscapeRoom_MI4090 (1).docx`).

**Cập nhật lần cuối:** `2026-12-17 05:18 (+07:00)`  
**Nhánh Git local hiện tại:** `feat/seamless-classic` (tách từ `feat/tv1-checklist-polish` `2828ab8` — **44/44 unit tests PASS**, Stage 1 Vertical Slice + Polish & AAA UI Overhaul (`BLACKSITE-09`, `LV01` + `LV07`) đã hoàn tất 100% C#/JSON/assets/Editor Builder & Handoff Log trên đĩa; chờ người dùng bấm re-build trong Unity & playtest nghiệm thu)

---

## 1. Thông tin Dự án & Môi trường Kỹ thuật

| Hạng mục | Chi tiết |
| :--- | :--- |
| **Học phần** | MI4090 — Lập trình Hướng đối tượng (ĐHBK Hà Nội — K69, Nhóm 02 người) |
| **GitHub Repo** | `https://github.com/dungxworkspace11-del/EscapeRoom_NhomXX__v2026.git` |
| **Đường dẫn Local** | `D:\MAIN VAULT\02_UNI_LIFE\BÁCH KHOA\MI4090 - LẬP TRÌNH HƯỚNG ĐỐI TƯỢNG\EscapeRoom_NhomXX_v2026` |
| **Tài liệu gốc của thầy & nhóm** | - `Checklist_BTL_Game_v2026.xlsx` (Sheet `Nhóm 02 người` + `Rubric A-F & Vấn đáp`)<br>- `PhanCong_Va_10ManChoi_EscapeRoom_MI4090 (1).docx`<br>- `SPEC_TV1.md` (lưu trên nhánh cũ `feat/core-setup`) |
| **Ghi chú Second Brain** | - `D:\MAIN VAULT\01_SECOND_BRAIN\02_Project\EscapeRoom_MI4090\00_Executive.md`<br>- `D:\MAIN VAULT\01_SECOND_BRAIN\02_Project\EscapeRoom_MI4090\Staging\2026-12-16_escaperoom-master-knowledge.md` (Kho tri thức OOP + Unity đầy đủ) |
| **Kiến trúc 3 tầng** | - `src/EscapeRoom.Core`: Pure C# (`netstandard2.1`, `<Nullable>disable</Nullable>`, **0% `UnityEngine`**)<br>- `src/EscapeRoom.Data`: JSON LevelLoader, SaveManager, HighScoreBoard, Custom Exceptions (`netstandard2.1`, `Newtonsoft.Json 13.0.4`)<br>- `src/EscapeRoom.App`: Unity 3D URP (`6000.3.29f1`), 2 scene: `Scene_MainMenu.unity` (0) → `Scene_Gameplay.unity` (1)<br>- `tests/EscapeRoom.Core.Tests`: Bộ test xUnit (`net10.0`) |
| **Script đồng bộ DLL** | `sync-to-unity.ps1` (build Release `Core`/`Data` → copy `.dll` sang `src/EscapeRoom.App/Assets/_Project/Plugins/` và JSON sang `Assets/StreamingAssets/`) |

### Lưu ý kỹ thuật khi chạy lệnh trên máy Windows này
- **Git mạng (fetch/push/partial clone):** Dùng `git -c http.sslBackend=openssl ...` (do `schannel` không nhận proxy CA bundle của môi trường agent) và cần chạy ngoài sandbox.
- **`dotnet test`:** Cần chạy ngoài sandbox (do `vstest.console` mở socket tới `testhost`).
- **Cache NuGet hiện tại (`2026-12-16`):** Thư mục `C:\Users\Admin\.nuget\packages` hiện đang bị trống/xóa trên máy (nên `EscapeRoom.Data` và `EscapeRoom.Core.Tests` tạm báo thiếu `Newtonsoft.Json` khi build `--no-restore`). **Cách khắc phục:** Mở **Windows PowerShell** ngoài Windows, chạy 1 lần:
  ```powershell
  cd "D:\MAIN VAULT\02_UNI_LIFE\BÁCH KHOA\MI4090 - LẬP TRÌNH HƯỚNG ĐỐI TƯỢNG\EscapeRoom_NhomXX_v2026"
  dotnet restore EscapeRoom.sln
  ```

---

## 2. Phân công TV1 vs TV2 & Bản đồ Toàn bộ Mã nguồn Hiện có

Nguồn đối chiếu: `PhanCong_Va_10ManChoi_EscapeRoom_MI4090 (1).docx` và `src/EscapeRoom.Core/Interfaces/CoreInterfaces.cs`.

### 2.1. Thành viên 1 (TV1 — Bạn / `jackOfNoneTrade`)
- **Trách nhiệm cốt lõi:** Core Luật chơi, Vòng lặp `FixedUpdate(dt)`, AI Drone, State/Strategy/Observer/Command, Unit Tests TV1 (kèm Mock cô lập TV2), chủ trì tài liệu GDD/Use Case, **01 UML Class Diagram tổng hợp (≥20 lớp)**, State/Sequence Diagram, bảng truy vết `A ↔ B` và Slide thuyết trình.
- **4 Use Case:** `(1)` Vòng lặp `FixedUpdate(dt)` & điều kiện thắng/thua; `(2)` Tính điểm & hình phạt thời gian; `(3)` Pause/Resume; `(4)` Điều khiển AI Drone tuần tra & truy đuổi.
- **2 Thuật toán bắt buộc:**
  1. **AI FSM + Strategy** (`DroneFsm`: `Patrol → Alert → Chase → Return`; `EasyPatrolStrategy` ↔ `HardChaseStrategy`).
  2. **A\* Pathfinding** (`AStarPathfinder` trên `IRoomGrid`, heuristic Manhattan, binary min-heap, $O((V+E)\log V)$, xử lý biên tường kín/đích trên vật cản).
- **4 GoF Patterns (Behavioral):** `State`, `Strategy` (AI Drone & Scoring), `Observer` (`IHudObserver`, `IAudioObserver`), `Command` (`InteractCommand`, `HintCommand`, `PauseCommand`).
- **File mã nguồn thuộc TV1:**
  - `src/EscapeRoom.Core/AI/`: `AStarPathfinder.cs`, `DroneAIStrategyBase.cs`, `DroneFsm.cs`, `EasyPatrolStrategy.cs`, `HardChaseStrategy.cs`, `SecurityDrone.cs`
  - `src/EscapeRoom.Core/Commands/`: `HintCommand.cs`, `InteractCommand.cs`, `PauseCommand.cs`
  - `src/EscapeRoom.Core/Rules/`: `GameSession.cs`, `RuleEngine.cs`, `ScoreCalculator.cs`
  - `src/EscapeRoom.Core/States/`: `GameOverState.cs`, `GameStateBase.cs`, `GameStateMachine.cs`, `MainMenuState.cs`, `PausedState.cs`, `PlayingState.cs`, `VictoryState.cs`
  - `tests/EscapeRoom.Core.Tests/`: `DroneAiAndPathfindingTests.cs`, `GameSessionAndRulesTests.cs`, `Mocks/Tv1TestDoubles.cs`
  - `docs/`: `TV1_Algorithms_And_Specs.md`, `TV1_UML_Diagrams.md`, `TV1_Test_Traceability_And_BugLog.md`
  - *(Đã xóa ở Pha 5)*: `EscapeRoomGameController.cs` (+ `.meta`), `EscapeRoomHudPresenter.cs` (+ `.meta`).
  - *(Tích hợp Pha 5)*: Refactor `src/EscapeRoom.App/Assets/_Project/Scripts/Bridge/GameplayController.cs` ủy quyền 100% logic sang `GameSession` TV1; bổ sung 2 nút đổi Strategy TV1 trên `src/EscapeRoom.App/Assets/_Project/Scripts/UI/HudView.cs`.

### 2.2. Thành viên 2 (TV2 — `Nguyen Tien Dung` / `dungxworkspace11-del`)
- **Trách nhiệm cốt lõi:** Thế giới game, Thiết bị giải đố, Va chạm, Bộ giải gợi ý BFS, tầng `EscapeRoom.Data` (10 màn JSON, Save/Load, HighScore, Custom Exceptions), toàn bộ Unity 3D (`EscapeRoom.App` — **chỉ duy nhất TV2 chỉnh sửa `.scene`, `.prefab`, `.meta`**), Playtest Matrix, Clean-room Build `.exe`, Video Demo.
- **4 Use Case:** `(5)` Main Menu & Chọn 10 màn chơi; `(6)` Tương tác ATM/Thẻ từ & Gợi ý BFS; `(7)` Save/Load JSON khôi phục 100%; `(8)` HighScore & Settings (âm lượng, đổi phím).
- **2 Thuật toán bắt buộc:**
  3. **Swept AABB / Proximity Detection** (`CollisionDetector` chống tunneling).
  4. **BFS PuzzleHintSolver** (`PuzzleHintSolver` tìm chuỗi bấm ATM ngắn nhất & kiểm chứng 10 màn JSON đều có nghiệm, $O(V+E)$).
- **GoF Patterns (Creational & Structural) + Bổ trợ:** `Factory Method` (`PuzzleDeviceFactory`), `Decorator` (`LockedAtmDecorator`, `LinkedAtmDecorator`), và bổ trợ `Object Pool` (`VfxPool` — không tính thay GoF).
- **File mã nguồn thuộc TV2:**
  - `src/EscapeRoom.Core/`: `Interfaces/CoreInterfaces.cs`, `Enums/GameEnums.cs`, `DTOs/GameDtos.cs`, `Entities/` (`AabbBounds.cs`, `RoomEntity.cs`, `Vec3.cs`), `Devices/` (`AtmDecoratorBase.cs`, `AtmDevice.cs`, `DoorLock.cs`, `KeycardItem.cs`, `LaserTrap.cs`, `LinkedAtmDecorator.cs`, `LockedAtmDecorator.cs`, `PuzzleDeviceFactory.cs`, `PuzzleDeviceFactoryBase.cs`, `ShapeSlot.cs`), `World/` (`ClueNote.cs`, `GridCell.cs`, `PlayerInventory.cs`, `RoomGrid.cs`, `RoomLevel.cs`), `Collision/` (`CollisionDetector.cs`, `CollisionFrameResult.cs`), `Solver/` (`PuzzleHintResult.cs`, `PuzzleHintSolver.cs`)
  - `src/EscapeRoom.Data/`: `HighScoreBoard.cs`, `JsonLevelLoader.cs`, `JsonSaveManager.cs`, `Exceptions/InvalidLevelDataException.cs`, `Exceptions/SaveCorruptedException.cs`, `Config/config.json`, `Levels/level_01..10.json`
  - `src/EscapeRoom.App/Assets/_Project/Scripts/`:
    - `Audio/AudioManager.cs`, `Input/UnityInputAdapter.cs`, `Pool/VfxPool.cs`, `Builder/LevelSceneBuilder.cs`
    - `Bridge/`: `GameLaunchContext.cs`, `GameplayController.cs` *(đang có `TODO (Pha 5)` chờ nối sang `GameSession` TV1)*, `Vec3UnityExtensions.cs`
    - `UI/`: `HudView.cs`, `MainMenuController.cs`, `UiElementFactory.cs`
    - `Views/`: `AtmView.cs`, `ClueBoardView.cs`, `DoorView.cs`, `DroneView.cs`, `KeycardView.cs`, `LaserView.cs`, `ShapeHolderView.cs`
  - `tests/EscapeRoom.Core.Tests/`: `CollisionDetectorTests.cs`, `DataPersistenceAndExceptionsTests.cs`, `FactoryAndDecoratorTests.cs`, `PuzzleHintSolverTests.cs`

### 2.3. Tóm tắt 10 màn chơi Data-Driven (`level_01..10.json`)
- **LV01–LV03 (`Room_Small`):** Khởi động (3 ATM, 90s) → Đảo vị trí (3 ATM, 80s) → Bốn trụ tín hiệu (4 ATM, 75s).
- **LV04–LV06 (`Room_Medium`):** Niêm phong thẻ từ (`LockedAtmDecorator`, `KEY_01`, 90s) → Mạch liên kết (`LinkedAtmDecorator`, 95s) → Ma trận 4 hình (4 loại hình + xếp chồng `Locked` bọc `Linked`, 110s, màn chuẩn test Save/Load).
- **LV07–LV10 (`Room_Partitioned`):** Hành lang Laser (2 Laser, 105s) → Mắt thần tuần tra (1 Drone `EasyPatrolStrategy` + A\*, 115s) → Truy đuổi (1 Drone `HardChaseStrategy` + A\* động + ATM khóa/liên kết, 125s) → Thoát hiểm cuối cùng (5 ATM, 4 hình, 2 Keycard, 2 Laser, 2 Drone 1 Easy + 1 Hard, 150s).

---

## 3. Lịch sử Các Mốc Đã Hoàn thành

| Thời điểm | Commit / PR / Phiên | Nội dung đã hoàn thành |
| :--- | :--- | :--- |
| 29–30/11/2026 | `feat/core-setup` (`8ecb4ef`) | Xây dựng lần đầu `EscapeRoom.Core` (TV1) theo `SPEC_TV1.md`, 18 Unit Tests và 3 file `Docs/` ban đầu. |
| 30/11/2026 | PR #10 (`ec7216a`) | TV2 merge tầng `Core` (TV2), `Data` (10 màn JSON), `App` (`Views`, `AudioManager`, `UnityInputAdapter`, `LevelSceneBuilder`, `VfxPool`) và 16 tests TV2 vào `main`. |
| 30/11 – 06/12 | PR #11 (`83fe48f`) | Port toàn bộ code TV1 sang `CoreInterfaces.cs` (`netstandard2.1`), thêm cầu nối UI tạm thời (`EscapeRoomGameController`, `EscapeRoomHudPresenter`), đạt 29/29 tests PASS và merge vào `origin/main`. |
| 06–08/12/2026 | `feat/tv1-checklist-polish` (`8dc00d3`) | Polish toàn diện TV1 theo `Checklist_BTL_Game_v2026.xlsx`:<br>- Xóa dead methods (`AStarPathfinder.FindWorldPath`, `RuleEngine.AwardInteractionScore`, `RuleEngine.Reset`, `DroneFsm.Reset`).<br>- Sửa Snapshot-safe Observer (`.ToArray()`) trong `GameSession` & `SecurityDrone`, thêm `SetScoringStrategy` & `ScoringStrategyName`.<br>- Thêm `Tv1TestDoubles.cs` (`MockRoomGrid`, `MockLevelRepository`, `MockHighScoreStorage`, `SelfUnsubscribing*Observer`) + 4 Regression tests (`BUG-TV1-01..04`) → nâng tổng bộ test lên **40/40 PASS**.<br>- Chạy **Live Mutation Check**: 3/3 đột biến (`M1`: `RuleEngine.TickTimer`, `M2`: `AStarPathfinder.FindPath`, `M3`: `DroneFsm.TransitionTable`) bị bắt lỗi FAIL đỏ rồi hoàn tác sạch về **40/40 PASS**.<br>- Sync Release DLL (`EscapeRoom.Core.dll`, `EscapeRoom.Data.dll`) + JSON vào Unity, viết `README.md` và 3 file `docs/TV1_*.md`, push lên `origin/feat/tv1-checklist-polish`. |
| 30/11 (merge gần đây) | PR #12 (`16e6a0a` trên `origin/main`) | TV2 hoàn thiện 8 màn hình UI/HUD trên `origin/main`: thêm `Scene_MainMenu.unity`, cập nhật `Scene_Gameplay.unity` & `EditorBuildSettings.asset`, thêm `GameLaunchContext.cs`, `GameplayController.cs` (832 dòng), `HudView.cs` (601 dòng), `MainMenuController.cs` (375 dòng), `UiElementFactory.cs` (384 dòng). |
| 16/12/2026 | `feat/tv1-checklist-polish` (`2828ab8`) | - Merge `origin/main` (`16e6a0a`, PR #12) vào `feat/tv1-checklist-polish`.<br>- Thực thi **Phương án A (Pha 5)**: xóa 4 file UI tạm (`EscapeRoomGameController.*`, `EscapeRoomHudPresenter.*`), refactor `GameplayController.cs` ủy quyền 100% vòng lặp/luật/Drone AI sang `GameSession`, thêm 2 nút hoán đổi `Drone AI` & `Scoring` trên `HudView.cs`.<br>- Cập nhật `README.md`, `docs/TV1_Algorithms_And_Specs.md`, `docs/TV1_UML_Diagrams.md`, `docs/TV1_Test_Traceability_And_BugLog.md` (thêm `BUG-INT-01` và 8 ca `PT-TV1-01..08`).<br>- Kiểm toán: `0` tham chiếu sót tới file tạm, `0` `using UnityEngine` trong Core, `0` `catch {}` rỗng, `EscapeRoom.Core.csproj` build sạch `0 Warnings / 0 Errors`, Unity `6000.3.29f1` biên dịch sạch C#.<br>- Đã commit `2828ab8` và push lên `origin/feat/tv1-checklist-polish`.<br>- **Playtest chéo TV1 → TV2 (phát hiện 3 lỗi map/Prefab bên TV2):** (1) 3 Prefab phòng `Room_Small`/`Room_Medium`/`Room_Partitioned` bị lệch `-3m` theo trục X (`[-3..+3]`/`[-3..+6]`) so với `level_01..10.json` (`[0..6]`/`[0..9]`) làm ATM đâm tường/ra ngoài phòng; (2) Các `Door_Arch` ở tường phòng để rỗng khiến đi ra là rơi khỏi map; (3) `ClueBoard` đặt tại `Z = 0.2` sau lưng `PlayerSpawn` (`Z = 1.2`). |
| 16/12/2026 | `feat/seamless-classic` *(chưa commit)* | - Chuyển hướng sang **Classic Seamless Walkthrough (Airlock Streaming)**: **0 sửa đổi** trong `EscapeRoom.Core` & `EscapeRoom.Data/*.cs`.<br>- Dọn asset thừa (~120 MB ATM thừa + `TutorialInfo` + `SampleScene` + súng/quái lạc đề), chuẩn hóa `Assets/_Project/Art/Models/` (`Modular_SciFi`, `SciFi_Props`) và tạo `RoomShellGeneratorWindow.cs` (dựng 10 khung phòng `Room_01..10`).<br>- Gắn trọn bộ **Lore 10 phòng** (`LevelName`, `LoreTitle`, `LoreText`, `ClueText` giải mã `{MA}` khớp 100% `TargetShapes`) vào cả `Data/Levels/` & `StreamingAssets/Levels/` + **Đoạn kết `VictoryState`** khi hoàn thành `LV10`.<br>- Xử lý đủ 15 mục P0/P1/P2: đóng `BackEntryDoor`/tường chắn dự phòng trước khi hủy phòng cũ, thêm 4 Swept AABB tests (**44/44 PASS**), buồng kết sáng kín `LV10`, `ScrollRect` cho Journal `[J]` + AutoSizing `ClueBoardView`, `DoorView` tự tính độ trượt theo bounds, `Validate Map` Tường ↔ `BlockedCells` trong Visual Level Editor, và chuẩn hóa `UNITY_MAP_AND_MODEL_GUIDE.md` + `2026-12-16_escaperoom-master-knowledge.md`. |
| 17/12/2026 | `feat/seamless-classic` (`BLACKSITE-09` Stage 1 + Polish & AAA UI Overhaul) | - **Wave 1 (Assets/Audio/Fonts):** Import `SciFi Warehouse Kit` (`200` art + `98` prefabs), `Keypad` (`26`), `IndustrialProps` (`40`), `Flashlight` (`16`), `Terminal` (`Terminal_01.fbx`), `ControlPanel` (`Control Panel.fbx`), `21` audio clips (`Audio/Blacksite/`), và `4` font tiếng Việt (`BeVietnamPro`, `ChakraPetch`, `JetBrainsMono`) — `0` `.cs` rác, `0` trùng GUID.<br>- **Wave 2 (`LV01` + `LV07` JSON):** Nâng cấp `LV01` (`12×12m`, `120s`, `Room_01`) & `LV07` (`18×18m`, `180s`, `Room_07`, 24 `BlockedCells` hình chữ S, 2 Laser, 4 bảng khóa), chỉnh `PlayerSpawn.Y = 0.05`; `validate_stage1_levels.py` **PASS** (10/10 cặp JSON khớp từng byte) & `dotnet test` **44/44 PASS**.<br>- **Wave 3 & Polish (Runtime C# + AAA UI + Stage 3 Seams):** Thêm **17 script mới** (`PlayerRigController` TPS/FPS `[V]` + Đèn pin `[F]`, `MenuButtonHoverFx`, `MenuCameraSway`, `MenuPortalTransition` cutscene 24m, `IInteractableView`/`IInteractableModal`, `ClueInspectOverlay`, `LoadingScreenOverlay`, `SceneTransitionService`, `GameplayFeedbackMediator`, `GameFeelController`, `FacilityLightingPreset` tối kiểu `{ESC}`, `EmergencyBeaconLight`, `SpatialAudioEmitter`, `RadioCommsView`, `ToastView`, `LockTextLocalizer`) và nâng cấp **13+ script** (`MainMenuController` Vertical Spine kiểu Dying Light, `HudView` Glassmorphism bỏ UI điểm & thêm `ShowLaserDeathOverlay`, `AtmView` sửa lỗi scale `ScreenPanel` + đèn Emerald khi khớp ngàm, `GameplayController` chết ngay khi chạm Laser + `[R]` chơi lại, `AudioManager` 5-bus, `DoorView` `IDoorPresentation` 2 cánh, `LevelSceneBuilder` + `RoomAnchorPoint`).<br>- **Wave 4 & Polish (Editor Builder):** Tạo & nâng cấp `BlacksiteStage1BuilderWindow.cs` (`Terminal_01.fbx` cho `CipherLock_Prefab`, `Mat_Lock_Emerald`/`Mat_Terminal_01`/`Mat_ControlPanel`/`Mat_Portal_Glow`, `PortalChamber` + `PortalBurstLight`, `EntryAnchor` `(3,0,0)`, `Exit Sign` `Euler(0,90,0)`, đèn tối `{ESC}`, `SetLayerRecursively(root, 0)` chống T-pose lơ lửng); Roslyn `csc.dll` `0` errors / `0` warnings.<br>- **Wave 5 (Audit & Handoff):** `0` lỗi API cũ / `UnityEngine.Object` `??`/`?.` / `using UnityEngine` Core, **44/44 PASS**; cập nhật [TV1_TO_TV2_AI_HANDOFF_LOG.md](docs/TV1_TO_TV2_AI_HANDOFF_LOG.md) & `walkthrough.md`; **chờ người dùng bấm Build lại trong Unity Editor & playtest `LV01`/`LV07`**. |

---

## 4. Bảng Đối chiếu 20 Tiêu chí `Checklist_BTL_Game_v2026.xlsx` (Nhóm 02 người)

> **Cổng kiểm định cần vượt qua:**
> - **Cổng 1 (`G_Product`):** Chạy Clean-room ≤3p, ≥80% khối lượng thực chất, 0 crash → mở trần 10.0.
> - **Cổng 2 (`G_Epistemic`):** Trục II ≥3.0/6.0 (khớp A↔B, Live OCP, Debug Call Stack, Fault-Injection) → mở trần 10.0.
> - **5 Khóa chặn:** Khóa 1 (0 Anemic Model/bloat) · Khóa 2 (0 copy-paste màn) · Khóa 3 (Git 40–60%, ≥24 commits rải ≥3 tuần) · Khóa 4 (Mutation Check diệt đột biến) · Khóa 5 (**0 Dead Code / 0 Fake Pattern — Call Stack lúc chạy thật phải đi qua lớp Pattern/RuleEngine**).

| Mã | Tiêu chí (Nhóm 02 người) | Trạng thái hiện tại | Việc còn thiếu / Hành động cần làm |
| :---: | :--- | :---: | :--- |
| **1.1** | 7–10 PCU & ≥8 UC chia đều TV1–TV2 | 🟡 Chờ Playtest Unity | 10 màn JSON + 8 màn hình UI đã ghép Pha 5; cần Playtest xác nhận vận hành thông suốt trên Unity. |
| **1.2** | Save/Load đồng bộ 2 phân hệ + HighScore | 🟡 Chờ Playtest Unity | `GameplayController` đã nối `GameSession.SaveGame`/`LoadGame` & lưu HighScore không đúp; cần playtest tắt mở app. |
| **1.3** | Chiều sâu nội dung & Balancing Table | 🟢 Phần TV1 xong | Đã có Balancing Table trong `docs/TV1_Algorithms_And_Specs.md`; cần gộp thêm bảng Balancing của TV2 vào báo cáo chung. |
| **1.4** | Clean-room, README, Video, Slide, Git (≥24 commits, 40–60%) | 🟡 Thiếu Video/Slide/.exe | Đã cập nhật `README.md` chuẩn Pha 5; cần build `.exe`, quay Video 3–5p, làm Slide, và kiểm tra phân bổ commit/PR 2 TV. |
| **2.1** | Gameplay Loop đồng bộ 2 phân hệ, UI/HUD, Audio | 🟢 Đã gỡ xung đột (chờ Playtest) | Đã xóa `EscapeRoomGameController` + `EscapeRoomHudPresenter`, giữ trọn 8 màn hình PR #12 + nút Strategy TV1. |
| **2.2** | Ổn định liên phân hệ, CustomException, 0 catch rỗng | 🟢 Tốt ở Core/Data | Cần playtest thực tế trên Unity sau Pha 5 (Save hỏng, va chạm góc, hủy Observer). |
| **2.3** | Hiệu năng (Real-time `deltaTime`, `VfxPool`) & Config ngoài | 🟢 Đạt thiết kế | Cần đo/kiểm chứng thực tế khi playtest 10 màn trên Unity. |
| **2.4** | Clean Code, đồng nhất 2 TV, 0 Dead Code | 🟢 Đã dọn & nối UI | Đã xóa file tạm & dead methods; `TimeBonusScoringStrategy` & `SetAllDronesStrategy` đã lộ nút trên `HudView`. |
| **3.1** | Phân rã Luật 2 phân hệ, ≥8 UC, 1 Game Loop duy nhất | 🟢 Đạt thiết kế | Đã xóa logic tạm trong `GameplayController.cs`, gom về duy nhất vòng lặp `GameSession.FixedUpdate(dt)`. |
| **3.2** | Mô hình miền thống nhất ≥13 lớp Entity/VO/Enum | 🟢 Đạt | Đã có đầy đủ Entity/VO/Enum thực chất ở `Core`, không trùng lặp định nghĩa TV1–TV2. |
| **3.3** | ≥4 Thuật toán (≥2/TV) & tách biên Input/UI | 🟢 Đạt | TV1: `AStarPathfinder` + `DroneFsm`/Strategy; TV2: `CollisionDetector` (Swept AABB) + `PuzzleHintSolver` (BFS). |
| **4.1** | **01 UML Class Diagram tổng duy nhất (≥20 lớp)** & 6 quan hệ | 🟡 Mới có UML phần TV1 | `docs/TV1_UML_Diagrams.md` mới vẽ phần TV1; cần hợp nhất thành **01 sơ đồ UML tổng ≥20 lớp** cả TV1 + TV2 khớp 100% code. |
| **4.2** | ≥4 Sơ đồ động (State + Sequence/TV, xuyên TV1↔TV2) | 🟡 TV1 đã xong | Đã có 2 State + 1 Sequence trong `docs/TV1_UML_Diagrams.md`; cần cập nhật lifeline `GameplayController`/`HudView` và gộp thêm sơ đồ của TV2. |
| **4.3** | Package Diagram ≥3 tầng, 0 `UnityEngine` ở Core, 0 Circular Dep | 🟢 Đạt | Đã kiểm toán `0` `using UnityEngine` trong `src/EscapeRoom.Core`. |
| **4.4** | Đóng gói bất biến, Đa hình & Cross-Module LSP | 🟢 Đạt | TV1 gọi đa hình qua `IAtmDevice`, `IRoomGrid`, `IInputProvider`, `IHudObserver`, `IAudioObserver`; 0 downcast. |
| **4.5** | SOLID (SRP, ISP, DIP/DI) & Hợp đồng TV1↔TV2 | 🟢 Đạt | Constructor Injection ở `GameSession`, 0 gọi Concrete hạ tầng trong lõi. |
| **4.6** | ≥3 GoF Pattern (≥2 nhóm, cầu nối TV1↔TV2) & Live OCP | 🟢 Code đạt / 🟡 Chưa luyện | Đủ 6 mẫu GoF thuộc cả 3 nhóm (Factory, Decorator, State, Strategy, Observer, Command); cần diễn tập bài **Live OCP 3 phút** (tắt AI). |
| **5.1** | Ma trận Test & ≥18 Unit Tests tách Engine (≥9/TV, ≥2 Mock bạn) | 🟢 Đạt | Hiện có **40 tests** (TV1 có Mock cô lập `MockRoomGrid`, `MockLevelRepository`, `MockHighScoreStorage`, `MockInputProvider`, `MockSaveStorage`). |
| **5.2** | ≥8 Integration/Regression, Playtest chéo ≥15 ca, Bug Log ≥6 lỗi | 🟡 Mới xong phần TV1 | TV1 đã có 4 Regression (`BUG-TV1-01..04`) + 8 ca Playtest mẫu; cần thực chạy Playtest trên Unity + ghép phần TV2 để đủ ≥15 ca & ≥6 lỗi. |
| **5.3** | ≥26 Automated Tests PASS, Live Fault-Injection & Debug | 🟢 Đã kiểm chứng | **40/40 PASS** & **3/3 Live Mutation Check (M1–M3)** đã vượt qua ngày 08/12 (cần chạy lại sau khi `dotnet restore`). |

---

## 5. Vấn đề Đang mở Cần Xử lý Ngay

1. **Lỗi bên phần TV2 vừa phát hiện khi Playtest chéo (đã báo cáo để TV2 sửa + đưa vào Bug Log 5.2):**
   - **TV2-BUG-01:** 3 Prefab phòng (`Room_Small`, `Room_Medium`, `Room_Partitioned`) có sàn lệch `X = -3m` so với tọa độ `level_01..10.json` (`[0..6]` / `[0..9]`) làm ATM đâm tường hoặc văng ra ngoài phòng.
   - **TV2-BUG-02:** Các `Door_Arch` trong 3 Prefab phòng để rỗng không có cửa/tường chắn, bước qua là rơi xuống map.
   - **TV2-BUG-03:** `ClueBoard` trong `LevelSceneBuilder` đặt tại `Z = 0.2` sau lưng `PlayerSpawn` (`Z = 1.2`).
2. **Cache NuGet local trống (`C:\Users\Admin\.nuget\packages`):**
   - Bạn cần chạy `dotnet restore EscapeRoom.sln` + `dotnet test EscapeRoom.sln` một lần trong **Windows PowerShell** để xác nhận lại 40/40 tests trên máy hiện tại.
3. **File untracked / auto-modified cần giữ ngoài Git (tuyệt đối không `git add`):**
   - `Checklist_BTL_Game_v2026.xlsx`, `PhanCong_Va_10ManChoi_EscapeRoom_MI4090 (1).docx`, `src/EscapeRoom.App/.vsconfig`, `PROJECT_PROGRESS.md`.
   - Lưu ý: Unity `6000.3.29f1` có tự sửa `Packages/manifest.json`, `Packages/packages-lock.json`, `ProjectSettings/ShaderGraphSettings.asset` & `ProjectSettings/Packages/` khi mở editor — đang giữ tách biệt khỏi commit `2828ab8`.

---

## 6. Kế hoạch Hành động Tiếp theo (Roadmap hoàn thiện đến ngày bảo vệ)

### Giai đoạn 1 — Thực thi Phương án A (Pha 5 Integration) ⬅️ *ĐÃ CODE, COMMIT & PUSH XONG (`2828ab8`)*
- [x] **Bước 1.1:** Xóa 4 file UI tạm cũ của TV1: `EscapeRoomGameController.cs` (+ `.meta`), `EscapeRoomHudPresenter.cs` (+ `.meta`).
- [x] **Bước 1.2:** Refactor `GameplayController.cs` ủy quyền 100% luật/vòng lặp/Drone AI sang `GameSession` của TV1.
- [x] **Bước 1.3:** Cập nhật `HudView.cs`: thêm 2 nút đổi `Drone AI (Easy/Hard)` và `Tinh diem (Standard/TimeBonus)` trên `PauseCard` + reset dòng hướng dẫn khi `SetLevelHeader`.
- [x] **Bước 1.4:** Cập nhật `README.md` và `docs/TV1_*.md` khớp 100% kiến trúc Pha 5.
- [x] **Bước 1.5:** Đã kiểm toán sạch, commit `2828ab8` và push nhánh `feat/tv1-checklist-polish` lên `origin`. *(Còn chạy lại `dotnet restore` + `dotnet test` ngoài Windows PowerShell để xác nhận 40/40 PASS và mở PR merge với TV2 sau khi TV2 vá 3 lỗi phòng/map.)*

### Giai đoạn 2 — Stage 1 Vertical Slice (`BLACKSITE-09`: `LV01` + `LV07`), Stage 2 (8 phòng còn lại) & Playtest Unity (`feat/seamless-classic`)
- [x] **Bước 2.0:** Hoàn tất code Airlock Streaming, `[J]` Sổ tay Lore, Visual Level Editor và bộ tài liệu hướng dẫn (`GAME_DESIGN_FOR_LORE.md`, `UNITY_MAP_AND_MODEL_GUIDE.md`).
- [x] **Bước 2.1 (Stage 1 + Polish Code/Assets/JSON/Builder/Handoff):** Đã hoàn tất import `Art/Blacksite/` (bao gồm `Terminal_01.fbx`, `Control Panel.fbx`) + `Audio/Blacksite/` + `Fonts/`, nâng cấp `LV01` (`12×12m`) & `LV07` (`18×18m`, `PlayerSpawn.Y = 0.05`), 17 script mới + 13+ script nâng cấp (Dying Light Menu Cutscene, Glass HUD, Laser Death, Emerald Match, Layer 0 Grounding) + `BlacksiteStage1BuilderWindow.cs` + `docs/TV1_TO_TV2_AI_HANDOFF_LOG.md`, xác nhận **44/44 PASS**.
- [ ] **Bước 2.2 (Chờ người dùng thực hiện trong Unity `6000.3.29f1`):** Nhấn `Ctrl+R` compile script → mở `Tools -> EscapeRoom -> Build Blacksite Stage 1 (LV01 + LV07)` → bấm **`BUILD BLACKSITE STAGE 1`** → Playtest từ `Scene_MainMenu.unity` kiểm chứng Menu Cutscene, `Terminal_01`, TPS/FPS grounded & Laser death trên `LV01` & `LV07`.
- [ ] **Bước 2.3 (Stage 2 & 3):** Migrate `Room_02..06, 08..10` sang chuẩn `6m` Warehouse, bổ sung gameplay modals trên `IInteractableModal` / `GameplayFeedbackMediator`, Playtest trọn chuỗi 10 màn.
- [ ] **Bước 2.4:** Hợp nhất tài liệu với TV2 trong `docs/` (01 UML Class tổng ≥20 lớp, ≥4 Sơ đồ động, Playtest ≥15 ca, Bug Log ≥6 lỗi), xuất Clean-room Build `.exe` + Video Demo 3–5 phút.

### Giai đoạn 3 — Chuẩn bị Bảo vệ Vấn đáp (10–15 phút)
- [ ] **Bước 3.1:** Luyện thao tác **IDE Debugger** (đặt Breakpoint trong `GameSession.FixedUpdate`, `GameStateMachine.TransitionTo`, `SecurityDrone.Update`, `AStarPathfinder.FindPath` để đối chiếu Call Stack & Watch khớp 100% sơ đồ).
- [ ] **Bước 3.2:** Luyện bài **Live OCP 3 phút (tắt AI)**: tạo 1 chiến lược AI mới (ví dụ `AggressivePatrolStrategy : DroneAIStrategyBase`) hoặc chiến lược tính điểm mới (`IScoringStrategy`) mà **không sửa 1 dòng nào** trong `SecurityDrone`/`GameSession`.
- [ ] **Bước 3.3:** Ôn câu hỏi **vấn đáp chéo phần TV2** (`CollisionDetector` Swept AABB, `PuzzleHintSolver` BFS, `PuzzleDeviceFactory`, `LockedAtmDecorator`/`LinkedAtmDecorator`, `VfxPool`) và câu hỏi đánh đổi (`W`) / nhiễu loạn (`Δ`).
