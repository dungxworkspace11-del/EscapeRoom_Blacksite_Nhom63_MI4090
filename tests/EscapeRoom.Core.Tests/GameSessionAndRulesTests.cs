using System;
using System.IO;
using EscapeRoom.Core.DTOs;
using EscapeRoom.Core.Entities;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;
using EscapeRoom.Core.Rules;
using EscapeRoom.Core.Solver;
using EscapeRoom.Core.States;
using EscapeRoom.Core.Tests.Mocks;
using EscapeRoom.Data;
using Xunit;

namespace EscapeRoom.Core.Tests
{
    /// <summary>
    /// Kiểm thử State Machine, Command Pattern, bất biến RemainingTime/Score >= 0,
    /// Save/Load và tích hợp toàn luồng GameSession trên màn chơi JSON.
    /// </summary>
    public class GameSessionAndRulesTests
    {
        [Fact]
        public void GameStateMachine_FollowsValidLifecycle_AndRejectsInvalidTransitions()
        {
            IGameState[] states =
            {
                new MainMenuState(),
                new PlayingState(_ => { }),
                new PausedState(),
                new VictoryState(),
                new GameOverState()
            };

            GameStateMachine machine = new GameStateMachine(states, GameStateType.MainMenu);
            Assert.Equal(GameStateType.MainMenu, machine.CurrentStateType);
            Assert.IsType<MainMenuState>(machine.CurrentState);

            Assert.False(machine.TryTransitionTo(GameStateType.Paused));
            Assert.False(machine.TryTransitionTo(GameStateType.Victory));

            Assert.True(machine.TryTransitionTo(GameStateType.Playing));
            Assert.True(machine.TryTransitionTo(GameStateType.Paused));
            Assert.True(machine.TryTransitionTo(GameStateType.Playing));
            Assert.True(machine.TryTransitionTo(GameStateType.Victory));
            Assert.False(machine.TryTransitionTo(GameStateType.Paused));
        }

        [Fact]
        public void FixedUpdate_DeductsTime_FreezesWhenPaused_AndTriggersGameOverAtZero()
        {
            MockInputProvider input = new MockInputProvider();
            GameSession session = new GameSession(input);
            SpyHudObserver hudSpy = new SpyHudObserver();
            SpyAudioObserver audioSpy = new SpyAudioObserver();
            session.SubscribeHudObserver(hudSpy);
            session.SubscribeAudioObserver(audioSpy);

            LevelDataDto level = CreateSimpleLevel(timeLimit: 10f);
            Assert.True(session.StartLevel(level));
            Assert.Equal(GameStateType.Playing, session.CurrentStateType);

            session.FixedUpdate(2.5f);
            Assert.Equal(7.5f, session.RemainingTime, precision: 3);

            // Pause qua PauseCommand từ MockInputProvider
            input.EnqueueActionPress(InputActionType.Pause);
            session.FixedUpdate(5.0f);
            Assert.Equal(GameStateType.Paused, session.CurrentStateType);
            Assert.Equal(7.5f, session.RemainingTime, precision: 3);

            // Trong khi Paused, thời gian đóng băng hoàn toàn
            session.FixedUpdate(10.0f);
            Assert.Equal(7.5f, session.RemainingTime, precision: 3);

            // Resume qua PauseCommand
            input.EnqueueActionPress(InputActionType.Pause);
            session.FixedUpdate(1.5f);
            Assert.Equal(GameStateType.Playing, session.CurrentStateType);
            Assert.Equal(6.0f, session.RemainingTime, precision: 3);

            // Chạy vượt quá thời gian còn lại -> kẹp >= 0 và GameOver
            session.FixedUpdate(20.0f);
            Assert.Equal(0f, session.RemainingTime);
            Assert.Equal(GameStateType.GameOver, session.CurrentStateType);
            Assert.Contains(AudioEventType.GameOver, audioSpy.Events);
            Assert.Contains(GameStateType.GameOver, hudSpy.StateEvents);
        }

