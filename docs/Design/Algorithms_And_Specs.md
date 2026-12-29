# Đặc tả Kỹ thuật, Luật chơi & Thuật toán Phần TV1 (`EscapeRoom.Core` & Tích hợp Pha 5)

Tài liệu này mô tả chi tiết phần việc của **Thành viên 1 (TV1)** trong dự án `BTL_OOP_Nhom63_BLACKSITE09` (MI4090), đối chiếu trực tiếp với mã nguồn thực tế trên tầng `src/EscapeRoom.Core` và tích hợp Pha 5 qua `src/EscapeRoom.App/Assets/_Project/Scripts/Bridge/GameplayController.cs`.

---

## 1. Phạm vi ranh giới TV1 và Giao tiếp với TV2

- **Thành phần TV1 sở hữu**:
  - `src/EscapeRoom.Core/States/`: `IGameState`, `GameStateBase`, `MainMenuState`, `PlayingState`, `PausedState`, `VictoryState`, `GameOverState`, `GameStateMachine`.
  - `src/EscapeRoom.Core/Commands/`: `InteractCommand`, `HintCommand`, `PauseCommand` (`ICommand`).
  - `src/EscapeRoom.Core/Rules/`: `RuleEngine`, `IScoringStrategy`, `StandardScoringStrategy`, `TimeBonusScoringStrategy`, `ScoreCalculator`, `GameSession`.
  - `src/EscapeRoom.Core/AI/`: `AStarPathfinder`, `DroneFsm`, `DroneAIStrategyBase`, `EasyPatrolStrategy`, `HardChaseStrategy`, `SecurityDrone`.
  - `src/EscapeRoom.App/Assets/_Project/Scripts/Bridge/GameplayController.cs` (Pha 5: hoàn thiện Composition Root ủy quyền toàn bộ vòng lặp/luật/Drone AI sang `GameSession`).
- **Hợp đồng giao tiếp với TV2 (`CoreInterfaces.cs`)**:
  - `IInputProvider` (`UnityInputAdapter` phía TV2 / `MockInputProvider` trong test).
  - `IHudObserver` (`GameplayController` & `HudView` phía Unity / `SpyHudObserver` trong test).
  - `IAudioObserver` (`AudioManager` phía TV2 / `SpyAudioObserver`).
  - `ILevelRepository`, `ISaveStorage`, `IHighScoreStorage` (`EscapeRoom.Data` phía TV2 / các Mock cô lập trong `Tv1TestDoubles.cs`).
  - `IRoomGrid` (`RoomGrid` phía TV2 / `MockRoomGrid` trong test).
  - Ngoài ra `GameSession` điều phối các dịch vụ miền do TV2 xây dựng: `RoomLevel`, `PuzzleDeviceFactoryBase`, `CollisionDetector`, `PuzzleHintSolver`.

---

## 2. GDD 4W1H & Đặc tả Luật chơi phần TV1

### 2.1. Tổng quan 4W1H
- **Who**: Người chơi góc nhìn thứ nhất bị mắc kẹt trong chuỗi 10 phòng thí nghiệm an ninh (`LV01`–`LV10`), đối đầu bẫy Laser và `SecurityDrone`.
- **What**: Thu thập thẻ từ (nếu màn có ATM niêm phong), giải tổ hợp hình khối tại các cột mật mã thông qua máy ATM trước khi hết giờ, tránh Laser và Drone tuần tra/truy đuổi, mở cửa thoát hiểm để thắng màn.
- **Why**: Rèn luyện tư duy giải mã trạng thái (phối hợp nhiều ATM đơn/liên kết) kết hợp quản lý thời gian, điểm số và định tuyến né AI trong môi trường 3D.
- **When**: Mỗi màn chơi có đồng hồ đếm ngược `TimeLimitSeconds` (`105s`–`240s`), tạm dừng được khi cần đổi cài đặt hoặc lưu tiến trình.
- **How**: Vòng lặp cố định `GameSession.FixedUpdate(float deltaTime)` tách biệt 100% khỏi `UnityEngine`: xử lý `PauseCommand` ở mọi frame, chỉ cập nhật thời gian/va chạm/AI/lệnh tương tác khi đang ở trạng thái `Playing`.

