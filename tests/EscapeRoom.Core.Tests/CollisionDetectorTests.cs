using System.Collections.Generic;
using EscapeRoom.Core.Collision;
using EscapeRoom.Core.Devices;
using EscapeRoom.Core.DTOs;
using EscapeRoom.Core.Entities;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.World;
using Xunit;

namespace EscapeRoom.Core.Tests
{
    /// <summary>
    /// Kiểm thử Thuật toán 3: Phát hiện va chạm AABB và Swept AABB chống tunneling.
    /// </summary>
    public class CollisionDetectorTests
    {
        [Fact]
        public void EvaluateFrame_WhenPlayerInOverlappingAtmZones_ReturnsNearestAtm()
        {
            LevelDataDto dto = CreateBaseLevelDto();
            dto.Atms.Add(new AtmConfigDto
            {
                Id = "ATM_FAR",
                Color = AtmColor.Red,
                Position = new Vec3Dto(3.0f, 0f, 3.0f),
                TriggerSize = new Vec3Dto(4.0f, 2.2f, 4.0f),
                TargetSlotIndex = 1,
                InitialShape = ShapeType.Cube
            });
            dto.TargetShapes.Add(ShapeType.Sphere);

            RoomLevel level = new RoomLevel(dto, new PuzzleDeviceFactory());
            CollisionDetector detector = new CollisionDetector();

            Vec3 playerPos = new Vec3(2.2f, 0.9f, 3.0f);
            CollisionFrameResult result = detector.EvaluateFrame(level, playerPos, playerPos);

            Assert.True(result.HasActiveAtm);
            Assert.Equal("ATM_NEAR", result.ActiveAtmId);
        }

        [Fact]
        public void EvaluateFrame_HighSpeedMovementThroughActiveLaser_DetectsHitWithoutTunneling()
        {
            LevelDataDto dto = CreateBaseLevelDto();
            dto.Lasers.Add(new LaserConfigDto
            {
                Id = "LASER_THIN",
                Position = new Vec3Dto(5.0f, 1.2f, 3.0f),
                Size = new Vec3Dto(0.2f, 2.4f, 3.0f),
                ActiveDuration = 3.0f,
                InactiveDuration = 2.0f,
                InitialPhaseOffset = 0.0f
            });

            RoomLevel level = new RoomLevel(dto, new PuzzleDeviceFactory());
            CollisionDetector detector = new CollisionDetector();

            Vec3 startPos = new Vec3(0.5f, 1.0f, 3.0f);
            Vec3 endPos = new Vec3(9.5f, 1.0f, 3.0f);

            // Xác nhận hai đầu mút đều không chạm tĩnh nhưng Swept AABB vẫn bắt được va chạm xuyên qua.
            Assert.False(detector.CheckAabbOverlap(new AabbBounds(startPos, detector.PlayerBoundsSize), level.Lasers[0].Bounds));
            Assert.False(detector.CheckAabbOverlap(new AabbBounds(endPos, detector.PlayerBoundsSize), level.Lasers[0].Bounds));

            CollisionFrameResult result = detector.EvaluateFrame(level, startPos, endPos);

            Assert.Single(result.HitLaserIds);
            Assert.Equal("LASER_THIN", result.HitLaserIds[0]);
        }

        [Fact]
        public void EvaluateFrame_WhenLaserInInactivePhase_DoesNotReportHit()
        {
            LevelDataDto dto = CreateBaseLevelDto();
            dto.Lasers.Add(new LaserConfigDto
            {
                Id = "LASER_OFF",
                Position = new Vec3Dto(4.0f, 1.2f, 3.0f),
                Size = new Vec3Dto(0.5f, 2.4f, 3.0f),
                ActiveDuration = 2.0f,
                InactiveDuration = 2.0f,
                InitialPhaseOffset = 0.0f
            });

            RoomLevel level = new RoomLevel(dto, new PuzzleDeviceFactory());
            level.UpdateEntities(2.5f);

            CollisionDetector detector = new CollisionDetector();
            CollisionFrameResult result = detector.EvaluateFrame(
                level,
                new Vec3(3.0f, 1.0f, 3.0f),
                new Vec3(5.0f, 1.0f, 3.0f));

            Assert.False(level.Lasers[0].IsBeamActive);
            Assert.Empty(result.HitLaserIds);
        }

        [Fact]
        public void EvaluateFrame_KeycardPickupAndUnlockedDoorEntry_DetectsBothCorrectly()
        {
            LevelDataDto dto = CreateBaseLevelDto();
            dto.Keycards.Add(new KeycardConfigDto
            {
                Id = "KEY_TEST",
                DisplayName = "The Test",
                Position = new Vec3Dto(3.5f, 0.8f, 3.0f),
                PickupSize = new Vec3Dto(1.0f, 1.5f, 1.0f)
            });

            RoomLevel level = new RoomLevel(dto, new PuzzleDeviceFactory());
            CollisionDetector detector = new CollisionDetector();

            // Đi qua thẻ từ và cửa khi cửa đang khóa.
            CollisionFrameResult beforeUnlock = detector.EvaluateFrame(
                level,
                new Vec3(3.0f, 0.9f, 3.0f),
                new Vec3(5.5f, 0.9f, 5.5f));

            Assert.Contains("KEY_TEST", beforeUnlock.TouchedKeycardIds);
            Assert.False(beforeUnlock.EnteredUnlockedDoor);

            // Nhặt thẻ từ và giải xong mật mã để mở cửa.
            Assert.True(level.TryCollectKeycard("KEY_TEST"));
            level.InteractWithAtm("ATM_NEAR");
            Assert.True(level.Door.IsUnlocked);

            // Đi qua cửa đã mở khóa; thẻ đã nhặt sẽ không báo chạm lại.
            CollisionFrameResult afterUnlock = detector.EvaluateFrame(
                level,
                new Vec3(3.0f, 0.9f, 3.0f),
                new Vec3(5.5f, 0.9f, 5.8f));

            Assert.Empty(afterUnlock.TouchedKeycardIds);
            Assert.True(afterUnlock.EnteredUnlockedDoor);
        }