        [Fact]
        public void RuleEngineAndScoreCalculator_ClampInvariantsAtZero_AndSwapScoringStrategy()
        {
            GameConfigDto config = new GameConfigDto
            {
                BaseClearScore = 1000,
                TimeBonusPerSecond = 10,
                OptimalStepBonus = 300
            };

            RuleEngine rules = new RuleEngine(5f, config, initialScore: 100);
            rules.ApplyTimePenalty(12f);
            rules.ApplyScorePenalty(500);

            Assert.Equal(0f, rules.RemainingTime);
            Assert.Equal(0, rules.Score);

            // Khôi phục dữ liệu âm vẫn kẹp về >= 0
            rules.RestoreState(-25f, -999, -3);
            Assert.Equal(0f, rules.RemainingTime);
            Assert.Equal(0, rules.Score);
            Assert.Equal(0, rules.StepCount);

            // Hoán đổi Strategy tính điểm
            ScoreCalculator calc = rules.ScoreCalculator;
            int standard = calc.AwardVictoryScore(config, remainingTime: 20f, stepCount: 2, optimalStepCount: 3);
            Assert.Equal(1000 + 200 + 300, standard);

            calc.Reset();
            calc.SetStrategy(new TimeBonusScoringStrategy());
            int speedrun = calc.AwardVictoryScore(config, remainingTime: 20f, stepCount: 2, optimalStepCount: 3);
            Assert.Equal(1000 + 300 + 300, speedrun);
        }

        [Fact]
        public void SaveAndLoadGame_WithMockSaveStorage_RestoresLevelDronesAndInvariants()
        {
            MockInputProvider input = new MockInputProvider();
            MockSaveStorage saveStorage = new MockSaveStorage();
            GameSession session = new GameSession(input, saveStorage: saveStorage);
            SpyHudObserver hudSpy = new SpyHudObserver();
            session.SubscribeHudObserver(hudSpy);

            LevelDataDto level = CreateSimpleLevel(timeLimit: 60f);
            session.StartLevel(level);

            input.PlayerPosition = new Vec3(2.0f, 0f, 2.0f);
            session.FixedUpdate(5.0f);
            input.EnqueueActionPress(InputActionType.Interact);
            session.FixedUpdate(0.1f);

            session.SaveGame("slot_test");
            Assert.True(saveStorage.Exists("slot_test"));

            // Giả lập dữ liệu bị hỏng có giá trị âm và kiểm tra RestoreState tự kẹp >= 0
            GameSaveDto corrupted = saveStorage.Load("slot_test");
            corrupted.RemainingTime = -10f;
            corrupted.Score = -50;
            saveStorage.Save("slot_corrupted", corrupted);

            Assert.True(session.LoadGame("slot_corrupted"));
            Assert.Equal(0f, session.RemainingTime);
            Assert.Equal(0, session.Score);
            Assert.Equal(GameStateType.Playing, session.CurrentStateType);
        }

        [Fact]
        public void Integration_Level10_CommandsKeycardsAtmsHintAndVictoryFlow()
        {
            string baseDir = AppContext.BaseDirectory;
            JsonLevelLoader levelLoader = new JsonLevelLoader(
                Path.Combine(baseDir, "Levels"),
                Path.Combine(baseDir, "Config", "config.json"));
            MockInputProvider input = new MockInputProvider();
            MockSaveStorage saveStorage = new MockSaveStorage();
            SpyHudObserver hudSpy = new SpyHudObserver();
            SpyAudioObserver audioSpy = new SpyAudioObserver();

            GameSession session = new GameSession(input, levelLoader, saveStorage);
            session.SubscribeHudObserver(hudSpy);
            session.SubscribeAudioObserver(audioSpy);

            Assert.True(session.StartLevel("LV10"));
            LevelDataDto lv10 = levelLoader.LoadLevel("LV10");
            input.PlayerPosition = lv10.PlayerSpawn.ToVec3();

            // Xin gợi ý qua HintCommand -> trừ điểm không âm & phát thông báo
            input.EnqueueActionPress(InputActionType.Hint);
            session.FixedUpdate(0.05f);
            Assert.Single(hudSpy.HintEvents);
            Assert.True(session.Score >= 0);

            // Nhặt toàn bộ thẻ từ theo tọa độ thực trong level_10.json
            foreach (KeycardConfigDto keycard in lv10.Keycards)
            {
                input.PlayerPosition = keycard.Position.ToVec3();
                session.FixedUpdate(0.05f);
            }

            Assert.Contains(AudioEventType.KeycardPickup, audioSpy.Events);

            // Giải mã theo đúng chuỗi tối ưu từ PuzzleHintSolver (bằng InteractCommand)
            PuzzleHintSolver solver = new PuzzleHintSolver();
            PuzzleHintResult plan = solver.SolveForLevel(session.CurrentLevel, ignoreLockedState: true);
            Assert.True(plan.IsSolvable);

            foreach (string atmId in plan.AtmSequence)
            {
                Vec3 atmPos = session.CurrentLevel.GetAtmEntityById(atmId).Position;
                input.PlayerPosition = atmPos;
                session.FixedUpdate(0.05f);

                if (session.CurrentLevel.GetAtmById(atmId).IsLocked)
                {
                    input.EnqueueActionPress(InputActionType.Interact);
                    session.FixedUpdate(0.05f);
                }

                input.EnqueueActionPress(InputActionType.Interact);
                session.FixedUpdate(0.05f);
            }

            Assert.True(session.CurrentLevel.Door.IsUnlocked);
            Assert.Equal(1, hudSpy.DoorUnlockedCount);
            Assert.Contains(AudioEventType.DoorUnlocked, audioSpy.Events);

            // Bước qua cửa mở khóa -> Victory
            input.PlayerPosition = lv10.DoorPosition.ToVec3();
            session.FixedUpdate(0.05f);

            Assert.Equal(GameStateType.Victory, session.CurrentStateType);
            Assert.True(session.Score > 0);
            Assert.Contains(AudioEventType.Victory, audioSpy.Events);
        }

