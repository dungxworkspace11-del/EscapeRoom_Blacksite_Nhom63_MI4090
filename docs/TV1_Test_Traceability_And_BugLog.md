# Ma trận Truy vết Kiểm thử, Mutation Check, Bug Log & Playtest — Phần TV1

Tài liệu kiểm định chất lượng phần việc **Thành viên 1 (TV1)** cho bộ test tự động `tests/EscapeRoom.Core.Tests` (`net10.0`, xUnit `2.9.3`) và quy trình Playtest trên Unity `6000.3.29f1`.

---

## 1. Chiến lược Cô lập TV2 bằng Test Doubles (`Mocks/Tv1TestDoubles.cs`)

Để các ca Unit Test của TV1 chứng minh khả năng chạy **độc lập 100%** không phụ thuộc lớp thực thi của TV2 (`RoomGrid`, `JsonLevelLoader`, `HighScoreBoard`, `UnityInputAdapter`), bộ kiểm thử dùng các Test Double sau:

| Test Double | Thực thi Contract | Mục đích kiểm thử |
| :--- | :--- | :--- |
| `MockInputProvider` | `IInputProvider` | Xếp hàng phím bấm `Interact`/`Hint`/`Pause`, giả lập tọa độ `PlayerPosition`, kiểm tra `RebindKey` |
| `MockRoomGrid` | `IRoomGrid` | Dựng lưới ô vuông và ô chặn tùy ý để test `AStarPathfinder` & `SecurityDrone` tách khỏi `RoomGrid` của TV2 |
| `MockLevelRepository` | `ILevelRepository` | Cung cấp `LevelDataDto` và `GameConfigDto` trong bộ nhớ, cô lập `GameSession.StartLevel(string)` khỏi `JsonLevelLoader` |
| `MockSaveStorage` | `ISaveStorage` | Lưu/tải `GameSaveDto` trong bộ nhớ, cho phép tiêm dữ liệu âm để kiểm tra bất biến |
| `MockHighScoreStorage` | `IHighScoreStorage` | Ghi nhận `HighScoreEntryDto` khi `Victory`, cô lập khỏi `HighScoreBoard` |
| `SpyHudObserver` / `SpyAudioObserver` | `IHudObserver` / `IAudioObserver` | Ghi log mọi sự kiện HUD/Audio mà `GameSession` và `SecurityDrone` phát ra |
| `SelfUnsubscribingHudObserver` / `SelfUnsubscribingAudioObserver` | `IHudObserver` / `IAudioObserver` | Tự gọi `Unsubscribe*` ngay bên trong callback đang thực thi để kiểm chứng snapshot-safe |

---

## 2. Ma trận Truy vết Kiểm thử (Test Traceability Matrix — TV1: 24 ca)

