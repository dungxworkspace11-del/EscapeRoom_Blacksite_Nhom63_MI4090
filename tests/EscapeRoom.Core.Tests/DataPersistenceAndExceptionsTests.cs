using System;
using System.Collections.Generic;
using System.IO;
using EscapeRoom.Core.Devices;
using EscapeRoom.Core.DTOs;
using EscapeRoom.Core.Entities;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.World;
using EscapeRoom.Data;
using EscapeRoom.Data.Exceptions;
using Xunit;

namespace EscapeRoom.Core.Tests
{
    /// <summary>
    /// Kiểm thử tầng dữ liệu EscapeRoom.Data: Save/Load 100% 2 phân hệ, HighScore và Custom Exceptions.
    /// </summary>
    public class DataPersistenceAndExceptionsTests
    {
        [Fact]
        public void SaveAndLoad_RoundTripOnLevel10_RestoresFullStateForBothSubsystems()
        {
            string tempDir = CreateTempDirectory();
            try
            {
                string baseDir = AppContext.BaseDirectory;
                JsonLevelLoader loader = new JsonLevelLoader(
                    Path.Combine(baseDir, "Levels"),
                    Path.Combine(baseDir, "Config", "config.json"));
                PuzzleDeviceFactory factory = new PuzzleDeviceFactory();

                LevelDataDto lv10Dto = loader.LoadLevel("LV10");
                RoomLevel originalLevel = new RoomLevel(lv10Dto, factory);

                // Thay đổi trạng thái phân hệ TV2: nhặt 1 thẻ từ, mở khóa + xoay ATM_GREEN, chạy thời gian Laser.
                Assert.True(originalLevel.TryCollectKeycard("KEY_01"));
                Assert.True(originalLevel.InteractWithAtm("ATM_GREEN").Success);
                Assert.True(originalLevel.InteractWithAtm("ATM_GREEN").Success);
                originalLevel.UpdateEntities(1.35f);

                // Đóng gói đầy đủ dữ liệu chung của TV1 (thời gian, điểm, vị trí, Drone) và TV2.
                GameSaveDto saveDto = new GameSaveDto
                {
                    RemainingTime = 112.5f,
                    Score = 650,
                    StepCount = 2,
                    PlayerPosition = new Vec3Dto(4.4f, 0.2f, 6.2f),
                    DroneStates = new List<DroneSaveStateDto>
                    {
                        new DroneSaveStateDto
                        {
                            Id = "DRONE_CHASE",
                            Position = new Vec3Dto(7.2f, 1.6f, 4.8f),
                            State = DroneStateType.Chase,
                            CurrentWaypointIndex = 2,
                            StateTimer = 1.75f
                        }
                    }
                };
                originalLevel.PopulateSaveDto(saveDto);

                JsonSaveManager saveManager = new JsonSaveManager(tempDir);
                saveManager.Save("save_slot_1", saveDto);
                Assert.True(saveManager.Exists("save_slot_1"));

                // Tải lại như sau khi thoát app mở lại và khôi phục vào một RoomLevel mới hoàn toàn.
                GameSaveDto loadedDto = saveManager.Load("save_slot_1");
                RoomLevel restoredLevel = new RoomLevel(lv10Dto, factory);
                restoredLevel.RestoreFromSaveDto(loadedDto);

                // Kiểm chứng 100% phân hệ TV1.
                Assert.Equal("LV10", loadedDto.LevelId);
                Assert.Equal(112.5f, loadedDto.RemainingTime, precision: 3);
                Assert.Equal(650, loadedDto.Score);
                Assert.Equal(2, loadedDto.StepCount);
                Assert.Equal(new Vec3(4.4f, 0.2f, 6.2f), loadedDto.PlayerPosition.ToVec3());
                Assert.Single(loadedDto.DroneStates);
                Assert.Equal(DroneStateType.Chase, loadedDto.DroneStates[0].State);
                Assert.Equal(2, loadedDto.DroneStates[0].CurrentWaypointIndex);

                // Kiểm chứng 100% phân hệ TV2.
                Assert.True(restoredLevel.Inventory.HasKeycard("KEY_01"));
                Assert.False(restoredLevel.Inventory.HasKeycard("KEY_02"));
                Assert.False(restoredLevel.GetAtmById("ATM_GREEN").IsLocked);
                Assert.True(restoredLevel.GetAtmById("ATM_CYAN").IsLocked);
                Assert.Equal(originalLevel.GetCurrentShapes(), restoredLevel.GetCurrentShapes());
                Assert.Equal(originalLevel.Lasers[0].ElapsedCycleTime, restoredLevel.Lasers[0].ElapsedCycleTime, precision: 3);
                Assert.Equal(originalLevel.Lasers[0].IsBeamActive, restoredLevel.Lasers[0].IsBeamActive);
            }
            finally
            {
                DeleteDirectorySafe(tempDir);
            }
        }