        [Fact]
        public void GameSession_LaserAndDronePenalties_EnforceCooldown_AndTriggerGameOverOnExpiry()
        {
            MockInputProvider input = new MockInputProvider();
            SpyAudioObserver audioSpy = new SpyAudioObserver();
            GameSession session = new GameSession(input);
            session.SubscribeAudioObserver(audioSpy);

            LevelDataDto level = CreateSimpleLevel(timeLimit: 25f);
            level.Lasers.Add(new LaserConfigDto
            {
                Id = "LASER_TEST",
                Position = new Vec3Dto(3.0f, 1.0f, 3.0f),
                Size = new Vec3Dto(2.0f, 2.5f, 2.0f),
                ActiveDuration = 5.0f,
                InactiveDuration = 1.0f,
                InitialPhaseOffset = 0.0f
            });
            level.Drones.Add(new DroneConfigDto
            {
                Id = "DRONE_TEST",
                Difficulty = DroneDifficulty.Easy,
                Speed = 0f,
                AlertRadius = 4.0f,
                CatchRadius = 1.5f,
                Waypoints = { new Vec3Dto(5.0f, 0.2f, 5.0f) }
            });

            GameConfigDto config = new GameConfigDto
            {
                LaserPenaltySeconds = 8f,
                LaserPenaltyScore = 100,
                LaserHitCooldownSeconds = 2.0f,
                DroneCatchPenaltySeconds = 12f,
                DroneCatchPenaltyScore = 150,
                DroneHitCooldownSeconds = 2.0f
            };

            session.StartLevel(level, config);

            // Chạm Laser -> trừ 8s và kẹp score >= 0
            input.PlayerPosition = new Vec3(3.0f, 0.5f, 3.0f);
            session.FixedUpdate(0.5f);
            Assert.Equal(16.5f, session.RemainingTime, precision: 3);
            Assert.Equal(0, session.Score);
            Assert.Contains(AudioEventType.LaserHit, audioSpy.Events);

            // Ngay trong cooldown -> không trừ phạt Laser lần 2
            session.FixedUpdate(0.5f);
            Assert.Equal(16.0f, session.RemainingTime, precision: 3);

            // Chạm Drone -> trừ 12s -> còn 4s
            input.PlayerPosition = new Vec3(5.0f, 0.2f, 5.0f);
            session.FixedUpdate(0.5f);
            Assert.Equal(3.5f, session.RemainingTime, precision: 3);
            Assert.Contains(AudioEventType.DroneAlert, audioSpy.Events);

            // Hết cooldown Drone -> chạm lại Drone -> tụt về 0s -> GameOver
            session.FixedUpdate(2.1f);
            session.FixedUpdate(0.1f);
            Assert.Equal(0f, session.RemainingTime);
            Assert.Equal(GameStateType.GameOver, session.CurrentStateType);
        }

