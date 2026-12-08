using System;
using System.Collections.Generic;
using EscapeRoom.Core.AI;
using EscapeRoom.Core.Entities;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Tests.Mocks;
using EscapeRoom.Core.World;
using Xunit;

namespace EscapeRoom.Core.Tests
{
    /// <summary>
    /// Kiểm thử A* Pathfinding trên RoomGrid, DroneFsm 4 trạng thái và hoán đổi Easy/Hard Strategy tại runtime.
    /// </summary>
    public class DroneAiAndPathfindingTests
    {
        [Fact]
        public void AStarPathfinder_FindsShortestPathAroundWall()
        {
            GridCoord[] walls =
            {
                new GridCoord(2, 0),
                new GridCoord(2, 1),
                new GridCoord(2, 2),
                new GridCoord(2, 3)
            };
            RoomGrid grid = new RoomGrid(5, 5, 1.0f, Vec3.Zero, walls);
            AStarPathfinder pathfinder = new AStarPathfinder();

            GridCoord start = new GridCoord(0, 1);
            GridCoord goal = new GridCoord(4, 1);
            IReadOnlyList<GridCoord> path = pathfinder.FindPath(grid, start, goal);

            Assert.NotEmpty(path);
            Assert.Equal(start, path[0]);
            Assert.Equal(goal, path[path.Count - 1]);
            // Đi vòng qua cột x = 2 ở hàng z = 4: (0,1)->...->(2,4)->...->(4,1) = 11 ô (10 bước).
            Assert.Equal(11, path.Count);

            for (int i = 0; i < path.Count; i++)
            {
                Assert.True(grid.IsWalkable(path[i]));
                if (i > 0)
                {
                    Assert.Equal(1, AStarPathfinder.ManhattanDistance(path[i - 1], path[i]));
                }
            }
        }

        [Fact]
        public void AStarPathfinder_HandlesEdgeCases_BlockedPathObstacleGoalOutOfBoundsAndSameCell()
        {
            GridCoord[] wallBarrier =
            {
                new GridCoord(2, 0),
                new GridCoord(2, 1),
                new GridCoord(2, 2),
                new GridCoord(2, 3),
                new GridCoord(2, 4)
            };
            RoomGrid grid = new RoomGrid(5, 5, 1.0f, Vec3.Zero, wallBarrier);
            AStarPathfinder pathfinder = new AStarPathfinder();

            // 1. Đường bị chặn kín
            Assert.Empty(pathfinder.FindPath(grid, new GridCoord(0, 2), new GridCoord(4, 2)));

            // 2. Đích nằm trên vật cản
            Assert.Empty(pathfinder.FindPath(grid, new GridCoord(0, 2), new GridCoord(2, 2)));

            // 3. Điểm đầu hoặc đích ngoài biên
            Assert.Empty(pathfinder.FindPath(grid, new GridCoord(-1, 0), new GridCoord(1, 1)));
            Assert.Empty(pathfinder.FindPath(grid, new GridCoord(0, 0), new GridCoord(5, 5)));

            // 4. Cùng một ô
            IReadOnlyList<GridCoord> sameCellPath = pathfinder.FindPath(grid, new GridCoord(1, 1), new GridCoord(1, 1));
            Assert.Single(sameCellPath);
            Assert.Equal(new GridCoord(1, 1), sameCellPath[0]);
        }

        [Fact]
        public void DroneFsm_FollowsValidSequence_AndRejectsInvalidTransitions()
        {
            DroneFsm fsm = new DroneFsm(DroneStateType.Patrol);
            Assert.Equal(DroneStateType.Patrol, fsm.CurrentState);

            // Nhảy cóc trực tiếp Patrol -> Chase bị chặn
            Assert.False(fsm.TryTransitionTo(DroneStateType.Chase));
            Assert.False(fsm.TryTransitionTo(DroneStateType.Return));

            // Chuỗi hợp lệ: Patrol -> Alert -> Chase -> Return -> Patrol
            Assert.True(fsm.TryTransitionTo(DroneStateType.Alert));
            Assert.True(fsm.TryTransitionTo(DroneStateType.Chase));
            Assert.False(fsm.TryTransitionTo(DroneStateType.Patrol));
            Assert.True(fsm.TryTransitionTo(DroneStateType.Return));
            Assert.True(fsm.TryTransitionTo(DroneStateType.Patrol));
        }

