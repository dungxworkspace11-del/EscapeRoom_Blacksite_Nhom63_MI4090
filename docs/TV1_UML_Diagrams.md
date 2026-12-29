# Hệ thống Sơ đồ UML 2.5 & Kiến trúc 3 tầng — Phần TV1 (`BTL_OOP_Nhom63_BLACKSITE09`)

> [!NOTE]
> Toàn bộ tên lớp, giao diện, enum, thuộc tính, phương thức và luồng gọi trong tài liệu này khớp **100%** với mã nguồn thực tế trên nhánh hiện tại. Phần TV1 bao phủ đầy đủ các phân hệ `States`, `Commands`, `Rules`, `AI`, cầu nối `UI` cùng các hợp đồng giao tiếp sang phân hệ TV2 (`CoreInterfaces.cs`, `RoomLevel`, `CollisionDetector`, `PuzzleHintSolver`, `EscapeRoom.Data`). Khi ghép hồ sơ tổng của nhóm, phần TV2 sẽ hợp nhất các lớp thực thể/thiết bị (`AtmDevice`, `LockedAtmDecorator`, `LinkedAtmDecorator`, `DoorLock`, `KeycardItem`, `LaserTrap`, `ShapeSlot`, `PuzzleDeviceFactory`, `VfxPool`, `Views/*`) vào cùng Class Diagram để đạt đủ tổng quy mô nhóm.

---

## 1. UML Class Diagram (Phân hệ TV1 & Hợp đồng giao tiếp TV2)

Sơ đồ dưới đây thể hiện đầy đủ 6 loại quan hệ UML 2.5:
- **Realization (`<|..`)**: Thực thi giao diện (`IGameState`, `ICommand`, `IDroneAIStrategy`, `IScoringStrategy`, `IHudObserver`, `IAudioObserver`, `IInputProvider`, `ILevelRepository`, `ISaveStorage`, `IHighScoreStorage`, `IRoomGrid`).
- **Generalization (`<|--`)**: Kế thừa lớp trừu tượng (`GameStateBase`, `DroneAIStrategyBase`).
- **Composition (`*--`)**: Sở hữu vòng đời (`GameSession` sở hữu `GameStateMachine`, `RuleEngine`, `SecurityDrone`, các `ICommand`; `SecurityDrone` sở hữu `DroneFsm`; `DroneAIStrategyBase` sở hữu `AStarPathfinder`; `AStarPathfinder` sở hữu `MinHeap`).
- **Aggregation (`o--`)**: Tham chiếu tập hợp có thể tồn tại độc lập (`GameSession` giữ danh sách `IHudObserver`, `IAudioObserver`, `RoomLevel`; `SecurityDrone` giữ `IAudioObserver` và `IRoomGrid`).
- **Association (`-->`)**: Liên kết trực tiếp (`GameplayController` <-> `HudView`; `RuleEngine` -> `ScoreCalculator`).
- **Dependency (`..>`)**: Phụ thuộc tham số/kết quả tức thời (`AStarPathfinder ..> IRoomGrid`, `GameSession ..> CollisionDetector`, `GameSession ..> PuzzleHintSolver`).