| TC-ID | Luật / Use Case | Lớp & Hàm kiểm thử | Kỹ thuật thiết kế | Phương thức Test (`tests/EscapeRoom.Core.Tests`) | Kết quả |
| :--- | :--- | :--- | :--- | :--- | :---: |
| `TC-TV1-01` | A* tìm đường vòng tường | `AStarPathfinder.FindPath` | Path / Shortest Path | `DroneAiAndPathfindingTests.AStarPathfinder_FindsShortestPathAroundWall` | PASS |
| `TC-TV1-02` | A* ca biên: chặn kín, đích vật cản, ngoài biên, cùng ô | `AStarPathfinder.FindPath` | BVA / Edge Cases | `DroneAiAndPathfindingTests.AStarPathfinder_HandlesEdgeCases_BlockedPathObstacleGoalOutOfBoundsAndSameCell` | PASS |
| `TC-TV1-03` | Chuyển trạng thái hợp lệ & chặn nhảy cóc Drone FSM | `DroneFsm.TryTransitionTo` | State Transition | `DroneAiAndPathfindingTests.DroneFsm_FollowsValidSequence_AndRejectsInvalidTransitions` | PASS |
| `TC-TV1-04` | AI Easy tuần tra waypoint & Alert không đuổi | `EasyPatrolStrategy`, `SecurityDrone` | State / Strategy | `DroneAiAndPathfindingTests.EasyPatrolStrategy_PatrolsWaypoints_AndAlertsWithoutChasing` | PASS |
| `TC-TV1-05` | AI Hard đuổi vòng tường bằng A* & quay về khi mất dấu | `HardChaseStrategy`, `SecurityDrone` | State + A* | `DroneAiAndPathfindingTests.HardChaseStrategy_EscalatesToChaseAroundWall_AndReturnsWhenTargetLost` | PASS |
| `TC-TV1-06` | Hoán đổi Strategy Easy ↔ Hard lúc chạy & phát Audio | `SecurityDrone.SetStrategy` | Runtime Strategy + Observer | `DroneAiAndPathfindingTests.SecurityDrone_CanSwapStrategyAtRuntime_AndNotifiesAudioObserver` | PASS |
| `TC-TV1-07` | A* & Drone chạy độc lập hoàn toàn với `MockRoomGrid` | `AStarPathfinder`, `SecurityDrone` | Isolation (Mock TV2) | `DroneAiAndPathfindingTests.AStarPathfinder_AndSecurityDrone_OperateIndependentlyUsingMockRoomGrid` | PASS |
| `TC-TV1-08` | Ném `InvalidOperationException` khi nhảy cóc Drone FSM | `DroneFsm.TransitionTo` | Exception Testing | `DroneAiAndPathfindingTests.DroneFsm_TransitionTo_ThrowsInvalidOperationException_OnDisallowedJump` | PASS |
| `TC-TV1-09` | Hồi quy `BUG-TV1-01`: Drone tiến tới waypoint thứ 2 ngay bước đầu | `SecurityDrone` constructor/update | Regression (`BUG-TV1-01`) | `DroneAiAndPathfindingTests.BugTv101_Regression_SecurityDrone_MovesTowardSecondWaypointOnFirstUpdate` | PASS |
| `TC-TV1-10` | Hồi quy `BUG-TV1-02`: `Chase -> Return -> Patrol` trong 1 bước | `SecurityDrone.Update` | Regression (`BUG-TV1-02`) | `DroneAiAndPathfindingTests.BugTv102_Regression_ChaseToHomeInSingleStep_TransitionsThroughReturnToPatrol` | PASS |
| `TC-TV1-11` | Hồi quy `BUG-TV1-05`: Audio Observer tự hủy trong callback Drone | `SecurityDrone.UnsubscribeAudioObserver` | Concurrency/Safety (`BUG-TV1-05`) | `DroneAiAndPathfindingTests.SecurityDrone_SelfUnsubscribingAudioObserver_DoesNotThrowDuringCallback` | PASS |
| `TC-TV1-12` | Vòng đời State Machine & chặn chuyển sai | `GameStateMachine.TryTransitionTo` | State Transition | `GameSessionAndRulesTests.GameStateMachine_FollowsValidLifecycle_AndRejectsInvalidTransitions` | PASS |
| `TC-TV1-13` | `FixedUpdate` trừ giờ, đóng băng khi `Paused`, `GameOver` ở `0s` | `GameSession.FixedUpdate`, `PauseCommand` | BVA + State + Command | `GameSessionAndRulesTests.FixedUpdate_DeductsTime_FreezesWhenPaused_AndTriggersGameOverAtZero` | PASS |
| `TC-TV1-14` | Bất biến `RemainingTime >= 0`, `Score >= 0` & đổi Scoring Strategy | `RuleEngine`, `ScoreCalculator` | BVA + Strategy | `GameSessionAndRulesTests.RuleEngineAndScoreCalculator_ClampInvariantsAtZero_AndSwapScoringStrategy` | PASS |
| `TC-TV1-15` | Save/Load qua `MockSaveStorage` & kẹp dữ liệu lưu bị âm | `GameSession.SaveGame`, `LoadGame` | EP + Invariant | `GameSessionAndRulesTests.SaveAndLoadGame_WithMockSaveStorage_RestoresLevelDronesAndInvariants` | PASS |
| `TC-TV1-16` | Tích hợp `LV10`: Hint, nhặt thẻ, giải ATM bằng BFS -> `Victory` | `GameSession` + Data + Solver | End-to-End Integration | `GameSessionAndRulesTests.Integration_Level10_CommandsKeycardsAtmsHintAndVictoryFlow` | PASS |
| `TC-TV1-17` | Phạt Laser/Drone tôn trọng Cooldown & kích hoạt `GameOver` | `RuleEngine.TryApply*Penalty` | BVA + Cooldown | `GameSessionAndRulesTests.GameSession_LaserAndDronePenalties_EnforceCooldown_AndTriggerGameOverOnExpiry` | PASS |
| `TC-TV1-18` | Save/Load bảo toàn vị trí/trạng thái Drone & ghi `HighScoreBoard` | `GameSession`, `SecurityDrone` | Integration + Persistence | `GameSessionAndRulesTests.GameSession_SaveAndLoad_PreservesDronePositionStateAndHighScoreOnVictory` | PASS |
| `TC-TV1-19` | `GameSession` chạy độc lập với `MockLevelRepository` & `MockHighScoreStorage` | `GameSession.StartLevel(string)` | Isolation (Mock TV2) | `GameSessionAndRulesTests.GameSession_WorksIndependentlyWithMockLevelRepositoryAndMockHighScoreStorage` | PASS |
| `TC-TV1-20` | `SetScoringStrategy` duy trì qua `StartLevel` & nhân `1.5x` khi `Victory` | `GameSession.SetScoringStrategy` | Strategy Persistence | `GameSessionAndRulesTests.GameSession_SetScoringStrategy_PersistsAcrossStartLevel_AndAffectsVictoryScore` | PASS |
| `TC-TV1-21` | Ném `InvalidOperationException` khi chuyển trạng thái Game không hợp lệ | `GameStateMachine.TransitionTo` | Exception Testing | `GameSessionAndRulesTests.GameStateMachine_TransitionTo_ThrowsInvalidOperationException_OnDisallowedTransition` | PASS |
| `TC-TV1-22` | Hồi quy `BUG-TV1-05`: HUD & Audio Observer tự hủy giữa callback `GameSession` | `GameSession.ForEachHudObserver`, `NotifyAudio` | Regression (`BUG-TV1-05`) | `GameSessionAndRulesTests.GameSession_SelfUnsubscribingObservers_DoNotThrowDuringNotification` | PASS |
| `TC-TV1-23` | Hồi quy `BUG-TV1-03`: Mở khóa ATM bằng thẻ từ không tăng `StepCount` | `GameSession.TryInteract` | Regression (`BUG-TV1-03`) | `GameSessionAndRulesTests.BugTv103_Regression_UnlockingLockedAtm_DoesNotIncrementPuzzleStepCount` | PASS |
| `TC-TV1-24` | Hồi quy `BUG-TV1-04`: Chuyển từ màn 5 cột sang 3 cột chỉ phát đúng 3 hình | `GameSession.SyncFullHudSnapshot` | Regression (`BUG-TV1-04`) | `GameSessionAndRulesTests.BugTv104_Regression_StartingThreeSlotLevelAfterFiveSlotLevel_EmitsExactThreeShapes` | PASS |