### 2.2. Bất biến (Invariants) & Công thức Luật chơi (`RuleEngine` + `ScoreCalculator`)
1. **Bảo vệ bất biến miền giá trị**:
   - `RemainingTime >= 0f` ở mọi phép trừ (`TickTimer`, `ApplyTimePenalty`, `RestoreState` đều kẹp bằng `Math.Max(0f, ...)`). Khi `deltaTime < 0` hoặc `penaltySeconds < 0`, ném `ArgumentOutOfRangeException`.
   - `Score >= 0` ở mọi phép trừ (`ScoreCalculator.ApplyPenalty`, `RestoreState` đều kẹp bằng `Math.Max(0, ...)`). `AddPoints` dùng khối `checked(...)` chống tràn số nguyên và cấm điểm âm.
   - `StepCount >= 0` và chỉ tăng (`IncrementStepCount()`) khi tương tác ATM làm xoay ít nhất một cột hình (`AffectedSlotIndices.Count > 0`); thao tác dùng thẻ từ mở khóa ATM niêm phong không làm tăng số bước giải đố (`BUG-TV1-03`).
2. **Cơ chế hồi chiêu va chạm (Cooldown)**:
   - Khi chạm tia Laser đang bật (`frame.HitLaserIds.Count > 0`), `RuleEngine.TryApplyLaserHitPenalty()` chỉ phạt nếu `_laserCooldownRemaining <= 0f`, sau đó đặt lại hồi chiêu `_config.LaserHitCooldownSeconds`.
   - Khi bị Drone bắt (`Vec3.DistanceXZ(drone.Position, playerPos) <= _catchRadius`), `RuleEngine.TryApplyDroneCatchPenalty()` chỉ phạt nếu `_droneCooldownRemaining <= 0f`, sau đó đặt lại hồi chiêu `_config.DroneHitCooldownSeconds`.
3. **Công thức tính điểm chiến thắng (`IScoringStrategy`)**:
   - **`StandardScoringStrategy`**:
     $$\text{ClearScore} = \max(0, \text{BaseClearScore}) + \text{round}(\max(0, t_{\text{rem}}) \cdot \max(0, w_t)) + \text{StepBonus}$$
   - **`TimeBonusScoringStrategy`** (ưu tiên tốc độ - nhân `1.5f` phần thưởng thời gian):
     $$\text{ClearScore} = \max(0, \text{BaseClearScore}) + \text{round}(\max(0, t_{\text{rem}}) \cdot \max(0, w_t) \cdot 1.5) + \text{StepBonus}$$
   - Trong đó $\text{StepBonus} = \max(0, \text{OptimalStepBonus})$ nếu `optimalStepCount > 0 && stepCount <= optimalStepCount`, ngược lại bằng `0`.

### 2.3. Bảng tham số Balancing (`src/EscapeRoom.Data/Config/config.json`)
| Khóa JSON (`GameConfigDto`) | Giá trị mặc định | Ý nghĩa cân bằng |
| :--- | :---: | :--- |
| `BaseClearScore` | `1000` | Điểm cơ bản khi qua màn |
| `TimeBonusPerSecond` | `10` | Điểm thưởng mỗi giây còn lại (`Standard` ×1.0, `TimeBonus` ×1.5) |
| `OptimalStepBonus` | `300` | Thưởng giải bằng hoặc ít hơn `OptimalStepCount` do BFS tìm ra |
| `LaserPenaltySeconds` | `10.0` | Số giây bị trừ khi chạm tia Laser đang bật |
| `LaserPenaltyScore` | `150` | Số điểm bị trừ khi chạm tia Laser |
| `LaserHitCooldownSeconds` | `1.5` | Thời gian miễn nhiễm phạt Laser liên tiếp |
| `DroneCatchPenaltySeconds` | `15.0` | Số giây bị trừ khi lọt vào bán kính bắt của Drone |
| `DroneCatchPenaltyScore` | `200` | Số điểm bị trừ khi bị Drone bắt |
| `DroneHitCooldownSeconds` | `2.0` | Thời gian miễn nhiễm phạt Drone liên tiếp |
| `HintPenaltyScore` | `50` | Điểm bị trừ mỗi lần bấm phím gợi ý (`HintCommand`) |

---

## 3. Đặc tả 4 Use Case cốt lõi (Phần TV1)