```mermaid
classDiagram
    direction TB

    class IGameState {
        <<interface>>
        +GameStateType StateType
        +Enter() void
        +Update(float deltaTime) void
        +Exit() void
    }

    class GameStateBase {
        <<abstract>>
        -GameStateType _stateType
        #GameStateBase(GameStateType stateType)
        +GameStateType StateType
        +Enter() void
        +Update(float deltaTime) void
        +Exit() void
    }

    class MainMenuState {
        +MainMenuState()
    }
    class PlayingState {
        -Action~float~ _onUpdate
        +PlayingState(Action~float~ onUpdate)
        +Update(float deltaTime) void
    }
    class PausedState {
        +PausedState()
    }
    class VictoryState {
        +VictoryState()
    }
    class GameOverState {
        +GameOverState()
    }

    class GameStateMachine {
        -IReadOnlyDictionary~GameStateType, HashSet~GameStateType~~ TransitionTable$
        -Dictionary~GameStateType, IGameState~ _states
        -IGameState _currentState
        +GameStateType CurrentStateType
        +IGameState CurrentState
        +event Action~GameStateType~ StateChanged
        +CanTransitionTo(GameStateType nextState) bool
        +TryTransitionTo(GameStateType nextState) bool
        +TransitionTo(GameStateType nextState) void
        +Update(float deltaTime) void
    }

    class ICommand {
        <<interface>>
        +Execute() void
    }

    class InteractCommand {
        -IInputProvider _inputProvider
        -GameSession _session
        +Execute() void
    }
    class HintCommand {
        -IInputProvider _inputProvider
        -GameSession _session
        +Execute() void
    }
    class PauseCommand {
        -IInputProvider _inputProvider
        -GameSession _session
        +Execute() void
    }

    class IScoringStrategy {
        <<interface>>
        +string StrategyName
        +CalculateClearScore(GameConfigDto config, float remainingTime, int stepCount, int optimalStepCount) int
    }
    class StandardScoringStrategy {
        +string StrategyName
        +CalculateClearScore(GameConfigDto config, float remainingTime, int stepCount, int optimalStepCount) int
    }
    class TimeBonusScoringStrategy {
        +string StrategyName
        +CalculateClearScore(GameConfigDto config, float remainingTime, int stepCount, int optimalStepCount) int
    }

    class ScoreCalculator {
        -int _score
        -IScoringStrategy _strategy
        +int Score
        +string StrategyName
        +SetStrategy(IScoringStrategy strategy) void
        +AddPoints(int points) int
        +ApplyPenalty(int penaltyPoints) int
        +AwardVictoryScore(GameConfigDto config, float remainingTime, int stepCount, int optimalStepCount) int
        +Reset(int initialScore) void
    }

    class RuleEngine {
        -ScoreCalculator _scoreCalculator
        -GameConfigDto _config
        -float _timeLimitSeconds
        -float _remainingTime
        -int _stepCount
        -float _laserCooldownRemaining
        -float _droneCooldownRemaining
        +float RemainingTime
        +int Score
        +int StepCount
        +bool IsTimeExpired
        +TickTimer(float deltaTime) float
        +ApplyTimePenalty(float penaltySeconds) float
        +ApplyScorePenalty(int penaltyPoints) int
        +TryApplyLaserHitPenalty() bool
        +TryApplyDroneCatchPenalty() bool
        +ApplyHintPenalty() int
        +IncrementStepCount() void
        +FinalizeVictoryScore(int optimalStepCount) int
        +RestoreState(float remainingTime, int score, int stepCount) void
    }

    class AStarPathfinder {
        -GridCoord[] CardinalOffsets$
        +ManhattanDistance(GridCoord a, GridCoord b)$ int
        +FindPath(IRoomGrid grid, GridCoord start, GridCoord goal) IReadOnlyList~GridCoord~
        -ReconstructPath(IReadOnlyDictionary~GridCoord, GridCoord~ cameFrom, GridCoord goal)$ IReadOnlyList~GridCoord~
    }

    class DroneFsm {
        -IReadOnlyDictionary~DroneStateType, HashSet~DroneStateType~~ TransitionTable$
        -DroneStateType _currentState
        +DroneStateType CurrentState
        +event Action~DroneStateType~ StateChanged
        +IsValidTransition(DroneStateType fromState, DroneStateType toState)$ bool
        +CanTransitionTo(DroneStateType nextState) bool
        +TryTransitionTo(DroneStateType nextState) bool
        +TransitionTo(DroneStateType nextState) void
        +ForceState(DroneStateType state) void
    }

    class IDroneAIStrategy {
        <<interface>>
        +DroneDifficulty Difficulty
        +ComputeNextPosition(DroneContextDto context, IRoomGrid grid, float deltaTime) Vec3
    }

    class DroneAIStrategyBase {
        <<abstract>>
        #float ArrivalTolerance$
        -DroneDifficulty _difficulty
        -AStarPathfinder _pathfinder
        +DroneDifficulty Difficulty
        +EvaluateNextState(DroneContextDto context) DroneStateType
        +ComputeNextPosition(DroneContextDto context, IRoomGrid grid, float deltaTime) Vec3
        #EvaluateAlert(bool inAlertRange, bool isAtHome)* DroneStateType
        #EvaluateChase(bool inAlertRange)* DroneStateType
        #GetEffectiveSpeed(DroneContextDto context) float
    }

    class EasyPatrolStrategy {
        #EvaluateAlert(bool inAlertRange, bool isAtHome) DroneStateType
        #EvaluateChase(bool inAlertRange) DroneStateType
    }

    class HardChaseStrategy {
        -float ChaseSpeedMultiplier$
        #EvaluateAlert(bool inAlertRange, bool isAtHome) DroneStateType
        #EvaluateChase(bool inAlertRange) DroneStateType
        #GetEffectiveSpeed(DroneContextDto context) float
    }

    class SecurityDrone {
        -string _id
        -IRoomGrid _grid
        -DroneFsm _fsm
        -List~Vec3~ _waypoints
        -List~IAudioObserver~ _audioObservers
        -IDroneAIStrategy _strategy
        -Vec3 _position
        +string Id
        +Vec3 Position
        +DroneStateType CurrentState
        +DroneDifficulty Difficulty
        +FromConfig(DroneConfigDto config, IRoomGrid grid, IDroneAIStrategy overrideStrategy)$ SecurityDrone
        +CreateStrategy(DroneDifficulty difficulty)$ IDroneAIStrategy
        +SubscribeAudioObserver(IAudioObserver observer) void
        +UnsubscribeAudioObserver(IAudioObserver observer) bool
        +SetStrategy(IDroneAIStrategy newStrategy) void
        +HasCaughtPlayer(Vec3 playerPosition) bool
        +Update(float deltaTime, Vec3 playerPosition) void
        +ExportSaveState() DroneSaveStateDto
        +RestoreFromSaveState(DroneSaveStateDto saveState) void
    }

    class GameSession {
        -IInputProvider _inputProvider
        -ILevelRepository _levelRepository
        -ISaveStorage _saveStorage
        -IHighScoreStorage _highScoreStorage
        -GameStateMachine _stateMachine
        -RuleEngine _ruleEngine
        -IScoringStrategy _scoringStrategy
        -RoomLevel _currentLevel
        -List~IHudObserver~ _hudObservers
        -List~IAudioObserver~ _audioObservers
        -List~SecurityDrone~ _drones
        +GameStateType CurrentStateType
        +float RemainingTime
        +int Score
        +int StepCount
        +string ScoringStrategyName
        +StartLevel(string levelId) bool
        +StartLevel(LevelDataDto levelData, GameConfigDto config) bool
        +Pause() bool
        +Resume() bool
        +TogglePause() bool
        +ReturnToMainMenu() bool
        +SetAllDronesStrategy(IDroneAIStrategy strategy) void
        +SetScoringStrategy(IScoringStrategy strategy) void
        +FixedUpdate(float deltaTime) void
        +TryInteract() bool
        +RequestHint() PuzzleHintResult
        +SaveGame(string slotName) void
        +LoadGame(string slotName) bool
    }

    class IInputProvider {
        <<interface>>
        +IsActionPressed(InputActionType action) bool
        +GetPlayerPosition() Vec3
        +RebindKey(InputActionType action, string newKeyName) void
        +GetBoundKeyName(InputActionType action) string
    }
    class IHudObserver {
        <<interface>>
        +OnTimerChanged(float remainingSeconds) void
        +OnScoreChanged(int newScore) void
        +OnShapeChanged(int slotIndex, ShapeType newShape) void
        +OnInventoryChanged(IReadOnlyList~string~ keycardIds) void
        +OnAtmProximityChanged(string atmId, bool isInRange, string promptMessage) void
        +OnHintProvided(string hintMessage) void
        +OnDoorUnlocked() void
        +OnGameStateChanged(GameStateType newState) void
    }
    class IAudioObserver {
        <<interface>>
        +OnPlayAudio(AudioEventType audioEvent) void
    }
    class IRoomGrid {
        <<interface>>
        +IsInBounds(GridCoord coord) bool
        +IsWalkable(GridCoord coord) bool
        +WorldToGrid(Vec3 worldPosition) GridCoord
        +GridToWorld(GridCoord coord) Vec3
    }
    class ILevelRepository {
        <<interface>>
    }
    class ISaveStorage {
        <<interface>>
    }
    class IHighScoreStorage {
        <<interface>>
    }
    class RoomLevel {
        <<TV2 Core>>
    }
    class CollisionDetector {
        <<TV2 Core>>
    }
    class PuzzleHintSolver {
        <<TV2 Core>>
    }

    class GameplayController {
        <<App Composition Root>>
        -GameSession _session
        -HudView _hudView
        +Session GameSession
        +OnGameStateChanged(GameStateType newState) void
        +OnAtmProximityChanged(string atmId, bool isInRange, string promptMessage) void
    }
    class HudView {
        <<App UI View>>
        -AudioManager _audioManager
        -UnityInputAdapter _inputAdapter
        +SetLevelHeader(string levelId, string levelName, bool hasNextLevel) void
        +SetStrategyLabels(string droneMode, string scoringName) void
        +OnGameStateChanged(GameStateType newState) void
    }

    IGameState <|.. GameStateBase : implements
    GameStateBase <|-- MainMenuState
    GameStateBase <|-- PlayingState
    GameStateBase <|-- PausedState
    GameStateBase <|-- VictoryState
    GameStateBase <|-- GameOverState
    GameStateMachine *-- "5" IGameState : manages

    ICommand <|.. InteractCommand
    ICommand <|.. HintCommand
    ICommand <|.. PauseCommand
    InteractCommand --> IInputProvider
    HintCommand --> IInputProvider
    PauseCommand --> IInputProvider

    IScoringStrategy <|.. StandardScoringStrategy
    IScoringStrategy <|.. TimeBonusScoringStrategy
    ScoreCalculator o-- IScoringStrategy
    RuleEngine *-- ScoreCalculator

    IDroneAIStrategy <|.. DroneAIStrategyBase
    DroneAIStrategyBase <|-- EasyPatrolStrategy
    DroneAIStrategyBase <|-- HardChaseStrategy
    DroneAIStrategyBase *-- AStarPathfinder
    AStarPathfinder ..> IRoomGrid : queries walkability

    SecurityDrone *-- DroneFsm
    SecurityDrone o-- IDroneAIStrategy
    SecurityDrone --> IRoomGrid
    SecurityDrone o-- IAudioObserver : notifies Alert/Chase

    GameSession *-- GameStateMachine
    GameSession *-- RuleEngine
    GameSession *-- "3" ICommand
    GameSession *-- "*" SecurityDrone
    GameSession o-- "*" IHudObserver
    GameSession o-- "*" IAudioObserver
    GameSession o-- RoomLevel
    GameSession --> IInputProvider
    GameSession --> ILevelRepository
    GameSession --> ISaveStorage
    GameSession --> IHighScoreStorage
    GameSession ..> CollisionDetector : evaluates frame
    GameSession ..> PuzzleHintSolver : computes optimal/hint

    IHudObserver <|.. GameplayController
    IHudObserver <|.. HudView
    GameplayController *-- GameSession
    GameplayController --> HudView : binds & subscribes events
```

