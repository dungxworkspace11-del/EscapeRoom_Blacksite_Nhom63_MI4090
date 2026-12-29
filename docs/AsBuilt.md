# BLACKSITE-09 - Bản đồ Kiến trúc, Luật chơi & Cài đặt (As-Built)

Tài liệu tóm tắt một trang đối chiếu giữa **Luật chơi ↔ Mã nguồn 3 tầng ↔ Bộ kiểm thử xUnit** cho đồ án **BLACKSITE-09 (Escape Room 3D)** - **MI4090, Nhóm 63**, xây dựng trên **Unity 6 (`6000.3.29f1` URP)** và **.NET (`netstandard2.1` + `net10.0`)**.

- Báo cáo học thuật đầy đủ (47 trang): [BTL_OOP_Nhom63_BLACKSITE09_BaoCao.pdf](latex_report/BTL_OOP_Nhom63_BLACKSITE09_BaoCao.pdf)
- Slide bảo vệ & Video demo: [Presentation/README.md](Presentation/README.md)
- Hồ sơ Git & Bàn giao: [GitVaBanGiao.md](GitVaBanGiao.md)

---

## 1. Kiến trúc 3 tầng & Quy mô Mã nguồn

| Tầng | Đường dẫn | Target / Công nghệ | Quy mô hiện tại | Trách nhiệm chính |
| :--- | :--- | :--- | :---: | :--- |
| **Tầng 1 - Core** | `src/EscapeRoom.Core/` | `netstandard2.1` (0% `UnityEngine`) | 44 `.cs` (5.036 dòng) | State Machine, Command, RuleEngine, Scoring Strategy, A* + Drone FSM/Strategy, Factory Method + Decorator, Swept AABB Collision, BFS Hint Solver |
| **Tầng 2 - Data** | `src/EscapeRoom.Data/` | `netstandard2.1`, `Newtonsoft.Json 13.0.4` | 5 `.cs` (693 dòng) + 11 JSON | `JsonLevelLoader`, `JsonSaveManager`, `HighScoreBoard`, ngoại lệ `InvalidLevelDataException` & `SaveCorruptedException`, dữ liệu `level_01..10.json` & `config.json` |
| **Tầng 3 - App** | `src/EscapeRoom.App/` | Unity `6000.3.29f1` URP | 55 `.cs` (30.299 dòng) + 10 Room Prefab | Composition Root (`GameplayController`), 2 Scene (`Scene_MainMenu`, `Scene_Gameplay`), HUD, Walkie-Phone, Computer Hologram, Admin Console, 3D Views, Audio, VFX Pool |
| **Kiểm thử** | `tests/EscapeRoom.Core.Tests/` | `net10.0`, xUnit `2.9.3` | 7 `.cs` (1.950 dòng) | 44 ca test tự động kiểm chứng cả tầng `Core` lẫn tầng `Data` + Test Doubles cô lập TV1/TV2 |

---

## 2. Cây Chức năng & Điểm vào Mã nguồn

- **Menu & Chuẩn bị (`Scene_MainMenu.unity`):** Chơi mới (Màn 1), Chọn màn chơi (`LV01`–`LV10`), Tiếp tục / Tải slot lưu (`SaveSlotMenuModal`), Bảng xếp hạng (`HighScoreBoard`), Cài đặt âm lượng & phím bấm (`MainMenuController`, `GameLaunchContext`).
- **Gameplay 3D (`Scene_Gameplay.unity`):** Di chuyển 1st/3rd person (`PlayerRigController`), đèn pin `[F]`, tương tác ATM / Computer Hologram / Bảng manh mối `[E]`, gợi ý tối ưu BFS `[H]`, bộ đàm K.A.I `[J]`, tạm dừng `[Esc]`, chế độ kiểm thử Admin `[F1/F2/F3]`.
- **Dữ liệu bền vững:** 10 màn JSON (`Assets/StreamingAssets/Levels/level_01..10.json`), cân bằng (`config.json`), bản địa hóa (`game_text_vn.json`), cốt truyện (`GAME_LORE_AND_DIALOGUE.json`), lưu slot linh hoạt (`SaveSlotRegistry` + `JsonSaveManager`).

---

## 3. Ma trận Luật chơi ↔ Mã nguồn ↔ Ca kiểm thử