### UC-01: Chọn màn chơi & Khởi tạo phiên chơi (`MainMenu -> Playing`)
- **Actor**: Người chơi (chọn màn tại `MainMenuController`, chuyển cảnh sang `GameplayController`).
- **Tiền điều kiện**: `GameSession` ở trạng thái `MainMenu`; danh sách `LV01`..`LV10` nạp thành công từ `ILevelRepository`.
- **Luồng chính**:
  1. Người chơi chọn `LVxx` trên `Scene_MainMenu`, `GameLaunchContext.PrepareNewLevel(levelId)` lưu cấu hình rồi tải `Scene_Gameplay`.
  2. `GameplayController.StartLevel(levelId)` dựng không gian 3D bằng `LevelSceneBuilder` và gọi `GameSession.StartLevel(levelId)` để nạp `LevelDataDto` / `GameConfigDto`, khởi tạo `RoomLevel`, `RuleEngine`, tính `OptimalStepCount` bằng `PuzzleHintSolver` và sinh danh sách `SecurityDrone` từ `DroneConfigDto`.
  3. `GameStateMachine.TryTransitionTo(GameStateType.Playing)` chuyển trạng thái và phát `OnGameStateChanged(Playing)` tới các `IHudObserver`.
  4. `SyncFullHudSnapshot()` đồng bộ đồng hồ, điểm, hình các cột và kho thẻ từ lên HUD.
- **Luồng ngoại lệ**: Nếu `ILevelRepository == null` ném `InvalidOperationException`; nếu `levelId` rỗng ném `ArgumentException`; nếu `levelData == null` ném `ArgumentNullException`.

### UC-02: Vòng lặp mô phỏng, Tương tác ATM & Gợi ý (`Playing`)
- **Actor**: Người chơi & Hệ thống thời gian thực (`FixedUpdate(deltaTime)`).
- **Tiền điều kiện**: Trạng thái hiện tại là `Playing`, `_currentLevel != null`.
- **Luồng chính**:
  1. `RuleEngine.TickTimer(deltaTime)` giảm `RemainingTime` và giảm hai bộ đếm cooldown Laser/Drone; phát `OnTimerChanged`.
  2. `RoomLevel.UpdateEntities(deltaTime)` cập nhật chu kỳ Laser và thiết bị.
  3. Mỗi `SecurityDrone.Update(deltaTime, playerPos)` chạy chiến lược `IDroneAIStrategy` (dùng `AStarPathfinder`) và cập nhật `DroneFsm`.
  4. `CollisionDetector.EvaluateFrame` kiểm tra nhặt thẻ từ, ATM gần nhất trong vùng kích hoạt, tia Laser và cửa mở khóa.
  5. `InteractCommand.Execute()` và `HintCommand.Execute()` kiểm tra `IInputProvider.IsActionPressed(...)`:
     - Bấm Interact (`E`/`F`): gọi `TryInteract()`, phát `AudioEventType`, cập nhật `StepCount` (nếu xoay cột), phát `OnShapeChanged`, mở cửa + phát `OnDoorUnlocked` nếu mọi cột khớp đáp án.
     - Bấm Hint (`H`/`G`): gọi `RequestHint()`, trừ `HintPenaltyScore` (kẹp `>= 0`), phát `OnHintProvided`.
- **Luồng thay thế**: Nếu `RemainingTime <= 0` (do đếm ngược hoặc dính phạt Laser/Drone), gọi `TriggerGameOver()`; nếu chạm cửa đã mở khóa (`frame.EnteredUnlockedDoor`), gọi `TriggerVictory()`.

### UC-03: Tạm dừng, Hoán đổi Chiến lược, Cài đặt & Save/Load (`Playing <-> Paused`)
- **Actor**: Người chơi.
- **Tiền điều kiện**: Đang ở `Playing` hoặc `Paused`.
- **Luồng chính**:
  1. Nhấn `Pause` (`Esc`): `PauseCommand` gọi `GameSession.TogglePause()`.
  2. Ở trạng thái `Paused`, `PausedState.Update` không làm gì nên thời gian, Drone và Laser đóng băng hoàn toàn.
  3. Trên `PauseOverlay` / `SettingsOverlay` của `HudView`, người chơi có thể:
     - Đổi `IDroneAIStrategy` (`EasyPatrolStrategy` ↔ `HardChaseStrategy`) qua `GameSession.SetAllDronesStrategy`.
     - Đổi `IScoringStrategy` (`StandardScoringStrategy` ↔ `TimeBonusScoringStrategy`) qua `GameSession.SetScoringStrategy`.
     - Chỉnh âm lượng BGM/SFX/Mute (`AudioManager`) và đổi phím `Interact` / `Hint` / `Pause` (`UnityInputAdapter.RebindKey`).
     - Lưu (`GameSession.SaveGame(slotName)`) hoặc Tải (`GameSession.LoadGame(slotName)`). Trên tầng Unity, `SaveSlotRegistry` & `SaveSlotMenuModal` bọc ngoài `JsonSaveManager` để hỗ trợ **không giới hạn slot lưu đặt tên tùy ý** (song song tệp `<slot>.json` + `<slot>.meta.json`) cùng kênh tự động lưu **`autosave`** (trong khi Unit Test Core vẫn dùng trực tiếp tên slot bất kỳ như `"save_slot_1"`).