> **Tổng hợp toàn giải pháp**: `24` ca kiểm thử TV1 + `16` ca kiểm thử TV2 (`CollisionDetectorTests`: 4, `DataPersistenceAndExceptionsTests`: 4, `FactoryAndDecoratorTests`: 4, `PuzzleHintSolverTests`: 4) = **40/40 tests**.

---

## 3. Bug Log Phần TV1 (Đủ 6 cột theo Checklist 5.2)

| Bug-ID | Bước tái hiện | Root Cause | Commit | Regression Test | Kết quả |
| :--- | :--- | :--- | :--- | :--- | :---: |
| `BUG-TV1-01` | Khởi tạo `SecurityDrone` với 2 waypoint `[A, B]` và gọi `Update(0.25f, farPlayer)` | Nếu `_currentWaypointIndex` khởi tạo từ `0`, Drone đứng tại `Waypoints[0]` nên bước cập nhật đầu không tiến về waypoint kế tiếp | `ea804d3` | `BugTv101_Regression_SecurityDrone_MovesTowardSecondWaypointOnFirstUpdate` | Fixed & Verified |
| `BUG-TV1-02` | Drone đang `Chase`, người chơi chạy ra ngoài `AlertRadius` trong `deltaTime` lớn để Drone về ngay `HomePosition` | `DroneAIStrategyBase` trả về `Patrol`, nhưng `DroneFsm` cấm `Chase -> Patrol` trực tiếp nên `_fsm.TryTransitionTo(Patrol)` thất bại trước khi `ForceState` | `206b5e0` | `BugTv102_Regression_ChaseToHomeInSingleStep_TransitionsThroughReturnToPatrol` | Fixed & Verified |
| `BUG-TV1-03` | Nhặt thẻ từ và bấm `E` tại ATM đang khóa (`LockedAtmDecorator`) | Nếu tăng `StepCount` mỗi lần `result.Success == true`, thao tác mở khóa (không xoay hình) bị tính nhầm 1 bước giải đố làm mất `OptimalStepBonus` | `ea804d3` | `BugTv103_Regression_UnlockingLockedAtm_DoesNotIncrementPuzzleStepCount` | Fixed & Verified |
| `BUG-TV1-04` | Chơi xong màn có 5 cột (`LV10`) rồi chuyển sang màn có 3 cột (`LV01`) | Nếu lớp HUD lưu cache chỉ số `3, 4` của màn trước mà không reset khi đổi màn, có thể giữ hình thừa nếu `GameSession` phát vượt số slot của màn mới | `206b5e0` | `BugTv104_Regression_StartingThreeSlotLevelAfterFiveSlotLevel_EmitsExactThreeShapes` | Fixed & Verified |
| `BUG-TV1-05` | Đăng ký 2 Observer vào `GameSession` hoặc `SecurityDrone`, trong đó Observer đầu gọi `Unsubscribe*` ngay bên trong `OnTimerChanged` / `OnPlayAudio` | Duyệt `foreach` trực tiếp trên `List<IHudObserver>` / `List<IAudioObserver>` gây lỗi `InvalidOperationException: Collection was modified` và bỏ sót Observer kế tiếp | `8dc00d3` | `GameSession_SelfUnsubscribingObservers_DoNotThrowDuringNotification` & `SecurityDrone_SelfUnsubscribingAudioObserver_DoesNotThrowDuringCallback` | Fixed & Verified |
| `BUG-INT-01` | Sau khi merge PR #12 (`feat/unity-ui-hud`), mở `Scene_Gameplay.unity` chạy Play | `EscapeRoomGameController` tự gắn qua `[RuntimeInitializeOnLoadMethod]` đè lên `GameplayController` + `HudView`, đồng thời `GameplayController` còn vòng lặp/Drone tạm chưa gọi `GameSession` | `feat/tv1-checklist-polish` (Pha 5) | Kiểm chứng tích hợp `GameSession` + Playtest `PT-TV1-01..08` | Fixed (Chờ Playtest Unity) |

