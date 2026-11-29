using System;
using System.Collections.Generic;
using System.IO;
using EscapeRoom.Core.Devices;
using EscapeRoom.Core.DTOs;
using EscapeRoom.Core.Entities;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;
using EscapeRoom.Core.Solver;
using EscapeRoom.Core.World;
using EscapeRoom.Data;
using Xunit;

namespace EscapeRoom.Core.Tests
{
    /// <summary>
    /// Kiểm thử Thuật toán 4 (BFS PuzzleHintSolver) và kiểm chứng tích hợp toàn bộ 10 màn JSON.
    /// </summary>
    public class PuzzleHintSolverTests
    {
        [Fact]
        public void Solve_WhenInitialMatchesTarget_ReturnsAlreadySolvedWithZeroSteps()
        {
            PuzzleHintSolver solver = new PuzzleHintSolver();
            ShapeType[] shapes = { ShapeType.Cube, ShapeType.Sphere, ShapeType.Cylinder };
            List<AtmTransition> transitions = new List<AtmTransition>
            {
                new AtmTransition("ATM_0", new[] { 0 })
            };

            PuzzleHintResult result = solver.Solve(shapes, shapes, shapeCount: 3, transitions);

            Assert.True(result.IsSolvable);
            Assert.True(result.IsAlreadySolved);
            Assert.Equal(0, result.OptimalStepCount);
            Assert.Empty(result.AtmSequence);
        }

        [Fact]
        public void Solve_WhenStateSpaceCannotReachTarget_ReturnsUnsolvable()
        {
            PuzzleHintSolver solver = new PuzzleHintSolver();
            ShapeType[] initial = { ShapeType.Cube, ShapeType.Cube };
            ShapeType[] target = { ShapeType.Cube, ShapeType.Sphere };

            // Chỉ có 1 ATM luôn xoay đồng thời cả 2 cột -> hiệu (slot0 - slot1) bất biến -> vô nghiệm.
            List<AtmTransition> transitions = new List<AtmTransition>
            {
                new AtmTransition("ATM_COUPLED", new[] { 0, 1 })
            };

            PuzzleHintResult result = solver.Solve(initial, target, shapeCount: 3, transitions);

            Assert.False(result.IsSolvable);
            Assert.False(result.IsAlreadySolved);
            Assert.Equal(-1, result.OptimalStepCount);
            Assert.Empty(result.AtmSequence);
        }

        [Fact]
        public void Solve_WithLinkedAtms_FindsShortestPath()
        {
            PuzzleHintSolver solver = new PuzzleHintSolver();
            ShapeType[] initial = { ShapeType.Cube, ShapeType.Cube };
            ShapeType[] target = { ShapeType.Sphere, ShapeType.Cylinder };

            List<AtmTransition> transitions = new List<AtmTransition>
            {
                new AtmTransition("ATM_LINKED", new[] { 0, 1 }),
                new AtmTransition("ATM_SINGLE", new[] { 1 })
            };

            // Tối ưu 2 bước: bấm ATM_LINKED (Sphere, Sphere) rồi bấm ATM_SINGLE (Sphere, Cylinder).
            PuzzleHintResult result = solver.Solve(initial, target, shapeCount: 3, transitions);

            Assert.True(result.IsSolvable);
            Assert.False(result.IsAlreadySolved);
            Assert.Equal(2, result.OptimalStepCount);
            Assert.Equal(2, result.AtmSequence.Count);
            Assert.Contains("ATM_LINKED", result.AtmSequence);
            Assert.Contains("ATM_SINGLE", result.AtmSequence);
        }

        [Fact]
        public void Integration_AllTenJsonLevels_LoadValidHaveWalkableWaypointsAndSolvedByBfs()
        {
            string baseDir = AppContext.BaseDirectory;
            string levelsDir = Path.Combine(baseDir, "Levels");
            string configPath = Path.Combine(baseDir, "Config", "config.json");

            JsonLevelLoader loader = new JsonLevelLoader(levelsDir, configPath);
            GameConfigDto config = loader.LoadGameConfig();
            Assert.True(config.BaseClearScore > 0);
            Assert.True(config.LaserPenaltySeconds > 0f);

            IReadOnlyList<string> levelIds = loader.GetAvailableLevelIds();
            Assert.Equal(10, levelIds.Count);

            PuzzleDeviceFactory factory = new PuzzleDeviceFactory();
            PuzzleHintSolver solver = new PuzzleHintSolver();

            foreach (string levelId in levelIds)
            {
                LevelDataDto dto = loader.LoadLevel(levelId);
                RoomLevel level = new RoomLevel(dto, factory);

                // Kiểm tra mọi điểm tuần tra (waypoint) của Drone đều nằm trên ô đi được của RoomGrid.
                foreach (DroneConfigDto drone in dto.Drones)
                {
                    foreach (Vec3Dto waypoint in drone.Waypoints)
                    {
                        GridCoord coord = level.Grid.WorldToGrid(waypoint.ToVec3());
                        Assert.True(
                            level.Grid.IsWalkable(coord),
                            $"Màn {levelId}: Waypoint Drone ({waypoint.X}, {waypoint.Z}) rơi vào ô bị chặn.");
                    }
                }

                // Kiểm tra BFS tìm ra lời giải ngắn nhất cho màn chơi.
                PuzzleHintResult hint = solver.SolveForLevel(level, ignoreLockedState: true);
                Assert.True(hint.IsSolvable, $"Màn {levelId} không tìm được lời giải bằng BFS.");
                Assert.True(hint.OptimalStepCount > 0, $"Màn {levelId} đã khớp đáp án ngay lúc bắt đầu.");

                // Thực thi đúng chuỗi BFS sau khi mở khóa các ATM bị niêm phong để xác nhận mở cửa 100%.
                foreach (KeycardItem keycard in level.Keycards)
                {
                    level.TryCollectKeycard(keycard.Id);
                }

                foreach (IAtmDevice atm in level.Atms)
                {
                    if (atm.IsLocked)
                    {
                        atm.Unlock();
                    }
                }

                foreach (string atmId in hint.AtmSequence)
                {
                    InteractionResult stepResult = level.InteractWithAtm(atmId);
                    Assert.True(stepResult.Success, $"Màn {levelId}: Bước bấm {atmId} từ BFS thất bại.");
                }

                Assert.True(level.AreAllSlotsMatched(), $"Màn {levelId}: Thực thi xong BFS nhưng mật mã chưa khớp.");
                Assert.True(level.Door.IsUnlocked, $"Màn {levelId}: Khớp mật mã nhưng cửa thoát hiểm chưa mở.");
            }
        }
    }
}