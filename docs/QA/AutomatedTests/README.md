# Kiểm thử Tự động (Automated Tests - xUnit 2.9.3)

Bộ kiểm thử tự động nằm tại `tests/EscapeRoom.Core.Tests/` (`net10.0`, xUnit `2.9.3`), kiểm chứng trực tiếp cả tầng **Core** (`src/EscapeRoom.Core`) và tầng **Data** (`src/EscapeRoom.Data`) mà không cần mở Unity Editor.

---

## 1. Cách chạy lại toàn bộ bộ kiểm thử

```powershell
# Chạy trọn gói: kiểm tra 0% UnityEngine + build Release + 44 xUnit tests + drift check JSON/DLL
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\Run-AllChecks.ps1

# Chạy lọc riêng 1 nhóm ca kiểm thử (ví dụ A* Pathfinding)
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\Run-AllChecks.ps1 -Filter "FullyQualifiedName~AStarPathfinder"
```

---

## 2. Cơ cấu 44 Ca kiểm thử theo Mô-đun

| Tệp kiểm thử (`tests/EscapeRoom.Core.Tests/`) | Phụ trách | Số ca | Phạm vi chính |
| :--- | :---: | :---: | :--- |
| `DroneAiAndPathfindingTests.cs` | TV1 | 11 | `AStarPathfinder` (đường ngắn nhất, ca biên), `DroneFsm`, `EasyPatrolStrategy`, `HardChaseStrategy`, `SecurityDrone`, hồi quy `BUG-TV1-01/02/05` |
| `GameSessionAndRulesTests.cs` | TV1 | 13 | `GameStateMachine`, `RuleEngine`, `ScoreCalculator`, `IScoringStrategy`, `GameSession` (Pause, Cooldown, Save/Load, LV10 E2E), hồi quy `BUG-TV1-03/04/05` |
| `CollisionDetectorTests.cs` | TV2 | 8 | Va chạm Swept AABB (Slab Method), nhặt thẻ từ, vùng ATM, tia Laser, cửa thoát hiểm |
| `DataPersistenceAndExceptionsTests.cs` | TV2 | 4 | `JsonLevelLoader`, `JsonSaveManager`, `HighScoreBoard`, `InvalidLevelDataException`, `SaveCorruptedException` |
| `FactoryAndDecoratorTests.cs` | TV2 | 4 | `PuzzleDeviceFactory`, `LockedAtmDecorator`, `LinkedAtmDecorator` |
| `PuzzleHintSolverTests.cs` | TV2 | 4 | `PuzzleHintSolver` (BFS tìm chuỗi bước tối ưu) |
| **Tổng cộng** | **TV1 + TV2** | **44** | **24 TV1 + 20 TV2** (có `Mocks/Tv1TestDoubles.cs` cô lập hoàn toàn TV1 khỏi TV2) |

---

## 3. Tệp kết quả chi tiết

- Bảng kết quả từng ca kiểm thử (tên ca, trạng thái `Passed`, thời gian thực thi): [core-results.csv](core-results.csv)
- Ma trận truy vết đầy đủ `TC-TV1-01..24` theo luật chơi: [TestTraceability_And_BugLog.md](../TestTraceability_And_BugLog.md)