        [Fact]
        public void GameSession_SaveAndLoad_PreservesDronePositionStateAndHighScoreOnVictory()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "EscapeRoom_GoalTests_" + Guid.NewGuid().ToString("N"));
            try
            {
                string highScorePath = Path.Combine(tempDir, "highscore.json");
                MockInputProvider input = new MockInputProvider();
                MockSaveStorage saveStorage = new MockSaveStorage();
                HighScoreBoard highScoreBoard = new HighScoreBoard(highScorePath);

                GameSession session = new GameSession(
                    input,
                    saveStorage: saveStorage,
                    highScoreStorage: highScoreBoard);
                session.PlayerName = "TV1_Tester";

                LevelDataDto level = CreateSimpleLevel(timeLimit: 80f);
                level.Drones.Add(new DroneConfigDto
                {
                    Id = "DRONE_01",
                    Difficulty = DroneDifficulty.Hard,
                    Speed = 2.0f,
                    AlertRadius = 5.0f,
                    CatchRadius = 0.8f,
                    Waypoints =
                    {
                        new Vec3Dto(1.5f, 0f, 1.5f),
                        new Vec3Dto(4.5f, 0f, 1.5f)
                    }
                });

                session.StartLevel(level);
                input.PlayerPosition = new Vec3(2.0f, 0f, 2.0f);
                session.FixedUpdate(0.4f);
                session.FixedUpdate(0.4f);

                Vec3 dronePosBeforeSave = session.Drones[0].Position;
                DroneStateType droneStateBeforeSave = session.Drones[0].CurrentState;
                session.SaveGame("slot_full");

                // Tiến thêm và thay đổi vị trí rồi Load lại đúng snapshot đã lưu
                session.FixedUpdate(1.0f);
                Assert.True(session.LoadGame("slot_full"));
                Assert.Equal(dronePosBeforeSave, session.Drones[0].Position);
                Assert.Equal(droneStateBeforeSave, session.Drones[0].CurrentState);

                // Giải ATM và về đích -> lưu điểm cao vào HighScoreBoard
                input.PlayerPosition = new Vec3(2.0f, 0f, 2.0f);
                session.FixedUpdate(0.05f);
                input.EnqueueActionPress(InputActionType.Interact);
                session.FixedUpdate(0.05f);

                Assert.True(session.CurrentLevel.Door.IsUnlocked);
                input.PlayerPosition = new Vec3(4.5f, 1.25f, 5.5f);
                session.FixedUpdate(0.05f);

                Assert.Equal(GameStateType.Victory, session.CurrentStateType);
                var highScores = highScoreBoard.LoadAll();
                Assert.Single(highScores);
                Assert.Equal("TV1_Tester", highScores[0].PlayerName);
                Assert.Equal("LV_TEST", highScores[0].LevelId);
                Assert.True(highScores[0].Score > 0);
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, recursive: true);
                }
            }
        }

        [Fact]
        public void GameSession_WorksIndependentlyWithMockLevelRepositoryAndMockHighScoreStorage()
        {
            LevelDataDto mockLevel = CreateSimpleLevel(timeLimit: 40f);
            GameConfigDto mockConfig = new GameConfigDto
            {
                BaseClearScore = 500,
                TimeBonusPerSecond = 5,
                OptimalStepBonus = 100
            };

            MockInputProvider input = new MockInputProvider();
            MockLevelRepository levelRepo = new MockLevelRepository(mockConfig, mockLevel);
            MockSaveStorage saveStorage = new MockSaveStorage();
            MockHighScoreStorage highScoreStorage = new MockHighScoreStorage();

            GameSession session = new GameSession(input, levelRepo, saveStorage, highScoreStorage);
            Assert.True(session.StartLevel("LV_TEST"));

            input.PlayerPosition = new Vec3(2.0f, 0f, 2.0f);
            session.FixedUpdate(0.05f);
            input.EnqueueActionPress(InputActionType.Interact);
            session.FixedUpdate(0.05f);
            input.EnqueueActionPress(InputActionType.Interact);
            session.FixedUpdate(0.05f);

            Assert.True(session.CurrentLevel.Door.IsUnlocked);
            input.PlayerPosition = new Vec3(4.5f, 1.25f, 5.5f);
            session.FixedUpdate(0.05f);

            Assert.Equal(GameStateType.Victory, session.CurrentStateType);
            Assert.Single(highScoreStorage.LoadAll());
        }

        [Fact]
        public void GameSession_SetScoringStrategy_PersistsAcrossStartLevel_AndAffectsVictoryScore()
        {
            LevelDataDto mockLevel = CreateSimpleLevel(timeLimit: 30f);
            GameConfigDto mockConfig = new GameConfigDto
            {
                BaseClearScore = 1000,
                TimeBonusPerSecond = 10,
                OptimalStepBonus = 0
            };

            MockInputProvider input = new MockInputProvider();
            MockLevelRepository levelRepo = new MockLevelRepository(mockConfig, mockLevel);
            GameSession session = new GameSession(input, levelRepo);
            session.SetScoringStrategy(new TimeBonusScoringStrategy());

            session.StartLevel("LV_TEST");
            Assert.Equal(nameof(TimeBonusScoringStrategy), session.ScoringStrategyName);

            input.PlayerPosition = new Vec3(2.0f, 0f, 2.0f);
            session.FixedUpdate(0.05f);
            input.EnqueueActionPress(InputActionType.Interact);
            session.FixedUpdate(0.05f);

            input.PlayerPosition = new Vec3(4.5f, 1.25f, 5.5f);
            session.FixedUpdate(0.05f);

            // ~29.85s * 10 * 1.5 = ~448 + 1000 = ~1448 (> standard max 1300)
            Assert.Equal(GameStateType.Victory, session.CurrentStateType);
            Assert.True(session.Score > 1300);
        }

        [Fact]
        public void GameStateMachine_TransitionTo_ThrowsInvalidOperationException_OnDisallowedTransition()
        {
            IGameState[] states =
            {
                new MainMenuState(),
                new PlayingState(_ => { }),
                new PausedState(),
                new VictoryState(),
                new GameOverState()
            };

            GameStateMachine machine = new GameStateMachine(states, GameStateType.MainMenu);
            Assert.Throws<InvalidOperationException>(() => machine.TransitionTo(GameStateType.Paused));
            machine.TransitionTo(GameStateType.Playing);
            Assert.Equal(GameStateType.Playing, machine.CurrentStateType);
        }

        [Fact]
        public void GameSession_SelfUnsubscribingObservers_DoNotThrowDuringNotification()
        {
            MockInputProvider input = new MockInputProvider();
            GameSession session = new GameSession(input);
            SelfUnsubscribingHudObserver selfUnsubHud = new SelfUnsubscribingHudObserver(session);
            SpyHudObserver hudSpy = new SpyHudObserver();
            SelfUnsubscribingAudioObserver selfUnsubAudio =
                new SelfUnsubscribingAudioObserver(obs => session.UnsubscribeAudioObserver(obs));
            SpyAudioObserver audioSpy = new SpyAudioObserver();

            session.SubscribeHudObserver(selfUnsubHud);
            session.SubscribeHudObserver(hudSpy);
            session.SubscribeAudioObserver(selfUnsubAudio);
            session.SubscribeAudioObserver(audioSpy);

            session.StartLevel(CreateSimpleLevel(timeLimit: 2f));
            session.FixedUpdate(0.5f);
            session.FixedUpdate(3.0f);

            Assert.Equal(1, selfUnsubHud.CallCount);
            Assert.Equal(1, selfUnsubAudio.CallCount);
            Assert.Contains(AudioEventType.GameOver, audioSpy.Events);
            Assert.Contains(GameStateType.GameOver, hudSpy.StateEvents);
        }

        [Fact]
        public void BugTv103_Regression_UnlockingLockedAtm_DoesNotIncrementPuzzleStepCount()
        {
            LevelDataDto level = CreateSimpleLevel(timeLimit: 60f);
            level.Atms[0].RequiredKeycardId = "KEY_01";
            level.Keycards.Add(new KeycardConfigDto
            {
                Id = "KEY_01",
                DisplayName = "Card 01",
                Position = new Vec3Dto(1.5f, 0.5f, 1.5f),
                PickupSize = new Vec3Dto(1.2f, 1.5f, 1.2f)
            });

            MockInputProvider input = new MockInputProvider();
            GameSession session = new GameSession(input);
            session.StartLevel(level);

            // Nhặt thẻ từ
            input.PlayerPosition = new Vec3(1.5f, 0.5f, 1.5f);
            session.FixedUpdate(0.05f);

            // Tới ATM đang khóa: lần bấm 1 chỉ mở khóa -> StepCount vẫn = 0
            input.PlayerPosition = new Vec3(2.0f, 0f, 2.0f);
            session.FixedUpdate(0.05f);
            input.EnqueueActionPress(InputActionType.Interact);
            session.FixedUpdate(0.05f);
            Assert.Equal(0, session.StepCount);

            // Lần bấm 2 xoay hình -> StepCount tăng lên 1
            input.EnqueueActionPress(InputActionType.Interact);
            session.FixedUpdate(0.05f);
            Assert.Equal(1, session.StepCount);
        }

        [Fact]
        public void BugTv104_Regression_StartingThreeSlotLevelAfterFiveSlotLevel_EmitsExactThreeShapes()
        {
            LevelDataDto fiveSlot = CreateSimpleLevel(timeLimit: 60f);
            fiveSlot.LevelId = "LV_FIVE";
            fiveSlot.ShapeCount = 4;
            fiveSlot.TargetShapes.Clear();
            fiveSlot.TargetShapes.AddRange(new[]
            {
                ShapeType.Sphere, ShapeType.Cube, ShapeType.Cylinder, ShapeType.Capsule, ShapeType.Sphere
            });
            fiveSlot.Atms.Clear();
            for (int i = 0; i < 5; i++)
            {
                fiveSlot.Atms.Add(new AtmConfigDto
                {
                    Id = $"ATM_{i}",
                    Color = AtmColor.Green,
                    Position = new Vec3Dto(1f + i, 0f, 2f),
                    TargetSlotIndex = i,
                    InitialShape = ShapeType.Cube
                });
            }

            LevelDataDto threeSlot = CreateSimpleLevel(timeLimit: 60f);
            threeSlot.LevelId = "LV_THREE";
            threeSlot.TargetShapes.Clear();
            threeSlot.TargetShapes.AddRange(new[] { ShapeType.Sphere, ShapeType.Sphere, ShapeType.Sphere });
            threeSlot.Atms.Clear();
            for (int i = 0; i < 3; i++)
            {
                threeSlot.Atms.Add(new AtmConfigDto
                {
                    Id = $"ATM_{i}",
                    Color = AtmColor.Green,
                    Position = new Vec3Dto(1f + i, 0f, 2f),
                    TargetSlotIndex = i,
                    InitialShape = ShapeType.Cube
                });
            }

            MockInputProvider input = new MockInputProvider();
            GameSession session = new GameSession(input);
            SpyHudObserver hudSpy = new SpyHudObserver();
            session.SubscribeHudObserver(hudSpy);

            session.StartLevel(fiveSlot);
            hudSpy.ShapeEvents.Clear();

            session.StartLevel(threeSlot);
            Assert.Equal(3, hudSpy.ShapeEvents.Count);
            Assert.DoesNotContain(hudSpy.ShapeEvents, e => e.SlotIndex >= 3);
        }

        private static LevelDataDto CreateSimpleLevel(float timeLimit)
        {
            return new LevelDataDto
            {
                LevelId = "LV_TEST",
                LevelName = "Test Room",
                RoomPrefabName = "Room_Small",
                TimeLimitSeconds = timeLimit,
                ShapeCount = 3,
                GridWidth = 6,
                GridHeight = 6,
                CellSize = 1.0f,
                GridOrigin = new Vec3Dto(0f, 0f, 0f),
                PlayerSpawn = new Vec3Dto(1.5f, 0.2f, 1.5f),
                DoorPosition = new Vec3Dto(4.5f, 1.25f, 5.5f),
                DoorTriggerSize = new Vec3Dto(2.0f, 2.5f, 1.5f),
                TargetShapes = { ShapeType.Sphere },
                Atms =
                {
                    new AtmConfigDto
                    {
                        Id = "ATM_01",
                        Color = AtmColor.Green,
                        Position = new Vec3Dto(2.0f, 0f, 2.0f),
                        TriggerSize = new Vec3Dto(2.0f, 2.2f, 2.0f),
                        TargetSlotIndex = 0,
                        InitialShape = ShapeType.Cube
                    }
                }
            };
        }
    }
}