        [Fact]
        public void EasyPatrolStrategy_PatrolsWaypoints_AndAlertsWithoutChasing()
        {
            RoomGrid grid = new RoomGrid(7, 7, 1.0f, Vec3.Zero);
            Vec3[] waypoints =
            {
                new Vec3(1.5f, 0f, 1.5f),
                new Vec3(1.5f, 0f, 4.5f)
            };

            SecurityDrone drone = new SecurityDrone(
                "DRONE_EASY",
                grid,
                waypoints,
                new EasyPatrolStrategy(),
                speed: 2.0f,
                alertRadius: 3.0f,
                catchRadius: 1.0f);

            // Tuần tra tiến về waypoint thứ hai
            drone.Update(0.5f, new Vec3(6.5f, 0f, 6.5f));
            Assert.Equal(DroneStateType.Patrol, drone.CurrentState);
            Assert.True(drone.Position.Z > 1.5f);

            // Người chơi lọt vào AlertRadius -> chuyển Alert và đứng yên cảnh báo (không Chase)
            Vec3 posBeforeAlert = drone.Position;
            drone.Update(0.5f, new Vec3(posBeforeAlert.X + 1.5f, 0f, posBeforeAlert.Z));
            Assert.Equal(DroneStateType.Alert, drone.CurrentState);

            drone.Update(0.5f, new Vec3(posBeforeAlert.X + 1.5f, 0f, posBeforeAlert.Z));
            Assert.Equal(DroneStateType.Alert, drone.CurrentState);
        }

        [Fact]
        public void HardChaseStrategy_EscalatesToChaseAroundWall_AndReturnsWhenTargetLost()
        {
            GridCoord[] wall =
            {
                new GridCoord(2, 0),
                new GridCoord(2, 1),
                new GridCoord(2, 2)
            };
            RoomGrid grid = new RoomGrid(6, 6, 1.0f, Vec3.Zero, wall);
            Vec3[] waypoints = { new Vec3(0.5f, 0f, 1.5f) };

            SecurityDrone drone = new SecurityDrone(
                "DRONE_HARD",
                grid,
                waypoints,
                new HardChaseStrategy(),
                speed: 2.0f,
                alertRadius: 6.0f,
                catchRadius: 0.8f);

            Vec3 playerPos = new Vec3(3.5f, 0f, 1.5f);

            // Bước 1: Patrol -> Alert
            drone.Update(0.2f, playerPos);
            Assert.Equal(DroneStateType.Alert, drone.CurrentState);

            // Bước 2: Alert -> Chase và đi vòng tường qua phía Z lớn hơn (Z = 3.5)
            for (int i = 0; i < 6; i++)
            {
                drone.Update(0.4f, playerPos);
            }

            Assert.Equal(DroneStateType.Chase, drone.CurrentState);
            Assert.True(drone.Position.Z > 1.5f);

            // Người chơi chạy khỏi tầm phát hiện -> Chase -> Return
            drone.Update(0.4f, new Vec3(5.5f, 0f, 5.5f));
            // Nếu khoảng cách vẫn <= AlertRadius sau bước trước, đặt xa hẳn ra ngoài tầm
            drone.Update(0.4f, new Vec3(20.0f, 0f, 20.0f));
            Assert.Equal(DroneStateType.Return, drone.CurrentState);
        }

        [Fact]
        public void SecurityDrone_CanSwapStrategyAtRuntime_AndNotifiesAudioObserver()
        {
            RoomGrid grid = new RoomGrid(8, 8, 1.0f, Vec3.Zero);
            SecurityDrone drone = new SecurityDrone(
                "DRONE_SWAP",
                grid,
                new[] { new Vec3(1.5f, 0f, 1.5f) },
                new EasyPatrolStrategy(),
                speed: 2.0f,
                alertRadius: 4.0f,
                catchRadius: 1.0f);

            SpyAudioObserver audioSpy = new SpyAudioObserver();
            drone.SubscribeAudioObserver(audioSpy);

            Vec3 nearPlayer = new Vec3(3.5f, 0f, 1.5f);
            drone.Update(0.2f, nearPlayer);
            Assert.Equal(DroneStateType.Alert, drone.CurrentState);
            Assert.Contains(AudioEventType.DroneAlert, audioSpy.Events);

            // Hoán đổi sang HardChaseStrategy tại runtime
            drone.SetStrategy(new HardChaseStrategy());
            Assert.Equal(DroneDifficulty.Hard, drone.Difficulty);

            drone.Update(0.5f, nearPlayer);
            Assert.Equal(DroneStateType.Chase, drone.CurrentState);
            Assert.True(drone.Position.X > 1.5f);

            // Hoán đổi ngược về EasyPatrolStrategy tại runtime -> ngưng Chase, chuyển Return
            drone.SetStrategy(new EasyPatrolStrategy());
            Assert.Equal(DroneDifficulty.Easy, drone.Difficulty);

            drone.Update(0.2f, nearPlayer);
            Assert.Equal(DroneStateType.Return, drone.CurrentState);
        }