| Mã luật | Luật được thi hành | Điểm trong mã nguồn | Ca kiểm thử chính (`tests/EscapeRoom.Core.Tests`) |
| :--- | :--- | :--- | :--- |
| **R01** | Vòng đời trạng thái `MainMenu -> Playing <-> Paused -> Victory/GameOver`, cấm chuyển nhảy cóc | `States/GameStateMachine.cs`, `States/*State.cs` | `GameStateMachine_FollowsValidLifecycle_AndRejectsInvalidTransitions`, `..._ThrowsInvalidOperationException_...` |
| **R02** | Đồng hồ giảm theo `FixedUpdate`, đóng băng khi `Paused`, kẹp bất biến `RemainingTime >= 0`, hết giờ -> `GameOver` | `Rules/RuleEngine.cs`, `Rules/GameSession.cs`, `Commands/PauseCommand.cs` | `FixedUpdate_DeductsTime_FreezesWhenPaused_AndTriggersGameOverAtZero` |
| **R03** | Điểm số không âm (`Score >= 0`), hỗ trợ hoán đổi chiến lược `Standard (1.0x)` ↔ `TimeBonus (1.5x)` và thưởng `OptimalStepBonus` | `Rules/ScoreCalculator.cs`, `Rules/GameSession.cs` | `RuleEngineAndScoreCalculator_ClampInvariantsAtZero_AndSwapScoringStrategy`, `GameSession_SetScoringStrategy_PersistsAcrossStartLevel_...` |
| **R04** | Mở khóa ATM niêm phong bằng thẻ từ không làm tăng `StepCount` giải đố | `Devices/LockedAtmDecorator.cs`, `Rules/GameSession.cs` | `BugTv103_Regression_UnlockingLockedAtm_DoesNotIncrementPuzzleStepCount`, `FactoryAndDecoratorTests` |
| **R05** | ATM liên kết xoay đồng thời nhiều cột hình; khi mọi cột khớp đích tự mở khóa cửa thoát hiểm | `Devices/LinkedAtmDecorator.cs`, `Devices/DoorLock.cs`, `World/RoomLevel.cs` | `FactoryAndDecoratorTests`, `Integration_Level10_CommandsKeycardsAtmsHintAndVictoryFlow` |
| **R06** | Va chạm Laser / Drone phạt thời gian và điểm, tôn trọng thời gian hồi chiêu (`Cooldown`) | `Collision/CollisionDetector.cs`, `Rules/RuleEngine.cs` | `CollisionDetectorTests` (8 ca), `GameSession_LaserAndDronePenalties_EnforceCooldown_...` |
| **R07** | AI `SecurityDrone` tuân thủ FSM (`Patrol/Alert/Chase/Return`), `EasyPatrolStrategy` vs `HardChaseStrategy` dùng A* tìm đường vòng tường | `AI/AStarPathfinder.cs`, `AI/DroneFsm.cs`, `AI/SecurityDrone.cs` | `DroneAiAndPathfindingTests` (11 ca) |
| **R08** | Xin gợi ý (`HintCommand`) dùng BFS tìm chuỗi bấm ATM ngắn nhất, trừ `HintPenaltyScore = 50` (kẹp `>= 0`) | `Solver/PuzzleHintSolver.cs`, `Commands/HintCommand.cs` | `PuzzleHintSolverTests` (4 ca), `Integration_Level10_...` |
| **R09** | Lưu / Tải khôi phục đầy đủ màn, vị trí, thẻ từ, cột hình, đồng hồ, điểm, trạng thái Drone; bắt JSON lỗi bằng ngoại lệ riêng | `EscapeRoom.Data/JsonSaveManager.cs`, `JsonLevelLoader.cs`, `HighScoreBoard.cs` | `DataPersistenceAndExceptionsTests` (4 ca), `GameSession_SaveAndLoad_PreservesDronePositionStateAndHighScoreOnVictory` |
| **R10** | Observer `IHudObserver` / `IAudioObserver` duyệt trên bản sao snapshot-safe, cho phép tự hủy đăng ký trong callback | `Rules/GameSession.cs`, `AI/SecurityDrone.cs` | `GameSession_SelfUnsubscribingObservers_...`, `SecurityDrone_SelfUnsubscribingAudioObserver_...` |

---

## 4. Liên kết Tài liệu Thiết kế & Kiểm định

- **Thiết kế:** [Algorithms_And_Specs.md](Design/Algorithms_And_Specs.md) · [UML_Diagrams.md](Design/UML_Diagrams.md) · [GameDesign_Lore.md](Design/GameDesign_Lore.md) · [UnityMap_And_ModelGuide.md](Design/UnityMap_And_ModelGuide.md)
- **Kiểm định QA:** [TestTraceability_And_BugLog.md](QA/TestTraceability_And_BugLog.md) · [Compatibility.md](QA/Compatibility.md) · [AutomatedTests](QA/AutomatedTests/README.md) · [MutationTesting](QA/MutationTesting/README.md) · [Performance](QA/Performance/README.md) · [Regression](QA/Regression/README.md) · [Playtesting](QA/Playtesting/README.md)
- **Bàn giao:** [GitVaBanGiao.md](GitVaBanGiao.md) · [TeamContributions.md](Delivery/TeamContributions.md) · [CleanRoom.md](Delivery/CleanRoom.md)