        [Fact]
        public void CheckSweptAabb_StartingInsideBox_ReturnsTrue()
        {
            CollisionDetector detector = new CollisionDetector();
            AabbBounds box = new AabbBounds(new Vec3(5f, 1f, 5f), new Vec3(2f, 2f, 2f));

            bool hit = detector.CheckSweptAabb(
                startCenter: new Vec3(5f, 1f, 5f),
                endCenter: new Vec3(12f, 1f, 5f),
                movingSize: detector.PlayerBoundsSize,
                staticBounds: box);

            Assert.True(hit);
        }

        [Fact]
        public void CheckSweptAabb_EndingInsideBox_ReturnsTrue()
        {
            CollisionDetector detector = new CollisionDetector();
            AabbBounds box = new AabbBounds(new Vec3(5f, 1f, 5f), new Vec3(2f, 2f, 2f));

            bool hit = detector.CheckSweptAabb(
                startCenter: new Vec3(-2f, 1f, 5f),
                endCenter: new Vec3(5f, 1f, 5f),
                movingSize: detector.PlayerBoundsSize,
                staticBounds: box);

            Assert.True(hit);
        }

        [Fact]
        public void CheckSweptAabb_TunnelingCompletelyThroughBox_ReturnsTrue()
        {
            CollisionDetector detector = new CollisionDetector();
            AabbBounds box = new AabbBounds(new Vec3(5f, 1f, 5f), new Vec3(0.2f, 2f, 2f));

            bool hit = detector.CheckSweptAabb(
                startCenter: new Vec3(0f, 1f, 5f),
                endCenter: new Vec3(10f, 1f, 5f),
                movingSize: detector.PlayerBoundsSize,
                staticBounds: box);

            Assert.True(hit);
        }

        [Fact]
        public void CheckSweptAabb_MissingOrStoppingBeforeBox_ReturnsFalse()
        {
            CollisionDetector detector = new CollisionDetector();
            AabbBounds box = new AabbBounds(new Vec3(5f, 1f, 5f), new Vec3(1f, 2f, 1f));

            // Dừng hẳn trước hộp (t_enter > 1)
            bool stoppedBefore = detector.CheckSweptAabb(
                startCenter: new Vec3(0f, 1f, 5f),
                endCenter: new Vec3(3f, 1f, 5f),
                movingSize: detector.PlayerBoundsSize,
                staticBounds: box);

            // Di chuyển song song lệch hẳn ngoài trục Z
            bool parallelMiss = detector.CheckSweptAabb(
                startCenter: new Vec3(0f, 1f, 9f),
                endCenter: new Vec3(10f, 1f, 9f),
                movingSize: detector.PlayerBoundsSize,
                staticBounds: box);

            // Bắt đầu sau hộp và đi xa thêm (t_exit < 0)
            bool movingAwayAfter = detector.CheckSweptAabb(
                startCenter: new Vec3(8f, 1f, 5f),
                endCenter: new Vec3(12f, 1f, 5f),
                movingSize: detector.PlayerBoundsSize,
                staticBounds: box);

            Assert.False(stoppedBefore);
            Assert.False(parallelMiss);
            Assert.False(movingAwayAfter);
        }

        private static LevelDataDto CreateBaseLevelDto()
        {
            return new LevelDataDto
            {
                LevelId = "LV_TEST",
                LevelName = "Test Collision",
                RoomPrefabName = "Room_Small",
                TimeLimitSeconds = 60f,
                ShapeCount = 3,
                GridWidth = 6,
                GridHeight = 6,
                CellSize = 1.0f,
                GridOrigin = new Vec3Dto(0f, 0f, 0f),
                PlayerSpawn = new Vec3Dto(1f, 0.2f, 1f),
                DoorPosition = new Vec3Dto(5.0f, 1.25f, 5.5f),
                DoorTriggerSize = new Vec3Dto(2.0f, 2.5f, 1.5f),
                TargetShapes = new List<ShapeType> { ShapeType.Sphere },
                Atms = new List<AtmConfigDto>
                {
                    new AtmConfigDto
                    {
                        Id = "ATM_NEAR",
                        Color = AtmColor.Green,
                        Position = new Vec3Dto(2.0f, 0f, 3.0f),
                        TriggerSize = new Vec3Dto(2.0f, 2.2f, 2.0f),
                        TargetSlotIndex = 0,
                        InitialShape = ShapeType.Cube
                    }
                }
            };
        }
    }
}