        [Fact]
        public void AStarPathfinder_AndSecurityDrone_OperateIndependentlyUsingMockRoomGrid()
        {
            MockRoomGrid mockGrid = new MockRoomGrid(
                5,
                5,
                1.0f,
                new GridCoord(2, 0),
                new GridCoord(2, 1),
                new GridCoord(2, 2));

            AStarPathfinder pathfinder = new AStarPathfinder();
            IReadOnlyList<GridCoord> path = pathfinder.FindPath(mockGrid, new GridCoord(0, 1), new GridCoord(4, 1));
            Assert.NotEmpty(path);
            Assert.DoesNotContain(new GridCoord(2, 1), path);

            SecurityDrone drone = new SecurityDrone(
                "DRONE_MOCK_GRID",
                mockGrid,
                new[] { new Vec3(0.5f, 0f, 1.5f) },
                new HardChaseStrategy(),
                speed: 3.0f,
                alertRadius: 6.0f,
                catchRadius: 0.5f);

            Vec3 playerBehindWall = new Vec3(4.5f, 0f, 1.5f);
            drone.Update(0.2f, playerBehindWall);
            for (int i = 0; i < 5; i++)
            {
                drone.Update(0.4f, playerBehindWall);
            }

            Assert.Equal(DroneStateType.Chase, drone.CurrentState);
            Assert.True(drone.Position.X > 0.5f);
            Assert.True(drone.Position.Z > 1.5f);
        }

        [Fact]
        public void DroneFsm_TransitionTo_ThrowsInvalidOperationException_OnDisallowedJump()
        {
            DroneFsm fsm = new DroneFsm(DroneStateType.Patrol);
            Assert.Throws<InvalidOperationException>(() => fsm.TransitionTo(DroneStateType.Chase));
            fsm.TransitionTo(DroneStateType.Alert);
            Assert.Equal(DroneStateType.Alert, fsm.CurrentState);
        }

        [Fact]
        public void BugTv101_Regression_SecurityDrone_MovesTowardSecondWaypointOnFirstUpdate()
        {
            MockRoomGrid mockGrid = new MockRoomGrid(6, 6);
            SecurityDrone drone = new SecurityDrone(
                "DRONE_BUG_01",
                mockGrid,
                new[] { new Vec3(1.5f, 0f, 1.5f), new Vec3(1.5f, 0f, 4.5f) },
                new EasyPatrolStrategy(),
                speed: 2.0f,
                alertRadius: 2.0f);

            drone.Update(0.25f, new Vec3(5.5f, 0f, 5.5f));
            Assert.Equal(1, drone.CurrentWaypointIndex);
            Assert.True(drone.Position.Z > 1.5f);
        }

        [Fact]
        public void BugTv102_Regression_ChaseToHomeInSingleStep_TransitionsThroughReturnToPatrol()
        {
            MockRoomGrid mockGrid = new MockRoomGrid(6, 6);
            SecurityDrone drone = new SecurityDrone(
                "DRONE_BUG_02",
                mockGrid,
                new[] { new Vec3(1.5f, 0f, 1.5f) },
                new HardChaseStrategy(),
                speed: 5.0f,
                alertRadius: 3.0f);

            List<DroneStateType> observed = new List<DroneStateType>();
            drone.Update(0.2f, new Vec3(2.5f, 0f, 1.5f)); // Patrol -> Alert
            observed.Add(drone.CurrentState);
            drone.Update(0.2f, new Vec3(2.5f, 0f, 1.5f)); // Alert -> Chase
            observed.Add(drone.CurrentState);

            // Người chơi thoát khỏi AlertRadius trong bước deltaTime lớn đủ để về HomePosition ngay
            drone.Update(2.0f, new Vec3(20.0f, 0f, 20.0f));
            observed.Add(drone.CurrentState);

            Assert.Equal(DroneStateType.Alert, observed[0]);
            Assert.Equal(DroneStateType.Chase, observed[1]);
            Assert.Equal(DroneStateType.Patrol, observed[2]);
        }

        [Fact]
        public void SecurityDrone_SelfUnsubscribingAudioObserver_DoesNotThrowDuringCallback()
        {
            MockRoomGrid mockGrid = new MockRoomGrid(5, 5);
            SecurityDrone drone = new SecurityDrone(
                "DRONE_UNSUB",
                mockGrid,
                new[] { new Vec3(1.5f, 0f, 1.5f) },
                new EasyPatrolStrategy(),
                speed: 1.0f,
                alertRadius: 4.0f);

            SelfUnsubscribingAudioObserver selfUnsub = null;
            selfUnsub = new SelfUnsubscribingAudioObserver(obs => drone.UnsubscribeAudioObserver(obs));
            SpyAudioObserver bystander = new SpyAudioObserver();

            drone.SubscribeAudioObserver(selfUnsub);
            drone.SubscribeAudioObserver(bystander);

            drone.Update(0.1f, new Vec3(2.5f, 0f, 1.5f));

            Assert.Equal(1, selfUnsub.CallCount);
            Assert.Single(bystander.Events);
        }
    }
}