        [Fact]
        public void HighScoreBoard_SaveMultipleEntries_SortsDescendingAndTrimsToMaxLimit()
        {
            string tempDir = CreateTempDirectory();
            try
            {
                string highScorePath = Path.Combine(tempDir, "highscore.json");
                HighScoreBoard board = new HighScoreBoard(highScorePath, maxEntries: 3);

                Assert.Empty(board.LoadAll());

                board.SaveEntry(new HighScoreEntryDto { PlayerName = "Dung", LevelId = "LV01", Score = 1200 });
                board.SaveEntry(new HighScoreEntryDto { PlayerName = "Nam", LevelId = "LV05", Score = 2500 });
                board.SaveEntry(new HighScoreEntryDto { PlayerName = "An", LevelId = "LV03", Score = 900 });
                board.SaveEntry(new HighScoreEntryDto { PlayerName = "Linh", LevelId = "LV10", Score = 1800 });

                IReadOnlyList<HighScoreEntryDto> entries = board.LoadAll();

                Assert.Equal(3, entries.Count);
                Assert.Equal(2500, entries[0].Score);
                Assert.Equal("Nam", entries[0].PlayerName);
                Assert.Equal(1800, entries[1].Score);
                Assert.Equal(1200, entries[2].Score);
            }
            finally
            {
                DeleteDirectorySafe(tempDir);
            }
        }

        [Fact]
        public void JsonLevelLoader_MissingOrMalformedFiles_ThrowsInvalidLevelDataException()
        {
            string tempDir = CreateTempDirectory();
            try
            {
                string levelsDir = Path.Combine(tempDir, "Levels");
                Directory.CreateDirectory(levelsDir);
                string missingConfigPath = Path.Combine(tempDir, "config.json");

                File.WriteAllText(Path.Combine(levelsDir, "level_01.json"), "{ invalid json syntax");
                File.WriteAllText(
                    Path.Combine(levelsDir, "level_02.json"),
                    "{ \"LevelId\": \"LV02\", \"TimeLimitSeconds\": -10, \"ShapeCount\": 3, \"GridWidth\": 6, \"GridHeight\": 6, \"CellSize\": 1.0 }");

                JsonLevelLoader loader = new JsonLevelLoader(levelsDir, missingConfigPath);

                Assert.Throws<InvalidLevelDataException>(() => loader.LoadLevel("LV99"));
                Assert.Throws<InvalidLevelDataException>(() => loader.LoadLevel("LV01"));
                Assert.Throws<InvalidLevelDataException>(() => loader.LoadLevel("LV02"));
                Assert.Throws<InvalidLevelDataException>(() => loader.LoadGameConfig());
            }
            finally
            {
                DeleteDirectorySafe(tempDir);
            }
        }

        [Fact]
        public void JsonSaveManagerAndHighScore_CorruptedFiles_ThrowSaveCorruptedException()
        {
            string tempDir = CreateTempDirectory();
            try
            {
                File.WriteAllText(Path.Combine(tempDir, "broken_slot.json"), "{ corrupted ::: }");
                File.WriteAllText(Path.Combine(tempDir, "highscore.json"), "[ broken json");

                JsonSaveManager saveManager = new JsonSaveManager(tempDir);
                HighScoreBoard highScoreBoard = new HighScoreBoard(Path.Combine(tempDir, "highscore.json"));

                Assert.Throws<SaveCorruptedException>(() => saveManager.Load("missing_slot"));
                Assert.Throws<SaveCorruptedException>(() => saveManager.Load("broken_slot"));
                Assert.Throws<SaveCorruptedException>(() => highScoreBoard.LoadAll());
            }
            finally
            {
                DeleteDirectorySafe(tempDir);
            }
        }

        private static string CreateTempDirectory()
        {
            string path = Path.Combine(Path.GetTempPath(), "EscapeRoomTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
        }

        private static void DeleteDirectorySafe(string path)
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
    }
}