---

## 2. State Machine Diagrams (2 Sơ đồ trạng thái động)

### 2.1. Vòng đời Trò chơi (`GameStateMachine`)
```mermaid
stateDiagram-v2
    [*] --> MainMenu : "GameStateMachine(states, MainMenu)"

    MainMenu --> Playing : "StartLevel() / LoadGame() [Level valid]"
    Playing --> Paused : "PauseCommand / Pause() [IsActionPressed(Pause)]"
    Paused --> Playing : "PauseCommand / Resume() [IsActionPressed(Pause)]"
    Paused --> MainMenu : "ReturnToMainMenu() / StartLevel() reset"

    Playing --> Victory : "TriggerVictory() [frame.EnteredUnlockedDoor == true]\n/ FinalizeVictoryScore + SaveHighScore + Audio(Victory)"
    Playing --> GameOver : "TriggerGameOver() [RemainingTime <= 0]\n/ Audio(GameOver)"
    Playing --> MainMenu : "ReturnToMainMenu()"

    Victory --> Playing : "StartLevel() / LoadGame()"
    Victory --> MainMenu : "ReturnToMainMenu()"

    GameOver --> Playing : "StartLevel() / LoadGame()"
    GameOver --> MainMenu : "ReturnToMainMenu()"
```

### 2.2. Máy trạng thái AI Security Drone (`DroneFsm` + `SecurityDrone`)
```mermaid
stateDiagram-v2
    [*] --> Patrol : "SecurityDrone(waypoints, strategy)"

    Patrol --> Alert : "[DistanceXZ(drone, player) <= AlertRadius]\n/ Audio(DroneAlert)"
    Alert --> Chase : "[HardChaseStrategy && inAlertRange]\n/ Speed * 1.15f + A* Chase + Audio(DroneAlert)"
    Alert --> Return : "[!inAlertRange && !isAtHome]"
    Alert --> Patrol : "[!inAlertRange && isAtHome]"

    Chase --> Return : "[!inAlertRange || swapped to EasyPatrolStrategy]"
    Chase --> Alert : "[DroneFsm allows Alert transition]"

    Return --> Alert : "[inAlertRange]\n/ Audio(DroneAlert)"
    Return --> Patrol : "[DistanceXZ(drone, homePos) <= 0.12f && !inAlertRange]"
```

