using System;
using System.Collections.Generic;
using EscapeRoom.Core.Devices;
using EscapeRoom.Core.Entities;
using EscapeRoom.Core.Interfaces;
using EscapeRoom.Core.World;

namespace EscapeRoom.Core.Collision
{
    /// <summary>
    /// Thuật toán 3 (Nhóm Vật lý): Phát hiện va chạm AABB và Swept AABB (Slab Method) thuần C#.
    /// Xử lý vùng tương tác ATM, nhặt thẻ từ, chạm tia Laser, cửa thoát hiểm và chống xuyên tường (tunneling).
    /// Độ phức tạp: O(1) mỗi cặp AABB, O(N) theo số thực thể N trong phòng.
    /// </summary>
    public class CollisionDetector
    {
        private const float DirectionEpsilon = 1e-6f;
       private static readonly Vec3 DefaultPlayerSize = new Vec3(0.56f, 1.65f, 0.56f);
        private readonly Vec3 _playerBoundsSize;

        public Vec3 PlayerBoundsSize => _playerBoundsSize;

        public CollisionDetector()
            : this(DefaultPlayerSize)
        {
        }

        public CollisionDetector(Vec3 playerBoundsSize)
        {
            if (playerBoundsSize.X <= 0f || playerBoundsSize.Y <= 0f || playerBoundsSize.Z <= 0f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(playerBoundsSize),
                    "Kích thước hộp va chạm người chơi phải lớn hơn 0.");
            }

            _playerBoundsSize = playerBoundsSize;
        }

        /// <summary>
        /// Kiểm tra giao nhau AABB tức thời giữa hai hộp giới hạn căn trục.
        /// </summary>
        public bool CheckAabbOverlap(AabbBounds a, AabbBounds b)
        {
            return a.Intersects(b);
        }

        /// <summary>
        /// Kiểm tra va chạm liên tục (Swept AABB - Slab Method) khi hộp người chơi di chuyển
        /// từ startCenter đến endCenter nhằm chống hiện tượng đi xuyên vật thể (tunneling).
        /// </summary>
        public bool CheckSweptAabb(
            Vec3 startCenter,
            Vec3 endCenter,
            Vec3 movingSize,
            AabbBounds staticBounds)
        {
            Vec3 expandedSize = new Vec3(
                staticBounds.Size.X + movingSize.X,
                staticBounds.Size.Y + movingSize.Y,
                staticBounds.Size.Z + movingSize.Z);

            AabbBounds minkowskiBox = new AabbBounds(staticBounds.Center, expandedSize);
            Vec3 delta = endCenter - startCenter;

            float tEnter = 0f;
            float tExit = 1f;

            if (!UpdateAxisSlab(startCenter.X, delta.X, minkowskiBox.Min.X, minkowskiBox.Max.X, ref tEnter, ref tExit))
            {
                return false;
            }

            if (!UpdateAxisSlab(startCenter.Y, delta.Y, minkowskiBox.Min.Y, minkowskiBox.Max.Y, ref tEnter, ref tExit))
            {
                return false;
            }

            if (!UpdateAxisSlab(startCenter.Z, delta.Z, minkowskiBox.Min.Z, minkowskiBox.Max.Z, ref tEnter, ref tExit))
            {
                return false;
            }

            return tEnter <= tExit;
        }

        /// <summary>
        /// Đánh giá toàn bộ va chạm trong 1 bước FixedUpdate(dt) của màn chơi.
        /// </summary>
        public CollisionFrameResult EvaluateFrame(
            RoomLevel level,
            Vec3 previousPlayerPos,
            Vec3 currentPlayerPos)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            string activeAtmId = FindNearestActiveAtm(level, currentPlayerPos);
            List<string> touchedKeycards = FindTouchedKeycards(level, previousPlayerPos, currentPlayerPos);
            List<string> hitLasers = FindHitLasers(level, previousPlayerPos, currentPlayerPos);
            bool enteredDoor = CheckUnlockedDoorEntry(level, previousPlayerPos, currentPlayerPos);

            return new CollisionFrameResult(
                activeAtmId,
                touchedKeycards.AsReadOnly(),
                hitLasers.AsReadOnly(),
                enteredDoor);
        }

        private string FindNearestActiveAtm(RoomLevel level, Vec3 currentPlayerPos)
        {
            AabbBounds playerBox = new AabbBounds(currentPlayerPos, _playerBoundsSize);
            string nearestAtmId = string.Empty;
            float minDistance = float.MaxValue;

            foreach (IAtmDevice atm in level.Atms)
            {
                AtmDevice entity = level.GetAtmEntityById(atm.Id);
                if (entity == null || !entity.IsActive)
                {
                    continue;
                }

                if (!CheckAabbOverlap(playerBox, entity.Bounds))
                {
                    continue;
                }

                float dist = Vec3.DistanceXZ(currentPlayerPos, entity.Position);
                if (dist < minDistance)
                {
                    minDistance = dist;
                    nearestAtmId = atm.Id;
                }
            }

            return nearestAtmId;
        }

        private List<string> FindTouchedKeycards(RoomLevel level, Vec3 prevPos, Vec3 currPos)
        {
            List<string> touched = new List<string>();
            foreach (KeycardItem keycard in level.Keycards)
            {
                if (keycard.IsCollected || !keycard.IsActive)
                {
                    continue;
                }

                if (CheckSweptAabb(prevPos, currPos, _playerBoundsSize, keycard.Bounds))
                {
                    touched.Add(keycard.Id);
                }
            }

            return touched;
        }

        private List<string> FindHitLasers(RoomLevel level, Vec3 prevPos, Vec3 currPos)
        {
            List<string> hitLasers = new List<string>();
            foreach (LaserTrap laser in level.Lasers)
            {
                if (!laser.IsBeamActive)
                {
                    continue;
                }

                if (CheckSweptAabb(prevPos, currPos, _playerBoundsSize, laser.Bounds))
                {
                    hitLasers.Add(laser.Id);
                }
            }

            return hitLasers;
        }

        private bool CheckUnlockedDoorEntry(RoomLevel level, Vec3 prevPos, Vec3 currPos)
        {
            if (level.Door == null || !level.Door.IsActive || !level.Door.IsUnlocked)
            {
                return false;
            }

            return CheckSweptAabb(prevPos, currPos, _playerBoundsSize, level.Door.Bounds);
        }

        private static bool UpdateAxisSlab(
            float origin,
            float delta,
            float minBound,
            float maxBound,
            ref float tEnter,
            ref float tExit)
        {
            if (Math.Abs(delta) < DirectionEpsilon)
            {
                return origin >= minBound && origin <= maxBound;
            }

            float invDelta = 1f / delta;
            float t1 = (minBound - origin) * invDelta;
            float t2 = (maxBound - origin) * invDelta;

            if (t1 > t2)
            {
                float temp = t1;
                t1 = t2;
                t2 = temp;
            }

            tEnter = Math.Max(tEnter, t1);
            tExit = Math.Min(tExit, t2);
            return tEnter <= tExit;
        }
    }
}