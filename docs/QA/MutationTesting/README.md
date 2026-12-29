# Kiểm chứng Đột biến Trực tiếp (Live Mutation Testing)

Tài liệu tổng hợp kết quả **Live Mutation Testing** thực thi tự động trên bản sao cô lập (isolated copy) của giải pháp `EscapeRoom.sln` (`Release`, `net10.0`, xUnit `2.9.3`), bao phủ cả hai phân hệ **TV1** (`M1`–`M4`) và **TV2** (`M5`–`M8`). Dữ liệu chi tiết định dạng máy đọc (UTF-8 CSV) được lưu tại [mutations.csv](./mutations.csv), bổ sung mở rộng cho bằng chứng ban đầu trong [TestTraceability_And_BugLog.md](../TestTraceability_And_BugLog.md#4-kết-quả-kiểm-chứng-đột-biến-trực-tiếp-live-mutation-check--khóa-4).

---

## 1. Tóm tắt Kết quả (Summary)

- **Baseline trước đột biến**: `44/44 PASS` (`0 Failed`, `0 Skipped`, `process_exit = 0`).
- **Tổng số đột biến thực thi**: `8` đột biến đơn dòng (`4` TV1 + `4` TV2).
- **Số đột biến bị diệt (Killed)**: **`8/8`** (**Kill Rate = 100.0%**).
- **Số đột biến sống sót (Survived)**: **`0/8`** (không có đột biến sống sót trong 8 ca kiểm chứng; các đột biến có ít nhất 1 ca test bắt trực tiếp là `M1`, `M5`, `M8`, cho thấy mức phủ khẳng định tập trung vào từng bất biến/biên cụ thể và có thể mở rộng thêm test phủ sâu hơn nếu bổ sung đột biến thứ cấp).
- **Hậu kiểm sau hoàn tác (Post-restore verification)**: `44/44 PASS` (`0 Failed`, `0 Skipped`, `process_exit = 0`), mã nguồn trong repo gốc (`src/` và `tests/`) không hề bị chỉnh sửa.

---

## 2. Bảng Kết quả Chi tiết (8 Đột biến TV1 & TV2)

| Mã | Phân hệ | Tệp nguồn | Đột biến đơn dòng (`Original` → `Mutation`) | Kết quả `dotnet test` | Exit | Số ca FAIL | Ca kiểm thử tiêu diệt (Killing Tests) | Trạng thái |
| :---: | :--- | :--- | :--- | :---: | :---: | :---: | :--- | :---: |
| **M1** | TV1 - Rules | `src/EscapeRoom.Core/Rules/RuleEngine.cs` | `_remainingTime = Math.Max(0f, _remainingTime - deltaTime);` → `_remainingTime = _remainingTime - deltaTime;` | `43/44 PASS (1 FAIL)` | `1` | `1` | `GameSessionAndRulesTests.FixedUpdate_DeductsTime_FreezesWhenPaused_AndTriggersGameOverAtZero` (`Expected: 0, Actual: -14`) | **Killed** |
| **M2** | TV1 - AI/A* | `src/EscapeRoom.Core/AI/AStarPathfinder.cs` | `if (!grid.IsWalkable(neighbor) \|\| closedSet.Contains(neighbor))` → `if (!grid.IsInBounds(neighbor) \|\| closedSet.Contains(neighbor))` | `40/44 PASS (4 FAIL)` | `1` | `4` | `DroneAiAndPathfindingTests.AStarPathfinder_AndSecurityDrone_OperateIndependentlyUsingMockRoomGrid`; `AStarPathfinder_FindsShortestPathAroundWall`; `AStarPathfinder_HandlesEdgeCases_BlockedPathObstacleGoalOutOfBoundsAndSameCell`; `HardChaseStrategy_EscalatesToChaseAroundWall_AndReturnsWhenTargetLost` | **Killed** |
| **M3** | TV1 - AI/FSM | `src/EscapeRoom.Core/AI/DroneFsm.cs` | `new HashSet<DroneStateType> { DroneStateType.Alert }` → `new HashSet<DroneStateType> { DroneStateType.Alert, DroneStateType.Chase }` | `42/44 PASS (2 FAIL)` | `1` | `2` | `DroneAiAndPathfindingTests.DroneFsm_FollowsValidSequence_AndRejectsInvalidTransitions`; `DroneFsm_TransitionTo_ThrowsInvalidOperationException_OnDisallowedJump` | **Killed** |
| **M4** | TV1 - Scoring | `src/EscapeRoom.Core/Rules/ScoreCalculator.cs` | `... * 1.5f);` → `... * 1.0f);` (trong `TimeBonusScoringStrategy.CalculateClearScore`) | `42/44 PASS (2 FAIL)` | `1` | `2` | `GameSessionAndRulesTests.GameSession_SetScoringStrategy_PersistsAcrossStartLevel_AndAffectsVictoryScore`; `RuleEngineAndScoreCalculator_ClampInvariantsAtZero_AndSwapScoringStrategy` (`Expected: 1600, Actual: 1500`) | **Killed** |
| **M5** | TV2 - Collision | `src/EscapeRoom.Core/Collision/CollisionDetector.cs` | `tEnter = Math.Max(tEnter, t1);` → `tEnter = Math.Min(tEnter, t1);` (trong `UpdateAxisSlab`) | `43/44 PASS (1 FAIL)` | `1` | `1` | `CollisionDetectorTests.CheckSweptAabb_MissingOrStoppingBeforeBox_ReturnsFalse` (`Expected: False, Actual: True`) | **Killed** |
| **M6** | TV2 - Solver/BFS | `src/EscapeRoom.Core/Solver/PuzzleHintSolver.cs` | `if (next == targetCode)` → `if (next != targetCode)` (trong `RunBreadthFirstSearch`) | `39/44 PASS (5 FAIL)` | `1` | `5` | `GameSessionAndRulesTests.BugTv104_Regression_StartingThreeSlotLevelAfterFiveSlotLevel_EmitsExactThreeShapes`; `GameSessionAndRulesTests.Integration_Level10_CommandsKeycardsAtmsHintAndVictoryFlow`; `PuzzleHintSolverTests.Integration_AllTenJsonLevels_LoadValidHaveWalkableWaypointsAndSolvedByBfs`; `PuzzleHintSolverTests.Solve_WhenStateSpaceCannotReachTarget_ReturnsUnsolvable`; `PuzzleHintSolverTests.Solve_WithLinkedAtms_FindsShortestPath` | **Killed** |
| **M7** | TV2 - Devices/Decorator | `src/EscapeRoom.Core/Devices/LockedAtmDecorator.cs` | `if (!HasRequiredKeycard(ownedKeycardIds))` → `if (HasRequiredKeycard(ownedKeycardIds))` (trong `Interact`) | `38/44 PASS (6 FAIL)` | `1` | `6` | `DataPersistenceAndExceptionsTests.SaveAndLoad_RoundTripOnLevel10_RestoresFullStateForBothSubsystems`; `FactoryAndDecoratorTests.Factory_CreateLockedAtm_BlocksWithoutKeycardThenUnlocksWithKeycard`; `FactoryAndDecoratorTests.Factory_CreateStackedDecorators_LockedWrapsLinkedAndWorksInSequence`; `FactoryAndDecoratorTests.RoomLevel_StackedAtmAndKeycard_SolvesPuzzleAndUnlocksDoor`; `GameSessionAndRulesTests.BugTv103_Regression_UnlockingLockedAtm_DoesNotIncrementPuzzleStepCount`; `GameSessionAndRulesTests.Integration_Level10_CommandsKeycardsAtmsHintAndVictoryFlow` | **Killed** |
| **M8** | TV2 - Data/Persistence | `src/EscapeRoom.Data/JsonSaveManager.cs` | `catch (JsonException ex)` → `catch (FormatException ex)` (trong `ReadAndDeserialize`) | `43/44 PASS (1 FAIL)` | `1` | `1` | `DataPersistenceAndExceptionsTests.JsonSaveManagerAndHighScore_CorruptedFiles_ThrowSaveCorruptedException` (`Expected: SaveCorruptedException, Actual: JsonReaderException`) | **Killed** |

---

## 3. Quy trình & Lệnh Tái lập (Reproducibility)

Toàn bộ quá trình kiểm chứng được chạy trên **bản sao cô lập** gồm `EscapeRoom.sln`, `src/EscapeRoom.Core`, `src/EscapeRoom.Data`, `tests/EscapeRoom.Core.Tests` (không chạm mã nguồn repo gốc):

1. **Xác nhận Baseline trên bản sao cô lập**:
   ```powershell
   dotnet build EscapeRoom.sln -c Release -p:UseSharedCompilation=false
   dotnet test EscapeRoom.sln -c Release --no-build --logger "trx;LogFileName=baseline.trx"
   ```
   Kết quả thực đo: `Total tests: 44, Passed: 44, Failed: 0, Skipped: 0`, `exit code = 0`.

2. **Vòng lặp tiêm từng đột biến `M1`..`M8`**:
   - Thay thế duy nhất 1 dòng `original` → `mutation` theo bảng trong [mutations.csv](./mutations.csv) (kiểm tra khớp đúng 1 lần xuất hiện trước khi ghi).
   - Biên dịch lại không restore và chạy toàn bộ bộ kiểm thử xuất báo cáo TRX:
     ```powershell
     dotnet build EscapeRoom.sln -c Release -p:UseSharedCompilation=false --no-restore
     dotnet test EscapeRoom.sln -c Release --no-build --logger "trx;LogFileName=<M_ID>.trx"
     ```
   - Trích xuất trực tiếp từ `$LASTEXITCODE` và file XML `.trx` (`Counters/@total`, `@passed`, `@failed` và `UnitTestResult[@outcome='Failed']/@testName`).
   - Hoàn tác chính xác nguyên gốc byte-by-byte trong khối `finally`.

3. **Xác nhận hậu kiểm sau khi hoàn tác**:
   - Chạy lại `dotnet build` và `dotnet test` một lần cuối xác nhận trở về `44/44 PASS` (`exit code = 0`).

---

## 4. Nhận xét Trung thực về Độ phủ Đột biến

- Cả **8/8 đột biến** bao phủ các thành phần cốt lõi của cả TV1 (bất biến thời gian, A* tránh vật cản, bảng chuyển trạng thái FSM, chiến lược tính điểm Strategy) và TV2 (Swept AABB Slab Method, BFS tìm đường giải đố, Decorator khóa thẻ từ ATM, xử lý ngoại lệ JSON Save) đều bị bộ kiểm thử xUnit phát hiện và kết thúc với mã lỗi `process_exit = 1`.
- Không ghi nhận đột biến sống sót (**0/8 Survived**) trong tập 8 đột biến mục tiêu.
- Riêng nhóm đột biến biên `M1` (`RuleEngine.TickTimer`), `M5` (`CollisionDetector.UpdateAxisSlab`) và `M8` (`JsonSaveManager.ReadAndDeserialize`) hiện chỉ có đúng **1 ca test** tiêu diệt trực tiếp — đây là điểm cần duy trì nghiêm ngặt khi tái cấu trúc test để tránh giảm năng lực bắt lỗi hồi quy.