---

## 3. Sequence Diagram: Chu kỳ `GameSession.FixedUpdate(dt)` & Tương tác Mở cửa

```mermaid
sequenceDiagram
    autonumber
    actor Player as Người chơi
    participant Ctrl as GameplayController
    participant Session as GameSession
    participant CmdP as PauseCommand
    participant GSM as GameStateMachine
    participant Rules as RuleEngine
    participant Level as RoomLevel
    participant Drone as SecurityDrone
    participant AStar as AStarPathfinder
    participant Col as CollisionDetector
    participant CmdI as InteractCommand
    participant HUD as IHudObserver
    participant Audio as IAudioObserver

    Ctrl->>Session: FixedUpdate(deltaTime)
    Session->>CmdP: Execute()
    CmdP-->>Session: [nếu Pause] TogglePause()

    Session->>GSM: Update(deltaTime)
    GSM->>Session: PlayingState -> OnPlayingUpdate(deltaTime)

    Session->>Rules: TickTimer(deltaTime)
    Rules-->>Session: RemainingTime
    Session->>HUD: OnTimerChanged(RemainingTime) [snapshot .ToArray()]

    alt RemainingTime <= 0
        Session->>GSM: TryTransitionTo(GameOver)
        Session->>Audio: OnPlayAudio(GameOver)
        Session->>HUD: OnGameStateChanged(GameOver)
    else Còn thời gian
        Session->>Level: UpdateEntities(deltaTime)
        loop Mỗi SecurityDrone trong _drones
            Session->>Drone: Update(deltaTime, playerPos)
            Drone->>AStar: FindPath(grid, startCell, goalCell)
            AStar-->>Drone: đường đi ngắn nhất GridCoord[]
            opt Vào trạng thái Alert hoặc Chase
                Drone->>Audio: OnPlayAudio(DroneAlert) [snapshot .ToArray()]
            end
        end

        Session->>Col: EvaluateFrame(level, prevPos, currPos)
        Col-->>Session: CollisionFrameResult

        opt Chạm Laser hoặc bị Drone bắt (hết cooldown)
            Session->>Rules: TryApplyLaserHitPenalty() / TryApplyDroneCatchPenalty()
            Session->>HUD: OnTimerChanged(...) & OnScoreChanged(...)
            Session->>Audio: OnPlayAudio(LaserHit / DroneAlert)
        end

        alt EnteredUnlockedDoor == true
            Session->>Rules: FinalizeVictoryScore(optimalStepCount)
            Session->>GSM: TryTransitionTo(Victory)
            Session->>Audio: OnPlayAudio(Victory)
            Session->>HUD: OnGameStateChanged(Victory)
        else Tiếp tục xử lý lệnh người chơi
            Player->>CmdI: bấm phím Interact (E/F)
            Session->>CmdI: Execute()
            CmdI->>Session: TryInteract()
            Session->>Level: InteractWithAtm(nearestAtmId)
            Level-->>Session: InteractionResult
            Session->>Audio: OnPlayAudio(result.AudioEvent)
            opt result.AffectedSlotIndices.Count > 0
                Session->>Rules: IncrementStepCount()
                Session->>HUD: OnShapeChanged(slotIndex, newShape)
            end
            opt Cửa vừa được mở khóa
                Session->>HUD: OnDoorUnlocked()
                Session->>Audio: OnPlayAudio(DoorUnlocked)
            end
        end
    end
```

