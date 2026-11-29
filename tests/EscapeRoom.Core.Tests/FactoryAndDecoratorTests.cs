using System.Collections.Generic;
using EscapeRoom.Core.Devices;
using EscapeRoom.Core.DTOs;
using EscapeRoom.Core.Entities;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;
using EscapeRoom.Core.World;
using Xunit;

namespace EscapeRoom.Core.Tests
{
    /// <summary>
    /// Kiểm thử 2 GoF Patterns của TV2: Factory Method (Creational) và Decorator (Structural).
    /// </summary>
    public class FactoryAndDecoratorTests
    {
        [Fact]
        public void Factory_CreateLockedAtm_BlocksWithoutKeycardThenUnlocksWithKeycard()
        {
            PuzzleDeviceFactory factory = new PuzzleDeviceFactory();
            AtmConfigDto config = new AtmConfigDto
            {
                Id = "ATM_LOCKED",
                Color = AtmColor.Red,
                Position = new Vec3Dto(1f, 0f, 1f),
                TargetSlotIndex = 0,
                InitialShape = ShapeType.Cube,
                RequiredKeycardId = "KEY_01"
            };

            IAtmDevice atm = factory.CreateAtm(config);

            Assert.IsType<LockedAtmDecorator>(atm);
            Assert.True(atm.IsLocked);
            Assert.Equal(AtmStateType.Locked, atm.State);

            // Chưa có thẻ từ -> từ chối tương tác.
            InteractionResult failResult = atm.Interact(new List<string>());
            Assert.False(failResult.Success);
            Assert.Equal(AudioEventType.AtmLocked, failResult.AudioEvent);
            Assert.True(atm.IsLocked);

            // Có thẻ KEY_01 -> lần bấm đầu mở khóa, lần bấm thứ hai xoay hình.
            List<string> ownedKeys = new List<string> { "KEY_01" };
            InteractionResult unlockResult = atm.Interact(ownedKeys);
            Assert.True(unlockResult.Success);
            Assert.Equal(AudioEventType.AtmUnlocked, unlockResult.AudioEvent);
            Assert.False(atm.IsLocked);
            Assert.Equal(AtmStateType.Active, atm.State);

            InteractionResult cycleResult = atm.Interact(ownedKeys);
            Assert.True(cycleResult.Success);
            Assert.Single(cycleResult.AffectedSlotIndices);
            Assert.Equal(0, cycleResult.AffectedSlotIndices[0]);
        }

        [Fact]
        public void Factory_CreateLinkedAtm_ReturnsPrimaryAndLinkedSlotIndices()
        {
            PuzzleDeviceFactory factory = new PuzzleDeviceFactory();
            AtmConfigDto config = new AtmConfigDto
            {
                Id = "ATM_LINKED",
                Color = AtmColor.Green,
                Position = new Vec3Dto(1f, 0f, 1f),
                TargetSlotIndex = 0,
                InitialShape = ShapeType.Cube,
                LinkedSlotIndices = new List<int> { 1, 2 }
            };

            IAtmDevice atm = factory.CreateAtm(config);

            Assert.IsType<LinkedAtmDecorator>(atm);
            Assert.Equal(3, atm.AffectedSlotIndices.Count);
            Assert.Contains(0, atm.AffectedSlotIndices);
            Assert.Contains(1, atm.AffectedSlotIndices);
            Assert.Contains(2, atm.AffectedSlotIndices);

            InteractionResult result = atm.Interact(new List<string>());
            Assert.True(result.Success);
            Assert.Equal(3, result.AffectedSlotIndices.Count);
        }

