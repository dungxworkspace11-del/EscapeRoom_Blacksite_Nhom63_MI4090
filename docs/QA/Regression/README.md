# Nhật ký Lỗi & Kiểm chứng Hồi quy Trước/Sau (Regression Before/After)

Bằng chứng kiểm chứng hồi quy thực chạy trên bản sao cô lập (`scratch`) của `EscapeRoom.Core`, `EscapeRoom.Data` và `tests/EscapeRoom.Core.Tests` (`net10.0`, xUnit `2.9.3`) tại commit `d238f9f` (không chỉnh sửa mã nguồn thật trong `src/` hoặc `tests/`).

- **Dữ liệu đối chiếu đầy đủ (45 dòng = 6 ca hồi quy Core `FAIL -> PASS` + 1 mục `BUG-INT-01` ghi nhận trung thực ở tầng Unity + 38 ca nền `PASS -> PASS`):** [regression-before-after.csv](regression-before-after.csv)
- **Nguồn Nhật ký lỗi gốc (6 cột chuẩn Checklist 5.2):** [TestTraceability_And_BugLog.md](../TestTraceability_And_BugLog.md#3-bug-log-phần-tv1-đủ-6-cột-theo-checklist-52)

## 1. Kết quả tái hiện Trước/Sau thực tế (`BUG-TV1-01`..`BUG-TV1-05` & `BUG-INT-01`)

Với từng lỗi thuộc `EscapeRoom.Core`, nguyên nhân gốc được tái tạo tạm thời trên bản sao cô lập, chạy trực tiếp `dotnet test --filter <TestName>` để ghi nhận `before=FAIL` cùng thông báo lỗi xUnit thực tế, sau đó khôi phục mã nguồn và xác nhận `after=PASS`.

| Bug-ID | Commit sửa | Ca kiểm thử hồi quy (`EscapeRoom.Core.Tests`) | Before | After | Lỗi thực tế ghi nhận khi tái hiện (`before_actual`) |
| :--- | :---: | :--- | :---: | :---: | :--- |
| `BUG-TV1-01` | `ea804d3` | `DroneAiAndPathfindingTests.BugTv101_Regression_SecurityDrone_MovesTowardSecondWaypointOnFirstUpdate` | **FAIL** | **PASS** | `Assert.True() Failure \| Expected: True \| Actual: False` (dòng 271: `drone.Position.Z` đứng yên `1.5f` ở bước cập nhật đầu tiên khi `_currentWaypointIndex = 0` và bỏ kiểm tra đến waypoint trước bước di chuyển trong `DroneAIStrategyBase`). |
| `BUG-TV1-02` | `206b5e0` | `DroneAiAndPathfindingTests.BugTv102_Regression_ChaseToHomeInSingleStep_TransitionsThroughReturnToPatrol` | **FAIL** | **PASS** | `Assert.Equal() Failure: Values differ \| Expected: Patrol \| Actual: Chase` (khi `SecurityDrone.Update` chỉ gọi `_fsm.TryTransitionTo(context.CurrentState)` mà không qua trung gian `Return` và không dùng `ForceState`). |
| `BUG-TV1-03` | `ea804d3` | `GameSessionAndRulesTests.BugTv103_Regression_UnlockingLockedAtm_DoesNotIncrementPuzzleStepCount` | **FAIL** | **PASS** | `Assert.Equal() Failure: Values differ \| Expected: 0 \| Actual: 1` (tăng `StepCount` vô điều kiện mọi lần `result.Success == true` kể cả thao tác mở khóa không xoay cột hình). |
| `BUG-TV1-04` | `206b5e0` | `GameSessionAndRulesTests.BugTv104_Regression_StartingThreeSlotLevelAfterFiveSlotLevel_EmitsExactThreeShapes` | **FAIL** | **PASS** | `Assert.Equal() Failure: Values differ \| Expected: 3 \| Actual: 5` (tái tạo bộ đệm hình không reset giữa các lần `StartLevel`, phát dư chỉ số cột `3, 4` từ màn 5 cột sang màn 3 cột). |
| `BUG-TV1-05` (HUD/Audio) | `8dc00d3` | `GameSessionAndRulesTests.GameSession_SelfUnsubscribingObservers_DoNotThrowDuringNotification` | **FAIL** | **PASS** | `System.InvalidOperationException : Collection was modified; enumeration operation may not execute.` (duyệt `foreach` trực tiếp trên `_hudObservers` / `_audioObservers` thay vì snapshot `.ToArray()`). |
| `BUG-TV1-05` (Drone Audio) | `8dc00d3` | `DroneAiAndPathfindingTests.SecurityDrone_SelfUnsubscribingAudioObserver_DoesNotThrowDuringCallback` | **FAIL** | **PASS** | `System.InvalidOperationException : Collection was modified; enumeration operation may not execute.` (duyệt `foreach` trực tiếp trên `SecurityDrone._audioObservers`). |
| `BUG-INT-01` | `2828ab8` | `Scene_Gameplay.unity` (`GameplayController` + `HudView` vs `EscapeRoomGameController`) | `N/A (Unity Scene Integration)` | `N/A (Unity Scene Integration)` | Lỗi xung đột 2 controller HUD qua `[RuntimeInitializeOnLoadMethod]` nằm hoàn toàn ở tầng Unity Scene, không nằm trong `EscapeRoom.Core`; đã sửa tại `2828ab8` và theo dõi nghiệm thu thủ công tại [Playtesting/playtest-15.csv](../Playtesting/playtest-15.csv). |

## 2. Ghi chú kỹ thuật & Minh bạch kiểm định

1. **Phòng thủ hai lớp ở `BUG-TV1-01`**: Hiện tại mã nguồn có cả khởi tạo `_currentWaypointIndex = _waypoints.Count > 1 ? 1 : 0` trong `SecurityDrone` lẫn bước kiểm tra `ArrivalTolerance` trước `MoveTowardsXZ` trong `DroneAIStrategyBase`. Khi tái hiện đầy đủ trạng thái trước fix (cả hai đều chưa có), ca `BugTv101_Regression` bắt lỗi `FAIL` đúng dòng 271.
2. **Phạm vi lịch sử của `BUG-TV1-04`**: Trong lịch sử commit `206b5e0`, bộ đệm `_slotShapes` chưa reset ban đầu nằm ở lớp Unity `EscapeRoomHudPresenter.cs` (đã thay thế bởi `HudView.cs` tại `2828ab8`). Ở tầng `EscapeRoom.Core`, việc tái tạo bộ đệm hình không reset trong `GameSession.SyncFullHudSnapshot` xác nhận ca `BugTv104_Regression` phát hiện ngay lỗi dư cột (`Expected: 3, Actual: 5`).
3. **Tổng kết sau khôi phục toàn bộ**: Chạy toàn bộ giải pháp `EscapeRoom.sln` đạt **44/44 PASS (0 Failed, 0 Skipped)**; 38 ca kiểm thử nền không liên quan lỗi hồi quy giữ nguyên `PASS -> PASS` trong [regression-before-after.csv](regression-before-after.csv).