---

## 4. Kết quả Kiểm chứng Đột biến Trực tiếp (Live Mutation Check — Khóa 4)

Để chứng minh bộ test không phải test hình thức (Assertion-free / luôn xanh), đã tiêm thử 3 đột biến vào logic TV1, chạy `dotnet test EscapeRoom.sln --no-build` xác nhận bộ test phát hiện FAIL đỏ, sau đó hoàn tác sạch nguyên trạng:

| Đột biến # | Vị trí tiêm lỗi tạm thời | Mô tả đột biến | Kỳ vọng bắt lỗi | Kết quả thực tế |
| :---: | :--- | :--- | :--- | :--- |
| **M1** | `RuleEngine.TickTimer` | Bỏ `Math.Max(0f, ...)` khi giảm `_remainingTime` | Các test kiểm tra bất biến `RemainingTime >= 0` phải FAIL | **Killed (FAIL 1/40)**: `FixedUpdate_DeductsTime_FreezesWhenPaused_AndTriggersGameOverAtZero` (`Expected: 0, Actual: -14`) |
| **M2** | `AStarPathfinder.FindPath` | Thay `!grid.IsWalkable(neighbor)` bằng `!grid.IsInBounds(neighbor)` | Các test đường đi vòng tường & ca biên vật cản phải FAIL | **Killed (FAIL 4/40)**: `AStarPathfinder_FindsShortestPathAroundWall`, `AStarPathfinder_HandlesEdgeCases_...`, `HardChaseStrategy_...`, `AStarPathfinder_AndSecurityDrone_OperateIndependentlyUsingMockRoomGrid` |
| **M3** | `DroneFsm.TransitionTable` | Cho phép nhảy cóc `Patrol -> Chase` | Các test `DroneFsm` chặn nhảy cóc & `TransitionTo` phải FAIL | **Killed (FAIL 2/40)**: `DroneFsm_FollowsValidSequence_AndRejectsInvalidTransitions` & `DroneFsm_TransitionTo_ThrowsInvalidOperationException_OnDisallowedJump` |