        [Fact]
        public void Factory_CreateStackedDecorators_LockedWrapsLinkedAndWorksInSequence()
        {
            PuzzleDeviceFactory factory = new PuzzleDeviceFactory();
            AtmConfigDto config = new AtmConfigDto
            {
                Id = "ATM_STACKED",
                Color = AtmColor.Green,
                Position = new Vec3Dto(1f, 0f, 1f),
                TargetSlotIndex = 0,
                InitialShape = ShapeType.Cube,
                RequiredKeycardId = "KEY_01",
                LinkedSlotIndices = new List<int> { 1 }
            };

            IAtmDevice atm = factory.CreateAtm(config);

            // Kiểm tra xếp chồng: LockedAtmDecorator bọc ngoài LinkedAtmDecorator bọc ngoài AtmDevice.
            LockedAtmDecorator outerLocked = Assert.IsType<LockedAtmDecorator>(atm);
            LinkedAtmDecorator innerLinked = Assert.IsType<LinkedAtmDecorator>(outerLocked.InnerAtm);
            Assert.IsType<AtmDevice>(innerLinked.InnerAtm);

            // Bóc lớp Decorator vẫn truy được thực thể gốc AtmDevice.
            AtmDevice baseEntity = AtmDecoratorBase.UnwrapBaseEntity(atm);
            Assert.NotNull(baseEntity);
            Assert.Equal("ATM_STACKED", baseEntity.Id);

            // Chưa có thẻ -> không xoay cột nào.
            InteractionResult lockedAttempt = atm.Interact(new List<string>());
            Assert.False(lockedAttempt.Success);
            Assert.Empty(lockedAttempt.AffectedSlotIndices);

            // Có thẻ -> lần 1 mở khóa (chưa xoay), lần 2 xoay đồng thời cả 2 cột [0, 1].
            List<string> keys = new List<string> { "KEY_01" };
            InteractionResult unlockResult = atm.Interact(keys);
            Assert.True(unlockResult.Success);
            Assert.Empty(unlockResult.AffectedSlotIndices);

            InteractionResult rotateResult = atm.Interact(keys);
            Assert.True(rotateResult.Success);
            Assert.Equal(2, rotateResult.AffectedSlotIndices.Count);
            Assert.Contains(0, rotateResult.AffectedSlotIndices);
            Assert.Contains(1, rotateResult.AffectedSlotIndices);
        }

        [Fact]
        public void RoomLevel_StackedAtmAndKeycard_SolvesPuzzleAndUnlocksDoor()
        {
            LevelDataDto dto = new LevelDataDto
            {
                LevelId = "LV_DECORATOR",
                LevelName = "Test Stacked Decorator",
                RoomPrefabName = "Room_Medium",
                TimeLimitSeconds = 90f,
                ShapeCount = 3,
                GridWidth = 9,
                GridHeight = 6,
                CellSize = 1.0f,
                TargetShapes = new List<ShapeType> { ShapeType.Sphere, ShapeType.Cylinder },
                Atms = new List<AtmConfigDto>
                {
                    new AtmConfigDto
                    {
                        Id = "ATM_0",
                        Color = AtmColor.Green,
                        Position = new Vec3Dto(1f, 0f, 1f),
                        TargetSlotIndex = 0,
                        InitialShape = ShapeType.Cube,
                        RequiredKeycardId = "KEY_01",
                        LinkedSlotIndices = new List<int> { 1 }
                    },
                    new AtmConfigDto
                    {
                        Id = "ATM_1",
                        Color = AtmColor.Red,
                        Position = new Vec3Dto(4f, 0f, 1f),
                        TargetSlotIndex = 1,
                        InitialShape = ShapeType.Cube
                    }
                },
                Keycards = new List<KeycardConfigDto>
                {
                    new KeycardConfigDto
                    {
                        Id = "KEY_01",
                        DisplayName = "Key 01",
                        Position = new Vec3Dto(7f, 0.8f, 1f)
                    }
                }
            };

            RoomLevel level = new RoomLevel(dto, new PuzzleDeviceFactory());

            Assert.False(level.Door.IsUnlocked);
            Assert.True(level.TryCollectKeycard("KEY_01"));

            // Lần 1 mở khóa ATM_0, lần 2 xoay [0, 1] thành [Sphere, Sphere].
            Assert.True(level.InteractWithAtm("ATM_0").Success);
            Assert.True(level.InteractWithAtm("ATM_0").Success);
            Assert.Equal(ShapeType.Sphere, level.ShapeSlots[0].CurrentShape);
            Assert.Equal(ShapeType.Sphere, level.ShapeSlots[1].CurrentShape);
            Assert.False(level.Door.IsUnlocked);

            // Xoay ATM_1 thêm 1 nấc thành [Sphere, Cylinder] -> khớp đáp án và mở cửa.
            Assert.True(level.InteractWithAtm("ATM_1").Success);
            Assert.True(level.AreAllSlotsMatched());
            Assert.True(level.Door.IsUnlocked);
            Assert.Equal(AtmStateType.Solved, level.GetAtmById("ATM_0").State);
            Assert.Equal(AtmStateType.Solved, level.GetAtmById("ATM_1").State);
        }
    }
}