---

## 4. Package Diagram 3 tầng (Chứng minh 0 Circular Dependency)

```mermaid
flowchart TB
    subgraph App["EscapeRoom.App (Unity 6000.3.29f1 URP)"]
        direction LR
        Bridge["Composition Root (Pha 5)\nGameplayController"]
        AppAdapters["UI, Adapters & Views (TV2)\nMainMenuController, HudView\nUnityInputAdapter, AudioManager\nLevelSceneBuilder, VfxPool, Views/*"]
    end

    subgraph Data["EscapeRoom.Data (netstandard2.1 + Newtonsoft.Json)"]
        DataImpl["JsonLevelLoader\nJsonSaveManager\nHighScoreBoard\nExceptions/*"]
    end

    subgraph Core["EscapeRoom.Core (netstandard2.1 - 0% UnityEngine)"]
        direction TB
        subgraph TV1Core["Phân hệ TV1"]
            States["States"]
            Commands["Commands"]
            Rules["Rules"]
            AI["AI"]
        end
        subgraph SharedCore["Hợp đồng & Kiểu dữ liệu chung"]
            Contracts["Interfaces (CoreInterfaces.cs)\nDTOs, Enums, Entities"]
        end
        subgraph TV2Core["Phân hệ TV2"]
            World["World"]
            Devices["Devices"]
            Collision["Collision"]
            Solver["Solver"]
        end

        States --> Contracts
        Commands --> Rules
        Commands --> Contracts
        AI --> Contracts
        Rules --> States
        Rules --> Commands
        Rules --> AI
        Rules --> World
        Rules --> Collision
        Rules --> Solver
        Rules --> Contracts
        World --> Devices
        World --> Contracts
        Devices --> Contracts
        Collision --> World
        Collision --> Devices
        Solver --> World
    end

    Bridge --> AppAdapters
    Bridge --> Rules
    Bridge --> AI
    Bridge --> DataImpl
    AppAdapters --> Contracts
    AppAdapters --> Core
    DataImpl --> Contracts
```

> **Xác nhận 0 Circular Dependency**: Mũi tên phụ thuộc chỉ đi một chiều từ `EscapeRoom.App -> {EscapeRoom.Data, EscapeRoom.Core}` và `EscapeRoom.Data -> EscapeRoom.Core`. Bên trong `EscapeRoom.Core`, `States`, `Commands`, `AI` chỉ phụ thuộc `Contracts` (riêng `Commands` gọi điều phối `GameSession`), không có phụ thuộc ngược từ `World`/`Devices`/`Collision`/`Solver`/`Interfaces` về `Rules` hay `AI`.