- **Luồng ngoại lệ**: Gọi `SaveGame` khi `_saveStorage == null` hoặc chưa bắt đầu màn chơi sẽ ném `InvalidOperationException`.

### UC-04: Kết thúc màn chơi (`Victory` / `GameOver`) & Ghi điểm cao
- **Actor**: Hệ thống & Người chơi.
- **Tiền điều kiện**: `EnteredUnlockedDoor == true` (thắng) hoặc `RemainingTime <= 0` (thua).
- **Luồng chính**:
  1. Nếu **Victory**: `RuleEngine.FinalizeVictoryScore(_optimalStepCount)` cộng điểm theo `IScoringStrategy` hiện hành; lưu `HighScoreEntryDto` vào `IHighScoreStorage` (nếu có); chuyển sang `VictoryState` và phát `AudioEventType.Victory`.
  2. Nếu **GameOver**: chuyển sang `GameOverState` và phát `AudioEventType.GameOver`.
  3. Người chơi chọn chơi màn kế tiếp, chơi lại màn hiện tại hoặc quay về `MainMenu`.

---

## 4. Thuật toán 1: Tìm đường `AStarPathfinder` (Heuristic Manhattan + Min-Heap)

### 4.1. Đặc tả & Giả mã chuẩn khớp mã nguồn (`src/EscapeRoom.Core/AI/AStarPathfinder.cs`)
Thuật toán tìm đường ngắn nhất trên lưới 4 hướng (`CardinalOffsets`: `(±1, 0)`, `(0, ±1)`) thông qua giao diện `IRoomGrid` (hoàn toàn không phụ thuộc lớp `RoomGrid` cụ thể của TV2).

```text
FUNCTION FindPath(grid: IRoomGrid, start: GridCoord, goal: GridCoord) -> List<GridCoord>:
    IF grid == null THEN THROW ArgumentNullException
    IF NOT grid.IsInBounds(start) OR NOT grid.IsInBounds(goal)
       OR NOT grid.IsWalkable(start) OR NOT grid.IsWalkable(goal) THEN
        RETURN []
    IF start == goal THEN
        RETURN [start]

    openQueue <- new BinaryMinHeap()
    cameFrom  <- empty Dictionary<GridCoord, GridCoord>
    gScore    <- { start: 0 }
    closedSet <- empty HashSet<GridCoord>

    openQueue.Enqueue(start, ManhattanDistance(start, goal))

    WHILE openQueue.Count > 0 DO
        current <- openQueue.Dequeue()
        IF NOT closedSet.Add(current) THEN
            CONTINUE                        // Bỏ qua bản sao cũ có fScore cao hơn trong heap

        IF current == goal THEN
            RETURN ReconstructPath(cameFrom, current)

        currentG <- gScore[current]
        FOR EACH offset IN [(1,0), (-1,0), (0,1), (0,-1)] DO
            neighbor <- GridCoord(current.X + offset.X, current.Z + offset.Z)
            IF NOT grid.IsWalkable(neighbor) OR neighbor IN closedSet THEN
                CONTINUE

            tentativeG <- currentG + 1
            IF neighbor IN gScore AND tentativeG >= gScore[neighbor] THEN
                CONTINUE

            cameFrom[neighbor] <- current
            gScore[neighbor]   <- tentativeG
            fScore <- tentativeG + ManhattanDistance(neighbor, goal)
            openQueue.Enqueue(neighbor, fScore)

    RETURN []                               // Đường bị chặn kín
```