> **Kết luận sau khi hoàn tác cả 3 đột biến**: Chạy lại `dotnet test EscapeRoom.sln --no-build` đạt **40/40 PASS (0 Failed, 0 Skipped)**.

---

## 5. Danh sách 8 Ca Playtest Thủ công trên Unity Editor (`Scene_MainMenu` → `Scene_Gameplay`)

> Mở `src/EscapeRoom.App` bằng Unity `6000.3.29f1`, mở `Assets/_Project/Scenes/Scene_MainMenu.unity`, bấm **Play** và thực hiện 8 kịch bản sau:

| Playtest ID | Kịch bản kiểm thử trên Unity | Kết quả kỳ vọng | Trạng thái (User điền) |
| :--- | :--- | :--- | :---: |
| `PT-TV1-01` | Từ `Scene_MainMenu`, bấm **CHOI MOI (MAN 1)** -> vào `LV01` | Chỉ hiển thị **01 HUD duy nhất** của `HudView` (`90s`, `DIEM: 0`, `THE TU`), con trỏ chuột tự khóa để xoay camera | [ ] Chờ test |
| `PT-TV1-02` | Bấm `Esc` mở `PauseOverlay`, chờ 5 giây rồi bấm `Esc` lần nữa | Đồng hồ dừng hoàn toàn khi `Paused` (không kẹt dù `Time.timeScale = 0`), con trỏ mở lại khi Pause và tự khóa lại khi Resume | [ ] Chờ test |
| `PT-TV1-03` | Mở màn `LV08` (có Drone), bấm `Esc` -> `Drone AI: Easy` đổi sang `Hard`, quay lại game và lọt tầm quét | Nút cập nhật `Drone AI: Hard`, Drone chuyển trạng thái `Alert` -> `Chase`, phát tiếng còi và tìm đường A* vòng qua vách ngăn đuổi theo | [ ] Chờ test |
| `PT-TV1-04` | Bấm `Esc` -> đổi `Tinh diem: Standard (1.0x)` sang `TimeBonus (1.5x)` rồi hoàn thành màn | Nút cập nhật `TimeBonus (1.5x)`, điểm tổng trên `VictoryOverlay` phản ánh hệ số `1.5x` phần thưởng thời gian | [ ] Chờ test |
| `PT-TV1-05` | Mở `SettingsOverlay` từ Pause, chỉnh thanh trượt BGM/SFX và bật/tắt `Mute` | Âm lượng BGM/SFX thay đổi tức thì, tắt tiếng hoàn toàn khi `Mute` và lưu lại sang lần chạy sau | [ ] Chờ test |
| `PT-TV1-06` | Trong `SettingsOverlay`, đổi phím `Interact` (`E` -> `F`) và `Hint` (`H` -> `G`), rồi quay lại game | Phím mới không kích hoạt nhầm lúc đang lắng nghe; đáy HUD đổi sang `[F] ... \| [G] ...`, bấm `F` xoay ATM và `G` hiện gợi ý BFS (-50 điểm) | [ ] Chờ test |
| `PT-TV1-07` | Ở `LV04`/`LV06`/`LV10`, nhặt thẻ từ, xoay 1 ATM, bấm `Esc` -> `Luu tien trinh`, di chuyển ra chỗ khác rồi bấm `Tai tien trinh` (hoặc Load từ MainMenu) | Nhân vật dịch chuyển về đúng vị trí đã lưu; thẻ từ, cột hình, đồng hồ, điểm và vị trí/trạng thái Drone khôi phục 100% | [ ] Chờ test |
| `PT-TV1-08` | Thắng màn -> nhập tên trên `VictoryOverlay` -> bấm **Luu diem** -> về `MainMenu` xem BXH; sau đó thử hết giờ ở 1 màn khác | BXH chỉ lưu **01 dòng tên vừa nhập** (không bị đúp `"Player"`); khi đồng hồ về `0s` hiện `GameOverOverlay`, điểm `>= 0` | [ ] Chờ test |