### 4.2. Độ phức tạp & Tính đúng đắn
- **Tính chấp nhận được (Admissible) & Nhất quán (Consistent)**: Trên lưới 4 hướng chi phí mỗi bước bằng `1`, khoảng cách Manhattan $h(n) = |x_n - x_{\text{goal}}| + |z_n - z_{\text{goal}}|$ luôn thỏa $h(n) \le c(n, n') + h(n') = 1 + h(n')$ và $h(\text{goal}) = 0$, nên đường đi trả về luôn tối ưu ngắn nhất.
- **Độ phức tạp thời gian**: Gọi $V = \text{Width} \times \text{Height}$ là số ô lưới và $E \le 4V$ là số cạnh kề 4 hướng. Nhờ hàng đợi ưu tiên nhị phân tự cài `MinHeap` (`SiftUp` / `SiftDown` $O(\log V)$), thời gian chạy là **$O((V + E)\log V) = O(V \log V)$**.
- **Độ phức tạp bộ nhớ**: $O(V)$ cho `cameFrom`, `gScore`, `closedSet` và các phần tử trong `openQueue`.
- **Xử lý ca biên**: `grid == null`, `start`/`goal` ngoài biên, `start`/`goal` nằm trên ô tường/vật cản, `start == goal` (trả về `[start]`), đường đi bị cô lập hoàn toàn (trả về mảng rỗng `Array.Empty<GridCoord>()`), và `MinHeap.Dequeue()` trên heap rỗng (ném `InvalidOperationException`).

---

## 5. Thuật toán 2: Máy trạng thái & Chiến lược AI `SecurityDrone`

### 5.1. Bảng chuyển trạng thái `DroneFsm` (`src/EscapeRoom.Core/AI/DroneFsm.cs`)
`DroneFsm` kiểm soát hợp lệ 4 trạng thái bằng `TransitionTable` (không dùng `if-else` lồng nhau):

| Trạng thái hiện tại | Tập trạng thái đích hợp lệ (`TransitionTable`) | Chuyển trạng thái bị chặn (ví dụ) |
| :--- | :--- | :--- |
| `Patrol` | `{ Alert }` | Cấm nhảy cóc `Patrol -> Chase`, `Patrol -> Return` |
| `Alert` | `{ Chase, Return, Patrol }` | - |
| `Chase` | `{ Return, Alert }` | Cấm nhảy trực tiếp `Chase -> Patrol` |
| `Return` | `{ Patrol, Alert }` | Cấm nhảy trực tiếp `Return -> Chase` |

> **Xử lý an toàn trong `SecurityDrone.Update`**: Nếu chiến lược chuyển trực tiếp từ `Chase` về `Patrol` trong 1 bước `deltaTime` lớn (khi người chơi thoát tầm và Drone đã ở ngay `HomePosition = Waypoints[0]`), `SecurityDrone` tự chèn bước trung gian `_fsm.TryTransitionTo(DroneStateType.Return)` trước khi chuyển sang `Patrol` (`BUG-TV1-02`).

### 5.2. Template Method `DroneAIStrategyBase` & Chiến lược hoán đổi (`Easy` vs `Hard`)
`DroneAIStrategyBase.ComputeNextPosition(context, grid, deltaTime)` đóng vai trò khung thuật toán cố định:
1. Gọi `EvaluateNextState(context)`:
   - Tính `inAlertRange = alertRadius > 0f && Vec3.DistanceXZ(currentPos, playerPos) <= alertRadius`.
   - Tính `isAtHome = Vec3.DistanceXZ(currentPos, Waypoints[0]) <= 0.12f` (`ArrivalTolerance`).
   - ỦY quyền cho 2 hook trừu tượng:
     - `EasyPatrolStrategy`: ở `Alert` vẫn giữ nguyên `Alert` (đứng yên cảnh báo, không đuổi); nếu đang `Chase` (vừa bị hoán đổi từ Hard sang Easy) thì chuyển `Return`.
     - `HardChaseStrategy`: ở `Alert` khi `inAlertRange == true` lập tức leo thang lên `Chase`; khi `Chase` nhân tốc độ với `ChaseSpeedMultiplier = 1.15f`.
2. Nếu trạng thái thay đổi hợp lệ theo `DroneFsm.IsValidTransition`, cập nhật `context.CurrentState` và đặt lại `context.StateTimer = 0f`; ngược lại cộng dồn `StateTimer += deltaTime`.
3. Xác định đích di chuyển `ResolveMovementTarget`:
   - `Alert`: đứng tại chỗ (`CurrentPosition`).
   - `Chase`: gọi `AStarPathfinder.FindPath` tới `PlayerPosition` với `allowDirectFallback: false` (nếu A* không tìm được đường đi vòng, đứng chờ thay vì đi xuyên tường).
   - `Patrol` / `Return`: gọi `AStarPathfinder.FindPath` tới waypoint hiện tại hoặc `HomePosition`, `allowDirectFallback: true`.
4. Di chuyển trên mặt phẳng XZ tối đa `GetEffectiveSpeed(context) * deltaTime`, sau đó cập nhật `CurrentWaypointIndex` (vòng tròn `% Waypoints.Count`) hoặc trả `Return -> Patrol` khi về tới nhà.
5. Khi `DroneFsm` vào `Alert` hoặc `Chase`, `SecurityDrone.OnFsmStateChanged` duyệt bản sao snapshot `_audioObservers.ToArray()` để phát `AudioEventType.DroneAlert` an toàn ngay cả khi Observer tự hủy trong callback.

---

## 6. Ghi chú chuẩn bị Vấn đáp phần TV1 ($\Delta$ Nhiễu loạn & $W$ Đánh đổi Pattern)

### 6.1. Kịch bản $\Delta$ (Mở rộng / Nhiễu loạn trực tiếp trên code)
1. **Live OCP 3 phút - Thêm chiến lược Drone mới không sửa `SecurityDrone`**:
   - Tạo lớp `AggressivePatrolStrategy : DroneAIStrategyBase` override `EvaluateAlert`, `EvaluateChase`, `GetEffectiveSpeed` (ví dụ tốc độ tuần tra `1.3x` và truy đuổi ngay khi phát hiện), rồi truyền vào `session.SetAllDronesStrategy(new AggressivePatrolStrategy())` - không cần sửa bất kỳ dòng nào trong `SecurityDrone` hay `GameSession`.
2. **Thay đổi hệ số cân bằng game ngoài code**:
   - Sửa `src/EscapeRoom.Data/Config/config.json` (ví dụ tăng `DroneCatchPenaltySeconds` hoặc `HintPenaltyScore`), chạy lại `sync-to-unity.ps1` mà không cần biên dịch lại `EscapeRoom.Core.dll`.
3. **Thay đổi chiến lược tính điểm tại runtime**:
   - Đổi `Standard` ↔ `TimeBonus` qua `GameSession.SetScoringStrategy(...)` hoặc nút trên `PauseOverlay` (`HudView`) -> ảnh hưởng trực tiếp phép tính ở `TriggerVictory()`.

### 6.2. Kịch bản $W$ (Đánh đổi Design Pattern & Kiến trúc)
| Pattern / Quyết định | Phương án thay thế đơn giản | Lý do chọn kiến trúc hiện tại (Trade-off) |
| :--- | :--- | :--- |
| **State Pattern** (`GameStateMachine` + `TransitionTable`) | Biến `enum` + `switch-case` khổng lồ trong `GameSession.FixedUpdate` | Tách hành vi từng pha (`PlayingState` vs `PausedState`), chặn chuyển trạng thái sai luật tại một bảng tập trung; đánh đổi là thêm 5 lớp trạng thái nhỏ. |
| **Command Pattern** (`InteractCommand`, `HintCommand`, `PauseCommand`) | Gọi thẳng `Input.GetKeyDown` trong `GameSession` | Tách Core khỏi Unity Input System (`0% UnityEngine`), test được toàn bộ vòng lặp game bằng `MockInputProvider` trong xUnit và đổi phím động lúc chạy. |
| **Strategy + Template Method** (`DroneAIStrategyBase` + `Easy`/`Hard`) | Tạo 2 lớp con `EasySecurityDrone` / `HardSecurityDrone` kế thừa `SecurityDrone` | Cho phép hoán đổi độ khó Drone ngay giữa ván chơi (`SetStrategy`) mà không phải hủy và tạo lại đối tượng/Observer hay nhân đôi logic A* + di chuyển. |
| **Snapshot-safe Observer** (`_hudObservers.ToArray()`, `_audioObservers.ToArray()`) | Dùng `foreach` trực tiếp trên `List<T>` hoặc C# `event` thô | Chống lỗi `InvalidOperationException: Collection was modified` khi thực thể/UI gọi `Unsubscribe*` ngay trong lúc nhận thông báo; chi phí copy mảng nhỏ theo số Observer là không đáng kể. |
